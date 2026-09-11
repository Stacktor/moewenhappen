using Godot;
namespace Moewenhappen;
[Tool]
public partial class GuestActor : Node2D
{
    [Export] public int Appearance { get; set; }
    [Export] public string GuestName { get; set; } = "Mila";
    public bool ReducedMotion;
    public string Mood="welcome";
    double time;
    public override void _Process(double d) { if(!ReducedMotion)time+=d;QueueRedraw(); }
    public override void _Draw()
    {
        float bob=ReducedMotion?0:(float)System.Math.Sin(time*2)*3;
        DrawSetTransform(new(0,bob));
        Color ink=new("423e39"); Color skin=new[]{new Color("e9b990"),new Color("b57e60"),new Color("edc5a0"),new Color("815d4a")}[Appearance%4];
        Color shirt=new[]{new Color("638f8a"),new Color("ce8b62"),new Color("a5a0bd"),new Color("bd776a"),new Color("7d9c63"),new Color("e2b463"),new Color("769aaf"),new Color("bd8f9d")}[Appearance%8];
        DrawCircle(new(0,-83),64,ink);DrawCircle(new(0,-80),59,new Color("655047"));
        DrawStyleBox(new StyleBoxFlat{BgColor=shirt,BorderColor=ink,BorderWidthLeft=4,BorderWidthRight=4,BorderWidthTop=4,CornerRadiusTopLeft=48,CornerRadiusTopRight=48},new(-77,-15,154,130));
        DrawLine(new(-68,23),new(-85,85),skin,22);DrawLine(new(65,23),new(Mood=="happy"?106:80,Mood=="happy"?-64:82),skin,22);
        DrawRect(new(-17,-32,34,35),skin);DrawCircle(new(0,-73),48,skin);
        for(int i=0;i<5;i++)DrawCircle(new(-37+i*17,-113+(i%2)*4),19,new Color(Appearance%3==0?"433d3a":Appearance%3==1?"855635":"be8c59"));
        DrawCircle(new(-17,-76),3.5f,ink);DrawCircle(new(17,-76),3.5f,ink);
        if(Appearance%3==1){DrawArc(new(-18,-76),13,0,Mathf.Tau,20,ink,2);DrawArc(new(18,-76),13,0,Mathf.Tau,20,ink,2);DrawLine(new(-5,-76),new(5,-76),ink,2);}
        DrawArc(new(0,Mood=="sad"?-44:-58),12,Mood=="sad"?Mathf.Pi:0,Mood=="sad"?Mathf.Tau:Mathf.Pi,16,ink,3);
        DrawCircle(new(-30,-60),8,new Color(.88f,.46f,.37f,.3f));DrawCircle(new(30,-60),8,new Color(.88f,.46f,.37f,.3f));
        if(Appearance%2==0){DrawLine(new(-53,-103),new(-64,-39),new Color("655047"),18);DrawLine(new(52,-101),new(60,-40),new Color("655047"),18);}
        DrawSetTransform(Vector2.Zero);
    }
}
