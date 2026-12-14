# Prueba de mandos con Furi

Esta prueba separa tres preguntas. ¿Qué mandos anunció el juego en esta sesión? ¿Cuántas pulsaciones físicas y salidas aceptadas contó Luma? ¿Cuántas filas avanzó el menú? El script responde a las dos primeras. La última requiere observar la pantalla.

## Antes de cada modo

1. Elige la salida en Luma antes de abrir Furi. Para probar DS4 o Nintendo, comprueba que la aplicación Xbox no esté imponiendo su propio modo. Espera a que el puente indique que la salida está lista.
2. Abre una única instancia de Furi. Sitúate en un menú estable con al menos dos opciones activas debajo de la seleccionada. Evita confirmar, por ejemplo en opciones de partida. Mantén las palancas centradas.
3. Desde la raíz del proyecto ejecuta **una** de estas órdenes en PowerShell 7. Cada modo requiere su propia sesión del juego. Cierra Furi normalmente antes de preparar el modo siguiente.

```powershell
pwsh -NoProfile -File .\tests\Engine62\FuriEvidence.ps1 -Mode Xbox -Seconds 15
pwsh -NoProfile -File .\tests\Engine62\FuriEvidence.ps1 -Mode DS4 -Seconds 15
pwsh -NoProfile -File .\tests\Engine62\FuriEvidence.ps1 -Mode Nintendo -Seconds 15
```

4. Regresa al menú dentro de 25 segundos. El intervalo de medición empieza cuando Furi tiene el foco y se obtiene una muestra nueva. Espera dos segundos, presiona y suelta **↓** brevemente una vez por mando. Deja dos segundos entre jugadores. Observa la selección antes y después de cada toque. Si faltan opciones o el cursor llega al final, repite desde una fila que permita distinguir un salto.
5. Mantén el juego en primer plano hasta que termine el intervalo. Si necesitas más tiempo, usa `-Seconds 30` y ajusta la espera inicial con `-WaitForFocus 45`. La salida `-AsJson` produce una sola línea de datos agregados.

## Lectura del resultado

| Resultado | Qué demuestra |
| --- | --- |
| `RUTA_CORROBORADA` | Los registros y la telemetría son compatibles con un toque por jugador en la ruta pedida. Para una salida virtual también se requieren aislamiento confirmado y un flanco aceptado por el bus. |
| `INCOMPLETA` | Hay datos, pero falta al menos una condición. La lista de pendientes identifica la discrepancia. Dos mandos auténticos con dos conexiones y dos toques separados son válidos. |
| `SIN_MUESTRA` | Faltó una sesión verificable o se interrumpió la medición. Una reconexión, el cambio de ruta, el cambio de proceso o la pérdida observada del foco invalidan el ensayo. |

El código de salida es 0 únicamente para `RUTA_CORROBORADA` y 2 para los otros dos estados. En una ruta nativa `flancosBus` queda vacío. **No marques una prueba como satisfactoria si no viste avanzar exactamente una fila por toque.** Una entrada aceptada por el bus puede llegar al juego por rutas distintas. Una pulsación mantenida puede producir repetición automática.

| Salida | Jugadores | Resultado del lector | Fila inicial → final por toque | Conclusión |
| --- | --- | --- | --- | --- |
| Xbox | | | | Pendiente |
| DS4 | | | | Pendiente |
| Nintendo | | | | Pendiente |

## Alcance y privacidad

- El lector comprueba el proceso vivo `Furi.exe` con sus carpetas de Unity, la hora de inicio y el foco. Lee solo `Player.log` de `%USERPROFILE%\AppData\LocalLow\TheGameBakers\Furi`. Requiere una escritura posterior al inicio, un único encabezado de Unity e InControl y continuidad del contenido durante la prueba. Si Windows aún no publicó la fecha de escritura, la medición queda pendiente. Nunca se incorpora el registro de otra ejecución.
- Las conexiones se clasifican mediante el tipo XInput o los identificadores de producto de DirectInput para DS4 y Pro Controller. Si la versión del juego omite líneas de conexión, los datos resultan insuficientes. Los nombres comerciales por sí solos no acreditan el modelo.
- Se consulta únicamente la publicación en memoria `Local\Luma.Pads62`. Para cada jugador se comprueban conexión, actividad, salida, filtro y cambios de los contadores. El número J1, J2 y siguientes corresponde al orden inicial observado. Puede diferir del número de jugador asignado por el juego. El filtro refleja lo que comunicó el verificador de Luma.
- La herramienta no modifica perfiles, registra pulsaciones ajenas a la cruceta, envía comandos a dispositivos ni obtiene imágenes del juego. Solo emite resultados agregados. No guarda archivos, rutas, números de serie, identificadores de proceso ni nombres de usuario. El muestreo no puede descartar eventos más breves que el intervalo observado.

## Pruebas sin juego

```powershell
pwsh -NoProfile -File .\tests\Engine62\FuriFixtures.ps1
```

Las pruebas sintéticas usan únicamente datos en memoria. Incluyen perfiles de los tres modos, dos mandos, cambios en el orden de jugadores, rechazo de registros viejos, tramas incompletas, rutas sin aislamiento, repetición, desconexiones y pérdida de foco.
