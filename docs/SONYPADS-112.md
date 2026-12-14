# Mandos de PlayStation por sesión

Conecta tus mandos antes de abrir el juego. Si Luma gestiona los mandos mediante un DualShock 4 virtual, los tres motores pueden leer esa salida por SDL. El mando de PlayStation original utiliza la integración de RetroArch. Las versiones de referencia están en [Emu110.lock.json](../installer/Emu110.lock.json).

| Consola | Qué hace Luma | Qué revisar si falta un jugador |
| --- | --- | --- |
| PS2 | Después del asistente de PCSX2 usa la posición SDL de cada mando. Activa Multitap para tres o más jugadores y el segundo adaptador a partir del sexto. | El juego debe admitir Multitap. Un perfil de entrada asignado a ese juego en PCSX2 puede tener prioridad. |
| PS3 | Crea un perfil temporal de RPCS3 para hasta siete mandos. Si comparten nombre, los distingue por el orden de detección. | El parámetro de entrada se aplica al lanzar el juego sin interfaz. Si usas un perfil explícito o una carpeta RPCS3_CONFIG_DIR externa, se respeta esa configuración. |
| PS4 | Envía los mapas SDL al proceso de shadPS4. El emulador asigna hasta cuatro mandos en el orden de detección. | Cada jugador necesita una posición de usuario en shadPS4. Luma conserva cuentas y mapas de botones propios. |

### Al cerrar

En PCSX2, Luma recupera las secciones originales del mando de `inis\PCSX2.ini`. Si el emulador ha guardado cambios en otras secciones, conserva esos cambios. Si el lanzador termina inesperadamente, la próxima apertura desde Luma lee la copia `PCSX2.ini.LumaPads112` antes de configurar los mandos. No borres esa copia durante una partida.

RPCS3 conserva sus perfiles anteriores. El archivo temporal en `config\input_configs\global` solo se retira al cerrar si sigue intacto. Los mapas de [SDL_GAMECONTROLLERCONFIG](https://wiki.libsdl.org/SDL3/SDL_HINT_GAMECONTROLLERCONFIG) se añaden al entorno del proceso hijo. Las otras aplicaciones conservan sus ajustes.

### Pruebas y referencias

Ejecuta `powershell.exe -NoProfile -File .\tests\EmuSonyPads112.ps1` desde la raíz. La prueba usa perfiles temporales y dispositivos simulados. Comprueba la identificación de jugadores, ejes, botones, motores de vibración y recuperación de archivos. La respuesta física de la vibración, los controles de movimiento y la compatibilidad de cada juego requieren una prueba con el equipo real.

- **PCSX2 2.8.2**. [Asignación SDL y vibración](https://github.com/PCSX2/pcsx2/blob/v2.8.2/pcsx2/Input/SDLInputSource.cpp) y [puertos de Multitap](https://github.com/PCSX2/pcsx2/blob/v2.8.2/pcsx2/SIO/Pad/Pad.cpp).
- **RPCS3 0.0.44**. [Parámetro de sesión](https://github.com/RPCS3/rpcs3/blob/33afa21ffc9df88724b54fe610661dff569353ef/rpcs3/rpcs3.cpp), [prioridad de perfiles](https://github.com/RPCS3/rpcs3/blob/33afa21ffc9df88724b54fe610661dff569353ef/rpcs3/Emu/Io/pad_config.cpp) y [enumeración SDL](https://github.com/RPCS3/rpcs3/blob/33afa21ffc9df88724b54fe610661dff569353ef/rpcs3/Input/sdl_pad_handler.cpp).
- **shadPS4 0.21.0**. [Asignación de jugadores](https://github.com/shadps4-emu/shadPS4/blob/v.0.21.0/src/input/controller.cpp) y [controles del emulador](https://github.com/shadps4-emu/shadPS4/blob/v.0.21.0/src/input/input_handler.cpp).
