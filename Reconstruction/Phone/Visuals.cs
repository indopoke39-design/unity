using System;
using System.Collections.Generic;
using Godot;
using Iron;
using V=System.Numerics.Vector2;
using G=Godot.Vector3;

// Presentation only: simulation state, navigation and damage remain authoritative in Core.
public partial class Field
{
    ShaderMaterial terrainSurface, armourSurface;
    ProceduralSkyMaterial skySurface;
    readonly Dictionary<string,ShaderMaterial> masonry=new();
    Battle visualBattle;
    readonly AudioStreamPlayer3D[] fieldAudio=new AudioStreamPlayer3D[6];
    Battle soundBattle;
    int fieldSoundTick=-20,fieldSoundSlot;
    void InitFieldAudio(){
        for(int i=0;i<fieldAudio.Length;i++){fieldAudio[i]=new AudioStreamPlayer3D{UnitSize=3,MaxDistance=30};AddChild(fieldAudio[i]);}
    }
    void FieldSound(string id,G pos,float gain){
        if(profile.Options[13]==0)return;
        if(!sounds.TryGetValue(id,out var stream))sounds[id]=stream=GD.Load<AudioStream>("res://Audio/"+id+".wav");
        if(stream==null)return;
        var channel=fieldAudio[fieldSoundSlot++%fieldAudio.Length];channel.Position=pos;channel.Stream=stream;channel.VolumeDb=Mathf.LinearToDb(Math.Max(.0001f,gain*profile.Options[13]*.01f));channel.Play();
    }
    void UpdateFieldAudio(){
        if(soundBattle!=game){soundBattle=game;fieldSoundTick=-20;fieldSoundSlot=0;foreach(var a in fieldAudio)a.Stop();}
        if(game.Tick-fieldSoundTick<5||profile.Options[13]==0)return;
        Actor impact=null,mover=null;float nearImpact=18*18,nearMove=11*11;
        foreach(var a in game.Units){
            if(a.Id==game.Player||!a.Alive)continue;
            var pos=Pos(a.P,game.Surface(a.P));float d=pos.DistanceSquaredTo(cam.Position);
            if(a.Flash>0&&d<nearImpact){impact=a;nearImpact=d;}
            if(a.Velocity.LengthSquared()>2&&d<nearMove){mover=a;nearMove=d;}
        }
        if(impact!=null){FieldSound("Impact",Pos(impact.P,game.Surface(impact.P)+1.1f),.35f);fieldSoundTick=game.Tick;}
        else if(mover!=null&&game.Tick-fieldSoundTick>=10){FieldSound(mover.Mounted?"Hoof":"Step",Pos(mover.P,game.Surface(mover.P)),.15f);fieldSoundTick=game.Tick;}
    }
    int[] fallTicks=Array.Empty<int>();
    static ShaderMaterial Surface(string name)
    {
        return new ShaderMaterial{Shader=GD.Load<Shader>($"res://Shaders/{name}.gdshader")};
    }
    void VisualInit()
    {
        terrainSurface=Surface("terrain");
        terrainSurface.SetShaderParameter("earth",MapTex("Earth"));
        terrainSurface.SetShaderParameter("mineral",MapTex("Karst"));armourSurface=Surface("armour");
        skySurface=new ProceduralSkyMaterial{SkyCurve=.22f,GroundCurve=.16f,SunAngleMax=12f};
        atmosphere.Sky=new Sky{SkyMaterial=skySurface};
        atmosphere.BackgroundMode=Godot.Environment.BGMode.Sky;
    }
    void VisualQuality()
    {
        float quality=profile.Options[0]/5f;
        GetViewport().Msaa3D=profile.Options[0]>=5?Viewport.Msaa.Msaa4X:profile.Options[0]>=3?Viewport.Msaa.Msaa2X:Viewport.Msaa.Disabled;
        terrainSurface?.SetShaderParameter("quality",quality);
        armourSurface?.SetShaderParameter("quality",quality);
        foreach(var m in masonry.Values)m.SetShaderParameter("quality",quality);
        sun.DirectionalShadowMaxDistance=profile.Options[0]>=4?48:30;
        foreach(var pair in batches)pair.Value.Node.CastShadow=profile.Options[0]>=2&&pair.Key<100?GeometryInstance3D.ShadowCastingSetting.On:GeometryInstance3D.ShadowCastingSetting.Off;
    }
    void VisualWeather(Scenario q,bool menu,Color sky)
    {
        bool night=q.Light==Daylight.Night,day=q.Light==Daylight.Day;
        Color zenith=night?C("0b1633"):day?C("4f8db7"):C("5a7396");
        if(q.Weather!=Weather.Clear)zenith=zenith.Lerp(C("536370"),.74f);
        skySurface.SkyTopColor=menu?C("182b40"):zenith;
        skySurface.SkyHorizonColor=menu?C("65717b"):sky;
        skySurface.GroundBottomColor=C("2c302d");skySurface.GroundHorizonColor=skySurface.SkyHorizonColor;
        terrainSurface.SetShaderParameter("wetness",q.Weather==Weather.Rain?1f:0f);


        armourSurface.SetShaderParameter("wetness",q.Weather==Weather.Rain?1f:0f);
        VisualQuality();
    }
    Material Stone(string tone)
    {
        return Facade(tone,0);
    }
    static bool MasonryTone(string tone)=>tone is "746e65" or "827b71" or "65615d" or "a69a83" or "414951" or "303b42";
    void Banner(Node3D parent,G pos,G size,string tone)
    {
        var mat=Surface("banner");mat.SetShaderParameter("cloth",C(tone));
        var mesh=new PlaneMesh{Size=new Vector2(size.X,size.Y),SubdivideWidth=8,SubdivideDepth=12,Orientation=(PlaneMesh.OrientationEnum)2};
        parent.AddChild(new MeshInstance3D{Mesh=mesh,Position=pos,MaterialOverride=mat,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
    }
    // Single reusable mesh, instanced; vegetation never obstructs the playable formation routes.
    Mesh GrassMesh(Material mat)
    {
        var pts=new List<G>();var ns=new List<G>();var indices=new List<int>();
        for(int blade=0;blade<5;blade++){
            float a=blade*2.39996f;G side=new(Mathf.Cos(a),0,Mathf.Sin(a));G bend=new(-side.Z,0,side.X);
            G root=side*(.05f+blade*.029f);float h=.138f+blade*.034f;
            int k=pts.Count;pts.Add(root-side*.016f);pts.Add(root+side*.016f);pts.Add(root+bend*.04f+G.Up*h*.58f-side*.009f);pts.Add(root+bend*.04f+G.Up*h*.58f+side*.009f);pts.Add(root+bend*.105f+G.Up*h);
            for(int j=0;j<5;j++)ns.Add((G.Up*.35f+bend).Normalized());indices.AddRange(new[]{k,k+2,k+1,k+1,k+2,k+3,k+2,k+4,k+3});
        }
        var a0=new Godot.Collections.Array();a0.Resize((int)Mesh.ArrayType.Max);a0[(int)Mesh.ArrayType.Vertex]=pts.ToArray();a0[(int)Mesh.ArrayType.Normal]=ns.ToArray();a0[(int)Mesh.ArrayType.Index]=indices.ToArray();
        var mesh=new ArrayMesh();mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,a0);mesh.SurfaceSetMaterial(0,mat);return mesh;
    }
    void BuildHorizon(Node3D parent,bool menu,bool valley,bool fort)
    {
        // Two continuous rings with irregular slopes instead of repeated cone silhouettes.
        const int seg=362,bands=11;
        for(int layer=0;layer<2;layer++){
            G[] pts=new G[(seg+1)*bands];G[] normals=new G[pts.Length];Color[] tint=new Color[pts.Length];int[] indices=new int[seg*(bands-1)*6];
            float peak=valley?48:fort?26:36;float radius=layer==0?224:278;
            Color rock=menu?C("354452"):valley?C("837062"):C("68776b");if(layer==1)rock=rock.Lerp(C("a3b0bc"),.34f);
            for(int j=0;j<bands;j++)for(int i=0;i<=seg;i++){
                float a=(i%seg)*Mathf.Tau/seg;float t=j/(float)(bands-1);float r=radius+(t-.5f)*(layer==0?77:84);
                float shape=.53f+.21f*Mathf.Sin(a*7+layer)+.13f*Mathf.Cos(a*13+1.2f*layer)+.09f*Mathf.Sin(a*23+.7f);
                shape+=.063f*MathF.Sin(a*47+layer)+.041f*MathF.Sin(a*83+.43f*j)+.02f*MathF.Cos(a*162);
                float height=Mathf.Sin(t*Mathf.Pi)*(peak*shape+10)*(1+layer*.20f);
                float px=r*Mathf.Cos(a),pz=r*Mathf.Sin(a);int k=j*(seg+1)+i;
                pts[k]=new G(px,height-1,pz);normals[k]=new G(Mathf.Cos(a)*.25f,1,Mathf.Sin(a)*.25f).Normalized();tint[k]=rock.Lerp(C("a6a197"),Mathf.Clamp(height/85,0,.4f)).Darkened(.08f+.08f*MathF.Sin(a*42+.7f*j)+.04f*MathF.Cos(a*93));
            }
            int n=0;for(int j=0;j<bands-1;j++)for(int i=0;i<seg;i++){int k=j*(seg+1)+i;indices[n++]=k;indices[n++]=k+seg+1;indices[n++]=k+1;indices[n++]=k+1;indices[n++]=k+seg+1;indices[n++]=k+seg+2;}
            var arr=new Godot.Collections.Array();arr.Resize((int)Mesh.ArrayType.Max);arr[(int)Mesh.ArrayType.Vertex]=pts;arr[(int)Mesh.ArrayType.Normal]=normals;arr[(int)Mesh.ArrayType.Color]=tint;arr[(int)Mesh.ArrayType.Index]=indices;
            var mesh=new ArrayMesh();mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arr);
            parent.AddChild(new MeshInstance3D{Mesh=mesh,MaterialOverride=new StandardMaterial3D{ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,CullMode=BaseMaterial3D.CullModeEnum.Disabled,Roughness=1},CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        }
    }
    void ScatterDetail(Scenario q,Node3D parent,Random rng)
    {
        bool valley=q.Map==Landscape.Ashen,fort=q.Map==Landscape.Ironhold;
        var mat=Surface("windgrass");mat.SetShaderParameter("grass_color",C(valley?"8b7952":fort?"77794d":"576d39"));mat.SetShaderParameter("wind",q.Weather==Weather.Rain?1.25f:.72f);
        var batch=new Batch(parent,GrassMesh(mat));
        int density=950+profile.Options[5]*1180;
        for(int i=0;i<density;i++){
            float x=rng.NextSingle()*180-90,z=rng.NextSingle()*180-90;
            if((Math.Abs(z)<3.3f&&Math.Abs(x)>11)||Math.Abs(x)<1.8f)continue;
            float patch=Mathf.Sin(x*.12f)*Mathf.Cos(z*.16f);
            if(patch<-.3f&&rng.NextSingle()<.72f)continue;
            if(valley&&Math.Abs(z)<7&&Math.Abs(x)>9&&Math.Abs(x)<46)continue;
            float k=.49f+rng.NextSingle()*.63f;float ground=Battle.Ground(q.Map,new V(x,-z));
            for(int j=0;j<(valley?2:4);j++){
                float xx=x+rng.NextSingle()*.62f,zz=z+rng.NextSingle()*.61f;
                batch.Put(Y(rng.NextSingle()*Mathf.Tau).ScaledLocal(new G(k,k,k)),new G(xx,Battle.Ground(q.Map,new V(xx,-zz))-.016f,zz));
            }
        }
        batch.Upload();
        var stone=Outcrop(389,false);stone.SurfaceSetMaterial(0,Facade(valley?"877260":"68695b",1));
        var rock=new Batch(parent,stone);
        for(int i=0;i<140+profile.Options[5]*35;i++){
            float x=rng.NextSingle()*220-110,z=rng.NextSingle()*220-110;
            if(Math.Abs(z)<6||Math.Abs(x)<3)continue;
            float k=.13f+rng.NextSingle()*.28f;
            rock.Put(new Basis(G.Up,rng.NextSingle()*Mathf.Tau).ScaledLocal(new G(k*.91f,k*.42f,k*.66f)),new G(x,Battle.Ground(q.Map,new V(x,-z))+.01f,z));
        }
        rock.Upload();
        // Distant woodland outside the 160 m playable boundary, no new invisible collision.
        if(!valley){
            var bark=new Batch(parent,new CylinderMesh{TopRadius=.08f,BottomRadius=.18f,Height=3.4f,RadialSegments=6,Material=Dye("534536")});
            var canopy=Woodland();var crowns=new Batch(parent,canopy);
            for(int i=0;i<110+profile.Options[5]*12;i++){
                float a=rng.NextSingle()*Mathf.Tau,r=166+rng.NextSingle()*18;float x=r*Mathf.Cos(a),z=r*Mathf.Sin(a);
                if(Math.Abs(x)<166&&Math.Abs(z)<166)continue;
                float h=.92f+rng.NextSingle()*1.49f;
                bark.Put(Basis.Identity.ScaledLocal(new G(h,h,h)),new G(x,1.7f*h+Battle.Ground(q.Map,new V(x,-z)),z));
                crowns.Put(Y(i*.72f).ScaledLocal(new G(h,h,h)),new G(x,3.4f*h+Battle.Ground(q.Map,new V(x,-z)),z));
                crowns.Put(Y(i*.72f).ScaledLocal(new G(.69f*h,.78f*h,.63f*h)),new G(x+.75f*h,4.4f*h+Battle.Ground(q.Map,new V(x,-z)),z));
            }
            bark.Upload();crowns.Upload();
        }
    }
    void FallenView(Actor a,G p,G eye,ref int remaining)
    {
        if(fallTicks[a.Id]<0)fallTicks[a.Id]=game.Tick;
        int age=game.Tick-fallTicks[a.Id];
        if(remaining<=0||age>900||p.DistanceSquaredTo(eye)>28*28)return;
        remaining--;float t=Mathf.Clamp(age/18f,0,1);t=t*t*(3-2*t);
        // Render-only fall, leaves the actor's authoritative death position unchanged.
        Basis facing=Turn(a.Facing);float direction=(a.Id&1)==0?1:-1;
        var pose=facing*new Basis(G.Right,direction*t*Mathf.Pi*.5f);
        ActorView(a,p+G.Up*(.02f+t*.24f),pose,game.Tick,false,false,t);
        if(t>.8f)shadows.Put(Basis.Identity.ScaledLocal(new G(1.4f,1,2.5f)),p+G.Up*.025f);
    }
    void VisualRound()
    {
        if(visualBattle==game)return;
        Array.Fill(skinLod,100);visualBattle=game;fallTicks=game==null?Array.Empty<int>():new int[game.Units.Length];Array.Fill(fallTicks,-1);
    }
    G ChaseEye(G eye,G pivot)
    {
        if(game==null)return eye;
        // Ray samples constrain chase cameras to the same terrain and obstacle rules as actors.
        int steps=Mathf.CeilToInt(eye.DistanceTo(pivot)*4)+1;
        for(int i=1;i<=steps;i++){
            float t=i/(float)steps;G q=pivot.Lerp(eye,t);V p=new(q.X,-q.Z);
            if((q.Y<game.Surface(p)+.22f||!game.Pass(p,.12f))&&i>1){
                eye=pivot.Lerp(eye,Math.Max(.046f,(i-1)/(float)steps));break;
            }
        }
        eye.Y=Math.Max(eye.Y,game.Surface(new V(eye.X,-eye.Z))+.45f);
        return eye;
    }
}
