# Configurator for installer, first run and later additions.
function Show-EmuPanel([switch]$Inspect,[string]$Preview){
    Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase,System.Windows.Forms
    [xml]$x=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'Emu110Panel.xaml'))
    $window=[Windows.Markup.XamlReader]::Load([Xml.XmlNodeReader]::new($x))
    $work=[Windows.SystemParameters]::WorkArea
    $window.MinWidth=[math]::Min($window.MinWidth,$work.Width)
    $window.MinHeight=[math]::Min($window.MinHeight,$work.Height)
    $window.Width=[math]::Min($window.Width,$work.Width)
    $window.Height=[math]::Min($window.Height,$work.Height)
    $ui=@{}
    foreach($n in $x.SelectNodes('//*[@Name]')){ $ui[$n.Name]=$window.FindName($n.Name) }
    $view=@{busy=$false;job=$null;worker=$null;current='switch';refresh=$false}
    $timer=[Windows.Threading.DispatcherTimer]::new()
    $timer.Interval=[TimeSpan]::FromMilliseconds(400)
    function Show-EmuStatus($Text){$ui.Status.Text=$Text}
    function Update-EmuPadBadge112{
        $state=Read-EmuBridge112
        $count=@($state.pads|Where-Object {$_}).Count
        $ui.PadCount.Text=if(!$count){'Al iniciar'}elseif($count -eq 1){'1 conectado'}else{"$count conectados"}
    }
    function Update-EmuPadCard112{
        $mode=Get-EmuPadMode112 $view.current
        $profile=@{switch='Nintendo';ps='PlayStation';xbox='Xbox'}[$mode.route]
        $ui.PadAuto.Content=if($mode.auto){'Automático  ·  '+$profile}else{'Manual  ·  Usar mis ajustes'}
        $ui.PadAuto.Background=if($mode.auto){'#38675F'}else{'#3C3E56'}
        $ui.PadLetters.Visibility=if($view.current -eq 'switch' -and $mode.auto){'Visible'}else{'Collapsed'}
        $ui.PadLetters.Content=if($mode.letters){'A abajo  ·  Por letra'}else{'A derecha  ·  Nintendo'}
        $ui.PadHint.Text=if(!$mode.auto){'Luma conserva la asignación que hayas guardado en este emulador.'}
            elseif($view.current -in 'gb','gba','nds','3ds'){'Un jugador local. Tu modo habitual vuelve al cerrar el juego.'}
            elseif($view.current -eq 'gamecube'){'Perfil GameCube con gatillos analógicos en mandos compatibles. Luma asigna los puertos al abrir el juego.'}
            else{'Conecta los mandos antes de jugar. Luma asigna cada puesto y restaura tu modo al salir.'}
        Update-EmuPadBadge112
    }
    function Update-EmuLangCard113{
        $selected=Get-EmuLanguage113 $view.current
        foreach($button in $ui.Languages.Children){
            $button.Visibility=if(Test-EmuLanguage113 $view.current $button.Tag){'Visible'}else{'Collapsed'}
            $active=$button.Tag -ceq $selected
            $button.Background=if($active){'#6751D7'}else{'#36354F'}
            $button.Content=$(if($active){'✓  '})+$script:EmuLanguages113[$button.Tag].label
            [Windows.Automation.AutomationProperties]::SetName($button,($script:EmuLanguages113[$button.Tag].label+$(if($active){', seleccionado'})))
        }
        $ui.LanguageScope.Text=if($view.current -in 'ps3','ps4'){'Consola'}elseif($view.current -in 'switch','nds','3ds','gamecube'){'Menú y juegos'}else{'Menú'}
        $ui.LanguageHint.Text=switch($view.current){
            'switch'{'Cambia el menú de Eden y los juegos con esa traducción. Se conserva la región.'}
            'ps2'{'El menú cambia tras el asistente de PCSX2. El idioma del juego depende de la BIOS o del disco.'}
            'ps3'{'Los juegos compatibles usan el idioma de la consola. El menú requiere su propia traducción.'}
            'ps4'{'Los juegos con esa traducción usan el idioma de la consola al iniciar.'}
            {$_ -in 'nds','3ds','gamecube'}{'Cambia el menú de RetroArch y los juegos compatibles con ese idioma.'}
            default{'Cambia el menú de RetroArch. El idioma del juego depende de la edición y de su BIOS.'}
        }
    }
    function Update-EmuPanel{
        Update-EmuLangCard113
        Update-EmuPadCard112
        $prefs=Get-EmuPreferences
        $e=Get-EmuProfile $view.current
        $ui.HistoryCard.Visibility=if($e.core -or $e.id -in 'switch','ps2'){'Visible'}else{'Collapsed'}
        if($ui.HistoryCard.Visibility -eq 'Visible'){
            $ui.Protect.Content=if(Test-Protection152 $e){'✓ Copia al jugar'}else{'Activar copia al jugar'}
            $versions=@(Get-Snapshots152 $e)
            $ui.Versions.ItemsSource=$versions
            $ui.Versions.SelectedIndex=0
            $ui.Recover.IsEnabled=$versions.Count -gt 0
            $ui.CopyHint.Text=if($versions.Count){"$($versions.Count) versiones · Restaurar conserva la anterior."}else{'Sin copias. Importa solo partidas a una carpeta vacía.'}
        }
        $profile=$prefs.profiles|Where-Object id -eq $e.id
        $ready=$null -ne $profile
        $games=0
        if([IO.File]::Exists($script:EmuIndex)){
            $index=[IO.File]::ReadAllText($script:EmuIndex)|ConvertFrom-Json
            $games=@($index.games|Where-Object platform -eq $e.platform).Count
        }
        $ui.Badge.Text=$e.engine+'     ·     '+$(if($ready){if($games -eq 1){'1 juego'}else{"$games juegos"}}else{'Sin instalar'})
        $ui.Platform.Text=$e.platform
        $ui.Hint.Text=$e.hint
        $ui.Folder.Text=if($ready){$profile.folder}else{'Instala el motor para seleccionar tus juegos. Se descargará desde el proyecto original y se verificará su huella.'}
        $ui.Install.Content=if($ready){'Revisar motor'}else{'Instalar'}
        $ui.Open.IsEnabled=$ready
        $ui.Toggle.Visibility=if($ready){'Visible'}else{'Collapsed'}
        $ui.Toggle.Content=if($profile.enabled){'Ocultar en Playnite'}else{'Mostrar en Playnite'}
        $ui.Folders.IsEnabled=$ready
        $ui.Files.IsEnabled=$ready
        $ui.Extra.Visibility=if($e.id -eq 'switch'){'Visible'}else{'Collapsed'}
        $ui.OpenFirmware.Visibility=if($profile.Firmware){'Visible'}else{'Collapsed'}
        $ui.Import.Content=if($e.id -eq 'switch'){'Importar claves'}elseif($e.id -eq 'ps3'){'Instalar firmware'}else{'Importar BIOS'}
        $ui.Import.Visibility=if($e.id -in 'ps4','n64','snes','gamecube','gb'){'Collapsed'}else{'Visible'}
        $ui.ExtraInfo.Text=if($e.id -eq 'switch' -and $ready){
            'Claves  ·  '+$(if(Test-Path -LiteralPath (Join-Path (Get-EmuSystem $e) 'prod.keys')){'importadas'}else{'pendientes'})+'     Actualizaciones  ·  '+$(if($profile.Updates){'carpeta vinculada'}else{'sin carpeta'})+'     Firmware  ·  '+$(if($profile.Firmware){'revisar en Eden'}else{'sin carpeta'})
        }elseif($e.id -eq 'ps3'){'La unidad de partidas guarda también el disco virtual de RPCS3.'}else{'Formatos   '+(($e.ext|ForEach-Object {'.'+$_}) -join '   ')}
        $ui.Detected.Text='Equipo '+(Get-EmuTier Auto).ToLowerInvariant()+'   ·   Ajuste inicial para motores compatibles. Los cambios manuales tienen prioridad.'
        foreach($b in $ui.Levels.Children){$b.Background=if($b.Tag -eq $prefs.tier){'#6751D7'}else{'#30324B'}}
    }
    function Update-EmuList{
        $view.refresh=$true
        $prefs=Get-EmuPreferences
        $marks=@{n64='64';nds='DS';'3ds'='3DS';gamecube='GC';switch='SW';snes='SN';gb='GB';gba='GBA';ps1='PS';ps2='PS2';ps3='PS3';ps4='PS4';arcade='AR';sega='SG'}
        $list=foreach($e in $script:EmuLock.catalog){
            $p=$prefs.profiles|Where-Object id -eq $e.id
            $state=if($p.enabled){'En la biblioteca'}elseif($p){'Oculta'}else{$e.engine}
            $plate,$ink=if($e.id -like 'ps*'){'#293F60','#ACCEFF'}elseif($e.id -in 'arcade','sega'){'#24454A','#8CEFD9'}elseif($e.id -eq 'switch'){'#553549','#FFAFC8'}else{'#383354','#C9BAFF'}
            [pscustomobject]@{title=$e.platform;id=$e.id;state=$state;plate=$plate;ink=$ink;mark=$marks[$e.id];tone=$(if($p.enabled){'#88E9D4'}else{'#B9B9D7'})}
        }
        $ui.Platforms.ItemsSource=$list
        $ui.Platforms.SelectedItem=$list|Where-Object id -eq $view.current
        $ui.Platforms.ScrollIntoView($ui.Platforms.SelectedItem)
        $view.refresh=$false
        Update-EmuPanel
    }
    function Invoke-EmuUi([scriptblock]$Do){
        try{& $Do}
        catch{Show-EmuStatus $(if($_.Exception.Message -notmatch '[A-Za-z]:\\' -and $_.Exception -is [Management.Automation.RuntimeException]){$_.Exception.Message}else{'No se pudo completar la acción. Comprueba las carpetas y la conexión.'})}
    }
    function Select-EmuFolder([string]$Mode){
        $dialog=[Windows.Forms.FolderBrowserDialog]::new()
        try{
            $dialog.Description=switch($Mode){'Updates'{'Carpeta de actualizaciones y DLC, separada de los juegos base'}'Firmware'{'Carpeta de firmware propio para instalar desde Eden'}default{'Carpeta de juegos base'}}
            if($dialog.ShowDialog() -ne 'OK'){return}
            if($Mode -eq 'games'){
                Set-EmuEnabled $view.current $true $dialog.SelectedPath
                Show-EmuStatus 'Biblioteca actualizada. Las carátulas se completan en segundo plano.'
            }else{
                Set-EmuSource110 -Id $view.current -Kind $Mode -Folder $dialog.SelectedPath
                if($Mode -eq 'Firmware'){
                    $registered=Join-Path (Get-EmuDir eden) 'user\nand\system\Contents\registered'
                    if(![IO.Directory]::Exists($registered) -and [Windows.MessageBox]::Show('¿Precargar los archivos NCA de esta carpeta en la instalación nueva de Eden? Comprueba la versión desde Eden al terminar.','Luma · Firmware','YesNo','Question') -eq 'Yes'){
                        Import-EdenFirmware110 -Folder $dialog.SelectedPath
                        Show-EmuStatus 'Archivos copiados y comparados. Abre Eden y comprueba la versión de firmware.'
                    }else{Show-EmuStatus 'Abre Eden y elige Herramientas → Instalar firmware → Desde carpeta.'}
                }
                else{Show-EmuStatus 'Carpeta vinculada como contenido externo. Comprueba los complementos compatibles en Eden al abrirlo.'}
            }
            Update-EmuList
        }finally{$dialog.Dispose()}
    }
    function Start-EmuWork($Message,$Process){
        $view.busy=$true;$view.job=$Process
        $ui.Working.Visibility='Visible'
        $ui.Editor.IsEnabled=$ui.Platforms.IsEnabled=$ui.Saves.IsEnabled=$false
        Show-EmuStatus $Message
        $timer.Start()
    }
    $timer.Add_Tick({
        if($view.worker){
            if(!$view.job.IsCompleted){return}
            $timer.Stop()
            try{$reply152=$view.worker.EndInvoke($view.job);$ok=!$view.worker.HadErrors}catch{$ok=$false;$message152=$_.Exception.GetBaseException().Message}
            finally{$view.worker.Dispose();$view.worker=$null}
        }else{
            if(!$view.job.HasExited){return}
            $timer.Stop()
            $ok=$view.job.ExitCode -eq 0
            $view.job.Dispose()
        }
        $view.busy=$false
        $ui.Working.Visibility='Collapsed'
        $ui.Editor.IsEnabled=$ui.Platforms.IsEnabled=$ui.Saves.IsEnabled=$true
        if($view.history){
            $view.history=$false
            Invoke-EmuUi {
                Update-EmuPanel
                if($ok){Show-EmuStatus ([string]$reply152[0])}
                elseif($message152 -and $message152 -notmatch '[A-Za-z]:\\'){Show-EmuStatus $message152}
                else{Show-EmuStatus 'No se completó la operación. Verifica el espacio y cierra el emulador.'}
            }
            return
        }
        Invoke-EmuUi {
            Update-EmuList
            Show-EmuStatus $(if($ok){'Listo. Puedes configurar otra consola o volver a Playnite.'}else{'No se completó la acción. Revisa la conexión, la unidad de partidas y los requisitos del emulador.'})
        }
    })
    $window.Add_Closing({param($sender,$eventArgs)
        if($view.busy){$eventArgs.Cancel=$true;Show-EmuStatus 'Espera al fin de la operación o cierra el emulador.'}
    })
    foreach($language in $script:EmuLanguages113.Keys){
        $choice=[Windows.Controls.Button]::new()
        $choice.Tag=$language
        $choice.MinWidth=@{es=92;'es-419'=127;en=82;fr=90;de=90}[$language]
        $choice.Padding=[Windows.Thickness]::new(9,6,9,6)
        $choice.Add_Click({
            $code=$this.Tag
            Invoke-EmuUi {
                Set-EmuLanguage113 $view.current $code
                Update-EmuLangCard113
                Show-EmuStatus ((Get-EmuProfile $view.current).platform+'  ·  '+$script:EmuLanguages113[$code].label+' guardado para el próximo inicio.')
            }
        })
        [void]$ui.Languages.Children.Add($choice)
    }
    foreach($name in 'Auto','Básico','Medio','Avanzado'){
        $choice=[Windows.Controls.Button]::new()
        $choice.Content=$name;$choice.Tag=$name
        $choice.Add_Click({
            $tier=$this.Tag
            Invoke-EmuUi {
                [void](New-EmuFolder $script:EmuData)
                $prefs=Get-EmuPreferences
                $prefs.tier=$tier
                Save-LumaJson110 $script:EmuStates $prefs
                Update-EmuPanel
                Show-EmuStatus 'Preferencia guardada. Se usará al configurar los motores nuevos.'
            }
        })
        [void]$ui.Levels.Children.Add($choice)
    }
    foreach($section in $ui.Library,$ui.Controls,$ui.Performance){
        $section.Add_Checked({$ui.Details.ScrollToTop()})
    }
    $ui.Platforms.Add_SelectionChanged({
        if(!$view.refresh -and $ui.Platforms.SelectedItem){$view.current=$ui.Platforms.SelectedItem.id;$ui.Details.ScrollToTop();Invoke-EmuUi {Update-EmuPanel}}
    })
    $ui.Saves.Add_Click({Invoke-EmuUi {& (Join-Path $PSScriptRoot 'Saves110.ps1') -Action Configure;Update-EmuPanel;Show-EmuStatus 'La ruta de partidas se comprueba al abrir cada juego.'}})
    function Start-History152($Operation,[string]$Location){
        if($view.busy){return}
        $worker=[PowerShell]::Create()
        try{
            [void]$worker.AddScript('param($core,$console,$operation,$location) $ErrorActionPreference="Stop"; . $core; Invoke-History152 (Get-EmuProfile $console) $operation $location').AddArgument((Join-Path $PSScriptRoot 'Emu110Core.ps1')).AddArgument($view.current).AddArgument($Operation).AddArgument($Location)
            $job=$worker.BeginInvoke()
            $view.worker=$worker;$view.history=$true
            Start-EmuWork 'Verificando las partidas. Mantén la unidad conectada…' $job
        }catch{$worker.Dispose();$view.worker=$null;$view.history=$false;throw}
    }
    $ui.Protect.Add_Click({Invoke-EmuUi {
        $console=Get-EmuProfile $view.current
        Set-Protection152 $console (!(Test-Protection152 $console))
        Update-EmuPanel
        Show-EmuStatus $(if(Test-Protection152 $console){'Se verificará una copia antes de jugar y después de salir normalmente.'}else{'Copia automática desactivada. Conservamos las versiones anteriores.'})
    }})
    $ui.Snapshot.Add_Click({Invoke-EmuUi {Start-History152 'Copy'}})
    $ui.Recover.Add_Click({Invoke-EmuUi {
        $choice=$ui.Versions.SelectedItem
        if($choice -and [Windows.MessageBox]::Show("¿Restaurar las partidas de toda esta consola a la versión $($choice.label)? Se conservará la versión actual.",'Luma · Restaurar partidas','YesNo','Question','No') -eq 'Yes'){
            Start-History152 'Restore' $choice.key
        }
    }})
    $ui.Migrate.Add_Click({Invoke-EmuUi {
        $folder=[Windows.Forms.FolderBrowserDialog]::new()
        try{
            $folder.Description='Elige exclusivamente las partidas de esta consola. El origen se conservará.'
            if($folder.ShowDialog() -eq 'OK'){Start-History152 'Import' $folder.SelectedPath}
        }finally{$folder.Dispose()}
    }})
    $ui.Roms.Add_Click({Invoke-EmuUi {Select-EmuFolder 'games'}})
    $ui.Updates.Add_Click({Invoke-EmuUi {Select-EmuFolder 'Updates'}})
    $ui.Firmware.Add_Click({Invoke-EmuUi {Select-EmuFolder 'Firmware'}})
    $ui.OpenFirmware.Add_Click({Invoke-EmuUi {
        $folder=((Get-EmuPreferences).profiles|Where-Object id -eq 'switch').Firmware
        Assert-LumaFolder110 $folder
        if(![IO.Directory]::Exists($folder)){throw 'Conecta la carpeta de firmware.'}
        [void][Diagnostics.Process]::Start('explorer.exe',('"'+$folder+'"'))
    }})
    $ui.Toggle.Add_Click({Invoke-EmuUi {
        $profile=(Get-EmuPreferences).profiles|Where-Object id -eq $view.current
        Set-EmuEnabled $view.current (!$profile.enabled) ''
        Update-EmuList;Show-EmuStatus 'Selección actualizada. Tus juegos y partidas se conservan.'
    }})
    $ui.PadAuto.Add_Click({Invoke-EmuUi {
        $mode=Get-EmuPadMode112 $view.current
        Set-EmuPadMode112 $view.current (!$mode.auto) $mode.letters
        Update-EmuPadCard112
        Show-EmuStatus 'Preferencia guardada para el siguiente juego.'
    }})
    $ui.PadLetters.Add_Click({Invoke-EmuUi {
        $mode=Get-EmuPadMode112 $view.current
        Set-EmuPadMode112 $view.current $mode.auto (!$mode.letters)
        Update-EmuPadCard112
        Show-EmuStatus 'Distribución de Switch guardada.'
    }})
    $ui.Scan.Add_Click({Invoke-EmuUi {Update-EmuIndex;Update-EmuList;Show-EmuStatus 'Biblioteca actualizada. Las carátulas se completan en segundo plano.'}})
    $ui.Install.Add_Click({Invoke-EmuUi {
        $worker=[PowerShell]::Create()
        try{
            [void]$worker.AddCommand((Join-Path $PSScriptRoot 'Emulators110.ps1')).AddParameter('Action','Install').AddParameter('Selection',$view.current)
            $job=$worker.BeginInvoke()
            $view.worker=$worker
            Start-EmuWork 'Preparando el motor. La primera descarga puede tardar varios minutos.' $job
        }catch{$worker.Dispose();$view.worker=$null;throw}
    }})
    $ui.Import.Add_Click({Invoke-EmuUi {
        $dialog=[Microsoft.Win32.OpenFileDialog]::new()
        $dialog.Multiselect=$view.current -ne 'ps3'
        $dialog.Filter=switch($view.current){'switch'{'Claves de tu consola|prod.keys;title.keys'}'ps3'{'Firmware oficial|*.pup'}default{'BIOS y archivos del sistema|*.bin;*.rom;*.bios;*.mec;*.nvm;*.erom;*.rom1;*.rom2;*.fd;*.zip'}}
        if(!$dialog.ShowDialog()){return}
        if($view.current -eq 'ps3'){
            $start=Get-EmuStart (Get-EmuProfile ps3) ''
            $start.Arguments='--installfw "'+$dialog.FileName+'"'
            Start-EmuWork 'Completa la instalación en RPCS3.' ([Diagnostics.Process]::Start($start))
        }else{
            Import-EmuSystem110 -Id $view.current -Files $dialog.FileNames
            Update-EmuPanel;Show-EmuStatus 'Archivos importados localmente. Abre el emulador para comprobarlos.'
        }
    }})
    $ui.Open.Add_Click({Invoke-EmuUi {
        $e=Get-EmuProfile $view.current
        if(Test-EmuRunning112 $e){throw 'El emulador ya está abierto.'}
        $start=Get-EmuStart $e ''
        Start-EmuWork 'Configura el emulador y ciérralo para volver a Luma.' ([Diagnostics.Process]::Start($start))
    }})
    Update-EmuList
    Show-EmuStatus 'Usa tus propios juegos, claves y firmware. Luma no incluye estos archivos.'
    if($Inspect){
        $window.Measure([Windows.Size]::new(980,680));$window.Arrange([Windows.Rect]::new(0,0,980,680));$window.UpdateLayout()
        if($ui.Platforms.Items.Count -ne 14 -or $ui.Platform.Text -ne 'Nintendo Switch'){throw 'Panel incompleto'}
        foreach($row in $ui.Platforms.Items){
            $ui.Platforms.SelectedItem=$row
            $choices=@($ui.Languages.Children|Where-Object {$_.Visibility -eq 'Visible'})
            $expected=if($row.id -in 'switch','ps2','ps4'){5}else{4}
            $active=@($choices|Where-Object {$_.Content -like '✓*'})
            if($choices.Count -ne $expected -or $active.Count -ne 1 -or $active[0].Tag -cne (Get-EmuLanguage113 $row.id) -or !$ui.LanguageHint.Text){throw 'Selector de idioma incompleto.'}
        }
        $ui.Platforms.SelectedItem=$ui.Platforms.Items|Where-Object id -eq 'switch'
        if($Preview){
            $grid=$window.Content
            $grid.Measure([Windows.Size]::new(980,680));$grid.Arrange([Windows.Rect]::new(0,0,980,680));$grid.UpdateLayout()
            $img=[Windows.Media.Imaging.RenderTargetBitmap]::new(980,680,96,96,[Windows.Media.PixelFormats]::Pbgra32)
            $img.Render($grid)
            $png=[Windows.Media.Imaging.PngBitmapEncoder]::new();$png.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($img))
            $stream=[IO.File]::Create($Preview);try{$png.Save($stream)}finally{$stream.Dispose()}
        }
        $window.Close();return
    }
    $meter=[Windows.Threading.DispatcherTimer]::new()
    $meter.Interval=[TimeSpan]::FromSeconds(2)
    $meter.Add_Tick({Update-EmuPadBadge112})
    $meter.Start()
    try{if(Get-Variable -Name LumaPage116 -ValueOnly -ErrorAction SilentlyContinue){$LumaPage116.Invoke($window)}else{[void]$window.ShowDialog()}}finally{$meter.Stop()}
}
