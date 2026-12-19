using Voxalith.Core;
using Voxalith.Core.World;
namespace Voxalith.Game;
public sealed partial class GameWorld {
    internal WeatherType Precipitation;
    // Only the few loaded sections of this x/z chunk column are touched. No
    // new chunks, fixed height limit or terrain generation for rain probes.
    private readonly Dictionary<(int,int),List<GameChunk>> _rainColumns = new();
    private void AddRainChunk(GameChunk gc) {
        var key=(gc.Coord.X,gc.Coord.Z);
        if (!_rainColumns.TryGetValue(key,out var stack)) _rainColumns[key]=stack=new(6);
        int i=stack.FindIndex(s=>s.Coord.Y==gc.Coord.Y);
        if(i>=0) stack[i]=gc; else stack.Add(gc);
    }
    private void RemoveRainChunk(Vec3i cc) {
        var key=(cc.X,cc.Z);
        if(_rainColumns.TryGetValue(key,out var stack)){
            stack.RemoveAll(s=>s.Coord.Y==cc.Y);
            if(stack.Count==0)_rainColumns.Remove(key);
        }
    }
    internal int RainTop(int x,int z) {
        lock(_chunksLock){
            if(!_rainColumns.TryGetValue((x>>5,z>>5),out var stack))return int.MinValue;
            int idx=(z&31)*32+(x&31), top=int.MinValue;
            foreach(var gc in stack) {
                int ly=gc.RainSurface[idx];
                if(ly!=0)top=Math.Max(top,gc.Coord.Y*32+ly-1);
            }
            return top;
        }
    }
    // Shared map sample for a nearby reflection. Store the occupied vertical
    // span, not just a filled height field, so bridges/canopies can be hollow.
    internal void SampleShore(int x,int z,int top,out byte material,out byte thickness) {
        material=0;thickness=0;
        if(top is <-32768 or >32767)return;
        var id=GetVoxel(new(x,top,z)).TypeId;
        material=(byte)(id==GameData.BWater.Id||id==GameData.BLava.Id?1:
             id==GameData.BLeaves.Id?2:id==GameData.BGrass.Id?3:
             id==GameData.BDirt.Id||id==GameData.BFarmland.Id?4:
             id==GameData.BPlanks.Id||id==GameData.BLog.Id||id==GameData.BWoodSlab.Id?5:
             id==GameData.BSand.Id?6:id==GameData.BGlass.Id?7:8);
        thickness=1;
        if(material is 1 or 7)return;
        for(int i=1;i<6;i++){
            var v=GetVoxel(new(x,top-i,z));
            if(v.TypeId==0||!GameData.GetBlock(v.TypeId).IsSolid)break;
            thickness++;
        }
    }
    internal enum SoilWater { Dry, Irrigated, Rain }
    internal SoilWater WaterAtCrop(Vec3i pos) => RainReaches(pos, Precipitation) ? SoilWater.Rain :
        HasWaterNearby(pos, 4) ? SoilWater.Irrigated : SoilWater.Dry;
    internal bool CropHydrated(Vec3i pos) => WaterAtCrop(pos)!=SoilWater.Dry;
    internal const int SnowLine=85;
    internal bool RainReaches(Vec3i cell,WeatherType w) {
        if(Dimension!=Dimension.Overworld || w==WeatherType.Clear || cell.Y>=SnowLine)return false;
        int top=RainTop(cell.X,cell.Z);
        return top!=int.MinValue && top<cell.Y;
    }
}
