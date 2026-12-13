# Luma 5.8 · Deck ajustable

## Crea un panel que se pueda leer de un vistazo

Como punto de partida, prueba tres columnas y cuatro filas. Pon la GPU en un bloque de 2 × 2, sitúa FPS y temperatura en la columna derecha y deja las dos filas inferiores para Discord, música y luces. Puedes conservar tus botones actuales y modificar solo una casilla.

- **En Windows**, abre Deck, selecciona el teléfono y pulsa una tecla. En Widgets puedes elegir entre [21 lecturas](REVISION-57.md). Usa **Tamaño** para señalar la esquina inferior derecha de tu bloque. Pulsa **Vista previa**, revisa **Al pulsar** y termina con **Asignar → Guardar en el móvil**. **Deshacer** descarta la vista previa de la tecla. Arrastra para moverla o usa **Mover** y selecciona otra página y posición.
- **En el teléfono**, abre **Deck → Editar**, toca una tecla y entra en **Tamaño**. Elige las dimensiones y pulsa **Vista previa → Aplicar al Deck**. Revisa la distribución con **Vista previa** y pulsa **Guardar**. Para recolocar una tecla usa **Mover** y toca el destino. Puedes cambiar de página antes de elegir el destino.
- **Durante el uso**, toca para ejecutar la acción. Si la tecla muestra datos y no tiene un gesto de pulsación larga asignado, mantenla pulsada para ampliar la lectura. Las series numéricas incluyen mínimos y máximos de hasta 18 muestras recientes. El permiso de estadísticas y la disponibilidad de cada sensor determinan qué datos se pueden mostrar. El teléfono consulta estadísticas cada segundo con widgets visibles. La frecuencia real de los datos depende del sensor.

## Cómo se conserva la distribución

Las dimensiones en casillas se guardan como `wide` y `tall`. En diseños anteriores, el cero o un campo ausente significa una casilla en esa dirección. Cada rectángulo se almacena en la esquina superior izquierda. Las posiciones cubiertas no tienen una segunda acción. El servidor rechaza dimensiones negativas, superposiciones y cruces de página.

Al agrandar una tecla en el borde, su origen se ajusta hacia dentro. Primero se reservan sus casillas, después se conservan los botones que caben en su lugar y se reubican los demás por tamaño. El límite sigue siendo 90 posiciones por panel, incluidas las cubiertas. Si no se encuentra hueco, se conserva el diseño anterior. Usa la misma versión en los dos editores. Actualiza desde `/actualizar` sin borrar los datos de vinculación.

## Botones y teclas

Entra en **Periféricos → Botones y teclas** en Windows o **Periféricos → Botones** en el teléfono. El violeta indica la selección y el verde destaca asignaciones. Puedes elegir una sugerencia o buscar una acción y componer hasta seis pasos. En Windows aparece el siguiente selector al elegir un paso. En el teléfono pulsa **Añadir paso**. La asignación definitiva requiere guardarla.

Los botones de ratón dependen de los códigos que el receptor envía a Windows. Los atajos de teclado usan Ctrl + Alt salvo las funciones directas. Consulta [compatibilidad y límites](MAPAS-53.md). El mapa no modifica el firmware ni remapea señales internas de DPI.

## Gabinete y herramientas

En Windows arrastra el gabinete para girar y usa la rueda para acercarte. La animación de las aspas es ilustrativa. Se pausa al ocultar el modelo y respeta la configuración de animaciones del sistema. En móvil se usan ilustraciones vectoriales con tres encuadres. Los números de zona se comparten entre los dos modelos. El dibujo representa una distribución de referencia, que puede diferir del cableado de cada equipo. En Windows usa **Identificar durante 2 s** para comprobar la luz física antes de cambiarla.

**Más** conserva herramientas y ajustes propios. Para abrir Deck y Periféricos usa la navegación principal. El ratón y teclado virtuales del teléfono están en **Control**.

## Instalación y comprobación

El instalador `Luma-Setup-58.exe` actualiza escritorio y Hub. La integración de Game Bar continúa en la versión 5.7 con los [requisitos de registro y firma](REVISION-57.md). El diseño del Deck pertenece a Windows y al Hub.

Desde la raíz del proyecto, en Windows con las dependencias de compilación instaladas, ejecuta lo siguiente.

```powershell
.\scripts\build.ps1 -Test -Widget
.\build\Checks.exe --review-shell
node tests/Deck58.cjs
```

Las pruebas de geometría web se ejecutan con Node sin dependencias adicionales. Las capturas de escritorio usan un teléfono de ejemplo. Verifica también la sincronización HTTPS con hardware compatible antes de distribuir una versión nueva.
