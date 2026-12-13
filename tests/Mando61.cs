// Standalone QA entry point for desktop builds. All profile operations use
// in-memory delegates. A child Form in a test Panel never opens a desktop app.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

partial class Luz {
    internal static void VerifyMando61(string folder){
        Action<bool,string> check=(ok,why)=>{if(!ok)throw new Exception("Mando · "+why);};
        check(PadLayout61("xbox")=="ABXY"&&PadLayout61("ps")=="ABXY"&&PadLayout61("switch")=="BAYX","presets");
        check(PadFile61(@"C:\Games\Race.Test.EXE")=="Race.Test"&&PadFile61(@"C:\Games\Race.exe.lnk")==""&&PadFile61("bad.bat")=="","only game basenames");
        foreach(var code in new[]{"switch","xbox","ps","YXBA"})
        for(int i=0;i<4;i++)foreach(char c in "ABXY"){
            string value=PadSwap61(code,i,c);
            check(value[i]==c&&value.Distinct().Count()==4&&PadSwap61(value,i,PadLayout61(code)[i])==PadLayout61(code),"swap");
        }
        var values=new Dictionary<string,string>{{"","xbox"}};
        var outputs=new HashSet<string>();
        int calibrated=0;bool fail=false;
        string title="Orión y las constelaciones del hemisferio sur";
        using(var host=new Panel{Size=new Size(884,542)})
        using(var page=new PadPage61(()=>new[]{title,"Horizonte","horizonte","Rally & Drift"},
            key=>values.ContainsKey(key)?values[key]:"",(key,value)=>{if(fail)throw new IOException();values[key]=value;},
            key=>outputs.Contains(key),(key,on)=>{if(on)outputs.Add(key);else outputs.Remove(key);},
            ()=>"Manba conectado  ·  Switch",()=>calibrated++)){
            page.TopLevel=false;page.FormBorderStyle=FormBorderStyle.None;page.ClientSize=host.Size;
            host.Controls.Add(page);host.CreateControl();page.Show();
            Func<string,Button> get=key=>page.Controls.OfType<Button>().Single(b=>b.Name==key);
            Action<string> click=key=>{var b=get(key);check(b.Enabled&&b.Visible,key+" disabled");b.PerformClick();};
            Action<string> snap=name=>{
                page.PerformLayout();
                foreach(var b in page.Controls.OfType<Button>().Where(b=>b.Visible))
                    check(page.ClientRectangle.Contains(b.Bounds)&&b.AccessibleName!="",b.Name+" bounds");
                if(folder==null)return;
                using(var bmp=new Bitmap(page.Width,page.Height)){
                    page.DrawToBitmap(bmp,page.ClientRectangle);bmp.Save(Path.Combine(folder,name+".png"));
                }
            };
            snap("mando-xbox");check(!get("virtual").Visible,"general is not per-game");
            click("preset1");snap("mando-ps");check(values[""]=="ps","PS legend");
            click("preset2");check(values[""]=="switch","Nintendo layout");
            click("profile");snap("mando-picker");
            var panel=page.Controls.Find("profiles",false).Single();
            var filter=panel.Controls.OfType<Panel>().Single().Controls.OfType<TextBox>().Single();
            var list=panel.Controls.OfType<ListBox>().Single();
            check(list.Items.Count==4,"deduplicate");
            filter.Text="constel";check(list.Items.Count==1&&(string)list.Items[0]==title,"filtered profile");
            typeof(PadPage61).GetMethod("ChooseProfile",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(page,new object[]{0});
            check(get("virtual").Visible&&get("face0").AccessibleName.EndsWith("B"),"inherit");
            click("virtual");snap("mando-switch");
            check(outputs.SetEquals(new[]{title}),"virtual game only");
            click("face1");click("output3");snap("mando-custom");
            check(values[title]=="BYAX"&&values[""]=="switch","game isolated");
            click("reset");check(values[title]==""&&outputs.Contains(title),"restore inherited");
            click("undo");check(values[title]=="BYAX","undo");
            click("calibrate");check(calibrated==1,"calibration");
            fail=true;click("preset0");check(values[title]=="BYAX"&&get("face0").AccessibleName.EndsWith("B"),"save error");
            snap("mando-failure");
        }
        Console.WriteLine("PASS Mando · 64 swaps, profiles, virtual output, recovery and layout");
    }
}
class MandoReview61 {
    [STAThread] static void Main(string[] args){
        Application.EnableVisualStyles();Luz.VerifyMando61(args.Length==0?null:args[0]);
    }
}
