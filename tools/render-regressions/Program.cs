using Voxalith.Core;
using Voxalith.Core.World;
using System.Runtime.InteropServices;
using System.Numerics;
using System.Reflection;
using Voxalith.Game;
using Raylib_cs;
unsafe class Render {
 const string Egl="libEGL.so.1";
 [DllImport(Egl)] static extern IntPtr eglGetDisplay(IntPtr d);
 [DllImport(Egl)] static extern int eglInitialize(IntPtr d, out int major,out int minor);
 [DllImport(Egl)] static extern int eglBindAPI(int api);
 [DllImport(Egl)] static extern int eglChooseConfig(IntPtr d,int[] attrs, out IntPtr config,int size,out int count);
 [DllImport(Egl)] static extern IntPtr eglCreatePbufferSurface(IntPtr d,IntPtr config,int[] attrs);
 [DllImport(Egl)] static extern IntPtr eglCreateContext(IntPtr d,IntPtr config,IntPtr share,int[] attrs);
 [DllImport(Egl)] static extern int eglMakeCurrent(IntPtr d,IntPtr write,IntPtr read,IntPtr ctx);
 [DllImport("raylib")] static extern void rlglInit(int w,int h);
 [DllImport("raylib")] static extern void rlOrtho(double left,double right,double bot,double top,double near,double far);
 [DllImport("libGL.so.1")] static extern uint glGetError();
 static void Main(string[] args) {
  int w=1280,h=720;
  var d=eglGetDisplay(IntPtr.Zero);
  if (eglInitialize(d,out int major,out int minor)!=1||eglBindAPI(0x30a2)!=1) throw new Exception("EGL init");
  Console.WriteLine($"EGL {major}.{minor}");
  if (eglChooseConfig(d,[0x3033,1,0x3040,8,0x3024,8,0x3023,8,0x3022,8,0x3025,24,0x3038],out var config,1,out int count)!=1||count==0)throw new Exception("eglChooseConfig");
  var surf=eglCreatePbufferSurface(d,config,[0x3057,w,0x3056,h,0x3038]);
  var ctx=eglCreateContext(d,config,IntPtr.Zero,[0x3098,3,0x30fb,3,0x3038]);
  if(eglMakeCurrent(d,surf,surf,ctx)!=1)throw new Exception("eglMakeCurrent");
  var lib=NativeLibrary.Load(Egl);
  Rlgl.LoadExtensions((void*)NativeLibrary.GetExport(lib,"eglGetProcAddress"));
  rlglInit(w,h);
  Rlgl.Viewport(0,0,w,h);
  TextureAtlas.Load();Voxalith.Game.Program.RegisterTiles();

  string output=args.Length>0 ? args[0] : "render-results";
  bool badSky = false;
  Directory.CreateDirectory(output);
  Raylib.SetShapesTexture(new Texture2D{Id=Rlgl.GetTextureIdDefault(),Width=1,Height=1,Mipmaps=1,Format=PixelFormat.UncompressedR8G8B8A8},new Rectangle(0,0,1,1));
  PixelFont.Load();
  var s=GameSession.NewGame(1200,true);
  s.GameMode=GameMode.Creative;
  SaveSystem.EntityShadows=false;
  SaveSystem.ShadowQuality=0;
  SaveSystem.RenderDistanceSetting=2;
  var renderer=new WorldRenderer(s);
  void BeginFlat(double depth=1.0) {
    Rlgl.DrawRenderBatchActive();
    Rlgl.MatrixMode(MatrixMode.Projection);Rlgl.LoadIdentity();rlOrtho(0,w,h,0,0,1);
    Rlgl.MatrixMode(MatrixMode.ModelView); Rlgl.LoadIdentity();
    Rlgl.DisableDepthTest();Rlgl.EnableDepthMask();Rlgl.EnableBackfaceCulling();
    Rlgl.ClearColor(155,186,208,255);glClearDepth(depth);Rlgl.ClearScreenBuffers();glClearDepth(1);
  }
  void Begin3D(Camera3D cam) {
    Rlgl.DrawRenderBatchActive();
    Rlgl.MatrixMode(MatrixMode.Projection);Rlgl.LoadIdentity();
    double angle=.05*Math.Tan(cam.FovY*Math.PI/360.0); double width=angle*w/h;
    rlFrustum(-width,width,-angle,angle,.05,1000);
    Rlgl.MatrixMode(MatrixMode.ModelView);Rlgl.LoadIdentity();
    var look=cam.Target-cam.Position;
    float pitch=MathF.Asin(-Vector3.Normalize(look).Y)*180/MathF.PI;
    float yaw=MathF.Atan2(look.X,-look.Z)*180/MathF.PI;
    Rlgl.Rotatef(pitch,1,0,0);Rlgl.Rotatef(yaw,0,1,0);
    Rlgl.Translatef(-cam.Position.X,-cam.Position.Y,-cam.Position.Z);
    Rlgl.EnableDepthMask();Rlgl.EnableDepthTest();Rlgl.EnableBackfaceCulling();
  }
  byte[] Pixels() {
    Rlgl.DrawRenderBatchActive();glFinish();return GetPixels(w,h);
  }
  void Shot(string name) {
    Rlgl.DrawRenderBatchActive();glFinish();
    Image img=new(){Width=w,Height=h,Mipmaps=1,Format=PixelFormat.UncompressedR8G8B8A8,Data=Rlgl.ReadScreenPixels(w,h)};
    Raylib.ExportImage(img,Path.Combine(output,name+".png"));Raylib.UnloadImage(img);
  }
  Console.WriteLine("GL error startup "+glGetError());
  if(args.Length>1 && args[1]=="--rain"){
    // Fixed time, camera, light and uploaded plane. Change only the physical
    // rain catcher in the world: confirms native shader, map alignment, refresh
    // after edits, and zero leakage onto the other half of an identical floor.
    SaveSystem.GraphicsQuality=SaveSystem.GraphicsPreset.Fabulous;
    var cc=new Vec3i(4,2,4); s.World.LoadChunk(cc,new ushort[Chunk.VoxelCount]);
    var tile=s.World.GetOrCreateChunk(cc);
    for(int zz=0;zz<32;zz++)for(int xx=0;xx<32;xx++)
      tile.Chunk.SetVoxel(Chunk.Index(xx,2,zz),GameWorld.MakePlacedVoxel(GameData.BPlanks,0));
    tile.RecomputeAllSurfaces();Array.Fill(tile.SunLight,(byte)15);
    var(mo,mt)=ChunkMesher.Build(tile,s.World);tile.Meshes.AddRange(mo);tile.TranslucentMeshes.AddRange(mt);tile.MeshUploaded=true;
    var cam=new Camera3D{Position=new(144,74,148),Target=new(144,66,142),Up=Vector3.UnitY,FovY=54};
    s.Camera=cam;s.Player.Position=cam.Position;s.DayNight.TimeOfDay=.45f;s.Weather=WeatherType.Rain;s.TotalPlaySeconds=1f;
    renderer.UpdateAtmosphere(1f);
    byte[] Frame(string name) {
      BeginFlat();renderer.DrawSky();Begin3D(cam);
      renderer.DrawWorldOpaque();renderer.DrawWorldTranslucent(); Shot(name);
      return Pixels();
    }
    var orig=Frame("exposed");
    var stamp=typeof(WorldRenderer).GetField("_rainRefresh",BindingFlags.NonPublic|BindingFlags.Instance)!;
    for(int zz=0;zz<32;zz++)for(int xx=0;xx<16;xx++)
      tile.Chunk.SetVoxel(Chunk.Index(xx,12,zz),GameWorld.MakePlacedVoxel(GameData.BGlass,0));
    tile.RecomputeAllSurfaces();stamp.SetValue(renderer,-1d);
    var covered=Frame("covered-left");
    int L=0,R=0; long delta=0; // readback lower-left origin, ignore exterior
    for(int yy=120;yy<h-120;yy++)for(int xx=100;xx<w-100;xx++){
      int k=(yy*w+xx)*4;int diff=0;
      for(int c=0;c<3;c++)diff+=Math.Abs(orig[k+c]-covered[k+c]);
      if(xx<w/2-12){if(diff>3)L++;delta+=diff;}else if(xx>w/2+12 && diff>3)R++;
    }
    uint error=glGetError();
    Console.WriteLine($"RAIN GPU fixed floor: changed covered={L}, leaked to uncovered={R}, delta={delta}, GL error={error}");
    if(L<10000 || R>50 || error!=0)Environment.ExitCode=1;
    return;
  }
  int preset=args.Length>1?int.Parse(args[1]):2; int fov=args.Length>2?int.Parse(args[2]):65;
  // Isolated sky fixture, camera aligned exactly with sun. Clouds are beyond celestial billboard.
  foreach (var xx in args.Length>1?new[]{-128,-96}:new[]{-128,-112,-96,-80,-64}) foreach(var zz in new[]{-64,-32,0}) {
    var ang=2f*MathF.PI*(.282f-.25f);
    var direction=Vector3.Normalize(new Vector3(MathF.Cos(ang),MathF.Sin(ang),.22f));
    var pos=new Vector3(xx,76,zz);
    var cam=new Camera3D{Position=pos, Target=pos+direction,Up=Vector3.UnitY,FovY=fov};
    s.Camera=cam;s.Player.Position=pos;s.DayNight.TimeOfDay=.282f;
    SaveSystem.GraphicsQuality=(SaveSystem.GraphicsPreset)preset; SaveSystem.CloudsMode=preset==0?1:2;
    renderer.UpdateAtmosphere(.05f);
    BeginFlat();
    renderer.DrawSky();Begin3D(cam);
    renderer.Draw3DSky(cam);Rlgl.DrawRenderBatchActive();
    float[] depth=new float[1];glReadPixels(w/2,h/2,1,1,0x1902,0x1406,depth);
    badSky |= depth[0] != 1f;
    renderer.DrawClouds(cam);
    Shot($"sky_{xx}_{zz}");
    Console.WriteLine($"SKY {xx} {zz}: celestial depth at center={depth[0]:F7}, GL err={glGetError()}");
  }
  // Torch fixture: empty chunks with a small stone floor and wall. Regular chunk meshes plus decor.
  var chunk= s.World.GetOrCreateChunk(new Vec3i(0,4,0));
  for(int x=5;x<=17;x++)for(int z=5;z<=17;z++)s.World.SetBlock(new Vec3i(x,141,z),GameData.BStone.Id);
  for(int x=5;x<=17;x++)for(int y=142;y<=146;y++)s.World.SetBlock(new Vec3i(x,y,5),GameData.BStone.Id);
  s.World.PlacePlacedBlock(new Vec3i(10,142,10),GameData.BTorch,0);
  s.World.PlacePlacedBlock(new Vec3i(12,144,6),GameData.BTorch,4);
  s.World.PlacePlacedBlock(new Vec3i(8,144,6),GameData.BTorch,4);
  chunk.RecomputeAllSurfaces();Array.Fill(chunk.SunLight,(byte)15);
  var(op,tr)=ChunkMesher.Build(chunk,s.World);chunk.Meshes.AddRange(op);chunk.TranslucentMeshes.AddRange(tr);chunk.MeshUploaded=true;
  var torchCam=new Camera3D{Position=new(12.1f,144.1f,15.3f),Target=new(10.8f,143.0f,8.7f),Up=Vector3.UnitY,FovY=48};
  s.Camera=torchCam;s.Player.Position=torchCam.Position;s.DayNight.TimeOfDay=.5f;
  renderer.UpdateAtmosphere(.05f);
  BeginFlat();renderer.DrawSky();Begin3D(torchCam);
  renderer.Draw3DSky(torchCam);renderer.DrawWorldOpaque();renderer.DrawDecorations(0.016f);renderer.DrawWorldTranslucent();Shot("torches");
  s.HasTarget=true;s.TargetBlock=new Vec3i(10,142,10);
  BeginFlat();renderer.DrawSky();Begin3D(torchCam);
  renderer.Draw3DSky(torchCam);renderer.DrawWorldOpaque();renderer.DrawDecorations(.016f);renderer.DrawWorldTranslucent();Shot("torches_target");
  s.HasTarget=false;
  Console.WriteLine($"TORCHES decor positions={s.World.DecorPositions.Count()}, opaque vertices={op.Sum(m=>m.VertexCount)}, GL err={glGetError()}");
  // Depth contamination fixture: actual HUD draw path. Compare the same exact hand pose.
  var hands=typeof(Player).GetField("Hands",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(s.Player);
  var step=hands.GetType().GetMethod("Step",BindingFlags.Instance|BindingFlags.NonPublic,null,new[]{typeof(Player),typeof(float),typeof(bool)},null);
  byte[] RenderHud(double depth) { BeginFlat(depth);Hud.Draw(s,0.016f);return Pixels(); }
  int Diff(byte[] a,byte[] b,int minX,int maxX) {
   int cnt=0;for(int y=0;y<280;y++)for(int x=minX;x<maxX;x++){
    int k=(y*w+x)*4;if(a[k]!=b[k]||a[k+1]!=b[k+1]||a[k+2]!=b[k+2])cnt++;
   }return cnt;
  }
  void Equip(ushort id) {
    var inv=s.Player.Inventory;
    inv.RemoveAt(0);
    if(id!=0)inv.InsertAt(0,new Voxalith.Core.Inventory.ItemEntry(GameData.NewItem(GameData.Items[id]),1));
    s.Player.SelectedSlot=0;s.Player.OffhandItem=id==0?null:GameData.Items[id];
    for(int k=0;k<10;k++)step.Invoke(hands,new object[]{s.Player,.06f,false});
  }
  int fails=0,total=0;
  int Visible(byte[] a,int minX,int maxX) {
    int cnt=0;for(int y=0;y<280;y++)for(int x=minX;x<maxX;x++){
    int k=(y*w+x)*4;if(a[k]!=155||a[k+1]!=186||a[k+2]!=208)cnt++;}
    return cnt;
  }
  using var csv=new StreamWriter(Path.Combine(output,"hands.csv"));csv.WriteLine("id,name,rightPixelsDiffer,leftPixelsDiffer,GLerror,rightVisible,leftVisible");
  foreach(ushort id in GameData.Items.Keys.OrderBy(x=>x).Prepend((ushort)0)) {
    Equip(id);
    var clean=RenderHud(1);var dirty=RenderHud(0);
    var right=Diff(clean,dirty,930,1280);var left=Diff(clean,dirty,0,350);var err=glGetError();
    csv.WriteLine($"{id},{(id==0?"empty":GameData.Items[id].Name)},{right},{left},{err},{Visible(clean,930,1280)},{Visible(clean,0,310)}");
    total++; if(right+left+err!=0 || Visible(clean,930,1280)<800 || (id!=0 && Visible(clean,0,310)<800))fails++;
    if(new ushort[]{0,9,26,72,93,2,13}.Contains(id)) {
      BeginFlat(1);Hud.Draw(s,.016f);Shot($"hand_{id}_clean");
      BeginFlat(0);Hud.Draw(s,.016f);Shot($"hand_{id}_dirty");
    }
  }
  Console.WriteLine($"HANDS failed: {fails}/{total} item/empty cases, both hands; sky failed: {badSky}");
  if(fails!=0 || badSky) Environment.ExitCode=1;
 }
 static byte[] GetPixels(int w,int h){
   byte[] p=new byte[w*h*4];fixed(byte* q=p)glReadPixelsBytes(0,0,w,h,0x1908,0x1401,q);return p;
 }
 [DllImport("raylib")] static extern void rlFrustum(double l,double r,double b,double t,double n,double f);
 [DllImport("libGL.so.1")] static extern void glFinish();
 [DllImport("libGL.so.1")] static extern void glClearDepth(double depth);
 [DllImport("libGL.so.1")] static extern void glReadPixels(int x,int y,int w,int h,int format,int type,[Out]float[] data);
 [DllImport("libGL.so.1",EntryPoint="glReadPixels")] static extern void glReadPixelsBytes(int x,int y,int w,int h,int format,int type,byte* data);
}
