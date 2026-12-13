# Luma 6.4 · Una distribución para todos los jugadores

En **Luma → Mando**, elige Xbox, PlayStation o Nintendo. La distribución y la regla de salida elegidas se aplican al conjunto de mandos conectados. El dispositivo seleccionado en **Ajustes** es el que vas a calibrar. Sus zonas muertas, sensibilidad, gatillos, movimiento y vibración son independientes. Los perfiles de la versión anterior se siguen leyendo.

## Antes de jugar

1. Conecta los mandos. En **Mando → Salida en Windows**, elige **Seguir modo** para presentar al juego la familia elegida. Si prefieres que el juego use directamente los mandos, elige **Original**. **Automática** conserva la traducción anterior por aplicación.
2. Selecciona **General** o el ejecutable del juego y elige la distribución. Para una excepción de salida, selecciona primero el juego. Puedes quitarla después con **Usar el perfil general**.
3. Comprueba la salida en el PC. En el móvil, la misma sección muestra los jugadores, el estado de cada mando y sus posibles errores. Solo aparece el grupo cuando hay varios conectados. Su orden es el de la lista de Luma y puede diferir del que asigne el juego.
4. Para cambiar durante la sesión usa el móvil o **Win + G → Luma RGB**. **Auto** devuelve el control de la distribución al perfil. Suelta los botones antes de cambiar de modo. Algunos títulos solo enumeran correctamente los mandos al iniciar.

## Qué recibe Windows

| Distribución | Comportamiento en Seguir modo |
| --- | --- |
| Xbox | Se utiliza el mando Xbox físico si ya está disponible para ese jugador. Para otros mandos se solicita una salida XInput por dispositivo. |
| PlayStation | Se conserva el mando PlayStation físico de ese jugador o se solicita un DualShock 4 virtual. |
| Nintendo | Se usa cada mando físico. Un dispositivo de otra familia mantiene su identidad de hardware aunque cambie la distribución en Luma. |

Un mando totalmente físico puede ignorar las transformaciones que se aplican en la salida virtual. El equipo debe tener un bus compatible disponible, como VibeShine o ViGEmBus, para la emulación. El puente admite hasta 16 entradas identificadas. El número de salidas reales depende del proveedor, la API y el juego. No presupongas que un juego admite 16 jugadores.

Al activar la aplicación Xbox, su juego en la nube o un juego identificado por su ruta en XboxGames, se solicita temporalmente Xbox para todos. Una aplicación minimizada no controla los demás juegos. Game Bar conserva la preferencia mientras tiene el foco. Al salir se restaura la selección que corresponda. En un navegador externo, selecciona Xbox manualmente.

## Dos entradas y compatibilidad

Durante la emulación el dispositivo físico también puede estar visible. Los juegos que lean ambas rutas pueden responder dos veces. Un aviso de dos entradas indica exposición simultánea y no mide las acciones del juego. Cuando el título admite el mando físico, **Original** permite evitar ese segundo dispositivo. Guarda esta regla solo para ese título. Si existe un selector dentro del juego puedes elegir una única entrada. No actives otras capas de emulación al mismo tiempo.

En Playnite y Game Bar se ponen en reposo las señales de los mandos virtuales de Luma para que los menús reciban el original. Luma Deck 1.10 aplica los mapas por modelo y espera a que sueltes los botones. Si dos mandos con el mismo identificador SDL tienen calibraciones incompatibles, Playnite conserva el mapa de fábrica de ese modelo. La traducción del puente mantiene los perfiles individuales.

## Personalizar la biblioteca

En **Menú → Configuración → Categorías** pulsa el selector de la cabecera para alternar entre nombres e iconos. También puedes usar **Amigos → Configuración → Categorías de la biblioteca** con el mando. La elección se guarda al instante. Cada portada indica la tienda en una cinta con nombre y color. Las categorías se centran cuando caben y se desplazan si la fila supera el espacio disponible.

Consulta la [guía de Playnite](../integrations/playnite/Guia-Playnite.md), la [guía de calibración](MANDO-63.md) y la [instalación del paquete](../installer/Playnite.md).

## Pruebas para desarrolladores

Ejecuta `scripts/controller.ps1`, `tests/Engine62.ps1`, `scripts/build.ps1 -Test -Widget` y `scripts/review-widget.ps1`. Las pruebas del motor simulan cinco mandos SDL y cambios de selección y de aplicación. El navegador de prueba de `tests/mobile62.cjs` intercepta las peticiones y muestra casos con varios jugadores. En `integrations/playnite`, `build.ps1` y `test.ps1` comprueban el tema, el foco, la restauración de mapas, las cintas y ambas vistas. Para confirmar una entrada física prueba cada pareja de mando y juego en un menú. Una pulsación corta debe avanzar una sola opción.
