#requires -Version 7.0
<#
.SYNOPSIS
Compara dos renderizados WPF de la cabecera de ficha de 1920 × 440 píxeles.
.EXAMPLE
pwsh -NoProfile -File integrations/native/build.ps1
pwsh -NoProfile -File tests/native/DetailHeroLab.ps1
.PARAMETER BuildName
Subcarpeta de build que contiene Luma.Native.exe. Por defecto, classic.
.DESCRIPTION
Requiere Windows x64, .NET Framework 4.8, Node y la compilación nativa de la
rama actual. El código de referencia se genera con integrations/playnite/detail.cjs
del repositorio. Nunca arranca Playnite ni llama al punto de entrada de Luma.
Solo se crean registros ficticios en memoria, sin catálogos ni cuentas reales.

Mide los 844800 píxeles de cada cabecera en reposo, incluidos los canales alfa.
Ambos lados reciben los mismos textos, la geometría de la tienda y un fondo
estático. La prueba no cubre el cielo animado, transiciones, imágenes de juegos
reales, sombras adaptativas, estilos globales de otro anfitrión ni otras vistas.
Guarda los pares reference-*.png y native-*.png en una carpeta de ensayo única.
Un solo píxel distinto hace fallar la prueba.
#>
[CmdletBinding()]
param([ValidatePattern('^[A-Za-z0-9_-]+$')][string]$BuildName='classic')
$ErrorActionPreference='Stop'
if(!$IsWindows -or ![Environment]::Is64BitOperatingSystem){throw 'Windows x64 required.'}
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$source=Join-Path $repo "build\$BuildName"
$exe=Join-Path $source 'Luma.Native.exe'
function Assert-LocalHeroInput([string]$Path){
    if($Path -notmatch '^[A-Za-z]:\\' -or [IO.DriveInfo]::new($Path).DriveType -notin 'Fixed','Removable'){throw 'Local input required.'}
    $cur=Get-Item -LiteralPath $Path
    while($cur){
        if($cur.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected link.'}
        if($cur.PSIsContainer){$cur=$cur.Parent}else{$cur=$cur.Directory}
    }
}
Assert-LocalHeroInput $exe
Assert-LocalHeroInput (Join-Path $repo 'integrations/playnite/detail.cjs')
$lab=Join-Path $source ('detail-hero-'+[guid]::NewGuid().ToString('N'))
[void](New-Item -ItemType Directory -Path $lab)
Write-Host "WPF detail comparison in $lab"
Copy-Item -LiteralPath $exe -Destination $lab
# Extract the unadapted layout independently of dock.cjs. Drop only the live
# sky and FadeImage background host. Both sides use the XAML fallback gradient.
Push-Location -LiteralPath $repo
try{
@'
const fs = require('fs');
let x;
require('./integrations/playnite/detail.cjs')(
  () => '<Grid x:Name="PART_ViewHost"><Grid.ColumnDefinitions></Grid.ColumnDefinitions></Grid>',
  (_, result) => { x = result; }
);
const start = x.indexOf('<Grid Height="440" ClipToBounds="True">');
const end = x.indexOf('<Grid x:Name="summary"', start);
if (start < 0 || end <= start) throw Error('Reference boundaries changed');
const original = x.slice(start, end)
  .replace(/<Grid Grid.RowSpan="2" Height="851"[\s\S]+?<Image x:Name="posterWide"/,'<Image x:Name="posterWide"')
  .replace('<Grid Height="440"','<Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" Height="440"');
if (original.includes('<FadeImage') || !original.includes('x:Name="headline"')) throw Error('Unexpected reference');
fs.writeFileSync(process.argv[2],original,'utf8');
'@ | node - (Join-Path $lab 'reference.xaml')
    if($LASTEXITCODE){throw 'Cannot build the independent reference.'}
}finally{Pop-Location}
# Isolate the .NET Framework host so assembly resolution is scoped to this
# build. LoadContent and RenderTargetBitmap do not require a visible Window.
@'
using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;

static class DetailHeroLab {
    const int Width=1920,Height=440,Header=106;
    const BindingFlags Instance=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
    const BindingFlags Static=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static;
    static readonly Assembly Host=Assembly.LoadFrom("Luma.Native.exe");

    static object New(string type,params object[] args){
        return Activator.CreateInstance(Host.GetType(type,true),Instance,null,args,null);
    }
    static byte[] Render(Grid frame,string path){
        frame.Measure(new Size(Width,Height));
        frame.Arrange(new Rect(0,0,Width,Height));
        frame.UpdateLayout();
        if(frame.ActualHeight!=Height||frame.ActualWidth!=Width||frame.RowDefinitions[0].ActualHeight!=Header)
            throw new InvalidDataException("Header dimensions changed");
        var bitmap=new RenderTargetBitmap(Width,Height,96,96,PixelFormats.Pbgra32);
        bitmap.Render(frame);
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bitmap));
        using(var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write))png.Save(stream);
        var buf=new byte[Width*Height*4];
        bitmap.CopyPixels(buf,Width*4,0);
        return buf;
    }
    static byte[] Native(string sample,string name,bool star,ImageSource logo){
        var game=New("NativeLibrary159+Entry","steam_321",name,"Steam","","",null);
        var order=New("Luz+NativeOrder159");
        if(star)order.GetType().GetMethod("Star",Instance).Invoke(order,new object[]{"steam_321"});
        var view=New("ClassicDetails",new Grid(),null,null,null);
        var type=view.GetType();
        type.GetProperty("Preview",Instance).SetValue(view,true);
        try{
            type.GetMethod("Open",Instance).Invoke(view,new object[]{game,"game",order,true});
            var metadata=New("ClassicMetadata");
            metadata.GetType().GetField("genre",Instance).SetValue(metadata,"Aventura");
            metadata.GetType().GetField("year",Instance).SetValue(metadata,"2026");
            type.GetField("meta",Instance).SetValue(view,metadata);
            type.GetField("logo",Instance).SetValue(view,logo);
            ((Stopwatch)type.GetField("reveal177",Instance).GetValue(view)).Reset();
            type.GetMethod("Draw",Instance).Invoke(view,new object[]{false});
            var scroll=(ScrollViewer)type.GetField("scroll",Instance).GetValue(view);
            return Render((Grid)((StackPanel)scroll.Content).Children[0],"native-"+sample+".png");
        }finally{type.GetMethod("Close",Instance).Invoke(view,null);}
    }
    static byte[] Reference(string sample,string name,bool star,ImageSource logo){
        var frame=(Grid)XamlReader.Parse(File.ReadAllText("reference.xaml"));
        var shape=(Geometry)Host.GetType("ClassicRail",true).GetMethod("Brand",Static).Invoke(null,new object[]{"Steam"});
        var brand=new DrawingImage(new GeometryDrawing(new SolidColorBrush(Color.FromRgb(234,246,255)),null,shape));
        frame.DataContext=new{
            LibraryPlugin=new{LibraryIcon=brand},Game=new{Genres=new[]{new{Name="Aventura"}}},ReleaseYear="2026",
            DisplayName=name,Source=new{Name="Steam"},IsInstalled=false,IsRunning=false,IsInstalling=false,
            IsUninstalling=false,IsLaunching=false
        };
        // Apply the two visibility triggers from outside the extracted Grid.
        if(logo!=null)frame.Resources.Add("LumaLogo",logo);
        else{
            ((TextBlock)frame.FindName("title")).Visibility=Visibility.Visible;
            ((Image)frame.FindName("logoArt")).Visibility=Visibility.Collapsed;
        }
        if(!star)((TextBlock)frame.FindName("heart")).Visibility=Visibility.Collapsed;
        var png=Render(frame,"reference-"+sample+".png");
        if(logo!=null&&((Image)frame.FindName("logoArt")).Source==null||
           logo==null&&((TextBlock)frame.FindName("title")).Text!=name)
            throw new InvalidDataException("Empty reference");
        return png;
    }
    static int Compare(string sample,string name,bool star,ImageSource logo){
        var native=Native(sample,name,star,logo);
        var expected=Reference(sample,name,star,logo);
        int header=0,title=0;
        for(int i=0;i<native.Length;i+=4){
            if(BitConverter.ToInt32(native,i)==BitConverter.ToInt32(expected,i))continue;
            if(i<Width*Header*4)header++;else title++;
        }
        Console.WriteLine("{0} / pixels changed, bar {1}, headline {2}, full {3}/{4}",sample,header,title,header+title,Width*Height);
        return header+title;
    }
    [STAThread] static int Main(){
        try{
            Host.GetType("ClassicDetails",true).GetMethod("Check",Static).Invoke(null,null);
            Console.WriteLine("PASS native details interaction checks");
            string name="En el horizonte de un planeta lejano El camino de las estrellas "+
                "La esperanza del último verano Dentro de la bruma y más allá";
            var logo=new DrawingImage(new GeometryDrawing(Brushes.LightBlue,new Pen(Brushes.Yellow,4),
                new EllipseGeometry(new Point(100,30),100,30)));
            int diff=Compare("short","Una historia de Luma",false,null);
            diff+=Compare("favorite",name,true,null);
            diff+=Compare("logo",name,true,logo);
            return diff==0?0:1;
        }catch(Exception ex){Console.Error.WriteLine(ex);return 2;}
    }
}
'@ | Set-Content -LiteralPath "$lab\DetailHeroLab.cs" -Encoding utf8
$fw=Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319'
$refs=@("/r:$fw\WPF\WindowsBase.dll","/r:$fw\WPF\PresentationCore.dll","/r:$fw\WPF\PresentationFramework.dll","/r:$fw\System.Xaml.dll")
& "$fw\csc.exe" /nologo /target:exe /platform:x64 /codepage:65001 @refs "/out:$lab\DetailHeroLab.exe" "$lab\DetailHeroLab.cs"
if($LASTEXITCODE){throw 'Cannot compile the header lab.'}
Push-Location -LiteralPath $lab
try{
    & "$lab\DetailHeroLab.exe"
    if($LASTEXITCODE){throw 'The header render or its interaction checks failed.'}
}finally{Pop-Location}
