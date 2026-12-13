using System;
using System.IO;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Playnite.SDK;

public sealed partial class LumaCollections {
    DispatcherTimer lookTimer62;
    string lastLook62;
    DateTime lookStamp62;
    internal static class Skin62 {
        internal static string family="xbox",accent="#B7A9FF",second="#60E6BA",background="#101117";
        static readonly Regex line=new Regex(@"\A([a-fA-F0-9]{6}) ([a-fA-F0-9]{6}) ([a-fA-F0-9]{6}) (xbox|ps|switch) (aurora|ocean|ember|orchid|forest|solar|custom) (-|[a-fA-F0-9]{32})\z");
        static readonly Regex buttons=new Regex(@"(?<![\p{L}\p{N}])(?:LB|RB|LT|RT|LS|RS|ABXY|[ABXY])(?![\p{L}\p{N}])");
        internal static bool Parse(string value){
            var m=line.Match(value??"");if(!m.Success)return false;
            accent="#"+m.Groups[1].Value;second="#"+m.Groups[2].Value;background="#"+m.Groups[3].Value;family=m.Groups[4].Value;
            return true;
        }
        internal static string Tone(string hex){
            switch(hex.ToUpperInvariant()){
                case "#65FFE0": case "#59F8DC":case "#63F8D9":case "#90F5FA":case "#65FDEB":return second;
                case "#83D1FF":case "#86E5FF":case "#4ACAFF":case "#9BD2FF":return accent;
                case "#06101B":case "#0B1523":return background;
                default:return hex;
            }
        }
        internal static string Button(string name){
            if(family=="ps")switch(name){
                case "A":return "✕";case "B":return "○";case "X":return "□";case "Y":return "△";
                case "LB":return "L1";case "RB":return "R1";case "LT":return "L2";case "RT":return "R2";
                case "LS":return "L3";case "RS":return "R3";case "Back":return "Share";
                case "ABXY":return "✕○□△";
            }
            if(family=="switch")switch(name){
                case "LB":return "L";case "RB":return "R";case "LT":return "ZL";case "RT":return "ZR";
                case "Back":return "−";
            }
            return name=="Back"?"▣":name;
        }
        internal static string Prompt(string raw){
            if(String.IsNullOrEmpty(raw)||raw.Length>320||family=="xbox")return raw;
            if(!Regex.IsMatch(raw,@"(^|\s{2})(?:[ABXY]|L[TBRS]|R[TBRS])(?:\s{2,}| / | · |$)|LB/RB|LT/RT"))return raw;
            return buttons.Replace(raw,m=>Button(m.Value));
        }
        static Color Color62(string hex){return (Color)ColorConverter.ConvertFromString(hex);}
        static SolidColorBrush Brush62(string hex){var b=new SolidColorBrush(Color62(hex));b.Freeze();return b;}
        static string TagTint(string label){
            if(family=="ps")switch(label){
                case "A":return "#85C6FF";case "B":return "#FF8C98";case "X":return "#F6A4D3";case "Y":return "#83FBD0";
            }
            if(family=="xbox")switch(label){
                case "A":return "#8AF2A6";case "B":return "#FF8F95";case "X":return "#85C6FF";case "Y":return "#FFE290";
            }
            return family=="switch"?second:accent;
        }
        // Construct known controls directly. A palette never contains markup.
        static DataTemplate PromptTemplate(string name){
            string symbol=Button(name);
            var view=new FrameworkElementFactory(typeof(Viewbox));
            view.SetValue(Viewbox.StretchProperty,Stretch.Uniform);
            var tile=new FrameworkElementFactory(typeof(Border));
            tile.SetValue(Border.CornerRadiusProperty,new CornerRadius(symbol.Length==1?17:8));
            tile.SetValue(Border.BorderThicknessProperty,new Thickness(1.6));
            tile.SetValue(Border.HeightProperty,34.0);
            tile.SetValue(Border.MinWidthProperty,symbol.Length==1?34.0:47.0);
            tile.SetValue(Border.PaddingProperty,new Thickness(3,0,3,1));
            tile.SetValue(Border.BackgroundProperty,Brush62(background));
            tile.SetValue(Border.BorderBrushProperty,Brush62(TagTint(name)));
            var text=new FrameworkElementFactory(typeof(TextBlock));
            text.SetValue(TextBlock.TextProperty,symbol);
            text.SetValue(TextBlock.FontFamilyProperty,new FontFamily("Segoe UI Symbol, Segoe UI"));
            text.SetValue(TextBlock.FontSizeProperty,family=="ps"&&symbol.Length==1?22.0:18.0);
            text.SetValue(TextBlock.FontWeightProperty,FontWeights.Bold);
            text.SetValue(TextBlock.ForegroundProperty,Brush62(TagTint(name)));
            text.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);
            text.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
            tile.AppendChild(text);view.AppendChild(tile);
            var dt=new DataTemplate{VisualTree=view};dt.Seal();return dt;
        }
        internal static void Apply(ResourceDictionary resources){
            resources["LumaAccent62"]=Brush62(accent);resources["LumaSecondary62"]=Brush62(second);
            resources["LumaGround62"]=Brush62(background);
            resources["LumaGlow62"]=Color62(second);resources["LumaShine62"]=Color62(accent);
            resources["GlyphColor"]=Color62(accent);resources["GlyphLightColor"]=Color62(second);
            foreach(var name in new[]{"A","B","X","Y","LT","RT","LB","RB","LS","RS","Back"})
                resources["ButtonPrompt"+name]=PromptTemplate(name);
        }
    }
    void UpdateLook62(){
        try{
            var path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LumaPC","look62.txt");
            var f=new FileInfo(path);
            if(!f.Exists||f.Length<28||f.Length>120||f.LastWriteTimeUtc==lookStamp62)return;
            var next=File.ReadAllText(path).Trim();
            if(next==lastLook62||!Skin62.Parse(next))return;
            var app=Application.Current;
            if(app==null||app.TryFindResource("LumaAccent62")==null)return;
            Skin62.Apply(app.Resources);lookStamp62=f.LastWriteTimeUtc;lastLook62=next;
            if(center!=null)center.RefreshSymbols62();
        }catch(IOException){}catch(UnauthorizedAccessException){}
        catch(Exception ex){if(logger!=null)logger.Warn("Luma · apariencia "+ex.GetType().Name);}
    }
    void StartLook62(){
        if(api.ApplicationInfo.Mode!=ApplicationMode.Fullscreen)return;
        UpdateLook62();
        lookTimer62=new DispatcherTimer(DispatcherPriority.Background,dispatcher){Interval=TimeSpan.FromMilliseconds(650)};
        lookTimer62.Tick+=delegate{if(running)UpdateLook62();};lookTimer62.Start();
    }
    internal sealed partial class GameCenter {
        string controls62="",rawHint62="";
        string Hint62 {set{rawHint62=value;if(hint!=null)hint.Text=Skin62.Prompt(value);}}
        void SetControls62(string raw){controls62=raw;if(controls!=null)controls.Text=Skin62.Prompt(raw);}
        sealed class Legend62 {
            public string Source,Shown,Color;
        }
        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<TextBlock,Legend62> legends62=
            new System.Runtime.CompilerServices.ConditionalWeakTable<TextBlock,Legend62>();
        static TextBlock Register62(TextBlock text,string source,string color){
            legends62.Add(text,new Legend62{Source=source??"",Shown=text.Text,Color=color});
            return text;
        }
        // Repaint visible controls without rebuilding pages, dropping selection,
        // starting another network request or reloading an embedded site.
        void PaintLegends62(DependencyObject item){
            if(item==null)return;
            var block=item as TextBlock;
            if(block!=null){
                Legend62 original;
                if(legends62.TryGetValue(block,out original)&&block.Text==original.Shown){
                    string symbol=Skin62.Prompt(original.Source);
                    if(block.Text!=symbol)block.Text=symbol;
                    original.Shown=symbol;
                    if(original.Color==Mint||original.Color==Blue)block.Foreground=B(original.Color);
                }
                return;
            }
            if(item.GetType().Namespace!=null&&item.GetType().Namespace.StartsWith("CefSharp",StringComparison.Ordinal))return;
            int count=VisualTreeHelper.GetChildrenCount(item);
            for(int i=0;i<count;i++)PaintLegends62(VisualTreeHelper.GetChild(item,i));
        }
        internal void RefreshSymbols62(){PaintLegends62(layer);SetControls62(controls62);Hint62=rawHint62;}
    }
}
