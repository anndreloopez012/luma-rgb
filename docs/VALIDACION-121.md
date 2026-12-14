# Luma Hub 12.1 RC · Encendido y reconexión

La PWA funciona sin instalar una utilidad de encendido en el móvil **cuando existe un emisor compatible en la red**. Si solo quedan un router convencional y teléfonos, se dispone del [proyecto nativo de Luma Hub](../companions/wake/README.md) para reunir el panel y el envío Wake-on-LAN. La compilación para iOS aún requiere firma y autorización de Apple para un iPhone físico.

## Qué se comprobó

| Área | Resultado | Alcance |
| --- | --- | --- |
| [Windows y permisos](../tests/HubChecks.cs) | 826 pruebas en la compilación local | Incluye validación de las direcciones, protección con DPAPI, restauración y retirada del emisor. |
| [Panel y caché](../tests/relay121.cjs) | Dos escenarios aprobados en Edge a 320 × 640 | Un escenario devuelve un estado de error. El otro instala el servicio de caché real, actualiza el permiso de red y bloquea las descargas de la PC. Emisor simulado, un POST por toque, sin cookies ni referencia, sin reenvío al reconectar. Se ensayan también caducidad, sesión no válida y retirada del permiso. |
| [Emisor local](../companions/relay/test.cjs) | 74 casos aislados | Origen del navegador, red local, destino fijo, límites de frecuencia, formato del paquete y errores. |
| [Android e iOS](https://github.com/anndreloopez012/luma-rgb/actions/runs/49225334433) | Compilaciones y pruebas automáticas aprobadas | Android con firma de prueba, iOS para simulador y compilación sin firma para dispositivo. En local se probó el lector Android con vídeo sintético. |
| [Instalador publicado](https://github.com/anndreloopez012/luma-rgb/actions/runs/49225684068) | Instalación, reparación y desinstalación aprobadas en Windows Server 2022 | Se comprobaron las huellas fijadas en la [prueba de instalación](../tests/Clean100.ps1). Versión de prueba sin firma de editor. |
| Servidor en una instalación actualizada | Verificados tres accesos a la página y 22 recursos HTTPS, nueve rutas privadas rechazadas sin permiso | Se conservaron la vinculación del teléfono y la configuración existente. |
| [Página del proyecto](../tests/Site115.cjs) | 24 guías verificadas en siete tamaños | Incluye la guía de Wake-on-LAN, la descarga y la navegación móvil. |

## Qué queda por probar

- Encender un equipo real desde la PWA con [Luma Relay o Home Assistant](../companions/relay/README.md), incluida la autorización local del navegador y un certificado de confianza. La recepción de la petición en Home Assistant no demuestra que su automatización haya encendido el equipo.
- En Android y en un iPhone firmado, probar el QR con cámara real, el certificado del servidor, la reconexión al regresar del segundo plano, los permisos de red y el envío por Wi-Fi.
- Probar primero la suspensión y, si el hardware lo admite, un apagado completo. Confirmar que Windows inicia Luma y que el panel vuelve a estar en línea. No considerar una confirmación de envío como prueba de arranque.

[Preparar el encendido](../companions/wake/README.md) · [Privacidad y revocación](PRIVACIDAD.md) · [Pruebas anteriores](VALIDACION-120.md)
