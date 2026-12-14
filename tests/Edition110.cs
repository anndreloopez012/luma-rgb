using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
partial class Luz{
    internal static void TestEdition110(Action<bool,string> check){
        var old=new Edition110(null,null);
        check(!old.handheld&&old.Has("mobile")&&old.Has("lighting"),"Compatibilidad previa");
        var mini=new Edition110("handheld","controllers,stream");
        check(mini.handheld&&mini.Has("stream")&&!mini.Has("mobile")&&!mini.Has("lighting")&&!mini.Has("control"),"Edición mínima");
        int mode=1,writes=0;
        Func<int,bool> apply=i=>{mode=i;writes++;return true;};
        check(!Power110.Change(-1,1,apply,()=>0)&&!Power110.Change(0,3,apply,()=>0)&&writes==0,"Sin escritura no admitida");
        check(Power110.Change(1,0,apply,()=>mode)&&writes==1&&mode==0,"Relectura del modo del sistema");
        check(!Power110.Change(0,2,apply,()=>0)&&writes==3&&mode==0,"Deshacer cambio no confirmado");
        check(!Power110.Change(1,2,apply,()=>mode)&&writes==3,"Se respeta un cambio externo");
        string preview=Environment.GetEnvironmentVariable("LUMA_REVIEW110");
        foreach(bool handheld in new[]{false,true})using(var f=new Luz(new Size(920,625)))using(var img=new Bitmap(920,625))using(var dc=Graphics.FromImage(img)){
            f.edition110=new Edition110(handheld?"handheld":"desktop","lighting,controllers,emulators,stream,playnite,mobile,saves");
            f.desktopTab=4;f.modules110=true;
            for(int i=0;i<(handheld?3:1);i++){
                f.energy110=i>0;f.ac110=i==1?2:-1;f.dc110=i==1?0:-1;f.powerMessage110="Vista de prueba    ·    Batería   72 %";
                f.OnPaint(new PaintEventArgs(dc,f.ClientRectangle));
                check(f.hits.Count>=10&&f.hits.All(x=>f.ClientRectangle.Contains(x.Item1)),"Controles visibles");
                if(!String.IsNullOrEmpty(preview)&&Directory.Exists(preview))
                    img.Save(Path.Combine(preview,(handheld?"handheld":"desktop")+i+".png"),System.Drawing.Imaging.ImageFormat.Png);
            }
        }
    }
}
