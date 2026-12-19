using System.Numerics;
using Raylib_cs;

namespace Voxalith.Game;

// The shaft, ferrules and coal sit in the chunk mesh (including distant chunks
// and the shadow pass). Only the small flame moves. Mount, animation and target
// outline all use the saved block's same five-way pose.
internal static class PlacedTorch {
    private const float Height = .58f;
    private static readonly CropModels.Surface[][] Poses = Enumerable.Range(0,5).Select(i => Bake((byte)i)).ToArray();
    internal static CropModels.Surface[] Faces(byte f) => Poses[f < 5 ? f : 0];
    internal static void PreparePalette() => _ = Poses.Length;

    internal static (Vector3 Root,Vector3 Tip) Axis(byte facing) {
        Vector3 wall = facing switch { 1 => Vector3.UnitX, 2 => -Vector3.UnitX,
                                       3 => Vector3.UnitZ, 4 => -Vector3.UnitZ, _ => Vector3.Zero };
        var root = new Vector3(.5f, wall == Vector3.Zero ? .004f : .21f, .5f) + wall*.484f;
        return (root, root + Vector3.Normalize(Vector3.UnitY-wall*.61f)*Height);
    }
    private static CropModels.Surface[] Bake(byte f) {
        var (root,tip) = Axis(f);
        var axis=Vector3.Normalize(tip-root);
        var right=Vector3.Normalize(Vector3.Cross(axis,Vector3.UnitZ));
        var forward=Vector3.Cross(right,axis);
        var faces=new List<CropModels.Surface>(38);
        Color wood=new(128,79,43,255), leather=new(79,44,29,255), metal=new(91,83,67,255);
        Color wick=new(47,32,28,255), ember=new(245,133,47,255);
        void Section(float bottom,float top,float r0,float r1, Color color,bool glowing=false) {
            var uv=CropModels.Swatch(color);
            Vector3 Point(int i,float y,float r) => root+axis*y+right*((i is 0 or 3 ? -1 : 1)*r)
                                                          +forward*((i<2 ? -1 : 1)*r);
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d) =>
                faces.Add(new(a,b,c,d,Vector3.Normalize(Vector3.Cross(b-a,c-a)),uv,glowing));
            for(int i=0;i<4;i++) { int j=(i+1)&3;
                Quad(Point(i,bottom,r0),Point(i,top,r1),Point(j,top,r1),Point(j,bottom,r0));
            }
            Quad(Point(0,top,r1),Point(3,top,r1),Point(2,top,r1),Point(1,top,r1));
            Quad(Point(0,bottom,r0),Point(1,bottom,r0),Point(2,bottom,r0),Point(3,bottom,r0));
        }
        Section(0,.44f,.039f,.047f,wood);
        Section(.055f,.092f,.042f,.044f,metal);
        Section(.38f,.425f,.052f,.056f,leather);
        Section(.429f,.462f,.055f,.068f,metal);
        Section(.462f,.544f,.067f,.059f,wick);
        Section(.544f,Height,.058f,.043f,ember,true);
        return faces.ToArray();
    }
}
