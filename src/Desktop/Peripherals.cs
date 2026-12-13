using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.Management;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;
using Microsoft.Win32;

partial class Luz
{
    [DllImport("user32.dll",EntryPoint="SystemParametersInfoW",SetLastError=true)]
    static extern bool ReadSetting51(uint id,uint n,out int value,uint flags);
    [DllImport("user32.dll",EntryPoint="SystemParametersInfoW",SetLastError=true)]
    static extern bool WriteSetting51(uint id,uint n,IntPtr value,uint flags);

    volatile Dictionary<string,int> accents51=new Dictionary<string,int>();

    void LoadAccessories51(RegistryKey k)
    {
        foreach(var item in k.GetValue("Accessories51") as string[] ?? new string[0])
        {
            int split=item.LastIndexOf('|'),v;
            if(split>0 && int.TryParse(item.Substring(split+1),out v)) accents51[item.Substring(0,split)]=v;
        }
    }
    int Option51(string key51,int fallback)
    {
        int v;
        return accents51.TryGetValue(key51,out v)?v:fallback;
    }
    void Adjust51(string device,int value)
    {
        var data=new Dictionary<string,int>(accents51);
        data[device]=value;
        accents51=data;
        Save();wake.Set();
    }
    Color[] DeviceColor51(Motor.Accessory d,Color global)
    {
        int color=Option51(d.Key,-1),level=Math.Min(100,Math.Max(0,Option51(d.Key+"#level",100)));
        if(!enabled)return new[]{Color.Black};
        var fallback=Scale(color<0?global:Scale(C(color),brightness),level);
        if(d.Addresses==null)d.Addresses=Enumerable.Range(0,d.Count).Select(i=>LedKey51(d,i)).ToArray();
        var data=accents51;
        var result=new Color[d.Count];
        for(int i=0;i<result.Length;i++){
            int rgb;
            result[i]=data.TryGetValue(d.Addresses[i],out rgb)?Scale(Scale(C(rgb),brightness),level):fallback;
        }
        return result;
    }
    internal static string[] Inputs51()
    {
        var result=new HashSet<string>();
        using(var q=new ManagementObjectSearcher("SELECT Name,PNPClass,PNPDeviceID FROM Win32_PnPEntity WHERE Present=True AND (PNPClass='Keyboard' OR PNPClass='Mouse')"))
        using(var list=q.Get())
        foreach(ManagementObject entry in list)
        using(entry)
        {
            string id=(string)entry["PNPDeviceID"]??"";
            var match=System.Text.RegularExpressions.Regex.Match(id,@"VID_([0-9A-F]{4})&PID_([0-9A-F]{4})",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            string vendor=match.Groups[1].Value.ToUpperInvariant();
            var brands=new Dictionary<string,string>{{"046D","Logitech"},{"05AC","Apple"},{"1532","Razer"},{"1B1C","Corsair"},{"1038","SteelSeries"},{"0951","Kingston"},{"045E","Microsoft"},{"0B05","ASUS"},{"03F0","HP"},{"04D9","Holtek"},{"0D8C","C-Media"}};
            string name=match.Success?(brands.ContainsKey(vendor)?brands[vendor]:"USB "+vendor)+" · "+match.Groups[2].Value:(string)entry["Name"];
            result.Add(((string)entry["PNPClass"]=="Keyboard"?"Teclado":"Ratón")+"   /   "+name);
        }
        return result.OrderBy(s=>s).ToArray();
    }
    Form peripherals51;
    void Devices51()
    {
        if(peripherals51!=null&&!peripherals51.IsDisposed){peripherals51.Activate();return;}
        var d=peripherals51=new Form {Text="Luma   ·   Periféricos",BackColor=C(0x10121d),ForeColor=Color.White,ClientSize=new Size(884,Math.Min(724,Math.Max(560,Screen.PrimaryScreen.WorkingArea.Height-52))),
            StartPosition=FormStartPosition.CenterScreen,MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedSingle,AutoScaleMode=AutoScaleMode.None,Icon=Icon};
        var menu=new Panel{Dock=DockStyle.Left,Width=206,BackColor=C(0x171a28)};
        var body=new Panel{Bounds=new Rectangle(228,94,650,d.ClientSize.Height-104),AutoScroll=true};
        d.Controls.Add(menu);d.Controls.Add(body);
        var title=Label51(d,"",234,22,530,35,23,true);
        var caption=Label51(d,"",235,62,610,21,13,false);
        Mark53(menu,0xe793,22);
        Label51(menu,"Luma",61,21,136,35,27,true).ForeColor=C(0xc3b6ff);
        Label51(menu,"PERIFÉRICOS",26,60,160,22,11,false);
        Label51(menu,"LUMA HUB   /   5.2.1",24,d.ClientSize.Height-49,170,26,11,false);
        var pages51=new[]{"Accesorios RGB","Audífonos","Micrófonos","Ajustes","Botones y teclas","Mi equipo"};
        var glyphs=new[]{0xe793,0xe7f6,0xe720,0xe765,0xe945,0xe7f4};
        var buttons=new List<Button>();
        var stripe=new Panel{BackColor=C(0x87e9df),Size=new Size(4,30)};menu.Controls.Add(stripe);
        int page51=0;
        Action cleanup=null;
        Action<int> showPage=null;
        showPage=i=>{
            page51=i;
            stripe.Location=new Point(4,120+i*56);
            if(cleanup!=null){cleanup();cleanup=null;}
            body.AutoScrollPosition=Point.Empty;
            while(body.Controls.Count>0)body.Controls[0].Dispose();
            for(int j=0;j<buttons.Count;j++)buttons[j].BackColor=j==i?C(0x443b70):menu.BackColor;
            title.Text=pages51[i];title.ForeColor=C(0xe1dbff);
            caption.Text=new[]{"Elige qué luces siguen a Luma y ajusta el color de cada accesorio.","Control independiente de salidas de audio activas en Windows.","Nivel de entrada y silencio por dispositivo. Sin grabación.","Ajustes de Windows compartidos por todos tus dispositivos.","Selecciona un control y combina hasta seis acciones. Verde indica una asignación.","Inventario local · la disponibilidad de controles depende de cada modelo."}[i];
            if(i==0)Lights51(body,()=>showPage(0),()=>showPage(4));
            else if(i==3)Pointer51(body);
            else if(i==4)MacroView51(body);
            else if(i==5)ShowInventory511(body);
            else cleanup=Sound51(body,i==2);
        };
        for(int i=0;i<pages51.Length;i++){
            int n=i;
            var b=Btn51(menu,pages51[i],12,112+56*i,182,46,()=>showPage(n));
            b.Padding=new Padding(42,0,0,0);b.TextAlign=ContentAlignment.MiddleLeft;
            b.Paint+=(o,e)=>{using(var ft=new Font("Segoe MDL2 Assets",18,GraphicsUnit.Pixel))e.Graphics.DrawString(((char)glyphs[n]).ToString(),ft,Brushes.Lavender,12,12);};
            buttons.Add(b);
        }
        Btn51(d,"Actualizar",751,24,108,36,()=>{rescan=true;wake.Set();showPage(page51);});
        d.FormClosed+=(o,e)=>{if(cleanup!=null)cleanup();peripherals51=null;d.Dispose();};
        showPage(0);d.Show();
    }
    static Label Label51(Control p,string s,int x,int y,int width,int h,int size,bool bold)
    {
        var t=new Label{Text=s,Bounds=new Rectangle(x,y,width,h),AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft,
            UseMnemonic=false,ForeColor=bold?Color.White:C(0xb8bfdc),Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel)};
        p.Controls.Add(t);return t;
    }
    static Button Btn51(Control p,string s,int x,int y,int w,int h,Action a)
    {
        var b=new Button{Text=s,Bounds=new Rectangle(x,y,w,h),BackColor=C(0x303550),ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,
            Font=new Font("Segoe UI",14,FontStyle.Bold,GraphicsUnit.Pixel)};
        b.FlatAppearance.BorderSize=0;b.FlatAppearance.MouseOverBackColor=C(0x504775);
        b.Click+=(o,e)=>{try{a();}catch(Exception ex){MessageBox.Show(p.FindForm(),ex.Message,"Luma");}};
        Soft53(b);p.Controls.Add(b);return b;
    }
    static Panel Card51(Control p,int y,int h)
    {
        var c=new Panel{Bounds=new Rectangle(5,y,616,h),BackColor=C(0x1c2031)};
        Radius53(c,16);p.Controls.Add(c);return c;
    }
    static TrackBar Slider51(Control c,int y,int min,int max,int value,Action<int> change)
    {
        var t=new TrackBar{Bounds=new Rectangle(14,y,374,36),Minimum=min,Maximum=max,Value=Math.Max(min,Math.Min(max,value)),TickStyle=TickStyle.None};
        var val=Label51(c,t.Value+(max==100?" %":""),392,y,64,25,14,true);
        t.ValueChanged+=(o,e)=>val.Text=t.Value+(max==100?" %":"");
        t.Scroll+=(o,e)=>{try{change(t.Value);}catch{t.Enabled=false;val.Text="Error";}};
        c.Controls.Add(t);return t;
    }
    void Lights51(Control body,Action refresh51,Action openMap)
    {
        int y=0;
        var head=Card51(body,y,108);
        Label51(head,"Equipo   ·   "+(counts.Sum()+ramLeds)+" LED en zonas principales",18,10,438,28,17,true);
        Btn51(head,"Configurar botones y teclas  ›",15,37,302,29,openMap).BackColor=C(0x574694);
        Btn51(head,"Ver zonas",462,23,134,37,()=>{peripherals51.Close();Reveal();Tab42(0);});
        Zones52(head);y+=120;
        foreach(var device in found.Where(v=>v.Direct || !Motor.names.Contains(v.Name))){
            var item=device;
            bool sync=linked.Contains(item.Key);
            var c=Card51(body,y,item.Direct&&sync?161:83);
            Accessory52(c,item,sync);
            Label51(c,item.Name.Replace(" Wireless RGB Mechanical Gaming Keyboard","").Replace(" Wireless Gaming Mouse"," · Ratón inalámbrico"),145,8,297,34,14,true);
            Label51(c,item.Count+" LED    /    "+(item.Direct?(sync?"Vinculado":"Disponible"):item.Manual?"Color manual · guardado automático":"Solo detección · sin modo Direct"),145,39,297,25,12,false);
            if(item.Manual)Btn51(c,"Mapa de luces",448,19,149,37,()=>{Map51(item);c.Invalidate(true);});
            if(item.Direct){
                Btn51(c,sync?"Desvincular":"Vincular",461,19,135,37,()=>{
                    var links=new HashSet<string>(linked);if(!links.Add(item.Key))links.Remove(item.Key);
                    linked=links.ToArray();Save();wake.Set();refresh51();
                });
                if(sync){
                    int rgb=Option51(item.Key,-1);
                    Slider51(c,72,0,100,Option51(item.Key+"#level",100),level=>{Adjust51(item.Key+"#level",level);c.Invalidate(true);});
                    Btn51(c,"Seguir a Luma",18,112,145,35,()=>{Adjust51(item.Key,-1);refresh51();}).BackColor=rgb<0?C(0x594790):C(0x303550);
                    Btn51(c,"Color propio",175,112,140,35,()=>{
                        using(var picker=new ColorDialog{FullOpen=true,Color=C(rgb<0?normal:rgb)})
                        if(picker.ShowDialog(peripherals51)==DialogResult.OK){Adjust51(item.Key,picker.Color.ToArgb()&0xffffff);refresh51();}
                    });
                    Btn51(c,"Mapa de luces",422,112,172,35,()=>{Map51(item);c.Invalidate(true);});
                    c.Controls.Add(new Panel{Bounds=new Rectangle(330,112,49,35),BackColor=C(rgb<0?normal:rgb)});
                }
            }
            y+=c.Height+12;
        }
        if(y==120)Label51(body,"Sin accesorios RGB adicionales. Conecta un dispositivo compatible y actualiza.",9,y,590,62,14,false);
    }
    static Action Sound51(Panel body,bool capture)
    {
        var items=new List<MMDevice>();var ticks=new List<Action>();
        var clock=new Timer{Interval=160};
        var e=new MMDeviceEnumerator();
        int y=0;
        try{
            foreach(var endpoint in e.EnumerateAudioEndPoints(capture?DataFlow.Capture:DataFlow.Render,DeviceState.Active)){
                var dev=endpoint;items.Add(dev);
                var card51=Card51(body,y,130);y+=143;
                try{
                    Mark53(card51,capture?0xe720:0xe7f6,8);
                    Label51(card51,dev.FriendlyName,60,10,535,29,16,true);
                    var v=dev.AudioEndpointVolume;
                    var slider=Slider51(card51,54,0,100,(int)Math.Round(100*v.MasterVolumeLevelScalar),n=>v.MasterVolumeLevelScalar=n/100f);
                    var toggle=Btn51(card51,"Silenciar",465,48,133,37,()=>v.Mute=!v.Mute);
                    var bar=new Panel{Bounds=new Rectangle(20,100,573,6),BackColor=C(0x373d56)};
                    var peak=new Panel{Height=6,Width=0,BackColor=C(0x69e7ce)};bar.Controls.Add(peak);card51.Controls.Add(bar);
                    ticks.Add(()=>{
                        try{
                            bool mute=v.Mute;
                            toggle.Text=mute?"Activar":"Silenciar";
                            toggle.BackColor=mute?C(0x803752):C(0x373a56);
                            if(!slider.Capture)slider.Value=Math.Max(0,Math.Min(100,(int)Math.Round(100*v.MasterVolumeLevelScalar)));
                        }catch{toggle.Enabled=slider.Enabled=false;toggle.Text="Desconectado";}
                        try{peak.Width=(int)(bar.Width*dev.AudioMeterInformation.MasterPeakValue);}catch{peak.Width=0;}
                    });
                }catch{Label51(card51,"El controlador no permite modificar este nivel.",18,68,540,25,14,false);}
            }
        }catch{Label51(body,"Windows no pudo consultar los dispositivos.",12,y,580,40,15,false);y+=50;}
        if(y==0)Label51(body,"Conecta un dispositivo de audio y pulsa Actualizar.",12,20,570,45,15,false);
        clock.Tick+=(o,args)=>{foreach(var tick in ticks)tick();};clock.Start();
        return ()=>{clock.Stop();clock.Dispose();foreach(var dev in items)dev.Dispose();e.Dispose();};
    }
    static void Pointer51(Panel body)
    {
        int y=0;
        uint[] read={112,10,22,104},write={113,11,23,105};
        string[] names={"Velocidad del puntero","Repetición del teclado","Espera de repetición","Líneas por desplazamiento"};
        for(int i=0;i<4;i++){
            int v,n=i;
            if(!ReadSetting51(read[i],0,out v,0))continue;
            var card51=Card51(body,y,94);y+=105;
            Mark53(card51,i==0||i==3?0xe962:0xe765,6);
            Label51(card51,names[i],60,7,520,27,15,true);
            var slider=Slider51(card51,48,new[]{1,0,0,1}[i],new[]{20,31,3,20}[i],v,val=>{});
            Btn51(card51,"Aplicar",469,37,127,36,()=>{
                if(!WriteSetting51(write[n],n==0?0:(uint)slider.Value,n==0?(IntPtr)slider.Value:IntPtr.Zero,3))
                    throw new InvalidOperationException("Windows rechazó el ajuste.");
                int current;
                if(!ReadSetting51(read[n],0,out current,0)||current!=slider.Value)throw new InvalidOperationException("El ajuste no se pudo verificar.");
                card51.Controls.OfType<Button>().First().Text="Aplicado";
            });
            slider.Scroll+=(sender,args)=>card51.Controls.OfType<Button>().First().Text="Aplicar";
        }
        var inputs=Label51(body,"Buscando interfaces…",12,y,580,38,14,true);
        System.Threading.Tasks.Task.Factory.StartNew(()=>Inputs51()).ContinueWith(t=>{
            if(body.IsDisposed||inputs.IsDisposed)return;
            inputs.Text="Interfaces HID detectadas";
            if(t.IsFaulted){inputs.Text="Inventario no disponible";return;}
            int pos=y+40;
            foreach(string name in t.Result){Label51(body,name,14,pos,560,28,14,false);pos+=30;}
        },System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext());
    }
}
