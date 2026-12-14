# Mandos por sesión · RetroArch y GameCube

Luma prepara los puertos al abrir un juego. El primer mando visible para SDL ocupa el puesto 1. Los siguientes ocupan del 2 al 4, en el mismo orden. Dos mandos del mismo modelo funcionan como jugadores distintos si tienen índices distintos. Si un índice se repite, se conserva la primera entrada.

| Grupo de mandos | Entrada de RetroArch | Asignación |
| --- | --- | --- |
| Todos tienen índice XInput | `xinput` | Índice XInput de Windows, entre 0 y 3 |
| Hay mandos sin XInput | `sdl2` para todo el grupo | Índice global en SDL2, entre 0 y 15 |
| Sin mandos válidos o sin un controlador común | Perfil normal de cada consola | Sin archivo temporal |

El perfil contempla Nintendo 64, DS, 3DS, GameCube, Super Nintendo, Game Boy, Game Boy Advance, PlayStation, arcade y Sega. Se aplica al núcleo de Dolphin incluido en RetroArch. Los perfiles de Dolphin independiente quedan fuera de este módulo.

## Durante el juego

- En **GameCube**, A, B, X e Y en la salida Xbox se asignan por letra. RB corresponde a Z. LT y RT corresponden a L y R. Al pulsar las palancas izquierda y derecha se activan las medias pulsaciones de L y R que requieren algunos juegos. Se conservan la palanca principal y la palanca C. Consulta los [controles del núcleo de Dolphin](https://docs.libretro.com/library/dolphin/#joypad).
- En **los demás núcleos** se sigue la disposición de [RetroPad](https://docs.libretro.com/guides/input-and-controls/). Por ejemplo, el botón inferior de Xbox equivale a B de Super Nintendo. La palanca izquierda también permite usar la cruceta en juegos digitales. N64, 3DS y GameCube conservan su control analógico sin esa conversión.
- La cantidad de jugadores, las funciones táctiles y la vibración dependen del juego, el núcleo, el mando y su controlador. Estos perfiles no simulan una segunda consola ni activan accesorios multijugador. Los ajustes específicos del juego o núcleo pueden modificar las asignaciones.
- Si Windows cambia los índices al desconectar o sustituir un mando, vuelve a abrir el juego para recalcular los puertos. Sin un puente o filtro que separe entradas físicas y virtuales, dos dispositivos con índices diferentes podrían representar el mismo mando.

## Integración

El lanzador enumera una sola vez los mandos activos tras el cambio de modo. Entrega objetos de tipo SDL2 GameController con `xinput` (o -1) e `index` global. La posición entre mandos idénticos, el nombre y el GUID no sustituyen a ese índice. Para Switch, el proceso hijo de RetroArch debe usar `SDL_GAMECONTROLLER_USE_BUTTON_LABELS=0` y recibir las [posiciones estándar de SDL2](https://wiki.libsdl.org/SDL2/SDL_HINT_GAMECONTROLLER_USE_BUTTON_LABELS). Los mandos sin reconocimiento como GameController requieren un perfil SDL2 antes de incluirlos.

`New-LumaRetroPadSession112 -SystemId $id -Devices $pads -BaseConfig $cfg` devuelve una copia temporal del perfil, junto al archivo base. El lanzador pasa esa ruta en [`--appendconfig`](https://docs.libretro.com/guides/cli-intro/) o usa el perfil base si recibe un resultado vacío. Los controles explícitos y la desactivación del guardado automático se aplican solo a la sesión. Se mantiene el resto de los ajustes, incluidas las rutas de guardado.

Tras esperar la salida del emulador, el lanzador debe ejecutar `Remove-LumaRetroPadSession112 -Path $temp` en `finally`, dentro de la misma sesión de PowerShell. Solo se eliminan rutas temporales generadas por ese proceso. Si Windows interrumpe el proceso a la fuerza, puede quedar un archivo `luma-pad112-*.cfg` sin uso.

## Verificación

Ejecuta `powershell.exe -NoProfile -File tests\EmuRetroPads112.ps1` en la raíz del repositorio. Las pruebas usan índices simulados para los diez sistemas, comprueban sesiones superpuestas y verifican que el perfil base conserve su huella. Para validar hardware hacen falta pulsaciones reales en cada puerto y un juego compatible.

Las asignaciones se basan en los controladores [XInput](https://github.com/libretro/RetroArch/blob/v1.22.2/input/drivers_joypad/xinput_joypad.c) y [SDL2](https://github.com/libretro/RetroArch/blob/v1.22.2/input/drivers_joypad/sdl_joypad.c) de RetroArch 1.22.2, los [botones](https://wiki.libsdl.org/SDL2/SDL_GameControllerButton) y [ejes](https://wiki.libsdl.org/SDL2/SDL_GameControllerAxis) de SDL2 y la [entrada de Dolphin Libretro](https://github.com/libretro/dolphin/blob/master/Source/Core/DolphinLibretro/Input.cpp).
