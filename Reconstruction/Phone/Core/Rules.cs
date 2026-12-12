using System;
using V = System.Numerics.Vector2;
namespace Iron
{
    public enum Lane { Left, Right, High, Thrust }
    public enum Gear { Sword, Axe, Mace, Spear, Lance, Greatsword, Bow, Crossbow, Javelin }
    public enum Shape { Line, ShieldWall, Loose, Square, Wedge }
    public enum Order { Charge, Move, Face, Hold, Follow, Advance, Retreat, Regroup, Fire, Cease, Target, Mount, Dismount }
    public enum Outcome { Pending, Victory, Defeat, Draw }
    public enum Stage { Deploy, Battle, Choose, Result }
    public enum Skill { Easy, Normal, Hard, VeryHard, Legendary }
    public enum Role { Infantry, Ranged, Cavalry }
    public enum Kind { Cut, Pierce, Blunt }
    public readonly struct Stats
    {
        public readonly Kind Type;
        public readonly float Reach, Power, Pen, Cost, Speed;
        public readonly int Wind, Rest;
        public Stats(Kind type,float reach,float power,float pen,float cost,int wind,int rest,float speed=0)
        {
            Type=type; Reach=reach; Power=power; Pen=pen; Cost=cost; Wind=wind; Rest=rest; Speed=speed;
        }
    }
    public static class Rules
    {
        public const int Schema=1;
        static readonly Stats[] Items={
            new Stats(Kind.Cut,1.65f,35,.15f,12,7,10),
            new Stats(Kind.Cut,1.55f,44,.25f,18,10,13),
            new Stats(Kind.Blunt,1.45f,38,.38f,15,8,12),
            new Stats(Kind.Pierce,2.45f,31,.22f,14,9,12),
            new Stats(Kind.Pierce,2.85f,36,.26f,17,10,15),
            new Stats(Kind.Cut,2.05f,51,.22f,22,11,16),
            new Stats(Kind.Pierce,42,31,.2f,11,12,25,46),
            new Stats(Kind.Pierce,50,49,.43f,14,10,60,67),
            new Stats(Kind.Pierce,24,42,.25f,16,9,28,29)
        };
        public static Stats Get(Gear g)=>Items[(int)g];
        public static bool OneHand(Gear g)=>g!=Gear.Greatsword && g!=Gear.Bow && g!=Gear.Crossbow;
        public static float Damage(Stats s,float closing,float height,float armor,bool charge)
        {
            float location=height>1.55f?1.35f:height<.75f?.76f:1;
            float resist=Math.Clamp(armor,0,.85f)*(s.Type==Kind.Blunt?.65f:s.Type==Kind.Pierce?.87f:1);
            float value=s.Power*location*(1-Math.Max(0,resist-s.Pen))*(1+Math.Clamp(closing,0,15)*(charge?.085f:.018f));
            return float.IsNaN(value)||float.IsInfinity(value)?0:Math.Clamp(value,1,155);
        }
        public static V Unit(V v)=>v.LengthSquared()<.00001f?V.Zero:V.Normalize(v);
        public static V Side(V f)=>new V(f.Y,-f.X);
        public static V Clamp(V v)=>V.Clamp(v,new V(-159),new V(159));
    }

    public struct InputFrame
    {
        public V Move, Look;
        public Lane Direction;
        public bool Interact, Strike, Block, Sprint, Cancel, Swap, Ride;
        public float Elevation;
        public void ClearEdges(){Strike=Cancel=Swap=Ride=false;}
    }
    public sealed class Actor
    {
        public readonly int Id, Team, Group;
        public readonly bool Commander;
        public V P, Previous, Velocity, Approach, Facing, Wish, Aim, Slot;
        public Gear Primary, Weapon;
        public int Target=-1, Wind, Cool, Guard, Stun, Ammo, Kills, Flash, Decisions, Rank;
        public float HP, Armor, Stamina=100, Shield, Horse, Elevation;
        public bool Mounted, Blocking, Running, Feinted;
        public Lane Lane;
        internal V GridOrigin;
        public V Park,Entry,Exit,ParkFace=V.UnitY,ChangeFrom,LastFace;
        public float Stride,LastStride,LastMotion,Motion,LastGuard,GuardBlend,LastLift;
        public int ChangeTick=-1,ReleaseTick=-1,ContactTick=-1;
        public float ContactHeight; public bool ShieldHit;
        public Gear Released;
        public Lane ReleaseLane;
        public float Pace=1,Lift;
        public int Model=-1,Climb,NextClimb,BlockedExit;
        public bool Alive=>HP>0;
        public float Radius=>Mounted?.72f:.405f;
        public Actor(int id,int team,int group,bool commander,Gear gear)
        {
            Id=id; Team=team; Group=group; Commander=commander;
            HP=commander?140:100; Armor=commander?.49f:group%3==1?.16f:.35f;
            Primary=Weapon=gear;
            Ammo=gear==Gear.Javelin?5:Rules.Get(gear).Speed>0?16:0;
            Shield=Rules.OneHand(gear)?90:0;
            Mounted=group%3==2;
            Horse=Mounted?105:0;
            Facing=team==0?V.UnitY:-V.UnitY;
        }
    }
    public sealed class Squad
    {
        public Shape Shape;
        public Order Order=Order.Charge;
        public V GuardFacing(int rank)
        {
            if(Shape!=Shape.Square||Count<4)return Facing;
            int n=(int)Math.Ceiling(Math.Sqrt(Count));
            if(rank<n)return Facing;
            if(rank+n>=Count)return -Facing;
            if(rank%n==0)return -Rules.Side(Facing);
            if(rank%n==n-1)return Rules.Side(Facing);
            return Facing;
        }
        public int Width=10, Count, Target=-1, Until;
        public float Spacing=1.7f;
        public V Anchor, Facing, Center;
        public bool Fire=true;
        public V Offset(int rank)
        {
            int cols=Shape==Shape.Square?(int)Math.Ceiling(Math.Sqrt(Count)):Width;
            int row=rank/cols, col=rank%cols;
            float x=col-(Math.Min(cols,Count-row*cols)-1)*.5f;
            float z=-row;
            if(Shape==Shape.Wedge)z-=Math.Abs(x)*.8f;
            float step=Shape==Shape.Loose?Spacing*1.55f:Shape==Shape.ShieldWall?Math.Max(.86f,Spacing*.64f):Spacing;
            return (Rules.Side(Facing)*x+Facing*z)*step;
        }
    }
    public struct Shot
    {
        public V P,Velocity,Previous;
        public float PreviousHeight;
        public float Height,Up;
        public V LaunchVelocity;
        public int Source, Life;
        public Gear Weapon;
    }
    public sealed class Clock
    {
        public static readonly float[] Rates={.25f,.5f,1,2,4};
        public int Index=2;
        public bool Paused;
        double debt,window;
        int steps;
        public float Achieved {get;private set;}
        public float Alpha=>(float)Math.Min(1,debt);
        public void Suspend()
        {
            debt=window=0; steps=0; Achieved=0; Paused=true;
        }
        public int Pump(double seconds,Battle battle,ref InputFrame input)
        {
            if(Paused||battle.Phase!=Stage.Battle){debt=0;steps=0;window=0;Achieved=0;return 0;}
            window+=seconds;
            debt=Math.Min(12,debt+Math.Min(.2,seconds)*30*Rates[Index]);
            int count=0;
            while(debt>=1 && count<6 && battle.Phase==Stage.Battle)
            {
                battle.Step(input); input.ClearEdges(); debt--; count++; steps++;
            }
            if(window>=.5){Achieved=(float)(steps/(30*window)); steps=0;window=0;}
            return count;
        }
    }
}
