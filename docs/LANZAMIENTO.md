# Luma · Estado del lanzamiento

**21 de diciembre de 2026 · Windows x64 · Distribución gratuita internacional en GitHub**

**15.2 RC es una candidata de prueba sin firma de editor de Luma.** El objetivo es una descarga gratuita internacional en GitHub. La recomendación de lanzamiento estable queda pendiente de probar la entrega final en otros equipos, verificar la firma y cerrar la revisión de derechos y privacidad por módulo y por mercado.

[Resultados de 15.2 RC](VALIDACION-152.md) · [Resultados de 13.0 RC](VALIDACION-130.md) · [Resultados de 12.2 RC](VALIDACION-122.md) · [12.1 RC](VALIDACION-121.md) · [12.0 RC](VALIDACION-120.md) · [Recuperación](RECUPERACION-119.md) · [Privacidad](PRIVACIDAD.md) · [Terceros](TERCEROS.md) · [Contacto privado provisional](../SECURITY.md) · [Auditoría de 11.7](AUDITORIA-INSTALACION-117.md) · [Resultados de 11.7](VALIDACION-117.md)

## Distribución de prueba 15.2

La [candidata 15.2](VALIDACION-152.md) incluye Luma Deck 1.23, la sala de jugadores y los paneles móviles por juego. El canal de prueba ofrece la descarga manual. El canal estable permanece reservado a entregas firmadas. El ZIP de prueba se construye con una lista cerrada de archivos. La preparación firmada exige huella y sello de tiempo. Ninguna de esas comprobaciones acredita por sí sola compatibilidad física, autorización de terceros o una publicación en Microsoft Store.

## Qué cambia en esta candidata

| Etapa | Cambios que puedes revisar |
| --- | --- |
| 12.3 a 13.0 RC · Experiencia | Guía por módulos, traslado de perfiles, discos y partidas, continuidad, métricas por sesión, inicio personalizable y recuperación del actualizador. [Pruebas y limitaciones](VALIDACION-130.md). |
| 11.8 · Instalación | El asistente comprueba arquitectura y [dependencias](../installer/Readiness120.iss), permite elegir los módulos y ofrece reintentos para descargas opcionales. La biblioteca compartida necesita Playnite. En la edición 11.8 no se ofrecía el widget. OpenRGB contrasta [22 archivos](../installer/OpenRGB120.txt) con huellas SHA-256. |
| 11.9 · Recuperación | La [copia protegida](RECUPERACION-119.md) incluye perfiles de audio y reglas por juego cuando existen. Se guarda el estado previo antes de restaurar. El actualizador intenta retirar archivos incompletos y mantiene la instalación automática restringida al mismo certificado válido. Para pasar de la prueba sin firma a la primera entrega firmada se requiere el instalador completo. |
| 12.2 RC · Instalador | Una descarga y dos modos de configuración. Las descargas externas se comprueban antes de usarlas. Los controladores requieren selección explícita. Las cuentas no se copian. |
| 12.1 RC · Encendido | La PWA necesita un emisor siempre encendido en la red. El APK Android y la compilación para iOS de [Luma Hub](../companions/wake/README.md) integran el envío desde el teléfono. Las pruebas físicas y la firma para distribución móvil siguen pendientes. |
| 12.0 RC · Acceso móvil | **Ratón y teclado** requiere autorización al vincular un teléfono. Con permiso de Energía y destino compatible, la PWA conserva los datos de red para preparar el encendido sin conexión. [Luma Wake](../companions/wake/README.md) u otra aplicación compatible envía la señal. Los auxiliares propios forman parte de la [preparación de firma](../scripts/Sign-Luma80.ps1). |

## Si quieres probar Luma hoy

1. Si actualizas desde 11.7 o anterior, protege tus partidas y sigue las [instrucciones para conservar los perfiles de audio y juego](RECUPERACION-119.md) antes de empezar.
2. Comprueba los [requisitos de Windows y las huellas](../README.md#instalar-en-windows). Si recibes un ZIP, extráelo completo y conserva los archivos de datos junto al ejecutable. Ante un bloqueo de Windows, detente y revisa el motivo. Mantén las protecciones activas.
3. Elige la edición y los módulos que vayas a utilizar. La integración de las tiendas puede requerir una sesión en su cliente. Empieza por **Menú → Sistema → Pruebas de equipo**. Comprueba los dispositivos antes de activar perfiles o duplicar salidas.
4. Para el [Hub móvil](HUB.md) usa una red de confianza. Si el QR no responde, conserva los datos del teléfono, comprueba la dirección y el certificado y genera un QR nuevo. Prueba el encendido desde suspensión antes de probar con el equipo apagado.
5. Si decides retirarlo, revisa la [desinstalación](DISTRIBUCION-115.md#desinstalar-y-conservar-los-datos) y los [datos locales que se conservan](PRIVACIDAD.md).

## Orden de trabajo para la versión estable

| Prioridad | Qué queda por hacer | Qué demuestra que está listo |
| --- | --- | --- |
| 1 · Distribución | Obtener un certificado de editor y firmar la entrega, los auxiliares propios, el actualizador y el desinstalador. Publicar una versión identificable con huellas, componentes y licencias. | Un segundo equipo verifica el editor, la cadena y el sello de tiempo. La descarga coincide con lo publicado. |
| 2 · Primer inicio | Probar los controles de arquitectura, requisitos ausentes, selección de módulos, dependencia de Playnite y reintentos desde el paquete público. Verificar la exclusión del widget de desarrollo. | Un usuario estándar llega al escritorio de Luma sin herramientas de desarrollo y sin necesitar los módulos opcionales. Una descarga interrumpida se recupera. |
| 3 · Actualizar y salir | Ensayar la migración desde la prueba sin firma mediante el instalador completo, la recuperación de audio y reglas de juego y la retirada de los permisos y ajustes que corresponda. | Probar actualización interrumpida, vuelta atrás, reparación y desinstalación en una segunda instalación con cuenta propia. Las partidas, la biblioteca y los perfiles se conservan. |
| 4 · Pruebas físicas | Ensayar el paquete descargado de GitHub en Windows 10 y 11 x64, escritorio y portátil. Registrar límites por fabricante. | Matriz pública con equipos, versiones y resultados para luces, mandos, audio, móvil y transmisión. Un equipo sin RGB o giroscopio conserva las demás funciones. |
| 5 · Derechos y privacidad | Revisar los puntos de la tabla siguiente antes de promover cada módulo. | Conservar evidencia por versión. Un módulo pendiente se puede retirar del paquete general sin impedir el uso de los demás. |

La [auditoría de 11.7](AUDITORIA-INSTALACION-117.md) recoge el alcance histórico de la prueba base en Windows Server 2022. Las [pruebas aisladas de recuperación](../tests/Recovery119.cs) usan datos temporales. En [la prueba de la descarga de 12.0 RC](https://github.com/anndreloopez012/luma-rgb/actions/runs/49222055339) se verificó la instalación del módulo Teléfono, su reparación y la desinstalación en una máquina temporal. Falta el recorrido interactivo con usuarios y equipos físicos. En Android e iOS quedan por comprobar la cámara, el certificado, la conservación del destino, el envío por red local y el encendido físico. La suspensión y el apagado dependen del firmware y de la tarjeta de red. La distribución pública de Luma Hub móvil necesita sus propios procesos de firma y publicación.

## Revisión de derechos y datos

| Área | Acción y referencia |
| --- | --- |
| Código, dependencias y archivos | Aplicar [MIT](../LICENSE) solo a lo que el proyecto puede licenciar. Mantener por versión un inventario con origen, modificaciones, licencias, avisos y obligaciones sobre código fuente. Comprobar los artefactos sueltos y el paquete completo. El tema adaptado de Playnite se distribuye con su aviso en el ZIP exterior. Si se distribuye por separado debe conservarlo. Revisar el [inventario actual](TERCEROS.md). |
| Microsoft | La opción de prueba requiere un equipo de desarrollo ya habilitado. La distribución del widget firmado sigue pendiente. La [guía de distribución de Game Bar](https://learn.microsoft.com/en-us/xbox/game-bar/guide/distribution) indica publicar el widget en Microsoft Store. El escritorio puede enlazar a esa ficha. Revisar [condiciones de UWP](https://github.com/microsoft/dotnet/blob/master/releases/UWP/LICENSE.TXT), [SDK](https://www.nuget.org/packages/Microsoft.Gaming.XboxGameBar/7.3.2511061/License), avisos, aceptación efectiva incluso en flujos silenciosos y [políticas de la tienda](https://learn.microsoft.com/en-us/windows/apps/publish/store-policies). La política de emulación de esa tienda debe evaluarse para lo que se envía a Microsoft. |
| Tiendas y presencia | Documentar las operaciones que solicita el usuario, las consultas automáticas, los derechos sobre datos, imágenes y promociones y los países donde se guardan datos de Steam. Validar descargos y autorización frente a [Steam Web API §§2, 7 y 8](https://steamcommunity.com/dev/apiterms). Evaluar por separado cada integración de juegos, logros, amigos y Discord. Mantener la presencia social opcional. |
| Emulación y carátulas | Revisar la licencia de cada [motor y fuente de imágenes](EMULADORES-110.md). Distinguir enlaces, descarga, redistribución y modificación. No incluir juegos, claves, BIOS, firmware, contenido extra, música ni partidas del usuario. Antes de una distribución amplia, revisar en cada mercado las funciones de importación de claves y acceso a contenidos protegidos. En Guatemala son relevantes el artículo 133 quinquies y las excepciones siguientes de la [ley recogida en WIPO Lex](https://www.wipo.int/wipolex/es/legislation/details/16159). No se presupone que toda emulación tenga la misma situación jurídica. |
| Privacidad y soporte | Confirmar responsable, países, finalidades, conservación, bases aplicables, transferencias, menores, atención de derechos y contacto privado directo. Poner el aviso vigente al alcance del usuario antes de la instalación y de cada conexión opcional. Separar las incidencias públicas de los reportes sensibles. GitHub Pages [registra direcciones IP por seguridad](https://docs.github.com/en/pages/getting-started-with-github-pages/what-is-github-pages). Revisar el [RGPD, artículos 3 y 12 a 14](https://eur-lex.europa.eu/eli/reg/2016/679/oj/eng) cuando corresponda. La gratuidad por sí sola no resuelve el alcance territorial. |
| Nombre y recursos visuales | Comprobar la disponibilidad del nombre y del logotipo de Luma en los mercados objetivo antes de promocionarlos. Iniciar la búsqueda en [la base mundial de marcas de la OMPI](https://www.wipo.int/en/web/global-brand-database) y completarla con registros locales. Mantener arte propio o con permiso verificable y evitar cualquier apariencia de patrocinio oficial. |

**Criterio de publicación.** Un responsable técnico debe documentar qué versión probó y un profesional jurídico debe revisar los mercados y las condiciones que afecten a la distribución propuesta. Es una recomendación de lanzamiento del proyecto. Este informe técnico no certifica cumplimiento internacional ni concede permisos de terceros.
