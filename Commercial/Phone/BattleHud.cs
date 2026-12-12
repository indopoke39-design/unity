using System;
using Godot;
using Iron;
public partial class Field
{
    static readonly string[] cameras={"Chase","First person","Overhead","Watch AI","Free AI","Cinema AI"};
    static readonly string[] roads={"Auto","Gate","West ladder","East ladder"};
    void Radar()
    {
        if(testingTap||lens>=3)return;
        var centre=new Vector2(1163,202);
        hud.DrawCircle(centre,91,C("101713df"));
        hud.DrawArc(centre,91,0,Mathf.Tau,48,gold,2,true);
        hud.DrawArc(centre,58,0,Mathf.Tau,40,C("6a75636b"),1,true);
        hud.DrawArc(centre,29,0,Mathf.Tau,32,C("6a75636b"),1,true);
        hud.DrawLine(centre+new Vector2(-85,0),centre+new Vector2(85,0),C("77846d50"),1,true);
        hud.DrawLine(centre+new Vector2(0,-85),centre+new Vector2(0,85),C("77846d50"),1,true);
        var right=Rules.Side(forward);
        foreach(var a in game.Units){
            if(!a.Alive||a.Id==game.Player)continue;
            var offset=a.P-hero.P;
            Vector2 point=new Vector2(System.Numerics.Vector2.Dot(offset,right),-System.Numerics.Vector2.Dot(offset,forward));
            point*=1.3f;
            if(point.LengthSquared()>85*85&&!a.Commander)continue;
            point=point.LimitLength(85);
            hud.DrawCircle(centre+point,a.Commander?5:2.6f,a.Team==0?blue:red);
            if(a.Commander)hud.DrawArc(centre+point,7,0,Mathf.Tau,16,paper,1,true);
        }
        hud.DrawColoredPolygon(new Vector2[]{centre+new Vector2(0,-10),centre+new Vector2(-6,6),centre+new Vector2(6,6)},gold);
    }
    void MatchUI()
    {
        if(page==Page.Pause){
            Title("Paused",Catalog.Maps[(int)scene.Map]+"    /    "+game.Phase);
            Btn(376,183,528,70,"RESUME",Back,true);
            Btn(376,265,528,70,"SETTINGS",()=>Open(Page.Settings));
            Btn(376,347,528,70,"FIELD MANUAL",()=>Open(Page.Guide));
            Btn(376,429,528,70,"RESTART",()=>{Finish(true);Start(practice);});
            Btn(376,511,528,70,"RETURN TO TITLE",()=>{Finish(true);Home();});return;
        }
        if(page==Page.Orders){Orders();return;}
        if(game.Phase==Stage.Result){
            Title(game.Result.ToString(),(practice?"TRAINING    /    ":"")+Catalog.Maps[(int)scene.Map]+"    /    "+game.Tick/1800+"m "+game.Tick/30%60+"s");
            for(int i=0;i<2;i++){
                int x=101+i*555;
                Box(x,191,525,218,panel);
                Text(Catalog.Nations[scene.Faction(i)],x,242,525,36,i==0?blue:red,true);
                Text(game.Live[i]+"  remaining",x,310,525,34,paper);
                Text(((i==0?(practice?7:setup.Blue+1):game.Units.Length-(practice?7:setup.Blue+1))-game.Live[i])+"  fallen",x,362,525,25,muted);
            }
            Text("Personal kills    /    "+score,220,475,840,30,gold);
            Btn(178,550,450,80,"RETURN TO TITLE",Home);Btn(651,550,450,80,"REMATCH",()=>Start(practice),true);return;
        }
        if(game.Phase==Stage.Choose){
            Title("Choose a new soldier","Take control of any surviving ally to continue.");
            int i=0;
            foreach(var a in game.Units)if(a.Team==0&&a.Alive){
                int slot=i++-selectPage*8;if(slot<0||slot>=8)continue;
                Btn(100+slot%2*548,173+slot/2*92,531,76,"#"+a.Id+"   "+Catalog.At(scene.Blue,a.Group%3).Name+"    /    "+(int)a.HP+" HP    /    "+a.Weapon,
                    ()=>{game.Possess(a.Id);Lens(0);yaw=MathF.Atan2(a.Facing.X,a.Facing.Y);});
            }
            if(selectPage>0)Btn(100,570,200,64,"PREVIOUS",()=>selectPage--);
            Btn(373,570,534,64,"WATCH BATTLE",()=>{game.Possess(game.Leader[0]);Lens(3);},true);
            if(i>(selectPage+1)*8)Btn(978,570,200,64,"NEXT",()=>selectPage++);return;
        }
        Btn(32,23,100,58,"PAUSE",Back);
        if(game.Phase==Stage.Deploy){
            var s=game.Groups[group];
            for(int j=0;j<3;j++){
                int k=j;Btn(154+j*199,23,188,58,((Role)j)+"  "+game.Groups[j].Count,()=>group=k,group==j);
            }
            Btn(763,23,70,58,"-",()=>zoom=Math.Min(200,zoom+20));
            Btn(843,23,70,58,"+",()=>zoom=Math.Max(38,zoom-20));
            Btn(930,23,309,58,"BEGIN BATTLE",Begin,true,26);
            Box(243,565,794,50,panel);
            Text("Tap clear ground to place your company. Blue deploys on the near side.",246,590,788,23,paper);
            Btn(45,628,199,61,s.Shape.ToString(),()=>Deploy(shape:1));
            Btn(255,628,135,61,"Turn left",()=>Deploy(rotate:-1));
            Btn(400,628,135,61,"Turn right",()=>Deploy(rotate:1));
            Btn(545,628,157,61,"Width -",()=>Deploy(width:-1));
            Btn(712,628,153,61,"Width "+s.Width+" +",()=>Deploy(width:1));
            Btn(875,628,150,61,"Spacing -",()=>Deploy(gap:-.1f));
            Btn(1035,628,200,61,$"Spacing {s.Spacing:0.0} +",()=>Deploy(gap:.1f));return;
        }
        if(pending>=0){
            Box(335,20,610,60,panel);Text(((Order)pending)+"   /   Tap the battlefield",335,50,610,26,gold);
            Btn(1052,23,185,58,"CANCEL",()=>pending=-1);return;
        }
        var player=hero;Radar();
        Btn(145,23,158,58,"ORDERS",()=>Open(Page.Orders));
        Box(382,23,516,62,panel);
        Text(Catalog.Factions[scene.Blue]+"   "+game.Live[0],393,52,184,25,blue);
        Text($"{game.Tick/1800:00}:{game.Tick/30%60:00}",573,52,134,25,paper);
        Text(game.Live[1]+"   "+Catalog.Factions[scene.Red],702,52,184,25,red);
        int originalBlue=practice?7:setup.Blue+1,originalRed=game.Units.Length-originalBlue;
        Box(395,72,180,4,C("283c43"));Box(395,72,180*Math.Clamp(game.Live[0]/(float)Math.Max(1,originalBlue),0,1),4,blue);
        Box(705,72,180,4,C("49322e"));Box(705,72,180*Math.Clamp(game.Live[1]/(float)Math.Max(1,originalRed),0,1),4,red);
        Btn(952,23,108,58,Clock.Rates[clock.Index]+"x",()=>clock.Index=(clock.Index+1)%5);
        Btn(1070,23,176,58,cameras[lens],()=>Lens((lens+1)%6));
        if(game.Siege&&messageTime<=0){
            Box(470,87,340,43,panel);Text(game.Gate.Open?"GATE BREACHED":"Gate  "+game.Gate.Gate+" / 120     Crew  "+game.Crew,470,108,340,23,gold);
        }
        if(profile.Options[18]==1)Text(Engine.GetFramesPerSecond()+" FPS",32,105,120,22,paper);
        if(lens>=3){
            Btn(983,606,250,72,"TAKE CONTROL",()=>Lens(0),true);
            if(lens!=4)return;
            Btn(1100,420,133,74,"UP",()=>upId=finger,immediate:true);
            Btn(1100,504,133,74,"DOWN",()=>downId=finger,immediate:true);
        }
        if(!testingTap){
            hud.DrawCircle(pad,108,C("101713b5"));hud.DrawArc(pad,108,0,Mathf.Tau,66,C("bc9d6bcc"),2,true);
            hud.DrawArc(pad,76,0,Mathf.Tau,48,C("9d977752"),1,true);
            hud.DrawCircle(pad+joy*78,42,C("b69b70e6"));
            hud.DrawArc(pad+joy*78,42,0,Mathf.Tau,32,paper,2,true);
        }
        if(lens>=3)return;
        if(lens!=2){
            Box(625,359,30,2,ink);Box(639,345,2,30,ink);Box(631,359,18,2,paper);Box(639,351,2,18,paper);
        }
        Btn(54,317,152,66,frame.Sprint?"RUNNING":"RUN",()=>frame.Sprint=!frame.Sprint,frame.Sprint,slot:0);
        Btn(280,598,125,68,"RIDE",()=>frame.Ride=true,slot:1);
        if(game.Siege)Btn(280,515,125,68,"USE",()=>{useId=finger;frame.Interact=true;},frame.Interact,immediate:true,slot:2);
        Box(427,599,427,101,panel);
        Text(player.Weapon+(player.Ammo>0?"  /  "+player.Ammo:"")+"  /  "+frame.Direction,443,620,395,25,paper);
        Text("HP "+Math.Max(0,(int)player.HP),443,648,75,19,red,false,true);
        Text("STA "+Math.Max(0,(int)player.Stamina),443,675,75,19,C("8ed9b1"),false,true);
        Box(524,642,314,12,C("4e3434"));Box(524,642,314*Math.Clamp(player.HP/(player.Commander?140:100),0,1),12,red);
        Box(524,669,314,10,C("283e40"));Box(524,669,314*Math.Clamp(player.Stamina/100,0,1),10,C("8ed9b1"));
        Btn(910,608,144,72,"SWAP",()=>frame.Swap=true,slot:3);
        Btn(1068,608,155,72,"FEINT",()=>frame.Cancel=true,slot:4);
        Btn(888,460,128,124,"GUARD",()=>{guardId=finger;guardStart=tap;frame.Block=true;},frame.Block,immediate:true,slot:5);
        if(setup.Scheme==0){
            Btn(1032,429,191,155,Rules.Get(player.Weapon).Speed>0?"SHOOT":"STRIKE",()=>{hitId=finger;hitStart=tap;},true,31,immediate:true,slot:6);
        }else{
            for(int i=0;i<4;i++){
                var d=(Lane)i;
                Btn(1028+i%2*112,408+i/2*94,103,83,d.ToString(),()=>{frame.Direction=d;frame.Strike=true;},true);
            }
        }
    }
    void Orders()
    {
        Title("Battle Orders","Select a group. The battle pauses while you choose an order.");
        for(int i=0;i<4;i++){
            int j=i;Btn(98+i*273,165,264,58,i==3?"ALL":((Role)i).ToString(),()=>{mask=j==3?7:1<<j;if(j!=3)group=j;},mask==(i==3?7:1<<i));
        }
        for(int i=0;i<13;i++){
            Order order=(Order)i;
            Btn(98+i%5*219,242+i/5*73,209,63,order.ToString(),()=>ChooseOrder(order));
        }
        Btn(755,388,428,63,"Target group    /    "+((Role)(target-3)),()=>target=3+(target-2)%3);
        var s=game.Groups[group];
        void Form(int shape,int width,float space){
            game.Reshape(mask,(Shape)(((int)s.Shape+shape)%5),Math.Clamp(s.Width+width,1,80),Math.Clamp(s.Spacing+space,1.5f,3));
        }
        Btn(98,481,209,61,s.Shape.ToString(),()=>Form(1,0,0));
        Btn(317,481,209,61,"Width -",()=>Form(0,-1,0));
        Btn(536,481,209,61,"Width "+s.Width+" +",()=>Form(0,1,0));
        Btn(755,481,209,61,"Spacing -",()=>Form(0,0,-.1f));
        Btn(974,481,209,61,$"Spacing {s.Spacing:0.0} +",()=>Form(0,0,.1f));
        if(game.Siege)Btn(98,570,528,68,"Route    /    "+roads[game.Access[group]],()=>game.SetRoute(mask,(game.Access[group]+1)%4));
        Btn(655,570,528,68,"RESUME",Back,true);
    }
}
