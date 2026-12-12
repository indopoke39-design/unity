using Godot;
using Iron;
using System;
using System.Collections.Generic;
using V=System.Numerics.Vector2;
using G=Godot.Vector3;

public partial class Field:Node3D
{
    enum Page { Home,Setup,Army,Hero,Settings,Record,Guide,Match,Pause,Orders,Exit }
    Page page,backPage;
    Profile profile;
    Scenario scene;
    SetupData setup=>profile.Setup;
    Battle game;
    Clock clock=new();
    InputFrame frame;
    Actor hero=>game.Units[game.Player];
    Actor preview;
    Hud hud;
    string file,notice="";
    float messageTime,elapsed,yaw,tilt,zoom=78;
    bool practice;
    int lens,team,group,mask=7,target=3,series,score,selectPage,lastStep,lastHit;
    int pending=-1;
    V forward=>new V(MathF.Sin(yaw),MathF.Cos(yaw));
    G free;
    readonly Dictionary<string,AudioStream> sounds=new();
    AudioStreamPlayer music,fx,voice,feet;
    AudioStreamPlayer Channel(){var a=new AudioStreamPlayer();AddChild(a);return a;}
    void Play(string id,AudioStreamPlayer channel,int volume=13,float scale=.75f)
    {
        if(profile.Options[volume]==0)return;
        if(!sounds.TryGetValue(id,out var sound))sounds[id]=sound=GD.Load<AudioStream>("res://Audio/"+id+".wav");
        channel.Stream=sound;channel.VolumeDb=Mathf.LinearToDb(profile.Options[volume]*scale*.01f);channel.Play();
    }
    void StopAudio()
    {
        foreach(var player in new[]{fx,music,feet,voice})if(IsInstanceValid(player)){player.Stop();player.Stream=null;}
        foreach(var player in fieldAudio)if(IsInstanceValid(player)){player.Stop();player.Stream=null;}
        sounds.Clear();
    }
    public override void _ExitTree(){StopAudio();}
    async void Leave(){
        Save();StopAudio();
        await ToSignal(GetTree().CreateTimer(.18),SceneTreeTimer.SignalName.Timeout);
        GetTree().Quit();
    }
    void Apply()
    {
        var opt=profile.Options;Engine.MaxFps=Profile.Rates[opt[1]];
        GetViewport().Scaling3DScale=opt[2]*.01f;sun.ShadowEnabled=opt[0]>=2;
        VisualQuality();
        music.VolumeDb=Mathf.LinearToDb(Math.Max(.00001f,opt[12]*.0035f));
        if(!music.Playing&&opt[12]>0)Play("March",music,12,.35f);
    }
    public override void _Ready()
    {
        file=ProjectSettings.GlobalizePath("user://iron_v1.bin");
#if DEBUG
        if(Testing||VisualTesting||Benchmark||Review)file=ProjectSettings.GlobalizePath("user://test_iron.bin");
#endif
        profile=Profile.Load(file);InitWorld();InitFieldAudio();music=Channel();voice=Channel();fx=Channel();feet=Channel();
        music.Finished+=()=>Play("March",music,12,.35f);Apply();
        bold=GD.Load<Font>("res://Fonts/Strong.ttf");display=GD.Load<Font>("res://Fonts/Display.ttf");
        hud=new Hud{Game=this,MouseFilter=Control.MouseFilterEnum.Ignore,Size=new Vector2(1280,720)};
        AddChild(hud);Home();
#if DEBUG
        if(Testing)Callable.From(Smoke).CallDeferred();
        else if(Benchmark)Callable.From(Measure).CallDeferred();
        else if(VisualTesting||Review)Callable.From(VisualCheck).CallDeferred();
#endif
    }
    void Say(string s){notice=s;messageTime=2.2f;}
    void Save()
    {
        try{profile.Save(file);}catch(Exception e){GD.PushError(e.Message);Say("Could not save on this device");}
    }
    void Show(Page p){Clear();page=p;pending=-1;clock.Paused=p!=Page.Match;}
    void Preview()
    {
        preview=new Actor(0,team,team*3,true,Gear.Sword);scene.Equip(preview);
    }
    void Home()
    {
        game=null;scene=profile.World;team=0;Preview();BuildLand(new Scenario(),true);Show(Page.Home);DrawWorld();
    }
    void Start(bool drill)
    {
        practice=drill;scene=drill?new Scenario():profile.World.Copy();
        var data=drill?new SetupData{Blue=6,Red=6,Level=0}:setup;
        if(drill)scene.Player.Equip(Gear.Lance);
        game=data.Create((uint)(73+profile.Sequence),scene);
        score=0;series=drill?0:profile.Begin();Save();
        clock=new Clock();mask=7;target=3;group=selectPage=lastHit=lastStep=0;zoom=78;
        yaw=tilt=0;lens=0;BuildLand(scene);Show(Page.Match);
        if(drill)Begin();DrawWorld();
    }
    void Begin(){game.Begin();Clear();Say("Drag to look   /   Left stick to move   /   Tap STRIKE");}
    void Finish(bool quit)
    {
        if(series!=0&&profile.Record(series,game.Result,score,quit))Save();
        series=0;
    }
    void Lens(int n)
    {
        Clear();lens=n;game.Autonomous=n>=3;
        if(n==4)free=cam.Position;
        if(!game.Autonomous)game.ReturnToControl();
        tilt=0;
    }
    void Back()
    {
        switch(page){
            case Page.Home:Show(Page.Exit);break;
            case Page.Army:team=0;Preview();Show(Page.Setup);Save();break;
            case Page.Hero:case Page.Settings:case Page.Guide:
                if(backPage!=Page.Army)team=0;Preview();Show(backPage);Save();break;
            case Page.Match:
                if(game.Phase==Stage.Result){Home();break;}
                if(pending>=0){pending=-1;break;}
                clock.Suspend();Show(Page.Pause);break;
            case Page.Pause:case Page.Orders:Show(Page.Match);break;
            default:Show(Page.Home);Save();break;
        }
    }
    public override void _Notification(int what)
    {
        if(hud==null)return;
        if(what==NotificationWMGoBackRequest)Back();
        if(what==NotificationApplicationPaused||what==NotificationApplicationFocusOut)
        {
            if(page==Page.Match&&game.Phase!=Stage.Result){pending=-1;Back();}
            Clear();Save();
        }
    }
    public override void _Process(double dt)
    {
        elapsed+=(float)dt;messageTime-=(float)dt;
        hud.Position=(GetViewport().GetVisibleRect().Size-hud.Size)*.5f;
        if(game!=null&&page==Page.Match&&game.Phase==Stage.Battle)
        {
            var a=hero;
            frame.Look=forward;frame.Move=Rules.Side(forward)*joy.X-forward*joy.Y;
            frame.Elevation=MathF.Tan(tilt)*Rules.Get(a.Weapon).Speed;
            if(lens==4){
                free+=Pos(frame.Move,(upId!=-1?1:0)-(downId!=-1?1:0))*(float)dt*22;
                free=free.Clamp(new G(-155,2,-155),new G(155,100,155));
            }
            int kills=a.Kills,before=game.Gate.Gate;
            int steps=clock.Pump(dt,game,ref frame);
            if(!game.Autonomous)score+=a.Kills-kills;
            if(steps>0){
                UpdateFieldAudio();
                if(game.Gate.Gate!=before)Play("Ram",fx);
                else if(a.Flash>0&&game.Tick-lastHit>5){Play("Impact",fx);lastHit=game.Tick;}
                else if(a.ReleaseTick>game.Tick-steps&&a.ReleaseTick>=0)Play(Rules.Get(a.Released).Speed>0?"Arrow":"Metal",fx,13,.44f);
                if(a.Alive&&a.Velocity.LengthSquared()>1&&game.Tick-lastStep>(a.Mounted?8:12)){
                    Play(a.Mounted?"Hoof":"Step",feet,13,.32f);lastStep=game.Tick;
                }
            }
            if(game.Phase!=Stage.Battle){Clear();pending=-1;selectPage=0;messageTime=0;if(game.Phase==Stage.Result)Finish(false);}
        }
        DrawWorld();hud.QueueRedraw();
    }
    void DrawWorld()
    {
        VisualRound();
        if(game==null){
            cam.Fov=55;
            float d=preview.Mounted?3.98f:2.62f;
            cam.Position=new G(0,1.38f,d);cam.LookAt(new G(0,preview.Mounted?1.56f:1.11f,0));
            var p=new G(-d*.42f,.095f,0);
            ActorView(preview,p,new Basis(G.Up,Mathf.Pi-.19f+MathF.Sin(elapsed*.5f)*.14f),0,false);
            shadows.Put(Basis.Identity,p);
        }
        else{
            bool planning=game.Phase==Stage.Deploy||pending>=0||page==Page.Orders;
            cam.Fov=planning?55:lens==1?69:lens==3?52:lens==5?48:55;
            var focus=hero;
            if(!focus.Alive&&game.Autonomous)foreach(var a in game.Units)if(a.Alive){focus=a;break;}
            V at=V.Lerp(focus.Previous,focus.P,clock.Alpha);
            G pivot=Pos(at,game.Surface(at)+Mathf.Lerp(focus.LastLift,focus.Lift,clock.Alpha)+1.48f+(focus.Mounted?.77f:0));
            G f=Pos(forward),aim=f+G.Up*MathF.Tan(tilt);
            if(planning){
                G center=game.Phase==Stage.Deploy?new G(0,0,23):pivot;
                cam.Position=center+G.Up*zoom+G.Back*.3f;cam.LookAt(center);
            }else if(lens==4){cam.Position=free;cam.LookAt(free+aim);}
            else if(lens==5){cam.Position=ChaseEye(pivot+new G(11*MathF.Sin(elapsed*.35f),6,11*MathF.Cos(elapsed*.35f)),pivot);cam.LookAt(pivot);}
            else if(lens==2){cam.Position=pivot+G.Up*27-f*6;cam.LookAt(pivot);}
            else if(lens==1){cam.Position=pivot+f*.17f;cam.LookAt(cam.Position+aim);}
            else{
                float dist=lens==3?9:4.1f;
                var eye=pivot-f*dist+G.Up*(lens==3?4:1.15f);
                eye=ChaseEye(eye,pivot);
                cam.Position=eye;cam.LookAt(pivot+aim*(Rules.Get(focus.Weapon).Speed>0?25:5));
            }
            if(game.Siege){gate.Visible=!game.Gate.Open;gate.Rotation=new G(0,0,.013f*(120-game.Gate.Gate)/30f);ram.Position=new G(0,1,-game.RamDistance*game.AttackSign);}
            if(rain!=null)rain.Position=cam.Position+G.Up*12;
            cam.Near=!planning&&lens==1?.043f:planning?.4f:.108f;
            G eyePos=eyePosition=cam.Position;float detail=12+profile.Options[0]*3.5f;
            // Cull individual actors before grouping. Keep parked horses and near shadow casters.
            Basis view=cam.Basis.Transposed();
            float tanV=Mathf.Tan(Mathf.DegToRad(cam.Fov)*.5f);
            var screen=GetViewport().GetVisibleRect().Size;
            float tanH=tanV*screen.X/Math.Max(1,screen.Y);
            bool InView(G point){
                var d=view*(point-eyePos);
                return d.Z<5&&Math.Abs(d.X)<5-d.Z*tanH&&Math.Abs(d.Y)<5-d.Z*tanV;
            }
            int corpses=24+profile.Options[0]*16;
            foreach(var a in game.Units){
                if(!a.Alive){FallenView(a,Pos(a.P,game.Surface(a.P)),eyePos,ref corpses);continue;}
                var v=V.Lerp(a.Previous,a.P,clock.Alpha);G p=Pos(v,game.Surface(v)+Mathf.Lerp(a.LastLift,a.Lift,clock.Alpha));
                bool far=p.DistanceSquaredTo(eyePos)>detail*detail;
                if(p.DistanceSquaredTo(eyePos)>100&&!InView(p)&&
                   !(a.Horse>0&&!a.Mounted&&InView(Pos(a.Park,game.Surface(a.Park)))))continue;
                var look=V.Lerp(a.LastFace,a.Facing,clock.Alpha);
                if(look.LengthSquared()<.0001f)look=a.Facing;
                ActorView(a,p,Turn(look),game.Tick,far,!planning&&lens==1&&a.Id==game.Player);
                if(!far)shadows.Put(Basis.Identity,p+G.Up*.025f);
                if(planning&&a.Group==group||lens==2&&a.Id==game.Player)
                    markers.Put(Basis.Identity.Scaled(new G(3.3f,1,3.3f)),p+G.Up*.055f);
            }
            for(int i=0;i<game.ShotCount;i++){var s=game.Shots[i];var v=V.Lerp(s.Previous,s.P,clock.Alpha);
                var shot=Pos(v,Mathf.Lerp(s.PreviousHeight+game.Surface(s.Previous),s.Height+game.Surface(s.P),clock.Alpha));
                var flight=Turn(s.Velocity)*X(Mathf.Atan2(s.Up,s.Velocity.Length())-Mathf.Pi/2);
                missiles[s.Weapon==Gear.Bow?0:s.Weapon==Gear.Crossbow?1:2].Put(flight,shot);}
        }
        Flush();shadows.Upload();foreach(var missile in missiles)missile.Upload();markers.Upload();DrawEffects();
    }
}
