using System;
namespace Iron
{
    public enum Landscape { Greenfield, Ashen, Ironhold }
    public enum Weather { Clear, Overcast, Rain, Fog }
    public enum Daylight { Dawn, Day, Dusk, Night }
    public readonly struct Troop
    {
        public readonly string Name;
        public readonly Gear Weapon;
        public readonly float Armor, Pace, Shield, Mount;
        public readonly int Ammo;
        public Troop(string n,Gear weapon,float armor,float pace,float shield=0,float mount=0,int ammo=0)
        {Name=n;Weapon=weapon;Armor=armor;Pace=pace;Shield=shield;Mount=mount;Ammo=ammo;}
    }
    public static class Catalog
    {
        public static readonly string[] Factions={"Valtheria","Nordheim","Aurelian","Zaharan","Alturai"};
        public static readonly string[] Nations={"Kingdom of Valtheria","Kingdom of Nordheim","Aurelian Empire","Sultanate of Zaharan","Khanate of Alturai"};
        public static readonly string[] Maps={"Greenfield Plains","Ashen Valley","Ironhold Fortress"};
        public static readonly string[] Leaders={"Aldren","Runa","Severin","Nadir","Temir"};
        public static readonly Troop[] Roster={
            new Troop("Royal Swordsman",Gear.Sword,.43f,.91f,104),
            new Troop("Longbowman",Gear.Bow,.18f,.98f,ammo:22),
            new Troop("Heavy Knight",Gear.Lance,.58f,.92f,94,135),
            new Troop("Shieldbreaker",Gear.Axe,.34f,1.02f),
            new Troop("Huskarl",Gear.Sword,.39f,1,125),
            new Troop("Javelin Warrior",Gear.Javelin,.22f,1.11f,45,0,7),
            new Troop("Imperial Legionary",Gear.Sword,.41f,.96f,116),
            new Troop("Imperial Spearman",Gear.Spear,.36f,.98f,82),
            new Troop("Cataphract",Gear.Mace,.56f,.89f,95,151),
            new Troop("Desert Swordsman",Gear.Sword,.28f,1.15f,72),
            new Troop("Composite Bowman",Gear.Bow,.21f,1.09f,ammo:17),
            new Troop("Mamluk Cavalry",Gear.Sword,.37f,1.05f,80,114),
            new Troop("Steppe Spearman",Gear.Spear,.26f,1.11f,52),
            new Troop("Horse Archer",Gear.Bow,.17f,1.15f,0,87,14),
            new Troop("Steppe Lancer",Gear.Lance,.29f,1.18f,50,99)
        };
        public static Troop At(int faction,int slot)=>Roster[faction*3+slot];
    }
    [Serializable] public sealed class Commander
    {
        public string Name="Aldren";
        public int Face,Body,Hair,Skin,Crest,Helmet=1,Armor=1,Gloves=1,Boots=1;
        public bool Shield=true,Horse;
        public Gear Weapon;
        public bool Valid=>!string.IsNullOrWhiteSpace(Name)&&Name.Length<=20&&(uint)Weapon<9&&
            (!Shield||Rules.OneHand(Weapon))&&(Weapon!=Gear.Lance||Horse)&&
            (uint)Face<3&&(uint)Body<3&&(uint)Hair<3&&(uint)Skin<4&&(uint)Crest<5&&
            (uint)Helmet<3&&(uint)Armor<3&&(uint)Gloves<3&&(uint)Boots<3;
        public void Equip(Gear g){Weapon=g;if(!Rules.OneHand(g))Shield=false;if(g==Gear.Lance)Horse=true;}
        public Commander Copy()=>(Commander)MemberwiseClone();
    }
    [Serializable] public sealed class Scenario
    {
        public int Blue,Red=3,Attacker;
        public Weather Weather;
        public Landscape Map;
        public Daylight Light=Daylight.Day;
        public Commander Player=new Commander(),Enemy=new Commander{Name="Nadir",Weapon=Gear.Mace};
        public int BlueStart=1,RedStart=1;
        // Each formation can trade protection for speed, or use its role-specific alternate.
        public int[] Variant=new int[6];
        static readonly Gear[] Secondary={Gear.Mace,Gear.Crossbow,Gear.Sword,
            Gear.Greatsword,Gear.Axe,Gear.Javelin,Gear.Mace,Gear.Spear,Gear.Lance,
            Gear.Axe,Gear.Crossbow,Gear.Spear,Gear.Spear,Gear.Bow,Gear.Lance};
        public Gear Kit(int team,int slot)
        {
            int k=Faction(team)*3+slot;
            return Variant[team*3+slot]==2?Secondary[k]:Catalog.Roster[k].Weapon;
        }
        public bool OptionsValid=>Variant!=null&&Variant.Length==6&&Array.TrueForAll(Variant,x=>(uint)x<=2);
        public bool Valid=>OptionsValid&&(uint)Blue<5&&(uint)Red<5&&(uint)Attacker<=1&&(uint)Map<3&&(uint)Weather<4&&
            (uint)Light<4&&(uint)BlueStart<3&&(uint)RedStart<3&&Player!=null&&Enemy!=null&&Player.Valid&&Enemy.Valid;
        public int Faction(int team)=>team==0?Blue:Red;
        public Scenario Copy(){var q=(Scenario)MemberwiseClone();q.Variant=(int[])Variant.Clone();q.Player=Player.Copy();q.Enemy=Enemy.Copy();return q;}
        public void Equip(Actor a)
        {
            int f=Faction(a.Team);int slot=a.Group%3;
            a.Model=f*4+(a.Commander?3:slot);
            if(a.Commander)
            {
                var lead=a.Team==0?Player:Enemy;a.Primary=a.Weapon=lead.Weapon;
                a.Shield=lead.Shield?100:0;a.Horse=lead.Horse?115:0;
                a.Ammo=lead.Weapon==Gear.Javelin?6:Rules.Get(lead.Weapon).Speed>0?18:0;
                a.Armor=.17f+.125f*lead.Armor+.045f*lead.Helmet+.015f*(lead.Gloves+lead.Boots);
                a.Pace=1.05f-.07f*lead.Armor+.026f*lead.Boots;a.HP=140;
            }
            else
            {
                var t=Catalog.At(f,slot);a.Primary=a.Weapon=Kit(a.Team,slot);a.Armor=t.Armor;a.Shield=t.Shield;
                a.Horse=t.Mount;a.Pace=t.Pace;a.Ammo=t.Ammo;
                if(Variant[a.Group]==1){a.Pace*=1.09f;a.Armor-=.08f;}
                if(Variant[a.Group]==2)
                {
                    if(a.Weapon==t.Weapon)
                    {
                        if(t.Ammo>0)a.Ammo+=4;
                        else a.Armor+=.065f;
                        a.Pace*=.93f;
                    }
                    if(!Rules.OneHand(a.Weapon))a.Shield=0;
                }
            }
            a.Mounted=a.Horse>0;
        }
    }
}
