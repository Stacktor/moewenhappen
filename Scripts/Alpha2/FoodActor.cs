using Godot;
namespace Moewenhappen;

// Each ingredient is an independent scene instance. Local origin is its grab point.
[Tool]
public partial class FoodActor : Node2D
{
    [Export] public string Kind { get; set; } = "Boden";
    [Export] public Color Tint { get; set; } = new("e8ab56");
    [Export] public float HitRadius { get; set; } = 49;
    public bool Held { get; set; }
    public float ActionProgress;
    public override void _Process(double delta) => QueueRedraw();
    static readonly Color Ink=new("493e35");
    void Ellipse(Vector2 p,Vector2 scale,Color color) { DrawSetTransform(p,0,scale);DrawCircle(Vector2.Zero,42,Ink);DrawCircle(Vector2.Zero,38,color);DrawSetTransform(Vector2.Zero); }
    public override void _Draw()
    {
        DrawSetTransform(new(0,Held?35:20),0,new(1,.27f));DrawCircle(Vector2.Zero,48,new Color(0,0,0,Held?.16f:.10f));DrawSetTransform(Vector2.Zero);
        if(Kind=="Stempel"){DrawRect(new(-33,16,66,18),Ink);DrawRect(new(-28,12,56,12),new("e2be80"));DrawLine(new(0,12),new(0,-25),Ink,15);DrawCircle(new(0,-30),20,new("be7357"));return;}
        if(Kind.Contains("Serviette")){for(int i=4;i>=0;i--)DrawRect(new(-32+i*2,-23-i*4,62,47),i%2==0?new("fff1d5"):new("cfbf9b"));return;}
        if(Kind is "Milch" or "Eier"){DrawRect(new(-28,-25,56,62),new("f6e9ca"));DrawColoredPolygon([new(-28,-25),new(-15,-43),new(15,-43),new(28,-25)],new("8dac9d"));DrawRect(new(-28,-1,56,23),new("8dac9d"));return;}
        if(Kind.Contains("Karton")){DrawRect(new(-38,-18,76,57),new("c99865"));DrawLine(new(-38,-18),new(-60,-37-ActionProgress*25),Ink,5);DrawLine(new(38,-18),new(60,-37-ActionProgress*25),Ink,5);DrawLine(new(-38,-18),new(38,-18),new("e8bf85"),4);return;}
        if(Kind.Contains("Becher")||Kind.Contains("Zapf")||Kind is "Cola" or "Orange" or "Zitrone") {
            DrawColoredPolygon([new(-30,-35),new(30,-35),new(22,38),new(-22,38)],Ink);
            DrawColoredPolygon([new(-25,-30),new(25,-30),new(18,32),new(-18,32)],Tint);
            DrawLine(new(0,-32),new(10,-58),Colors.Cornsilk,6);Ellipse(new(0,-30),new(.7f,.16f),new("fff1d1"));return;
        }
        if(Kind.Contains("Pommes")||Kind.Contains("Portion")||Kind.Contains("Korb")) {
            for(int i=0;i<7;i++)DrawLine(new(-27+i*9,-38+(i%3)*5),new(-22+i*7,23),new("eac15c"),8);
            DrawColoredPolygon([new(-35,-6),new(35,-6),new(26,36),new(-26,36)],Ink);
            DrawColoredPolygon([new(-29,-1),new(29,-1),new(21,30),new(-21,30)],new Color("dc795c"));DrawArc(new(0,9),12,0,Mathf.Pi,12,Colors.Cornsilk,3);return;
        }
        if(Kind.Contains("Sauce")){DrawStyleBox(new StyleBoxFlat{BgColor=new("d57852"),BorderColor=Ink,BorderWidthLeft=3,BorderWidthRight=3,BorderWidthTop=3,BorderWidthBottom=3,CornerRadiusTopLeft=12,CornerRadiusTopRight=12,CornerRadiusBottomLeft=8,CornerRadiusBottomRight=8},new(-21,-27,42,63));DrawRect(new(-7,-43,14,18),new("fff0ce"));return;}
        if(Kind is "Salat" or "Gurke" or "Gemüse schneiden" or "In Schale geben") {for(int i=0;i<5;i++)Ellipse(new((i-2)*12,(i%2)*8),new(.5f,.42f),new(i%2==0?"7d9e58":"a3bb73"));return;}
        if(Kind=="Tomate") {Ellipse(Vector2.Zero,new(1,.4f),new("da735b"));for(int i=0;i<5;i++)DrawCircle(new(-22+i*11,-3+(i%2)*7),3,new("ffcc91"));return;}
        if(Kind=="Käse"){DrawColoredPolygon([new(-46,-9),new(20,-24),new(48,9),new(-21,25)],Ink);DrawColoredPolygon([new(-40,-8),new(20,-20),new(42,8),new(-20,20)],new("f4cf71"));DrawCircle(new(13,2),5,new("ddb25b"));return;}
        if(Kind is "Belag" or "Belag braten" or "Belag wenden" or "Veggie" or "Fisch") {Ellipse(Vector2.Zero,new(1,.45f),new(Kind=="Veggie"?"889652":Kind=="Fisch"?"dcb96f":"885442"));for(int i=0;i<4;i++)DrawLine(new(-25+i*14,-10),new(-18+i*14,10),new("634a36"),3);return;}
        if(Kind is "Boden" or "Deckel" or "Burger") {Ellipse(Vector2.Zero,new(1,Kind=="Boden"?.35f:.62f),Tint);for(int i=0;i<7;i++)DrawLine(new(-25+i*8,-9+(i%3)*7),new(-22+i*8,-11+(i%3)*7),new("fff0c0"),3);return;}
        if(Kind.Contains("Teller")||Kind.Contains("Tablett")||Kind.Contains("Spül")||Kind.Contains("Schmutz")){Ellipse(Vector2.Zero,new(1,.52f),new("d5e2d7"));DrawArc(Vector2.Zero,22,0,Mathf.Tau,32,Tint,5);return;}
        DrawStyleBox(new StyleBoxFlat{BgColor=Tint,BorderColor=Ink,BorderWidthLeft=3,BorderWidthRight=3,BorderWidthTop=3,BorderWidthBottom=3,CornerRadiusTopLeft=8,CornerRadiusTopRight=8,CornerRadiusBottomLeft=8,CornerRadiusBottomRight=8},new(-34,-28,68,61));
        DrawLine(new(0,-27),new(0,32),new("fff0cd"),7);DrawArc(new(0,0),13,0,Mathf.Pi,16,Ink,3);
    }
}
