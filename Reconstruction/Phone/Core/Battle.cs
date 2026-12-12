using System;
using V = System.Numerics.Vector2;
using static Iron.Rules;
namespace Iron
{
    public sealed partial class Battle
    {
        public readonly Actor[] Units;
        public readonly Squad[] Groups=new Squad[6];
        public readonly int[] Live=new int[2], Leader=new int[2];
        public readonly Skill Difficulty;
        public readonly Shot[] Shots;
        public int ShotCount {get;private set;}
        public int Player {get;private set;}
        public int Tick {get;private set;}
        public int Contacts {get;private set;}
        public bool Autonomous, FriendlyShots;
        public Stage Phase {get;private set;}
        public Outcome Result {get;private set;}
        uint seed;
        const int N=84;
        readonly int[] heads=new int[N*N], next, killers, occupied;
        int used;
        readonly float[] wounds, mountHits;
        int Cell(float v)=>Math.Clamp((int)((v+168)/4),0,N-1);
        int Roll(int n){seed=unchecked(seed*1664525u+1013904223u);return (int)((seed>>8)%(uint)n);}
        public Battle(int blue,int red,Skill difficulty=Skill.Normal,uint random=73,Gear commander=Gear.Sword,
            int blueRange=-1,int blueHorse=-1,int redRange=-1,int redHorse=-1,Scenario scenario=null)
        {
            if(blue<1||blue>500||red<1||red>500|| (uint)difficulty>4 || (uint)commander>8)
                throw new ArgumentOutOfRangeException();
            if(scenario!=null&&!scenario.Valid)throw new ArgumentException("Invalid scenario");
            World=scenario?.Copy();seed=random; Difficulty=difficulty;
            int size=blue+red+2;
            occupied=new int[size];Array.Fill(heads,-1);Units=new Actor[size]; Shots=new Shot[size*3]; next=new int[size]; killers=new int[size];
            wounds=new float[size]; mountHits=new float[size];
            int id=0;
            for(int team=0;team<2;team++)
            {
                int total=team==0?blue:red, ranged=team==0?blueRange:redRange, cavalry=team==0?blueHorse:redHorse;
                if(ranged==-1)ranged=total*35/100;
                if(cavalry==-1)cavalry=total/4;
                if(ranged<0||cavalry<0||ranged>total||cavalry>total-ranged)throw new ArgumentException("Invalid composition");
                Leader[team]=id;
                Live[team]=total+1;
                for(int role=0;role<3;role++)
                {
                    int g=team*3+role;
                    int count=role==0?total-ranged-cavalry+1:role==1?ranged:cavalry;
                    V f=team==0?V.UnitY:-V.UnitY;
                    var s=Groups[g]=new Squad{Count=count,Width=Math.Max(3,(int)Math.Ceiling(Math.Sqrt(count)*1.65)),Facing=f};
                    float off=role==2?(Math.Max(Groups[team*3].Width,Groups[team*3+1].Width)+s.Width)*.85f+4:0;
                    s.Anchor=-f*(role==1?36+2*(Groups[team*3].Count/Groups[team*3].Width):25)+Side(f)*off;
                    if(World!=null)s.Anchor.X+=((team==0?World.BlueStart:World.RedStart)-1)*32;
                    for(int r=0;r<count;r++)
                    {
                        bool cmd=id==Leader[team];
                        Gear gear=cmd?(team==0?commander:Gear.Mace):role==2?Gear.Lance:role==1?Gear.Bow:team==0?Gear.Sword:Gear.Spear;
                        var a=Units[id]=new Actor(id,team,g,cmd,gear){Rank=r};
                        if(cmd && gear==Gear.Lance){a.Horse=105;a.Mounted=true;}
                        World?.Equip(a);
                        a.Previous=a.P=a.Slot=s.Anchor+s.Offset(r); id++;
                    }
                }
            }
            Centers(); Index();
        }
        public bool Deploy(int group,V anchor,V facing,Shape shape,int width,float spacing)
        {
            if(!float.IsFinite(facing.X)||!float.IsFinite(facing.Y)||Phase!=Stage.Deploy||group<0||group>2||Groups[group].Count==0||width<1||width>80||
                !(spacing>=1.5f&&spacing<=3)||!(facing.LengthSquared()>.01f)||(uint)shape>4)return false;
            var preview=new Squad{Anchor=anchor,Facing=Unit(facing),Shape=shape,Width=width,Spacing=spacing,Count=Groups[group].Count};
            foreach(var a in Units)if(a.Group==group)
            {
                V p=anchor+preview.Offset(a.Rank);
                if(!Pass(p,a.Radius)||!(p.Y<=-8&&p.Y>=-155&&Math.Abs(p.X)<=155))return false;
                foreach(var b in Units)if(b.Team==0 && b.Id!=a.Id)
                {
                    if(b.Group==group&&b.Id>a.Id)continue;
                    V q=b.Group==group?anchor+preview.Offset(b.Rank):b.P;
                    if(V.DistanceSquared(p,q)<(a.Radius+b.Radius)*(a.Radius+b.Radius))return false;
                }
            }
            preview.Fire=Groups[group].Fire; preview.Order=Groups[group].Order;
            Groups[group]=preview;
            foreach(var a in Units)if(a.Group==group){a.Previous=a.Slot=a.P=anchor+preview.Offset(a.Rank);a.Facing=preview.Facing;}
            Centers(); Index(); return true;
        }
        public void Begin(){if(Phase==Stage.Deploy)Phase=Stage.Battle;}
        public void ReturnToControl(){if(Phase==Stage.Battle&&!Units[Player].Alive)Phase=Stage.Choose;}
        public bool Possess(int id)
        {
            if(Phase!=Stage.Choose||(uint)id>=Units.Length||Units[id].Team!=0||!Units[id].Alive)return false;
            Player=id; Phase=Stage.Battle; return true;
        }
        void Index()
        {
            while(used>0)heads[occupied[--used]]=-1;
            foreach(var a in Units)if(a.Alive&&a.Climb==0)
            {
                a.GridOrigin=a.P;
                int h=Cell(a.P.X)+N*Cell(a.P.Y);
                if(heads[h]<0)occupied[used++]=h;
                next[a.Id]=heads[h];heads[h]=a.Id;
            }
        }
        void Centers()
        {
            foreach(var s in Groups){s.Count=0;s.Center=V.Zero;}
            foreach(var a in Units)if(a.Alive)
            {
                var s=Groups[a.Group]; a.Rank=s.Count++; s.Center+=a.P;
            }
            foreach(var s in Groups)if(s.Count>0)s.Center/=s.Count;
        }
        int Nearest(Actor a,int group)
        {
            float best=float.MaxValue;
            int id=-1,x0=Cell(a.P.X),y0=Cell(a.P.Y);
            for(int r=0;r<=3;r++)
            {
                for(int y=Math.Max(0,y0-r);y<=Math.Min(N-1,y0+r);y++)
                for(int x=Math.Max(0,x0-r);x<=Math.Min(N-1,x0+r);x++)
                {
                    if(r>0&&Math.Abs(y-y0)<r&&Math.Abs(x-x0)<r)continue;
                    for(int k=heads[x+y*N];k>=0;k=next[k])
                    {
                        var b=Units[k];
                        if(b.Team==a.Team)continue;
                        float d=V.DistanceSquared(a.P,b.P);
                        if(group>=0&&b.Group!=group&&d>9)continue;
                        if(d<best){id=k;best=d;}
                    }
                }
                if(best<=r*r*16)return id;
            }
            if(id>=0)return id;
            // Distant formations share a living representative, stagger local retargeting.
            for(int i=(1-a.Team)*3;i<(1-a.Team)*3+3;i++)
            {
                var s=Groups[i]; if(s.Count==0||group>=0&&Groups[group].Count>0&&group!=i)continue;
                float d=V.DistanceSquared(a.P,s.Center);
                if(d<best){best=d; id=representative[i];}
            }
            return id>=0&&Units[id].Alive?id:Leader[1-a.Team];
        }
        int lastCount;
        readonly int[] representative=new int[6];
        void ResolveContacts()
        {
            Index();

            // Conservatively grow the search radius by the largest displacement
            // since indexing. Recheck against the current body for each cell.
            float correction=0;
            foreach(var a in Units)if(a.Alive&&a.Climb==0)
            {
                int cx=Cell(a.P.X),cy=Cell(a.P.Y);
                float range=a.Radius+.721f;
                for(int y=cy-1;y<=cy+1;y++)
                for(int x=cx-1;x<=cx+1;x++)
                {
                    int head=heads[x+N*y];if(head<0)continue;
                    float pad=range+correction;
                    float dx=a.P.X-(x*4-166),dy=a.P.Y-(y*4-166);
                    if(Math.Abs(dx)>2+pad||Math.Abs(dy)>2+pad)continue;
                    for(int i=head;i>=0;i=next[i])
                    {
                        if(i<=a.Id)continue;
                        var b=Units[i];V d=b.P-a.P;
                        float gap=a.Radius+b.Radius, ds=d.LengthSquared();
                        if(ds>=gap*gap)continue;
                        Contacts++;
                        float dist=(float)Math.Sqrt(ds);
                        V n=dist<.00001f?V.UnitX:d/dist;
                        V delta=n*((gap-dist)*.501f);
                        a.P=Legal(a,a.P,a.P-delta); b.P=Legal(b,b.P,b.P+delta);
                        var shifts=V.Max(V.Abs(a.P-a.GridOrigin),V.Abs(b.P-b.GridOrigin));
                        correction=Math.Max(correction,Math.Max(shifts.X,shifts.Y));
                        float push=V.Dot(a.Velocity-b.Velocity,n);
                        if(push>0){a.Velocity-=n*push*.5f;b.Velocity+=n*push*.5f;}
                    }
                }
            }
        }
        public void Step(InputFrame input=default)
        {
            if(Phase!=Stage.Battle)return;
            Tick++;
            foreach(var a in Units)if(a.Alive){
                a.LastStride=a.Stride;a.LastMotion=a.Motion;a.LastGuard=a.GuardBlend;
                a.LastLift=a.Lift;a.LastFace=a.Facing;
            }
            if(Tick%6==1 || lastCount!=Live[0]+Live[1])
            {
                Centers(); lastCount=Live[0]+Live[1];
                foreach(var u in Units)if(u.Alive&&u.Rank==Groups[u.Group].Count/2)representative[u.Group]=u.Id;
            }
            if(Tick%45==1)Plan();
            AdvanceGroups();
            if(Siege)SiegeStep(input);
            Index();
            foreach(var a in Units)if(a.Alive)
            {
                if(a.Climb>0)continue;
                a.Previous=a.P;
                if(a.Cool>0)a.Cool--;
                if(a.Stun>0)a.Stun--;
                if(a.Flash>0)a.Flash--;
                if(a.Id==Player&&!Autonomous)Control(a,input);
                else Think(a);
                if(a.Stun>0){a.Wish=V.Zero;a.Blocking=false;a.Wind=0;}
                a.Guard=a.Blocking?a.Guard+1:0;
                if(!a.Mounted && a.Running && a.Stamina>1 && a.Wish.LengthSquared()>.01f)a.Stamina-=.5f;
                else if(a.Wind==0)a.Stamina=Math.Min(100,a.Stamina+(a.Blocking?.22f:.57f));
                float speed=a.Mounted?9.5f:a.Running&&a.Stamina>1?5.6f:3.6f;
                // A horse brakes and turns before accelerating on the new bearing.
                speed*=a.Pace;
                if(World?.Map==Landscape.Greenfield&&Math.Abs(a.P.Y)<3&&Math.Abs(a.P.X)>12)speed*=.68f;
                V target=a.Mounted?a.Facing*(Math.Clamp(V.Dot(a.Wish,a.Facing),-.22f,1)*speed):a.Wish*speed;
                a.Velocity+=V.Clamp(target-a.Velocity,new V(a.Mounted?-.26f:-.85f),new V(a.Mounted?.26f:.85f));
                a.Approach=a.Velocity; // Retain incoming momentum before contact resolution.
            }
            for(int sub=0;sub<2;sub++)
            {
                foreach(var a in Units)if(a.Alive&&a.Climb==0)a.P=Legal(a,a.P,a.P+a.Velocity/60);
                ResolveContacts();
            }
            Index();
            foreach(var a in Units)if(a.Alive&&a.Wind>0&&--a.Wind==0)Release(a);
            Projectiles();
            // Displacement drives phase. Presentation can sample any tick without feeding back into AI.
            foreach(var u in Units)if(u.Alive){
                float distance=V.Distance(u.P,u.Previous);
                float speed=distance*30;
                float cycle=u.Mounted?Math.Clamp(2.05f+speed*.26f,2,4.8f):Math.Clamp(1.18f+speed*.15f,1.18f,2.16f);
                u.Stride+=distance*(MathF.Tau/cycle);
                u.Motion+=Math.Clamp(Math.Min(1,speed/(u.Mounted?3.2f:2.5f))-u.Motion,-.17f,.19f);
                u.GuardBlend+=Math.Clamp((u.Blocking?1:0)-u.GuardBlend,-.22f,.34f);
            }
            foreach(var a in Units)if(a.Alive)
            {
                if(mountHits[a.Id]>0)
                {
                    a.Horse=Math.Max(0,a.Horse-mountHits[a.Id]);mountHits[a.Id]=0;
                    if(a.Horse==0){a.Mounted=false;a.Stun=16;a.Wind=0;if(a.Weapon==Gear.Lance)a.Weapon=Gear.Sword;}
                }
                if(wounds[a.Id]<=0)continue;
                a.HP=Math.Max(0,a.HP-wounds[a.Id]); wounds[a.Id]=0; a.Flash=5;
                if(!a.Alive){Live[a.Team]--;Units[killers[a.Id]].Kills++;}
            }
            for(int team=0;team<2;team++)if(Live[team]>0&&!Units[Leader[team]].Alive)
                foreach(var a in Units)if(a.Team==team&&a.Alive){Leader[team]=a.Id;break;}
            if(Live[0]==0||Live[1]==0)
            {
                Phase=Stage.Result;
                Result=Live[0]==Live[1]?Outcome.Draw:Live[0]==0?Outcome.Defeat:Outcome.Victory;
            }
            else if(!Units[Player].Alive&&!Autonomous)Phase=Stage.Choose;
            if(lastCount!=Live[0]+Live[1])Centers();
        }
    }
}
