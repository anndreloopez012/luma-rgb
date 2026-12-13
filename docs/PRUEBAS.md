# Validación y próximos pasos

Para la edición actual consulta la [verificación de Luma 8.0](VALIDACION-80.md). Las notas siguientes documentan las pruebas anteriores.

## Luma Hub

Las pruebas levantan un servidor temporal en bucle local, comparan el certificado exacto y usan un controlador simulado. Cubren recursos web, acceso anónimo, QR de un uso, autorización pendiente, permisos, brillo y revocación persistente.

En un teléfono real, sigue [la guía](HUB.md), cambia el brillo, comprueba pausa y volumen, revoca el acceso y verifica que la sesión deja de funcionar. Repite en Android y iPhone. Comprueba también el retorno tras desconectar la red y la persistencia al iniciar Windows.

## Comprobaciones automáticas

Ejecuta `.\scripts\build.ps1 -Test -Widget` para compilar ambos componentes. Las 82 comprobaciones de tests/Checks.cs, tests/HubChecks.cs y tests/Views.cs se ejecutan sin controlar luces ni abrir juegos.

| Área | Casos |
| --- | --- |
| Detección | Steam, exclusión de lanzadores, Discord, Xbox en ventana y pantalla completa, sufijo Win64-Shipping |
| Color | Negro, rojo, verde y azul sobre una imagen sintética |
| Zonas | Distribución exacta de los 86 LED en 12 segmentos |
| Perfiles | Serialización, entrada incompleta, selección por ruta, salida y modo manual |
| Animación | Patrones, reacción al audio, color fijo y barrido de 360 muestras |
| Transporte | Longitud, orden RGB y repetición en el paquete |

## Prueba manual de una versión

1. Arranca con `--bandeja`. Comprueba que no se muestre una ventana y que el icono abra un único panel.
2. Ajusta una zona, usa Identificar durante dos segundos y verifica que vuelva al color anterior. Reinicia Luma y confirma la persistencia.
3. Activa Solo en juegos y abre una ventana de prueba reconocida como juego con franjas roja, verde y azul. Comprueba las regiones simultáneas. Cambia a otra aplicación y comprueba la restauración.
4. Abre Game Bar, prueba un color y los tres botones. Verifica que no se pierdan las excepciones de zona.
5. En una sesión nueva, comprueba la reconexión de la RAM y el retorno desde suspensión. Anota versión de Windows, modo de pantalla y modelos de controladores al reportar un fallo.

En el equipo de referencia se comprobaron los colores físicos, la sincronización regional, el retorno al color habitual y la conexión del widget. Las órdenes de Game Bar también se probaron por el canal local. Quedan por confirmar la navegación física completa con el mando, un inicio de sesión limpio con la tarea de RAM y la compatibilidad con otros equipos.

## Validación de la versión 2.0

Se comprobó la captura real con DXGI y con GDI, la disponibilidad de la salida de audio, el renderizado del panel y de la vista 3D y la detección del equipo de referencia. Los resultados de tiempo de captura no representan una medición de FPS.

Pruebas manuales adicionales para cada equipo

- Crear un perfil con un efecto y otro con pantalla. Verificar el retorno al escritorio y la selección al volver a cada juego.
- Cambiar de salida de audio durante la reproducción. Esperar cinco segundos y comprobar la respuesta al volumen.
- Seleccionar una luz en 3D y comparar Identificar con la ubicación física.
- Probar con un accesorio Direct de otra marca en un servidor independiente. Comprobar que solo cambie al vincularlo.
- Probar captura en HDR, varios monitores y pantalla exclusiva. Si el contenido aparece negro, usar ventana sin bordes o desactivar DXGI.

## Comprobaciones de la versión 4.0

Los casos de HubChecks incluyen el recurso suite.js, denegación de permisos nuevos para sesiones antiguas, transferencias aisladas, revocación y cálculo de mínimos de FPS. El controlador simulado no pulsa teclas ni modifica el equipo.

En cada configuración comprueba manualmente las siguientes operaciones.

1. Vincula un dispositivo sin permisos adicionales. Activa uno, comprueba que se habilita la sección y retíralo.
2. Compara las métricas con las del sistema. Comprueba que sin RTSS ni proveedor se indique la ausencia de datos.
3. Cambia un volumen de prueba, edita un botón y abre una aplicación de la biblioteca. Prueba el retorno de una regla al salir del juego.
4. Usa un archivo sin datos sensibles para probar ambas direcciones. Rechaza una solicitud de captura y comprueba que el teléfono no recibe imagen.
5. Comprueba que el ratón caduque, cancela el temporizador y rechaza los cambios de energía o de pantalla durante la prueba.

## Deck y PWA

Las pruebas HTTPS incluyen lectura y escritura de la cuadrícula en ambos sentidos, persistencia del orden, conflicto de versiones, acciones inválidas, límites y control de acceso. Verifica también en un teléfono real la instalación, los permisos de la cámara, el cierre del lector al cancelar, el inicio sin red tras una carga completa y la recuperación al encender la PC. Un QR vencido o de otra dirección debe rechazarse. Un teléfono revocado debe volver a pedir autorización.

## Ventana principal 4.2

Las pruebas de escritorio dibujan las vistas en memoria con datos sintéticos. Comprueban los límites de las áreas interactivas, la paginación de sesiones, la deduplicación de accesos, la búsqueda y el filtro de favoritos. Revisa en el móvil las tres pestañas de Monitor, el orden de favoritos, los controles de brillo y el buscador de herramientas. Comprueba también que la actualización de la caché conserva el Deck.
