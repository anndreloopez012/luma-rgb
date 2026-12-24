using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;
using Microsoft.Win32;

partial class Luz
{
    void IdentifyMouse53(Label status,Action changed)
    {
        if(detected53!=null)return;
        if(!mouseBound51)mouseBound51=Register53(2,true);
        if(!mouseBound51){status.Text="Sin acceso al ratón";return;}
        status.Text="Pulsa la rueda del G604";
        identify53=DateTime.UtcNow.AddSeconds(12);
        var timer=new Timer{Interval=12000};
        Action end=()=>{timer.Stop();timer.Dispose();detected53=null;};
        timer.Tick+=delegate{end();Bind51();if(!status.IsDisposed){changed();status.Text="Sin detectar · Reintenta";}};
        EventHandler cancel=delegate{if(detected53!=null){end();Bind51();}};
        status.Disposed+=cancel;
        timer.Disposed+=delegate{status.Disposed-=cancel;};
        detected53=pid=>{
            if(!IdentifyReceiver53(pid)){status.Text="Usa el G604 por LIGHTSPEED";return;}
            end();
            try{
                using(var k=Registry.CurrentUser.CreateSubKey(key))k.SetValue("MouseReceiver53",pid);
                receiver53=(uint)pid;
                SetSpecial53(true);
            }catch{Bind51();changed();status.Text="No se pudo activar";return;}
            changed();
        };
        timer.Start();changed();
    }
    void MacroView51(Panel body,bool keyboard=false)
    {
        var studio=new Studio132(this,Math.Max(434, Math.Min(642,body.ClientSize.Height-2)));
        body.Controls.Add(studio);
        studio.Start(keyboard);
    }
}
