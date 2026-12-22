# Luma Hub 15.2 · Tu Deck durante la partida

Abre **Deck** y pulsa el nombre del panel en la esquina superior izquierda. Al principio dice **Mi Deck**. Ahí puedes elegir un panel, crear uno y decidir qué mostrar cuando abras cada juego.

## Un panel listo en tres pasos

1. En **Crear desde una plantilla**, pulsa **Partida**, **En equipo** o **Cine**. La vista previa muestra la distribución. Las opciones disponibles dependen de los permisos del teléfono y de las funciones de la PC.
2. Edita el borrador. Puedes cambiar las teclas, moverlas o ajustar su tamaño. **Guardar** añade el panel al Deck de este dispositivo vinculado. El resto de paneles se conserva. **Cancelar** te permite descartar el borrador.
3. Vuelve a pulsar el nombre del panel y elige **Deck por juego**. Busca el título, comprueba la tienda y la plataforma, selecciona **Panel al jugar** y pulsa **Guardar en este dispositivo**. Usa **Sin vínculo** para deshacerlo.

| Plantilla | Ejemplos de controles |
| --- | --- |
| Partida | Tiempo de sesión, biblioteca, audio, captura y teclado |
| En equipo | Micrófono, Discord, mezclador y volumen |
| Cine | Reproducción, pausa, silencio, iluminación y volumen |

La pantalla de **Juegos** también ofrece un acceso a **Deck** durante una partida. Desde esa misma tarjeta puedes abrir los controles disponibles de audio, monitor y entrada, o pedir un clip a la PC.

### Qué ocurre al jugar

- Activa **Juegos y ventanas** para el dispositivo vinculado. Los widgets de métricas necesitan también **Estadísticas**.
- Lanza el juego desde Playnite con la integración de Luma activa. El Hub consulta la sesión mientras **Deck** o **Juegos** están visibles. El cambio puede tardar unos segundos. Si hay varias sesiones, se toma la primera que informa Playnite.
- El vínculo cambia el panel visible. La selección automática nunca pulsa teclas ni ejecuta programas. El Hub espera si estás editando, tienes un diálogo abierto o estás ejecutando una secuencia.
- Al salir del juego se recupera la selección automática habitual. También puedes cambiar de panel manualmente. Para asociar un panel que has renombrado, vuelve a elegirlo en **Deck por juego**.

El navegador guarda los vínculos por dispositivo y por PC. Cada vínculo contiene el identificador del juego y el nombre del panel. Puedes asociar hasta 250 juegos. Usa el mismo navegador o la misma PWA donde configuraste los vínculos. Si el navegador bloquea el almacenamiento, el cambio dura hasta que recargues. Desvincular o borrar los datos del sitio elimina estas preferencias locales.

**Vibración al pulsar** empieza desactivada. Solo aparece si el navegador proporciona esta función. El sistema puede silenciarla. Esta preferencia se refiere a la vibración del teléfono.

## Favoritos y accesos de biblioteca

Los juegos de Steam y Epic con identificador de tienda mantienen sus accesos al instalar o desinstalar. Dos versiones con el mismo título pueden pertenecer a tiendas o ediciones diferentes. Luma usa el producto para distinguirlas y conserva el orden de tus favoritos.

Los accesos anteriores se reconocen mediante equivalencias y se actualizan al guardar. Si desinstalaste un juego de Epic antes de la primera lectura de 15.2, vuelve a instalarlo y actualiza la biblioteca para que Luma pueda reconocer el acceso anterior. La tabla local de Epic solo conserva identificadores y Windows la protege para el usuario actual. Los elementos que Luma aún no reconoce se conservan.

El catálogo detecta los clientes disponibles. Los accesos antiguos a una aplicación ausente permanecen en el panel para que puedas reemplazarlos. Si falta Playnite, **Juegos** conserva el catálogo disponible y explica dónde instalar los títulos pendientes.

## Si se pierde la conexión

Abre **Estado de la conexión** para comprobar la dirección, los intentos y la hora de la última respuesta de esta sesión. El Hub vuelve a intentarlo automáticamente mientras está visible. **Reintentar** adelanta la consulta. Tras recuperar la red, verifica que sigues en la misma PC.

Si cambió la dirección, usa **Conectar con QR** y genera otro QR en la PC. Ante una alerta de certificado, detente y comprueba el certificado desde Luma. No publiques el QR ni la URL de vinculación.

## Comprobación para colaboradores

Con Edge y Playwright disponibles, ejecuta `node tests/Context152.cjs`. El escenario simula las respuestas HTTPS y la API de vibración. Verifica favoritos, clientes ausentes, permisos, borradores, cambio entre dos juegos del mismo nombre, retorno al Deck habitual y reconexión. Prueba cuatro tamaños desde 320 × 568 hasta 1040 × 768. Para conservar capturas locales define `LUMA_TEST_OUTPUT` en una carpeta de trabajo. La validación de motores físicos y de la red real requiere una prueba en el dispositivo.
