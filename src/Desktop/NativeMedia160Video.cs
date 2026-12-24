using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using NAudio.MediaFoundation;

// Windows Media Foundation source reader. It has no audio renderer. Deselect
// every stream first; only the first video stream may ever be read.
internal static class NativeVideo160 {
    static readonly Guid AllowRGB=new Guid("fb394f3d-ccf1-42ee-bbb3-f9b845d5681d");
    static readonly Guid Video=new Guid("73646976-0000-0010-8000-00aa00389b71");
    static readonly Guid RGB=new Guid("00000016-0000-0010-8000-00aa00389b71");
    static readonly Guid SizeKey=new Guid("1652c33d-d6b2-4012-b834-72030849a37d");
    static readonly Guid StrideKey=new Guid("644b4e48-1e02-4516-b0eb-c01ca9d49ac6");
    const int First=MediaFoundationInterop.MF_SOURCE_READER_FIRST_VIDEO_STREAM;
    static void Drop(object obj){if(obj!=null&&Marshal.IsComObject(obj))Marshal.ReleaseComObject(obj);}
    internal static bool Dimensions(int w,int h){
        return w>31&&h>31&&w<=3840&&h<=2160&&(long)w*h<=4096*2160;
    }
    static void Geometry(IMFMediaType format,out int width,out int height){
        long wh;format.GetUINT64(SizeKey,out wh);
        width=(int)(wh>>32);height=unchecked((int)wh);
        if(!Dimensions(width,height))throw new InvalidDataException();
    }
    static Bitmap Frame(IMFSample sample,int w,int h,int stride){
        IMFMediaBuffer buffer=null;
        try{
            sample.ConvertToContiguousBuffer(out buffer);
            IntPtr data;int cap,len;buffer.Lock(out data,out cap,out len);
            try{
                int pitch=Math.Abs(stride);
                if(data==IntPtr.Zero||pitch<w*4||pitch>32768||pitch*h>len||len>cap)throw new InvalidDataException();
                IntPtr origin=stride<0?IntPtr.Add(data,pitch*(h-1)):data;
                int outW=Math.Min(w,960),outH=Math.Max(1,h*outW/w);
                var frame=new Bitmap(outW,outH,PixelFormat.Format32bppPArgb);
                try{
                    using(var image=new Bitmap(w,h,stride,PixelFormat.Format32bppRgb,origin))
                    using(var display=Graphics.FromImage(frame)){
                        display.CompositingMode=CompositingMode.SourceCopy;
                        display.InterpolationMode=InterpolationMode.Bilinear;
                        display.DrawImage(image,new Rectangle(0,0,outW,outH),0,0,w,h,GraphicsUnit.Pixel);
                    }
                    return frame;
                }catch{frame.Dispose();throw;}
            }finally{buffer.Unlock();}
        }finally{Drop(buffer);}
    }
    static void Decode(string file,CancellationToken token,Action<Bitmap> deliver){
        IMFSourceReader reader=null;
        IMFAttributes attrs=null;
        IMFMediaType desired=null,native=null,actual=null;
        // Balance the process-wide startup count without shutting down any
        // other Media Foundation user in the app.
        MediaFoundationInterop.MFStartup(MediaFoundationInterop.MF_VERSION,0);
        try{
            attrs=MediaFoundationApi.CreateAttributes(1);
            attrs.SetUINT32(AllowRGB,1);
            MediaFoundationInterop.MFCreateSourceReaderFromURL(file,attrs,out reader);
            reader.SetStreamSelection(MediaFoundationInterop.MF_SOURCE_READER_ALL_STREAMS,false);
            reader.SetStreamSelection(First,true);
            int w,h;
            reader.GetNativeMediaType(First,0,out native);
            Geometry(native,out w,out h);
            token.ThrowIfCancellationRequested();
            desired=MediaFoundationApi.CreateMediaType();
            desired.SetGUID(MediaFoundationAttributes.MF_MT_MAJOR_TYPE,Video);
            desired.SetGUID(MediaFoundationAttributes.MF_MT_SUBTYPE,RGB);
            reader.SetCurrentMediaType(First,IntPtr.Zero,desired);
            reader.GetCurrentMediaType(First,out actual);
            Geometry(actual,out w,out h);
            int stride;
            try{actual.GetUINT32(StrideKey,out stride);}catch(COMException){stride=-(w*4);}
            long first=-1,next=0;
            var clock=new Stopwatch();
            for(int n=0;n<2000;n++){
                token.ThrowIfCancellationRequested();
                IMFSample sample=null;
                try{
                    MF_SOURCE_READER_FLAG flags;ulong timestamp;int stream;
                    reader.ReadSample(First,0,out stream,out flags,out timestamp,out sample);
                    if(((int)flags&3)!=0)return;
                    if(((int)flags&0x30)!=0){
                        // Fragmented MP4 can negotiate a new stride on the first sample.
                        Drop(actual);actual=null;
                        reader.GetCurrentMediaType(First,out actual);
                        Guid type;actual.GetGUID(MediaFoundationAttributes.MF_MT_SUBTYPE,out type);
                        if(type!=RGB)return;
                        Geometry(actual,out w,out h);
                        try{actual.GetUINT32(StrideKey,out stride);}catch(COMException){stride=-(w*4);}
                    }
                    if(sample==null)continue;
                    long ms=(long)(timestamp/10000UL);
                    if(first<0){first=ms;clock.Start();}
                    long elapsed=ms-first;
                    if(elapsed>20000||clock.ElapsedMilliseconds>21000)return;
                    if(elapsed<next||elapsed+110<clock.ElapsedMilliseconds)continue;
                    int wait=(int)(elapsed-clock.ElapsedMilliseconds);
                    if(wait>1300||wait>0&&token.WaitHandle.WaitOne(wait))return;
                    next=Math.Max(next+41,elapsed+1);
                    deliver(Frame(sample,w,h,stride));
                }finally{Drop(sample);}
            }
        }finally{
            Drop(actual);Drop(native);Drop(desired);Drop(reader);Drop(attrs);
            MediaFoundationInterop.MFShutdown();
        }
    }
    internal static bool UserFile(string path){
        if(String.IsNullOrEmpty(path)||!path.EndsWith(".mp4",StringComparison.OrdinalIgnoreCase)||
            !NativeLibrary159.LocalFile(path,512L*1024*1024))return false;
        try{
            using(var f=File.OpenRead(path)){
                var header=new byte[12];
                return f.Read(header,0,12)==12&&BitConverter.ToUInt32(header,4)==0x70797466;
            }
        }catch{return false;}
    }
    internal static void Show(string local,byte[] data,CancellationToken token,Action<Bitmap> deliver){
        if(local!=null){
            if(UserFile(local))using(File.OpenRead(local))Decode(local,token,deliver);
            return;
        }
        if(data==null||data.Length>6*1024*1024)return;
        string temp=Path.Combine(Path.GetTempPath(),"LumaVideo-"+Guid.NewGuid().ToString("N")+".mp4");
        bool own=false;
        try{
            token.ThrowIfCancellationRequested();
            using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                own=true;output.Write(data,0,data.Length);
            }
            token.ThrowIfCancellationRequested();
            using(File.OpenRead(temp))Decode(temp,token,deliver);
        }finally{
            if(own)for(int i=0;i<5;i++)try{File.Delete(temp);break;}
                catch(IOException){Thread.Sleep(40*(1+i));}catch(UnauthorizedAccessException){break;}
        }
    }
}
