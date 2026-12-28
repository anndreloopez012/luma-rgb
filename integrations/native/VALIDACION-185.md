# Luma 16.0 · Prueba nativa 185

[Laboratorio de Windows](https://github.com/anndreloopez012/luma-rgb/actions/workflows/native-lab.yml) · [Audio y perfiles](VALIDACION-184.md#audio-al-jugar) · [Respaldo protegido](VALIDACION-182.md#copia-privada-y-verificación) · [Compilar](VALIDACION-181.md#compilación-y-reproducción)

**Versión de laboratorio para Windows x64 sin firma de editor.** Prueba la instalación en una máquina desechable. Conserva la versión de uso diario mientras haya diferencias con la biblioteca de referencia.

## Biblioteca portátil

1. En **Descargas → Recuperar biblioteca → Biblioteca portátil**, elige **Exportar fichas**. Comprueba el jugador y el resumen antes de confirmar.
2. Copia `Documentos\Luma\biblioteca-J1.luma` a la misma carpeta del otro equipo. El número del nombre corresponde al jugador. Si ya hay una copia, guárdala aparte.
3. Con el mismo número de jugador, selecciona **Importar fichas**. Revisa cuántas conservará Luma y cuántas añadirá. La importación requiere confirmación incluso cuando se detecta el archivo.
4. Abre **Comparar biblioteca** para conocer el origen de las fichas. **Retirar índice portátil** quita la copia importada de ese jugador y conserva los juegos instalados y el archivo de intercambio.

El archivo de intercambio es legible. Incluye tienda, identificador de producto y título. Trátalo como información personal y usa solo archivos de confianza. La huella detecta cambios accidentales. La cuenta de Windows protege la copia interna de cada jugador. El archivo portátil excluye sesiones, licencias, juegos, imágenes, partidas, horas y progreso. Para preservar imágenes, historial y logros en la misma cuenta de Windows utiliza el [respaldo privado](VALIDACION-182.md#copia-privada-y-verificación).

Cada tienda verifica las licencias. Las entradas de Epic que representan complementos o información se mantienen fuera del instalador de juegos base. Si un juego base de la biblioteca importada carece del destino de Epic, Luma puede pedir a Legendary que revise su identificador. Se vuelve a comprobar la edición y el destino al confirmar la instalación.

## Streaming y mandos

En **Consolas y streaming → Comprobar conexión de streaming**, pulsa **A** para consultar el servidor. Vuelve a pulsar para repetir. En escritorio se consulta el servicio local. En portátil se consulta únicamente la IP privada y el puerto de la configuración de Moonlight. La consulta permite detectar una sesión ocupada o un servidor sin respuesta. No publica fichas, empareja dispositivos ni inicia o detiene una partida. Que responda el servidor es solo el primer paso de una prueba de transmisión.

Al cerrar un juego con **Casa → LB → X**, el panel vuelve a **Cancelar** si se pierde la sesión que eligió finalizar, cambia el origen del mando o el panel pierde el foco. Si la partida termina sola, se descarta la confirmación y se puede volver a navegar. El cierre forzado puede perder datos sin guardar.

## Navegación y amigos

La animación del título sigue al identificador del juego. Recibir la portada y los metadatos en diferentes momentos ya no reinicia la transición. Mantener la cruceta pulsada al final de la fila conserva el logotipo. Dos juegos con el mismo nombre conservan sus propias transiciones.

**Amigos** reconoce el nombre del juego incluso cuando Steam lo presenta como enlace. Los registros incompatibles quedan sin estado verificado. Al activar los avisos, la primera lectura sirve de referencia. Una actualización fallida descarta esa referencia para evitar falsas conexiones al volver. La opción usa consultas públicas de Steam durante la sesión. El cliente oficial sigue confirmando las invitaciones.

## Ensayos reproducibles

Con las dependencias preparadas, desde la raíz del repositorio en PowerShell para Windows x64, ejecuta las pruebas aisladas.

```powershell
./integrations/native/build.ps1 -Integrated -Validate
./integrations/native/lab.ps1 -PrivateDesktop
./tests/native/Catalog184.ps1 -Portable
```

Para revisar la biblioteca local autorizada, usa `./tests/native/Catalog184.ps1 -Portable -LocalSnapshot`. Se crean dos directorios temporales separados. El ensayo compara las fichas, comprueba las carpetas disponibles y revalida como máximo un destino de instalación por tienda antes de abrir el cliente. El ensayo se detiene antes de iniciar descargas.

Para probar el servicio del escritorio local, define `LUMA_LAB_STREAM_PROBE185=1` solo en el proceso de pruebas y ejecuta `build\classic\Luma.Native.exe --check-local-remote`. Para probar dos lecturas públicas de Steam con permiso de la cuenta, usa `LUMA_LAB_PUBLIC_FRIENDS=1` y `LUMA_LAB_SOCIAL_TIMER185=1` con `./integrations/native/lab.ps1 -PrivateDesktop -LocalProbe Community`. La prueba de actividad imprime solo totales, sin datos de contactos.

## Criterios de salida

| Área | Ensayo completado | Evidencia que falta |
| --- | --- | --- |
| Interfaz | Siete tiempos de entrega de metadatos y comprobación de los extremos de la fila en WPF | Igualdad del fotograma y contraste del resto de vistas y transiciones |
| Juego y mandos | Juegos reales en escritorio aislado, proceso desechable y hasta ocho mandos simulados | Dos mandos físicos activos con cierre y retorno en la compilación final |
| Tiendas | Traslado entre dos entornos en una PC y destinos de instalación verificados sin ejecutar | Detección de todas las compras sin datos anteriores y descargas con licencias reales |
| Comunidad | Lecturas en vivo de Steam, actividad y respuestas contradictorias simuladas | Cambio real de estado y recepción de una invitación |
| Red | Servicio local, ayuda de Moonlight firmado, comandos de ensayo y Hub por HTTPS en Edge | Partida con vídeo y controles desde una portátil emparejada y prueba en móvil físico |

La comparación del catálogo en frío y la medición gráfica conservan sus criterios estrictos. Una importación exitosa o una compilación sin errores no habilitan por sí mismas el reemplazo de la instalación actual.
