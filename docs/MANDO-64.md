# Luma 6.4 · Una distribución para todos los jugadores

En **Luma → Mando**, elige Xbox, PlayStation o Nintendo. La distribución y la regla de salida elegidas se aplican al conjunto de mandos conectados. El dispositivo seleccionado en **Ajustes** es el que vas a calibrar. Sus zonas muertas, sensibilidad, gatillos, movimiento y vibración son independientes. Los perfiles de la versión anterior se siguen leyendo.

## Paneles con el mando en Luma 15.6

Al abrir **Panel de control** o **Todos los ajustes** desde un lateral, Luma conserva el juego de origen. El puente mantiene en pausa la salida virtual mientras el panel recibe las pulsaciones de cada mando físico. Si el juego usa pantalla completa exclusiva y se minimiza, prueba ventana sin bordes.

En el panel ampliado, **B** retrocede una página o vuelve al lateral. **Casa** cierra el menú. Si cambias a otra aplicación con Alt + Tab, Luma deja libre el foco.

| Gesto | Acción |
| --- | --- |
| Casa y soltar | Abrir los ajustes rápidos o cerrar el lateral activo |
| Casa + LB | Abrir directamente el menú de juego |
| X en Ajustes rápidos | Elegir las cuatro aplicaciones |
| Y en Ajustes rápidos | Mostrar u ocultar los FPS y las métricas |
| LB / RB | Ir al menú de juego o a los ajustes rápidos |
| Cruceta o palanca izquierda | Recorrer las opciones y ajustar los valores |
| A / B | Elegir o retroceder |
| Y en el menú de juego | Buscar en Playnite |

El puente debe reconocer el botón Guía. Pulsa y suelta la casa para navegar, ya que una pulsación larga puede cerrar la aplicación por la fuerza. Durante el uso del lateral se pausan las salidas virtuales. Los juegos con entrada física en segundo plano pueden seguir leyendo el mando. Usa ventana sin bordes si tu juego oculta el panel. El teclado conserva Win + G para Game Bar.

## Antes de jugar

1. Conecta los mandos. En **Mando → Salida en Windows**, elige **Seguir modo** para presentar al juego la familia elegida. Si prefieres que el juego use directamente los mandos, elige **Original**. **Automática** conserva la traducción anterior por aplicación.
2. Selecciona **General** o el ejecutable del juego y elige la distribución. Para una excepción de salida, selecciona primero el juego. Puedes quitarla después con **Usar el perfil general**.
3. Comprueba la salida en el PC. En el móvil, la misma sección muestra los jugadores, el estado de cada mando y sus posibles errores. Al seleccionar otro mando para editarlo se mantienen los números de todos los jugadores. Si se desconecta J2, J3 conserva su plaza. El juego decide su propio orden.
4. Para cambiar durante la sesión usa el móvil o **Win + G → Luma RGB**. **Auto** devuelve el control de la distribución al perfil. Suelta los botones antes de cambiar de modo. Algunos títulos solo enumeran correctamente los mandos al iniciar.

## Sala de jugadores

En **Luma → Mando → Jugadores**, pulsa **A** en cada mando para identificarlo. La tarjeta correspondiente se ilumina, registra la confirmación una vez y muestra la familia de salida. La batería solo aparece cuando el dispositivo comunica su nivel. La selección de la sala es independiente de la calibración y de los perfiles.

| Control | En la sala |
| --- | --- |
| Cruceta o palanca izquierda | Seleccionar una tarjeta |
| X | Solicitar dos pulsos de vibración al mando seleccionado |
| Y | Abrir la prueba individual de cruceta, movimiento, motores y reconexión |
| LB / RB | Adelantar o atrasar el mando seleccionado en el borrador |
| Start | Guardar la prioridad para la próxima conexión del grupo |
| B | Volver |

Luma muestra hasta ocho tarjetas. Al guardar, el puente comprueba las conexiones y confirma la escritura. Las salidas activas permanecen intactas. Fuera de una partida, desconecta todos los mandos del grupo y vuelve a conectarlos para aplicar la nueva prioridad. La sala distingue el puesto actual y la preferencia. Windows, los emuladores y cada juego pueden enumerar sus propios jugadores en otro orden.

El puente guarda referencias opacas en `%LOCALAPPDATA%\LumaPC\Players152.txt` para reconocer los mandos al reiniciar. Cuando dos receptores tienen la misma serie, la asociación puede depender del puerto. Usa los mismos puertos y comprueba las tarjetas tras un cambio de conexión. Un dispositivo sin identificación estable puede jugar y probarse, aunque se desactiva el guardado de orden para ese grupo. Si un archivo de puestos está dañado, se conserva y el guardado se suspende. Las pulsaciones permanecen en memoria, sin historial en el archivo de puestos.

## Qué recibe Windows

| Distribución | Comportamiento en Seguir modo |
| --- | --- |
| Xbox | Se conserva cada Xbox físico. El puente solicita salidas Xbox hasta completar cuatro. Con aislamiento autorizado, los mandos adicionales pueden usar DualShock 4 virtual con la misma distribución. |
| PlayStation | Se conserva el mando PlayStation físico de ese jugador o se solicita un DualShock 4 virtual. |
| Nintendo | Se usa cada mando físico. Un dispositivo de otra familia mantiene su identidad de hardware aunque cambie la distribución en Luma. |

Un mando totalmente físico puede ignorar las transformaciones que se aplican en la salida virtual. El equipo debe tener un bus compatible disponible, como VibeShine o ViGEmBus, para la emulación. El puente admite hasta 16 entradas identificadas. El número de salidas reales depende del proveedor, la API y el juego. No presupongas que un juego admite 16 jugadores.

### Partidas de cinco a ocho personas

[XInput clásico admite cuatro mandos](https://learn.microsoft.com/windows/win32/xinput/getting-started-with-xinput#multiple-controllers). Para ocho Manba en modo Switch, usa un juego con multijugador local para ocho jugadores y compatibilidad con mandos HID. Si acepta los Switch directamente, selecciona **Original**. Si acepta Xbox y DualShock 4 a la vez, **Seguir modo → Xbox** puede enviar cuatro de cada tipo. Las salidas adicionales conservan su distribución de botones. Un jugador que use DualShock 4 conserva esa salida cuando se desconecta otro jugador.

Confirma en **Mando → Jugadores → Probar mando** que cada cruceta responde por separado y añade cada jugador en el menú del juego. La aplicación Xbox y las sesiones de emulador que exigen una familia concreta tienen prioridad sobre la combinación de salidas.

Al activar la aplicación Xbox, su juego en la nube o un juego identificado por su ruta en XboxGames, se solicita temporalmente Xbox para todos. Una aplicación minimizada no controla los demás juegos. Game Bar conserva la preferencia mientras tiene el foco. Al salir se restaura la selección que corresponda. En un navegador externo, selecciona Xbox manualmente.

## Dos entradas y compatibilidad

Durante la emulación el dispositivo físico también puede estar visible. Los juegos que lean ambas rutas pueden responder dos veces. Un aviso de dos entradas indica exposición simultánea y no mide las acciones del juego. Cuando el título admite el mando físico, **Original** permite evitar ese segundo dispositivo. Guarda esta regla solo para ese título. Si existe un selector dentro del juego puedes elegir una única entrada. No actives otras capas de emulación al mismo tiempo.

Si aparece **Excepción de Steam**, Steam tiene permiso para ver el mando físico además del virtual. Al usar la traducción de Luma, revisa **HidHide Configuration Client → Applications** y quita solo la excepción de `steam.exe` si no la necesitas para otra configuración. Conserva la del puente `ManbaConsola.exe`. Luma respeta las excepciones creadas por terceros. Si Steam ya había abierto los mandos, termina la partida antes de reconectarlos y volver a abrir Steam. Consulta la [guía de HidHide](https://docs.nefarius.at/projects/HidHide/CLI-Usage/).

En Playnite y Game Bar se ponen en reposo las señales de los mandos virtuales de Luma para que los menús reciban el original. Luma Deck 1.10 aplica los mapas por modelo y espera a que sueltes los botones. Si dos mandos con el mismo identificador SDL tienen calibraciones incompatibles, Playnite conserva el mapa de fábrica de ese modelo. La traducción del puente mantiene los perfiles individuales.

## Personalizar la biblioteca

En **Menú → Configuración → Categorías** pulsa el selector de la cabecera para alternar entre nombres e iconos. También puedes usar **Amigos → Configuración → Categorías de la biblioteca** con el mando. La elección se guarda al instante. Cada portada indica la tienda en una cinta con nombre y color. Las categorías se centran cuando caben y se desplazan si la fila supera el espacio disponible.

Consulta la [guía de Playnite](../integrations/playnite/Guia-Playnite.md), la [guía de calibración](MANDO-63.md) y la [instalación del paquete](../installer/Playnite.md).

## Pruebas para desarrolladores

Ejecuta `scripts/controller.ps1`, `tests/Engine62.ps1`, `tests/Filter65.ps1`, `scripts/build.ps1 -Test -Widget` y `scripts/review-widget.ps1`. Las pruebas del motor simulan hasta ocho mandos SDL simultáneos, cambios de selección y reconexiones con salidas en memoria. El navegador de prueba de `tests/mobile62.cjs` intercepta las peticiones y muestra casos con varios jugadores. En `integrations/playnite`, `build.ps1` y `test.ps1` comprueban el tema, el foco, la restauración de mapas, las cintas y ambas vistas. Para confirmar una entrada física prueba cada pareja de mando y juego en un menú. Una pulsación corta debe avanzar una sola opción.
