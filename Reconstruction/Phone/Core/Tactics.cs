using System;
using V=System.Numerics.Vector2;
using static Iron.Rules;
namespace Iron
{
    public sealed partial class Battle
    {
        public bool Reshape(int mask,Shape shape,int width,float spacing)
        {
            if(Phase!=Stage.Battle||mask<1||mask>7||(uint)shape>4||width<1||width>80||!(spacing>=1.5f&&spacing<=3))return false;
            bool any=false;
            for(int g=0;g<3;g++)if((mask&(1<<g))!=0&&Groups[g].Count>0)
            {
                var s=Groups[g];s.Shape=shape;s.Width=width;s.Spacing=spacing;any=true;
            }
            return any;
        }
        public bool Command(int mask,Order order,V point,int target=3)
        {
            if(Phase!=Stage.Battle||mask<1||mask>7||(uint)order>12||Clamp(point)!=point||
                order==Order.Move&&!Pass(point,.405f)||
                order==Order.Target&&(target<3||target>5||Groups[target].Count==0))return false;
            bool accepted=false;
            for(int g=0;g<3;g++)if((mask&(1<<g))!=0&&Groups[g].Count>0)
            {
                var s=Groups[g];
                if(order==Order.Mount||order==Order.Dismount)
                {
                    foreach(var a in Units)if(a.Alive&&a.Group==g&&a.Horse>0&&a.Mounted!=(order==Order.Mount))accepted|=Ride(a);
                    continue;
                }
                if(order==Order.Face)
                {
                    V f=Unit(point-s.Center);if(f==V.Zero)continue;s.Facing=f;
                }
                else if(order==Order.Fire||order==Order.Cease)
                {
                    s.Fire=order==Order.Fire;
                    if(!s.Fire)foreach(var a in Units)
                        if(a.Group==g&&a.Id!=Player&&a.Alive&&Get(a.Weapon).Speed>0&&a.Wind>0)
                        {a.Wind=0;a.Cool=4;}
                }
                else
                {
                    s.Target=order==Order.Target?target:-1;
                    s.Order=order;
                    if(order==Order.Advance)
                    {
                        s.Anchor=Clamp(s.Center-s.Offset(s.Count/2));
                        accepted=true;
                        continue;
                    }
                    V center=order==Order.Retreat?s.Center-s.Facing*16:
                        order==Order.Regroup?Units[Leader[0]].P:order==Order.Hold?s.Center:point;
                    if(order==Order.Hold||order==Order.Retreat)
                    {
                        V mean=V.Zero;
                        for(int rank=0;rank<s.Count;rank++)mean+=s.Offset(rank);
                        center-=mean/s.Count;
                    }
                    s.Anchor=Clamp(center);
                }
                accepted=true;
            }
            return accepted;
        }
        int lastCasualty, lastTotal;
        void Plan()
        {
            if(lastTotal!=Live[0]+Live[1]){lastTotal=Live[0]+Live[1];lastCasualty=Tick;}
            int level=(int)Difficulty;
            for(int g=3;g<6;g++)
            {
                var s=Groups[g];if(s.Count==0||Tick<s.Until)continue;
                // Choose the most accessible threat, with preference for exposed ranged groups.
                V threat=Units[Leader[0]].P;
                if(level>=2)
                {
                    float best=float.NegativeInfinity;
                    for(int other=0;other<3;other++)
                    {
                        var group=Groups[other]; if(group.Count==0)continue;
                        float score=-V.Distance(s.Center,group.Center)+(g==5&&other==1?18:0)
                            +Math.Min(9,(float)s.Count/group.Count*2)+(other==2&&g==3?5:0);
                        if(score>best){best=score;threat=group.Center;}
                    }
                }
                float dist=V.Distance(s.Center,threat);
                s.Facing=Unit(threat-s.Center);
                if(s.Facing==V.Zero)s.Facing=-V.UnitY;
                s.Order=Order.Charge; s.Target=-1;
                if(Siege||level==0||Tick-lastCasualty>900)continue;
                if(level>=3&&g==3&&dist>14&&Live[1]*4<Live[0]*3&&Tick-lastCasualty<270)
                {
                    float spread=0;
                    foreach(var member in Units)if(member.Alive&&member.Group==g)
                        spread+=V.DistanceSquared(member.P,s.Center);
                    if(spread>s.Count*320)
                    {
                        s.Order=Order.Regroup;s.Anchor=Clamp(s.Center-s.Facing*3);s.Until=Tick+90;
                        continue;
                    }
                }
                if(g==4&&(World==null||Catalog.At(World.Red,1).Ammo>0)&&dist>13&&dist<36&&Tick-lastCasualty<420)s.Order=Order.Hold;
                s.Shape=g==3?Shape.ShieldWall:g==4?Shape.Loose:Shape.Wedge;
                if(level>=2)
                {
                    if(g==3&&(World==null||Catalog.At(World.Blue,2).Mount>0)&&Groups[2].Count>Groups[0].Count/2)s.Shape=Shape.Square;
                    if(g==5&&(World==null||Catalog.At(World.Red,2).Mount>0)&&dist>26&&Tick<225)
                    {
                        s.Order=Order.Move;s.Anchor=Clamp(threat+new V(15,5));
                    }
                    if(g==5&&Groups[1].Count>0&&(World==null||Catalog.At(World.Blue,1).Ammo>0))s.Target=1;
                }
                if(level>=3 && g==4&&dist<9&&Groups[3].Count>0&&Tick-lastCasualty<180)
                {
                    s.Order=Order.Retreat;s.Anchor=Clamp(Groups[3].Center-s.Facing*8);s.Until=Tick+90;
                }
                if(level==4&&g==5&&Tick<91&&Groups[3].Count>0)s.Order=Order.Hold;
                if(level==4&&g==3&&Groups[1].Count>Groups[0].Count&&dist>20)s.Shape=Shape.Loose;
                if(s.Order==Order.Hold)s.Anchor=s.Center;
            }
        }
        void AdvanceGroups()
        {
            for(int i=0;i<3;i++)
            {
                var group=Groups[i];
                if(group.Count==0||group.Order!=Order.Advance)continue;
                float drift=V.Distance(group.Anchor+group.Offset(group.Count/2),group.Center);
                if(drift<6)group.Anchor=Clamp(group.Anchor+group.Facing*.082f);
            }
        }
        void Think(Actor a)
        {
            var s=Groups[a.Group];
            int skill=a.Team==0?1:(int)Difficulty;
            int period=10-skill*2;
            bool refresh=a.Target<0||!Units[a.Target].Alive;
            if(!refresh&&(Tick+a.Id)%period!=0)
            {
                if(a.Mounted)Turn(a,a.Wish.LengthSquared()>.1f?a.Wish:Units[a.Target].P-a.P);
                return;
            }
            a.Decisions++;a.Target=Nearest(a,s.Target);
            var b=Units[a.Target];
            V diff=b.P-a.P;float range=diff.Length();
            V dir=Unit(diff);
            var w=Get(a.Weapon);
            if(w.Speed>0&&!s.Fire&&a.Wind>0){a.Wind=0;a.Cool=4;}
            if(w.Speed>0&&(a.Ammo<=0||range<3.4f||!s.Fire)&&a.Wind==0)
            {a.Weapon=Gear.Sword;w=Get(a.Weapon);}
            else if(a.Weapon==Gear.Sword&&a.Ammo>0&&s.Fire&&range>7&&a.Wind==0)
            {a.Weapon=a.Primary;w=Get(a.Weapon);}
            bool missile=w.Speed>0;
            float reach=missile?w.Reach:w.Reach+b.Radius-.05f;
            V anchor=s.Order==Order.Follow?Units[Leader[a.Team]].P-s.Facing*3:s.Anchor;
            V slot=Clamp(anchor+s.Offset(a.Rank));a.Slot=slot;
            bool close=range<=reach&&b.Climb==0&&!Occluded(a.P,b.P);
            bool locked=s.Order==Order.Hold||s.Order==Order.Move||s.Order==Order.Follow||
                s.Order==Order.Retreat||s.Order==Order.Regroup;
            if(s.Order==Order.Advance)
            {
                locked=range>5;
            }
            V travel=locked?slot-a.P:diff;
            if(!locked&&range>12&&s.Order==Order.Charge)
                travel=Groups[b.Group].Center-a.P+s.Offset(a.Rank)*Math.Min(.65f,(range-12)/40);
            bool route=Route(a,locked?slot:b.P,ref travel);
            if(route&&Occluded(a.P,b.P))close=false;
            a.Wish=travel.LengthSquared()<.36f||close&&!locked?V.Zero:Unit(travel);
            if(locked&&close&&s.Order!=Order.Retreat&&travel.LengthSquared()<3)a.Wish=V.Zero;
            a.Running=!locked&&a.Mounted;
            Turn(a,close?dir:travel.LengthSquared()>.5f?a.Wish:s.GuardFacing(a.Rank));
            a.Blocking=false;
            if(a.Stun>0)return;
            if(a.Wind>0)
            {
                if(skill==4&&b.Blocking&&a.Wind>3&&!a.Feinted){a.Wind=0;a.Cool=3;a.Feinted=true;}
                return;
            }
            if(!missile&&a.Stamina>6&&range<3.5f&&b.Wind>0&&Roll(100)<14+skill*14)
            {
                a.Blocking=true;a.Lane=Roll(5)<=skill?b.Lane:(Lane)Roll(4);return;
            }
            if(!close)
            {
                a.Blocking=(s.Shape==Shape.ShieldWall||s.Shape==Shape.Square)&&a.Shield>0&&a.Stamina>12;
                return;
            }
            if(missile)
            {
                float t=range/w.Speed;
                V predicted=diff+b.Velocity*t;
                int blocker=Trace(a,a.P,a.P+predicted,1.4f,1.15f,.05f,true);
                if(blocker>=0&&Units[blocker].Team==a.Team)
                {
                    if(!locked)a.Wish=Unit(Side(dir)*(a.Id%2==0?1:-1)+dir*.55f);
                    return;
                }
                Start(a,Lane.Thrust,predicted,4.905f*t+(Surface(b.P)-Surface(a.P)-(a.Mounted?1.03f:.18f))/Math.Max(.1f,t));
            }
            else if(V.Dot(dir,a.Facing)>.6f)
            {
                Lane lane=a.Feinted?(Lane)(((int)b.Lane+1)%4):(Lane)Roll(4);
                a.Feinted=false;Start(a,lane,dir,0);
            }
        }
    }
}
