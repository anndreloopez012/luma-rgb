using System;
using System.Threading;
using System.Security.AccessControl;
public partial class Pad
{
    // The PowerShell game supervisor owns the handle. Even a crashed launcher
    // cannot leave a persistent setting or a stale game override behind.
    static long pollEmulator112;
    static string emulator112="";
    static readonly string[] emuRoutes112={"switch","ps","xbox"};
    static readonly string emulatorEvent112=@"Local\Luma.Emulator112."
#if ENGINE_FIXTURES
        +"test."+Guid.NewGuid().ToString("N")+"."
#endif
        ;
    static string ReadEmulator112()
    {
        foreach(string family in emuRoutes112){
            try{
                EventWaitHandle evt;
                if(EventWaitHandle.TryOpenExisting(emulatorEvent112+family,EventWaitHandleRights.Synchronize,out evt)){
                    using(evt)if(evt.WaitOne(0))return family;
                }
            }catch(UnauthorizedAccessException){}catch(WaitHandleCannotBeOpenedException){}
        }
        return "";
    }
    static void PollEmulator112(long now)
    {
        if(now<pollEmulator112)return;
        pollEmulator112=now+240;
        emulator112=ReadEmulator112();
    }
    static string EmulatedFamily112(string request,string physical,string previous,bool active,bool xbox,bool exclusive)
    {
        if(!active||xbox||request=="")return previous;
        if(request==physical)return physical;
        // A missing filter must not create a second visible device. Return to
        // native SDL if translation or the requested virtual bus is unavailable.
        if(!exclusive)return "switch";
        if(request=="switch")return "ns2pro";
        return request=="ps"||request=="xbox"?request:previous;
    }
}
