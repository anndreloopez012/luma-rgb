# Pruebas de equipo · Luma 11.5

En la app de escritorio abre **Más → Mi equipo → Diagnóstico → Pruebas**. También puedes entrar en **Diagnóstico** desde el menú de Luma si está disponible en tu edición.

Antes de empezar elige **Equipo** o **Consolas**. Deja la ventana de pruebas abierta en el caso que vas a revisar. Las flechas de la lista cambian entre las dos páginas de consolas. El contador indica cuántos casos revisaste e incluye los problemas que hayas registrado.

### Cómo leer la pantalla

| Elemento | Significado |
| --- | --- |
| Tarjeta superior | Capacidad detectada en este momento, por ejemplo un motor presente o la comunicación con el widget. |
| Lectura | Señal que Luma observó durante la prueba. Una ventana del emulador puede corresponder a su menú inicial. |
| Resultado manual | Valoración guardada por la persona que realizó la prueba, con la fecha local. |
| **Sí, funcionó** | Se habilita tras observar la señal del caso seleccionado. Pulsa únicamente tras comprobar el resultado en el hardware real. |
| **Hubo un problema** | Registra el fallo incluso cuando no se obtiene señal. |
| **Medir de nuevo** | Reinicia la observación. Conserva la valoración anterior hasta que la reemplaces o pulses **Borrar**. |

### Equipo

- **Game Bar · Audio**. Si hace falta, crea un segundo perfil en **Editar perfiles de audio**. Revisa el volumen y el contenido que se escuchará. Sin cerrar Pruebas, abre **Win + G → Luma RGB → Audio**. Con el mando selecciona un perfil diferente y espera el cambio. Comprueba el sonido real y vuelve a tu perfil habitual. Luma verifica que haya recibido una nueva selección y que el perfil activo coincida. Solo tú puedes confirmar que el mando y el sonido respondieron como esperabas.
- **Mando físico**. Con una sola cruceta pulsa ↓ y suéltala una vez. Luma evalúa los contadores del puente. Si la salida es virtual también requiere que el mando original esté filtrado, con una sola emisión y sin pulsaciones simultáneas de otro jugador. Para repetir con otro dispositivo pulsa **Medir de nuevo**. En **Giro y vibración** puedes probar los sensores y motores de cada jugador por separado. La prueba de cruceta valora el recorrido hasta el puente. Comprueba la navegación dentro del juego antes de concluir que ese título interpreta un único toque.
- **Energía portátil**. Si tienes una batería con carga suficiente, observa el paso entre corriente y batería. El panel espera una transición real comunicada por Windows. No manipules la alimentación de un equipo sin batería. Los modos de energía dependen del modelo y el firmware. Esta pantalla es de lectura y no ajusta voltaje, potencia ni ventiladores.

### Consolas

En **Abrir Mis consolas**, selecciona el sistema, instala su motor y completa las rutas con archivos propios. Abre el juego desde Playnite y vuelve a la prueba con Alt + Tab. En instalaciones gestionadas por Luma se verifica la ruta del ejecutable. Para RetroArch se comprueba además la biblioteca del núcleo cargado, de modo que un juego de Game Boy no se confunda con uno de Game Boy Advance.

Si el sistema deniega la consulta del proceso, la lectura puede quedar pendiente. La existencia de archivos no demuestra que el sistema tenga firmware, claves o juegos compatibles. Prueba sonido, mando e idioma en cada título antes de confirmar. La aplicación no carga juegos automáticamente.

### Guardar y compartir

La valoración se guarda para la cuenta actual en `%LOCALAPPDATA%\LumaPC\Compatibility\verify115.json`. La app solo muestra resultados de su versión y compilación de Windows actuales. Al cambiar de hardware, repite las pruebas afectadas. No se usan números de serie para reconocer componentes.

**Guardar informe** crea un JSON local. Incluye edición elegida, versión, compilación de Windows y, para los 17 casos, identificadores fijos, detección, señales de esta visita y valoraciones del usuario. Omite los perfiles de audio, los nombres de personas y dispositivos, las fechas, los títulos de juegos, los datos de mandos y las rutas. Se comparte manualmente. Los resultados son observaciones locales y declaraciones del usuario. Ningún paso concede una certificación del fabricante.

### Validación reproducible

Desde la raíz del repositorio, en Windows con .NET Framework y PowerShell 5.1 o 7, ejecuta `./tests/Verify115.ps1`. La prueba aislada compara las 14 rutas con las funciones reales del gestor, simula la coincidencia del núcleo y comprueba las respuestas del widget, las transiciones de energía y la persistencia. Las pruebas sintéticas se complementan con los 17 casos guiados en cada equipo físico.
