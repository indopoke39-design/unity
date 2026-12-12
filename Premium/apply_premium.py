#!/usr/bin/env python3
"""Deterministic, fail-closed UI/UX upgrade for the exact Enhanced source archive."""
from pathlib import Path
import sys, hashlib
root=Path(sys.argv[1])
phone=root/"Phone"
def edit(name, changes):
    p=phone/name
    s=p.read_text(encoding="utf-8")
    for old,new in changes:
        if s.count(old)!=1:
            raise RuntimeError(f"{name}: expected exactly one occurrence of {old[:90]!r}, got {s.count(old)}")
        s=s.replace(old,new,1)
    p.write_text(s,encoding="utf-8")
core={p.name:hashlib.sha256(p.read_bytes()).hexdigest() for p in (phone/"Core").glob("*.cs")}
assets={p.name:hashlib.sha256(p.read_bytes()).hexdigest() for p in (phone/"Art").glob("*.bin")}
edit("Hud.cs",[
('using System;','using System;\nusing System.Collections.Generic;'),
('static readonly Color ink=C("0b1721"),panel=C("102334f5"),gold=C("edc783"),paper=C("f6efdb"),muted=C("b6c7d0"),red=C("ff9281"),blue=C("84cfff");',
'''static readonly Color ink=C("10161b"),panel=C("14212aef"),gold=C("e4bc78"),paper=C("f5eddb"),muted=C("b4c3cc"),red=C("ff9a88"),blue=C("8bcfff");
    readonly Dictionary<string,StyleBoxFlat> uiStyles=new();
    void Plate(Rect2 r,string key,Color fill,Color border,int radius=9,int edge=1)
    {
        if(testingTap)return;
        if(!uiStyles.TryGetValue(key,out var style)){
            style=new StyleBoxFlat{BgColor=fill,BorderColor=border,CornerRadiusTopLeft=radius,CornerRadiusTopRight=radius,
                CornerRadiusBottomLeft=radius,CornerRadiusBottomRight=radius,BorderWidthLeft=edge,BorderWidthRight=edge,
                BorderWidthTop=edge,BorderWidthBottom=edge,AntiAliasing=true};
            uiStyles[key]=style;
        }
        hud.DrawStyleBox(style,r);
    }
    void Surface(float x,float y,float w,float h)
    {
        Plate(new Rect2(x,y,w,h),"surface",C("101a23e8"),C("50616c"),10);
    }
    void Chevron(float x,float y,Color color)
    {
        hud.DrawLine(new Vector2(x-4,y-6),new Vector2(x+2,y),color,2,true);
        hud.DrawLine(new Vector2(x+2,y),new Vector2(x-4,y+6),color,2,true);
    }
    bool Primary(string label)=>label is "CUSTOM BATTLE" or "DEPLOY" or "BEGIN BATTLE" or "RESUME" or "REMATCH" or "DONE" or "SAVE & RETURN" or "TAKE CONTROL" or "WATCH BATTLE" or "STAY" or "STRIKE" or "SHOOT";
    void SmallIcon(string label,Vector2 p,Color c)
    {
        void L(float x,float y,float a,float b)=>hud.DrawLine(p+new Vector2(x,y),p+new Vector2(a,b),c,2.5f,true);
        if(label=="PAUSE"){L(-5,-8,-5,8);L(5,-8,5,8);}
        else if(label=="GUARD"){
            L(-8,-9,8,-9);L(-8,-9,-6,3);L(8,-9,6,3);L(-6,3,0,9);L(6,3,0,9);
        }else if(label=="STRIKE"){L(-9,9,9,-9);L(2,-9,9,-9);L(9,-9,9,-2);L(-8,0,0,8);}
        else if(label=="SHOOT"){L(-8,-9,8,0);L(8,0,-8,9);L(-8,-9,-8,9);L(-11,0,11,0);}
        else {L(-7,-9,9,0);L(9,0,-7,9);L(-7,9,-7,-9);}
    }'''),
('''        if(testingTap){
            if(picked==null&&new Rect2(x,y,w,h).HasPoint(tap))picked=action;return;
        }
        Box(x,y,w,h,lit?gold:C("122739e8"));Box(x,y,w,h,lit?paper:C("69808d"),1.3f);
        Text(label,x+6,y+h*.5f,w-12,size,lit?ink:paper);''',
'''        var r=new Rect2(x,y,w,h);
        if(testingTap){
            if(picked==null&&r.HasPoint(tap)){picked=action;pickedRect=r;}return;
        }
        bool pressed=(menuPointer>=0&&menuRect==r&&r.HasPoint(menuPoint))
            ||((label=="STRIKE"||label=="SHOOT")&&hitId>=0)||(label=="GUARD"&&guardId>=0);
        bool primary=lit&&Primary(label);
        bool combat=label is "STRIKE" or "SHOOT" or "GUARD";
        Color fg=primary?ink:paper;
        var fill=primary?gold:lit?C("50432c"):C("172631f4");
        var border=primary?C("ffe2a6"):lit?gold:C("536875");
        string key=primary?"primary":lit?"selected":"button";
        if(pressed){fill=primary?C("bb9458"):C("304958");border=gold;key+="-down";}
        var visual=pressed?new Rect2(x+2,y+2,w-4,h-4):r;
        if(!pressed)Plate(new Rect2(x+1,y+4,w-2,h),"shadow",C("02060996"),C("02060900"),9,0);
        Plate(visual,key+(combat?"-combat":""),fill,border,combat?20:9,lit?2:1);
        if(primary&&!pressed)Box(x+10,y+3,w-20,2,C("fff0c6a0"));
        if(combat){
            SmallIcon(label,new Vector2(x+w*.5f,y+h*.5f-18),fg);
            Text(label,x+5,y+h*.5f+17,w-10,size,fg);
        }else if(w>=300&&primary){
            SmallIcon(label,new Vector2(x+27,y+h*.5f),fg);
            Text(label,x+43,y+h*.5f,w-70,size,fg);
        }else Text(label,x+6,y+h*.5f,w-12,size,fg);
        if(lit&&!primary)Box(x+4,y+10,3,h-20,gold);'''),
('''        Box(-900,-900,3080,2520,C("07121ce6"));Text(name,95,67,960,59,paper,true,true);
        Text(subtitle,99,117,1050,23,gold,false,true);Box(98,145,1084,2,C("806e53"));
        Btn(1032,46,150,60,"BACK",Back);''',
'''        Box(-900,-900,3080,2520,C("070e16ee"));
        Box(0,0,1280,152,C("15222cf7"));Box(98,24,43,3,gold);
        Text(name,95,69,910,55,paper,true,true);
        Text(subtitle,99,120,1050,23,muted,false,true);Box(98,147,1084,1,C("786547"));
        Btn(1032,46,150,60,"BACK",Back);'''),
('''        Text(key,x,y+29,width*.42f,23,muted,false,true);
        Btn(x+(int)(width*.42f),y,(int)(width*.58f),58,value,act);''',
'''        Text(key,x,y+29,width*.42f-6,24,muted,false,true);
        int bx=x+(int)(width*.42f),bw=(int)(width*.58f);
        Btn(bx,y,bw,58,value,act);
        if(!testingTap)Chevron(bx+bw-15,y+29,gold);'''),
('''        int[] o=profile.Options;
        Row(100,170''','''        int[] o=profile.Options;
        Surface(88,157,544,409);Surface(648,157,544,409);
        Row(100,170'''),
('''        Btn(660,593,520,68,"SAVE & RETURN",Back,true);''','''        Text("Changes apply immediately. Back also saves.",100,623,520,22,muted,false,true);
        Btn(660,593,520,68,"SAVE & RETURN",Back,true);'''),
('''            Box(575,-800,1900,2400,C("091724ee"));Box(576,-800,3,2400,C("a68c5a"));
            Text("I R O N",650,93,550,50,gold,true);Text("SOVEREIGN",624,167,604,93,paper,true);
            Box(707,222,440,2,gold);''',
'''            Box(575,-800,1900,2400,C("08121bf2"));
            Box(575,-800,2,2400,C("8d734c"));
            Box(575,0,705,720,C("111d28a0"));
            Text("F I E L D   C O M M A N D",650,36,550,21,muted);
            Text("I R O N",650,93,550,53,gold,true);Text("SOVEREIGN",624,167,604,91,paper,true);
            Box(707,222,440,1,gold);
            Text("MUSTER  /  COMMAND  /  CONQUER",686,241,476,18,muted);'''),
('''            Text("OFFLINE    /    ANDROID    0.4.0",686,637,476,20,muted);
            Box(106,600,368,66,panel);Text(scene.Player.Name+"    /    "+Catalog.Factions[scene.Blue],106,632,368,25,gold);''',
'''            Text("OFFLINE   /   PREMIUM EDITION   /   0.5.0",686,637,476,20,muted);
            Surface(106,585,368,81);
            Text("YOUR COMMANDER",106,605,368,18,muted);
            Text(scene.Player.Name+"    /    "+Catalog.Factions[scene.Blue],106,639,368,25,gold);'''),
('''            Row(100,167,"Battlefield"''','''            Surface(88,155,544,384);Surface(648,155,544,384);
            Row(100,167,"Battlefield"'''),
('''            if(setup.Blue+setup.Red>200)Text("Large armies can lower FPS and increase heat.",99,555,1080,21,red);''',
'''            Text(setup.Blue+setup.Red>200?"Large armies can reduce FPS and increase heat.":"Configure the two armies, then deploy on the battlefield.",99,555,1080,22,setup.Blue+setup.Red>200?red:muted);'''),
('''        if(messageTime>0){Box(290,83,700,48,C("07131bea"));Text(notice,296,107,688,23,gold);}''',
'''        if(messageTime>0){Plate(new Rect2(290,88,700,48),"notice",C("111d28f6"),gold,9);Text(notice,296,112,688,23,paper);}''')
])
edit("BattleHud.cs",[
('''        hud.DrawCircle(centre,91,C("0a1b29c9"));
        hud.DrawArc(centre,91,0,Mathf.Tau,48,C("c8ae77"),2,true);''',
'''        hud.DrawCircle(centre,96,C("060c14df"));
        hud.DrawCircle(centre,91,C("14232bd9"));
        hud.DrawArc(centre,91,0,Mathf.Tau,48,C("cfad72"),2,true);
        hud.DrawArc(centre,60,0,Mathf.Tau,32,C("77909a55"),1,true);
        hud.DrawArc(centre,30,0,Mathf.Tau,24,C("77909a55"),1,true);
        hud.DrawLine(centre+new Vector2(-86,0),centre+new Vector2(86,0),C("77909a44"),1,true);
        hud.DrawLine(centre+new Vector2(0,-86),centre+new Vector2(0,86),C("77909a44"),1,true);'''),
('''            hud.DrawCircle(centre+point,a.Commander?5:2.6f,a.Team==0?blue:red);''',
'''            if(a.Team==0)hud.DrawCircle(centre+point,a.Commander?5:2.8f,blue);
            else {float r=a.Commander?5:3;Vector2 p=centre+point;
                hud.DrawColoredPolygon(new Vector2[]{p+new Vector2(0,-r),p+new Vector2(r,0),p+new Vector2(0,r),p+new Vector2(-r,0)},red);}'''),
('''        Box(382,23,516,58,C("091624ee"));
        Text(Catalog.Factions[scene.Blue]+"   "+game.Live[0],393,52,184,25,blue);
        Text($"{game.Tick/1800:00}:{game.Tick/30%60:00}",573,52,134,25,paper);
        Text(game.Live[1]+"   "+Catalog.Factions[scene.Red],702,52,184,25,red);''',
'''        Surface(382,23,516,58);
        Text(Catalog.Factions[scene.Blue]+"   "+game.Live[0],393,47,184,25,blue);
        Text($"{game.Tick/1800:00}:{game.Tick/30%60:00}",573,49,134,27,paper);
        Text(game.Live[1]+"   "+Catalog.Factions[scene.Red],702,47,184,25,red);
        float total=Math.Max(1,game.Live[0]+game.Live[1]);
        Box(395,68,490,4,C("412b2b"));Box(395,68,490*game.Live[0]/total,4,blue);'''),
('''            hud.DrawCircle(pad,108,C("0b1824a9"));hud.DrawArc(pad,108,0,Mathf.Tau,66,C("d6c6a3cb"),3,true);
            hud.DrawCircle(pad+joy*78,38,C("dbc69bdf"));''',
'''            hud.DrawCircle(pad,110,C("070e16b8"));hud.DrawArc(pad,108,0,Mathf.Tau,64,C("bba37bc0"),2,true);
            hud.DrawArc(pad,76,0,Mathf.Tau,48,C("bba37b44"),1,true);
            for(int j=0;j<4;j++){
                var axis=new Vector2(MathF.Cos(j*Mathf.Pi/2),MathF.Sin(j*Mathf.Pi/2));
                hud.DrawLine(pad+axis*90,pad+axis*102,C("e4bc7888"),2,true);
            }
            var knob=pad+joy*68;
            hud.DrawCircle(knob+new Vector2(0,4),39,C("020609a0"));
            hud.DrawCircle(knob,38,moveId>=0?gold:C("c9b58dcc"));
            hud.DrawArc(knob,37,0,Mathf.Tau,32,paper,1.5f,true);
            Text("MOVE",pad.X-55,pad.Y+120,110,18,muted);'''),
('''        Box(437,607,407,86,C("071722df"));
        Text(player.Weapon+(player.Ammo>0?"   "+player.Ammo:"")+"     /     "+frame.Direction+"     /     "+(int)player.HP+" HP",446,630,389,22,paper);
        Box(453,651,375,10,C("4e3434"));Box(453,651,375*player.HP/(player.Commander?140:100),10,red);
        Box(453,670,375,8,C("283e40"));Box(453,670,375*Math.Clamp(player.Stamina/100,0,1),8,C("80d9bc"));''',
'''        Surface(437,595,407,102);
        Text(player.Weapon+(player.Ammo>0?"   /   "+player.Ammo:"")+"   /   "+frame.Direction,451,614,379,23,paper);
        float hp=Math.Clamp(player.HP/(player.Commander?140f:100f),0,1);
        Text("HP "+(int)Math.Max(0,player.HP),451,638,90,20,red,false,true);
        Box(542,633,286,10,C("4e3434"));Box(542,633,286*hp,10,hp<.25f?C("ff7266"):C("da8879"));
        Text("STAMINA",451,666,90,18,muted,false,true);
        Box(542,661,286,10,C("283e40"));Box(542,661,286*Math.Clamp(player.Stamina/100,0,1),10,C("80d9bc"));
        if(hp<.25f)Text("LOW HEALTH",542,684,286,18,red);'''),
('''        Title("Battle Orders","Select a group. The battle pauses while you choose an order.");''',
'''        Title("Battle Orders","TACTICAL PAUSE  /  Select a company, then issue a command.");
        Surface(88,231,1104,231);Surface(88,472,1104,80);'''),
('''            Box(243,565,794,50,panel);
            Text("Tap clear ground to place your company. Blue deploys on the near side.",246,590,788,23,paper);''',
'''            Surface(243,559,794,56);
            Text("DEPLOYMENT  /  Tap clear ground on your side to place a company.",246,587,788,23,paper);''')
])
edit("Touch.cs",[
('''    Vector2 joy,lookStart,hitStart,tap;''','''    Vector2 joy,lookStart,hitStart,guardStart,tap,menuPoint;
    int menuPointer=-1;
    Rect2 pickedRect,menuRect;
    Action menuAction;
    Vector2 lastHudSize=new(-1,-1);
    Vector2 Local(Vector2 p)=>(p-hud.Position)/hud.Scale;
    void LayoutHud()
    {
        var size=GetViewport().GetVisibleRect().Size;
        if(size==lastHudSize)return;lastHudSize=size;
        Vector2 origin=Vector2.Zero,available=size;
        if(OS.GetName()=="Android"){
            var safe=DisplayServer.GetDisplaySafeArea();var screen=DisplayServer.ScreenGetSize();
            if(screen.X>0&&screen.Y>0&&safe.Size.X>0&&safe.Size.Y>0&&safe.Size.X<=screen.X&&safe.Size.Y<=screen.Y){
                origin=new Vector2(Math.Clamp(safe.Position.X/(float)screen.X,0,1)*size.X,Math.Clamp(safe.Position.Y/(float)screen.Y,0,1)*size.Y);
                available=new Vector2(Math.Min(size.X-origin.X,safe.Size.X/(float)screen.X*size.X),Math.Min(size.Y-origin.Y,safe.Size.Y/(float)screen.Y*size.Y));
            }
        }
        float scale=Math.Max(.01f,Math.Min(available.X/1280f,available.Y/720f));
        hud.Scale=new Vector2(scale,scale);
        hud.Position=origin+(available-hud.Size*scale)*.5f;
        Clear();
    }'''),
('''        joy=Vector2.Zero;frame=new InputFrame{Direction=Lane.High};''','''        joy=Vector2.Zero;menuPointer=-1;menuAction=null;frame=new InputFrame{Direction=Lane.High};'''),
('''        switch(ev){''','''        if(hud==null)return;
        switch(ev){'''),
('''Press(t.Index,t.Position-hud.Position)''','''Press(t.Index,Local(t.Position))'''),
('''Release(t.Index,t.Position-hud.Position,t.Canceled)''','''Release(t.Index,Local(t.Position),t.Canceled)'''),
('''Drag(d.Index,d.Position-hud.Position)''','''Drag(d.Index,Local(d.Position))'''),
('''if(m.Pressed)Press(100,m.Position-hud.Position);else Release(100,m.Position-hud.Position,false);''','''if(m.Pressed)Press(100,Local(m.Position));else Release(100,Local(m.Position),false);'''),
('''Drag(100,motion.Position-hud.Position)''','''Drag(100,Local(motion.Position))'''),
('''        finger=id;tap=point;picked=null;testingTap=true;UI();testingTap=false;
        if(picked!=null){var action=picked;picked=null;action();return;}''','''        if(menuPointer>=0||moveId==id||lookId==id||guardId==id||hitId==id||useId==id||upId==id||downId==id)return;
        finger=id;tap=point;picked=null;testingTap=true;
        try{UI();}finally{testingTap=false;}
        if(picked!=null){
            var action=picked;picked=null;
            if(page!=Page.Match){menuPointer=id;menuRect=pickedRect;menuPoint=point;menuAction=action;}
            else action();
            return;
        }'''),
('''GroundTap(point+hud.Position)''','''GroundTap(point*hud.Scale+hud.Position)'''),
('''        if(moveId==id)joy=((point-pad)/86).LimitLength(1);''','''        if(menuPointer==id){menuPoint=point;return;}
        if(moveId==id){
            var raw=(point-pad)/86;float length=raw.Length();
            joy=length<=.10f?Vector2.Zero:raw.Normalized()*Math.Clamp((length-.10f)/.90f,0,1);
        }'''),
('''        if(hitId==id||guardId==id)Swipe(point-hitStart);''','''        if(hitId==id)Swipe(point-hitStart);
        if(guardId==id)Swipe(point-guardStart);'''),
('''        if(moveId==id){joy=Vector2.Zero;moveId=-1;}''','''        if(menuPointer==id){
            var action=menuAction;bool activate=!cancel&&menuRect.HasPoint(p);
            menuPointer=-1;menuAction=null;if(activate)action?.Invoke();return;
        }
        if(moveId==id){joy=Vector2.Zero;moveId=-1;}''')
])
edit("BattleHud.cs",[
('''guardId=finger;hitStart=tap;frame.Block=true;''','''if(guardId<0){guardId=finger;guardStart=tap;frame.Block=true;}'''),
('''hitId=finger;hitStart=tap;''','''if(hitId<0){hitId=finger;hitStart=tap;}'''),
('''useId=finger;frame.Interact=true;''','''if(useId<0){useId=finger;frame.Interact=true;}'''),
('''()=>upId=finger''','''()=>{if(upId<0)upId=finger;}'''),
('''()=>downId=finger''','''()=>{if(downId<0)downId=finger;}''')
])
edit("Field.cs",[
('''        AddChild(hud);Home();''','''        AddChild(hud);LayoutHud();Home();'''),
('''        hud.Position=(GetViewport().GetVisibleRect().Size-hud.Size)*.5f;''','''        LayoutHud();''')
])
edit("Smoke.cs",[
('''            await Capture("01-title");''','''            await Capture("01-title");
            Show(Page.Setup);await Capture("02-setup");
            Open(Page.Settings);await Capture("03-settings");
            Back();team=0;Preview();Open(Page.Hero);await Capture("04-commander");
            Home();'''),
('''                Start(false);Begin();Lens(0);''','''                Start(false);
                if(i==0){await Capture("05-deployment");}
                Begin();Lens(0);
                if(i==0){Open(Page.Orders);await Capture("06-orders");Back();}'''),
('''                for(int j=0;j<120;j++)game.Step();DrawWorld();await Capture("0"+(i+2)+"-"+scene.Map);''','''                for(int j=0;j<120;j++)game.Step();DrawWorld();await Capture("0"+(i+7)+"-"+scene.Map);'''),
('''            Check(bold!=null&&display!=null&&preview.HP>0,"title and fonts");''','''            Check(bold!=null&&display!=null&&preview.HP>0,"title and fonts");
            Touch(9,900,388,true);Check(page==Page.Home,"menu press does not activate");
            Touch(9,500,388,false);Check(page==Page.Home,"drag outside cancels menu");
            Touch(9,900,388,true);
            using(var canceled=new InputEventScreenTouch{Index=9,Position=new Vector2(900,388)+hud.Position,Pressed=false,Canceled=true})_Input(canceled);
            Check(page==Page.Home,"canceled touch does not activate menu");''')
])
edit("project.godot",[('config/version="0.4.0"','config/version="0.5.0"')])
edit("export_presets.cfg",[
('version/code=7','version/code=8'),('version/name="0.4.0"','version/name="0.5.0"'),
('package/unique_name="com.ironsovereign.enhanced"','package/unique_name="com.ironsovereign.premium"'),
('package/name="Iron Sovereign Enhanced"','package/name="Iron Sovereign Premium"')
])
# Keep the signing gate aligned with the Premium manifest; never skip verification.
sign=root/"Authoring"/"sign.sh"
s=sign.read_text(encoding="utf-8")
old_check='grep -F "package: name=\'com.ironsovereign.enhanced\'" out/badging.txt'
new_check="""grep -F "package: name='com.ironsovereign.premium'" out/badging.txt
grep -F "versionCode='8'" out/badging.txt
grep -F "versionName='0.5.0'" out/badging.txt
grep -F "application-label:'Iron Sovereign Premium'" out/badging.txt"""
if s.count(old_check)!=1:
    raise RuntimeError("Unexpected signing validation script; cannot safely patch package ID")
sign.write_text(s.replace(old_check,new_check,1),encoding="utf-8")
assert core=={p.name:hashlib.sha256(p.read_bytes()).hexdigest() for p in (phone/"Core").glob("*.cs")}
assert assets=={p.name:hashlib.sha256(p.read_bytes()).hexdigest() for p in (phone/"Art").glob("*.bin")}
print("PREMIUM PATCH APPLIED; simulation and original baked models unchanged")
