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
        var fallback=Scale(color<0?global:Scale(C(color),NightCap145(brightness)),level);
        if(d.Addresses==null)d.Addresses=Enumerable.Range(0,d.Count).Select(i=>LedKey51(d,i)).ToArray();
        var data=accents51;
        var result=new Color[d.Count];
        for(int i=0;i<result.Length;i++){
            int rgb;
            result[i]=data.TryGetValue(d.Addresses[i],out rgb)?Scale(Scale(C(rgb),NightCap145(brightness)),level):fallback;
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
        return result.GroupBy(s=>s.Substring(s.IndexOf('/')+1).Trim()).Select(q=>q.Key+"   ·   "+
            (q.Count()>1?"Receptor de entrada":q.First().Split('/')[0].Trim())).OrderBy(s=>s).ToArray();
    }
    Form peripherals51;
    void Devices51(){OpenDevices154(0);}
    void Teclado154(){OpenDevices154(4);}
    async void OpenDevices154(int initialPage)
    {
        if(!Start57(5))return;
        if(peripherals51!=null&&!peripherals51.IsDisposed)peripherals51.Dispose();
        var d=peripherals51=new Form {Text="Luma   ·   Periféricos",BackColor=C(0x10121d),ForeColor=Color.White,ClientSize=new Size(884,Math.Min(750,Math.Max(538,Screen.FromControl(this).WorkingArea.Height-100))),
            StartPosition=FormStartPosition.CenterScreen,MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedSingle,AutoScaleMode=AutoScaleMode.None,Icon=Icon};
        Trim56(d);
        var menu=new Panel{Dock=DockStyle.Left,Width=206,BackColor=C(0x171a28)};
        var body=new Panel{Bounds=new Rectangle(228,94,650,d.ClientSize.Height-104),AutoScroll=true};
        d.Controls.Add(menu);d.Controls.Add(body);
        var title=Label51(d,"",234,22,284,35,22,true);
        var caption=Label51(d,"",235,62,610,21,13,false);
        title.BackColor=caption.BackColor=Color.Transparent;
        Mark53(menu,0xe793,22);
        Label51(menu,"Luma",61,21,136,35,27,true).ForeColor=C(0xc3b6ff);
        Label51(menu,"PERIFÉRICOS",26,60,160,22,11,false);
        Label51(menu,"LUMA HUB   /   16.0",24,d.ClientSize.Height-49,170,26,11,false);
        var pages51=new[]{"Iluminación","Salidas de audio","Micrófonos","Ajustes","Botones y teclas","Mi equipo"};
        var glyphs=new[]{0xe793,0xe7f6,0xe720,0xe765,0xe945,0xe7f4};
        var buttons=new List<Button>();
        var stripe=new Panel{BackColor=C(0x87e9df),Size=new Size(4,30)};menu.Controls.Add(stripe);
        int page51=0;string audioSnapshot54="";
        menu.Paint+=(o,e)=>Ribbon56(e.Graphics,18,97,164,24,C(normal),C(hues55[page51]),page51*0.48);
        Action cleanup=null;
        Action<int> showPage=null;
        showPage=i=>{
            page51=i;audioSnapshot54="";
            stripe.BackColor=C(hues55[i]);menu.Invalidate(new Rectangle(10,83,184,28));
            stripe.Location=new Point(4,120+i*56);
            if(cleanup!=null){cleanup();cleanup=null;}
            body.AutoScrollPosition=Point.Empty;
            while(body.Controls.Count>0)body.Controls[0].Dispose();
            for(int j=0;j<buttons.Count;j++)buttons[j].BackColor=j==i?C(0x443b70):menu.BackColor;
            title.Text=pages51[i];title.ForeColor=C(0xe1dbff);
            caption.Text=new[]{"Elige qué luces siguen a Luma y ajusta el color de cada accesorio.","Ajusta cada salida. El medidor muestra la señal que recibe Windows.","Ajusta la entrada y comprueba su señal. Luma no graba el audio.","Ajustes de Windows compartidos por todos tus dispositivos.","Pulsa para probar. Haz clic en el dibujo para cambiar lo que hace cada botón.","Inventario local · la disponibilidad de controles depende de cada modelo."}[i];
            if(i==0)Lights51(body,()=>showPage(0),()=>showPage(4));
            else if(i==3)Pointer51(body);
            else if(i==4){MacroView51(body,initialPage==4);initialPage=0;}
            else if(i==5)ShowInventory511(body);
            else cleanup=Sound51(body,i==2);
        };
        for(int i=0;i<pages51.Length;i++){
            int n=i;
            var b=Btn51(menu,pages51[i],12,112+56*i,182,46,()=>showPage(n));
            b.Padding=new Padding(36,0,0,0);b.TextAlign=ContentAlignment.MiddleLeft;
            b.Paint+=(o,e)=>{using(var ft=new Font("Segoe MDL2 Assets",18,GraphicsUnit.Pixel))e.Graphics.DrawString(((char)glyphs[n]).ToString(),ft,Brushes.Lavender,12,12);};
            buttons.Add(b);
        }
        Btn51(d,"Audio",523,24,96,36,OpenAudio113);
        Btn51(d,"Catálogo",628,24,111,36,Catalog80);
        Btn51(d,"Actualizar",751,24,108,36,()=>{RefreshInventory66();RefreshRgb66();showPage(page51);});
        string snapshot54="";
        var poll54=new Timer{Interval=850};
        int lastAudio66=-1;long checkAudio66=0;
        poll54.Tick+=delegate{
            if(!d.Visible||!d.Enabled)return;
            if(page51==1||page51==2){
                if(lastAudio66==InventoryVersion66&&rhythm.ElapsedMilliseconds<checkAudio66)return;
                lastAudio66=InventoryVersion66;checkAudio66=rhythm.ElapsedMilliseconds+1800;
                try{
                    using(var audio54=new MMDeviceEnumerator()){
                        var flow54=page51==1?DataFlow.Render:DataFlow.Capture;
                        string key54=MainAudio54(audio54,flow54);
                        using(var set54=new AudioDevices52(audio54,flow54))key54+="|"+string.Join("|",set54.Items.Select(v=>v.ID+v.FriendlyName));
                        if(audioSnapshot54!=""&&audioSnapshot54!=key54)showPage(page51);
                        audioSnapshot54=key54;
                    }
                }catch{}
                return;
            }
            if(page51!=0)return;
            var current=RgbSignature66();
            if(snapshot54.Length>0&&snapshot54!=current){
                var anchor=body.AutoScrollPosition;showPage(0);
                body.AutoScrollPosition=new Point(-anchor.X,-anchor.Y);
            }
            snapshot54=current;
        };
        poll54.Start();d.FormClosed+=delegate{poll54.Dispose();};
        d.FormClosed+=(o,e)=>{if(cleanup!=null)cleanup();peripherals51=null;};
        try{showPage(initialPage);if(standalone57)d.Show();else await Page57(d,5);}
        catch(Exception ex){
            poll54.Dispose();if(cleanup!=null)cleanup();
            peripherals51=null;if(!d.IsDisposed)d.Dispose();
            if(standalone57)throw;
            MessageBox.Show(this,"No se pudo cargar el inventario. "+ex.Message,"Periféricos");
        }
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

    static void Pointer51(Panel body)
    {
        int y=0;
        uint[] read={112,10,22,104},write={113,11,23,105};
        string[] names={"Velocidad del puntero","Repetición del teclado","Espera de repetición","Líneas por desplazamiento"};
        for(int i=0;i<4;i++){
            int v,n=i;
            if(!ReadSetting51(read[i],0,out v,0))continue;
            Color hue=i==0||i==3?C(0x71ebdb):C(0xc2a7ff);
            var card51=Tile54(body,y,113,hue);y+=124;
            Mark53(card51,i==0||i==3?0xe962:0xe765,14);
            Text54(card51,names[i],60,11,387,16,true,Color.White);
            Text54(card51,new[]{"Desplazamiento del cursor en Windows","De repetición lenta a rápida","De espera corta a larga","Cantidad de líneas por giro"}[i],60,36,390,13,false,C(0xbec8e1));
            int min=lo52[i],max=hi52[i];
            if(v<min||v>max){Text54(card51,"El sistema utiliza un modo especial.",18,67,564,13,false,hue);continue;}
            int request=v;
            var save=Btn51(card51,"Aplicar",466,57,128,38,()=>{
                if(!WriteSetting51(write[n],n==0?0:(uint)request,n==0?(IntPtr)request:IntPtr.Zero,3))
                    throw new InvalidOperationException("Windows rechazó el ajuste.");
                int current;
                if(!ReadSetting51(read[n],0,out current,0)||current!=request)throw new InvalidOperationException("El ajuste no se pudo verificar.");
                card51.Controls.OfType<Button>().First().Text="Aplicado";
            });
            Fader(card51,names[i],18,59,416,v,hue,val=>{request=val;save.Text="Aplicar";},min,max,"");
        }
        // La lista de interfaces está en Mi equipo.

    }
}
