using Godot;
using Iron;
using System;
using G=Godot.Vector3;
public partial class Field
{
    struct Fleck {public G Origin,Velocity;public int Start,Kind,Life;}
    readonly Fleck[] specks=new Fleck[256];
    readonly Batch[] debris=new Batch[3];
    int nextSpeck,effectTick,oldGate;
    Battle effectBattle;
    void InitEffects(){
        for(int i=0;i<3;i++){
            var mat=Surface("mote");
            mat.SetShaderParameter("shade",C(i==0?"eec181":i==1?"937853":"a6ced0"));
            debris[i]=new Batch(this,new QuadMesh{Size=Vector2.One,Material=mat});
        }
    }
    void Scatter(G at,int type,int count,float speed){
        for(int j=0;j<count;j++){
            float angle=(nextSpeck*2.39996f+j);
            specks[nextSpeck]=new Fleck{Origin=at,Velocity=new G(MathF.Sin(angle),.57f+Math.Abs(MathF.Cos(angle*4)),MathF.Cos(angle))*speed,
                Start=game.Tick,Life=type==1?21:8,Kind=type};
            nextSpeck=(nextSpeck+1)%specks.Length;
        }
    }
    void DrawEffects(){
        if(effectBattle!=game){
            Array.Clear(specks);effectBattle=game;effectTick=-1;oldGate=120;
        }
        if(game!=null&&profile.Options[9]>0){
            if(game.Tick!=effectTick){
                if(game.Siege&&oldGate!=game.Gate.Gate){Scatter(new G(0,1,-game.AttackSign*.67f),1,13,1.2f);oldGate=game.Gate.Gate;}
                int count=4+3*profile.Options[9];
                foreach(var a in game.Units){
                    bool hit=a.ContactTick>=0&&a.ContactTick>effectTick;
                    bool step=a.Alive&&a.Motion>.4f&&a.Climb==0&&(game.Tick+a.Id)%11==0;
                    if(!hit&&!step)continue;
                    G pt=Pos(a.P,game.Surface(a.P));
                    if(cam.Position.DistanceSquaredTo(pt)>26*26)continue;
                    if(hit){
                        Scatter(pt+G.Up*a.ContactHeight+Pos(a.Facing)*.286f,a.ShieldHit?0:1,a.ShieldHit?5:2,1.4f);
                    }else{
                        bool water=scene.Map==Landscape.Greenfield&&Math.Abs(a.P.Y)<3&&Math.Abs(a.P.X)>12;
                        if(water||scene.Weather!=Weather.Rain&&(a.Mounted||scene.Map==Landscape.Ashen))
                            Scatter(pt+G.Up*(water?.34f:.038f),water?2:1,a.Mounted?3:1,water?1.1f:.36f);
                    }
                    if(--count==0)break;
                }
                effectTick=game.Tick;
            }
            foreach(var p in specks){
                float age=game.Tick+clock.Alpha-p.Start;if(age>=p.Life||age<0)continue;
                float t=age/30,u=age/p.Life;
                G pos=p.Origin+p.Velocity*t-G.Up*((p.Kind==1?.29f:4.7f)*t*t);
                float size=p.Kind==0?.049f*(1-u):p.Kind==1?.35f*(.4f+u)*(1-u):.088f*(1-u);
                debris[p.Kind].Put(cam.Basis.ScaledLocal(new G(size,size,1)),pos);
            }
        }
        foreach(var b in debris)b.Upload();
    }
}
