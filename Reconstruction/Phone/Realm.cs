using System;
using System.Collections.Generic;
using Godot;
using Iron;
using V=System.Numerics.Vector2;
using G=Godot.Vector3;

public partial class Field
{
    Camera3D cam;
    DirectionalLight3D sun;
    Godot.Environment atmosphere;
    Node3D land,gate,ram;
    CpuParticles3D rain;
    readonly Dictionary<string,StandardMaterial3D> dyes=new();
    readonly BoxMesh cube=new();
    Batch shadows,markers;
    readonly Batch[] missiles=new Batch[3];
    StandardMaterial3D Dye(string hex)
    {
        if(!dyes.TryGetValue(hex,out var m))dyes[hex]=m=new StandardMaterial3D{AlbedoColor=C(hex),Roughness=.87f};
        return m;
    }
    MeshInstance3D Tile(Node3D owner,G at,G size,string tone,float roll=0)
    {
        var node=new MeshInstance3D{Mesh=cube,Position=at,Scale=size,MaterialOverride=MasonryTone(tone)?Stone(tone):Dye(tone),Rotation=new G(0,0,roll)};
        owner.AddChild(node);return node;
    }
    void InitWorld()
    {
        cam=new Camera3D{Fov=55,Near=.05f,Far=540,Current=true};AddChild(cam);
        sun=new DirectionalLight3D{RotationDegrees=new G(-45,-35,0),LightColor=C("ffebc9"),LightEnergy=1.35f,DirectionalShadowMaxDistance=38};AddChild(sun);
        atmosphere=new Godot.Environment{
            BackgroundMode=Godot.Environment.BGMode.Color,BackgroundColor=C("b6c4cf"),
            AmbientLightSource=Godot.Environment.AmbientSource.Color,AmbientLightColor=C("bfd4ef"),
            AmbientLightEnergy=.74f,FogEnabled=true,FogLightColor=C("c0ccce"),FogDensity=.004f};
        AddChild(new WorldEnvironment{Environment=atmosphere});
        shadows=new Batch(this,new PlaneMesh{Size=new Vector2(.95f,.95f),Material=Surface("contact")});

        markers=new Batch(this,new CylinderMesh{TopRadius=.22f,BottomRadius=.22f,Height=.03f,RadialSegments=8,Material=Dye("efc272")});
        VisualInit();LoadModels();InitEffects();
        for(int i=0;i<3;i++){
            var mesh=(ArrayMesh)ReadMesh(132+i);
            var projectile=new ArrayMesh();
            projectile.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,mesh.SurfaceGetArrays(0));
            projectile.SurfaceSetMaterial(0,new StandardMaterial3D{VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,CullMode=BaseMaterial3D.CullModeEnum.Disabled});
            missiles[i]=new Batch(this,projectile);
        }
    }
    void BuildLand(Scenario q,bool menu=false)
    {
        land?.QueueFree();gate=null;ram=null;rain=null;
        land=new Node3D();AddChild(land);
        bool valley=q.Map==Landscape.Ashen,fort=q.Map==Landscape.Ironhold;
        var rng=new Random(73);
        float Ground(float x,float z)=>Battle.Ground(q.Map,new V(x,-z));
        float Noise()=>rng.NextSingle();
        bool night=q.Light==Daylight.Night,day=q.Light==Daylight.Day;
        var sky=night?C("25304a"):day?C("9ebcc9"):C("e7b07f");
        if(q.Weather!=Weather.Clear)sky=sky.Lerp(C("727b86"),.5f);
        atmosphere.BackgroundColor=atmosphere.FogLightColor=menu?C("253947"):sky;
        atmosphere.AmbientLightColor=night?C("8594bd"):C("ccdbeb");
        atmosphere.FogDensity=menu?.034f:q.Weather==Weather.Fog?.021f:q.Weather==Weather.Rain?.008f:.0037f;
        atmosphere.AmbientLightEnergy=night?.46f:q.Weather==Weather.Clear?.61f:.79f;
        atmosphere.TonemapMode=Godot.Environment.ToneMapper.Linear;
        atmosphere.TonemapWhite=4.7f;
        atmosphere.TonemapExposure=1f;
        sun.LightEnergy=night?.42f:q.Weather==Weather.Clear?1.185f:.665f;
        sun.ShadowBias=.047f;sun.ShadowNormalBias=.82f;
        terrainSurface.SetShaderParameter("region",(float)q.Map);
        sun.RotationDegrees=new G(day?-49:-22,q.Light==Daylight.Dawn?120:q.Light==Daylight.Dusk?-64:-35,0);
        sun.LightColor=night?C("a0c3f5"):day?C("ffedc9"):C("ffb077");
        VisualWeather(q,menu,sky);
        var baseColor=menu?C("495359"):valley?C("937861"):fort?C("877659"):C("59613c");
        int div=profile.Options[0]>=3?304:192,step=div+1;
        G[] verts=new G[step*step],normals=new G[step*step];
        Color[] paint=new Color[step*step];int[] tris=new int[div*div*6];
        for(int i=0,k=0;i<verts.Length;i++)
        {
            int x=i%step,z=i/step;float a=x*(380f/div)-190,b=z*(380f/div)-190;
            verts[i]=new G(a,Ground(a,b),b);
            normals[i]=new G(Ground(a-1,b)-Ground(a+1,b),2,Ground(a,b-1)-Ground(a,b+1)).Normalized();
            var soil=baseColor.Lerp(C("ac9167"),Mathf.Clamp(1-Math.Abs(a+.8f*Mathf.Sin(b*.16f))*.2f,0,1)*.46f);
            paint[i]=soil.Lerp(C("3f4635"),Noise()*.153f+.068f*Mathf.Cos(a*.23f));
            if(x==div||z==div)continue;
            tris[k++]=i;tris[k++]=i+1;tris[k++]=i+step;tris[k++]=i+step;tris[k++]=i+1;tris[k++]=i+step+1;
        }
        var arrays=new Godot.Collections.Array();arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex]=verts;arrays[(int)Mesh.ArrayType.Color]=paint;
        arrays[(int)Mesh.ArrayType.Normal]=normals;arrays[(int)Mesh.ArrayType.Index]=tris;
        var field=new ArrayMesh();field.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
        land.AddChild(new MeshInstance3D{Mesh=field,MaterialOverride=terrainSurface});
        BuildHorizon(land,menu,valley,fort);
        if(!menu)ScatterDetail(q,land,rng);
        if(menu){
            Tile(land,new G(0,0,0),new G(10,.18f,10),"303b42");
            for(int i=0;i<16;i++){
                float x=-12+1.6f*i;
                Tile(land,new G(x,1.4f,-7),new G(1.61f,3,1),"414951");
                Tile(land,new G(x,3.35f,-7),new G(.95f,1,1),"414951");
            }
            for(int s=-1;s<=1;s+=2){
                Tile(land,new G(s*2.61f,1.9f,-2.22f),new G(.065f,4,.065f),"a77f41");
                Banner(land,new G(s*2.61f,2.25f,-2),new G(1.08f,2.7f,0),"183452");
            }
            for(int i=-3;i<=3;i++){
                Lintel(land,i*3.8f,1.88f,-6.38f,1.512f,1.299f,.26f,.382f,12);
                Piece(land,new G(i*3.8f+1.511f,.93f,-6.38f),new G(.299f,1.91f,.44f),"938372",1);
                Piece(land,new G(i*3.8f-1.511f,.93f,-6.38f),new G(.299f,1.91f,.44f),"938372",1);
            }
            foreach(var batch in architecture.Values)batch.Upload();
            architecture.Clear();
            return;
        }
        for(int side=-1;side<=1;side+=2)
        {
            for(int k=-156;k<=156;k+=12){
                Piece(land,new G(k,1+Ground(k,side*159),side*159),new G(.14f,2,.14f),"674934",2);
                Piece(land,new G(side*159,1+Ground(side*159,k),k),new G(.14f,2,.14f),"674934",2);
            }
            if(valley)Ridge(q,side,rng);
            else if(fort)
            {
                Tile(land,new G(82.35f*side,2.48f,0),new G(155.3f,5,1.16f),"746e65");
                for(int i=6;i<160;i+=3)if(i!=15)Piece(land,new G(i*side,5.4f,0),new G(1.6f,.9f,1.16f),"827b71");
                foreach(int x in new[]{7,35,82,140}){
                    Tile(land,new G(x*side,3.9f,0),new G(4.4f,8,1.24f),"65615d");
                    Tile(land,new G(x*side,8,0),new G(4.85f,.45f,1.6f),"a69a83");

                }
                foreach(float z in new[]{-.86f,.86f}){
                    for(int dx=-1;dx<=1;dx+=2)Tile(land,new G(side*15+.6f*dx,2.6f,z),new G(.12f,5.35f,.12f),"63412b");
                    for(int r=0;r<13;r++)Tile(land,new G(side*15,.24f+r*.4f,z),new G(1.22f,.095f,.11f),"a67548");
                }
            }
            else River(side,sky,q.Weather);
        }
        if(fort){
            gate=new Node3D();land.AddChild(gate);
            ram=new Node3D();land.AddChild(ram);
            Tile(ram,G.Zero,new G(.8f,.78f,3.5f),"674335");
            foreach(float x in new[]{-.56f,.56f}){
                Tile(ram,new G(x,-.55f,0),new G(.19f,.19f,3.26f),"4c3529");
                foreach(float z in new[]{-1f,1f})Tile(ram,new G(x,-.3f,z),new G(.2f,1.45f,.21f),"79523a");
            }
        }
        if(fort)FortDetail(q);
        else {foreach(var group in architecture.Values)group.Upload();architecture.Clear();}
        if(q.Weather==Weather.Rain)
        {
            rain=new CpuParticles3D{Amount=280+profile.Options[9]*60,Lifetime=1.5,Direction=G.Down,Spread=3,
                InitialVelocityMin=15,InitialVelocityMax=18,EmissionShape=CpuParticles3D.EmissionShapeEnum.Box,
                EmissionBoxExtents=new G(14,1,14),Mesh=new BoxMesh{Size=new G(.012f,.19f,.012f),Material=Dye("b3c9ca")}};
            land.AddChild(rain);rain.Emitting=true;
        }
    }
}
