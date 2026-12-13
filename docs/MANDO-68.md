# Mandos, perfiles por instalación y entrada única

## Qué verá el juego

En **Mando → Salida en Windows** elige **Seguir modo**. Al seleccionar Xbox o PlayStation con un mando de otra familia, Luma solicita una salida virtual XInput o DualShock 4. Si el dispositivo ya es de esa familia se usa directamente. Nintendo y Original utilizan el dispositivo físico. La opción Nintendo no convierte otros dispositivos en un Switch virtual.

La aplicación Xbox y su juego en la nube en primer plano solicitan XInput para todos los jugadores. La regla también se aplica a títulos detectados como Xbox. Al perder el foco se recupera la configuración guardada. La superposición de Game Bar mantiene la selección. La opción de bandeja **Xbox en perfiles automáticos de otros juegos** controla únicamente las excepciones automáticas para otros juegos. Si el navegador externo no se reconoce como Xbox, elige Xbox en el widget.

## Una entrada por jugador

Para emular hace falta un bus compatible y una confirmación válida de HidHide. Consulta la [instalación del filtro](MANDO-65.md). La versión 6.8 cambia el comportamiento cuando falta la verificación.

| Estado | Qué significa |
| --- | --- |
| Verificando | El dispositivo virtual inicia en reposo. Cada jugador espera su propia confirmación de aislamiento. |
| Suelta el mando | Suelta botones y gatillos para que el cambio de modo no repita la pulsación anterior. |
| Entrada única | El verificador externo ha confirmado que la entrada física está oculta. |
| Solo físico | No se pudo aislar la entrada física. Luma retira la salida virtual de ese jugador. Revisa el filtro, cambia de modo y vuelve al anterior o reconecta el dispositivo. |

Cuando se pierde la confirmación, Luma pausa la señal virtual de ese jugador. Si no se recupera en 4,2 segundos, retira la salida. Una colección sin identificación o compartida por varios mandos queda en modo físico por seguridad. Si en Xbox queda solo un mando físico no compatible, el juego puede no responder hasta resolver el aislamiento. Las otras herramientas de emulación y el comportamiento de cada juego son independientes. Algunos juegos requieren reiniciar el título después de cambiar de modo.

## Separar juegos que tienen el mismo nombre

1. Abre **Mando → Elegir perfil → Elegir .exe** y selecciona el ejecutable del juego, no el cliente de la tienda.
2. Al elegir una ruta nueva, Luma copia las preferencias del perfil anterior por nombre. El original se conserva para otras instalaciones. Seleccionar el mismo archivo otra vez mantiene sus ajustes.
3. La etiqueta muestra el nombre del ejecutable y un código corto que distingue cada instalación. La ruta no se envía al móvil. Si mueves un juego a otra carpeta, selecciona otra vez el nuevo ejecutable.

## Ajustar un mando

En **Calibrar** pulsa los cuatro botones según su posición. Luma lee solo el dispositivo elegido. En **Ajustes → Palancas** selecciona izquierda o derecha, pulsa **Medir zona en reposo** y suelta la palanca durante dos segundos. El valor sugerido tiene dos puntos de margen. Si detecta movimiento excesivo, la medición se descarta. Revisa la vista previa y pulsa **Guardar perfil**. Los ajustes de ejes afectan a las salidas virtuales de Luma. Los juegos que leen la entrada física aplican sus propias curvas.

## Validación

Desde la raíz del repositorio ejecuta los comandos de la [guía del filtro](MANDO-65.md#validación-del-código). Las pruebas usan cinco dispositivos SDL locales, un bus simulado y confirmaciones controladas. Incluyen pérdida de aislamiento, botón mantenido, recuperación de un jugador mientras los demás juegan, cambio a Xbox y restauración. La comprobación de escritorio cubre perfiles homónimos, migración, privacidad de las rutas y cálculo de zona muerta. Completa la prueba física con un toque de cruceta por mando en cada menú del juego.
