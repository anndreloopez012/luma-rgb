using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Globalization;

partial class Luz {
    async void OpenStorage125(){
        if(!Start57(135))return;
        using(var page=new StoragePage125(()=>Storage125.Scan(Acquire102(true)))){
            if(standalone57)page.ShowDialog(this);else await Page57(page,135);
            if(page.link&&!IsDisposed&&!Disposing)RunModule110("Saves110",page.chosen);
        }
    }

    // Inventory only. Never traverse a library recursively or move store-owned
    // files behind the client's back. Unknown sizes stay unknown.
    sealed class Storage125 {
        internal sealed class Disk {
            internal string drive,label;
            internal long total,free;
            internal bool removable;
        }
        internal sealed class Game {
            internal string id,name,store,drive,steam;
            internal long bytes;
            internal bool repeated;
            internal string Action {
                get {
                    if(store=="Steam"&&Regex.IsMatch(steam??"",@"\A[1-9][0-9]{0,9}\z"))
                        return "steam://gameproperties/"+steam;
                    if(store=="Xbox")return "ms-settings:appsfeatures";
                    return "";
                }
            }
            internal string Detail {
                get {
                    if(store=="Steam"&&Action!="")return "Para trasladarlo, elige Archivos instalados → Mover carpeta en Steam.";
                    if(store=="Xbox")return "Busca el título en Windows y elige Mover si está disponible.";
                    if(store=="Epic"||store=="GOG")return "Gestiona el traslado desde tu tienda. Conserva las partidas antes de reinstalar.";
                    return "Gestiona su ubicación con el programa que instaló el juego.";
                }
            }
        }
        internal List<Disk> disks=new List<Disk>();
        internal List<Game> games=new List<Game>(),saves=new List<Game>();
        internal bool partial,invalid;
        internal static long Planned(IEnumerable<Game> selected,string disk){
            return (long)Math.Min((decimal)Int64.MaxValue,selected.Where(g=>g.drive==disk&&g.bytes>0).Sum(g=>(decimal)g.bytes));
        }
        internal static string Bytes(long value){
            if(value<0)return "Sin dato";
            string[] units={"B","KiB","MiB","GiB","TiB","PiB","EiB"};
            int u=0;double n=value;
            while(n>=1024&&u<units.Length-1){n/=1024;u++;}
            return n.ToString(n>=100?"0":"0.#",CultureInfo.GetCultureInfo("es-GT"))+" "+units[u];
        }
        internal static string Short(string s,int length){
            s=s??"";
            if(s.Length<=length)return s;
            return s.Substring(0,length-(Char.IsHighSurrogate(s[length-2])?2:1)).TrimEnd()+"…";
        }
        internal void Match(){
            var matches=games.GroupBy(g=>Regex.Replace(g.name.ToUpperInvariant(),@"[®™\s]+"," ").Trim());
            foreach(var m in matches){
                bool repeat=m.Count()>1;
                foreach(var g in m)g.repeated=repeat;
            }
        }
        internal static Storage125 Scan(Shelf102 shelf){
            var data=new Storage125();
            foreach(var d in DriveInfo.GetDrives())try{
                if((d.DriveType==DriveType.Fixed||d.DriveType==DriveType.Removable)&&d.IsReady&&d.TotalSize>0)
                    data.disks.Add(new Disk{drive=d.Name.Substring(0,2),label=d.VolumeLabel,total=d.TotalSize,
                        free=d.AvailableFreeSpace,removable=d.DriveType==DriveType.Removable});
            }catch(IOException){data.partial=true;}catch(UnauthorizedAccessException){data.partial=true;}
            if(shelf==null||shelf.invalid)data.partial=true;
            var epic=Actividad145.EpicList();
            if(shelf!=null)foreach(var item in shelf.items){
                if(!item.installed||item.downloading||item.source=="Moonlight"||
                    (item.game==null&&item.source!="Epic"&&item.source!="Steam"))continue;
                var game=new Game{name=item.name,store=item.source,drive=item.game==null?"":item.game.drive,
                    id=item.game==null?"":item.game.id,steam=item.game==null?"":item.game.storeId,bytes=item.size};
                if(item.manifest102!=null)try{
                    var file=new FileInfo(item.manifest102);
                    if(file.Exists&&file.Length<2097152&&(file.Attributes&FileAttributes.ReparsePoint)==0){
                        game.steam=VdfId102(item.target);
                        string text=File.ReadAllText(file.FullName);
                        long bytes;
                        if(Vdf(text,"appid")==game.steam){
                            game.drive=file.FullName.Substring(0,2).ToUpperInvariant();
                            if(Int64.TryParse(Vdf(text,"SizeOnDisk"),out bytes)&&bytes>0)game.bytes=bytes;
                        }
                    }
                }catch(IOException){data.partial=true;}catch(UnauthorizedAccessException){data.partial=true;}
                if(game.store=="Epic")Actividad145.AddEpic(game,epic);
                data.games.Add(game);
            }
            Actividad145.Sizes(data,Path.Combine(AppDomain.CurrentDomain.BaseDirectory,@"Modules\EmuData\games.json"));
            data.Match();
            try{
                var file=new FileInfo(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,@"Modules\saves.json"));
                if(file.Exists){
                    if(file.Length>2097152||(file.Attributes&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException();
                    var config=new JavaScriptSerializer().Deserialize<SaveConfig>(File.ReadAllText(file.FullName));
#if LUMA_PARITY
                    var native=nativeShelf160;
                    var entries=native==null?new NativeLibrary159.Entry[0]:native.items.Values
                        .Where(e=>e.installed&&!e.downloading&&e.native160!=null).Select(e=>e.native160).ToArray();
                    var catalog=ClassicSaves.PanelRows(entries).ToDictionary(e=>e.id,StringComparer.OrdinalIgnoreCase);
#else
                    var catalog=ConsoleLibrary80.Read();
#endif
                    foreach(var link in config.games??new Link[0]){
                        Guid id;
                        if(!Guid.TryParseExact(link.id,"D",out id)||id==Guid.Empty)continue;
#if LUMA_PARITY
                        ClassicSaves.PanelGame item;
                        bool known=catalog.TryGetValue(link.id,out item)&&String.Equals(link.key,item.key,StringComparison.OrdinalIgnoreCase);
#else
                        ConsoleLibrary80.Entry item;
                        bool known=catalog.items.TryGetValue(ConsoleLibrary80.Key(link.id),out item);
#endif
                        data.saves.Add(new Game{id=link.id,name=known?item.name:"Vínculo "+link.id.Substring(0,8),store=known?item.source:"Partidas"});
                    }
                    data.saves=data.saves.OrderBy(g=>g.name).ToList();
                }
            }catch(Exception){data.invalid=true;}
            return data;
        }
        #pragma warning disable 0649
#if LUMA_PARITY
        public sealed class Link { public string id,key; }
#else
        public sealed class Link { public string id; }
#endif
        public sealed class SaveConfig { public Link[] games; }
        public sealed class Snapshot {
            public string token;
            public bool conflict,identical,running,restored;
            public Slot[] versions;
        }
        public sealed class Slot {
            public string kind,hash;
            public long ticks,bytes;
            public int count;
            public string Origin {get{return kind=="local"?"Este equipo":kind=="vault"?"Destino portátil":"Historial";}}
            public string Date {
                get { return new DateTime(ticks,DateTimeKind.Utc).ToLocalTime().ToString("dd MMM yyyy   HH:mm",CultureInfo.GetCultureInfo("es-GT")); }
            }
        }
        #pragma warning restore 0649
        internal static string Arguments(string file,string id,string token,string hash){
            Guid key;
            if(!Guid.TryParseExact(id,"D",out key)||key==Guid.Empty)throw new InvalidDataException();
            bool write=token!=null||hash!=null;
            if(write&&(!Regex.IsMatch(token??"",@"\A[a-fA-F0-9]{32}\z")||!Regex.IsMatch(hash??"",@"\A[a-fA-F0-9]{32}\z")))
                throw new InvalidDataException();
            return "-NoLogo -NoProfile -NonInteractive -WindowStyle Hidden -ExecutionPolicy RemoteSigned -File \""+file+"\" -Id "+key.ToString("D")+
                (write?" -Action Restore125 -Expected "+token+" -Version "+hash:" -Action Inspect125");
        }
        internal static Snapshot Read(string id,string token=null,string hash=null){
            var file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,@"Modules\Saves110.ps1");
            if(!File.Exists(file)||(File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException();
            string host=Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe");
            var start=new ProcessStartInfo(host,Arguments(file,id,token,hash)){
                UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,
                StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8
            };
            // A parent PowerShell 7 process can shadow Windows PowerShell 5.1 modules.
            start.EnvironmentVariables["PSModulePath"]=Path.Combine(Path.GetDirectoryName(host),"Modules");
            using(var proc=Process.Start(start)){
                var stdout=proc.StandardOutput.ReadToEndAsync();var stderr=proc.StandardError.ReadToEndAsync();
                // No timeout that might kill a writer with a slow USB device.
                proc.WaitForExit();
                string body=stdout.Result,reason=stderr.Result.Trim();
                if(proc.ExitCode!=0)throw new IOException(reason.Length==0?"Revisa la unidad y el módulo de partidas.":Short(reason,120));
                var result=new JavaScriptSerializer().Deserialize<Snapshot>(body);
                if(result==null||hash!=null&&!result.restored||hash==null&&(result.versions==null||String.IsNullOrEmpty(result.token)))
                    throw new InvalidDataException();
                return result;
            }
        }
    }


    sealed class StoragePage125:Form {
        readonly Func<Storage125> scan;
        readonly ToolTip tips=new ToolTip{AutoPopDelay=16000,InitialDelay=350};
        readonly Timer pad=new Timer{Interval=80};
        internal bool link;
        internal Guid chosen;
        Storage125 data;
        Storage125.Snapshot preview;
        Storage125.Slot selected;
        int drive,store,offset,index,left,version,archive,pressed=-1;
        bool backups,onlyHere,repeated,busy,writing;
        bool planning;
        readonly HashSet<Storage125.Game> plan=new HashSet<Storage125.Game>();
        string message="";
        readonly Color pink=C(0xffadbd),paper=Studio117.Paper,muted=Studio117.Dim,sea=Studio117.Sea,
            violet=Studio117.Violet,tile=Studio117.Tile,edge=Studio117.Border;
        internal StoragePage125(Func<Storage125> scan){
            this.scan=scan;
            Text="Almacenamiento";ClientSize=new Size(884,540);
            AutoScaleMode=AutoScaleMode.None;DoubleBuffered=true;
            BackColor=Studio117.Base;ForeColor=paper;ShowInTaskbar=false;
            Shown+=delegate{ReadAll();pad.Start();};
            pad.Tick+=delegate{
                if(!PagePad156(this)||(!ContainsFocus&&!LogicalPad156(this))){pressed=-1;return;}
                int now;
                try{now=PadInput60(false,TopLevelControl as Luz);}catch{pad.Stop();return;}
                int tap=now&~pressed;pressed=now;
                if((tap&8192)!=0){LeavePage();return;}
                if(busy||tap==0)return;
                if((tap&4096)!=0&&ActiveControl is Button){((Button)ActiveControl).PerformClick();return;}
                if((tap&768)!=0&&selected==null&&!backups){ChangePage((tap&256)!=0?-1:1);return;}
                if((tap&15)!=0)MoveFocus((tap&1)!=0?Keys.Up:(tap&2)!=0?Keys.Down:(tap&4)!=0?Keys.Left:Keys.Right);
            };
            FormClosing+=(o,e)=>{if(writing&&e.CloseReason==CloseReason.UserClosing)e.Cancel=true;};
        }
        protected override void Dispose(bool closing){
            if(closing){pad.Dispose();tips.Dispose();}
            base.Dispose(closing);
        }
        void LeavePage(){
            if(writing)return;
            if(selected!=null){selected=null;DrawPage("version");}
            else Close();
        }
        void MoveFocus(Keys key){
            var current=ActiveControl;
            var buttons=Controls.OfType<Button>().Where(b=>b.CanFocus&&b.Enabled);
            if(current==null){var start=buttons.FirstOrDefault();if(start!=null)start.Focus();return;}
            bool horizontal=key==Keys.Left||key==Keys.Right,forward=key==Keys.Down||key==Keys.Right;
            Func<Control,int> a=c=>horizontal?c.Left+c.Width/2:c.Top+c.Height/2;
            Func<Control,int> b0=c=>horizontal?c.Top+c.Height/2:c.Left+c.Width/2;
            var next=buttons.Where(c=>(a(c)-a(current))*(forward?1:-1)>0)
                .OrderBy(c=>Math.Abs(a(c)-a(current))+3*Math.Abs(b0(c)-b0(current))).FirstOrDefault();
            if(next!=null)next.Focus();
        }
        protected override bool ProcessCmdKey(ref Message msg,Keys k){
            if(k==Keys.Escape){LeavePage();return true;}
            if(k==Keys.Enter&&ActiveControl is Button){((Button)ActiveControl).PerformClick();return true;}
            if(k==Keys.Up||k==Keys.Down||k==Keys.Left||k==Keys.Right){MoveFocus(k);return true;}
            return base.ProcessCmdKey(ref msg,k);
        }
        async void ReadAll(){
            if(busy)return;
            busy=true;message="Consultando discos y biblioteca…";DrawPage();
            try{data=await Task.Run(scan);message="";}
            catch{message="No se pudieron actualizar los datos. Revisa las unidades y vuelve a intentarlo.";}
            if(IsDisposed||Disposing)return;
            busy=false;index=offset=drive=store=left=version=archive=0;preview=null;selected=null;
            onlyHere=repeated=planning=false;plan.Clear();
            DrawPage();
            if(backups&&data!=null&&data.saves.Count>0)Compare(false);
        }
        async void Compare(bool restore){
            if(busy||data==null||version>=data.saves.Count||restore&&selected==null)return;
            string id=data.saves[version].id;
            var snapshot=preview;var option=selected;
            busy=true;writing=restore;selected=null;preview=null;archive=0;
            message=restore?"Guardando ambas versiones. Mantén conectada la unidad…":"Comparando archivos. Mantén conectada la unidad…";
            DrawPage();
            bool done=false;
            try{
                if(restore){
                    await Task.Run(()=>Storage125.Read(id,snapshot.token,option.hash));
                    done=true;
                }
                preview=await Task.Run(()=>Storage125.Read(id));
                message=done?"Versión aplicada. Se conservaron las copias anteriores.":"";
            }catch(Exception ex){
                message=done?"Versión aplicada. Actualiza para volver a comprobarla.":
                    ex is IOException?ex.Message:"Revisa la unidad y actualiza el módulo de partidas.";
            }
            busy=false;writing=false;
            if(!IsDisposed&&!Disposing)DrawPage("save"+version);
        }
        void Switch(bool toSaves){
            if(busy||backups==toSaves)return;
            backups=toSaves;selected=null;message="";planning=false;plan.Clear();
            if(backups&&data!=null&&data.saves.Count>0)Compare(false);
            else DrawPage(backups?"links":"games");
        }
        void Link(){
            if(busy)return;
            link=true;
            if(data.saves.Count>0)Guid.TryParse(data.saves[version].id,out chosen);
            Close();
        }
        StudioButton117 Key(string key,string title,int x,int y,int w,int h,Action action,bool active=false){
            var b=new StudioButton117(this,title,x,y,w,h,action){Name=key,TabIndex=Controls.Count};
            if(active)b.BackColor=Studio117.Tint(tile,violet,32);
            if(x<290||backups&&y>=66||key=="transfer"){
                b.RenderContent=(g,hot)=>{
                    Backplate(g,b);
                    Studio117.Plate(g,b.ClientRectangle,Studio117.Tint(b.BackColor,violet,hot?19:1),b.BackColor,
                        hot?violet:Studio117.Tint(tile,paper,14),11);
                    TextAt(g,b.Text,7,3,w-14,h-6,title=="‹"||title=="›"?23:14,b.Enabled?paper:muted,true,true);
                };
            }
            return b;
        }
        void Backplate(Graphics g,Button b){
            var saved=g.Save();
            g.TranslateTransform(-b.Left,-b.Top);
            if(b.Left<290)Studio117.Plate(g,new Rectangle(4,66,275,466),Studio117.Tint(tile,violet,13),tile,edge,20);
            else if(backups)Studio117.Plate(g,new Rectangle(296,66,581,466),Studio117.Tint(tile,violet,9),tile,edge,20);
            else Studio117.Plate(g,new Rectangle(301,393,576,139),Studio117.Tint(tile,violet,13),tile,edge,17);
            g.Restore(saved);
        }
        void DrawPage(string focus="games"){
            if(IsDisposed)return;
            SuspendLayout();tips.RemoveAll();
            while(Controls.Count>0)Controls[0].Dispose();
            if(!busy&&selected==null){
                if(data!=null&&!backups&&Current!=null)Key("plan",planning?"Salir del plan":"Simular",269,8,133,43,()=>{
                    planning=!planning;plan.Clear();onlyHere=planning;store=0;repeated=false;Filter("plan");
                },planning);
                Key("games","Discos y juegos",410,8,164,43,()=>Switch(false),!backups);
                Key("backups","Partidas",582,8,130,43,()=>Switch(true),backups);
                Key("refresh","Actualizar",720,8,159,43,ReadAll);
            }
            if(data!=null&&!busy){if(backups)SaveButtons();else GameButtons();}
            if(busy)Key("wait",writing?"Guardando…":"Consultando…",695,8,184,42,()=>{});
            ResumeLayout();
            Control target=Controls[focus]??Controls.OfType<Button>().FirstOrDefault(b=>b.CanFocus);
            if(target!=null&&target.CanFocus)target.Focus();
            Invalidate();
        }
        Storage125.Disk Current {get{return data.disks.ElementAtOrDefault(drive);}}
        string[] Stores {get{return new[]{""}.Concat(data.games.Select(g=>g.store).Distinct().OrderBy(s=>s)).ToArray();}}
        Storage125.Game[] Games(){
            string source=Stores[store];
            return data.games.Where(g=>(!onlyHere||Current!=null&&g.drive==Current.drive)&&
               (!repeated||g.repeated)&&(source==""||g.store==source)).OrderBy(g=>repeated?g.name:"")
               .ThenByDescending(g=>g.bytes).ThenBy(g=>g.name).ToArray();
        }
        void ChangePage(int delta){
            var count=Games().Length;
            if(count==0)return;
            offset=Math.Max(0,Math.Min((count-1)/4*4,offset+delta*4));index=offset;
            DrawPage("game"+index);
        }
        void Filter(string at){
            index=offset=0;message="";DrawPage(at);
        }
        void StepDisk(int delta,string key){
            drive=(drive+delta+data.disks.Count)%data.disks.Count;
            plan.Clear();Filter(key);
        }
        void GameButtons(){
            if(Current!=null){
                Key("prevDisk","‹",19,82,48,40,()=>StepDisk(-1,"prevDisk")).Enabled=data.disks.Count>1;
                Key("nextDisk","›",217,82,48,40,()=>StepDisk(1,"nextDisk")).Enabled=data.disks.Count>1;
                if(planning)Key("resetPlan","Limpiar selección",22,358,240,42,()=>{plan.Clear();DrawPage("resetPlan");});
                else Key("local",onlyHere?"Solo "+Current.drive+"   ✓":"Filtrar por "+Current.drive,22,358,240,42,()=>{onlyHere=!onlyHere;Filter("local");},onlyHere);
            }
            string[] stores=Stores;
            var btn=Key("filter",store==0?"Todas las tiendas    ›":Storage125.Short(stores[store],17)+"    ›",301,67,248,43,()=>{store=(store+1)%stores.Length;Filter("filter");},store!=0);
            btn.Enabled=stores.Length>1;
            tips.SetToolTip(btn,"Pulsa para cambiar de tienda.");
            Key("matches",repeated?"Todos los títulos":"Posibles duplicados",558,67,193,43,()=>{repeated=!repeated;Filter("matches");},repeated);
            var rows=Games();
            Key("prev","‹",760,67,54,43,()=>ChangePage(-1)).Enabled=offset>=4;
            Key("next","›",823,67,54,43,()=>ChangePage(1)).Enabled=offset+4<rows.Length;
            for(int i=offset;i<Math.Min(rows.Length,offset+4);i++){
                int n=i;var game=rows[n];
                var row=Key("game"+n,game.name,301,147+(n-offset)*60,576,54,()=>{
                    index=n;message="";
                    if(planning&&game.bytes>0&&!plan.Add(game))plan.Remove(game);
                    DrawPage("game"+n);
                });
                row.AccessibleDescription=game.store+" "+game.drive+" "+Amount(game);
                tips.SetToolTip(row,game.name+" · "+row.AccessibleDescription);
                row.RenderContent=(g,hot)=>{
                    bool current=planning?plan.Contains(game):n==index;
                    Color accent=game.repeated?pink:current?sea:violet;
                    Card(g,row,accent,current,hot);
                    Studio117.Badge(g,planning?(current?0xe73e:game.bytes>0?0xe710:0xe946):game.repeated?0xe8c8:0xe7fc,11,9,36,accent,16);
                    TextAt(g,game.name,59,2,388,26,16,paper,true);
                    TextAt(g,Storage125.Short(game.store,35)+(game.drive!=""?"    ·    "+game.drive:"    ·    Disco sin identificar"),59,27,388,22,13,muted);
                    TextAt(g,Amount(game),449,1,116,52,15,game.bytes>0?accent:muted,true,true);
                };
            }
            var active=rows.ElementAtOrDefault(index);
            if(!planning&&active!=null&&active.Action!=""){
                Key("transfer",active.store=="Steam"?"Abrir propiedades de Steam":"Abrir aplicaciones de Windows",320,480,285,40,()=>{
                    try{using(var p=Process.Start(new ProcessStartInfo(active.Action){UseShellExecute=true})){}}
                    catch{message="Abre el gestor de almacenamiento de "+active.store+" para continuar.";Invalidate();}
                });
            }
        }
        static string Amount(Storage125.Game game){return game.bytes>0?Storage125.Bytes(game.bytes):"Sin tamaño";}
        void Card(Graphics g,Button button,Color accent,bool current,bool hot){
            if(backups)Backplate(g,button);
            Studio117.Plate(g,button.ClientRectangle,Studio117.Tint(tile,accent,current?22:hot?15:5),tile,
                hot?paper:current?accent:edge,13);
        }
        void SaveButtons(){
            if(selected!=null){
                Key("cancel","Cancelar",312,451,188,48,()=>LeavePage());
                Key("confirm","Confirmar y conservar ambas",511,451,340,48,()=>Compare(true),true);
                return;
            }
            if(data.saves.Count>5){
                Key("beforeSave","‹",21,403,67,39,()=>{left=Math.Max(0,left-5);DrawPage("save"+left);}).Enabled=left>0;
                Key("afterSave","›",196,403,67,39,()=>{left+=5;DrawPage("save"+left);}).Enabled=left+5<data.saves.Count;
            }
            Key("links","Vincular carpetas",21,466,242,46,Link);
            for(int i=left;i<Math.Min(left+5,data.saves.Count);i++){
                var item=data.saves[i];int n=i;
                var row=Key("save"+i,item.name,18,131+53*(i-left),247,49,()=>{version=n;Compare(false);});
                row.RenderContent=(g,hot)=>{
                    Card(g,row,violet,n==version,hot);
                    TextAt(g,item.name,10,2,226,23,15,paper,true);
                    TextAt(g,Storage125.Short(item.store,23),10,25,226,20,13,sea);
                };
                tips.SetToolTip(row,item.name);
            }
            if(preview==null)return;
            var items=preview.versions;
            for(int i=archive;i<Math.Min(archive+3,items.Length);i++){
                var slot=items[i];int n=i;
                bool available=!preview.running&&(!preview.identical||slot.kind=="archive");
                var row=Key(i==archive?"version":"version"+i,slot.Origin+" · "+slot.Date,311,193+(n-archive)*73,549,65,
                    ()=>{selected=slot;DrawPage("cancel");});
                row.Enabled=available;
                row.RenderContent=(g,hot)=>{
                    Color color=slot.kind=="local"?sea:slot.kind=="vault"?violet:pink;
                    Card(g,row,color,false,hot);
                    Studio117.Badge(g,slot.kind=="archive"?0xe81c:slot.kind=="local"?0xe7f4:0xe88e,10,12,40,color,17);
                    TextAt(g,slot.Origin,62,3,151,27,16,paper,true);
                    TextAt(g,slot.Date,62,30,194,29,14,muted);
                    TextAt(g,slot.bytes>=0?Storage125.Bytes(slot.bytes)+"   ·   "+slot.count+" arch.":"Verificar al elegir",254,4,167,26,14,color,true);
                    TextAt(g,"ID   "+slot.hash.Substring(0,8),254,31,151,26,13,muted);
                    TextAt(g,available?"Elegir    ›":preview.running?"En juego":"Actual",422,4,118,58,14,available?paper:muted,true,true);
                };
            }
            if(items.Length>3){
                Key("older","‹",310,462,67,41,()=>{archive=Math.Max(0,archive-3);DrawPage("version");}).Enabled=archive>0;
                Key("newer","›",792,462,67,41,()=>{archive+=3;DrawPage("version");}).Enabled=archive+3<items.Length;
            }
        }


        internal static void TextAt(Graphics g,string text,int x,int y,int w,int h,int size,Color color,bool bold=false,bool center=false,bool wrap=false){
            // Honor wide glyphs and surrogate pairs. Full titles remain available
            // through both the tooltip and the accessible name of each row.
            if(!String.IsNullOrEmpty(text)&&text.Length*size>w){
                var flags=TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|(wrap?TextFormatFlags.WordBreak:TextFormatFlags.SingleLine);
                using(var font=new Font(bold?"Segoe UI Semibold":"Segoe UI",12,GraphicsUnit.Pixel)){
                    Func<string,bool> fits=value=>{
                        var measured=TextRenderer.MeasureText(g,value,font,new Size(wrap?w:32767,32767),flags);
                        return measured.Width<=w&&measured.Height<=h;
                    };
                    if(!fits(text)){
                        int lo=2,hi=text.Length;
                        while(hi-lo>1){
                            int mid=(lo+hi)/2;
                            if(fits(Storage125.Short(text,mid)))lo=mid;else hi=mid;
                        }
                        text=Storage125.Short(text,lo);
                    }
                }
            }
            Studio117.Text(g,text,new Rectangle(x,y,w,h),size,color,bold,center,wrap);
        }
        void DiskGraphic(Graphics g,Storage125.Disk d){
            if(d==null){TextAt(g,"No hay unidades disponibles.",28,146,227,132,18,muted,true,true,true);return;}
            TextAt(g,d.drive+"   "+(String.IsNullOrWhiteSpace(d.label)?d.removable?"Extraíble":"Disco":d.label),70,80,144,44,17,paper,true,true,true);
            double ratio=Math.Max(0,Math.Min(1,d.free/(double)d.total));
            Color color=ratio<.1?pink:sea;
            var state=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var back=new Pen(Studio117.Tint(tile,paper,13),13))
            using(var paint=new LinearGradientBrush(new Point(49,171),new Point(224,262),violet,color))
            using(var pen=new Pen(paint,13){StartCap=LineCap.Round,EndCap=LineCap.Round}){
                var circle=new Rectangle(54,149,176,176);
                back.StartCap=back.EndCap=LineCap.Round;
                g.DrawArc(back,circle,136f,268f);
                if(ratio<1)g.DrawArc(pen,circle,136f,(float)((1-ratio)*268));
                using(var tick=new Pen(A(95,paper),1.2f)){
                    for(int n=0;n<=36;n++){
                        double theta=(136+268*n/36.0)*Math.PI/180.0;
                        double dx=Math.Cos(theta),dy=Math.Sin(theta);
                        int edgeRadius=n%3==0?70:74;
                        g.DrawLine(tick,(float)(142+edgeRadius*dx),(float)(237+edgeRadius*dy),(float)(142+78*dx),(float)(237+78*dy));
                    }
                }
            }
            g.Restore(state);
            TextAt(g,((1-ratio)*100).ToString("0")+" %",71,192,142,49,29,paper,true,true);
            TextAt(g,"ocupado",76,232,132,30,15,muted,false,true);
            TextAt(g,Storage125.Bytes(d.free)+" libres",14,303,256,30,19,color,true,true);
            TextAt(g,"de "+Storage125.Bytes(d.total),15,326,254,23,14,muted,false,true);
            var identified=data.games.Where(item=>item.drive==d.drive&&item.bytes>0).ToArray();
            decimal sum=identified.Sum(item=>(decimal)item.bytes);
            TextAt(g,"JUEGOS EN "+d.drive,21,414,238,24,12,violet,true,true);
            TextAt(g,identified.Length==0?"Tamaño sin informar":Storage125.Bytes((long)Math.Min((decimal)Int64.MaxValue,sum))+"   ·   "+identified.Length+(identified.Length==1?" título":" títulos"),19,441,242,38,16,paper,true,true,true);
            TextAt(g,data.partial?"Lectura parcial. Pulsa Actualizar.":"Unidad "+(drive+1)+" de "+data.disks.Count+"    ·    "+(d.removable?"Extraíble":"Fija"),15,489,253,26,13,muted,false,true);
        }
        void DrawGames(Graphics g){
            DiskGraphic(g,Current);
            var rows=Games();
            string count=rows.Length==1?"1 juego":rows.Length+" juegos";
            string order=repeated?"Nombres coincidentes. Pueden ser ediciones distintas.":"De mayor a menor tamaño";
            TextAt(g,count+"    ·    "+order,304,115,459,25,13,muted,true);
            if(rows.Length>4)TextAt(g,(offset/4+1)+"  /  "+((rows.Length+3)/4),761,115,115,24,14,sea,true,true);
            var game=rows.ElementAtOrDefault(index);
            if(game==null){
                Studio117.Badge(g,repeated?0xe8c8:0xe7fc,556,214,62,violet,25);
                TextAt(g,repeated?"Sin coincidencias":"Sin juegos en esta selección",324,291,529,54,23,paper,true,true);
                TextAt(g,data.games.Count==0?"Abre la biblioteca para detectar tus juegos instalados.":"Cambia de tienda, unidad o filtro para ver otros títulos.",330,351,511,73,16,muted,false,true,true);
                return;
            }
            Studio117.Plate(g,new Rectangle(301,393,576,139),Studio117.Tint(tile,violet,13),tile,edge,17);
            if(planning&&Current!=null){
                var amount=Storage125.Planned(plan,Current.drive);
                long after=Current.free+Math.Min(amount,Math.Max(0,Current.total-Current.free));
                TextAt(g,"SIMULACIÓN    ·    "+plan.Count+" en "+Current.drive+"    ·    "+Storage125.Bytes(amount),320,401,535,26,14,violet,true);
                TextAt(g,"Quedarían hasta "+Storage125.Bytes(after)+" libres",320,427,537,39,23,sea,true);
                TextAt(g,"Marca juegos con tamaño conocido para estimar el espacio que liberarías al moverlos. Nada se mueve ni se elimina.",320,467,531,54,15,muted,false,false,true);
                return;
            }
            string drives=String.Join("   ·   ",data.disks.Where(d=>game.drive!=d.drive&&game.bytes>0&&game.bytes<=d.free).Select(d=>d.drive));
            string fit=game.bytes==0?"La tienda no indicó cuánto espacio necesita este título.":game.drive==""?
                "Compara el tamaño con el espacio libre en cada unidad.":drives==""?"No se detectó otra unidad con espacio suficiente.":"Con espacio estimado    "+drives;
            TextAt(g,Storage125.Short(fit,64),319,401,530,28,15,sea,true);
            TextAt(g,message!=""?message:game.Detail,320,430,539,44,14,muted,false,false,true);
            if(game.Action=="")TextAt(g,"Luma no elimina ni mueve archivos de la tienda.",320,483,529,35,14,violet,true);
            else TextAt(g,"Confirma el traslado en el gestor.",613,476,250,46,14,muted,false,true,true);
        }
        void DrawSaves(Graphics g){
            int count=data.saves.Count;
            TextAt(g,"Mis partidas",23,76,237,29,19,paper,true);
            TextAt(g,count==1?"1 juego vinculado":count+" juegos vinculados",24,105,229,24,14,sea,true);
            if(count==0){
                Studio117.Badge(g,0xe74e,107,179,68,violet,25);
                TextAt(g,data.invalid?"Revisa la configuración de partidas.":"Vincula un juego de Epic o GOG con la nube desactivada.",29,262,222,129,16,muted,false,true,true);
            }else if(selected!=null){
                Studio117.Badge(g,0xe8d7,107,179,68,sea,25);
                TextAt(g,"La versión anterior se guardará en el historial.",29,262,222,129,16,muted,false,true,true);
            }else if(count>5)TextAt(g,(left/5+1)+" / "+((count+4)/5),92,403,101,39,14,muted,true,true);
            Studio117.Plate(g,new Rectangle(296,66,581,466),Studio117.Tint(tile,violet,9),tile,edge,20);
            if(count==0){
                TextAt(g,"Lleva tu progreso contigo",335,146,492,57,25,paper,true);
                Ribbon56(g,339,230,428,36,violet,sea,.4);
                TextAt(g,"Elige una carpeta o memoria USB para tus partidas. Compara las versiones por fecha y tamaño y recupera una anterior sin borrar las demás.",336,259,472,145,18,muted,false,false,true);
                return;
            }
            var game=data.saves[version];
            TextAt(g,game.name,317,77,534,51,20,paper,true,false,true);
            if(selected!=null){
                TextAt(g,"CONFIRMAR VERSIÓN",319,151,518,26,14,sea,true);
                TextAt(g,selected.Origin+"    ·    "+selected.Date,318,188,529,46,20,paper,true);
                TextAt(g,"ID   "+selected.hash.Substring(0,8),319,237,519,30,15,violet,true);
                TextAt(g,"Confirma que el juego está cerrado y el guardado en la nube está desactivado. Esta versión se verificará y quedará activa en el equipo y en el destino portátil.",319,281,518,129,17,muted,false,false,true);
                return;
            }
            if(preview==null||preview.versions.Length==0){
                Studio117.Badge(g,0xe74e,553,183,68,violet,26);
                TextAt(g,message==""?"Aún no hay partidas. Inicia el juego desde la biblioteca y ciérralo para crear tu primera copia.":Storage125.Short(message,135),335,267,495,130,17,muted,false,true,true);
                return;
            }
            string status=preview.running?"Espera a que termine el juego antes de restaurar.":preview.conflict?
                "Ambas partidas cambiaron. Elige cuál quieres seguir.":preview.identical?"Partidas sincronizadas. Puedes recuperar una anterior.":"Compara las fechas y elige una versión para ambos destinos.";
            TextAt(g,status,318,129,533,49,16,preview.conflict?pink:sea,true,false,true);
            if(preview.versions.Length>3)TextAt(g,"Página "+(archive/3+1)+" de "+((preview.versions.Length+2)/3),384,463,399,40,14,paper,true,true);
            TextAt(g,message!=""?message:"Las fechas del historial indican cuándo se guardó la copia.",314,410,538,48,14,message!=""?sea:muted,false,true,true);
        }
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);
            Graphics g=e.Graphics;
            Studio117.Heading(g,0xeda2,"Almacenamiento",260,260);
            if(busy||data==null){
                Ribbon56(g,258,213,367,53,violet,sea,.4);
                TextAt(g,message,86,262,712,87,19,paper,true,true,true);
                return;
            }
            Studio117.Plate(g,new Rectangle(4,66,275,466),Studio117.Tint(tile,violet,13),tile,edge,20);
            if(backups)DrawSaves(g);else DrawGames(g);
        }
    }
}
