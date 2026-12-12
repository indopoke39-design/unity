using System;
using V=System.Numerics.Vector2;
using static Iron.Rules;
namespace Iron
{
    public sealed partial class Battle
    {
        public readonly Scenario World;
        public bool Siege=>World?.Map==Landscape.Ironhold;
        public readonly Breach Gate=new Breach();
        public float RamDistance {get;private set;}=10;
        public int Crew {get;private set;}
        public int Traversals {get;private set;}
        public int BreachedAt {get;private set;}
        public readonly int[] Climbers={-1,-1};
        public readonly int[] Access={0,0,0,0,0,0}; // automatic, gate, west, east
        public int AttackSign=>World?.Attacker==1?1:-1;
        public static float Ground(Landscape map,V p)
        {
            float z=Math.Abs(p.Y),x=Math.Abs(p.X);
            float smooth(float n){n=Math.Clamp(n,0,1);return n*n*(3-2*n);}
            float ridges=1.45f*MathF.Sin(p.X*.045f+p.Y*.013f)*MathF.Cos(.059f*p.Y-.013f*p.X)
                 +.45f*MathF.Sin(p.X*.127f-p.Y*.06f)+.23f*MathF.Cos(.137f*p.Y+.13f*p.X);
            if(map==Landscape.Ironhold)return smooth((z-12)/29)*ridges*.46f;
            if(map==Landscape.Ashen)return smooth((x-9)/38)*smooth((86-z)/56)*7.85f+ridges*.72f;
            float channel=smooth((x-11.35f-.72f*MathF.Cos(p.Y*.94f))/3.1f);
            float bank=smooth((z-1.65f+.389f*MathF.Sin(p.X*.76f)+.316f*MathF.Cos(p.X*.33f))/2.07f);
            return smooth((z-3)/21)*(1.65f+ridges)+channel*(bank*.38f-.291f)+.023f;
        }
        public float Surface(V p)=>World==null?0:Ground(World.Map,p);
        public static float Ladder(int n)=>n==0?-15:15;
        public const float GateHalf=4.7f;
        public bool Pass(V p,float r)
        {
            if(World==null)return true;
            if(Siege)return Math.Abs(p.Y)>=.58f+r||Gate.Open&&Math.Abs(p.X)<GateHalf-r;
            if(World.Map==Landscape.Ashen)
                return Math.Abs(p.Y)>=3+r||Math.Abs(p.X)<10-r||Math.Abs(p.X)>45+r;
            return true;
        }
        // Clip to the entire wall slab, including a ray that enters and leaves on one side.
        static bool Blocked(V from,V to,float depth,float gap,float extent)
        {
            float dy=to.Y-from.Y,lo=0,hi=1;
            if(Math.Abs(dy)<.000001f)
            {
                if(Math.Abs(from.Y)>=depth)return false;
            }
            else
            {
                float a=(-depth-from.Y)/dy,b=(depth-from.Y)/dy;
                lo=Math.Max(0,Math.Min(a,b));hi=Math.Min(1,Math.Max(a,b));
                if(lo>=hi)return false;
            }
            float dx=to.X-from.X,u=from.X+lo*dx,v=from.X+hi*dx;
            float left=Math.Min(u,v),right=Math.Max(u,v);
            return (right>=gap&&left<=extent)||(left<=-gap&&right>=-extent);
        }
        public bool Occluded(V from,V to)
        {
            if(World==null||World.Map==Landscape.Greenfield)return false;
            return Siege?Blocked(from,to,.58f,Gate.Open?GateHalf:0,165):Blocked(from,to,3,10,45);
        }
        V Legal(Actor a,V before,V proposed)
        {
            proposed=Clamp(proposed);
            if(World==null||a.Climb>0)return proposed;
            if(Pass(proposed,a.Radius))return proposed;
            V slide=new V(proposed.X,before.Y);
            if(Pass(slide,a.Radius))return slide;
            slide=new V(before.X,proposed.Y);
            return Pass(slide,a.Radius)?slide:before;
        }
        public bool SetRoute(int mask,int route)
        {
            if(!Siege||Phase!=Stage.Battle||mask<1||mask>7||(uint)route>3)return false;
            bool changed=false;
            for(int g=0;g<3;g++)if((mask&(1<<g))!=0&&Groups[g].Count>0)
            {Access[g]=route;Groups[g].Order=Order.Charge;changed=true;}
            return changed;
        }
        int Desired(Actor a)
        {
            int route=Access[a.Group];
            if(route!=0)return route;
            if(Gate.Open)return 1;
            if(Live[a.Team]<=2)return 1;
            if(a.Id%4==2)return 2;
            if(a.Id%4==3)return 3;
            return 1;
        }
        bool Route(Actor a,V destination,ref V travel)
        {
            if(World==null||World.Map==Landscape.Greenfield)return false;
            int side=a.P.Y<0?-1:1;
            if(!Siege)
            {
                // Route around both ends of each ridge. Two agents can be in different
                // lanes even when they are on the same side of the centre line.
                if(!Blocked(a.P,destination,3+a.Radius,10-a.Radius,45+a.Radius))return false;
                int here=Math.Abs(a.P.X)<10?0:Math.Sign(a.P.X);
                int there=Math.Abs(destination.X)<10?0:Math.Sign(destination.X);
                if(Math.Abs(a.P.Y)<4.4f)
                {
                    if(Math.Abs(a.P.X)>=10-a.Radius&&Math.Abs(a.P.X)<=45+a.Radius)
                    {travel=new V(0,side);return true;}
                    int exitSide=Math.Abs(destination.Y)<4.4f&&here!=there?1:Math.Sign(destination.Y);
                    if(exitSide==0)exitSide=side;
                    travel=new V(Math.Clamp(here*48-a.P.X,-1,1),exitSide);return true;
                }
                float lane=Math.Abs(destination.Y)<4.4f?there*48:
                    Math.Abs(a.P.X)>32?Math.Sign(a.P.X)*48:Math.Clamp(a.P.X,-7,7);
                if(a.P.Y*destination.Y>0&&Math.Abs(destination.Y)>4.4f)return false;
                if(Math.Abs(lane-a.P.X)>1)
                    travel=new V(lane,side*Math.Max(5.5f,Math.Abs(a.P.Y)*.55f))-a.P;
                else travel=new V(lane,-side*6)-a.P;
                return true;
            }
            if(a.P.Y*destination.Y>0||Math.Abs(a.P.Y)<.001f)return false;
            if(Gate.Open&&Math.Abs(a.P.X)<GateHalf-a.Radius&&Math.Abs(destination.X)<GateHalf-.72f)return false;
            int route=Desired(a);
            float x=route==1?(a.Id%7-3)*.88f:Ladder(route-2);
            if(route==1&&!Gate.Open)
            {
                float dist=side==AttackSign?RamDistance:2;
                travel=new V(x*.58f,side*dist)-a.P;
            }
            else travel=new V(x,-side*3)-a.P;
            if(Math.Abs(a.P.Y)<7&&Math.Abs(a.P.X-x)>2)
                travel=new V(x-a.P.X,0);
            return true;
        }
        // A delayed arrival holds the link until the landing becomes free.
        // If the base is crowded, descend to a nearby clear foothold on the same side.
        bool Landing(Actor a,int i)
        {
            int side=Math.Sign(a.Exit.Y);
            for(int ring=0;ring<=3;ring++)
            for(int dx=-ring;dx<=ring;dx++)
            {
                V candidate=new V(Ladder(i)+.88f*dx,side*(2.1f+.88f*(ring-Math.Abs(dx))));
                if(!Clear(a,candidate,a.Radius))continue;
                a.Exit=candidate;return true;
            }
            return false;
        }
        void SiegeStep(InputFrame frame)
        {
            Crew=0;
            foreach(var a in Units)
            {
                if(!a.Alive||a.Climb>0)continue;
                bool manual=a.Id==Player&&!Autonomous;
                bool usingLink=manual?frame.Interact:Groups[a.Group].Order!=Order.Hold;
                if(!usingLink)continue;
                float x=a.P.X,z=Math.Abs(a.P.Y);
                int side=a.P.Y<0?-1:1;
                int link=manual&&Math.Abs(x)>10?(x<0?2:3):Desired(a);
                if(link==1&&side==AttackSign&&a.Team==World.Attacker&&!Gate.Open&&Math.Abs(x)<3.9f&&Math.Abs(z-RamDistance)<2.6f)
                {
                    if(a.Mounted)Ride(a);
                    if(!a.Mounted)Crew++;
                }
                if(link<2||Tick<a.NextClimb||z>2.65f||Math.Abs(x-Ladder(link-2))>1.52f)continue;
                if(a.Mounted){Ride(a);continue;}
                if(Climbers[link-2]>=0||a.Stun>0)continue;
                a.Climb=1;a.BlockedExit=0;a.Entry=a.P;a.Exit=new V(Ladder(link-2),-side*2.1f);
                a.Wind=0;a.Blocking=false;a.Wish=a.Velocity=V.Zero;Climbers[link-2]=a.Id;
            }
            if(Crew>0&&!Gate.Open)
            {
                RamDistance=Math.Max(1.85f,RamDistance-.032f*Math.Min(3,Crew));
                if(RamDistance<=1.86f&&Tick%32==0)
                {
                    Gate.Strike(Crew);
                    if(Gate.Open)BreachedAt=Tick;
                }
            }
            for(int i=0;i<2;i++)if(Climbers[i]>=0)
            {
                var a=Units[Climbers[i]];
                if(!a.Alive){Climbers[i]=-1;a.Climb=0;continue;}
                a.Previous=a.P;
                var bottom=new V(Ladder(i),Math.Sign(a.Entry.Y)*.93f);
                if(a.Climb<=32)
                {
                    float t=a.Climb/32f;a.Lift=t*5;
                    a.P=V.Lerp(a.Entry,bottom,Math.Min(1,t*4));
                }
                else if(a.Climb<=58)
                {
                    a.Lift=5;a.P=V.Lerp(bottom,new V(bottom.X,-bottom.Y),(a.Climb-32)/26f);
                }
                else
                {
                    if(a.Climb>=81&&!Landing(a,i))
                    {
                        // Backtrack physically if a defended exit stays packed.
                        if(++a.BlockedExit>=45)
                        {
                            a.BlockedExit=0;a.Entry=a.P;a.Exit=new V(Ladder(i),-Math.Sign(a.P.Y)*2.1f);
                            a.Climb=10;
                        }
                        continue;
                    }
                    float t=(a.Climb-58)/32f;a.Lift=(1-t)*5;
                    a.P=V.Lerp(new V(bottom.X,-bottom.Y),a.Exit,Math.Max(0,(t-.68f)/.32f));
                }
                if(++a.Climb>90)
                {
                    a.Climb=0;a.Lift=0;a.NextClimb=Tick+120;a.P=a.Exit;a.Target=-1;
                    Climbers[i]=-1;Traversals++;
                }
            }
        }
    }
}
