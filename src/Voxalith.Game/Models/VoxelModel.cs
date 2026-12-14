using System.Globalization;
using System.Numerics;
using Raylib_cs;

namespace Voxalith.Game;

// +Z вперёд, Y от подошвы (0) до макушки (16), X/Z от -8 до 8.
// Риг читается один раз из ресурсов сборки. В кадре нет парсинга и файлов.
internal enum Joint {
    Body, Head, Eyes, Tail, FrontL, FrontR, RearL, RearR, MiddleL, MiddleR, BackL, BackR,
    ArmL, ArmR, WingL, WingR, Crown, Orbit, CounterOrbit
}

internal readonly record struct Facet(Vector3 A, Vector3 B, Vector3 C, Vector3 D, Color Tint,
                                      bool Glow, bool Detail);
internal sealed record ModelPart(Joint Joint, Vector3 Pivot, Facet[] Faces);

internal sealed record VoxelModel(string Name, ModelPart[] Parts) {
    internal static VoxelModel Load(string name, bool bakedLighting = true) {
        using var stream = typeof(VoxelModel).Assembly.GetManifestResourceStream($"Voxalith.Models.{name}.rig")
            ?? throw new InvalidDataException($"Missing model: {name}");
        using var reader = new StreamReader(stream);
        var parts = new List<ModelPart>();
        var faces = new List<Facet>();
        var joint = Joint.Body;
        var pivot = Vector3.Zero;
        void Finish() {
            if (faces.Count > 0) parts.Add(new(joint, pivot, faces.ToArray()));
            faces.Clear();
        }
        int lineNo = 0;
        while (reader.ReadLine() is { } line) {
            lineNo++;
            if (line.Length == 0 || line.StartsWith('#')) continue;
            var s = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            Vector3 Vec(int i) => new(float.Parse(s[i], CultureInfo.InvariantCulture),
                                       float.Parse(s[i + 1], CultureInfo.InvariantCulture),
                                       float.Parse(s[i + 2], CultureInfo.InvariantCulture));
            if (s.Length == 5 && s[0] == "joint") {
                Finish();
                joint = Enum.Parse<Joint>(s[1]);
                pivot = Vec(2);
                continue;
            }
            if (s.Length is not (8 or 11) || s[0] is not ("box" or "cut" or "peak" or "flare"))
                throw new InvalidDataException($"{name}.rig:{lineNo}");
            int rgb = Convert.ToInt32(s[1][..6], 16);
            var tint = new Color((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, (byte)255);
            AddSolid(faces, s[0], Vec(2), Vec(5), s.Length == 11 ? Vec(8) : Vector3.Zero,
                     tint, s[1].Contains('!'), s[1].Contains('+'), bakedLighting);
        }
        Finish();
        return new(name, parts.ToArray());
    }

    // Замкнутые четырёх- и восьмиугольные призмы, в том числе со скошенными стенками.
    private static void AddSolid(List<Facet> faces, string shape, Vector3 center, Vector3 size,
                                 Vector3 degrees, Color tint, bool glow, bool detail, bool bakedLighting) {
        ReadOnlySpan<Vector2> corners = shape == "cut" ?
            [new(-1,-.55f), new(-1,.55f), new(-.55f,1), new(.55f,1),
             new(1,.55f), new(1,-.55f), new(.55f,-1), new(-.55f,-1)] :
            [new(-1,-1), new(-1,1), new(1,1), new(1,-1)];
        var r = degrees * (MathF.PI / 180f);
        var rotation = Quaternion.CreateFromYawPitchRoll(r.Y, r.X, r.Z);
        var half = size * .5f;
        Span<Vector3> top = stackalloc Vector3[8], bottom = stackalloc Vector3[8];
        for (int i = 0; i < corners.Length; ++i) {
            var rim = new Vector3(corners[i].X * half.X, 0, corners[i].Y * half.Z);
            top[i] = center + Vector3.Transform(rim * (shape == "peak" ? .14f : 1) + Vector3.UnitY * half.Y, rotation);
            bottom[i] = center + Vector3.Transform(rim * (shape == "flare" ? .32f : 1) - Vector3.UnitY * half.Y, rotation);
        }
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) {
            var n = Vector3.Normalize(Vector3.Cross(b - a, c - a));
            float value = .81f + n.Y * .16f + n.Z * .08f - n.X * .04f;
            var color = glow || !bakedLighting ? tint : new Color((byte)(tint.R * value), (byte)(tint.G * value), (byte)(tint.B * value), (byte)255);
            faces.Add(new(a, b, c, d, color, glow, detail));
        }
        for (int i = 0; i < corners.Length; ++i) {
            int j = (i + 1) % corners.Length;
            Quad(bottom[i], bottom[j], top[j], top[i]);
        }
        for (int i = 1; i < corners.Length - 2; i += 2) {
            Quad(top[0], top[i], top[i + 1], top[i + 2]);
            Quad(bottom[0], bottom[i + 2], bottom[i + 1], bottom[i]);
        }
    }
}

internal static class Bestiary {
    private static readonly VoxelModel[] Animals = [
        VoxelModel.Load("Pig"), VoxelModel.Load("Cow"), VoxelModel.Load("Sheep"), VoxelModel.Load("Chicken")];
    // Числовые ID прежних сохранений: алиасы HostileType намеренно не дублируются.
    private static readonly VoxelModel[] Hostiles = [
        VoxelModel.Load("Walker"), VoxelModel.Load("Sporeling"), VoxelModel.Load("BoneArcher"),
        VoxelModel.Load("Arachnid"), VoxelModel.Load("AshBerserker"), VoxelModel.Load("Cinder"),
        VoxelModel.Load("AstralStalker"), VoxelModel.Load("NetherLord"), VoxelModel.Load("SwampGuardian"),
        VoxelModel.Load("DesertGuardian")];
    internal static readonly VoxelModel Tide = VoxelModel.Load("Tide");
    internal static readonly VoxelModel Eclipse = VoxelModel.Load("Eclipse");
    internal static readonly VoxelModel Crystal = VoxelModel.Load("Crystal");
    internal static VoxelModel Animal(AnimalType type) => (uint)type < Animals.Length ? Animals[(int)type] : Animals[0];
    internal static VoxelModel Hostile(HostileType type) => (uint)type < Hostiles.Length ? Hostiles[(int)type] : Hostiles[0];
}
