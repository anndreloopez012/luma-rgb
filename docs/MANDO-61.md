# Mando en Luma 6.1

Abre **Luma → Mando** desde el icono de la bandeja. La ilustración indica qué posición estás cambiando. El selector superior decide si el ajuste afecta al perfil general o a un juego.

## Primer minuto

1. Si utilizas el puente Manba, deja un solo mando despierto en modo Switch. En una instalación nueva el puente se ofrece como opción en el instalador.
2. Si las letras de la carcasa y las acciones no coinciden, entra en **Calibrar Manba**. Pulsa y suelta las cuatro posiciones en el orden indicado, una por una. El asistente rechaza botones repetidos. **Guardar** aplica esa calibración a todos los perfiles. **Cancelar** conserva la anterior.
3. En **General** elige la distribución de partida. Los cambios del editor se guardan al seleccionarlos.

| Posición | Xbox | PlayStation | Nintendo |
| --- | --- | --- | --- |
| Abajo | A | ✕ | B |
| Derecha | B | ○ | A |
| Izquierda | X | □ | Y |
| Arriba | Y | △ | X |

PlayStation utiliza símbolos en las mismas posiciones que Xbox. El preajuste Nintendo intercambia A con B y X con Y. Para personalizar, elige un botón en el dibujo y selecciona su salida. Luma intercambia los dos destinos para evitar duplicados. Puedes **Deshacer** o **Restablecer**.

## Un perfil específico para un juego

Abre el selector de perfil y busca el juego por su ejecutable. Si falta, usa la opción de elegir su archivo .exe. Utiliza el proceso del juego, que puede diferir del lanzador. Los perfiles de iluminación y Mando comparten la detección de juegos, pero puedes cambiar los botones sin alterar el color. Los procesos con el mismo nombre comparten la regla.

El orden de prioridad es cambio temporal, perfil del juego y perfil general. Al restablecer la distribución de un juego se vuelve a heredar la general. La salida Xbox virtual se controla aparte por juego. Actívala solo si el título requiere XInput y tienes el controlador compatible. Desactívala si ya usas Steam Input y notas dos pulsaciones.

## Desde el sofá

Abre **Win + G → Luma RGB** o usa Casa si ya está asignada a Game Bar. Cambia entre **Xbox**, **PS** o **Switch**. **Auto** recupera el perfil. Al cambiar de juego se cancela la selección temporal. El widget requiere que Luma esté activo en la bandeja.

## Compatibilidad

- Esta versión configura cuatro botones frontales del puente Manba en modo Switch. No reemplaza el controlador del dispositivo ni crea un DualShock. Los gráficos de los juegos dependen del propio título.
- La calibración pertenece al usuario de Windows. Si cambias de mando y el nuevo informa las posiciones en otro orden, vuelve a calibrar.
- Playnite requiere una asignación SDL compatible. El adaptador de Xbox requiere un bus virtual compatible instalado aparte. Las aplicaciones que leen el dispositivo físico directamente pueden ignorar las asignaciones.
- El puente conserva la lectura del giroscopio en modo Switch. La salida XInput no transmite los sensores a los juegos. Para movimiento nativo selecciona el dispositivo compatible en el juego o en el emulador.

Consulta la [guía de Playnite](../integrations/playnite/Guia-Playnite.md) para los accesos de consola y la [guía de instalación](../installer/Playnite.md) para los requisitos del widget.
