using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
internal static class LookTests {
    [STAThread] static void Main(){
        if(LumaCollections.Skin62.Parse("bad")||LumaCollections.Skin62.Parse("B7A9FF 60E6BA 101117 xbox aurora -<"))throw new Exception("Formato");
        foreach(string mode in new[]{"ps","switch","xbox"}){
            var resources=new ResourceDictionary();
            if(!LumaCollections.Skin62.Parse("B7A9FF 60E6BA 101117 "+mode+" aurora -"))throw new Exception("Lectura");
            LumaCollections.Skin62.Apply(resources);
            if(!(resources["LumaAccent62"] is SolidColorBrush))throw new Exception("Color");
            string text=LumaCollections.Skin62.Prompt("LB / RB    Sección      A    Elegir      B    Volver");
            if(!text.Contains(mode=="ps"?"✕":mode=="switch"?"L / R":"LB / RB"))throw new Exception("Leyenda");
            if(LumaCollections.Skin62.Prompt("Un juego de aventura")!="Un juego de aventura")throw new Exception("Título");
            foreach(var k in new[]{"A","B","X","Y","LT","LB","RT","RB","LS","RS","Back"}){
                var item=(FrameworkElement)((DataTemplate)resources["ButtonPrompt"+k]).LoadContent();
                item.Measure(new Size(72,40));item.Arrange(new Rect(0,0,72,40));item.UpdateLayout();
                var image=new RenderTargetBitmap(72,40,96,96,PixelFormats.Pbgra32);image.Render(item);
                byte[] arr=new byte[72*40*4];image.CopyPixels(arr,72*4,0);if(Array.TrueForAll(arr,b=>b==0))throw new Exception("vacío");
            }
        }
        var path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"categories-"+Guid.NewGuid().ToString("N")+".txt");
        try{
            if(LumaCollections.CategoryPreference.Load(path)!="Nombres")throw new Exception("Predeterminado");
            foreach(var mode in new[]{"Iconos","Nombres","Iconos"}){
                if(!LumaCollections.CategoryPreference.Save(path,mode) || LumaCollections.CategoryPreference.Load(path)!=mode)
                    throw new Exception("Guardar y recuperar categorías");
            }
            if(LumaCollections.CategoryPreference.Save(path,"other"))throw new Exception("Preferencia inválida");
            File.WriteAllText(path,"?");
            if(LumaCollections.CategoryPreference.Load(path)!="Nombres")throw new Exception("Recuperar nombres");
        }finally{if(File.Exists(path))File.Delete(path);}
        Console.WriteLine("PASS Categorías · lectura, cambios, persistencia y recuperación");
        Console.WriteLine("PASS Look62 · 33 símbolos, recursos WPF y texto");
    }
}
