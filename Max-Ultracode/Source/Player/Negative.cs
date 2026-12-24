using Godot;
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using IO=System.IO;
namespace Kammweg;

public partial class Main
{
    // Only the GPU readback touches the viewport. The worker receives a private
    // pixel buffer, so it never references an image or the renderer during shutdown.
    sealed record FilmStrip(string Path,bool Album,Task<string> Job);
    readonly Queue<FilmStrip> photos=new();
    static readonly uint[] pngTable=PngTable();
    static uint[] PngTable()
    {
        var table=new uint[256];
        for(uint k=0;k<256;k++){
            uint r=k;
            for(int j=0;j<8;j++)r=(r&1)!=0?(r>>1)^0xedb88320:r>>1;
            table[k]=r;
        }
        return table;
    }
    static void Chunk(Stream dest,ReadOnlySpan<byte> tag,ReadOnlySpan<byte> payload)
    {
        Span<byte> size=stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(size,(uint)payload.Length);
        dest.Write(size);dest.Write(tag);dest.Write(payload);
        uint crc=0xffffffff;
        foreach(byte b in tag)crc=(crc>>8)^pngTable[(byte)(b^crc)];
        foreach(byte b in payload)crc=(crc>>8)^pngTable[(byte)(b^crc)];
        BinaryPrimitives.WriteUInt32BigEndian(size,~crc);
        dest.Write(size);
    }
    static string EncodePicture(string file,int width,int height,int bpp,byte[] pixels)
    {
        string part=file+".partial";
        try{
            int stride=width*bpp;
            var row=new byte[stride+1];
            using var packed=new MemoryStream(stride*height);
            using(var z=new ZLibStream(packed,CompressionLevel.Fastest,true)){
                row[0]=1;
                // Horizontal differences compress road grain and large dark areas
                // without quantising colour, discarding alpha or changing resolution.
                for(int y=0;y<height;y++){
                    ReadOnlySpan<byte> src=pixels.AsSpan(stride*y,stride);
                    src[..bpp].CopyTo(row.AsSpan(1));
                    for(int i=bpp;i<stride;i++)row[i+1]=unchecked((byte)(src[i]-src[i-bpp]));
                    z.Write(row);
                }
            }
            using(var output=IO.File.Create(part)){
                output.Write([137,80,78,71,13,10,26,10]);
                Span<byte> spec=stackalloc byte[13];spec.Clear();
                BinaryPrimitives.WriteInt32BigEndian(spec[..4],width);
                BinaryPrimitives.WriteInt32BigEndian(spec.Slice(4,4),height);
                spec[8]=8;spec[9]=(byte)(bpp==4?6:2);
                Chunk(output,"IHDR"u8,spec);
                Chunk(output,"sRGB"u8,[0]);
                Chunk(output,"IDAT"u8,packed.GetBuffer().AsSpan(0,(int)packed.Length));
                Chunk(output,"IEND"u8,[]);
            }
            IO.File.Move(part,file,true);
            return null;
        }catch(Exception e){
            try{IO.File.Delete(part);}catch{}
            return e.Message;
        }
    }

    void FinishPictures(bool wait=false)
    {
        while(photos.Count>0){
            var stamp=photos.Peek();
            if(!wait&&!stamp.Job.IsCompleted&&photos.Count<4)break;
            photos.Dequeue();
            var error=stamp.Job.GetAwaiter().GetResult();
            if(error==null){
                if(stamp.Album){
                    GD.Print($"Photo {stamp.Path}");
                    if(quit==0)Notify("Кадр сохранён",IO.Path.GetFileName(stamp.Path));
                }
            }else{
                GD.PushError($"Capture {stamp.Path} failed. {error}");
                if(stamp.Album&&quit==0)Notify("Не удалось сохранить снимок",error);
            }
        }
    }
    string CaptureFrame(string path,bool album=false)
    {
        if(RenderingServer.GetRenderingDevice()==null)return "no renderer";
        FinishPictures();
        using var img=GetViewport().GetTexture().GetImage();
        if(img==null||img.IsEmpty())throw new InvalidOperationException("Пустой кадр");
        if(options.Has("lossless")&&!album)img.SavePng(IO.Path.ChangeExtension(path,".native.png"));
        if(img.GetFormat()!=Image.Format.Rgb8&&img.GetFormat()!=Image.Format.Rgba8)img.Convert(Image.Format.Rgba8);
        int bpp=img.GetFormat()==Image.Format.Rgb8?3:4;
        int w=img.GetWidth(),h=img.GetHeight();
        var copy=img.GetData();
        photos.Enqueue(new FilmStrip(path,album,Task.Run(()=>EncodePicture(path,w,h,bpp,copy))));
        return "Queued";
    }
}
