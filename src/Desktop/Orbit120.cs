using System;
using System.Drawing;
using System.IO;
using System.IO.MemoryMappedFiles;

partial class Luz
{
    // Live, per-process visual cue from the foreground Playnite window only.
    // Do not alter stored scene, group, brightness, profile or color preferences.
    Color[] orbitFrame120;
    static readonly int[][] skyPalette120 = {
        new[] {0xE8984C,0x365C8F,0xF9993D,0xFFE0A1,0x9CCBE1,0xDD6434},
        new[] {0x52E6CB,0x6C5DDC,0x41C3D2,0x5CFDC9,0x8D82E9,0x297BB9},
        new[] {0xF48D64,0x8B5986,0xE9714C,0xFFD296,0xD7868F,0xC23D37}
    };

    internal static Color[] OrbitColors120(int bits,int pulse,long stamp,long now)
    {
        if(stamp<=0||stamp>now||now-stamp>TimeSpan.TicksPerMillisecond*800||
            (bits&4)==0||(bits&~15)!=0||(bits&3)==3||pulse<0||pulse>100)return null;
        int[] palette=skyPalette120[bits&3];
        var colors=new Color[6];
        for(int i=0;i<colors.Length;i++){
            int v=palette[i], level=42+pulse*53/100;
            colors[i]=Color.FromArgb(((v>>16)&255)*level/100,((v>>8)&255)*level/100,(v&255)*level/100);
        }
        return colors;
    }

    internal static bool OrbitBase120(int lightMode,int effectNumber,string smartMode)
    {
        return (lightMode==0||lightMode==2)&&effectNumber==0&&smartMode=="off";
    }

    Color[] OrbitFrame120(IntPtr window)
    {
        if(!enabled||!OrbitBase120(mode,effect,smart)||playing||identify>=0||active!=null||smartLight115!=null||
            !String.IsNullOrEmpty(gameTitle)||window==IntPtr.Zero)return null;
#if LUMA_PARITY
        var cue=ClassicSky.CueFor(window);
        if(cue==null||window!=GetForegroundWindow())return null;
        return orbitFrame120=OrbitColors120(cue.bits,cue.pulse,cue.stamp,DateTime.UtcNow.Ticks);
#else
        try{
            if(!String.Equals(Path.GetFileName(currentPath),"Playnite.FullscreenApp.exe",StringComparison.OrdinalIgnoreCase))return null;
            int pid;
            GetWindowThreadProcessId(window,out pid);
            if(pid<=0)return null;
            using(var map=MemoryMappedFile.OpenExisting(@"Local\Luma.Orbit120."+pid,MemoryMappedFileRights.Read))
            using(var reader=map.CreateViewAccessor(0,16,MemoryMappedFileAccess.Read)){
                long stamp=reader.ReadInt64(0);
                int bits=reader.ReadInt32(8),pulse=reader.ReadInt32(12);
                System.Threading.Thread.MemoryBarrier();
                if(stamp!=reader.ReadInt64(0)||GetForegroundWindow()!=window)return null;
                return orbitFrame120=OrbitColors120(bits,pulse,stamp,DateTime.UtcNow.Ticks);
            }
        }catch(IOException){return null;}
        catch(UnauthorizedAccessException){return null;}
        catch(ArgumentException){return null;}
#endif
    }
}
