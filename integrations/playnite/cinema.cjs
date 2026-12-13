// All actions retain the ButtonEx commands and input hints assigned by Playnite.
module.exports = function cinema(scene) {
 const aurora='<LinearGradientBrush StartPoint="0,0" EndPoint="1,.56"><GradientStop Color="#69FFDB" Offset="0"/><GradientStop Color="#57F4DD" Offset=".53"/><GradientStop Color="#7AE7FF" Offset="1"/></LinearGradientBrush>';
 const symbol=(glyph,size,tint)=>'<TextBlock Text="&#x'+glyph+';" FontFamily="Segoe MDL2 Assets" FontSize="'+size+'" Foreground="#'+tint+'" VerticalAlignment="Center"/>';
 function button(name,label,icon,primary,width) {
    const search=name==='Search';
    const hint='<ContentControl Focusable="False" Height="'+(search?29:35)+'" ContentTemplate="{TemplateBinding InputHint}" VerticalAlignment="Center"/>';
    return '<ButtonEx x:Name="PART_Button'+name+'" Content="'+label+'" Focusable="False" Cursor="Hand" Width="'+width+'" Height="'+(search?60:82)+'" Margin="'+(name==='Details'?'19,0,0,0':'0')+'">'+
    '<ButtonEx.Style><Style TargetType="ButtonEx"><Setter Property="Background"><Setter.Value>'+
    (primary?aurora:'<SolidColorBrush Color="#C31C2B3A"/>')+
    '</Setter.Value></Setter><Setter Property="Template"><Setter.Value><ControlTemplate TargetType="ButtonEx">'+
    '<Grid RenderTransformOrigin=".5,.5"><Grid.RenderTransform><ScaleTransform x:Name="pop"/></Grid.RenderTransform>'+
    (primary?'<Border Margin="7,7,7,4" CornerRadius="22" Background="#8848FDDC"><Border.Effect><DropShadowEffect ShadowDepth="0" BlurRadius="40" Color="#54F8DF" Opacity=".50"/></Border.Effect></Border>':'')+
    '<Border BorderBrush="#38E7FEFF" BorderThickness="1.4" Background="{TemplateBinding Background}" CornerRadius="'+(search?30:16)+'">'+
    '<Viewbox StretchDirection="DownOnly" Margin="12,5"><StackPanel Orientation="Horizontal" VerticalAlignment="Center">'+
    (primary?'<Border Background="#FF082130" CornerRadius="21" Padding="3">'+hint+'</Border>':search?symbol(icon,23,'E1F3FF'):hint)+
    '<ContentPresenter TextElement.FontSize="'+(search?23:31)+'" TextElement.FontWeight="SemiBold" TextElement.Foreground="'+(primary?'#041922':'#F2FBFF')+'" Margin="'+(search?'14,0,22,0':'17,0,0,0')+'" VerticalAlignment="Center"/>'+
    (search?hint:'')+'</StackPanel></Viewbox></Border></Grid>'+
    '</ControlTemplate></Setter.Value></Setter><Style.Triggers><Trigger Property="IsMouseOver" Value="True"><Setter Property="Background" Value="'+(primary?'#B5FFF2':'#344F68')+'"/></Trigger><Trigger Property="IsPressed" Value="True"><Setter Property="Opacity" Value=".72"/></Trigger></Style.Triggers></Style></ButtonEx.Style></ButtonEx>';
 }
 const caption=(binding)=>'<TextBlock Text="'+binding+'" FontWeight="SemiBold" Foreground="#F1F8FE" FontSize="24" Margin="12,0,29,0" VerticalAlignment="Center" />';
 const metadata='<StackPanel Orientation="Horizontal"><StackPanel.Style><Style TargetType="StackPanel"><Style.Triggers><DataTrigger Binding="{Binding SelectedGame.Playtime}" Value="0"><Setter Property="Visibility" Value="Collapsed"/></DataTrigger></Style.Triggers></Style></StackPanel.Style>'+
    symbol('E916',23,'8EFBE3')+caption('{Binding SelectedGame.Playtime,Converter={StaticResource PlayTimeToStringConverter}}')+'</StackPanel>'+
    symbol('E7F4',24,'BBDAF2')+caption('{Binding SelectedGame.Game.Platforms[0].Name, FallbackValue=PC, TargetNullValue=PC}')+
    '<StackPanel Orientation="Horizontal"><StackPanel.Style><Style TargetType="StackPanel"><Style.Triggers><DataTrigger Binding="{Binding SelectedGame.LastActivity}" Value="{x:Null}"><Setter Property="Visibility" Value="Collapsed"/></DataTrigger></Style.Triggers></Style></StackPanel.Style>'+
    symbol('E787',23,'BBDAF2')+caption('{Binding SelectedGame.LastActivity, Converter={StaticResource DateTimeToLastPlayedConverter}}')+'</StackPanel>';
 return scene.replace('@play',button('Play','Jugar','',true,262))
  .replace('@install',button('Install','Instalar','',true,262))
  .replace('@details',button('Details','Ver ficha','',false,254))
  .replace('@search',button('Search','Buscar','E721',false,223))
  .replace('@metrics',metadata);
};

// Keep the native list item, data template and PART_ImageCover. The panel
// virtualizes its children and measures them before applying render transforms.
module.exports.cards=function cards(read,write) {
 const fs=require('fs');
 const item='DerivedStyles/ListGameItemStyle';
 const tile='DerivedStyles/ListGameItemTemplate';
 const style=read(item);
 const move=(amount,duration)=>['X','Y'].map(axis=>
    '<DoubleAnimation Storyboard.TargetName="zoom" Storyboard.TargetProperty="Scale'+axis+'" To="'+amount+'" Duration="0:0:'+duration+'" DecelerationRatio="0.93"/>').join('\n');
 const design=`
                    <Grid Margin="14,23,14,23" RenderTransformOrigin=".5,.5" Cursor="Hand">
                        <Grid.RenderTransform><ScaleTransform x:Name="zoom"/></Grid.RenderTransform>
                        <Border x:Name="cut" CornerRadius="13" Background="#07131D"/>
                        <Grid x:Name="art" ClipToBounds="True" Opacity=".88">
                            <Grid.OpacityMask><VisualBrush Visual="{Binding ElementName=cut}" Stretch="Fill"/></Grid.OpacityMask>
                            <ContentPresenter/>
                            <Border IsHitTestVisible="False" Opacity="0" x:Name="flash">
                                <Border.Background>
                                  <LinearGradientBrush StartPoint="0,0" EndPoint="1,.25">
                                    <GradientStop Color="#00F3FFFA" Offset="0"/>
                                    <GradientStop Color="#8CE5FFFF" Offset=".5"/>
                                    <GradientStop Color="#00D3FCFF" Offset="1"/>
                                    <LinearGradientBrush.RelativeTransform><TranslateTransform X="-1"/></LinearGradientBrush.RelativeTransform>
                                  </LinearGradientBrush>
                                </Border.Background>
                            </Border>
                        </Grid>
                        <Border x:Name="edge" BorderThickness="1.4" CornerRadius="13" BorderBrush="#44A6C3DA" IsHitTestVisible="False"/>
                        <Border x:Name="MainBorder" IsHitTestVisible="False" BorderThickness="4.3" Margin="-7.5" Visibility="Collapsed" CornerRadius="19.5">
                            <Border.BorderBrush>
                              <LinearGradientBrush StartPoint=".04,.07" EndPoint=".94,.97">
                                <GradientStop Color="#F4FFFF" Offset="0"/>
                                <GradientStop Color="#8DFFF4" Offset=".3"/>
                                <GradientStop Color="#52FFCF" Offset=".68"/>
                                <GradientStop Color="#72CBFF" Offset="1"/>
                              </LinearGradientBrush>
                            </Border.BorderBrush>
                            <Border.Effect><DropShadowEffect Color="#46FAE5" ShadowDepth="0" BlurRadius="20" Opacity=".68"/></Border.Effect>
                        </Border>
                    </Grid>
                    <ControlTemplate.Triggers>
                        <Trigger Property="IsMouseOver" Value="True">
                            <Setter Property="Opacity" TargetName="art" Value="1"/>
                            <Setter Property="BorderBrush" TargetName="edge" Value="#8ED5DFE8"/>
                        </Trigger>
                        <Trigger Property="IsSelected" Value="True">
                            <Setter Property="Visibility" Value="Visible" TargetName="MainBorder"/>
                            <Setter Property="Opacity" TargetName="art" Value="1"/>
                            <Setter Property="BorderBrush" TargetName="edge" Value="#3BE7FFFF"/>
                            <Setter Property="Canvas.ZIndex" Value="90"/>
                            <Trigger.ExitActions>
                                <BeginStoryboard><Storyboard>${move(1,.16)}</Storyboard></BeginStoryboard>
                            </Trigger.ExitActions>
                            <Trigger.EnterActions>
                                <BeginStoryboard><Storyboard>${move(1.078,.205)}
                                    <DoubleAnimation Storyboard.TargetName="flash" Storyboard.TargetProperty="Opacity" From=".4" To="0" Duration="0:0:0.48" FillBehavior="Stop"/>
                                    <DoubleAnimation Storyboard.TargetName="flash" Storyboard.TargetProperty="(Border.Background).(LinearGradientBrush.RelativeTransform).(TranslateTransform.X)" From="-1" To="1.1" Duration="0:0:0.48" FillBehavior="Stop"/>
                                </Storyboard></BeginStoryboard>
                            </Trigger.EnterActions>
                        </Trigger>
                    </ControlTemplate.Triggers>
                `;
 write(item,style.slice(0,style.indexOf('<ControlTemplate.Resources>'))+design.trimStart()+style.slice(style.indexOf('</ControlTemplate>')));
 const badge=fs.readFileSync('badge.xml','utf8');
 const cover=read(tile)
    .replace('<Grid>','<Grid ClipToBounds="True" Background="#0D1D2A">')
    .replace('#AA000000','#29081724')
    .replace(/<TextBlock Text="\{Binding DisplayName\}"[\s\S]+?\/>/,()=>badge)
    .replace(/<ControlTemplate\.Triggers>\s*<MultiDataTrigger>/,`<ControlTemplate.Triggers>
                        <DataTrigger Binding="{Binding IsInstalled}" Value="False">
                            <Setter TargetName="download" Property="Visibility" Value="Visible"/>
                        </DataTrigger>
                        <DataTrigger Binding="{Binding Favorite}" Value="True">
                            <Setter TargetName="heart" Property="Visibility" Value="Visible"/>
                        </DataTrigger>
                        <DataTrigger Binding="{Binding RelativeSource={RelativeSource AncestorType=ListBoxItem},Path=IsSelected}" Value="True">
                            <Setter TargetName="origin" Property="Visibility" Value="Visible"/>
                        </DataTrigger>
                        <DataTrigger Binding="{Binding CoverImage}" Value="{x:Null}">
                            <Setter TargetName="emptyCover" Property="Visibility" Value="Visible"/>
                            <Setter TargetName="missing" Property="Visibility" Value="Visible"/>
                        </DataTrigger>
                        <Trigger SourceName="missing" Property="Visibility" Value="Visible">
                            <Setter TargetName="origin" Property="Visibility" Value="Collapsed"/>
                        </Trigger>
                        <MultiDataTrigger>`);
 if(!cover.includes('<ControlTemplate.Triggers>') || cover.indexOf('TargetName="download"')<cover.indexOf('<ControlTemplate.Triggers>')) throw Error('Invalid card trigger scope');
 write(tile,cover);
};
