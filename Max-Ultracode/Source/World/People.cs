using Godot;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text.Json;
using static System.MathF;
using static Kammweg.M;
namespace Kammweg;

/// <summary>Люди. Одежду, головы и веса готовит Tools/claude/folk, позу считает Gait, скелет живёт в RenderingServer.
/// Четыре уровня детализации растворяются друг в друге по расстоянию.</summary>
public static partial class People
{
    public const int Bones=36,Crown=7;
    internal enum B{Hips,Spine,Chest,Neck,Head,Lids,EyeR,EyeL,Jaw,ClavR,ArmR,ForeR,HandR,FingR,ClavL,ArmL,ForeL,HandL,FingL,
        ThighR,ShinR,FootR,ToeR,ThighL,ShinL,FootL,ToeL,ElbR,ElbL,KneeR,KneeL,HipR,HipL,TwR,TwL,Aux}
    static readonly StringName Coat=new("coat"),Pants=new("pants"),Accent=new("accent"),Skin=new("skin"),Fade=new("fade"),Tone=new("tone"),LegSize=new("leg_size");
    static readonly StringName[] Paints=[Coat,Pants,Accent,Skin];
    internal sealed class Kit
    {
        public Vector3[] J=new Vector3[Bones];
        public ArrayMesh[] Lods;
        public float Height=1.78f,Upper=.29f,Fore=.255f;
        public bool Seated,Lady,Child;
        public Vector3 Eye;
        /// <summary>Вход в карман у правой руки, угол опускания рук от позы сетки, радиусы штанины у бедра, колена и голени.</summary>
        public Vector3 Pocket=V(.150f,.955f,-.120f),Leg=V(.094f,.076f,.066f);
        public float Hang=.12f;
        public Vector3[] Pupil=[V(.0318f,0,0),V(-.0318f,0,0)];
        public Color Hair=new(.2f,.14f,.1f);
        public float K=>Height/1.78f;
    }
    static readonly Dictionary<string,Kit> kits=new();
    static Materials owner;
    static ReadOnlySpan<T> Take<T>(byte[] raw,ref int at,int count) where T:struct
    {
        var s=MemoryMarshal.Cast<byte,T>(raw.AsSpan(at,count*Marshal.SizeOf<T>()));at+=count*Marshal.SizeOf<T>();return s;
    }
    static int Int(byte[] raw,ref int at){int v=BitConverter.ToInt32(raw,at);at+=4;return v;}
    static string Text(byte[] raw,ref int at){int n=Int(raw,ref at);var s=System.Text.Encoding.UTF8.GetString(raw,at,n);at+=n;return s;}
    internal static Kit Load(Materials mats,string name)
    {
        if(owner!=mats){kits.Clear();owner=mats;}
        if(kits.TryGetValue(name,out var kit))return kit;
        string path=$"res://Textures/folk_{name}.dat";
        if(!FileAccess.FileExists(path)){GD.Print("Нет сетки ",name);return kits[name]=Load(mats,name.StartsWith("head_")?"head_mann":"wax");}
        var raw=FileAccess.GetFileAsBytes(path);
        if(raw.Length<16||raw[0]!='F'||raw[3]!='K')throw new Exception($"folk_{name}.dat");
        kit=new Kit();int at=4;Int(raw,ref at);int nb=Int(raw,ref at),lods=Int(raw,ref at);
        var j=Take<Vector3>(raw,ref at,nb);for(int i=0;i<nb;i++)kit.J[i]=j[i];
        using(var doc=JsonDocument.Parse(Text(raw,ref at))){
            var m=doc.RootElement;
            if(m.TryGetProperty("height",out var h))kit.Height=h.GetSingle();
            if(m.TryGetProperty("kind",out var k)){kit.Lady=k.GetString()=="F";kit.Child=k.GetString()=="C";}
            if(m.TryGetProperty("arm",out var a)){kit.Upper=a[0].GetSingle();kit.Fore=a[1].GetSingle();}
            if(m.TryGetProperty("seated",out var s))kit.Seated=s.GetBoolean();
            if(m.TryGetProperty("pocket",out var pk))kit.Pocket=V(pk[0].GetSingle(),pk[1].GetSingle(),pk[2].GetSingle());
            if(m.TryGetProperty("leg",out var lg))kit.Leg=V(lg[0].GetSingle(),lg[1].GetSingle(),lg[2].GetSingle());
            if(m.TryGetProperty("hang",out var hg))kit.Hang=hg.GetSingle();
            if(m.TryGetProperty("eye",out var e))kit.Eye=V(e[0].GetSingle(),e[1].GetSingle(),e[2].GetSingle());
            if(m.TryGetProperty("eyes",out var p))for(int i=0;i<2;i++)kit.Pupil[i]=V(p[i][0].GetSingle(),p[i][1].GetSingle(),p[i][2].GetSingle());
            if(m.TryGetProperty("hair",out var c))kit.Hair=new Color(c[0].GetSingle()/255,c[1].GetSingle()/255,c[2].GetSingle()/255);
        }
        kit.Lods=new ArrayMesh[lods];
        for(int l=0;l<lods;l++){
            var mesh=kit.Lods[l]=new ArrayMesh{ResourceName=$"{name}.{l}"};int count=Int(raw,ref at);
            for(int s=0;s<count;s++){
                string id=Text(raw,ref at);int n=Int(raw,ref at),f=Int(raw,ref at);
                var data=new Godot.Collections.Array();data.Resize((int)Mesh.ArrayType.Max);
                data[(int)Mesh.ArrayType.Vertex]=Take<Vector3>(raw,ref at,n).ToArray();
                data[(int)Mesh.ArrayType.Normal]=Take<Vector3>(raw,ref at,n).ToArray();
                data[(int)Mesh.ArrayType.Tangent]=Take<float>(raw,ref at,n*4).ToArray();
                data[(int)Mesh.ArrayType.TexUV]=Take<Vector2>(raw,ref at,n).ToArray();
                var rgba=Take<byte>(raw,ref at,n*4);var tint=new Color[n];
                for(int i=0;i<n;i++)tint[i]=new Color(rgba[i*4]/255f,rgba[i*4+1]/255f,rgba[i*4+2]/255f,rgba[i*4+3]/255f);
                data[(int)Mesh.ArrayType.Color]=tint;
                var bi=Take<byte>(raw,ref at,n*4);var bones=new int[n*4];for(int i=0;i<bones.Length;i++)bones[i]=bi[i];
                var wi=Take<byte>(raw,ref at,n*4);var weight=new float[n*4];for(int i=0;i<weight.Length;i++)weight[i]=wi[i]/255f;
                data[(int)Mesh.ArrayType.Bones]=bones;data[(int)Mesh.ArrayType.Weights]=weight;
                var index=Take<int>(raw,ref at,f*3).ToArray();
                for(int i=0;i<index.Length;i+=3)(index[i+1],index[i+2])=(index[i+2],index[i+1]);
                data[(int)Mesh.ArrayType.Index]=index;
                mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,data);
                mesh.SurfaceSetMaterial(s,Surface(mats,id,name));
            }
        }
        return kits[name]=kit;
    }
    static ShaderMaterial Surface(Materials mats,string id,string name)
    {
        string key=id=="body"?"folk_"+name:"folk_"+id;
        if(mats.Has(key))return mats.ShaderMat(key);
        var m=mats.Custom(key,id switch{"skin"=>"folkskin","hair"=>"folkhair",_=>"folk"});
        if(id=="hair")m.SetShaderParameter("strands",mats.Tex("folk_strands.png"));
        else{
            string map=id=="body"?name:id=="skin"?"faces":"gear";
            if(!ResourceLoader.Exists($"res://Textures/folk_{map}_a.png")){GD.Print("Нет листа ",map);map="wax";}
            m.SetShaderParameter("paint",mats.Tex($"folk_{map}_a.png"));m.SetShaderParameter("bump",mats.Tex($"folk_{map}_b.png"));
        }
        m.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        return m;
    }
    static readonly float[] Near=[0,13,32,74],Blend=[1.8f,3.4f,7f];
    /// <summary>Уровень детализации с плавным растворением в соседний.</summary>
    internal static MeshInstance3D Level(Node3D parent,Mesh mesh,Rid skeleton,int i,int count,float reach,Aabb box)
    {
        float a=Near[i],b=i+1<count?Near[i+1]+Blend[i]:reach;
        var m=new MeshInstance3D{Mesh=mesh,CustomAabb=box,VisibilityRangeBegin=a,VisibilityRangeEnd=b};
        parent.AddChild(m);RenderingServer.InstanceAttachSkeleton(m.GetInstance(),skeleton);
        m.SetInstanceShaderParameter(Fade,new Vector4(i==0?-2:a,i==0?-1:a+Blend[i-1],i+1<count?Near[i+1]:reach-9,b));
        return m;
    }
    /// <summary>Один человек: скелет тела, скелет головы и по четыре уровня сетки.</summary>
    public sealed class Body
    {
        public readonly Node3D Root;
        internal readonly Kit Cloth,Face;
        internal readonly Gait Gait;
        readonly MeshInstance3D[] body,head;
        Rid frame,skull;
        readonly Transform3D[] bones=new Transform3D[Bones],crown=new Transform3D[Crown];
        public float Size=1;
        int wait;
        internal Body(Node3D parent,Materials mats,Figure who,float reach,string name)
        {
            Cloth=Load(mats,who.Outfit);Face=Load(mats,"head_"+who.Head);Gait=new(Cloth,Face,who);
            Root=new Node3D{Name=name};parent.AddChild(Root);
            frame=RenderingServer.SkeletonCreate();RenderingServer.SkeletonAllocateData(frame,Bones);
            skull=RenderingServer.SkeletonCreate();RenderingServer.SkeletonAllocateData(skull,Crown);
            body=Levels(Cloth,frame,who,reach,"Cloth");head=Levels(Face,skull,who,reach,"Head");
            Root.TreeExiting+=Free;
        }
        MeshInstance3D[] Levels(Kit kit,Rid skeleton,Figure who,float reach,string name)
        {
            var all=new MeshInstance3D[kit.Lods.Length];float h=Cloth.Height;
            for(int i=0;i<all.Length;i++){
                var m=all[i]=Level(Root,kit.Lods[i],skeleton,i,all.Length,reach,new Aabb(V(-.85f,-.1f,-.95f),V(1.7f,h+.35f,1.9f)));m.Name=name+i;
                for(int k=0;k<4;k++)m.SetInstanceShaderParameter(Paints[k],Palette.C(who.Paint(k)));
                m.SetInstanceShaderParameter(Tone,who.Dye!=0?Palette.C(who.Dye):kit.Hair);
                if(kit==Cloth&&!kit.Seated)m.SetInstanceShaderParameter(LegSize,new Vector4(kit.Leg.X,kit.Leg.Y,kit.Leg.Z,0));
            }
            return all;
        }
        void Free()
        {
            if(frame.IsValid)RenderingServer.FreeRid(frame);
            if(skull.IsValid)RenderingServer.FreeRid(skull);
            frame=skull=default;
        }
        /// <summary>Поза на этот кадр. Далёкие и оставшиеся за спиной камеры люди обновляются реже.</summary>
        public void Pose(in Motion m,Transform3D root)=>Pose(m,root,root);
        /// <summary>root - место среди родителя, world - оно же в мире: от него считаются взгляд и частота обновления.</summary>
        public void Pose(in Motion m,Transform3D local,Transform3D root)
        {
            Root.Transform=local;
            if(!frame.IsValid)return;
            float d=Eye.DistanceTo(root.Origin);
            bool behind=d>14&&(root.Origin-Eye).Dot(Ahead)<-6;
            int every=behind?4:d>120?3:d>62?2:1;
            if(++wait<every)return;
            wait=0;
            Gait.Solve(m,root,bones,crown,d<40);
            foreach(var h in held)h.Thing.Transform=bones[h.Bone]*h.Local;
            for(int i=0;i<Bones;i++)RenderingServer.SkeletonBoneSetTransform(frame,i,bones[i]);
            if(!Cloth.Seated)Drape(d);
            for(int i=0;i<Crown;i++)RenderingServer.SkeletonBoneSetTransform(skull,i,crown[i]);
        }
        // Пола пальто и юбка не проходят сквозь ноги: шейдер folk отодвигает ткань за сечение обеих ног на своей высоте
        static readonly StringName[] Limbs=[new("knee_r"),new("foot_r"),new("knee_l"),new("foot_l"),new("hips")];
        readonly Vector4[] limb=new Vector4[5];
        internal Vector4[] Limb()
        {
            Vector3 At(B b)=>bones[(int)b]*Cloth.J[(int)b];
            var hr=At(B.ThighR);var kr=At(B.ShinR);var fr=At(B.FootR);var hl=At(B.ThighL);var kl=At(B.ShinL);var fl=At(B.FootL);
            limb[0]=new(kr.X,kr.Y,kr.Z,hr.Y);limb[1]=new(fr.X,fr.Y,fr.Z,hr.X);limb[2]=new(kl.X,kl.Y,kl.Z,hl.Y);limb[3]=new(fl.X,fl.Y,fl.Z,hl.X);limb[4]=new(hr.Z,hl.Z,Cloth.K,0);
            return limb;
        }
        void Drape(float d)
        {
            Limb();
            for(int i=0;i<body.Length;i++){
                if(d<Near[i]-7||i+1<body.Length&&d>Near[i+1]+Blend[i]+7)continue;
                for(int k=0;k<5;k++)body[i].SetInstanceShaderParameter(Limbs[k],limb[k]);
            }
        }
        // Вещь в руке: своя сетка едет за костью кисти
        readonly List<(Node3D Thing,int Bone,Transform3D Local)> held=new();
        /// <summary>Закрепить предмет в кисти. Смещение задано от запястья в позе покоя.</summary>
        public void Hang(Node3D thing,bool right,Vector3 at,Basis turn)
        {
            int b=(int)(right?B.HandR:B.HandL);held.Add((thing,b,new Transform3D(turn,Cloth.J[b]+at)));
        }
        internal Transform3D[] Frames(in Motion m,Transform3D root){Gait.Solve(m,root,bones,crown,true);return bones;}
        internal Transform3D[] Heads=>crown;
        internal float Ground(ITrack path,float cycle,int side){float off=side>0?0:.5f,n=Floor(cycle+off);return path.At(n+.262f-off).Origin.Y;}
        public void Layer(uint mask){foreach(var m in body)m.Layers=mask;foreach(var m in head)m.Layers=mask;}
        public void Hide(bool cast){foreach(var m in body)m.CastShadow=cast?GeometryInstance3D.ShadowCastingSetting.On:GeometryInstance3D.ShadowCastingSetting.Off;}
    }
    /// <summary>Положение камеры, фуры игрока и её скорость - на них смотрят прохожие.</summary>
    public static Vector3 Eye,Ahead=Vector3.Forward,Truck;
    public static float TruckSpeed;
    public static void Watch(Camera3D lens,Vector3 truck,float speed)
    {
        if(lens!=null){Eye=lens.GlobalPosition;Ahead=-lens.GlobalBasis.Z;}
        Truck=truck;TruckSpeed=speed;
    }
    public static Body Add(Node3D parent,Materials mats,Figure who,float reach=190,string name="Person")=>new(parent,mats,who,reach,name);
}
