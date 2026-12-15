; Only Luma-owned inputs. Runtime dependencies come directly from NuGet on opt-in.
Source: "Widget122.ps1"; DestDir: "{app}\GameBar\Web-6.7"; Flags: ignoreversion; Tasks: widgets
Source: "GameBar.ps1"; DestDir: "{app}\GameBar\Web-6.7\Original"; Flags: ignoreversion; Tasks: widgets
Source: "..\build\Widget\entrypoint\LumaPanel.exe"; DestDir: "{app}\GameBar\Web-6.7\Original\Widget\entrypoint"; Flags: ignoreversion; Tasks: widgets
Source: "..\src\Widget\AppxManifest.xml"; DestDir: "{app}\GameBar\Web-6.7\Original\Widget"; Flags: ignoreversion; Tasks: widgets
Source: "..\src\Widget\Logo.png"; DestDir: "{app}\GameBar\Web-6.7\Original\Widget"; Flags: ignoreversion; Tasks: widgets
Source: "..\src\Widget\Small.png"; DestDir: "{app}\GameBar\Web-6.7\Original\Widget"; Flags: ignoreversion; Tasks: widgets
Source: "..\src\Widget\Splash.png"; DestDir: "{app}\GameBar\Web-6.7\Original\Widget"; Flags: ignoreversion; Tasks: widgets
Source: "..\src\Widget\Store.png"; DestDir: "{app}\GameBar\Web-6.7\Original\Widget"; Flags: ignoreversion; Tasks: widgets
Source: "..\src\Widget\GameBar\icon.png"; DestDir: "{app}\GameBar\Web-6.7\Original\Widget\GameBar"; Flags: ignoreversion; Tasks: widgets
