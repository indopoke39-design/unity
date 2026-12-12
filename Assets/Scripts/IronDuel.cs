using UnityEngine;

// Standalone procedural prototype; no external assets or packages required.
public sealed class IronDuel : MonoBehaviour
{
    sealed class Fighter {
        public Transform root, body, sword, shield, leftLeg, rightLeg;
        public float hp=100, stamina=100, strike, cool, dash, hurt, step;
        public bool guard, landed;
        public Vector3 dashDir;
    }
    Fighter player, enemy;
    Camera cam;
    Material stone, dark, gold, steel, blue, red, sand;
    float brain, orbit=1, noticeTime, elapsed;
    string notice="", result="";
    int wins, losses;
    Vector2 move;
    bool attackDown, dodgeDown, blockHeld, restartDown;
    int moveFinger=-1;
    Vector2 moveOrigin, touchStick;
    int heldMask;
    Rect stickRect, attackRect, blockRect, dodgeRect, restartRect;
    GUIStyle heading, small, button, center;
    const float Radius=7.2f, AttackRange=2.25f;
    static readonly Color Ink=new Color(.045f,.055f,.07f,.94f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot(){ if(FindObjectOfType<IronDuel>()==null) new GameObject("Iron Duel").AddComponent<IronDuel>(); }
    void Awake(){
        Application.targetFrameRate=60; QualitySettings.vSyncCount=0;
        Screen.orientation=ScreenOrientation.LandscapeLeft;
        RenderSettings.ambientLight=new Color(.45f,.47f,.53f);
        RenderSettings.fog=true; RenderSettings.fogColor=new Color(.20f,.23f,.29f); RenderSettings.fogMode=FogMode.Linear; RenderSettings.fogStartDistance=20; RenderSettings.fogEndDistance=48;
        stone=Mat(new Color(.29f,.31f,.34f)); dark=Mat(new Color(.09f,.105f,.13f)); gold=Mat(new Color(.66f,.43f,.15f)); steel=Mat(new Color(.66f,.73f,.77f)); blue=Mat(new Color(.13f,.36f,.62f)); red=Mat(new Color(.62f,.15f,.12f)); sand=Mat(new Color(.39f,.32f,.25f));
        BuildArena();
        cam=Camera.main;
        if(!cam){ var c=new GameObject("Main Camera"); c.tag="MainCamera"; cam=c.AddComponent<Camera>(); c.AddComponent<AudioListener>(); }
        cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=new Color(.20f,.23f,.29f); cam.fieldOfView=53; cam.nearClipPlane=.1f; cam.farClipPlane=65;
        ResetRound();
    }
    Material Mat(Color c){ var template=Resources.Load<Material>("IronDuelSurface"); var shader=template?template.shader:Shader.Find("Standard"); if(!shader) shader=Shader.Find("Diffuse"); var m=new Material(shader); m.color=c; if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",.25f); return m; }
    Transform Part(string name, PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat){
        var o=GameObject.CreatePrimitive(type); o.name=name; o.transform.SetParent(parent,false); o.transform.localPosition=pos; o.transform.localScale=scale; o.GetComponent<Renderer>().sharedMaterial=mat; Destroy(o.GetComponent<Collider>()); return o.transform;
    }
    Transform Pivot(string name,Transform parent,Vector3 pos){var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=pos;return t;}
    void BuildArena(){
        var root=Pivot("Arena",transform,Vector3.zero);
        Part("Foundation",PrimitiveType.Cylinder,root,new Vector3(0,-.55f,0),new Vector3(17.6f,.5f,17.6f),dark);
        Part("Arena floor",PrimitiveType.Cylinder,root,new Vector3(0,-.10f,0),new Vector3(16.6f,.10f,16.6f),sand);
        for(int i=0;i<32;i++){
            float a=i*Mathf.PI*2/32; Vector3 p=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
            var wall=Part("Stone parapet",PrimitiveType.Cube,root,p*8.25f+Vector3.up*.52f,new Vector3(1.68f,1.04f,.65f),stone); wall.rotation=Quaternion.LookRotation(p);
            if(i%4==0){ Part("Pillar",PrimitiveType.Cylinder,root,p*8.35f+Vector3.up*1.35f,new Vector3(.85f,1.35f,.85f),dark);Part("Pillar cap",PrimitiveType.Cylinder,root,p*8.35f+Vector3.up*2.75f,new Vector3(1,.12f,1),gold); }
            var tile=Part("Border inlay",PrimitiveType.Cube,root,p*7.2f+Vector3.up*.015f,new Vector3(1.35f,.025f,.12f),gold);tile.rotation=Quaternion.LookRotation(p);
        }
        Part("Center medallion",PrimitiveType.Cylinder,root,new Vector3(0,.012f,0),new Vector3(2.1f,.014f,2.1f),dark);
        for(int i=0;i<8;i++){var t=Part("Inlay",PrimitiveType.Cube,root,Vector3.up*.035f,new Vector3(.10f,.015f,1.7f),gold);t.localRotation=Quaternion.Euler(0,i*45,0);}
        var sun=new GameObject("Key light").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.35f;sun.color=new Color(1,.87f,.71f);sun.transform.rotation=Quaternion.Euler(48,-35,0);sun.shadows=LightShadows.Soft;
        var fill=new GameObject("Fill light").AddComponent<Light>();fill.type=LightType.Directional;fill.intensity=.6f;fill.color=new Color(.52f,.67f,1);fill.transform.rotation=Quaternion.Euler(30,145,0);
    }
    Fighter CreateFighter(string name,Material cloth,Vector3 position){
        var f=new Fighter(); f.root=Pivot(name,transform,position);f.body=Pivot("Torso pivot",f.root,new Vector3(0,1.12f,0));
        Part("Chest",PrimitiveType.Cube,f.body,new Vector3(0,.22f,0),new Vector3(.77f,.78f,.43f),cloth);
        Part("Breastplate",PrimitiveType.Cube,f.body,new Vector3(0,.25f,.22f),new Vector3(.54f,.53f,.12f),steel);
        Part("Waist",PrimitiveType.Cube,f.body,new Vector3(0,-.21f,0),new Vector3(.78f,.17f,.47f),dark);
        Part("Helmet",PrimitiveType.Sphere,f.body,new Vector3(0,.84f,0),new Vector3(.59f,.63f,.59f),steel);
        Part("Visor",PrimitiveType.Cube,f.body,new Vector3(0,.86f,.255f),new Vector3(.47f,.12f,.10f),dark);
        Part("Crest",PrimitiveType.Cube,f.body,new Vector3(0,1.13f,0),new Vector3(.12f,.16f,.46f),cloth);
        f.leftLeg=Pivot("Left leg",f.root,new Vector3(-.22f,.95f,0));f.rightLeg=Pivot("Right leg",f.root,new Vector3(.22f,.95f,0));
        foreach(var leg in new[]{f.leftLeg,f.rightLeg}){ Part("Leg armor",PrimitiveType.Cube,leg,new Vector3(0,-.4f,0),new Vector3(.32f,.76f,.34f),dark);Part("Boot",PrimitiveType.Cube,leg,new Vector3(0,-.82f,.10f),new Vector3(.35f,.25f,.54f),steel); }
        f.sword=Pivot("Weapon arm",f.body,new Vector3(.49f,.42f,0));
        Part("Shoulder",PrimitiveType.Sphere,f.sword,Vector3.zero,new Vector3(.42f,.42f,.42f),steel);
        Part("Arm",PrimitiveType.Cube,f.sword,new Vector3(0,-.31f,0),new Vector3(.24f,.58f,.28f),cloth);
        var grip=Pivot("Grip",f.sword,new Vector3(0,-.59f,.08f));grip.localRotation=Quaternion.Euler(90,0,0);
        Part("Handle",PrimitiveType.Cylinder,grip,new Vector3(0,.10f,0),new Vector3(.11f,.18f,.11f),dark);
        Part("Crossguard",PrimitiveType.Cube,grip,new Vector3(0,.32f,0),new Vector3(.45f,.09f,.13f),gold);
        Part("Blade",PrimitiveType.Cube,grip,new Vector3(0,.95f,0),new Vector3(.16f,1.2f,.065f),steel);
        Part("Blade ridge",PrimitiveType.Cube,grip,new Vector3(0,.95f,.035f),new Vector3(.04f,1.15f,.025f),gold);
        var tip=Part("Tip",PrimitiveType.Cube,grip,new Vector3(0,1.55f,0),new Vector3(.11f,.11f,.06f),steel);tip.localRotation=Quaternion.Euler(0,0,45);
        f.shield=Pivot("Shield arm",f.body,new Vector3(-.48f,.30f,0));
        Part("Shoulder",PrimitiveType.Sphere,f.shield,Vector3.zero,new Vector3(.39f,.39f,.39f),steel);
        Part("Shield rim",PrimitiveType.Cylinder,f.shield,new Vector3(0,-.18f,.26f),new Vector3(.82f,.085f,.82f),gold).localRotation=Quaternion.Euler(90,0,0);
        Part("Shield face",PrimitiveType.Cylinder,f.shield,new Vector3(0,-.18f,.36f),new Vector3(.70f,.045f,.70f),cloth).localRotation=Quaternion.Euler(90,0,0);
        Part("Shield boss",PrimitiveType.Sphere,f.shield,new Vector3(0,-.18f,.43f),new Vector3(.24f,.24f,.15f),steel);
        return f;
    }
    void ResetRound(){
        if(player!=null)Destroy(player.root.gameObject);if(enemy!=null)Destroy(enemy.root.gameObject);
        player=CreateFighter("Azure Knight",blue,new Vector3(0,0,-3));enemy=CreateFighter("Crimson Knight",red,new Vector3(0,0,3));
        enemy.root.rotation=Quaternion.Euler(0,180,0); result="";notice="FIGHT";noticeTime=1.3f;elapsed=0;brain=.3f;orbit=1;moveFinger=-1;heldMask=0;touchStick=Vector2.zero;
        cam.transform.position=player.root.position+new Vector3(0,4.5f,-6.5f);cam.transform.LookAt(new Vector3(0,1.1f,0));
    }
    void Layout(){float s=Mathf.Min(Screen.width/1000f,Screen.height/560f);float pad=24*s;float size=108*s;stickRect=new Rect(pad,Screen.height-190*s,166*s,166*s);attackRect=new Rect(Screen.width-pad-size,Screen.height-pad-size,size,size);blockRect=new Rect(attackRect.x-size-12*s,attackRect.y+12*s,size,size*.86f);dodgeRect=new Rect(attackRect.x,attackRect.y-size-10*s,size,size*.85f);restartRect=new Rect(Screen.width*.5f-100*s,Screen.height*.59f,200*s,55*s);}
    void ReadInput(){
        Layout();move=new Vector2((Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0),(Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)?1:0));attackDown=Input.GetKeyDown(KeyCode.J)||Input.GetKeyDown(KeyCode.Space);dodgeDown=Input.GetKeyDown(KeyCode.K)||Input.GetKeyDown(KeyCode.LeftShift);blockHeld=Input.GetKey(KeyCode.L)||Input.GetKey(KeyCode.Mouse1);restartDown=Input.GetKeyDown(KeyCode.R);
        int mask=0;bool foundMove=false;
        for(int i=0;i<Input.touchCount;i++){
            Touch t=Input.GetTouch(i);Vector2 p=new Vector2(t.position.x,Screen.height-t.position.y);
            if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled)continue;
            if(result!=""&&restartRect.Contains(p)&&t.phase==TouchPhase.Began)restartDown=true;
            if(t.phase==TouchPhase.Began&&stickRect.Contains(p)&&moveFinger<0){moveFinger=t.fingerId;moveOrigin=stickRect.center;}
            if(t.fingerId==moveFinger){foundMove=true;touchStick=Vector2.ClampMagnitude((p-moveOrigin)/(stickRect.width*.38f),1);move+=new Vector2(touchStick.x,-touchStick.y);continue;}
            if(attackRect.Contains(p))mask|=1;if(blockRect.Contains(p))mask|=2;if(dodgeRect.Contains(p))mask|=4;
        }
        if(!foundMove){moveFinger=-1;touchStick=Vector2.zero;}
        if(Input.touchCount==0&&Input.GetMouseButton(0)){
            Vector2 p=new Vector2(Input.mousePosition.x,Screen.height-Input.mousePosition.y);
            if(stickRect.Contains(p)){touchStick=Vector2.ClampMagnitude((p-stickRect.center)/(stickRect.width*.38f),1);move+=new Vector2(touchStick.x,-touchStick.y);}
            if(attackRect.Contains(p))mask|=1;if(blockRect.Contains(p))mask|=2;if(dodgeRect.Contains(p))mask|=4;
            if(result!=""&&restartRect.Contains(p)&&Input.GetMouseButtonDown(0))restartDown=true;
        }
        attackDown|=(mask&1)!=0&&(heldMask&1)==0;dodgeDown|=(mask&4)!=0&&(heldMask&4)==0;blockHeld|=(mask&2)!=0;heldMask=mask;move=Vector2.ClampMagnitude(move,1);
    }
    void Update(){
        ReadInput(); if(result!=""){if(restartDown)ResetRound();return;}
        float dt=Mathf.Min(Time.deltaTime,.05f);elapsed+=dt;noticeTime=Mathf.Max(0,noticeTime-dt);
        Vector3 forward=enemy.root.position-player.root.position;forward.y=0;if(forward.sqrMagnitude<.001f)forward=player.root.forward;forward.Normalize();Vector3 right=Vector3.Cross(Vector3.up,forward);
        player.guard=blockHeld&&player.stamina>5&&player.strike<=0&&player.dash<=0&&player.hurt<=0;
        if(dodgeDown)Dodge(player,move.sqrMagnitude>.1f?right*move.x+forward*move.y:-forward);
        if(attackDown)Attack(player);
        Vector3 playerVelocity=right*move.x+forward*move.y;
        Vector3 toPlayer=player.root.position-enemy.root.position;toPlayer.y=0;float dist=toPlayer.magnitude;Vector3 dir=dist>.001f?toPlayer/dist:enemy.root.forward;
        brain-=dt; if(brain<=0){brain=Random.Range(.18f,.42f);if(Random.value<.18f)orbit=-orbit;enemy.guard=dist<2.8f&&player.strike>0&&enemy.stamina>22&&enemy.strike<=0&&enemy.dash<=0&&Random.value<.70f;if(!enemy.guard&&dist<2.12f&&Random.value<.65f)Attack(enemy);else if(!enemy.guard&&dist<1.25f&&Random.value<.20f)Dodge(enemy,-dir);}
        if(enemy.stamina<6||enemy.strike>0||enemy.dash>0||enemy.hurt>0)enemy.guard=false;
        Vector3 ev=dist>2.02f?dir:dist<1.4f?-dir:Vector3.Cross(Vector3.up,dir)*orbit*.54f;
        Tick(player,playerVelocity,forward,dt);Tick(enemy,ev,dir,dt);Separate();
        bool ph=StrikeReady(player),eh=StrikeReady(enemy);if(ph)Resolve(player,enemy);if(eh)Resolve(enemy,player);
        if(player.hp<=0||enemy.hp<=0){if(player.hp<=0&&enemy.hp<=0)result="DRAW";else if(enemy.hp<=0){result="VICTORY";wins++;}else{result="DEFEAT";losses++;}player.guard=enemy.guard=false;}
    }
    void Attack(Fighter f){if(f.cool>0||f.strike>0||f.dash>0||f.guard||f.hurt>0||f.stamina<22)return;f.stamina-=22;f.strike=.64f;f.cool=.83f;f.landed=false;}
    void Dodge(Fighter f,Vector3 dir){if(f.dash>0||f.strike>0||f.stamina<24||f.hurt>0)return;f.stamina-=24;f.guard=false;f.dash=.25f;f.dashDir=dir.normalized;}
    void Tick(Fighter f,Vector3 v,Vector3 face,float dt){
        f.cool=Mathf.Max(0,f.cool-dt);f.hurt=Mathf.Max(0,f.hurt-dt);f.strike=Mathf.Max(0,f.strike-dt);f.dash=Mathf.Max(0,f.dash-dt);
        float speed=f.guard?1.45f:f.strike>0?0.8f:f.hurt>0?.35f:3.5f;if(f==enemy)speed*=.84f;
        Vector3 velocity=f.dash>0?f.dashDir*8f:v*speed;f.root.position+=velocity*dt;Clamp(f);
        if(face.sqrMagnitude>.01f)f.root.rotation=Quaternion.Slerp(f.root.rotation,Quaternion.LookRotation(face),dt*13);
        if(f.guard)f.stamina=Mathf.Max(0,f.stamina-9*dt);else if(f.strike<=0&&f.dash<=0)f.stamina=Mathf.Min(100,f.stamina+22*dt);
        f.step+=velocity.magnitude*dt*4;float swing=Mathf.Sin(f.step)*Mathf.Clamp01(velocity.magnitude/2)*27;f.leftLeg.localRotation=Quaternion.Euler(swing,0,0);f.rightLeg.localRotation=Quaternion.Euler(-swing,0,0);
        float phase=1-f.strike/.64f;float angle=f.strike>0?(phase<.37f?Mathf.Lerp(-25,-105,phase/.37f):Mathf.Lerp(-105,83,Mathf.Clamp01((phase-.37f)/.45f))):-25;
        f.sword.localRotation=Quaternion.Slerp(f.sword.localRotation,Quaternion.Euler(-20,angle,f.strike>0?-35:-12),dt*25);f.shield.localRotation=Quaternion.Slerp(f.shield.localRotation,Quaternion.Euler(f.guard?-40:0,f.guard?25:-10,f.guard?32:-8),dt*18);f.body.localRotation=Quaternion.Slerp(f.body.localRotation,Quaternion.Euler(f.dash>0?17:0,f.strike>0?angle*.16f:0,f.hurt>0?12:0),dt*14);
    }
    bool StrikeReady(Fighter f){if(f.strike>0&&f.strike<=.32f&&!f.landed){f.landed=true;return true;}return false;}
    void Resolve(Fighter a,Fighter b){Vector3 d=b.root.position-a.root.position;d.y=0;if(d.magnitude>AttackRange||Vector3.Dot(a.root.forward,d.normalized)<.45f){if(a==player)Say("MISS");return;}if(b.dash>0){if(b==player)Say("DODGED");return;}
        bool blocked=b.guard&&b.stamina>=16&&Vector3.Dot(b.root.forward,-d.normalized)>.25f;
        if(blocked){b.stamina-=16;b.hp=Mathf.Max(0,b.hp-4);Say(b==player?"BLOCKED":"ENEMY BLOCKED");}
        else {b.hp=Mathf.Max(0,b.hp-19);b.hurt=.23f;b.root.position+=d.normalized*.28f;Clamp(b);Say(b==player?"HIT TAKEN":"CLEAN HIT");}
    }
    void Say(string s){notice=s;noticeTime=.7f;}
    void Clamp(Fighter f){Vector3 p=f.root.position;p.y=0;if(p.magnitude>Radius)p=p.normalized*Radius;f.root.position=p;}
    void Separate(){Vector3 d=enemy.root.position-player.root.position;float mag=d.magnitude;if(mag<.95f){Vector3 n=mag>.001f?d/mag:player.root.forward;Vector3 push=n*(.95f-mag)*.5f;player.root.position-=push;enemy.root.position+=push;Clamp(player);Clamp(enemy);}}
    void LateUpdate(){if(player==null)return;Vector3 d=enemy.root.position-player.root.position;d.y=0;if(d.sqrMagnitude<.001f)d=player.root.forward;d.Normalize();Vector3 target=player.root.position-d*5.6f+Vector3.up*3.8f;cam.transform.position=Vector3.Lerp(cam.transform.position,target,1-Mathf.Exp(-Time.deltaTime*8));Vector3 look=Vector3.Lerp(player.root.position,enemy.root.position,.57f)+Vector3.up*1.1f;cam.transform.rotation=Quaternion.Slerp(cam.transform.rotation,Quaternion.LookRotation(look-cam.transform.position),1-Mathf.Exp(-Time.deltaTime*10));}
    void Fill(Rect r,Color c){Color old=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
    void Bar(Rect r,float v,Color c){Fill(r,Ink);Fill(new Rect(r.x+2,r.y+2,Mathf.Max(0,(r.width-4)*Mathf.Clamp01(v)),r.height-4),c);}
    void Control(Rect r,string text,bool active){Fill(r,active?new Color(.53f,.34f,.13f,.95f):new Color(.07f,.09f,.12f,.82f));GUI.Label(r,text,button);}
    void OnGUI(){if(player==null)return;Layout();float s=Mathf.Min(Screen.width/1000f,Screen.height/560f);int font=Mathf.Max(12,Mathf.RoundToInt(18*s));if(heading==null){heading=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold};small=new GUIStyle(GUI.skin.label);button=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};center=new GUIStyle(button);}heading.fontSize=font;small.fontSize=font;button.fontSize=font;center.fontSize=font*2;heading.normal.textColor=small.normal.textColor=button.normal.textColor=center.normal.textColor=Color.white;
        float w=Screen.width*.31f,p=20*s;GUI.Label(new Rect(p,p,w,28*s),"AZURE  /  "+Mathf.CeilToInt(player.hp)+" HP",heading);GUI.Label(new Rect(Screen.width-p-w,p,w,28*s),"CRIMSON  /  "+Mathf.CeilToInt(enemy.hp)+" HP",heading);
        Bar(new Rect(p,49*s,w,17*s),player.hp/100,new Color(.24f,.65f,.93f));Bar(new Rect(Screen.width-p-w,49*s,w,17*s),enemy.hp/100,new Color(.91f,.29f,.22f));Bar(new Rect(p,70*s,w,9*s),player.stamina/100,new Color(.9f,.72f,.28f));Bar(new Rect(Screen.width-p-w,70*s,w,9*s),enemy.stamina/100,new Color(.9f,.72f,.28f));
        GUI.Label(new Rect(Screen.width*.36f,p,Screen.width*.28f,28*s),"IRON DUEL",button);GUI.Label(new Rect(Screen.width*.36f,48*s,Screen.width*.28f,28*s),$"{wins} W  /  {losses} L   |   {Mathf.FloorToInt(elapsed)}s",button);
        if(noticeTime>0&&result=="")GUI.Label(new Rect(0,Screen.height*.20f,Screen.width,50*s),notice,center);
        if(result==""){Fill(stickRect,new Color(.05f,.07f,.09f,.55f));Vector2 k=stickRect.center+touchStick*stickRect.width*.38f;float kr=stickRect.width*.18f;Fill(new Rect(k.x-kr,k.y-kr,kr*2,kr*2),new Color(.65f,.68f,.74f,.7f));Control(attackRect,"ATTACK",player.strike>0);Control(blockRect,"GUARD",player.guard);Control(dodgeRect,"DODGE",player.dash>0);if(!Application.isMobilePlatform)GUI.Label(new Rect(0,Screen.height-28*s,Screen.width,26*s),"WASD / arrows  •  J / Space attack  •  L guard  •  K / Shift dodge",button);}
        else{Fill(new Rect(0,Screen.height*.32f,Screen.width,Screen.height*.4f),Ink);GUI.Label(new Rect(0,Screen.height*.36f,Screen.width,70*s),result,center);GUI.Label(new Rect(0,Screen.height*.49f,Screen.width,30*s),"Wins "+wins+"   /   Losses "+losses,button);Control(restartRect,"REMATCH  /  R",false);}
    }
}
