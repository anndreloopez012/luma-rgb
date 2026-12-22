# Centro de juegos

Abre **Luma → Menú → Jugar**. Con **Ctrl + K** puedes buscar «Descargas», «Momentos» o «Almacenamiento» por nombre. Los paneles funcionan dentro de la ventana de Luma. El mando permite recorrerlos con la cruceta, confirmar con **A**, retroceder con **B** y cambiar de página con **LB / RB**. En el teclado usa flechas, Enter, Escape y Re Pág / Av Pág.

## Descargas

**En cola** muestra las tareas que Luma puede observar en esta PC. La hora indica la última consulta local. Luma vuelve a consultar cada ocho segundos mientras la cola está en primer plano. **Instalados** recoge los avisos recientes de instalación conservados por Playnite. Para comparar el espacio disponible, pulsa **Discos**.

| Origen | Datos que se muestran |
| --- | --- |
| Steam | Bytes de descarga o preparación en disco, cambios de versión pendientes y actualizaciones según los manifiestos locales |
| Epic | Instalaciones pendientes de completar y progreso que comunica el complemento de Playnite |
| GOG y Xbox | Tareas y progreso comunicados por Playnite cuando están disponibles |

El indicador de la izquierda cuenta tareas con porcentaje. Cada barra muestra el avance de su propia fase. Una tarea puede estar pausada o esperando turno. Abre Playnite para actualizar su último informe. Las pausas, cancelaciones y cambios de destino se gestionan en la tienda correspondiente. Si una tienda no comunica el porcentaje, la ficha conserva el estado sin estimarlo.

## Momentos

1. Guarda una captura o un vídeo con Game Bar, o una captura en Steam.
2. Pulsa **Actualizar**. En **Por juego**, abre el álbum del título. En **Vídeos** puedes revisar directamente las grabaciones.
3. Selecciona un archivo para ver su fecha, tamaño y origen. Puedes mostrarlo en el Explorador o abrirlo con el visor de Windows configurado para ese formato.

Luma lee la carpeta de capturas de Windows y las capturas de la cuenta activa de Steam en este equipo. El índice se mantiene en memoria con un máximo de 4096 archivos locales. Las capturas de Steam se vinculan por identificador. Para Game Bar se compara el inicio del nombre de archivo con los títulos de la biblioteca, empezando por el más específico. Los demás quedan en **Sin identificar**. La galería admite PNG, JPEG, MP4, MKV y MOV. Si Windows no ofrece una [miniatura del vídeo](https://learn.microsoft.com/en-us/windows/win32/api/shobjidl_core/nf-shobjidl_core-ishellitemimagefactory-getimage), aparece una tarjeta de reproducción. Se omiten archivos solo en línea, vínculos de directorio y rutas de red.

## Simular espacio

En **Almacenamiento → Simular**, elige una unidad y marca los juegos que considerarías mover. El panel calcula cuánto espacio podría quedar libre. Puedes cambiar de página conservando la selección. Cambiar de unidad, salir del plan o actualizar los datos limpia la selección. La simulación nunca mueve ni elimina juegos.

Se usan tamaños informados por las tiendas, Playnite y los archivos individuales del índice de emulación local. Se ignoran coincidencias ambiguas de Epic y se dejan sin medida los títulos sin datos suficientes. Las listas de reproducción, juegos en varias carpetas, partidas, firmware y claves quedan fuera de la medición de archivos de emulación. El espacio real recuperable depende también de archivos compartidos, compresión y contenido adicional.

## Verificación

`tests/Centro145.cs` usa datos de prueba independientes de las cuentas reales. Comprueba manifiestos, instalación parcial, historial, filtros, navegación, estimaciones, dimensiones del texto y galerías vacías. Puedes definir `LUMA_REVIEW145` con la ruta de una carpeta ya creada para guardar vistas de prueba con datos ficticios. Ejecuta `scripts/build.ps1 -Test` desde la raíz del proyecto.
