using System;
using System.IO;
using System.Linq;
using Microsoft.Win32;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

partial class Luz {
    static string Vault80 {get{return Path.Combine(DataDir,"Copias");}}
    internal sealed class Saved80 {
        public string name,text;
        public string[] list;
        public int? number;
    }
    internal sealed class Backup80 {
        public int version=1;
        public string desktop;
        public List<Saved80> values=new List<Saved80>();
    }
    static readonly byte[] purpose80=Encoding.UTF8.GetBytes("Luma.ProfileBackup.1");
    internal static bool Setting80(string n){
        return !String.IsNullOrEmpty(n)&&System.Text.RegularExpressions.Regex.IsMatch(n,
            @"\A(?:Accessories51|Brightness|Color|ControllerProfiles61|DXGI|Effect|ExternalSDK|Games|Hotkeys51|HubRules|LinkedRGB|Look62|Mode|MouseReceiver53|Pads62|Power|ProfilesV2|Spatial|Speed|FollowOutput63|(?:Gain|Tint|Map)(?:[0-9]|1[01])|Group[0-3])\z");
    }
    static Backup80 Capture80(){
        var snap=new Backup80{desktop=Json4(LocalDeck60(Local60))};
        using(var reg=Registry.CurrentUser.OpenSubKey(key)){
            if(reg!=null)foreach(string n in reg.GetValueNames().Where(Setting80)){
                var v=reg.GetValue(n);
                if(v is int||v is string||v is string[])snap.values.Add(new Saved80{name=n,number=v as int?,text=v as string,list=v as string[]});
            }
        }
        return snap;
    }
    internal static byte[] Protect80(Backup80 data){
        return ProtectedData.Protect(Encoding.UTF8.GetBytes(Json4(data)),purpose80,DataProtectionScope.CurrentUser);
    }
    internal static Backup80 Unseal80(byte[] bytes){
        if(bytes.Length>8388608)throw new InvalidDataException();
        string s=Encoding.UTF8.GetString(ProtectedData.Unprotect(bytes,purpose80,DataProtectionScope.CurrentUser));
        var data=new JavaScriptSerializer{MaxJsonLength=8388608,RecursionLimit=16}.Deserialize<Backup80>(s);
        if(data==null||data.version!=1||Decode60(data.desktop)==null||data.values==null||data.values.Count>100||
            data.values.Any(x=>x==null||!Setting80(x.name)||((x.number.HasValue?1:0)+(x.text==null?0:1)+(x.list==null?0:1))!=1))throw new InvalidDataException();
        return data;
    }
    static string Snapshot80(){
        var bytes=Protect80(Capture80());Unseal80(bytes);
        Directory.CreateDirectory(Vault80);
        string file=Path.Combine(Vault80,"Luma-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N").Substring(0,5)+".luma");
        using(var s=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None))s.Write(bytes,0,bytes.Length);
        return file;
    }
    static Backup80 ReadBackup80(string name){
        if(!System.Text.RegularExpressions.Regex.IsMatch(name??"",@"\ALuma-\d{8}-\d{6}-\d{3}-[a-f0-9]{5}\.luma\z"))throw new InvalidDataException();
        var info=new FileInfo(Path.Combine(Vault80,name));
        if(!info.Exists||info.Length>8388608||(info.Attributes&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException();
        return Unseal80(File.ReadAllBytes(info.FullName));
    }
    static void Apply80(Backup80 snapshot){
        using(var reg=Registry.CurrentUser.CreateSubKey(key)){
            foreach(var item in snapshot.values){
                if(!Setting80(item.name))throw new InvalidDataException();
                if(item.number.HasValue)reg.SetValue(item.name,item.number.Value);
                else if(item.list!=null)reg.SetValue(item.name,item.list,RegistryValueKind.MultiString);
                else reg.SetValue(item.name,item.text);
            }
            foreach(var n in reg.GetValueNames().Where(Setting80))if(!snapshot.values.Any(item=>item.name==n))reg.DeleteValue(n,false);
        }
        var layout=Decode60(snapshot.desktop);
        layout.revision=LocalDeck60(Local60).revision+1;
        Atomic60(Local60,Json4(layout));
    }
    static string Pending80 {get{return Path.Combine(Vault80,"restaurar.txt");}}
    static string RestorePending80(){
        if(!File.Exists(Pending80))return null;
        try{
            string name=File.ReadAllText(Pending80);File.Delete(Pending80);
            var data=ReadBackup80(name);
            var before=ReadBackup80(Path.GetFileName(Snapshot80()));
            try{Apply80(data);}
            catch{Apply80(before);throw;}
            return "Se recuperaron los perfiles y el Deck de esta PC. Tus teléfonos siguen vinculados.";
        }catch{return "No se completó la restauración. Revisa tus copias en Mantenimiento.";}
    }
}
