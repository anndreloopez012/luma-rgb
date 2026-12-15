# Continuar jugando

En el teléfono abre **Juegos**. La primera tarjeta recupera el último título disponible con actividad en Playnite, con el tiempo de juego y los logros conocidos. El reflejo de la portada se calcula en el navegador. La imagen se obtiene de la biblioteca local y se conserva en memoria solo durante la visita.

| Objetivo | Recorrido |
| --- | --- |
| Jugar en esta PC | Pulsa **Jugar en PC** para pedir el inicio. Si el juego está gestionado por Playnite, Luma usa esa copia para compartir su actividad con los perfiles. |
| Usar la segunda pantalla | Mientras Playnite comunica una partida activa, la tarjeta ofrece **Monitor**, **Audio**, **Control** y **Guardar clip** según los permisos del teléfono. La captura requiere que Game Bar admita esa función. |
| Instalar o consultar una descarga | Pulsa la tarjeta de un juego sin instalar y después **Revisar en Playnite**. En la PC, confirma el juego y su destino. La elección de disco depende de cada tienda. El móvil muestra progreso si Steam o el complemento lo informan. Un estado sin porcentaje significa que aún faltan datos. |
| Cambiar a la portátil | En la tarjeta pulsa el nombre de la PC, guarda la IP de la portátil y selecciónala. Si el último título local tiene un identificador de Playnite podrás pulsar **Buscar en la portátil** y después **Jugar por Moonlight**. |

## Dos equipos

Configura el [servidor, el cliente y los juegos compartidos](STREAM-110.md) y vincula el móvil por separado a las dos PC. Cada dirección usa su propio certificado y su propia sesión. En cada navegador se guardan únicamente las IP y etiquetas elegidas para los accesos rápidos. El cambio de equipo puede abrir el navegador del sistema si la otra dirección queda fuera de la PWA instalada.

La búsqueda envía una referencia de catálogo en el fragmento de la dirección, que Luma retira al abrirse. Solo se utiliza para destacar un juego ya disponible en el catálogo Moonlight autorizado. Si no aparece, comprueba la selección en el servidor y sincroniza en Playnite. No se envían cookies de otra PC, códigos QR, rutas ni nombres de usuario. Cambiar de equipo nunca inicia una partida automáticamente.

En Playnite, **Juegos en streaming** permite retomar el último título remoto de esa portátil. Si hay una sola copia de nombre coincidente en el otro catálogo, su ficha permite revisarla. Comprueba la edición y el estado de las partidas. Moonlight ejecuta el juego y utiliza las partidas del escritorio. La copia local puede utilizar otras partidas. El cambio de equipo no migra procesos activos ni sincroniza archivos de guardado por su cuenta.

## Permisos y recuperación

- Se requiere **Juegos y ventanas**. Las estadísticas, el mezclador y el control remoto usan sus permisos independientes. Los avisos llegan con Luma en primer plano.
- Actualiza Luma y el complemento de Playnite en la PC. La solicitud de revisión es un único identificador local de un juego existente. Caduca en 90 segundos. Durante una partida, Luma evita abrir el instalador. Si hay otra ficha abierta, vuelve a la biblioteca.
- La solicitud abre la vista de instalación o de seguimiento cuando está disponible. La tienda puede exigir una licencia, inicio de sesión o confirmación propia. No se aceptan condiciones ni se instalan programas mediante esta solicitud.
- La calidad automática ajusta límites al inicio de cada sesión. Si el escritorio está apagado, sigue siendo necesario un mecanismo de encendido compatible. Consulta la [guía de encendido](../companions/wake/README.md).

## Lectura y movimiento

En el teléfono abre **Más → Luma → Lectura y movimiento** o entra desde **Apariencia**. También puedes buscar «accesibilidad» en **Más**. La vista previa muestra el efecto al cambiar el tamaño del texto. Los ajustes se guardan por navegador y dirección de Luma. Funcionan incluso cuando el teléfono no tiene permiso para modificar la PC.

| Preferencia | Qué cambia |
| --- | --- |
| Normal, Grande o Extra | Ajusta los textos de lectura de la biblioteca, los ajustes, los avisos y las ayudas. Los botones del Deck y el teclado conservan sus tamaños para mantener la pantalla fija. |
| Reducir movimiento | Elimina transiciones y animaciones decorativas. Si el sistema del teléfono ya lo solicita, la opción se mantiene activa. |
| Más contraste | Resalta textos, bordes y el foco de navegación. |
| Reflejo de portada | Activa el color de la carátula en **Continuar jugando**. Si lo desactivas, se mantiene la paleta de Luma. |
| Zoom táctil | Solicita al navegador que admita la ampliación con dos dedos. La compatibilidad depende del navegador. |

**Restablecer** recupera estos ajustes locales y conserva los perfiles, el Deck y los colores de Windows. Si el almacenamiento del navegador está desactivado, la vista muestra un aviso y los cambios permanecen durante la sesión.

## Comprobaciones reproducibles

Las pruebas de [teléfono](../tests/companion71.cjs), [permisos](../tests/HubChecks.cs), [Playnite](../integrations/playnite/Modules110Tests.cs) y [streaming](../tests/Stream110.ps1) usan datos aislados. Para certificar un equipo real, termina una instalación con sus aprobaciones, inicia el juego y comprueba los controles. Después verifica vídeo, sonido, mando, reconexión y guardado en el equipo anfitrión con Moonlight.
