# Rendimiento en Xbox Game Bar

Abre **Windows + G → Widgets → Luma RGB**. La lectura aparece en la franja del encabezado entre Luma y el estado del mando si hay espacio suficiente. Si anclas el widget puedes seguir viendo las lecturas mientras juegas.

- El formato compacto da prioridad a los FPS. En un panel más ancho caben la carga y la temperatura de la GPU. Coloca el puntero sobre el indicador para consultar también CPU y batería cuando existan datos.
- Si no hay FPS, se muestran las siguientes lecturas disponibles. Con un panel demasiado estrecho o texto grande vuelve el gráfico decorativo. Las filas y los botones de audio, color y mando mantienen su posición.
- El panel no instala capturadores, modifica controladores ni toca las opciones del juego. Consulta los sensores y el historial en [Rendimiento](RENDIMIENTO-128.md).
- Al cerrar el panel o pasar a Audio, deja de renovar la petición. El escritorio deja de enviar datos al caducar esa petición. Se oculta una lectura si pasan ocho segundos sin renovarla.

## Datos locales

El panel utiliza dos archivos exclusivos de su carpeta LocalState. `pulse-ready129.txt` indica durante 18 segundos que la vista está visible. `pulse129.txt` contiene la versión del formato y hasta cinco cifras redondeadas de la última muestra. Se excluyen nombres de juegos, aplicaciones, rutas y perfiles. No se envían datos a Internet. El lector rechaza registros mal formados o caducados. Estos archivos son independientes de los comandos de audio y mando.

## Actualización de la edición de prueba

Si Luma RGB figura como registrado pero no abre, revisa **Widgets → Luma RGB**. El asistente comprueba el ejecutable del panel y distingue el registro de una activación real. Para confirmarla busca el proceso de esa instalación y una señal nueva de Game Bar en `LocalState\widget.txt`. El aviso de apertura pendiente no implica que debas eliminar el widget.

La instalación web de desarrollo puede recuperar el ejecutable cuando perdió los permisos heredados del paquete, aunque los bytes coincidan. Verifica antes la propiedad y el inventario. Crea una copia en la carpeta de destino para heredar sus permisos y restaura el original si falla la actualización. No modifica reglas de acceso del sistema, datos locales ni paquetes externos.

El asistente puede renovar el ejecutable de una copia propia de desarrollo registrada desde la instalación web 6.7. Comprueba identidad, ubicación, propietario, manifiesto, requisitos y los 186 archivos del inventario antes de reemplazarlo. Un fallo al sustituir el recibo provoca la restauración del ejecutable anterior. Para cargar el nuevo ejecutable cierra y vuelve a abrir el widget.

El asistente conserva instalaciones firmadas, registros manuales, copias externas o sin recibo y carpetas modificadas. La actualización no cambia la configuración de seguridad ni habilita el modo de desarrollo. La distribución general continúa pendiente de firma.

Las pruebas automatizadas cubren la pantalla XAML con datos de ejemplo y la actualización de un directorio temporal. No certifican la ejecución en todas las versiones de Windows ni equivalen a una prueba del widget firmado en Microsoft Store.
