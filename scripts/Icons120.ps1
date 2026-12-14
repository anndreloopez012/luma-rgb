# Package the existing Hub art for the Windows shell, shortcuts and tray.
[CmdletBinding()]param()
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$repo=Split-Path $PSScriptRoot -Parent
$art=[Drawing.Image]::FromFile((Join-Path $repo 'src\Hub\icon5-512.png'))
$stream=[IO.MemoryStream]::new()
$writer=[IO.BinaryWriter]::new($stream)
try {
    $sizes=16,20,24,32,40,48,64,96,128,192,256
    $writer.Write([uint16]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]$sizes.Length)
    $offset=6+16*$sizes.Length
    $payload=[Collections.Generic.List[byte[]]]::new()
    foreach($n in $sizes){
        $ico=[Drawing.Bitmap]::new($art,$n,$n)
        $png=[IO.MemoryStream]::new()
        try {
            $ico.Save($png,[Drawing.Imaging.ImageFormat]::Png)
            $payload.Add($png.ToArray())
            $writer.Write([byte]($n%256))
            $writer.Write([byte]($n%256))
            $writer.Write([uint16]0)
            $writer.Write([uint16]1)
            $writer.Write([uint16]32)
            $writer.Write([uint32]$png.Length)
            $writer.Write([uint32]$offset)
            $offset+=$png.Length
        } finally {$ico.Dispose();$png.Dispose()}
    }
    foreach($part in $payload){$writer.Write([byte[]]$part)}
    $writer.Flush()
    if($stream.Length -ne $offset){throw 'ICO length mismatch'}
    $dest=Join-Path $repo 'src\Desktop\Luma.ico'
    [IO.File]::WriteAllBytes($dest,$stream.ToArray())
    Add-Type -AssemblyName PresentationCore
    $check=[Windows.Media.Imaging.IconBitmapDecoder]::new([uri]$dest,[Windows.Media.Imaging.BitmapCreateOptions]::PreservePixelFormat,[Windows.Media.Imaging.BitmapCacheOption]::OnLoad)
    foreach($n in $sizes){
        if(!($check.Frames|Where-Object {$_.PixelWidth -eq $n -and $_.PixelHeight -eq $n})){throw "Invalid icon $n"}
    }
    "Luma.ico - $($sizes.Length) sizes"
}finally{$art.Dispose();$writer.Dispose();$stream.Dispose()}
