#requires -Version 5.1
# Original local fallback for games without a verified publisher image.
function New-LumaPoster111 {
    param([Parameter(Mandatory)][string]$Path,[Parameter(Mandatory)][string]$Title,[Parameter(Mandatory)][string]$Platform)
    if($Path -notmatch '^[A-Z]:\\[^:]+\.png$' -or $Path -match '\\\.\.?(\\|$)'){throw 'Se requiere una ruta PNG local.'}
    $target=[IO.FileInfo]::new($Path)
    for($p=$target.Directory;$null -ne $p;$p=$p.Parent){
        if($p.Exists -and ($p.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'La carpeta de portadas no admite enlaces.'}
    }
    if($target.Exists){
        if($target.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'El destino de la portada no admite enlaces.'}
        if(!$target.Length){throw 'La portada de destino existente está vacía.'}
        return
    }
    $Title=($Title -replace '[\p{Cc}\s]+',' ').Trim()
    $Platform=($Platform -replace '[\p{Cc}\s]+',' ').Trim()
    if(!$Title -or !$Platform -or $Title.Length -gt 512 -or $Platform.Length -gt 96){throw 'Título o plataforma fuera de rango.'}
    $aliases=@{n64='Nintendo 64';nds='Nintendo DS';'3ds'='Nintendo 3DS';gamecube='Nintendo GameCube';switch='Nintendo Switch';snes='Super Nintendo';gb='Game Boy';gba='Game Boy Advance';ps1='PlayStation';ps2='PlayStation 2';ps3='PlayStation 3';ps4='PlayStation 4'}
    if($aliases[$Platform]){$Platform=$aliases[$Platform]}
    $colors=@{
        'Nintendo 64'='063D49 36EDAD FFF297'
        'Nintendo DS'='132961 57E8EF FFC4DF'
        'Nintendo 3DS'='65204B FF535E FFE8A3'
        'Nintendo GameCube'='272374 9A72FF A5E5FF'
        'Nintendo Switch'='611336 FF3156 FFC374'
        'Super Nintendo'='412675 E575FF F1D9FF'
        'Game Boy'='213E38 86DD6D F8FF9B'
        'Game Boy Advance'='2D2572 677BFF F2B0FF'
        'PlayStation'='1B3769 5FD5F9 FFE587'
        'PlayStation 2'='132665 3275FF 55FFF9'
        'PlayStation 3'='302B52 AD9FD6 FFE4DF'
        'PlayStation 4'='103878 17A0F9 97F4FF'
        'Arcade'='571655 FD47C0 FFBE54'
        'Sega'='0F2C6D 437AFE 92FFDD'
    }
    $palette=$colors[$Platform]
    if(!$palette){$palette='273771 47D7DB FBC0FF'}
    $hash=[Security.Cryptography.SHA256]::Create()
    try{$seed=$hash.ComputeHash([Text.Encoding]::UTF8.GetBytes($Platform+"|"+$Title))}finally{$hash.Dispose()}
    $rand=[Random]::new([BitConverter]::ToInt32($seed,0) -band 0x7fffffff)
    Add-Type -AssemblyName System.Drawing
    $owned=[Collections.Generic.List[IDisposable]]::new()
    function Keep-LumaArtwork111([IDisposable]$item){$owned.Add($item);return $item}
    function Get-LumaPosterBrush111([Drawing.Color]$color){Keep-LumaArtwork111 ([Drawing.SolidBrush]::new($color))}
    function Get-LumaPosterPen111([Drawing.Color]$color,[single]$size){Keep-LumaArtwork111 ([Drawing.Pen]::new($color,$size))}
    function Get-LumaPosterFade111([int]$y,[int]$height,[Drawing.Color]$start,[Drawing.Color]$end){
        Keep-LumaArtwork111 ([Drawing.Drawing2D.LinearGradientBrush]::new([Drawing.Rectangle]::new(0,$y,600,$height),$start,$end,[Drawing.Drawing2D.LinearGradientMode]::Vertical))
    }
    $temp=$null
    try{
        $sky,$accent,$sun=$palette.Split(' ')|ForEach-Object {[Drawing.ColorTranslator]::FromHtml('#'+$_)}
        $night=[Drawing.Color]::FromArgb(7,10,24)
        $white=[Drawing.Color]::FromArgb(245,247,255)
        $sheet=Keep-LumaArtwork111 ([Drawing.Bitmap]::new(600,900,[Drawing.Imaging.PixelFormat]::Format24bppRgb))
        $g=Keep-LumaArtwork111 ([Drawing.Graphics]::FromImage($sheet))
        $g.SmoothingMode=[Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $g.TextRenderingHint=[Drawing.Text.TextRenderingHint]::AntiAliasGridFit
        $g.Clear($night)
        $g.FillRectangle((Get-LumaPosterFade111 -1 441 $night $sky),0,0,600,440)
        $g.FillRectangle((Get-LumaPosterFade111 438 170 $sky $night),0,439,600,168)
        $paper=Get-LumaPosterBrush111 $white
        $ink=Get-LumaPosterBrush111 $night
        $light=Get-LumaPosterBrush111 $sun
        $glow=Get-LumaPosterBrush111 $accent
        $stars=Get-LumaPosterBrush111 ([Drawing.Color]::FromArgb(145,$white))
        $trace=Get-LumaPosterPen111 ([Drawing.Color]::FromArgb(72,$sun)) 1
        $rim=Get-LumaPosterPen111 ([Drawing.Color]::FromArgb(195,$white)) 1.5
        for($i=0;$i -lt 94;$i++){
            $r=if($i%8){1.3}else{2.7}
            $g.FillEllipse($stars,[single]$rand.Next(14,585),[single]$rand.Next(84,407),[single]$r,[single]$r)
        }
        # The orbit and skyline vary by game but remain stable across imports.
        $x=$rand.Next(245,360)
        $y=$rand.Next(268,306)
        $radius=$rand.Next(139,168)
        foreach($d in 15,50,120){
            $r=$radius+$d
            $g.DrawEllipse($trace,($x-$r),($y-$r),(2*$r),(2*$r))
        }
        $phase=if($seed[4]%2){1}else{-1}
        $tilt=[single](($rand.Next(12,25))*$phase)
        $state=$g.Save()
        $g.TranslateTransform($x,$y)
        $g.RotateTransform($tilt)
        $g.DrawArc($rim,-300,-64,600,128,180,180)
        $g.DrawArc($trace,-310,-70,620,140,180,180)
        $g.Restore($state)
        $g.FillEllipse((Get-LumaPosterFade111 ($y-$radius-1) (2*$radius+2) $sun $accent),($x-$radius),($y-$radius),(2*$radius),(2*$radius))
        $shade=Get-LumaPosterFade111 ($y-$radius-1) (2*$radius+2) $night $sky
        $g.FillEllipse($shade,($x-$radius+29+22*$phase),($y-$radius+46),(2*$radius-58),(2*$radius-58))
        $state=$g.Save()
        $g.TranslateTransform($x,$y)
        $g.RotateTransform($tilt)
        $g.DrawArc($rim,-300,-64,600,128,0,180)
        $g.DrawArc($trace,-310,-70,620,140,0,180)
        $g.FillEllipse($light,(-203*$phase-6),41,12,12)
        $g.Restore($state)
        # Layered ridges and edge lighting leave the title area unobstructed.
        $edge=Get-LumaPosterPen111 ([Drawing.Color]::FromArgb(176,$accent)) 1.6
        for($j=0;$j -lt 3;$j++){
            $base=418+43*$j
            $mountains=[Collections.Generic.List[Drawing.Point]]::new()
            $mountains.Add([Drawing.Point]::new(-4,620))
            for($k=0;$k -le 12;$k++){
                $px=if($k -eq 0){-5}elseif($k -eq 12){605}else{50*$k+$rand.Next(-16,17)}
                $py=$base+$rand.Next(-29,28)-[int](0.25*[Math]::Abs($px-300))
                $mountains.Add([Drawing.Point]::new($px,$py))
            }
            $mountains.Add([Drawing.Point]::new(605,620))
            $ridge=if($j -eq 2){$ink}else{Get-LumaPosterFade111 295 252 $sky $night}
            $g.FillPolygon($ridge,$mountains.ToArray())
            $g.DrawLines($(if($j -eq 0){$edge}else{$trace}),$mountains.ToArray())
        }
        $g.FillRectangle((Get-LumaPosterFade111 460 114 ([Drawing.Color]::FromArgb(0,$night)) $night),0,461,600,113)
        $g.FillRectangle($ink,0,574,600,326)
        # Editorial typography. Fit the whole title before painting any glyph.
        $format=Keep-LumaArtwork111 ([Drawing.StringFormat]::GenericTypographic)
        $format.Trimming=[Drawing.StringTrimming]::None
        $format.FormatFlags=[Drawing.StringFormatFlags]::NoClip
        $mark=Keep-LumaArtwork111 ([Drawing.Font]::new('Segoe UI',20,[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel))
        $g.DrawString('L U M A',$mark,$paper,[single]46,[single]38,$format)
        foreach($i in 0,1,2){$g.FillRectangle(@($light,$glow,$paper)[$i],(493+22*$i),46,17,7)}
        $g.FillRectangle($glow,46,527,52,5)
        $g.DrawLine($trace,46,814,554,814)
        $titleDone=$false
        foreach($label in @($Title,$Platform.ToUpperInvariant())){
            $footer=$titleDone
            if($footer){$fontName='Segoe UI';$start=22;$allowed=39}
            else{$fontName='Segoe UI Black';$start=84;$allowed=246}
            $fit=$false
            for($size=$start;$size -ge 8;$size-=2){
                $face=[Drawing.Font]::new($fontName,[single]$size,[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel)
                try{
                    $chars=0
                    $lines=0
                    $box=[Drawing.SizeF]::new(498,4000)
                    $metric=$g.MeasureString($label,$face,$box,$format,[ref]$chars,[ref]$lines)
                    if($chars -lt $label.Length -or $metric.Height -gt $allowed -or $metric.Width -gt 501){continue}
                    $top=if($footer){853-$metric.Height/2}else{669-$metric.Height/2}
                    $rect=[Drawing.RectangleF]::new(46,[single]$top,498,[single]($metric.Height+4))
                    $g.DrawString($label,$face,$paper,$rect,$format)
                    $fit=$true
                    break
                }finally{$face.Dispose()}
            }
            if(!$fit){throw 'No se pudo ajustar el texto a la carátula.'}
            $titleDone=$true
        }
        $data=Keep-LumaArtwork111 ([IO.MemoryStream]::new())
        $sheet.Save($data,[Drawing.Imaging.ImageFormat]::Png)
        if($data.Length -ge 1MB){throw 'La portada supera el tamaño permitido.'}
        [void][IO.Directory]::CreateDirectory($target.DirectoryName)
        $temp=[IO.Path]::Combine($target.DirectoryName,([guid]::NewGuid().ToString('N')+'.tmp'))
        $stream=[IO.File]::Open($temp,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write,[IO.FileShare]::None)
        try{$data.WriteTo($stream)}finally{$stream.Dispose()}
        try{[IO.File]::Move($temp,$target.FullName)}
        catch [IO.IOException]{if(![IO.File]::Exists($target.FullName)){throw}}
    }finally{
        for($i=$owned.Count-1;$i -ge 0;$i--){$owned[$i].Dispose()}
        if($temp -and [IO.File]::Exists($temp)){[IO.File]::Delete($temp)}
    }
}
