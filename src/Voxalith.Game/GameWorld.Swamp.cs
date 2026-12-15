using System.Numerics;
using Voxalith.Core;
using Voxalith.Core.World;

namespace Voxalith.Game;

public sealed partial class GameWorld {
    internal bool InSwamp(Vector3 at) =>
        Dimension == Dimension.Terra &&
        Generator.GetBiome((int)MathF.Floor(at.X), WorldGenerator.BaseHeight, (int)MathF.Floor(at.Z)) == BiomeType.Swamp;

    // Natural encounters and totems both search actual loaded terrain, never a guessed
    // altitude. Water first, then a dry bank (including pre-wetlands, all-dirt saves).
    private bool FindGuardianSite(Vector3 origin, Vector3 forward, bool ritual, out Vector3 site, out bool wet) {
        site = default;
        wet = false;
        var half = HostileMob.GetHalfSize(HostileType.SwampGuardian);
        float heading = MathF.Atan2(forward.Z, forward.X);
        bool found = false;
        for (int ring = 0; ring < 2; ring++) {
            int radius = ritual ? 5 + ring * 2 : 13 + ring * 3;
            for (int i = 0; i < 24; i++) {
                // Alternate left and right so the closest site to the sight line wins.
                float angle = heading + (i % 2 == 0 ? i / 2 : -(i + 1) / 2) * (MathF.Tau / 24f);
                int x = (int)MathF.Floor(origin.X + MathF.Cos(angle) * radius);
                int z = (int)MathF.Floor(origin.Z + MathF.Sin(angle) * radius);
                int ground = GetColumnSurfaceHeight(x, z);
                if (ground == int.MinValue || MathF.Abs(ground + 1.8f - origin.Y) > 5f) continue;
                var soil = GetVoxel(new(x, ground, z)).TypeId;
                if (soil != GameData.BDirt.Id && soil != GameData.BGrass.Id) continue;
                int feet = ground + 1;
                bool water = GetVoxel(new(x, feet, z)).TypeId == GameData.BWater.Id;
                if (water) {
                    while (feet < ground + 3 && GetVoxel(new(x, feet + 1, z)).TypeId == GameData.BWater.Id) ++feet;
                } else if (found) continue;
                if (GetVoxel(new(x, feet + 1, z)).TypeId != 0) continue;
                var cover = GetVoxel(new(x, feet, z)).TypeId;
                if (!water && cover != 0 && cover != GameData.BTallGrass.Id) continue;
                var possible = new Vector3(x + .5f, feet + half.Y + .04f, z + .5f);
                if (!InSwamp(possible) || !Loaded(x, feet, z) ||
                    Collision.IntersectsSolid(this, possible - half, possible + half)) continue;
                site = possible;
                found = true;
                if (water) { wet = true; break; }
            }
            if (wet) break;
        }
        return found;

        bool Loaded(int x, int y, int z) {
            for (int dx = -1; dx <= 1; dx += 2)
            for (int dz = -1; dz <= 1; dz += 2)
            for (int dy = 0; dy <= 1; dy++)
                if (TryGetChunk(Chunk.CoordOf(new(x + dx, y + dy, z + dz))) == null) return false;
            return true;
        }
    }

    internal void TryAwakenSwampGuardian(Player player, float sky, GameSession session) {
        if (SwampBossSpawned || sky >= .25f || IsRemoteClient || !InSwamp(player.Position)) return;
        var p = player.Position;
        float dx = p.X - (SpawnBlock.X + .5f), dz = p.Z - (SpawnBlock.Z + .5f);
        if (dx * dx + dz * dz <= 120 * 120) return;
        if (!FindGuardianSite(p, player.Forward, ritual: false, out var pos, out var wet)) return;
        SpawnMiniBoss(HostileType.SwampGuardian, pos);
        session.AddMessage(wet ? "Из тёмной воды поднимается Болотный страж!" : "Из зарослей выходит Болотный страж!");
    }

    internal string? UseSwampTotem(GameSession session, Player player, Vector3 origin, int slot) {
        if ((uint)slot >= 9 || player.Inventory.Slots[slot]?.Item.Definition != GameData.SwampTotemItem) return null;
        if (!InSwamp(origin)) return "Тотем Топей действует только в болотах Терры.";
        if (IsRemoteClient)
            return NetworkSink!.RequestSwampTotem((byte)slot) ? null : "Для призыва нужен обновлённый сервер.";
        if (HostileMobs.Any(m => m.Type == HostileType.SwampGuardian && m.Alive))
            return "Болотный страж уже пробудился.";
        if (!FindGuardianSite(origin, player.Forward, ritual: true, out var spot, out _))
            return "Нет места для стража. Выйди на открытый берег.";
        player.SelectedSlot = slot;
        if (!player.TryConsumeSelected(GameData.SwampTotemItem, 1, session)) return null;
        // A totem can summon again after a defeat, but never duplicate a living guardian.
        HostileMobs.Add(new HostileMob(HostileType.SwampGuardian, spot));
        SwampBossSpawned = true;
        SoundSystem.PlayThunder();
        SoundSystem.PlayCreeperHiss();
        SpawnCrit(spot, 40);
        return "Тотем Топей пробудил Болотного стража!";
    }
}
