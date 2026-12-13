# El mando que reciben tus juegos en Luma 6.3

Puedes dejar el mando físico en Switch y decidir qué recibe Windows. En el PC entra en **Luma → Mando → Salida en Windows** y elige **Seguir modo** antes de abrir el juego. Comprueba el nombre bajo **En uso ahora**. La tarjeta de estado muestra la salida confirmada por el puente. Los botones muestran tu preferencia.

| Con el mando físico en Switch | Qué se presenta al juego |
| --- | --- |
| Xbox | Xbox Series mediante VibeShine o Xbox 360 mediante ViGEmBus, ambos con XInput |
| PlayStation | DualShock 4 virtual cuando el bus ofrece esa salida |
| Nintendo | El propio mando físico. Luma desconecta su salida virtual |

Si tu dispositivo ya pertenece a la familia Xbox o PlayStation seleccionada, Luma aprovecha la entrada física. No se crea un Switch virtual al seleccionar Nintendo en otro dispositivo. Un juego que solo entiende XInput puede necesitar el modo Xbox. Algunos títulos detectan el tipo de mando al arrancar o siempre enseñan los mismos iconos.

## Qué ocurre al abrir Xbox

La aplicación Xbox en primer plano, la nube dentro de esa aplicación y los juegos reconocidos por su ruta en XboxGames tienen prioridad. El perfil se conserva. Game Bar mantiene la selección de la ventana que tenía el foco y pausa las señales virtuales. Al cerrar Xbox o pasar a otra ventana vuelve la selección que corresponda. Una aplicación minimizada no fuerza a los demás juegos a usar Xbox. El detector no examina las pestañas de navegadores externos.

Si eliges otro modo durante la sesión de Xbox, se aplicará al salir. Para un título que no se detecta, selecciona su ejecutable y guarda Xbox con **Seguir modo**. Un mando Xbox físico funciona directamente. Si el juego está en segundo plano puede tardar en aceptar un dispositivo nuevo.

## Otras opciones de salida

- **Original** mantiene el mando físico fuera de Xbox. Úsala si un juego entiende bien el dispositivo de origen o si lleva su propia traducción.
- **Automática** conserva las reglas de compatibilidad de la versión anterior por aplicación. **Auto** en los botones rápidos tiene otra función, recupera la distribución del perfil.
- Puedes elegir una regla de salida por mando y por juego. **Usar el perfil general** quita la excepción de salida para ese juego.

El puente opcional incluye SDL y la biblioteca de usuario ViGEmClient. La compilación comprueba sus huellas y conserva las licencias. Luma usa un bus compatible disponible en el equipo. El instalador no añade controladores de sistema ni oculta dispositivos. Si ves **Revisar salida**, comprueba si hay un bus compatible y si el mando aparece en Luma. En un PC sin bus puedes usar la conexión física.

### Si una pulsación mueve dos veces el menú

Windows puede mostrar tanto el original como el virtual. Selecciona un único mando en el juego y evita traducirlo simultáneamente con otra herramienta. Si no hay selector, prueba **Original**. En Playnite y Game Bar Luma envía una señal neutra al mando virtual para que la navegación dependa del físico. Los juegos que leen el físico directamente pueden ignorar la calibración de la salida virtual.

## Empezar

1. Conecta el mando antes de abrir **Luma → Mando**. En una instalación nueva activa el puente de mandos en el instalador. El panel **Ajustes** permite cambiar de dispositivo si hay varios. La selección automática prioriza el Manba en modo Switch.
2. Elige **General** para las preferencias de ese mando, o busca el proceso de un juego en el selector superior. **Elegir .exe** permite asociar un título que aún no figure en la lista. Los juegos que comparten el nombre del ejecutable comparten perfil.
3. Si las posiciones físicas no coinciden, pulsa **Calibrar** y sigue las cuatro flechas. Suelta cada botón antes del siguiente. Guarda cuando los cuatro sean distintos. Se conserva la calibración por identificador del dispositivo, aparte de los ajustes de cada juego.
4. Elige Xbox, PlayStation o Nintendo. Para intercambiar funciones pulsa un botón del dibujo y elige la salida. **Restablecer** en un juego recupera la distribución general. En **Ajustes**, los cambios de palancas, gatillos, movimiento y vibración se guardan con **Guardar perfil**.

| Posición | Xbox | PlayStation | Nintendo |
| --- | --- | --- | --- |
| Inferior | A | ✕ | B |
| Derecha | B | ○ | A |
| Izquierda | X | □ | Y |
| Superior | Y | △ | X |

## Ajustar sin perder el control

| Apartado | Funcionamiento |
| --- | --- |
| Palancas | Elige cada lado. Ajusta la sensibilidad entre 25 y 200 % y la zona muerta radial entre 0 y 45 %. El punto blanco representa la entrada y el de color anticipa la salida. |
| Gatillos | Elige cuándo empieza la pulsación y cuándo alcanza el máximo. Se reserva un margen de diez puntos. Un gatillo digital conserva dos estados aunque cambies la curva. |
| Movimiento | Activa apuntado con ZL o LT. Regula la sensibilidad hasta el 200 % e invierte los ejes si lo necesitas. Para centrar el sensor, mantén quieto el mando. El reposo se recalcula en cada conexión. |
| Vibración | Ajusta la intensidad de la ruta virtual y prueba un pulso corto. La confirmación indica que se aceptó la orden. La sensación física depende del mando y del transporte. |

En modo PlayStation, si el proveedor admite movimiento, la salida DualShock 4 puede llevar los datos de los sensores disponibles. En Xbox, XInput no transmite giroscopio. El apuntado con el gatillo usa el puntero en los juegos reconocidos con esa opción activada. La vibración depende del juego, del mando y del bus.

## Acceso rápido

- **Casa o Win + G → Luma RGB** permite elegir Xbox, PS, Switch o Auto. Luma debe permanecer abierta en segundo plano. El estado de la salida se muestra junto a la selección.
- **Móvil → Mando** permite cambiar la distribución, escoger un perfil y ver la salida. Para habilitar la salida compartida por primera vez, elige **Seguir modo** desde el PC. El móvil requiere el permiso de control de entrada.
- La selección rápida de modo se mantiene al alternar ventanas hasta elegir Auto o cerrar Luma. Si seleccionaste un perfil en el móvil, devuelve también ese selector a automático para que lo decida cada juego.
- **Más → Apariencia**, en PC o móvil. Hay seis paletas y dos colores personalizables. El contraste se corrige para mantener legibles los textos. Los teléfonos que cambien la configuración necesitan el permiso de automatización. La paleta modifica la interfaz y mantiene independientes las luces físicas.
- **Símbolos → Sincronizar**. Playnite sigue el modo efectivo. Para mantener los mismos iconos, elige la familia de botones por separado. La interfaz de cada juego y las tiendas web conservan sus propias convenciones.

## Compatibilidad

En Windows, SDL permite detectar y consultar las capacidades de mandos Xbox, PlayStation, Nintendo y genéricos con un mapa válido. Los equipos sin serie pueden identificarse por conexión. Utiliza el mismo puerto cuando sea posible. Si dos mandos comparten un GUID en Playnite, se omite la reasignación global para evitar modificar el segundo. Un juego que lea directamente el dispositivo físico puede ignorar el puente.

Luma también reconoce modos manuales de iluminación declarados por los controladores compatibles de OpenRGB. Antes de guardar comprueba que el controlador siga en el mismo modo. No cambia el modo del fabricante por su cuenta. Las capacidades de los mandos y de las luces se detectan por separado.

## Pruebas

En la raíz del código fuente, ejecuta `scripts/build.ps1 -Test -Widget`, `scripts/controller.ps1`, `tests/Engine62.ps1` y `scripts/review-widget.ps1`. En la carpeta de Playnite, ejecuta `build.ps1` y `test.ps1`. Las pruebas con dispositivos simulados sirven para reproducir desconexiones y cambios de perfil. El último paso en un equipo nuevo es probar cada mando físico y confirmar la respuesta del juego.

Consulta también la [guía de la tienda y el visor con mando](../integrations/playnite/Guia-Playnite.md#páginas-y-visor-con-mando) y las [instrucciones del instalador](../installer/Playnite.md).


[Historial de la versión 6.2](MANDO-62.md) · [Implementación de VibeShine](https://github.com/Nonary/libvirtualgamepad) · [Biblioteca ViGEmClient](https://github.com/nefarius/ViGEmClient)
