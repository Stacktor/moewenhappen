using Godot;
using Moewenhappen.Core;
namespace Moewenhappen.Data;
[GlobalClass]
public partial class SortingItemDefinition : Resource
{
    [Export] public int Id { get; set; }
    [Export] public string Title { get; set; } = "";
    [Export] public int Family { get; set; }
    [Export] public Vector2I Footprint { get; set; } = new(1, 1);
    [Export] public Vector2I Target { get; set; }
    [Export] public int TargetRotation { get; set; }
    [Export] public PackedScene Model { get; set; } = null!;
    [Export] public string MaterialSound { get; set; } = "paper";
    public SortItem ToCore() => new(Id, Title, Family, Footprint.X, Footprint.Y, Target.X, Target.Y, TargetRotation, MaterialSound);
}
