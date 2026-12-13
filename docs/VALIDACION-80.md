# Luma Hub 8.0 · Guía y pruebas de la edición preliminar

[Mandos](MANDO-68.md) · [Teléfono](HUB-71.md) · [Compatibilidad](CATALOGO-80.md) · [Playnite](../integrations/playnite/Guia-Playnite.md) · [Encendido](../companions/wake/README.md)

## Revisar el equipo

Desde la bandeja selecciona **Diagnóstico** o abre **Más → Diagnóstico**. En el teléfono usa **Monitor → Diagnóstico** con el permiso de Estadísticas. El panel recoge el estado de las luces, la RAM, los mandos, el acceso móvil, la biblioteca, Steam, Discord y la transmisión. El número del anillo cuenta categorías activas. El gris indica espera, el ámbar pide revisión y el verde indica actividad. Una aplicación abierta puede estar sin sesión.

![Vista de diagnóstico con datos de prueba](visual/diagnostico80.png)

- **Analizar** solicita otro inventario de Windows y actualiza el resumen. Pulsa una tarjeta para ver el apartado asociado. Las de Steam y Discord permiten abrir los clientes.
- **Reconectar servicios** vuelve a consultar los dispositivos RGB y la biblioteca e intenta levantar el panel local si ya estaba configurado. Los juegos y el resto de las aplicaciones permanecen abiertos.
- **Más → Mantenimiento → Compatibilidad** permite buscar entre 19 guías de hardware y añadir [fichas declarativas](CATALOGO-80.md). Una guía explica las funciones compatibles. El controlador y el dispositivo determinan qué se puede accionar.
- Tras una excepción grave administrada, la aplicación puede reintentar una vez el inicio en la bandeja. Otro fallo en cinco minutos interrumpe los reintentos. Cerrar desde el menú no provoca un reinicio.

## Copias y actualizaciones

![Mantenimiento](visual/taller80.png)

1. En **Guardar perfiles** se genera una copia .luma en la carpeta local de Luma. Se protegen el Deck de PC y los ajustes seleccionados mediante la cuenta actual de Windows. Las credenciales y las autorizaciones móviles quedan excluidas. Los diseños de los teléfonos se exportan en JSON aparte. Pueden contener nombres de juegos.
2. **Restaurar copia** admite las copias creadas por esta cuenta en la carpeta de Luma. Elige una, confirma y vuelve a abrir Luma al terminar la partida. Antes de aplicar el cambio se guarda el estado anterior. Los paneles de los teléfonos se importan por separado en su editor.
3. **Aviso al iniciar** consulta GitHub en segundo plano con autorización del usuario. **Buscar actualización** y **Versión anterior** preparan el instalador, verifican el tamaño y SHA-256 de cada parte y abren la carpeta. La instalación es manual, incluida la vuelta a una edición previa. La compilación preliminar se publica sin firma de editor. Mantén juntos el EXE y las tres partes.
4. El asistente de Windows permite elegir el arranque en consola. **Primeros pasos** se puede volver a abrir desde Mantenimiento. Los proveedores de juegos y el widget pueden requerir configuración adicional.

## Qué se validó

| Área | Pruebas y alcance |
| --- | --- |
| Aplicación de escritorio | 362 comprobaciones sin biblioteca privada y ocho lecturas adicionales de carátulas en el ensayo local. Se revisaron la navegación, las vistas en la ventana principal, el cambio de tamaño y la lectura de una copia del catálogo. |
| Recuperación y catálogo | Copias cifradas, datos alterados, exclusión de credenciales del conjunto permitido, validación de manifiestos y archivos de actualización. 27 comprobaciones de catálogo incluidas en el total. |
| Mandos | 179 casos del motor con cinco dispositivos simulados, recorrido completo de gatillos, aislamiento estricto y retorno. 16 casos de verificación y recuperación del filtro. |
| Luces e inventario | 33 pruebas de inventario y comprobaciones de protocolo en escritorio. La representación visual de cada marca requiere una prueba física. |
| Playnite 10.67 | Tema y complemento 1.13.0. Ensayo de instalación en copia aislada con 38 recursos, comprobaciones de reversión, 14 vistas y 18 comprobaciones de biblioteca. Se repitió la transición WPF de arranque sobre el tema instalado con movimiento activado y desactivado. |
| Panel móvil | Edge con respuestas simuladas a 320 × 680, 390 × 844 y 1040 × 768. Sesiones, avisos, diagnóstico, monitor, control remoto, cámara simulada, portadas y cambio de dirección. Se probaron la caché sin conexión y 11 860 escenarios de movimiento y tamaño del Deck. |
| HTTPS instalado | Se verificaron el certificado local, tres rutas, 19 recursos y el rechazo de llamadas anónimas a inventario, diagnóstico, catálogo, eventos y portadas. |
| Luma Wake | Android se compiló sin firma y superó 139 pruebas de validación y generación del paquete de encendido. La revisión de iOS abarcó la sintaxis y el proyecto. Requiere compilación y firma con Xcode y autorización de Apple para el envío de difusión. |

## Qué falta comprobar en equipos reales

- Instalación desde cero y vuelta a la versión anterior en una segunda PC. Antes de distribución estable, probar una versión [firmada](FIRMA-80.md) y el registro de Game Bar sin modo de desarrollo.
- Lanzamiento, cancelación y regreso con un juego de cada tienda. Los permisos para instalar, las ubicaciones y los diálogos finales siguen las reglas del proveedor. En **Extensiones → Mi consola** comprueba la actividad, las instalaciones, la emulación y la transmisión.
- Dos mandos físicos a la vez, una pulsación por acción, cambio a Xbox y vuelta al perfil, además de vibración y giroscopio. Nintendo utiliza el controlador físico.
- Android e iPhone reales, cambio de red, cámara, suspensión, alertas mientras se usa la PWA y encendido desde apagado. La PWA necesita una aplicación nativa compatible para Wake-on-LAN.
- Sesiones reales de Steam Friends, Discord, logros de cada tienda, conexión desde Moonlight y diferentes combinaciones de GPU, RAM y periféricos.

## Repetir las pruebas

Desde Windows x64 con PowerShell 7, .NET Framework 4.8, Node.js, Edge y playwright-core, ejecuta `./scripts/validate80.ps1`. Con Playnite 10.67 instalado añade `-WithPlaynite` para probar también el módulo específico. La revisión visual del escritorio se ejecuta con `.\build\Checks.exe --review-shell`. Sus capturas locales pueden reflejar datos del equipo. Revisa cada captura antes de publicarla.


### Verificar la publicación desde Windows

El cliente de actualización usa TLS 1.2 y comprueba el certificado HTTPS. Una vez publicado el canal, ejecuta `.\tests\UpdateChannel80.ps1 -PackageDirectory "C:\Ruta\Paquete"` con el directorio donde extrajiste el EXE y los tres archivos BIN. La prueba usa el mismo código .NET Framework que Luma y comprueba que cada parte coincide con la huella publicada. No ejecuta el instalador.
