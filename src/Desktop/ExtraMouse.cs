using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

partial class Luz
{
    // Standard Windows mouse flags stop at X2. Some drivers additionally
    // populate RAWMOUSE.ulRawButtons. Never guess keyboard equivalents.
    internal static int ExtraFirst53 {get{return Map53.Length-12;}}
    internal static bool Extra53(int id){return id>=ExtraFirst53&&id<Map53.Length;}
    sealed class ExtraMouse53{
        internal string device;
        internal uint count,held;
    }
    readonly Dictionary<int,string> extraLinks53=new Dictionary<int,string>();
    readonly Dictionary<IntPtr,ExtraMouse53> extraDevices53=new Dictionary<IntPtr,ExtraMouse53>();
    bool extraBound53;
    Timer extraTimer53;
    Action<int> detectedExtra53;
    void LoadExtras53(RegistryKey config){
        foreach(string item in config.GetValue("ExtraMouse53") as string[]??new string[0]){
            string[] pair=item.Split('|');
            int id;
            if(pair.Length==2&&int.TryParse(pair[0],out id)&&Extra53(id)&&pair[1].Length==64&&pair[1].All(Uri.IsHexDigit))
                extraLinks53[id]=pair[1];
        }
    }
    bool ChangeExtra53(int id,string device){
        if(!Extra53(id))return false;
        string previous;
        if(device!=null&&extraLinks53.TryGetValue(id,out previous))return previous==device;
        if(bindings51.ContainsKey(id))return false;
        var next=new Dictionary<int,string>(extraLinks53);
        if(device==null)next.Remove(id);else next[id]=device;
        try{
            using(var key53=Registry.CurrentUser.CreateSubKey(key))
                key53.SetValue("ExtraMouse53",next.Select(pair=>pair.Key+"|"+pair.Value).ToArray(),RegistryValueKind.MultiString);
            if(device==null)extraLinks53.Remove(id);else extraLinks53[id]=device;
            return true;
        }catch{return false;}
    }
    bool ForgetExtra53(int id){return ChangeExtra53(id,null);}
    void ClearExtraTimer53(){
        if(extraTimer53!=null){extraTimer53.Stop();extraTimer53.Dispose();extraTimer53=null;}
        detectedExtra53=null;
    }
    void EndExtra53(){
        if(detectedExtra53==null)return;
        ClearExtraTimer53();
        Bind51();
    }
    void FinishExtra53(int result){
        var callback=detectedExtra53;
        EndExtra53();
        if(callback!=null)callback(result);
    }
    bool BeginExtra53(Action<int> onButton){
        if(onButton==null||detected53!=null||detectedExtra53!=null)return false;
        if(!mouseBound51)mouseBound51=Register53(2,true);
        if(!mouseBound51)return false;
        if(PulseListening131)foreach(var device in extraDevices53.Keys)ClearRawPulses131(device);
        extraDevices53.Clear();
        detectedExtra53=onButton;
        extraTimer53=new Timer{Interval=12000};
        extraTimer53.Tick+=delegate{FinishExtra53(-1);};
        extraTimer53.Start();
        return true;
    }
    internal static uint ExtraDown53(uint previous,uint current,uint count){
        if(count<6||count>32)return 0;
        uint supported=(1u<<(int)Math.Min(17u,count))-1;
        return current&~previous&supported&~31u;
    }
    static ExtraMouse53 ProbeExtra53(IntPtr handle){
        var empty=new ExtraMouse53();
        if(handle==IntPtr.Zero)return empty;
        uint size=32;
        var info=new byte[size];
        info[0]=(byte)size;
        // RID_DEVICE_INFO.cbSize, type=RIM_TYPEMOUSE, mouse.dwNumberOfButtons.
        if(DeviceInfo53(handle,0x2000000b,info,ref size)!=32||BitConverter.ToUInt32(info,4)!=0)return empty;
        uint count=BitConverter.ToUInt32(info,12);
        if(count<6||count>32)return empty;
        string path=MousePath53(handle).ToUpperInvariant();
        if(!path.StartsWith(@"\\?\HID#")||path.Contains("VID_046D&PID_C539")||path.Contains("VID_046D&PID_C545"))return empty;
        // This fingerprint stays local. Never send HID paths or identifiers
        // in the Hub, diagnostics or portable settings backup.
        using(var hash=SHA256.Create()){
            string token=BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(path))).Replace("-","");
            return new ExtraMouse53{count=count,device=token};
        }
    }
    void ListenExtra53(IntPtr handle,uint bitmap){
        ExtraMouse53 source;
        if(!extraDevices53.TryGetValue(handle,out source)){
            if((bitmap&0x1ffe0)==0)return;
            try{source=ProbeExtra53(handle);}catch{return;}
            if(extraDevices53.Count>64){
                if(PulseListening131)foreach(var device in extraDevices53.Keys)ClearRawPulses131(device);
                extraDevices53.Clear();
            }
            extraDevices53[handle]=source;
        }
        if(source.device==null)return;
        bool preview=PulseListening131&&detectedExtra53==null;
        uint down=ExtraDown53(source.held,bitmap,source.count);
        uint changed=preview?down|ExtraDown53(bitmap,source.held,source.count):down;
        source.held=bitmap;
        if(changed==0||detected53!=null)return;
        if(detectedExtra53!=null&&(down&(down-1))!=0)return;
        for(int bit=5;bit<=16;bit++){
            if((changed&(1u<<bit))==0)continue;
            int id=ExtraFirst53+bit-5;
            string saved;
            bool linked=extraLinks53.TryGetValue(id,out saved);
            if(detectedExtra53!=null){
                if(linked&&saved!=source.device)FinishExtra53(-2);
                else FinishExtra53(ChangeExtra53(id,source.device)?id:-3);
                return;
            }
            if(preview){
                if(!linked||saved==source.device)pulses131.Set(id,(down&(1u<<bit))!=0,handle);
            }else if(linked&&saved==source.device)Run51(id);
        }
    }
}
