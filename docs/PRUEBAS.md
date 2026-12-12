# Validación y próximos pasos

## Comprobaciones automáticas

Ejecuta `.\scripts\build.ps1 -Test -Widget` para compilar ambos componentes. Las once comprobaciones de tests/Checks.cs se ejecutan sin controlar luces ni abrir juegos.

| Área | Casos |
| --- | --- |
| Detección | Steam, exclusión de lanzadores, Discord, Xbox en ventana y pantalla completa, sufijo Win64-Shipping |
| Color | Negro, rojo, verde y azul sobre una imagen sintética |
| Zonas | Distribución exacta de los 86 LED en 12 segmentos |

## Prueba manual de una versión

1. Arranca con `--bandeja`. Comprueba que no se muestre una ventana y que el icono abra un único panel.
2. Ajusta una zona, usa Identificar durante dos segundos y verifica que vuelva al color anterior. Reinicia Luma y confirma la persistencia.
3. Activa Solo en juegos y abre una ventana de prueba reconocida como juego con franjas roja, verde y azul. Comprueba las regiones simultáneas. Cambia a otra aplicación y comprueba la restauración.
4. Abre Game Bar, prueba un color y los tres botones. Verifica que no se pierdan las excepciones de zona.
5. En una sesión nueva, comprueba la reconexión de la RAM y el retorno desde suspensión. Anota versión de Windows, modo de pantalla y modelos de controladores al reportar un fallo.

En el equipo de referencia se comprobaron los colores físicos, la sincronización regional, el retorno al color habitual y la conexión del widget. Las órdenes de Game Bar también se probaron por el canal local. Quedan por confirmar la navegación física completa con el mando, un inicio de sesión limpio con la tarea de RAM y la compatibilidad con otros equipos.

## Prioridades propuestas

1. **Perfiles por juego**. Guardar modo, brillo, mapa de regiones y excepciones por ejecutable. Restaurar el perfil al volver de Discord.
2. **Calibración guiada**. Enumerar canales, encender uno a la vez y guardar nombres y posiciones sin modificar C#.
3. **Rendimiento medible**. Comparar consumo y tiempos de cuadro con sincronización desactivada y activa. Evaluar captura por GPU para HDR y varios monitores.
4. **Control con mando**. Verificar el foco del widget, el retorno al juego y los cambios rápidos antes de ampliar sus controles.
