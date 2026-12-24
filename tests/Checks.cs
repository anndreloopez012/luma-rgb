using System;
using System.Drawing;
using System.Reflection;
using System.Linq;

static class Checks
{
    static int count;
    static void Check(bool valid, string scenario)
    {
        if (!valid) throw new Exception(scenario);
        count++;
    }

    [STAThread]
    public static void Main(string[] args)
    {
        if(args.Length==1&&args[0]=="--review-assignments"){Luz.ReviewStudio132();return;}
        if(args.Length==1&&args[0]=="--review-overlay"){Luz.OverlayCheck156();return;}
        if(args.Length==1&&args[0]=="--review-passive"){Luz.PassiveCheck156();return;}
        if(args.Length==1&&args[0]=="--review-workspace"){Luz.WorkspaceCheck116();return;}
        if(args.Length==1&&args[0]=="--review-shell"){
            string output=System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"review55");
            System.IO.Directory.CreateDirectory(output);
            System.Windows.Forms.Application.SetCompatibleTextRenderingDefault(false);
            Luz.Review57(output);
            return;
        }
        Luz.CheckHome153(Check);
        Luz.CheckPanels154(Check);
        Luz.CheckExit158(Check);
        RadiosChecks159.Run(Check);
        Projection159Tests.Run(Check);
        HandheldChecks159.Run(Check);
        WattLeaseChecks159.Run(Check);
        Luz.CheckSystem159(Check);
        NativeLibraryChecks159.Run(Check);
        NativeEmuChecks159.Run(Check);
        Luz.CheckNativeView159(Check);
        Luz.CheckExperience160(Check);
        NativeMediaChecks160.Run(Check);
        NativeCommunityChecks160.Run(Check);
        NativeStoresChecks160.Run(Check);
        Luz.CheckFeed156(Check);
        Luz.CheckData156(Check);
        Luz.CheckMetrics155(Check);
        Luz.CheckPadNavigation153(Check);
        Luz.CheckGallery152(Check,null);
        Luz.CheckCentro145();
        Check(Luz.Game("game", @"D:\SteamLibrary\steamapps\common\demo\game.exe", false), "Steam");
        Check(!Luz.Game("launcher", @"D:\Epic\demo\launcher.exe", true), "Launcher");
        Check(!Luz.Game("Discord", "", true), "Discord");
        Check(!Luz.Game("Playnite.FullscreenApp", @"C:\Apps\Playnite\Playnite.FullscreenApp.exe", true), "Launcher stays outside game rules");
        Check(Luz.OrbitBase120(0,0,"off")&&Luz.OrbitBase120(2,0,"off"), "Orbit returns to fixed color or game detection");
        Check(!Luz.OrbitBase120(1,0,"off")&&!Luz.OrbitBase120(0,1,"off")&&!Luz.OrbitBase120(0,0,"music"), "Orbit yields to other scenes");
        var orbitalStamp=DateTime.UtcNow.Ticks;
        var orbitalFrame=Luz.OrbitColors120(4,80,orbitalStamp,orbitalStamp);
        Check(orbitalFrame!=null&&orbitalFrame.Length==6&&orbitalFrame[0]!=Luz.OrbitColors120(5,80,orbitalStamp,orbitalStamp)[0], "Orbit six zones and scene selection");
        Check(Luz.OrbitColors120(0,80,orbitalStamp,orbitalStamp)==null&&Luz.OrbitColors120(4,80,orbitalStamp,orbitalStamp+TimeSpan.TicksPerSecond)==null,"Orbit disabled or expired");
        Check(Luz.Game("XboxPcApp", "", true), "Xbox pantalla completa");
        Check(!Luz.Game("XboxPcApp", "", false), "Xbox en ventana");
        Check(Luz.Game("Demo-Win64-Shipping", "", false), "Juego sin ruta");
        using (var b = new Bitmap(48, 27))
        using (var g = Graphics.FromImage(b))
        {
            g.Clear(Color.Black);
            Check(Luz.Extract(b, new Rectangle(0, 0, 48, 27)).ToArgb() == Color.Black.ToArgb(), "Oscuridad");
            g.FillRectangle(Brushes.Red, 0, 0, 16, 27);
            g.FillRectangle(Brushes.Lime, 16, 0, 16, 27);
            g.FillRectangle(Brushes.Blue, 32, 0, 16, 27);
            for (int i = 0; i < 3; i++)
            {
                Color expected = new[] { Color.Red, Color.Lime, Color.Blue }[i];
                Check(Luz.Extract(b, new Rectangle(i * 16, 0, 16, 27)).ToArgb() == expected.ToArgb(), "Región " + i);
            }
        }

        Check(Luz.ValidMacro51(0,new[]{"mic","wait250","game"}),"Atajo de teclado");
        Check(Luz.ValidMacro51(12,new[]{"play"}),"Botón lateral");
        var duplicate54=new[]{new Motor.Accessory{Name="G604",Key="one"},new Motor.Accessory{Name="g604 ",Key="two"},new Motor.Accessory{Name="G915",Key="three"}};
        Check(Luz.Groups54(duplicate54).Count()==2&&Luz.Groups54(duplicate54).First().Count()==2,"Agrupa sin perder canales");
        var inventory54=Luz.Collapse54(new[]{new Luz.Item511{group="USB",name="Hub",detail="USB"},new Luz.Item511{group="USB",name="Hub",detail="USB"}});
        Check(inventory54.Length==1&&inventory54[0].detail.Contains("×2"),"Inventario sin repeticiones");
        Check(Luz.Signal53(64,0,false)==11 && Luz.Signal53(256,0,false)==12,"Laterales originales");
        Check(Luz.Signal53(1,0,false)==-1 && Luz.Signal53(1,0,true)==13,"Clic protegido");
        Check(Luz.Signal53(2048,-120,true)==18 && Luz.Signal53(1024,120,true)==16,"Rueda e inclinación");
        Check(Luz.Map53.Count(t=>t.row==-1)==15 && Luz.Map53[20].label=="G7","G604");
        Check(Enumerable.Range(20,6).All(i=>Luz.Mouse53(i)&&Luz.Map53[i].vk==0),"Los botones de ratón nunca reservan teclas globales");
        Check(Luz.IdentifyReceiver53(0xc539)&&!Luz.IdentifyReceiver53(0xc545),"LIGHTSPEED de teclado excluido");
        Check(Luz.Map53[Luz.ExtraFirst53].label=="B6"&&Luz.Map53.Last().label=="B17"&&Luz.Extra53(Luz.Map53.Length-1),"Los botones extra no desplazan los atajos guardados");
        Check(Luz.ExtraDown53(0,0x1ffff,5)==0&&Luz.ExtraDown53(0,0x1ffff,6)==32&&Luz.ExtraDown53(0,0x1ffff,17)==0x1ffe0,"Solo botones extra anunciados por el ratón");
        Check(Luz.ExtraDown53(32,96,7)==64&&Luz.ExtraDown53(96,96,7)==0&&Luz.ExtraDown53(96,0,7)==0,"Una activación por flanco de botón");
        LogitechButtonsTests.Test(Check);
        Luz.TestMapPulse131(Check);
        Luz.TestAssignments131(Check);
        Check(Luz.Map53.Where(t=>t.vk>0).Select(t=>t.vk+"-"+t.direct).Distinct().Count()==Luz.Map53.Count(t=>t.vk>0),"Atajos únicos");
        Check(!Luz.ValidMacro51(999,new[]{"play"}),"Activador inválido");
        Check(!Luz.ValidMacro51(1,new[]{"wait500"}),"Solo pausas");
        Check(!Luz.ValidMacro51(1,new[]{"invalid"}),"Acción inválida");
        Check(!Luz.ValidMacro51(2,Enumerable.Repeat("copy",7).ToArray()),"Límite de pasos");
        Check(Luz.ShortKey51("Key: Left Arrow")=="←","Tecla de dirección");
        Check(Luz.ShortKey51("Key: W")=="W" && Luz.ShortKey51("Logo")=="Logo","Nombres LED");
        Check(Luz.Setting52(0,20)&&Luz.Setting52(1,0)&&Luz.Setting52(3,1),"Ajustes válidos");
        Check(!Luz.Setting52(4,0)&&!Luz.Setting52(2,4)&&!Luz.Setting52(0,0),"Ajustes inválidos");
        int hue52;
        Check(Luz.Hue52("16777215",out hue52)&&Luz.Hue52("-1",out hue52),"RGB y herencia");
        Check(!Luz.Hue52("16777216",out hue52)&&!Luz.Hue52("-2",out hue52),"Rango RGB");
        Check(Luz.Indices52("0,3,94",95).Length==3,"Selección de teclas");
        Check(Luz.Indices52("0,95",95)==null&&Luz.Indices52("-1",95)==null,"LED fuera del dispositivo");
        Check(Luz.Indices52("1,1",95)==null&&Luz.Indices52("",95)==null,"Selección inválida");
        int modifiers, code;
        bool vk;
        Check(Luz.ParseKey("key-0-u241", out modifiers, out code, out vk) && !vk && code==241,"ñ");
        Check(Luz.ParseKey("key-3-v123", out modifiers, out code, out vk) && vk && modifiers==3,"Ctrl Shift F12");
        Check(!Luz.ParseKey("key-0-v255", out modifiers, out code, out vk),"VK desconocida");
        Check(!Luz.ParseKey("key-16-u97", out modifiers, out code, out vk),"Modificador inválido");
        Check(Wake.Broadcast(System.Net.IPAddress.Parse("10.0.2.7"),System.Net.IPAddress.Parse("255.255.254.0"))=="10.0.3.255","Difusión /23");
        var deck5 = new HubServer.Layout { panels=new System.Collections.Generic.List<HubServer.Pad>{HubServer.DefaultPad("home"),HubServer.DefaultPad("Juego")},favorites=new System.Collections.Generic.List<string>() };
        var k5=deck5.panels[0].keys[0];
        k5.steps=new[]{"wait250","keyboard"};
        k5.alternate="mic";
        k5.hold="play";
        Check(HubServer.Valid(deck5),"Secuencia");
        foreach(string idle in HubServer.Indicators57.Keys){
            k5.metric=idle;Check(HubServer.Valid(deck5),"Widget "+idle);
        }
        k5.metric="fake";Check(!HubServer.Valid(deck5),"Widget desconocido");k5.metric=null;
        k5.folder="home";
        Check(!HubServer.Valid(deck5),"Autorreferencia");
        k5.folder="Juego";
        Check(HubServer.Valid(deck5),"Panel");
        k5.steps=new[]{"wait0"};
        Check(!HubServer.Valid(deck5),"Pausa desconocida");
        k5.steps=Enumerable.Repeat("play",9).ToArray();
        Check(!HubServer.Valid(deck5),"Límite de secuencia");
        Catalog80Tests.Review(Check);
        Luz.Test80(Check);
        Hardware60.Review(Check);
        int[] lengths = { 1, 33, 16, 10, 10, 8, 8 };
        int[] actual = new int[12];
        for (int i = 0; i < lengths.Length; i++)
            for (int j = 0; j < lengths[i]; j++)
                actual[Motor.Zone60(i,j,lengths[i],true)]++;
        Check(actual.SequenceEqual(new[] { 1, 8, 8, 8, 8, 1, 10, 6, 10, 10, 8, 8 }), "Mapa de 86 LED");
        var scene = new Luz.Scene {
            Hue=0x123456, Level=86, Speed=150, Effect=5, Spatial=true,
            Gain=Enumerable.Repeat(65,12).ToArray(), Tint=Enumerable.Repeat(-1,12).ToArray(),
            Map=Enumerable.Range(0,12).Select(i=>i%8).ToArray(), Group=new[]{-1,-2,0,0xff00}
        };
        Check(Luz.Scene.Decode(scene.Encode()).Encode()==scene.Encode(),"Perfil persistente");
        bool invalid=false;
        try { Luz.Scene.Decode("0,5,8"); } catch(FormatException){invalid=true;}
        Check(invalid,"Perfil incompleto");
        var games=new System.Collections.Generic.Dictionary<string,Luz.Scene>(StringComparer.OrdinalIgnoreCase);
        games.Add("Demo.exe",scene);
        Check(Luz.Scene.Match(games,"DEMO.exe",true)==scene,"Activación de perfil");
        Check(Luz.Scene.Match(games,"Discord.exe",true)==null,"Cambio a otra app");
        Check(Luz.Scene.Match(games,"demo.exe",false)==null,"Perfil fuera del modo juego");
        for(int fx=1;fx<=4;fx++)
            Check(Luz.Motion(fx,Color.White,0,0,0)!=Luz.Motion(fx,Color.White,1,0,0),"Animación "+fx);
        Check(Luz.Motion(5,Color.Blue,0,0,.9).B>Luz.Motion(5,Color.Blue,0,0,.01).B,"Audio dinámico");
        Check(Luz.Motion(0,Color.Red,8,1,1)==Color.Red,"Sin efecto");
        var packet=Motor.PacketColors(3,new[]{Color.Red,Color.Blue});
        Check(packet.Length==18 && packet[6]==255 && packet[12]==255 && packet[14]==255,"Orden del búfer RGB");
        int samples=0;
        for(int j=0;j<6;j++)
        for(int t=0;t<60;t++)
            if(Luz.Motion(j,Color.Gold,t*.1,t/60.0,t/60.0).A==255)samples++;
        Check(samples==360,"Barrido de efectos");
        var deck58=HubServer.DefaultPad("home");
        var first58=deck58.keys[0];
        first58.metric="gpu";first58.wide=2;first58.tall=2;
        Check(!HubServer.Fits58(deck58),"Rechazar teclas superpuestas");
        deck58.keys=HubServer.Arrange58(deck58,0,0,first58);
        Check(HubServer.Fits58(deck58)&&deck58.keys.Count==15&&deck58.keys[4]==null&&deck58.keys[12].id=="mute","Desplazar sin borrar");
        Check(HubServer.Anchor58(deck58,11,2,2)==7&&HubServer.Slots58(deck58,11,first58)==null,"Borde de página");
        deck58.keys=HubServer.Arrange58(deck58,0,7,first58);
        Check(HubServer.Fits58(deck58)&&deck58.keys[7]==first58,"Mover entre teclas");
        for(int width=2;width<=5;width++)for(int height=2;height<=6;height++){
            var p=HubServer.DefaultPad("home");p.cols=width;p.rows=height;
            var key=p.keys[0];key.wide=width;key.tall=height;
            p.keys=HubServer.Arrange58(p,0,0,key);
            Check(HubServer.Fits58(p)&&p.keys.Count==width*height+11,"Página completa "+width+"x"+height);
        }
        var full58=HubServer.DefaultPad("home");
        while(full58.keys.Count<90)full58.keys.Add(full58.keys[1]);
        Check(HubServer.Arrange58(full58,0,0,first58)==null&&HubServer.Fits58(full58),"Conservar si no hay espacio");
        first58.tall=-1;
        Check(HubServer.Slots58(deck58,7,first58)==null,"Rechazar tamaño negativo");
        Check(Luz.ConsoleNameFor("Playnite",true)=="Playnite","Playnite seleccionado");
        Check(Luz.ConsoleNameFor("Playnite",false)=="Biblioteca","Sin acceso ficticio cuando falta Playnite");
        Check(Luz.ConsoleNameFor("otro",true)=="Playnite","No permitir destinos arbitrarios");
        Check(HubServer.DefaultPad("home").keys[4].id==Luz.DefaultCommand152("console","tools"),"Acceso de consola del Deck");
        Luz.TestIdentity152(Check);
        var tmp60=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"Luma-test-"+Guid.NewGuid().ToString("N")+".json");
        try{
            var local=Luz.LocalDeck60(tmp60);var panel60=local.panels[0];
            Check(HubServer.Valid(local)&&Luz.Move60(panel60,0,1,0)==2&&Luz.Move60(panel60,2,-1,0)==0,"Foco sobre teclas de doble ancho");
            Check(Luz.Move60(panel60,4,0,-1)==0&&Luz.Move60(panel60,0,0,-1)==0,"Bordes y navegación vertical");
            Check(Luz.SaveLocal60(tmp60,local)==200&&Luz.LocalDeck60(tmp60).revision==1,"Persistencia local sin teléfono");
            local.revision=0;Check(Luz.SaveLocal60(tmp60,local)==409,"Conflicto local");
        }finally{if(System.IO.File.Exists(tmp60))System.IO.File.Delete(tmp60);}
        Check(!Luz.Old60(10000,12000)&&Luz.Old60(10000,18000)&&Luz.Old60(10000,6500),"Muestra vencida o reloj reiniciado");
        Check(Luz.Stats60("{\"sampleUtc\":111}").StartsWith("{\"sampleUtc\":111,\"serverUtc\":"),"Tiempo del servidor sin duplicar muestra");
        HubChecks.Run(Check);
        Luz.CheckViews(Check);
        Luz.CheckStudio117(Check);
        Luz.CheckPerformance128(Check);
        Luz.CheckWidget129(Check);
        Interrupted130.Run(Check);
        Luz.CheckFind102(Check);
        Luz.TestEdition110(Check);
        Luz.TestIcons102(Check);
        Luz.CheckWidgets(Check);
        Luz.VerifyMando61(null);
        Luz.Check62(Check,null);
        TestsRgb62.Review(Check);
        RgbDiscoveryTests66.Review(Check);
        RgbRecovery67.Review(Check);
        if(Luz.PadResult61("switch","ABXY")!="BAYX"||Luz.PadResult61("xbox","BAYX")!="BAYX"||
           Luz.PadResult61("switch","BAYX")!="ABXY"||Luz.PadResult61("YBAX","ABXY")!="YBAX"||
           Luz.PadOrder61("YABB"))throw new Exception("Pad layout");
        long timestamp;
        if(Luz.WidgetChoice61("567 ps",23,569,out timestamp)!="ps"||
           Luz.WidgetChoice61("567 ps",567,569,out timestamp)!=""||
           Luz.WidgetChoice61("567 mystery",20,569,out timestamp)!=""||
           Luz.WidgetChoice61("567 auto",20,569,out timestamp)!="auto")throw new Exception("Pad widget");
        Console.WriteLine("{0} pruebas correctas", count);
    }
}
