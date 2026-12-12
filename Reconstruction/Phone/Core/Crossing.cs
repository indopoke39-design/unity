using System;
using V=System.Numerics.Vector2;
namespace Iron
{
    // A standalone two-way test course. The wall follows Y=0. The ramp behind
    // the ladder joins the courtyard. This is not the production fortress map.
    public sealed class Crossing
    {
        public readonly Breach Links=new Breach();
        public const float HalfGate=2.1f, LadderX=7, Height=5;
        public float RamY {get;private set;}=-8;
        public int Crew {get;private set;}
        public int Completed {get;private set;}
        readonly float[] elevation;
        readonly bool[] queued,descending;
        readonly Actor[] actors;
        public Crossing(Actor[] units)
        {
            actors=units;elevation=new float[units.Length];queued=new bool[units.Length];descending=new bool[units.Length];
            for(int k=0;k<units.Length;k++)if(units[k].Id!=k)throw new ArgumentException("Invalid actor index");
        }
        public float Level(int id)=>elevation[id];
        public bool Visible(V from,V to)
        {
            if(from.Y*to.Y>0)return true;
            if(!Links.Open||Math.Abs(to.Y-from.Y)<.0001f)return false;
            float t=-from.Y/(to.Y-from.Y);
            return Math.Abs(from.X+t*(to.X-from.X))<=HalfGate;
        }
        public bool Move(int id,V to)
        {
            var u=actors[id];
            if(!u.Alive||queued[id]||Rules.Clamp(to)!=to||V.Distance(to,u.P)>.33f)return false;
            if(Math.Abs(to.Y)<u.Radius+.1f&&(!Links.Open||Math.Abs(to.X)>HalfGate-u.Radius))return false;
            foreach(var a in actors)
                if(a.Alive&&a!=u&&V.Distance(to,a.P)<u.Radius+a.Radius)return false;
            u.Previous=u.P;u.P=to;return true;
        }
        public bool Join(int id)
        {
            var a=actors[id];
            if(queued[id]||Math.Abs(a.P.X-LadderX)>.6f||Math.Abs(a.P.Y)<.5f||Math.Abs(a.P.Y)>1.8f||!Links.Queue(a))return false;
            queued[id]=true;descending[id]=a.P.Y>0;return true;
        }
        public void Step()
        {
            Crew=0;
            foreach(var a in actors)
                if(a.Alive&&!a.Mounted&&a.Team==0&&!queued[a.Id]&&V.Distance(a.P,new V(0,RamY))<1.65f)Crew++;
            if(Crew>=2&&!Links.Open)
            {
                RamY=Math.Min(-1.5f,RamY+.04f);
                Links.Ram(Crew,RamY>=-1.5f);
            }
            int id=Links.Next;
            if(id>=0)
            {
                var u=actors[id];
                if(u.Alive&&!u.Mounted)
                {
                    V exit=new V(LadderX,descending[id]?-.65f:.65f);
                    bool blocked=false;
                    foreach(var a in actors)
                        if(a.Alive&&u!=a&&V.Distance(exit,a.P)<a.Radius+u.Radius){blocked=true;break;}
                    if(blocked){Links.Step(actors,false);return;}
                    u.Previous=u.P;
                    float t=(Links.Progress+1)/60f;
                    elevation[id]=Height*(1-Math.Abs(2*t-1));
                    u.P=V.Lerp(u.P,exit,1f/(60-Links.Progress));
                }
                else {queued[id]=false;elevation[id]=0;}
            }
            int landed=Links.Step(actors);
            if(landed>=0){queued[landed]=false;elevation[landed]=0;Completed++;}
        }
    }
}
