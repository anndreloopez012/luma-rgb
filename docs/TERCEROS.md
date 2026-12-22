# Componentes de terceros · Luma 15.2 RC para Windows x64

El instalador de prueba separa los archivos que entrega Luma de las descargas que el usuario selecciona. Los módulos opcionales se eligen durante la instalación. Si actualizas, revisa las opciones que se hayan conservado. En el PC, abre la carpeta **Licencias** de Luma para consultar los avisos. Las licencias del puente de mandos también se conservan junto a sus DLL en **Controller**. Cada licencia se aplica al componente indicado.

El Centro de juegos usa datos locales y las miniaturas que proporciona Windows. Las nuevas funciones de recuperación, modo noche y colecciones utilizan las dependencias existentes. La edición de prueba con widget en línea incluye el panel de Luma y descarga las dependencias verificadas de Microsoft si hacen falta. Solo se ofrece en equipos de desarrollo compatibles. Consulta [los avisos del widget](../installer/Avisos-Widget.txt) y [las condiciones de distribución](https://learn.microsoft.com/en-us/xbox/game-bar/guide/distribution).

## Qué se instala

| Opción | Incluido en el instalador | Qué obtiene el PC por separado |
| --- | --- | --- |
| Escritorio y Hub | Luma, sus bibliotecas de escritorio y los recursos de la web móvil | Sin descargas de tiendas para usar el Hub |
| Iluminación | Integración local y licencia de OpenRGB | OpenRGB 1.1 desde Codeberg si se selecciona y falta el motor verificado |
| Mando | Puente de Luma, SDL, ViGEmClient y asistente de filtro | La emulación necesita un bus compatible. El asistente puede descargar ViGEmBus 1.22.0 si falta y se autoriza expresamente |
| Evitar doble entrada | Instalador oficial de HidHide x64, sin modificar | Se solicita elevación si se elige la opción y falta el controlador. Puede requerir reiniciar Windows |
| Xbox Game Bar | El widget de desarrollo queda fuera del instalador público | Se mantiene el código del widget para desarrollo. La distribución pública y la ficha de Microsoft Store siguen pendientes. |
| Encendido desde el teléfono | [Luma Hub móvil](../companions/wake/README.md) y [Luma Relay](../companions/relay/README.md) · código de Luma bajo MIT | La app Android incluye jsQR 1.4.0 con su [licencia Apache-2.0](../companions/wake/android/app/src/main/assets/jsQR-license.txt). Node.js y [Home Assistant](https://www.home-assistant.io/integrations/wake_on_lan/) son opciones externas independientes. |
| Playnite, en la edición con Deck | Tema y complemento de Luma | Playnite desde su publicación oficial si hace falta. Son opcionales Legendary, Steam Friends Fullscreen y SuccessStory |
| Transmisión | Gestores de catálogo y enlace de Luma | Sunshine en el escritorio y Moonlight Qt en la portátil, si hacen falta. El usuario vincula ambos equipos. |
| Emulación | Gestor, ajustes de cada motor y sonda SDL de Luma | Motores seleccionados desde sus proyectos. Cada persona aporta los juegos y archivos de sistema que tenga derecho a utilizar. |

**Si falta la iluminación**, selecciona OpenRGB en el instalador con conexión a Internet. La opción es voluntaria. El asistente comprueba la huella SHA-256 del ZIP oficial al descargarlo y contrasta los 22 archivos del motor con el [inventario de OpenRGB 1.1](../installer/OpenRGB120.txt). Puedes [revisar el verificador](../installer/Rgb120.ps1). Si falla la descarga, reintenta o continúa sin ese módulo. Las huellas sirven para comprobar la integridad de la versión prevista. La autorización para redistribuir los componentes exige una revisión independiente.

El asistente también comprueba [los requisitos de Windows](../installer/Readiness120.iss), incluidos .NET Framework 4.8 y Windows PowerShell 5.1 x64. Si falta el entorno de ejecución, puede abrir bajo confirmación la [descarga de Microsoft](https://dotnet.microsoft.com/es-es/download/dotnet-framework/net48). La biblioteca compartida para transmisión utiliza la integración de Playnite. Revisa [la guía de transmisión](STREAM-110.md) antes de vincular otro equipo.

Las selecciones de instalación y sus verificaciones se pueden consultar en [Luma.iss](https://github.com/anndreloopez012/luma-rgb/blob/main/installer/Luma.iss) y [Deps65.ps1](https://github.com/anndreloopez012/luma-rgb/blob/main/installer/Deps65.ps1). Para reproducir una entrega hay que usar la revisión que generó ese instalador.

## Archivos que distribuye Luma

| Componente y versión | Autoría y procedencia | Licencia y condiciones principales |
| --- | --- | --- |
| Fuse.js 7.1.0 | Kirollos «Kiro» Risk · [fuente de npm](https://github.com/krisk/Fuse/tree/8119c18862f7df585688b1320ff307eb19f8ff89) | [Apache-2.0](https://github.com/krisk/Fuse/blob/8119c18862f7df585688b1320ff307eb19f8ff89/LICENSE). Conservar atribución y `fuse-license.txt`. |
| HidHide 1.5.230 x64 | Eric Korff de Gidts y Benjamin Höglinger-Stelzer · [código v1.5.230.0](https://github.com/nefarius/HidHide/tree/v1.5.230.0) · [publicación](https://github.com/nefarius/HidHide/releases/tag/v1.5.230.0) | [MIT](https://github.com/nefarius/HidHide/blob/v1.5.230.0/LICENSE) · [copia local](licencias/HidHide-1.5.230.0-MIT.txt). Conservar los dos avisos de autoría, los permisos y la exención de garantías. |
| jsQR 1.4.0 | Cosmo Wolfe y colaboradores · [fuente de npm](https://github.com/cozmo/jsQR/tree/49a9633931fb8030ac2fc9cecc121d6e5a19f9a3) | [Apache-2.0](https://github.com/cozmo/jsQR/blob/49a9633931fb8030ac2fc9cecc121d6e5a19f9a3/LICENSE). Conservar `jsQR-license.txt` y los avisos del paquete. |
| NAudio 1.10.0 | Mark Heath y colaboradores · [código](https://github.com/naudio/NAudio/tree/v1.10.0) | [Microsoft Public License](https://github.com/naudio/NAudio/blob/v1.10.0/license.txt). Mantener avisos de autoría, patentes, marcas y atribución. Distribuir el código fuente de NAudio bajo Ms-PL y sus binarios bajo términos compatibles con ella. |
| Playnite 10.67, tema base adaptado | Josef Nemec · [código](https://github.com/JosefNemec/Playnite/tree/10.67) | [MIT](https://github.com/JosefNemec/Playnite/blob/10.67/LICENSE.md). Incluir `Playnite-license.txt` con la adaptación del tema predeterminado, también al compartir el complemento por separado. |
| QRCoder 1.6.0 | Raffael Herrmann · [código de NuGet](https://github.com/codebude/QRCoder/tree/bd980577640c47f8bb881cf24c8443415a579d36) | [MIT](https://github.com/codebude/QRCoder/blob/bd980577640c47f8bb881cf24c8443415a579d36/LICENSE.txt). Conservar `QRCoder-license.txt`. |
| SDL 3.4.22 x64 | Sam Lantinga y colaboradores · [código](https://github.com/libsdl-org/SDL/tree/release-3.4.22) · [publicación](https://github.com/libsdl-org/SDL/releases/tag/release-3.4.22) | [Zlib](https://github.com/libsdl-org/SDL/blob/release-3.4.22/LICENSE.txt). Identificar cualquier código modificado y conservar el aviso en las fuentes. Luma incluye `Controller/LICENSE.txt`. |
| SharpDX, SharpDX.DXGI y SharpDX.Direct3D11 4.2.0 | Alexandre Mutel · [código de NuGet](https://github.com/sharpdx/SharpDX/tree/8e5df9f17b1d328c595a9df5851dbb2537b55621) | [MIT](https://github.com/sharpdx/SharpDX/blob/8e5df9f17b1d328c595a9df5851dbb2537b55621/License.txt). Conservar `SharpDX-license.txt`. |
| ViGEmClient.dll 1.21.233.0 x64 | Benjamin Höglinger-Stelzer · Metadatos de la DLL © 2017–2020 Nefarius Software Solutions e.U. · [paquete 1.21.256](https://www.nuget.org/packages/Nefarius.ViGEm.Client/1.21.256) · [proyecto del paquete](https://github.com/nefarius/ViGEm.NET/tree/v1.21.256) · [cliente nativo archivado](https://github.com/nefarius/ViGEmClient/tree/b66d02d57e32cc8595369c53418b843e958649b4) | [MIT del cliente](https://github.com/nefarius/ViGEmClient/blob/b66d02d57e32cc8595369c53418b843e958649b4/LICENSE) · [MIT del paquete](https://github.com/nefarius/ViGEm.NET/blob/v1.21.256/LICENSE). Conservar `Controller/ViGEmClient-LICENSE.txt`. Se extrae únicamente la biblioteca nativa del paquete. |

En las obras MIT se conserva el texto íntegro de la licencia, incluida la autoría. En las obras Apache-2.0 hay que indicar los archivos modificados y mantener los avisos de atribución aplicables, incluido `NOTICE` cuando exista. Los archivos npm usados para Fuse.js y jsQR incluyen `LICENSE`.

HidHide es compartido por otras aplicaciones. La [guía del proyecto](https://github.com/nefarius/HidHide/blob/v1.5.230.0/README.md) recomienda ampliar la configuración existente y respetar las demás entradas. El instalador de Luma conserva el ejecutable firmado de Nefarius, comprueba su huella y firma y evita reiniciar el PC por su cuenta. Desinstalar Luma conserva el controlador compartido.

## Descargas opcionales de la instalación completa

El asistente obtiene paquetes desde los proyectos originales y conserva las instalaciones existentes. El [inventario de complementos](../installer/PlayniteAddons.ps1) fija la versión, el tamaño y la huella de cada archivo. Las tiendas, sus nombres y sus servicios pertenecen a sus respectivos titulares.

- [Playnite](https://playnite.link/addons.html) de Josef Nemec y colaboradores. Incluye como opciones los importadores Steam 2.52, Epic 2.35, GOG 2.26 y Xbox 2.17, junto con IGDB 2.15 y Universal Steam Metadata 2.26. Se descargan del catálogo. El usuario elige las prioridades de metadatos.
- [Controller Manager 1.0.43](https://github.com/Naerian/playnite-nx-session-controller-manager/releases/tag/v1.0.43) de Naerian. Las preferencias previas se conservan.
- [Steam Friends Fullscreen 2.0](https://github.com/Mike-Aniki/Steam_Friends_Fullscreen/releases/tag/v2.0) de Mike-Aniki y [SuccessStory 3.7.1](https://github.com/Lacro59/playnite-successstory-plugin/releases/tag/v3.7.1) de Lacro59. Sus funciones privadas se vinculan individualmente.
- El controlador de [Nintendo virtual](../installer/Nintendo122.ps1) y su servidor se obtienen solo a petición del usuario. El instalador oficial de [USBip](https://github.com/vadimgrn/usbip-win2) reinicia los concentradores USB. Su asistente exige confirmación separada.

## Widget y bibliotecas de Microsoft

El widget 6.7 es una prueba opcional. El asistente en línea entrega los recursos propios y obtiene las dependencias de Microsoft desde NuGet tras la selección del usuario en sistemas compatibles. Se comprueban identificadores y SHA-256. Los avisos originales quedan en GameBar\Web-6.7\Runtime\Licencias. La distribución general de un paquete firmado sigue pendiente.

| Paquete de Microsoft Corporation | Referencia y versión | Documentos que acompañan al widget |
| --- | --- | --- |
| Microsoft.Gaming.XboxGameBar | [7.3.2511061](https://www.nuget.org/packages/Microsoft.Gaming.XboxGameBar/7.3.2511061) · [términos del SDK](https://www.nuget.org/packages/Microsoft.Gaming.XboxGameBar/7.3.2511061/License) | `GameBar-SDK.txt`, en particular el apartado 2 |
| runtime.win10-x64.Microsoft.NETCore.UniversalWindowsPlatform | [6.2.15](https://www.nuget.org/packages/runtime.win10-x64.Microsoft.NETCore.UniversalWindowsPlatform/6.2.15) · [términos UWP](https://github.com/microsoft/dotnet/blob/master/releases/UWP/LICENSE.TXT) | `Widget-Libs.txt` y `Widget-Libs-ThirdParty.txt` |
| runtime.win10-x64.Microsoft.Net.UWPCoreRuntimeSdk | [2.2.14](https://www.nuget.org/packages/runtime.win10-x64.Microsoft.Net.UWPCoreRuntimeSdk/2.2.14) · [términos UWP](https://github.com/microsoft/dotnet/blob/master/releases/UWP/LICENSE.TXT) | `Widget-Runtime.txt` y `Widget-Runtime-ThirdParty.txt`. Incluye el lanzador UWP y el paquete Microsoft.NET.CoreRuntime.2.2 |

### Lectura de los avisos y publicación del widget

En las compilaciones de desarrollo que incluyan el widget, revisa la licencia MIT de Luma y los textos originales del SDK y UWP antes de aceptar. Tras instalar esa compilación, abre **Licencias** y consulta los cinco archivos de la tabla anterior. Los textos originales de Microsoft rigen el uso de estos componentes. La licencia MIT de Luma cubre el código propio.

- **SDK de Game Bar.** El [apartado 2.a](https://www.nuget.org/packages/Microsoft.Gaming.XboxGameBar/7.3.2511061/License) delimita el código redistribuible. En el paquete NuGet, `build/native/Microsoft.Gaming.XboxGameBar.targets` identifica archivos de despliegue. Antes de publicar, contrasta el contenido del MSIX con los archivos autorizados y con la [guía de integración](https://learn.microsoft.com/en-us/xbox/game-bar/guide/proj-reference). El apartado **2.b.ii** exige que los distribuidores y usuarios finales externos acepten términos que protejan al menos en igual medida el código redistribuible y a Microsoft.
- **Bibliotecas y entorno UWP.** Los dos paquetes de la tabla incluyen el mismo [texto de licencia](https://github.com/microsoft/dotnet/blob/master/releases/UWP/LICENSE.TXT). Su apartado **3.a** describe el código objeto redistribuible. El segundo punto de **3.b** exige que los distribuidores y usuarios finales externos acepten términos de protección al menos equivalente para ese código.
- **Otras comprobaciones.** Revisa los apartados 2.b y 2.c del SDK y 3.b y 3.c de UWP sobre funcionalidad propia, indemnización, marcas y restricciones de distribución. Ambos textos tratan los datos en su apartado 4. Conserva los avisos pertinentes y consulta la [declaración de privacidad de Microsoft](https://privacy.microsoft.com/es-es/privacystatement).

Antes de compartir el widget, incluso dentro de un instalador, verifica qué condiciones corresponden al canal elegido y cómo se recoge su aceptación. Esta guía resume las referencias para su revisión. La firma digital permite comprobar la procedencia del paquete.

## Descargas y requisitos externos

| Componente | Proveedor, código y licencia | Alcance |
| --- | --- | --- |
| Legendary 0.21.1 x64 | Rodney y colaboradores · [publicación](https://github.com/legendary-gl/legendary/releases/tag/0.21.1) · [código y declaración GPL-3.0-or-later](https://github.com/legendary-gl/legendary/blob/0.21.1/pyproject.toml) · [licencia](https://github.com/legendary-gl/legendary/blob/0.21.1/LICENSE) · [copia local](licencias/Legendary-0.21.1-GPL-3.txt) | Aplicación independiente para Epic. El usuario conserva el control de su autenticación. Si se redistribuye el ejecutable habrá que facilitar el código fuente correspondiente según el apartado 6 y revisar las dependencias del ejecutable. |
| OpenRGB 1.1, Windows x64, 8e16de2 | Proyecto OpenRGB · [publicación](https://codeberg.org/OpenRGB/OpenRGB/releases/tag/release_1.1) · [fuentes](https://codeberg.org/OpenRGB/OpenRGB/archive/release_1.1.tar.gz) · [GNU GPL v2](https://codeberg.org/OpenRGB/OpenRGB/src/tag/release_1.1/LICENSE) · [copia local](licencias/OpenRGB-1.1-GPL-2.txt) | Motor independiente que Luma usa localmente. Para ofrecer una copia del binario hay que conservar los avisos y entregar el código fuente correspondiente completo o cumplir otra vía del apartado 3. |
| Playnite 10.67 | Josef Nemec · [instalador oficial](https://github.com/JosefNemec/Playnite/releases/tag/10.67) · [MIT](https://github.com/JosefNemec/Playnite/blob/10.67/LICENSE.md) | El complemento utiliza las bibliotecas de la instalación de Playnite, entre ellas su SDK, CefSharp y Newtonsoft.Json. Los complementos de tienda y cuentas se gestionan desde Playnite. |
| Steam Friends Fullscreen 2.0 | Mike-Aniki · [versión oficial](https://github.com/Mike-Aniki/Steam_Friends_Fullscreen/releases/tag/v2.0) · [proyecto original](https://github.com/Mike-Aniki/Steam_Friends_Fullscreen/tree/v2.0) | Descarga opcional del autor. Consulta sus condiciones antes de reutilizar o distribuir su código. No se incluye una copia de sus binarios en Luma. |
| SuccessStory 3.7.1 | Lacro59 · [versión oficial](https://github.com/Lacro59/playnite-successstory-plugin/releases/tag/v3.7.1) · [MIT](https://github.com/Lacro59/playnite-successstory-plugin/blob/v3.7.1/LICENSE) | Descarga opcional directa para consultar los logros. Los dos complementos se ejecutan en Playnite. [Versiones y sumas de comprobación](https://github.com/anndreloopez012/luma-rgb/blob/main/installer/PlayniteAddons.ps1). |
| ViGEmBus 1.22.0 | Nefarius Software Solutions e.U. · [código](https://github.com/nefarius/ViGEmBus/tree/v1.22.0) · [BSD-3-Clause](https://github.com/nefarius/ViGEmBus/blob/v1.22.0/LICENSE) · [copia local](licencias/ViGEmBus-1.22.0-BSD-3-Clause.txt) | Controlador independiente de ViGEmClient. La casilla de descarga está desmarcada. Solo se ofrece si falta el servicio en el equipo. [Instalador oficial](https://github.com/nefarius/ViGEmBus/releases/tag/v1.22.0). El proyecto ha [finalizado su mantenimiento](https://docs.nefarius.at/projects/ViGEm/End-of-Life/). Si se redistribuye, conservar avisos, condiciones y descargo de responsabilidad, sin atribuir respaldo comercial a sus autores. |

### Qué revisar antes de crear una versión sin conexión

El ZIP de OpenRGB 1.1 incluye bibliotecas adicionales. El archivo de fuentes de OpenRGB contiene algunos archivos ya compilados. Para distribuir una copia propia del motor se deben identificar los orígenes de cada binario, las fuentes correspondientes y todos los avisos aplicables. Los siguientes enlaces sirven para comprobarlos.

- **Qt 6.8.3**. The Qt Company y colaboradores. [Fuentes oficiales](https://download.qt.io/archive/qt/6.8/6.8.3/single/) y [condiciones de distribución](https://www.qt.io/development/open-source-lgpl-obligations). Si se usa LGPLv3, conservar [LGPLv3](licencias/Qt-6.8.3-LGPL-3.txt) y [GPLv3](licencias/Qt-6.8.3-GPL-3.txt), ofrecer las fuentes correspondientes, permitir sustituir las bibliotecas y revisar las licencias de plugins y dependencias.
- **libusb 1.0.27**. [Proyecto libusb](https://github.com/libusb/libusb/tree/v1.0.27) y [LGPL 2.1](licencias/libusb-1.0.27-LGPL-2.1.txt). Verificar las fuentes de la DLL y conservar los avisos.
- **hidapi-hotplug 0.15.0**. El encabezado de OpenRGB remite a [HIDAPI](https://github.com/libusb/hidapi/tree/hidapi-0.15.0), de Alan Ott y colaboradores. Se aporta la [opción BSD del proyecto base](licencias/HIDAPI-0.15.0-BSD.txt). Falta acreditar la revisión exacta de la variante hotplug.
- **PawnIOLib y seis módulos**. El encabezado incluido declara LGPL-2.1-or-later. Verificar el origen exacto de la [biblioteca](https://github.com/namazso/PawnIO/tree/9d52965895588b0ffa3703b72eec75ba19f4ccc0/PawnIOLib) y de los [módulos](https://github.com/namazso/PawnIO.Modules/tree/b232c3aa73273dd5c5674a31719f309569a6ff15) antes de compartir esos archivos. El controlador PawnIO se distribuye por separado.
- **dxcompiler.dll y dxil.dll**. La distribución analizada los identifica como componentes de Microsoft 10.0.19041.5609. Antes de alojarlos hay que comprobar sus derechos de redistribución para esa compilación.

## Comprobaciones de publicación

1. Contrastar versiones y huellas con `scripts/desktop-packages.json`, `scripts/packages.json`, `scripts/controller.ps1`, `scripts/build.ps1` y `installer/Deps65.ps1`. Conservar el registro de versiones de la entrega.
2. Comprobar en una instalación limpia los avisos, la exclusión del widget de desarrollo, la selección de componentes y la recuperación ante una descarga no disponible. Excluir la caché, herramientas de desarrollo, claves, sesiones, imágenes de juegos y configuraciones personales. El proceso de firma contempla auxiliares propios. La candidata se ofrece sin certificado de editor de Luma. Revisa la [guía de firma](FIRMA-80.md) y el [script de preparación](../scripts/Sign-Luma80.ps1).
3. Mantener los avisos del motor de [Inno Setup](https://jrsoftware.org/files/is/license.txt), de Jordan Russell y Martijn Laan. Los paquetes de compilación [Roslyn 4.8.0](https://www.nuget.org/packages/Microsoft.Net.Compilers.Toolset/4.8.0), [Windows SDK Contracts 10.0.26100.3916](https://www.nuget.org/packages/Microsoft.Windows.SDK.Contracts/10.0.26100.3916) y [UWP 6.2.15](https://www.nuget.org/packages/Microsoft.NETCore.UniversalWindowsPlatform/6.2.15) se usan para compilar.
4. Revisar las condiciones de cada versión antes de cambiar un origen, incluir un nuevo binario o crear un espejo de descargas. Los avisos de terceros son independientes de la licencia MIT del código propio de Luma.

## Proveedores opcionales para Switch 2 Pro

El cliente de Luma puede conectarse a [VIIPER 0.10.0](https://github.com/Alia5/VIIPER/tree/v0.10.0) de Peter Repukat y colaboradores por la interfaz local con [usbip-win2 0.9.8.1](https://github.com/vadimgrn/usbip-win2/tree/v.0.9.8.1) de Vadym Hrynchyshyn y colaboradores. Son proyectos independientes con sus propias licencias. No se redistribuyen los binarios, controladores ni herramientas de Microsoft en este paquete. [Requisitos y pruebas](MANDO-81.md).


## Módulos de escritorio y consola portátil

El instalador incluye los gestores de Luma. Los motores provienen de sus proyectos originales bajo sus propias licencias y se descargan al seleccionar un módulo. La licencia MIT de Luma cubre solo el código propio. Revisa las condiciones de cada proyecto antes de redistribuir otros binarios.

- [Moonlight Qt, Sunshine y clientes compatibles](STREAM-110.md). El equipo puede conservar un servidor existente compatible.
- [Catálogo de emuladores y créditos por plataforma](EMULADORES-110.md). Incluye referencias a RetroArch, Libretro, Mupen64Plus-Next, melonDS DS, Azahar, Dolphin, Eden, Snes9x, Gambatte, mGBA, Beetle PSX, PCSX2, RPCS3, shadPS4, FinalBurn Neo y Genesis Plus GX.
- Las carpetas de juegos, las claves privadas, el firmware, las partidas y las cuentas de cada jugador permanecen fuera de los paquetes y del repositorio.

## Carátulas de emulación

Gracias a [GameTDB](https://www.gametdb.com/Switch/Downloads), [Libretro Thumbnails](https://github.com/libretro-thumbnails/libretro-thumbnails) y [libretro-database](https://github.com/libretro/libretro-database). El equipo consulta estos catálogos en línea. Ninguna carátula ni catálogo de terceros se incluye en el instalador o la licencia MIT. [Cobertura, privacidad y funcionamiento](LIBRETRO-111.md).

## Entrada para emuladores

La sonda de Luma incluye [SDL 2.32.10](https://github.com/libsdl-org/SDL/releases/tag/release-2.32.10) y [SDL 3.4.22](https://github.com/libsdl-org/SDL/releases/tag/release-3.4.22), bajo licencia zlib. Se distribuyen los binarios originales y avisos en Modules/EmuPads. [Perfiles y límites](MANDOS-112.md).

## Referencias de audio y servicios de la biblioteca

RivaTuner Statistics Server (RTSS), de Alexey Nicolaychuk (Unwinder), es una aplicación externa opcional. El instalador de Luma no incluye su ejecutable. Los usuarios conservan la instalación y los ajustes de su proveedor.

- **Ecualización.** El cálculo de los filtros de pico usa las fórmulas de Robert Bristow-Johnson recogidas en [Audio EQ Cookbook](https://www.w3.org/TR/2021/NOTE-audio-eq-cookbook-20210608/), nota del W3C editada por Raymond Toy. Luma implementa el procesamiento de las copias en su propio código.
- **Reproducción en Windows.** Luma usa NAudio y las interfaces de Microsoft para [captura de la mezcla de reproducción](https://learn.microsoft.com/en-us/windows/win32/coreaudio/loopback-recording) y [consulta de latencia](https://learn.microsoft.com/en-us/windows/win32/api/audioclient/nf-audioclient-iaudioclient-getstreamlatency). La versión y el aviso de NAudio se detallan en el inventario de archivos distribuidos.
- **Biblioteca y tiendas.** Las fichas y ofertas de Luma Deck pueden consultar servicios de Steam, GOG, Epic Games y Microsoft Store o enlazar a sus páginas originales. Las imágenes, reseñas, promociones y marcas siguen sujetas a las condiciones de sus titulares. [Consultas de las fichas](https://github.com/anndreloopez012/luma-rgb/blob/main/integrations/playnite/StoreData.cs) · [Ofertas](https://github.com/anndreloopez012/luma-rgb/blob/main/integrations/playnite/Deals.cs).
- **Regalos, paquetes y comunicación.** La sección [Páginas](https://github.com/anndreloopez012/luma-rgb/blob/main/integrations/playnite/Pages62.cs) enlaza, entre otros, a GamerPower, Humble Bundle, Fanatical, itch.io y [Amazon Luna](https://luna.amazon.com/claims/home). Los atajos de voz se apoyan en el cliente de Discord y la presencia opcional usa Playnite. [Arte, sonido y privacidad](https://github.com/anndreloopez012/luma-rgb/blob/main/integrations/playnite/README.md#arte-sonido-y-privacidad).
- **Reproducción externa.** El [acceso de Spotify en el Deck](https://github.com/anndreloopez012/luma-rgb/blob/main/src/Desktop/Library.cs) usa el cliente registrado en Windows o el [reproductor web de Spotify](https://open.spotify.com/). Luma no distribuye ese cliente ni su catálogo musical.
