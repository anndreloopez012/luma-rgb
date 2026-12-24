using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
partial class Luz{
    sealed partial class Sheet154 {
        void CheckMatch156(Action<bool,string> check){
            string dir=Environment.GetEnvironmentVariable("LUMA_REVIEW110");
            string guide="<a class=\"workshopItemCollection ugc\" href=\"https://steamcommunity.com/sharedfiles/filedetails/?id=102\" data-appid=\"474\"><div class=\"workshopItemTitle\">A &amp; B</div></a>";
            var items=Community156.List("474",guide+guide);
            check(items.Count==1&&items[0].title=="A & B","Guías del juego correcto, sin duplicados");
            check(Community156.List("485",guide).Count==0&&Community156.List("474",guide.Replace("steamcommunity.com","example.com")).Count==0,"Solo enlaces de comunidad validados");
            string body="<div data-appid=\"474\"></div><div class=\"subSectionTitle\">Ruta</div><div class=\"subSectionDesc\"><div>Origen</div>Llegada</div><div>Ignorar</div>";
            var clean=Community156.Read("474",body);
            check(clean.Contains("Ruta")&&clean.Contains("Llegada")&&!clean.Contains("<")&&!clean.Contains("Ignorar")&&Community156.Read("987",body)=="","Solo texto del apartado solicitado");
            check(Community156.Game("https://steamcommunity.com/app/474/guides/")=="474"&&Community156.Game("https://example.com/app/474/guides/")=="","AppID solo para el host permitido");
            var demo=new GameData156 { title="El viaje de las estrellas · Crónicas del horizonte",store="PC",platform="Windows",
                started=DateTime.UtcNow.AddMinutes(-36).Ticks,seconds=8700,total=34,unlocked=11,guide="",notes="Guarda en el refugio antes de volver al observatorio.",description="Explora el archipiélago y reconstruye el mapa de la bóveda celeste. Cada isla conserva una constelación y las coordenadas de la siguiente.",
                awards=Enumerable.Range(0,15).Select(i=>new GameData156.Award156{name="Exploración "+(i+1),unlocked=i<11,description="Encuentra una señal en la noche de la estación.",hidden=i==12}).ToArray()};
            data156=demo;verified156=true;
            Select156(0);Navigate(Keys.Down);Navigate(Keys.Down);
            check(rail156&&destination156==2,"Navegar por la columna principal");
            Navigate(Keys.Right);check(!rail156&&entries[selected].id=="resume","Derecha devuelve al juego");
            check(tags156.SequenceEqual(entries.Select(t=>t.id)),"Las seis acciones de la sesión");
            foreach(int height in new[]{720,1080,1440}){
                int w=(int)(height*MatchWidth/H);
                MaximumSize=MinimumSize=Size.Empty;ClientSize=new Size(w,height);
                Func<float,float,PointF> hit=(x,y)=>Cursor156(new Point((int)(x*height/H),(int)(y*height/H)));
                for(int i=0;i<9;i++)check(SideAt156(hit(110,i==0?120:210+(i-1)*71))==i,"Destino "+height+" "+i);
                for(int i=0;i<6;i++)check(CommandAt156(hit(630,Start156+i*Row156+30))==i,"Acción "+height+" "+i);
            }
            Action<string> review=name=>{
                using(var b=new Bitmap(902,900))
                using(var g=Graphics.FromImage(b)){
                    DrawPanel(g,b.Width,b.Height,true);
                    if(!String.IsNullOrEmpty(dir))b.Save(Path.Combine(dir,"partida-"+name+".png"),System.Drawing.Imaging.ImageFormat.Png);
                }
            };
            Navigate(Keys.Up);check(entries[selected].id=="quit","Una pulsación arriba para salir");
            review("salir");
            Navigate(Keys.X);check(page==""&&note!="","No finalizar procesos sin verificar");
            Navigate(Keys.Down);review("inicio");
            for(int i=2;i<5;i++){
                Choose(i);Navigate(Keys.Enter);check(article156==tags156[i],"Abrir sin cambiar de ventana "+article156);
                review(article156);
                if(i==3){
                    check(readPages156>1,"Lista paginada");
                    Navigate(Keys.Down);check(readAt156==1,"Leer logros con la cruceta");
                }
                Navigate(Keys.Escape);check(selected==i&&article156=="","B conserva el foco");
            }
            Sub("quit");check(entries[selected].id=="cancel","Nunca se enfoca finalizar por defecto");review("confirmar");
            Navigate(Keys.Escape);check(entries[selected].id=="quit","B conserva cerrar");
            data156=null;DropReader156();review("sin-datos");
            Select156(8);Navigate(Keys.Enter);check(page=="system","Energía durante la sesión");
            Navigate(Keys.Escape);check(page==""&&rail156&&destination156==8,"Energía vuelve al lateral");
            Part156(false);Choose(0);
            Switch(true);check(entries.Any(item=>item.id=="matchexit"),"Cerrar juego también está en la derecha");
            Choose(entries.FindIndex(item=>item.id=="matchexit"));Navigate(Keys.Enter);
            check(Match156&&page==""&&note!="","El acceso rápido vuelve a comprobar el proceso");
            note="";
        }
    }
}
