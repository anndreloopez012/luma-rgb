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
        // v2 contains two optional JSON documents. Neither can specify a path.
        public string audio,games,players,previews;
#if LUMA_PARITY
        public string[] library181;
#endif
        public int? panorama;
        public List<Saved80> values=new List<Saved80>();
    }
    static readonly byte[] purpose80=Encoding.UTF8.GetBytes("Luma.ProfileBackup.1");
    internal static bool Setting80(string n){
        return !String.IsNullOrEmpty(n)&&System.Text.RegularExpressions.Regex.IsMatch(n,
            @"\A(?:Accessories51|Brightness|Color|ControllerProfiles61|DXGI|Effect|ExternalSDK|Games|Hotkeys51|HubRules|LinkedRGB|Look62|Mode|Night145|MouseReceiver53|SpecialMouse53|Pads62|Power|ProfilesV2|Spatial|Speed|FollowOutput63|(?:Gain|Tint|Map)(?:[0-9]|1[01])|Group[0-3])\z");
    }
    static void CheckPath119(string path){
        for(string current=Path.GetFullPath(path);!String.IsNullOrEmpty(current);current=Path.GetDirectoryName(current)){
            try{
                if((File.GetAttributes(current)&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException();
            }catch(FileNotFoundException){}catch(DirectoryNotFoundException){}
        }
    }
    static string ProfilePath119(string root,bool audio){
        return audio?Path.Combine(root,"Audio","profiles113.json"):Path.Combine(root,"Profiles","smart115.json");
    }
    static string ReadText119(string path,int max){
        CheckPath119(path);
        try{
            using(var f=File.OpenRead(path)){
                if(f.Length>max)throw new InvalidDataException();
                using(var reader=new StreamReader(f,new UTF8Encoding(false,true)))return reader.ReadToEnd();
            }
        }catch(FileNotFoundException){return null;}catch(DirectoryNotFoundException){return null;}
    }
    static void RequireFields119(string json,params string[] names){
        // Deserializing {} into a new Store or Book silently creates empty
        // defaults. A truncated or unrelated object is not a usable profile.
        var fields=new JavaScriptSerializer{RecursionLimit=16}.Deserialize<Dictionary<string,object>>(json);
        if(fields==null||!names.All(fields.ContainsKey))throw new InvalidDataException();
    }
    static void Validate119(Backup80 snap){
        ValidateConsole140(snap);
#if LUMA_PARITY
        ValidateLibrary181(snap);
#endif
        if(snap.version==1&&snap.audio==null&&snap.games==null)return;
        if(snap.version!=2&&snap.version!=3)throw new InvalidDataException();
        if(snap.audio!=null){
            if(Encoding.UTF8.GetByteCount(snap.audio)>1048576)throw new InvalidDataException();
            RequireFields119(snap.audio,"saved","active","defaults");
            var data=AudioProfiles113.Decode119(snap.audio);
            if(!Smart115.ValidAudio(data.active)||!String.IsNullOrEmpty(data.lastManual)&&!Smart115.ValidAudio(data.lastManual)||
               data.saved.Select(s=>s.id).Distinct().Count()!=data.saved.Length)throw new InvalidDataException();
        }
        if(snap.games!=null){
            if(Encoding.UTF8.GetByteCount(snap.games)>1500000)throw new InvalidDataException();
            RequireFields119(snap.games,"enabled","rules");
            var book=new JavaScriptSerializer{RecursionLimit=16}.Deserialize<Smart115.Book>(snap.games);
            if(!Smart115.Valid(book))throw new InvalidDataException();
            foreach(var rule in book.rules)if(rule.light!="")Scene.Decode(rule.light);
        }
    }
    static void CaptureProfiles119(string root,Backup80 snap){
        snap.version=2;
        snap.audio=ReadText119(ProfilePath119(root,true),1048576);
        snap.games=ReadText119(ProfilePath119(root,false),1500000);
        Validate119(snap);
    }
    static Backup80 Capture80(Originals140 repair=null){
        CheckPath119(Local60);
        var snap=new Backup80{desktop=Json4(LocalDeck60(Local60))};
        CaptureProfiles119(PadFolder61,snap);
        var panorama=Registry.GetValue(@"HKEY_CURRENT_USER\"+key,"Panorama120",0);
        if(repair!=null&&(!(panorama is int)||(int)panorama<0||(int)panorama>15||((int)panorama&3)==3)){
            repair.Save("Panorama120.json",Encoding.UTF8.GetBytes(Json4(panorama)));
            panorama=0;
        }
        CaptureConsole140(PadFolder61,snap,(int)panorama);
#if LUMA_PARITY
        CaptureLibrary181(PadFolder61,snap);
#endif
        using(var reg=Registry.CurrentUser.OpenSubKey(key)){
            if(reg!=null)foreach(string n in reg.GetValueNames().Where(Setting80)){
                var v=reg.GetValue(n);
                if(v is int||v is string||v is string[])snap.values.Add(new Saved80{name=n,number=v as int?,text=v as string,list=v as string[]});
            }
        }
        return snap;
    }
    internal static byte[] Protect80(Backup80 data){
        return ProtectedData.Protect(Encoding.UTF8.GetBytes(new JavaScriptSerializer{MaxJsonLength=BackupLimit140}.Serialize(data)),purpose80,DataProtectionScope.CurrentUser);
    }
    internal static Backup80 Unseal80(byte[] bytes){
        if(bytes.Length>BackupLimit140)throw new InvalidDataException();
        string s=Encoding.UTF8.GetString(ProtectedData.Unprotect(bytes,purpose80,DataProtectionScope.CurrentUser));
        var data=new JavaScriptSerializer{MaxJsonLength=BackupLimit140,RecursionLimit=16}.Deserialize<Backup80>(s);
        if(data==null||Decode60(data.desktop)==null||data.values==null||data.values.Count>100||
            data.values.Any(x=>x==null||!Setting80(x.name)||((x.number.HasValue?1:0)+(x.text==null?0:1)+(x.list==null?0:1))!=1||
                x.list!=null&&x.list.Any(v=>v==null))||data.values.Select(x=>x.name).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=data.values.Count)
            throw new InvalidDataException();
        Validate119(data);
        return data;
    }
    static string Snapshot80(){
        return StoreSnapshot125(Capture80());
    }
    static string StoreSnapshot125(Backup80 snapshot){
        var bytes=Protect80(snapshot);Unseal80(bytes);
        CheckPath119(Vault80);
        Directory.CreateDirectory(Vault80);
        string file=Path.Combine(Vault80,"Luma-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff",System.Globalization.CultureInfo.InvariantCulture)+"-"+Guid.NewGuid().ToString("N").Substring(0,5)+".luma");
        string tmp=Path.Combine(Vault80,Guid.NewGuid().ToString("N")+".tmp");
        try{
            using(var s=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){s.Write(bytes,0,bytes.Length);s.Flush(true);}
            Unseal80(File.ReadAllBytes(tmp));
            File.Move(tmp,file);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
        return file;
    }
    static Backup80 ReadBackup80(string name){
        if(!System.Text.RegularExpressions.Regex.IsMatch(name??"",@"\ALuma-\d{8}-\d{6}-\d{3}-[a-f0-9]{5}\.luma\z"))throw new InvalidDataException();
        var info=new FileInfo(Path.Combine(Vault80,name));
        CheckPath119(info.FullName);
        if(!info.Exists||info.Length>BackupLimit140||(info.Attributes&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException();
        return Unseal80(File.ReadAllBytes(info.FullName));
    }
    static void Apply80(Backup80 snapshot){
        CheckPath119(Local60);
        using(var reg=Registry.CurrentUser.CreateSubKey(key)){
            if(snapshot.panorama.HasValue)reg.SetValue("Panorama120",snapshot.panorama.Value);
            foreach(var item in snapshot.values){
                if(!Setting80(item.name))throw new InvalidDataException();
                if(item.number.HasValue)reg.SetValue(item.name,item.number.Value);
                else if(item.list!=null)reg.SetValue(item.name,item.list,RegistryValueKind.MultiString);
                else reg.SetValue(item.name,item.text);
            }
            foreach(var n in reg.GetValueNames().Where(Setting80))if((snapshot.version>=3||n!="Night145")&&!snapshot.values.Any(item=>item.name==n))reg.DeleteValue(n,false);
        }
        var layout=Decode60(snapshot.desktop);
        layout.revision=LocalDeck60(Local60).revision+1;
        Atomic60(Local60,Json4(layout));
    }
    static string Pending80 {get{return Path.Combine(Vault80,"restaurar.txt");}}
    // Restore only captured files. A v1 backup never resets newer audio or
    // game rules. On rollback remove a newly created file only if unchanged.
    static void Profiles119(string root,Backup80 target,Backup80 undo){
        Validate119(target);
        ConsoleFiles140(root,target,undo);
#if LUMA_PARITY
        RestoreLibrary181(root,target,undo);
#endif
        foreach(bool audio in new[]{true,false}){
            string path=ProfilePath119(root,audio);
            string value=audio?target.audio:target.games;
            string applied=undo==null?null:audio?undo.audio:undo.games;
            if(undo==null?value==null:applied==null)continue;
            string current=ReadText119(path,audio?1048576:1500000);
            if(current==value)continue;
            if(undo!=null&&current!=applied)throw new IOException("El perfil cambió durante la restauración.");
            if(value==null)File.Delete(path);
            else Atomic60(path,value);
            if(ReadText119(path,audio?1048576:1500000)!=value)throw new IOException();
        }
    }
    static void Recover119(string root,string journal,Func<string,Backup80> read,Action<Backup80> apply){
        string[] ids=(ReadText119(journal,256)??"").Split('\n');
        if(ids.Length!=2)throw new InvalidDataException();
        var before=read(ids[0]);
        var attempted=read(ids[1]);
        if(before.version<2)throw new InvalidDataException();
        Profiles119(root,before,attempted);
        apply(before);
        File.Delete(journal);
    }
    static void Restore119(string root,string journal,string before,string name,Func<string,Backup80> read,Action<Backup80> apply){
        var snapshot=read(name);
        if(read(before).version<2)throw new InvalidDataException();
        CheckPath119(journal);
        if(File.Exists(journal))throw new IOException();
        Atomic60(journal,before+"\n"+name);
        try{
            Profiles119(root,snapshot,null);
            apply(snapshot);
            File.Delete(journal);
        }catch{
            Recover119(root,journal,read,apply);
            throw;
        }
    }
    static string RestorePending80(){
        string journal=Path.Combine(Vault80,"revertir119.txt");
        try{
            if((File.Exists(journal)||File.Exists(Pending80))&&DeckRunning140())
                return "Cierra la biblioteca y reinicia Luma para completar la recuperación de perfiles.";
            if(File.Exists(journal)){
                Recover119(PadFolder61,journal,ReadBackup80,Apply80);
                return "Se revirtieron los cambios de una restauración interrumpida. Revisa Mantenimiento.";
            }
            if(!File.Exists(Pending80))return null;
            string name=ReadText119(Pending80,128);
            var data=ReadBackup80(name);
            var original=new Originals140(Vault80);
            original.Prepare(PadFolder61,Local60,data);
            try{
                if(DeckRunning140())return "Cierra la biblioteca antes de recuperar la copia.";
                original.Archive();
                string before=Path.GetFileName(StoreSnapshot125(Capture80(data.panorama.HasValue?original:null)));
                File.Delete(Pending80);
                Restore119(PadFolder61,journal,before,name,ReadBackup80,Apply80);
            }catch{original.Undo();throw;}
            if(original.Saved)return "Copia recuperada. Conservamos los originales dañados en Copias\\"+Path.GetFileName(original.Folder)+".";
            return data.version==1?"Copia anterior recuperada. Se mantuvieron tus perfiles de audio y juego.":
                "Se recuperaron el Deck y los perfiles incluidos en la copia. Tus teléfonos siguen vinculados.";
        }catch{return File.Exists(journal)?"Recuperación pendiente. Revisa los permisos de Luma y reinicia la aplicación.":
            "No se completó la restauración. Revisa tus copias en Mantenimiento.";}
    }
}
