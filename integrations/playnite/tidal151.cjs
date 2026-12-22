'use strict';
// Project the orbital material onto three depth planes. All clocks belong
// to the active WPF view and are removed when a game or trailer takes over.
module.exports=({stars,random,move,motion,bloom})=>{
    const tr='(UIElement.RenderTransform).',xy=tr+'(TranslateTransform.',angle=tr+'(RotateTransform.Angle)';
    const drift=(ax,bx,ay,by,s,t)=>move(xy+'X)',ax,bx,s)+move(xy+'Y)',ay,by,t);
    const translate=type=>'<'+type+'.RenderTransform><TranslateTransform/></'+type+'.RenderTransform>';
    function cloud(d,period,alpha,phase,reverse=false){
        return '<Image Width="'+d+'" Height="'+d+'" Canvas.Left="'+(-d/2)+'" Canvas.Top="'+(-d/2)+
          '" Source="{DynamicResource LumaPlasma151}" Stretch="Fill" Opacity="'+alpha+'" RenderTransformOrigin=".5,.5" RenderOptions.BitmapScalingMode="LowQuality">'+
          '<Image.RenderTransform><RotateTransform Angle="'+phase+'"/></Image.RenderTransform>'+
          motion('Image',move(angle,phase,phase+(reverse?-360:360),period,0,false))+'</Image>';
    }
    // The shadow is never filled. Separate partial images above and below
    // the horizon give the two views of the far side different apparent radii.
    function slice(d,stops,content){
        // Fixed local bounds keep this opacity ramp stationary while the gas rotates.
        return '<Canvas Width="'+d+'" Height="'+d+'" Canvas.Left="'+(-d/2)+'" Canvas.Top="'+(-d/2)+'" ClipToBounds="True">'+
            '<Canvas.OpacityMask><LinearGradientBrush StartPoint="0,0" EndPoint="0,1">'+
            stops.map(([p,a])=>'<GradientStop Offset="'+p+'" Color="#'+a+'FFFFFF"/>').join('')+
            '</LinearGradientBrush></Canvas.OpacityMask><Canvas Canvas.Left="'+d/2+'" Canvas.Top="'+d/2+'">'+content+'</Canvas></Canvas>';
    }
    function photons(){
        return '<Canvas><Canvas.RenderTransform><RotateTransform/></Canvas.RenderTransform>'+
            motion('Canvas',move(angle,0,360,14.6,0,false))+
            bloom(0,-165,121,13,'FFB747',2.7,0)+bloom(0,-165,42,8,'FFF9CE',1.7,0)+
            '<Path Data="M-52,-156.6 A165,165 0 0 1 57,-154.8" StrokeThickness="1.25">'+
            '<Path.Stroke><LinearGradientBrush StartPoint="0,0" EndPoint="1,0"><GradientStop Color="#00FFEBA4" Offset="0"/>'+
            '<GradientStop Color="#F7FFFAD9" Offset=".5"/><GradientStop Color="#00FFEBA4" Offset="1"/></LinearGradientBrush></Path.Stroke></Path></Canvas>';
    }
    const halo='<Canvas Canvas.Left="1502" Canvas.Top="359">'+
        slice(774,[[0,'00'],[.15,'6B'],[.24,'FF'],[.36,'B5'],[.515,'00']],
            cloud(632,14.8,.91,0)+cloud(755,29,.6,149))+
        slice(650,[[.48,'00'],[.68,'84'],[.748,'D5'],[.88,'00']],cloud(622,18,.50,85,true))+
        photons()+'</Canvas>';
    // Project the near side, including a thin series of bright, racing filaments.
    function disc(){
        let d='';
        for(let j=0;j<102;j++){
            const r=169+random()*222,a=random()*Math.PI*2,b=a+.015+.20*random();
            const point=t=>(r*Math.cos(t)).toFixed(1)+','+(r*Math.sin(t)).toFixed(1);
            d+='M'+point(a)+' A'+r.toFixed(1)+','+r.toFixed(1)+' 0 0 1 '+point(b)+' ';
        }
        return '<Canvas Canvas.Left="1502" Canvas.Top="357"><Canvas.RenderTransform><RotateTransform Angle="-6.8"/></Canvas.RenderTransform>'+
        '<Canvas><Canvas.RenderTransform><ScaleTransform ScaleY=".079"/></Canvas.RenderTransform>'+
        slice(1160,[[.385,'00'],[.53,'80'],[.62,'FF'],[1,'00']],cloud(1160,26,.81,193,true)+cloud(764,11,.87,16,true)+
        '<Path Stroke="#CEFDE7B5" StrokeThickness="2.3" Data="'+d+'"><Path.RenderTransform><RotateTransform/></Path.RenderTransform>'+
        motion('Path',move(angle,0,-360,14.7,0,false))+'</Path>')+'</Canvas></Canvas>';
    }
    function ripple(k){
        let d='';
        for(let i=0;i<38;i++){
            const y=610+Math.floor(random()*144);
            if(y>627&&y<658)continue;
            const x=1486+Math.floor((random()-.5)*(42+(y-610)*.76));
            d+='M'+x+','+y+' l'+(4+Math.floor(random()*18))+',-1 ';
        }
        return '<Path Data="'+d+'" Stroke="'+(k?'#FFFDCD':'#FFB46F')+'" StrokeThickness="1.25" StrokeStartLineCap="Round" Opacity=".16">'+
            translate('Path')+motion('Path',move('Opacity',.05,.79,k?2.3:1.45)+drift(-7,7,-2,4,k?3.7:2.1,k?2:3.5))+'</Path>';
    }
    function meteor(x,y,dx,dy,len,period,delay){
        const a=(Math.atan2(dy,dx)*180/Math.PI).toFixed(2);
        const keys=[[0,0],[.35,.77],[.78,.46],[1.36,0],[period,0]];
        const frame=(name,list)=>'<DoubleAnimationUsingKeyFrames Storyboard.TargetProperty="'+name+'" BeginTime="0:0:'+delay+'" Duration="0:0:'+period+'" RepeatBehavior="Forever">'+
            list.map(([t,v])=>'<LinearDoubleKeyFrame KeyTime="0:0:'+t+'" Value="'+v+'"/>').join('')+'</DoubleAnimationUsingKeyFrames>';
        return '<Canvas Opacity="0" Canvas.Left="'+x+'" Canvas.Top="'+y+'">'+translate('Canvas')+
            motion('Canvas',frame('Opacity',keys)+frame(xy+'X)',[[0,0],[1.36,dx]])+frame(xy+'Y)',[[0,0],[1.36,dy]]))+
            '<Canvas><Canvas.RenderTransform><RotateTransform Angle="'+a+'"/></Canvas.RenderTransform>'+
            '<Path Data="M0,0 L-'+len+',-1.2 -'+len+',1.2Z"><Path.Fill><LinearGradientBrush StartPoint="0,0" EndPoint="1,0">'+
            '<GradientStop Color="#0055B9FF" Offset="0"/><GradientStop Color="#F5DDFFFF" Offset="1"/></LinearGradientBrush></Path.Fill></Path>'+
            '<Ellipse Width="4" Height="2.4" Canvas.Left="-2" Canvas.Top="-1.2" Fill="#D8FDFF"/></Canvas></Canvas>';
    }
    // A distant transfer craft: cold hull, copper sunward panels, paired
    // nozzles, independent running light and engine exhaust. It glides
    // along the ice in the quiet gap below the lens, clear of the wordmark.
    function craft(){
        return '<Canvas Canvas.Left="1070" Canvas.Top="512">'+translate('Canvas')+
            motion('Canvas',drift(-41,155,41,-2,26,21))+
            '<Canvas><Canvas.RenderTransform><RotateTransform Angle="-9"/></Canvas.RenderTransform>'+
            motion('Canvas',move(angle,-10,1.3,9))+
            '<Path Data="M-65,1 L-11,-1 V3 Z M-50,7 L-10,4 V6 Z"><Path.Fill><LinearGradientBrush StartPoint="0,0" EndPoint="1,0">'+
            '<GradientStop Color="#0045CAFF" Offset="0"/><GradientStop Color="#14C3FEFF" Offset=".5"/><GradientStop Color="#D6DFFEFF" Offset="1"/></LinearGradientBrush></Path.Fill></Path>'+
            '<Path Fill="#0A1522" Stroke="#818FAD" StrokeThickness=".65" Data="M-15,-1 L-20,-9 -12,-8 -5,-2 9,-3 24,2 16,4 2,6 -10,6 -18,9 -14,4 Z"/>'+
            '<Path Fill="#F4C687" Data="M-19,-9 L-11,-8 -5,-2 -10,-4 Z M-5,-2 L9,-3 24,2 11,1 6,-1Z"/>'+
            '<Path Fill="#426D84" Data="M-8,3 L7,3 -6,11 -20,12Z M-16,-1 H-8 V4 H-16Z"/>'+
            '<Path Fill="#CFF9FF" Data="M-16,0 H-12 V2 H-16Z M-16,4 H-12 V6 H-16Z M4,-1 H9 L12,1 H6Z"/>'+
            bloom(-15,3,71,24,'55DAFF',.95,0)+bloom(-14,3,17,9,'DBFFFF',.68,0)+
            '<Ellipse Canvas.Left="-19" Canvas.Top="-10" Width="2.5" Height="2.5" Fill="#FFE4A9">'+
            motion('Ellipse',move('Opacity',.16,1,1.8))+'</Ellipse></Canvas></Canvas>';
    }
    function dust(){
        let path='';
        for(let j=0;j<120;j++){
            let x=Math.floor(900+random()*1220),y=Math.floor(360+random()*390);
            if(Math.hypot(x-1510,y-357)<289)continue;
            path+='M'+x+','+y+'l'+(1+Math.round(random()*3))+',-1 ';
        }
        return '<Path Data="'+path+'" Opacity=".53" Stroke="#BDE2FF" StrokeThickness="1.15">'+translate('Path')+
            motion('Path',drift(54,-80,16,-23,13.6,13.6)+move('Opacity',.21,.7,4.9))+'</Path>';
    }
    function transit(){
        // A compact flare on the approaching side. The pause is part of the
        // same clock, so even the long cross-disk cycle has no visible reset.
        const points=(prop,values)=>'<DoubleAnimationUsingKeyFrames Storyboard.TargetProperty="'+prop+'" Duration="0:0:9.4" RepeatBehavior="Forever">'+
            values.map(([t,v])=>'<LinearDoubleKeyFrame KeyTime="0:0:'+t+'" Value="'+v+'"/>').join('')+'</DoubleAnimationUsingKeyFrames>';
        return '<Canvas Canvas.Left="1500" Canvas.Top="374"><Canvas.RenderTransform><RotateTransform Angle="-6.8"/></Canvas.RenderTransform>'+
            '<Canvas Opacity="0">'+translate('Canvas')+motion('Canvas',points(xy+'X)',[[0,-465],[5.8,420]])+
            points('Opacity',[[0,0],[1.4,.37],[2.2,.81],[2.65,.56],[3.2,.94],[4.1,.57],[5.8,0]]))+
            bloom(0,0,363,9,'FFB554',2.7,0)+bloom(0,0,138,44,'FFBB67',1.8,0)+
            bloom(0,0,54,12,'FFFBD4',1.6,0)+'</Canvas></Canvas>';
    }
    return [stars(0),stars(1),stars(2),
        bloom(1504,370,796,48,'FFD077',4.8,-6.8),halo,disc(),
        bloom(1300,290,280,98,'FF991F',4.8,-39),bloom(1645,228,218,78,'FFE089',3.3,47),
        bloom(1520,151,236,58,'FFF3BE',3.6,5),bloom(1890,222,295,139,'F4873E',6.8,-12),
        bloom(1774,516,455,116,'82CEFF',6.6,-15),bloom(1045,518,396,202,'417DAB',7.4,0),
        bloom(1510,694,172,103,'FFB04F',2.9,0),bloom(1719,535,45,17,'FFF2AD',1.8,0),
        transit(),ripple(0),ripple(1),meteor(1290,24,-357,181,106,14,3.7),meteor(2047,29,-235,100,76,19,10.3),
        craft(),dust()].join('');
};
