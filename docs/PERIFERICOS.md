# Luma Hub 8.0

## Instalación y detección

Usa Luma-Bundle-80.exe en Windows 10 u 11 x64 con .NET Framework 4.8. El asistente descarga y comprueba OpenRGB si seleccionas la opción de iluminación. Para revisar los modelos abre [el catálogo](CATALOGO-80.md). Al abrir Luma, el proceso incluido escucha en la interfaz local 127.0.0.1 y el puerto 16842. La detección puede tardar durante el arranque. El motor de RAM de instalaciones anteriores se conserva en el puerto 16843. En una PC nueva, el acceso a ciertos buses exige controladores y permisos específicos que el instalador no concede. El puerto 6742 sigue siendo opcional para quien ya tiene un servidor propio.

Abre **Más → Periféricos** o el menú de la bandeja. Tras conectar un accesorio, pulsa Actualizar. Algunos modelos se enumeran solo al arrancar el motor. Si dos utilidades compiten por el mismo dispositivo, elige cuál controla su iluminación. Consulta el [catálogo de compatibilidad de OpenRGB](https://openrgb.org/devices_1.1.html). Se necesita modo Direct para el control por Luma.

| Vista | Controles | Alcance |
| --- | --- | --- |
| Iluminación | Vinculación, intensidad, color y mapa de LED | Controladores Direct con 1–512 LED. En modo Custom activo con guardado automático y color por LED se ofrece un envío manual del mapa con confirmación. La lista de nombres viene del dispositivo. |
| Audífonos | Volumen, silencio y medidor | Salidas activas de Windows, incluidas HDMI y virtuales. |
| Micrófonos | Nivel, silencio y medidor | Entradas activas que expone el controlador. No guarda audio. |
| Ratón y teclado | Velocidad del puntero, rueda, repetición y demora | Ajustes del usuario de Windows. El inventario HID puede mostrar varias interfaces del mismo equipo. |
| Macros | Ctrl + Alt + F1 a F11 y botones laterales 1 y 2 | Afectan a todas las aplicaciones. Los botones laterales mantienen su función original. |

En **Iluminación**, vincula un accesorio. En **Mapa de luces**, selecciona las teclas y elige un color. Pulsa **Heredar** para regresar al color del accesorio. Las excepciones respetan el brillo y el apagado general. Si conectas dos dispositivos idénticos, revisa el orden tras reconectarlos.

Cada macro encadena hasta seis acciones predefinidas. Suelta los modificadores para ejecutarla. El editor marca los atajos ocupados. Guarda las asignaciones en la cuenta local de Windows. No se graban pulsaciones ni se escriben perfiles en el firmware. Las macros de escritorio y las secuencias de Deck son independientes.

## Control móvil

Abre **Control** en la barra inferior. En **Conectar móvil → Permisos** autoriza una vez el ratón y el teclado para ese teléfono. Mueve el dedo en el panel, toca para hacer clic y desliza en el carril derecho para desplazar. Texto escribe hasta 300 caracteres directamente en la ventana activa y conserva el portapapeles. Deck ofrece Encender junto a Editar cuando Ethernet está autorizada para despertar la PC y el dispositivo tiene permiso de Energía. Guarda la ficha para consultarla sin conexión. La señal UDP sale de la app Wake-on-LAN del teléfono. Consulta la [guía de conexión](LUMA-5.md).

## Límites y compilación

El soporte varía por modelo. La velocidad del cursor es un ajuste de Windows. El DPI del sensor, acceso a teclas propietarias, firmware, filtros DSP, cancelación de ruido, ecualización y memoria interna dependen de interfaces específicas y quedan fuera de esta versión.

Para compilar sigue los pasos de [Luma 5.0](LUMA-5.md) con Inno Setup 6.7.4. El script de empaquetado valida SHA-256 de los archivos oficiales y crea un directorio de preparación independiente. El resultado es build/Luma-Setup-60.exe. El instalador final funciona sin descargar el motor. Los datos privados de una instalación no se distribuyen.

En el Hub, abre Periféricos en la cabecera. En Gabinete o Accesorios elige una zona y revisa la vista previa antes de aplicar. Audio y Micrófono ofrecen controles por dispositivo. Entrada y Macros requieren confirmación en Windows al guardar. En Deck pulsa Editar, elige una tecla, revisa el dibujo, aplica y guarda el panel.
