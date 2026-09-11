using Godot;

namespace Moewenhappen.Data;

[GlobalClass]
public partial class StationDefinition : Resource
{
    [Export] public string Title { get; set; } = "Lager";
    [Export] public string Subtitle { get; set; } = "Alles an seinem Platz.";
    [Export] public string Instruction { get; set; } = "";
    [Export] public string[] Labels { get; set; } = [];
    [Export] public string[] Symbols { get; set; } = [];
    [Export] public Color[] Colors { get; set; } = [];
    [Export] public int Mechanic { get; set; }
}
