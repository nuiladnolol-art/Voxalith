using System.Numerics;
using Raylib_cs;

namespace Voxalith.Game;

// The same indexed mesh drives pickups, remote hands, view models and the inventory rasterizer.
// Models are packed with tools/Art/export_items.py and loaded only from assembly resources.
internal static partial class ItemModels {
    private readonly record struct Face(ushort A, ushort B, ushort C, Color Albedo, Vector3 Normal);
    private sealed record Shape(Vector3[] Points, Face[] Faces, byte Axis, Vector3 Grip, float Radius);
    private static readonly Dictionary<int, Shape> Shapes = Read();
    private static readonly Vector3 BowNock = GetBowNock();
    private static Vector3 GetBowNock() {
        var stringPoints = Shapes[GameData.BowItem.Id].Points.Where(p => MathF.Abs(p.Y) < .03f).ToArray();
        float back = stringPoints.Min(p => p.X);
        var nock = stringPoints.Where(p => p.X <= back + .038f).ToArray();
        return nock.Aggregate(Vector3.Zero,(a,b) => a+b) / nock.Length;
    }
    internal static int Count => Shapes.Count;
    internal static bool Contains(int id) => Shapes.ContainsKey(id);

    private static Dictionary<int, Shape> Read() {
        using var stream = typeof(ItemModels).Assembly.GetManifestResourceStream("Voxalith.Models.items.vxm")
                           ?? throw new InvalidDataException("Missing item catalogue");
        using var file = new BinaryReader(stream);
        if (file.ReadUInt32() != 0x324d5856) throw new InvalidDataException("Expected VXM2");
        int count = file.ReadUInt16();
        var shapes = new Dictionary<int, Shape>(count);
        for (int i = 0; i < count; i++) {
            int id = file.ReadUInt16(), nv = file.ReadUInt16(), nt = file.ReadUInt16();
            if (id == 0 || nv is < 4 or > 4096 || nt is < 4 or > 4096)
                throw new InvalidDataException($"Invalid dimensions for item {id}");
            byte axis = file.ReadByte();
            var grip = new Vector3(file.ReadInt16(), file.ReadInt16(), file.ReadInt16()) / 30000f;
            float radius = file.ReadInt16() / 30000f;
            if (axis > 2 || (axis > 0 && (radius is < .01f or > .15f || grip.Length() > .8f)))
                throw new InvalidDataException($"Bad grip on {id}");
            var points = new Vector3[nv];
            var faces = new Face[nt];
            Vector3 low = Vector3.One, high = -Vector3.One;
            for (int j = 0; j < nv; j++) {
                var v = new Vector3(file.ReadInt16(), file.ReadInt16(), file.ReadInt16()) / 30000f;
                points[j] = v;
                low = Vector3.Min(low, v);
                high = Vector3.Max(high, v);
            }
            var extent = high - low;
            if (MathF.Min(extent.X, MathF.Min(extent.Y, extent.Z)) < .034f ||
                MathF.Max(extent.X, MathF.Max(extent.Y, extent.Z)) > 1.001f)
                throw new InvalidDataException($"Flat or oversized mesh for item {id}");
            for (int j = 0; j < nt; j++) {
                ushort a = file.ReadUInt16(), b = file.ReadUInt16(), c = file.ReadUInt16();
                if (a >= nv || b >= nv || c >= nv) throw new InvalidDataException($"Bad index on {id}");
                Color color = new(file.ReadByte(), file.ReadByte(), file.ReadByte(), (byte)255);
                var n = Vector3.Cross(points[b] - points[a], points[c] - points[a]);
                if (n.LengthSquared() < 1e-15f) throw new InvalidDataException($"Empty triangle on {id}");
                faces[j] = new Face(a, b, c, color, Vector3.Normalize(n));
            }
            shapes.Add(id, new(points, faces, axis, grip, radius));
        }
        if (stream.Position != stream.Length) throw new InvalidDataException("Trailing VXM data");
        return shapes;
    }

    private static Color Shade(Color c, Vector3 n, Color light) {
        float k = (.83f + .22f * n.Y + .11f * n.Z - .16f * n.X) / 255f;
        return new Color((byte)MathF.Min(255, c.R * light.R * k),
                         (byte)MathF.Min(255, c.G * light.G * k),
                         (byte)MathF.Min(255, c.B * light.B * k), (byte)255);
    }

    internal static void DrawWorld(int id, Vector3 position, float size, float yaw, Color light, bool held = false) {
        if (!Shapes.TryGetValue(id, out var mesh)) return; // unknown network item
        var turn = Matrix4x4.CreateRotationY(yaw);
        if (held && mesh.Axis != 0) position -= Vector3.Transform(mesh.Grip, turn) * size;
        Draw(mesh, turn * Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(position), turn, light);
    }

    internal static Matrix4x4 ArrowBasis(Vector3 velocity) {
        float speed2 = velocity.LengthSquared();
        Vector3 axis = speed2 > 1e-8f && float.IsFinite(speed2) ? velocity/MathF.Sqrt(speed2) : Vector3.UnitZ;
        var right = Vector3.Normalize(Vector3.Cross(axis,MathF.Abs(axis.Z) > .94f ? Vector3.UnitX : Vector3.UnitZ));
        var back = Vector3.Cross(right,axis);
        return new Matrix4x4(right.X,right.Y,right.Z,0, axis.X,axis.Y,axis.Z,0, back.X,back.Y,back.Z,0, 0,0,0,1);
    }

    internal static void DrawArrowFlight(Vector3 position, Vector3 velocity, Color light) {
        var turn = ArrowBasis(velocity);
        Draw(Shapes[GameData.ArrowItem.Id], Matrix4x4.CreateScale(.27f,.60f,.27f)*turn*Matrix4x4.CreateTranslation(position), turn, light);
    }

    internal static bool HasGrip(int id) => Shapes.TryGetValue(id, out var mesh) && mesh.Axis != 0;

    internal static void DrawHand(int id, Rectangle area, float scale, float swing, float stretch) {
        if (!Shapes.TryGetValue(id, out var mesh)) return;
        float size = MathF.Min(area.Width, area.Height) * scale * .84f;
        var angle = Matrix4x4.CreateRotationY(.50f + .28f * swing)
                  * Matrix4x4.CreateRotationX(.34f) * Matrix4x4.CreateRotationZ(-swing);
        // Inside the front 4% of Raylib's 2D orthographic depth range. Preserve the UI
        // camera (including zoom) and the world's depth buffer; no per-frame texture baking.
        var view = angle * Matrix4x4.CreateScale(size * stretch, -size, .02f)
                         * Matrix4x4.CreateTranslation(area.X + area.Width * .46f, area.Y + area.Height * .43f, -.023f);
        Rlgl.DrawRenderBatchActive();
        Rlgl.EnableDepthTest();
        Draw(mesh, view, angle, Color.White);
        Rlgl.DrawRenderBatchActive();
        Rlgl.DisableDepthTest();
    }

    private static void Draw(Shape mesh, Matrix4x4 matrix, Matrix4x4 lighting, Color light, float drawBow = 0) {
        Span<Vector3> points = stackalloc Vector3[mesh.Points.Length];
        for (int i = 0; i < points.Length; i++) {
            var p = mesh.Points[i];
            if (drawBow > 0) p = DrawnBowPoint(p,mesh.Grip,drawBow);
            points[i] = Vector3.Transform(p, matrix);
        }
        Rlgl.Begin((int)DrawMode.Triangles);
        foreach (var f in mesh.Faces) {
            Color c = Shade(f.Albedo, Vector3.TransformNormal(f.Normal, lighting), light);
            Rlgl.Color4ub(c.R, c.G, c.B, 255);
            Vertex(points[f.A]); Vertex(points[f.B]); Vertex(points[f.C]);
        }
        Rlgl.End();
        static void Vertex(Vector3 v) => Rlgl.Vertex3f(v.X, v.Y, v.Z);
    }

    // Offline thumbnail draw: sample covered triangle centers and keep the nearest surface.
    // No OpenGL context is required to rebuild textures or run the smoke checks.
    internal static Color[] Icon(int id) {
        const int side = 16;
        var mesh = Shapes[id];
        var angle = Matrix4x4.CreateRotationY(.44f) * Matrix4x4.CreateRotationX(.35f);
        if ((id is >= 18 and <= 29 or >= 43 and <= 46 or >= 60 and <= 63 or >= 96 and <= 100)
            || id is 6 or 9 or 47 or 50 or 51 or 64 or 72 or 81 or 112 or 131)
            angle *= Matrix4x4.CreateRotationZ(-.55f);
        var points = mesh.Points.Select(v => Vector3.Transform(v, angle)).ToArray();
        float radius = points.Max(p => MathF.Max(MathF.Abs(p.X), MathF.Abs(p.Y)));
        for (int i = 0; i < points.Length; i++) {
            var p = points[i];
            points[i] = new Vector3(8 + p.X * 7 / radius, 8 - p.Y * 7 / radius, p.Z);
        }
        var pixels = new Color[side * side];
        Span<float> z = stackalloc float[side * side];
        z.Fill(float.NegativeInfinity);
        foreach (var f in mesh.Faces) {
            var a = points[f.A]; var b = points[f.B]; var c = points[f.C];
            var u = b - a; var v = c - a;
            float det = u.X * v.Y - u.Y * v.X;
            if (det >= -1e-6f) continue;
            var color = Shade(f.Albedo, Vector3.TransformNormal(f.Normal, angle), Color.White);
            // Printed inventory thumbnails must stay readable on an unselected
            // charcoal slot without brightening the same materials in the 3D world.
            if (id == GameData.CoalItem.Id) color = LiftThumbnail(color, 23, 25, 31);
            else if (id == GameData.CharcoalItem.Id) color = LiftThumbnail(color, 29, 20, 16);
            else if (id == GameData.GunpowderItem.Id) color = LiftThumbnail(color, 24, 28, 29);
            else if (id == GameData.VoidKeyItem.Id) color = LiftThumbnail(color, 17, 14, 27);
            else if (id == GameData.MusicDiscItem.Id && color.R < 80) color = LiftThumbnail(color, 21, 23, 30);
            for (int y = 0; y < side; y++)
            for (int x = 0; x < side; x++) {
                float dx = x + .5f - a.X, dy = y + .5f - a.Y;
                float s = (dx * v.Y - dy * v.X) / det;
                float t = (u.X * dy - u.Y * dx) / det;
                if (s < 0 || t < 0 || s + t > 1) continue;
                int k = y * side + x;
                float depth = a.Z + s * u.Z + t * v.Z;
                if (depth <= z[k]) continue;
                z[k] = depth;
                pixels[k] = color;
            }
        }
        for (int y = 0; y < side; y++)
        for (int x = 0; x < side; x++) {
            int k = y * side + x;
            if (pixels[k].A == 0 && ((x > 0 && float.IsFinite(z[k - 1])) ||
                (x < 15 && float.IsFinite(z[k + 1])) || (y > 0 && float.IsFinite(z[k - 16])) ||
                (y < 15 && float.IsFinite(z[k + 16])))) pixels[k] = new Color(38, 34, 48, 225);
        }
        return pixels;

        static Color LiftThumbnail(Color c, int r, int g, int b) =>
            new(Math.Min(255,c.R+r),Math.Min(255,c.G+g),Math.Min(255,c.B+b),255);
    }
}
