using System;
using System.IO;
using System.Linq;
using System.Management.Automation;
using System.Management.Automation.Runspaces;
using System.Threading;
using Entry181=NativeLibrary159.Entry;

internal static partial class ClassicRemote {
    static void Check181(bool ok,string label){
        if(!ok)throw new InvalidOperationException("FAIL "+label);
        Console.WriteLine("PASS stream panel "+label);
    }
    static void Deny181(Action action,string label){
        bool rejected=false;
        try{action();}catch{rejected=true;}
        Check181(rejected,label);
    }
    public sealed class PanelList181 {
        public string stamp{get;set;}
        public Card181[] games{get;set;}
    }
    public sealed class Card181 {
        public string id{get;set;}
        public bool picked{get;set;}
        public bool shared{get;set;}
        public bool missing{get;set;}
    }
    [STAThread] static int Main(string[] args){
        try{
            string root=AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
            if(!NativeLibrary159.LocalFolder(root)||!Path.GetFileName(root).StartsWith("stream-panel-")||args.Length!=1)
                throw new InvalidDataException();
            string path=Path.Combine(root,"apps.json");
            string exe=Path.Combine(root,"Luma.exe");
            Guid libraryId=Guid.NewGuid();
            string desktop="{\"name\":\"Desktop\",\"cmd\":\"\", \"uuid\":\""+Guid.NewGuid()+"\"}";
            string library=Json().Serialize(new {name=Title("Biblioteca",libraryId),uuid=libraryId.ToString("D"),
                detached=new[]{BinaryCommand(exe)+" --biblioteca-luma"}});
            string meta="{\"preserve\":3.2000, \"env\":{\"label\":\"custom\\\"[{}]\"}, \"apps\":[";
            string original="\uFEFF"+meta+desktop+", "+library+"],\"other\": [1,2]}";
            File.WriteAllBytes(path,Encoding181.GetBytes(original));
            var a=new Entry181("steam_12","El árbol","Steam","","",()=>"");
            var b=new Entry181("gog_15","Faro","GOG","","",()=>"");
            var local=new Entry181("hidden","Otro","Local","","",()=>"");
            var unavailable=new Entry181("steam_23","Pendiente","Steam","","",null);
            var client=new Entry181("cloud","Remoto","Moonlight","","",()=>"");
            var shelf=new[]{a,b,unavailable,client,local};
            int changes=0;
            Func<string,string,string[],string> call=(p,s,ids)=>{
                if(p!=path)throw new InvalidDataException();
                if(ids!=null)changes++;
                return PublishPanel181(shelf,path,exe,s,ids);
            };
            Func<PanelList181> inspect=()=>Json().Deserialize<PanelList181>(call(path,"",null));
            var initial=inspect();
            Check181(initial.games.Length==2&&initial.games.All(g=>!g.shared&&!g.picked)&&
                Encoding181.GetString(File.ReadAllBytes(path))==original,"only installed games and no automatic publication");
            var session=InitialSessionState.CreateDefault();
            session.ExecutionPolicy=Microsoft.PowerShell.ExecutionPolicy.RemoteSigned;
            using(var run=RunspaceFactory.CreateRunspace(session)){
                run.ThreadOptions=PSThreadOptions.UseCurrentThread;
                run.ApartmentState=ApartmentState.STA;
                run.Open();
                run.SessionStateProxy.SetVariable("LumaNativeStream181",true);
                run.SessionStateProxy.SetVariable("LumaStreamPanel181",call);
                run.SessionStateProxy.SetVariable("source181",args[0]);
                run.SessionStateProxy.SetVariable("file181",path);
                using(var ps=PowerShell.Create()){
                    ps.Runspace=run;
                    ps.AddScript(@"
$ErrorActionPreference='Stop'
. (Join-Path $source181 'Stream110.ps1') -Action Verify
. (Join-Path $source181 'Stream110Panel.ps1')
function Get-StreamServer110 { [pscustomobject]@{name='Fixture';port=47989;file=$file181;custom=$false;active=$true} }
$LumaShelf=$null
$r=Show-StreamPanel110 desktop -Probe
if(!$r.Ready -or $r.Rows -ne 2){throw ('Failed desktop probe '+$r.Message)}
");
                    ps.Invoke();
                    if(ps.HadErrors)throw new InvalidOperationException(String.Join(" ",ps.Streams.Error));
                }
            }
            Check181(changes==0,"native embedded panel without legacy files or publication");
            Deny181(()=>call(path,initial.stamp,new[]{client.guid}),"no recursive streams");
            Deny181(()=>call(path,initial.stamp,new[]{local.guid}),"no local command");
            Deny181(()=>call(path,initial.stamp,new[]{a.guid,a.guid}),"duplicate refused");
            Deny181(()=>call(path,initial.stamp,new[]{a.guid+" --extra"}),"only canonical IDs");
            File.AppendAllText(path," ");
            Deny181(()=>call(path,initial.stamp,new[]{a.guid}),"concurrent edit refused");
            var before=inspect();
            call(path,before.stamp,new[]{a.guid,b.guid});
            var shared=inspect();
            Check181(shared.games.All(g=>g.picked&&g.shared)&&Published181(Guid.Parse(a.guid),exe,path)&&
                Published181(Guid.Parse(b.guid),exe,path)&&!Published181(libraryId,exe,path),"two confirmed grants and no library-as-game");
            var text=Encoding181.GetString(File.ReadAllBytes(path));
            Check181(text.StartsWith("\ufeff"+meta,StringComparison.Ordinal)&&text.Contains(library)&&text.Contains(desktop)&&
                text.EndsWith("],\"other\": [1,2]} ",StringComparison.Ordinal)&&text.Contains("--stream-game "+a.guid),
                "exact metadata, independent library and GUID only launch");
            Check181(Directory.GetFiles(root,"apps.json.luma-*.bak").Length==1,"host backup");
            shelf=new Entry181[0];
            Deny181(()=>inspect(),"incomplete shelf cannot clear the server");
            shelf=new[]{b};
            Deny181(()=>call(path,shared.stamp,new[]{b.guid}),"library changed after review");
            var refresh=inspect();
            Check181(refresh.games.Count(row=>row.shared&&!row.picked&&row.missing)==1,"uninstalled game shown for explicit removal");
            Deny181(()=>call(path,refresh.stamp,new[]{a.guid}),"no grant for a missing game");
            call(path,refresh.stamp,new[]{b.guid});
            Check181(!Published181(Guid.Parse(a.guid),exe,path)&&Published181(Guid.Parse(b.guid),exe,path),"selective revocation");
            call(path,inspect().stamp,new string[0]);
            Check181(!Published181(Guid.Parse(b.guid),exe,path)&&Load<HostList>(path,MaxCatalog).apps.Length==2,
                "unpublish all games preserves library and desktop");
            File.WriteAllText(path,"{\"apps\":[],\"apps\":[]}");
            Deny181(()=>inspect(),"duplicate key refused");
            File.WriteAllText(path,"{\"apps\":[],\"current_app\":\"busy\"}");
            Deny181(()=>inspect(),"active stream refused");
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
