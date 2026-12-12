#if DEBUG
using System;
using Godot;
using Iron;
public partial class Field
{
    bool Testing=>Array.IndexOf(OS.GetCmdlineUserArgs(),"--smoke")>=0;
    bool VisualTesting=>Array.IndexOf(OS.GetCmdlineUserArgs(),"--visual-check")>=0;
    async void VisualCheck(){
        try{
            profile=new Profile();profile.Preset(3);Apply();Home();
            string path=System.IO.Path.GetFullPath("../out/visual");System.IO.Directory.CreateDirectory(path);
            async System.Threading.Tasks.Task Capture(string name){
                for(int j=0;j<8;j++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                using var image=GetViewport().GetTexture().GetImage();
                if(image==null||image.IsEmpty()||image.SavePng(System.IO.Path.Combine(path,name+".png"))!=Error.Ok)throw new Exception("Capture failed: "+name);
                GD.Print("VISUAL CAPTURE "+name);
            }
            await Capture("01-title");
            for(int i=0;i<3;i++){
                profile.World.Map=(Landscape)i;profile.World.Weather=i==1?Weather.Overcast:i==2?Weather.Rain:Weather.Clear;
                profile.World.Light=i==2?Daylight.Dusk:Daylight.Day;setup.Blue=setup.Red=18;
                Start(false);Begin();Lens(0);
                for(int j=0;j<120;j++)game.Step();DrawWorld();await Capture("0"+(i+2)+"-"+scene.Map);
                Finish(true);Home();
            }
            StopAudio();GD.Print("VISUAL CHECK COMPLETE");GetTree().Quit();
        }catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
    async void Smoke()
    {
        void Check(bool condition,string label){if(!condition)throw new Exception(label);GD.Print("PASS  "+label);}
        void Touch(int id,int x,int y,bool down){using var e=new InputEventScreenTouch{Index=id,Position=FromHud(new Vector2(x,y)),Pressed=down};_Input(e);}
        void Click(int x,int y){Touch(2,x,y,true);Touch(2,x,y,false);}
        try{
            profile=new Profile();Home();
            Check(bold!=null&&display!=null&&preview.HP>0,"title and fonts");
            Touch(2,900,388,true);Touch(2,600,388,false);
            Check(page==Page.Home&&game==null,"release outside cancels menu action");
            Click(900,388);Check(practice&&game.Phase==Stage.Battle,"training");
            Touch(0,163,446,true);Touch(1,650,360,true);Drag(1,new Vector2(688,360));Click(1125,480);
            Check(joy.Y<-.9f&&yaw>0&&frame.Strike,"concurrent move, look, attack");
            _Process(.04);Check(hero.Wind>0,"combat consumed touch");
            Click(67,42);Check(page==Page.Pause&&moveId<0&&lookId<0,"pause clears input");
            Click(630,543);Check(page==Page.Home,"return from training");
            Click(833,294);Click(740,268);Click(1122,196);Back();
            Check(setup.Blue==60&&page==Page.Setup,"roster touch");
            Click(910,611);Check(game.Units.Length==72&&game.Phase==Stage.Deploy,"deployment");
            Click(1130,49);Click(207,50);Click(150,255);Check(game.Phase==Stage.Battle&&page==Page.Match,"orders");
            for(int n=0;n<6;n++){Lens(n);_Process(.04);}
            Check(lens==5&&game.Autonomous,"six cameras");
            Lens(0);
            setup.Scheme=1;Click(1150,542);
            Check(frame.Strike&&frame.Direction==Lane.Thrust,"four direction scheme");
            setup.Scheme=0;Clear();Touch(1,1112,483,true);Drag(1,new Vector2(1040,480));Touch(1,1040,480,false);
            Check(frame.Strike&&frame.Direction==Lane.Left,"swipe scheme");
            Clear();Touch(1,944,500,true);Touch(2,1112,483,true);
            Drag(1,new Vector2(1010,486));Drag(2,new Vector2(1040,480));Touch(2,1040,480,false);
            Check(frame.Strike&&frame.Direction==Lane.Left&&frame.Block,"independent attack and guard touch origins");
            Touch(1,1010,486,false);Clear();
            Touch(1,944,500,true);Drag(1,new Vector2(1010,486));
            Check(frame.Block&&frame.Direction==Lane.Right,"directional guard");Touch(1,1010,486,false);
            _Notification((int)NotificationApplicationPaused);Check(page==Page.Pause&&!frame.Block,"background pause");
            Back();hero.HP=0;game.ReturnToControl();Click(312,203);
            Check(game.Player>0&&game.Phase==Stage.Battle,"possession after losing commander");
            Finish(true);Home();
            Click(1100,470);Click(528,194);Click(1134,70);
            Check(page==Page.Home&&profile.Options[0]==2,"graphics preset settings");
            Click(1100,470);Click(350,194);
            Check(profile.Options[0]==1,"graphics step down");
            Click(300,625);Check(page==Page.HudLayout,"HUD editor opened");
            Click(760,274);Check(profile.Layout[0].Size==90,"HUD size applied");
            Back();Check(page==Page.Settings,"HUD editor return");Back();
            Click(789,295);Click(840,419);Click(638,622);Click(1060,192);Click(1100,73);Back();
            Check(page==Page.Setup&&profile.World.Enemy.Weapon==Gear.Spear&&profile.World.Player.Weapon==Gear.Sword,"enemy equipment preserved separately");
            Back();
            profile=new Profile();Home();
            for(int j=0;j<3;j++){
                profile.World.Map=(Landscape)j;profile.World.Weather=(Weather)j;
                profile.World.Blue=j;profile.World.Red=j+2;setup.Blue=setup.Red=18;
                Start(false);Begin();Lens(3);
                for(int i=0;i<15000&&game.Phase!=Stage.Result;i++){
                    game.Step();if(i%80==0)DrawWorld();
                }
                Check(game.Phase==Stage.Result,scene.Map+" / "+game.Result+" / "+game.Tick+" ticks");
                Finish(false);Home();
            }
            Check(Profile.TryLoad(file,out var saved)&&saved.Wins+saved.Losses+saved.Draws==3,"save and reload");
            setup.Blue=setup.Red=500;Start(false);Begin();Lens(3);for(int i=0;i<24;i++)_Process(.04);
            Check(game.Units.Length==1002&&game.Tick>20,"1,002 combatants running");
            for(int i=0;i<134;i++)ReadMesh(i,0);
            for(int i=0;i<63;i++)ReadMesh(150+i,1);
            Check(shapes.Count>=197,"all mesh indices");
            Show(Page.Pause); StopAudio(); await ToSignal(GetTree().CreateTimer(.25),SceneTreeTimer.SignalName.Timeout); GD.Print("SMOKE COMPLETE");GetTree().Quit();
        }catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
#endif
