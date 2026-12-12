using Godot;
using Iron;
using System;
using V=System.Numerics.Vector2;
using G=Godot.Vector3;
public partial class Field
{
    int moveId=-1,lookId=-1,guardId=-1,useId=-1,upId=-1,downId=-1,hitId=-1;
    readonly Vector2 pad=new(163,535);
    Vector2 joy,lookStart,hitStart,guardStart,tap;
    bool testingTap;
    Action picked;
    int finger;
    void Clear()
    {
        moveId=lookId=guardId=useId=upId=downId=hitId=-1;
        joy=Vector2.Zero;pressedButtons.Clear();layoutDragId=-1;frame=new InputFrame{Direction=Lane.High};
    }
    public override void _Input(InputEvent ev)
    {
        switch(ev){
            case InputEventKey k when k.Pressed&&!k.Echo&&k.Keycode==Key.Escape:Back();break;
            case InputEventScreenTouch t:
                if(t.Pressed&&!t.Canceled)Press(t.Index,ToHud(t.Position));
                else Release(t.Index,ToHud(t.Position),t.Canceled);
                break;
            case InputEventScreenDrag d: Drag(d.Index,ToHud(d.Position));break;
            case InputEventMouseButton m when m.ButtonIndex==MouseButton.Left:
                if(m.Pressed)Press(100,ToHud(m.Position));else Release(100,ToHud(m.Position),false);break;
            case InputEventMouseMotion motion:Drag(100,ToHud(motion.Position));break;
        }
    }
    void Press(int id,Vector2 point)
    {
        finger=id;tap=point;picked=null;pickedImmediate=false;testingTap=true;
        try{UI();}finally{testingTap=false;}
        if(picked!=null){
            var action=picked;picked=null;
            // Capture one physical pointer per target; another finger cannot steal a hold.
            foreach(var v in pressedButtons.Values)if(v.Bounds==pickedBounds)return;
            pressedButtons[id]=(pickedBounds,action,pickedImmediate,point);
            if(pickedImmediate)action();
            return;
        }
        if(page==Page.HudLayout){BeginLayoutDrag(id,point);return;}
        if(page!=Page.Match)return;
        if(pending>=0||game.Phase==Stage.Deploy){
            if(point.Y<90||game.Phase==Stage.Deploy&&point.Y>=565)return;
            V p=GroundTap(FromHud(point));
            if(game.Phase==Stage.Deploy)Deploy(p);
            else Issue((Order)pending,p);
            return;
        }
        if(game.Phase!=Stage.Battle)return;
        if((lens<3||lens==4)&&point.DistanceTo(pad)<142&&moveId<0){moveId=id;Drag(id,point);}
        else if(lookId<0&&!BlockedLook(point)){lookId=id;lookStart=point;}
    }
    void Drag(int id,Vector2 point)
    {
        if(pressedButtons.TryGetValue(id,out var capture))
            pressedButtons[id]=(capture.Bounds,capture.Action,capture.Immediate,point);
        if(layoutDragId==id){DragLayout(point);return;}
        if(moveId==id)joy=((point-pad)/86).LimitLength(1);
        if(lookId==id){
            var d=(point-lookStart)*(.000047f*profile.Options[15]);lookStart=point;
            yaw+=d.X;tilt=Math.Clamp(tilt-d.Y*(profile.Options[16]==1?-1:1),-1.07f,.93f);
        }
        if(hitId==id)Swipe(point-hitStart);
        else if(guardId==id&&hitId<0)Swipe(point-guardStart);
    }
    void Swipe(Vector2 d){
        if(d.LengthSquared()>24*24)frame.Direction=Math.Abs(d.X)>Math.Abs(d.Y)?
            d.X<0?Lane.Left:Lane.Right:d.Y<0?Lane.High:Lane.Thrust;
    }
    void Release(int id,Vector2 p,bool cancel)
    {
        if(moveId==id){joy=Vector2.Zero;moveId=-1;}
        if(lookId==id)lookId=-1;
        if(guardId==id){frame.Block=false;guardId=-1;}
        if(useId==id){frame.Interact=false;useId=-1;}
        if(upId==id)upId=-1;
        if(downId==id)downId=-1;
        if(hitId==id){if(!cancel){Swipe(p-hitStart);frame.Strike=true;}hitId=-1;}
        if(layoutDragId==id){if(cancel)profile.Layout[layoutSlot]=layoutDragOriginal;layoutDragId=-1;}
        if(pressedButtons.TryGetValue(id,out var capture)){
            pressedButtons.Remove(id);
            if(!cancel&&!capture.Immediate&&capture.Bounds.HasPoint(p)){
                finger=id;tap=p;capture.Action();
            }
        }
    }
    V GroundTap(Vector2 screen)
    {
        var origin=cam.ProjectRayOrigin(screen);var ray=cam.ProjectRayNormal(screen);
        if(ray.Y>=-.001f)return hero.P;
        G p=origin+ray*(-origin.Y/ray.Y);
        p=origin+ray*((game.Surface(new V(p.X,-p.Z))-origin.Y)/ray.Y);
        return Rules.Clamp(new V(p.X,-p.Z));
    }
    void Deploy(V? anchor=null,int rotate=0,int shape=0,int width=0,float gap=0)
    {
        var s=game.Groups[group];float a=MathF.Atan2(s.Facing.X,s.Facing.Y)+rotate*.3926991f;
        if(!game.Deploy(group,anchor??s.Anchor,new V(MathF.Sin(a),MathF.Cos(a)),(Shape)(((int)s.Shape+shape)%5),
            Math.Clamp(s.Width+width,1,80),Math.Clamp(s.Spacing+gap,1.5f,3)))
            Say("Choose clear ground on your side, behind the centre");
    }
    void Issue(Order order,V at)
    {
        bool done=game.Command(mask,order,at,target);pending=-1;Show(Page.Match);
        if(done){Play("Order"+(int)order,voice,14);Say(order+"   /   "+GroupName());}
        else Say("Order unavailable for this formation");
    }
    void ChooseOrder(Order order)
    {
        if(order==Order.Move||order==Order.Face){Show(Page.Match);pending=(int)order;DrawWorld();}
        else Issue(order,hero.P);
    }
    string GroupName()=>mask==7?"All companies":((Role)group).ToString();
}
