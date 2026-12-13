# Compatibilidad y distribución de Luma 10.0

Consulta [las comprobaciones de la versión 10.0](VALIDACION-100.md) para distinguir las pruebas locales de las que requieren tu propio equipo.

Luma se instala por usuario en Windows 10 (compilación 17763 o posterior) y Windows 11 x64 con .NET Framework 4.8. El instalador puede obtener OpenRGB con conexión a Internet. Las funciones dependen del dispositivo, firmware, controladores, permisos y protocolos.

| Área | Detección | Controles disponibles |
| --- | --- | --- |
| Mandos | SDL y perfiles individuales. | [Salidas físicas y virtuales, requisitos y filtro](MANDO-81.md). |
| PC | WMI consulta placa, CPU, GPU, memorias, discos, red, pantallas y otras interfaces USB. | Inventario. Las métricas, el brillo y la iluminación requieren compatibilidad específica. |
| Teclado y ratón | Windows HID puede enumerar varias interfaces del mismo dispositivo. | Controles del sistema y macros de Windows. Sin programación de firmware. |
| Audio | Entradas y salidas activas de Windows. | Nivel y silencio donde lo permita el controlador. |
| Iluminación | [Catálogo OpenRGB 1.1](https://openrgb.org/devices_1.1.html). | Direct de hasta 512 LED por controlador o aplicación manual en determinados modos Custom. La RAM y algunos buses pueden requerir privilegios o controladores adicionales. |

En Windows abre **Más → Periféricos → Mi equipo**. En web o PWA usa **Periféricos → Inventario**. La lista web es de consulta y requiere Estadísticas. Audio avanzado permite ver las entradas y salidas. La aplicación comparte etiquetas y nombres con los teléfonos autorizados. La consulta de componentes se reutiliza durante 15 segundos.

Consulta la [detección en vivo de componentes, entradas y luces](DETECCION-66.md).

## Actualizar

1. Cierra Luma desde la bandeja e instala la versión nueva con la misma cuenta de Windows.
2. En el teléfono vuelve a abrir la aplicación. Si la cabecera conserva otra versión, abre la dirección HTTPS de la PC con la ruta `/actualizar` desde el navegador vinculado. Si el certificado no es válido, comprueba la huella en la PC antes de continuar.
3. Los accesos directos `/?tab=0` hasta `/?tab=8` funcionan también sin caché. La pantalla Control usa el índice 5. El acceso móvil depende de una red local IPv4 /24, del certificado y de las reglas de firewall del equipo.

## Compartir

Genera el paquete con scripts/setup.ps1. Distribuye el instalador y su huella SHA-256. No copies la carpeta del usuario, certificados, claves, configuraciones de red ni teléfonos. Conserva los [avisos de terceros](TERCEROS.md) y revisa las condiciones de cada paquete. Este paquete no tiene firma Authenticode. Prueba en una instalación limpia antes de anunciar modelos compatibles. Registra versión de Windows, marca, modelo, conexión y función verificada, sin identificadores personales. El panel permanece en la red de cada usuario.

En el Hub, abre Periféricos en la cabecera. En Gabinete o Teclado elige una zona y revisa la vista previa antes de aplicar. Audio y Micrófono ofrecen controles por dispositivo. Entrada y Macros requieren confirmación en Windows al guardar. En Deck pulsa Editar, elige una tecla, revisa el dibujo, aplica y guarda el panel.

## Diagnóstico de campo

En **Más → Diagnóstico → Informe** puedes guardar un JSON local con familias de fabricantes, recuentos de grupos, disponibilidad de contadores de Windows y modos de salida. Se omiten identificadores USB, nombres libres, cuentas y rutas. Los grupos corresponden a entradas del inventario, incluso si varias pertenecen al mismo producto. El informe no se sube a Internet.

El monitor consulta NVML cuando está disponible. En su ausencia consulta el motor de GPU más ocupado de Windows entre todos los adaptadores, sumando los procesos por motor y limitando el resultado al 100 %. Si Windows omite el contador, reintenta tras dos minutos. Esta lectura no proporciona vatios, temperatura ni una certificación de hardware.
