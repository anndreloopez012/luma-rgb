using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

partial class Luz
{
    // Detached controls, simulated reports and no message pump, registration,
    // registry access, synthetic keyboard events or physical devices.
    internal static void TestMapPulse131(Action<bool,string> check){
        using(var host=new Luz(new Size(920,625)))
        using(var panel=new Panel()){
            var lit=new HashSet<int>();
            int captures=0;
            host.WatchPulses131(panel,(id,down)=>{if(down)lit.Add(id);else lit.Remove(id);},
                ()=>true,vk=>{captures++;return true;});
            check(!host.PulseListening131&&!host.mouseBound51,"El panel oculto no registra el ratón");
            host.PulseListening131=true;
            var observer=host.pulses131;
            var a=new IntPtr(1);var b=new IntPtr(2);
            observer.Raw(a,0x155,0);
            observer.Raw(b,1,0);
            check(lit.SetEquals(new[]{11,12,13,14,15}),"Cinco botones simultáneos");
            observer.Raw(a,0x2aa,0);
            observer.Expire(long.MaxValue);
            check(lit.SetEquals(new[]{13}),"Soltar un ratón no apaga el otro");
            host.ClearRawPulses131(b);
            observer.Expire(long.MaxValue);
            check(lit.Count==0,"Desconexión del ratón");
            observer.Raw(a,1024,120);observer.Raw(a,1024,-120);
            observer.Raw(a,2048,120);observer.Raw(a,2048,-120);
            observer.Expire(0);
            check(lit.SetEquals(new[]{16,17,18,19}),"Giro e inclinación de rueda");
            host.SignalAssignment131(20,true);host.SignalAssignment131(25,true);
            observer.Expire(long.MaxValue);
            check(lit.SetEquals(new[]{20,25}),"G4 y G7 mantenidos tras el giro");
            host.ClearSpecialPulses131();
            observer.Expire(long.MaxValue);
            check(lit.Count==0,"Desconexión del G604");
            host.extraDevices53[a]=new ExtraMouse53{device="fixture",count=17};
            host.extraLinks53[ExtraFirst53]="fixture";
            host.extraLinks53[ExtraFirst53+1]="other";
            host.ListenExtra53(a,0x10060);
            check(lit.SetEquals(new[]{ExtraFirst53,ExtraFirst53+11}),"B6 y B17 del ratón correcto");
            host.ListenExtra53(a,0);
            observer.Expire(long.MaxValue);
            check(lit.Count==0,"Se sueltan los botones extra");
            host.armed51.Add(0);
            var message=Message.Create(IntPtr.Zero,0x100,new IntPtr(65),IntPtr.Zero);
            check(!observer.PreFilterMessage(ref message)&&host.PulseHotkey131(0)&&captures==0&&lit.Count==0,
                "El panel sin foco ignora las teclas y no dispara macros");
            panel.Dispose();
            check(!host.PulseListening131&&host.pulses131==null,"Al cerrar se retira el observador");
        }
    }
}
