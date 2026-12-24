using Godot;
using System.IO;
using static Kammweg.M;
using static System.MathF;
namespace Kammweg;
public sealed partial class Shipping
{
    // Transfer the exact indexed metalwork, including the near set, to the
    // offline segment/triangle test. x,y,z in the frame used by the game.
    public static void Measure(string path)
    {
        Directory.CreateDirectory(path);
        void Faces(string tag,params Model[] stages)
        {
            using var writer=new BinaryWriter(File.Create(Path.Combine(path,tag+".faces")));
            long count=0;
            foreach(var model in stages)foreach(var (key,s) in model.Parts){
                if(key is "glare" or "yard" or "portmark")continue;
                foreach(int i in s.Triangles){
                    Vector3 p=s.Points[i];
                    writer.Write(p.X);writer.Write(p.Y);writer.Write(p.Z);count++;
                }
            }
            GD.Print(tag,": ",count/3," triangles");
        }
        Faces("stand",Gantry(false),Gantry(true),RailDrive());
        Faces("cab",Carriage());
        Faces("yoke",Spreader());
        var m=new Model();
        m["container"].Box(-Y*(Port.Height*.5f),V(Port.Width,Port.Height,Port.Length),0);
        Faces("box",m);
        Faces("falls",Hoist());
        using var sample=new BinaryWriter(File.Create(Path.Combine(path,"flight.bin")));
        for(int j=0;j<2;j++)for(int k=0;k<=512;k++){
            float u=k/512f;
            var (x,h,r)=Hook(j,u,.085f*Cos(u*15+j));
            foreach(float f in new[]{j,u,x,h,r,h+WireStart,WireEnd})sample.Write(f);
        }
    }
}
