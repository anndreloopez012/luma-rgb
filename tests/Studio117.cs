using System;
using System.Linq;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Reflection;

partial class Luz {
    internal static void CheckStudio117(Action<bool,string> check){
        string dir=Environment.GetEnvironmentVariable("LUMA_REVIEW110");
        string doc=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"..","docs","Guia-Luma.txt");
        if(!File.Exists(doc))doc=Path.Combine(Environment.CurrentDirectory,"docs","Guia-Luma.txt");
        if(!File.Exists(doc))throw new FileNotFoundException(doc);
        var manual=File.ReadAllText(doc);
        int captions=0;
        Studio117.Measure=(s,r,m)=>{
            captions++;
            if(m.Width>r.Width||m.Height>r.Height)throw new Exception("Recorte: "+s+" · "+r.Size+" / "+m);
        };
        try{
            Action<Form,string> scan=(view,name)=>{
                var requested=view.ClientSize;
                view.FormBorderStyle=FormBorderStyle.None;
                view.ShowInTaskbar=false;
                view.StartPosition=FormStartPosition.Manual;
                view.Location=new Point(-4100,25);view.Show();Application.DoEvents();
                foreach(var group in view.Controls.OfType<Panel>().Cast<Control>().Concat(new Control[]{view})){
                    var visible=group.Controls.OfType<Button>().Where(b=>b.Visible).ToArray();
                    for(int i=0;i<visible.Length;i++){
                        var b=visible[i];
                        check(b.Left>=0&&b.Right<=group.ClientSize.Width&&(group is Panel&&((Panel)group).AutoScroll||b.Bottom<=group.ClientSize.Height),"Botón en su contenedor "+b.AccessibleName);
                        for(int j=0;j<i;j++)if(b.Bounds.IntersectsWith(visible[j].Bounds))throw new Exception("Overlap "+b.Text);
                    }
                }
                if(view.ClientSize!=requested){view.WindowState=FormWindowState.Normal;view.ClientSize=requested;}
                using(var bmp=new Bitmap(view.Width,view.Height)){
                    view.DrawToBitmap(bmp,view.ClientRectangle);
                    if(name=="guide117"&&!String.IsNullOrEmpty(dir))using(var g=Graphics.FromImage(bmp)){var dc=g.GetHdc();try{Capture59(view.Handle,dc,2);}finally{g.ReleaseHdc(dc);}}
                    if(!String.IsNullOrEmpty(dir)&&Directory.Exists(dir))bmp.Save(Path.Combine(dir,name+".png"),System.Drawing.Imaging.ImageFormat.Png);
                }
                foreach(var b in view.Controls.OfType<Panel>().SelectMany(p=>p.Controls.OfType<StudioButton117>())){
                    using(var bmp=new Bitmap(b.Width,b.Height))b.DrawToBitmap(bmp,b.ClientRectangle);
                }
            };
            using(var app=new Luz(new Size(920,625))){
                app.edition110=new Edition110("handheld","lighting,controllers,emulators,stream,playnite,mobile,saves");
                var plan=NightPlan145.Read("2,22,7,15,25,35");
                check(plan.Active(22)&&plan.Active(0)&&plan.Active(6)&&!plan.Active(7)&&!plan.Active(21),"Cruce de medianoche");
                check(NightPlan145.Read(plan.Encode()).sound==25&&NightPlan145.Read("2,9,11,5,5,5").Active(10),"Horario diurno y límites");
                check(NightPlan145.Read("2,0,0,0,0,0").mode==0&&!NightPlan145.Read("x").Active(2),"Horario inválido desactivado");
                check(RestoreNight145("A","A",25,25)&&!RestoreNight145("A","B",25,25)&&!RestoreNight145("A","A",25,15),"Prioridad al cambio manual");
                check(Pins129("4,9,7,3").SequenceEqual(new[]{4,9,7,3})&&Pins129("1,1,6,-1")[0]==0,"Preferencias de inicio");
                using(var home=new StartPage129(app,true))scan(home,"inicio129");
                foreach(bool big in new[]{false,true}){
                    large129=big;
                    using(var night=app.NightView145())scan(night,"noche145-"+big);
                    using(var safe=SafeWindow140())scan(safe,"seguro140-"+big);
                    using(var pref=app.PreferencesPage129())scan(pref,"personalizar129-"+big);
                }
                large129=false;
                using(var transfer=app.TransferView125())scan(transfer,"transfer125");
                using(var modules=app.ModulesPage123())scan(modules,"modules123");
                check(Tasks123(new[]{true,false,true,false,true,false,true,false})=="mobile,!rgb,mando,!playnite,stream,!saves,emulators,!widgets","Conservar selección sin activar controladores");
                check(!app.Steps123().Any(x=>x.id=="steam"||x.id=="discord"),"Asistente sin servicios secundarios");
                app.edition110=new Edition110("desktop","mobile");
                check(String.Join(",",app.Steps123().Select(x=>x.id))=="audio,mobile","Asistente adaptado a móvil");
                app.edition110=new Edition110("handheld","lighting,controllers,emulators,stream,playnite,mobile,saves");
                for(int i=0;i<4;i++)using(var menu=new ExplorePage115(app.Sections115(),i)){
                    scan(menu,"menu117-"+i);
                    if(i==0){
                        var search=menu.Controls.OfType<Panel>().SelectMany(p=>p.Controls.OfType<TextBox>()).Single();
                        search.Text="a";Application.DoEvents();scan(menu,"results117");
                        search.Text="auriculares";Application.DoEvents();scan(menu,"audio-search117");
                    }
                }
            }
            using(var reader=new Reader117(manual)){
                scan(reader,"guide117");
                var query=reader.Controls.OfType<TextBox>().Single();
                var content=reader.Controls.OfType<RichTextBox>().Single();
                query.Text="sincronia";((Button)reader.AcceptButton).PerformClick();
                check(content.SelectedText.ToLowerInvariant()=="sincronía","Búsqueda en todo el manual");
                query.Text="";foreach(var chapter in reader.Controls.OfType<Panel>().Single().Controls.OfType<Button>()){
                    chapter.PerformClick();Application.DoEvents();reader.Refresh();
                    check(content.TextLength>0&&content.WordWrap,"Tema legible "+chapter.Text);
                }
            }
            check(captions>=110,"Títulos y controles visibles");
            Console.WriteLine("Studio 13.0 | "+captions+" mediciones de texto");
        }finally{Studio117.Measure=null;}
    }
}
