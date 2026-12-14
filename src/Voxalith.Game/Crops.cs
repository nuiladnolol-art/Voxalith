using System.Numerics;
using Voxalith.Core;
using Voxalith.Core.World;

namespace Voxalith.Game;

internal enum CropKind { None, Wheat, Carrot, Potato }

internal static class Crops {
    internal const byte Ripe = 3;
    internal static CropKind KindOf(ushort id) =>
        id == GameData.BWheatCrop.Id ? CropKind.Wheat :
        id == GameData.BCarrotCrop.Id ? CropKind.Carrot :
        id == GameData.BPotatoCrop.Id ? CropKind.Potato : CropKind.None;

    internal static bool Ready(GameWorld world, Vec3i pos, in VoxelData voxel) =>
        voxel.SubGridLayerMask == Ripe && KindOf(voxel.TypeId) != CropKind.None &&
        world.GetVoxel(pos + Vec3i.Down).TypeId == GameData.BFarmland.Id;

    // И обычный сбор, и пересадка используют один бросок. Одно семя/клубень уходит в землю.
    internal static void Drop(GameWorld world, Vec3i pos, in VoxelData voxel, bool replant) {
        var crop = KindOf(voxel.TypeId);
        if (crop == CropKind.None || world.NetworkSink?.IsRemoteClient == true) return;
        bool mature = voxel.SubGridLayerMask >= Ripe;
        bool wheat = crop == CropKind.Wheat;
        if (mature && wheat) world.SpawnPickup(GameData.WheatItem.Id, 1, pos);
        int count = !mature ? 1 : wheat ? Random.Shared.Next(1, 4) : Random.Shared.Next(2, 5);
        if (replant) count--;
        if (count > 0) world.SpawnPickup(GameData.GetBlock(voxel.TypeId).DropItemId, count, pos);
    }

    internal static bool TryHarvest(GameWorld world, Vec3i pos, GameMode mode, bool emptyHand) {
        if (mode != GameMode.Survival || !emptyHand) return false;
        var crop = world.GetVoxel(pos);
        if (!Ready(world, pos, crop)) return false;
        if (world.NetworkSink is { IsRemoteClient: true } client) {
            client.RequestHarvest(pos, world.Dimension);
            return true; // Ни выдачи предметов, ни изменения блока без ответа сервера.
        }
        world.PlacePlacedBlock(pos, GameData.GetBlock(crop.TypeId), 0);
        Drop(world, pos, crop, replant: true);
        return true;
    }

    // Проверяем на основном потоке сервера по собственному миру, а не по клиентской стадии.
    internal static bool CanReach(GameWorld world, Vector3 eye, Vec3i pos) {
        var ray = new Vector3(pos.X + .5f, pos.Y + .5f, pos.Z + .5f) - eye;
        float distance = ray.Length();
        return distance > .001f && distance <= Player.Reach + .87f &&
               world.RaycastBlock(eye, ray / distance, Player.Reach, out var hit, out _, out _) && hit == pos;
    }
}
