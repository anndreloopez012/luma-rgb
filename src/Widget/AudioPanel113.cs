using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using Windows.Foundation;
using Windows.System;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Automation;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;

namespace LumaPanel
{
    sealed partial class LightPanel
    {
        sealed class AudioChoice {
            internal string Id, Name, Description;
            internal bool Available;
        }

        readonly Grid audio=new Grid { Visibility=Visibility.Collapsed };
        readonly Grid audioBar=new Grid(), audioPages=new Grid();
        readonly StackPanel audioMessage=new StackPanel { VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center };
        internal readonly Button AudioOpen=AudioButton("Perfiles de audio",17);
        internal readonly Button AudioBack=AudioButton("Volver a iluminación y mando",18);
        internal readonly Button AudioPrevious=AudioButton("Página anterior",19);
        internal readonly Button AudioNext=AudioButton("Página siguiente",20);
        internal readonly Button[] AudioKeys=new Button[4];
        readonly Border[] audioTiles=new Border[4];
        readonly FontIcon[] audioIcons=new FontIcon[4];
        readonly TextBlock[] audioNames=new TextBlock[4],audioDetails=new TextBlock[4];
        readonly LinearGradientBrush audioWaveInk=Blend(0x8fffe9,0xbbadff);
        readonly Grid audioWave=new Grid {Opacity=.85,IsHitTestVisible=false};
        readonly TextBlock audioStatus=Text("",12),audioPageCount=Text("",12);
        readonly TextBlock audioLabel=Text("Audio",12);
        readonly Border audioPill=new Border{CornerRadius=new CornerRadius(9),BorderThickness=new Thickness(1)};
        readonly List<AudioChoice> choices=new List<AudioChoice>();
        string audioState,audioCommand,audioActive,audioPending;
        bool audioOpen,audioWarning,audioFailed;
        DateTime audioStamp,audioSent;
        int audioPage,audioMirrors;
        int PageCount { get { return (choices.Count+3)/4; } }

        static Button AudioButton(string title,int tab) {
            var b=new Button {Padding=new Thickness(0),BorderThickness=new Thickness(0),
                CornerRadius=new CornerRadius(10),MinHeight=0,MinWidth=0,TabIndex=tab,UseSystemFocusVisuals=true,
                HorizontalAlignment=HorizontalAlignment.Stretch,VerticalAlignment=VerticalAlignment.Stretch,
                HorizontalContentAlignment=HorizontalAlignment.Stretch,VerticalContentAlignment=VerticalAlignment.Stretch,
                FocusVisualMargin=new Thickness(-1),FocusVisualPrimaryBrush=Ink(0xffffff),FocusVisualSecondaryBrush=Ink(0x16253b),
                Background=new SolidColorBrush(Windows.UI.Colors.Transparent)};
            AutomationProperties.SetName(b,title);
            ToolTipService.SetToolTip(b,title);
            return b;
        }
        static FontIcon AudioGlyph(string code,double size) {
            return new FontIcon {FontFamily=new FontFamily("Segoe MDL2 Assets"),Glyph=code,FontSize=size,
                IsTextScaleFactorEnabled=false,Foreground=Ink(0xd3dffe),VerticalAlignment=VerticalAlignment.Center};
        }
        void BuildAudio113(string dir) {
            audioState=Path.Combine(dir,"audio113.txt");
            audioCommand=Path.Combine(dir,"audio-select113.txt");
            var strip=new StackPanel {Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center,
                HorizontalAlignment=HorizontalAlignment.Center};
            foreach(double h in new double[]{5,10,14,8,4})
                strip.Children.Add(new Border {Width=2,Height=h,VerticalAlignment=VerticalAlignment.Center,
                    CornerRadius=new CornerRadius(1),Margin=new Thickness(1,0,1,0),Background=Blend(0xb9fff0,0x87c5ff)});
            audioLabel.Margin=new Thickness(5,0,0,0);
            strip.Children.Add(audioLabel);
            audioPill.Child=strip;
            AudioOpen.Content=audioPill;
            Respond67(AudioOpen,audioPill,1.035);
            AudioOpen.Margin=new Thickness(8,0,0,0);
            AudioOpen.Width=76;
            AudioOpen.MaxHeight=29;
            Col(header,0);Add(header,AudioOpen,4);
            AudioOpen.XYFocusDown=Keys[9];
            foreach(var b in Keys)if(b.TabIndex<10)b.XYFocusUp=AudioOpen;
            AudioOpen.Click+=(s,e)=>ShowAudio113(true);

            Grid.SetRowSpan(audio,4);
            Add(Root,audio,0);
            Row(audio,1);Row(audio,2);Row(audio,2);
            Col(audio);Col(audio);
            Grid.SetColumnSpan(audioBar,2);
            Add(audio,audioBar,0);
            Col(audioBar,0);Col(audioBar);Col(audioBar,0);
            var back=new StackPanel {Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
            back.Children.Add(AudioGlyph("\uE72B",15));
            var title=Text("Audio",16);
            title.Margin=new Thickness(7,0,5,0);
            back.Children.Add(title);
            var previous=new Border{Child=back,CornerRadius=new CornerRadius(9),Padding=new Thickness(7,0,4,0),Background=Glass(0x8594cf,31)};
            AudioBack.Content=previous;Respond67(AudioBack,previous,1.035);AudioBack.Click+=(s,e)=>ShowAudio113(false);
            Add(audioBar,AudioBack,0);
            audioStatus.TextTrimming=TextTrimming.CharacterEllipsis;
            audioStatus.Margin=new Thickness(21,0,5,0);
            Add(audioBar,signal67,1);
            AutomationProperties.SetLiveSetting(audioStatus,Windows.UI.Xaml.Automation.Peers.AutomationLiveSetting.Polite);
            Add(audioBar,audioStatus,1);
            Add(audioBar,audioPages,2);
            Col(audioPages,0);Col(audioPages,0);Col(audioPages,0);
            AudioPrevious.Width=AudioNext.Width=30;
            AudioPrevious.Content=AudioGlyph("\uE76B",12);
            AudioNext.Content=AudioGlyph("\uE76C",12);
            AudioPrevious.Background=AudioNext.Background=Glass(0xa8b0ff,23);
            AudioPrevious.MaxHeight=AudioNext.MaxHeight=27;
            Respond67(AudioPrevious,(FontIcon)AudioPrevious.Content,1.16);
            Respond67(AudioNext,(FontIcon)AudioNext.Content,1.16);
            AudioPrevious.Click+=(s,e)=>MoveAudio113(-1);
            AudioNext.Click+=(s,e)=>MoveAudio113(1);
            audioPageCount.Margin=new Thickness(3,0,3,0);
            Add(audioPages,AudioPrevious,0);Add(audioPages,audioPageCount,1);Add(audioPages,AudioNext,2);
            for(int k=0;k<4;k++) {
                int slot=k;
                var button=AudioKeys[k]=AudioButton("",21+k);
                button.Margin=new Thickness(3,2,3,2);
                var tile=audioTiles[k]=new Border{BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(11),IsHitTestVisible=false};
                button.Content=tile;Respond67(button,tile);
                var layout=new Grid();
                Col(layout,0);Col(layout);
                tile.Child=layout;
                var sound=soundLines[k]=Contour67(audioWaveInk,7,.27);
                sound.Margin=new Thickness(0,1,5,1);sound.VerticalAlignment=VerticalAlignment.Bottom;
                sound.HorizontalAlignment=HorizontalAlignment.Right;sound.Width=63;sound.Height=25;
                Add(layout,sound,1);
                var icon=audioIcons[k]=AudioGlyph("\uE7F5",18);
                var badge=speakerBadges[k]=new Border{CornerRadius=new CornerRadius(11),Child=icon,VerticalAlignment=VerticalAlignment.Center};
                Add(layout,badge,0);
                var body=new StackPanel {VerticalAlignment=VerticalAlignment.Center};
                Add(layout,body,1);
                var name=audioNames[k]=Text("",14);
                name.TextTrimming=TextTrimming.CharacterEllipsis;
                var detail=audioDetails[k]=Text("",12);
                detail.TextTrimming=TextTrimming.CharacterEllipsis;
                body.Children.Add(name);
                body.Children.Add(detail);
                button.Click+=(s,e)=>SelectAudio113(slot);
                Add(audio,button,k%2,1+k/2);
            }
            // The last page can contain a single output. Give it the full
            // surface and an equalizer motif instead of leaving three holes.
            for(int i=0;i<27;i++){
                Col(audioWave);
                var value=Math.Abs(Math.Sin(i*.47)*Math.Cos(i*.12));
                var column=new Grid();
                double strength=(1-value)*.42;
                Row(column,strength);Row(column,1-2*strength);Row(column,strength);
                Add(column,new Border{Background=audioWaveInk,Width=2,CornerRadius=new CornerRadius(1)},0,1);
                Add(audioWave,column,i);
            }
            audioWave.HorizontalAlignment=HorizontalAlignment.Right;
            audioWave.Margin=new Thickness(0,12,23,12);
            Grid.SetColumnSpan(audioWave,2);Grid.SetRowSpan(audioWave,2);Add(audio,audioWave,0,1);
            var emptyTitle=Text("Abre Luma en tu PC",15);
            emptyTitle.HorizontalAlignment=HorizontalAlignment.Center;
            var explain=Text("Los perfiles aparecerán al reconectarse.",12);
            explain.Foreground=Ink(0xc2cde5);
            audioMessage.Children.Add(emptyTitle);audioMessage.Children.Add(explain);
            Grid.SetColumnSpan(audioMessage,2);Grid.SetRowSpan(audioMessage,2);
            Add(audio,audioMessage,0,1);
            Root.AddHandler(UIElement.KeyDownEvent,new KeyEventHandler((s,e)=>{
                if(AudioShortcut113(e.Key))e.Handled=true;
            }),true);
            PaintAudio113();
        }
        internal bool AudioShortcut113(VirtualKey key) {
            if(!audioOpen)return false;
            switch(key) {
                    case VirtualKey.GamepadB:case VirtualKey.GoBack:case VirtualKey.Escape:case VirtualKey.Back:
                        ShowAudio113(false);break;
                    case VirtualKey.GamepadLeftShoulder:case VirtualKey.PageUp:MoveAudio113(-1);break;
                    case VirtualKey.GamepadRightShoulder:case VirtualKey.PageDown:MoveAudio113(1);break;
                    default:return false;
            }
            return true;
        }

        void ShowAudio113(bool open) {
            audioOpen=open;
            palette.Visibility=modes.Visibility=header.Visibility=open?Visibility.Collapsed:Visibility.Visible;
            pads.Visibility=hasPad&&!open?Visibility.Visible:Visibility.Collapsed;
            audio.Visibility=open?Visibility.Visible:Visibility.Collapsed;
            if(open) {
                PollAudio113();
                audioPage=Math.Max(0,choices.FindIndex(p=>p.Id==audioActive)/4);
                PaintAudio113();
                FocusAudio113();
                Reveal67(audio,1);
            }else {AudioOpen.Focus(FocusState.Programmatic);Reveal67(header,-1);}
        }
        void MoveAudio113(int offset) {
            if(PageCount<2)return;
            audioPage=(audioPage+PageCount+offset)%PageCount;
            PaintAudio113();Reveal67(audio,offset);
            if(AudioNext.FocusState==FocusState.Unfocused&&AudioPrevious.FocusState==FocusState.Unfocused)
                FocusAudio113();
        }
        void FocusAudio113() {
            int index=choices.FindIndex(p=>p.Id==audioActive)-4*audioPage;
            if(index>=0&&index<4&&AudioKeys[index].IsEnabled&&AudioKeys[index].Focus(FocusState.Programmatic))return;
            foreach(var b in AudioKeys)if(b.Visibility==Visibility.Visible&&b.IsEnabled&&b.Focus(FocusState.Programmatic))return;
            AudioBack.Focus(FocusState.Programmatic);
        }
        static bool ValidAudioId(string id) {
            if(id=="system"||id=="all")return true;
            int start=(id.Length==25&&id[0]=='o')?1:0;
            if(start==0&&id.Length!=32)return false;
            for(int i=start;i<id.Length;i++)
                if("0123456789abcdef".IndexOf(id[i])<0)return false;
            return true;
        }
        bool ReadAudio113(string[] lines) {
            if(lines.Length<2||lines.Length>257)return false;
            var head=lines[0].Split('\t');
            int count;
            if(head.Length!=4||head[0]!="1"||!ValidAudioId(head[1])||(head[2]!="+"&&head[2]!="!")||
                !Int32.TryParse(head[3],out count)||count<0||count>256)return false;
            var ids=new HashSet<string>();
            var incoming=new List<AudioChoice>();
            for(int i=1;i<lines.Length;i++){
                var item=lines[i].Split('\t');
                if(item.Length!=4||!ValidAudioId(item[0])||!ids.Add(item[0])||String.IsNullOrWhiteSpace(item[1])||
                    item[1].Length>24||item[2].Length>48||(item[3]!="1"&&item[3]!="0"))return false;
                incoming.Add(new AudioChoice{Id=item[0],Name=item[1],Description=item[2],Available=item[3]=="1"});
            }
            bool changed=audioActive!=head[1];
            audioActive=head[1];audioWarning=head[2]=="!";audioMirrors=count;
            choices.Clear();choices.AddRange(incoming);
            if(changed)audioPage=Math.Max(0,choices.FindIndex(p=>p.Id==audioActive)/4);
            else audioPage=Math.Min(PageCount-1,audioPage);
            if(audioPending==audioActive||(audioPending==null&&changed)){audioPending=null;audioFailed=false;}
            return true;
        }
        void PollAudio113() {
            bool fresh=false,redraw=false;
            var now=DateTime.UtcNow;
            try{
                var f=new FileInfo(audioState);
                if(f.Exists&&f.Length>0&&f.Length<=65536) {
                    var stamp=f.LastWriteTimeUtc;
                    double age=(now-stamp).TotalSeconds;
                    if(age>=-3&&age<=30) {
                        if(audioStamp==stamp)fresh=true;
                        else if(ReadAudio113(File.ReadAllLines(audioState))) {
                            audioStamp=stamp;fresh=redraw=true;
                        }
                    }
                }
            }catch(IOException){}catch(UnauthorizedAccessException){}
            if(!fresh&&choices.Count>0) {
                audioStamp=default(DateTime);audioPage=0;audioPending=audioActive=null;
                audioWarning=audioFailed=false;choices.Clear();redraw=true;
            }
            if(audioPending!=null&&(now-audioSent).TotalSeconds>=5) {
                audioPending=null;audioFailed=true;redraw=true;
            }
            if(redraw){
                PaintAudio113();
                if(choices.Count==0)AudioBack.Focus(FocusState.Programmatic);
            }
        }
        void SelectAudio113(int slot) {
            int i=audioPage*4+slot;
            if(i>=choices.Count||audioPending!=null)return;
            var choice=choices[i];
            PollAudio113();
            if(i>=choices.Count||choices[i].Id!=choice.Id||!choices[i].Available)return;
            if(choice.Id==audioActive&&!audioWarning)return;
            try {
                audioSent=DateTime.UtcNow;
                File.WriteAllText(audioCommand,audioSent.Ticks.ToString(CultureInfo.InvariantCulture)+" "+choice.Id);
                audioPending=choice.Id;audioFailed=false;Emphasize67(audioTiles[slot]);
            } catch(IOException){ audioFailed=true; }
              catch(UnauthorizedAccessException){ audioFailed=true; }
            PaintAudio113();
        }

        void PaintAudio113() {
            audioPill.Background=Prism(Tint62(panelSecond,panelBase,35),Tint62(panelSecond,panelBase,11),Tint62(panelAccent,panelBase,36));
            audioPill.BorderBrush=Blend(Tint62(panelSecond,panelBase,70),Tint62(panelAccent,panelBase,52));
            audioWaveInk.GradientStops[0].Color=ColorOf(Tint62(panelSecond,0xffffff,85));
            audioWaveInk.GradientStops[1].Color=ColorOf(panelAccent);
            if(!audioOpen)return;
            audioMessage.Visibility=choices.Count==0?Visibility.Visible:Visibility.Collapsed;
            audioPages.Visibility=PageCount>1?Visibility.Visible:Visibility.Collapsed;
            audioPageCount.Text=(audioPage+1)+" / "+PageCount;
            audioPageCount.Foreground=Ink(0xd1daef);
            var current=choices.Find(p=>p.Id==audioActive);
            bool warning=audioWarning||current==null||!current.Available;
            audioStatus.Text=choices.Count==0?"Sin conexión":audioPending!=null?"Aplicando…":audioFailed?"Vuelve a intentarlo":
                warning?"Revisa las salidas":audioMirrors>0?(audioMirrors+1)+" salidas activas":"En uso · "+current.Name;
            audioStatus.Foreground=Ink(audioFailed||warning?0xffc483:Tint62(panelSecond,0xffffff,62));
            signal67.Background=Ink(audioFailed||warning?0xffc483:panelSecond);
            ToolTipService.SetToolTip(audioStatus,audioStatus.Text);
            int shown=choices.Count-4*audioPage;
            audioWave.Visibility=shown==1?Visibility.Visible:Visibility.Collapsed;
            for(int k=0;k<4;k++) {
                int i=4*audioPage+k;
                var b=AudioKeys[k];
                b.Visibility=i<choices.Count?Visibility.Visible:Visibility.Collapsed;
                if(i>=choices.Count)continue;
                var item=choices[i];
                bool on=audioActive==item.Id,pending=audioPending==item.Id;
                bool unavailable=!item.Available;
                b.IsEnabled=!unavailable;
                Grid.SetRowSpan(b,shown<=2?2:1);
                Grid.SetColumnSpan(b,k%2==0&&i+1==choices.Count?2:1);
                var tile=audioTiles[k];
                int accent=pending||unavailable?0xffc483:on?panelSecond:item.Id=="system"?0x9bcfff:
                    item.Id=="all"?0x73e8da:item.Id[0]=='o'?0x96c5ff:panelAccent;
                tile.Background=on?Prism(Tint62(accent,panelBase,32),Tint62(accent,panelBase,14),Tint62(panelAccent,panelBase,25),.64):
                    Blend(Tint62(accent,panelBase,16),Tint62(accent,panelBase,4));
                tile.BorderBrush=on||pending?Blend(Tint62(accent,0xffffff,73),Tint62(accent,panelBase,42)):
                    Blend(Tint62(accent,panelBase,27),Tint62(accent,panelBase,11));
                speakerBadges[k].Background=on&&!unavailable?Blend(Tint62(accent,0xffffff,61),Tint62(accent,0x729ef1,80)):Glass(accent,31);
                soundLines[k].Visibility=on&&!unavailable&&shown!=1?Visibility.Visible:Visibility.Collapsed;
                var icon=audioIcons[k];
                icon.Foreground=Ink(on&&!unavailable?0x101d2b:Tint62(accent,0xffffff,77));
                icon.Glyph=unavailable?"\uE7BA":pending?"\uE895":on?"\uE73E":
                    item.Id=="system"?"\uE7F4":item.Id=="all"?"\uE767":item.Id[0]=='o'?"\uE7F5":"\uE9E9";
                audioNames[k].Text=item.Name;
                audioNames[k].Foreground=Ink(unavailable?0xb6c1db:0xf9faff);
                var detail=audioDetails[k];
                detail.Text=unavailable?"Sin conexión":pending?"Aplicando…":item.Description;
                detail.Foreground=Ink(unavailable||pending?0xffc483:on?Tint62(accent,0xffffff,57):0xb6c4de);
                string name=item.Name+" · "+detail.Text;
                AutomationProperties.SetName(b,name);
                ToolTipService.SetToolTip(b,name);
                AutomationProperties.SetItemStatus(b,unavailable?"Sin conexión":pending?"Aplicando":on?"En uso":"");
            }
            ResizeAudio113(Root.ActualWidth>0?Root.ActualWidth:442,Root.ActualHeight>0?Root.ActualHeight:176);
        }
        void ResizeAudio113(double width,double height) {
            bool narrow=width<400;
            word.Visibility=hasPad&&width<424?Visibility.Collapsed:Visibility.Visible;
            AudioOpen.Width=narrow?68:77;
            audioLabel.FontSize=height<139?11:12;
            if(!audioOpen)return;
            double available=height-Root.Padding.Top-Root.Padding.Bottom;
            double cap=Math.Min(39,Math.Max(25,Math.Round(available*.22)));
            audioBar.Margin=new Thickness(3,1,3,height<139?2:5);
            audio.RowDefinitions[0].Height=new GridLength(cap);
            audioStatus.FontSize=narrow?11:12;
            audioWave.Width=Math.Min(128,width*.25);
            audioWave.Height=Math.Min(64,(available-cap)*.6);
            for(int k=0;k<4;k++) {
                if(AudioKeys[k].Visibility==Visibility.Collapsed)continue;
                double tileHeight=(available-cap)*Grid.GetRowSpan(AudioKeys[k])/2-6;
                double tileWidth=(width-Root.Padding.Left-Root.Padding.Right)*Grid.GetColumnSpan(AudioKeys[k])/2-8;
                var icon=audioIcons[k];
                int pad=narrow||height<139?6:10;
                double glyphWidth=audioWave.Visibility==Visibility.Visible?40:narrow||height<139?25:34;
                icon.FontSize=glyphWidth*.55;
                speakerBadges[k].Width=speakerBadges[k].Height=glyphWidth;
                speakerBadges[k].CornerRadius=new CornerRadius(glyphWidth*.34);
                speakerBadges[k].Margin=new Thickness(pad,0,pad,0);
                soundLines[k].Height=Math.Max(13,Math.Min(33,tileHeight*.5));
                soundLines[k].Width=Math.Min(74,tileWidth*.33);
                double gap=audioWave.Visibility==Visibility.Visible?audioWave.Width+20:0;
                double lineWidth=tileWidth-3*pad-glyphWidth-gap;
                var name=audioNames[k];
                var detail=audioDetails[k];
                name.Margin=detail.Margin=new Thickness(0,0,pad+gap,0);
                name.FontWeight=Windows.UI.Text.FontWeights.Bold;
                name.FontSize=audioWave.Visibility==Visibility.Visible?18:height<139?12:narrow?13:15;
                detail.FontSize=height<139?10:narrow?11:12;
                name.TextWrapping=TextWrapping.NoWrap;
                name.MaxLines=1;
                name.Measure(new Size(1000,100));
                if(name.DesiredSize.Width-pad-gap>lineWidth) {
                    name.FontSize=Math.Max(11,Math.Min(name.FontSize,name.FontSize*(lineWidth-7)/(name.DesiredSize.Width-pad-gap)));
                    name.TextWrapping=TextWrapping.Wrap;
                    name.MaxLines=2;
                }
                name.Measure(new Size(lineWidth+pad+gap,100));
                detail.Visibility=Visibility.Visible;
                detail.Measure(new Size(lineWidth+pad+gap,100));
                if(name.DesiredSize.Height+detail.DesiredSize.Height>tileHeight)detail.Visibility=Visibility.Collapsed;
                soundLines[k].Opacity=detail.Visibility==Visibility.Collapsed||lineWidth<140||detail.Text.Length>=14 ? .16 : .74;
            }
        }
    }
}
