# Luma Deck para Playnite

## Desde el sofá

La biblioteca de pantalla completa reúne juegos de PC y consolas emuladas en la misma fila de portadas. El número de la cabecera cuenta solo los resultados visibles. El fondo y el resumen cambian al mover la selección. Las tarjetas sin instalar llevan una flecha de descarga y las favoritas muestran un corazón.

| Control en la pantalla principal | Acción |
| --- | --- |
| L1 / R1, también marcados LB / RB | Cambiar de colección |
| Pulsar la palanca izquierda | Elegir una colección por su nombre |
| Pulsar la palanca derecha | Combinar condiciones de búsqueda |
| Y | Buscar |
| A | Abrir la ficha del juego |
| X | Iniciar o instalar según la ficha |
| Start | Opciones del juego |
| Back | Menú principal |

Las letras corresponden al esquema de Playnite. El mando físico puede llevar otras etiquetas. Si se configura el intercambio de acciones de inicio y detalles, se invierten A y X.

## Tiendas y plataformas

- **Instalados** muestra los juegos que Playnite reconoce como instalados y prioriza los usados recientemente. La biblioteca guarda la última colección elegida. Para consultar el catálogo completo regresa a **Todos**.
- **Epic**, **GOG**, **Steam** y **Xbox Game Pass** agrupan los juegos por su integración de biblioteca. Xbox Game Pass incluye también tus compras de Xbox. Las pestañas Xbox One y Xbox Series específicas de Luma se ocultan del carril, pero siguen en el catálogo de la palanca izquierda. Para ver, por ejemplo, solo los juegos instalados de Steam, entra en Steam, pulsa la palanca derecha y marca Instalados.
- **PC** y las consolas agrupan por plataforma. En el modo escritorio, agrega un emulador compatible y los juegos que tengas derecho a utilizar. Comprueba que cada ficha tiene asignada su plataforma y que el juego no está oculto. Al importar un juego, el complemento crea una colección para su plataforma si todavía no existe. Si cambias manualmente la plataforma de una ficha ya importada, actualiza la biblioteca o vuelve a abrir Playnite para añadir la colección.
- No se crean pestañas de consolas vacías por anticipado. Si quitas todos los juegos de una plataforma, la colección previamente creada se conserva. Puedes ocultarla en la configuración de filtros de Playnite.
- Al seleccionar desde el menú de palanca izquierda pueden aparecer algunos nombres originales en inglés. La barra de pestañas traduce los cuatro predeterminados sin modificar sus datos guardados.

## Mantenimiento

El tema y el complemento son locales a Playnite. Los juegos y las sesiones de las tiendas se conservan en su biblioteca. Desde los ajustes visuales de pantalla completa puedes elegir el tema original. Desde complementos, puedes desactivar «Luma Deck - Colecciones» para dejar de crear colecciones. Las existentes seguirán disponibles.

El diseño utiliza plantillas de Playnite 10.67 y sus controles de mando. No incluye emuladores, BIOS o juegos. [Controles de la vista principal](https://github.com/JosefNemec/Playnite/blob/10.67/source/Playnite.FullscreenApp/Controls/Views/Main.cs) y [guía de emulación](https://api.playnite.link/docs/manual/features/emulationSupport/emulationSupportOverview.html).
