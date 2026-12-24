# Luma Deck 1.24.0 para Playnite

## Inicio Luma

Al abrir Playnite a pantalla completa con el tema y el complemento de Luma Deck, **Inicio Luma** aparece después de la presentación. Puedes navegar mientras se sincronizan los juegos. Los perfiles nuevos y los que todavía no tienen esta preferencia empiezan en Inicio. Se conserva cualquier valor guardado, incluido «No». Para cambiarlo, pulsa **X → RB → Abrir al iniciar Playnite**. El resumen de partida se activa por separado.

En **Inicio**, selecciona una portada y pulsa **A** para jugar. Pulsa la palanca derecha para ver la ficha o la izquierda para buscar. Desde la primera fila, **↑** lleva a **Biblioteca**, donde aparecen todos los juegos visibles sincronizados. **← →** recorre la cabecera y **↓** regresa al juego marcado.

- **Menú** a la izquierda abre el mismo panel que **B** desde las filas de Inicio. Desde allí accedes a tus juegos, amigos, tienda y al panel de control de Luma. En **Más en Playnite** encontrarás **Mi consola**, **Mi perfil**, **Música**, **Vista clásica** y **Ajustes de Playnite**.
- **Ajustes rápidos** a la derecha abre los controles del equipo. Para saltar directamente a ese panel con el puente de mando de Luma, mantén **Home** y pulsa **RB**.
- En la **Vista clásica** puedes regresar a Inicio con la palanca izquierda hacia arriba, **F2** o el logotipo de Inicio. La cruceta hacia arriba sigue marcando favoritos en el carril. Los botones de confirmar y volver pueden estar intercambiados.

Durante una partida, **Inicio**, **Biblioteca**, **Buscar** y **Amigos** permiten consultar la colección y el centro social. Si se confirma la ventana del juego, **X** desde las filas de Inicio vuelve a ella. El lanzamiento de otro juego y el cambio de jugador quedan bloqueados en esta vista. Las solicitudes de los paneles respetan Invitados, las ventanas de diálogo y los cambios de foco. [Guía de controles](Guia-Playnite.md#inicio-luma).

El arranque automático solo se intenta una vez, durante los primeros 20 segundos de carga de la vista. Si Xbox conserva el foco, prepara la pantalla sin activar Playnite. Respeta el modo escritorio, el inicio seguro, las solicitudes directas de juegos, la navegación ya iniciada y las ventanas de diálogo. Volver de una partida o cambiar de ventana no reinicia Inicio.

| Fila | Qué aparece |
| --- | --- |
| Continuar jugando | Hasta doce partidas disponibles de este jugador. Respeta las preferencias de favoritos y juegos locales. |
| Mis favoritos | Los del perfil activo, con los disponibles para jugar primero. |
| Jugar juntos | Juegos locales instalados con etiquetas de multijugador en la misma PC. Prioriza los que tienen cupo confirmado para los mandos detectados. |
| Por descubrir | Juegos locales sin partidas o marcados como pendientes. |
| Instalados recientemente | Instalaciones que Luma observó entre los últimos 48 eventos de actividad. |
| Logros pendientes | Juegos con un recuento conocido e incompleto de la cuenta, ordenados por los logros que faltan. |
| Mis consolas | Juegos asociados a emuladores, incluidos los que necesitan revisar su configuración. |
| En streaming | Títulos del catálogo de Moonlight en la edición portátil con el cliente de transmisión. |

Las filas vacías se ocultan. El diseño y las preferencias se guardan por jugador en `players120.json`. Las filas, el recuento de mandos y los límites de jugadores se calculan en memoria. El archivo que consume el Hub conserva su formato y alcance de cuenta.

**Invitados** es una vista de la biblioteca local. Oculta perfil, tiempo, actividad, favoritos, logros y avisos de amigos dentro de Inicio. Las partidas, las compras y la actividad continúan vinculadas a la cuenta habitual. Cualquier persona puede salir a la biblioteca. Los avisos de Windows, tiendas y otras extensiones siguen sus propios ajustes.

**Pruebas.** `test.ps1` incluye una biblioteca sintética y catorce vistas de Inicio en WPF. Comprueba la distribución con proporciones 16∶9, 16∶10 y 4∶3, los perfiles antiguos, la carga tardía, la búsqueda, los retornos, los avisos previos al lanzamiento, los invitados y el resumen. Los tonos se verifican como PCM en memoria. Para comprobar también los eventos de Playnite en una ventana aislada, ejecuta `$env:LUMA_NATIVE_GALLERY='1'` y después `.\test\SalonTests.exe` con una carpeta de salida existente como único argumento. Las pruebas no abren Playnite ni consultan tu colección.

### Enlace con los paneles de Luma

Luma Deck 1.24.0 y Luma 15.4 se comunican mediante eventos de Windows en la misma sesión de usuario. El complemento de pantalla completa escucha solo las diez rutas de navegación permitidas en `Local\Luma.Playnite154.*`. El evento manual `Playing` indica que hay un lanzamiento o una partida activa. El complemento envía `Menu` y `Quick` al grupo `Local\Luma.Panels154.*` y deja de navegar mientras `Visible` está activo. Los eventos no transportan rutas de archivos, comandos ni identificadores de juegos. Al salir de Playnite se liberan los receptores.

La cabecera muestra la ilustración panorámica local del juego cuando está disponible. Al desplazarte rápidamente, Luma espera a que te detengas antes de cargarla. La escena espacial se conserva para los juegos sin ilustración. El modo de bajo consumo y el modo OLED prescinden de esa capa.

### Horizonte orbital

En **Fondos y ambiente**, selecciona **Horizonte orbital** para ver la escena espacial al navegar por títulos sin paisaje propio. El material luminoso se calcula localmente en un hilo auxiliar. La biblioteca, la ficha y el lanzamiento comparten una textura transparente con distintas velocidades de rotación. Las estelas, el paso de la nave, la luz del disco y los reflejos del océano tienen ciclos independientes.

El modo de arranque con acentos personalizados combina los colores del jugador con esta escena cuando está seleccionada. El modo sin intro sigue disponible. Con alto contraste o animaciones desactivadas en Windows, el fondo queda quieto. Al cambiar de ventana o aparecer el arte del juego se detienen los relojes de la escena.

Para comprobar la animación usa PowerShell 7 en Windows. Tras compilar y ejecutar `test.ps1`, ejecuta `pwsh -STA -File preview151.ps1` en esta carpeta. El resultado de WPF queda en `build/review151` e incluye tres momentos de la intro y tres de la biblioteca. La prueba se ejecuta sin abrir Playnite ni reproducir sonido.

![Horizonte orbital de Luma, un disco iluminado sobre hielo azul](Cosmos.png)

**Horizonte orbital** usa una ilustración original creada para Luma con OpenAI ImageGen. [SteamArt.cs](SteamArt.cs) la carga una vez desde un recurso del complemento y comparte la misma textura entre ventanas. [cosmos.cjs](cosmos.cjs) genera los planos de estrellas, reflejos y trazos animados en WPF. [cover-motion.cjs](cover-motion.cjs) añade la transición de selección. El panorama y la cámara limitan sus animaciones a 24 fotogramas por segundo mientras tienen el foco. La prueba [validate-empty.ps1](validate-empty.ps1) comprueba el relevo entre la escena y las imágenes de juego y la parada al cambiar de aplicación.

La [galería de portadas](Guia-Playnite.md#ver-todos) muestra diez juegos y un acceso a todas las páginas de la colección. La tarjeta adicional nunca ocupa un registro del catálogo. [Gallery131.cs](Gallery131.cs) conserva la selección de Playnite y reutiliza sus plantillas, las cintas y los logros. La cuadrícula solo materializa las 24 portadas de la página visible.

La [prueba WPF](GalleryTests.cs) usa una colección sintética y cubre selección, búsqueda, regreso desde la ficha, colecciones vacías, cambios de filtro y la última página incompleta.

La fila navega por índice incluso si el control nativo aún no ha creado el contenedor de la décima portada. Para reproducir el caso de 299 juegos con el control y los eventos reales de Playnite 10.67, ejecuta `$env:LUMA_NATIVE_GALLERY='1'` y después `.\test\GalleryTests.exe` en un escritorio Windows tras compilar las pruebas. Los eventos solo llegan al proceso de prueba.

## Mi consola

[Guía de controles](Guia-Playnite.md#mi-consola) · [Pruebas de la consola](Console90Tests.cs) · [Contrato de biblioteca](Library70.cs)

Luma Deck 1.24.0 integra la colección de Playnite con las partidas, la instalación, los logros, la emulación y el diagnóstico para jugar a distancia. Mantiene el formato de biblioteca de Luma 8.0 para la aplicación de escritorio y el Hub.

| Vista | Acceso desde el mando |
| --- | --- |
| **Actividad** | Horas, logros y partidas recientes. Elige una fila para abrir la ficha de ese título. |
| **Colección** | Usa **X** para recorrer instalados, recientes, favoritos, por completar, emulación y todos. La portátil con Moonlight añade juegos en streaming. El mando recupera la selección del mismo juego tras actualizar la lista. |
| **Instalaciones** | Consulta el estado de las últimas solicitudes, el espacio libre o las opciones de cada tienda. |
| **Emuladores** | Selecciona una consola, abre un juego y comprueba la asociación que proporciona Playnite. |
| **Transmitir** | Comprueba el servidor local y si su catálogo incluye una entrada para Playnite. También permite abrir Moonlight desde esta PC si ya está instalado. |

La colección muestra páginas de 18 títulos. **Por completar** requiere contadores fiables y ordena los juegos por número de logros pendientes. La ficha reúne la portada, las horas, las partidas, el progreso y los accesos a comunidad, Discord, audio, tienda y transmisión. Si hay datos recientes de Steam Friends, una coincidencia exacta del nombre del juego permite indicar cuántos amigos lo están jugando. Es una referencia orientativa para ediciones con nombres iguales.

**Jugar** vuelve a consultar el GUID, proveedor, identificador comercial disponible y estado del juego en la base de Playnite. Al cerrar la ficha vuelve a comprobar el foco de la ventana antes de delegar el arranque al SDK. En emulación hace falta una acción de juego con emulador asociado. Las rutas de ROM, BIOS y ejecutables quedan en Playnite. El panel no valida las licencias ni la existencia de esos archivos.

### Sincronización local

En escritorio y pantalla completa el complemento escucha los avisos del SDK sobre juegos, plataformas, emuladores y actividad. Agrupa cambios durante 1,2 segundos y cede el hilo de interfaz al preparar los datos. Un único escritor valida imágenes, resuelve recuentos en segundo plano y sustituye de forma atómica `%LOCALAPPDATA%\LumaPC\Console\library.json`. El proceso de escritura evita entregar un JSON incompleto. Luma sigue mostrando la última copia al cerrar Playnite. Si Playnite está abierto, una nueva actualización puede reemplazarla.

- La versión 1 del contrato publica hasta 20 000 juegos visibles y 48 eventos recientes. El límite es de 16 MiB. Si se supera, primero se omiten las portadas. Dentro de la copia local, cada portada referencia un archivo existente de la carpeta de medios habitual de Playnite.
- Los tiempos están en segundos y las fechas en UTC. El valor −1 de logros indica ausencia de datos. Las estadísticas agregadas solo suman recuentos conocidos. La puntuación de Steam puede cambiar al cambiar la sesión.
- Los avisos sociales guardan un indicador genérico al mostrarse un aviso auténtico en Playnite. Se excluyen las pruebas de aviso, los alias y los chats. Los juegos ocultos o eliminados desaparecen del historial en la siguiente sincronización. El archivo no contiene parámetros de lanzamiento, perfiles privados, sesiones ni rutas a ejecutables.
- El historial nace de acontecimientos observados. Al arrancar por primera vez no se inventan eventos históricos. Los juegos conservan el tiempo total y la última actividad que ofrece Playnite. El estado de descarga depende de la operación conocida por Playnite, Legendary, los registros de transferencia de Steam o el instalador de Windows.
- Para diagnosticar la transmisión se comprueban las ubicaciones habituales de Winpollo, Sunshine y Moonlight. El estado de servicio se lee en Windows. El acceso al panel abre únicamente HTTPS en localhost si existe una configuración de puerto explícita. El usuario inicia las acciones desde el mando. No se cambian servicios, claves ni reglas de red.

## Colecciones administradas en Luma 11.0

La extensión usa la edición y los módulos guardados por el instalador en `HKCU\Software\LumaPC`. Solo una portátil con el cliente habilitado importa juegos en streaming. El servidor ofrece sus herramientas desde **Mi consola → Transmitir**. El gestor de emulación puede abrirse para añadir consolas después de instalar. [Guía paso a paso](Guia-Playnite.md#consolas-moonlight-y-partidas-de-luma-110).

- Los índices `stream.json` y `emulators.json` se leen en segundo plano desde `%LOCALAPPDATA%\LumaPC\Modules`. La extensión comprueba cambios cada seis segundos. Las actualizaciones de títulos usan lotes de 24 y el [SDK de Playnite](https://api.playnite.link/docs/api/Playnite.SDK.IGameDatabaseAPI.html).
- Cada entrada lleva `id`, `name`, `platform` y una `cover` local opcional. El índice admite hasta 20 000 entradas y 16 MiB. La identidad separa el origen del identificador. Un catálogo ilegible, duplicado o truncado no se interpreta como una lista vacía.
- Al actualizar la emulación, `previousName` identifica el título inicial y `generated` distingue un póster local de una carátula. El complemento guarda el último título importado, la referencia al póster y su huella SHA-256 en `emulator-art-111.json` dentro de su perfil. Una carátula nueva solo sustituye al póster si tanto la referencia como la huella siguen coincidiendo. Los nombres personalizados, las imágenes elegidas a mano, los favoritos y el tiempo de juego se conservan. Si falta el historial, solo se corrigen nombres que coincidan exactamente con `previousName` y se completan imágenes vacías.
- Los accesos usan acciones de archivo con [seguimiento del proceso original](https://api.playnite.link/docs/api/Playnite.SDK.Models.TrackingMode.html). El nombre del juego y el contenido del catálogo nunca se usan como comandos. Solo se invocan los gestores instalados con acciones previstas e identificadores validados. Las imágenes deben estar en una carpeta local de módulos o en la biblioteca de imágenes de Playnite.
- Una retirada del catálogo desactiva la ficha propia y permite recuperar su historial después. Las fuentes y plataformas existentes se reutilizan por nombre. Las cintas y pictogramas distinguen las 14 consolas y Moonlight.
- El módulo de partidas requiere `saves.json` y `Saves110.ps1`. Para Epic y GOG se invoca **Before** con el GUID interno de Playnite al iniciar y **After** al terminar. Un fallo de preparación cancela el arranque. La copia final se ejecuta en segundo plano e impide relanzar ese mismo juego durante la operación.
- El paquete independiente contiene exclusivamente el complemento, tema, licencias, documentación y huellas. Para regenerarlo ejecuta en esta carpeta `./build.ps1`, `./test.ps1` y `./package-deck.ps1` con PowerShell 7. El ZIP se guarda en `test`. Usa `-Destination` para elegir otra carpeta.

### Validación de la versión 1.20.0

Las pruebas de migración simulan una biblioteca de la versión anterior e incluyen correcciones sucesivas de títulos, edición manual de imágenes en el mismo archivo, sustitución de pósteres por carátulas y actualizaciones repetidas sin copias duplicadas.

La batería de `test.ps1` incluye `Library70Tests.cs` con exportación simulada, contrato JSON, contadores, privacidad, historial, ocultación, rutas de imágenes y perfiles de emulación. `CenterTests.cs` recorre 15 pestañas y 31 estados visuales. `Modules110Tests.cs` comprueba los 14 sistemas, las acciones Moonlight, las partidas, el orden de pestañas y las importaciones repetidas contra una base simulada del SDK. `Console90Tests.cs` valida 43 casos de identidad de edición, controles, progreso, privacidad, emulación y navegación. Los escenarios se ejecutan en memoria, sin abrir juegos, acceder a cuentas, instalar software o verificar una sesión remota.

## Apertura de juegos

La tarjeta y la pantalla de inicio iluminan elementos de la plantilla mediante opacidad. Así se puede iniciar el juego aunque WPF aún esté preparando el fondo. Los botones nativos de Playnite siguen disponibles. Si Windows tiene desactivadas las animaciones de cliente, el estado de lanzamiento se muestra fijo.

Al ejecutar `test.ps1`, `validate-launch-animation.ps1` prueba la transición en WPF de 32 bits, además de las composiciones estáticas. El caso crítico es conectar una vista visible antes de aplicar la plantilla. No basta con validar su XML.

## Instalación desde el mando

La ficha **Instalar** consulta el juego seleccionado. Abrirla no inicia descargas. Los permisos y las rutas dependen de cada proveedor. La [guía del sofá](Guia-Playnite.md#instalar-desde-el-mando) detalla los controles y los requisitos.

| Fuente | Quién decide el destino | Cómo se comprueba |
| --- | --- | --- |
| Epic con [Legendary 0.21.1](https://github.com/legendary-gl/legendary/tree/0.21.1) | El jugador elige disco y carpeta desde Playnite. Se priorizan las bibliotecas locales detectadas. | Manifest de la edición base, espacio disponible, carpeta nueva y ruta devuelta por Legendary. |
| Microsoft Store para PC | Windows usa la ubicación de aplicaciones. | Coincidencia exacta de paquete y producto en el catálogo regional, origen oficial de WinGet y registro local al terminar. |
| Steam | El diálogo de Steam elige y confirma la biblioteca. | Se muestran las bibliotecas registradas en `libraryfolders.vdf` y el estado de la descarga en el manifiesto ACF. |
| GOG | El cliente del juego gestiona la instalación. | Las carpetas se deducen de las instalaciones registradas y se muestran como referencia. |

**Continuar en…** usa el [método InstallGame de Playnite](https://api.playnite.link/docs/api/Playnite.SDK.IPlayniteAPI.html#Playnite_SDK_IPlayniteAPI_InstallGame_System_Guid_) tras comprobar el juego y la integración. Ese método admite el identificador de la ficha. La confirmación de la unidad corresponde al cliente. Las rutas informativas no modifican sus archivos de configuración.

En Epic se consulta la preferencia local `DefaultAppInstallLocation` y las ubicaciones de `LauncherInstalled.dat`. Solo se proponen carpetas locales en discos fijos. Se excluyen enlaces, ubicaciones ocultas, carpetas protegidas y rutas de otros usuarios. Si la preferencia no cumple esas condiciones se muestra una sugerencia distinta. La instalación crea una subcarpeta con el identificador del juego. Se reserva 1 GiB de margen y se vuelve a comprobar el destino al comenzar.

Las pruebas de `CenterTests.cs` usan discos, tiendas y juegos de ejemplo. Cubren el cambio de disco, la cancelación y la selección de carpeta, el espacio insuficiente, los identificadores y el rechazo de rutas inseguras. `InstallPointerTests.cs` comprueba las restricciones del puntero sin enviar entradas reales. Para regenerar capturas después de ejecutar `build.ps1` y `test.ps1`, usa una carpeta de salida local.

```powershell
New-Item -ItemType Directory -Path .\test\installs65 -Force
.\test\CenterTests.exe .\test\installs65
```

### Seguimiento al volver a Playnite

- Al delegar una solicitud, Luma pasa al panel **Instalaciones** y guarda una referencia temporal al juego y su proveedor. La referencia impide volver a solicitar la misma instalación mientras se espera confirmación. Se guardan hasta 12 solicitudes en memoria durante la sesión. Las operaciones nuevas sustituyen entradas terminadas cuando falta espacio.
- Cada cinco segundos se comprueban las solicitudes activas. Se distingue **En espera** de las transferencias confirmadas. Si transcurren tres minutos sin datos se muestra **Por confirmar**. El seguimiento se limita a doce horas. Estos plazos solo afectan al panel. Las descargas pertenecen al cliente que las procesa.
- Steam indica bytes, preparación o pausa cuando su manifiesto local coincide con el juego. GOG aporta indicios de instalación si su registro de 32 o 64 bits apunta a una carpeta local con metadatos o ejecutable. Una copia local se etiqueta **En disco** hasta que Playnite la confirma. El panel carece de un porcentaje comprobable para Galaxy.
- Cuando el usuario activa el puntero en un instalador compatible, **LT** solicita volver a la ventana existente de Playnite. Windows decide si concede el foco. Si cambian el cliente, la ventana o su título, se desactiva el puntero. La sesión caduca a los tres minutos. Las compras y autorizaciones siguen siendo responsabilidad del usuario.

### Xbox y Microsoft Store

El instalador directo admite un identificador comercial de doce caracteres o una familia de paquete. Para ofrecer **Instalar** exige una edición única del catálogo regional con título, producto y familia coincidentes y un manifiesto compatible exclusivamente con Microsoft Store. La comprobación se repite antes de solicitar la instalación mediante [WinGet](https://learn.microsoft.com/es-es/windows/package-manager/winget/install). Se usa el instalador registrado de Windows, origen `msstore`, identificador exacto y modo sin interacción. Se omiten las opciones de aceptación automática y actualización.

Windows elige el destino y puede requerir una licencia, permisos, acuerdos o el cliente Xbox. Si la oferta es ambigua, cambia el contrato de las consultas de catálogo o se produce un error, el jugador puede elegir expresamente **Continuar en Xbox**. El registro local del paquete y el identificador original se verifican antes de actualizar Playnite. La aplicación no compra productos, altera manifiestos ni cambia bibliotecas predeterminadas.

## Categorías y portadas

En **Menú → Configuración**, pulsa el botón indicado junto a **Categorías** para alternar entre nombres e iconos. La fila se centra automáticamente al cambiar de vista. El complemento guarda la preferencia en `categories.txt` dentro de su carpeta de datos de Playnite y mantiene la selección, el orden y los filtros nativos. Cada portada lleva una cinta independiente con la tienda. Para activar ambas opciones actualiza el tema y el complemento juntos.

Las pruebas de `validate-categories.ps1` se ejecutan como parte de `validate-seal.ps1`. Instancian la barra, las portadas y la cabecera de ajustes en memoria. Comprueban el centrado al alternar vistas, el desplazamiento en una ventana estrecha, los colores y el reciclaje de portadas de distinta procedencia. Con `$env:LUMA_RAIL_PREVIEW='1'` puedes guardar las vistas de prueba en `test/`.

## Varios mandos en Playnite

Cuando Luma publica `mando64.grupo`, Playnite aplica los mapas al grupo de mandos físicos ya abiertos, sin inicializar otra biblioteca de entrada. Cada línea contiene un GUID de modelo SDL de 32 caracteres hexadecimales, un espacio y una permutación de ABXY. Se admiten hasta 16 líneas. El archivo no contiene números de serie. Dos entradas iguales de un mismo modelo comparten el mapa. Ante calibraciones incompatibles se conserva la distribución original de ese modelo. La actualización espera a que se suelten los cuatro botones frontales de todas las unidades afectadas. El complemento omite los mandos virtuales que reconoce y recupera el mapa original al retirar el modelo del grupo. Si falta el archivo se utiliza la selección individual de las versiones anteriores de Luma.

## Páginas, mandos y diseño

En [Tienda → Páginas](Guia-Playnite.md#páginas-y-visor-con-mando) hay once accesos a catálogos gratuitos y bundles. El visor integrado usa las bibliotecas de Chromium que ya incluye Playnite 10.67. Luma Hub comparte los colores de interfaz, las leyendas y la distribución seleccionada de un mando compatible.

## Inicio y transición al juego

Esta versión incorpora una apertura animada, los iconos de logro disponibles, áreas independientes para Conectados, Configuración y Discord, y una vista de instalación que distingue las capacidades de cada proveedor. Actualiza juntos el tema y el complemento. El perfil conserva Playnite detrás del juego en pantalla completa. El estado y el botón de cierre pertenecen a Playnite. La escena muestra el arte del juego que se inició y utiliza las imágenes de la biblioteca si faltan los recursos de Steam.

Durante los primeros ocho segundos de un inicio en Luma, la extensión puede minimizar una sola vez el cliente que pase al primer plano en el mismo monitor. Comprueba la ruta del ejecutable, la ventana, el título y la ausencia de otra interacción. Solo admite las ventanas principales reconocidas de Steam, Epic, GOG y Xbox y títulos explícitos de inicio de Steam para ese juego. Deja pasar los diálogos con propietario, los avisos desconocidos y otras aplicaciones. Se detiene al comenzar el juego, cancelar, cerrar o cambiar de ventana. Una ventana pequeña con el título genérico Steam puede seguir apareciendo. La extensión no acepta diálogos, altera accesos directos ni instala servicios.

La validación de inicio instancia la portada completa y comprueba la plantilla de lanzamiento en ocho combinaciones de tamaño y recursos. Ejecuta **test.ps1** después de **build.ps1** en Windows con Playnite 10.67 instalado.

Tema opcional de pantalla completa y complemento de colecciones. El tema aprovecha los controles de Playnite para mantener la navegación por mando, la búsqueda, las fichas y las acciones de los juegos.

La cabecera indica cuántos títulos coinciden con la selección. Los botones superiores del mando recorren las pestañas y la palanca izquierda abre la lista completa. El resumen muestra la última partida, el tiempo jugado, la primera plataforma asignada y el origen. Consulta la [guía de controles y emulación](Guia-Playnite.md).

## Modo consola para Luma Hub

La [guía del instalador opcional](../../installer/Playnite.md) explica cómo preparar el bundle y el primer arranque. Consulta los [controles de instalación desde el sofá](Guia-Playnite.md#instalar-desde-el-mando). La vista de instalación conserva los botones configurados en Playnite. Consulta la disponibilidad por tienda antes de instalar. Para el mando, abre la pantalla Mando en Luma Hub.

El botón de configuración de Steam Friends solicita los ajustes de Playnite en el escritorio. La solicitud local caduca en dos minutos y se consume una sola vez. No contiene información de la cuenta. Steam Friends mantiene su propia sesión. El aviso de ejemplo verifica la entrega del complemento sin simular una conexión en la lista de amigos.

## Requisitos

- Windows x64 con PowerShell 7.5 o posterior, Windows PowerShell 5.1 y .NET Framework 4.8, incluidas las herramientas de compilación de C# y WPF de 32 bits.
- Playnite 10.67 instalado por usuario en `%LOCALAPPDATA%\Playnite`, con datos en `%APPDATA%\Playnite`. Abre la biblioteca y la pantalla completa al menos una vez para crear los archivos de configuración. Se comprueba la existencia de la base de colecciones. Una instalación portátil o con biblioteca en otra ruta necesita adaptación.
- Node.js para generar el tema. El generador solo usa módulos del propio Node. No descarga dependencias.

El repositorio contiene el generador, las plantillas originales de Luma y el código del complemento. Durante la compilación se leen los controles de [Playnite 10.67](https://github.com/JosefNemec/Playnite/tree/10.67/source/Playnite.FullscreenApp/Themes/Fullscreen/Default) y el SDK instalados en el equipo. Los recursos resultantes y los ensamblados de terceros usados por las pruebas quedan fuera del control de versiones.

## Compilación y validación

Ejecuta en PowerShell 7 desde esta carpeta, como el usuario de Playnite.

```powershell
.\build.ps1
.\test.ps1
```

El primer comando compila el complemento y genera el tema, junto con un inventario SHA-256. El inventario sirve para detectar cambios locales desde la compilación. El segundo comando comprueba lo siguiente sin arrancar Playnite ni modificar la biblioteca real.

- Nueve comprobaciones de colecciones con ejemplos del SDK. Incluyen instalación, tiendas, plataformas con y sin juegos, títulos ocultos y sincronizaciones sucesivas.
- Siete comprobaciones del orden, migración de Xbox, conservación de filtros personalizados y estabilidad entre sincronizaciones.
- Carga de 32 diccionarios XAML para las 14 vistas de pantalla completa y sus controles, validación de los estilos de WPF y comprobación de los controles obligatorios.
- Medición de doce rótulos representativos con la fuente del tema. La tira conserva el desplazamiento horizontal para colecciones adicionales.
- Cuatro pruebas de los atajos de voz y del foco. Las pruebas de arte crean una caché local simulada, comprueban el contraste y descartan las respuestas de selecciones anteriores.
- Ensayo de instalación, reversión de la configuración simulada y actualización exclusiva del tema.

No continúes si falla alguna prueba. Las carpetas generadas son locales. Compila de nuevo después de cambiar de versión de Playnite, ya que su estructura de controles puede variar.

## Instalación opcional

Cierra Playnite desde su menú, espera a que finalice la importación y ejecuta lo siguiente.

```powershell
.\manage.ps1 -Action Install
```

Este comando guarda una copia local de la configuración de pantalla completa y de los filtros en `%LOCALAPPDATA%\LumaConsole\Playnite-6`. Instala el tema y el complemento en las carpetas del usuario. Activa el carrusel horizontal, el reloj, la navegación con mando, el fondo de la ficha y la carga de carátulas. Configura ocho columnas, volumen ambiental al 12 %, efectos al 38 % y silencio en segundo plano. Conserva la disponibilidad del botón guía para Windows.

Arranca Playnite en pantalla completa y, después de que aparezca la biblioteca, verifica los recursos y el registro del complemento.

```powershell
.\manage.ps1 -Action Verify
```

Comprueba que el registro contiene `Luma Deck 1.24.0` y, al abrir Inicio automáticamente, `Luma · Inicio automático`. Entra y sal de una ficha. Pulsa **B** desde las filas de Inicio y elige **Más en Playnite → Vista clásica** para ir al carril, donde los botones superiores recorren las pestañas. En la primera sesión el carril selecciona Recientes cuando no había una colección activa y existen juegos instalados visibles. Cada tienda corresponde a una integración con juegos visibles. Las pestañas de plataformas se crean a partir de los identificadores asignados a los juegos por Playnite. Una compra en Xbox puede tener varias plataformas. Las pestañas de consolas vacías no aparecen por anticipado.

El complemento registra colecciones nuevas mediante la [API de Playnite](https://github.com/JosefNemec/Playnite/blob/10.67/source/PlayniteSDK/Models/FilterPreset.cs). Se ejecuta al abrir la aplicación, al actualizar la biblioteca y cuando se agregan o quitan juegos o plataformas. Respeta las colecciones existentes. No elimina una pestaña si el usuario quita su último juego. Si solo deseas ocultarla, edita su visibilidad en Playnite. Al eliminarla puede volver a crearse en la próxima sincronización.

## Actualizar desde una versión anterior

Con el resultado de la compilación ya probado, cierra Playnite, espera a que termine la sincronización y ejecuta en PowerShell 7.5 o posterior.

~~~powershell
.\collections-update.ps1
.\theme-only.ps1
.\cinema-layout.ps1
.\cinema-layout.ps1 -Apply
~~~

El último comando ajusta la fila a ocho columnas, quita el desenfoque general y deja el oscurecimiento en 3. Respeta los ajustes de sonido de la instalación anterior. El tema y el complemento se pueden actualizar de forma independiente. Para ver el arte local de Steam se necesitan ambos. Si falta el complemento se conserva el título de texto. Las copias anteriores se guardan por separado en las carpetas con prefijo «orden», «tema» y «cine» dentro de %LOCALAPPDATA%\LumaConsole\Playnite-6.

## Servicios del Centro del juego

Instala el tema y el complemento de colecciones 1.7 juntos para usar el centro desde la ficha. El desplazamiento funciona con la cruceta, ambas palancas, los gatillos y la rueda. El controlador se enlaza a la ficha de Luma. Respeta las animaciones de Windows y deja los controles del carrusel en manos de Playnite. El centro usa el esquema Xbox estándar y recupera el foco al salir. Consulta la [guía de vinculación y controles](Guia-Playnite.md#centro-del-juego).

### Preparación opcional

1. Descarga los archivos `.pext` originales de [SuccessStory 3.7.1](https://github.com/Lacro59/playnite-successstory-plugin/releases/tag/v3.7.1) y [Steam Friends Fullscreen 2.0](https://github.com/Mike-Aniki/Steam_Friends_Fullscreen/releases/tag/v2.0) en una carpeta local llamada `paquetes`. Conserva los nombres de publicación.
2. Ejecuta la primera orden para validar los paquetes. Con Playnite cerrado ejecuta la segunda. En este ejemplo, GT es Guatemala. Puedes utilizar otro código ISO de país de dos letras. Si se omite, se usa la región de Windows.
3. Abre Playnite en modo escritorio y vincula las cuentas en las ventanas de los complementos. Vuelve a pantalla completa para probar la integración. Los complementos ejecutan código con los permisos de Playnite.

~~~powershell
.\game-services.ps1 -Packages .\paquetes -Market GT
.\game-services.ps1 -Packages .\paquetes -Market GT -Apply
~~~

El script comprueba el SHA-256 y el manifiesto de cada paquete nuevo. Conserva las instalaciones previas y sus preferencias. El mercado se guarda en `market.txt` dentro de los datos de Luma Deck. Para quitar los servicios usa el administrador de complementos de Playnite. Puedes seguir consultando las tiendas sin esos dos complementos.

### Datos y límites

- **Logros** lee el archivo de SuccessStory del juego seleccionado. Descarta identificadores ajenos, elementos ignorados, cachés dañadas y fechas vacías. Mantiene ocultos los objetivos secretos pendientes. Solo la acción de actualizar invoca desde el centro el menú de [actualización individual](https://github.com/Lacro59/playnite-successstory-plugin/blob/v3.7.1/source/SuccessStory.cs#L383-L404). SuccessStory puede hacer sus propias consultas al cerrar un juego. Puede enviar su título a [TrueAchievements y TrueSteamAchievements](https://github.com/Lacro59/playnite-successstory-plugin/blob/v3.7.1/source/Services/SuccessStoryDatabase.cs#L376-L446) o [Exophase](https://github.com/Lacro59/playnite-successstory-plugin/blob/v3.7.1/source/Clients/SteamAchievements.cs#L177-L280). La instalación nueva desactiva las importaciones masivas.
- **Amigos** usa las propiedades públicas de [Steam Friends Fullscreen](https://github.com/Mike-Aniki/Steam_Friends_Fullscreen) y su comando de chat. Luma mantiene la selección por identidad durante las actualizaciones de la lista, sin guardar nombres o conversaciones. Epic y GOG usan el comando para abrir el cliente de biblioteca. Xbox usa Game Bar. Los permisos de cada cuenta determinan la presencia que comparte.
- **Tienda** solo pide el identificador del producto o paquete seleccionado y parámetros de catálogo, país e idioma. Steam ofrece precios, descuentos, porcentaje de [reseñas](https://partner.steamgames.com/doc/webapi/IUserReviewsService) y [jugadores simultáneos](https://partner.steamgames.com/doc/webapi/ISteamUserStats#GetNumberOfCurrentPlayers). GOG y Xbox pueden incluir precios y votos sobre cinco. Xbox busca una compra pública para Windows y excluye precios ambiguos o sujetos a suscripción. En Epic se abre la ficha o una búsqueda oficial para consultar el importe de la cuenta. Los metadatos locales de Playnite se muestran aparte.
- **Gratis** consulta promociones regionales de Epic. Se exige un precio cero y una oferta identificable y vigente. Los enlaces se abren por acción del usuario. El navegador y las tiendas gestionan las sesiones, las compras y los canjes.
- **Ofertas** intercala hasta ocho juegos de cada catálogo destacado de Steam y GOG para Windows. Descarta productos que no tengan un descuento comprobable y respeta la fecha de vencimiento indicada por Steam. El catálogo incluye juegos que no están en la biblioteca.

Los catálogos públicos pueden cambiar o no tener datos para una edición. Las consultas de catálogo usan HTTPS sin cookies, credenciales ni redirecciones. Se limitan las respuestas a 768 KiB, la espera a siete segundos y la caché en memoria a dos minutos. El centro cancela solicitudes pendientes al salir o cambiar de sección. Una consulta fallida nunca se interpreta como una oferta.

### Música local y avisos de actividad

La búsqueda de [música por tarjeta](Guia-Playnite.md#música-por-tarjeta) empieza tras 330 ms sin cambiar de selección. [Soundtracks118.cs](Soundtracks118.cs) da prioridad a la ruta elegida en el centro, al audio por identificador y a ExtraMetadata. Después consulta las carpetas de música del usuario, las bandas sonoras de la instalación y los álbumes locales de Steam. Las respuestas tardías de otras portadas se descartan. Una selección manual guarda una ruta local en un archivo .track. Se omiten enlaces y rutas de red. La búsqueda de álbumes en Steam requiere una acción explícita.

Si no hay una pista propia, el fondo compartido usa la selección privada de Música → Fondo sin álbum o el primer archivo reproducible por nombre de Música → Luma → Fondo. Sin archivo, el canal de fondo de Playnite mantiene el bucle de **Órbita**. Los fundidos duran 650 ms. Al abrir un juego o perder el foco se silencia la biblioteca. Se respeta el volumen de fondo de Playnite y se conserva el volumen de Windows.

La grabación local requiere preparación por título y un segundo gesto en el juego. [MenuTarget118.cs](MenuTarget118.cs) valida la ventana y el proceso. [MenuLoopback118.cs](MenuLoopback118.cs) usa WASAPI por proceso en sistemas compatibles y cancela si cambia el foco. Sin acceso al proceso se omite la captura. El micrófono y la mezcla general de Windows quedan fuera. [MenuClip118.cs](MenuClip118.cs) guarda hasta 25 segundos en `Music/Menus/<GUID>.wav` dentro de los datos privados del complemento. El ZIP y el instalador se construyen desde el código fuente y excluyen los datos de usuario.

Steam Friends Fullscreen proporciona el estado de los amigos y los eventos de conexión o inicio de juego. En pantalla completa Luma configura los avisos a través del modelo público del complemento y elige una sola salida según la ventana activa. El panel de prueba usa datos ficticios. No guarda la lista de contactos ni el texto de sus avisos. Los avisos de Windows están sujetos a las preferencias del sistema.

### Contadores del carrusel

El complemento espera a que se estabilice el desplazamiento y lee en segundo plano las portadas visibles. Verifica la identidad de cada tarjeta antes de pintar su recuento. Conserva un máximo de 64 etiquetas en memoria.

Cuando SuccessStory no devuelve logros, el adaptador de Steam lee el resumen de la biblioteca del usuario activo y contrasta los recuentos con los datos y el esquema locales de logros. No escribe en Steam. Una estadística ausente no demuestra que un logro esté pendiente. Por eso el catálogo completo requiere registros o una confirmación explícita del cliente de que el total desbloqueado es cero. Si hay discrepancias se utiliza el resumen y se marca la lista parcial. Los formatos internos de Steam pueden cambiar. Las demás tiendas necesitan sus integraciones de SuccessStory.

### Pruebas adicionales

El comando `.\test.ps1` comprueba también la lectura de logros, la protección de secretos, el primer refresco, la navegación de la ficha y las siete vistas del centro con datos sintéticos, los modos de avisos y la reproducción local. Para probar los catálogos públicos con identificadores de ejemplo y mercado GT, ejecuta `.\test\StoreDataTests.exe --public` y `.\test\DealsTests.exe --public` después de las pruebas locales. La disponibilidad y los precios cambian. Esta prueba no necesita acceder a la biblioteca ni autenticar cuentas.

## Arte, sonido y privacidad

- SteamArt.cs recibe la selección mediante el SDK y solo acepta identificadores numéricos del complemento oficial de Steam. Espera 105 ms para evitar trabajo cuando se recorren muchos títulos. Decodifica en segundo plano los archivos library_hero.jpg y logo.png de la caché local, limita dimensiones y descarta resultados antiguos. El contraste del logotipo se calcula sin modificar los originales. La búsqueda de este arte funciona sin red.
- Si faltan imágenes, el tema reutiliza los metadatos de Playnite o dibuja un paisaje vectorial. La búsqueda de arte adicional no sustituye portadas ya guardadas. Los títulos sin logotipo usan texto.
- [sound.cjs](sound.cjs) sintetiza los efectos de navegación y confirmación de 91 y 286 ms. [orbit118.cjs](orbit118.cjs) genera la composición original de Luma en estéreo a 32 kHz durante la compilación. El bucle dura 96 segundos.
- Social.cs usa los [atajos del cliente de Discord](https://support.discord.com/hc/en-us/articles/225977308--Windows-Discord-Hotkeys) tras verificar la ventana activa. No lee conversaciones ni usa credenciales. Los controles de audio alternan el estado de Discord. Los atajos personalizados del usuario pueden cambiar el resultado.
- El estado público del juego es una función [nativa de Playnite](https://github.com/JosefNemec/Playnite/blob/10.67/source/Playnite/DiscordManager.cs). Solo se activa desde el perfil opcional si eliges explícitamente el parámetro de presencia. La visibilidad efectiva depende de la cuenta y de los ajustes de Discord.

## Complementos opcionales

Las bibliotecas de Steam, Epic, GOG y Xbox se configuran desde el catálogo de Playnite. Cada usuario inicia sesión en las tiendas que utiliza. IGDB y las tiendas aportan información de los juegos. El paquete del tema no incluye sesiones ni archivos de otros autores.

El perfil opcional instala dos complementos adicionales en la instalación estándar de Playnite. Usa los archivos exactos de [Controller Manager 1.0.43](https://github.com/Naerian/playnite-nx-session-controller-manager/releases/tag/v1.0.43) y [Universal Steam Metadata 2.26](https://playnite.link/download/extensions/manifests/Universal_Steam_Metadata.yaml). Guarda ambos paquetes .pext en una carpeta sin descomprimirlos. Revisa la procedencia de los paquetes antes de instalarlos. El script comprueba versiones y huellas SHA-256. La huella de Universal Steam Metadata se calculó a partir de la descarga del catálogo y no es una firma independiente del autor.

~~~powershell
# Validar los paquetes y la configuración, sin modificar Playnite
.\console-profile.ps1 -Packages .\paquetes

# Con Playnite cerrado, elige SOLO una de estas dos variantes
# Conservar el ajuste de privacidad actual
.\console-profile.ps1 -Packages .\paquetes -Apply
# Activar el envío del título del juego a Discord
.\console-profile.ps1 -Packages .\paquetes -Apply -ShareDiscord
~~~

El perfil comprueba que ambos complementos sean nuevos. Si ya existe uno de ellos, conserva la instalación y se detiene. En ese caso se pueden configurar desde Playnite. Se habilitan avisos de conexión y batería en pantalla completa y se desactivan la pausa automática, el seguimiento de sesiones y los sonidos de esos avisos. Se añade Steam como última opción de metadatos para portada, fondo e icono. Al pedir nuevos metadatos, este proveedor puede buscar por nombre en Steam. El perfil no inicia una descarga masiva ni garantiza que todos los juegos tengan imágenes.

Para deshacer solo el perfil, desactiva los complementos desde el modo escritorio y elimina Universal Steam Metadata de las tres prioridades. Revisa también la presencia en Discord y los dos niveles de audio. La carpeta «perfil» de la copia local contiene los ajustes anteriores. Restaurar archivos completos anula cambios posteriores. No publiques los archivos de configuración ni las copias. El comando de reversión del tema no desinstala complementos externos.

## Orden y actualizaciones

El primer grupo reúne Recientes y Favoritos. El corazón cambia con ↑ en la fila, X en la cuadrícula o F8. Después aparecen Steam, Epic, GOG y Xbox Game Pass, seguidos de otras bibliotecas instaladas, PC y las consolas emuladas. Las colecciones personalizadas mantienen su orden relativo. Instalados, Todos y Más jugados permanecen en el catálogo (L3), fuera de la barra. Los filtros vacíos reservan una fila independiente para el aviso. La selección rápida y la navegación con los botones superiores usan el mismo orden nativo de Playnite. El orden también se aplica a la lista compartida en escritorio.

Xbox Game Pass muestra todos los títulos importados por el complemento Xbox, incluidas las compras. Esta etiqueta no valida el estado de una suscripción. Las colecciones de plataforma Xbox que creó Luma siguen disponibles desde el selector completo y se omiten en el acceso rápido. Las colecciones de otras fuentes conservan sus nombres y condiciones.

Para actualizar únicamente el complemento y su orden con Playnite cerrado, usa .\collections-update.ps1 después de compilar y validar. Se archivan la versión previa y los filtros antes de actualizar. El nuevo orden se vuelve a comprobar al actualizar la biblioteca. El complemento usa los métodos públicos GetSettings y SetSettings de la colección de filtros de Playnite 10.67. Si una versión posterior retira esos métodos, el orden automático deja de aplicarse.

## Actualización visual y reversión

Para actualizar exclusivamente los recursos visuales de una instalación anterior de Luma Deck, compila y valida, cierra Playnite y ejecuta `.\theme-only.ps1`. La selección, las colecciones y el complemento se conservan.

Para volver al tema anterior manteniendo todas las colecciones actuales, cierra Playnite y ejecuta lo siguiente.

```powershell
.\manage.ps1 -Action Revert -KeepNewFilters
```

Sin `-KeepNewFilters` se restaura el archivo de colecciones original, incluidos sus nombres y ajustes de aquella fecha. Esto reemplaza también los cambios de filtros posteriores a la instalación. El script archiva los archivos que va a reemplazar antes de proceder. Ninguna de estas operaciones escribe en la base de juegos.
