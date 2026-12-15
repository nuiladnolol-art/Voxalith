using System.Numerics;
using Voxalith.Core;
using Voxalith.Core.World;

namespace Voxalith.Game;

// A chart is a local memory of visited places. No inventory, ores, mobs or remote players.
internal enum Land : byte {
    Unknown, Grass, Trees, Sand, Water, Shallows, Rock, Earth, Timber, Crops,
    Lava, Cinder, Astral, Obsidian, Void, Glass, Gateway
}

internal readonly record struct Landmark(string Name, Vec3i Block) {
    internal Vector2 Center => new(Block.X + .5f, Block.Z + .5f);
    internal float Distance(Vector3 p) => Vector2.Distance(Center, new(p.X, p.Z));

    // Match the renderer's actual view, including F5 front camera. North is -Z.
    internal Vector2 Bearing(Vector3 position, Vector3 look) {
        Vector2 delta = Center - new Vector2(position.X, position.Z);
        Vector2 d = new(-look.Z * delta.X + look.X * delta.Y, -look.X * delta.X - look.Z * delta.Y);
        return d.LengthSquared() < .000001f ? default : Vector2.Normalize(d);
    }
}

internal sealed class TrailSheet {
    internal const int Home = 0, Death = 1, Gate = 2, FirstPin = 3, Slots = FirstPin + 4, MaxName = 16;
    internal readonly Landmark?[] Marks = new Landmark?[Slots];
    internal int Tracked { get; private set; } = -1;
    internal Landmark? Target => Tracked < 0 ? null : Marks[Tracked];
    internal int FreePin => Array.IndexOf(Marks, null, FirstPin);
    internal static bool Allowed(char c) =>
        c is >= 'а' and <= 'я' or >= 'А' and <= 'Я' or 'ё' or 'Ё' or >= 'a' and <= 'z' or >= 'A' and <= 'Z'
          or >= '0' and <= '9' or ' ' or '-' or '_' or '.' or '!' or '?';

    internal void Track(int slot) => Tracked = (uint)slot < Slots && Marks[slot] != null ? slot : -1;

    internal bool Pin(Vec3i at, string name) {
        int i = FreePin;
        if (i < 0) return false;
        name = name.Trim();
        if (name.Length > MaxName || !name.All(Allowed)) return false;
        Marks[i] = new(name.Length == 0 ? $"Метка {i - FirstPin + 1}" : name, at);
        Track(i);
        return true;
    }

    internal void Remove(int slot) {
        if (slot < FirstPin || slot >= Slots) return;
        Marks[slot] = null;
        if (Tracked == slot) Track(-1);
    }
}

internal sealed partial class TrailAtlas {
    internal const int Radius = 64;
    private const int TileLimit = 8192; // <=16 MiB raw tiles, shared by all four dimensions.
    private readonly TrailSheet[] _sheets = [new(), new(), new(), new()];
    private readonly Dictionary<Vec3i, Tile> _tiles = new();
    private readonly LinkedList<Vec3i> _recency = new();
    private readonly Chunk?[] _column = new Chunk?[8];
    private int _scan;
    internal int Revision { get; private set; }
    internal int TileCount => _tiles.Count;
    internal TrailSheet Sheet(Dimension dim) => _sheets[(int)dim];

    private sealed class Tile(LinkedListNode<Vec3i> node) {
        internal readonly LinkedListNode<Vec3i> Node = node;
        internal readonly ushort[] Cells = new ushort[Chunk.SizeX * Chunk.SizeZ];
        internal readonly int[] Versions = new int[8];
        internal Vec3i? LastSample;
    }

    internal static Vec3i BlockAt(Vector3 pos) =>
        new((int)MathF.Floor(pos.X), (int)MathF.Floor(pos.Y), (int)MathF.Floor(pos.Z));

    internal void Died(Dimension dim, Vector3 at, bool recoverItems) {
        var sheet = Sheet(dim);
        sheet.Marks[TrailSheet.Death] = new("Место гибели", BlockAt(at));
        if (recoverItems) sheet.Track(TrailSheet.Death);
    }

    internal void Passage(Dimension dim, Vector3 at) =>
        Sheet(dim).Marks[TrailSheet.Gate] = new("Переход", BlockAt(at));

    private Tile AddTile(Vec3i key) {
        if (_tiles.Count == TileLimit) {
            _tiles.Remove(_recency.First!.Value);
            _recency.RemoveFirst();
            ++Revision;
        }
        var tile = new Tile(_recency.AddLast(key));
        _tiles.Add(key, tile);
        return tile;
    }

    internal ushort[]? Cells(Dimension dim, int cx, int cz) =>
        _tiles.TryGetValue(new(cx, (int)dim, cz), out var tile) ? tile.Cells : null;
    internal ushort Read(Dimension dim, int x, int z) =>
        Cells(dim, x >> 5, z >> 5)?[(z & 31) * 32 + (x & 31)] ?? 0;
    internal static Land Surface(ushort cell) => (Land)(cell >> 8);
    internal static int Height(ushort cell) => cell & 255;

    // One 32×32 tile per call, nearest ring first. Neither opening nor panning creates chunks.
    private static readonly (int X, int Z)[] Offsets =
        (from x in Enumerable.Range(-2, 5) from z in Enumerable.Range(-2, 5)
         orderby x*x + z*z select (x, z)).ToArray();

    internal void Survey(GameWorld world, Vector3 pos) {
        var dim = world.Dimension;
        var sheet = Sheet(dim);
        var p = BlockAt(pos);
        if (dim == Dimension.Terra) sheet.Marks[TrailSheet.Home] = new("Возрождение", world.SpawnBlock);
        else sheet.Marks[TrailSheet.Home] ??= new("Первый вход", p);
        var (dx, dz) = Offsets[_scan];
        _scan = (_scan + 1) % Offsets.Length;
        int cx = (p.X >> 5) + dx, cz = (p.Z >> 5) + dz;
        // The Infernum has a sealed bedrock roof. Chart the last level walked.
        int ceiling = dim == Dimension.Infernum ? Math.Clamp(p.Y, 0, 123) : 255;
        var key = new Vec3i(cx, (int)dim, cz);
        var sample = new Vec3i(p.X, ceiling, p.Z);
        _tiles.TryGetValue(key, out var tile);
        bool unchanged = tile?.LastSample == sample;
        for (int y = 0; y < _column.Length; ++y) {
            var chunk = _column[y] = world.TryGetChunk(new(cx, y, cz))?.Chunk;
            if (chunk == null && y <= Math.Min(2, ceiling >> 5)) return;
            if (unchanged && tile!.Versions[y] != (chunk?.Version ?? -1)) unchanged = false;
        }
        if (unchanged) return;

        int x0 = cx << 5, z0 = cz << 5;
        int nearX = Math.Clamp(p.X - x0, 0, 31) + x0 - p.X;
        int nearZ = Math.Clamp(p.Z - z0, 0, 31) + z0 - p.Z;
        if (nearX * nearX + nearZ * nearZ > Radius * Radius) return;
        if (tile == null) tile = AddTile(key);
        else {
            _recency.Remove(tile.Node);
            _recency.AddLast(tile.Node);
        }
        tile.LastSample = sample;
        for (int i = 0; i < _column.Length; ++i) tile.Versions[i] = _column[i]?.Version ?? -1;
        bool changed = false;
        for (int z = 0; z < 32; ++z)
        for (int x = 0; x < 32; ++x) {
            int rx = x0 + x - p.X, rz = z0 + z - p.Z;
            if (rx * rx + rz * rz > Radius * Radius) continue;
            ushort cell = Sample(x, z, ceiling);
            int index = z * 32 + x;
            if (cell == tile.Cells[index]) continue;
            tile.Cells[index] = cell;
            changed = true;
        }
        if (changed) ++Revision;
    }

    private ushort Sample(int x, int z, int ceiling) {
        int offset = Chunk.Index(x, 0, z), waterTop = -1;
        for (int level = ceiling >> 5; level >= 0; --level) {
            if (_column[level] is not { Version: > 0 } chunk) continue;
            for (int i = Math.Min(31, ceiling - (level << 5)); i >= 0; --i) {
                ref var block = ref chunk.Get(offset + i);
                ushort id = block.TypeId;
                if (id == 0) continue;
                int height = (level << 5) + i;
                if (id == GameData.BWater.Id) {
                    if (waterTop < 0) waterTop = height;
                    if (waterTop - height >= 2) return Pack(Land.Water, waterTop);
                    continue;
                }
                if (waterTop >= 0) return Pack(Land.Shallows, waterTop);
                if (id == GameData.BLeaves.Id) return Pack(Land.Trees, height);
                if (id == GameData.BLava.Id) return Pack(Land.Lava, height);
                if (id == GameData.BNetherPortal.Id || id == GameData.BEndPortal.Id) return Pack(Land.Gateway, height);
                if (!block.IsSolid) continue;
                return Pack(Kind(id), height);
            }
        }
        return waterTop < 0 ? Pack(Land.Void, 0) : Pack(Land.Shallows, waterTop);
    }

    private static ushort Pack(Land kind, int y) => (ushort)(((int)kind << 8) | y);
    private static Land Kind(ushort id) {
        if (id == GameData.BGrass.Id) return Land.Grass;
        if (id == GameData.BSand.Id || id == GameData.BChiseledSandstone.Id) return Land.Sand;
        if (id == GameData.BDirt.Id) return Land.Earth;
        if (id == GameData.BFarmland.Id) return Land.Crops;
        if (id == GameData.BLog.Id || id == GameData.BPlanks.Id || id == GameData.BWoodSlab.Id) return Land.Timber;
        if (id == GameData.BGlass.Id) return Land.Glass;
        if (id == GameData.BEndStone.Id) return Land.Astral;
        if (id == GameData.BObsidian.Id || id == GameData.BObsidianPillar.Id || id == GameData.BBedrock.Id) return Land.Obsidian;
        if (id == GameData.BNetherrack.Id || id == GameData.BNetherBrick.Id ||
            id == GameData.BNetherQuartzOre.Id || id == GameData.BSoulSand.Id) return Land.Cinder;
        return Land.Rock;
    }
}
