using Godot;
using Iron;
using System;
public partial class Hud:Control
{
    public Field Game;
    public override void _Draw()=>Game.UI();
}
public partial class Field
{
    Font bold,display;
    static readonly Color ink=C("111211"),panel=C("1a211ff2"),gold=C("dfbb79"),paper=C("faf1dc"),muted=C("bdc6bd"),red=C("ff9b8b"),blue=C("90d6ff");
    static readonly string[] positions={"West","Centre","East"},levels={"Light","Medium","Heavy"},variants={"Standard","Light","Alternate"};
    void Box(float x,float y,float w,float h,Color color,float width=0){
        if(testingTap)return;
        var rect=new Rect2(x,y,w,h);
        if(width==0&&color==panel&&w>40&&h>30)hud.DrawStyleBox(PanelStyle(),rect);
        else hud.DrawRect(rect,color,width==0,width==0?-1:width);
    }
    void Text(string s,float x,float y,float w,int size,Color color,bool title=false,bool left=false)
    {
        if(testingTap)return;
        Font font=title?display:bold;
        size=FitText(font,s,w,size,title);
        hud.DrawString(font,new Vector2(x,y+size*.32f),s,left?HorizontalAlignment.Left:HorizontalAlignment.Center,w,size,color);
    }
    void Btn(int x,int y,int w,int h,string label,Action action,bool lit=false,int size=24,bool immediate=false,int slot=-1)
    {
        var rect=slot<0?new Rect2(x,y,w,h):BattleControlRect(slot,new Rect2(x,y,w,h));
        if(testingTap){
            if(picked==null&&rect.HasPoint(tap)){picked=action;pickedBounds=rect;pickedImmediate=immediate;}return;
        }
        bool pressed=ButtonHeld(rect);
        float alpha=slot<0?1:Math.Max(.55f,profile.Layout[slot].Alpha*.01f);
        PaintButton(rect,label,lit,pressed,size,alpha);
    }
    void Title(string name,string subtitle){
        Box(-900,-900,3080,2520,C("0b100fe9"));
        Box(98,34,64,3,gold);Text(name,96,77,920,58,paper,true,true);
        Text(subtitle,99,120,1060,24,muted,false,true);
        Box(98,145,1084,1,C("786546"));Box(98,145,144,3,gold);
        Btn(1032,46,150,60,"BACK",Back);
    }
    void Row(int x,int y,string key,string value,Action act,int width=520)
    {
        Text(key,x,y+29,width*.42f,25,muted,false,true);
        Btn(x+(int)(width*.42f),y,(int)(width*.58f),58,value,act);
    }
    void Open(Page p){backPage=page;Show(p);}
    void Faction(int t){
        var c=t==0?scene.Player:scene.Enemy;int v=(scene.Faction(t)+1)%5;
        c.Name=Catalog.Leaders[v];if(t==0)scene.Blue=v;else scene.Red=v;Preview();
    }
    void Army(int t){team=t;Show(Page.Army);}
    void Change(int slot,int delta)
    {
        int n=team==0?setup.Blue:setup.Red;
        int r=team==0?setup.LeftRanged:setup.RightRanged,m=team==0?setup.LeftMounted:setup.RightMounted;
        if(r<0){r=n*35/100;m=n/4;}
        if(slot==0){n=Math.Clamp(n+delta,1,500);r=m=-1;}
        if(slot==1)r=Math.Clamp(r+delta,0,n-m);
        if(slot==2)m=Math.Clamp(m+delta,0,n-r);
        if(team==0){setup.Blue=n;setup.LeftRanged=r;setup.LeftMounted=m;}
        else{setup.Red=n;setup.RightRanged=r;setup.RightMounted=m;}
    }
    void CountRow(int y,string name,int n,int slot)
    {
        Text(name,105,y+30,246,26,paper,false,true);
        int x=358;
        foreach(int i in new[]{-50,-10,-1,0,1,10,50}){
            if(i==0)Text(n.ToString(),x,y+29,118,34,gold);
            else Btn(x,y,107,58,i>0?"+"+i:i.ToString(),()=>Change(slot,i));
            x+=117;
        }
    }
    void Armies()
    {
        int n=team==0?setup.Blue:setup.Red;
        int r=team==0?setup.LeftRanged:setup.RightRanged,m=team==0?setup.LeftMounted:setup.RightMounted;
        if(r<0){r=n*35/100;m=n/4;}
        Title(Catalog.Nations[scene.Faction(team)],"ROSTER   /   Changing total resets the split. Reserve soldiers fill the first company.");
        CountRow(167,"Total soldiers",n,0);CountRow(239,"Second company",r,1);CountRow(311,"Third company",m,2);
        for(int j=0;j<3;j++){
            int s=j,k=team*3+j,x=100+j*365;
            Box(x,397,348,169,panel);
            Text((j==0?n-r-m:j==1?r:m)+"   "+Catalog.At(scene.Faction(team),j).Name,x+5,430,338,26,paper);
            Text(scene.Kit(team,j).ToString(),x,469,348,23,gold);
            Btn(x+12,497,324,55,variants[scene.Variant[k]],()=>scene.Variant[k]=(scene.Variant[k]+1)%3);
        }
        Btn(100,598,335,65,"Start   /   "+positions[team==0?scene.BlueStart:scene.RedStart],()=>{
            if(team==0)scene.BlueStart=(scene.BlueStart+1)%3;else scene.RedStart=(scene.RedStart+1)%3;});
        Btn(462,598,355,65,"Edit commander",()=>{Preview();backPage=Page.Army;Show(Page.Hero);});
        Btn(842,598,339,65,"DONE",Back,true);
    }
    void HeroMenu()
    {
        var a=team==0?scene.Player:scene.Enemy;
        Box(568,-600,1680,2100,C("071420ec"));
        Text(a.Name,615,73,375,61,paper,true,true);Btn(1032,45,150,58,"DONE",Back,true);
        Text(Catalog.Nations[scene.Faction(team)],617,125,540,24,gold,false,true);
        Row(618,158,"Weapon",a.Weapon.ToString(),()=>{a.Equip((Gear)(((int)a.Weapon+1)%9));if(team==0)setup.Kit=(int)a.Weapon;Preview();},563);
        Row(618,231,"Shield",a.Shield?"Equipped":"Off",()=>{if(Rules.OneHand(a.Weapon))a.Shield=!a.Shield;else Say("Choose a one-handed weapon");Preview();},563);
        Row(618,304,"Mount",a.Horse?"Mounted":"On foot",()=>{if(a.Weapon!=Gear.Lance)a.Horse=!a.Horse;else Say("Lance requires a horse");Preview();},563);
        Row(618,377,"Armour",levels[a.Armor],()=>{a.Armor=(a.Armor+1)%3;Preview();},563);
        Row(618,450,"Helmet",levels[a.Helmet],()=>{a.Helmet=(a.Helmet+1)%3;Preview();},563);
        Row(618,523,"Gloves",levels[a.Gloves],()=>{a.Gloves=(a.Gloves+1)%3;Preview();},563);
        Row(618,596,"Boots",levels[a.Boots],()=>{a.Boots=(a.Boots+1)%3;Preview();},563);
        Box(92,604,390,58,panel);
        Text($"Protection {preview.Armor*100:0}%     /     Pace {preview.Pace*100:0}%",92,632,390,24,gold);
    }
    void Settings()
    {
        Title("Settings","Adjust performance, controls and audio. Changes are saved locally.");
        int[] o=profile.Options;
        AdjustRow(100,170,"Graphics",Profile.Quality[o[0]],d=>{profile.Preset(Math.Clamp(o[0]+d,0,5));Apply();});
        AdjustRow(100,248,"Frame limit",o[1]==5?"Uncapped":Profile.Rates[o[1]]+" FPS",d=>{o[1]=Math.Clamp(o[1]+d,0,5);Apply();});
        AdjustRow(100,326,"Resolution",o[2]+"%",d=>{o[2]=Math.Clamp(o[2]+5*d,50,100);Apply();});
        AdjustRow(100,404,"Look speed",o[15]+"%",d=>o[15]=Math.Clamp(o[15]+20*d,20,180));
        Row(100,482,"Vertical aim",o[16]==1?"Inverted":"Normal",()=>o[16]=1-o[16]);
        AdjustRow(660,170,"Music",o[12]+"%",d=>{o[12]=Math.Clamp(o[12]+10*d,0,100);Apply();});
        AdjustRow(660,248,"Effects",o[13]+"%",d=>{o[13]=Math.Clamp(o[13]+10*d,0,100);Play("Metal",fx);});
        AdjustRow(660,326,"Orders",o[14]+"%",d=>{o[14]=Math.Clamp(o[14]+10*d,0,100);Play("Order0",voice,14);});
        Row(660,404,"Attacks",setup.Scheme==0?"Swipe":"Four buttons",()=>setup.Scheme=1-setup.Scheme);
        Row(660,482,"Show FPS",o[18]==0?"Off":"On",()=>o[18]=1-o[18]);
        Btn(100,593,520,68,"CUSTOMIZE COMBAT HUD",()=>Show(Page.HudLayout));
        Btn(660,593,520,68,"SAVE & RETURN",Back,true);
    }
    public void UI()
    {
        switch(page){
        case Page.Home:
            Box(575,-800,1900,2400,C("0b100feb"));
            Box(575,-800,2,2400,C("8e7147"));Box(593,32,2,656,C("372e20"));
            Text("THE ART OF COMMAND",650,51,550,21,muted);
            Text("I R O N",650,99,550,48,gold,true);Text("SOVEREIGN",624,169,604,93,paper,true);
            Box(707,222,440,1,C("8e7147"));Box(864,221,126,3,gold);
            Btn(686,254,476,87,"CUSTOM BATTLE",()=>Show(Page.Setup),true,30);
            Btn(686,351,476,76,"FIELD TRAINING",()=>Start(true));
            Btn(686,437,230,63,"COMMANDER",()=>{team=0;Preview();Open(Page.Hero);});
            Btn(932,437,230,63,"SETTINGS",()=>Open(Page.Settings));
            Btn(686,515,230,63,"SERVICE RECORD",()=>Show(Page.Record));
            Btn(932,515,230,63,"HOW TO PLAY",()=>Open(Page.Guide));
            Text("OFFLINE  /  COMMAND EDITION  0.5.0",686,637,476,20,muted);
            Box(80,581,410,90,panel);Text("YOUR COMMANDER",96,600,378,18,muted,false,true);Text(scene.Player.Name+"  /  "+Catalog.Factions[scene.Blue],96,638,378,30,gold,false,true);
            break;
        case Page.Setup:
            Title("Custom Battle","Set both armies, then deploy your companies. Each force includes one additional commander.");
            Row(100,167,"Battlefield",Catalog.Maps[(int)scene.Map],()=>scene.Map=(Landscape)(((int)scene.Map+1)%3));
            Row(100,244,"Weather",scene.Weather.ToString(),()=>scene.Weather=(Weather)(((int)scene.Weather+1)%4));
            Row(100,321,"Time",scene.Light.ToString(),()=>scene.Light=(Daylight)(((int)scene.Light+1)%4));
            Row(100,398,"Difficulty",((Skill)setup.Level).ToString(),()=>setup.Level=(setup.Level+1)%5);
            Row(100,475,"Friendly fire",setup.Friendly?"On":"Off",()=>setup.Friendly=!setup.Friendly);
            Row(660,167,"Your faction",Catalog.Factions[scene.Blue],()=>Faction(0));
            Btn(660,244,520,58,"BLUE    /    "+setup.Blue+" SOLDIERS     +     "+scene.Player.Name,()=>Army(0));
            Row(660,321,"Opponent",Catalog.Factions[scene.Red],()=>Faction(1));
            Btn(660,398,520,58,"RED    /    "+setup.Red+" SOLDIERS     +     "+scene.Enemy.Name,()=>Army(1));
            if(scene.Map==Landscape.Ironhold)Row(660,475,"Besieger",scene.Attacker==0?"Blue":"Red",()=>scene.Attacker=1-scene.Attacker);
            if(setup.Blue+setup.Red>200)Text("Large armies can lower FPS and increase heat.",99,555,1080,21,red);
            Btn(100,584,520,76,"EDIT YOUR COMMANDER",()=>{team=0;Preview();Open(Page.Hero);});
            Btn(660,584,520,76,"DEPLOY",()=>Start(false),true,31);break;
        case Page.Army:Armies();break;
        case Page.Hero:HeroMenu();break;
        case Page.Settings:Settings();break;
        case Page.HudLayout:LayoutEditor();break;
        case Page.Record:
            Title("Service Record","CUSTOM BATTLES   /   Training sessions do not count");
            var p=profile;
            string[] labels={"VICTORIES","DEFEATS","DRAWS","PERSONAL KILLS","ABANDONED"};
            int[] values={p.Wins,p.Losses,p.Draws,p.Kills,p.Abandoned};
            for(int i=0;i<5;i++){int x=98+i*220;Box(x,242,204,224,panel);Text(values[i].ToString(),x,326,204,74,gold,true);Text(labels[i],x+4,409,196,23,paper);}break;
        case Page.Guide:
            Title("Field Manual","BLUE IS YOUR ARMY    /    Win by eliminating the opposing force.");
            string[] tips={"MOVE    /    Use the left stick. Drag the open area to aim. Tap RUN to toggle sprint.",
            "STRIKE    /    Tap to attack or swipe from the button to choose a direction. Hold GUARD to defend.",
            "LOADOUT    /    SWAP switches to a sword and back. FEINT cancels a wind-up. RIDE toggles a nearby mount.",
            "ORDERS    /    Pick a company. MOVE and FACE need a second tap on the battlefield.",
            "SIEGE    /    Hold USE at a ladder or ram. Lead your troops through the breach or defend the gate.",
            "CAMERA    /    Chase, first person and overhead give you control. Watch, free and cinema enable AI.",
            "SUCCESSION    /    If you fall, choose a surviving ally. You can also watch the rest of the battle."};
            for(int i=0;i<tips.Length;i++){Box(98,166+i*70,1084,61,panel);Text(tips[i],119,196+i*70,1042,23,paper,false,true);}break;
        case Page.Exit:
            Title("Leave Iron Sovereign?","Your settings and record are stored on this device.");
            Btn(382,340,249,72,"STAY",Back,true);Btn(650,340,249,72,"EXIT",Leave);break;
        default:MatchUI();break;
        }
        if(messageTime>0){
            Box(286,86,708,49,panel);Box(286,86,4,49,gold);
            Text(notice,301,110,678,24,paper);
        }
    }
}
