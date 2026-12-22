# Game Bar desde el Manba

Toca y suelta la casa del Manba en modo Switch para alternar Game Bar. Puedes utilizar la cruceta o cualquiera de las dos palancas. La sensibilidad de apuntado del perfil de juego no interviene en el menú.

## Finalizar una aplicación bloqueada

Con Game Bar cerrada, mantén **Home más de tres segundos**. Aparecen el nombre de la aplicación y una cuenta atrás. Para cancelar, suelta Home antes de que termine. El cierre forzado puede perder cambios o partidas sin guardar. Para salir normalmente de un juego, usa su menú o la opción de cierre de Game Bar.

Luma sigue la pulsación de un solo mando y el mismo proceso en primer plano. Al perder el foco o desconectar ese mando, cancela el gesto. Protege Windows, Playnite, Luma, las tiendas y las aplicaciones elevadas. El mando debe enviar la tecla Guide al puente por SDL o HID. Algunos modelos reservan Home para el sistema o el apagado físico.

Las pruebas de `tests/Engine62.ps1` cubren la lógica y ocho entradas simuladas. En Windows, `tests/Engine62/HomeDesktop150.ps1` crea su propio escritorio de prueba y solo permite finalizar el proceso que crea allí.

| Mando | Acción con la barra abierta |
|---|---|
| Cruceta o palanca izquierda | Mover la selección dentro del panel. Mantén la dirección para repetir. |
| Palanca derecha arriba o abajo | Retroceder o avanzar por los controles con Mayús + Tab o Tab. |
| LB y RB | Cambiar de pestaña en los paneles compatibles con Xbox. |
| A | Aceptar. En los iconos Inicio y Biblioteca usa la acción de Luma si Windows expone el elemento enfocado. |
| B | Volver o salir. |
| X | Solicitar el cierre del juego compatible que estaba en primer plano. |
| Y | Volver a la biblioteca de Luma Deck en Playnite a pantalla completa. |

## Cerrar una sesión

Al volver de Xbox, Luma adelanta la recuperación de la ventana y muestra una transición breve en la pantalla del cliente. No recibe pulsaciones, se retira sola y se omite con contraste alto o movimiento reducido. Y sigue siendo el acceso directo que evita la apertura de Xbox.

Guarda tu partida antes de abrir la barra. El cuadro de confirmación empieza en **Cancelar**. Pulsa derecha y luego A para pedir el cierre. B cancela. Luma comprueba otra vez la identidad de la ventana y no fuerza la terminación de ningún proceso. Si el emulador pide confirmar, termina en su ventana. En Eden, si sigue configurado F5 para detener la emulación, se solicita detenerla antes de intentar cerrar la ventana principal.

## Límites y diagnóstico

En modo Xbox hay versiones de Game Bar que no exponen el foco. Si A cierra la barra en menos de 650 ms y la aplicación oficial Xbox está al frente dentro de 1,8 segundos desde la pulsación, Luma intenta recuperar la biblioteca. Puede verse Xbox brevemente. El puente comprueba que la biblioteca quede al frente y puede minimizar el cliente Xbox para darle paso. Este comportamiento también puede afectar a otros enlaces que abran el cliente desde la barra sin exponer su foco. No se cierra Xbox ni se altera el arranque normal de su aplicación.

Si hay un juego compatible al frente y el sistema identifica Inicio, Luma ofrece confirmar el cierre. Cuando no hay juego, Inicio también vuelve a Luma. Si Windows no distingue Inicio de Biblioteca, pulsa X en la barra para solicitar el cierre o Y para volver directamente a Luma.

Game Bar sigue siendo una interfaz de Windows. La integración comprueba el paquete de Microsoft y usa el foco de accesibilidad cuando está disponible. Los clics del ratón, los mandos Xbox nativos y otras versiones de la barra pueden conservar su acción de Windows. Si el foco no se identifica, usa X o Y en el Manba. Las ventanas de escritorio, Playnite y la aplicación Xbox quedan fuera del cierre de juegos.

El puente de Luma debe estar activo. En la carpeta del ejecutable de ManbaConsola, `estado.txt` muestra si la barra redirigió la entrada, la duración, el último tipo de elemento reconocido y contadores de SDL, HID y navegación. Estos contadores no confirman que Windows haya desplazado el foco. No se guardan nombres de ventanas, texto introducido ni secuencias de botones.

Para validar una instalación, prueba la cruceta y ambas palancas, LB/RB, volver con B y abrir la biblioteca. Comprueba la cancelación del cierre con un emulador sin partida. Al volver al juego comprueba que no se repiten ni se pierden pulsaciones. El comportamiento final depende de la versión de Game Bar y del método de entrada.

## Pruebas

`pwsh -NoProfile -File tests/Engine62.ps1` comprueba las dos palancas, posiciones físicas del Manba, cruceta, pulsaciones mantenidas, perfiles, activación segura y exclusiones del cierre. La prueba utiliza informes sintéticos y mandos SDL locales al proceso.
