#if DEBUG
using Godot;
using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using Iron;
using V=System.Numerics.Vector2;
using G=Godot.Vector3;
public partial class Field
{
    bool Benchmark=>Array.IndexOf(OS.GetCmdlineUserArgs(),"--benchmark")>=0;
    bool Review=>Array.IndexOf(OS.GetCmdlineUserArgs(),"--review")>=0;
    static void Require(bool ok,string why){
        if(!ok)throw new InvalidOperationException(why);
    }
    static uint Fingerprint(Battle battle){
        uint sum=2166136261;
        void Hash(int n)=>sum=unchecked((sum^(uint)n)*16777619);
        void F(float f){Require(float.IsFinite(f),"Nonfinite state");Hash(BitConverter.SingleToInt32Bits(f));}
        Hash(battle.Tick);Hash(battle.Gate.Gate);Hash(battle.ShotCount);Hash(battle.Traversals);Hash((int)battle.Result);
        foreach(var a in battle.Units){
            F(a.P.X);F(a.P.Y);F(a.Velocity.X);F(a.Velocity.Y);F(a.Facing.X);F(a.Facing.Y);
            F(a.HP);F(a.Stamina);F(a.Horse);F(a.Shield);Hash(a.Ammo);Hash(a.Climb);
            Hash(a.Target);Hash(a.Cool);Hash(a.Wind);Hash(a.Kills);Hash((int)a.Weapon);
        }
        for(int i=0;i<battle.ShotCount;i++){
            var p=battle.Shots[i];F(p.P.X);F(p.P.Y);F(p.Height);F(p.Up);
        }
        return sum;
    }
    void Mechanics(){
        foreach(Gear gear in Enum.GetValues<Gear>())
        foreach(Lane direction in Enum.GetValues<Lane>()){
            var world=new Scenario();world.Player.Equip(gear);
            var b=new SetupData{Blue=1,Red=1}.Create(39,world);
            b.Begin();var a=b.Units[0];
            var stats=Rules.Get(gear);
            for(int t=1;t<=stats.Wind;t++){
                b.Step(new InputFrame{Strike=t==1,Direction=direction,Look=V.UnitY});
                Require(t==stats.Wind?a.ReleaseTick==t&&a.ReleaseLane==direction:a.ReleaseTick<0,"action phase "+gear);
            }
            if(stats.Speed>0){
                Require(b.ShotCount==1,"projectile missing "+gear);
                var shot=b.Shots[0];
                float actual=shot.Height+b.Surface(shot.P);
                float expected=(a.Mounted?2.25f:1.4f)+b.Surface(a.P)-9.81f/900;
                Require(MathF.Abs(actual-expected)<.0001f,"world arc "+gear);
            }
            b.Step(new InputFrame{Strike=true,Look=V.UnitY});
            Require(a.ReleaseTick==stats.Wind,"duplicate release");
        }
        GD.Print("PASS  36 weapon/direction schedules, recovery and world-space launch heights");
        var fortress=new SetupData{Blue=3,Red=3}.Create(87,new Scenario{Map=Landscape.Ironhold});
        Require(fortress.Occluded(new V(0,-2),new V(0,2)),"gate before breach");
        for(int i=0;i<4;i++)fortress.Gate.Strike(3);
        Require(!fortress.Occluded(new V(0,-2),new V(0,2))&&fortress.Occluded(new V(7,-2),new V(7,2)),"gate after breach");
        fortress.Begin();
        foreach(Shape shape in Enum.GetValues<Shape>())Require(fortress.Reshape(7,shape,4,1.72f),"formation "+shape);
        var soldier=fortress.Units[0];soldier.P=soldier.Previous=new V(-15,-1.4f);
        for(int i=0;i<92;i++)fortress.Step(new InputFrame{Look=V.UnitY,Interact=true});
        Require(soldier.Lift==0&&soldier.P.Y>0&&fortress.Traversals>0,"ladder");
        GD.Print("PASS  five shapes, manual ladder crossing, closed/open gate and wall");
    }
    void Replay(){
        Mechanics();
        profile=new Profile();
        using var report=new StreamWriter("../out/simulation.csv");
        report.WriteLine("map,per_side,units,ticks,mean_ms,p50_ms,p95_ms,p99_ms,max_ms,hash");
        foreach(Landscape map in Enum.GetValues<Landscape>())
        foreach(int size in new[]{50,100,250,500}){
            uint expected=0;
            foreach(int quality in new[]{0,5}){
                profile.Preset(quality);Apply();
                scene=new Scenario{Map=map,Blue=0,Red=3};
                game=new SetupData{Blue=size,Red=size}.Create(89,scene);
                game.Begin();Lens(3);Show(Page.Match);
                if(game.Siege)BuildLand(scene);
                var times=new double[420];
                for(int i=0;i<times.Length;i++){
                    long t=Stopwatch.GetTimestamp();game.Step();
                    times[i]=Stopwatch.GetElapsedTime(t).TotalMilliseconds;
                    if(i%(quality==0?61:37)==0)DrawWorld();
                }
                var hash=Fingerprint(game);
                Require(game.Units.Length==size*2+2&&game.Tick==420,"scenario did not advance");
                if(quality==0){
                    expected=hash;Array.Sort(times);
                    report.WriteLine(FormattableString.Invariant($"{map},{size},{game.Units.Length},{game.Tick},{times.Average():F4},{times[209]:F4},{times[398]:F4},{times[415]:F4},{times[419]:F4},{hash:x8}"));
                    report.Flush();
                }else Require(expected==hash,"replay drift "+map+size);
            }
            GD.Print($"PASS  {map} {size}v{size} seed 89 Low/Max sampled state {expected:x8}");
        }
    }
    async void Measure(){
        try{
            SetProcess(false);profile=new Profile();profile.Preset(1);Apply();
            Engine.MaxFps=0;DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
            using(var log=new StreamWriter("../out/frames.csv")){
                log.WriteLine("map,per_side,preset,scale,load_ms,samples,duration_s,fps,mean_ms,p50_ms,p95_ms,p99_ms,over33,mean_sim_ms,mean_present_cpu_ms,rss_MiB");
                foreach(Landscape map in Enum.GetValues<Landscape>())
                foreach(int size in new[]{50,100,250,500}){
                    var watch=Stopwatch.StartNew();
                    profile.World.Map=map;setup.Blue=setup.Red=size;
                    Start(false);Begin();Lens(2);game.Autonomous=true;
                    double load=watch.Elapsed.TotalMilliseconds;
                    for(int i=0;i<201;i++)game.Step();
                    const int count=20;double[] elapsedMs=new double[count];
                    double cpu=0,render=0;
                    for(int i=-4;i<count;i++){
                        long start=Stopwatch.GetTimestamp();
                        game.Step();
                        long step=Stopwatch.GetTimestamp();
                        DrawWorld();hud.QueueRedraw();
                        long prepared=Stopwatch.GetTimestamp();
                        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                        if(i>=0){
                            cpu+=Stopwatch.GetElapsedTime(start,step).TotalMilliseconds;
                            render+=Stopwatch.GetElapsedTime(step,prepared).TotalMilliseconds;
                            elapsedMs[i]=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                        }
                    }
                    Array.Sort(elapsedMs);
                    using var process=System.Diagnostics.Process.GetCurrentProcess();
                    log.WriteLine(FormattableString.Invariant($"{map},{size},Medium,0.75,{load:F1},{count},{elapsedMs.Sum()*.001:F3},{1000/elapsedMs.Average():F2},{elapsedMs.Average():F2},{elapsedMs[9]:F2},{elapsedMs[18]:F2},{elapsedMs[19]:F2},{elapsedMs.Count(t=>t>33.3333)},{cpu/count:F3},{render/count:F3},{process.WorkingSet64/1048576.0:F1}"));
                    log.Flush();GD.Print($"SAMPLE {map} {size}v{size}");Finish(true);
                }
            }
            StopAudio();GD.Print("BENCHMARK COMPLETE");GetTree().Quit();
        }catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
#endif
