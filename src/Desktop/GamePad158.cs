using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

partial class Luz {
    // The executable is for the controller bridge. The title key is the game's
    // stable Playnite identity, so two ROMs sharing a process never share edits.
    const string TitlePrefix158="@pn158-";
    sealed class PadScope158 {
        internal string key="",label="",exe="",parent="";
        internal GameData156 data;
    }
    PadScope158 editingPad158;
    static string TitleKey158(GameData156 game){
        Guid id;
#if LUMA_PARITY
        return game!=null&&Guid.TryParseExact(game.ProfileId161,"D",out id)&&id!=Guid.Empty?
#else
        return game!=null&&Guid.TryParseExact(game.id,"D",out id)&&id!=Guid.Empty?
#endif
            TitlePrefix158+id.ToString("N"):"";
    }
    static bool IsTitle158(string key){
        return key!=null&&key.StartsWith(TitlePrefix158,StringComparison.Ordinal)&&key.Length==TitlePrefix158.Length+32;
    }
    static bool SharedEngine158(string file){
        string name=PadName61(file).ToLowerInvariant();
#if LUMA_PARITY
        if(name=="moonlight")return true;
#endif
        return GameExit155.Emulator(file)||new[]{"eden","ryujinx","yuzu","suyu","retroarch","pcsx2","pcsx2-qt",
            "rpcs3","shadps4","dolphin","dolphin-emu","citra","citra-qt","lime3ds","azahar","melonds","mgba",
            "ppssppwindows64","mame","project64","xenia","duckstation-qt-x64-release","cemu"}.Contains(name);
    }
    PadScope158 PadContext158(GameData156 data,string file,bool verified){
        string id=TitleKey158(data),exe=PadFile61(file);
        if(id!=""&&!String.IsNullOrWhiteSpace(data.title)){
            string label=Name115(data.title);
            return new PadScope158{key=id,label=label,exe=exe,parent=exe==""?"":ProfileKey68(file),data=data};
        }
        if(!verified||exe==""||SharedEngine158(file)||PathId68(file)=="")return null;
        return new PadScope158{key=PathId68(file),label=exe,exe=exe,parent=exe};
    }
    string PadLabel158(string key){
        if(String.IsNullOrEmpty(key))return "";
        var edit=editingPad158;
        if(edit!=null&&key==edit.key)return edit.label;
        string name;
        if(IsTitle158(key)&&Prefs62.titles158.TryGetValue(key,out name)&&!String.IsNullOrWhiteSpace(name))return Name115(name);
        return "";
    }
    string Reference158(string key){
        var edit=editingPad158;
        if(edit==null||key!=edit.key)return key;
        if(IsTitle158(key)?Prefs62.titles158.ContainsKey(key):Prefs62.names68.ContainsKey(key))return key;
        return edit.parent;
    }
    // Opening the menu is a preview. Bind only upon the first successful edit,
    // including the case where that edit is a slider or calibration, not a preset.
    void ClaimPad158(string key){
        var scope=editingPad158;
        if(scope==null||scope.key!=key)return;
        string from=Reference158(key);
        var p=Prefs62;
        if(from!=key&&!String.IsNullOrEmpty(from)){
            MigrateValues68(p.maps,from,key,x=>x);
            MigrateValues68(p.outputs,from,key,x=>x);
            MigrateValues68(p.identities,from,key,x=>x);
            MigrateValues68(p.tuning,from,key,x=>x==null?null:x.Copy());
            MigrateValues68(p.calibration,from,key,x=>x);
            if(!p.maps.ContainsKey(Key62("",key))&&PadSelect61(PadRead61(from)))p.maps[Key62("",key)]=PadRead61(from);
            if(Id62!=""&&PadVirtual61(from)&&!p.outputs.ContainsKey(Key62(Id62,key)))p.outputs[Key62(Id62,key)]=true;
        }
        if(IsTitle158(key))p.titles158[key]=scope.label;
        if(scope.exe!="")p.names68[key]=scope.exe;
        // A manual change for this session supersedes a temporary widget override.
        padTemporary61=loadout62="";
    }
    static string ImageFile158(IntPtr handle){
        try{
            int pid;
            if(handle==IntPtr.Zero||GetWindowThreadProcessId(handle,out pid)==0||pid<=0)return "";
            using(var proc=Process.GetProcessById(pid))return proc.MainModule.FileName;
        }catch{return "";}
    }
    string ActivePadKey158(string legacy,GameData156 game){
        var id=TitleKey158(game);
        if(id!=""&&Prefs62.titles158.ContainsKey(id))return id;
        // A profile for a prior game must never leak into a different title
        // that just started in the same emulator.
        return IsTitle158(legacy)&&id!=""&&id!=legacy?"":legacy;
    }
    string ForegroundPad158(string legacy){
        if(Prefs62.titles158.Count==0)return legacy;
        var window=ProfileWindow154(GetForegroundWindow());
        if(wide154!=null&&wide154.Alive)window=wide154.previous;
        if(window==IntPtr.Zero)return legacy;
        return ActivePadKey158(legacy,ReadGame158(window));
    }
    string ResolveMode158(string profile){
        if(padTemporary61!="")return padTemporary61;
        var mode=Layout62(profile);
        if(loadout62==""&&smartPad115!=""&&(!IsTitle158(profile)||mode==""))return smartPad115;
        return mode==""?Layout62(""):mode;
    }
    void OpenGamePad158(GameData156 supplied,IntPtr window,bool required=true){
        var origin=wide154;
        if(origin==null||origin.previous!=window||!origin.Alive){if(required)ExplainPad158();else OpenPadPage158(null);return;}
#if LUMA_PARITY
        var data=ReadGame158(window);
#else
        var data=ReadGame158(window)??supplied;
#endif
        string path=ImageFile158(window);
        var scope=PadContext158(data,path,origin.game!=null&&origin.game.Available);
        if(scope==null&&(required||origin.game!=null||supplied!=null||SharedEngine158(path))){
            ExplainPad158();return;
        }
        OpenPadPage158(scope);
    }
    async void ExplainPad158(){
        if(!Require110("controllers")||!Start57(9))return;
        using(var page=new Form{ClientSize=new Size(884,540),Text="Perfil de juego",BackColor=Studio117.Base}){
            page.Paint+=(s,e)=>{
                Studio117.Heading(e.Graphics,0xe7fc,"Perfil del mando",260,484);
                Studio117.Badge(e.Graphics,0xe946,407,115,70,Studio117.Sea);
                Studio117.Text(e.Graphics,"Falta identificar el juego",new Rectangle(70,211,744,47),26,Studio117.Paper,true,true);
#if LUMA_PARITY
                Studio117.Text(e.Graphics,"Vuelve a la partida y abre el menú otra vez. Si usas un emulador, inicia el título desde Luma para guardar un perfil independiente.",new Rectangle(119,268,646,84),17,Studio117.Dim,false,true,true);
#else
                Studio117.Text(e.Graphics,"Vuelve a la partida y abre el menú otra vez. Si usas un emulador, inicia el título desde Playnite para guardar un perfil independiente.",new Rectangle(119,268,646,84),17,Studio117.Dim,false,true,true);
#endif
            };
            new StudioButton117(page,"Volver",287,394,310,55,()=>Back57());
            await Page57(page,9);
        }
    }
    sealed partial class PadPage61 {
        string boundKey158;
        Bitmap thumbnail158;
        internal void Bind158(PadScope158 at){
            boundKey158=at.key;
            SetProfile(at.key);
            picker.AccessibleDescription="Se carga al iniciar "+at.label+". Pulsa para elegir otro perfil.";
            int mode=Math.Max(0,Array.IndexOf(codes,Effective));
            picker.TabIndex=presets.Length+20;presets[mode].TabIndex=0;
            ActiveControl=presets[mode];
            if(at.data!=null&&(at.data.cover!=""||at.data.SteamArt158))ReadThumb158(at.data);
        }
        async void ReadThumb158(GameData156 data){
            try{
                var bmp=await Task.Run(()=>data.Artwork());
                if(IsDisposed||Disposing){if(bmp!=null)bmp.Dispose();return;}
                thumbnail158=bmp;picker.Invalidate();
            }catch(Exception){/* A missing cover never blocks the profile. */}
        }
        bool Context158{get{return !General&&boundKey158==game;}}
        void DrawProfile158(Graphics g,bool hot){
            var live=Context158;
            Tile(g,0,0,363,61,14,hot?0x292943:live?0x112d35:0x1b1e30,hot?0xa897f8:live?0x338683:0x393d57);
            if(live&&thumbnail158!=null){
                var state=g.Save();
                using(var shape=Round(9,5,40,51,7))g.SetClip(shape,CombineMode.Intersect);
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                float scale=Math.Max(40f/thumbnail158.Width,51f/thumbnail158.Height);
                float w=thumbnail158.Width*scale,h=thumbnail158.Height*scale;
                g.DrawImage(thumbnail158,29-w*.5f,30.5f-h*.5f,w,h);g.Restore(state);
            }else Glyph(g,General?0xe77b:0xe7fc,12,12,36,36,20,live?sea:purple);
            Copy(g,General?"PERFIL":live?"EN PARTIDA   /   PERFIL AUTOMÁTICO":"PERFIL DE JUEGO",57,4,262,18,11,live?sea:purple);
            Copy(g,DisplayKey(game),57,22,264,35,16,text);
            Glyph(g,0xe70d,326,13,28,34,15,sub);
        }
    }
}
