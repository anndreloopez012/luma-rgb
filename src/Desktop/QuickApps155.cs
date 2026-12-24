using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

partial class Luz {
    // Persist only four opaque catalog IDs. Never use a command line from settings.
    static string[] InitialApps155(){return new[]{"discord","steam","spotify","xbox"};}
    static bool AppKey155(string id){
        return !String.IsNullOrEmpty(id)&&id.Length<=65&&id.All(c=>c>='0'&&c<='9'||c>='a'&&c<='z'||c>='A'&&c<='Z'||c=='_'||c=='-');
    }
    static string[] ReadApps155(string text){
        var ids=(text??"").Split(',');
        return ids.Length==4&&ids.All(AppKey155)&&ids.Distinct().Count()==4?ids:InitialApps155();
    }
    static string[] Assign155(string[] current,int slot,string id){
        if(current==null||current.Length!=4||slot<0||slot>3||!AppKey155(id))return null;
        var copy=(string[])current.Clone();int previous=Array.IndexOf(copy,id);
        if(previous>=0)copy[previous]=current[slot];
        copy[slot]=id;return copy;
    }
    sealed class Catalog155 {
        internal readonly List<Shortcut> list=new List<Shortcut>();
        internal readonly Programs131 programs=new Programs131();
        internal Shortcut Find(string id){return list.FirstOrDefault(x=>x.id==id);}
        internal void Add(Shortcut a){
            if(a==null||a.game!=null||!a.icon102||!a.installed||a.downloading||!AppKey155(a.id)||
               String.IsNullOrWhiteSpace(a.name)||a.id=="console"||a.name.Equals("Luma",StringComparison.OrdinalIgnoreCase)||a.name.StartsWith("Luma ",StringComparison.OrdinalIgnoreCase)||
               list.Any(x=>x.id==a.id||String.Equals(x.name,a.name,StringComparison.CurrentCultureIgnoreCase)))return;
            list.Add(a);
        }
        internal static Catalog155 Scan(Shelf102 shelf){
            var result=new Catalog155();
            if(shelf!=null)foreach(var item in shelf.items)result.Add(item);
            var safe=result.programs;
            foreach(string folder in new[]{Environment.GetFolderPath(Environment.SpecialFolder.Programs),Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms)}){
                if(String.IsNullOrWhiteSpace(folder)||!Directory.Exists(folder))continue;
                foreach(var link in Files102(folder,"*.lnk",true).Take(1000)){
                    try{safe.Add(Path.GetFileNameWithoutExtension(link),link);}catch{}
                }
            }
            safe.Add("Calculadora",Path.Combine(Environment.SystemDirectory,"calc.exe"));
            safe.Add("Bloc de notas",Path.Combine(Environment.SystemDirectory,"notepad.exe"));
            safe.Add("Paint",Path.Combine(Environment.SystemDirectory,"mspaint.exe"));
            foreach(var app in safe.apps.Values)result.Add(app);
            result.list.Sort((a,b)=>StringComparer.CurrentCultureIgnoreCase.Compare(a.name,b.name));
            return result;
        }
    }
    Catalog155 catalog155=new Catalog155();
    string[] slots155=InitialApps155();
    bool scanning155,picked155;
    DateTime scanned155;
    event Action QuickChanged155;
    void StartApps155(){
        try{
            using(var settings=Registry.CurrentUser.OpenSubKey(key)){
                string value=settings==null?null:settings.GetValue("QuickApps155") as string;
                if(value!=null){slots155=ReadApps155(value);picked155=true;}
            }
        }catch{}
        BeginInvoke((Action)delegate{ScanApps155(false);});
    }
    async void ScanApps155(bool force){
        if(stop||scanning155||!force&&DateTime.UtcNow-scanned155<TimeSpan.FromMinutes(3))return;
        scanning155=true;
        try{
            var next=await Task.Run(()=>Catalog155.Scan(Acquire102(force)));
            if(IsDisposed||Disposing||stop)return;
            if(next.list.Count>0){
                catalog155=next;scanned155=DateTime.UtcNow;
                if(!picked155){
                    var order=InitialApps155().Where(id=>next.Find(id)!=null)
                        .Concat(next.list.Where(x=>x.id=="obs"||x.id=="code"||x.name=="Calculadora"||x.name=="Bloc de notas").Select(x=>x.id))
                        .Concat(InitialApps155()).Distinct().Take(4);
                    slots155=order.ToArray();
                }
            }
        }catch{}finally{
            scanning155=false;
            if(!IsDisposed&&!Disposing&&QuickChanged155!=null)QuickChanged155();
        }
    }
    bool StoreApp155(int slot,string id){
        if(catalog155.Find(id)==null)return false;
        var next=Assign155(slots155,slot,id);if(next==null)return false;
        try{using(var k=Registry.CurrentUser.CreateSubKey(key))k.SetValue("QuickApps155",String.Join(",",next));}
        catch{return false;}
        slots155=next;picked155=true;
        if(QuickChanged155!=null)QuickChanged155();return true;
    }
    void LaunchApp155(string id){
        try{
            var found=catalog155.Find(id);
            if(found==null)throw new InvalidOperationException();
            if(ProgramId131(id)){
                var command=catalog155.programs.Command(id);
                if(command!=null)using(var proc=System.Diagnostics.Process.Start(command)){if(proc!=null)return;}
            }else if(OpenApp(id))return;
        }catch{}
        Hint154("La aplicación ya no está disponible. Cámbiala en Aplicaciones rápidas.");
        ScanApps155(true);
    }
    void QuickEditor155(){OpenQuick155(0);}
    async void OpenQuick155(int slot){
        if(!Start57(155))return;
        using(var view=new AppsPage155(this,slot,false)){
            if(standalone57)view.ShowDialog(this);else await Page57(view,155);
        }
    }
    sealed class AppsPage155:Form{
        readonly Luz app;
        readonly StudioButton117[] chosen=new StudioButton117[4],cells=new StudioButton117[12];
        readonly StudioButton117 prev,next;
        readonly bool preview;
        int slot,offset;
        const int cap=12;
        string note="";
        string[] ids;
        internal AppsPage155(Luz host,int index,bool test){
            app=host;preview=test;slot=index;ids=app.slots155.ToArray();
            Text="Luma · Aplicaciones rápidas";DoubleBuffered=true;BackColor=Studio117.Base;
            AutoScaleMode=AutoScaleMode.None;ClientSize=new Size(884,540);
            for(int i=0;i<4;i++){
                int n=i;
                var b=new StudioButton117(this,"",4+n*221,82,211,76,()=>{slot=n;note="";Refresh155();if(cells[0].Visible)cells[0].Focus();});
                chosen[n]=b;b.TabIndex=n==slot?0:n+1;
                b.RenderContent=(g,hot)=>Tile(g,b,app.catalog155.Find(ids[n]),hot,n==slot,true,n);
            }
            prev=new StudioButton117(this,"‹  Anterior",610,167,125,40,()=>Page(-1));
            next=new StudioButton117(this,"Siguiente  ›",743,167,135,40,()=>Page(1));
            prev.TabIndex=6;next.TabIndex=7;
            for(int i=0;i<cap;i++){
                int n=i;var b=new StudioButton117(this,"",4+(i%3)*294,215+(i/3)*72,285,64,()=>Pick(n));
                cells[i]=b;b.TabIndex=8+n;
                b.RenderContent=(g,hot)=>{
                    var item=At(n);Tile(g,b,item,hot,false,false,item==null?-1:Array.IndexOf(ids,item.id));
                };
            }
            var reload=new StudioButton117(this,"Actualizar",737,12,141,42,()=>{if(!test)app.ScanApps155(true);});
            reload.TabIndex=21;
            if(!preview){
                app.WatchArt102(this,()=>Invalidate(true));app.QuickChanged155+=Refresh155;
                Disposed+=delegate{app.QuickChanged155-=Refresh155;};
                app.ScanApps155(false);
            }
            Refresh155();
            Shown+=delegate{chosen[slot].Focus();};
        }
        Shortcut At(int index){return index>=0&&offset+index<app.catalog155.list.Count?app.catalog155.list[offset+index]:null;}
        void Tile(Graphics g,Button control,Shortcut item,bool hot,bool selected,bool top,int n){
            var accent=PanelAccent154;var basis=PanelBase154;
            Studio117.Plate(g,control.ClientRectangle,Studio117.Tint(basis,accent,hot?20:selected?15:6),basis,hot||selected?accent:A(56,accent),13);
            var rect=new Rectangle(14,(control.Height-34)/2,34,34);
            Image image=item==null||preview?null:app.CachedArt102(item,0);
            if(image!=null)AppImage102(g,image,rect);
            else Studio117.Glyph(g,item==null?0xe710:0xe71d,rect,21,accent);
            if(top)Studio117.Text(g,""+(n+1)+(selected?"   EN EDICIÓN":""),new Rectangle(59,9,140,22),12,accent,true);
            if(!top&&n>=0)Studio117.Text(g,""+(n+1),new Rectangle(248,15,30,34),15,accent,true,true);
            Studio117.Text(g,item==null?"Elegir app":ShortModel60(item.name,top?15:21),
                new Rectangle(59,top?29:12,top?141:184,37),15,Studio117.Paper,true);
        }
        internal void Page(int sign){
            int amount=app.catalog155.list.Count;
            if(amount==0)return;
            offset=Math.Max(0,Math.Min((amount-1)/cap*cap,offset+sign*cap));
            Refresh155();if(cells[0].Visible)cells[0].Focus();
        }
        void Pick(int n){
            var item=At(n);if(item==null)return;
            if(preview)ids=Assign155(ids,slot,item.id);
            else if(!app.StoreApp155(slot,item.id)){note="No se pudo guardar. Vuelve a actualizar la lista.";Invalidate();return;}
            note="Guardado en la posición "+(slot+1)+"   ·   "+ShortModel60(item.name,35);
            Refresh155();chosen[slot].Focus();
        }
        void Refresh155(){
            if(IsDisposed||Disposing)return;
            if(!preview)ids=app.slots155.ToArray();
            if(offset>=app.catalog155.list.Count)offset=0;
            for(int i=0;i<4;i++){
                var a=app.catalog155.Find(ids[i]);
                chosen[i].AccessibleName="Posición "+(i+1)+" · "+(a==null?"Elegir app":a.name);
            }
            for(int i=0;i<cap;i++){
                var a=At(i);cells[i].Enabled=cells[i].Visible=a!=null;
                cells[i].AccessibleName=a==null?"":a.name;
            }
            prev.Enabled=offset>0;next.Enabled=offset+cap<app.catalog155.list.Count;
            Invalidate(true);
        }
        protected override void OnPaint(PaintEventArgs e){
            int count=app.catalog155.list.Count;
            Studio117.Heading(e.Graphics,0xe71d,"Aplicaciones rápidas",292,680);
            Studio117.Text(e.Graphics,"Elige una posición y luego la app que quieres abrir desde el menú derecho.",new Rectangle(7,49,868,28),16,PanelDim154);
            Studio117.Text(e.Graphics,count==0?app.scanning155?"Buscando aplicaciones…":"Sin aplicaciones disponibles":
                "Aplicaciones     "+(offset+1)+"–"+Math.Min(count,offset+cap)+" de "+count,
                new Rectangle(7,164,553,46),19,Studio117.Paper,true);
            Studio117.Text(e.Graphics,note!=""?note:"LT / RT   Cambiar de página      ·      A   Elegir      ·      B   Volver",
                new Rectangle(7,504,860,31),15,note!=""?PanelAccent154:PanelDim154,true);
        }
    }
}
