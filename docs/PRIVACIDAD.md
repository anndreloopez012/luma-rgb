# Privacidad de Luma Hub 16.0

**Actividad local.** El Centro de juegos consulta los manifiestos y el catálogo disponibles para mostrar títulos, tamaños y tareas. Momentos lee capturas, vídeos y miniaturas en las carpetas compatibles. No activa la grabación ni envía archivos al repositorio. Un visor externo puede tener su propia política.

**Jugador y diagnóstico.** Los perfiles guardan identificadores, actividad, favoritos personales y estados manuales en esta cuenta de Windows. El diagnóstico de inicio sustituye el informe previo con la hora y el estado de cada módulo. El widget recibe métricas locales al estar visible. Las copias de esta cuenta pueden conservar la opción de avances de Steam y las preferencias de ambiente. Al recuperar archivos dañados, sus originales protegidos quedan en la carpeta Copias. El usuario decide cuándo eliminarlos. La opción Cambiar de PC excluye los perfiles locales de jugador.

**Cambiar de PC.** Al exportar, Luma escribe un archivo .lumax en el lugar que eliges. Incluye los textos y acciones de tu Deck de escritorio, títulos de las reglas de Playnite, colores, botones y perfiles de ecualización. Evita incluir información privada en los nombres del Deck. No compartas el archivo ni su frase en un informe público. No existe servicio de recuperación de frases. Al importar se guarda una copia local en el equipo de destino.

**Continuar jugando.** Las direcciones y etiquetas de las PC agregadas se guardan en el navegador. Al solicitar un cambio de equipo, la referencia del juego se transmite en el fragmento del enlace a la otra interfaz de Luma. Cada equipo solicita su propio vínculo. Las alertas de descargas requieren permiso del navegador y el panel activo. El widget de rendimiento recibe únicamente valores numéricos mientras solicita lecturas.

**Versión de prueba para Windows.** Este aviso describe los flujos revisados en esta versión y las opciones que tienes para controlarlos. La distribución gratuita internacional está en revisión. Quedan decisiones pendientes al final del documento.

**Mantenedor del proyecto** · [anndreloopez012 en GitHub](https://github.com/anndreloopez012). Luma es un proyecto independiente. Puedes utilizar el panel de escritorio sin crear una cuenta de Luma. Las cuentas de juego y los servicios que decidas vincular tienen sus propios responsables y condiciones.

## Biblioteca nativa en Luma 16.0

La [biblioteca de Luma](BIBLIOTECA-NATIVA.md) es el lanzador predeterminado. Playnite y sus complementos son opcionales. Los apartados que describen su catálogo, su actividad social o sus extensiones solo se aplican si usas esas funciones o conservas datos de una instalación anterior.

**Al abrir la biblioteca**, Luma consulta en esta PC los manifiestos de Steam y Epic, los registros y datos de Galaxy, los paquetes de Windows y los índices de emulación compatibles. Puede mostrar títulos de otra sesión que todavía estén en caché. Los cuatro jugadores locales comparten la cuenta de Windows, las tiendas y sus licencias. Sus favoritos, recientes y tiempos se guardan por separado, pero otra persona con acceso a la misma sesión puede cambiar de jugador y consultarlos.

**Al importar**, Luma lee el catálogo clásico local para comparar títulos. Solo tras la confirmación guarda las coincidencias de historial y el catálogo independiente de juegos pendientes. El índice de tiendas conserva títulos e identificadores. Omite credenciales y órdenes de ejecución. Las carátulas y los datos de jugador pueden revelar qué juegos utilizas incluso después de desinstalar Playnite.

| Acción | Datos y destinatario | Cómo controlarlo |
| --- | --- | --- |
| Instalar un juego | El cliente de la tienda recibe el identificador del juego. **Instalar mediante Windows** consulta a Microsoft con la referencia del producto o paquete, la región de Windows y la IP de la conexión. WinGet utiliza la tienda de Microsoft. | Revisa y confirma en la PC. Las licencias y la cuenta se gestionan con el proveedor. |
| Consultar logros o guías | Luma lee el progreso disponible de Steam y Galaxy en el equipo. Al cargar insignias que faltan, los servidores de Steam o GOG pueden recibir la IP y la referencia de la imagen. Las guías se consultan en Steam Community con el identificador del juego o de la guía y el idioma. | Estas consultas corresponden a las vistas de logros y guías. Las imágenes de insignias pueden quedar en caché. |
| Abrir Amigos y Discord | Luma lee el identificador de la cuenta activa, contactos y avatares disponibles de Steam en esta PC. **Consultar estados públicos** envía el identificador de tu perfil a Steam Community. El cliente de Steam recibe el identificador del destinatario cuando abres un chat. | La consulta de actividad pública es manual. Sus resultados se reutilizan en memoria durante un máximo de dos minutos. Confirma cada invitación en el cliente. |
| Mostrar el juego en Discord | Si autorizas la presencia, Luma comunica el título al cliente local de Discord. Puede ser visible para otras personas según los ajustes de Discord. | En **Amigos y Discord** elige **Dejar de mostrar mi juego**. Revisa también la actividad que comparte el propio cliente. |
| Ver tráilers | El modo inicial usa únicamente los MP4 locales elegidos. Con **Local y vídeo de Steam**, tras unos dos segundos sobre una portada sin vídeo local, Steam y sus servidores de contenido pueden recibir la IP, el país y el identificador del juego. El vídeo de red puede utilizar un archivo temporal de Windows. | **Tráilers y ambiente** permite elegir **Solo vídeos locales** o **Tráilers apagados**. **Olvidar vídeo** retira la asociación sin borrar el original. |
| Usar Juegos desde el móvil | Un dispositivo vinculado con permiso para juegos puede consultar el catálogo, las portadas disponibles, los favoritos y la actividad del jugador activo. Se excluyen los accesos añadidos como ejecutable local. | Revoca el permiso o el vínculo desde la PC. Una petición de instalación del móvil se revisa en la PC. |

### Archivos de la biblioteca

Estas rutas son relativas a `%LOCALAPPDATA%\LumaPC`. Cierra Luma antes de retirar datos y conserva una copia si quieres recuperar los perfiles.

| Archivos | Contenido |
| --- | --- |
| `biblioteca-local159.json`, `jugador-2-160.json` a `jugador-4-160.json` y `jugador-activo160.txt` | Preferencias y actividad por jugador, datos históricos importados y selección de perfil. |
| `Native159\local.dat` y `Native159\Stores\library.dat` | Accesos a ejecutables y catálogo importado de tiendas, protegidos por Windows para el usuario actual. |
| `Native159\art`, `Native159\Stores\art` y `Native159\Community\Awards` | Imágenes locales de biblioteca e insignias, separadas de los índices protegidos. |
| `Native159\Community\presence.txt` y `trailers160` | Preferencia de presencia, modo de vídeo y referencias a los MP4 elegidos. Windows protege las rutas de los vídeos para el usuario actual. |

Retirar el catálogo importado no elimina el catálogo clásico de origen, los datos de los clientes ni las partidas. Las cachés pueden volver a generarse al usar el servicio correspondiente.

## Qué cambia cuando utilizas cada función

| Función | Qué se utiliza y para qué | Dónde ocurre |
| --- | --- | --- |
| Web de presentación | Las escenas, la iluminación y los controles de ejemplo funcionan en el navegador. Los botones de la demostración no envían órdenes a tu PC. | [GitHub Pages](https://docs.github.com/en/pages/getting-started-with-github-pages/what-is-github-pages) registra la IP de los visitantes por seguridad, incluso sin iniciar sesión. [Privacidad de GitHub](https://docs.github.com/en/site-policy/privacy-policies/github-general-privacy-statement). |
| Descargas y actualizaciones | La comprobación de versión solicita un archivo del repositorio. Al descargar una versión o un módulo, el servidor recibe la solicitud del recurso, la IP y otros datos técnicos de la conexión. | GitHub y los [proveedores de los componentes seleccionados](TERCEROS.md). Cada proveedor gestiona sus propios registros. Revisa la actualización en Mantenimiento. |
| Equipo, mandos y perfiles | Para identificar dispositivos y aplicar reglas se leen datos del hardware, aplicaciones o juegos activos, rutas, salidas de sonido y ajustes de perfiles. El monitor puede mostrar actividad, métricas y sesiones. | PC del usuario. Los permisos del Hub pueden permitir consultar datos y controlar funciones desde un teléfono autorizado. |
| Widget de Game Bar | El widget de desarrollo queda fuera del instalador público. Si ya lo tienes, intercambia órdenes y estados con Luma en el equipo. Los componentes de Microsoft pueden recopilar información de uso y enviarla a Microsoft según sus condiciones. | Consulta los [avisos del widget](TERCEROS.md#widget-y-bibliotecas-de-microsoft), la declaración de privacidad de Microsoft y las opciones de Windows. |
| Iluminación y audio | Los efectos de pantalla analizan la imagen en memoria. El efecto musical analiza la salida de sonido. Los perfiles de audio pueden reproducir una copia de la mezcla en otros dispositivos. | En la PC. Cualquier persona junto a una salida que actives podría oír una llamada o un aviso. El envío manual de una captura al teléfono y el streaming son funciones distintas. |
| Biblioteca y tiendas | Para mostrar juegos, ofertas y logros se usan datos de la biblioteca, imágenes, identificadores de juegos y región de la tienda. Los enlaces de búsqueda pueden incluir el título. | El complemento opcional de Playnite mantiene su propia copia local del catálogo. Al consultar fichas, ofertas, imágenes y páginas puede haber conexiones a Steam, GOG, Epic, Microsoft y sus servidores de contenido. |
| Amigos y presencia | Los complementos que vincules pueden consultar tu cuenta, logros, amigos y estado de conexión. Si activas la presencia de Discord, otros usuarios pueden ver lo que estás jugando según los ajustes de tu cuenta. | Playnite, complementos y servicios vinculados. Revisa también la presencia en cada cliente. Los atajos de Discord de Luma actúan sobre el cliente. |
| Streaming | El equipo anfitrión comparte los títulos que selecciones. La transmisión puede mostrar el escritorio, notificaciones y sonido a clientes enlazados y recibe sus controles. | Servidor y cliente que configures. Revisa los equipos vinculados y los [ajustes de streaming](STREAM-110.md) antes de compartir la biblioteca. |
| Emuladores y partidas | El gestor usa las carpetas que indiques. Las búsquedas de [carátulas](LIBRETRO-111.md) consultan GameTDB y GitHub. La URL de una imagen puede identificar un juego. | Los juegos, archivos de sistema y partidas se gestionan en las ubicaciones elegidas. El proveedor de imágenes recibe solicitudes de catálogo o imágenes y la IP. Si eliges una unidad compartida, nube o memoria portátil, otras personas con acceso podrían leer esos archivos. |

Las conexiones externas pueden indicar **qué juego estás consultando** aun cuando no inicies sesión. Los clientes y complementos pueden realizar sus propias solicitudes en segundo plano. Consulta las políticas de [Valve](https://store.steampowered.com/privacy_agreement/), [Epic Games](https://legal.epicgames.com/epicgames/privacy-policy?lang=es-ES), [GOG](https://support.gog.com/hc/en-us/articles/212632109-Privacy-Policy), [Microsoft](https://www.microsoft.com/es-es/privacy/privacystatement) y [Discord](https://discord.com/privacy).

## El teléfono es un mando con permisos

En la PC, abre **Menú → Dispositivos → Conectar móvil**. Usa una red de confianza. Verifica la huella del certificado y el código de autorización siguiendo la [guía del Hub](HUB.md). El panel móvil se sirve por HTTPS desde la PC. La página pública de presentación es independiente.

- **Vinculación.** El QR es de un solo uso y dura tres minutos. El escáner del panel pide cámara sin audio para leerlo en el dispositivo. La PC solicita autorización. El navegador recibe una cookie de sesión segura, de acceso restringido y con una duración máxima de 30 días.
- **Acceso.** Al vincular un teléfono, **Ratón y teclado** está desmarcado. Si lo autorizas, el teléfono puede hacer clic y escribir directamente en la ventana activa, sin otra confirmación para cada acción. Revisa los dispositivos existentes en **Permisos**. Otros permisos permiten consultar el historial, abrir juegos, cambiar el estado del micrófono, accionar funciones de grabación, modificar ajustes o solicitar operaciones de energía. Evita escribir contraseñas o códigos de acceso.
- **Contenido compartido.** El envío de una captura de la pantalla principal, las operaciones del portapapeles y la apertura de enlaces piden confirmación en Windows. Al transferir un archivo se elige el archivo o destino en la PC. El contenido puede quedar en Descargas, en el portapapeles o en copias del dispositivo receptor.
- **Datos guardados.** La PC guarda la configuración del dispositivo, permisos, distribución del Deck y un identificador derivado del secreto de sesión. Windows protege la clave privada del servidor con DPAPI para el usuario actual. Esa protección no se extiende a todos los archivos de configuración. El navegador conserva recursos para abrir la interfaz sin red y preferencias locales.

### Encendido con la PC apagada

Si autorizas **Energía** y el equipo comunica un destino compatible, la PWA recuerda en el teléfono la IP privada de la PC, el puerto HTTPS, la dirección MAC y la de difusión. Este registro está asociado al origen de la conexión. Sirve para volver a conectar o preparar el encendido cuando la PC esté apagada. El QR y el secreto de sesión quedan fuera de ese registro. El navegador y la PWA instalada pueden tener almacenes distintos.

Con **Encendido web** se guarda una URL privada por teléfono. Windows la protege con DPAPI del usuario actual. La PWA la guarda cifrada en IndexedDB con una clave no exportable de ese origen, junto a la fecha límite de la sesión. El código que se ejecuta en el mismo origen puede usar esa clave. Trata el acceso al dispositivo y la dirección del emisor como privados. Tras pulsar Encender, se envía una petición HTTPS sin cookies ni referencia al emisor. Este ve la dirección de red del teléfono, el origen del panel y su propio enlace. Evita registrar la ruta en proxies o servidores. La política del documento puede mostrar la IP y el prefijo del emisor a quienes alcancen el servidor local. El secreto se entrega solo al teléfono correspondiente.

Si revocas un teléfono, **invalida primero su enlace en el emisor**. Cambia también la configuración de los demás teléfonos que compartieran el enlace. Cerrar la sesión en la PC no revoca un enlace conocido por otra persona. La PWA elimina su copia al detectar la retirada del permiso o una sesión caducada, al recibir el destino sin emisor o al elegir Olvidar estos datos.

La [aplicación móvil de prueba](../companions/wake/README.md) guarda la IP del panel y usa una sesión web independiente. La cámara es opcional para el QR. La lectura es local. Puedes guardar la MAC y la dirección de difusión en la app para enviar la señal directamente desde la Wi-Fi. Al abrir un enlace local de encendido comprueba qué aplicación lo recibe y revisa los datos antes de confirmar. Si copias los datos, ten en cuenta el portapapeles del sistema.

Al retirar **Energía** o revocar el teléfono, una PWA sin conexión desconoce el cambio hasta que recibe la respuesta de la PC. El permiso de Luma controla el acceso a los datos y funciones del Hub. No impide que otra aplicación que ya conoce el destino envíe una señal de encendido por la red local.

## Preferencias de la versión 15.2

- **Deck por juego** guarda asociaciones por navegador y equipo. Puedes quitar el vínculo desde el panel. La vibración opcional depende del navegador.
- **Sala de jugadores** guarda las preferencias de posición localmente. El uso de una escena compartida no importa vinculaciones, cuentas, programas o macros.
- **Inicio Luma** guarda filas y opciones por jugador. Invitados cambia la presentación. Sigue utilizando la misma cuenta de Windows, tiendas y archivos guardados.
- **Emuladores** puede conservar copias locales de partidas personales si activas el historial. Al cambiar de equipo, revisa también las copias del dispositivo anterior.
- **Probar conexión** envía solicitudes de eco al equipo local seleccionado al pulsar el botón. La calidad recomendada se calcula en el propio equipo.

## Qué se conserva y cómo retirarlo

| Datos | Duración y gestión |
| --- | --- |
| Vínculos móviles | **Revocar** elimina la autorización elegida. **Desactivar acceso** detiene el servidor y conserva la configuración. El vencimiento impide usar la sesión, aunque su registro puede persistir hasta que se depure. Revoca antes de desactivar el acceso. |
| Datos de encendido | En la PWA usa **Olvidar estos datos** para quitar el destino e impedir que se guarde automáticamente hasta que vuelvas a elegir **Guardar para usar sin conexión**. Al recibir una revocación o la retirada de Energía, la PWA olvida el destino. En la versión nativa usa **Olvidar equipo guardado** por separado. |
| Datos del teléfono | Ante un fallo de conexión, conserva los datos del sitio. Revisa la red, la dirección y el certificado, y prueba con un QR nuevo. Si quieres retirar Luma, revoca primero el vínculo y conserva lo que necesites. Borrar los datos del sitio puede cerrar la sesión y perder preferencias y acceso sin conexión. Revisa también la PWA instalada, los archivos recibidos y la raíz de confianza de Luma si dejas de usarla. |
| Copias de recuperación | Las nuevas copias locales incluyen el Deck de la PC, ajustes admitidos y los perfiles de audio y reglas por juego guardados, con referencias a programas y dispositivos. Se protegen con DPAPI para la cuenta de Windows. Las exportaciones del Deck en JSON son legibles y se guardan aparte. Consulta [cómo gestionarlas](RECUPERACION-119.md). |
| Perfiles y diagnóstico | Los ajustes, informes, copias y registros locales pueden persistir hasta que los sustituyas o elimines. El historial del monitor mantiene hasta 20 sesiones en `Hub\Local\sessions.txt`. El análisis de rendimiento guarda hasta 120 resúmenes por equipo en `Hub\Local\rendimiento-128.json` con título, identificador, hora y métricas. Se pueden borrar desde Historial. Los archivos de diagnóstico y copias pueden revelar rutas personales. |
| Juegos y actividad | `Console\library.json` resume hasta 20 000 juegos visibles de Playnite y hasta 48 eventos recientes. La actualización del catálogo puede volver a crear el archivo. Los índices de carátulas se reutilizan hasta 30 días y las imágenes descargadas pueden permanecer sin conexión. |
| Servicios externos | Revoca las autorizaciones, cierra las sesiones y solicita el borrado al proveedor correspondiente. Revocar un móvil o desinstalar Luma no elimina las cuentas, mensajes, copias, registros ni datos de otras aplicaciones. |

En Windows las rutas anteriores son relativas a `%LOCALAPPDATA%\LumaPC`. También hay preferencias en el registro del usuario, datos de complementos en Playnite, configuraciones de los emuladores y archivos en las unidades elegidas. No hay un plazo único de borrado automático para todas esas ubicaciones.

Para retirar la aplicación, revoca los dispositivos, restaura el audio **Normal**, cierra juegos, Playnite y Luma, y sigue la [guía de desinstalación](DISTRIBUCION-115.md#desinstalar-y-conservar-los-datos). Revisa los archivos residuales y copias de seguridad antes de eliminar datos personales. **No borres carpetas completas que contengan partidas, claves propias o configuraciones compartidas.** Retira la regla de red que hayas creado únicamente para Luma si ya no la necesitas.

## Información específica de Steam

Al usar la integración clásica de Steam con Playnite, Luma Deck puede leer del equipo el identificador de la cuenta activa, los datos de juegos, el arte en caché y el progreso de logros disponibles. En la copia local de la biblioteca pueden figurar el título, identificadores del juego, tienda, plataforma, ruta de carátula, instalación, favoritos, última actividad, tiempo y número de partidas y recuentos de logros. El historial guarda identificador, tipo de evento, título y fecha. Esta copia se actualiza desde Playnite y puede existir aunque no abras una ficha de la tienda.

Las consultas públicas de la ficha utilizan el identificador de la aplicación para obtener reseñas y número de jugadores mediante Steam Web API. Los detalles comerciales también usan el mercado elegido. Las respuestas de la ficha tienen una caché en memoria de hasta 48 entradas, con un intervalo normal de reutilización de dos minutos. El vencimiento de una respuesta no equivale al borrado del archivo de biblioteca ni de las cachés del cliente de Steam.

**País de almacenamiento.** La copia que conserva Luma se guarda en el país donde están los dispositivos y unidades que configures. Por ejemplo, si la PC y sus unidades están en Guatemala y no se replican en otro lugar, la copia local se guarda en Guatemala. El mercado usado para mostrar precios no identifica el país de almacenamiento. El uso de equipos en otros países, copias en la nube o clientes enlazados puede cambiar las ubicaciones. Las ubicaciones de Valve y otros proveedores se rigen por sus políticas.

**Condiciones de los datos de Steam.** Luma es independiente de Valve. Los datos de Steam se ofrecen para uso personal según su disponibilidad y pueden contener errores. En la medida permitida por la legislación aplicable, Valve, los desarrolladores, editores y proveedores no garantizan su exactitud, disponibilidad ininterrumpida, calidad, idoneidad o ausencia de infracciones. Dentro de esos límites, excluyen la responsabilidad por daños derivados del uso de la API, sus datos y enlaces, incluidos daños directos, indirectos y consecuentes. Frente a Valve y sus proveedores, el remedio previsto en esas condiciones es dejar de usar la API, los datos y enlaces relacionados. Se mantienen los derechos obligatorios que no puedan excluirse. Lee las [condiciones de Steam Web API, apartados 2, 7 y 8](https://steamcommunity.com/dev/apiterms).

## Consultas y solicitudes

**No publiques datos personales en incidencias, debates ni comentarios.** Nunca compartas contraseñas, claves, códigos QR, cookies, certificados privados, bibliotecas o registros sin revisar. Las capturas también pueden identificarte.

Para solicitar un canal privado mientras se habilita el contacto definitivo, puedes crear en GitHub un repositorio privado vacío e invitar únicamente al mantenedor [anndreloopez012](https://github.com/anndreloopez012). Si acepta, pide allí un medio de contacto sin incluir los datos del caso. La invitación revela tu perfil de GitHub y el nombre del repositorio. No hay un plazo de respuesta confirmado. Para información gestionada por una tienda o por GitHub, utiliza directamente los canales que figuran en sus avisos de privacidad.

## Revisión previa a la distribución internacional

Este aviso técnico de prueba no certifica el cumplimiento para todos los mercados. Antes del lanzamiento general quedan pendientes los siguientes puntos.

1. Confirmar la identidad legal y el domicilio del responsable, un canal privado accesible sin cuenta de GitHub y un proceso para atender las solicitudes de acceso, rectificación, eliminación y demás derechos aplicables.
2. Delimitar los países de distribución y dónde se almacenan las copias y datos de Steam. Verificar el uso solicitado por el jugador y los términos de cada integración. No se ha establecido una lista cerrada de países de almacenamiento para todas las configuraciones.
3. Revisar las finalidades y bases legales, menores de edad, períodos de conservación, proveedores, transferencias internacionales, garantías y vías de reclamación para cada mercado. Evaluar el [ámbito del RGPD](https://commission.europa.eu/law/law-topic/data-protection/information-business-and-organisations/application-gdpr_en) cuando corresponda, incluida la oferta dirigida a personas en la Unión Europea aunque la aplicación sea gratuita.
4. Publicar la versión definitiva del aviso en cada canal de instalación, revisar los [requisitos de Microsoft Store](https://learn.microsoft.com/en-us/windows/apps/publish/store-policies) y comprobar los procesos de retirada de permisos y eliminación en instalaciones limpias y actualizadas.

### Referencias de la implementación

[Datos locales de encendido](../src/Hub/wake120.js) · [Aplicaciones de encendido](../companions/wake/README.md) · [Copias y recuperación](../src/Desktop/Recovery80.cs)

[Biblioteca nativa](../src/Desktop/NativeLibrary159.cs) · [Importación y tiendas](../src/Desktop/NativeStores160.cs) · [Jugadores](../src/Desktop/NativePlayers160.cs) · [Amigos](../src/Desktop/NativeCommunity160Friends.cs) · [Avances](../src/Desktop/NativeMedia160.cs) · [Biblioteca móvil](../src/Desktop/NativeShelf160.cs) · [Vinculación y sesiones](../src/Desktop/HubServer.cs) · [Identidad HTTPS](../src/Desktop/HubIdentity.cs) · [Permisos y transferencias](../src/Desktop/RemoteSuite.cs) · [Historial de sesiones](../src/Desktop/Metrics.cs) · [Escáner](../src/Hub/connect.js) · [Caché móvil](../src/Hub/sw.js) · [Biblioteca de Playnite](../integrations/playnite/Library70.cs) · [Consultas a tiendas](../integrations/playnite/StoreData.cs) · [Lectura local de logros](../integrations/playnite/SteamProgress.cs) · [Actualizaciones](../src/Desktop/Updates80.cs)
