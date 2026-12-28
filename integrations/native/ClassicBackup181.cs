#if LUMA_PARITY
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

partial class Luz {
    // Fixed slots prevent restore targets from coming from an archive.
    // Do not copy pairing data, tokens, images, store caches or saved games.
    const int Slots181=17;
    static string LibraryPath181(string root,int slot){
        if(slot<0||slot>=Slots181)throw new InvalidDataException();
        if(String.Equals(root,PadFolder61,StringComparison.OrdinalIgnoreCase))
            root=AppDomain.CurrentDomain.BaseDirectory;
        return Path.Combine(root,"Preview",slot==0?"players.json":
            slot<=8?"player-"+slot+".json":"collections-"+(slot-8)+".json");
    }
    static int Limit181(int slot){return slot==0?4096:slot<=8?1048576:900000;}
    static void ValidateSlot181(int slot,string value){
        if(value==null)return;
        if(Encoding.UTF8.GetByteCount(value)>Limit181(slot))throw new InvalidDataException();
        try{
            var reader=new JavaScriptSerializer{RecursionLimit=16};
            if(slot==0){
                RequireFields119(value,"seat","favoritesFirst","localOnly","avatars");
                var prefs=reader.Deserialize<ClassicHost.Options>(value);
                if(prefs==null||!prefs.Valid())throw new InvalidDataException();
            }else if(slot<=8){
                RequireFields119(value,"favorites","recent","history","last160","played160");
                NativeOrder159.Decode181(value);
            }else{
                RequireFields119(value,"version","seat","progress","modes");
                var marks=reader.Deserialize<ClassicHost.SmartProfile>(value);
                if(marks==null||!marks.Accept(slot-9))throw new InvalidDataException();
            }
        }catch(ArgumentException e){throw new InvalidDataException("Perfil no válido.",e);}
    }
    static void ValidateLibrary181(Backup80 snap){
        if(snap.library181==null)return;
        if(snap.version!=3||snap.library181.Length!=Slots181)throw new InvalidDataException();
        for(int i=0;i<Slots181;i++)ValidateSlot181(i,snap.library181[i]);
    }
    static void CaptureLibrary181(string root,Backup80 snap){
        var data=new string[Slots181];
        for(int i=0;i<Slots181;i++)data[i]=ReadText119(LibraryPath181(root,i),Limit181(i));
        if(!data.Any(x=>x!=null))return;
        snap.library181=data;
        ValidateLibrary181(snap);
    }
    static void RestoreLibrary181(string root,Backup80 target,Backup80 undo){
        if((undo??target).library181==null)return;
        ValidateLibrary181(target);
        if(undo!=null)ValidateLibrary181(undo);
        // Preflight all rollback targets first. A late conflict must not
        // remove unrelated progress from the preceding player slots.
        if(undo!=null){
            for(int slot=0;slot<Slots181;slot++){
                string after=undo.library181[slot];
                if(after==null)continue;
                string before=target.library181==null?null:target.library181[slot];
                string actual=ReadText119(LibraryPath181(root,slot),Limit181(slot));
                if(actual!=before&&actual!=after)throw new IOException("El jugador cambió después de la copia.");
            }
        }
        // Write preferences last, after all of the referenced seats. Recheck
        // each file in case another process modified it since the preflight.
        for(int n=1;n<=Slots181;n++){
            int i=n%Slots181;
            string value=target.library181==null?null:target.library181[i];
            string attempted=undo==null?null:undo.library181[i];
            if((undo==null?value:attempted)==null)continue;
            string path=LibraryPath181(root,i);
            string current=ReadText119(path,Limit181(i));
            if(current==value)continue;
            if(undo!=null&&current!=attempted)throw new IOException("El jugador cambió después de la copia.");
            if(value==null)File.Delete(path);else Atomic60(path,value);
            if(ReadText119(path,Limit181(i))!=value)throw new IOException("No se confirmó la escritura del perfil.");
        }
    }
    internal static void TestBackups181(string root,Action<bool,string> check){
        if(Directory.Exists(root)||String.Equals(root,PadFolder61,StringComparison.OrdinalIgnoreCase))throw new IOException();
        var json=new JavaScriptSerializer();
        var empty=new Backup80{version=3};
        var restore=new Backup80{version=3,library181=new string[Slots181]};
        restore.library181[0]=json.Serialize(new ClassicHost.Options{seat=7});
        for(int n=1;n<=8;n++){
            var player=new NativeOrder159();
            player.Star("steam_"+n);player.Push("gog_"+n);player.played160["steam_"+n]=n*30;
            restore.library181[n]=json.Serialize(player);
            var list=new ClassicHost.SmartProfile{seat=n-1};
            list.progress["gog_"+n]=2;
            restore.library181[n+8]=list.Export(n-1);
        }
        RestoreLibrary181(root,restore,null);
        var copy=new Backup80{version=3};
        CaptureLibrary181(root,copy);
        check(copy.library181.SequenceEqual(restore.library181),"backup of preferences, eight histories and eight collections");
        RestoreLibrary181(root,empty,null);
        check(File.Exists(LibraryPath181(root,8)),"older backups do not reset native seats");
        copy.library181[9]=copy.library181[10];
        bool refused=false;
        try{RestoreLibrary181(root,copy,null);}catch(InvalidDataException){refused=true;}
        check(refused,"refuse collections from a different seat");
        var path=LibraryPath181(root,1);
        Atomic60(path,restore.library181[2]);refused=false;
        try{RestoreLibrary181(root,empty,restore);}catch(IOException){refused=true;}
        check(refused&&File.ReadAllText(path)==restore.library181[2],"preserve concurrent edits on rollback");
        Atomic60(path,restore.library181[1]);
        string last=LibraryPath181(root,Slots181-1);
        Atomic60(last,restore.library181[9]);refused=false;
        try{RestoreLibrary181(root,empty,restore);}catch(IOException){refused=true;}
        check(refused&&File.ReadAllText(path)==restore.library181[1]&&File.ReadAllText(last)==restore.library181[9],
            "late collection conflict preserves the first player");
        Atomic60(last,restore.library181[Slots181-1]);
        RestoreLibrary181(root,empty,restore);
        check(!Directory.EnumerateFiles(Path.GetDirectoryName(path)).Any(),"return to uninitialized native library");
        // Exercise actual .NET Framework writes in a deeper installation.
        string parent=Path.GetDirectoryName(path);
        if(parent.Length<=234){
            string deep=Path.Combine(parent,new string('d',235-parent.Length));
            string leaf=Path.Combine(deep,"collections-8.json");
            Atomic60(leaf,"initial");Smart115.Atomic(leaf,"replaced");
            check(File.ReadAllText(leaf)=="replaced"&&Directory.GetFiles(deep).Length==1,
                "short sibling for create and replace near Windows path limit");
        }
        Console.WriteLine("PASS 181 native player backups: 17 files, version compatibility, validation, conflict and rollback");
    }
}
#endif
