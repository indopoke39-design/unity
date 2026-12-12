using System;
using V=System.Numerics.Vector2;
using static Iron.Rules;
namespace Iron
{
    public sealed partial class Battle
    {
        bool Clear(Actor a,V p,float radius)
        {
            if(Clamp(p)!=p||!Pass(p,radius))return false;
            foreach(var b in Units)if(b.Alive&&b!=a&&V.Distance(p,b.P)<radius+b.Radius)return false;
            return true;
        }
        public bool Ride(Actor a)
        {
            if(a==null||(uint)a.Id>=Units.Length||Units[a.Id]!=a||!a.Alive||a.Climb>0||a.Wind>0||a.Stun>0||a.Horse<=0)return false;
            if(a.Mounted)
            {
                V p=a.P+Side(a.Facing)*1.32f;
                if(!Clear(a,p,.405f))p=a.P-Side(a.Facing)*1.32f;
                if(!Clear(a,p,.405f))p=a.P-a.Facing*1.32f;
                if(!Clear(a,p,.405f))p=a.P+a.Facing*1.32f;
                if(!Clear(a,p,.405f))return false;
                a.ChangeTick=Tick;a.ChangeFrom=a.P;a.ParkFace=a.Facing;a.Park=a.P;a.P=a.Previous=p;a.Mounted=false;a.Velocity=V.Zero;
                if(a.Weapon==Gear.Lance)a.Weapon=Gear.Sword;
            }
            else
            {
                if(V.Distance(a.Park,a.P)>1.9f||!Clear(a,a.Park,.72f))return false;
                a.ChangeTick=Tick;a.ChangeFrom=a.P;a.P=a.Previous=a.Park;a.Mounted=true;a.Velocity=V.Zero;
                if(a.Primary==Gear.Lance)a.Weapon=a.Primary;
            }
            return true;
        }
        static void Turn(Actor a,V face)
        {
            if(face.LengthSquared()<.001f)return;
            face=Unit(face);
            if(!a.Mounted){a.Facing=face;return;}
            float dot=V.Dot(Side(a.Facing),face);
            a.Facing=V.Dot(a.Facing,face)>.991f?face:Unit(a.Facing+Side(a.Facing)*(dot>=0?.12f:-.12f));
        }
        void Control(Actor a,InputFrame f)
        {
            if(!float.IsFinite(f.Move.X)||!float.IsFinite(f.Move.Y))f.Move=V.Zero;
            if(!float.IsFinite(f.Look.X)||!float.IsFinite(f.Look.Y))f.Look=V.Zero;
            if(!float.IsFinite(f.Elevation))f.Elevation=0;
            if((uint)f.Direction>3){f.Strike=f.Block=false;f.Direction=a.Lane;}
            Turn(a,f.Look);
            a.Wish=f.Move.LengthSquared()>1?Unit(f.Move):f.Move;
            a.Running=f.Sprint;
            if(f.Ride)Ride(a);
            if(f.Cancel && a.Wind>0){a.Wind=0;a.Cool=4;}
            if(f.Swap && a.Wind==0 && a.Cool==0)
            {
                if(a.Weapon!=Gear.Sword)a.Weapon=Gear.Sword;
                else if((a.Primary!=Gear.Lance||a.Mounted)&&(Get(a.Primary).Speed==0||a.Ammo>0))a.Weapon=a.Primary;
            }
            a.Blocking=f.Block&&a.Stun==0&&a.Wind==0&&a.Stamina>=2&&Get(a.Weapon).Speed==0;
            if(a.Wind==0)a.Lane=f.Direction;
            if(f.Strike&&!a.Blocking)Start(a,f.Direction,a.Facing,f.Elevation);
        }
        void Start(Actor a,Lane lane,V aim,float up)
        {
            var s=Get(a.Weapon);
            if(a.Climb>0||a.Wind>0||a.Cool>0||a.Stun>0||a.Stamina<s.Cost||s.Speed>0&&a.Ammo==0)return;
            a.Stamina-=s.Cost;a.Lane=lane;a.Blocking=false;a.Wind=s.Wind;a.Aim=Unit(aim);a.Elevation=up;
        }
        void Impact(Actor source,Actor b,Gear weapon,float height,V dir,V velocity)
        {
            if(source.Team==b.Team&&!FriendlyShots)return;
            var s=Get(weapon);
            float speed=V.Dot(velocity-b.Approach,dir);
            if(b.Mounted && height<1.22f)
            {
                mountHits[b.Id]+=Damage(s,speed,1,.18f,false);return;
            }
            b.ContactTick=Tick;b.ContactHeight=height;b.ShieldHit=false;
            bool front=V.Dot(b.Facing,-dir)>.36f;
            if(front&&b.Blocking&&b.Stamina>=2)
            {
                if(s.Speed==0&&source.Lane==b.Lane)
                {
                    b.ShieldHit=true;
                    if(b.Guard<=4)source.Stun=19;
                    b.Stamina=Math.Max(0,b.Stamina-5);return;
                }
                if(b.Shield>0&&OneHand(b.Weapon)&&height<1.6f+(b.Mounted?.85f:0))
                {
                    b.ShieldHit=true;
                    b.Shield=Math.Max(0,b.Shield-s.Power*.42f);b.Stamina=Math.Max(0,b.Stamina-9);return;
                }
            }
            if(weapon==Gear.Spear&&b.Mounted)speed+=Math.Max(0,V.Dot(-b.Approach,dir))*.55f;
            float loss=Damage(s,speed,height-(b.Mounted?.85f:0),b.Armor,weapon==Gear.Lance&&source.Mounted);
            if(wounds[b.Id]<b.HP)killers[b.Id]=source.Id;
            wounds[b.Id]+=loss;
            if(loss>47)b.Stun=Math.Max(b.Stun,5);
        }
        // Earliest body intersected by a swept segment in the field plane.
        int Trace(Actor a,V from,V to,float low,float high,float width,bool ranged)
            =>Trace(a,from,to,low,high,width,ranged,out _);
        int Trace(Actor a,V from,V to,float low,float high,float width,bool ranged,out float contactHeight)
        {
            contactHeight=low;
            V v=to-from;
            float denom=Math.Max(.000001f,v.LengthSquared()),best=2;
            int hit=-1;
            int maxY=Cell(Math.Max(from.Y,to.Y)+1.3f),maxX=Cell(Math.Max(from.X,to.X)+1.3f);
            for(int y=Cell(Math.Min(from.Y,to.Y)-1.3f);y<=maxY;y++)
            for(int x=Cell(Math.Min(from.X,to.X)-1.3f);x<=maxX;x++)
            for(int k=heads[y*N+x];k>=0;k=next[k])
            {
                var b=Units[k];
                if(k==a.Id||!ranged&&a.Team==b.Team)continue;
                // Intersect horizontal occupancy and the height interval before ordering hits.
                V q=b.P-from;
                float proj=V.Dot(q,v)/denom,r=b.Radius+width;
                float chord=r*r-(q-v*proj).LengthSquared();
                if(chord<0)continue;
                float half=(float)Math.Sqrt(chord/denom);
                float enter=Math.Max(0,proj-half),exit=Math.Min(1,proj+half);
                float dy=high-low,top=b.Mounted?2.78f:1.96f;
                if(Math.Abs(dy)>.00001f)
                {
                    float t0=-low/dy,t1=(top-low)/dy;
                    enter=Math.Max(enter,Math.Min(t0,t1));exit=Math.Min(exit,Math.Max(t0,t1));
                }
                else if(low<0||low>top)continue;
                if(enter<=exit&&enter<best&&!Occluded(from,b.P)){best=enter;hit=k;contactHeight=low+dy*enter;}
            }
            return hit;
        }
        void Release(Actor a)
        {
            var s=Get(a.Weapon);a.Cool=s.Rest;
            a.ReleaseTick=Tick;a.Released=a.Weapon;a.ReleaseLane=a.Lane;
            if(s.Speed>0)
            {
                if(a.Ammo<=0||ShotCount>=Shots.Length)return;
                Shots[ShotCount++]=new Shot{P=a.P,Source=a.Id,Height=a.Mounted?2.25f:1.4f,
                    LaunchVelocity=a.Velocity,Velocity=a.Aim*s.Speed,Up=a.Elevation,Weapon=a.Weapon,Life=110};
                if(--a.Ammo==0)a.Weapon=Gear.Sword;
                return;
            }
            float h=a.Lane==Lane.High?1.72f:a.Lane==Lane.Thrust?1.05f:1.35f;
            float side=a.Lane==Lane.Left?-.18f:a.Lane==Lane.Right?.18f:0;
            V end=a.P+a.Aim*s.Reach+Side(a.Aim)*side;
            int id=Trace(a,a.P,end,h,h,side==0?.06f:.29f,false);
            if(id>=0)Impact(a,Units[id],a.Weapon,h,a.Aim,a.Approach);
        }
        void Projectiles()
        {
            for(int i=ShotCount-1;i>=0;i--)
            {
                var p=Shots[i];V end=p.P+p.Velocity/30;
                p.Previous=p.P;p.PreviousHeight=p.Height;
                p.Up-=9.81f/30; float h=p.Height+p.Up/30+Surface(p.P)-Surface(end);
                var a=Units[p.Source];
                if(Occluded(p.P,end)){Shots[i]=Shots[--ShotCount];continue;}
                int id=Trace(a,p.P,end,p.Height,h,.055f,true,out float hitHeight);
                if(id>=0)Impact(a,Units[id],p.Weapon,hitHeight,Unit(p.Velocity),p.LaunchVelocity);
                if(id>=0||h<=0||--p.Life<=0||Clamp(end)!=end)Shots[i]=Shots[--ShotCount];
                else {p.P=end;p.Height=h;Shots[i]=p;}
            }
        }
    }
}
