using System.Numerics;
using Raylib_cs;

namespace Voxalith.Game;

// Модели грядок используют те же исходники .rig, но полностью запекаются в меш чанка.
// Один непрозрачный тайл палитры, UV в центре пикселя. Дополнительных draw calls нет.
internal static class CropModels {
    internal readonly record struct Surface(Vector3 A, Vector3 B, Vector3 C, Vector3 D,
                                             Vector3 Normal, Vector2 Uv, bool Detail);

    private static readonly Dictionary<Color, Vector2> Palette = new();
    private static readonly Surface[][] Variants = Build();

    internal static Surface[] Get(CropKind crop, byte stage, int x, int z) {
        uint seed = unchecked((uint)x * 73856093 ^ (uint)z * 19349663);
        int turn = (int)((seed ^ seed >> 11) & 3);
        return Variants[((int)crop - 1) * 16 + Math.Min((int)stage, 3) * 4 + turn];
    }

    internal static Vector2 Swatch(Color color) {
        if (Palette.TryGetValue(color, out var uv)) return uv;
        int index = Palette.Count;
        int px = TextureAtlas.TilePx;
        if (index >= px * px) throw new InvalidDataException("Crop palette overflow");
        int tile = TextureAtlas.TCropPalette;
        uv = new Vector2((tile % TextureAtlas.Cols * px + index % px + .5f) / TextureAtlas.AtlasW,
                         (tile / TextureAtlas.Cols * px + index / px + .5f) / TextureAtlas.AtlasH);
        Palette.Add(color, uv);
        return uv;
    }

    internal static void PaintPalette(ref Image image) {
        PlacedTorch.PreparePalette();
        foreach (var (color, uv) in Palette)
            Raylib.ImageDrawPixel(ref image, (int)(uv.X * TextureAtlas.AtlasW), (int)(uv.Y * TextureAtlas.AtlasH), color);
    }

    internal enum Decor { None, Grass, Plains, Oats, Reeds, Poppy, Sundrop, Sapling, Flame, Rail, Plate, Web }

    internal static Decor Decoration(ushort id, byte tile) =>
        id == GameData.BTallGrass.Id ? tile switch {
            TextureAtlas.TTallGrassPlains => Decor.Plains,
            TextureAtlas.TTallGrassSavanna => Decor.Oats,
            TextureAtlas.TTallGrassSwamp => Decor.Reeds,
            _ => Decor.Grass
        } : id == GameData.BRedFlower.Id ? Decor.Poppy :
            id == GameData.BYellowFlower.Id ? Decor.Sundrop :
            id == GameData.BSapling.Id ? Decor.Sapling :
            id == GameData.BFire.Id ? Decor.Flame :
            id == GameData.BRail.Id ? Decor.Rail :
            id == GameData.BPressurePlate.Id ? Decor.Plate :
            id == GameData.BWeb.Id ? Decor.Web : Decor.None;

    private static readonly Surface[][] Small = Variants.Select(group =>
        group.Where(face => !face.Detail).ToArray()).ToArray();

    internal static Surface[] Get(Decor decor, int x, int z, bool fast) {
        // Rail direction must stay continuous across the chunk boundary.
        uint hash = unchecked((uint)x * 73856093 ^ (uint)z * 19349663);
        int turn = decor == Decor.Rail ? 0 : (int)((hash ^ hash >> 11) & 3);
        return (fast ? Small : Variants)[(12 + (int)decor - 1) * 4 + turn];
    }

    private static Surface[][] Build() {
        var variants = new List<Surface[]>();
        foreach (var name in new[] { "Wheat", "Carrot", "Potato" })
            for (int stage = 0; stage < 4; stage++) Bake(name + stage);
        foreach (var decor in Enum.GetValues<Decor>())
            if (decor != Decor.None) Bake(decor.ToString());
        return variants.ToArray();

        void Bake(string name) {
            var model = VoxelModel.Load(name, bakedLighting: false);
            for (int turn = 0; turn < 4; turn++) {
                var transform = Matrix4x4.CreateRotationY(turn * MathF.PI * .5f)
                              * Matrix4x4.CreateScale(1f / 16)
                              * Matrix4x4.CreateTranslation(.5f, 0, .5f);
                // Основание наклонных листьев углублено в землю. Не даём шейдеру ветра
                // принять вершины на долю пикселя ниже нуля за макушку соседнего блока.
                Vector3 Map(Vector3 p) => Vector3.Max(Vector3.Zero, Vector3.Transform(p, transform));
                var surfaces = new List<Surface>();
                foreach (var part in model.Parts) {
                    foreach (var face in part.Faces) {
                        var a = Map(face.A);
                        var b = Map(face.B);
                        var c = Map(face.C);
                        var normal = Vector3.Normalize(Vector3.Cross(b - a, c - a));
                        surfaces.Add(new(a, b, c, Map(face.D), normal, Swatch(face.Tint), face.Detail));
                    }
                }
                variants.Add(surfaces.ToArray());
            }
        }
    }
}
