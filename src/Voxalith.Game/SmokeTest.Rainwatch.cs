using Voxalith.Core;
using Voxalith.Core.World;
namespace Voxalith.Game;

internal static partial class SmokeTest {
    private static void TestRainwatch() {
        using var w = new GameWorld(833);
        Vec3i cc=new(-1, 1, -1), floor=new(-6,37,-4), crop=new(-6,38,-4);
        var empty=new ushort[Chunk.VoxelCount];
        w.LoadChunk(cc,empty);
        Check(w.RainTop(-6,-4)==int.MinValue && !w.RainReaches(crop,WeatherType.Rain)
           && !w.RainReaches(new(9733,40,-7001),WeatherType.Thunder), "empty or unloaded rain columns do not invent a surface");
        w.SetBlock(floor,GameData.BFarmland.Id); w.Precipitation=WeatherType.Rain;
        Check(w.RainTop(-6,-4)==37 && w.CropHydrated(crop), "open farmland gains hydration from rain on negative coordinates");
        w.Precipitation=WeatherType.Clear;
        Check(!w.CropHydrated(crop) && w.RainReaches(crop,WeatherType.Thunder), "dry clear field, exposed storm field");
        var roof=new Vec3i(-6,47,-4);w.SetBlock(roof,GameData.BGlass.Id);
        w.Precipitation=WeatherType.Thunder;
        Check(w.RainTop(-6,-4)==47 && !w.CropHydrated(crop) && w.RainReaches(new(-6,48,-4),WeatherType.Rain), "glass stops rain below and not above");
        w.SetBlock(new(-5,37,-4),GameData.BWater.Id);
        Check(w.CropHydrated(crop) && w.RainTop(-5,-4)==37, "irrigation still works under a roof; water catches rain");
        w.SetBlock(roof,0); w.SetBlock(new(-6,38,-4),GameData.BTorch.Id);
        Check(w.RainTop(-6,-4)==37 && w.RainReaches(crop,WeatherType.Rain), "removed roof/torch do not form a false rain ceiling");
        var highCC=new Vec3i(-1,21,-1);
        w.LoadChunk(highCC,empty);w.SetBlock(new(-6,675,-4),GameData.BGlass.Id);
        Check(w.RainTop(-6,-4)==675 && !w.RainReaches(crop,WeatherType.Rain), "no fixed vertical limit on a multi-section shelter");
        w.LoadChunk(highCC,empty);
        Check(w.RainTop(-6,-4)==37 && !w.RainReaches(new(-6,85,-4),WeatherType.Thunder), "replacement clears stale roof and snow line does not hydrate by rain");
        var dryLog = new Vec3i(-23,38,-22); var wetLog=new Vec3i(-7,38,-22);
        w.SetBlock(dryLog,GameData.BLog.Id); w.SetBlock(wetLog,GameData.BLog.Id);
        w.SetBlock(dryLog+new Vec3i(0,2,0),GameData.BGlass.Id);
        w.Fire.Ignite(wetLog);w.Fire.Ignite(dryLog);w.Fire.Tick(.51f);
        Check(w.GetVoxel(wetLog).TypeId==GameData.BLog.Id && !w.Fire.Burning.ContainsKey(wetLog)
            && w.Fire.Burning.ContainsKey(dryLog),"rain quenches exposed burning timber without consuming it; glass-covered timber keeps burning");
        w.SampleShore(dryLog.X,dryLog.Z,w.RainTop(dryLog.X,dryLog.Z),out byte glass,out byte thin);
        w.SampleShore(wetLog.X,wetLog.Z,w.RainTop(wetLog.X,wetLog.Z),out byte timber,out byte single);
        Check(glass==7 && thin==1 && timber==5 && single==1,"shoreline proxy distinguishes transparent roofs and thin wood instead of filling space underneath");
        w.Dimension=Dimension.Nether;Check(!w.RainReaches(crop,WeatherType.Rain),"rain gameplay disabled outside overworld");
        var phases=new HashSet<uint>();
        for(int z=-8;z<=8;z++) for(int x=-8;x<=8;x++)phases.Add(WorldRenderer.WeatherHash(x,z));
        Check(phases.Count>280 && WorldRenderer.WeatherHash(-14,7)!=WorldRenderer.WeatherHash(18,7),"droplet grid avoids 32-column repeats");
        var p=new Player(); var still=new ViewmodelMotion();var hit=new ViewmodelMotion(); hit.Land(3f);
        for(int i=0;i<6;i++){hit.Step(p,Dt,false);still.Step(p,Dt,false);}
        Check(hit.ForHand(false).Y-still.ForHand(false).Y>12 && hit.ForHand(true).Y-still.ForHand(true).Y>10,"hard landing dips both hands without changing aim");
        for(int i=0;i<65;i++){hit.Step(p,Dt,false);still.Step(p,Dt,false);}
        Check(Math.Abs(hit.ForHand(false).Y-still.ForHand(false).Y)<.01f && hit.ForHand(true).Y==still.ForHand(true).Y,"landing settles back to ordinary pose");
    }
}
