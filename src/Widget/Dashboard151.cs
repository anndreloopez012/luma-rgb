using System;
using System.Collections.Generic;
using System.Globalization;
using Windows.Foundation;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Automation;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;

namespace LumaPanel
{
    sealed partial class LightPanel
    {
        // Compact, reflowable rows. Game Bar remembers old sizes across upgrades,
        // so the body must also work below the current manifest's minimum height.
        internal readonly ScrollViewer HomeScroll151=Scroller151();
        internal readonly Grid home151=new Grid();
        readonly StackPanel sections151=new StackPanel();
        readonly Grid meters151=new Grid(),quickSound151=new Grid();
        readonly TextBlock meterHint151=Text("",11),audioHint151=Text("",12);
        readonly TextBlock noItems151=Text("Elige qué mostrar en Personalizar.",14);
        readonly TextBlock noAudio151=Text("Abre Luma para ver tus perfiles.",13);
        readonly Grid[] section151=new Grid[4],captions151=new Grid[4];
        readonly TextBlock[] headings151=new TextBlock[4];
        readonly FontIcon[] signs151=new FontIcon[4];
        readonly StackPanel[] bodies151=new StackPanel[4];
        readonly TextBlock[] quickValues151=new TextBlock[12],quickNames151=new TextBlock[12];
        readonly Canvas[] tinyCharts151=new Canvas[12];
        readonly Viewbox[] meterText151=new Viewbox[12];
        readonly Border[] readingBoxes151=new Border[12];
        internal readonly Button[] ReadingButtons151=new Button[12];
        static readonly int[] order151={5,1,2,3,4,6,9,7,10,8,11};
        static readonly string[] smallNames151={"","CPU","GPU","RAM","VRAM","FPS","1 % bajo","GPU °C","GPU W","CPU °C","CPU W","Batería"};
        readonly List<int> visibleMeters151=new List<int>();
        readonly List<Button[]> focusRows151=new List<Button[]>();
        readonly List<Button> quickKeys151=new List<Button>();
        readonly List<TextBlock> quickLabels151=new List<TextBlock>();
        readonly List<Border> quickTiles151=new List<Border>();
        readonly List<FontIcon> quickGlyphs151=new List<FontIcon>();
        internal Button[] AudioShortcuts151 {get{return quickKeys151.ToArray();}}
        string quickSignature151;
        bool initialized151,short151,narrow151,pocket151,battery151;
        double available151,viewport151,scale151=1;
        int soundColumns151=2;
        bool tight151;
        internal bool ClippedAudio151 {get{return quickLabels151.Exists(t=>t.IsTextTrimmed);}}
        int meterColumns151;
        internal string Display129 {get;private set;}
        bool WantsMetrics151 {get{return !settingsOpen151&&!audioOpen&&visibleMeters151.Count>0;}}

        static ScrollViewer Scroller151(){
            return new ScrollViewer{HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
                HorizontalScrollMode=ScrollMode.Disabled,VerticalScrollMode=ScrollMode.Auto,ZoomMode=ZoomMode.Disabled,
                IsTabStop=false,IsVerticalRailEnabled=true,BringIntoViewOnFocusChange=true};
        }
        static Visibility When151(bool show){return show?Visibility.Visible:Visibility.Collapsed;}
        static void Slot151(FrameworkElement element,int col,int row){
            Grid.SetColumn(element,col);Grid.SetRow(element,row);
        }
        static void SetColumns151(Grid grid,int count,int rows){
            if(grid.ColumnDefinitions.Count!=count){
                grid.ColumnDefinitions.Clear();
                for(int i=0;i<count;i++)Col(grid);
            }
            if(grid.RowDefinitions.Count!=rows){
                grid.RowDefinitions.Clear();
                for(int i=0;i<rows;i++)Row(grid,1);
            }
        }
        void BuildDashboard151(string dir){
            BuildSettings151(dir);
            HomeScroll151.Content=home151;
            Add(Root,HomeScroll151,0,1);
            home151.Children.Add(sections151);
            noItems151.HorizontalAlignment=HorizontalAlignment.Center;
            noItems151.Foreground=Ink(0xbfcee5);
            home151.Children.Add(noItems151);
            var names=new[]{"Rendimiento","Iluminación","Mando","Audio"};
            var marks=new[]{"\uE9D9","\uE706","\uE7FC","\uE767"};
            var notes=new FrameworkElement[]{meterHint151,chipBox,padHint,audioHint151};
            for(int i=0;i<4;i++){
                var group=section151[i]=new Grid();
                group.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
                group.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
                var head=captions151[i]=new Grid{Margin=new Thickness(5,0,5,0)};
                Col(head,0);Col(head,0);Col(head);Col(head,0);Col(head,0);
                signs151[i]=AudioGlyph(marks[i],14);
                Add(head,signs151[i],0);
                var title=headings151[i]=Text(names[i],14);
                title.Margin=new Thickness(7,0,0,0);
                Add(head,title,1);
                var rule=new Border{Height=1,Margin=new Thickness(10,0,10,0),Background=Glass(0xbaddef,28)};
                Add(head,rule,2);
                Add(head,notes[i],3);
                if(i==0||i==3){
                    var button=i==0?MonitorOpen:AudioOpen;
                    button.Content=head;
                    button.Width=Double.NaN;
                    Add(head,new FontIcon{FontFamily=new FontFamily("Segoe MDL2 Assets"),Glyph="\uE76C",FontSize=10,
                        Foreground=Ink(0xadc6db),Margin=new Thickness(6,0,1,0),IsTextScaleFactorEnabled=false},4);
                    Add(group,button,0);
                }else Add(group,head,0);
                var body=bodies151[i]=new StackPanel();
                Add(group,body,0,1);
                sections151.Children.Add(group);
            }
            bodies151[0].Children.Add(meters151);
            bodies151[1].Children.Add(palette);bodies151[1].Children.Add(modes);
            bodies151[2].Children.Add(pads);
            bodies151[3].Children.Add(quickSound151);
            noAudio151.HorizontalAlignment=HorizontalAlignment.Center;
            noAudio151.Foreground=Ink(0xbac9de);
            noAudio151.Margin=new Thickness(5,8,0,8);
            bodies151[3].Children.Add(noAudio151);
            audioHint151.TextTrimming=TextTrimming.CharacterEllipsis;
            foreach(int id in order151)MakeMeter151(id);
            initialized151=true;
            ReconcileAudio151();
            RefreshVisuals151();
        }
        void RefreshVisuals151(){
            if(!initialized151)return;
            StyleFps151();
            for(int i=0;i<4;i++){
                signs151[i].Foreground=Ink(Tint62(i%2==0?panelSecond:panelAccent,0xffffff,76));
            }
            quickSignature151=null;ReconcileAudio151();
        }
        void SetDashboard151(bool show){
            HomeScroll151.Visibility=When151(show);
            if(show)Layout151();
            else FpsButton151.XYFocusDown=Settings151.XYFocusDown=audioOpen?AudioBack:monitorOpen145?MonitorBack:Reset151;
        }
        internal void FocusMode() {
            if(audioOpen)FocusAudio113();
            else if(monitorOpen145)MonitorBack.Focus(FocusState.Programmatic);
            else if(settingsOpen151)Settings151.Focus(FocusState.Programmatic);
            else if(section151[1].Visibility==Visibility.Visible&&modes.Visibility==Visibility.Visible&&Keys[10+mode].Visibility==Visibility.Visible)
                Keys[10+mode].Focus(FocusState.Programmatic);
            else if(focusRows151.Count>1)focusRows151[1][0].Focus(FocusState.Programmatic);
            else Settings151.Focus(FocusState.Programmatic);
        }
        void Resize(double width,double height){
            if(!(width>0&&height>0))return;
            short151=height<455;narrow151=width<410;pocket151=height<410;tight151=height<380;
            int pad=narrow151?8:12;
            int top=tight151?2:short151?3:5;
            Root.Padding=new Thickness(pad,top,pad,tight151?2:short151?4:8);
            line67.Margin=new Thickness(-pad,-top,-pad,0);
            header.Height=tight151?33:pocket151?35:short151?39:46;
            viewport151=height-header.Height-top-Root.Padding.Bottom;
            Root.RowDefinitions[0].Height=new GridLength(header.Height);
            header.Margin=new Thickness(3,0,3,0);
            mark.Width=narrow151?22:27;mark.Height=narrow151?15:19;
            word.FontSize=narrow151?18:20;
            available151=Math.Max(260,width-2*pad);
            scale151=Math.Min(1.22,Math.Max(.83,(height-header.Height-14)/435));
            HomeScroll151.Padding=new Thickness(0,0,0,0);
            sections151.Margin=new Thickness(0,0,0,tight151?0:3);
            ResizeAudio113(width,height);
            ResizeMonitor145(width,height);
            ResizeSettings151(width,height);
            Layout151();
        }
        void Layout151(){
            if(!initialized151||available151<=0)return;
            int gap=tight151?0:pocket151?1:short151?3:5;
            int headerSize=tight151?20:pocket151?21:short151?22:26;
            for(int i=0;i<4;i++){
                captions151[i].Height=headerSize;
                headings151[i].FontSize=short151?13:14;
                section151[i].Margin=new Thickness(0,i==0?0:gap,0,0);
            }
            padHint.MaxWidth=.53*available151;
            padHint.FontSize=chip.FontSize=audioHint151.FontSize=short151?11:12;
            if(hasPad)FitPad145();
            audioHint151.MaxWidth=.55*available151;
            chipBox.Padding=new Thickness(6,0,6,0);
            chipBox.Height=short151?18:20;
            int colors=Pack151(palette,Keys,0,10,"c",null);
            int lighting=Pack151(modes,Keys,10,3,"l",new[]{1.0,1.12,1.44});
            int buttons=Pack151(pads,PadKeys,0,4,"p",new[]{1.0,.84,1.16,1.0});
            section151[1].Visibility=When151((colors+lighting)>0&&!Hidden151("lights"));
            section151[2].Visibility=When151(hasPad&&buttons>0&&!Hidden151("pads"));
            pads.Visibility=section151[2].Visibility;
            double sw=Math.Min(49,Math.Floor(available151/Math.Max(1,colors))-2);
            palette.Height=pocket151?32:Math.Round(40*scale151);
            foreach(var ring in rings){
                ring.Width=sw;
                ring.Height=Math.Min(sw,palette.Height-2);
            }
            modes.Height=pocket151?34:Math.Round(43*scale151);
            pads.Height=pocket151?34:Math.Round(45*scale151);
            for(int i=0;i<3;i++){
                double space=Field151(modes,i)-13;
                labels[i].FontSize=narrow151?12:14;
                icons[i].Width=icons[i].Height=narrow151?17:21;
                labels[i].Measure(new Size(1000,100));
                icons[i].Visibility=When151(labels[i].DesiredSize.Width+icons[i].Width+6<=space);
                if(space>0&&labels[i].DesiredSize.Width>space)labels[i].FontSize=Math.Max(10,labels[i].FontSize*space/labels[i].DesiredSize.Width);
            }
            for(int i=0;i<4;i++){
                padLabels[i].FontSize=narrow151?12:13;
                padLabels[i].Measure(new Size(1000,100));
                double space=Field151(pads,i)-14-padLabels[i].DesiredSize.Width;
                double icon=Math.Min(pads.Height-16,Math.Min(29,space-4));
                padSymbols[i].Visibility=When151(icon>13);
                padSymbols[i].Width=padSymbols[i].Height=Math.Max(12,i==3?Math.Min(19,icon):icon);
            }
            ArrangeMeters151();
            ArrangeSound151();
            FitDashboard151();
            bool any=false;foreach(var s in section151)if(s.Visibility==Visibility.Visible)any=true;
            noItems151.Visibility=When151(!any);
            if(!settingsOpen151&&!audioOpen&&!monitorOpen145)Route151();
        }
        int Pack151(Grid tray,Button[] keys,int start,int length,string token,double[] weights){
            int count=0;
            for(int k=0;k<length;k++){
                var b=keys[start+k];
                bool shown=!Hidden151(token+k);
                b.Visibility=When151(shown);
                tray.ColumnDefinitions[k].Width=new GridLength(shown?(weights==null?1:weights[k]):0,GridUnitType.Star);
                if(shown)count++;
            }
            tray.Visibility=When151(count>0);
            return count;
        }
        double Field151(Grid host,int index){
            double sum=0;
            foreach(var col in host.ColumnDefinitions)sum+=col.Width.Value;
            return available151*host.ColumnDefinitions[index].Width.Value/Math.Max(sum,.01);
        }
        // Button navigation is rebuilt after edits, hardware changes and wrapping.
        // Explicit links let the Game Bar stick cross the scrolling viewport.
        void RowLinks151(IEnumerable<Button> keys,int columns=1000){
            var group=new List<Button>();
            foreach(var k in keys){
                if(!k.IsEnabled||k.Visibility!=Visibility.Visible)continue;
                group.Add(k);
                if(group.Count==columns){focusRows151.Add(group.ToArray());group.Clear();}
            }
            if(group.Count>0)focusRows151.Add(group.ToArray());
        }
        void Route151(){
            focusRows151.Clear();
            RowLinks151(new[]{FpsButton151,Settings151});
            if(section151[0].Visibility==Visibility.Visible){
                RowLinks151(new[]{MonitorOpen});
                var line=new List<Button>();
                foreach(int id in visibleMeters151)line.Add(ReadingButtons151[id]);
                RowLinks151(line,meterColumns151);
            }
            if(section151[1].Visibility==Visibility.Visible){
                RowLinks151(new ArraySegment<Button>(Keys,0,10));
                RowLinks151(new ArraySegment<Button>(Keys,10,3));
            }
            if(section151[2].Visibility==Visibility.Visible)RowLinks151(PadKeys);
            if(section151[3].Visibility==Visibility.Visible){
                RowLinks151(new[]{AudioOpen});
                for(int n=0;n<quickKeys151.Count;n+=soundColumns151){
                    var list=quickKeys151.GetRange(n,Math.Min(soundColumns151,quickKeys151.Count-n));
                    RowLinks151(list);
                }
            }
            int tab=0;
            for(int row=0;row<focusRows151.Count;row++){
                var line=focusRows151[row];
                for(int col=0;col<line.Length;col++){
                    var b=line[col];
                    b.TabIndex=tab++;
                    b.XYFocusLeft=col==0?null:line[col-1];
                    b.XYFocusRight=col+1==line.Length?null:line[col+1];
                    b.XYFocusUp=row>0?Target151(row-1,col,line.Length):null;
                    b.XYFocusDown=row+1<focusRows151.Count?Target151(row+1,col,line.Length):null;
                }
            }
        }
        Button Target151(int row,int index,int count){
            var line=focusRows151[row];
            return line[Math.Min(line.Length-1,(int)((index+.5)*line.Length/count))];
        }

        static int MeterColor151(int id){return id==11?0xffd075:inks145[id];}
        static string MeterLabel151(int id){return id==11?"Batería":labels145[id];}
        void MakeMeter151(int id){
            var b=ReadingButtons151[id]=AudioButton(MeterLabel151(id),50+id);
            b.Margin=new Thickness(2,1,2,1);
            var grid=new Grid();
            int c=MeterColor151(id);
            var panel=readingBoxes151[id]=new Border{Child=grid,CornerRadius=new CornerRadius(10),BorderThickness=new Thickness(1),
                Background=Blend(Tint62(c,0x111528,13),Tint62(c,0x0b1223,5)),BorderBrush=Glass(c,39)};
            var plot=tinyCharts151[id]=new Canvas{Margin=new Thickness(4,0,4,1),Height=8,VerticalAlignment=VerticalAlignment.Bottom};
            plot.SizeChanged+=delegate{Trace151(id);};
            var tag=quickNames151[id]=Text(smallNames151[id],11);
            tag.Foreground=Ink(Tint62(c,0xffffff,71));
            var reading=quickValues151[id]=Text("—",15);
            reading.FontWeight=Windows.UI.Text.FontWeights.Bold;
            var text=new StackPanel{VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
            reading.HorizontalAlignment=tag.HorizontalAlignment=HorizontalAlignment.Center;
            text.Children.Add(tag);text.Children.Add(reading);
            grid.Children.Add(plot);
            grid.Children.Add(meterText151[id]=new Viewbox{StretchDirection=StretchDirection.DownOnly,Child=text,Margin=new Thickness(1,1,1,3)});
            b.Content=panel;
            b.Click+=delegate{
                if(id==11){ShowMonitor145(true);return;}
                for(int p=0;p<pages145.Length;p++){
                    int k=Array.IndexOf(pages145[p],id);
                    if(k<0)continue;
                    page145=p;ShowMonitor145(true);ZoomMonitor145(k);break;
                }
            };
            Respond67(b,panel,1.025);
            Add(meters151,b,0);
        }
        void ArrangeMeters151(){
            visibleMeters151.Clear();
            battery151=Passive151(11)>=0&&!Hidden151("r11");
            foreach(int id in order151){
                bool show=!Hidden151("r"+id)&&(id!=11||battery151&&visibleMeters151.Count==0);
                ReadingButtons151[id].Visibility=When151(show);
                if(show)visibleMeters151.Add(id);
            }
            section151[0].Visibility=When151(!Hidden151("stats")&&visibleMeters151.Count>0);
            int n=visibleMeters151.Count;
            int rows=Math.Max(1,(n+4)/5);
            meterColumns151=Math.Max(1,(n+rows-1)/rows);
            SetColumns151(meters151,meterColumns151,rows);
            meters151.Height=rows*(tight151?33:pocket151?35:Math.Round(50*scale151));
            foreach(int id in visibleMeters151){
                tinyCharts151[id].Visibility=When151(!short151);
                quickValues151[id].FontSize=short151?14:16;
                quickNames151[id].FontSize=short151?11:12;
                meterText151[id].Margin=short151?new Thickness(1,0,1,0):new Thickness(1,0,1,7);
            }
            for(int i=0;i<n;i++)Slot151(ReadingButtons151[visibleMeters151[i]],i%meterColumns151,i/meterColumns151);
            DrawReadings151();
        }
        int Passive151(int id){
            if(data129==null)return -1;
            foreach(var s in data129){
                string unit=id==5?" FPS":id==7?" °C":"";
                string prefix=id==1?"CPU ":id==2?"GPU ":id==11?"BAT ":"";
                int n;
                if(unit!=""&&s.EndsWith(unit,StringComparison.Ordinal)&&Int32.TryParse(s.Substring(0,s.Length-unit.Length),out n))return n;
                if(prefix!=""&&s.StartsWith(prefix,StringComparison.Ordinal)&&Int32.TryParse(s.Split(' ')[1],out n))return n;
            }
            return -1;
        }
        void DrawReadings151(){
            if(!initialized151)return;
            if((Passive151(11)>=0&&!Hidden151("r11"))!=battery151){Layout151();return;}
            var report=new List<string>();
            int[] row=records145==null?null:records145[records145.Length-1];
            foreach(int id in visibleMeters151){
                int n=id==11||row==null?Passive151(id):row[id];
                string units=id==11?" %":id>=7?"":id==6?"":units145[id];
                string text=n<0?"—":n.ToString(CultureInfo.InvariantCulture)+units;
                string name=MeterLabel151(id)+" · "+(n<0?"Sin lectura":n+(id==11?" %":id==5?" FPS":units145[id]));
                if(n>=0)report.Add(id==5?text+" FPS":smallNames151[id]+" "+text);
                quickValues151[id].Text=text;
                quickValues151[id].Foreground=Ink(n<0?0x94a6bf:0xffffff);
                AutomationProperties.SetName(ReadingButtons151[id],name);
                ToolTipService.SetToolTip(ReadingButtons151[id],name);
                Trace151(id);
            }
            Display129=String.Join(" · ",report);
            meterHint151.Text=battery151?"Batería "+Passive151(11)+" % · 60 s":report.Count==0?"Esperando datos":"Gráficas · 60 s";
            meterHint151.Foreground=Ink(report.Count==0?0xc0c7e0:panelSecond);
            AutomationProperties.SetName(MonitorOpen,"Ver gráficas · "+Display129);
        }
        void Trace151(int id){
            var chart=tinyCharts151[id];
            chart.Children.Clear();
            if(short151||id==11||records145==null||!WantsMetrics151||monitorOpen145||chart.ActualWidth<5)return;
            var stroke=Glass(MeterColor151(id),110);
            double max=scales145[id];
            foreach(var row in records145)max=Math.Max(max,row[id]);
            Windows.UI.Xaml.Shapes.Polyline trace=null;
            int prev=0;
            foreach(var row in records145){
                if(row[id]<0){trace=null;continue;}
                if(trace==null||prev-row[0]>5000){
                    trace=new Windows.UI.Xaml.Shapes.Polyline{Stroke=stroke,StrokeThickness=1.2,StrokeLineJoin=PenLineJoin.Round};
                    chart.Children.Add(trace);
                }
                trace.Points.Add(new Point((1-row[0]/60000.0)*chart.ActualWidth,7-row[id]/max*5));
                prev=row[0];
            }
        }
        void ReconcileAudio151(){
            if(!initialized151)return;
            var list=choices.FindAll(p=>!Hidden151("a-"+p.Id));
            string signature=String.Join("\n",list.ConvertAll(p=>p.Id+" "+p.Name));
            bool changed=signature!=quickSignature151;
            if(changed){
                quickSignature151=signature;
                quickKeys151.Clear();quickLabels151.Clear();quickTiles151.Clear();quickGlyphs151.Clear();
                quickSound151.Children.Clear();
                foreach(var choice in list){
                    string id=choice.Id;
                    var b=AudioButton(choice.Name,90+quickKeys151.Count);
                    b.Margin=new Thickness(2,2,2,2);
                    var face=new Grid{Margin=new Thickness(8,1,8,1)};
                    Col(face,0);Col(face);
                    var icon=AudioGlyph("\uE767",15);icon.Margin=new Thickness(0,0,7,0);
                    var label=Text("",13);label.TextWrapping=TextWrapping.Wrap;label.MaxLines=2;label.TextTrimming=TextTrimming.CharacterEllipsis;
                    var tile=new Border{Child=face,CornerRadius=new CornerRadius(10),BorderThickness=new Thickness(1)};
                    Add(face,icon,0);Add(face,label,1);
                    b.Content=tile;
                    Respond67(b,tile);
                    b.Click+=delegate{SelectChoice151(id,tile);};
                    Add(quickSound151,b,0);
                    quickKeys151.Add(b);quickTiles151.Add(tile);quickLabels151.Add(label);quickGlyphs151.Add(icon);
                }
                if(settingsOpen151)RebuildVisibility151();
            }
            bool routeChanged=false;
            for(int k=0;k<list.Count;k++){
                var p=list[k];var b=quickKeys151[k];var tile=quickTiles151[k];
                var label=quickLabels151[k];var icon=quickGlyphs151[k];
                bool live=p.Id==audioActive,wait=p.Id==audioPending,bad=!p.Available||live&&audioWarning;
                int c=bad||wait?0xffbf75:live?panelSecond:panelAccent;
                if(b.IsEnabled!=p.Available)routeChanged=true;
                b.IsEnabled=p.Available;
                label.Text=p.Name;
                icon.Foreground=Ink(bad||wait||live?c:0xb3c8e1);
                icon.Glyph=wait?"\uE895":bad?"\uE7BA":live?"\uE73E":p.Id=="system"?"\uE7F4":p.Id=="all"?"\uE767":p.Id[0]=='o'?"\uE7F5":"\uE9E9";
                tile.Background=Blend(Tint62(c,panelBase,live?29:11),Tint62(c,panelBase,live?14:5));
                tile.BorderBrush=Glass(c,live||wait?185:45);
                label.Foreground=Ink(live?Tint62(c,0xffffff,52):0xe7ebff);
                string detail=p.Name+" · "+p.Description;
                ToolTipService.SetToolTip(b,detail);
                AutomationProperties.SetName(b,detail);
                AutomationProperties.SetItemStatus(b,wait?"Aplicando":bad?"Revisar":live?"En uso":"");
            }
            var selected=choices.Find(p=>p.Id==audioActive);
            audioHint151.Text=choices.Count==0?"Sin conexión":audioPending!=null?"Aplicando…":audioFailed?"Vuelve a intentarlo":
                audioWarning?"Revisa las salidas":selected==null?"Perfiles":selected.Name;
            audioHint151.Foreground=Ink(audioFailed||audioWarning?0xffbf75:panelSecond);
            if(changed)Layout151();
            else if(routeChanged&&!audioOpen&&!monitorOpen145&&!settingsOpen151)Route151();
        }
        void ArrangeSound151(){
            int count=quickKeys151.Count;
            section151[3].Visibility=When151(!Hidden151("audio")&&(count>0||choices.Count==0));
            noAudio151.Visibility=When151(choices.Count==0);
            soundColumns151=count>=5&&available151>=328?3:2;
            int rows=(count+soundColumns151-1)/soundColumns151;
            SetColumns151(quickSound151,soundColumns151,rows);
            int max=0;
            bool dense=soundColumns151==3||tight151;
            for(int k=0;k<count;k++){
                var b=quickKeys151[k];
                int col=k%soundColumns151;
                int span=k==count-1?soundColumns151-col:1;
                Slot151(b,col,k/soundColumns151);
                Grid.SetColumnSpan(b,span);
                var label=quickLabels151[k];
                var icon=quickGlyphs151[k];
                var face=(Grid)quickTiles151[k].Child;
                int pad=dense?5:8;
                b.Margin=new Thickness(2,1,2,1);
                face.Margin=new Thickness(pad,0,pad,0);
                icon.Margin=new Thickness(0,0,dense?4:7,0);
                icon.FontSize=dense?13:15;
                label.FontSize=narrow151||dense?12:13;
                label.MaxLines=0;
                double textWidth=Math.Floor(available151*span/soundColumns151)-2*pad-8;
                label.Measure(new Size(Math.Max(42,textWidth-icon.FontSize-icon.Margin.Right),150));
                bool hideIcon=label.DesiredSize.Height>34;
                icon.Visibility=When151(!hideIcon);
                label.HorizontalAlignment=hideIcon?HorizontalAlignment.Center:HorizontalAlignment.Stretch;
                if(hideIcon)label.Measure(new Size(textWidth,150));
                if(label.DesiredSize.Height>(tight151?29:34)){
                    label.FontSize=11;
                    label.Measure(new Size(Math.Max(42,textWidth-(hideIcon?0:icon.FontSize+icon.Margin.Right)),150));
                }
                max=Math.Max(max,(int)Math.Ceiling(label.DesiredSize.Height)+4);
            }
            quickSound151.Height=rows*Math.Max(max,pocket151?33:Math.Round(43*scale151));
        }

        // Measure the actual content area supplied by the Game Bar host. Its
        // caption and per-monitor rounding can take a few DIPs off the request.
        // Recover those DIPs from spacing first, then from comfortable rows.
        // The scrolling surface remains accessible for legacy frames and long lists.
        void FitDashboard151(){
            if(viewport151<305||quickSound151.RowDefinitions.Count>3)return;
            sections151.Measure(new Size(available151,Double.PositiveInfinity));
            double over=Math.Ceiling(sections151.DesiredSize.Height-viewport151+2);
            if(over<=0)return;
            for(int i=0;i<4;i++){
                if(section151[i].Visibility!=Visibility.Visible)continue;
                over-=section151[i].Margin.Top;
                section151[i].Margin=new Thickness(0);
            }
            while(over>0){
                bool changed=false;
                for(int i=0;i<4;i++){
                    if(section151[i].Visibility!=Visibility.Visible||captions151[i].Height<=(i==0||i==3?20:19))continue;
                    captions151[i].Height--;
                    changed=true;over--;
                }
                if(!changed)break;
            }
            if(over<=0)return;
            if(section151[1].Visibility==Visibility.Visible){
                if(modes.Visibility==Visibility.Visible){
                    var shave=Math.Min(over,Math.Max(0,modes.Height-34));
                    modes.Height-=shave;over-=shave;
                }
                if(palette.Visibility==Visibility.Visible){
                    var shave=Math.Min(over,Math.Max(0,palette.Height-32));
                    palette.Height-=shave;over-=shave;
                    foreach(var ring in rings)ring.Height=Math.Min(ring.Width,palette.Height-2);
                }
            }
            if(over>0&&section151[2].Visibility==Visibility.Visible)
                pads.Height=Math.Max(34,pads.Height-over);
        }
    }
}
