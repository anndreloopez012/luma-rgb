// Local vector artwork while the plugin loads or if the theme runs alone.
// Keep the left third quiet for the title. The shared skyline sits above the fold.
module.exports = function horizon(detail) {
    const game=detail?'':'SelectedGame.Game.';
    const fill=(tint)=>'<RadialGradientBrush Center=".5,.5" RadiusX=".5" RadiusY=".5">'+
        '<GradientStop Offset="0" Color="#FCFFEAAB"/><GradientStop Offset=".24" Color="#DC'+tint+'"/>'+
        '<GradientStop Offset=".69" Color="#55'+tint+'"/><GradientStop Offset="1" Color="#00'+tint+'"/></RadialGradientBrush>';
    const colors={Steam:'48B6FF',GOG:'C680FF',Epic:'FF9068',Xbox:'5CF1BC'};
    const glow=Object.entries(colors).map(([name,color])=>
      '<DataTrigger Binding="{Binding '+game+'Source.Name}" Value="'+name+'"><Setter Property="Fill"><Setter.Value>'+
        fill(color)+'</Setter.Value></Setter></DataTrigger>').join('');
    let seed=1561;
    const rng=()=>((seed=(Math.imul(seed,1664525)+1013904223)>>>0)/4294967296);
    const field=Array.from({length:93},()=>{
        const x=Math.floor(rng()*1920),y=Math.floor(rng()*330),r=rng()>.93?2:1;
        return 'M'+x+','+y+'h'+r+'v'+r+'h-'+r+'Z';
    }).join(' ');
    function ridge(top,jag,shade,edge) {
        let y=top,d='M0,'+top;
        for(let x=24;x<=1920;x+=24){
            y+=(top-y)*.15+(rng()-.5)*jag;
            const h=y-50*Math.cos(x/99)+79*Math.cos((x-1290)/211);
            d+=' L'+x+','+Math.round(h);
        }
        return '<Path Fill="#'+shade+'" Data="'+d+' L1920,1080 0,1080Z"/>'+
            '<Path Stroke="#'+edge+'" StrokeThickness="1.8" Data="'+d+'"/>';
    }
    return '<Grid x:Name="LumaHorizon" IsHitTestVisible="False" Tag="{DynamicResource LumaHero}" Grid.RowSpan="'+(detail?5:3)+'" ClipToBounds="True">'+
        '<Grid.Style><Style TargetType="Grid"><Setter Property="Visibility" Value="Collapsed"/><Style.Triggers>'+
        ['{x:Null}',''].map(v=>'<MultiDataTrigger><MultiDataTrigger.Conditions>'+
            '<Condition Binding="{Binding Tag,RelativeSource={RelativeSource Self}}" Value="{x:Null}"/>'+
            '<Condition Binding="{Binding '+game+'BackgroundImage}" Value="'+v+'"/></MultiDataTrigger.Conditions>'+
            '<Setter Property="Visibility" Value="Visible"/></MultiDataTrigger>').join('')+
        (detail?'':'<DataTrigger Binding="{Binding SelectedGame}" Value="{x:Null}"><Setter Property="Visibility" Value="Visible"/></DataTrigger>')+
        (detail?'':'<DataTrigger Binding="{Binding Tag, ElementName=LumaGamePanorama}" Value="sky"><Setter Property="Visibility" Value="Visible"/></DataTrigger>')+
        '</Style.Triggers></Style></Grid.Style>'+
        '<Viewbox Stretch="Fill"><Canvas Width="1920" Height="1080" ClipToBounds="True">'+
        '<Rectangle Width="1920" Height="1080"><Rectangle.Fill><LinearGradientBrush StartPoint=".5,0" EndPoint=".58,.7">'+
        '<GradientStop Color="#09142D" Offset="0"/><GradientStop Color="#246499" Offset=".42"/>'+
        '<GradientStop Color="#AD7792" Offset=".67"/><GradientStop Color="#131F3B" Offset="1"/></LinearGradientBrush></Rectangle.Fill></Rectangle>'+
        '<Ellipse Width="1470" Height="865" Canvas.Left="580" Canvas.Top="-91">'+
        '<Ellipse.Style><Style TargetType="Ellipse"><Setter Property="Fill"><Setter.Value>'+fill('46DBEA')+
        '</Setter.Value></Setter><Style.Triggers>'+glow+'</Style.Triggers></Style></Ellipse.Style></Ellipse>'+
        '<Path Fill="#ACFAFFFF" Data="'+field+'"/>'+
        '<Ellipse Canvas.Left="1073" Canvas.Top="94" Width="464" Height="464" StrokeThickness="1.4" Stroke="#6BD4F3FF"/>'+
        '<Ellipse Canvas.Left="1146" Canvas.Top="167" Width="318" Height="318" StrokeThickness="1.6" Stroke="#88F4FFFF"/>'+
        '<Ellipse Canvas.Left="1202" Canvas.Top="223" Width="206" Height="206"><Ellipse.Fill>'+
        '<LinearGradientBrush StartPoint=".5,0" EndPoint=".5,1"><GradientStop Color="#FFFCF0" Offset="0"/>'+
        '<GradientStop Color="#B9FFDB91" Offset="1"/></LinearGradientBrush></Ellipse.Fill></Ellipse>'+
        '<Path StrokeThickness="2" Stroke="#AAF1FCFF" Data="M1670,119l-126,65 M1027,227l-38,19"/>'+
        ridge(336,38,'836585AB','99FFD1B5')+ridge(370,68,'AC365783','85CFDCFF')+
        ridge(410,51,'EB213C60','46A8CDE8')+ridge(485,19,'FD101E33','6381B3D1')+
        '</Canvas></Viewbox>'+require('./cosmos.cjs')(detail)+'</Grid>';
};
