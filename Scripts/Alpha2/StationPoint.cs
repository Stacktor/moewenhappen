using Godot;
namespace Moewenhappen.Alpha2;
[Tool]
public partial class StationPoint : Marker2D
{
    [Export] public int StationId { get; set; }
    [Export] public Vector2 CounterSize { get; set; } = new(160, 84);
    public Rect2 Bounds => new(Position - new Vector2(CounterSize.X / 2, CounterSize.Y), CounterSize);
    public override void _Draw()
    {
        if (Engine.IsEditorHint()) { DrawRect(new Rect2(new Vector2(-CounterSize.X / 2, -CounterSize.Y), CounterSize), new Color(.4f, .7f, .5f, .5f)); }
    }
}
