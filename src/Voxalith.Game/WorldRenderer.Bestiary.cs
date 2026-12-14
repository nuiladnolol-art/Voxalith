using System.Numerics;
using Raylib_cs;

namespace Voxalith.Game;

public sealed partial class WorldRenderer {
    private void DrawBestiary(Camera3D camera, float time) {
        foreach (var animal in _world.Animals) {
            if (!animal.Alive) continue;
            var half = new Vector3(animal.HalfSizeX, animal.HalfSizeY, animal.HalfSizeZ);
            var pose = new CreaturePose(animal.Position, half, animal.Velocity, animal.WanderDir, time, animal.Id, animal.HurtTime);
            DrawRig(Bestiary.Animal(animal.Type), pose, animal.Position, half, animal.HurtTime);
            if (animal.LoveTimer > 0f) {
                float bob = MathF.Sin(time * 5f + animal.Position.X) * .08f;
                var heart = animal.Position + Vector3.UnitY * (half.Y + .35f + bob);
                Raylib.DrawBillboardRec(camera, TextureAtlas.Atlas, TextureAtlas.TilePixelRect(TextureAtlas.THeartParticle),
                                        heart, new Vector2(.4f), Color.White);
            }
        }

        foreach (var mob in _world.HostileMobs) {
            if (!mob.Alive) continue;
            var half = HostileMob.GetHalfSize(mob.Type);
            var facing = mob.WanderDir;
            if (mob.IsAngry || facing.LengthSquared() < .001f) facing = TowardPlayer(mob.Position);
            float charge = Math.Clamp(mob.FuseTimer / 1.5f, 0, 1);
            var pose = new CreaturePose(mob.Position, half, mob.Velocity, facing, time, mob.Id, mob.HurtTime,
                                        mob.AttackWindup / .35f, charge, hover: mob.Type == HostileType.Cinder,
                                        eightLegged: mob.Type == HostileType.Arachnid);
            float pulse = charge * (.55f + .43f * MathF.Sin(time * (10 + charge * 15)));
            DrawRig(Bestiary.Hostile(mob.Type), pose, mob.Position, half, mob.HurtTime, pulse);
        }

        if (_world.EndBoss is { Alive: true } boss) {
            var half = new Vector3(EndSlime.HalfSizeXZ, EndSlime.HalfSizeY, EndSlime.HalfSizeXZ);
            var pose = new CreaturePose(boss.Position, half, boss.Velocity, TowardPlayer(boss.Position),
                                       time, 1, boss.HurtTime, gel: true, resting: boss.IsResting);
            DrawRig(Bestiary.Tide, pose, boss.Position, half, boss.HurtTime, resting: boss.IsResting);
        }
        if (_world.TrueVoidBoss is { Alive: true } abyss) {
            var half = new Vector3(TrueEndSlime.HalfSizeXZ, TrueEndSlime.HalfSizeY, TrueEndSlime.HalfSizeXZ);
            var pose = new CreaturePose(abyss.Position, half, abyss.Velocity, TowardPlayer(abyss.Position),
                                        time, 2, abyss.HurtTime, gel: true, resting: abyss.RestTimer > 0);
            DrawRig(Bestiary.Eclipse, pose, abyss.Position, half, abyss.HurtTime, resting: abyss.RestTimer > 0);
        }
        foreach (var crystal in _world.EndCrystals) {
            if (!crystal.Alive) continue;
            var half = new Vector3(.75f);
            var pose = new CreaturePose(crystal.Position, half, Vector3.Zero, Vector2.UnitY,
                                        time + crystal.BobPhase, 0, hover: true);
            DrawRig(Bestiary.Crystal, pose, crystal.Position, half, 0, shadow: false);
        }
    }

    private Vector2 TowardPlayer(Vector3 position) {
        var delta = _session.Player.Position - position;
        return new Vector2(delta.X, delta.Z);
    }

    private void DrawRig(VoxelModel model, in CreaturePose pose, Vector3 position, Vector3 half,
                         float hurt, float pulse = 0, bool resting = false, bool shadow = true) {
        float fog = GetFogFactor(position);
        if (fog >= 1) return;
        if (shadow) DrawSoftShadow(position - Vector3.UnitY * half.Y, half.X * 1.05f);
        var light = GetLightFactor(position);
        var mist = GetFogColor();
        float detailRange = SaveSystem.FancyGraphics ? 32 : 14;
        bool detail = Vector3.DistanceSquared(_session.Camera.Position, position) < detailRange * detailRange;

        // Пакет граней вместо отдельных DrawCube; мелкие детали вдали пропускаем.
        var head = Matrix4x4.Identity;
        Rlgl.SetTexture(0);
        Rlgl.Begin((int)DrawMode.Quads);
        foreach (var part in model.Parts) {
            var joint = pose.Transform(part, head);
            if (part.Joint == Joint.Head) head = joint;
            var transform = joint * pose.Root;
            foreach (ref readonly var face in part.Faces.AsSpan()) {
                if (!detail && face.Detail) continue;
                var c = face.Tint;
                if (resting) c = LerpColor(c, new Color(235, 191, 65, 255), .47f);
                if (pulse > 0) c = LerpColor(c, Color.White, pulse);
                if (hurt > 0) c = LerpColor(c, new Color(250, 65, 57, 255), .58f);
                if (!face.Glow) c = ShadeColor(c, light);
                if (fog > .001f) c = LerpColor(c, mist, fog);
                Rlgl.Color4ub(c.R, c.G, c.B, 255);
                Emit(face.A, transform); Emit(face.B, transform);
                Emit(face.C, transform); Emit(face.D, transform);
            }
        }
        Rlgl.End();

        static void Emit(Vector3 vertex, in Matrix4x4 transform) {
            var p = Vector3.Transform(vertex, transform);
            Rlgl.Vertex3f(p.X, p.Y, p.Z);
        }
    }
}
