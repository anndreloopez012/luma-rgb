# Mandos al abrir un juego emulado

1. Conecta los mandos antes de elegir el juego.
2. Abre **Luma → Emuladores → tu consola → Mandos**. La asignación automática está activa por defecto. Pulsa el botón de modo para alternar entre automática y manual para esa consola.
3. En Switch elige **A derecha** para la disposición Nintendo o **A abajo** si las letras de tu mando siguen la disposición Xbox.
4. Abre el juego en Playnite. Luma espera a que termine el cambio de dispositivos y asigna los puestos en el orden en que los detecta el emulador. Selecciona multijugador en el juego si procede.
5. Detén la emulación y cierra el emulador para recuperar tu perfil. En Eden revisa el atajo de detener en la configuración de teclas. Espera a que se guarde la partida.

## Perfiles

| Sistemas | Preferencia de salida | Entrada y puestos |
| --- | --- | --- |
| Nintendo Switch | Nintendo nativo en un Pro Controller | Eden usa SDL2, con un puerto por mando, hasta ocho. El movimiento depende del sensor disponible. |
| N64, DS, 3DS, SNES, GB y GBA | Nintendo | [RetroArch](RETROPADS-112.md) aplica la asignación de cada núcleo. Los sistemas portátiles de un jugador mantienen ese límite. |
| GameCube | Xbox para gatillos analógicos | Dolphin en RetroArch usa las letras de GameCube. Un gatillo digital sigue siendo digital. |
| Arcade y Sega | Xbox | Perfiles RetroPad en [RetroArch](RETROPADS-112.md). |
| PlayStation | PlayStation | Beetle PSX en RetroArch. |
| PS2, PS3 y PS4 | PlayStation | [PCSX2, RPCS3 y shadPS4](SONYPADS-112.md) usan SDL3 y los límites de cada motor. |

Las salidas virtuales requieren un proveedor compatible y aislamiento de los mandos físicos. Para Nintendo virtual se necesita un proveedor compatible de Switch 2 Pro. Si la conversión no está disponible, se prioriza el dispositivo nativo que vea SDL. Un modo virtual no agrega sensores al mando. La aplicación Xbox en primer plano conserva prioridad para XInput. Los perfiles de teclado y el ajuste manual siguen disponibles.

**Alcance.** Solo los juegos iniciados mediante la acción de Luma entran en el modo temporal. Abrir el motor para configurarlo no inicia la reasignación. Añadir mandos durante la partida depende del juego. Para reasignar puestos, cierra y vuelve a abrir el título con los mandos ya conectados. El orden entre dos mandos idénticos puede cambiar al reconectarlos. La vinculación entre consolas o por red requiere soporte específico de cada emulador.

## Implementación y verificación

El proceso de juego mantiene una señal local de sesión. El puente la consulta sin modificar los perfiles guardados. Una sonda separada enumera los dispositivos disponibles para el emulador. Los archivos temporales y el respaldo de Eden se gestionan al inicio y al final. En caso de interrupción, una nueva sesión automática de Eden recupera su respaldo. Los identificadores locales no se publican.

Se usan [SDL 2.32.10](https://github.com/libsdl-org/SDL/releases/tag/release-2.32.10) y [SDL 3.4.22](https://github.com/libsdl-org/SDL/releases/tag/release-3.4.22) con sus avisos zlib. Véanse el [controlador SDL de Eden](https://git.eden-emu.dev/eden-emu/eden/src/tag/v0.2.1/src/input_common/drivers/sdl_driver.cpp) y la [documentación de GUID de SDL](https://wiki.libsdl.org/SDL2/SDL_JoystickGetDeviceGUID).

Para la prueba aislada ejecuta los scripts de la carpeta tests correspondientes a EmuSession112, EmuEdenPads112, EmuRetroPads112 y EmuSonyPads112. Comprueba en el equipo de destino los botones, la vibración y el comportamiento del juego multijugador. Las pruebas simuladas no certifican todos los dispositivos.
