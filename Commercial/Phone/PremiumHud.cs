using System;
using System.Collections.Generic;
using Godot;
using Iron;

public partial class Field
{
    readonly Dictionary<int,(Rect2 Bounds,Action Action,bool Immediate,Vector2 Point)> pressedButtons=new();
    Rect2 pickedBounds;
    bool pickedImmediate;
    StyleBoxFlat panelStyle,regularStyle,primaryStyle,pressedStyle,primaryPressedStyle;
    readonly Dictionary<(string,float,int,bool),int> textFits=new();
    static readonly Rect2[] layoutBase={
        new(54,317,152,66),new(280,598,125,68),new(280,515,125,68),
        new(910,608,144,72),new(1068,608,155,72),new(888,460,128,124),new(1032,429,191,155)
    };
    static readonly string[] layoutNames={"RUN","RIDE","USE","SWAP","FEINT","GUARD","STRIKE"};
    int layoutSlot,layoutDragId=-1;
    Vector2 layoutDragStart;
    HudSlot layoutDragOriginal;
    float nextSafeAreaCheck;
    Vector2 previousViewport;
    Rect2 safeViewport;
    StyleBoxFlat MakeStyle(Color bg,Color edge,int radius,int border,int shadow)
    {
        var s=new StyleBoxFlat{BgColor=bg,BorderColor=edge,ShadowColor=C("00000080"),ShadowSize=shadow,ShadowOffset=new Vector2(0,3)};
        s.SetCornerRadiusAll(radius);s.SetBorderWidthAll(border);return s;
    }
    StyleBoxFlat PanelStyle()=>panelStyle??=MakeStyle(panel,C("867354"),8,1,5);
    void InitButtonStyles()
    {
        if(regularStyle!=null)return;
        regularStyle=MakeStyle(C("1d2825f2"),C("8d886f"),7,1,4);
        primaryStyle=MakeStyle(gold,C("f1d9a8"),7,2,5);
        pressedStyle=MakeStyle(C("495346"),gold,7,2,1);
        primaryPressedStyle=MakeStyle(C("a98246"),C("fff0c5"),7,2,1);
    }
    int FitText(Font font,string s,float w,int size,bool title)
    {
        var key=(s,w,size,title);
        if(textFits.TryGetValue(key,out int v))return v;
        int n=size;
        while(n>13&&font.GetStringSize(s,HorizontalAlignment.Left,-1,n).X>w-4)n--;
        if(textFits.Count>=512)textFits.Clear();
        textFits[key]=n;return n;
    }
    bool ButtonHeld(Rect2 r)
    {
        foreach(var v in pressedButtons.Values)
            if(v.Bounds==r&&(v.Immediate||r.HasPoint(v.Point)))return true;
        return false;
    }
    void PaintButton(Rect2 r,string label,bool lit,bool pressed,int size,float alpha=1)
    {
        InitButtonStyles();
        var style=lit?(pressed?primaryPressedStyle:primaryStyle):(pressed?pressedStyle:regularStyle);
        // Fade only the plate; keep the text and border legible.
        if(alpha>=.99f)hud.DrawStyleBox(style,r);
        else{
            var tint=style.BgColor;tint.A*=alpha;hud.DrawRect(r,tint);
            hud.DrawRect(r,style.BorderColor,false,1.5f);
        }
        var accent=lit?C("fff0c4"):C("aa9469");
        if(!pressed)hud.DrawLine(r.Position+new Vector2(9,3),r.Position+new Vector2(r.Size.X-9,3),accent,1,true);
        Text(label,r.Position.X+7,r.GetCenter().Y+(pressed?1:0),r.Size.X-14,size,lit&&!pressed?ink:paper);
    }
    void AdjustRow(int x,int y,string label,string value,Action<int> change)
    {
        Text(label,x,y+29,211,25,muted,false,true);
        Btn(x+216,y,68,58,"-",()=>change(-1),false,29);
        Btn(x+290,y,156,58,value,()=>change(1),false,24);
        Btn(x+452,y,68,58,"+",()=>change(1),false,29);
    }
    void PlaceHud()
    {
        Vector2 view=GetViewport().GetVisibleRect().Size;
        if(view.X<=0||view.Y<=0)return;
        if(view!=previousViewport||elapsed>=nextSafeAreaCheck){
            previousViewport=view;nextSafeAreaCheck=elapsed+.5f;safeViewport=new Rect2(Vector2.Zero,view);
            if(OS.GetName()=="Android"){
                Rect2I safe=DisplayServer.GetDisplaySafeArea();
                Vector2I screen=DisplayServer.ScreenGetSize();
                if(screen.X>0&&screen.Y>0&&safe.Size.X>0&&safe.Size.Y>0){
                    Vector2 ratio=new(view.X/screen.X,view.Y/screen.Y);
                    Rect2 candidate=new(new Vector2(safe.Position.X*ratio.X,safe.Position.Y*ratio.Y),
                        new Vector2(safe.Size.X*ratio.X,safe.Size.Y*ratio.Y));
                    candidate=candidate.Intersection(safeViewport);
                    if(candidate.Size.X>view.X*.5f&&candidate.Size.Y>view.Y*.5f)safeViewport=candidate;
                }
            }
        }
        float scale=Math.Min(safeViewport.Size.X/1280,safeViewport.Size.Y/720);
        hud.Scale=Vector2.One*scale;hud.Position=safeViewport.GetCenter()-hud.Size*(scale*.5f);
    }
    Vector2 ToHud(Vector2 screen)=>hud.GetGlobalTransformWithCanvas().AffineInverse()*screen;
    Vector2 FromHud(Vector2 local)=>hud.GetGlobalTransformWithCanvas()*local;
    bool BlockedLook(Vector2 p)
    {
        if(p.Y<90)return true;
        if(lens<3&&p.X>1060&&p.Y<305)return true;
        if(lens<3&&new Rect2(427,599,427,101).HasPoint(p))return true;
        return false;
    }
    Rect2 BattleControlRect(int slot,Rect2 baseRect)
    {
        var v=profile.Layout[slot];
        Vector2 size=baseRect.Size*Math.Clamp(v.Size*.01f,.8f,1.2f);
        Vector2 origin=baseRect.GetCenter()-size*.5f+new Vector2(v.X,v.Y);
        return new Rect2(origin,size);
    }
    bool LayoutAllowed(int slot,HudSlot value)
    {
        // Preserve visibility, the main combat view and the joystick.
        if(value.Size<80||value.Size>120||value.Alpha<55||value.Alpha>100)return false;
        var old=profile.Layout[slot];profile.Layout[slot]=value;
        Rect2 r=BattleControlRect(slot,layoutBase[slot]);profile.Layout[slot]=old;
        if(r.Position.X<24||r.End.X>1256||r.Position.Y<308||r.End.Y>696)return false;
        if(r.Intersects(new Rect2(427,599,427,101))||r.Intersects(new Rect2(37,411,240,240)))return false;
        if(r.HasPoint(new Vector2(640,360)))return false;
        for(int i=0;i<layoutBase.Length;i++)if(i!=slot&&r.Grow(4).Intersects(BattleControlRect(i,layoutBase[i])))return false;
        // Four-direction attacks use fixed locations; do not overlap those either.
        if(slot!=6&&r.Grow(4).Intersects(new Rect2(1028,408,215,177)))return false;
        return true;
    }
    void ApplyLayoutValue(HudSlot candidate)
    {
        if(LayoutAllowed(layoutSlot,candidate))profile.Layout[layoutSlot]=candidate;
        else Say("Keep controls clear of each other and the battlefield view");
    }
    void LayoutEditor()
    {
        Title("Combat HUD","Select a control, drag it within the lower field, or adjust size and visibility.");
        // Editor chrome remains above the draggable control area.
        for(int i=0;i<layoutNames.Length;i++){int j=i;Btn(99+i*156,165,146,57,layoutNames[i],()=>layoutSlot=j,layoutSlot==i,24);}
        var v=profile.Layout[layoutSlot];
        Btn(99,238,175,65,"RESET ALL",()=>{profile.ResetLayout();Say("Default control layout restored");});
        Text("OPACITY  "+v.Alpha+"%",300,250,180,20,muted);
        Btn(301,267,78,54,"-",()=>{var n=profile.Layout[layoutSlot];n.Alpha=Math.Max(55,n.Alpha-10);ApplyLayoutValue(n);});
        Btn(391,267,78,54,"+",()=>{var n=profile.Layout[layoutSlot];n.Alpha=Math.Min(100,n.Alpha+10);ApplyLayoutValue(n);});
        Text("SIZE  "+v.Size+"%",675,250,225,20,muted);
        Btn(715,267,95,54,"-",()=>{var n=profile.Layout[layoutSlot];n.Size=Math.Max(80,n.Size-10);ApplyLayoutValue(n);});
        Btn(823,267,95,54,"+",()=>{var n=profile.Layout[layoutSlot];n.Size=Math.Min(120,n.Size+10);ApplyLayoutValue(n);});
        Btn(1033,238,150,72,"DONE",Back,true);
        if(testingTap)return;
        Box(24,326,1232,370,C("1d252192"));Box(427,599,427,101,panel);
        Text("VITALS / FIXED",438,649,405,24,muted);
        hud.DrawCircle(pad,108,C("55624b77"));hud.DrawArc(pad,108,0,Mathf.Tau,48,gold,2,true);
        Text("MOVE / FIXED",38,535,250,23,muted);
        foreach(int i in new[]{0,1,2,3,4,5,6}){
            var r=BattleControlRect(i,layoutBase[i]);
            PaintButton(r,layoutNames[i],i==layoutSlot,false,25,Math.Max(.55f,profile.Layout[i].Alpha*.01f));
        }
        Text(setup.Scheme==0?"SWIPE ATTACK LAYOUT":"STRIKE POSITION APPLIES TO SWIPE MODE",392,368,496,20,muted);
    }
    void BeginLayoutDrag(int id,Vector2 point)
    {
        if(layoutDragId>=0)return;
        for(int i=0;i<layoutNames.Length;i++)if(BattleControlRect(i,layoutBase[i]).HasPoint(point)){
            layoutSlot=i;layoutDragId=id;layoutDragStart=point;layoutDragOriginal=profile.Layout[i];return;
        }
    }
    void DragLayout(Vector2 point)
    {
        var n=layoutDragOriginal;Vector2 delta=point-layoutDragStart;
        n.X+=Mathf.RoundToInt(delta.X);n.Y+=Mathf.RoundToInt(delta.Y);
        if(LayoutAllowed(layoutSlot,n))profile.Layout[layoutSlot]=n;
    }
}
