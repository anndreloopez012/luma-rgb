# Luma Hub 8.0 · Panel móvil

[Primera conexión](HUB.md) · [Paneles del Deck](DECK-MOVIL-60.md) · [Mandos](MANDO-68.md)

## Qué puedo hacer desde el móvil

| Vista | Uso | Permiso de la PC |
| --- | --- | --- |
| **Monitor → Diagnóstico** | Comprueba el estado de la PC, atiende los avisos primero y pulsa **Reanalizar** para repetir la lectura. El anillo indica cuántas comprobaciones están listas del total. | Estadísticas |
| **Monitor → Resumen o Sensores** | Pulsa una lectura para ver su tendencia, mínimo y máximo de hasta 18 muestras. Una lectura en pausa conserva la última muestra. | Estadísticas |
| **Juegos** | Filtra por tienda o busca por nombre y plataforma. Comprueba tiempo de juego, inicios, última partida y logros cuando los proporciona la biblioteca. | Juegos y ventanas |
| **Monitor o Deck → Avisos** | Consulta los eventos nuevos de partidas, amigos, instalaciones y logros. Puedes silenciar el aviso flotante y vaciar la lista. | Juegos y ventanas |
| **Control → Texto** | Confirma el pegado en Windows. Al terminar se vuelve a consultar si el control de teclado y ratón sigue habilitado. | Control remoto |
| **Mando** | Comprueba la salida real por jugador. Si aparece **Físico por seguridad**, cambia de modo o reconecta para reintentar. Si ves **Suelta botones y gatillos**, deja el mando en reposo. | Control remoto |
| **Deck → Encender** | Guarda los datos de conexión y abre [Luma Wake](../companions/wake/README.md) u otra aplicación del teléfono capaz de enviar la señal Wake-on-LAN. | Energía y Ethernet preparada |

**Biblioteca.** Los favoritos del Hub mantienen el orden que asignes desde el teléfono. El filtro **Favoritos de Playnite** muestra los marcados en esa biblioteca sin alterar el orden del Hub. Si un juego está descargándose o pendiente de instalación, su tarjeta abre la consola de la PC. No inicia una instalación. Las portadas se piden a la PC a medida que se acercan a la zona visible. Sin miniatura verás el icono de la categoría.

**Avisos.** El primer lote sirve de referencia. Mientras el Hub está abierto y visible, la lista retiene en memoria hasta 40 eventos nuevos. El aviso flotante se omite durante la edición y al usar Control. El historial se borra al recargar, cambiar de sesión o perder el permiso. La disponibilidad depende del proveedor de eventos, de que Playnite publique su actividad y de las cuentas vinculadas. No hay entrega de notificaciones en segundo plano por un servicio externo.

**Diagnóstico.** El informe móvil es de solo lectura. La disponibilidad de datos de FPS, temperaturas, ventiladores y consumo depende del hardware y de las fuentes de telemetría activas. Si la PC ejecuta una edición anterior, las funciones nuevas pueden quedar sin datos. Las tarjetas básicas conservan su funcionamiento.

## Mis equipos y cambios de dirección

1. En **Más → Este dispositivo → Mis equipos** escribe un nombre y una IPv4 privada. Si no hay conexión, abre **Mis equipos** en la pantalla inicial. También puedes escanear el QR de otra PC.
2. Los accesos guardados usan HTTPS en el puerto 8787. La lista de hasta 12 entradas pertenece al almacenamiento de este origen web y este navegador. Un acceso guarda solo un nombre y una IP. Cada equipo exige su propia sesión y sus propios permisos. El navegador puede abrir otra pestaña al cambiar de origen.
3. Si cambió la IP, comprueba la nueva dirección en **Conectar móvil** de Windows. Revisa la regla de red y verifica el certificado según la [guía de conexión](HUB.md). El QR de otra IP privada requiere una confirmación explícita antes de abrir la dirección. El lector descarta enlaces de Internet, direcciones ambiguas y códigos de formato incorrecto. Nunca aceptes una advertencia de certificado.
4. **Quitar** borra un acceso de la lista. Para finalizar una sesión usa **Desvincular teléfono** o revoca el dispositivo en Windows. Antes de cambiar de dirección, guarda o exporta el trabajo del Deck.

## Encender desde el teléfono

La PC debe tener Ethernet y Wake-on-LAN preparados. En el panel de encendido pulsa **Guardar para usar sin conexión** con el equipo encendido. La MAC y la dirección de difusión quedan en el navegador hasta que las olvides o Luma retire la opción. El enlace **Encender con Luma** requiere una aplicación del teléfono que atienda el esquema `luma://wake`. Si falta, configura una aplicación Wake-on-LAN con los datos de la pantalla. Usa la misma red local y prueba primero desde suspensión. El arranque en frío depende de la placa, del adaptador y del firmware.

## Verificación de desarrollo

Con Node.js, Edge y Playwright Core, ejecuta desde la raíz del repositorio lo siguiente.

```powershell
node .\tests\mobile62.cjs
node .\tests\mobile67.cjs
node .\tests\companion71.cjs
node .\tests\offline67.cjs
node .\tests\Deck58.cjs
```

Define `LUMA_TEST_EDGE` o `LUMA_TEST_PLAYWRIGHT` si necesitas indicar rutas locales. `LUMA_TEST_OUTPUT` permite guardar capturas de los casos de prueba. El entorno usa datos de demostración y comprueba los controles en tres tamaños, el tratamiento de avisos, enlaces y direcciones, cambios de permisos, recuperación, portadas y disponibilidad de rutas sin conexión. La prueba no despierta un equipo, no inicia juegos y no reemplaza la comprobación en teléfonos físicos.
