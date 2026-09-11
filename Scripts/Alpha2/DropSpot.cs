using Godot;
namespace Moewenhappen;
[Tool]
public partial class DropSpot:Node2D
{
    [Export] public Vector2 Dimensions {get;set;}=new(250,160);
    public bool Highlight;
    public int Kind;
    public override void _Process(double d)=>QueueRedraw();
    public override void _Draw(){var r=new Rect2(Vector2.Zero,Dimensions);DrawStyleBox(new StyleBoxFlat{BgColor=Highlight?new Color(.92f,.92f,.60f,.4f):new Color(.32f,.25f,.18f,.13f),BorderColor=Highlight?new("fff0a2"):new("957452"),BorderWidthLeft=4,BorderWidthRight=4,BorderWidthBottom=9,BorderWidthTop=2,CornerRadiusBottomLeft=8,CornerRadiusBottomRight=8},r);}
}
