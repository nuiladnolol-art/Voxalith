using System.Numerics;
using Raylib_cs;

namespace Voxalith.Game;

internal static partial class ItemModels {
    // Axis x runs along the handle. y/z surround it in a faceted cross-section.
    // The visual variants share an actual grasp, not separate arm/sprite layers.
    private enum Hold { Pail, Pick, Sword, Bow, Tool, Rod }
    private readonly record struct Ring(Vector3 Center, Vector3 Across, Vector3 Front, Color Color);
    private static readonly Vector2[] Outline = [
        new(-.65f,-1), new(.65f,-1), new(1,-.66f), new(1,.66f),
        new(.65f,1), new(-.65f,1), new(-1,.66f), new(-1,-.66f)
    ];
    private readonly record struct HoldStyle(float Size, float X, float Y, float Pitch, float Yaw, float Roll, float Swing);
    private static HoldStyle Style(Hold h) => h switch {
        Hold.Pail => new(.92f,.23f,.012f,.32f,-.44f,-.03f,.69f),
        Hold.Pick => new(.97f,.21f,.74f,.23f,.26f,.43f,.85f),
        Hold.Sword => new(.98f,.30f,.77f,.14f,.50f,.24f,1.06f),
        Hold.Bow => new(1.05f,.19f,.44f,0f,0f,0f,.1f),
        Hold.Rod => new(.77f,.24f,.73f,.18f,.18f,.28f,.55f),
        _ => new(.94f,.24f,.73f,.20f,.38f,.39f,.83f)
    };

    internal static bool DrawGripped(ushort id, Rectangle area, float swing, string skinName, bool left = false, float bowDraw = 0, float bowRelease = 0, float lastDraw = 0, bool offhandOccupied = false) {
        if (!Shapes.TryGetValue(id, out var model) || model.Axis == 0) return false;
        var kind = model.Axis == 1 ? Hold.Pail
                 : id == GameData.BowItem.Id ? Hold.Bow
                 : GameData.IsSword(id) ? Hold.Sword
                 : GameData.IsPickaxe(id) ? Hold.Pick
                 : id is 6 or 9 or 81 ? Hold.Rod : Hold.Tool;
        var style = Style(kind);
        float side = left ? -1f : 1f;
        float w = area.Width, size = w * style.Size;
        bool pail = kind == Hold.Pail;
        var turn = Matrix4x4.CreateRotationY(side * (style.Yaw + .16f*swing))
                 * Matrix4x4.CreateRotationX(style.Pitch - .11f*swing)
                 * Matrix4x4.CreateRotationZ(side * (style.Roll - style.Swing*swing));
        float x = area.X + w * (left ? 1-style.X : style.X) - side*w*(pail ? .11f : .18f)*swing;
        float y = area.Y + w * (style.Y - (pail ? .05f : .15f)*swing);
        if (kind == Hold.Bow) {
            // Model +X points from the nock toward the tip; its projection
            // must face into the scene, not away from the crosshair.
            turn = BowAimRotation(new Vector2(x,y),new Vector2(Ui.Vw*.5f,Ui.Vh*.5f),left);
        }
        var fingers = Matrix4x4.CreateRotationZ(pail ? 0 : -side*MathF.PI*.5f) * turn;
        var project = Matrix4x4.CreateScale(size, -size, .013f) * Matrix4x4.CreateTranslation(x, y, -.042f);
        var gripToView = Matrix4x4.CreateTranslation(-model.Grip) * turn * project;
        var skin = SkinSystem.GetSkin(skinName);
        bool mono = skin.SkinColor.Equals(skin.ShirtColor);
        // Worn rawhide gloves for default single-color character skins.
        var leather = mono ? new Color(202,149,97,255) : skin.SkinColor;
        var palmTone = Tint(leather,.79f);
        var edge = Tint(leather,1.08f);
        var cloth = Mix(skin.ShirtColor,new Color(42,65,76,255),.51f);
        var band = Mix(cloth,new Color(41,38,43,255),.63f);
        var thread = Mix(cloth,new Color(189,185,148,255),.44f);

        float across = pail ? .114f : kind == Hold.Bow ? .118f : kind == Hold.Sword ? .086f : .102f;
        float rad = model.Radius + .0045f;
        float back = rad + .072f;
        Rlgl.DrawRenderBatchActive();
        Rlgl.EnableDepthTest();
        float tension = kind == Hold.Bow ? StringTension(bowDraw) : 0f;
        Draw(model, gripToView, turn, Color.White, tension);
        if (kind == Hold.Bow && !left && bowDraw > 0f) {
            // Reuse the inventory/Blender mesh. Its tail rests on the moving
            // center of the string, while the shaft clears the grip to one side.
            var end = DrawnBowPoint(BowNock,model.Grip,tension) - model.Grip;
            var rot = ArrowBasis(BowArrowAxis);
            const float length = 1.14f;
            var arrow = Matrix4x4.CreateScale(.43f,length,.43f) * rot
                      * Matrix4x4.CreateTranslation(end+BowArrowAxis*length*.5f) * turn * project;
            Draw(Shapes[GameData.ArrowItem.Id],arrow,rot*turn,Color.White);
        }

        // First-person wrist follows the palm. The elbow approaches screen edge
        // in depth, so nothing floats outside the cuff as the item swings.
        Vector3 inHand(float u, float v, float z) => Vector3.Transform(new Vector3(u*side,v,z), fingers);
        Vector3 wrist = inHand(pail?.089f:.045f, -.018f, -back-.028f);
        Vector3 shoulder = kind == Hold.Bow ? new(side*.91f,-.75f,-1.15f)
                                          : new(side*1.04f,-(pail?1.02f:.80f),-.54f);
        Vector3 arm = Vector3.Normalize(shoulder - wrist);
        Vector3 a = Vector3.Normalize(Vector3.Cross(Vector3.UnitZ,arm));
        Vector3 f = Vector3.Cross(arm,a);
        Ring sleeve(float pos, float width, float depth, Color c) => new(wrist+arm*pos,a*width,f*depth,c);
        Span<Ring> coat = [
            sleeve(.015f,.070f,.064f,palmTone),
            sleeve(.073f,.089f,.080f,Tint(band,.82f)),
            sleeve(.095f,.108f,.093f,band),
            sleeve(.143f,.112f,.098f,band),
            sleeve(.155f,.108f,.097f,thread),
            sleeve(.168f,.107f,.093f,Tint(cloth,1.11f)),
            sleeve(.242f,.105f,.098f,cloth),
            sleeve(.37f,.125f,.117f,Tint(cloth,.95f)),
            sleeve(.55f,.116f,.113f,Tint(cloth,.87f)),
            sleeve(.73f,.123f,.120f,Tint(cloth,1.02f)),
            sleeve(1.08f,.137f,.131f,Tint(cloth,.90f)),
            sleeve(kind == Hold.Bow ? 2.2f : 1.68f,.147f,.142f,Tint(cloth,.83f))
        ];
        DrawLoft(coat,project);

        // Continuous bevelled palm. Narrow cross sections turn into the wrist,
        // rather than a square stack pasted to the handle.
        Ring hand(float u,float v,float z,float hx,float hy,Color c) =>
            new(inHand(u,v,z), inHand(1,0,0)*hx, inHand(0,side,0)*hy,c);
        Span<Ring> palm = [
            hand(.024f,-.012f,-back-.061f,.057f,.048f,palmTone),
            hand(.020f,-.012f,-back-.040f,.081f,.068f,palmTone),
            hand(.004f,.012f,-back-.004f,across,.083f,leather),
            hand(.000f,.019f,-rad-.021f,across*.95f,.070f,leather),
            hand(.000f,.019f,-rad-.004f,across*.84f,.048f,palmTone)
        ];
        DrawLoft(palm,project);

        // Four fingers curl around the outside of the handle's square bevel.
        // Every radial sample clears its underlying half-width. Separate
        // fingertips and a sideways thumb keep the silhouette legible at 720p.
        for (int i=0;i<4;i++) {
            float u = across*(-.73f + .475f*i);
            float bend = i == 0 ? .29f : i == 3 ? .06f : -.14f;
            DrawCurl(project,fingers,side,rad,u,2.92f,-.98f+bend,across*.275f,i == 0 ? .029f : i == 3 ? .035f : .043f,leather,edge);
        }
        DrawCurl(project,fingers,side,rad,across*.81f,-2.78f,-.31f,across*.37f,.052f,Tint(leather,.84f),edge,across*-.57f);
        float handStart = offhandOccupied ? .12f : .02f;
        if (kind == Hold.Bow && !left && (bowDraw > handStart || (bowRelease > 0f && lastDraw > handStart))) {
            // The drawing hand approaches the moving center of the string.
            // With an occupied slot, wait until the other mesh is fully lowered.
            float stretch = bowRelease > 0 ? lastDraw : bowDraw;
            Vector3 notch = Vector3.Transform(DrawnBowPoint(BowNock,model.Grip,StringTension(stretch))-model.Grip,turn);
            float retract = bowRelease > 0 ? 1f-bowRelease : 0f;
            float approach = 1f - Math.Clamp((stretch-handStart)/(.19f-handStart),0f,1f);
            DrawStringPinch(notch,approach,retract,project,leather,cloth,band,thread);
        }
        Rlgl.DrawRenderBatchActive();
        Rlgl.DisableDepthTest();
        return true;
    }

    // Open-hand pose for generic pickups, food and blocks. The palm supports
    // the object from below; it and the item use one projection and depth buffer.
    internal static void DrawPresented(ushort id,Rectangle area,float swing,string skinName,bool left) {
        Shapes.TryGetValue(id,out var model);
        float side=left?-1f:1f, width=area.Width;
        bool food=GameData.FoodValue.ContainsKey(id);
        float size=width*(food?.66f:.76f);
        var turn=Matrix4x4.CreateRotationY(side*.55f + .18f*swing) *
                 Matrix4x4.CreateRotationX(.28f) * Matrix4x4.CreateRotationZ(-side*swing);
        float gx=area.X+width*(left?.57f:.43f), gy=area.Y+width*(model!=null?.49f:.75f);
        var projection=Matrix4x4.CreateScale(size,-size,.013f)*Matrix4x4.CreateTranslation(gx,gy,-.042f);
        var skin=SkinSystem.GetSkin(skinName);
        Color glove=skin.SkinColor.Equals(skin.ShirtColor) ? new(202,149,97,255) : skin.SkinColor;
        Color cloth=Mix(skin.ShirtColor,new Color(42,65,76,255),.51f);
        Color band=Mix(cloth,new Color(41,38,43,255),.63f);
        float bottom=0;
        if (model!=null) {
            bottom=float.PositiveInfinity;
            foreach (var p in model.Points) bottom=MathF.Min(bottom,Vector3.Transform(p,turn).Y);
        }

        Rlgl.DrawRenderBatchActive();
        Rlgl.EnableDepthTest();
        var palm=new Vector3(side*.09f,bottom-.022f,model!=null?-.06f:.12f);
        var wrist=palm+new Vector3(side*.115f,-.13f,-.12f);
        Vector3 direction=Vector3.Normalize(new Vector3(side*.68f,-.82f,-.43f));
        Vector3 u=Vector3.Normalize(Vector3.Cross(Vector3.UnitZ,direction));
        Vector3 v=Vector3.Cross(direction,u);
        Ring cuff(float p,float w,float d,Color c) => new(wrist+direction*p,u*w,v*d,c);
        Span<Ring> sleeve = [
            cuff(-.012f,.086f,.086f,Tint(glove,.82f)),
            cuff(.032f,.106f,.095f,band),
            cuff(.086f,.132f,.106f,band),
            cuff(.106f,.137f,.113f,Mix(cloth,new Color(189,185,148,255),.46f)),
            cuff(.126f,.131f,.110f,cloth),
            cuff(.26f,.120f,.115f,Tint(cloth,1.04f)),
            cuff(.49f,.138f,.129f,Tint(cloth,.88f)),
            cuff(1.48f,.15f,.142f,Tint(cloth,.88f))
        ];
        DrawLoft(sleeve,projection);

        // Faceted fingertips and a tapered knuckle profile, with open
        // clearance above the palm rather than covering the item silhouette.
        Vector3 up=Vector3.Normalize(palm-wrist);
        Vector3 a=Vector3.Normalize(Vector3.Cross(up,Vector3.UnitZ));
        Vector3 b=Vector3.Cross(up,a);
        Ring grip(float p,float w,float d,Color c) => new(palm+up*p,a*w,b*d,c);
        DrawLoft([
            grip(-.20f,.067f,.067f,Tint(glove,.82f)),grip(-.13f,.105f,.091f,glove),
            grip(-.060f,.121f,.097f,glove),grip(.017f,.134f,.10f,glove),
            grip(.064f,.103f,.082f,Tint(glove,1.04f)),grip(.085f,.079f,.064f,glove)
        ],projection);
        if (model!=null) Draw(model,turn*projection,turn,Color.White);
        Rlgl.DrawRenderBatchActive();
        Rlgl.DisableDepthTest();
    }

    private static readonly Vector3 BowArrowAxis = Vector3.Normalize(new Vector3(1f,.10f,-.28f));

    internal static Matrix4x4 BowAimRotation(Vector2 grip,Vector2 target,bool left) {
        var yaw = Matrix4x4.CreateRotationY(left ? .78f : 2.31f);
        var shaft = Vector3.TransformNormal(BowArrowAxis,yaw);
        var goal = target-grip;
        float roll = MathF.Atan2(-goal.Y,goal.X) - MathF.Atan2(shaft.Y,shaft.X);
        return yaw * Matrix4x4.CreateRotationZ(roll);
    }

    internal static Vector3 BowAimDirection(Vector2 grip,Vector2 target,bool left) =>
        Vector3.TransformNormal(BowArrowAxis,BowAimRotation(grip,target,left));

    private static float StringTension(float draw) => Math.Clamp((draw-.19f)/.81f,0f,1f);

    private static Vector3 DrawnBowPoint(Vector3 p, Vector3 grip, float charge) {
        // The two halves of the string meet at its center. Move only
        // vertices well away from the handle, tapering toward the ends.
        float away = Math.Clamp((grip.X - p.X - .12f) / .28f, 0f, 1f);
        float middle = Math.Clamp(1f - 2.15f*MathF.Abs(p.Y), 0f, 1f);
        p.X -= charge * .22f * away * middle;
        return p;
    }

    private static void DrawStringPinch(Vector3 notch,float approach,float retract,Matrix4x4 project,
                                        Color leather,Color cloth,Color band,Color thread) {
        // Tension snaps back with the arrow; the hand itself continues
        // away from the taut string and exits below the viewport.
        Vector3 joint = notch + new Vector3(-.13f*approach-.31f*retract,-.61f*approach-.98f*retract,.035f-.13f*retract);
        Vector3 palm = joint + new Vector3(-.093f,-.077f,.035f);
        Vector3 axis = Vector3.Normalize(new Vector3(-.63f,-.89f,-.59f));
        Vector3 wide = Vector3.Normalize(Vector3.Cross(Vector3.UnitZ,axis));
        Vector3 front = Vector3.Cross(axis,wide);
        Ring along(float p,float width,float depth,Color color) => new(palm+axis*p,wide*width,front*depth,color);
        Span<Ring> arm = [
            along(-.059f,.059f,.044f,leather),
            along(.001f,.078f,.064f,leather),
            along(.069f,.072f,.058f,Tint(leather,.85f)),
            along(.105f,.087f,.072f,band),
            along(.143f,.101f,.083f,band),
            along(.154f,.103f,.085f,thread),
            along(.168f,.104f,.086f,cloth),
            along(.235f,.104f,.095f,Tint(cloth,1.05f)),
            along(.375f,.115f,.106f,Tint(cloth,.89f)),
            along(.590f,.123f,.116f,Tint(cloth,.98f)),
            along(1.49f,.135f,.128f,Tint(cloth,.89f))
        ];
        DrawLoft(arm,project);
        // Angled index finger and thumb pinch from opposite sides of the
        // string; the other curled fingers taper into the palm.
        Span<Ring> digit = stackalloc Ring[4];
        for (int i=0;i<4;i++) {
            var start = palm + new Vector3(-.021f*i,.042f-.020f*i,-.036f+.024f*i);
            var target = joint + (i switch {
                0 => new Vector3(.023f,.026f,-.058f),
                1 => new Vector3(.025f,-.022f,-.056f),
                2 => new Vector3(-.029f,-.054f,.003f),
                _ => new Vector3(-.068f,-.012f,.054f)
            });
            var direction = Vector3.Normalize(target-start);
            Vector3 u = Vector3.Normalize(Vector3.Cross(Vector3.UnitZ,direction));
            Vector3 v = Vector3.Cross(direction,u);
            digit[0] = new(start,u*.022f,v*.024f,Tint(leather,.81f));
            digit[1] = new(Vector3.Lerp(start,target,.51f)+v*.018f,u*.024f,v*.024f,leather);
            digit[2] = new(Vector3.Lerp(start,target,.88f),u*.020f,v*.019f,Tint(leather,1.05f));
            digit[3] = new(target,u*.015f,v*.015f,Tint(leather,.95f));
            DrawLoft(digit,project);
        }
    }

    private static void DrawCurl(Matrix4x4 project, Matrix4x4 pose, float side, float radius, float x, float start,
                                 float end, float width, float thickness, Color baseColor, Color ridge, float shift = 0) {
        Span<Ring> curve = stackalloc Ring[16];
        int n=0;
        // Include exact 45 degree samples: the inner surface joins planar
        // sides of the handle instead of cutting through its corners.
        float step = MathF.PI*.25f;
        float dir = MathF.Sign(end-start);
        Add(curve,start,0);
        float next = dir > 0 ? (MathF.Floor(start/step)+1)*step : (MathF.Ceiling(start/step)-1)*step;
        for (; dir*(end-next) > .002f; next += dir*step) Add(curve,next,(next-start)/(end-start));
        Add(curve,end,.999f);
        DrawLoft(curve[..n],project);

        void Add(Span<Ring> curve,float theta,float t) {
            float y = MathF.Cos(theta), z = MathF.Sin(theta);
            float r = radius/MathF.Max(MathF.Abs(y),MathF.Abs(z));
            var outward = Vector3.TransformNormal(new Vector3(0,y,z),pose);
            float profile = t < .02f ? .82f : t > .95f ? .47f : 1.05f - .22f*t;
            // Reverse the X basis on a reversed arc, keeping outward winding.
            var u = Vector3.TransformNormal(Vector3.UnitX*dir,pose);
            var center = Vector3.Transform(new Vector3((x+t*shift)*side,0,0),pose) + outward*(r+thickness*profile*.46f);
            curve[n++] = new Ring(center,u*(width*profile),outward*(thickness*profile*.45f),
                                 t > .74f ? Tint(baseColor,.92f) : Mix(baseColor,ridge,Math.Clamp(t*.85f,0,1)));
        }
    }

    private static void DrawLoft(ReadOnlySpan<Ring> rings, Matrix4x4 projection) {
        int len = Outline.Length;
        Rlgl.Begin((int)DrawMode.Triangles);
        for (int j=0;j<rings.Length;j++) {
            if (j==0 || j==rings.Length-1) {
                var r = rings[j];
                var c = At(r,0);
                for (int k=1;k<len-1;k++) {
                    var p=At(r,k); var q=At(r,k+1);
                    if(j==0) Emit(c,q,p,r.Color); else Emit(c,p,q,r.Color);
                }
            }
            if (j==0) continue;
            var prev = rings[j-1]; var next = rings[j];
            for (int k=0;k<len;k++) {
                int k2=(k+1)%len;
                var p=At(prev,k); var q=At(prev,k2);
                var r=At(next,k2); var s=At(next,k);
                Emit(p,q,r,next.Color); Emit(p,r,s,next.Color);
            }
        }
        Rlgl.End();

        static Vector3 At(Ring r,int i) => r.Center+r.Across*Outline[i].X+r.Front*Outline[i].Y;
        void Emit(Vector3 p,Vector3 q,Vector3 r,Color baseColor) {
            var norm = Vector3.Cross(q-p,r-p);
            float square = norm.LengthSquared();
            if (square < 1e-12f) return;
            var c = Shade(baseColor,norm/MathF.Sqrt(square),Color.White);
            Rlgl.Color4ub(c.R,c.G,c.B,255);
            Vertex(Vector3.Transform(p,projection));Vertex(Vector3.Transform(q,projection));Vertex(Vector3.Transform(r,projection));
        }
        static void Vertex(Vector3 p) => Rlgl.Vertex3f(p.X,p.Y,p.Z);
    }

    private static Color Tint(Color c,float s) =>
        new((byte)Math.Clamp(c.R*s,0,255),(byte)Math.Clamp(c.G*s,0,255),(byte)Math.Clamp(c.B*s,0,255),(byte)255);
    private static Color Mix(Color a,Color b,float x) =>
        new((byte)(a.R+(b.R-a.R)*x),(byte)(a.G+(b.G-a.G)*x),(byte)(a.B+(b.B-a.B)*x),(byte)255);
}
