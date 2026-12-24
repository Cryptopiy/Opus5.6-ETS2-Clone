using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    // The top tube is continuous, joined above each square box stanchion.
    // The infill is a separate, replaceable panel. Each shoe carries four
    // exposed anchors; gussets are on both sides of the post.
    static void Balustrade(Materials m,Instances shapes,Proximity cull)
    {
        var metal=m.Custom("stanchion","stanchion");
        metal.SetShaderParameter("coating",m.Tex("zinc.png"));
        metal.SetShaderParameter("oxidised",m.Tex("oxidation.jpg"));
        metal.SetShaderParameter("speck",m.Tex("pitted.png"));
        metal.SetShaderParameter("water",m.Tex("beading.png"));
        metal.SetShaderParameter("freckle",m.Tex("noise.png"));
        var cast=m.Custom("coping","coping",true);
        cast.SetShaderParameter("form",m.Tex("slab.jpg"));
        cast.SetShaderParameter("cement",m.Tex("slab_nr.png"));
        cast.SetShaderParameter("gravel",m.Tex("gravel.jpg"));
        cast.SetShaderParameter("oxide",m.Tex("oxidation.jpg"));
        cast.SetShaderParameter("water",m.Tex("beading.png"));
        cast.SetShaderParameter("noise_tex",m.Tex("noise.png"));

        Model feet=new(),rail=new(),lattice=new(),kit=new();
        var leg=feet["stanchion"];var nuts=kit["stanchion"];
        var pipe=rail["stanchion"];
        const uint grey=0x9ca19e,light=0xaeb1af;
        leg.Box(V(0,.134f,0),V(.271f,.029f,.295f),0x6a6c68);
        leg.Box(V(0,.651f,0),V(.096f,1.008f,.124f),grey);
        leg.Box(V(0,1.159f,0),V(.142f,.018f,.171f),0x818682);
        // Full coupling hides the very small angles between adjacent panels.
        leg.Rod(V(0,1.222f,-.076f),V(0,1.222f,.076f),.0567f,0x939998,14,false);
        pipe.Rod(V(0,1.222f,-.981f),V(0,1.222f,.981f),.0494f,light,14,false);
        pipe.Box(V(0,.946f,0),V(.043f,.049f,1.908f),grey);
        pipe.Box(V(0,.29f,0),V(.039f,.038f,1.908f),0x8e9390);
        for(int i=-5;i<=5;i++)
            lattice["stanchion"].Box(V(0,.615f,i*.164f),V(.0185f,.618f,.021f),0x8b908e);
        for(int k=-1;k<=1;k+=2){
            nuts.Plate([V(.046f*k,.144f,-.0055f),V(.127f*k,.144f,-.0055f),V(.046f*k,.302f,-.0055f)],Z*.011f,0x828683);
            nuts.Plate([V(-.005f,.145f,.06f*k),V(-.005f,.145f,.138f*k),V(-.005f,.287f,.06f*k)],X*.01f,0x868988);
            nuts.Rod(V(.047f*k,.15f,-.062f),V(.047f*k,.15f,.062f),.006f,0x725f4f,7,false);
            nuts.Rod(V(-.048f,.15f,.062f*k),V(.048f,.15f,.062f*k),.005f,0x806c54,7,false);
            nuts.Rod(V(.048f*k,.151f,.061f),V(.048f*k,1.154f,.061f),.003f,0x96948f,6,false);
            nuts.Lathe(V(0,1.222f,.074f*k),Z*k,[(0,.0567f),(.003f,.059f),(.008f,.059f),(.01f,.056f),(.01f,.048f)],0x89847a,19,false);
            for(int j=-1;j<=1;j+=2){
                var seat=V(.093f*j,.148f,.104f*k);
                nuts.Lathe(seat,Y,[(0,.027f),(.0031f,.027f),(.0051f,.024f),(.0051f,.014f)],0x6e5f4b,13,false);
                nuts.Lathe(seat,Y,[(.004f,.0176f),(.007f,.0198f),(.024f,.0198f),(.027f,.0178f),(.027f,.0095f)],0x868684,6,false);
                nuts.Lathe(seat,Y,[(.026f,.0113f),(.038f,.0113f),(.041f,.0098f),(.041f,.0002f)],0x877761,11,false);
                var clamp=V(.058f*j,1.149f,.064f*k);
                nuts.Rod(clamp,clamp-Y*.0157f,.011f,0x807967,6);
                nuts.Rod(clamp-Y*.015f,clamp-Y*.023f,.0064f,0x877565,8);
                var bolt=V(0,j==1?.946f:.29f,.087f*k);
                nuts.Box(bolt,V(.052f,.059f,.062f),0x696d6a);
                nuts.Rod(bolt-X*.035f,bolt+X*.035f,.0114f,0x919592,6);
            }
        }
        shapes.Add("post_steel",feet,1080);
        shapes.Add("rail_steel",rail,1080);
        shapes.Add("slender",lattice,575);
        shapes.Add("soleplate",kit,115,0,GeometryInstance3D.ShadowCastingSetting.On,VehicleArt.Fine);
        cull.Filter("soleplate",shapes["soleplate"],75);
    }

    // All coordinates are relative to the outside edge of the road.
    // The widened inspection strip runs along the cliff on the causeway.
    static void Parapet(Piece p,Section a,Section b,int sign,int which,bool start,bool end)
    {
        const float span=.495f;
        Vector3 Seat(Section q)=>q.P((q.Half+span)*sign);
        var c=Seat(a);var e=Seat(b);
        var tint=Tint(White,.817f+.182f*Hash((int)a.S*43+sign*181));
        void Post(Section q,Vector3 position)
        {
            var axis=q.Basis*(sign<0?RY(PI):Basis.Identity);
            p.Group.Place("post_steel",position,axis,tint);
            p.Group.Place("soleplate",position,axis,tint);
            if((int)q.S%12==0){
                var decal=position+q.U*1.042f;
                p.Near["iron"].Box(decal-axis.X*.052f,V(.009f,.081f,.061f),0x6a6b63,axis);
                p.Near["reflector"].Rect(decal-axis.X*.058f,q.F*.057f,-q.U*.077f,0xeae3cf,-axis.X);
            }
        }
        Post(a,c);if(end)Post(b,e);
        var middle=(c+e)*.5f;
        var basis=Frame((e-c).Normalized(),(a.U+b.U).Normalized())*Basis.FromScale(V(1,1,.5f*c.DistanceTo(e)));
        p.Group.Place("rail_steel",middle,basis,tint);
        p.Group.Place("slender",middle,basis,tint);
        if(start||end){
            var q=start?a:b;var side=q.F*(start?-1:1);
            var centre=Seat(q)+q.U*1.222f+side*.074f;
            p.Near["galva"].Rod(centre,centre+side*.017f,.051f,0x939595,16);
            p.Close["iron"].Rod(centre+side*.016f,centre+side*.021f,.043f,0x494b4a,16);
        }

        bool walk=which==3&&sign<0;
        var edge=p.Soil["coping"];
        float limit=walk?1.683f:.826f;
        // Eased 20 mm nosing, recessed drain bed, drip groove under the outer
        // inspection ledge. Not tiled in world space so the detailing bends.
        ReadOnlySpan<(float across,float h)> course=[
            (-.03f,-.21f),(-.012f,-.024f),(.161f,-.024f),(.166f,.104f),
            (.171f,.116f),(.186f,.122f),(.786f,.122f),(.799f,.115f),(.811f,.096f),
            (.817f,.027f),(limit,.015f),(limit+.006f,.069f),(limit+.063f,.069f),
            (limit+.071f,.058f),(limit+.071f,-.223f),(limit+.053f,-.247f),(limit-.039f,-.247f),
            (limit-.046f,-.226f),(limit-.063f,-.226f),(limit-.067f,-.247f),(.742f,-.255f),(.676f,-.306f),(-.03f,-.269f)];
        int cap=course.Length;
        Span<Vector3> first=stackalloc Vector3[cap];
        Span<Vector3> last=stackalloc Vector3[cap];
        float phase=a.S%64;
        for(int i=0;i<cap;i++){
            var (d,h)=course[i];
            first[i]=a.P(sign*(a.Half+d),h);last[i]=b.P(sign*(b.Half+d),h);
            if(i==0)continue;
            var (d0,h0)=course[i-1];
            Vector3 Face(Section q)=>(q.U*(d-d0)-sign*q.R*(h-h0)).Normalized();
            float k=which+.43f*sign;
            int id=edge.Vert(first[i-1],Face(a),new(phase,d0-span),0xc7c6bb,new(h0,k));
            edge.Vert(last[i-1],Face(b),new(phase+2,d0-span),0xc7c6bb,new(h0,k));
            edge.Vert(last[i],Face(b),new(phase+2,d-span),0xc7c6bb,new(h,k));
            edge.Vert(first[i],Face(a),new(phase,d-span),0xc7c6bb,new(h,k));
            edge.SmartGrid(id,id+1,id+2,id+3);
        }
        if(start||end){
            var q=start?a:b;
            var form=p.Near["slab"];
            form.Box(q.P(sign*(q.Half+.489f),-.094f),V(.812f,.42f,.091f),0x9e9c92,q.Basis,1.3f);
            if(walk)form.Box(q.P(sign*(q.Half+1.252f),-.109f),V(.982f,.246f,.071f),0x9e9c92,q.Basis,1.4f);
        }
        // Dirty leaves collect on the lee side, outside the running lanes.
        int station=(int)a.S;
        Dice r=new(358119+station*51+sign*173);
        if(r.Coin(.573f)){
            for(int i=0;i<r.Pick(5)+1;i++){
                var pos=c.Lerp(e,r.Range(.135f,.849f));
                float amount=walk&&r.Coin(.57f)?r.Range(.428f,1.12f):r.Range(-.217f,.206f);
                float y=amount>.341f?.031f:.126f;
                var chip=r.Pick(Debris.Length);
                // On the narrow footway grit accumulates close to the joint.
                if(walk&&chip<6){y-=.003f;amount=amount>.341f?.439f:.186f;}
                p.Group.Place(Debris[chip],pos+a.R*(sign*amount)+a.U*y,
                    a.Basis*RY(r.Range(-.54f,.43f))*Basis.FromScale(Vector3.One*((walk&&chip<6)?.782f:1)),Blend(0xcaaa81,0xfffcde,r.Next()));
            }
        }
        if(station%20==0)WeepHole(p,a,b,sign);
    }

    static void WeepHole(Piece p,Section a,Section b,int sign)
    {
        Vector3 at=(a.P(sign*a.Half)+b.P(sign*b.Half))*.5f;
        Basis frame=Frame((a.F+b.F).Normalized(),(a.U+b.U).Normalized());
        Vector3 right=frame.X*sign,up=frame.Y,f=frame.Z;
        var iron=p.Close["iron"];
        var lip=p.Near["galva"];
        // Narrow slot drain with a bolted cast frame and parallel bars.
        var mouth=at+right*.014f;
        iron.Box(mouth-up*.012f,V(.316f,.008f,.569f),0x151818,frame);
        for(int i=-1;i<=1;i+=2){
            lip.Box(mouth+right*(.153f*i)-up*.009f,V(.017f,.02f,.582f),0x5f5548,frame);
            lip.Box(mouth+f*(.279f*i)-up*.009f,V(.312f,.02f,.022f),0x595246,frame);
            var screw=mouth+right*(.154f*i)+f*(.246f*i);
            iron.Rod(screw,screw+up*.005f,.011f,0x838071,6);
        }
        for(int i=-6;i<=6;i++)
            lip.Box(mouth+f*(i*.041f)-up*.006f,V(.297f,.011f,.013f),0x423e38,frame);
        var pipe=at+right*.159f+f*.567f+up*.038f;
        lip.Rod(pipe+right*.023f,pipe-right*.019f,.05f,0x736962,14);
        iron.Disk(pipe-right*.022f,-right,.041f,0x1d1c19,14);
        iron.Torus(pipe-right*.022f,right,.044f,.004f,0x786855,19,6);
        var under=p.Near["iron"];
        var outlet=at+right*.291f-up*.812f;
        under.Rod(outlet,outlet-up*.561f,.077f,0x53504b,10,false);
        under.Rod(outlet-up*.513f,outlet-up*.576f,.085f,0x453e39,10,false);
        iron.Disk(outlet-up*.528f,-up,.076f,0x151918,12);
    }
}
