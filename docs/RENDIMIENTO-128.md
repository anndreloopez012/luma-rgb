# Rendimiento y perfiles de partida

Abre **Menú → Jugar → Monitor → Análisis**. Usa **Av Pág** y **Re Pág** para cambiar de pestaña, Tab para recorrer los controles y Esc para volver.

## En vivo

- **Carga** compara CPU y GPU. **Memoria** dibuja los porcentajes de RAM y memoria gráfica. **Fotogramas** compara los FPS con el promedio del 1 % más lento.
- El gráfico guarda en memoria hasta 60 lecturas con sus instantes reales. Si pasa más de ocho segundos sin muestra, las cifras actuales se sustituyen por guiones. Al suspender la PC se corta la curva para evitar interpolar mediciones ausentes.
- Windows aporta el estado del cargador y, en equipos compatibles que funcionan con batería, la autonomía estimada. Sin estimación se conserva el porcentaje. Los sensores opcionales dependen del controlador y del hardware.
- La temperatura y el consumo son lecturas de los sensores disponibles. La potencia de la GPU en vatios no mide el gasto eléctrico total de la PC.
- Los FPS requieren que el proceso activo coincida con el juego y publique datos recientes por RTSS o la fuente local compatible. Luma calcula el intervalo medio en milisegundos a partir de los FPS. El lector RTSS usa solo lectura y comprueba el formato, el proceso y la hora. Para calcular el 1 % más lento necesita al menos cien intervalos positivos. Consulta el [formato de memoria compartida de RTSS](https://github.com/jaxFF/RTSSTweaks/blob/master/thirdparty/rtss-sdk/Include/RTSSSharedMemory.h). Luma no incluye RTSS ni inyecta código en el juego.
- Los consejos aparecen a partir de seis muestras. Son orientaciones basadas en carga, memoria y regularidad. Los ajustes gráficos del juego permanecen en tus manos.

## Historial

Elige una sesión y pulsa **Solo este juego**. El resumen compara los FPS medios de la partida con los de la anterior que comparta identificador. Controla si estabas en la misma escena, resolución y calidad antes de comparar. Las cargas medias reflejan la actividad de todo el equipo mientras el juego está al frente.

Playnite aporta la identidad del título, útil para separar juegos que comparten emulador. Sin ese enlace se usa el identificador opaco del ejecutable reconocido. Al abrir otra ventana se excluyen las muestras del escritorio. Al cambiar de juego o finalizar la sesión se guarda el resumen. La detección del cierre puede tardar unos veinte segundos. Si Luma se interrumpe, se conserva el último punto guardado cada minuto.

Hasta 120 resúmenes con hora, título y mediciones quedan en `%LOCALAPPDATA%\LumaPC\Hub\Local\rendimiento-128.json`. **Borrar análisis → Confirmar todo** vacía este historial, incluso con un filtro. No elimina la biblioteca de Playnite ni las veinte sesiones del monitor anterior en `sessions.txt`. Una nueva partida vuelve a generar datos.

## Esta partida

Abre un juego reconocido y vuelve a Luma. Las siete plantillas cambian la iluminación y el modo de energía de Windows solo donde son compatibles. Los ajustes de mando y audio del perfil base se conservan. Se respeta el apagado de cada zona y el brillo elegido sirve de límite superior.

| Plantilla | Luz | Con cargador | Batería |
| --- | --- | --- | --- |
| Cinemático | Pantalla, hasta 60 % | Equilibrio | Equilibrio |
| Competitivo | Azul, hasta 18 % | Máximo | Equilibrio |
| Nocturno | Ámbar, hasta 12 % | Ahorro | Ahorro |
| Portátil | Verde, hasta 6 % | Ahorro | Ahorro |
| Sala | Pantalla, hasta 80 % | Equilibrio | Ahorro |
| Trabajo | Blanco cálido, hasta 45 % | Equilibrio | Ahorro |
| Streaming | Violeta pulsante, hasta 36 % | Máximo | Ahorro |

Pulsa **Restaurar** para volver al perfil anterior. La prueba se descarta también al cambiar de título, salir del juego o pausar los perfiles. No se cambian voltajes, frecuencias, volumen ni opciones internas de los juegos.

Para hacerlo permanente, entra en **Perfiles inteligentes**, elige el juego, selecciona la plantilla y pulsa **Usar plantilla**. Revisa las salidas, la iluminación y los botones antes de guardar. **Solo esta vez** permite probar el borrador en la partida compatible sin escribir el perfil. Una regla de salida de audio conectada conserva su prioridad.

## Pruebas

[Pruebas aisladas](../tests/Performance128.cs) con lecturas de ejemplo, mapa de memoria temporal, cambios de título, reinicio, archivos malformados, borrado confirmado, límites de texto, filtrado y plantillas. Estas pruebas no cambian la energía ni las luces reales.
