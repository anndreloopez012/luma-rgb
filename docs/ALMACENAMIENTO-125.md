# Almacenamiento y partidas

Abre **Menú → Jugar → Almacenamiento**. También puedes usar **Ctrl + K** y buscar «disco» o «partidas». Todo lo que aparece en la pantalla de Luma se calcula en este equipo.

## Discos y juegos

1. Usa las flechas junto a la unidad para comparar el espacio disponible. El anillo indica el porcentaje ocupado en todo el disco. La cifra inferior suma únicamente los tamaños comunicados para juegos cuya unidad es conocida.
2. Pulsa **Filtrar por unidad** para limitar los títulos al disco seleccionado. Pulsa **Todas las tiendas** varias veces para recorrer las fuentes de la biblioteca. **Posibles duplicados** reúne nombres similares. Pueden ser ediciones distintas o el mismo juego adquirido en varias plataformas. Luma no borra archivos.
3. Selecciona un juego para estimar en qué discos cabría. La comparación usa el tamaño comunicado por la tienda. Algunas instalaciones precisan espacio adicional para archivos temporales o actualizaciones. Los títulos sin tamaño o sin letra de unidad siguen visibles sin filtros.
4. Para Steam, abre las propiedades del título y utiliza [el traslado oficial](https://help.steampowered.com/es-419/faqs/view/4bd4-4528-6b2e-8327). Para Xbox se abre el administrador de aplicaciones de Windows, donde **Mover** solo aparece para títulos compatibles. Para las otras tiendas, gestiona el traslado en el cliente correspondiente. Pulsa **Actualizar** después de refrescar la biblioteca de Playnite.

La lista excluye las transmisiones de Moonlight. Recoge información de los manifiestos de Steam y de la biblioteca local de Playnite. La nueva integración comunica tamaño en bytes y, cuando existe, solo la letra de la unidad de instalación. La ruta de instalación no se incluye. El móvil puede recibir el tamaño dentro del catálogo que tiene autorizado.

**Controles**. Usa la cruceta o la palanca izquierda para mover el foco. A confirma y B vuelve. LB y RB cambian la página de títulos. También funcionan las flechas, Intro y Esc. La lectura de mando utiliza el primer dispositivo compatible con XInput o WinMM que detecte Luma cuando la pantalla tiene el foco. El cliente de la tienda puede requerir controles distintos.

## Partidas portátiles de Epic y GOG

1. Cierra el juego y desactiva su guardado en nube antes de activar las copias portátiles. En **Partidas → Vincular carpetas** elige el destino y la carpeta exclusiva de partidas de ese título. Luma limita cada versión a 2 GiB y 5 000 archivos.
2. Inicia el juego desde Playnite y espera a que termine la copia al salir. Si la copia local y la de destino cambiaron por separado, el inicio se detendrá para proteger ambas.
3. En **Almacenamiento → Partidas** elige el juego. Compara las fechas y los tamaños de «Este equipo» y «Destino portátil». Para las versiones del historial se muestra la fecha de la copia. Puedes cancelar sin restaurar.
4. Elige una versión y confirma solo con el juego cerrado. Luma verifica los contenidos, conserva ambas versiones y deja la elegida activa tanto en el equipo como en el destino. Mantén conectada la unidad hasta que termine. Antes de retirarla, usa la expulsión segura de Windows.

La operación se detiene si otra sesión está abierta, si el contenido cambió desde la comparación o si la versión elegida está incompleta. Si un corte dejó una sesión pendiente, cierra el juego, reconecta la misma unidad e intenta completar una sesión normal de Playnite. Conserva tus carpetas y verifica el estado antes de volver a vincular. El historial ocupa espacio en el destino y no se purga automáticamente.

## Pruebas reproducibles

Tras compilar el escritorio, se pueden ejecutar estas pruebas en Windows PowerShell 5.1 desde el repositorio.

```powershell
.\tests\Saves110.ps1
.\tests\Saves125.ps1
.\tests\Storage125.ps1
```

Se usan carpetas temporales y datos de muestra. Se verifican dos clientes, conflicto y restauración, conservación de versiones, edición concurrente, archivos dañados, error de escritura, lectura del módulo desde C# y representación de las vistas. El parámetro opcional `-Screens` de la última prueba acepta una carpeta existente para guardar capturas. Estas pruebas no mueven juegos reales ni certifican una desconexión física de una memoria durante una escritura.
