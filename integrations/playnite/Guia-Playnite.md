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

## Aspecto y controles de la versión 1.3

El carrusel reúne ocho portadas por fila en pantalla completa. Mueve la selección para ver la ilustración del juego, la tienda y tu actividad. Pulsa **A** para abrir la ficha y **LB / RB** para consultar otros juegos sin regresar al carrusel. En la ficha, **A** ejecuta el botón que tiene el foco. Con **B** vuelves al nivel anterior. Los indicadores de Playnite se adaptan a tu asignación de botones.

- En **Menú → Configuración → Audio** puedes regular el ambiente y los efectos por separado. El perfil inicial deja el ambiente al 12 % y la interfaz al 38 %. Playnite se silencia en segundo plano. Para conservar solo los efectos, baja el volumen de fondo a cero.
- El complemento utiliza el panorama y el logotipo de la caché local de Steam cuando reconoce el identificador del juego. En el resto de la biblioteca muestra la información de Playnite. Para las fichas sin imágenes hay un paisaje ilustrado y una carátula alternativa con el nombre. Las imágenes de tu biblioteca se conservan.
- El perfil opcional de Controller Manager muestra avisos en pantalla completa. El nivel de batería depende del mando y del modo de conexión. Una desconexión no fuerza la pausa del juego.
- Para abrir una tienda, usa **Menú → Abrir Cliente de Tercero**. Las compras, avisos de seguridad y autorizaciones dependen de cada cliente. Es posible que sus ventanas pidan ratón o teclado.

## Discord

En **Menú → Extensiones → Discord** puedes abrir la aplicación, silenciar o activar tu micrófono y desactivar o activar el audio de voz. También se puede llegar desde las opciones de un juego. Abre primero el cliente estable de Discord para Windows y deja una única ventana. Si Discord está en la bandeja, utiliza **Abrir Discord**. La integración comprueba el foco antes de enviar los atajos predeterminados. El estado real del micrófono y del audio aparece en Discord.

La opción de presencia de Playnite envía el nombre del juego en ejecución a Discord. Para mantenerlo privado, desactiva la presencia de Discord en los ajustes de Playnite o deshabilita la publicación de actividad en Discord. El acceso a los controles de voz sigue disponible.

## Tiendas y plataformas

- **Instalados** muestra los juegos que Playnite reconoce como instalados y prioriza los usados recientemente. La biblioteca guarda la última colección elegida. Para consultar el catálogo completo regresa a **Todos**.
- **Epic**, **GOG**, **Steam** y **Xbox Game Pass** agrupan los juegos por su integración de biblioteca. Xbox Game Pass incluye también tus compras de Xbox. Las pestañas Xbox One y Xbox Series específicas de Luma se ocultan del carril, pero siguen en el catálogo de la palanca izquierda. Para ver, por ejemplo, solo los juegos instalados de Steam, entra en Steam, pulsa la palanca derecha y marca Instalados.
- **PC** y las consolas agrupan por plataforma. En el modo escritorio, agrega un emulador compatible y los juegos que tengas derecho a utilizar. Comprueba que cada ficha tiene asignada su plataforma y que el juego no está oculto. Al importar un juego, el complemento crea una colección para su plataforma si todavía no existe. Si cambias manualmente la plataforma de una ficha ya importada, actualiza la biblioteca o vuelve a abrir Playnite para añadir la colección.
- No se crean pestañas de consolas vacías por anticipado. Si quitas todos los juegos de una plataforma, la colección previamente creada se conserva. Puedes ocultarla en la configuración de filtros de Playnite.
- Al seleccionar desde el menú de palanca izquierda pueden aparecer algunos nombres originales en inglés. La barra de pestañas traduce los cuatro predeterminados sin modificar sus datos guardados.

## Mantenimiento

El tema y el complemento son locales a Playnite. Los juegos y las sesiones de las tiendas se conservan en su biblioteca. Desde los ajustes visuales de pantalla completa puedes elegir el tema original. Desde complementos, puedes desactivar «Luma Deck - Colecciones» para dejar de crear colecciones. Las existentes seguirán disponibles.

El diseño utiliza plantillas de Playnite 10.67 y sus controles de mando. No incluye emuladores, BIOS o juegos. [Controles de la vista principal](https://github.com/JosefNemec/Playnite/blob/10.67/source/Playnite.FullscreenApp/Controls/Views/Main.cs) y [guía de emulación](https://api.playnite.link/docs/manual/features/emulationSupport/emulationSupportOverview.html).
