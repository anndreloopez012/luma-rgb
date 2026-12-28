using System;
using System.IO;
using System.Linq;
using System.Windows.Media.Imaging;

internal static partial class ClassicRemote {
    // Never treat an unauthenticated serverinfo reply as proof of pairing.
    // Read the configured client's list only after a deliberate status check.
    static string Summary186(Catalog fresh,Catalog prior,Profile p){
        Cards(fresh,p);
        if(prior!=null)Cards(prior,p);
        var names=fresh.games.Select(x=>x.app).OrderBy(x=>x,StringComparer.Ordinal);
        bool changed=prior==null?fresh.games.Length!=0:
            !names.SequenceEqual(prior.games.Select(x=>x.app).OrderBy(x=>x,StringComparer.Ordinal));
        if(changed)return "Vinculado   ·   "+fresh.games.Length+" disponibles. Sincroniza la lista.";
        return fresh.games.Length==0?"Vinculado   ·   Sin juegos publicados en Luma":
            "Vinculado   ·   "+fresh.games.Length+" en la lista actual";
    }
    static bool Matches186(Client a,Client b){
        return a!=null&&b!=null&&Same(a.profile,b.profile)&&
            String.Equals(a.path,b.path,StringComparison.OrdinalIgnoreCase)&&a.major==b.major;
    }
    static string Verify186(Client configured,out bool ready){
        ready=false;
        const string changed="Cambió la conexión. Repite la prueba.";
        lock(Gate){
            if(refresh||current!=null)return "Hay una sesión o sincronización en curso.";
            refresh=true;
        }
        try{
            if(!Matches186(configured,Resolve(Settings())))return changed;
            var fresh=List(configured,true);
            string summary=Summary186(fresh,Last(configured.profile),configured.profile);
            if(!Matches186(configured,Resolve(Settings())))return changed;
            ready=true;
            return summary;
        }catch(ClientFailure183 ex){
            if(ex.issue==SyncIssue183.Pairing)return "Conexión disponible   ·   Vincula Moonlight";
            if(ex.issue==SyncIssue183.Offline)return "Moonlight perdió la conexión. Reintenta.";
            return "Revisa la conexión del cliente Moonlight.";
        }catch(TimeoutException){return "Moonlight no respondió. Reintenta.";}
        catch{return "Lista sin verificar. Se conserva la anterior.";}
        finally{lock(Gate)refresh=false;}
    }
    static bool Readable186(byte[] bytes){
        if(bytes==null||bytes.Length<32||bytes.Length>8<<20)return false;
        int n=bytes.Length;
        bool jpeg=bytes[0]==255&&bytes[1]==216&&bytes[2]==255&&bytes[n-2]==255&&bytes[n-1]==217;
        if(!jpeg&&(!NativeStores160.EmbeddedPng160(bytes)||BitConverter.ToUInt64(bytes,n-8)!=0x826042AE444E4549UL))return false;
        try{
            using(var input=new MemoryStream(bytes,false)){
                var decoder=BitmapDecoder.Create(input,BitmapCreateOptions.DelayCreation|BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.None);
                if(decoder.Frames.Count!=1||!(jpeg?decoder is JpegBitmapDecoder:decoder is PngBitmapDecoder))return false;
                var frame=decoder.Frames[0];
                int w=frame.PixelWidth,h=frame.PixelHeight;
                if(w<1||h<1||w>4096||h>4096||(long)w*h>8000000)return false;
                int stride=checked((w*frame.Format.BitsPerPixel+7)/8);
                if(stride<=0||stride>8*w)return false;
                // Decode every row while the candidate is still in memory.
                int lines=Math.Min(h,64);
                var pixels=new byte[lines*stride];
                for(int y=0;y<h;y+=lines)
                    frame.CopyPixels(new System.Windows.Int32Rect(0,y,w,Math.Min(lines,h-y)),pixels,stride,0);
                return true;
            }
        }catch{return false;}
    }
}
