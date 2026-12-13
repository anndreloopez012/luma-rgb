# Luma 5.9 · Editar desde el Deck

En Windows entra en **Deck** y elige el teléfono. En la web o en el móvil abre **Deck → Editar**. Las esquinas aparecen en las teclas ocupadas y en los widgets durante la edición.

| Gesto | Resultado |
| --- | --- |
| Clic o toque breve | Selecciona la tecla o abre su editor. |
| Arrastrar desde el centro | Mueve la tecla y conserva sus dimensiones. |
| Arrastrar una esquina | Cambia el ancho y el alto. La esquina opuesta mantiene su posición. |
| Soltar | Deja la distribución en el borrador. |
| Deshacer | Revierte el último arrastre antes de guardar o realizar otra edición. |
| Esc durante el arrastre | Cancela el gesto. En pantallas táctiles una interrupción del sistema también cancela el gesto. |

En la vista previa se muestran la posición, el tamaño y el número de páginas resultante. Al arrastrar se aplica el mismo ajuste a casillas que al soltar. La colocación se calcula siempre desde la distribución inicial del gesto. Las teclas desplazadas pueden pasar a otras páginas sin perder sus acciones. Si el nuevo rectángulo no cabe, al soltar se conserva el diseño anterior.

**Guardar en el móvil** en Windows o **Guardar** en el teléfono sincroniza el borrador. Las vistas previas son locales a cada editor. Si hay un cambio simultáneo, el servidor comprueba la revisión antes de guardar. Para mover una tecla entre páginas usa **Mover** y elige el destino. **Tamaño** sigue disponible para seleccionar las dimensiones con precisión.

El panel móvil en uso conserva el toque de acción y la pulsación larga de cada widget. Los gestos de edición están desactivados al salir de Editar.

## Actualización y pruebas

Instala `Luma-Setup-59.exe` y abre `/actualizar` en el navegador vinculado. Verifica que la cabecera dice 5.9. El formato de datos se mantiene compatible con [la distribución de 5.8](REVISION-58.md). El widget de Game Bar conserva su versión y sus requisitos de registro.

Desde la raíz, con las dependencias de compilación de Windows instaladas, ejecuta las pruebas de escritorio y de geometría web.

```powershell
.\scripts\build.ps1 -Test -Widget
.\build\Checks.exe --review-shell
node tests/Deck58.cjs
```

El escenario de Windows envía eventos a controles de una instancia de prueba. Comprueba las cuatro esquinas, el movimiento, la pérdida de captura, la reversión y el guardado de un widget ampliado. El conjunto de pruebas de JavaScript verifica que la esquina opuesta permanece fija, la página se conserva y la proyección no altera el original. Para probar en un teléfono real, amplía una tecla de 1 × 1 a 2 × 2, desplázala, pulsa Deshacer, guarda y vuelve a abrir Deck en Windows.
