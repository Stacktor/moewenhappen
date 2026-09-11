using Godot;
namespace Moewenhappen;
[Tool]
public partial class WorkSurface : Node2D
{
    [Export] public int Station {get;set;}=4;
    [Export] public Vector2 AreaSize {get;set;}=new(420,210);
    public float Progress;
    public int Expansion;
    double time;
    public override void _Process(double d){time+=d;QueueRedraw();}
    public override void _Draw()
    {
        Color ink=new("4e5146");
        DrawStyleBox(new StyleBoxFlat{BgColor=new("536b65"),BorderColor=ink,BorderWidthLeft=5,BorderWidthRight=5,BorderWidthTop=5,BorderWidthBottom=7,CornerRadiusTopLeft=22,CornerRadiusTopRight=22,CornerRadiusBottomLeft=22,CornerRadiusBottomRight=22},new(-AreaSize/2,AreaSize));
        if(Station==4){for(int i=0;i<10;i++)DrawLine(new(-180+i*40,-75),new(-180+i*40,75),new("314b47"),7);for(int i=0;i<4;i++)DrawCircle(new(-140+i*90,120),11,new("c97856"));}
        else if(Station==1){DrawRect(new(-170,-65,340,125),new("d9a655"));for(int i=0;i<12;i++)DrawCircle(new(-145+i*27,(float)System.Math.Sin(time*3+i)*35),5,new Color(1,.91f,.63f,.6f));DrawRect(new(-130,-60+Progress*25,260,100),new Color(.5f,.57f,.53f,.5f));DrawLine(new(0,-60),new(0,-145+Progress*60),ink,13);}
        else if(Station==2){for(int i=0;i<3;i++){DrawRect(new(-165+i*120,-180,95,180),new Color(i==0?"a5745b":i==1?"e5a258":"c2c176"));DrawLine(new(-120+i*120,-8),new(-120+i*120,35),ink,10);if(Progress>0)DrawLine(new(-120+i*120,38),new(-120+i*120,85),new("ecd399"),5);}}
        else if(Station==6){DrawStyleBox(new StyleBoxFlat{BgColor=new("95babc"),CornerRadiusTopLeft=50,CornerRadiusTopRight=50,CornerRadiusBottomLeft=50,CornerRadiusBottomRight=50},new(-170,-70,340,145));for(int i=0;i<8;i++)DrawCircle(new(-130+i*35,(i%3)*20-20),12,new Color(1,1,1,.25f));}
        else {DrawRect(new(-180,-75,360,150),new(Station==0?"b9875d":"dcc6a0"));for(int i=0;i<4;i++)DrawLine(new(-180,-65+i*43),new(180,-65+i*43),new("bd9b74"),3);}
        for(int i=0;i<Expansion;i++){DrawCircle(new(160-i*23,120),8,new("ecc973"));}
        if(Progress>0){DrawArc(new(0,0),60,-Mathf.Pi/2,-Mathf.Pi/2+Progress*Mathf.Tau,50,new("f5d28a"),8);}
    }
}
