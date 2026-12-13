# Luma 10.0 · Resultados de la versión de prueba

[Control y Deck](HUB-100.md) · [Mando](MANDO-81.md) · [Tienda](../integrations/playnite/Guia-Playnite.md) · [Encender la PC](../companions/wake/README.md) · [Firma](FIRMA-80.md)

Esta edición permite ensayar el conjunto en Windows x64. Los resultados describen los entornos medidos. El objetivo es publicar una versión estable tras validar el resto de la matriz con hardware real.

## De 8.1 a 10.0

| Entrega | Qué puedes probar | Límite |
| --- | --- | --- |
| 8.1 · Mandos | Prueba por jugador, latido del sensor, pulsos, contador de cruceta, seguimiento de la salida y reconexión. | Nintendo nativo funciona sin VIIPER. Switch 2 Pro virtual es experimental y requiere un proveedor externo y aislamiento comprobado. |
| 8.5 · Ecosistema | Medición por dispositivo de audio, escritorio remoto desde un teléfono autorizado, logros, estado social y seguimiento de instalaciones. | Los eventos y el estado dependen de las integraciones activas. El permiso de control sigue vigente hasta revocarlo, caducar la vinculación o desconectar el Hub. |
| 9.0 · Consola | Colección de Playnite con filtros, seguimiento de descargas, logros, emulación y servicio de transmisión. | Los emuladores, juegos y clientes se configuran de forma independiente. Steam y GOG conservan su confirmación. Xbox necesita una licencia que Windows reconozca. |
| 10.0 · Distribución | Instalador por usuario, pruebas en Windows limpio, informes de compatibilidad, preparación de firma, recuperación y trabajos móviles. | El paquete público es de prueba. Carece de firma de editor. El módulo de actualización desatendida necesita una compilación con firma válida del mismo editor. |

## Resultados de comprobación

| Superficie | Método | Resultado |
| --- | --- | --- |
| Escritorio | Compilación .NET Framework y Web Hub local | 419 comprobaciones con catálogo de prueba local y 33 de inventario. Se comprobó el arranque, la respuesta HTTPS del panel instalado y el rechazo de controles anónimos. |
| Mando | Proveedores aislados y SDL | 221 comprobaciones de motor y 16 de propiedad y recuperación del filtro. Incluye cambio de perfil, flancos, desconexiones simuladas y formato VIIPER. |
| Dos mandos Switch | Aplicación externa SDL y XInput en Windows 11 | Dos salidas Xbox y dos ranuras XInput. Al cambiar de modo se detectaron dos PS4 o dos Switch nativos y cero ranuras XInput adicionales. Los dos giroscopios entregaron muestras. Los pulsos fueron aceptados por SDL pero no se percibieron en la prueba de campo. La ausencia de dispositivos adicionales no demuestra la ausencia de acciones duplicadas en todos los juegos. |
| Switch 2 Pro virtual | Dos salidas independientes sobre usbip-win2 y VIIPER 0.10.0 | Windows enumeró ambos HID. En dos pasadas se leyó una pulsación y liberación de cruceta por controlador. Son entradas sintéticas. La compilación de SDL usada para contrastar enumeró los joysticks, pero no obtuvo un mapeo de gamepad utilizable. La compatibilidad depende del cliente. |
| GPU y audio | Ryzen, NVIDIA, controlador de pantalla virtual, periféricos Logitech y audio de Windows | Funcionaron la detección y la lectura de los contadores disponibles. Intel y AMD Radeon tienen pruebas de clasificación y de agregación, pendientes de prueba física. |
| Pantallas | Edge con datos de prueba | Deck y Control ajustados a 320 × 568, 390 × 844, 568 × 320, 844 × 390 y 1040 × 768. Cambio de páginas, editor, gestos, controles y revocación. Otras pruebas cubren 11 860 casos de movimiento y tamaño, 19 recursos públicos, nueve secciones sin conexión y migración de caché. |
| Playnite | Versión 1.14.0 del tema y extensión, SDK real y datos de prueba | 38 archivos comprobados en el paquete y el destino. Pruebas WPF de 15 pestañas y 27 estados. No se efectuaron compras, instalaciones de títulos ni transmisiones reales. |
| Windows limpio | [Ejecutar y desinstalar la variante básica en Windows Server 2022](https://github.com/anndreloopez012/luma-rgb/actions/runs/49178421820) | Correcto. La prueba incluye rechazo de Game Bar sin requisitos y sin firma. Consulta [el alcance del ensayo](LIMPIA-100.md). Se necesita un MSIX firmado y un equipo de consumo para demostrar la instalación positiva sin modo desarrollador. |
| Móvil nativo | [Android y Xcode](https://github.com/anndreloopez012/luma-rgb/actions/runs/49176952412) | Correcto. APK de prueba, AAB sin firma y ZIP de simulador disponibles como artefactos de duración limitada. Swift, simulador y compilación para dispositivo sin firma comprobados. No se han publicado en tiendas. |
| Recuperación | Casos automatizados sobre archivos temporales | Suma incorrecta rechazada, reversión ante tiempo agotado y excepción, copia previa conservada al terminar correctamente. La ruta completa requiere dos ediciones reales firmadas. |

## Cómo repetir las pruebas

Usa la [guía de desarrollo](DESARROLLO.md) para preparar Windows. Ejecuta `pwsh -File scripts/validate80.ps1` para comprobar escritorio, entradas y Hub. El catálogo real es opcional, por eso el número de comprobaciones varía entre la PC y los entornos de integración continua. La integración Playnite tiene su [propia guía](../integrations/playnite/README.md).

Para reportar un modelo diferente, usa **Más → Diagnóstico → Informe** y adjunta el resultado solo tras revisarlo. Añade modelo, versión del controlador, acción esperada y resultado observado. Evita capturas con nombres de usuario, direcciones, QR o códigos.

### Pruebas que siguen abiertas

- Dos jugadores reales en una misma partida, pulsaciones antes y después de desconectar uno, vibración física y detección Switch 2 Pro en un mando que no sea Nintendo.
- Muestras de fabricantes adicionales, GPU Intel y Radeon, hardware RGB con controladores diferentes y equipos con varias tarjetas activas.
- Instalación real por tienda con cada tipo de licencia, reconexión de Moonlight y retorno al menú tras una sesión de juego.
- Prueba del actualizador y registro del widget con identidad de editor. Wake-on-LAN tras suspensión y apagado compatible en Android e iOS con permiso de red local.
