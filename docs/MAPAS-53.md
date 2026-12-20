# Botones y teclas

En Windows abre **Periféricos → Botones y teclas**. En un teléfono con permiso de **Control remoto**, abre **Periféricos → Mouse** o **Teclado**. Para usar los botones físicos, identifica primero el ratón en la PC. Las asignaciones funcionan mientras Luma está abierta y son independientes de las luces RGB.

## Probar y asignar

1. En la PC, deja abierto **Botones y teclas** y pulsa el botón físico. Se ilumina en turquesa mientras lo mantienes y después indica «Soltado». La selección violeta se conserva. Para probar el teclado, elige antes su pestaña y mantén el foco dentro del panel. Las asignaciones de Luma se pausan mientras pruebas en esta vista.
2. Haz clic en el dibujo del botón que quieres cambiar. Verás su función actual. En el teléfono, selecciona el botón en el mapa o en la lista.
3. Escoge una de las cuatro opciones. Revisa el origen y el destino antes de guardar. Si lo solicitas desde el móvil, confirma el cambio en la PC.

| Opción | Cómo se usa |
| --- | --- |
| **Tecla** | Elige una tecla del teclado visual. En PC también puedes pulsar **Pulsar tecla física** y presionarla una vez. Esc cancela la lectura. Para asignar Esc o Tab usa el dibujo. G7–G9 mantienen la tecla hasta que sueltas el botón. Las demás entradas envían una pulsación. |
| **Acción** | Elige un comando de audio, Discord, Windows o iluminación. Los atajos de Discord requieren que la aplicación admita la combinación correspondiente. |
| **Programa** | Busca una aplicación local del catálogo. El móvil necesita también permiso para juegos y aplicaciones. El nombre del programa se comparte con el móvil autorizado. La ruta queda en la PC. Se admite un ejecutable local por asignación, sin argumentos, scripts ni enlaces web. |
| **Macro** | Combina de uno a seis pasos. Puedes editar un paso, reordenar, quitar o insertar pausas de 250 ms a dos segundos. Debe haber al menos una tecla o acción. |

Mientras pruebas el dibujo, Windows puede seguir recibiendo gestos normales del ratón. Para probar la acción guardada cambia de pantalla o de aplicación. El panel no registra texto ni guarda un historial de teclas.

## Logitech G604 LIGHTSPEED

Los seis botones del pulgar son G4–G9. Con la punta del ratón hacia la izquierda, la fila superior es **G9, G8, G7** y la inferior es **G6, G5, G4**. Puedes comprobarlo en la [guía oficial de Logitech, página 20](https://www.logitech.com/assets/65839/g604-lightspeed-wireless-gaming-mouse-qsg.pdf#page=20).

1. Conecta el receptor USB LIGHTSPEED y enciende el G604 con el perfil de fábrica. Luma funciona sin instalar G HUB. Si todavía está abierto y controla el ratón, ciérralo.
2. En **Dispositivos**, pulsa **Identificar G604** y haz clic con la rueda del G604 antes de que pasen 12 segundos. Si ya lo identificaste, pulsa **Activar botones G**.
3. Espera a que aparezca **G604 activo**. Los tres botones que escribían números ya se pueden asignar dentro de un juego que acepte F13–F15. Abre los controles del juego, elige una acción y pulsa el botón físico. Deja ese botón sin macro en Luma si quieres que el juego reciba la tecla.
4. Para comprobarlo, escribe **123** con el teclado en un documento de prueba. Con el modo activo, G9, G8 y G7 deben dejar de escribir esos dígitos. Si el juego ignora F13–F15, puedes asignar una de las acciones de Luma al botón.

| Botón | De fábrica | Botones G activos, sin macro | Con macro en Luma |
| --- | --- | --- | --- |
| G9 | 1 | F15 | Solo la macro |
| G8 | 2 | F14 | Solo la macro |
| G7 | 3 | F13 | Solo la macro |
| G6 y G5 | Adelante y atrás | Conservan la navegación | Solo la macro |
| G4, DPI+ y DPI− | Cambio temporal, aumento y reducción de DPI | Conservan el control de DPI | Solo la macro |
| Clics, rueda e inclinación | Función habitual | Función habitual | Mantén Ctrl y Alt para añadir la macro al gesto |

**Desactivar G** o cerrar Luma devuelve el control al perfil del ratón. Luma utiliza un mapa temporal y no reescribe la memoria de perfiles. Si aparece **Perfil no compatible**, comprueba si el ratón sigue usando un perfil personalizado. Con Bluetooth o un receptor no compatible, los botones que escriben números pueden seguir haciéndolo. Luma no bloquea los números en Windows.

Para el diagnóstico local, Luma mantiene en memoria el estado del perfil, el último botón G7–G9 pulsado, los botones de ese grupo que siguen presionados y sus contadores. Estos datos se descartan al cerrar la aplicación. El diagnóstico no registra lo que escribes con el teclado.

## Otros ratones

- Los laterales **X1** y **X2** conservan la navegación y añaden la macro en los ratones que envían esos controles estándar. Para los clics y la rueda, mantén **Ctrl + Alt** al realizar el gesto.
- Para un botón adicional, pulsa **Dispositivos → Detectar botón** en la PC y presiónalo una sola vez en los siguientes 12 segundos. Luma muestra **B6** a **B17** según la señal que comunique Windows. Cada botón vinculado conserva su función y añade la macro.
- Si no se detecta, puede que el controlador no publique un botón independiente o que el ratón emita una tecla. Luma no convierte las teclas del teclado en botones de ratón. Los nombres impresos por el fabricante pueden diferir de la numeración de Windows.
- Cada número B se vincula a un ratón. Para cambiarlo, selecciona el botón, pulsa **Quitar** si tiene una asignación y después **Dispositivos → Desvincular**. Vuelve a detectarlo con el otro ratón.

## Crear y quitar una macro

1. Selecciona el botón o la tecla en el dibujo. En el móvil también puedes buscar por nombre. Si acabas de vincular un botón, pulsa **Actualizar dispositivos**.
2. Pulsa **Macro**, elige los pasos y pulsa **Guardar**. Confirma en la PC los cambios solicitados desde el teléfono.
3. Pulsa **Quitar** o **Eliminar macro** para recuperar la función sin macro. Puedes quitar una asignación en pausa aunque el G604 esté desconectado. **Detener** interrumpe la secuencia en curso.

## Teclado

Teclado y Num y más ofrecen atajos globales Ctrl + Alt + tecla mediante RegisterHotKey. F directa sustituye F1 a F11 durante la ejecución de Luma. F12 está reservada por Windows. Algunos atajos pueden estar ocupados o coincidir con AltGr. Las leyendas de puntuación pueden variar según la distribución. Los modificadores, Fn y teclas internas no son activadores independientes. No se reemplazan las letras normales ni se ofrecen asignaciones separadas para dos teclados. El editor de colores por LED sigue en Accesorios.

## Revisión

Comprobar la persistencia tras reinicio, la eliminación de una prueba, el rechazo sin permisos y la confirmación de cada cambio del móvil. Verificar por separado la respuesta de cada perfil de hardware. El inventario describe dispositivos detectados, sin garantizar todos los protocolos de cada marca.
