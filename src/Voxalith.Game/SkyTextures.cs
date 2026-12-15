using Raylib_cs;

namespace Voxalith.Game;

// Original sky sprites. Phase 0: new moon, phase 4: full moon.
// A projected sphere gives a curved terminator with the same terrain in every cell.
public static class SkyTextures {
    private static Texture2D _star, _sun, _moon, _moonPhase;
    private static bool _ready;
    public static Texture2D Star => _star;
    public static Texture2D Sun => _sun;
    public static Texture2D Moon => _moon;
    public static Texture2D MoonPhaseAtlas => _moonPhase;
    public static bool Ready => _ready;
    public const int PhaseCount = 8;
    public const int PhasePx = 64;

    public static void Load() {
        if (_ready) return;
        _star = Upload(CreateStar());
        _sun = Upload(CreateSun());
        _moon = Upload(CreateMoons(4, 1));
        _moonPhase = Upload(CreateMoons());
        _ready = true;
    }

    private static Texture2D Upload(Image image) {
        try {
            var texture = Raylib.LoadTextureFromImage(image);
            Raylib.SetTextureFilter(texture, TextureFilter.Bilinear);
            return texture;
        } finally { Raylib.UnloadImage(image); }
    }

    private static Image CreateStar() {
        var image = Raylib.GenImageColor(32, 32, Color.Blank);
        for (int y = 0; y < 32; y++)
        for (int x = 0; x < 32; x++) {
            float u = MathF.Abs(x - 15.5f), v = MathF.Abs(y - 15.5f);
            float core = MathF.Max(0, 1 - (u + v) / 6);
            float flare = MathF.Exp(-MathF.Min(u,v) * 1.3f) * MathF.Max(0, 1 - (u + v) / 16);
            float l = MathF.Min(1, 1.1f * (core + flare));
            Raylib.ImageDrawPixel(ref image, x, y, new Color(206 + (int)(49*l), 236 + (int)(19*l), 255, (int)(255*l)));
        }
        return image;
    }

    private static Image CreateSun() {
        var image = Raylib.GenImageColor(128, 128, Color.Blank);
        for (int y = 0; y < 128; y++)
        for (int x = 0; x < 128; x++) {
            float u = (x - 63.5f) / 63.5f, v = (y - 63.5f) / 63.5f;
            float r = MathF.Sqrt(u*u + v*v);
            float theta = MathF.Atan2(v,u);
            float rays = .055f * MathF.Pow(MathF.Cos(6 * theta), 8) + .021f * MathF.Cos(18 * theta);
            float t = Math.Clamp((r - .31f - rays) / .64f, 0, 1);
            float core = Math.Clamp((.35f - r) / .12f, 0, 1);
            Raylib.ImageDrawPixel(ref image, x, y, new Color(255, (int)(217 + 38*core - 79*t),
                (int)(130 + 112*core - 96*t), (int)(255*(1-t)*(1-t))));
        }
        return image;
    }

    internal static Image CreateMoons(int start = 0, int count = PhaseCount) {
        var image = Raylib.GenImageColor(PhasePx * count, PhasePx, Color.Blank);
        ReadOnlySpan<(float X, float Y, float R)> craters = [
            (-.43f,-.39f,.22f),(-.25f,-.09f,.13f),(.14f,.31f,.27f),(.48f,.51f,.11f),
            (.52f,-.24f,.15f),(-.56f,.41f,.085f),(-.13f,-.58f,.07f),(.16f,-.45f,.09f)];
        const float radius = PhasePx / 2f - 2;
        for (int frame = 0; frame < count; frame++) {
            float angle = (frame + start) * MathF.Tau / PhaseCount;
            for (int y = 0; y < PhasePx; y++)
            for (int x = 0; x < PhasePx; x++) {
                float u = (x + .5f - PhasePx / 2f) / radius;
                float v = (y + .5f - PhasePx / 2f) / radius;
                float r2 = u*u + v*v;
                if (r2 >= 1) continue;
                float z = MathF.Sqrt(1-r2);
                float light = u * MathF.Sin(angle) - z * MathF.Cos(angle);
                if (light <= 0) continue;
                float color = 172 + 53*z + 14*light - 10*v;
                foreach (var (cx,cy,r) in craters) {
                    float dx = (u-cx) / r, dy = (v-cy) / r;
                    if (dx*dx + dy*dy < 1) color += (dx+dy < -.72f ? 16 : -34) - 8*dy;
                }
                int c = (int)Math.Clamp(color, 0, 255);
                Raylib.ImageDrawPixel(ref image, x + PhasePx * frame, y,
                    new Color(c - 8, Math.Min(255,c+4), Math.Min(255,c+16), 255));
            }
        }
        return image;
    }

    public static void Unload() {
        if (!_ready) return;
        Raylib.UnloadTexture(_star);
        Raylib.UnloadTexture(_sun);
        Raylib.UnloadTexture(_moon);
        Raylib.UnloadTexture(_moonPhase);
        _ready = false;
    }
}
