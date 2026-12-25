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

Mide píxeles y canal alfa a 64, 96, 120, 144 y 192 ppp fuera de pantalla. Compara las
seis curvas de entrada con relojes WPF controlados y captura el título animado
a los 60, 120 y 180 ms. No cambia las preferencias de movimiento de Windows.
Ambos lados reciben los mismos textos, la geometría de la tienda y un fondo
estático. La prueba no cubre el cielo animado, el tiempo real de carga, los FPS,
imágenes de juegos reales, sombras adaptativas, estilos globales ni otras vistas.
Guarda los pares de imágenes con el prefijo de resolución en una carpeta de ensayo única.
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
const names = ['actions','rise','summary','reveal','headline','lift'];
const animations = (x.match(/<DoubleAnimation\s+[^>]*\/>/g)||[])
  .filter(line=>names.some(name=>line.includes('Storyboard.TargetName="'+name+'"')));
if (animations.length!==6) throw Error('Entry animation count changed');
fs.writeFileSync(process.argv[3],'<Storyboard xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">'+
  animations.join('\n')+'</Storyboard>','utf8');
'@ | node - (Join-Path $lab 'reference.xaml') (Join-Path $lab 'curves.xaml')
    if($LASTEXITCODE){throw 'Cannot build the independent reference.'}
}finally{Pop-Location}
# Isolate the .NET Framework host so assembly resolution is scoped to this
# build. LoadContent and RenderTargetBitmap do not require a visible Window.
@'
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

static class DetailHeroLab {
    static int dpi=96;
    static int Px(int dip){return (int)Math.Ceiling(dip*dpi/96.0);}
    const int Width=1920,Height=440,Header=106;
    const BindingFlags Instance=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
    const BindingFlags Static=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static;
    static readonly Assembly Host=Assembly.LoadFrom("Luma.Native.exe");
    static readonly Dictionary<string,DoubleAnimation> Curves=new Dictionary<string,DoubleAnimation>();
    static readonly MethodInfo Entry=Host.GetType("ClassicDetails",true).GetMethod("Entry177",Static);

    static DoubleAnimation[] NativePair(string target,int elapsed){
        return (DoubleAnimation[])Entry.Invoke(null,new object[]{target,TimeSpan.FromMilliseconds(elapsed)});
    }
    // Apply to real WPF dependency properties. Seek without a dispatcher
    // pump or sleeping and compare the computed properties, not just the keys.
    sealed class Pair {
        readonly Grid Element;
        readonly TranslateTransform shift=new TranslateTransform();
        readonly ClockGroup clocks;
        public Pair(Grid element,DoubleAnimation alpha,DoubleAnimation y){
            Element=element;
            Element.RenderTransform=shift;
            // Seek the parent, never the two children directly. Seeking a
            // root animation would discard its negative BeginTime on redraw.
            var pair=new ParallelTimeline{Duration=TimeSpan.FromMilliseconds(500)};
            pair.Children.Add(alpha);
            pair.Children.Add(y);
            clocks=(ClockGroup)pair.CreateClock(true);
            Element.ApplyAnimationClock(UIElement.OpacityProperty,(AnimationClock)clocks.Children[0]);
            shift.ApplyAnimationClock(TranslateTransform.YProperty,(AnimationClock)clocks.Children[1]);
        }
        public Point Seek(int ms){
            var tick=TimeSpan.FromMilliseconds(ms);
            clocks.Controller.SeekAlignedToLastTick(tick,TimeSeekOrigin.BeginTime);
            return new Point(Element.Opacity,shift.Y);
        }
    }
    static void RequireSame(Point actual,Point expected,string label){
        if(!(Math.Abs(actual.X-expected.X)<1e-9&&Math.Abs(actual.Y-expected.Y)<1e-9))
            throw new InvalidDataException(label+" native="+actual+" reference="+expected);
    }
    static void CheckMotion(){
        var storyboard=(Storyboard)XamlReader.Parse(File.ReadAllText("curves.xaml"));
        foreach(DoubleAnimation animation in storyboard.Children)
            Curves.Add(Storyboard.GetTargetName(animation),animation);
        int samples=0,late=0;
        foreach(string target in new[]{"actions","summary","headline"}){
            var opacity=Curves[target];
            var y=Curves[target=="actions"?"rise":target=="summary"?"reveal":"lift"];
            if(Storyboard.GetTargetProperty(opacity).Path!="Opacity"||Storyboard.GetTargetProperty(y).Path!="Y")
                throw new InvalidDataException("Unexpected target property");
            var expected=new Pair(new Grid(),opacity,y);
            var timelines=NativePair(target,0);
            var actual=new Pair(new Grid(),timelines[0],timelines[1]);
            int duration=(int)Math.Max(opacity.Duration.TimeSpan.TotalMilliseconds,y.Duration.TimeSpan.TotalMilliseconds);
            if(NativePair(target,duration)!=null)throw new InvalidDataException("Expired animation restarted");
            int count=0;
            for(int ms=0;ms<=320;ms+=5){
                Point sample=expected.Seek(ms);
                if(ms==0)RequireSame(sample,new Point(opacity.From.Value,y.From.Value),"Initial value "+target);
                if(ms==60&&!(sample.X>opacity.From&&sample.X<1&&sample.Y>0&&sample.Y<y.From))
                    throw new InvalidDataException("Inactive animation clock");
                if(ms==320)RequireSame(sample,new Point(1,0),"Final value "+target);
                RequireSame(actual.Seek(ms),sample,target+" @ "+ms);
                samples+=2;count++;
            }
            // A slow image or metadata result rebuilds the view mid-transition.
            // One of the two timelines may already be at its base value.
            foreach(int elapsed in new[]{37,205,255,299}){
                var resumed=NativePair(target,elapsed);
                if(resumed==null){
                    if(elapsed<duration)throw new InvalidDataException("Premature end");
                    continue;
                }
                var refresh=new Pair(new Grid(),resumed[0],resumed[1]);
                for(int offset=0;offset+elapsed<=320;offset+=10){
                    RequireSame(refresh.Seek(offset),expected.Seek(offset+elapsed),target+" redraw "+elapsed+"+"+offset);
                    late+=2;
                }
            }
            Console.WriteLine("PASS "+target+" / "+Storyboard.GetTargetName(y)+": "+count+" paired opacity/Y samples");
        }
        Console.WriteLine("PASS "+samples+" native property values vs original XAML, 0-320 ms.");
        Console.WriteLine("PASS "+late+" property values after late artwork and metadata redraws.");
    }

    static object New(string type,params object[] args){
        return Activator.CreateInstance(Host.GetType(type,true),Instance,null,args,null);
    }
    static byte[] Render(Grid frame,string path){
        frame.Measure(new Size(Width,Height));
        frame.Arrange(new Rect(0,0,Width,Height));
        frame.UpdateLayout();
        if(frame.ActualHeight!=Height||frame.ActualWidth!=Width||frame.RowDefinitions[0].ActualHeight!=Header)
            throw new InvalidDataException("Header dimensions changed");
        path=dpi+"-"+path;
        var bitmap=new RenderTargetBitmap(Px(Width),Px(Height),dpi,dpi,PixelFormats.Pbgra32);
        bitmap.Render(frame);
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bitmap));
        using(var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write))png.Save(stream);
        var buf=new byte[Px(Width)*Px(Height)*4];
        bitmap.CopyPixels(buf,Px(Width)*4,0);
        return buf;
    }
    static byte[] Native(string sample,string name,bool star,ImageSource logo,int ms){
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
            var frame=(Grid)((StackPanel)scroll.Content).Children[0];
            if(ms>=0){
                var pair=NativePair("headline",0);
                new Pair((Grid)frame.FindName("headline"),pair[0],pair[1]).Seek(ms);
            }
            return Render(frame,"native-"+sample+".png");
        }finally{type.GetMethod("Close",Instance).Invoke(view,null);}
    }
    static byte[] Reference(string sample,string name,bool star,ImageSource logo,int ms){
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
        if(ms>=0)new Pair((Grid)frame.FindName("headline"),Curves["headline"],Curves["lift"]).Seek(ms);
        var png=Render(frame,"reference-"+sample+".png");
        if(logo!=null&&((Image)frame.FindName("logoArt")).Source==null||
           logo==null&&((TextBlock)frame.FindName("title")).Text!=name)
            throw new InvalidDataException("Empty reference");
        return png;
    }
    static byte[] lastFrame;
    static int Compare(string sample,string name,bool star,ImageSource logo,int ms=-1){
        var native=Native(sample,name,star,logo,ms);
        var expected=Reference(sample,name,star,logo,ms);
        int header=0,title=0;
        int motion=0;
        for(int i=0;i<native.Length;i+=4){
            if(ms>=0&&i>=Px(Width)*Px(Header)*4&&BitConverter.ToInt32(native,i)!=BitConverter.ToInt32(lastFrame,i))motion++;
            if(BitConverter.ToInt32(native,i)==BitConverter.ToInt32(expected,i))continue;
            if(i<Px(Width)*Px(Header)*4)header++;else title++;
        }
        if(sample=="favorite"||ms>=0)lastFrame=native;
        if(ms>=0&&motion==0)throw new InvalidDataException("Animated frame did not change");
        Console.WriteLine("{0} / pixels changed, bar {1}, headline {2}, full {3}/{4}",sample,header,title,header+title,native.Length/4);
        return header+title;
    }
    [STAThread] static int Main(string[] args){
        try{
            Host.GetType("ClassicDetails",true).GetMethod("Check",Static).Invoke(null,null);
            Console.WriteLine("PASS native details interaction checks");
            CheckMotion();
            string name="En el horizonte de un planeta lejano El camino de las estrellas "+
                "La esperanza del último verano Dentro de la bruma y más allá";
            var logo=new DrawingImage(new GeometryDrawing(Brushes.LightBlue,new Pen(Brushes.Yellow,4),
                new EllipseGeometry(new Point(100,30),100,30)));
            int diff=0;
            dpi=Int32.Parse(args[0]);
            Console.WriteLine("Header · target "+dpi+" dpi");
            diff+=Compare("short","Una historia de Luma",false,null);
            diff+=Compare("favorite",name,true,null);
            diff+=Compare("logo",name,true,logo);
            foreach(int ms in new[]{60,120,180})diff+=Compare("time-"+ms,name,true,null,ms);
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
    # WPF shares glyph caches across draws. Keep targets of different
    # resolutions in independent processes to compare cold rendering.
    foreach($scale in 64,96,120,144,192){
        & "$lab\DetailHeroLab.exe" $scale
        if($LASTEXITCODE){throw "Header comparison failed at $scale dpi."}
    }
}finally{Pop-Location}
