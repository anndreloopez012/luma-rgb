#requires -Version 7.0
<#
.SYNOPSIS
Compara el cuerpo y los controles inferiores de la ficha con las plantillas clásicas.
.EXAMPLE
pwsh -NoProfile -File integrations/native/build.ps1
pwsh -NoProfile -File tests/native/DetailSummaryLab.ps1
.DESCRIPTION
Requiere Windows x64, .NET Framework 4.8, Node y Luma.Native.exe compilado
en build/<BuildName>. No inicia el lanzador, juegos, Playnite ni servicios.
Extrae la referencia desde integrations/playnite/detail.cjs, sin dock.cjs.
Usa datos sintéticos y compara el resumen y la barra de acciones a 64, 96,
120, 144 y 192 ppp. Las imágenes se renderizan fuera de pantalla.
Al texto de descripción se le aplica el mismo bloque tipográfico en ambos
lados, ya que la vista HTML antigua y sus conversores no están disponibles.
La barra se compara en reposo, con el mismo teclado gráfico de mando y sin
carátula, foco o desplazamiento. No valida HTML, imágenes remotas, FPS, el
control ButtonEx de otro programa ni la respuesta de mandos físicos.
#>
[CmdletBinding()]
param([ValidatePattern('^[A-Za-z0-9_-]+$')][string]$BuildName='classic')
$ErrorActionPreference='Stop'
if(!$IsWindows -or ![Environment]::Is64BitOperatingSystem){throw 'Windows x64 required.'}
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$source=Join-Path $repo "build\$BuildName"
$exe=Join-Path $source 'Luma.Native.exe'
foreach($path in @($exe,(Join-Path $repo 'integrations/playnite/detail.cjs'))){
    if($path -notmatch '^[A-Za-z]:\\' -or [IO.DriveInfo]::new($path).DriveType -notin 'Fixed','Removable'){throw 'Local input required.'}
    $cur=Get-Item -LiteralPath $path
    while($cur){
        if($cur.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected link.'}
        if($cur.PSIsContainer){$cur=$cur.Parent}else{$cur=$cur.Directory}
    }
}
$lab=Join-Path $source ('detail-summary-'+[guid]::NewGuid().ToString('N'))
[void](New-Item -ItemType Directory -Path $lab)
Write-Host "WPF summary comparison in $lab"
Copy-Item -LiteralPath $exe -Destination $lab
Push-Location -LiteralPath $repo
try{
@'
let x;
require('./integrations/playnite/detail.cjs')(
  () => '<Grid x:Name="PART_ViewHost"><Grid.ColumnDefinitions></Grid.ColumnDefinitions></Grid>',
  (_, result) => { x = result; }
);
const start=x.indexOf('<Grid x:Name="summary"');
const end=x.lastIndexOf('</Grid>',x.indexOf('</ScrollViewer>',start));
if(start<0||end<=start)throw Error('Summary layout changed');
const source=x.slice(start,end+7)
  .replace('<Grid x:Name="summary"','<Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" x:Name="summary"')
  .replace(/<HtmlTextView [^>]+\/>/,'<TextBlock x:Name="description" Text="{Binding Description}" FontFamily="Segoe UI" FontSize="30" Foreground="#D3DFEC" TextWrapping="Wrap" LineHeight="41"/>')
  .replace(/, Converter=\{StaticResource \w+\}/g,'');
if(source.includes('StaticResource')||!source.includes('CriticScoreRow')||!source.includes('medalsRow'))throw Error('Unexpected reference');
require('fs').writeFileSync(process.argv[2],source,'utf8');
const actions=x.indexOf('<Grid Grid.Row="1" Background="#060B12"');
const stop=x.indexOf('<Border Background="#060B12"/>',actions);
if(actions<0||stop<=actions)throw Error('Dock layout changed');
const dock=x.slice(actions,stop)
  .replace('<Grid ','<Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" ')
  .replaceAll('ButtonEx','Button')
  .replace(' InputHint="{DynamicResource ButtonPromptY}"','');
require('fs').writeFileSync(process.argv[3],dock,'utf8');
'@ | node - (Join-Path $lab 'reference.xaml') (Join-Path $lab 'dock.xaml')
    if($LASTEXITCODE){throw 'Cannot build reference.'}
}finally{Pop-Location}
@'
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
class DetailSummaryLab {
    static int dpi=96;
    static int Px(int dip){return (int)Math.Ceiling(dip*dpi/96.0);}
    const int W=1920,H=660;
    const BindingFlags Instance=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
    static readonly Assembly Host=Assembly.LoadFrom("Luma.Native.exe");
    static object New(string type,params object[] args){
        return Activator.CreateInstance(Host.GetType(type,true),Instance,null,args,null);
    }
    static void Put(object target,string name,object value){target.GetType().GetField(name,Instance).SetValue(target,value);}
    static object Get(object target,string name){return target.GetType().GetField(name,Instance).GetValue(target);}
    static void Call(object target,string name,params object[] args){target.GetType().GetMethod(name,Instance).Invoke(target,args);}
    static void Check(bool ok,string label){if(!ok)throw new InvalidDataException(label);}
    static byte[] Render(Grid summary,string path,int height=H){
        var frame=new StackPanel{Background=new SolidColorBrush(Color.FromRgb(6,11,18))};
        frame.Children.Add(summary);
        frame.Measure(new Size(W,height));frame.Arrange(new Rect(0,0,W,height));frame.UpdateLayout();
        Check(summary.ActualWidth==W&&summary.ActualHeight>120&&summary.ActualHeight<=height,"Panel outside capture");
        path=dpi+"-"+path;
        var bitmap=new RenderTargetBitmap(Px(W),Px(height),dpi,dpi,PixelFormats.Pbgra32);
        bitmap.Render(frame);
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));
        using(var file=new FileStream(path,FileMode.CreateNew,FileAccess.Write))png.Save(file);
        var buf=new byte[Px(W)*Px(height)*4];bitmap.CopyPixels(buf,Px(W)*4,0);
        return buf;
    }
    sealed class Sample {
        public string id,studio="Órbita",publisher="Luma",year="2026",score="91";
        public string description="Explora el océano bajo un cielo de lunas azules. Vuelve a la costa antes del amanecer.";
        public int wins=13,total=37;
    }
    static byte[] Reference(Sample s){
        var frame=(Grid)XamlReader.Parse(File.ReadAllText("reference.xaml"));
        frame.DataContext=new{
            Description=s.description,Game=new{Developers=new[]{new{Name=s.studio}},Publishers=new[]{new{Name=s.publisher}}},
            ReleaseDate=s.year,Platforms="PC (Windows)",Playtime="2 h 5 min",PlayCount="",
            LastActivity=new DateTime(2026,5,4).ToString("d MMM yyyy",System.Globalization.CultureInfo.GetCultureInfo("es-ES")),
            CriticScore=s.score,CommunityScore="",UserScore=""
        };
        frame.Resources.Add("LumaAchievementSummary",s.wins+" / "+s.total+(s.total==1?" logro":" logros"));
        frame.Resources.Add("LumaAchievementProgress",100d*s.wins/s.total);
        // Apply the visibility triggers that live outside the copied Grid.
        foreach(string field in new[]{"sessions","CommunityScore","UserScore"})
            ((FrameworkElement)frame.FindName(field+"Row")).Visibility=Visibility.Collapsed;
        if(s.score=="")((FrameworkElement)frame.FindName("CriticScoreRow")).Visibility=Visibility.Collapsed;
        if(s.publisher=="")((FrameworkElement)frame.FindName("publisherRow")).Visibility=Visibility.Collapsed;
        if(s.description=="")((FrameworkElement)frame.FindName("synopsis")).Visibility=Visibility.Collapsed;
        if(s.studio=="")((FrameworkElement)frame.FindName("vendorRow")).Visibility=Visibility.Collapsed;
        if(s.year=="")((FrameworkElement)frame.FindName("releaseRow")).Visibility=Visibility.Collapsed;
        var png=Render(frame,"reference-"+s.id+".png");
        Check(((TextBlock)frame.FindName("vendor")).Text==s.studio&&((TextBlock)frame.FindName("playtime")).Text=="2 h 5 min","Reference text missing");
        return png;
    }
    static byte[] Native(Sample s){
        var game=New("NativeLibrary159+Entry","steam_321","Una leyenda de Luma","Steam","","",null);
        var order=New("Luz+NativeOrder159");
        ((Dictionary<string,long>)Get(order,"played160")).Add("steam_321",7500);
        ((Dictionary<string,string>)Get(order,"last160")).Add("steam_321",new DateTime(2026,5,4,11,0,0,DateTimeKind.Local).ToString("o"));
        var view=New("ClassicDetails",new Grid(),null,null,null);
        view.GetType().GetProperty("Preview",Instance).SetValue(view,true);
        try{
            Call(view,"Open",game,"game",order,true);
            var meta=New("ClassicMetadata");Put(meta,"description",s.description);Put(meta,"developer",s.studio);
            Put(meta,"publisher",s.publisher);Put(meta,"year",s.year);Put(meta,"rating",s.score==""?"":s.score+" / 100");
            var awards=New("NativeCommunity160+Result");Put(awards,"unlocked",s.wins);Put(awards,"total",s.total);
            Put(view,"meta",meta);Put(view,"awards",awards);
            ((Stopwatch)Get(view,"reveal177")).Reset();
            Call(view,"Draw",false);
            var body=(StackPanel)((ScrollViewer)Get(view,"scroll")).Content;
            var panel=(Grid)body.Children[1];
            body.Children.Remove(panel);
            Check(((TextBlock)panel.FindName("medals")).Text==(s.wins<0?"—":s.wins.ToString())+" / "+s.total+(s.total==1?" logro":" logros"),"Achievement count");
            Check(((FrameworkElement)panel.FindName("track180")).Visibility==(s.wins<0?Visibility.Collapsed:Visibility.Visible),"Unknown progress shown as zero");
            if(s.wins<0)return null;
            Check(Math.Abs(((Border)panel.FindName("progress180")).Width-100d*s.wins/s.total)<1e-7,"Progress scale");
            var png=Render(panel,"native-"+s.id+".png");
            ((StackPanel)panel.FindName("medalsRow")).RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,0,MouseButton.Left){RoutedEvent=UIElement.MouseLeftButtonUpEvent});
            Check((string)Get(Get(view,"current"),"page")=="awards","Tap on trophy summary");
            return png;
        }finally{Call(view,"Close");}
    }
    static void Dock(bool installed,string family){
        string name=installed?"Luma · Viaje a la costa azul":"Una odisea más allá del planeta de los vientos y las tres lunas";
        string id="dock-"+family+(installed?"-play":"-install");
        string primary=installed?"Jugar":"Instalar";
        Func<string> reject=()=>{throw new InvalidOperationException("No launch allowed");};
        var game=New("NativeLibrary159+Entry","steam_321",name,"Steam","","",installed?reject:null);
        var host=new Grid();
        var view=New("ClassicDetails",host,null,null,null);
        view.GetType().GetProperty("Preview",Instance).SetValue(view,true);
        try{
            Call(view,"Open",game,"game",New("Luz+NativeOrder159"),true);
            ((Stopwatch)Get(view,"reveal177")).Reset();
            Call(view,"Draw",false);
            Call(view,"FocusCommand",-1);
            var layer=(Grid)host.Children[0];
            var dock=(Grid)layer.Children[layer.Children.Count-1];
            layer.Children.Remove(dock);dock.Margin=new Thickness();
            var reference=(Grid)XamlReader.Parse(File.ReadAllText("dock.xaml"));
            reference.DataContext=new{DisplayName=name,IsInstalled=installed,IsRunning=false,IsLaunching=false,IsInstalling=false,IsUninstalling=false};
            reference.Resources["LOCGameOptions"]="Opciones";
            ((Button)reference.FindName("PART_ButtonContext")).Content=primary;
            ((Grid)reference.FindName("dockSleeve")).Visibility=Visibility.Collapsed;
            ((Viewbox)reference.FindName("scrollHints")).Visibility=Visibility.Collapsed;
            var prompts=Host.GetType("Skin62",true);
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Public;
            Check((bool)prompts.GetMethod("Parse",flags).Invoke(null,new object[]{"72BFFF 5AF2ED 081521 "+family+" ocean -"}),"Prompt family");
            foreach(Grid panel in new[]{dock,reference})
                prompts.GetMethod("Apply",flags).Invoke(null,new object[]{panel.Resources});
            var expected=Render(reference,"reference-"+id+".png",210);
            var actual=Render(dock,"native-"+id+".png",210);
            Check(((TextBlock)dock.FindName("dockTitle")).Text==name&&(string)((Button)dock.FindName("PART_ButtonContext")).Content==primary,"Dock content");
            int diff=0;
            for(int i=0;i<expected.Length;i+=4)
                if(BitConverter.ToInt32(actual,i)!=BitConverter.ToInt32(expected,i))diff++;
            Console.WriteLine("{0} / different pixels {1}/{2}",id,diff,expected.Length/4);
            Check(diff==0,"Dock layout changed");
        }finally{Call(view,"Close");}
    }
    static void CompareAtScale(){
        Console.WriteLine("Summary and actions · target "+dpi+" dpi");
        foreach(var sample in new[]{
            new Sample{id="partial"},
            new Sample{id="single",total=1,wins=1,score="",publisher=""},
            new Sample{id="sparse",description="",studio="",publisher="",year="",score=""},
            new Sample{id="zero",wins=0,score="100",studio="Asociación de exploradores y artistas de las costas del hemisferio norte",
                description="Un mundo <Luma> & {Viaje} bajo el sol.\n\nRecorre el océano en equipo. Visita islas y encuentra sus secretos."}
        }){
            var expected=Reference(sample);
            var native=Native(sample);
            int diff=0;
            for(int i=0;i<expected.Length;i+=4)
                if(BitConverter.ToInt32(native,i)!=BitConverter.ToInt32(expected,i))diff++;
            Console.WriteLine("{0} / different pixels {1}/{2}",sample.id,diff,expected.Length/4);
            Check(diff==0,"Summary layout changed");
        }
        Native(new Sample{id="unknown",wins=-1});
        Dock(true,"xbox");Dock(false,"ps");Dock(true,"switch");
    }
    [STAThread] static int Main(){
        try{
            foreach(int target in new[]{64,96,120,144,192}){dpi=target;CompareAtScale();}
            Console.WriteLine("PASS unknown unlock count, controls and source template at 5 scales");
            return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex);return 2;}
    }
}
'@ | Set-Content -LiteralPath "$lab\DetailSummaryLab.cs" -Encoding utf8
$fw=Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319'
$refs=@("/r:$fw\WPF\WindowsBase.dll","/r:$fw\WPF\PresentationCore.dll","/r:$fw\WPF\PresentationFramework.dll","/r:$fw\System.Xaml.dll")
& "$fw\csc.exe" /nologo /target:exe /platform:x64 /codepage:65001 @refs "/out:$lab\DetailSummaryLab.exe" "$lab\DetailSummaryLab.cs"
if($LASTEXITCODE){throw 'Cannot compile the summary lab.'}
Push-Location -LiteralPath $lab
try{
    & "$lab\DetailSummaryLab.exe"
    if($LASTEXITCODE){throw 'Summary layout or interaction mismatch.'}
}finally{Pop-Location}
