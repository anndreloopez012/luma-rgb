# Luma 10.2 · El Deck de un vistazo

[Descarga para Windows x64](https://github.com/anndreloopez012/luma-rgb/archive/refs/heads/dist/luma-10.2-playnite-1.14.0.zip) · [Huellas SHA-256](https://github.com/anndreloopez012/luma-rgb/blob/dist/luma-10.2-playnite-1.14.0/SHA256.txt) · [Instalación](../installer/Playnite.md) · [Edición 10.1](VALIDACION-101.md)

## Prepara una tecla

1. En la PC, entra en **Deck**, elige el panel de destino y selecciona una tecla. Abre **Al pulsar → Apps**. En el teléfono, usa **Deck → Editar → tecla → Aplicaciones**.
2. Filtra por nombre, tienda o plataforma. **Apps** muestra los accesos reconocidos por Luma. **Juegos** reúne el catálogo con sus portadas, incluidas las entradas aún sin instalar. Los accesos no disponibles se distinguen al elegir. Seleccionar una opción para probar el diseño no abre el programa.
3. Comprueba la vista previa, aplica la tecla y guarda el panel. Si prefieres mantener una insignia propia, consérvala en el editor.
4. Para combinar una acción y un indicador, abre **Widgets** en la PC o **Ver widgets** en el móvil. Prueba el estado del micrófono con la acción de silenciar. La acción y el dato se eligen por separado.

<p align="center">
  <img src="visual/widgets-102.png" width="36%" alt="Catálogo de equipo con micrófono, audio y mandos sin señal">
  <img src="visual/deck-102.png" width="36%" alt="Ejemplo de las once lecturas en el Deck con dos mandos conectados">
</p>

*Capturas con datos simulados. La pantalla del catálogo ilustra la pérdida de señal. El panel muestra un ejemplo con dos mandos.*

## Los once widgets nuevos

El catálogo tiene 32 indicadores entre Rendimiento, Partida, Sensores, Red, Iluminación y Equipo. Las gráficas suavizan los cambios entre lecturas y respetan la reducción de movimiento.

| Indicador | Cómo interpretarlo |
| --- | --- |
| RAM libre y VRAM libre | Capacidad menos uso. Requieren dos valores válidos para cada memoria. |
| Cuadro medio | Milisegundos estimados a partir de 1000 dividido entre los FPS. Para analizar picos individuales hace falta una traza de tiempos de presentación. |
| 1 % low / FPS | Relación porcentual entre el valor bajo y los FPS. Valores cercanos al 100 % indican una diferencia pequeña. |
| Subida + bajada | Suma de ambas direcciones en Mbps. Describe tráfico, no latencia. |
| Micrófono y audio | Estado de silencio. Las acciones de audio requieren el permiso correspondiente. |
| Apagado en | Tiempo restante del temporizador de Luma. Consultarlo no programa un apagado. |
| Potencia CPU | Vatios cuando el sensor los proporciona. |
| Mandos y modo mando | Cantidad y salida detectadas. Dos salidas diferentes se muestran como «Mixto». |

Ante una lectura ausente se muestra el estado de disponibilidad. En el teléfono, **Sin acceso** indica que debes comprobar los permisos en la PC. **Sin señal** indica que falta una lectura. La función de localizar un mando consulta el puente para cada jugador y comprueba el permiso antes de enviar un pulso. Si el puente no está disponible puede recurrir a XInput.

## Imágenes y privacidad

Los iconos se obtienen de los accesos de la PC. Las carátulas disponibles proceden del catálogo local. Un acceso web o una aplicación sin imagen puede mostrar un símbolo. Los recursos de terceros permanecen en el equipo del usuario y no se distribuyen con el código fuente.

El teléfono solicita imágenes por identificador autorizado con el mismo permiso que la biblioteca. La respuesta devuelve la imagen, sin ruta local. El panel solicita primero los elementos visibles y reutiliza las imágenes en memoria. Revocar el permiso vacía esa memoria y cierra el selector. La caché sin conexión solo almacena recursos públicos del panel.

## Validación

| Entorno | Resultado |
| --- | --- |
| Windows local | 606 comprobaciones con catálogo de prueba y biblioteca local. Revisión del editor, vista previa, búsqueda, favoritos y secuencias con accesos instalados. |
| Mandos e inventario | 262 casos del motor, 16 de aislamiento, 33 de inventario y 42 sintéticos del lector de Furi. Las pruebas de esta edición no sustituyen una sesión de juego con dos personas. |
| Navegador | Edge aislado en 320 × 568, 390 × 844, 844 × 390 y 1040 × 768. Catálogo simulado de 842 entradas, filtrado, vista previa, permisos, retirada de acceso y los 32 widgets. Además, 11 860 casos de tamaño y movimiento del Deck. |
| Hub instalado | Tres páginas y 19 recursos HTTPS iguales a la compilación. Ocho solicitudes sin vincular rechazadas, incluida la de iconos. Sin cambios en los archivos existentes de paneles y emparejamiento durante la actualización local. |
| Playnite 1.14.0 | Pruebas aisladas de fichas, logros, música, navegación, tienda, complemento e instalación repetida. El paquete verificó 38 recursos. No se realizaron compras ni instalaciones de juegos reales. |
| Instalador | [Windows Server 2022](https://github.com/anndreloopez012/luma-rgb/actions/runs/49186030034) comprobó instalación básica, rechazo controlado de Game Bar sin requisitos y desinstalación. La descarga completa de GitHub coincidió con los cinco archivos binarios originales. |

## Cómo repetir las pruebas

Usa los [requisitos de compilación](VALIDACION-100.md#cómo-repetir-las-pruebas). En PowerShell 7 ejecuta `./scripts/validate80.ps1`. Si tienes las dependencias de Playnite, añade `-WithPlaynite`. Para repetir únicamente las pruebas del editor móvil con Edge y Playwright, ejecuta `node tests/DeckApps102.cjs` y `node tests/Widgets102.cjs`.

Para comprobar una actualización del teléfono, guarda los borradores y abre **Más → Este dispositivo → Actualizar aplicación**. Comprueba que la cabecera indique **10.2**. La [prueba con mandos físicos](PRUEBA-FURI.md) y las pruebas en iPhone y Android reales son independientes de esta simulación.

## Distribución y recuperación

Esta edición de prueba aún carece de firma de editor. Antes de instalar, comprueba el [inventario](https://github.com/anndreloopez012/luma-rgb/blob/dist/luma-10.2-playnite-1.14.0/SHA256.txt). El widget de Game Bar sigue siendo de desarrollo. El canal ofrece 10.2 y conserva 10.1 como versión anterior. Exporta los paneles antes de retroceder. La edición anterior desconoce los indicadores nuevos. Consulta la [guía de recuperación](VALIDACION-100.md).
