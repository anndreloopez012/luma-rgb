# Compilar desde el código fuente

## Panel de escritorio

Se ha probado en Windows 11 x64 con Windows PowerShell 5.1 y el compilador de .NET Framework 4.x situado en `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319`. El panel usa WinForms, GDI+ y WPF para el editor 3D. Se requieren curl.exe y tar.exe para la primera restauración de paquetes. No necesita Visual Studio para compilar.

~~~powershell
.\scripts\build.ps1 -Test
~~~

El resultado queda en `build\Luma.exe`. Las pruebas se ejecutan en un proceso separado y no arrancan el controlador. Si ya hay otra versión de Luma activa, sal de ella desde la bandeja antes de probar el nuevo ejecutable. Una segunda instancia solo solicita abrir el panel actual.

El compilador integra los archivos de src/Hub en Luma.exe. QRCoder genera los códigos en la PC. Las pruebas de HTTPS requieren el puerto 8787 libre en la interfaz de bucle local.

## Dependencias del escritorio 4.1

build.ps1 recupera jsQR 1.4.0 desde el registro de npm, verifica la huella del archivo comprimido y empaqueta el lector y su licencia como recursos. No hace falta instalar Node. Si modificas recursos web, cambia la versión de la caché en src/Hub/sw.js para distribuir la actualización.

El script desktop.ps1 recupera cinco paquetes de NuGet y compara cada SHA-256 con scripts/desktop-packages.json antes de extraer las DLL. Conserva SharpDX.dll, SharpDX.DXGI.dll, SharpDX.Direct3D11.dll, NAudio.dll y QRCoder.dll junto a Luma.exe. El script no descarga OpenRGB ni modifica las tareas de inicio.

La conexión adicional es opcional. Se utiliza un servidor SDK existente en 127.0.0.1, puerto 6742. No lances dos motores que abran los mismos dispositivos. Los accesorios elegibles deben exponer modo Direct y entre 1 y 512 LED. No se crea un modelo 3D automáticamente a partir de la detección. La detección del servidor está limitada a los dispositivos que este ya reconoce.

### Motores de iluminación

1. Obtén [OpenRGB 1.1 portátil x64](https://openrgb.org/releases.html). Conserva sus DLL y subdirectorios junto a `build\Motor\OpenRGB.exe`.
2. Crea `build\Config` y abre OpenRGB con `--config` apuntando a la ruta absoluta de esa carpeta. En la configuración de dispositivos deja activos únicamente los detectores de tu hardware compatible. En el equipo de referencia se habilitaron MSI GeForce RTX 4070 Gaming X Trio, NZXT Kraken X3 Series y NZXT Smart Device V2.
3. Cierra esa instancia y ejecuta `.\build\Luma.exe`. Luma inicia el servidor local en 127.0.0.1, puerto 16842. Si OpenRGB ya está abierto desde esa misma ruta sin servidor, ciérralo antes de reintentar.
4. Para iniciar en la bandeja usa `.\build\Luma.exe --bandeja`. El arranque automático de la máquina original usa un acceso directo en `shell:startup`. La compilación no lo crea.

**RAM opcional.** OpenRGB 1.1 necesita PawnIO y privilegios de administrador para este tipo de memoria. Usa otro directorio de configuración llamado `Memoria`, limitado a los detectores Corsair DRAM, Corsair Vengeance RGB DRAM, ENE SMBus DRAM y T-Force Xtreem DDR4 DRAM. El segundo servidor escucha en 127.0.0.1, puerto 16843. No uses dos motores simultáneos sobre los mismos componentes.

La configuración original incluye una tarea local llamada `Luma RGB - RAM` que inicia una copia protegida de OpenRGB en Archivos de programa. La compilación local no instala esos controladores. El instalador 6.5 permite añadir por separado los controladores de mando. Si no existe esa copia, el botón del panel solicita elevación para el motor local. Verifica los binarios y la carpeta antes de aceptar. Para trabajar sin RAM basta con el motor principal.

## Widget UWP

~~~powershell
.\scripts\build.ps1 -Test -Widget
~~~

La primera compilación usa curl.exe y tar.exe para recuperar de NuGet las seis dependencias de [packages.json](../scripts/packages.json). Verifica SHA-256 antes de extraerlas en `.cache`. El resultado es una carpeta de desarrollo en `build\Widget`. Los archivos generados permanecen fuera de Git.

Para probar el widget necesitas Xbox Game Bar, un entorno Windows habilitado para desarrollo UWP, Microsoft.VCLibs.140.00 x64 y Microsoft.NET.CoreRuntime.2.2 x64. El script prepara los archivos y deja el registro de la aplicación como paso manual. Comprueba primero las dependencias.

~~~powershell
Get-AppxPackage Microsoft.VCLibs.140.00
Get-AppxPackage Microsoft.NET.CoreRuntime.2.2
Get-AppxPackage Luma.RGB.Widget
~~~

El paquete de desarrollo del runtime está en `.cache\runtime\tools\Appx\Microsoft.NET.CoreRuntime.2.2.appx`. Si falta, verifica su firma de Microsoft antes de instalarlo en la máquina de pruebas. No vuelvas a registrar el widget sobre otra copia activa. Con las dependencias disponibles y sin registro anterior, usa lo siguiente en tu entorno de desarrollo.

~~~powershell
Add-AppxPackage -Register (Resolve-Path .\build\Widget\AppxManifest.xml).Path
~~~

Mantén esa carpeta mientras el widget esté registrado. Inicia Luma después del registro y abre Windows + G. Elige **Luma RGB** en Widgets. El nombre del paquete y el editor determinan la carpeta compartida con el panel. Si cambias la identidad, adapta también `wd` en Luma.cs.

### Diagnóstico

- **Sin conexión**. Revisa los nombres del hardware, los puertos y el archivo local `diagnostico.txt` junto al ejecutable.
- **Juego omitido**. Usa Añadir juego para registrar su ejecutable o Pantalla para una sesión en el navegador.
- **Captura negra**. Prueba ventana sin bordes. El contenido protegido o HDR puede producir resultados distintos.
- **Widget sin respuesta**. Comprueba que Luma esté en la bandeja y que el paquete figure con estado Ok. Revisa las marcas de tiempo de los archivos de comunicación sin publicar su contenido.
