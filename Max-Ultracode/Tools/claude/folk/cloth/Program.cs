// Ткань: XPBD с малыми шагами, раскрашенные связи, столкновения с телом на костях, самостолкновения.
// cloth.exe вход.bin выход.bin
using System;
using System.IO;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Diagnostics;
using System.Collections.Generic;
using System.Threading.Tasks;

struct Pose{public Matrix4x4 M;public Matrix4x4 Inv;}
static class Cloth
{
    static Vector3 T(in Vector3 p,in Matrix4x4 m)=>Vector3.Transform(p,m);
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    static unsafe void Links(Vector3[] X,float[] W,int[] I,int[] J,float[] L,float[] C,byte[] K,float ih2,int m,bool back)
    {
        fixed(Vector3* x=X)fixed(float* inv=W)fixed(int* ci=I)fixed(int* cj=J)fixed(float* len=L)fixed(float* comp=C)fixed(byte* kind=K)
        for(int z=0;z<m;z++){
            int k=back?m-1-z:z;
            Vector3* a=x+ci[k];Vector3* b=x+cj[k];float wi=inv[ci[k]],wj=inv[cj[k]],w=wi+wj;if(w==0)continue;
            float dx=a->X-b->X,dy=a->Y-b->Y,dz=a->Z-b->Z;float l=MathF.Sqrt(dx*dx+dy*dy+dz*dz)+1e-12f;
            float c=l-len[k];if(kind[k]==2&&c<0)continue;
            float g=c/(l*(w+comp[k]*ih2));dx*=g;dy*=g;dz*=g;
            a->X-=dx*wi;a->Y-=dy*wi;a->Z-=dz*wi;b->X+=dx*wj;b->Y+=dy*wj;b->Z+=dz*wj;
        }
    }
    static void Run(int n,Action<int> f){if(n<2)f(0);else Parallel.For(0,n,f);}
    static int Main(string[] a)
    {
        using var f=new BinaryReader(File.OpenRead(a[0]));
        int n=f.ReadInt32();
        var x=new Vector3[n];var inv=new float[n];var thick=new float[n];
        for(int i=0;i<n;i++)x[i]=new(f.ReadSingle(),f.ReadSingle(),f.ReadSingle());
        for(int i=0;i<n;i++)inv[i]=f.ReadSingle();
        for(int i=0;i<n;i++)thick[i]=f.ReadSingle();
        // связи расстояния по цветам
        int colours=f.ReadInt32();var start=new int[colours+1];for(int i=0;i<=colours;i++)start[i]=f.ReadInt32();
        int m=start[colours];
        var ci=new int[m];var cj=new int[m];var len=new float[m];var comp=new float[m];var kind=new byte[m];
        for(int i=0;i<m;i++)ci[i]=f.ReadInt32();for(int i=0;i<m;i++)cj[i]=f.ReadInt32();
        for(int i=0;i<m;i++)len[i]=f.ReadSingle();for(int i=0;i<m;i++)comp[i]=f.ReadSingle();
        for(int i=0;i<m;i++)kind[i]=f.ReadByte();           // 0 нить (сопротивление растяжению и сжатию), 1 изгиб, 2 только растяжение
        // кости: ключевые кадры
        int bones=f.ReadInt32(),keys=f.ReadInt32();
        var time=new float[keys];for(int i=0;i<keys;i++)time[i]=f.ReadSingle();
        var pos=new Vector3[keys*bones];var rot=new Quaternion[keys*bones];
        for(int i=0;i<keys*bones;i++){pos[i]=new(f.ReadSingle(),f.ReadSingle(),f.ReadSingle());rot[i]=new(f.ReadSingle(),f.ReadSingle(),f.ReadSingle(),f.ReadSingle());}
        // закрепления: вершина, кость, точка в системе кости, податливость
        int pins=f.ReadInt32();
        var pi=new int[pins];var pb=new int[pins];var pp=new Vector3[pins];var pc=new float[pins];
        for(int i=0;i<pins;i++)pi[i]=f.ReadInt32();for(int i=0;i<pins;i++)pb[i]=f.ReadInt32();
        for(int i=0;i<pins;i++)pp[i]=new(f.ReadSingle(),f.ReadSingle(),f.ReadSingle());for(int i=0;i<pins;i++)pc[i]=f.ReadSingle();
        // конусы: кость, a, b, ra, rb
        int cones=f.ReadInt32();var kb=new int[cones];var ka=new Vector3[cones];var kd=new Vector3[cones];var r0=new float[cones];var r1=new float[cones];
        for(int i=0;i<cones;i++){kb[i]=f.ReadInt32();ka[i]=new(f.ReadSingle(),f.ReadSingle(),f.ReadSingle());kd[i]=new Vector3(f.ReadSingle(),f.ReadSingle(),f.ReadSingle())-ka[i];r0[i]=f.ReadSingle();r1[i]=f.ReadSingle();}
        // сеточные тела: кость, размеры, начало, шаг, значения
        int fields=f.ReadInt32();var gb=new int[fields];var gx=new int[fields];var gy=new int[fields];var gz=new int[fields];var glo=new Vector3[fields];var gdx=new float[fields];var gv=new float[fields][];
        for(int i=0;i<fields;i++){
            gb[i]=f.ReadInt32();gx[i]=f.ReadInt32();gy[i]=f.ReadInt32();gz[i]=f.ReadInt32();glo[i]=new(f.ReadSingle(),f.ReadSingle(),f.ReadSingle());gdx[i]=f.ReadSingle();
            gv[i]=new float[gx[i]*gy[i]*gz[i]];var raw=f.ReadBytes(gv[i].Length*4);Buffer.BlockCopy(raw,0,gv[i],0,raw.Length);
        }
        float gravity=f.ReadSingle(),h=f.ReadSingle(),friction=f.ReadSingle(),damp=f.ReadSingle(),self=f.ReadSingle(),plastic=f.ReadSingle(),wind=f.ReadSingle(),floor=f.ReadSingle();
        int steps=f.ReadInt32(),selfEvery=f.ReadInt32(),sweeps=f.ReadInt32();
        var watch=Stopwatch.StartNew();
        var v=new Vector3[n];var old=new Vector3[n];var rest=(Vector3[])x.Clone();
        var bone=new Pose[bones];var prior=new Matrix4x4[bones];
        void Place(float t,bool first){
            int k=0;while(k<keys-2&&t>=time[k+1])k++;
            float u=keys<2?0:Math.Clamp((t-time[k])/Math.Max(1e-6f,time[k+1]-time[k]),0,1);u=u*u*(3-2*u);
            int k1=Math.Min(k+1,keys-1);
            for(int b=0;b<bones;b++){
                var q=Quaternion.Slerp(rot[k*bones+b],rot[k1*bones+b],u);var p=Vector3.Lerp(pos[k*bones+b],pos[k1*bones+b],u);
                var mt=Matrix4x4.CreateFromQuaternion(q);mt.Translation=p;
                prior[b]=first?mt:bone[b].M;bone[b].M=mt;Matrix4x4.Invert(mt,out bone[b].Inv);
            }
        }
        Place(0,true);
        float ih2=1/(h*h);
        const int Near=10;int blocks=1;var list=new byte[n*Near];var count=new byte[n];var ca=new Vector3[cones];var cd=new Vector3[cones];var cq=new float[cones];
        float hash=self*1.0f;const int Table=1<<17;var head=new int[Table];var next=new int[n];
        int Key(int i,int j,int k)=>((i*73856093)^(j*19349663)^(k*83492791))&(Table-1);
        // кандидаты самостолкновений обновляются редко
        var pairA=new List<int>();var pairB=new List<int>();
        void Pairs(){
            pairA.Clear();pairB.Clear();Array.Fill(head,-1);float s=self*1.7f;
            for(int i=0;i<n;i++){int c=Key((int)MathF.Floor(x[i].X/s),(int)MathF.Floor(x[i].Y/s),(int)MathF.Floor(x[i].Z/s));next[i]=head[c];head[c]=i;}
            for(int i=0;i<n;i++){
                int a0=(int)MathF.Floor(x[i].X/s),b0=(int)MathF.Floor(x[i].Y/s),c0=(int)MathF.Floor(x[i].Z/s);
                for(int q=0;q<27;q++){
                    for(int j=head[Key(a0+q%3-1,b0+q/3%3-1,c0+q/9-1)];j>=0;j=next[j]){
                        if(j<=i)continue;
                        if(Vector3.DistanceSquared(x[i],x[j])>s*s||Vector3.DistanceSquared(rest[i],rest[j])<self*self*4.2f)continue;
                        pairA.Add(i);pairB.Add(j);
                    }
                }
            }
        }
        long t0=0,t1=0,t2=0;
        for(int step=0;step<steps;step++){
            long q0=Stopwatch.GetTimestamp();
            Place(step*h,false);
            float slow=MathF.Pow(damp,1);
            for(int i=0;i<n;i++){
                old[i]=x[i];if(inv[i]==0)continue;
                v[i].Y-=gravity*h;
                if(wind!=0)v[i].Z+=wind*h*MathF.Sin(step*h*7+x[i].X*9+x[i].Y*5);
                float sp=v[i].Length();if(sp>4)v[i]*=4/sp;
                x[i]+=v[i]*h;
            }
            if(self>0&&step%selfEvery==0)Pairs();
            for(int it=0;it<sweeps;it++){
                Links(x,inv,ci,cj,len,comp,kind,ih2,m,false);
                for(int k=0;k<pins;k++){
                    int i=pi[k];if(inv[i]==0&&pc[k]>0)continue;
                    var goal=T(pp[k],bone[pb[k]].M);
                    if(pc[k]<=0){x[i]=goal;continue;}
                    x[i]+=(goal-x[i])*(1/(1+pc[k]*ih2));
                }
                if(self>0)for(int k=0;k<pairA.Count;k++){
                    int i=pairA[k],j=pairB[k];var d=x[i]-x[j];float l2=d.LengthSquared();if(l2>=self*self||l2<1e-12f)continue;
                    float w=inv[i]+inv[j];if(w==0)continue;float l=MathF.Sqrt(l2);var g=d*((self-l)/(l*w)*.8f);x[i]+=g*inv[i];x[j]-=g*inv[j];
                }
            }
            long q1=Stopwatch.GetTimestamp();t0+=q1-q0;
            // тело: ближние конусы вершины обновляются редко, расчёт в несколько потоков
            for(int k=0;k<cones;k++){ref var bn=ref bone[kb[k]];ca[k]=T(ka[k],bn.M);cd[k]=Vector3.TransformNormal(kd[k],bn.M);cq[k]=1/Math.Max(1e-12f,cd[k].LengthSquared());}
            if(step%16==0)Run(blocks,b0=>{
                for(int i=b0*n/blocks;i<(b0+1)*n/blocks;i++){
                    int c=0;var p=x[i];
                    for(int k=0;k<cones;k++){
                        float t=Math.Clamp(Vector3.Dot(p-ca[k],cd[k])*cq[k],0,1);float lim=r0[k]+(r1[k]-r0[k])*t+thick[i]+.045f;
                        if((p-ca[k]-cd[k]*t).LengthSquared()<lim*lim&&c<Near)list[i*Near+c++]=(byte)k;
                    }
                    count[i]=(byte)c;
                }
            });
            Run(blocks,b0=>{
            for(int i=b0*n/blocks;i<(b0+1)*n/blocks;i++){
                if(inv[i]==0)continue;var p=x[i];
                for(int z=0;z<count[i];z++){
                    int k=list[i*Near+z];
                    float t=Math.Clamp(Vector3.Dot(p-ca[k],cd[k])*cq[k],0,1);
                    var c=ca[k]+cd[k]*t;var o=p-c;float lim=r0[k]+(r1[k]-r0[k])*t+thick[i];float l2=o.LengthSquared();
                    if(l2>=lim*lim||l2<1e-12f)continue;
                    ref var bn=ref bone[kb[k]];
                    float l=MathF.Sqrt(l2);var nrm=o/l;p+=nrm*(lim-l);
                    var q=T(T(p,bn.Inv),prior[kb[k]]);var body=p-q;var slip=p-old[i]-body;slip-=nrm*Vector3.Dot(slip,nrm);
                    float sl=slip.Length();if(sl>1e-9f)p-=slip*Math.Min(1,friction*(lim-l+.00001f)/sl);
                }
                for(int k=0;k<fields;k++){
                    ref var bn=ref bone[gb[k]];var q=T(p,bn.Inv);var u=(q-glo[k])/gdx[k];
                    int ix=(int)u.X,iy=(int)u.Y,iz=(int)u.Z;if(u.X<0||u.Y<0||u.Z<0||ix>=gx[k]-1||iy>=gy[k]-1||iz>=gz[k]-1)continue;
                    float fx=u.X-ix,fy=u.Y-iy,fz=u.Z-iz;int sy=gz[k],sx=gy[k]*gz[k];int o=ix*sx+iy*sy+iz;var g=gv[k];
                    float c000=g[o],c001=g[o+1],c010=g[o+sy],c011=g[o+sy+1],c100=g[o+sx],c101=g[o+sx+1],c110=g[o+sx+sy],c111=g[o+sx+sy+1];
                    float x00=c000+(c100-c000)*fx,x01=c001+(c101-c001)*fx,x10=c010+(c110-c010)*fx,x11=c011+(c111-c011)*fx;
                    float y0=x00+(x10-x00)*fy,y1=x01+(x11-x01)*fy;float d=y0+(y1-y0)*fz;
                    if(d>=thick[i])continue;
                    float dx0=((c100-c000)*(1-fy)+(c110-c010)*fy)*(1-fz)+((c101-c001)*(1-fy)+(c111-c011)*fy)*fz;
                    var grad=new Vector3(dx0,(x10-x00)*(1-fz)+(x11-x01)*fz,y1-y0);float gl=grad.Length();if(gl<1e-9f)continue;
                    var nrm=Vector3.TransformNormal(grad/gl,bn.M);float push=thick[i]-d;p+=nrm*push;
                    var back=T(T(p,bn.Inv),prior[gb[k]]);var body=p-back;var slip=p-old[i]-body;slip-=nrm*Vector3.Dot(slip,nrm);
                    float sl=slip.Length();if(sl>1e-9f)p-=slip*Math.Min(1,friction*(push+.00001f)/sl);
                }
                if(p.Y<floor)p.Y=floor;
                x[i]=p;
            }
            });
            t1+=Stopwatch.GetTimestamp()-q1;
            for(int i=0;i<n;i++)v[i]=(x[i]-old[i])/h*slow;
            if(plastic>0&&step%8==0)for(int k=0;k<m;k++)if(kind[k]==1){float l=Vector3.Distance(x[ci[k]],x[cj[k]]);len[k]+=(l-len[k])*plastic;}
        }
        using var w0=new BinaryWriter(File.Create(a[1]));
        double speed=0;for(int i=0;i<n;i++){w0.Write(x[i].X);w0.Write(x[i].Y);w0.Write(x[i].Z);speed+=v[i].Length();}
        Console.WriteLine($"ткань {n} вершин, {m} связей, {steps} шагов, {watch.Elapsed.TotalSeconds:F1} с, пар {pairA.Count}, связи {t0*1.0/Stopwatch.Frequency:F1} тело {t1*1.0/Stopwatch.Frequency:F1}, остаточная скорость {speed/n*1000:F1} мм/с");
        return 0;
    }
}
