# Emuladores en Luma para Windows x64

Abre **Menú → Jugar → Emuladores** en Luma o usa el icono de la bandeja. Si marcas Emuladores al instalar, deja seleccionada **Configurar emuladores, idioma y carpetas** al terminar. En **Mis consolas** encontrarás [Idioma](IDIOMAS-113.md), con español como valor inicial. Los juegos, claves, actualizaciones, DLC, firmware y partidas los aporta cada persona desde sus propias carpetas.

Elige las consolas en el instalador o abre **Mis consolas** más adelante. La primera vez que elijas un núcleo Libretro se descargan RetroArch y el paquete común de núcleos. Se extrae solo el núcleo elegido. Según la selección, la descarga compartida ronda los 430 MB. **Ocultar en Playnite** conserva tus archivos y permite reactivar la consola. No desinstala el motor.

## Primera partida

1. Instala un motor y selecciona **Carpeta de juegos**. Usa una carpeta distinta por plataforma. Elige la carpeta de los juegos base y conserva el contenido adicional aparte.
2. Importa tu propia BIOS o tus claves si el motor las exige. Luma no proporciona juegos, claves ni firmware. Los archivos del sistema se guardan en la PC. No los publiques junto con tu biblioteca.
3. En **Unidad de partidas**, selecciona el destino antes de empezar. Si prefieres guardar en la PC, puedes conservar la opción local.
4. Abre el emulador para completar sus asistentes y pulsa **Actualizar biblioteca**. Luma busca [títulos y carátulas](LIBRETRO-111.md) en segundo plano. Playnite incorpora los cambios automáticamente.
5. Prueba una partida corta y vuelve a cargarla antes de trasladar los archivos. Cierra el emulador y expulsa la unidad de forma segura antes de desconectarla.

### Nintendo Switch

- Usa **Importar claves** para elegir tus archivos propios con nombre `prod.keys` y, si lo necesitas, `title.keys`. Luma evita sustituir una versión distinta.
- En **Firmware** selecciona una carpeta de archivos NCA ya extraídos. En una instalación nueva sin NAND registrada puedes precargar los archivos. Se compara la huella de cada copia. Abre Eden para comprobar la versión y la integridad del firmware. Con una NAND existente usa el instalador de Eden en **Herramientas**.
- La opción **Actualizaciones y DLC** añade el directorio de contenido externo a la configuración de Eden. Comprueba desde Eden si reconoce cada actualización. Si requiere instalación manual, usa su opción de instalar archivos en la NAND. Los paquetes de esa carpeta se excluyen del índice de juegos base.
- Eden usa un perfil portátil local en `EmuData\Engines\eden\user`. [Configuración de almacenamiento](https://git.eden-emu.dev/eden-emu/eden/src/tag/v0.2.1/src/frontend_common/config.cpp) · [Carpetas del sistema](https://git.eden-emu.dev/eden-emu/eden/src/tag/v0.2.1/src/core/file_sys/bis_factory.cpp) · [Instalador nativo de firmware](https://git.eden-emu.dev/eden-emu/eden/src/tag/v0.2.1/src/qt_common/util/content.cpp).

## Qué se instala

| Consola | Proyecto y créditos | Formatos o requisitos |
| --- | --- | --- |
| Nintendo 64 | [Mupen64Plus-Next](https://docs.libretro.com/library/mupen64plus/) | Z64, N64, V64 |
| Nintendo DS | [melonDS DS](https://docs.libretro.com/library/melonds_ds/) | NDS |
| Nintendo 3DS | [Azahar](https://github.com/azahar-emu/azahar/releases/tag/2127.1.1) | CCI, CXI y aplicaciones 3DSX compatibles sin cifrar |
| Nintendo GameCube | [Dolphin](https://docs.libretro.com/library/dolphin/) | GCM, ISO, RVZ, GCZ, CISO. Incluye los datos Sys de Libretro |
| Nintendo Switch | [Eden](https://eden-emu.dev/) | NSP, XCI, NRO. Requiere los archivos propios que admita el juego |
| Super Nintendo | [Snes9x](https://docs.libretro.com/library/snes9x/) | SFC, SMC, FIG |
| Game Boy y Color | [Gambatte](https://docs.libretro.com/library/gambatte/) | GB, GBC |
| Game Boy Advance | [mGBA](https://docs.libretro.com/library/mgba/) | GBA |
| PlayStation | [Beetle PSX](https://docs.libretro.com/library/beetle_psx/) | CUE, CHD, M3U, PBP. Requiere BIOS regional |
| PlayStation 2 | [PCSX2](https://github.com/PCSX2/pcsx2/releases/tag/v2.8.2) | ISO, CHD, CSO, GZ, BIN. Importa BIOS y completa el asistente |
| PlayStation 3 | [RPCS3](https://github.com/RPCS3/rpcs3) | Detecta USRDIR/EBOOT.BIN. El instalador nativo acepta un PUP oficial |
| PlayStation 4 | [shadPS4](https://github.com/shadps4-emu/shadPS4/releases/tag/v.0.21.0) | Experimental. Detecta eboot.bin dentro del juego ya extraído |
| Arcade | [FinalBurn Neo](https://docs.libretro.com/library/fbneo/) | ZIP o 7Z compatibles. Conserva los nombres de archivo |
| Sega | [Genesis Plus GX](https://docs.libretro.com/library/genesis_plus_gx/) | Master System, Game Gear, Mega Drive y Sega CD. El CD requiere BIOS |

[RetroArch y Libretro](https://www.retroarch.com/platforms.html) proporcionan el entorno para los núcleos de Nintendo clásicos, 3DS, GameCube, PS1, Arcade y Sega. Los demás motores son independientes. Los nombres y derechos pertenecen a sus titulares. Cada proyecto conserva su licencia, incluidas las condiciones de uso no comercial de algunos núcleos. La licencia MIT de Luma solo alcanza al código de Luma. Los archivos de terceros se descargan de sus respectivos proyectos al elegir componentes. El [catálogo de versiones y huellas SHA-256](https://github.com/anndreloopez012/luma-rgb/blob/main/installer/Emu110.lock.json) muestra las fuentes actuales. En la carpeta de instalación, `Modules\Emu110.lock.json` contiene las direcciones y huellas que usa tu versión para verificar las descargas.

La selección de esta edición incluye [RetroArch y su paquete de núcleos 1.22.2](https://buildbot.libretro.com/stable/1.22.2/windows/x86_64/), [Azahar 2127.1.1](https://github.com/azahar-emu/azahar/releases/tag/2127.1.1), [Eden 0.2.1](https://git.eden-emu.dev/eden-emu/eden/src/tag/v0.2.1), [PCSX2 2.8.2](https://github.com/PCSX2/pcsx2/releases/tag/v2.8.2), [RPCS3 0.0.44-20769](https://github.com/RPCS3/rpcs3-binaries-win/releases/tag/build-33afa21ffc9df88724b54fe610661dff569353ef) y [shadPS4 0.21.0](https://github.com/shadps4-emu/shadPS4/releases/tag/v.0.21.0). Los datos de sistema de Dolphin se identifican por su huella en el catálogo.

## Rendimiento y partidas

**Auto** considera núcleos físicos, RAM y modelo de GPU para estimar un nivel. Puedes seleccionar Básico, Medio o Avanzado. Es una aproximación inicial. Los motores que admiten escala ajustan la resolución y RetroArch configura salida, sincronización y guardado. En los sistemas exigentes o experimentales hay que revisar compatibilidad título por título. Guarda los ajustes específicos desde cada emulador.

La ruta por defecto es `%LOCALAPPDATA%\LumaPC\Modules\EmuData\Partidas\<id>`. Al elegir otra unidad se utiliza `<destino>\Partidas\<id>`. Cambiar de carpeta no migra partidas antiguas. El destino se comprueba en cada lanzamiento desde Luma. Si la unidad o el identificador no coinciden, el arranque se detiene. Los perfiles y las partidas ya existentes de otras instalaciones no se sustituyen.

- RetroArch configura directorios de partidas y estados. Algunos núcleos guardan además datos privados en sus directorios de sistema. Verifica especialmente las tarjetas virtuales de GameCube y el almacenamiento de 3DS antes de viajar con la unidad.
- Eden configura su directorio de partidas. Conserva la misma identidad de usuario emulado al cambiar de PC. Para PS2 se configuran tarjetas y estados. RPCS3 mueve la **ruta de todo su disco virtual** dev_hdd0 al destino, incluidos juegos instalados y actualizaciones. Prevé espacio suficiente. shadPS4 utiliza el directorio de usuario de su consola.
- No ejecutes simultáneamente dos emuladores que usen la misma carpeta de partidas. Si el juego usa varias cuentas, conserva los perfiles compatibles.

## Validación reproducible

### Historial local de partidas

En **Mis consolas → Juegos y sistema → Partidas** puedes activar una copia antes de jugar y al salir normalmente desde Luma. Cada copia abarca el directorio configurado para la consola, incluidos los demás juegos de esa consola. Es opcional en Switch, PS2 y los núcleos de RetroArch. No incluye los datos que esos núcleos guarden fuera del directorio. PS3 y PS4 comparten su almacenamiento con otros contenidos y quedan fuera.

**Guardar ahora** verifica una versión local en `Modules\EmuData\Historial` y reutiliza una idéntica. **Importar carpeta** admite un directorio de partidas independiente con el destino vacío. **Restaurar** verifica la huella, copia el estado actual y conserva el directorio desplazado junto a la carpeta activa. Las copias se conservan sin caducidad. Comprueba el espacio disponible. El límite es de 2 GiB y 5 000 archivos por versión. Con una carpeta grande, la comprobación añade tiempo al arranque. Mantén la unidad conectada y cierra los emuladores durante estas operaciones.

En Windows PowerShell 5.1 ejecuta `./tests/Emulators110.ps1 -Review`. Las pruebas usan material sintético en un directorio temporal y no ejecutan juegos. Para probar la extracción añade `-VerifiedArchiveFolder` con los paquetes locales del catálogo guardados por identificador y extensión original. La ejecución en PC y portátil reales, los archivos de sistema aportados por cada usuario y la compatibilidad de cada juego se comprueban por separado.

## Asignación de jugadores

Conecta los mandos antes de abrir un juego. En **Mandos** puedes activar la configuración automática por consola o mantener la configuración del emulador. [Perfiles, límites y recuperación](MANDOS-112.md).
