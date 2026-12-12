using Godot;
using Iron;
using System;
using System.Collections.Generic;
using G=Godot.Vector3;
using V=System.Numerics.Vector2;

public partial class Field
{
    // Build entire groups of static details once, without one node per block, post or rivet.
    readonly Dictionary<(Node3D,string),Batch> architecture=new();
    readonly Dictionary<string,ShaderMaterial> rockMaterials=new();
    ShaderMaterial Facade(string tone,int surface){
        var key=tone+surface;
        if(!rockMaterials.TryGetValue(key,out var material)){
            rockMaterials[key]=material=Surface("masonry");
            material.SetShaderParameter("relief",MapTex(surface==2?"Oak":"Karst"));
            material.SetShaderParameter("tint",C(tone));
            material.SetShaderParameter("surface",(float)surface);
        }
        material.SetShaderParameter("quality",profile.Options[0]/5f);
        material.SetShaderParameter("wetness",scene.Weather==Weather.Rain?1f:0f);
        return material;
    }
    void Piece(Node3D parent,G at,G scale,string tone,int kind=0,float angle=0)
    {
        var key=(parent,tone);
        if(!architecture.TryGetValue(key,out var group)){
            var m=new BoxMesh{Material=kind==3?Dye(tone):Facade(tone,kind)};
            group=architecture[key]=new Batch(parent,m);
            group.Node.CastShadow=GeometryInstance3D.ShadowCastingSetting.On;
        }
        group.Put(Z(angle).ScaledLocal(scale),at);
    }
    void Lintel(Node3D root,float x,float y,float z,float radius,float rise,float edge,float depth,int count)
    {
        G prev=new(x+radius,y,z);
        for(int j=1;j<=count;j++){
            float a=Mathf.Pi*j/count;
            G next=new(x+MathF.Cos(a)*radius,y+MathF.Sin(a)*rise,z);
            var d=next-prev;
            Piece(root,(prev+next)*.5f,new G(d.Length()+.079f,edge,depth),j%2==0?"ad9980":"938372",1,MathF.Atan2(d.Y,d.X));
            prev=next;
        }
    }
    void FortDetail(Scenario q)
    {
        for(int s=-1;s<=1;s+=2){
            Piece(land,new G(s*82.35f,.34f,0),new G(155.3f,.68f,1.41f),"554e49");
            Piece(land,new G(s*82.35f,4.81f,0),new G(155.3f,.23f,1.46f),"938372",1);
            for(int i=6;i<160;i+=3)if(i!=15)
                Piece(land,new G(i*s,5.892f,0),new G(1.78f,.124f,1.34f),"ad9980",1);
            foreach(int block in new[]{7,35,82,140}){
                float center=s*block;
                for(int j=-2;j<=2;j++){
                    float x=center+.98f*j;
                    Piece(land,new G(x,8.64f,0),new G(.624f,.86f,1.45f),"746e65");
                    Piece(land,new G(x,9.091f,0),new G(.705f,.124f,1.57f),"ad9980",1);
                    Piece(land,new G(x,7.56f,0),new G(.348f,.51f,1.56f),"938372",1);
                }
                foreach(float face in new[]{-1f,1f}){
                    for(int j=-1;j<=1;j++){
                        var x=center+1.2f*j;
                        Piece(land,new G(x,6.748f,.632f*face),new G(.128f,.92f,.04f),"201e20",3);
                        Piece(land,new G(x,6.82f,.637f*face),new G(.449f,.115f,.05f),"201e20",3);
                        Piece(land,new G(x,6.26f,.69f*face),new G(.478f,.109f,.18f),"ad9980",1);
                    }
                    Piece(land,new G(center,6.034f,face*.756f),new G(2.23f,.088f,.097f),"493423",2);
                    Banner(land,new G(center,4.61f,.778f*face),new G(1.58f,2.82f,0),q.Attacker==0?"7a2425":"203d66");
                    for(int j=-1;j<=1;j+=2){
                        Piece(land,new G(center+1.994f*j,3.61f,face*.626f),new G(.374f,7.2f,.268f),"797167");
                        for(int n=0;n<9;n++)Piece(land,new G(center+1.972f*j,.457f+n*.81f,face*.709f),new G(.502f,.308f,.181f),"ad9980",1);
                    }
                }
            }
            for(int i=0;i<4;i++)Piece(land,new G(s*4.914f,.425f+.84f*i,0),new G(.382f,.819f,1.613f),"938372",1);
            for(int i=0;i<9;i++){
                float x=s*(.266f+i*.518f);
                Piece(gate,new G(x,2.44f,0),new G(.503f,4.88f,1.098f),i%3==1?"6f462c":"573822",2);
            }
            foreach(float z in new[]{-.588f,.588f}){
                Piece(gate,new G(2.349f*s,2.46f,z),new G(.231f,5.44f,.157f),"472f22",2,-s*.923f);
                for(int j=0;j<4;j++){
                    float y=.37f+j*1.36f;
                    Piece(gate,new G(2.36f*s,y,z*1.14f),new G(4.61f,.168f,.104f),"322f2d",3);
                    for(int i=0;i<7;i++)Piece(gate,new G((.399f+.656f*i)*s,y,z*1.248f),new G(.07f,.07f,.051f),"987144",3);
                }
                Piece(gate,new G(.167f*s,2.41f,z*1.14f),new G(.121f,4.75f,.128f),"322f2d",3);
            }
            for(int j=0;j<10;j++)Piece(land,new G(s*(.25f+j*.49f),5.872f,0),new G(.245f,1.62f,1.18f),"746e65");
        }
        Piece(land,new G(0,5.86f,0),new G(9.42f,1.86f,1.28f),"746e65");
        Piece(land,new G(0,6.85f,0),new G(9.61f,.226f,1.63f),"ad9980",1);
        for(int i=-4;i<=4;i++)Piece(land,new G(1.039f*i,7.273f,0),new G(.668f,.751f,1.353f),"827b71");
        Lintel(land,0,3.475f,0,4.82f,1.714f,.443f,1.59f,23);
        for(int side=-1;side<=1;side+=2){
            for(int j=0;j<4;j++)Piece(ram,new G(0,.12f,-1.39f+j*.914f),new G(.87f,.88f,.125f),"343131",3);
            Piece(ram,new G(.585f*side,.148f,0),new G(.11f,.122f,2.88f),"674335",2);
            for(int z=-1;z<=1;z+=2){
                var wheel=new CylinderMesh{TopRadius=.365f,BottomRadius=.365f,Height=.209f,RadialSegments=16,Material=Facade("453228",2)};
                ram.AddChild(new MeshInstance3D{Mesh=wheel,Rotation=new G(0,0,Mathf.Pi/2),Position=new G(side*.636f,-.632f,z)});
            }
        }
        Piece(ram,new G(0,.049f,game.AttackSign*1.723f),new G(.865f,.9f,.32f),"3c4145",3);
        foreach(var batch in architecture.Values)batch.Upload();
        architecture.Clear();
    }
    // Fracture bands share a centreline. Silhouette stays inside the passability slab.
    ArrayMesh Outcrop(int seed,bool escarpment)
    {
        var rng=new Random(seed);
        var s=new SurfaceTool();s.Begin(Mesh.PrimitiveType.Triangles);
        int n=escarpment?22:10;
        var rows=new G[8,n];
        float[] heights={-.33f,.14f,.37f,.416f,.616f,.69f,.91f,1.001f};
        float[] radius={1,1,.923f,.982f,.82f,.883f,.649f,.32f};
        float tilt=rng.NextSingle()*.359f-.176f;
        if(escarpment){radius[6]=.64f+rng.NextSingle()*.26f;radius[7]=.33f+rng.NextSingle()*.34f;}
        for(int k=0;k<n;k++){
            float a=k*Mathf.Tau/n;
            float sx=MathF.Cos(a),sz=MathF.Sin(a);
            float exp=escarpment?.53f:.773f;
            float x=MathF.CopySign(MathF.Pow(MathF.Abs(sx),exp),sx);
            float z=MathF.CopySign(MathF.Pow(MathF.Abs(sz),exp),sz);
            float cut=rng.NextSingle()*.116f;
            for(int j=0;j<8;j++){
                float r=radius[j]-cut*.63f-rng.NextSingle()*.047f;
                rows[j,k]=new G(x*r+tilt*heights[j],heights[j]+x*(tilt+.04f)+cut*.64f,z*r);
            }
        }
        void Tri(G a,G b,G c){s.AddVertex(a);s.AddVertex(b);s.AddVertex(c);}
        for(int k=0;k<n;k++){
            int next=(k+1)%n;
            for(int j=1;j<8;j++){
                Tri(rows[j-1,k],rows[j-1,next],rows[j,k]);
                Tri(rows[j,k],rows[j-1,next],rows[j,next]);
            }
            Tri(rows[7,k],rows[7,next],new G(0,1.052f,0));
        }
        s.GenerateNormals();s.Index();return s.Commit();
    }
    void Ridge(Scenario q,int side,Random rng)
    {
        for(int i=0;i<12;i++){
            float x=side*(11.5f+i*2.906f);
            float h=3.27f+3.53f*MathF.Sin(i*.29f)+rng.NextSingle()*3.29f;
            var ridge=Outcrop(i+side*43,true);
            ridge.SurfaceSetMaterial(0,Facade(i%3==0?"746054":"95765f",1));
            land.AddChild(new MeshInstance3D{Mesh=ridge,Position=new G(x,Battle.Ground(q.Map,new V(x,0)),0),
                Scale=new G(i==0||i==11?1.51f:2.48f,h,2.99f)});
        }
        for(int j=0;j<3;j++){
            var rock=Outcrop(j+53,false);rock.SurfaceSetMaterial(0,Facade("866958",1));
            var pile=new Batch(land,rock);
            for(int i=0;i<36;i++){
                float x=(11.11f+32.72f*rng.NextSingle())*side;
                float z=(i%2==1?1:-1)*(1.97f+.56f*rng.NextSingle());
                float size=.35f+rng.NextSingle()*.64f;
                pile.Put(Y(i).ScaledLocal(new G(size,size*1.83f,size)),new G(x,Battle.Ground(q.Map,new V(x,-z)),z));
            }
            pile.Upload();
        }
    }
    ArrayMesh Woodland(){
        var rng=new Random(14);var mesh=new SurfaceTool();mesh.Begin(Mesh.PrimitiveType.Triangles);
        for(int ring=0;ring<7;ring++){
            int branches=11-ring;
            for(int j=0;j<branches;j++){
                float a=j*Mathf.Tau/branches+ring*2.4f;
                float radius=(1.76f-.214f*ring)*(.77f+.39f*rng.NextSingle());
                float y=ring*.54f-1.47f;
                G apex=new G(0,y+1.52f,0);
                G left=Y(a-.44f)*new G(0,y+.28f,-radius*.66f);
                G right=Y(a+.44f)*new G(0,y+.23f,-radius*.66f);
                G end=Y(a)*new G(0,y-.21f*rng.NextSingle(),-radius);
                mesh.SetColor(C("253f30").Lerp(C("687645"),.13f*ring));
                mesh.AddVertex(left);mesh.AddVertex(apex);mesh.AddVertex(end);
                mesh.AddVertex(end);mesh.AddVertex(apex);mesh.AddVertex(right);
            }
        }
        mesh.GenerateNormals();var m=mesh.Commit();m.SurfaceSetMaterial(0,new StandardMaterial3D{
            ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,CullMode=BaseMaterial3D.CullModeEnum.Disabled,Roughness=.94f});
        return m;
    }
    void River(int side,Color sky,Weather weather)
    {
        var water=Surface("water");
        water.SetShaderParameter("flow",MapTex("Wash"));water.SetShaderParameter("sky_tint",sky);
        water.SetShaderParameter("storm",weather==Weather.Rain?1f:0f);
        var plane=new PlaneMesh{Size=new Vector2(148,7.68f),SubdivideWidth=118,SubdivideDepth=14,Material=water};
        land.AddChild(new MeshInstance3D{Mesh=plane,Position=new G(side*86,.003f,0),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
    }
}
