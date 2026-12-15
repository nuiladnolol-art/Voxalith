using System.Numerics;
using Raylib_cs;

namespace Voxalith.Game;

// Cache just the visible crop. At the widest zoom one texel can cover several blocks;
// completely unseen tiles cost one lookup, not one lookup per pixel.
internal sealed class AtlasRaster : IDisposable {
    private Texture2D _texture;
    private Color[] _pixels = [];
    private (Dimension Dimension, int X, int Z, int Step, int Revision) _last;
    private static readonly Color[] Palette = [
        Color.Blank, new(139, 178, 100, 255), new(47, 116, 89, 255), new(233, 199, 131, 255),
        new(40, 112, 161, 255), new(73, 164, 178, 255), new(145, 147, 145, 255),
        new(168, 120, 80, 255), new(175, 94, 57, 255), new(223, 156, 58, 255),
        new(250, 112, 43, 255), new(149, 73, 72, 255), new(219, 201, 147, 255),
        new(94, 80, 126, 255), new(43, 37, 66, 255), new(159, 225, 231, 255), new(208, 107, 247, 255)
    ];

    private readonly int[] _counts = new int[Palette.Length];
    internal readonly Land[] Legend = new Land[6];
    internal static Color Swatch(Land kind) => Palette[(int)kind];

    private static Color Shade(ushort cell, ushort west, ushort north, int x, int z) {
        var land = TrailAtlas.Surface(cell);
        var baseColor = Palette[(int)land];
        int y = TrailAtlas.Height(cell);
        int dw = west == 0 ? 0 : y - TrailAtlas.Height(west);
        int dn = north == 0 ? 0 : y - TrailAtlas.Height(north);
        uint hash = unchecked((uint)(x * 73856093 ^ z * 19349663));
        hash ^= hash >> 13;
        int tint = (int)(hash % 11) - 5;
        if (land is Land.Shallows or Land.Water) {
            // A pale edge along the shoreline distinguishes beach from open water.
            bool shore = IsBank(west) || IsBank(north);
            tint += shore ? 36 : (hash % 29 == 0 ? 12 : 0);
        } else if (land != Land.Void) {
            tint += Math.Clamp(dw * 12 + dn * 17, -37, 30);
            if (land is Land.Grass or Land.Trees) tint += Math.Clamp(y - 43, -9, 20);
            if (land == Land.Crops && (z & 1) == 0) tint += 20;
        }
        return new(Math.Clamp(baseColor.R + tint, 0, 255), Math.Clamp(baseColor.G + tint, 0, 255),
                   Math.Clamp(baseColor.B + tint, 0, 255), 255);
    }

    private static bool IsBank(ushort cell) =>
        TrailAtlas.Surface(cell) is not (Land.Water or Land.Shallows or Land.Unknown);

    internal static void Paint(TrailAtlas atlas, Dimension dimension, int x0, int z0,
                               int width, int height, int step, Color[] pixels, int[]? counts = null) {
        Array.Clear(pixels);
        if (counts != null) Array.Clear(counts);
        int right = x0 + width * step, bottom = z0 + height * step;
        for (int tz = z0 >> 5; tz <= (bottom - 1) >> 5; ++tz)
        for (int tx = x0 >> 5; tx <= (right - 1) >> 5; ++tx) {
            if (atlas.Cells(dimension, tx, tz) is not { } cells) continue;
            int xe = Math.Min(right, (tx + 1) << 5), ze = Math.Min(bottom, (tz + 1) << 5);
            var west = atlas.Cells(dimension, tx - 1, tz);
            var north = atlas.Cells(dimension, tx, tz - 1);
            for (int z = Math.Max(z0, tz << 5); z < ze; z += step) {
                int row = (z - z0) / step * width;
                for (int x = Math.Max(x0, tx << 5); x < xe; x += step) {
                    int i = (z & 31) * 32 + (x & 31);
                    var cell = cells[i];
                    if (cell == 0) continue;
                    if (counts != null) ++counts[cell >> 8];
                    ushort w = (x & 31) != 0 ? cells[i-1] : west?[i+31] ?? 0;
                    ushort n = (z & 31) != 0 ? cells[i-32] : north?[i+992] ?? 0;
                    pixels[row + (x - x0) / step] = Shade(cell, w, n, x, z);
                }
            }
        }
    }

    internal void Invalidate() => _last = default;

    internal void Draw(TrailAtlas atlas, Dimension dim, Vector2 center, float zoom, Rectangle view) {
        int step = Math.Max(1, (int)(1f / zoom));
        float tw = view.Width / (step * zoom), th = view.Height / (step * zoom);
        int w = (int)MathF.Ceiling(tw) + 2, h = (int)MathF.Ceiling(th) + 2;
        float lx = center.X / step - tw / 2, lz = center.Y / step - th / 2;
        int left = (int)MathF.Floor(lx), top = (int)MathF.Floor(lz);
        if (_texture.Width != w || _texture.Height != h) {
            Dispose();
            var image = Raylib.GenImageColor(w, h, Color.Blank);
            _texture = Raylib.LoadTextureFromImage(image);
            Raylib.UnloadImage(image);
            Raylib.SetTextureFilter(_texture, TextureFilter.Point);
            _pixels = new Color[w * h];
            Invalidate();
        }
        var key = (dim, left, top, step, atlas.Revision);
        if (key != _last) {
            Paint(atlas, dim, left * step, top * step, w, h, step, _pixels, _counts);
            for (int i = 0; i < Legend.Length; ++i) {
                int best = 0;
                for (int j = 1; j < _counts.Length; ++j)
                    if (_counts[j] > _counts[best]) best = j;
                Legend[i] = (Land)best;
                _counts[best] = 0;
            }
            Raylib.UpdateTexture(_texture, _pixels);
            _last = key;
        }
        Raylib.DrawTexturePro(_texture, new(lx - left, lz - top, tw, th), view, Vector2.Zero, 0, Color.White);
    }

    public void Dispose() {
        if (_texture.Id != 0) Raylib.UnloadTexture(_texture);
        _texture = default;
    }
}
