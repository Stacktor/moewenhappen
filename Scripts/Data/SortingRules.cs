using Godot;
using Moewenhappen.Core;
using System.Linq;
namespace Moewenhappen.Data;
[GlobalClass]
public partial class SortingRules : Resource
{
    [Export] public Godot.Collections.Array<SortingItemDefinition> Items { get; set; } = [];
    [Export] public string[] Compartments { get; set; } = [];
    [Export] public Godot.Collections.Array<Vector2I> Dimensions { get; set; } = [];
    public SortPuzzle ToCore() => new() { Items = Items.Select(i => i.ToCore()).ToList(), Compartments = Compartments.Select((n, i) => new SortCompartment(i, n, Dimensions[i].X, Dimensions[i].Y)).ToList() };
}
