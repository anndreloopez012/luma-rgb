# Shared compiler options for the plugin and isolated x86 fixtures.
function Build-LumaModule {
    param([Parameter(Mandatory)][string]$Output,[string]$Fixture)
    $pn="$env:LOCALAPPDATA\Playnite"
    $net="$env:windir\Microsoft.NET\Framework\v4.0.30319"
    $sources=@('LumaCollections.cs','Social.cs','SteamArt.cs','Launch.cs','BootScene.cs','ManbaMapping.cs','Achievements.cs','AwardArt.cs','SteamProgress.cs','StoreData.cs','Deals.cs','CenterDeals.cs','GameCenter.cs','CenterInstall.cs','InstallBackend.cs','Destinations.cs','Legendary.cs','InstallPointer.cs','InstallControls.cs','CenterSocial.cs','CenterDiscord.cs','Presence.cs','Music.cs','CenterMusic.cs','CenterShop.cs','CenterAwards.cs','DetailsInput.cs')
    $sources+=@('Pages62.cs','Browser62.cs')
    $sources+=@('Look62.cs','Categories.cs','Library70.cs','CenterConsole70.cs','InstallDesk90.cs','Console90.cs','Modules110.cs','ModuleCenter110.cs','Session115.cs')
    $sources+=@('Gallery131.cs','Orbit120.cs','Players120.cs','Trailers120.cs')
    $sources+=@('Smart145.cs','Resume145.cs','ActiveGame156.cs','Artwork156.cs','Accretion151.cs','DeepSpace155.cs')
    $sources+=@('Home160.cs','Salon160.cs','HomeNavigation161.cs','Panels154.cs')
    $sources+=@('Soundtracks118.cs','MenuTarget118.cs','MenuClip118.cs','MenuLoopback118.cs')
    if($Fixture -eq 'MusicTests.cs'){$sources+='MenuTargetTests118.cs'}
    $target='library'
    if($Fixture){$target='exe';$sources+=$Fixture}
    $refs=@("$pn\CefSharp.dll","$pn\CefSharp.Core.dll","$pn\CefSharp.Wpf.dll","$pn\Playnite.SDK.dll","$net\WPF\WindowsBase.dll","$net\WPF\PresentationFramework.dll","$net\WPF\PresentationCore.dll",
        'System.ServiceProcess.dll','System.Xaml.dll','System.Windows.Forms.dll','System.Runtime.Serialization.dll',"$pn\Newtonsoft.Json.dll","$pn\System.Net.Http.dll") | ForEach-Object {"/r:$_"}
    & "$net\csc.exe" /nologo /codepage:65001 /optimize+ /platform:x86 "/target:$target" "/out:$Output" /resource:Cosmos.png,Luma.Cosmos.png @refs @sources
    if($LASTEXITCODE){throw "Error al compilar $Output"}
}
