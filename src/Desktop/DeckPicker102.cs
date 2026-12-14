using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

partial class Luz
{
    // Holds only references to the editor's library snapshot. A selection is
    // always committed by index to the original combo, never by display name.
    sealed class Entry102
    {
        public string Command,Name,Detail,Search;
        public int Index,Group;
        public bool Available;
        public override string ToString(){return Name+"  ·  "+Detail;}
    }

    void WatchArt102(Control owner,Action update){
        Action changed=delegate{
            if(!owner.IsDisposed&&!owner.Disposing&&owner.Visible)update();
        };
        DeckIconsReady102+=changed;
        owner.Disposed+=delegate{DeckIconsReady102-=changed;};
    }

    static void AppImage102(Graphics g,Image image,Rectangle r){
        if(r.Width<1||r.Height<1)return;
        var state=g.Save();
        try{
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            float k=Math.Min(r.Width/(float)image.Width,r.Height/(float)image.Height);
            int w=Math.Max(1,(int)Math.Round(k*image.Width)),h=Math.Max(1,(int)Math.Round(k*image.Height));
            var target=new Rectangle(r.X+(r.Width-w)/2,r.Y+(r.Height-h)/2,w,h);
            using(var cut=Round(target.X,target.Y,target.Width,target.Height,Math.Min(w,h)*.18f)){
                g.SetClip(cut,CombineMode.Intersect);
                g.DrawImage(image,target,0,0,image.Width,image.Height,GraphicsUnit.Pixel);
            }
        }finally{g.Restore(state);}
    }

    void AppMark102(Graphics g,string id,string name,Rectangle r,Color ink){
        if(String.IsNullOrEmpty(id))return;
        var icon=DeckIcon102(id);
        if(icon!=null){AppImage102(g,icon,r);return;}
        using(var shape=Round(r.X,r.Y,r.Width,r.Height,r.Width*.22f))
        using(var back=new SolidBrush(A(30,ink)))g.FillPath(back,shape);
        if(!String.IsNullOrWhiteSpace(name)&&id.StartsWith("app",StringComparison.Ordinal)){
            string first=StringInfo.GetNextTextElement(name.Trim()).ToUpperInvariant();
            Title54(g,first,r,Math.Max(12,r.Height/2),ink,true);
        }else using(var glyph=new Font("Segoe MDL2 Assets",Math.Max(12,r.Height*.53f),GraphicsUnit.Pixel)){
            TextRenderer.DrawText(g,((char)DeckGlyph(id)).ToString(),glyph,r,ink,
                TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter|TextFormatFlags.NoPadding);
        }
    }

    void FavoriteRows102(ListBox list,Func<int,string> command){
        list.AccessibleName="Orden de favoritos";
        list.DrawMode=DrawMode.OwnerDrawVariable;
        list.ItemHeight=44;
        list.MeasureItem+=(o,e)=>{
            if(e.Index>=0&&e.Index<list.Items.Count)
                e.ItemHeight=Math.Min(200,Row57(list.GetItemText(list.Items[e.Index]),list.Width-93,list.Font,44));
        };
        list.DrawItem+=(o,e)=>{
            if(e.Index<0||e.Index>=list.Items.Count)return;
            var r=e.Bounds;
            bool selected=(e.State&DrawItemState.Selected)!=0;
            using(var fill=new SolidBrush(C(selected?0x423972:e.Index%2==0?0x20243a:0x1b1f32)))
                e.Graphics.FillRectangle(fill,r);
            string text=list.GetItemText(list.Items[e.Index]);
            AppMark102(e.Graphics,command(e.Index),text,new Rectangle(9,r.Y+(r.Height-29)/2,29,29),lav);
            Title54(e.Graphics,text,new Rectangle(47,r.Y+2,r.Width-89,r.Height-4),14,white);
            Title54(e.Graphics,(e.Index+1).ToString("00"),new Rectangle(r.Right-39,r.Y,36,r.Height),12,selected?mint:muted,true);
        };
    }

    // Dedicated picker for Deck actions only. Leave all other selectors on
    // Picker52, including the widget, panel, size and device controls.
    void DeckPicker102(Form owner,ComboBox source,string role,Func<int,string> command,
        Dictionary<string,Shortcut> apps,bool favorites,Action chosen){
        source.Visible=false;
        var button=Btn51(owner,"Elegir",source.Left,source.Top,source.Width,30,delegate{});
        button.Name="DeckChoice102";
        button.BackColor=C(0x262a40);
        button.UseMnemonic=false;
        button.TextAlign=ContentAlignment.MiddleLeft;
        button.Padding=new Padding(36,0,27,0);
        Info57(button,()=>role+"  ·  "+button.Text);
        Action refresh=()=>{
            if(button.IsDisposed)return;
            button.Text=source.SelectedIndex<0?"Elegir":source.GetItemText(source.SelectedItem);
            button.Enabled=source.Enabled&&source.Items.Count>0;
            button.Invalidate();
        };
        refresh();
        source.SelectedIndexChanged+=delegate{refresh();};
        source.EnabledChanged+=delegate{refresh();};
        owner.Shown+=delegate{refresh();};
        button.Paint+=(o,e)=>{
            using(var b=new SolidBrush(button.Focused?C(0x40395c):button.BackColor))
                e.Graphics.FillRectangle(b,Rectangle.Inflate(button.ClientRectangle,-2,-2));
            string id=source.SelectedIndex<0?"":command(source.SelectedIndex);
            bool empty=String.IsNullOrEmpty(id);
            if(!empty)AppMark102(e.Graphics,id,button.Text,new Rectangle(7,4,22,22),mint);
            int left=empty?9:35;
            Title54(e.Graphics,empty&&button.Text=="—"?"Sin acción":button.Text,new Rectangle(left,1,button.Width-left-27,button.Height-2),14,empty?muted:white);
            int x=button.Width-16;
            using(var pen=new Pen(Color.Lavender,2))
                e.Graphics.DrawLines(pen,new[]{new Point(x-4,13),new Point(x,17),new Point(x+4,13)});
        };
        WatchArt102(button,button.Invalidate);
        button.Click+=async delegate{
            if(source.Items.Count==0||!source.Enabled)return;
            var options=DeckEntries102(source,command,apps,favorites);
            var entry=await BrowseDeck102(owner,options,source.SelectedIndex,role,favorites);
            if(entry==null||source.IsDisposed||owner.IsDisposed||entry.Index>=source.Items.Count)return;
            if(chosen!=null)chosen();
            source.SelectedIndex=entry.Index;
            refresh();
        };
    }

    static List<Entry102> DeckEntries102(ComboBox source,Func<int,string> command,
        Dictionary<string,Shortcut> apps,bool favorites){
        var items=new List<Entry102>();
        var keys=Enumerable.Range(0,source.Items.Count).Select(command).ToArray();
        var all=new HashSet<string>(keys);
        string current=source.SelectedIndex<0?null:keys[source.SelectedIndex];
        for(int i=0;i<keys.Length;i++){
            string id=keys[i],name=source.GetItemText(source.Items[i]);
            bool prefixed=id.StartsWith("app",StringComparison.Ordinal);
            string canonical=prefixed?id.Substring(3):id;
            Shortcut app;
            bool known=apps.TryGetValue(canonical,out app);
            if(known&&!favorites){
                // Command aliases and app-prefixed commands can mean the
                // same launch. A saved alias remains the exact selected ID.
                if(prefixed&&all.Contains(canonical)&&current!=id)continue;
                if(!prefixed&&current=="app"+id)continue;
            }
            bool game=known&&app.source!="Aplicaciones"&&app.source!="Mis accesos";
            bool ready=known?app.installed&&!app.downloading:!prefixed;
            string detail=!known?(prefixed?"Sin acceso disponible":id==""?"Quitar la acción":id.StartsWith("wait")?"Espera":"Acción de Luma"):
                !game?(app.source=="Mis accesos"?"Mi acceso":"Aplicación"):
                app.source+"  ·  "+(app.downloading?"En descarga":app.installed?"Instalado":"Sin instalar");
            if(id=="")name="Sin acción";
            if(known&&app.target=="https://open.spotify.com/")detail="Reproductor web";
            items.Add(new Entry102{Command=id,Index=i,Name=name,Group=game?2:known||prefixed?1:3,
                Available=favorites||ready,Detail=detail,
                Search=name+" "+detail+" "+(known?app.name+" "+app.platform:"")});
        }
        return items.OrderBy(e=>e.Command==""?-1:e.Group==2?4:e.Group)
            .ThenByDescending(e=>e.Available).ThenBy(e=>e.Name,StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    async System.Threading.Tasks.Task<Entry102> BrowseDeck102(Form owner,List<Entry102> items,
        int current,string role,bool favorites){
        using(var dialog=new Form{
            Text="Deck  ·  "+role,ClientSize=new Size(824,524),BackColor=bg,ForeColor=white,
            Font=owner.Font,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,
            ShowInTaskbar=false,MaximizeBox=false,MinimizeBox=false,Icon=owner.Icon
        }){
            var search=new TextBox{Name="DeckQuery102",Bounds=new Rectangle(22,65,431,28),MaxLength=120,
                AccessibleName="Buscar por nombre, tienda o plataforma",BorderStyle=BorderStyle.FixedSingle};
            var list=new ListBox{Name="DeckResults102",Bounds=new Rectangle(22,148,482,348),IntegralHeight=false,
                AccessibleName="Resultados de la búsqueda",DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=58,BorderStyle=BorderStyle.None};
            var card=new Canvas59{Bounds=new Rectangle(526,109,276,325),BackColor=bg};
            var count=new Label{Bounds=new Rectangle(527,62,274,29),ForeColor=mint,TextAlign=ContentAlignment.MiddleRight};
            dialog.Controls.AddRange(new Control[]{search,list,card,count});
            var clear=Btn51(dialog,"×",460,62,44,32,()=>{search.Clear();search.Focus();});
            clear.AccessibleName="Borrar búsqueda";
            Entry102 result=null;
            Func<Entry102> active=()=>list.SelectedItem as Entry102;
            Action choose=()=>{
                var selected=active();
                if(selected==null||!selected.Available)return;
                result=selected;
                dialog.Close();
            };
            var ok=Btn51(dialog,"Elegir",660,452,142,44,choose);
            ok.BackColor=accent;
            var cancel=Btn51(dialog,"Cancelar",526,452,124,44,dialog.Close);
            dialog.AcceptButton=ok;
            dialog.CancelButton=cancel;
            int group=0;
            string[] labels=favorites?new[]{"Todo","Apps","Juegos"}:new[]{"Todo","Apps","Juegos","Acciones"};
            var tabs=new List<Button>();
            Action refresh=()=>{
                var item=active();
                ok.Enabled=item!=null&&item.Available;
                card.Invalidate();
            };
            Action filter=()=>{
                var compare=CultureInfo.CurrentCulture.CompareInfo;
                var terms=search.Text.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
                var selected=active();
                var matches=items.Where(e=>(group==0||group==e.Group)&&terms.All(t=>
                    compare.IndexOf(e.Search,t,CompareOptions.IgnoreCase|CompareOptions.IgnoreNonSpace)>=0)).ToArray();
                list.BeginUpdate();
                try{
                    list.Items.Clear();
                    if(matches.Length>0){
                        list.Items.AddRange(matches);
                        int index=Array.FindIndex(matches,e=>e.Index==(selected==null?current:selected.Index));
                        list.SelectedIndex=Math.Max(0,index);
                    }
                }finally{list.EndUpdate();}
                count.Text=matches.Length==1?"1 resultado":matches.Length+" resultados";
                for(int i=0;i<tabs.Count;i++){
                    tabs[i].BackColor=group==i?C(0x524582):C(0x252940);
                    tabs[i].AccessibleName=labels[i]+(group==i?", filtro activo":"");
                }
                list.Visible=matches.Length>0;
                clear.Enabled=search.Text.Length>0;
                dialog.Invalidate(list.Bounds);
                refresh();
            };
            int step=490/labels.Length;
            for(int g=0;g<labels.Length;g++){
                int target=g;
                tabs.Add(Btn51(dialog,labels[g],22+g*step,103,step-8,34,()=>{
                    group=target;filter();search.Focus();
                }));
            }
            search.TextChanged+=delegate{filter();};
            list.SelectedIndexChanged+=delegate{refresh();};
            list.MouseDoubleClick+=(o,e)=>{if(list.IndexFromPoint(e.Location)!=ListBox.NoMatches)choose();};
            search.KeyDown+=(o,e)=>{
                if(e.KeyCode!=Keys.Up&&e.KeyCode!=Keys.Down)return;
                e.SuppressKeyPress=true;
                if(list.Items.Count==0)return;
                list.SelectedIndex=Math.Max(0,Math.Min(list.Items.Count-1,list.SelectedIndex+(e.KeyCode==Keys.Down?1:-1)));
            };
            dialog.KeyPreview=true;
            dialog.KeyDown+=(o,e)=>{
                if(e.KeyCode==Keys.Escape){e.SuppressKeyPress=true;dialog.Close();}
                else if(e.KeyCode==Keys.Enter&&(search.Focused||list.Focused)){e.SuppressKeyPress=true;choose();}
            };
            Window53(dialog);
            Band56(dialog,604,18,193,0x64decf);
            dialog.Paint+=(o,e)=>{
                Title54(e.Graphics,role,new Rectangle(20,8,513,32),22,white);
                Title54(e.Graphics,"Busca por nombre, tienda o plataforma",new Rectangle(21,37,500,21),13,muted);
                if(list.Items.Count==0){
                    Title54(e.Graphics,"Sin resultados",new Rectangle(24,265,480,38),23,white,true);
                    Title54(e.Graphics,"Prueba otra palabra o cambia el filtro.",new Rectangle(24,302,480,34),15,muted,true);
                }
            };
            list.DrawItem+=(o,e)=>{
                if(e.Index<0||e.Index>=list.Items.Count)return;
                var entry=(Entry102)list.Items[e.Index];
                var r=e.Bounds;
                bool selected=(e.State&DrawItemState.Selected)!=0;
                using(var fill=new SolidBrush(C(selected?0x393560:e.Index%2==0?0x20243a:0x1b1f32)))
                    e.Graphics.FillRectangle(fill,r);
                if(selected)using(var stripe=new SolidBrush(mint))
                    e.Graphics.FillRectangle(stripe,0,r.Top+8,3,r.Height-16);
                AppMark102(e.Graphics,entry.Command,entry.Name,new Rectangle(14,r.Y+11,36,36),selected?mint:lav);
                TextRenderer.DrawText(e.Graphics,entry.Name,list.Font,new Rectangle(61,r.Y+5,r.Width-90,26),
                    white,TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis);
                Title54(e.Graphics,entry.Detail,new Rectangle(63,r.Y+28,r.Width-93,23),12,
                    !entry.Available?C(0xf6ca8e):selected?mint:muted);
                if(selected)Title54(e.Graphics,"›",new Rectangle(r.Right-28,r.Y,26,55),20,mint,true);
            };
            card.Paint+=(o,e)=>{
                var dc=e.Graphics;
                var item=active();
                dc.SmoothingMode=SmoothingMode.AntiAlias;
                using(var panel=Round(1,1,card.Width-3,card.Height-3,18))
                using(var fill=new LinearGradientBrush(card.ClientRectangle,C(0x302d51),C(0x171b2b),72f))
                using(var edge=new Pen(A(72,lav))){
                    dc.FillPath(fill,panel);dc.DrawPath(edge,panel);
                }
                Title54(dc,"LUMA   /   DECK",new Rectangle(20,12,236,27),13,lav,true);
                if(item==null){
                    Title54(dc,"Selecciona una opción",new Rectangle(15,110,246,80),17,muted,true);
                    return;
                }
                Color hue=item.Group==1?mint:item.Group==2?C(0x95bcff):lav;
                using(var haze=new GraphicsPath()){
                    haze.AddEllipse(37,12,202,202);
                    using(var glow=new PathGradientBrush(haze)){
                        glow.CenterColor=A(56,hue);glow.SurroundColors=new[]{A(0,hue)};
                        dc.FillPath(glow,haze);
                    }
                }
                using(var ring=new Pen(A(62,hue),1.2f))
                using(var arc=new Pen(A(200,hue),2.4f){StartCap=LineCap.Round,EndCap=LineCap.Round}){
                    dc.DrawEllipse(ring,74,49,128,128);
                    dc.DrawArc(arc,74,49,128,128,200,49);
                    dc.DrawArc(arc,74,49,128,128,20,49);
                }
                if(String.IsNullOrEmpty(item.Command))
                    Title54(dc,"−",new Rectangle(98,73,80,80),42,hue,true);
                else AppMark102(dc,item.Command,item.Name,new Rectangle(98,73,80,80),hue);
                Title54(dc,item.Name,new Rectangle(15,178,246,75),20,white,true);
                Title54(dc,item.Detail,new Rectangle(12,247,252,38),14,item.Available?hue:C(0xffcd80),true);
                Title54(dc,item.Available?"Intro para elegir  ·  Esc para volver":"Revisa la instalación en la biblioteca",
                    new Rectangle(10,288,256,22),12,muted,true);
            };
            WatchArt102(dialog,()=>{list.Invalidate();card.Invalidate();});
            filter();
            await Detail57(dialog,owner);
            return result;
        }
    }
}
