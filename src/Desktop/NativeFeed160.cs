using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Title160=NativeLibrary159.Entry;
using Contact160=NativeCommunity160.Item;

partial class Luz {
    sealed partial class NativeView159 {
        readonly Dictionary<Contact160,Bitmap> icons160=new Dictionary<Contact160,Bitmap>();
        bool loadingIcons160;
        int FirstRow160{get{return Math.Max(0,Math.Min(row160-2,menu160.Count-5));}}
        void DisposeIcons160(){
            foreach(var image in icons160.Values)if(image!=null)image.Dispose();
            icons160.Clear();
        }
        async void WarmIcons160(){
            if(loadingIcons160||preview||IsDisposed)return;
            loadingIcons160=true;
            try{
                while(!IsDisposed&&page160!=""){
                    var visibleItems=menu160.Skip(FirstRow160).Take(5).Select(e=>e.social).Where(x=>x!=null).ToArray();
                    if(icons160.Count>28)foreach(var k in icons160.Keys.Except(visibleItems).ToArray()){
                        if(icons160[k]!=null)icons160[k].Dispose();
                        icons160.Remove(k);
                    }
                    var missing=visibleItems.FirstOrDefault(x=>!icons160.ContainsKey(x));
                    if(missing==null)break;
                    int ticket=epoch160;
                    Bitmap image=null;
                    try{
                        image=await Task.Run(()=>LocalArt159(NativeCommunity160.Artwork(missing),false));
                    }catch{}
                    if(IsDisposed||ticket!=epoch160){if(image!=null)image.Dispose();continue;}
                    icons160[missing]=image;Invalidate();
                }
            }finally{loadingIcons160=false;}
        }
        async void LoadCommunity160(bool refresh){
            if(preview||working160||fetching160)return;
            var game=Selected;bool friends=page160=="friends";
            if(!friends&&game==null)return;
            int ticket=epoch160;
            fetching160=true;Invalidate();
            try{
                var data=await Task.Run(()=>friends?NativeCommunity160.Social():NativeCommunity160.Awards(game));
                if(IsDisposed||ticket!=epoch160)return;
                if(data==null)throw new InvalidOperationException();
                menu160.Clear();hint160=data.summary??"";
                if(!friends&&data.total>0&&data.unlocked>=0&&data.unlocked<=data.total){
                    progress160=(int)(100L*data.unlocked/data.total);
                    stats160[game.id]=data.unlocked+" / "+data.total+" logros     ·     "+progress160+" %";
                }
                foreach(var entry in data.items??new Contact160[0]){
                    if(entry==null)continue;
                    var item=entry;
                    bool enabled=!String.IsNullOrEmpty(item.action);
                    var choice=new MenuChoice160{title=item.title,note=item.detail,social=item,
                        locked=!friends&&!entry.unlocked&&!enabled,icon=friends?0xe77b:enabled?0xe8a7:item.unlocked?0xe7c1:0xe72e};
                    if(enabled)choice.run=()=>RunCommunity160(item);
                    menu160.Add(choice);
                }
                if(menu160.Count==0)Row160(0xe72c,"Volver a consultar","Actualizar los datos de esta cuenta",()=>OpenPage160(page160));
                Choose160(refresh?row160:0);
            }catch{if(!IsDisposed&&epoch160==ticket)hint160="Sin datos disponibles. Prueba de nuevo con Y.";}
            finally{if(!IsDisposed&&epoch160==ticket){fetching160=false;refresh160=watch.ElapsedMilliseconds+30000;Invalidate();}}
        }
        async void RunCommunity160(Contact160 item){
            if(working160||preview)return;
            working160=true;string message;
            try{message=await Task.Run(()=>NativeCommunity160.Activate(item));}catch{message="La acción no está disponible en este equipo.";}
            if(IsDisposed)return;
            working160=false;gesture.Reset();
            if(!String.IsNullOrEmpty(message))hint160=message;
            else if((item.action??"").StartsWith("update.",StringComparison.Ordinal))LoadCommunity160(true);
            Invalidate();
        }
        async void Guides160(Title160 game,Community156 guide){
            if(preview||game.source!="Steam"||!SteamId160(game.token)||fetching160)return;
            int ticket=epoch160;
            fetching160=true;
            var lang=true;
            if(guide!=null){guideRow160=row160;caption160="Guía de la comunidad";page160="article";readerLine160=0;hint160=guide.title;}
            try{
                if(guide==null){
                    List<Community156> guides=null;
                    for(int i=0;i<2;i++){
                        guides=await Task.Run(()=>Community156.List(game.token,Community156.Fetch(game.token,"",lang,CancellationToken.None)));
                        if(IsDisposed||ticket!=epoch160)return;
                        if(guides.Count>0)break;
                        lang=false;
                    }
                    hint160=guides.Count==0?"Sin guías legibles en este momento.":lang?"Steam Community    /    Español":"Steam Community    /    Todos los idiomas";
                    foreach(var g in guides){
                        var article=g;
                        Row160(0xe736,article.title,article.author+"   ·   "+article.summary,()=>Guides160(game,article));
                    }
                    Choose160(guideRow160);
                }else{
                    string text=await Task.Run(()=>Community156.Read(game.token,Community156.Fetch(game.token,guide.id,false,CancellationToken.None)));
                    if(IsDisposed||ticket!=epoch160)return;
                    reader160=String.IsNullOrWhiteSpace(text)?"Esta guía no tiene texto disponible. Pulsa B para volver.":text;
                }
            }catch{if(!IsDisposed&&ticket==epoch160)hint160="No se pudo leer Steam Community. Comprueba la conexión.";}
            finally{if(!IsDisposed&&ticket==epoch160){fetching160=false;Invalidate();}}
        }
        readonly List<string> chunks160=new List<string>();
        string layoutText160="";
        void ScrollArticle160(int delta){
            readerLine160=Math.Max(0,Math.Min(chunks160.Count-1,readerLine160+delta));Invalidate();
        }
        void LayoutArticle160(Graphics g){
            if(layoutText160==reader160)return;
            chunks160.Clear();layoutText160=reader160;
            using(var font=new Font("Segoe UI",24,FontStyle.Regular,GraphicsUnit.Pixel))
            using(var format=new StringFormat(StringFormatFlags.LineLimit)){
                for(int i=0;i<reader160.Length;){
                    int n,l;
                    string sample=reader160.Substring(i,Math.Min(reader160.Length-i,4096));
                    g.MeasureString(sample,font,new SizeF(1164,488),format,out n,out l);
                    if(n<=0)n=Math.Min(1,sample.Length);
                    if(n<sample.Length&&n>40&&!Char.IsWhiteSpace(sample[n])){
                        int sep=sample.LastIndexOfAny(new[]{' ','\r','\n'},n);
                        if(sep>n-48)n=sep+1;
                    }
                    chunks160.Add(sample.Substring(0,n));i+=n;
                }
            }
        }
    }
}
