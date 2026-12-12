using System;
using System.Collections.Generic;
namespace Iron
{
    // Isolated traversal spike. Crossing is a capacity-limited directed link.
    public sealed class Breach
    {
        readonly Queue<int> queue=new Queue<int>();
        readonly HashSet<int> waiting=new HashSet<int>();
        public int Gate {get;private set;}=120;
        public int Climber {get;private set;}=-1;
        public bool Open=>Gate==0;
        int remaining, cooldown;
        public bool Ram(int occupants,bool docked)
        {
            if(Open||!docked||occupants<2||cooldown>0)return false;
            Gate=Math.Max(0,Gate-30);cooldown=30;return true;
        }
        public void Strike(int crew)
        {
            if(crew>0)Gate=Math.Max(0,Gate-Math.Min(30,crew*15));
        }
        public bool Queue(Actor a)
        {
            if(a.Mounted||!a.Alive||!waiting.Add(a.Id))return false;
            queue.Enqueue(a.Id);return true;
        }
        public int Next=>Climber>=0?Climber:queue.Count>0?queue.Peek():-1;
        public int Progress=>Climber<0?0:60-remaining;
        public int Step(Actor[] units,bool allowClimb=true)
        {
            if(cooldown>0)cooldown--;
            if(!allowClimb)return -1;
            if(Climber<0&&queue.Count>0){Climber=queue.Dequeue();remaining=60;}
            if(Climber<0)return -1;
            int id=Climber;
            bool valid=units[id].Alive&&!units[id].Mounted;
            if(valid&&--remaining>0)return -1;
            waiting.Remove(id);Climber=-1;return valid?id:-1;
        }
    }
}
