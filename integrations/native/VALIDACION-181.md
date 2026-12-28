# Luma 16.0 · Prueba nativa 181

[Inicio](README.md) · [Matriz funcional](PARIDAD.md) · [Pruebas de Windows](https://github.com/anndreloopez012/luma-rgb/actions/workflows/native-lab.yml) · [Ensayos visuales](VALIDACION-180.md)

La biblioteca, la ficha, la navegación con mando y el seguimiento de partidas se ejecutan en Luma. La cuenta nueva puede instalar el paquete de prueba en Windows x64 sin instalar Playnite. La importación desde una instalación anterior es opcional. Las tiendas, los emuladores y el proveedor de streaming conservan sus propios requisitos de acceso y compatibilidad.

**El paquete 181 está en pruebas y carece de firma de editor.** La versión de uso diario conserva su canal de distribución. No se han publicado actualizaciones automáticas del canal nativo.

## Cómo se usa

- **Biblioteca.** LB y RB cambian de categoría. El carril incluye diez juegos y «Ver todos». A abre la ficha y X inicia el juego o presenta las opciones de instalación. Los botones se ajustan al mando configurado.
- **Durante una partida.** Casa abre el panel derecho. L o LB pasa al panel izquierdo. X abre «Cerrar juego» con «Cancelar» seleccionado. Para forzar la salida hay que bajar a «Finalizar ahora», soltar la dirección y confirmar con A en el mismo mando. El progreso sin guardar se puede perder.
- **Catálogo.** El escaneo local reconoce juegos y metadatos de Steam, Epic, GOG y Xbox. Desde Descargas se pueden revisar candidatos de Steam. Una entrada en caché no acredita una licencia. Epic permite elegir Legendary como componente independiente.
- **Carátulas.** Luma aprovecha los pósteres locales disponibles. Si falta una portada de Xbox y la respuesta de la tienda contiene un póster válido del mismo producto y región, selecciona «Guardar portada de Xbox». La descarga usa un servidor de Microsoft y solo comienza al elegir esa opción.
- **Streaming.** En el panel del servidor se eligen los títulos instalados que se desean publicar. Se puede revisar la lista y retirar accesos individuales. Compartir un título lo hace visible para los clientes vinculados al servidor. La biblioteca no publica toda la colección al abrirse.
- **Jugadores.** Los perfiles mantienen historiales y colecciones independientes. Una copia de perfil puede restaurarse sin sobrescribir cambios posteriores por accidente.

## Qué verifica cada ensayo

| Frente | Evidencia automatizada | Comprobación que sigue abierta |
| --- | --- | --- |
| Diseño | Siete tamaños de ventana. Comparación de 65 pares de imágenes de cabecera, resumen y acciones de la ficha a cinco escalas | Comparación estricta de la pantalla completa con la referencia y cambio entre pantallas físicas |
| Partida y control | Ventana de juego de prueba, cierre explícito con el mismo jugador, cancelación y regreso al primer plano. Pruebas de entradas independientes | Dos mandos físicos durante el recorrido completo, cliente móvil y reproducción de Moonlight en una portátil |
| Biblioteca y comunidad | Lectura tras retirar la fuente, comprobación de tiempos y favoritos, portadas, identificadores exactos y protección de logros secretos | Contrastar juegos no instalados con las cuentas, avances, presencia e invitaciones reales por proveedor |
| Descargas | Pausa e interrupción con archivos de prueba, validación de tamaño y aislamiento del canal de actualizaciones | Instalación comercial y reanudación en cada proveedor |
| Instalación y recuperación | ZIP verificado, instalación limpia y retirada en Windows hospedado, dos aperturas tras migrar una copia, interrupciones y reversión | Migración completa de todos los módulos de un equipo físico y validación posterior al reinicio |

El resultado de la comparación visual completa incluye el reloj, las superposiciones, la fase del fondo y la representación del texto. La coincidencia de coordenadas no implica que todos los píxeles sean idénticos. Los ensayos de ventanas, los datos sintéticos y los procesos de prueba se informan por separado de las sesiones reales.

## Compilación y reproducción

Usa PowerShell 7.2 o posterior en Windows x64. La [preparación de dependencias](../../tests/native/Package179.ps1) y la [compilación en limpio](../../.github/workflows/native-lab.yml) documentan los componentes y la versión del compilador. La prueba de instalación y retirada está restringida a un ejecutor hospedado desechable.

```powershell
./scripts/build.ps1
./integrations/native/build.ps1 -Integrated -Validate
./integrations/native/lab.ps1 -PrivateDesktop
./tests/native/Catalog181.ps1
./tests/native/Upgrade181.ps1
./tests/native/StreamMigration181.ps1
./tests/native/StreamPanel181.ps1
```

Con los requisitos de empaquetado preparados, [Bundle181.ps1](Bundle181.ps1) compila el instalador y publica en la carpeta local de compilación el ZIP de prueba, la suma SHA-256 y un inventario de archivos. Para reproducir la comprobación de una instalación previa se agrega `-CheckCurrent`. Esta opción comprueba los destinos sin instalar, cerrar procesos ni cambiar el inicio de sesión.

```powershell
./integrations/native/Bundle181.ps1 -Compiler $rutaDeISCC -CheckCurrent
```

El ZIP contiene el asistente para una cuenta limpia, los avisos y las sumas de comprobación. Se verifican las huellas de cada entrada al volver a abrir el ZIP. El material de actualización queda fuera del paquete público. Las huellas sirven para comprobar integridad. La identidad del editor sigue pendiente de firma.

## Actualización de una instalación existente

1. [Catalog181.ps1](Catalog181.ps1) crea una copia independiente con los productos, identidades de emulación, portadas disponibles, progreso y preferencias. Lee los logros locales por identificador y conserva solo los datos válidos para el juego. Una exportación con la carpeta `Console\Achievements` utiliza exclusivamente esa fuente de logros. Una ficha vacía o contradictoria no se convierte en un progreso inventado.
2. La aplicación vuelve a leer el índice y verifica el contenido de la copia. Los datos protegidos están vinculados al usuario de Windows. No se deben publicar directorios de perfiles, registros de pruebas, contenidos de juegos ni claves.
3. [Cutover181.ps1](Cutover181.ps1) coordina el cambio de archivos, accesos y servidor. El mapa de huellas tiene que provenir de una compilación de confianza. En la comprobación previa, `Ready` describe las rutas y la compatibilidad de archivos. No equivale a la aceptación de la versión.
4. [Upgrade181.ps1](Upgrade181.ps1) conserva los módulos opcionales presentes y comprueba qué puente debe reactivarse. Rechaza dos accesos de inicio de mando simultáneos. La verificación de la biblioteca exige una ventana que responda, sin módulos de Playnite cargados. El [cambio de servidor](StreamMigration181.ps1) conserva los otros accesos y su identidad.
5. Si el proceso se interrumpe, `Recover` revierte una operación incompleta. `Restore` recupera la instalación anterior y separa los perfiles modificados. Los cambios ajenos posteriores detienen la restauración antes de sobrescribirlos. El procedimiento no desinstala el lanzador anterior.

El canal nativo acepta únicamente ramas `dist/luma-<versión>-native-<revisión>` con nombres y huellas válidos. Si no existe un manifiesto nativo, Luma informa que todavía no hay paquetes publicados. El canal clásico se conserva para los usuarios actuales.
