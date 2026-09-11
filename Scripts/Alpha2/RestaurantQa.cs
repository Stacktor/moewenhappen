using Godot;
using Moewenhappen.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Moewenhappen;
public partial class RestaurantGame
{
    int qaChecks;
    void AssertQa(bool value,string message){qaChecks++;if(!value)throw new Exception("QA: "+message);GD.Print("QA_OK "+message);}
    async Task Frames(int n=2){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
    async Task Pointer(Vector2 point,bool? down=null)
    {
        Vector2 physical=GetViewport().GetFinalTransform()*point;
        Input.WarpMouse(physical);
        Input.ParseInputEvent(new InputEventMouseMotion{Position=physical,GlobalPosition=physical});
        if(down.HasValue)Input.ParseInputEvent(new InputEventMouseButton{Position=physical,GlobalPosition=physical,ButtonIndex=MouseButton.Left,Pressed=down.Value});
        await Frames();
    }
    async Task ClickAt(Vector2 p){await Pointer(p,true);await Pointer(p,false);await Frames(3);}
    async Task DragTo(Vector2 from,Vector2 to,bool clicks=false)
    {
        if(clicks){await ClickAt(from);await Pointer(to);await ClickAt(to);}
        else{await Pointer(from,true);for(int i=1;i<=10;i++)await Pointer(from.Lerp(to,i/10f));await Pointer(to,false);}
        await Frames(30);
    }
    async Task Gesture(Rect2 area,bool rub)
    {
        Vector2 start=area.GetCenter();await Pointer(start,true);
        double until=clock+4;for(int i=0;clock<until&&working;i++){if(rub)await Pointer(new Vector2(area.Position.X+30+(i%2)*(area.Size.X-60),start.Y));else await Frames();}
        await Pointer(start,false);await Frames(4);
    }
    async Task PrepareOrder()
    {
        var o=Order!;if(!o.Accepted){service.Accept(o.Id);Render();await Frames();}
        foreach(var part in new[]{("burger",4),("fries",1),("drink",2),("salad",5)})
        {
            component=part.Item1;station=part.Item2;Render();await Frames();
            for(int guard=0;guard<20&&o.Steps.GetValueOrDefault(component)<service.Actions(o,component).Length;guard++)
            {
                string next=service.Actions(o,component)[o.Steps.GetValueOrDefault(component)];
                int before=o.Steps.GetValueOrDefault(component);
                var source=foods.FirstOrDefault(f=>f.Action==next);
                if(source.Actor!=null){await DragTo(source.Actor.Position,new(830,640),before%2==0);if(next=="Belag braten")await ToSignal(GetTree().CreateTimer(3),SceneTreeTimer.SignalName.Timeout);}
                else await Gesture(new(650,565,365,150),next.Contains("wenden")||next.Contains("verteilen")||next.Contains("schneiden"));
                AssertQa(o.Steps.GetValueOrDefault(component)>before,"handgriff "+next);
            }
        }
        Render();await Frames();AssertQa(service.Ready(o),"tablett vollständig");int coins=state.Coins;
        await DragTo(foods.Single(f=>f.Action=="serve").Actor.Position,guests[o.Id].Position-new Vector2(0,50),true);await Frames(65);
        AssertQa(o.Served&&state.Coins>coins,"servieren und bezahlen");AssertQa(!service.Serve(o.Id,o.Guest),"doppelte Zustellung blockiert");
    }
    public async void Verify02()
    {
        try
        {
            prefs.ReducedMotion=false;prefs.Fullscreen=false;ApplySettings();state=new();Bind();inGame=true;cozyMode=false;panel="";Clear(modal);service.Start(false);station=4;Render();await Frames(10);
            await ClickAt(new(240,562));AssertQa(Order!.Accepted,"sichtbaren Gast anklicken");
            var raw=foods.First(f=>f.Action=="Belag braten");await DragTo(raw.Actor.Position,new(50,100));AssertQa(!Order.Cooking&&held==null,"ungültige Ablage kehrt zurück");
            await PrepareOrder();service.Tick(21,false);Render();await PrepareOrder();service.Tick(21,false);Render();await PrepareOrder();AssertQa(state.TutorialOrders==3,"Tutorial mit drei Bestellungen");
            state.TotalSorted=200;state.Service=null;service.Start(false);selected=service.Active.First().Id;await PrepareOrder();
            state.Service=null;service.Start(true);double remaining=service.Active.First().Patience;Book("QA Pause");await Frames(30);AssertQa(service.Active.First().Patience==remaining,"Menü pausiert Geduld");CloseBook();
            cozyMode=true;state.UnlockedStation=7;
            for(int area=0;area<8;area++)
            {
                station=area;cozy.StartShift(area);Render();await Frames();var item=state.Shift!.Items.First();
                if(area==0){await ClickAt(new(180,650));await Frames();AssertQa(state.Shift.OpenBoxes.Contains(0),"Karton öffnen");}
                var food=foods.First(f=>f.Item==item.Id);Vector2 target=targets.Single(t=>t.Kind==item.Kind).Rect.GetCenter();await DragTo(food.Actor.Position,target,area%2==0);
                AssertQa(item.Placed,"Cozy ablegen "+area);
                for(int step=0;step<5&&!item.Done;step++)
                {
                    if(area==3){var stamp=foods.First(f=>f.Action=="stamp");await DragTo(stamp.Actor.Position,target);}
                    else {bool rub=area==4||area==5||area==6&&item.Step==0||area==7&&item.Step!=1||area==1&&item.Step==1;await Gesture(targets.Single(t=>t.Kind==item.Kind).Rect,rub);}
                }
                AssertQa(item.Done,"Cozy Handgriffe "+area);
            }
            state.Coins=1000;AssertQa(cozy.Buy("plants")&&cozy.Buy("gloves"),"Shopkäufe");Save(false);var saved=slots.Load(slot,true)!;AssertQa(saved.Shift!.Completed==state.Shift!.Completed,"aktuelle Arbeit speichern");
            cozyMode=false;state.Service=null;service.Start(false);selected=service.Active.First().Id;service.Accept(selected);station=4;component="burger";Render();
            foreach(int width in new[]{1280,1920}){prefs.ResolutionWidth=width;ApplySettings();await Frames(15);await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);GetViewport().GetTexture().GetImage().SavePng(ProjectSettings.GlobalizePath($"res://artifacts/alpha02-{width}.png"));AssertQa(GetViewport().GetVisibleRect().Size.X>0,"Render "+width);}
            GD.Print($"ALPHA02_INTEGRATION_PASS {qaChecks}");GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e);GetTree().Quit(1);}
    }
}

