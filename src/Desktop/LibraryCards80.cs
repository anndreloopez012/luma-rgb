using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
partial class Luz {
    string source80="";
    DateTime nextLibrary80;
    void RefreshLibrary80(){
        if(DateTime.UtcNow<nextLibrary80)return;
        nextLibrary80=DateTime.UtcNow.AddSeconds(5);
        try{
            var f=new FileInfo(ConsoleLibrary80.FileName);
            long stamp=f.Exists?f.LastWriteTimeUtc.Ticks:0;
            if(stamp==imported80)return;
            LoadLibrary(); Render();
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    void ChooseSource80(){
        var menu=DarkMenu();
        menu.Closed+=delegate{menu.Dispose();};
        var sources=library.Select(x=>x.source).Where(s=>s!="Aplicaciones").Distinct().OrderBy(x=>x).Take(38);
        foreach(string entry in sources){
            string selected=entry;
            menu.Items.Add(entry.Replace("&","&&"),null,delegate{source80=selected;filterIndex=4;libraryPage=0;Render();});
        }
        if(menu.Items.Count==0)menu.Items.Add("Sin plataformas detectadas").Enabled=false;
        menu.Show(this,new Point(605,169));
    }
    Shortcut[] LibraryPage80(string query){
        var names=library.Where(x=>x.name.IndexOf(query,StringComparison.CurrentCultureIgnoreCase)>=0||
            (x.platform??"").IndexOf(query,StringComparison.CurrentCultureIgnoreCase)>=0||
            x.source.IndexOf(query,StringComparison.CurrentCultureIgnoreCase)>=0);
        if(filterIndex==3)return names.Where(x=>!String.IsNullOrEmpty(x.last)).OrderByDescending(x=>x.last).ToArray();
        if(filterIndex==1)names=names.Where(x=>favOrder.Contains(x.id)||x.favorite);
        else if(filterIndex==2)names=names.Where(x=>x.installed&&x.source!="Aplicaciones");
        else if(filterIndex==4)names=names.Where(x=>x.source==source80);
        else if(filterIndex==5)names=names.Where(x=>x.source=="Aplicaciones");
        return names.OrderBy(x=>favOrder.Contains(x.id)?favOrder.IndexOf(x.id):x.favorite?int.MaxValue-1:int.MaxValue)
            .ThenByDescending(x=>x.installed).ThenBy(x=>x.name).ToArray();
    }
    readonly Dictionary<string,Bitmap> rendered80=new Dictionary<string,Bitmap>();
    readonly HashSet<string> pending80=new HashSet<string>();
    async void Poster80(string key,ConsoleLibrary80.Entry e){
        if(pending80.Count>=18||!pending80.Add(key))return;
        try{
            var bytes=await Task.Run(()=>ConsoleLibrary80.Cover(e));
            if(stop||IsDisposed||Disposing)return;
            if(rendered80.Count>=60)ClearPosters80();
            Bitmap bmp=null;
            if(bytes!=null)using(var ms=new MemoryStream(bytes))using(var img=Image.FromStream(ms))bmp=new Bitmap(img);
            rendered80[key]=bmp;
            if(desktopTab==3&&Visible)Render();
        }catch{rendered80[key]=null;}
        finally{pending80.Remove(key);}
    }
    void ClearPosters80(){foreach(var i in rendered80.Values)if(i!=null)i.Dispose();rendered80.Clear();}
    internal static string CoverBand120(string source,out int color){
        string name=(source??"").Trim();
        switch(name.ToLowerInvariant()){
            case "steam":color=0x184972;return "STEAM";
            case "epic":case "epic games":case "epic games store":color=0x353847;return "EPIC";
            case "xbox":case "microsoft store":case "game pass":case "xbox game pass":color=0x10632e;return "XBOX";
            case "gog":case "gog.com":color=0x672995;return "GOG";
            case "nintendo switch":color=0xba1736;return "SWITCH";
            case "nintendo 64":color=0xa02c34;return "N64";
            case "nintendo ds":color=0xa02c34;return "DS";
            case "nintendo 3ds":color=0xa02c34;return "3DS";
            case "nintendo gamecube":case "gamecube":color=0x514391;return "GC";
            case "super nintendo":case "snes":color=0xa02c34;return "SNES";
            case "game boy advance":case "gameboy advance":color=0x514391;return "GBA";
            case "game boy":case "gameboy":color=0x514391;return "GB";
            case "streaming":case "juegos en streaming":color=0x036b62;return "STREAM";
            case "arcade":color=0x8c431e;return "ARCADE";
            case "aplicaciones":case "mis accesos":color=0;return null;
        }
        if(name.StartsWith("Sega",StringComparison.OrdinalIgnoreCase)){color=0x174ba0;return "SEGA";}
        for(int n=1;n<=5;n++)if(name.EndsWith("PlayStation "+n,StringComparison.OrdinalIgnoreCase)||name=="PS"+n){color=0x174ba0;return "PS"+n;}
        color=0x575090;return "LOCAL";
    }
    void GameCard80(Shortcut app,int x,int y,bool fav,Color ink){
        string key=app.id+"-"+imported80;
        Bitmap poster=null;
        if(app.cover&&!rendered80.TryGetValue(key,out poster))Poster80(key,app.game);
        int brand120;string label120=CoverBand120(app.source,out brand120);
        int top120=label120==null?0:13;
        var saved=g.Save();
        using(var mask=Round(x+9,y+9,48,69,7)){
            g.SetClip(mask);
            if(poster!=null){
                float zoom=Math.Max(48f/poster.Width,(69f-top120)/poster.Height);
                float w=poster.Width*zoom,h=poster.Height*zoom;
                g.DrawImage(poster,x+33-w/2,y+43.5f+top120/2f-h/2,w,h);
            }
            else{
                var icon=app.icon102?DeckIcon102("app"+app.id):null;
                if(icon!=null)g.DrawImage(icon,x+11,y+19+top120/2,46,46);
                else if(Icon!=null)g.DrawIcon(Icon,new Rectangle(x+11,y+19+top120/2,46,46));
            }
            if(label120!=null){
                using(var tint=new SolidBrush(C(brand120)))g.FillRectangle(tint,x+9,y+9,48,13);
                using(var face=new Font("Segoe UI",8,FontStyle.Bold,GraphicsUnit.Pixel))
                using(var format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap})
                    g.DrawString(label120,face,Brushes.White,new RectangleF(x+9,y+9,48,13),format);
            }
        }
        g.Restore(saved);
        if(fav)Ico(0xe735,x+255,y+18,14,C(0xffcb77));
        Title54(g,app.source,new Rectangle(x+66,y+6,170,20),12,ink,true);
        Title54(g,app.name,new Rectangle(x+66,y+24,180,32),16,white,true);
        string detail=app.downloading?"En descarga":!app.installed?"Ver en Playnite":app.seconds>0?
            (app.seconds<3600?Math.Max(1,app.seconds/60)+" min":(app.seconds/3600d).ToString("0.#")+" h"):
            app.source=="Aplicaciones"?"Abrir":"Listo para jugar";
        if(app.total>0&&app.installed)detail+="   ·   "+app.unlocked+"/"+app.total+" logros";
        Title54(g,detail,new Rectangle(x+66,y+55,180,24),12,muted,true);
        Dot(x+256,y+56,14,A(35,ink));
        Ico(!app.installed||app.downloading?0xe72a:0xe768,x+256,y+56,12,ink);
    }
}
