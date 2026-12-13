# Luma 5.3 · Botones y teclas

En Windows abre **Periféricos → Botones y teclas** o el acceso en Accesorios RGB. En el Hub abre **Periféricos → Botones** desde un teléfono con Control remoto. La vinculación RGB es independiente de las asignaciones.

1. Selecciona Ratón, Teclado, Extras o F directa. Pulsa el control en el dibujo. En móvil puedes desplazar las filas o buscar por nombre.
2. Configura de uno a seis pasos. La vista previa muestra su orden. Usa pausas para separar acciones. Las asignaciones están activas mientras Luma se ejecuta.
3. Guarda en Windows. Si lo haces desde el móvil, revisa y confirma la solicitud en la PC. No se permiten comandos ni scripts arbitrarios.
4. Para recuperar la configuración normal selecciona la tecla y pulsa Quitar o Eliminar macro. Detener interrumpe la secuencia en curso.

## G604 y compatibilidad

El dibujo sigue la [guía de Logitech, página 6](https://www.logitech.com/assets/65839/3/g604-lightspeed-wireless-gaming-mouse-qsg.pdf#page=6). No se escribe el firmware. La detección RGB y los botones son interfaces diferentes. Un LED informado por un controlador puede representar un indicador de estado.

| Controles | Señal que debe recibir Windows |
| --- | --- |
| G5 y G6 | Atrás y adelante de un ratón estándar. Mantienen su acción original. |
| Clic izquierdo, derecho, central, giro e inclinación | Mantén Ctrl y Alt al realizar el gesto. La aplicación activa también puede recibirlo. |
| G7, G8, G9 | Con LIGHTSPEED pulsa Identificar, después la rueda del G604 en 12 segundos. Se comprueban 3, 2 y 1 de la fila superior, respectivamente, solo en el producto Logitech identificado. El número sigue llegando al programa activo. |
| DPI+, DPI−, G4 | El perfil debe emitir F13, F14 o F15 respectivamente. La configuración de fábrica puede gestionar DPI internamente. Estos botones necesitan configuración del fabricante si no generan esas señales. |

La identificación guarda el identificador de producto del receptor. Dos receptores con el mismo identificador pueden compartir asignación. Solo se habilita la detección numérica al asignar G7–G9. No se conserva historial de pulsaciones. Las señales de dispositivos virtuales o Bluetooth pueden diferir.

## Teclado

Teclado y Extras ofrecen atajos globales Ctrl + Alt + tecla mediante RegisterHotKey. F directa sustituye F1 a F11 durante la ejecución de Luma. F12 está reservada por Windows. Algunos atajos pueden estar ocupados o coincidir con AltGr. Las leyendas de puntuación pueden variar según la distribución. Los modificadores, Fn y teclas internas no son activadores independientes. No se reemplazan las letras normales ni se ofrecen asignaciones separadas para dos teclados. El editor de colores por LED sigue en Accesorios.

## Revisión

Comprobar la persistencia tras reinicio, la eliminación de una prueba, el rechazo sin permisos y la confirmación de cada cambio del móvil. Verificar por separado la respuesta de cada perfil de hardware. El inventario describe dispositivos detectados, sin garantizar todos los protocolos de cada marca.
