# Luma Hub con Luma Deck

La variante `Luma-Bundle-132.exe` conserva Luma Hub y añade una casilla opcional para el tema y el complemento de Playnite. Usa Windows x64, .NET Framework 4.8 y Windows PowerShell 5.1. La variante básica `Luma-Setup-132.exe` mantiene sus componentes anteriores.

## Inicio de consola

Elige **Completa** o activa **Iniciar Luma Deck con Windows** dentro de Playnite. El asistente comprueba la instalación de Playnite antes de ofrecer su descarga. Cuando el tema está listo prepara un acceso por usuario. Si otra aplicación ya inicia Playnite, revisa **Aplicaciones de inicio** antes de repetir la configuración. Para desactivar el acceso propio basta con deshabilitar **Luma Consola** en Windows.

Tras iniciar sesión, Luma consulta el estado del [modo Xbox de Windows](https://support.microsoft.com/es-es/servicing/os/windows/docs/2025/10/windows-gaming-full-screen-experience). Si Windows lo admite y ya tiene configurado Xbox o Luma como inicio, solicita entrar una vez con **Win + F11**. Si ya estás en ese modo evita alternarlo. Abre Luma Deck en pantalla completa incluso si el sistema conserva el escritorio. El modo Xbox puede abrir la aplicación de Xbox antes que la biblioteca. Windows reserva la elección de la aplicación de inicio y el arranque nativo para dispositivos compatibles. Se conserva el inicio de sesión de Windows.

El diagnóstico está en `%LOCALAPPDATA%\LumaConsole\Inicio\Inicio-Deck.txt`. Comprueba **Xbox=True** para el modo nativo y **Deck=0** para la ventana de Playnite. La instalación silenciosa conserva la configuración actual. La desinstalación reconoce únicamente el acceso de Luma y restaura el anterior si migró la versión previa de Sesion.exe. [Pruebas y recuperación](../docs/VALIDACION-110.md) · [Firma de publicación](../docs/FIRMA-80.md)

Para el fondo sin banda sonora, añade tu archivo local en **Música → Luma → Fondo** o selecciónalo [con el mando](../integrations/playnite/Guia-Playnite.md#música-por-tarjeta). El reproductor ya viene integrado.

## Elegir equipo y módulos

Primero selecciona **PC de escritorio** para enviar vídeo o **PC de mano** para recibirlo. Marca **Transmisión** y **Playnite** en ambos equipos para ver el catálogo remoto en la portátil. Si ya tienes Moonlight compatible, se reutiliza. Configura y vincula desde [Mi equipo](../docs/STREAM-110.md). Compartir requiere una selección explícita de juegos.

Elige **Completa** para descargar y preparar los importadores de Steam, Epic, GOG y Xbox, IGDB, Universal Steam Metadata, Controller Manager, Steam Friends Fullscreen y SuccessStory. Puedes desmarcarlos individualmente por grupo. Se conservan las cuentas y los ajustes. Si tenías Playnite abierto, termina el asistente y ciérralo. Pulsa **Reintentar** o abre **Inicio → Configurar Luma Deck** para volver a aplicar el tema y los complementos elegidos.

El instalador incluye los gestores ligeros de partidas y emulación para poder añadir consolas después. Solo descarga los motores elegidos. En la primera ejecución se puede preparar el perfil de pantalla completa de Playnite 10.67 cuando la aplicación está cerrada. Si quedó abierta, ciérrala y usa **Inicio → Configurar Luma Deck**. Las tiendas requieren su propia sesión.

## Descargar desde GitHub

La [edición para distribución](https://github.com/anndreloopez012/luma-rgb/archive/refs/heads/dist/luma-13.0-playnite-1.16.0.zip) es una candidata de prueba. Extrae el ZIP completo, deja juntos todos los archivos y abre **Luma-Bundle-130.exe**. No necesitas unir los archivos. Esta edición no tiene firma de editor. Comprueba las huellas de SHA256.txt.

## Mando y Game Bar

En **Mando → Salida en Windows** elige qué verá el juego. La distribución se comparte y cada mando se calibra por separado. En un equipo nuevo, elige **Activar el puente de mandos SDL** para controlar los perfiles. Si ya tienes un puente de Manba al iniciar Windows, el asistente conserva ese acceso. Evita iniciar dos copias.

Para emular Xbox o DualShock 4 necesitas un bus compatible. Si falta, puedes elegir la descarga de ViGEmBus 1.22.0 de Nefarius. Es opcional y [ya no recibe mantenimiento](https://docs.nefarius.at/projects/ViGEm/End-of-Life/). **Evitar entradas duplicadas** instala HidHide si hace falta. Autoriza los controladores por separado y reinicia Windows al terminar. Comprueba cada jugador en la [guía de Mando](../docs/MANDO-65.md).

Xbox Game Bar necesita un registro compatible en Windows. El widget de desarrollo requiere un equipo ya habilitado. La edición sin firma de distribución respeta la configuración de seguridad de Windows.

## Qué marcar en el asistente

| Quiero | Opción |
| --- | --- |
| Sincronizar mis luces | OpenRGB, activado inicialmente. Descarga verificada cuando falta el motor. |
| Jugar desde la televisión | Añadir Luma Deck. Si falta Playnite, activa también su descarga. |
| Abrir Playnite desde el teléfono | Usar Playnite al pulsar Consola. |
| Elegir disco y carpeta en Epic | Descargar Legendary. Después [vincula tu cuenta](../integrations/playnite/Guia-Playnite.md#preparar-epic-una-vez). |
| Ver amigos de Steam y logros | Descargar Steam Friends Fullscreen y SuccessStory. Inicia sesión en cada servicio desde Playnite. |

Usa una conexión a Internet para las descargas. Lee el [inventario de terceros](../docs/TERCEROS.md) antes de instalar controladores o complementos. Si dejas una opción sin marcar puedes repetir el asistente más adelante.

## Desde el instalador

1. Si ya utilizas Playnite 10.67, ciérralo también en la bandeja. El perfil es compatible con la instalación por usuario en `%LOCALAPPDATA%\Playnite` y los datos en `%APPDATA%\Playnite`.
2. Ejecuta Luma como usuario normal. En **Modo consola opcional** marca **Añadir Luma Deck**. La casilla adicional para descargar Playnite solo se ofrece si no existe la carpeta de instalación prevista. La descarga es opcional, requiere Internet y abre el asistente original. Puedes completar tus opciones preferidas y elegir tus tiendas allí. Si deseas usar la integración automática, conserva la ruta por usuario.
3. Al terminar, consulta el estado en la última pantalla. Si falta el perfil inicial, completa el asistente de Playnite, abre la biblioteca en pantalla completa una vez y sal por completo desde el menú. En **Inicio → Luma Deck**, elige **Configurar Luma Deck** para reintentar. Este acceso también sirve si Playnite estaba abierto o tenía actualizaciones pendientes. Si instalaste Playnite más tarde, puedes abrir su acceso habitual de pantalla completa.
4. Con Playnite detectado durante la instalación, **Jugar con Luma Deck** abre su pantalla completa. El instalador mantiene el arranque de Playnite que ya tengas y evita añadir una segunda entrada al inicio de sesión. La opción de iniciar Luma en la bandeja se gestiona por separado.

La integración incluye la configuración del carrusel, los controles y el audio de pantalla completa. La [guía de uso](../integrations/playnite/Guia-Playnite.md) explica la música, la ficha, los avisos y el centro del juego.

Si eliges **Usar Playnite al pulsar Consola**, el instalador conecta el botón de Luma Hub al Playnite detectado. Reinicia Luma si ya estaba abierto. Esta opción se guarda solo para tu usuario y no cambia el inicio de sesión.

## Servicios y privacidad

Los teléfonos vinculados acceden a Mando con el permiso de control de entrada y a Apariencia con el de automatizaciones. Desde **Conectar móvil** puedes revisar los permisos. No hace falta volver a vincular un teléfono autorizado. El visor de Páginas utiliza una sesión temporal y requiere el navegador integrado de Playnite 10.67. Consulta la [guía del visor](../integrations/playnite/Guia-Playnite.md#páginas-y-visor-con-mando).

- [Steam Friends Fullscreen](https://github.com/Mike-Aniki/Steam_Friends_Fullscreen) y [SuccessStory](https://github.com/Lacro59/playnite-successstory-plugin) se pueden descargar directamente con este asistente. Si Playnite aún no ha creado su perfil, abre primero sus dos modos, ciérralo y ejecuta el instalador de Luma de nuevo con esa opción. Luma conserva los complementos existentes y sus ajustes. Sigue la [guía de servicios](../integrations/playnite/README.md#servicios-del-centro-del-juego). Los inicios de sesión y las autorizaciones corresponden a cada persona.
- El ZIP ofrece el widget de prueba en sistemas de desarrollo compatibles y conserva el registro anterior. La variante en línea se compila con la opción -OnlineWidget. Los componentes de Microsoft se obtienen desde NuGet cuando se elige este módulo. La distribución general de un widget firmado sigue pendiente.
- El área de empaquetado recibe únicamente los 38 recursos del inventario verificado, el propio inventario, el script de aplicación, la guía y la licencia de Playnite. Las bibliotecas personales, las credenciales y los registros del equipo de compilación quedan fuera.
- Para volver al aspecto anterior, cambia el tema desde la configuración de Playnite y desactiva el complemento de Luma desde Complementos. Al quitar Luma Hub se conservan los datos, el perfil y las extensiones ya aplicadas en Playnite.

El instalador almacena la pista de fondo en formato diferencial reversible para reducir la descarga. El despliegue restaura el WAV en una ubicación temporal y comprueba su SHA-256 antes de copiarlo. La prueba de empaquetado también introduce un error en una copia aislada y verifica que se rechace.

## Compilación para distribución

Añade el parámetro `-SplitMedia` a `scripts/setup.ps1` para distribuir el instalador en volúmenes nativos de Inno Setup de hasta 11 MB. Sin ese parámetro se genera un solo ejecutable.

En un equipo de compilación preparado para [Luma Hub](../README.md) y [la integración](../integrations/playnite/README.md), usa PowerShell 7.5 desde la raíz del repositorio. Instala antes Playnite 10.67, Node.js, las herramientas de .NET Framework e Inno Setup 6 con traducción al español. El equipo receptor solo necesita las dependencias de uso.

```powershell
$root = (Get-Location).Path
& "$root\integrations\playnite\build.ps1"
& "$root\integrations\playnite\test.ps1"
& "$root\tests\playnite-package.ps1"
& "$root\scripts\setup.ps1" -WithPlaynite -OnlineWidget -Compiler 'ISCC.exe'
```

Para incluir el paquete firmado del widget, sustituye -OnlineWidget por `-WidgetMsix` con la ruta de ese archivo a la última orden. El resultado se guarda en `build\Luma-Bundle-130.exe` y se devuelve su SHA-256. Comprueba la firma de distribución y ensaya una instalación en un equipo limpio antes de publicar el ejecutable. Si ejecutas `setup.ps1` sin `-WithPlaynite`, el empaquetado básico funciona sin el SDK ni los recursos de Playnite.

## Integridad de la descarga opcional

El binario externo se obtiene desde la [versión 10.67 del autor](https://github.com/JosefNemec/Playnite/releases/tag/10.67). El instalador compara su huella con la del [registro de publicación de GitHub](https://api.github.com/repos/JosefNemec/Playnite/releases/tags/10.67) al descargar y otra vez antes de abrir el asistente. En modo silencioso se omite la descarga. Si la carpeta de Playnite ya existe, Luma conserva su contenido y deja al usuario la actualización o reparación del programa.

| Archivo | SHA-256 fijado |
| --- | --- |
| `Playnite1067.exe` | `1d48626e8912c8dd8e63c7bacb4a8b5843311b1999a7fdab18b92750d1137289` |
