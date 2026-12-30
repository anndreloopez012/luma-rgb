# Luma 16.0 · Prueba nativa 188

[Controles y respaldo](VALIDACION-187.md) · [Audio](VALIDACION-184.md) · [Importación de listas](VALIDACION-186.md) · [Pruebas de Windows](https://github.com/anndreloopez012/luma-rgb/actions/workflows/native-lab.yml)

**Canal de prueba de Windows x64.** El lanzador de esta rama abre sus fichas y ejecuta juegos sin cargar Playnite. El instalador sigue sin firma de editor. La instalación de uso diario, su inicio de sesión y la configuración del servidor se mantienen separados del ensayo.

## Qué puedes probar

| Desde | Acción |
| --- | --- |
| Biblioteca | Con LB y RB cambias de colección. A abre la ficha. X lanza el juego instalado o revisa su instalación. ↑ cambia el favorito. Elige **Ver todos** para explorar la cuadrícula. |
| Mando → Jugadores | **Prueba en pareja** distingue las entradas de cada jugador. La biblioteca independiente también lee el puente que está en uso. Al cambiar el dispositivo o el tipo de salida, espera a que los controles vuelvan al centro para evitar que la última pulsación se repita. |
| Descargas → Recuperar biblioteca | **Comparar biblioteca** diferencia las fichas importadas de las que el equipo reconoce directamente. **Catálogo local de Steam** y **Xbox → Catálogo de suscripción** permiten comprobar posibles coincidencias. Revisa la lista antes de guardar. La tienda comprueba el derecho a jugar. |
| Amigos | Con A ves los datos del contacto seleccionado. Con Y accedes a las opciones de grupo. B conserva la posición en la lista. Las invitaciones y la sesión de voz se confirman en el proveedor. |
| Hub móvil → Streaming | **Comprobar conexión** consulta la disponibilidad del servidor local desde la PC. El botón requiere una sesión autorizada. La consulta no publica títulos, inicia juegos ni cambia los emparejamientos. |
| Audio | Selecciona una salida, un grupo o todas. Puedes ajustar el nivel de cada una. El medidor de Windows comprueba la señal enviada. La calidad acústica depende también de los altavoces y su amplificación. |

### Probar con una copia privada

Sigue los [pasos del respaldo](VALIDACION-187.md#traslado-de-datos-y-recuperación) con un paquete 188 verificado. Para evitar mezclar pruebas usa una etiqueta libre con `Parallel187.ps1` y la misma etiqueta para `ParallelEden187.ps1`. En PowerShell 7, desde la raíz del proyecto, con las variables de esa guía y una referencia **privada** de la pantalla de Steam compatible con la prueba:

```powershell
./tests/native/Detached187.ps1 @build -File $file -Reference build/classic/original.png -SaveWindow
./tests/native/Parallel187.ps1 @build -File $file -Label 188
./tests/native/ParallelEden187.ps1 -Label 188
```

El primer comando verifica el arranque y la reapertura en un escritorio de prueba. La comparación necesita que Age of Wonders III esté entre las diez primeras portadas de Steam. La ventana de 1920 × 1080 usa una hora y una escena fijas. Con `-SaveWindow` el programa conserva el área de esa ventana en un PNG de nombre único dentro de `build/laboratorio`. Omite ambos argumentos de imagen para probar otra biblioteca. Mantén en privado las imágenes, el respaldo y la carpeta extraída.

El acceso **Luma nativa** abre la biblioteca independiente. Las acciones de jugar e instalar sí tienen efecto sobre el equipo. El Hub y los menús de la bandeja corresponden a la versión instalada. El respaldo protege metadatos e imágenes para la misma cuenta de Windows. Mantén copias independientes de tus partidas y de los archivos de cada emulador.

## Validación de esta revisión

- **Migración.** La copia de prueba conservó las identidades, portadas e historial. Se comprobó la cuadrícula completa en dos arranques. Dos ensayos de recuperación en carpetas aisladas devolvieron los archivos originales con las mismas huellas.
- **Interfaz.** Las 23 regiones de la pantalla de referencia coinciden en posición. Siguen existiendo diferencias de píxeles en el área común, incluido el contador externo que aparece sobre el pie en la referencia. Esta prueba cubre una escena.
- **Juegos y mandos.** Overcooked y Overcooked! 2 abrieron ventanas reales en el escritorio aislado. Se verificó la salida desde el menú y el regreso a la biblioteca. Solo hubo un mando activo. Los ensayos de ocho jugadores usan entradas sintéticas y prueban también la escritura y la recarga de controles en Eden.
- **Audio.** Se midieron dos salidas físicas de Windows por separado, juntas y con atenuación. Se verificaron los niveles, las funciones predeterminadas y el silencio antes y después. Se probaron las vistas del mezclador y los cambios pendientes con dispositivos simulados.
- **Móvil.** Se probaron cuatro tamaños de pantalla en Edge, el giro, el regreso tras perder la red, la revocación del permiso y las restricciones entre jugadores. El servidor respondió a una consulta local.

## Antes de sustituir la instalación

| Área | Evidencia que falta |
| --- | --- |
| Diseño | Completar la comparación de las demás vistas y transiciones y resolver las diferencias que pertenecen al lanzador. |
| Mandos | Dos jugadores físicos en la misma sesión, con sus movimientos independientes y simultáneos y vuelta a Luma. |
| Tiendas | Resolver los identificadores que requieren el catálogo importado y comprobar instalaciones completas con licencias reales. No confundir juegos de un catálogo de suscripción con una compra. |
| Amigos | Comprobar un cambio real de actividad y una invitación entrante. |
| Transmisión | Comprobar vídeo y control en una portátil vinculada y el recorrido de la PWA en un teléfono físico. |

Los resultados de instalación y desinstalación en Windows desechable corresponden al paquete de Luma. La prueba no retira el lanzador anterior en el equipo de uso diario.
