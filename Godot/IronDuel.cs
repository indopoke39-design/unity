using Godot;
using System;
using System.Collections.Generic;

public partial class IronDuel : Node3D
{
    private sealed class Fighter {
        public Node3D Root, Body, Sword, Shield, LegL, LegR;
        public float Hp=100, Energy=100, Strike, Cool, Dash, Hurt, Step;
        public bool Guard, Landed;
        public Vector3 DashDir;
    }
    private Fighter player, enemy;
    private Camera3D camera;
    private StandardMaterial3D stone, dark, gold, steel, blue, red, sand;
    private float brain, orbit=1, elapsed, noticeTime;
    private string result="";
    private int wins, losses;
    private readonly Dictionary<int,Vector2> touches=new();
    private int stickId=-1, oldMask;
    private Vector2 stick;
    private bool pendingRestart;
    private Control ui;
    private Label status, score, endText, playerName, enemyName;
    private ColorRect hp1,hp2,en1,en2,thumb,attackBox,guardBox,dodgeBox,endPanel,restartBox;
    private readonly Rect2 stickArea=new(24,430,190,190), attackArea=new(1002,494,126,126), guardArea=new(862,516,126,104), dodgeArea=new(1002,370,126,106), restartArea=new(456,388,240,66);
    private readonly Color panel=new(.06f,.08f,.11f,.87f), active=new(.53f,.34f,.13f,.95f);
    private static readonly Color White=new(1,1,1);

    public override void _Ready(){
        Engine.MaxFps=60;
        stone=Mat(new(.29f,.31f,.34f)); dark=Mat(new(.09f,.105f,.13f));gold=Mat(new(.66f,.43f,.15f));steel=Mat(new(.66f,.73f,.77f));blue=Mat(new(.13f,.36f,.62f));red=Mat(new(.62f,.15f,.12f));sand=Mat(new(.39f,.32f,.25f));
        BuildArena();
        camera=new Camera3D{Fov=53,Near=.1f,Far=65};AddChild(camera);camera.Current=true;
        BuildHud();ResetRound();
    }
    private StandardMaterial3D Mat(Color c)=>new(){AlbedoColor=c,Roughness=.7f};
    private Node3D Pivot(Node3D parent,string name,Vector3 pos){
        var n=new Node3D{Name=name,Position=pos};parent.AddChild(n);return n;
    }
    private Node3D Part(Node3D parent,Mesh mesh,Vector3 pos,Vector3 scale,Material mat){
        var n=new MeshInstance3D{Mesh=mesh,Position=pos,Scale=scale,MaterialOverride=mat};parent.AddChild(n);return n;
    }
    private Node3D Box(Node3D p,Vector3 pos,Vector3 size,Material m)=>Part(p,new BoxMesh{Size=Vector3.One},pos,size,m);
    private Node3D Ball(Node3D p,Vector3 pos,Vector3 size,Material m)=>Part(p,new SphereMesh{Radius=.5f,Height=1,RadialSegments=12,Rings=6},pos,size,m);
    private Node3D Disc(Node3D p,Vector3 pos,Vector3 size,Material m)=>Part(p,new CylinderMesh{TopRadius=.5f,BottomRadius=.5f,Height=1,RadialSegments=24},pos,size,m);
    private void BuildArena(){
        var arena=Pivot(this,"StoneArena",Vector3.Zero);
        Disc(arena,new(0,-.55f,0),new(17.6f,1,17.6f),dark);
        Disc(arena,new(0,-.1f,0),new(16.6f,.2f,16.6f),sand);
        for(int i=0;i<32;i++){
            float a=i*Mathf.Tau/32;Vector3 p=new(Mathf.Sin(a),0,Mathf.Cos(a));
            Box(arena,p*8.25f+Vector3.Up*.52f,new(1.68f,1.04f,.65f),stone).Rotation=new(0,a,0);
            if(i%4==0){
                Disc(arena,p*8.35f+Vector3.Up*1.35f,new(.85f,2.7f,.85f),dark);
                Disc(arena,p*8.35f+Vector3.Up*2.75f,new(1,.24f,1),gold);
            }
            Box(arena,p*7.2f+Vector3.Up*.015f,new(1.35f,.025f,.12f),gold).Rotation=new(0,a,0);
        }
        Disc(arena,new(0,.012f,0),new(2.1f,.028f,2.1f),dark);
        for(int i=0;i<8;i++)Box(arena,Vector3.Up*.035f,new(.10f,.015f,1.7f),gold).Rotation=new(0,i*Mathf.Pi/4,0);
        var env=new Godot.Environment{BackgroundMode=Godot.Environment.BGMode.Color,BackgroundColor=new(.20f,.23f,.29f),AmbientLightSource=Godot.Environment.AmbientSource.Color,AmbientLightColor=new(.68f,.71f,.8f),AmbientLightEnergy=.65f};
        AddChild(new WorldEnvironment{Environment=env});
        var sun=new DirectionalLight3D{LightColor=new(1,.87f,.71f),LightEnergy=1.2f,ShadowEnabled=true,RotationDegrees=new(-48,-35,0)};AddChild(sun);
        AddChild(new DirectionalLight3D{LightColor=new(.52f,.67f,1),LightEnergy=.5f,RotationDegrees=new(-30,145,0)});
    }
    private Fighter CreateFighter(string name,Material cloth,Vector3 p){
        var f=new Fighter();f.Root=Pivot(this,name,p);f.Body=Pivot(f.Root,"Torso",new(0,1.12f,0));
        Box(f.Body,new(0,.22f,0),new(.77f,.78f,.43f),cloth);
        Box(f.Body,new(0,.25f,-.22f),new(.54f,.53f,.12f),steel);
        Box(f.Body,new(0,-.21f,0),new(.78f,.17f,.47f),dark);
        Ball(f.Body,new(0,.84f,0),new(.59f,.63f,.59f),steel);
        Box(f.Body,new(0,.86f,-.255f),new(.47f,.12f,.10f),dark);
        Box(f.Body,new(0,1.13f,0),new(.12f,.16f,.46f),cloth);
        f.LegL=Pivot(f.Root,"LeftLeg",new(-.22f,.95f,0));f.LegR=Pivot(f.Root,"RightLeg",new(.22f,.95f,0));
        foreach(var leg in new[]{f.LegL,f.LegR}){Box(leg,new(0,-.4f,0),new(.32f,.76f,.34f),dark);Box(leg,new(0,-.82f,-.10f),new(.35f,.25f,.54f),steel);}
        f.Sword=Pivot(f.Body,"WeaponArm",new(.49f,.42f,0));
        Ball(f.Sword,Vector3.Zero,new(.42f,.42f,.42f),steel);
        Box(f.Sword,new(0,-.31f,0),new(.24f,.58f,.28f),cloth);
        var grip=Pivot(f.Sword,"Grip",new(0,-.59f,-.08f));grip.RotationDegrees=new(-90,0,0);
        Disc(grip,new(0,.1f,0),new(.11f,.36f,.11f),dark);
        Box(grip,new(0,.32f,0),new(.45f,.09f,.13f),gold);
        Box(grip,new(0,.95f,0),new(.16f,1.2f,.065f),steel);
        Box(grip,new(0,.95f,-.035f),new(.04f,1.15f,.025f),gold);
        Box(grip,new(0,1.55f,0),new(.11f,.11f,.06f),steel).RotationDegrees=new(0,0,45);
        f.Shield=Pivot(f.Body,"ShieldArm",new(-.48f,.30f,0));
        Ball(f.Shield,Vector3.Zero,new(.39f,.39f,.39f),steel);
        Disc(f.Shield,new(0,-.18f,-.26f),new(.82f,.17f,.82f),gold).RotationDegrees=new(90,0,0);
        Disc(f.Shield,new(0,-.18f,-.36f),new(.70f,.09f,.70f),cloth).RotationDegrees=new(90,0,0);
        Ball(f.Shield,new(0,-.18f,-.43f),new(.24f,.24f,.15f),steel);
        return f;
    }
    private void ResetRound(){
        if(player!=null)player.Root.QueueFree();if(enemy!=null)enemy.Root.QueueFree();
        player=CreateFighter("AzureKnight",blue,new(0,0,3));enemy=CreateFighter("CrimsonKnight",red,new(0,0,-3));
        enemy.Root.RotationDegrees=new(0,180,0);
        result="";elapsed=0;brain=.3f;orbit=1;touches.Clear();stickId=-1;oldMask=0;stick=Vector2.Zero;
        camera.Position=new(0,4.5f,9.5f);camera.LookAt(new(0,1.1f,0));Say("FIGHT",1.3f);
        endPanel.Hide();restartBox.Hide();endText.Hide();UpdateHud();
    }
    public override void _Input(InputEvent e){
        if(e is InputEventScreenTouch t){
            if(t.Pressed){touches[t.Index]=t.Position;if(stickId<0&&stickArea.HasPoint(t.Position))stickId=t.Index;if(result!=""&&restartArea.HasPoint(t.Position))pendingRestart=true;}
            else{touches.Remove(t.Index);if(stickId==t.Index)stickId=-1;}
        } else if(e is InputEventScreenDrag d){if(touches.ContainsKey(d.Index))touches[d.Index]=d.Position;}
        else if(e is InputEventMouseButton m&&m.ButtonIndex==MouseButton.Left&&!OS.HasFeature("mobile")){
            if(m.Pressed){touches[-2]=m.Position;if(stickArea.HasPoint(m.Position))stickId=-2;if(result!=""&&restartArea.HasPoint(m.Position))pendingRestart=true;}
            else{touches.Remove(-2);if(stickId==-2)stickId=-1;}
        } else if(e is InputEventMouseMotion mm&&touches.ContainsKey(-2))touches[-2]=mm.Position;
    }
    private bool KeyDown(Key k)=>Input.IsPhysicalKeyPressed(k);
    private bool oldAttack,oldDodge,oldRestart;
    public override void _PhysicsProcess(double delta){
        float dt=Mathf.Min((float)delta,.05f);
        bool r=KeyDown(Key.R),retry=pendingRestart||(r&&!oldRestart);oldRestart=r;pendingRestart=false;
        if(result!=""){if(retry)ResetRound();return;}
        elapsed+=dt;noticeTime=Mathf.Max(0,noticeTime-dt);
        stick=touches.TryGetValue(stickId,out Vector2 t)?((t-stickArea.GetCenter())/70f).LimitLength(1):Vector2.Zero;
        Vector2 move=new((KeyDown(Key.D)||KeyDown(Key.Right)?1:0)-(KeyDown(Key.A)||KeyDown(Key.Left)?1:0),(KeyDown(Key.W)||KeyDown(Key.Up)?1:0)-(KeyDown(Key.S)||KeyDown(Key.Down)?1:0));
        move=(move+new Vector2(stick.X,-stick.Y)).LimitLength(1);
        int mask=0;foreach(var kv in touches){if(kv.Key==stickId)continue;if(attackArea.HasPoint(kv.Value))mask|=1;if(guardArea.HasPoint(kv.Value))mask|=2;if(dodgeArea.HasPoint(kv.Value))mask|=4;}
        bool a=KeyDown(Key.J)||KeyDown(Key.Space),b=KeyDown(Key.K)||KeyDown(Key.Shift);
        bool attack=(a&&!oldAttack)||((mask&1)!=0&&(oldMask&1)==0),dodge=(b&&!oldDodge)||((mask&4)!=0&&(oldMask&4)==0);
        oldAttack=a;oldDodge=b;oldMask=mask;
        Vector3 forward=enemy.Root.Position-player.Root.Position;forward.Y=0;if(forward.LengthSquared()<.001f)forward=-player.Root.Basis.Z;forward=forward.Normalized();Vector3 right=forward.Cross(Vector3.Up);
        player.Guard=(KeyDown(Key.L)||(mask&2)!=0)&&player.Energy>5&&player.Strike<=0&&player.Dash<=0&&player.Hurt<=0;
        Vector3 pv=right*move.X+forward*move.Y;
        if(dodge)Dodge(player,pv.LengthSquared()>.1f?pv:-forward);if(attack)Attack(player);
        float dist=enemy.Root.Position.DistanceTo(player.Root.Position);Vector3 dir=-forward;
        brain-=dt;if(brain<=0){brain=(float)GD.RandRange(.18,.42);if(GD.Randf()<.18f)orbit=-orbit;
            enemy.Guard=dist<2.8f&&player.Strike>0&&enemy.Energy>22&&enemy.Strike<=0&&enemy.Dash<=0&&GD.Randf()<.70f;
            if(!enemy.Guard&&dist<2.12f&&GD.Randf()<.65f)Attack(enemy);else if(!enemy.Guard&&dist<1.25f&&GD.Randf()<.2f)Dodge(enemy,-dir);}
        if(enemy.Energy<6||enemy.Strike>0||enemy.Dash>0||enemy.Hurt>0)enemy.Guard=false;
        Vector3 ev=dist>2.02f?dir:dist<1.4f?-dir:dir.Cross(Vector3.Up)*orbit*.54f;
        Tick(player,pv,forward,dt);Tick(enemy,ev,dir,dt);Separate();
        bool ph=StrikeReady(player),eh=StrikeReady(enemy);if(ph)Resolve(player,enemy);if(eh)Resolve(enemy,player);
        if(player.Hp<=0||enemy.Hp<=0){if(player.Hp<=0&&enemy.Hp<=0)result="DRAW";else if(enemy.Hp<=0){result="VICTORY";wins++;}else{result="DEFEAT";losses++;}player.Guard=enemy.Guard=false;endPanel.Show();endText.Show();restartBox.Show();endText.Text=result;}
        UpdateHud();
    }
    private void Attack(Fighter f){if(f.Cool>0||f.Strike>0||f.Dash>0||f.Guard||f.Hurt>0||f.Energy<22)return;f.Energy-=22;f.Strike=.64f;f.Cool=.83f;f.Landed=false;}
    private void Dodge(Fighter f,Vector3 d){if(f.Dash>0||f.Strike>0||f.Energy<24||f.Hurt>0)return;f.Energy-=24;f.Guard=false;f.Dash=.25f;f.DashDir=d.Normalized();}
    private void Tick(Fighter f,Vector3 v,Vector3 face,float dt){
        f.Cool=Mathf.Max(0,f.Cool-dt);f.Hurt=Mathf.Max(0,f.Hurt-dt);f.Strike=Mathf.Max(0,f.Strike-dt);f.Dash=Mathf.Max(0,f.Dash-dt);
        float speed=f.Guard?1.45f:f.Strike>0?.8f:f.Hurt>0?.35f:3.5f;if(f==enemy)speed*=.84f;
        Vector3 vel=f.Dash>0?f.DashDir*8:v*speed;f.Root.Position+=vel*dt;Clamp(f);
        if(face.LengthSquared()>.01f){float yaw=Mathf.Atan2(-face.X,-face.Z);f.Root.Rotation=new(0,Mathf.LerpAngle(f.Root.Rotation.Y,yaw,Mathf.Min(1,dt*13)),0);}
        if(f.Guard)f.Energy=Mathf.Max(0,f.Energy-9*dt);else if(f.Strike<=0&&f.Dash<=0)f.Energy=Mathf.Min(100,f.Energy+22*dt);
        f.Step+=vel.Length()*dt*4;float swing=Mathf.Sin(f.Step)*Mathf.Clamp(vel.Length()/2,0,1)*27;f.LegL.RotationDegrees=new(swing,0,0);f.LegR.RotationDegrees=new(-swing,0,0);
        float phase=1-f.Strike/.64f;float angle=f.Strike>0?(phase<.37f?Mathf.Lerp(-25,-105,phase/.37f):Mathf.Lerp(-105,83,Mathf.Clamp((phase-.37f)/.45f,0,1))):-25;
        f.Sword.RotationDegrees=f.Sword.RotationDegrees.Lerp(new(-20,angle,f.Strike>0?-35:-12),Mathf.Min(1,dt*25));
        f.Shield.RotationDegrees=f.Shield.RotationDegrees.Lerp(new(f.Guard?-40:0,f.Guard?25:-10,f.Guard?32:-8),Mathf.Min(1,dt*18));
        f.Body.RotationDegrees=f.Body.RotationDegrees.Lerp(new(f.Dash>0?17:0,f.Strike>0?angle*.16f:0,f.Hurt>0?12:0),Mathf.Min(1,dt*14));
    }
    private bool StrikeReady(Fighter f){if(f.Strike>0&&f.Strike<=.32f&&!f.Landed){f.Landed=true;return true;}return false;}
    private void Resolve(Fighter a,Fighter b){Vector3 d=b.Root.Position-a.Root.Position;d.Y=0;if(d.Length()>2.25f||(-a.Root.Basis.Z).Dot(d.Normalized())<.45f){if(a==player)Say("MISS");return;}if(b.Dash>0){if(b==player)Say("DODGED");return;}
        bool blocked=b.Guard&&b.Energy>=16&&(-b.Root.Basis.Z).Dot(-d.Normalized())>.25f;
        if(blocked){b.Energy-=16;b.Hp=Mathf.Max(0,b.Hp-4);Say(b==player?"BLOCKED":"ENEMY BLOCKED");}
        else{b.Hp=Mathf.Max(0,b.Hp-19);b.Hurt=.23f;b.Root.Position+=d.Normalized()*.28f;Clamp(b);Say(b==player?"HIT TAKEN":"CLEAN HIT");}}
    private void Clamp(Fighter f){Vector3 p=f.Root.Position;p.Y=0;if(p.Length()>7.2f)p=p.Normalized()*7.2f;f.Root.Position=p;}
    private void Separate(){Vector3 d=enemy.Root.Position-player.Root.Position;float m=d.Length();if(m<.95f){Vector3 n=m>.001f?d/m:-player.Root.Basis.Z;Vector3 push=n*(.95f-m)*.5f;player.Root.Position-=push;enemy.Root.Position+=push;Clamp(player);Clamp(enemy);}}
    public override void _Process(double delta){if(player==null)return;Vector3 d=enemy.Root.Position-player.Root.Position;d.Y=0;if(d.LengthSquared()<.001f)d=-player.Root.Basis.Z;d=d.Normalized();float t=1-Mathf.Exp(-(float)delta*8);camera.Position=camera.Position.Lerp(player.Root.Position-d*5.6f+Vector3.Up*3.8f,t);Vector3 look=player.Root.Position.Lerp(enemy.Root.Position,.57f)+Vector3.Up*1.1f;if(camera.Position.DistanceSquaredTo(look)>.001f)camera.LookAt(look);}
    private ColorRect Rect(Control parent,Rect2 r,Color c){var n=new ColorRect{Position=r.Position,Size=r.Size,Color=c,MouseFilter=Control.MouseFilterEnum.Ignore};parent.AddChild(n);return n;}
    private Label Text(Control parent,Rect2 r,string value,int size=24){var n=new Label{Position=r.Position,Size=r.Size,Text=value,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,MouseFilter=Control.MouseFilterEnum.Ignore};n.AddThemeFontSizeOverride("font_size",size);n.AddThemeColorOverride("font_color",White);parent.AddChild(n);return n;}
    private ColorRect Button(Rect2 r,string label){var n=Rect(ui,r,panel);Text(n,new Rect2(Vector2.Zero,r.Size),label,24);return n;}
    private ColorRect Meter(float x,float y,float w,float h,Color c){Rect(ui,new Rect2(x,y,w,h),panel);return Rect(ui,new Rect2(x+2,y+2,w-4,h-4),c);}
    private void BuildHud(){
        var layer=new CanvasLayer();AddChild(layer);ui=new Control{MouseFilter=Control.MouseFilterEnum.Ignore};layer.AddChild(ui);
        playerName=Text(ui,new(24,12,360,40),"AZURE",22);enemyName=Text(ui,new(768,12,360,40),"CRIMSON",22);
        hp1=Meter(24,55,360,22,new(.24f,.65f,.93f));hp2=Meter(768,55,360,22,new(.91f,.29f,.22f));en1=Meter(24,82,360,13,new(.9f,.72f,.28f));en2=Meter(768,82,360,13,new(.9f,.72f,.28f));
        Text(ui,new(400,8,352,40),"IRON DUEL",30);score=Text(ui,new(400,50,352,35),"",20);status=Text(ui,new(0,112,1152,58),"",36);
        Rect(ui,stickArea,new(.06f,.08f,.11f,.55f));thumb=Rect(ui,new(stickArea.GetCenter()-new Vector2(32,32),new Vector2(64,64)),new(.65f,.68f,.74f,.8f));
        attackBox=Button(attackArea,"ATTACK");guardBox=Button(guardArea,"GUARD");dodgeBox=Button(dodgeArea,"DODGE");
        endPanel=Rect(ui,new(0,216,1152,280),new(.045f,.055f,.07f,.95f));endText=Text(ui,new(0,254,1152,100),"",58);restartBox=Button(restartArea,"REMATCH");
    }
    private void Say(string s,float time=.7f){status.Text=s;noticeTime=time;}
    private void UpdateHud(){
        hp1.Size=new(Mathf.Max(0,356*player.Hp/100),18);hp2.Size=new(Mathf.Max(0,356*enemy.Hp/100),18);
        en1.Size=new(Mathf.Max(0,356*player.Energy/100),9);en2.Size=new(Mathf.Max(0,356*enemy.Energy/100),9);
        playerName.Text="AZURE  /  "+Mathf.CeilToInt(player.Hp)+" HP";enemyName.Text="CRIMSON  /  "+Mathf.CeilToInt(enemy.Hp)+" HP";
        score.Text=wins+" W  /  "+losses+" L  |  "+Mathf.FloorToInt(elapsed)+"s";status.Visible=noticeTime>0&&result=="";
        thumb.Position=stickArea.GetCenter()+stick*70-new Vector2(32,32);attackBox.Color=player.Strike>0?active:panel;guardBox.Color=player.Guard?active:panel;dodgeBox.Color=player.Dash>0?active:panel;
    }
}
