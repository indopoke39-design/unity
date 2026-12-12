using System;
using System.IO;
using System.Text;
namespace Iron
{
    public struct HudSlot
    {
        public int X,Y,Size,Alpha;
        public bool Valid=>Math.Abs((long)X)<=1280&&Math.Abs((long)Y)<=720&&Size>=50&&Size<=170&&Alpha>=0&&Alpha<=100;
        public static HudSlot Default=>new HudSlot{Size=100,Alpha=100};
    }
    public sealed class Profile
    {
        public const int Buttons=54;
        public readonly HudSlot[] Layout=new HudSlot[Buttons*3];
        public readonly int[] Options={1,2,75,1,1,1,1,1,1,1,1,100,40,80,90,100,0,10,0,0,1,0};
        public static readonly int[] Maximum={5,5,100,5,3,5,5,3,5,5,1,100,100,100,100,180,1,30,1,1,5,1};
        public static readonly string[] Quality={"Low","Medium","High","Very High","Extreme High","Max"};
        public static readonly int[] Rates={30,45,60,90,120,0};
        public Scenario World=new Scenario();
        public SetupData Setup=new SetupData();
        public int Wins,Losses,Draws,Abandoned,Kills,Last,Sequence;
        public const int ActionCount=45;
        readonly byte[] bindings=new byte[ActionCount];
        public int Binding(int i)=>bindings[i];
        static int Family(int n)=>n>=4&&n<7?4:n>=7&&n<11?7:n>=27&&n<40?27:-1;
        public bool Rebind(int slot,int action)
        {
            if(Family(slot)<0||Family(slot)!=Family(action))return false;
            int old=Array.IndexOf(bindings,(byte)action);
            if(old<0)return false;
            bindings[old]=bindings[slot];bindings[slot]=(byte)action;return true;
        }
        public Profile(){Preset(1);ResetLayout();}
        public void ResetLayout()
        {
            for(int i=0;i<Layout.Length;i++)Layout[i]=HudSlot.Default;
            for(byte i=0;i<ActionCount;i++)bindings[i]=i;
            Options[19]=0;
        }
        public void Preset(int q)
        {
            if((uint)q>5)throw new ArgumentOutOfRangeException();
            Options[0]=q;Options[2]=new[]{60,75,90,100,100,100}[q];
            Options[3]=Options[5]=Options[6]=Options[8]=Options[9]=Options[20]=q;
            Options[4]=new[]{3,2,2,1,1,0}[q];Options[7]=Math.Min(3,(q+1)/2);
        }
        public bool Valid
        {
            get
            {
                if(!World.Valid||!Setup.Valid||Options[2]<50||Options[15]<20||Last<0||Last>Sequence||
                    Wins<0||Losses<0||Draws<0||Abandoned<0||Kills<0)return false;
                for(int i=0;i<Options.Length;i++)if((uint)Options[i]>Maximum[i])return false;
                foreach(var s in Layout)if(!s.Valid)return false;
                ulong used=0;
                for(int i=0;i<bindings.Length;i++)
                {
                    int v=bindings[i];
                    if(v>=ActionCount||v!=i&&(Family(i)<0||Family(i)!=Family(v))||(used&(1UL<<v))!=0)return false;
                    used|=1UL<<v;
                }
                return true;
            }
        }
        public int Begin()=>++Sequence;
        public bool Record(int id,Outcome end,int kills,bool quit=false)
        {
            if(id<=Last||id!=Sequence||kills<0||(uint)end>3||end==Outcome.Pending&&!quit)return false;
            if(quit)Abandoned++;
            else if(end==Outcome.Victory)Wins++;
            else if(end==Outcome.Defeat)Losses++;
            else Draws++;
            Last=id;Kills+=kills;return true;
        }
        static uint Hash(byte[] b,int count)
        {
            uint h=2166136261;
            for(int i=0;i<count;i++)h=unchecked((h^b[i])*16777619);
            return h;
        }
        public void Save(string path)
        {
            if(!Valid)throw new InvalidDataException("Invalid profile");
            var s=Setup;var q=World;
            using var mem=new MemoryStream();using var w=new BinaryWriter(mem,Encoding.UTF8,true);
            foreach(int v in new[]{3,s.Blue,s.Red,s.Kit,s.Level,s.Scheme,s.LeftRanged,s.LeftMounted,s.RightRanged,s.RightMounted,
                q.Blue,q.Red,q.Attacker,(int)q.Weather,(int)q.Map,(int)q.Light,q.BlueStart,q.RedStart,
                Wins,Losses,Draws,Abandoned,Kills,Last,Sequence})w.Write(v);
            w.Write(s.Friendly);foreach(int v in q.Variant)w.Write(v);
            foreach(var c in new[]{q.Player,q.Enemy})
            {
                w.Write(c.Name);
                foreach(int v in new[]{c.Face,c.Body,c.Hair,c.Skin,c.Crest,c.Helmet,c.Armor,c.Gloves,c.Boots,(int)c.Weapon})w.Write(v);
                w.Write(c.Shield);w.Write(c.Horse);
            }
            foreach(int v in Options)w.Write(v);
            foreach(var t in Layout){w.Write(t.X);w.Write(t.Y);w.Write(t.Size);w.Write(t.Alpha);}
            w.Write(bindings);
            w.Flush();w.Write(Hash(mem.GetBuffer(),(int)mem.Length));w.Flush();
            string tmp=path+".tmp";
            using(var file=File.Open(tmp,FileMode.Create,FileAccess.Write)){mem.WriteTo(file);file.Flush(true);}
            if(File.Exists(path))File.Replace(tmp,path,Read(path)==null?null:path+".bak");
            else File.Move(tmp,path);
        }
        static Profile Read(string path)
        {
            try
            {
                if(!File.Exists(path)||new FileInfo(path).Length>16384)return null;
                byte[] b=File.ReadAllBytes(path);
                if(b.Length<32||Hash(b,b.Length-4)!=BitConverter.ToUInt32(b,b.Length-4))return null;
                using var r=new BinaryReader(new MemoryStream(b));
                int I()=>r.ReadInt32();
                int version=I();if(version!=2&&version!=3)return null;
                var p=new Profile();
                p.Setup=new SetupData{Blue=I(),Red=I(),Kit=I(),Level=I(),Scheme=I(),LeftRanged=I(),LeftMounted=I(),RightRanged=I(),RightMounted=I()};
                p.World=new Scenario{Blue=I(),Red=I(),Attacker=I(),Weather=(Weather)I(),Map=(Landscape)I(),Light=(Daylight)I(),BlueStart=I(),RedStart=I()};
                p.Wins=I();p.Losses=I();p.Draws=I();p.Abandoned=I();p.Kills=I();p.Last=I();p.Sequence=I();
                p.Setup.Friendly=r.ReadBoolean();for(int i=0;i<6;i++)p.World.Variant[i]=I();
                foreach(var c in new[]{p.World.Player,p.World.Enemy})
                {
                    c.Name=r.ReadString();
                    c.Face=I();c.Body=I();c.Hair=I();c.Skin=I();c.Crest=I();c.Helmet=I();c.Armor=I();c.Gloves=I();c.Boots=I();c.Weapon=(Gear)I();
                    c.Shield=r.ReadBoolean();c.Horse=r.ReadBoolean();
                }
                for(int i=0;i<p.Options.Length;i++)p.Options[i]=I();
                for(int i=0;i<p.Layout.Length;i++)p.Layout[i]=new HudSlot{X=I(),Y=I(),Size=I(),Alpha=I()};
                if(version==3)for(int i=0;i<ActionCount;i++)p.bindings[i]=r.ReadByte();
                return p.Valid&&r.BaseStream.Position==b.Length-4?p:null;
            }
            catch(Exception e) when(e is IOException||e is UnauthorizedAccessException||e is FormatException||e is ArgumentException){return null;}
        }
        public static bool TryLoad(string path,out Profile p){p=Read(path)??Read(path+".bak");return p!=null;}
        public static Profile Load(string path,string legacy=null)
        {
            var p=Read(path)??Read(path+".bak");if(p!=null)return p;
            p=new Profile();
            if(!string.IsNullOrEmpty(legacy))
            {
                var old=SetupData.Load(legacy);
                if(old!=null){p.Setup=old;p.World.Player.Equip((Gear)old.Kit);}
            }
            return p;
        }
    }
}
