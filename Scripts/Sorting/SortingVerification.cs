using Godot;
using Moewenhappen.Core;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Moewenhappen;
public partial class RestaurantGame
{
    async Task DemoFrames(int n=3) { for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame); }
    async Task SnapshotSorting(string file)
    {
        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng(ProjectSettings.GlobalizePath("res://artifacts/"+file));
    }
    public async void CaptureSorting()
    {
        try
        {
            state=new();Bind();StartSorting(false);
            if(OS.GetCmdlineUserArgs().Contains("--720")){prefs.ResolutionWidth=1280;ApplySettings();}
            if(OS.GetCmdlineUserArgs().Contains("--1080")){prefs.ResolutionWidth=1920;ApplySettings();}
            await DemoFrames(8);
            if(OS.GetCmdlineUserArgs().Contains("--packed"))foreach(var i in sorting!.Puzzle.Items)sorting.Place(i.Id,new(i.Family,i.TargetX,i.TargetY,i.TargetRotation));
            board!.Refresh();await ToSignal(GetTree().CreateTimer(.75),SceneTreeTimer.SignalName.Timeout);
            await SnapshotSorting(OS.GetCmdlineUserArgs().Contains("--packed")?"sorting-packed.png":"sorting-table.png");
            GD.Print("SORTING_CAPTURE_OK");GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e);GetTree().Quit(1);}
    }
    public async void VerifySorting()
    {
        try
        {
            state=new();Bind();StartSorting(false);await DemoFrames(5);board!.Enabled=true;
            foreach(var item in sorting!.Puzzle.Items)
            {
                var source=board.Camera.UnprojectPosition(SortingBoard.Source(item.Id)+new Vector3(0,.13f,0));
                board.Pointer(source);board.Handle(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true});
                if(!board.IsHolding)throw new Exception("Aufheben fehlgeschlagen: "+item.Name);
                if(item.Id%2==0)board.Handle(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=false});
                for(int turn=0;turn<item.TargetRotation;turn++)board.Rotate(1);
                var target=new SortPlacement(item.Family,item.TargetX,item.TargetY,item.TargetRotation);
                board.Pointer(board.Camera.UnprojectPosition(board.PositionFor(item.Id,target)));
                if(item.Id%2==0)board.Handle(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true});
                else board.Handle(new InputEventMouseMotion());
                board.Handle(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=false});
                if(!sorting.IsCorrect(item.Id))throw new Exception("Ablegen fehlgeschlagen: "+item.Name);
                await ToSignal(GetTree().CreateTimer(.28),SceneTreeTimer.SignalName.Timeout);
            }
            if(state.Coins!=90||!sorting.Finished)throw new Exception("Abschluss oder Auszahlung stimmt nicht.");
            sorting.Undo();board.Refresh();if(sorting.Finished||state.Coins!=90)throw new Exception("Undo verändert Guthaben.");
            var last=sorting.Puzzle.Items.Last();sorting.Place(last.Id,new(last.Family,last.TargetX,last.TargetY,last.TargetRotation));
            if(state.Coins!=90)throw new Exception("Doppelte Auszahlung.");
            Save(false);var loaded=slots.Load(slot,true)!;if(loaded.Sorting?.PaidItems.Count!=18||loaded.Coins!=90)throw new Exception("Spielstand fehlt.");
            GD.Print("SORTING_RUNTIME_OK: 18 picks, click/drag, rotation, placement, undo, reward ledger and save.");GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e);GetTree().Quit(1);}
    }
}
