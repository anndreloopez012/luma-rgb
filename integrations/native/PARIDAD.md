# ¿Puede el lanzador nativo sustituir a la biblioteca clásica?

> **Estado de la migración.** La nueva [prueba WPF](README.md) ya ejecuta el carril clásico con su propio motor. En esta rama A consulta la ficha, X juega o pide confirmar una instalación, ↑ alterna Favoritos y B abre el menú. En la cuadrícula hay 24 títulos por página, A abre la ficha y X alterna el favorito o borra al escribir. Falta validar la experiencia completa y corregir las diferencias restantes antes de considerar una sustitución.

Este documento conserva la comparación de partida entre Luma Deck y la interfaz WinForms de 16.0, previa al trabajo WPF. Las columnas que describen aquella interfaz sirven para localizar pérdidas de funcionalidad. Consulta los [resultados de WPF](README.md#validación) para saber qué se ha recuperado. La referencia de uso diario sigue siendo Luma Deck sobre Playnite.

Las fuentes de comparación son la [guía de controles](../playnite/Guia-Playnite.md), el [contrato de integración](../playnite/README.md) y el código de la rama experimental. Los recorridos son pruebas de aceptación, incluidas las que aún quedan pendientes.

## Registro actual de la prueba nativa

La [validación 179](VALIDACION-179.md) incorpora la biblioteca en primer plano con un juego minimizado, la vuelta al mismo proceso, el cierre desde los paneles y una instalación real en una segunda máquina de Windows sin Playnite.

El [laboratorio local](README.md#comprobar-juegos-y-mandos-locales) comprobó inicio, ventana de Unity, cierre normal y retorno con dos juegos de GOG, sin cargar ensamblados de Playnite. Se verificaron dos mandos físicos independientes en la cuadrícula y dos canales XInput simultáneos durante ambos juegos. En [la prueba interactiva](../../tests/native/CoopLab.cs) se exige una observación adicional de la incorporación de los jugadores. En la sesión de Overcooked! 2 se midieron dos entradas físicas independientes. El usuario confirmó control individual de los chefs. El registro de entradas por sí solo no identifica personajes. Queda pendiente reproducir de principio a fin la incorporación en una misma ejecución, sin esperas de carga ni salidas inesperadas. Las pruebas de clientes con sesión, superposición, emulación y transmisión siguen teniendo criterios propios.

| Recorrido | Evidencia en esta rama | Por verificar |
| --- | --- | --- |
| 01–05 · Biblioteca | XAML común, comprobación de botones y foco, cuadrícula, lectura, presentación en siete tamaños, [comparador](review.html) | Igualdad de píxeles y demás pantallas con capturas equivalentes y distintos DPI |
| 06 · Partida | [Proceso y retorno](ClassicSession.cs), [paneles](ClassicDesktop.cs) y [ventana sin foco](ClassicWindowChecks.cs), [sesión privada](ClassicGameLab.cs) y [ejecutable en máquina limpia](../../tests/native/HostedLibrary.cs) | Lanzadores intermedios, cierre con ambos mandos físicos, suspensión y reanudación reales |
| 07–09 · Tiendas y familia | [Índice separado](ClassicOwnership.cs), [instalador](ClassicInstall.cs), [Continuar jugando](ClassicContinue.cs) y [colecciones](ClassicSmart.cs), [persistencia entre procesos](ClassicPersistenceLab.cs) y [catálogos públicos](ClassicServiceLab.cs), [comparación por proveedor](ClassicCatalog173.cs) y [recuperación de la biblioteca](ClassicLibraryRecovery.cs) | Sincronización sin exportación, compras no instaladas y cuentas reales |
| 10–12 · Consolas | [Moonlight](ClassicRemote.cs), [propuesta de servidor](ClassicRemoteHost.cs), [partidas](ClassicSaves.cs), [conflictos de volumen](../../tests/native/SaveLab.ps1), [retorno de procesos de prueba](ClassicRemoteProcessLab.cs) y [ocho sesiones de entrada](ClassicPadFeed.cs) con [indicadores de prueba](ClassicSeats175.cs) | Red local, emparejamiento, mandos físicos, USB y sincronización real |
| 13–14 · Hub | Filtros del catálogo, devolución de solicitudes, identidad de proceso, portadas e insignias y [pruebas de actividad por perfil](ClassicHubLab.cs) y [actualización móvil](../../tests/native/Hub175.cjs) | Móvil enlazado, juego en ejecución y perfiles reales |
| 15–17 · Comunidad | Importación opcional de logros, filtros de amigos, lector de tienda y guía visual con WebView2 sin conexión, consulta pública de guías de Steam en español | Sesiones, actividad de amigos, progreso e invitaciones reales por proveedor |
| 18 · Ambiente | Introducción, diez escenas y tres paisajes anteriores, preferencias y señal de luz temporal | Medir transiciones, RGB físico, sonido y recuperación al cambiar el foco |

Las pruebas sintéticas se repiten con los [comandos de compilación y validación](README.md#compilar-sin-instalar). Un registro positivo de esas pruebas nunca habilita la actualización de la instalación en uso.

### Alcance de las comprobaciones recientes

- El [ensayo del Hub](../../tests/native/HubLoop175.cjs) usa HTTPS y un navegador reales con datos de prueba. La vinculación física por cámara sigue pendiente.
- La [ficha nativa](ClassicDetails.cs) comparte las curvas del título, contenido y acciones del tema clásico. Las vistas secundarias carecen de capturas clásicas equivalentes para certificar la igualdad visual.
- La [recuperación voluntaria](ClassicInstallRecovery176.cs) se comprueba sin instalar juegos. Las fichas importadas no cuentan en la medida del catálogo desde cero.
- Los [mapas de Eden](../../tests/native/EdenPadsLab.ps1) se prueban con entradas SDL sintéticas. La prueba de identificación de los binarios es independiente de la prueba dentro de un juego.
- Los [juegos GOG](../../tests/native/OwnedLab.cs) se comprueban en un escritorio privado. Los comandos internos de ambos paneles no demuestran que la superposición tenga el foco en el escritorio interactivo.

## Inventario histórico de la versión WinForms anterior

### Lo primero que debe poder hacer quien juega

El objetivo es recorrer **Instalados → ficha → logros → volver → jugar → menú lateral → regresar a la misma portada** con un mando, sin aprender otra distribución de botones ni perder la selección.

| Acción | Experiencia clásica | Situación del motor experimental y trabajo pendiente |
| --- | --- | --- |
| 01 · Elegir una portada | A abre la ficha, X juega o instala, ↑ cambia el favorito y B abre el menú. Se respeta la inversión de A y X si está configurada. | A lanza, X cambia el favorito, ↑ sube a la cabecera, Back abre la ficha y B puede cerrar la ventana. Unificar los mandos, sus etiquetas y el comportamiento del ratón. |
| 02 · Recorrer una colección | Diez portadas y **Ver todos**. La cuadrícula tiene 24 juegos por página. LB/RB o los gatillos cambian de página. B recupera el punto de entrada. | Hay diez portadas y acceso a la cuadrícula de 16. LB/RB cambian de categoría incluso dentro de la cuadrícula. Los gatillos alternan las vistas. Faltan la paginación clásica y el retorno exacto tras buscar. |
| 03 · Buscar y filtrar | Y abre el teclado. La cuadrícula conserva la colección. Biblioteca permite buscar en todo el catálogo. L3 elige una colección y permite identificar sus iconos. | El teclado admite búsqueda sin tildes. Al confirmar salta a Todos o Instalados. Separar búsqueda local y global, recuperar el filtro anterior y ofrecer iconos o nombres. |
| 04 · Reconocer un juego | La portada incorpora la cinta de origen y el progreso disponible. El fondo y el logotipo identifican el título. Una colección vacía deja libres las categorías. | Hay cintas, favoritos, indicadores de instalación y fondo alternativo. Faltan el logotipo del juego, insignias en las portadas y equivalencia visual de categorías. Revisar nombres largos y el último favorito eliminado. |
| 05 · Leer una ficha | Se recorren la descripción y la imagen con el mando. Las acciones permanecen accesibles. LB/RB cambian de juego. Y abre Logros. | La ficha ofrece portada, título, historial disponible y una lista de acciones. Faltan la lectura completa, información editorial verificable, el cambio de título sin salir y el acceso directo con Y. |
| 06 · Lanzar y regresar | Se ve el arte del juego mientras arranca. Los paneles temporales conservan el contexto. Tras cerrar vuelve la biblioteca, salvo que la persona haya elegido otra ventana. | El motor vincula un proceso con su hora de creación y revisa el foco al terminar. Comprobar con clientes intermedios, emuladores, cancelación, suspensión y cierre desde el panel. Falta la presentación clásica del lanzamiento. |

**Dónde contrastarlo** · [Carril y cuadrícula](../playnite/Gallery131.cs), [controles de ficha](../playnite/DetailsInput.cs), [categorías](../playnite/Categories.cs), [arranque](../playnite/Launch.cs) y [reanudación](../playnite/Resume145.cs). Del lado experimental, [entrada y filtros](../../src/Desktop/NativeView159.cs), [dibujo](../../src/Desktop/NativeArt159.cs), [paneles](../../src/Desktop/NativePanel160.cs), [acciones](../../src/Desktop/NativeHub160.cs) y [sesión](../../src/Desktop/NativeSession159.cs).

### Biblioteca, partidas y dispositivos

| Acción | Lo que hay que conservar y cómo comprobar la diferencia |
| --- | --- |
| 07 · Reunir las compras | La clásica usa las bibliotecas que la persona vinculó. La experimental detecta instalaciones, consulta catálogos locales disponibles e importa una copia previa con confirmación. Comprobar por tienda e identificador las compras sin instalar, títulos ocultos, ediciones, demos y juegos retirados. Una entrada en caché no acredita una licencia vigente. |
| 08 · Instalar con el mando | La clásica muestra destinos, estado y espacio libre. Epic con Legendary admite elegir unidad y carpeta. Steam y GOG pueden pedir confirmación en su cliente. La experimental delega solicitudes a clientes y ofrece la vía de Windows para Xbox. Faltan el selector de Epic, el seguimiento conjunto y el puntero limitado a diálogos compatibles. |
| 09 · Usar varios jugadores | La clásica admite hasta ocho perfiles, avatar, preferencias y **Continuar jugando**. La experimental ofrece cuatro perfiles con favoritos, recientes y tiempo. Faltan la selección de avatar, los demás espacios y las colecciones inteligentes. Los perfiles locales no cambian las cuentas de las tiendas. |
| 10 · Jugar en una consola emulada | El motor experimental ya lee entradas administradas, identifica la plataforma y delega el arranque al módulo instalado. Falta igualar la gestión desde la propia biblioteca y explicar qué ocurre si falta un módulo, un archivo o el volumen de partidas. Comprobar dos mandos y sus plazas por separado. |
| 11 · Llevar partidas de Epic y GOG | La clásica permite asociar carpetas y comprobar las copias portátiles antes de lanzar. En el recorrido experimental de juego de PC falta acreditar la misma protección. Probar con datos de ensayo y una unidad ausente. Nunca sustituir un guardado sin resolver un conflicto. |
| 12 · Jugar con Moonlight | La clásica muestra los juegos publicados, la cinta MOONLIGHT y el último catálogo válido si falla la actualización. El lanzador experimental no ofrece una colección equivalente. Probar escritorio y portátil, excluir transmisiones de los instalados locales y comprobar que la sesión se registra en el equipo correcto. |
| 13 · Continuar desde el móvil | La clásica emite una copia de la biblioteca y su actividad. La experimental publica un catálogo en memoria con el perfil activo y excluye ejecutables locales añadidos a mano. Verificar favoritos, imágenes, historial y tiempo desde la bandeja. El móvil no debe recibir rutas, argumentos, notas ni credenciales. |
| 14 · Consultar el juego sobre la partida | El panel clásico puede recibir descripción, notas, imágenes y logros. El adaptador experimental entrega título, tienda, imagen y un acceso a guías de Steam cuando procede. Faltan los datos ampliados y conservar la plataforma de la consola, pues `NativePc159` usa «PC (Windows)». |

**Dónde contrastarlo** · [Mi consola](../playnite/Console90.cs), [instalaciones](../playnite/InstallDesk90.cs), [Epic](../playnite/Legendary.cs), [jugadores](../playnite/Players120.cs), [colecciones](../playnite/Smart145.cs), [módulos](../playnite/Modules110.cs), [biblioteca compartida](../playnite/Library70.cs) y [partida activa](../playnite/ActiveGame156.cs). En el experimento, [detección](../../src/Desktop/NativeLibrary159.cs), [compras](../../src/Desktop/NativeStores160.cs), [clientes](../../src/Desktop/NativeStores160Clients.cs), [Xbox](../../src/Desktop/NativeStores160Xbox.cs), [importación](../../src/Desktop/NativeHistory159.cs), [perfiles](../../src/Desktop/NativePlayers160.cs), [emuladores](../../src/Desktop/NativeEmu159.cs) y [catálogo móvil](../../src/Desktop/NativeShelf160.cs).

### Lo que da identidad a Luma

| Acción | Diferencia que conviene resolver |
| --- | --- |
| 15 · Revisar logros | La clásica usa Steam y SuccessStory cuando hay datos. X filtra y A amplía el logro. La experimental consulta cachés de Steam y GOG, muestra insignias disponibles y ofrece accesos al proveedor. Para Epic y Xbox faltan recuentos equivalentes dentro de la ficha. Conservar los logros secretos ocultos y distinguir «sin datos» de cero conseguidos. |
| 16 · Ver amigos y abrir guías | La experimental ofrece contactos locales de Steam, consulta explícita de estados públicos, presencia opcional de Discord y lectura de guías de Steam. Faltan filtros de amigos en partida, avisos comparables y los accesos de voz. Las invitaciones se confirman en el proveedor. Una lista privada debe mostrarse como no disponible. |
| 17 · Consultar la tienda | La clásica separa precio, regalos, ofertas y páginas. En la experimental, Tienda conduce al catálogo por instalar o a la lista de proveedores. Separar descubrimiento y descargas. Mostrar mercado, moneda y origen cuando existan datos. Una consulta durante la partida debe permitir volver al juego sin lanzar otro. |
| 18 · Personalizar ambiente y sonido | El experimento tiene una escena animada y tráilers locales o de Steam con permiso. Música y Fondos desembocan en los mismos controles de vídeo. Faltan la elección de paisajes, la rotación de diez escenas, la luz ambiental vinculada, la introducción y el control independiente de música propia por juego y efectos. Respetar silencio, pérdida de foco y reducción de movimiento. |

**Dónde contrastarlo** · [Logros](../playnite/CenterAwards.cs), [amigos](../playnite/CenterSocial.cs), [tienda](../playnite/CenterShop.cs), [fondos](../playnite/Orbit120.cs) y [música](../playnite/CenterMusic.cs). En el experimento, [proveedores](../../src/Desktop/NativeCommunity160.cs), [amigos](../../src/Desktop/NativeCommunity160Friends.cs), [guías e insignias](../../src/Desktop/NativeFeed160.cs), [escena](../../src/Desktop/NativeMedia160Scene.cs) y [vídeo](../../src/Desktop/NativeMedia160.cs).

## Cómo aceptar una versión candidata

Usar una colección de ensayo idéntica en ambos lanzadores y guardar el resultado de cada recorrido como **pasa**, **falla** o **sin probar**. Anotar la versión, la resolución, el mando, la tienda y el paso exacto donde se pierde la equivalencia. Las capturas deben excluir datos personales.

1. **Primero, comparar sin iniciar juegos.** Preparar categorías con 0, 1, 10, 11 y 299 títulos. Incluir portadas ausentes, títulos largos y dos ediciones del mismo nombre. Recorrer del noveno juego al décimo y a Ver todos. Llegar a la última página, buscar sin tilde, abrir ficha, consultar logros y retroceder. Cada B debe recuperar el foco del nivel anterior.
2. **Después, comprobar la presentación.** Comparar las mismas pantallas en 1280 × 720, 1280 × 800 y 1920 × 1080. Revisar texto completo, foco, proporciones, etiquetas del mando, mensajes vacíos y movimiento reducido. En WPF probar también los estados sin imágenes, sin red y sin datos de tienda.
3. **Validar los datos con perfiles desechables.** Alternar dos jugadores, marcar favoritos distintos e iniciar una sesión desde el móvil con el escritorio en bandeja. Abrir y cerrar la biblioteca durante la partida. El tiempo debe sumarse una sola vez al jugador original y conservarse tras reiniciar.
4. **Probar en un equipo de ensayo.** Abrir un juego, un emulador y una transmisión por separado. Revisar Home, Home + LB, volver con B, cerrar desde el menú y regresar a la portada. Cambiar a otra aplicación antes de cerrar el juego y verificar que conserva el foco. Cancelar una instalación en cada proveedor sin confirmar compras ni acuerdos.
5. **Demostrar independencia.** Ejecutar el experimento en un entorno aislado sin Playnite ni su SDK. Probar también la importación voluntaria desde una copia de ensayo. Inspeccionar dependencias de controles, recursos, convertidores y órdenes de WPF. Verificar que la prueba no cambia el arranque, las asociaciones, los perfiles ni la instalación clásica.

### Pruebas existentes para reutilizar

- **Clásica** · [Galería](../playnite/GalleryTests.cs), [ficha](../playnite/DetailsTests.cs), [centro](../playnite/CenterTests.cs), [reanudación](../playnite/Resume145Tests.cs) y [jugadores](../playnite/Players120Tests.cs).
- **Experimental** · [Navegación](../../tests/NativeView159.cs), [recorridos y retorno](../../tests/NativeExperience160.cs), [tiendas](../../tests/NativeStores160.cs), [emulación](../../tests/NativeEmu159.cs), [comunidad](../../tests/NativeCommunity160.cs) y [vídeo](../../tests/NativeMedia160.cs).

Una prueba de dibujo permite revisar una pantalla. Para dar por resuelto un recorrido también hay que comprobar la entrada, los datos y el resultado al salir. Mientras siga pendiente una acción habitual, la experiencia clásica continúa como referencia y opción de uso diario.
