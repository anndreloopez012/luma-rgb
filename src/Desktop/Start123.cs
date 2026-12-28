using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;

partial class Luz {
    // A missing optional module is a choice. Show a remedy only for selected steps.
    Check80[] Steps123(){
        var checks=Health80();
        Func<string,Check80> read=id=>checks.Single(it=>it.id==id);
        var list=new List<Check80>();
        var outputs=audioHub113==null?null:audioHub113.Snapshot.outputs;
        int count=outputs==null?0:outputs.Length;
        list.Add(new Check80("audio","Sonido",count==0?"Revisa los altavoces o auriculares":count==1?"Una salida disponible":"Elige entre "+count+" salidas",count>0?"ok":"attention",0xe767,OpenAudio113));
        if(edition110.Has("controllers"))list.Add(read("pads"));
        if(edition110.Has("lighting"))list.Add(read("rgb"));
        if(edition110.Has("mobile"))list.Add(read("mobile"));
#if LUMA_PARITY
        list.Add(read("library"));
#else
        if(edition110.Has("playnite")){
            var pn=read("playnite");
            list.Add(new Check80("playnite","Biblioteca",pn.detail,pn.state,pn.glyph,()=>{
                OpenNative159();
            }));
        }
#endif
        if(edition110.Has("stream")){
            var stream=read("stream");
            list.Add(new Check80("stream","Streaming",edition110.handheld?"Vincula tu PC con Moonlight":stream.detail,
                edition110.handheld?"idle":stream.state,0xe839,()=>RunModule110("Stream110")));
        }
        return list.ToArray();
    }
    void Welcome123(){
        var steps=Steps123();
        int ready=steps.Count(x=>x.state=="ok"),issues=steps.Count(x=>x.state=="attention");
        Heading56("Tu primera partida",0,325,144,lav);
        Chip("Detectar",515,77,119,()=>Scan80(false),false,0xe72c,39);
        Chip("Módulos",643,77,121,Modules123,false,0xe74c,39);
        Chip("Listo",773,77,117,()=>Navigate57(4),true,0xe73e,39);
        Studio117.Plate(g,new Rectangle(26,139,262,394),Studio117.Tint(card,lav,19),bg,A(100,lav),21);
        Txt(edition110.handheld?"PC DE MANO":"ESCRITORIO",46,170,12,lav,true);
        Txt(ready+" de "+steps.Length,45,215,37,white,true);
        Txt("comprobaciones listas",46,249,15,Studio117.Dim);
        int stride=225/steps.Length;
        for(int i=0;i<steps.Length;i++)Box(46+i*stride,279,stride-5,6,3,i<ready?mint:stroke);
        Ribbon56(g,46,320,219,43,lav,mint,.5);
        Txt(issues==0?"Todo a tu ritmo":issues==1?"Un punto por revisar":issues+" puntos por revisar",46,385,17,white,true);
        Studio117.Text(g,"Puedes volver cuando quieras desde Menú → Sistema.",new Rectangle(46,404,220,50),14,Studio117.Dim,false,false,true);
        Chip("Ver diagnóstico",45,471,221,ShowHealth80,false,0xe9d9,43);
        for(int i=0;i<steps.Length;i++){
            var step=steps[i];int x=304+i%2*299,y=139+i/2*135;
            Color tone=step.state=="attention"?C(0xffc781):step.state=="ok"?mint:lav;
            bool hot=Hit(x,y,287,124,step.open);
            Surface53(x,y,287,124,tone,hot);
            Studio117.Badge(g,step.glyph,x+14,y+14,40,tone);
            Studio117.Text(g,step.name,new Rectangle(x+65,y+8,191,30),18,white,true);
            Studio117.Text(g,step.state=="ok"?"Disponible":step.state=="attention"?"Revisar":"Por conectar",new Rectangle(x+65,y+36,190,23),13,tone,true);
            Studio117.Glyph(g,0xe76c,new Rectangle(x+253,y+17,22,30),14,tone);
            Studio117.Text(g,step.detail,new Rectangle(x+17,y+65,253,44),15,Studio117.Dim,false,false,true);
        }
        if(steps.Length<5){
            Studio117.Text(g,"También puedes añadir módulos más adelante.",new Rectangle(304,427,576,35),17,white,true,true);
            Chip("Explorar Luma",480,472,215,Explore115,false,0xe700,42);
        }
    }

#if LUMA_PARITY
    static readonly string[] ids123={"mobile","lighting","controllers","library","stream","saves","emulators","widgets"};
    static readonly string[] names123={"Teléfono","Iluminación","Mandos","Biblioteca","Streaming","Partidas","Emuladores","Game Bar"};
#else
    static readonly string[] ids123={"mobile","lighting","controllers","playnite","stream","saves","emulators","widgets"};
    static readonly string[] names123={"Teléfono","Iluminación","Mandos","Playnite","Streaming","Partidas","Emuladores","Game Bar"};
#endif
    static readonly int[] icons123={0xe8ea,0xe793,0xe7fc,0xe8f1,0xe839,0xe74e,0xe950,0xe80a};
    internal static string Tasks123(bool[] enabled){
        if(enabled==null||enabled.Length!=8)throw new ArgumentException();
        var tasks=new[]{"mobile","rgb","mando","playnite","stream","saves","emulators","widgets"};
#if LUMA_PARITY
        // The library ships with the executable. Startup is an independent choice.
        return String.Join(",",tasks.Select((s,i)=>i==3?null:(enabled[i]?"":"!")+s).Where(s=>s!=null));
#else
        return String.Join(",",tasks.Select((s,i)=>(enabled[i]?"":"!")+s));
#endif
    }
    async void Modules123(){
        using(var page=ModulesPage123()){
            if(standalone57)page.ShowDialog(this);else await Page57(page,123);
        }
    }
    Form ModulesPage123(){
        var page=new StudioForm117{Text="Luma · Centro de módulos"};
        var before=ids123.Select(edition110.Has).ToArray();
        var after=before.ToArray();
        var buttons=new StudioButton117[8];
        bool busy=false;
        var info=Label51(page,"",5,360,870,65,15,false);info.TextAlign=ContentAlignment.MiddleCenter;
        Action update=()=>{
            int changes=after.Where((v,i)=>v!=before[i]).Count();
            info.Text=changes==0?"Selecciona lo que quieres usar. Para reparar, conserva la selección y prepara el instalador.":
                changes+" cambios pendientes. Al desactivar se conservan datos, programas externos y controladores.";
            for(int n=0;n<8;n++)if(buttons[n]!=null){
                buttons[n].AccessibleName=names123[n]+(after[n]?" activado":" desactivado");
                buttons[n].Invalidate();
            }
        };
        page.Paint+=(o,e)=>{
            Studio117.Heading(e.Graphics,0xe74c,"Centro de módulos",316,665);
            Studio117.Text(e.Graphics,edition110.handheld?"PC DE MANO":"ESCRITORIO",new Rectangle(685,5,192,48),14,Studio117.Sea,true,true);
            Studio117.Text(e.Graphics,"El asistente permite revisar cada cambio. Game Bar requiere un equipo compatible.",new Rectangle(8,425,865,29),14,Studio117.Dim,false,true);
        };
        for(int i=0;i<8;i++){
            int n=i;
            var b=new StudioButton117(page,names123[n],4+221*(n%4),79+139*(n/4),211,128,()=>{
                if(busy)return;
#if LUMA_PARITY
                if(n==3){info.Text="Biblioteca incluida en Luma. Abre Biblioteca desde el menú para jugar.";return;}
#endif
                if(n==7&&before[n]){info.Text="El widget ya está registrado. Para quitarlo usa Aplicaciones instaladas de Windows.";return;}
                after[n]=!after[n];update();
            });
            buttons[i]=b;
            b.RenderContent=(canvas,hot)=>{
                Color t=after[n]?Studio117.Sea:Studio117.Dim;
                Studio117.Plate(canvas,b.ClientRectangle,Studio117.Tint(Studio117.Tile,t,after[n]?14:3),Studio117.Tile,hot?Studio117.Violet:A(90,t),15);
                Studio117.Badge(canvas,icons123[n],15,12,40,t);
                Studio117.Glyph(canvas,after[n]?0xe73e:0xe710,new Rectangle(161,17,37,32),18,t);
                Studio117.Text(canvas,names123[n],new Rectangle(17,55,180,31),18,Studio117.Paper,true);
                Studio117.Text(canvas,ids123[n]=="library"?"Incluida":after[n]?(before[n]?"Seleccionado":"Añadir"):(before[n]?"Desactivar":"Opcional"),new Rectangle(17,87,180,28),14,t,true);
            };
        }
        new StudioButton117(page,"Volver",6,473,139,51,page.Close);
        new StudioButton117(page,"Deshacer cambios",155,473,190,51,()=>{if(!busy){before.CopyTo(after,0);update();}});
        new StudioButton117(page,"Reconectar servicios",355,473,206,51,()=>{if(!busy){Scan80(true);info.Text="Luma vuelve a buscar dispositivos, servicios y bibliotecas.";}});
        var download=new StudioButton117(page,"Preparar instalador",571,473,307,51,()=>{});download.BackColor=Studio117.Tint(Studio117.Tile,Studio117.Violet,35);
        download.Click+=async delegate{
            if(busy||MessageBox.Show(page,"Se guardará una copia local y se descargará el instalador desde GitHub. Esta prueba no tiene firma de editor. Se verificará la huella y se abrirá el asistente para revisar los módulos. Cierra Luma antes de continuar la instalación. ¿Preparar ahora?","Luma · Módulos",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
            busy=true;var tasks=Tasks123(after);info.Text="Descargando y comprobando el paquete…";
            try{
                Snapshot80();
                string exe=await Task.Run(()=>{
                    var channel=Releases80.Query();
                    if(channel==null)return (string)null;
                    var release=channel.current;
                    if(new Version(release.version)<new Version(Releases80.Current))throw new InvalidDataException();
                    return Path.Combine(Releases80.Stage(release),release.files.First().name);
                });
                if(!page.IsDisposed&&page.Visible&&!stop){
                    if(exe==null){info.Text="Aún no hay instalador nativo publicado. Conservas tus módulos actuales.";return;}
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe,"/MERGETASKS=\""+tasks+"\""){UseShellExecute=true});
                    info.Text="Comprueba los módulos del asistente antes de instalar.";
                }
            }catch{if(!page.IsDisposed)info.Text="No se pudo preparar el paquete. Revisa la conexión, el espacio y la copia de perfiles.";}
            finally{busy=false;}
        };
        update();return page;
    }
}
