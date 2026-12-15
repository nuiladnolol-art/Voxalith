using System.Runtime.InteropServices;
using System.Text;
using Voxalith.Core;

namespace Voxalith.Game;

internal sealed partial class TrailAtlas {
    // Optional trailer after the last v22/v23 world. Existing readers stop before this;
    // existing saves have no trailer. A bad chart must not make a good world unplayable.
    private static ReadOnlySpan<byte> Signature => "ATLS"u8;

    internal void Write(BinaryWriter writer) {
        writer.Write(Signature);
        writer.Write((byte)1);
        foreach (var sheet in _sheets) {
            writer.Write((byte)(sheet.Tracked + 1));
            foreach (var mark in sheet.Marks) {
                if (mark is not { } m) { writer.Write((byte)0); continue; }
                var bytes = Encoding.UTF8.GetBytes(m.Name);
                writer.Write((byte)bytes.Length);
                writer.Write(bytes);
                writer.Write(m.Block.X);
                writer.Write(m.Block.Y);
                writer.Write(m.Block.Z);
            }
        }
        writer.Write(_tiles.Count);
        foreach (var key in _recency) {
            writer.Write(key.X);
            writer.Write((byte)key.Y);
            writer.Write(key.Z);
            writer.Write(MemoryMarshal.AsBytes(_tiles[key].Cells.AsSpan()));
        }
    }

    internal static void Restore(BinaryReader reader, GameSession session) {
        try {
            int first = reader.BaseStream.ReadByte();
            if (first < 0) return;
            Require(first == Signature[0] && reader.ReadBytes(3).AsSpan().SequenceEqual(Signature[1..]));
            Require(reader.ReadByte() == 1);
            var atlas = new TrailAtlas();
            foreach (var sheet in atlas._sheets) {
                int tracked = reader.ReadByte() - 1;
                Require(tracked < TrailSheet.Slots);
                for (int i = 0; i < TrailSheet.Slots; ++i) {
                    int count = reader.ReadByte();
                    if (count == 0) continue;
                    Require(count <= TrailSheet.MaxName * 2);
                    var name = Encoding.UTF8.GetString(reader.ReadBytes(count));
                    Require(name.Length is > 0 and <= TrailSheet.MaxName && name.All(TrailSheet.Allowed));
                    var pos = new Vec3i(reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32());
                    sheet.Marks[i] = new(name, pos);
                }
                sheet.Track(tracked);
            }
            int total = reader.ReadInt32();
            Require(total is >= 0 and <= TileLimit);
            for (int i = 0; i < total; ++i) {
                var key = new Vec3i(reader.ReadInt32(), reader.ReadByte(), reader.ReadInt32());
                Require(key.Y < atlas._sheets.Length && !atlas._tiles.ContainsKey(key));
                var tile = atlas.AddTile(key);
                reader.BaseStream.ReadExactly(MemoryMarshal.AsBytes(tile.Cells.AsSpan()));
                foreach (var cell in tile.Cells) Require(Surface(cell) <= Land.Gateway);
            }
            session.Atlas = atlas;
        } catch (Exception ex) when (ex is IOException or InvalidDataException) {
            session.AddMessage("Не удалось прочитать атлас. Мир загружен без карты.");
            Console.WriteLine($"[Atlas] {ex.Message}");
        }
    }

    private static void Require(bool valid) {
        if (!valid) throw new InvalidDataException("Неверные данные атласа");
    }
}
