# Rendimiento en Xbox Game Bar

Abre **Windows + G → Widgets → Luma RGB**. Pulsa **Monitor** en la parte superior o selecciona la cifra que ocupa su lugar. Si anclas el widget puedes seguir viendo las lecturas mientras juegas.

## Monitor interactivo

Desde la fila de colores, sube con la cruceta por la izquierda para seleccionar el monitor. Desde **Audio** también puedes pulsar izquierda. Acepta con **A**. Con **LB / RB**, los botones de flecha de la cabecera o Re Pág / Av Pág recorres tres vistas.

| Vista | Qué puedes consultar |
| --- | --- |
| Carga | Uso de CPU y GPU, RAM y memoria gráfica ocupadas como porcentaje del total. |
| Partida | FPS y rendimiento del 1 % de cuadros más lentos, si el juego activo aporta los datos. |
| Sensores | Temperatura y consumo de la gráfica y el procesador, por separado. |

Pulsa **A** sobre una tarjeta para ampliar el gráfico. Muestra mínimo, media y máximo de las muestras disponibles durante el último minuto. Usa **LB / RB** para comparar otras tarjetas del mismo grupo. Pulsa **B** para regresar al conjunto y otra vez para volver a iluminación, mando y audio.

Un guion indica que falta la lectura actual. La línea se interrumpe al faltar datos o pasar más de cinco segundos entre muestras. Los FPS requieren RTSS o una fuente de telemetría compatible con el juego activo. Al cambiar de ventana el gráfico mantiene las muestras del último minuto sin atribuir al juego los fotogramas de otra aplicación. Las lecturas de memoria de vídeo, consumo y temperatura dependen del hardware y del software de sensores disponibles en la PC. Los vatios corresponden al componente identificado, no al consumo total del equipo.

## Vista rápida

- El formato compacto da prioridad a los FPS. En un panel más ancho caben la carga y la temperatura de la GPU. Coloca el puntero sobre el indicador para consultar también CPU y batería cuando existan datos.
- Si no hay FPS, se muestran las siguientes lecturas disponibles. Con un panel muy estrecho o texto grande aparece **Monitor** o **Ver**. Las filas y los botones de audio, color y mando mantienen su posición.
- El panel no instala capturadores, modifica controladores ni toca las opciones del juego. Consulta los sensores y el historial en [Rendimiento](RENDIMIENTO-128.md).
- Al cerrar el panel o pasar a Audio, deja de renovar la petición. El escritorio deja de enviar datos al caducar esa petición. Se oculta una lectura si pasan ocho segundos sin renovarla.

## Datos locales

El panel utiliza archivos exclusivos de su carpeta LocalState. `pulse-ready129.txt` indica durante 18 segundos que la vista está visible. `pulse129.txt` contiene la versión del formato y hasta cinco cifras redondeadas de la última muestra. Solo al abrir el monitor se renueva también `monitor-ready145.txt`. Durante 18 segundos permite escribir en `monitor145.txt` la ventana más reciente de hasta 60 segundos del historial de Luma. Cada envío sustituye al anterior y ocupa como máximo 4 KiB. El archivo local puede permanecer en disco al cerrar el monitor. Se excluyen nombres de juegos, aplicaciones, rutas y perfiles. No se envían datos a Internet. El lector rechaza registros mal formados o caducados. Estos archivos son independientes de los comandos de audio y mando.

## Actualización de la edición de prueba

Si Luma RGB figura como registrado pero no abre, revisa **Widgets → Luma RGB**. El asistente comprueba el ejecutable del panel y distingue el registro de una activación real. Para confirmarla busca el proceso de esa instalación y una señal nueva de Game Bar en `LocalState\widget.txt`. El aviso de apertura pendiente no implica que debas eliminar el widget.

La instalación web de desarrollo puede recuperar el ejecutable cuando perdió los permisos heredados del paquete, aunque los bytes coincidan. Verifica antes la propiedad y el inventario. Crea una copia en la carpeta de destino para heredar sus permisos y restaura el original si falla la actualización. No modifica reglas de acceso del sistema, datos locales ni paquetes externos.

El asistente puede renovar el ejecutable de una copia propia de desarrollo registrada desde la instalación web 6.7. Comprueba identidad, ubicación, propietario, manifiesto, requisitos y los 186 archivos del inventario antes de reemplazarlo. Un fallo al sustituir el recibo provoca la restauración del ejecutable anterior. Para cargar el nuevo ejecutable cierra y vuelve a abrir el widget.

El asistente conserva instalaciones firmadas, registros manuales, copias externas o sin recibo y carpetas modificadas. La actualización no cambia la configuración de seguridad ni habilita el modo de desarrollo. La distribución general continúa pendiente de firma.

Las pruebas automatizadas cubren la pantalla XAML con datos de ejemplo y la actualización de un directorio temporal. No certifican la ejecución en todas las versiones de Windows ni equivalen a una prueba del widget firmado en Microsoft Store.
