using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using Iron;
using V=System.Numerics.Vector2;
using G=Godot.Vector3;

public partial class Field
{
    static Color C(string hex)=>new Color(hex);
    static G Pos(V p,float h=0)=>new G(p.X,h,-p.Y);
    static Basis Turn(V v)=>new Basis(G.Up,-Mathf.Atan2(v.X,v.Y));
    static readonly Color[] coats={C("244775"),C("305372"),C("35396b"),C("196169"),C("2a6251"),C("842f32"),C("972b22"),C("733249"),C("9d4626"),C("77332c")};
    byte[] source;
    readonly int[] offsets=new int[235];
    readonly Dictionary<int,ArrayMesh> shapes=new();
    readonly Dictionary<int,Batch> batches=new();
    class Batch
    {
        public MultiMeshInstance3D Node;
        public MultiMesh M;
        bool used;
        public int Count;
        public Transform3D[] Items=new Transform3D[8];
        public Color[] Slots;
        float[] packed;
        public Batch(Node3D parent,Mesh mesh,bool skin=false)
        {
            if(skin)Slots=new Color[8];
            M=new MultiMesh{UseCustomData=skin,UseColors=skin,TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=mesh,InstanceCount=8,VisibleInstanceCount=0};
            Node=new MultiMeshInstance3D{Multimesh=M,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            if(skin)for(int i=0;i<8;i++)M.SetInstanceColor(i,Colors.White);
            parent.AddChild(Node);
        }
        public void Put(Basis r,G p,Color tag=default)
        {
            if(Count==Items.Length)Array.Resize(ref Items,Items.Length*2);
            if(Slots!=null){if(Count==Slots.Length)Array.Resize(ref Slots,Items.Length);Slots[Count]=tag;}
            Items[Count++]=new Transform3D(r,p);
        }
        public void Upload()
        {
            if(Count==0 && !used)return;
            used=Count!=0;
            if(M.InstanceCount<Count){
                M.InstanceCount=Items.Length;
                if(Slots!=null)for(int i=0;i<Items.Length;i++)M.SetInstanceColor(i,Colors.White);
            }
            if(Count>=24&&Slots!=null){
                if(packed==null||packed.Length!=Items.Length*20)packed=new float[Items.Length*20];
                for(int i=0;i<Count;i++){
                    int index=i*20;var m=Items[i].Basis;var p=Items[i].Origin;var data=Slots[i];
                    packed[index]=m.X.X;packed[index+1]=m.Y.X;packed[index+2]=m.Z.X;packed[index+3]=p.X;
                    packed[index+4]=m.X.Y;packed[index+5]=m.Y.Y;packed[index+6]=m.Z.Y;packed[index+7]=p.Y;
                    packed[index+8]=m.X.Z;packed[index+9]=m.Y.Z;packed[index+10]=m.Z.Z;packed[index+11]=p.Z;
                    packed[index+12]=packed[index+13]=packed[index+14]=packed[index+15]=1;
                    packed[index+16]=data.R;packed[index+17]=data.G;packed[index+18]=data.B;packed[index+19]=data.A;
                }
                M.Buffer=packed;
            }else for(int i=0;i<Count;i++){
                M.SetInstanceTransform(i,Items[i]);if(Slots!=null)M.SetInstanceCustomData(i,Slots[i]);
            }
            M.VisibleInstanceCount=Count;Count=0;
        }
    }
    // One actor per row. Bone transforms are composed in actor space by the IK solver.
    // Compact the visible rows so a chase camera doesn't upload offscreen poses.
    const int Width=101;
    ShaderMaterial distanceSurface;
    G eyePosition;
    int row,capacity;
    float[] bones=new float[1002*Width*4];
    byte[] transfer;
    Image buffer;
    ImageTexture palette;
    Color tag;
    readonly int[] skinLod=new int[1002];
    static Texture2D MapTex(string name)=>GD.Load<Texture2D>("res://Art/"+name+".png");
    void LoadModels()
    {
        source=Godot.FileAccess.GetFileAsBytes("res://Art/Host.bin");
        using var r=new BinaryReader(new MemoryStream(source,false));
        if(new string(r.ReadChars(4))!="ISH6")throw new InvalidDataException("Host header");
        for(int i=0;i<105;i++){
            int key=r.ReadInt32();
            if(key!=i/35*100+i%35)throw new InvalidDataException("Host ID");
            offsets[key]=(int)r.BaseStream.Position;
            int v=r.ReadInt32(),f=r.ReadInt32();
            r.BaseStream.Seek(v*37+f*6,SeekOrigin.Current);
        }
        if(r.BaseStream.Position!=source.Length)throw new InvalidDataException("Host length");
        distanceSurface=Surface("distance");
        armourSurface.SetShaderParameter("alloy",MapTex("Alloy"));
        armourSurface.SetShaderParameter("fabric",MapTex("Linen"));
        armourSurface.SetShaderParameter("links",MapTex("Links"));
        armourSurface.SetShaderParameter("leather",MapTex("Hide"));
        armourSurface.SetShaderParameter("timber",MapTex("Oak"));
    }
    static G Vec(BinaryReader r)=>new(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    Mesh ReadMesh(int n,int team=0)
    {
        if(shapes.TryGetValue(n,out var ready))return ready;
        using var r=new BinaryReader(new MemoryStream(source,false));
        r.BaseStream.Position=offsets[n];
        int nv=r.ReadInt32(),nt=r.ReadInt32();
        var pts=new G[nv];var normals=new G[nv];var idx=new int[nt*3];var tint=new Color[nv];
        var uv=new Vector2[nv];var joints=new Vector2[nv];
        for(int k=0;k<nv;k++){
            pts[k]=Vec(r);normals[k]=Vec(r);uv[k]=new(r.ReadSingle(),r.ReadSingle());
            joints[k]=new(r.ReadByte(),r.ReadByte());
            tint[k]=new Color(r.ReadByte()/255f,r.ReadByte()/255f,r.ReadByte()/255f);
        }
        for(int i=0;i<idx.Length;i++)idx[i]=r.ReadUInt16();
        var arr=new Godot.Collections.Array();arr.Resize((int)Mesh.ArrayType.Max);
        arr[(int)Mesh.ArrayType.Vertex]=pts;arr[(int)Mesh.ArrayType.Normal]=normals;
        arr[(int)Mesh.ArrayType.TexUV]=uv;arr[(int)Mesh.ArrayType.TexUV2]=joints;
        arr[(int)Mesh.ArrayType.Index]=idx;arr[(int)Mesh.ArrayType.Color]=tint;
        var mesh=new ArrayMesh();mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arr);
        mesh.CustomAabb=new Aabb(new G(-3,-2,-4),new G(6,7,8));
        mesh.SurfaceSetMaterial(0,n>=200?distanceSurface:armourSurface);shapes[n]=mesh;return mesh;
    }
    void Model(int n,Basis rot,G pos)
    {
        if(!batches.TryGetValue(n,out var batch)){
            batches[n]=batch=new Batch(this,ReadMesh(n),true);
            if(n<100&&profile.Options[0]>=2)batch.Node.CastShadow=GeometryInstance3D.ShadowCastingSetting.On;
        }
        batch.Put(rot,pos,tag);
    }
    void Bone(int id,G p,Basis r)
    {
        int i=row*Width*4+id*12;
        bones[i]=r.X.X;bones[i+1]=r.Y.X;bones[i+2]=r.Z.X;bones[i+3]=p.X;
        bones[i+4]=r.X.Y;bones[i+5]=r.Y.Y;bones[i+6]=r.Z.Y;bones[i+7]=p.Y;
        bones[i+8]=r.X.Z;bones[i+9]=r.Y.Z;bones[i+10]=r.Z.Z;bones[i+11]=p.Z;
    }
    void Flush()
    {
        if(row>capacity||row<capacity/4 && capacity>32){
            capacity=16;
            while(capacity<row)capacity*=2;
            transfer=new byte[capacity*Width*16];
            buffer?.Dispose();buffer=Image.CreateEmpty(Width,capacity,false,Image.Format.Rgbaf);
            palette=ImageTexture.CreateFromImage(buffer);
            armourSurface.SetShaderParameter("joints",palette);
            distanceSurface.SetShaderParameter("joints",palette);
        }
        if(row>0){
            Buffer.BlockCopy(bones,0,transfer,0,row*Width*16);
            buffer.SetData(Width,capacity,false,Image.Format.Rgbaf,transfer);
            palette.Update(buffer);
        }
        foreach(var b in batches.Values)b.Upload();
        row=0;
    }
    static Basis X(float r)=>new(G.Right,r);
    static Basis Y(float r)=>new(G.Up,r);
    static Basis Z(float r)=>new(G.Back,r);
    static Basis Align(G from,G to)=>new(new Quaternion(from,to.Normalized()));
    // Shortest rotation from -Y. Build columns analytically to avoid redundant normalizations.
    static Basis Stretch(G delta,float standard)
    {
        float len=delta.Length();
        if(len<.00001f)return Basis.Identity;
        G dir=delta/len;
        if(dir.Y>.99991f)return X(Mathf.Pi).ScaledLocal(new G(1,len/standard,1));
        float k=1/(1-dir.Y),ax=dir.X*k,az=dir.Z*k;
        return new Basis(new G(1-dir.X*ax,dir.X,-dir.Z*ax),-delta/standard,new G(-dir.X*az,dir.Z,1-dir.Z*az));
    }
    void Limb(int first,G pivot,G goal,G pole,float a,float b)
    {
        G diff=goal-pivot;float len=Math.Max(.001f,diff.Length());G d=diff/len;
        float t=Mathf.Clamp((len*len+a*a-b*b)/(2*len),0,len);
        G hinge=pivot+d*t+(pole-d*d.Dot(pole)).Normalized()*Mathf.Sqrt(Math.Max(0,a*a-t*t));
        Bone(first,pivot,Stretch(hinge-pivot,a));
        Bone(first+1,hinge,Stretch(goal-hinge,b));
    }
    void Horse(Actor a,G pos,Basis turn,int lod,float phase,float moving,float bob,float time)
    {
        bool m=a.Mounted;
        float flow=m?moving:0;
        G park=m?pos:Pos(a.Park,game?.Surface(a.Park)??0);
        var orient=m?turn:Turn(a.ParkFace);
        G sway=G.Up*(m?bob:.008f*MathF.Sin(time*2));
        Bone(21,sway,X(-flow*.031f*MathF.Sin(phase)));
        Bone(22,sway+new G(0,1.268f,-.46f),X(.065f*MathF.Sin(time*2)+flow*.117f*MathF.Cos(phase)));
        Bone(23,sway+new G(0,1.357f,.738f),Z(.139f*MathF.Sin(time*3))*X(-.21f*flow));
        float gallop=Mathf.SmoothStep(4.8f,8.6f,a.Velocity.Length());
        for(int i=0;i<4;i++){
            bool back=i>=2;
            float side=i%2==0?1:-1;
            float cycle=phase+(back?Mathf.Pi:0)+(side>0?0:Mathf.Lerp(Mathf.Pi,.78f,gallop));
            G hip=new G(side*.174f,1.177f,back?.538f:-.484f)+sway;
            G target=new G(side*.178f,.013f+Math.Max(0,MathF.Cos(cycle))*.285f*flow,hip.Z-MathF.Sin(cycle)*flow*(.384f+.25f*gallop));
            if(lod==0&&game!=null){
                var wp=park+orient*target;
                target.Y+=Mathf.Clamp(game.Surface(new V(wp.X,-wp.Z))-park.Y,-.16f,.16f);
            }
            Limb(24+i*2,hip,target,back?G.Back:G.Forward,.59f,.596f);
        }
        Model(lod+20,orient,park);
    }
    void Tether(int id,G from,G to)=>Bone(id,from,Align(G.Up,to-from).ScaledLocal(new G(1,(to-from).Length(),1)));
    void ActorView(Actor a,G pos,Basis turn,int tick,bool far,bool hide=false,float died=0)
    {
        int id=a.Id;
        float distance=eyePosition.DistanceSquaredTo(pos);
        int prev=skinLod[id];float radius=5.3f+profile.Options[0]*1.32f;
        float threshold=radius*(prev==0?1.12f:.94f);
        float mid=(18+profile.Options[0]*5)*(prev==200?.94f:1.1f);
        int lod=skinLod[id]=distance<threshold*threshold?0:distance<mid*mid?100:200;
        if(game==null||hide)lod=0;
        Commander chief=a.Team==0?scene.Player:scene.Enemy;
        var color=coats[a.Team*5+a.Model/4];
        int tint=row*Width*4+396;
        bones[tint]=color.R;bones[tint+1]=color.G;bones[tint+2]=color.B;bones[tint+3]=a.Weapon==Gear.Bow&&a.Wind>0?1-a.Wind/(float)Rules.Get(Gear.Bow).Wind:0;
        tag=new Color((row%256)/255f,(row/256)/255f,((id*37+9)%17)/16f,a.Commander?1-chief.Skin*.22f:((id*23+8)%13)/12f);
        if(hide)bones[tint+3]-=2;
        bones[tint+4]=a.Commander?chief.Helmet:1;
        bones[tint+5]=a.Commander?chief.Armor:1;
        bones[tint+6]=a.Commander?chief.Gloves:1;
        bones[tint+7]=a.Commander?chief.Boots:1;
        float alpha=clock.Alpha;
        float time=(game==null?elapsed:(tick+alpha)/30f)+id*.71f;
        float phase=Mathf.Lerp(a.LastStride,a.Stride,alpha);
        float move=Mathf.Lerp(a.LastMotion,a.Motion,alpha);
        float step=MathF.Sin(phase)*move,cycle=MathF.Cos(phase)*move;
        float bob=(1-MathF.Cos(phase*2))*(a.Mounted?.032f:.021f)*move;
        if(a.Horse>0&&died==0)Horse(a,pos,turn,lod,phase,move,bob,time);
        float mounted=a.Mounted?1:0;
        bool climb=a.Climb>0&&(a.Climb<33||a.Climb>58);
        if(climb){step=MathF.Sin((a.Climb+alpha)*.42f);cycle=MathF.Cos((a.Climb+alpha)*.42f);}
        float mountBlend=mounted;
        if(a.ChangeTick>=0&&tick-a.ChangeTick<10){
            float blend=Mathf.SmoothStep(0,10,tick-a.ChangeTick+alpha);
            mountBlend=Mathf.Lerp(1-mounted,mounted,blend);
            var from=Pos(a.ChangeFrom,game.Surface(a.ChangeFrom));
            pos=from.Lerp(pos,blend)+G.Up*(.09f*MathF.Sin(blend*Mathf.Pi));
        }
        G hip=new G(0,.919f+bob+.646f*mountBlend-.067f*move*mounted,0);
        Gear item=a.Weapon;
        var stats=Rules.Get(item);
        float wind=a.Wind>0?Mathf.Clamp((stats.Wind-a.Wind-1+alpha)/stats.Wind,0,1):0;
        float recover=a.Cool>0&&a.ReleaseTick>=0?Mathf.Clamp((tick-a.ReleaseTick+alpha)/Math.Max(1,Rules.Get(a.Released).Rest),0,1):1;
        bool released=a.Wind==0&&recover<1&&a.Released==item;
        float action=released?1-Mathf.SmoothStep(.08f,1,recover):Mathf.SmoothStep(0,.53f,wind);
        float delivery=released?1:Mathf.SmoothStep(.51f,1,wind);
        float lane=(released?a.ReleaseLane:a.Lane) switch{Lane.Left=>1,Lane.Right=>-1,_=>0};
        bool high=(released?a.ReleaseLane:a.Lane)==Lane.High;
        float guard=Mathf.Lerp(a.LastGuard,a.GuardBlend,alpha);
        float breath=MathF.Sin(time*2.6f)*.009f;
        var torso=Y(cycle*.096f+lane*.38f*action*(1-delivery))*X(-.104f*move+breath+.046f*a.Flash+.19f*died);
        var chest=hip+G.Up*(.049f+breath*.42f);
        Bone(0,hip,Y(-cycle*.092f));Bone(1,chest,torso);
        Bone(2,chest+torso*new G(0,.537f,-.019f),Y(.05f*MathF.Sin(time))*X(-.046f*move-.21f*died));
        var cape=chest+torso*new G(0,.436f,.183f);
        var flutter=X(-.145f-.23f*move+.046f*MathF.Sin(time*4))*Z(.046f*step);
        Bone(15,cape,flutter);Bone(32,cape+flutter*new G(0,-.48f,.085f),flutter*X(-.064f-.092f*MathF.Sin(time*5)));
        var local=turn.Transposed()*Pos(a.Velocity);
        G travel=local.LengthSquared()>.001f?local.Normalized():G.Forward;
        for(int i=0;i<2;i++){
            int leg=9+i*3;float sign=1-i*2;
            G thigh=hip+new G(sign*.102f,0,0);
            G foot=new G(sign*.124f,.089f+Math.Max(0,sign*cycle)*.182f,0)+travel*(step*sign*.313f);
            if(lod==0&&game!=null&&!climb&&!a.Mounted&&died==0){
                var wp=pos+turn*foot;
                foot.Y+=Mathf.Clamp(game.Surface(new V(wp.X,-wp.Z))-pos.Y,-.16f,.16f);
            }
            foot=foot.Lerp(new G(sign*.388f,.855f+bob,-.139f),mountBlend);
            if(climb)foot=new G(sign*.154f,.22f+sign*.17f*step,-.169f);
            Limb(leg,thigh,foot,new G(mountBlend*sign*.8f,0,-1),.435f,.417f);
            Bone(leg+2,foot,X(-.21f*Math.Max(0,cycle*sign)) * Y(-sign*.088f));
        }
        G hand=hip+new G(.324f,.077f+mounted*.127f,-.232f+.177f*step);
        G left=hip+new G(-.369f,.167f,-.212f-.102f*step);
        float pitch=item switch{Gear.Lance=>-1.02f,Gear.Spear=>-.614f,Gear.Javelin=>-.27f,Gear.Greatsword=>-.74f,_=>-.424f};
        Basis tool=X(pitch)*Z(-.117f);
        if(hide){
            hand=hip+new G(.289f,.299f,-.691f);left=hip+new G(-.469f,.22f,-.651f);
            tool=X(-.694f)*Z(-.091f);
        }
        bool bow=item==Gear.Bow, cross=item==Gear.Crossbow, thrown=item==Gear.Javelin;
        left=left.Lerp(hip+new G(-.171f,.367f,-.506f),guard);
        if(bow||cross){
            var aim=Y(.19f*(1-action))*X(Mathf.Atan2(a.Elevation,stats.Speed)*action-.6f*(1-action));
            G anchor=hip+new G(.065f,.477f-.151f*(1-action),-.192f);
            float flex=bones[tint+3]+(hide?2:0);
            float pull=bow?.157f+.457f*flex:.184f;
            if(cross&&released)pull=Mathf.Lerp(-.326f,.184f,Mathf.SmoothStep(0,.85f,recover));
            G center=anchor+aim*new G(-.055f,0,bow?-.476f:-.134f);
            G nock=center+aim*G.Back*pull;
            hand=bow?nock:center;left=bow?center:center+aim*new G(-.054f,-.042f,-.294f);
            Bone(16,center,aim);
            for(int j=0;j<2;j++){
                float s=j==0?1:-1;
                Tether(19+j,center+aim*(bow?new G(0,.818f*s,.157f+flex*.084f):new G(s*.421f,0,-.326f)),nock);
            }
            if(a.Ammo>0&&(a.Wind>0||cross&&recover>.73f)){
                Bone(18,nock+aim*G.Forward*(bow?.57f:.31f),aim*X(-Mathf.Pi/2));Model(lod+(bow?32:33),turn,pos);
            }
        }else{
            var load=hip+(thrown?new G(.31f,.654f,.137f):high?new G(.281f,.83f,-.107f):new G(lane==0?.31f:.45f*lane,.424f,.018f));
            var hit=hip+new G(.164f+.098f*lane,high?.62f:lane==0?.23f:.39f,-.58f);
            hand=hand.Lerp(load.Lerp(hit,delivery),action);
            if(item==Gear.Greatsword){
                hand.X=Mathf.Clamp(hand.X,-.214f,.241f);
                hand.Z=Math.Min(hand.Z,-.366f);
            }
            float arc=lane*(.99f-1.18f*delivery);
            var impact=Y(arc)*X(Mathf.Lerp(thrown?-1.43f:high?.591f:-.512f,high?-1.36f:-1.56f,delivery));
            tool=tool.Slerp(impact,action);
            hand=hand.Lerp(hip+new G(.212f+.08f*lane,.404f+(high?.23f:0),-.435f),guard);
            tool=tool.Slerp(Z(.962f+lane*.49f)*X(-.31f),guard);
            if(item==Gear.Greatsword)left=hand-tool.Y*.167f;
            Bone(16,hand,tool);
        }
        if(climb){
            hand=hip+new G(.235f,.53f+.222f*step,-.285f);
            left=hip+new G(-.235f,.53f-.222f*step,-.285f);
        }
        if(a.Commander){
            float width=.956f+.044f*chief.Body;
            turn=turn.ScaledLocal(new G(width,1,1));
        }
        {
            for(int i=0;i<2;i++){
                float sign=1-i*2;int arm=3+3*i;
                G shoulder=chest+torso*new G(sign*.236f,.381f,0);
                G goal=i==0?hand:left;
                Limb(arm,shoulder,goal,new G(sign*.48f,-.72f,.92f),.321f,.296f);
                Bone(arm+2,goal,i==0||item==Gear.Greatsword?tool:Basis.Identity);
            }
            Model(lod+a.Model,turn,pos);
        }
        if(!climb&&died==0){
            if(!(thrown&&released&&recover<.72f))Model(lod+21+(int)item,turn,pos);
            if(a.Shield>0&&Rules.OneHand(item)){
                var orient=Y(Mathf.Lerp(1.07f,.09f,guard));
                // Translate the hand and shield together into the guard.
                Bone(17,left+orient*G.Forward*.042f,orient);
                Model(lod+(a.Model/4 is 1 or 4?31:30),turn,pos);
            }
        }
        row++;
    }
}
