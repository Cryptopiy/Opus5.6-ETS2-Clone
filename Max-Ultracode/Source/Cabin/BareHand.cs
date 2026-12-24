using Godot;
using System;
using System.IO;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public sealed partial class Cabin
{
    // Pinned by the generator Tools/claude/hand.py: the same seat on the 43 mm rim as the glove,
    // with the colour of the skin, its creases and the shade between the fingers on the vertices.
    static byte[] handScan;
    static readonly StringName Grasp="grasp",Wrist="wrist";
    bool gloves;
    Model strap;
    MeshInstance3D watch;
    Model BareHand(int side)
    {
        Model hand=new();
        handScan??=Godot.FileAccess.GetFileAsBytes("res://Textures/hand.dat");
        using var file=new BinaryReader(new MemoryStream(handScan));
        int points=file.ReadInt32(),faces=file.ReadInt32();
        var skin=hand["skin"];
        // Three drivers: a tanned hand in the Veldra, a paler one in the Rovant, an older ruddy one in the Brannar.
        var tone=luxury?V(1.10f,1.10f,1.13f):classic?V(.93f,.83f,.78f):V(1,1,1);
        for(int k=0;k<points;k++){
            var p=V(file.ReadSingle()*side,file.ReadSingle(),file.ReadSingle())*.001f;
            var n=V(file.ReadSingle()*side,file.ReadSingle(),file.ReadSingle());
            var c=V(file.ReadSingle(),file.ReadSingle(),file.ReadSingle())*tone;
            float nail=file.ReadSingle(),crease=file.ReadSingle(),finger=file.ReadSingle(),bend=file.ReadSingle(),shade=file.ReadSingle();
            skin.Vert(p,n,new(finger+1,bend),new Color(Pow(Sat(c.X),1/2.2f),Pow(Sat(c.Y),1/2.2f),Pow(Sat(c.Z),1/2.2f),shade),new(nail,crease));
        }
        for(int j=0;j<faces;j++){
            int a=file.ReadInt32(),b=file.ReadInt32(),d=file.ReadInt32();
            skin.Tri(a,side<0?d:b,side<0?b:d);
        }
        // The watch stays on the forearm when the wrist bends, so it is a part of its own.
        if(side<0&&!classic)Wristwatch(strap=new());
        return hand;
    }
    // The palm keeps to the rim. The wrist, with the watch on it, bends towards the elbow.
    void PoseHand(int j,int side,Basis rotation,Vector3 wrist,Vector3 fore,float loose)
    {
        if(gloves)return;
        var turn=new Quaternion(Handed(ArmLine,side),(rotation.Inverse()*fore).Normalized());
        hands[j].SetInstanceShaderParameter(Grasp,new Vector2(loose,side));
        hands[j].SetInstanceShaderParameter(Wrist,new Vector4(turn.X,turn.Y,turn.Z,turn.W));
        if(side<0&&watch!=null)watch.Transform=new(rotation*new Basis(turn)*Bend(side).Basis,wrist);
    }
}
