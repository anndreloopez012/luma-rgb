# Luma 5.5 · Windows y Hub

## Dónde encontrar cada tarea

| Tarea | Windows | Hub |
| --- | --- | --- |
| Ajustar el ambiente | Luces, Editar zonas y Vista 3D | Luces y Periféricos → Gabinete |
| Revisar rendimiento | Monitor → Resumen, Sensores o Sesiones | Monitor con las mismas tres pestañas |
| Preparar accesos | Deck → Seleccionar tecla → Asignar | Deck → Editar → Vista previa |
| Buscar y abrir un título | Juegos y sus filtros | Juegos → Favoritos → Ordenar |
| Cambiar de modo | Más o Panel rápido | Más → Ambiente |
| Administrar el teléfono | Conectar móvil → Permisos | Más → Este dispositivo |
| Usar el ratón o escribir | Autorizar en la PC | Control → Ratón, Teclado o Texto |
| Ajustar dispositivos | Periféricos | Periféricos en la cabecera |

Las tarjetas de rendimiento mantienen los colores por recurso entre vistas. Una raya indica que falta la lectura. El brillo, los modos y las acciones frecuentes permanecen junto a su contexto. El selector de archivos muestra el nombre elegido en su propia línea.

## Actualizar

Ejecuta `Luma-Setup-55.exe` con el mismo usuario de Windows. Abre el icono de la bandeja y comprueba la versión junto a Luma. Para actualizar el Hub abre la ruta `/actualizar` desde el navegador vinculado y vuelve a abrir la aplicación. Conserva los datos del sitio. Si aparece un aviso de certificado, verifica la conexión desde Conectar móvil antes de continuar.

El Hub solicita recursos con `?v=550` y renueva la caché `luma-shell-550`. Windows acepta las rutas anteriores durante la transición. El widget de Xbox Game Bar se distribuye por separado.

## Revisión previa a la instalación

- El comando `powershell.exe -NoProfile -File scripts\build.ps1 -Test` compila las pruebas. En esta revisión pasaron 142 comprobaciones.
- Se revisaron 22 vistas y diálogos de Windows, incluidas las seis secciones de Periféricos. El montaje de prueba de la interfaz usa datos de ejemplo. Para revisar el inventario y el audio se consultaron también los dispositivos del equipo.
- En Edge se ejecutaron 46 casos de navegación y estados por tamaño, a 320 × 740, 375 × 812 y 1080 × 900. Se revisaron capturas y se midieron desbordamientos de página y de etiquetas. El mapa de teclado físico se desplaza horizontalmente dentro de su área.
- Los casos cubren las pestañas principales, las vistas de monitor, la edición del Deck, el mezclador, el panel de encendido, los teclados, las diez herramientas, las secciones de periféricos y los estados de conexión, permisos y vinculación.
- El ensayo del Hub usó respuestas locales de prueba. No se activaron la cámara real, las órdenes de energía ni las transferencias. Queda pendiente la validación en teléfonos físicos y en otras escalas de pantalla.

### Capturas de Windows

Desde la raíz del proyecto, después de compilar las pruebas, ejecuta este bloque en Windows PowerShell con STA. Las imágenes se guardan en la carpeta de compilación. El código de vinculación es de prueba.

```powershell
$dir = Join-Path $PWD 'build\revision'
New-Item -ItemType Directory -Force $dir | Out-Null
$assembly = [Reflection.Assembly]::LoadFrom("$PWD\build\Checks.exe")
$assembly.GetType('Luz').GetMethod('Review55').Invoke($null, @($dir))
```
