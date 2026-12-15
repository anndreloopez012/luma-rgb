# Idioma de los emuladores

En **Emuladores → Mis consolas**, elige una plataforma en la columna izquierda. La tarjeta **Idioma** aparece antes de **Mandos**. La marca ✓ indica la selección. Puedes elegir el idioma antes de instalar el motor o cambiarlo más adelante.

Las 14 consolas empiezan en **Español**. Cada una recuerda su propia selección. También hay inglés, francés y alemán. Switch, PS2 y PS4 añaden **Español latino**. El cambio se guarda al pulsar y se aplica al próximo inicio desde Luma o Playnite. Si ya hay un juego abierto, termina la sesión de forma normal antes de volver a probarlo.

## Qué cambia

La etiqueta de la tarjeta distingue entre el menú, la consola virtual y los juegos. El juego debe incluir la traducción. Una edición regional, una partida con el idioma guardado o los ajustes propios de un título pueden tener prioridad. La selección conserva la región, las carpetas de partidas, las asignaciones de mandos, la BIOS y el firmware.

| Plataforma | Alcance | Ajuste del motor |
| --- | --- | --- |
| Nintendo Switch | Menú de Eden y consola virtual. Ambos españoles comparten el menú en español. | `language_index` 5 o 14 y `Paths\language` en [Eden](https://git.eden-emu.dev/eden-emu/eden/src/tag/v0.2.1/src/common/settings_enums.h) |
| Nintendo DS | Menú de RetroArch e idioma de la consola cuando el firmware lo admite. | [melonDS DS](https://github.com/JesseTG/melonds-ds/blob/main/src/libretro/config/definitions/firmware.hpp) usa `melonds_firmware_language`. |
| Nintendo 3DS | Menú de RetroArch y sistema de la 3DS. | [Azahar](https://github.com/azahar-emu/azahar/blob/2127.1.1/src/citra_libretro/core_settings.cpp) usa `citra_language_value`. |
| Nintendo GameCube | Menú de RetroArch y sistema de GameCube según el disco. | [Dolphin](https://github.com/libretro/dolphin/blob/master/Source/Core/DolphinLibretro/Common/Options.cpp) usa `dolphin_language`. |
| Nintendo 64, Super Nintendo, Game Boy, Game Boy Advance, PlayStation, Arcade y Sega | Menú de RetroArch. En los juegos manda la edición, el selector interno o la BIOS. | `user_language` según [RetroArch](https://github.com/libretro/RetroArch/blob/v1.22.2/configuration.c) y los [códigos de Libretro](https://github.com/libretro/RetroArch/blob/v1.22.2/libretro-common/include/libretro.h). Todos los motores RetroArch usan este ajuste. |
| PlayStation 2 | Menú de PCSX2 tras completar su asistente inicial y abrirlo otra vez desde Luma. El juego depende de la BIOS o del disco. | [PCSX2](https://github.com/PCSX2/pcsx2/blob/v2.8.2/pcsx2-qt/Translations.cpp) usa `UI / Language`. |
| PlayStation 3 | Consola virtual. La traducción del menú depende de los archivos de idioma presentes. Se respeta cualquier configuración externa indicada con `RPCS3_CONFIG_DIR`. | [RPCS3](https://github.com/RPCS3/rpcs3/blob/33afa21ffc9df88724b54fe610661dff569353ef/rpcs3/Emu/system_config.h) usa `System / Language` en el YAML estándar. [Traducciones de la interfaz](https://github.com/RPCS3/rpcs3/blob/33afa21ffc9df88724b54fe610661dff569353ef/rpcs3/rpcs3qt/gui_application.cpp). |
| PlayStation 4 | Consola virtual de shadPS4. | [shadPS4](https://github.com/shadps4-emu/shadPS4/blob/v.0.21.0/src/core/emulator_settings.h) usa `General.console_language`. |

## Comprobación

1. Selecciona **Nintendo Switch → Español**. Cambia de consola y vuelve. Debe seguir marcada la opción.
2. Con Eden cerrado, ábrelo desde **Abrir emulador**. Revisa el idioma del sistema. Comprueba un título multilingüe de tu biblioteca.
3. Elige **Español latino** y repite la prueba con un título que diferencie variantes. El menú puede verse igual en ambas.
4. Para volver al valor inicial, pulsa **Español** en la consola elegida.

## Mantenimiento

`installer/Emu110Language.ps1` forma parte del módulo que carga `Emu110Core.ps1`. Distribuye ambos archivos con el panel y el resto del módulo. Las preferencias de idioma son locales y solo contienen identificadores de consola y códigos de idioma en `EmuData/languages.json`. Los datos de usuario y los archivos del juego quedan fuera de la distribución.

Las pruebas usan perfiles desechables y archivos sintéticos. Verifican las 14 plataformas, el menú WPF, la separación de perfiles y la aplicación diferida con un emulador en ejecución. La comprobación de la traducción de cada título requiere su edición concreta.

```powershell
powershell.exe -NoProfile -STA -File tests\EmuLanguage113.ps1 -Review
pwsh.exe -NoProfile -STA -File tests\EmuLanguage113.ps1 -Review
```
