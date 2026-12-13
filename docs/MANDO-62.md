# Mando y apariencia en Luma 6.2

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

Los símbolos de PlayStation representan las cuatro posiciones. Seleccionarlos no instala un DualShock virtual. La conexión física puede permanecer en modo Switch para conservar el giroscopio.

## Ajustar sin perder el control

| Apartado | Funcionamiento |
| --- | --- |
| Palancas | Elige cada lado. Ajusta la sensibilidad entre 25 y 200 % y la zona muerta radial entre 0 y 45 %. El punto blanco representa la entrada y el de color anticipa la salida. |
| Gatillos | Elige cuándo empieza la pulsación y cuándo alcanza el máximo. Se reserva un margen de diez puntos. Un gatillo digital conserva dos estados aunque cambies la curva. |
| Movimiento | Activa apuntado con ZL o LT. Regula la sensibilidad hasta el 200 % e invierte los ejes si lo necesitas. Para centrar el sensor, mantén quieto el mando. El reposo se recalcula en cada conexión. |
| Vibración | Ajusta la intensidad de la ruta virtual y prueba un pulso corto. La confirmación indica que se aceptó la orden. La sensación física depende del mando y del transporte. |

La salida **Xbox virtual** es opcional por juego y requiere un bus compatible ya instalado, como ViGEmBus. Las curvas se aplican a esa salida. Si el juego también lee el mando físico o Steam Input, puede duplicar movimientos. Evita habilitar simultáneamente varias capas de traducción. No se cambian el firmware, los ajustes de Steam Input ni el controlador físico. El apuntado con giroscopio mueve el puntero en juegos reconocidos. XInput no transporta el sensor de movimiento.

## Cambiar sin salir del juego

- **Casa o Win + G → Luma RGB**. Xbox, PS o Switch cambian la distribución temporalmente. Auto recupera el perfil. El widget necesita Luma en segundo plano.
- **Móvil → Mando**. Cambia de modo o busca otro perfil. Elegir un perfil copia sus ajustes temporalmente, sin modificar el archivo del juego ni conceder una salida virtual a otra aplicación. Al cambiar de juego se vuelve a la detección automática. La opción requiere el permiso de control remoto del dispositivo vinculado.
- **Más → Apariencia**, en PC o móvil. Hay seis paletas y dos colores personalizables. El contraste se corrige para mantener legibles los textos. Los teléfonos que cambien la configuración necesitan el permiso de automatización. La paleta modifica la interfaz y mantiene independientes las luces físicas.
- **Símbolos → Sincronizar**. Playnite sigue el modo efectivo. Para mantener los mismos iconos, elige la familia de botones por separado. La interfaz de cada juego y las tiendas web conservan sus propias convenciones.

## Compatibilidad

En Windows, SDL permite detectar y consultar las capacidades de mandos Xbox, PlayStation, Nintendo y genéricos con un mapa válido. Los equipos sin serie pueden identificarse por conexión. Utiliza el mismo puerto cuando sea posible. Si dos mandos comparten un GUID en Playnite, se omite la reasignación global para evitar modificar el segundo. Un juego que lea directamente el dispositivo físico puede ignorar el puente.

Luma también reconoce modos manuales de iluminación declarados por los controladores compatibles de OpenRGB. Antes de guardar comprueba que el controlador siga en el mismo modo. No cambia el modo del fabricante por su cuenta. Las capacidades de los mandos y de las luces se detectan por separado.

## Pruebas

En la raíz del código fuente, ejecuta `scripts/build.ps1 -Test -Widget`, `tests/Engine62.ps1` y `scripts/review-widget.ps1`. En la carpeta de Playnite, ejecuta `build.ps1` y `test.ps1`. Las pruebas con dispositivos simulados sirven para reproducir desconexiones y cambios de perfil. El último paso en un equipo nuevo es probar cada mando físico y confirmar la respuesta del juego.

Consulta también la [guía de la tienda y el visor con mando](../integrations/playnite/Guia-Playnite.md#páginas-y-visor-con-mando) y las [instrucciones del instalador](../installer/Playnite.md).
