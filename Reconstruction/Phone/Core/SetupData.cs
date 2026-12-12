using System;
using System.IO;
using System.Text;
namespace Iron
{
    // V1 setup IDs are the numeric Gear and Skill entries in Rules.cs.
    public sealed class SetupData
    {
        public int Blue=10,Red=10,Kit,Level=1,Scheme;
        public int LeftRanged=-1,LeftMounted=-1,RightRanged=-1,RightMounted=-1;
        public bool Friendly;
        static bool ValidArmy(int n,int r,int m)=>n>=1&&n<=500&&
            ((r==-1&&m==-1)||(r>=0&&r<=n&&m>=0&&m<=n-r));
        public bool Valid=>ValidArmy(Blue,LeftRanged,LeftMounted)&&ValidArmy(Red,RightRanged,RightMounted)
            &&(uint)Kit<=8&&(uint)Level<=4&&(uint)Scheme<=1;
        public Battle Create(uint seed=73,Scenario scenario=null)
        {
            if(!Valid)throw new InvalidDataException("Invalid setup");
            return new Battle(Blue,Red,(Skill)Level,seed,(Gear)Kit,LeftRanged,LeftMounted,RightRanged,RightMounted,scenario)
                {FriendlyShots=Friendly};
        }
        static uint Sum(byte[] bytes,int count)
        {
            uint h=2166136261;
            for(int i=0;i<count;i++)h=unchecked((h^bytes[i])*16777619);
            return h;
        }
        public void Save(string path)
        {
            if(!Valid)throw new InvalidDataException("Invalid setup");
            string tmp=path+".tmp";
            using(var file=new FileStream(tmp,FileMode.Create,FileAccess.Write,FileShare.None))
            using(var buffer=new MemoryStream())
            using(var w=new BinaryWriter(buffer,Encoding.UTF8,true))
            {
                foreach(int n in new[]{Rules.Schema,Blue,Red,Kit,Level,Scheme,LeftRanged,LeftMounted,RightRanged,RightMounted,Friendly?1:0})w.Write(n);
                w.Write(Sum(buffer.GetBuffer(),(int)buffer.Length));w.Flush();
                buffer.WriteTo(file);file.Flush(true);
            }
            if(File.Exists(path))File.Replace(tmp,path,TryRead(path)!=null?path+".bak":null);
            else File.Move(tmp,path);
        }
        static SetupData TryRead(string path)
        {
            try
            {
                if(!File.Exists(path)||new FileInfo(path).Length!=48)return null;
                byte[] bytes=File.ReadAllBytes(path);
                if(bytes.Length!=48||Sum(bytes,44)!=BitConverter.ToUInt32(bytes,44))return null;
                using var r=new BinaryReader(new MemoryStream(bytes));
                if(r.ReadInt32()!=Rules.Schema)return null;
                var v=new SetupData{Blue=r.ReadInt32(),Red=r.ReadInt32(),Kit=r.ReadInt32(),Level=r.ReadInt32(),Scheme=r.ReadInt32(),
                    LeftRanged=r.ReadInt32(),LeftMounted=r.ReadInt32(),RightRanged=r.ReadInt32(),RightMounted=r.ReadInt32(),Friendly=r.ReadInt32()!=0};
                return v.Valid?v:null;
            }
            catch(IOException){return null;}
            catch(UnauthorizedAccessException){return null;}
        }
        public static SetupData Load(string path)=>TryRead(path)??TryRead(path+".bak");
    }
}
