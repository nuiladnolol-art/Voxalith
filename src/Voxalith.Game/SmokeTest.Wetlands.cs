using System.Numerics;
using Voxalith.Core;
using Voxalith.Core.Inventory;
using Voxalith.Core.World;

namespace Voxalith.Game;

internal static partial class SmokeTest {
    private static void TestWetlands() {
        Console.WriteLine("[Топи] Чанки, рельеф, атлас, старые миры и страж");
        foreach (var (seed, cx, cz) in new[] { (12345, -70, -35), (357, 45, -1), (80, -8, 63), (92, 80, 0) })
            TestWetlandRegion(seed, cx, cz);

        // Stable signatures of complete chunks produced before the generator change.
        var cc = new Vec3i(-70, 1, -35);
        var legacy = new WorldGenerator(12345, TerrainRevision.Classic);
        var classic = new Chunk(cc);
        legacy.GenerateChunk(classic);
        Check(ChunkSignature(classic) == 0x661494EF0DE99DC4UL && legacy.SurfaceHeight(-2223, -1106) == 41,
              "v22: исходная высота и каждый тип/маска блока на месте");
        var savanna = new Chunk(new(-5, 1, -78));
        new WorldGenerator(215).GenerateChunk(savanna);
        Check(ChunkSignature(savanna) == 0x5CAF08F3106BF236UL, "контрольный чанк саванны не изменился");
        Check(new WorldGenerator(1).GetBiome(-2182, 42, -580) == BiomeType.Forest,
              "на горном склоне лес, а не сухое болото");

        using var s = NewSession(12345);
        var w = s.World;
        var p = s.Player;
        p.Position = new(-2222.5f, 35.95f, -1105.5f);
        w.EnsureLoadedAroundSync(p.Position, 1);
        w.TryAwakenSwampGuardian(p, 0, s);
        Check(!w.SwampBossSpawned, "защищена окрестность настоящего спавна, не (0,0)");
        w.SpawnBlock = new(-2500, 42, -1106);
        w.TryAwakenSwampGuardian(p, .8f, s);
        Check(!w.SwampBossSpawned, "днём страж не просыпается");
        w.TryAwakenSwampGuardian(p, 0f, s);
        w.TryAwakenSwampGuardian(p, 0f, s);
        var guardian = w.HostileMobs.SingleOrDefault(m => m.Type == HostileType.SwampGuardian);
        var half = HostileMob.GetHalfSize(HostileType.SwampGuardian);
        Check(w.SwampBossSpawned && guardian != null && w.InSwamp(guardian.Position) &&
              !Collision.IntersectsSolid(w, guardian.Position - half, guardian.Position + half) &&
              w.GetVoxel(TrailAtlas.BlockAt(guardian.Position - Vector3.UnitY * half.Y)).TypeId == GameData.BWater.Id,
              "ночью единственный страж появляется в настоящей воде, без пересечений");
        w.HostileMobs.Clear();
        p.Inventory.Clear();
        p.Inventory.InsertAt(0, new ItemEntry(GameData.NewItem(GameData.SwampTotemItem), 2));
        w.UseSwampTotem(s, p, p.Position - 18 * Vector3.UnitY, 0);
        Check(p.SelectedEntry?.Quantity == 2 && w.HostileMobs.Count == 0, "под землёй нет места для призыва, тотем остаётся");
        w.UseSwampTotem(s, p, p.Position, 0);
        w.UseSwampTotem(s, p, p.Position, 0);
        Check(p.SelectedEntry?.Quantity == 1 && w.HostileMobs.Count == 1, "тотем повторяет вызов только после гибели стража");
        TestClassicWetlandSave();
    }

    private static ulong ChunkSignature(Chunk chunk) {
        ulong hash = 14695981039346656037UL;
        for (int i = 0; i < Chunk.VoxelCount; i++) {
            ref var v = ref chunk.Get(i);
            hash = unchecked((hash ^ (v.TypeId | ((ulong)v.SubGridLayerMask << 16))) * 1099511628211UL);
        }
        return hash;
    }

    private static void TestWetlandRegion(int seed, int cx, int cz) {
        using var world = new GameWorld(seed);
        var g = world.Generator;
        var map = new TrailAtlas();
        var center = new Vector3(cx * 32 + 16, 36, cz * 32 + 16);
        for (int i = cx - 1; i <= cx + 1; ++i)
        for (int j = cz - 1; j <= cz + 1; ++j)
        for (int y = 2; y >= 0; --y) world.GetOrCreateChunk(new(i, y, j));
        for (int i = 0; i < 25; ++i) map.Survey(world, center);

        int swamp = 0, water = 0, reeds = 0, trees = 0, mismatches = 0, visible = 0, bad = 0, maxStep = 0;
        const int sea = WorldGenerator.SeaLevel;
        for (int i = cx - 1; i <= cx + 1; ++i)
        for (int j = cz - 1; j <= cz + 1; ++j) {
            var top = world.TryGetChunk(new(i, 1, j))!.Chunk;
            var sub = world.TryGetChunk(new(i, 0, j))!.Chunk;
            for (int x = 0; x < 32; ++x)
            for (int z = 0; z < 32; ++z) {
                int wx = i * 32 + x, wz = j * 32 + z;
                if (g.GetBiome(wx, 42, wz) != BiomeType.Swamp) continue;
                ++swamp;
                int h = g.SurfaceHeight(wx, wz);
                if (h < sea - 3 || h > sea + 2) { ++bad; continue; }
                ushort At(int y) => (y < 32 ? sub : top).Get(x, y & 31, z).TypeId;
                maxStep = Math.Max(maxStep, Math.Abs(g.SurfaceHeight(wx + 1, wz) - h));
                maxStep = Math.Max(maxStep, Math.Abs(g.SurfaceHeight(wx, wz + 1) - h));
                if (At(sea) == GameData.BWater.Id) {
                    ++water;
                    if (h >= sea || At(h) != GameData.BDirt.Id || At(sea + 1) == GameData.BWater.Id) ++bad;
                    for (int k = h + 1; k <= sea; ++k) if (At(k) != GameData.BWater.Id) ++bad;
                } else if (h < sea) ++bad;
                if (At(h + 1) == GameData.BLog.Id) ++trees;
                if (At(h + 1) == GameData.BTallGrass.Id) {
                    if (At(h) != GameData.BGrass.Id) ++bad;
                    ++reeds;
                }

                ushort cell = map.Read(Dimension.Terra, wx, wz);
                if (cell == 0) continue; // corners outside the 64-block survey circle
                int y = 63;
                while (y > h && (At(y) == 0 || At(y) == GameData.BTallGrass.Id)) --y;
                ushort id = At(y);
                Land kind = id == GameData.BWater.Id ? (y - h >= 3 ? Land.Water : Land.Shallows)
                    : id == GameData.BLeaves.Id ? Land.Trees : id == GameData.BGrass.Id ? Land.Grass
                    : id == GameData.BDirt.Id ? Land.Earth : id == GameData.BLog.Id ? Land.Timber : Land.Unknown;
                if (kind == Land.Water || kind == Land.Shallows) ++visible;
                if (kind != TrailAtlas.Surface(cell) || y != TrailAtlas.Height(cell)) ++mismatches;
            }
        }
        Check(swamp > 2000 && water > swamp / 4 && water < swamp * .65 && reeds > 50 && trees > 5 &&
              bad == 0 && maxStep <= 2,
              $"сид {seed}: вода {water}/{swamp}, камыши {reeds}, стволы {trees}, перепад ≤{maxStep}, нарушений {bad}");
        Check(visible > 500 && mismatches == 0,
              $"сид {seed}: карта совпадает с верхними блоками, видимая вода {visible}, расхождений {mismatches}");
    }

    private static void TestClassicWetlandSave() {
        var dir = Directory.CreateTempSubdirectory("vox-marsh-").FullName;
        var file = Path.Combine(dir, "classic.dat");
        try {
            using var old = GameSession.NewGame(12345, headless: true, TerrainRevision.Classic);
            var block = new Vec3i(-2223, 42, -1106);
            old.World.SetBlock(block, GameData.BPlanks.Id);
            old.Atlas.Sheet(Dimension.Terra).Pin(block, "Изба");
            old.SaveTo(file);
            using var loaded = SaveSystem.Load(file, headless: true);
            var original = loaded.World.GetOrCreateChunk(Chunk.CoordOf(block));
            var signature = ChunkSignature(original.Chunk);
            loaded.World.EnsureLoadedAroundSync(new(-2223, 42, -1106), 1);
            Check(loaded.World.Generator.Revision == TerrainRevision.Classic &&
                  loaded.GetWorld(Dimension.Infernum).Generator.Revision == TerrainRevision.Classic &&
                  loaded.World.GetVoxel(block).TypeId == GameData.BPlanks.Id &&
                  loaded.Atlas.Sheet(Dimension.Terra).Target?.Name == "Изба" &&
                  signature == ChunkSignature(loaded.World.GetOrCreateChunk(Chunk.CoordOf(block)).Chunk),
                  "v22: изменение, метка и исходный чанк пережили соседнюю генерацию");
            loaded.SaveTo(file);
            using var again = SaveSystem.Load(file, headless: true);
            Check(again.World.Generator.SurfaceHeight(block.X, block.Z) == 41 &&
                  again.World.Generator.Revision == TerrainRevision.Classic &&
                  again.World.GetVoxel(block).TypeId == GameData.BPlanks.Id,
                  "повторное сохранение старого мира не включает новые болота");
            TestClassicLan(loaded);
        } finally {
            if (File.Exists(file)) File.Delete(file);
            if (File.Exists(file + ".bak")) File.Delete(file + ".bak");
            Directory.Delete(dir);
        }
    }

    private static void TestClassicLan(GameSession host) {
        string name = "Bog" + Guid.NewGuid().ToString("N")[..12];
        try {
            var server = GameServer.Start(host, port: 0);
            var client = GameClient.ConnectAsync("127.0.0.1", server.Port, name).GetAwaiter().GetResult();
            bool Pump(Func<bool> ready) {
                var t = System.Diagnostics.Stopwatch.StartNew();
                while (!ready() && t.Elapsed.TotalSeconds < 4) {
                    server.Update(Dt);
                    client.UpdateRemotePlayers(Dt);
                    Thread.Sleep(10);
                }
                return ready();
            }
            bool joined = Pump(() => client.HasReceivedWelcome);
            Check(joined && client.ReceivedTerrain == TerrainRevision.Classic && client.ReceivedSeed == host.MasterSeed,
                  "LAN: гостю старого мира передан классический генератор");
            if (!joined) return;
            using var guest = GameSession.NewGame(client.ReceivedSeed, true, client.ReceivedTerrain);
            client.BindSession(guest);
            var member = server.Clients.Single();
            member.Position = member.TargetPosition = member.PlayerData.Position = new(-2222.5f, 42.95f, -1105.5f);
            member.PlayerData.Inventory.InsertAt(0, new ItemEntry(GameData.NewItem(GameData.SwampTotemItem), 2));
            var sink = guest.World.NetworkSink!;
            sink.RequestSwampTotem(0);
            sink.RequestSwampTotem(0);
            bool synced = Pump(() => guest.Player.Inventory.Slots[0]?.Quantity == 1 &&
                guest.World.GetVoxel(new(-2223, 42, -1106)).TypeId == GameData.BPlanks.Id);
            Check(synced && member.PlayerData.Inventory.Slots[0]?.Quantity == 1 &&
                  host.World.HostileMobs.Count(m => m.Type == HostileType.SwampGuardian) == 1,
                  "LAN: сохранённый блок дошёл, два вызова дали одного стража за один тотем");
        } finally {
            GameClient.Disconnect();
            GameServer.Stop();
            var file = SaveSystem.GetPlayerDataPath(name);
            if (File.Exists(file)) File.Delete(file);
        }
    }
}
