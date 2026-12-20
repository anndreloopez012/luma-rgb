# Perfiles de hardware de Luma 6

## Dónde encontrar los controles

- **Luces** muestra la gráfica, refrigeración, gabinete y memoria que expone el motor RGB. En Windows, las zonas desconectadas quedan atenuadas. En el móvil aparece un selector de zonas presentes y el dibujo ajusta el número de memorias.
- **Periféricos → Iluminación** en Windows y **Accesorios** en el teléfono permiten vincular controles adicionales y editar sus LED. El vínculo individual conserva el mapa de colores previo. Un dispositivo con modo manual pide confirmación en Windows antes de guardar cambios en su memoria.
- **Periféricos → Botones y teclas** en Windows y **Periféricos → Mouse** en el móvil muestran los controles de tu ratón. Consulta [Botones y teclas](MAPAS-53.md) para identificar el G604 o detectar un botón adicional en la PC.
- Al cambiar hardware, espera a que termine la detección y pulsa **Actualizar**. El teclado toma los símbolos de las teclas OEM de la distribución activa de Windows al abrir Luma. Si cambias de idioma mientras usas la aplicación, reiníciala para volver a leer los símbolos.

## Comportamiento por capacidad

| Detección | Experiencia |
| --- | --- |
| G604 LIGHTSPEED | Con el receptor y el perfil de fábrica verificados, Botones G convierte G7, G8 y G9 en F13, F14 y F15 para juegos. Una macro sustituye la función del botón asignado. El teclado conserva sus números. |
| Otro ratón o modelo sin identificar | Vista HID con X1, X2, clics y desplazamientos. Detectar botón reconoce B6–B17 si Windows informa una señal de ratón independiente. Las asignaciones guardadas del G604 pueden eliminarse aunque esté desconectado. |
| Teclado | Atajos de Windows para todos los teclados, filas de navegación, teclado numérico y teclas de función. El mapa RGB de cada teclado se genera aparte con las etiquetas de cada LED. |
| Gráfica, refrigeración y gabinete en modo Direct | Primera unidad compatible por categoría. Hasta cinco segmentos de refrigeración y dos de gabinete, ajustados al número de LED. Se conserva la distribución de Kraken X3 de 33 LED y Smart Device V2 de 16 LED. |
| Memoria RGB | Hasta cuatro zonas de memoria, ordenadas por la ubicación que informa el motor. Sin direcciones de bus fijas. En instalaciones con servidor de RAM separado se toma la memoria de ese servidor. |
| Controladores adicionales | El servidor principal conserva el resto de accesorios en Periféricos. El servidor externo opcional del puerto 6742 requiere vinculación individual. |
| Dispositivo sin control RGB compatible | Inventario de Windows o indicación de solo detección cuando el sistema lo enumera. |

## Alcance técnico

La clasificación usa el campo de tipo del protocolo de OpenRGB y la longitud de cada mapa. Para control directo se comprueba el modo Direct, de 1 a 512 LED y la coincidencia entre LED y colores. El motor trata algunas bombas y concentradores como tiras, por lo que Luma reconoce familias concretas por nombre y deja las tiras ambiguas para vinculación manual.

La ubicación del controlador solo ordena módulos. Permanece en el proceso de Windows. Las zonas representan posiciones lógicas y pueden cambiar si se reorganiza el hardware. Comprueba la zona con **Identificar** antes de personalizarla.

Los diagramas son representaciones de controles disponibles. La compatibilidad depende de lo que informan Windows, el firmware y OpenRGB. Los atajos son globales salvo las señales de receptor especificadas. Luma no programa el firmware, no modifica las curvas de refrigeración y no agrega acceso a botones propietarios que Windows no recibe.

## Verificación

Ejecuta `scripts\build.ps1 -Test` desde PowerShell para comprobar la selección por tipo, exclusión de duplicados, perfiles de memoria, perfiles NZXT, G604 y distribución de 1 a 512 LED. Las pruebas de `tests/Hardware60.cs` simulan controladores sin escribir en hardware.
