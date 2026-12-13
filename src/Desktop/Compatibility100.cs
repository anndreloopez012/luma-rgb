using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Web.Script.Serialization;

internal static class Compatibility100 {
    internal static string Brand(string name){
        string n=(name??"").ToUpperInvariant();
        if(n.Contains("NVIDIA")||n.Contains("GEFORCE"))return "NVIDIA";
        if(n.Contains("INTEL"))return "Intel";
        if(n.Contains("AMD")||n.Contains("RYZEN")||n.Contains("RADEON"))return "AMD";
        foreach(string brand in new[]{"Logitech","Razer","Corsair","SteelSeries","HyperX","ASUS","ASRock","MSI","Gigabyte","NZXT","Microsoft","Sony","Nintendo","Realtek","Kingston","Elgato","JBL"})
            if(n.Contains(brand.ToUpperInvariant()))return brand;
        return "Otro";
    }
    // Each engine is split by PID. Report the busiest engine across all adapters.
    internal static int? Peak(IEnumerable<KeyValuePair<string,int>> samples){
        var engines=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
        foreach(var sample in samples){
            int at=(sample.Key??"").IndexOf("luid_",StringComparison.OrdinalIgnoreCase);
            if(at<0||sample.Value<0||sample.Value>100)continue;
            string key=sample.Key.Substring(at);
            int previous;engines.TryGetValue(key,out previous);
            engines[key]=Math.Min(100,previous+sample.Value);
        }
        return engines.Count>0?(int?)engines.Values.Max():null;
    }
    internal static int? WindowsGpu(){
        try{
            var samples=new List<KeyValuePair<string,int>>();
            using(var q=new ManagementObjectSearcher(new ManagementScope(@"root\cimv2"),
              new ObjectQuery("SELECT Name,UtilizationPercentage FROM Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine"),
              new EnumerationOptions{Timeout=TimeSpan.FromSeconds(2),ReturnImmediately=true}))
            using(var rows=q.Get())
            foreach(ManagementObject row in rows)using(row){
                int value;if(Int32.TryParse(Convert.ToString(row["UtilizationPercentage"]),out value))
                    samples.Add(new KeyValuePair<string,int>(Convert.ToString(row["Name"]),value));
            }
            return Peak(samples);
        }catch{return null;}
    }
}
partial class Luz {
    DateTime gpuRetry100;
    internal static string Summary100(Item511[] devices,string[] routes,int? load){
        var kinds=new[]{"Entrada","Otros USB","Audio","Iluminación","Configuración","Pantallas"};
        var rows=devices.Where(d=>d!=null&&d.name!=null&&d.name!="Consulta no disponible").Select(d=>new {
            kind=d.group=="Componentes"?(d.detail.StartsWith("Procesador")?"CPU":d.detail.StartsWith("Adaptador gráfico")?"GPU":"Componente"):
                kinds.Contains(d.group)?d.group:"Otro",vendor=Compatibility100.Brand(d.name)
        }).GroupBy(d=>d).OrderBy(g=>g.Key.kind).ThenBy(g=>g.Key.vendor).Select(g=>new{category=g.Key.kind,brand=g.Key.vendor,groups=g.Count()}).ToArray();
        return new JavaScriptSerializer().Serialize(new{
            luma=Releases80.Current,osBuild=Environment.OSVersion.Version.Build,
            scope="Detección local, sin certificación de fabricante",devices=rows,
            windowsGpuCounter=load.HasValue,
            controllers=routes.Select(r=>new[]{"xbox","ps","switch"}.Contains(r)?r:"none").ToArray()
        });
    }
    bool exporting100;
    async void Export100(){
        if(exporting100)return;
        exporting100=true;Render();
        try{
            var pads=(GetPads62().pads??new LivePad62[0]).Select(p=>p.activeOutput).ToArray();
            string text=await Task.Run(()=>Summary100(Inventory511(true),pads,Compatibility100.WindowsGpu()));
            if(stop||IsDisposed)return;
            using(var save=new SaveFileDialog{DefaultExt="json",FileName="Luma-Compatibilidad.json",Filter="Informe de compatibilidad|*.json",Title="Guardar marcas, grupos y rutas de mando · Sin números de serie ni cuentas"}){
                if(save.ShowDialog(this)==DialogResult.OK&&save.FileName.EndsWith(".json",StringComparison.OrdinalIgnoreCase))
                    File.WriteAllText(save.FileName,text);
            }
        }catch{if(!stop)MessageBox.Show("No se pudo guardar el informe. Revisa los dispositivos y elige una carpeta con permiso de escritura.","Luma");}
        finally{exporting100=false;if(!stop&&!IsDisposed)Render();}
    }
}
