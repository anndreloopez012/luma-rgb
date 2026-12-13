# Luma 5.6 · Una interfaz compartida

La nueva onda combina el color base con el acento de la sección actual. Es un elemento de identidad visual. El consumo de CPU y GPU se representa en el gráfico de Monitor con sus dos curvas etiquetadas. El punto al final marca la última muestra válida.

## Cómo usar las tres superficies

- En Windows abre Luma desde la bandeja. En Monitor se mantienen Resumen, Sensores y Sesiones. La transición del encabezado termina tras diez pasos. Mover el puntero dentro del mismo botón ya no exige repintar la ventana completa.
- En el teléfono abre la ruta `/actualizar` del Hub vinculado y comprueba que veas 5.6. La navegación conserva la posición de las acciones habituales. La interfaz respeta la preferencia de movimiento reducido, limita las animaciones ambientales y evita reconstruir listas de sesiones que siguen iguales.
- Para el panel flotante consulta la [guía del widget](WIDGET-56.md). Puedes ampliar el panel para ver el código de color o reducirlo y conservar solo la paleta y los tres modos.

El [mapa de navegación y la revisión de Windows](REVISION-55.md) siguen vigentes. El instalador de escritorio se genera como `build/Luma-Setup-56.exe`. El paquete UWP del widget se compila y registra por separado.

## Comprobaciones de esta versión

- 142 pruebas del proyecto al construir el instalador.
- 22 vistas o diálogos de Windows revisados con capturas. Se usaron datos de demostración en las vistas principales y se consultaron los dispositivos presentes para las secciones de Periféricos.
- 46 casos del Hub por tamaño en Edge con datos locales de prueba, a 320 × 740, 375 × 812 y 1080 × 900. La revisión incluyó estados de conexión, permisos, teclados, herramientas desplegadas y edición de Deck. No se ejercitaron operaciones de apagado, transferencia real ni cámara física.
- Se activaron los 13 botones en el host XAML de pruebas, con confirmaciones simuladas. Se revisaron seis tamaños y la pérdida de respuesta del motor. Tras el registro, se verificó la activación del paquete 5.6 desde Game Bar.
- No se ha medido una mejora de FPS. Las comprobaciones no cubren mandos físicos, navegadores de teléfonos reales ni todos los factores de escala de Windows.
