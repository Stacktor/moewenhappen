using Godot;
namespace Moewenhappen;
public partial class BuildEntry : Node
{
    public override void _Ready()
    {
        string scene=OS.HasFeature("sorting_demo")||OS.HasFeature("editor")?"res://Scenes/SortingDemo.tscn":"res://Scenes/Main.tscn";
        GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile,scene);
    }
}
