using System.Numerics;
using Voxalith.Core;

namespace Voxalith.Game;

internal static partial class SmokeTest {
    private static void TestFieldcraft() {
        var models = Enum.GetValues<AnimalType>().Select(Bestiary.Animal)
            .Concat(Enum.GetValues<HostileType>().Distinct().Select(Bestiary.Hostile))
            .Append(Bestiary.Tide).Append(Bestiary.Eclipse).Append(Bestiary.Crystal).ToArray();
        Check(models.Length == 17 && models.Distinct().Count() == 17, "16 моделей существ и отдельный кристалл");
        foreach (var model in models) {
            int count = model.Parts.Sum(p => p.Faces.Length);
            bool valid = count is > 0 and <= 400;
            foreach (var velocity in new[] { Vector3.Zero, Vector3.UnitY * 5, -Vector3.UnitZ * 2 }) {
                var pose = new CreaturePose(Vector3.Zero, Vector3.One, velocity, Vector2.Zero, .62f, 3,
                                            eightLegged: model == Bestiary.Hostile(HostileType.Arachnid));
                var head = Matrix4x4.Identity;
                foreach (var part in model.Parts) {
                    var m = pose.Transform(part, head);
                    if (part.Joint == Joint.Head) head = m;
                    var transform = m * pose.Root;
                    foreach (var face in part.Faces) {
                        bool Inside(Vector3 v) {
                            var p = Vector3.Abs(Vector3.Transform(v, transform));
                            return p.X <= 1.18f && p.Y <= 1.18f && p.Z <= 1.18f;
                        }
                        valid &= Inside(face.A) && Inside(face.B) && Inside(face.C) && Inside(face.D)
                            && Vector3.Cross(face.B - face.A, face.C - face.A).LengthSquared() > 1e-9f;
                    }
                }
            }
            Check(valid, $"{model.Name}: {count} граней; габариты, покой, вертикальный прыжок и шаг");
        }

        var idle = new CreaturePose(Vector3.Zero, Vector3.One, Vector3.Zero, Vector2.Zero, .35f, 2);
        var walk = new CreaturePose(Vector3.Zero, Vector3.One, Vector3.UnitZ * 2, Vector2.Zero, .35f, 2);
        var leg = Bestiary.Animal(AnimalType.Cow).Parts.First(p => p.Joint == Joint.FrontL);
        Check(idle.Transform(leg, Matrix4x4.Identity) != walk.Transform(leg, Matrix4x4.Identity),
              "смена фазы шага двигает сустав, а не только корпус");

        using var world = new GameWorld(555);
        var pos = new Vec3i(1, 126, 1);
        var soil = pos + Vec3i.Down;
        foreach (var block in new[] { GameData.BWheatCrop, GameData.BCarrotCrop, GameData.BPotatoCrop }) {
            var kind = Crops.KindOf(block.Id);
            for (byte stage = 0; stage <= Crops.Ripe; ++stage) {
                var faces = CropModels.Get(kind, stage, -17, 27);
                bool InCell(Vector3 v) => v.X is > 0 and < 1 && v.Y is >= 0 and < 1 && v.Z is > 0 and < 1;
                Check(faces.Length is > 0 and <= 128 && faces.All(f =>
                      InCell(f.A) && InCell(f.B) && InCell(f.C) && InCell(f.D) &&
                      MathF.Abs(f.Normal.Length() - 1) < 1e-5f && f.Uv.X is > 0 and < 1 && f.Uv.Y is > 0 and < 1),
                      $"{kind} {stage}: геометрия внутри ячейки, UV и нормали");
            }
            world.Pickups.Clear();
            world.PlacePlacedBlock(soil, GameData.BFarmland);
            world.PlacePlacedBlock(pos, block, 2);
            bool Harvest() => Crops.TryHarvest(world, pos, GameMode.Survival, true);
            Check(!Harvest() && world.Pickups.Count == 0, $"{kind}: незрелое растение не сорвано");
            world.PlacePlacedBlock(pos, block, Crops.Ripe);
            Check(!Crops.TryHarvest(world, pos, GameMode.Creative, true)
                  && !Crops.TryHarvest(world, pos, GameMode.Survival, false), $"{kind}: только выживание и пустая рука");
            Check(Harvest() && !Harvest() && world.GetVoxel(pos).TypeId == block.Id &&
                  world.GetVoxel(pos).SubGridLayerMask == 0, $"{kind}: одна пересадка, повтор без дропа");
            int seeds = world.Pickups.Where(p => p.Item.Definition.Id == block.DropItemId).Sum(p => p.Quantity);
            Check(kind == CropKind.Wheat ? seeds is >= 0 and <= 2 &&
                  world.Pickups.Single(p => p.Item.Definition.Id == GameData.WheatItem.Id).Quantity == 1 :
                  seeds is >= 1 and <= 3, $"{kind}: одно семя/клубень осталось в земле");
            world.PlacePlacedBlock(soil, GameData.BDirt);
            world.PlacePlacedBlock(pos, block, Crops.Ripe);
            Check(!Harvest(), $"{kind}: без грядки пересадка невозможна");
        }

        var eye = new Vector3(1.5f, 126.55f, 4.5f);
        Check(Crops.CanReach(world, eye, pos) && !Crops.CanReach(world, eye + Vector3.UnitZ * 4, pos),
              "сервер сверяет расстояние для сбора");
        world.PlacePlacedBlock(new Vec3i(1, 126, 3), GameData.BStone);
        Check(!Crops.CanReach(world, eye, pos), "нельзя получить урожай сквозь стену");
    }
}
