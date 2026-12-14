# Luma · Estado del lanzamiento

**13 de diciembre de 2026 · Windows x64 · Distribución gratuita internacional en GitHub**

**La edición 11.7 está disponible para pruebas.** El paquete público aún requiere intervención en varias funciones y no tiene firma de editor. Antes de recomendarlo al público general faltan pruebas del paquete completo, un proceso de recuperación que cubra todos los ajustes y la revisión de derechos por módulo y por mercado.

[Comprobaciones de instalación](AUDITORIA-INSTALACION-117.md) · [Privacidad](PRIVACIDAD.md) · [Terceros](TERCEROS.md) · [Contacto privado provisional](../SECURITY.md) · [Resultados de 11.7](VALIDACION-117.md)

## Si quieres probar Luma hoy

1. Comprueba los [requisitos de Windows y las huellas](../README.md#instalar-en-windows). Extrae todo el ZIP. Conserva los tres archivos de datos junto al EXE. Si Windows bloquea un componente, detente y revisa el motivo. Nunca desactives las protecciones del equipo para instalarlo.
2. Elige la edición y los módulos que vayas a utilizar. Deja el widget de desarrollo sin marcar. La integración de las tiendas puede requerir una sesión en su cliente. El teléfono necesita una red de confianza y pasos de vinculación en ambos equipos.
3. Empieza por **Menú → Sistema → Pruebas de equipo**. Comprueba los dispositivos antes de activar perfiles o duplicar salidas. Haz una copia independiente de las partidas y de los perfiles de audio y juego antes de actualizar o retirar módulos.
4. Si decides retirarlo, revisa la [desinstalación](DISTRIBUCION-115.md#desinstalar-y-conservar-los-datos) y los [datos locales que se conservan](PRIVACIDAD.md).

## Orden de trabajo para la versión estable

| Prioridad | Qué queda por hacer | Qué demuestra que está listo |
| --- | --- | --- |
| 1 · Distribución | Generar un instalador único, firmar la entrega, los auxiliares propios, el actualizador y el desinstalador. Publicar una versión identificable con huellas, componentes y licencias. | Un segundo equipo verifica el editor, la cadena y el sello de tiempo. La descarga coincide con lo publicado. |
| 2 · Primer inicio | Detectar arquitectura y dependencias. Separar el widget. Explicar permisos y descargas. Resolver la dependencia de Playnite al compartir juegos. Permitir reintentos por módulo. | Un usuario estándar llega al escritorio de Luma sin herramientas de desarrollo y sin necesitar los módulos opcionales. Una descarga interrumpida se recupera. |
| 3 · Actualizar y salir | Migrar desde la prueba sin firma mediante el instalador completo, incorporar audio y perfiles de juego a la copia, restaurar permisos y ajustes de terceros cuando corresponda. | Probar actualización interrumpida, vuelta atrás, reparación y desinstalación en otra cuenta. No se pierden las partidas, la biblioteca ni los perfiles. |
| 4 · Pruebas físicas | Ensayar el paquete descargado de GitHub en Windows 10 y 11 x64, escritorio y portátil. Registrar límites por fabricante. | Matriz pública con equipos, versiones y resultados para luces, mandos, audio, móvil y transmisión. Un equipo sin RGB o giroscopio conserva las demás funciones. |
| 5 · Derechos y privacidad | Revisar los puntos de la tabla siguiente antes de promover cada módulo. | Conservar evidencia por versión. Un módulo pendiente se puede retirar del paquete general sin impedir el uso de los demás. |

La prueba limpia disponible compila una edición base en Windows Server 2022. No valida la experiencia completa desde el ZIP público. El [informe técnico](AUDITORIA-INSTALACION-117.md) contiene el alcance de cada prueba y los archivos que requieren cambios. Las huellas comprueban integridad. La firma y la distribución segura también deben cubrir la identidad del editor y la procedencia del paquete.

## Revisión de derechos y datos

| Área | Acción y referencia |
| --- | --- |
| Código, dependencias y archivos | Aplicar [MIT](../LICENSE) solo a lo que el proyecto puede licenciar. Mantener por versión un inventario con origen, modificaciones, licencias, avisos y obligaciones sobre código fuente. Comprobar los artefactos sueltos y el paquete completo. El tema adaptado de Playnite se distribuye con su aviso en el ZIP exterior. Si se distribuye por separado debe conservarlo. Revisar el [inventario actual](TERCEROS.md). |
| Microsoft | Separar el widget de desarrollo de la entrega general. La [guía de distribución de Game Bar](https://learn.microsoft.com/en-us/xbox/game-bar/guide/distribution) indica publicar el widget en Microsoft Store. El escritorio puede enlazar a esa ficha. Revisar [condiciones de UWP](https://github.com/microsoft/dotnet/blob/master/releases/UWP/LICENSE.TXT), [SDK](https://www.nuget.org/packages/Microsoft.Gaming.XboxGameBar/7.3.2511061/License), avisos, aceptación efectiva incluso en flujos silenciosos y [políticas de la tienda](https://learn.microsoft.com/en-us/windows/apps/publish/store-policies). La política de emulación de esa tienda debe evaluarse para lo que se envía a Microsoft. |
| Tiendas y presencia | Documentar las operaciones que solicita el usuario, las consultas automáticas, los derechos sobre datos, imágenes y promociones y los países donde se guardan datos de Steam. Validar descargos y autorización frente a [Steam Web API §§2, 7 y 8](https://steamcommunity.com/dev/apiterms). Evaluar por separado cada integración de juegos, logros, amigos y Discord. Mantener la presencia social opcional. |
| Emulación y carátulas | Revisar la licencia de cada [motor y fuente de imágenes](EMULADORES-110.md). Distinguir enlaces, descarga, redistribución y modificación. No incluir juegos, claves, BIOS, firmware, contenido extra, música ni partidas del usuario. Antes de una distribución amplia, revisar en cada mercado las funciones de importación de claves y acceso a contenidos protegidos. En Guatemala son relevantes el artículo 133 quinquies y las excepciones siguientes de la [ley recogida en WIPO Lex](https://www.wipo.int/wipolex/es/legislation/details/16159). No se presupone que toda emulación tenga la misma situación jurídica. |
| Privacidad y soporte | Confirmar responsable, países, finalidades, conservación, bases aplicables, transferencias, menores, atención de derechos y contacto privado directo. Poner el aviso vigente al alcance del usuario antes de la instalación y de cada conexión opcional. Separar las incidencias públicas de los reportes sensibles. GitHub Pages [registra direcciones IP por seguridad](https://docs.github.com/en/pages/getting-started-with-github-pages/what-is-github-pages). Revisar el [RGPD, artículos 3 y 12 a 14](https://eur-lex.europa.eu/eli/reg/2016/679/oj/eng) cuando corresponda. La gratuidad por sí sola no resuelve el alcance territorial. |
| Nombre y recursos visuales | Comprobar la disponibilidad del nombre y del logotipo de Luma en los mercados objetivo antes de promocionarlos. Iniciar la búsqueda en [la base mundial de marcas de la OMPI](https://www.wipo.int/en/web/global-brand-database) y completarla con registros locales. Mantener arte propio o con permiso verificable y evitar cualquier apariencia de patrocinio oficial. |

**Criterio de publicación.** Un responsable técnico debe documentar qué versión probó y un profesional jurídico debe revisar los mercados y las condiciones que afecten a la distribución propuesta. Es una recomendación de lanzamiento del proyecto. Este informe técnico no certifica cumplimiento internacional ni concede permisos de terceros.
