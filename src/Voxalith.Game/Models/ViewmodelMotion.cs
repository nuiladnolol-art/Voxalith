using Voxalith.Core.Inventory;
using System.Numerics;

namespace Voxalith.Game;

// A visual presentation only: selected items, inventory, hit results and network
// commands change in Player.Update as before. Hide the old visible item before swapping meshes.
internal sealed class ViewmodelMotion {
    internal enum Gesture { None, Swing, MineContact, Place, Scoop, Pour, Use }
    internal readonly record struct Pose(float X, float Y, float Swing, float Food, float Stow);
    internal readonly Hand Main = new();
    internal readonly Hand Off = new();
    private float _time, _stride, _walking, _running, _mining, _mineTime, _food;
    private float _age;
    private float _landStrength, _landAge = 1;
    internal void Land(float height) {
        if (height <= .24f) return;
        _landStrength = Math.Clamp((height-.24f)/2.6f,0f,1f);
        _landAge = 0;
    }
    private Gesture _action;
    private int _actionSlot = -1;
    private bool _wasMining;
    private Pose _mainPose, _offPose;
    internal Gesture Action => _action;

    internal sealed class Hand {
        private ItemDefinition? _visible;
        internal bool Initialized { get; private set; }
        internal float Depth { get; private set; }
        internal ItemDefinition? Visual(ItemDefinition? actual) => Initialized ? _visible : actual;
        internal void Step(float dt, ItemDefinition? item, bool deferChange = false) {
            if (!Initialized) { _visible=item; Initialized=true; return; }
            if (deferChange) return;
            // Liquid changes within the same pail, not a new object being equipped.
            if (IsPail(_visible) && IsPail(item)) _visible=item;
            if (_visible?.Id != item?.Id) {
                Depth = MathF.Min(1f, Depth+dt/.118f);
                if (Depth >= 1f) _visible=item;
            } else {
                Depth = MathF.Max(0f, Depth-dt/.183f);
            }
        }
    }

    internal void Cancel() { _action=Gesture.None; }

    internal void Start(Gesture gesture,int selectedSlot) {
        _action = gesture;
        _age = 0f;
        _actionSlot = selectedSlot;
    }

    internal void Step(Player p,float dt,bool mining) {
        dt=Math.Clamp(dt,0f,.075f);
        _time=(_time+dt*1.65f)%MathF.Tau;
        _age+=dt;
        _landAge+=dt;
        // Brief dip on impact and one small recovery. Camera and aim never move.
        float land = _landAge < .40f ? _landStrength *
            MathF.Sin(_landAge * 18f) * MathF.Exp(-_landAge * 9f) : 0f;
        if (_actionSlot != p.SelectedSlot || _age>=Length(_action)) _action=Gesture.None;
        bool pailAction = _action is Gesture.Scoop or Gesture.Pour;
        // Keep the same pail on the hand through the downward or tipping stroke.
        Main.Step(dt,p.SelectedItem,pailAction && _age<.11f && Main.Depth==0f
                  && IsPail(Main.Visual(p.SelectedItem)) && IsPail(p.SelectedItem));
        Off.Step(dt,p.OffhandItem);

        float speed=MathF.Sqrt(p.Velocity.X*p.Velocity.X+p.Velocity.Z*p.Velocity.Z);
        float walking=p.OnGround ? Math.Clamp((speed-.10f)/3.3f,0f,1f) : 0f;
        _walking=Approach(_walking,walking,dt,12f);
        _running=Approach(_running,p.IsSprinting && walking>.15f ? 1f:0f,dt,8f);
        _stride=(_stride+dt*(6.2f+5.8f*_running)*(.2f+.8f*_walking))%MathF.Tau;
        if(mining && !_wasMining) _mineTime=0f;
        _wasMining=mining;
        _mining=Approach(_mining,mining&&Main.Depth==0f ? 1f:0f,dt,14f);
        _food=Approach(_food,p.EatingTimer>0 && Main.Depth==0f ? 1f:0f,dt,p.EatingTimer>0?12f:15f);

        ushort id=p.SelectedItem?.Id??0;
        float blow=GameData.IsAxe(id)? .36f : GameData.IsShovel(id)? .31f : .27f;
        _mineTime=(_mineTime+dt/blow)%1f;
        float phase=_mineTime, arc=MineArc(phase);
        float bobX = MathF.Sin(_stride) * _walking;
        float bobY = MathF.Cos(2f*_stride) * _walking;
        float breathing = MathF.Sin(_time);
        float x=bobX*(4f+7f*_running) + p.ViewmodelSwayX;
        float y=bobY*(3f+6f*_running) + breathing*.90f + 13f*_running + land*57f + p.ViewmodelSwayY;
        float roll=bobX*(.036f+.073f*_running) + p.ViewmodelSwayRot;
        if (GameData.IsAxe(id)) {
            x-=arc*67f*_mining; y-=arc*41f*_mining; roll+=arc*1.08f*_mining;
        } else if (GameData.IsShovel(id)) {
            x-=arc*31f*_mining; y+=arc*39f*_mining; roll-=arc*.69f*_mining;
        } else {
            x-=arc*47f*_mining; y-=arc*29f*_mining; roll+=arc*.94f*_mining;
        }

        float t=Math.Clamp(_age/Length(_action),0,1);
        // The game event is already applied. An immediate quick recoil and slower
        // return make contact visible without delaying a swing, placement or use.
        float contact=Strike(t,.16f);
        switch (_action) {
            case Gesture.Swing when GameData.IsSword(id):
                x-=78f*contact; y-=49f*contact; roll+=1.27f*contact; break;
            case Gesture.Swing:
                x-=36f*contact; y-=28f*contact; roll+=.64f*contact; break;
            case Gesture.MineContact:
                x-=17f*contact;
                y+=(GameData.IsShovel(id)?16f:-13f)*contact;
                roll+=(GameData.IsShovel(id)?-.23f:.3f)*contact;
                break;
            case Gesture.Place:
                x-=53f*contact; y-=26f*contact; roll-=.32f*contact; break;
            case Gesture.Scoop:
                x-=38f*contact; y+=41f*contact; roll+=.93f*contact; break;
            case Gesture.Pour:
                x-=36f*contact; y-=16f*contact; roll-=1.15f*contact; break;
            case Gesture.Use:
                x-=38f*contact; y-=22f*contact; roll+=.36f*contact; break;
        }
        // Chewing follows the same timer as crumbs/sound. It decays after
        // cancel or consumption rather than snapping to the rest position.
        float chew = MathF.Sin(p.EatingSoundTimer*MathF.Tau/.22f)*_food;
        y-=58f*_food; y+=8.5f*chew;
        x+=3.5f*chew;
        roll-=.34f*_food - .045f*chew;
        _mainPose = new(Approach(_mainPose.X,x,dt,25f),Approach(_mainPose.Y,y,dt,25f),
                        Approach(_mainPose.Swing,roll,dt,27f),_food,0f);
        _offPose = new(-bobX*(4+6*_running)-p.ViewmodelSwayX*.3f,
                      -bobY*(2.7f+4*_running)+breathing*.7f+11*_running+land*45f,
                      -bobX*(.038f+.053f*_running)-p.ViewmodelSwayRot*.3f,0f,0f);
    }

    internal Pose ForHand(bool left) {
        var m=left?_offPose:_mainPose;
        return m with { Stow=Smooth(left?Off.Depth:Main.Depth) };
    }

    private static float MineArc(float t) =>
        t<.24f ? -.20f*Smooth(t/.24f) :
        t<.48f ? -.20f+1.20f*Smooth((t-.24f)/.24f) :
        1f-Smooth((t-.48f)/.52f);
    private static float Strike(float t,float hit) => t<hit ? Smooth(t/hit) : 1f-Smooth((t-hit)/(1f-hit));
    private static float Smooth(float x) => x*x*(3f-2f*x);
    private static float Approach(float a,float b,float dt,float rate) => b+(a-b)*MathF.Exp(-dt*rate);
    private static float Length(Gesture move) => move switch {
        Gesture.Swing => .31f, Gesture.MineContact => .19f, Gesture.Place => .24f,
        Gesture.Scoop => .36f, Gesture.Pour => .41f, Gesture.Use => .30f, _ => 1f
    };
    private static bool IsPail(ItemDefinition? item) => item?.Id is 92 or 93 or 94;
}
