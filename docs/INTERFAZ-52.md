# Luma Hub 5.2 · Guía de uso

Abre la dirección HTTPS de Luma en el navegador vinculado. Si ves una versión antigua, añade `/actualizar` a la dirección y vuelve a abrir la aplicación. Conserva los datos del sitio. Si el navegador indica un error de certificado, detente y comprueba la huella en la PC.

## Deck

Pulsa **Editar** y toca una tecla. La miniatura muestra su posición y el resultado de cambiar el nombre, el icono, el color o la acción. Abre **Gestos, panel y secuencia** para las opciones avanzadas. Pulsa **Aplicar al Deck** y guarda el panel para conservar los cambios.

En los selectores puedes escribir parte de un nombre. Las coincidencias directas tienen prioridad. Para búsquedas aproximadas se usa Fuse.js 7.1.0 incluido en el paquete, sin consultar servicios externos. Con teclado usa flechas, Intro y Escape. En **Más → Este dispositivo** se puede permitir el zoom táctil. El navegador y los ajustes de accesibilidad pueden prevalecer sobre el bloqueo.

## Periféricos

En la web y la PWA pulsa **Periféricos** en la cabecera o añade `/?tab=6` a la dirección base. En Windows 5.2.1 puedes abrir **Periféricos** en la barra superior, desde Más y desde la bandeja. El Hub web conserva la versión 5.2.

### Windows 5.2.1

En Luces elige una pieza en el gabinete, pulsa **Editar zonas** o abre **Vista 3D**. En **Periféricos → Accesorios RGB** la tira de colores abre cada zona y las miniaturas de dispositivos compatibles llevan al mapa de luces. Son representaciones esquemáticas.

En Deck los selectores abren una ventana con filtro. La tecla seleccionada cambia al editar su texto, acción y color. Usa **Asignar** para incorporar el borrador antes de cambiar de casilla. Pulsa **Guardar en el móvil** para sincronizar. La vista previa se comprobó con un teléfono de prueba.

| Apartado | Uso y límites | Permiso |
| --- | --- | --- |
| Gabinete | Selecciona en el dibujo o en la lista. Ajusta el color y el brillo antes de aplicar. El dibujo representa zonas lógicas. La conexión física determina qué ventiladores comparten color. | Iluminación |
| Accesorios | Elige un dispositivo RGB. Vincúlalo si quieres que siga a Luma. Usa Ampliar en el teclado. La selección y el control individual dependen de los LED expuestos por el motor. Algunos modos manuales requieren aprobación en la PC. | Iluminación |
| Audio y Micrófono | Ajusta el volumen y el silencio por salida o entrada de Windows. | Audio avanzado |
| Entrada | Cambia la velocidad del puntero, rueda o repetición del teclado. Son ajustes globales de Windows. Cada cambio requiere confirmación en la PC. | Control remoto |
| Macros | Elige un activador y hasta seis pasos entre las acciones disponibles. Confirma en Windows. | Control remoto |
| Inventario | Consulta lo que Windows detecta, incluidos equipos sin integración RGB. | Estadísticas |

El dibujo es una vista previa. Comprueba la asignación física de las zonas en cada montaje. Un mismo modelo puede aparecer varias veces si expone distintas interfaces. Detectar un dispositivo no garantiza acceso a su firmware, DPI, velocidad de ventiladores o iluminación propietaria.

## Revisión de uso

Evaluación interna de la interfaz en Edge con tamaños simulados de móvil y escritorio. Se usaron datos de prueba de Deck y lecturas locales del motor RGB y de audio. Las pruebas de vista previa no escriben cambios físicos.

| Criterio | Nota sobre 10 | Observación |
| --- | --- | --- |
| Localización | 9 | Acceso directo a Periféricos y seis secciones identificadas. |
| Edición | 9 | Vista previa en contexto y selección por grupos. Hay dos pasos para guardar el panel. |
| Tacto y lectura | 8 | Los teclados densos requieren ampliar en pantallas pequeñas. |
| Accesibilidad y cobertura | 8 | Búsqueda con teclado, zoom opcional y movimiento reducido. Falta una revisión con lector de pantalla y dispositivos móviles de ambas plataformas. |

Media de criterios con igual peso **8,5/10**. Es una valoración de diseño, independiente de las pruebas automatizadas. Para repetir la revisión, prueba un nombre largo, busca Discord, cancela una edición, selecciona WASD, cambia de zona y verifica que las acciones restringidas requieran sus permisos. En un teléfono real comprueba también el teclado virtual, la rotación y la reapertura desde la pantalla de inicio.
