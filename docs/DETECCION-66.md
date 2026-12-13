# Inventario en vivo y luces · Luma 6.6

[Inicio](../README.md) · [Controles del mando](MANDO-65.md) · [Compatibilidad](COMPATIBILIDAD.md) · [Terceros](TERCEROS.md)

## Cómo aparece un dispositivo

En Windows abre **Periféricos → Mi equipo**. Desde el teléfono abre **Periféricos → Inventario** con permiso de Estadísticas. Para ver las entradas y salidas de sonido también necesitas Audio avanzado. El listado se actualiza en segundo plano. Los grupos abiertos mantienen su estado mientras consultas el inventario móvil.

Al entrar en Windows, Luma consulta los componentes y los dispositivos conectados. Agrupa las distintas interfaces de un receptor cuando Windows indica que comparten contenedor. Al conectar o quitar USB o HID, las notificaciones de un mismo cambio se agrupan durante un intervalo breve. No se bloquea el panel esperando a WMI. Las pantallas y la reanudación también provocan una actualización.

El estado móvil se actualiza al recibir la siguiente respuesta del Hub, normalmente en unos segundos. Si estás editando una acción, Luma conserva el borrador y avisa de que el equipo cambió. El botón **Actualizar dispositivos** permite consultar de nuevo. Una conexión física, la identificación por Windows y la disponibilidad de la iluminación pueden producirse en momentos diferentes.

## Controles según la capacidad

| Estado | Uso |
| --- | --- |
| **Zonas de Luma** | Cambia el gabinete, la gráfica, la refrigeración o la RAM desde Luces si el motor admite la zona. |
| **RGB en vivo** | Vincula el accesorio para sincronizarlo o asigna un color independiente. |
| **Mapa manual** | Ajusta las luces mediante un envío explícito. Algunos dispositivos conservan el mapa en su memoria. |
| **Solo configuración** | Windows reconoce el dispositivo. Los controles de color aparecen solo si el motor permite utilizarlos. |
| **Indicador de estado** | Un piloto de conexión o batería se conserva para su función original. |

La aplicación móvil muestra la pestaña de iluminación del teclado o el ratón cuando hay una salida compatible de esa clase. El receptor de un Logitech G604 previamente vinculado puede mantener sus botones configurables aunque falte el descriptor RGB. Un receptor genérico por sí solo no habilita ese perfil. Dos receptores indistinguibles necesitan identificación adicional.

## Si algo falta

- Si Windows detecta una gráfica y no ves sus luces, espera a que el controlador de vídeo y OpenRGB completen su inicio. Algunos accesorios tardan más de veinte segundos. **Actualizar** vuelve a consultar el inventario y el servicio RGB. Si este último sigue sin registrar la gráfica, cierra Luma desde su bandeja y vuelve a abrirlo.
- Evita que varios programas controlen la misma luz. Si el motor requiere acceso especial a la RAM, consulta [la guía de configuración](DESARROLLO.md).
- Si dos accesorios comunican identificadores idénticos y no hay una ubicación fiable, Luma evita asignarles colores por el orden de la lista. Comprueba el vínculo después de cambiar de puerto.
- Si la PWA conserva una versión antigua, abre la ruta `/actualizar` con el navegador ya vinculado. No borres los datos y detente ante avisos de certificado.

## Verificación para desarrolladores

```powershell
.\scripts\build.ps1 -Test
.\tests\Inventory66.ps1
node .\tests\mobile62.cjs
```

La última prueba requiere Edge y playwright-core. Usa datos simulados en tres tamaños de pantalla. El conjunto de escritorio incluye un servidor de prueba del [protocolo de OpenRGB](https://codeberg.org/OpenRGB/OpenRGB/src/tag/release_1.1/Documentation/OpenRGBSDK.md) con cambios de controlador sin variar el número de dispositivos. El modo antiguo utiliza una nueva enumeración periódica. El Hub transmite revisiones de inventario y de iluminación según los permisos. Las rutas e identificadores de Windows usados para agrupar receptores permanecen en el PC.

Estas pruebas no acreditan la compatibilidad de una marca completa. Para incorporar un modelo documenta su conexión, versión de firmware, funciones disponibles, permisos y resultado antes y después de desconectarlo.
