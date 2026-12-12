using System;
using V=System.Numerics.Vector3;
namespace Iron
{
    // Optional render-only Verlet puppet. Never writes into Battle.
    public sealed class Fall
    {
        public readonly V[] Points=new V[7];
        readonly V[] previous=new V[7];
        static readonly V[] rest={
            new V(0,.86f,0),new V(0,1.42f,0),new V(0,1.72f,.06f),
            new V(-.41f,.89f,0),new V(.41f,.89f,0),new V(-.18f,.1f,-.08f),new V(.18f,.1f,.08f)};
        public static readonly int[] Parent={0,0,1,1,1,0,0};
        public int Team {get;private set;}
        public bool Active {get;private set;}
        int start,tick;
        public void Clear()=>Active=false;
        public void Drop(Actor a,int now)
        {
            Active=true;Team=a.Team;start=tick=now;
            V o=new V(a.P.X,a.Mounted?.76f:0,a.P.Y);
            V dir=new V(a.Facing.X,0,a.Facing.Y),side=new V(dir.Z,0,-dir.X);
            V momentum=new V(a.Velocity.X,0,a.Velocity.Y)*.36f;
            V roll=side*((a.Id%3-1)*1.2f)+dir*(a.Id%2==0?-1.9f:1.9f);
            for(int i=0;i<7;i++)
            {
                var v=rest[i];
                Points[i]=o+side*v.X+V.UnitY*v.Y+dir*v.Z;
                previous[i]=Points[i]-(momentum+roll*v.Y)/30;
            }
        }
        void Tie(int i,int j)
        {
            var d=Points[j]-Points[i];
            float len=d.Length();
            if(len<.00001f)return;
            V shift=d*((len-V.Distance(rest[i],rest[j]))*.5f/len);
            Points[i]+=shift;Points[j]-=shift;
        }
        public void Advance(int now)
        {
            if(!Active)return;
            while(tick<now&&tick-start<80)
            {
                tick++;
                for(int i=0;i<7;i++)
                {
                    V p=Points[i];
                    Points[i]+=(p-previous[i])*(p.Y<.16f?.68f:.977f)-V.UnitY*(9.81f/900);
                    previous[i]=p;
                }
                for(int repeat=0;repeat<4;repeat++)
                {
                    for(int i=1;i<7;i++)Tie(Parent[i],i);
                    Tie(0,2);Tie(3,4);Tie(5,6);
                    for(int i=0;i<7;i++)Points[i].Y=Math.Max(Points[i].Y,i==2?.16f:.11f);
                }
            }
            if(now-start>450)Active=false;
        }
    }
}
