# Deck en el Hub de Luma 6

## Diseñar y organizar

En el teléfono o el navegador vinculado, abre **Deck → Editar**. Arrastra una tecla desde el centro o ajusta su tamaño desde cualquier esquina. El carril con ↕ permite desplazar la pantalla sin mover las teclas. Las flechas cambian de página y **＋ Página** crea otra, aunque la anterior esté a medias. Al editar en el teléfono, la barra inferior reúne **Deshacer**, **Rehacer**, **Cancelar** y **Guardar**.

Un **panel** agrupa las teclas de un juego o un uso. Una **página** es una de las cuadrículas de ese panel. **Paneles** muestra miniaturas con los tamaños, posiciones y colores de las teclas. Desde ahí puedes crear, elegir, renombrar, duplicar, eliminar y exportar. El panel General sirve de inicio y siempre se conserva. Al renombrar otro panel se actualizan sus enlaces. Al eliminarlo debes elegir un destino válido para las teclas que lo abrían o eliminarlas explícitamente. Si el nombre coincidía con el título de un juego, al cambiarlo también cambia la selección automática.

## Conservar el trabajo

- Las ediciones aplicadas al Deck se guardan como borrador en el navegador vinculado. Los controles de una tecla que aún no hayas aplicado permanecen en su diálogo.
- **Deshacer** y **Rehacer** admiten hasta 25 cambios durante la edición. En teclado puedes usar Ctrl+Z, Ctrl+Mayús+Z y Ctrl+Y.
- **Guardar** envía la distribución a la PC y conserva la anterior como copia local. **Cancelar** permite descartar la edición. Si cambian los permisos, las acciones restringidas quedan bloqueadas.
- Si la PC tiene una revisión más nueva, revisa tu borrador o conserva el diseño de la PC. El editor mantiene una copia de la versión en conflicto. Revisa las diferencias antes de sustituir el Deck.
- **Historial de copias** aparece cuando hay datos que recuperar. El almacenamiento es por sitio y dispositivo vinculado. Se conserva la última copia de cada tipo. Si el navegador impide persistir datos, el borrador es temporal. Antes de desvincular, cambiar la dirección del Hub o borrar los datos del sitio, exporta una copia.

## Llevar un diseño a otro equipo

En **Editar → Paneles → Copias portátiles** exporta el panel actual o el Deck completo con el orden de favoritos. Para exportar una sola página usa **Exportar página**. Los archivos JSON contienen etiquetas, acciones e identificadores de aplicaciones. Revisa esos datos antes de compartirlos.

Usa **Importar archivo** y despliega las miniaturas para revisar las acciones, las secuencias y los permisos que faltan. El contenido se aplica al borrador. Puedes deshacerlo o guardarlo. El archivo no concede acceso, instala juegos ni ejecuta acciones al abrirse.

| Formato, versión 1 | Datos | Efecto |
| --- | --- | --- |
| `luma.deck` | `layout` con `revision`, `favorites` y `panels` | Sustituye el diseño completo en el editor. Se usa la revisión local para sincronizar. |
| `luma.panel` | `panel` | Añade el panel. Ajusta el nombre si ya existe. |
| `luma.page` | `panel` de una sola página | Añade la página al panel actual si las dimensiones coinciden. |

El editor rechaza enlaces sin destino o hacia el mismo panel. Si compartes varios paneles enlazados, exporta el Deck completo. Cada panel admite hasta 90 casillas, de 2 a 5 columnas y de 2 a 6 filas. El último grupo puede ser parcial. El perfil admite hasta 32 paneles, 250 favoritos y 65 000 bytes al serializarse en el servidor.

## Verificación reproducible

1. Entra en Editar, cambia el tamaño de una tecla, crea una página y prueba deshacer y rehacer. Desplaza la pantalla desde el carril y comprueba que las teclas no cambian.
2. Recarga sin guardar y recupera el borrador. Cambia permisos desde la PC durante la edición y confirma que sigue disponible.
3. Guarda otro diseño desde la PC y después intenta guardar desde el móvil. Elige conservar la PC y revisa ambas copias desde el historial.
4. Exporta panel, página y perfil. Reimpórtalos y comprueba la vista previa, favoritos y recuentos. Prueba también una acción desconocida y un enlace inexistente.
5. Renombra un panel enlazado, elimina ese panel y comprueba que no se pueda confirmar sin elegir el destino o retirar las teclas. Deshaz y vuelve a guardar.
