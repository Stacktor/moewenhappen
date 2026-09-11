using Godot;
namespace Moewenhappen;
public partial class CoastalAtmosphere : Node2D
{
    public bool ReducedMotion;
    double elapsed;
    public override void _Process(double d){if(!ReducedMotion)elapsed+=d;QueueRedraw();}
    public override void _Draw()
    {
        if(ReducedMotion)return;
        for(int i=0;i<13;i++){float x=430+i*42;float y=345+(i%4)*16;float alpha=(float)(.1+.15*(1+System.Math.Sin(elapsed*1.2+i)));DrawLine(new(x,y),new(x+10,y),new Color(1,.97f,.78f,alpha),2);}
        float birdX=390+(float)(elapsed*15%620),birdY=250+(float)System.Math.Sin(elapsed*.8)*12;
        float flap=(float)System.Math.Sin(elapsed*3)*5;
        DrawPolyline([new(birdX-13,birdY+flap),new(birdX,birdY+4),new(birdX+13,birdY+flap)],new Color(1,.98f,.89f,.9f),2,true);
    }
}
