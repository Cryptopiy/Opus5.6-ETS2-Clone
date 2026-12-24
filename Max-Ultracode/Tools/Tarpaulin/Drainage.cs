using System.Numerics;
using static System.MathF;

sealed partial class Drape
{
    // Walk the spill elevations towards the local minima. A wet, tilted facet
    // remains reflective, but only closed catchments can hold standing water.
    float[] Ponds()
    {
        var spill=new float[p.Length];Array.Fill(spill,float.PositiveInfinity);
        var q=new PriorityQueue<int,float>();
        for(int i=0;i<p.Length;i++){
            int u=i%nx,v=i/nx;
            if(u==0||v==0||u==nx-1||v==nz-1)q.Enqueue(i,spill[i]=p[i].Y);
        }
        int[] near=[-nx-1,-nx,-nx+1,-1,1,nx-1,nx,nx+1];
        while(q.TryDequeue(out int k,out float y)){
            if(y>spill[k])continue;
            foreach(int dk in near){
                int j=k+dk;
                if(j<0||j>=p.Length)continue;
                float ly=Max(y,p[j].Y);
                if(ly<spill[j])q.Enqueue(j,spill[j]=ly);
            }
        }
        for(int k=0;k<p.Length;k++)spill[k]=Max(0,spill[k]-p[k].Y);
        return spill;
    }

    void Bake()
    {
        var pond=Ponds();
        using var file=new BinaryWriter(File.Create($"Source/Textures/fabric{id}.dat"));
        file.Write(nx);file.Write(nz);file.Write(h);
        file.Write(w);file.Write(d);file.Write(roof);file.Write(zBelt);
        for(int k=0;k<p.Length;k++){
            var a=p[k];
            file.Write(a.X);file.Write(a.Y);file.Write(a.Z);file.Write(pond[k]);
        }
        var bounds0=p.Aggregate(Vector3.Min);
        var bounds1=p.Aggregate(Vector3.Max);
        var lengths=threads.Where(t=>t.K>.48).Select(t=>(p[t.A]-p[t.B]).Length()/t.R).Order().ToArray();
        Console.WriteLine($"Crate {id}: {nx} by {nz} cloth {bounds0} to {bounds1} wet {pond.Count(x=>x>.001f)*h*h:F3}m2. Stretch range {lengths[0]:F2} / {lengths[lengths.Length/100]:F3} / {lengths[lengths.Length/2]:F3} / {lengths[lengths.Length*99/100]:F3} / {lengths[^1]:F2}.");
    }
}
