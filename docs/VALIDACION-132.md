# Luma 13.2 · Editor y multijugador

Este código corresponde a una compilación de prueba para Windows x64. El instalador local se genera sin certificado de editor. La descarga pública anterior conserva su propio número de versión.

## Reproducir las pruebas

Desde la raíz del proyecto, con PowerShell 7 y los [requisitos de compilación](../README.md), ejecuta los siguientes comandos. La revisión visual necesita una sesión de escritorio de Windows.

```powershell
pwsh -NoProfile -File scripts/validate80.ps1
.\build\Checks.exe --review-assignments
pwsh -NoProfile -File scripts/setup.ps1 -WithPlaynite -Compiler 'ISCC.exe'
pwsh -NoProfile -File tests/PrivateContent113.ps1 -MediaPath build/Luma-Bundle-132.exe
```

- El banco de [asignaciones](MAPAS-53.md) usa datos locales simulados. Recorre los controles, comprueba pulsación y liberación, conflictos, captura de una tecla, búsqueda, permisos y edición de borradores. La revisión adicional genera 63 imágenes a alturas de 434, 550 y 642 píxeles en `build/review132`. No ejecuta los programas de la muestra.
- El Hub usa Edge y Playwright. Las pruebas de asignaciones y jugadores cubren anchos de 320, 390 y 1040 píxeles, un servidor anterior y la revocación de permisos. La versión 13.2 usa recursos con revisión 1320 y conserva la lectura de enlaces de la 13.1.
- El [puente de mandos](MANDO-64.md) simula ocho dispositivos SDL con el mismo modelo y destinos de prueba. Comprueba pulsaciones simultáneas, ejes, cambio de selección, reconexión y el reparto de salidas Xbox y DualShock. El número de Luma identifica una plaza de la sesión. El juego y Windows deciden su propia numeración.
- El análisis de contenido privado verifica el índice Git. Trata el instalador de Inno como un archivo opaco. Las rutas de usuario, perfiles, juegos y registros locales deben quedar fuera del repositorio.

## Comprobación en un equipo real

1. En **Periféricos → Botones y teclas**, prueba cada botón G del G604. Comprueba que se ilumina solo el botón pulsado y que se apaga al soltarlo. Asigna una tecla libre y verifica su efecto después de salir del editor. Quita el cambio de prueba.
2. En **Mando → Salida en Windows**, comprueba que cada conexión tiene su propia fila y salida. Cambia el jugador que editas y comprueba que los números se conservan. Prueba la cruceta en cada mando desde **Probar mandos**.
3. Si Steam figura como excepción de HidHide, revisa la advertencia antes de jugar. Con la emulación activa, un receptor físico y su salida traducida pueden aparecer en Steam al mismo tiempo. Una vez corregida la excepción, cierra los juegos y vuelve a iniciar Steam.
4. En un juego con cooperativo local, añade a cada jugador desde su propio mando. Comprueba que cada uno controla únicamente su personaje. Repite en el juego de destino después de cualquier cambio de bus o controlador. Las pruebas SDL no certifican la compatibilidad de un juego concreto.

El paquete se genera en `build/Luma-Bundle-132.exe`. Para una publicación se requieren verificaciones adicionales de firma, instalación limpia y recuperación en equipos de prueba. La guía [13.1](VALIDACION-131.md) describe la galería de Playnite que se conserva en esta versión.
