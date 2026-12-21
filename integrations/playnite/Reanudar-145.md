# Vuelve a la partida que sigue abierta

Desde **Mi consola → Actividad**, la primera tarjeta muestra **Volver al juego** cuando Luma identifica la ventana de la sesión. Pulsa **A** para recuperarla. También puedes elegir la partida en **Continuar jugando** o entrar en su ficha de **Colección**.

## Al despertar Windows

1. Guarda la partida en el propio juego. Evita suspender en partidas en línea que puedan desconectarse.
2. Deja el juego en primer plano cuando suspendas Windows.
3. Si al despertar el sistema deja la biblioteca de Playnite al frente, Luma intenta devolver el foco a la misma ventana una sola vez. Si queda delante otra aplicación o un menú de Luma, puedes elegir **Volver al juego** cuando quieras.

La función usa el proceso del juego iniciado durante esta sesión de Playnite en pantalla completa. Comprueba el perfil, el identificador de biblioteca, la tienda, el producto y la identidad del proceso. Solo se ofrece para ventanas locales visibles o minimizadas que se pueden validar. Las transmisiones, los títulos protegidos y algunos lanzadores o emuladores pueden quedar fuera de la detección.

El juego y Windows conservan el estado de la partida. Luma nunca pulsa botones por ti, abre una nueva instancia automáticamente ni intenta reconstruir la memoria del juego. Si se cerró, usa **Continuar jugando**, inicia el título y carga la partida dentro del juego.

## Control de calidad

La prueba aislada **Resume145Tests** cubre los cambios de perfil, el cierre de la sesión, los avisos duplicados de energía y las combinaciones de foco. Para validar hardware real hay que repetir la suspensión con una partida guardada de cada juego compatible. Comprueba también el caso de un navegador en primer plano y el regreso manual con el mando.
