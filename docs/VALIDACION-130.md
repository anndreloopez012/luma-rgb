# Luma Hub 13.0 RC · Prueba para Windows x64

[Descargar el ZIP](https://github.com/anndreloopez012/luma-rgb/archive/refs/heads/dist/luma-13.0-playnite-1.16.0.zip) · [Comprobar los archivos](https://github.com/anndreloopez012/luma-rgb/blob/5610dbb19be46b94ea6e1aa5d73ae2585cf82109/SHA256.txt) · [Código usado para el instalador](https://github.com/anndreloopez012/luma-rgb/tree/d9a4002958fcea840ebd7d5269b26a665cb7833a) · [Volver al índice](../README.md)

Esta entrega es una candidata sin firma de editor. Extrae la carpeta completa y localiza **Luma-Bundle-130.exe**. Puedes comprobar el instalador en PowerShell, desde la carpeta extraída.

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath .\Luma-Bundle-130.exe
```

La suma esperada del ejecutable de 13 017 526 bytes es `E33E8780F1396C8F09CBE3D2C5662B4FF5B1D43C64AB92AB2902F18F4C1A0E70`. Si difiere, detente y comprueba el origen de la descarga. La huella sirve para cotejar el archivo, mientras que la firma del editor sigue pendiente.

## Una partida de principio a fin

| Paso | Qué probar | Resultado esperado |
| --- | --- | --- |
| 1 | En la primera apertura, revisa los módulos y abre la guía de inicio. | La lista refleja la edición y los módulos elegidos. Las descargas opcionales requieren conexión. |
| 2 | En **Mi inicio → Personalizar**, elige tus cuatro accesos. En **Experiencia** ajusta la lectura y la introducción. | Las preferencias se mantienen al volver. La iluminación física se controla por separado. |
| 3 | Busca **Almacenamiento** y filtra por unidad. | [Se distinguen tamaños conocidos, posibles duplicados y partidas con conflictos](ALMACENAMIENTO-125.md). Los cambios de disco utilizan las opciones admitidas por cada plataforma. |
| 4 | En el móvil abre **Juegos**. Prueba un título de Playnite y luego abre el monitor. | [Continuar jugando](CONTINUIDAD-127.md) muestra la actividad que publica el equipo vinculado. La portátil necesita sus propias autorizaciones y un juego compartido para usar Moonlight. |
| 5 | Abre **Monitor → Análisis** y después **Win + G → Luma RGB**. | [Rendimiento](RENDIMIENTO-128.md) y [el widget](WIDGET-129.md) usan las lecturas disponibles. Sin fuente de FPS compatible no se muestra una cifra inventada. |
| 6 | Pulsa **Ctrl + K** y busca **Cambiar de PC**. | Exporta un archivo protegido con contraseña. En el destino revisa la vista previa antes de aplicar. Conserva la contraseña por separado. Las cuentas, juegos, partidas, rutas personales y dispositivos vinculados se gestionan fuera de este archivo. |

## Evidencia y límites

- La [prueba en Windows limpio](https://github.com/anndreloopez012/luma-rgb/actions/runs/49435843762) terminó correctamente. El ZIP descargado se comparó con la distribución preparada, con 41 archivos coincidentes.
- La validación local con `scripts/validate80.ps1 -WithPlaynite` incluyó 1 158 comprobaciones de escritorio, 425 de almacenamiento y 19 de recuperación y conflictos de partidas. Las mediciones de texto forman parte de los recuentos. Las pruebas de mandos y emulación incluyen dispositivos y bibliotecas simulados.
- Se revisaron el tema, la carga de Luma Deck 1.16.0 y los recursos de Playnite en una ubicación de prueba. Se comprobaron las descargas de nueve complementos en destinos aislados. Las cuentas se vinculan en cada equipo.
- La PWA se probó en varios tamaños y orientaciones con Edge. Queda pendiente repetir el flujo en teléfonos físicos iOS y Android y pasar de una PC a una portátil emparejada durante una partida real.
- El actualizador mantiene el requisito de firma para la instalación automática. Se ensayaron interrupciones con datos de prueba. Para actualizar esta RC usa el instalador completo. La reparación puede archivar el registro de una transacción anterior al verificar los dos ejecutables.
- Continúan pendientes la firma de distribución, el widget en equipos sin modo de desarrollo, las pruebas físicas en más marcas y la revisión final de licencias. Consulta [estado del lanzamiento](LANZAMIENTO.md), [privacidad](PRIVACIDAD.md) y [créditos](TERCEROS.md).

Para informar de un problema describe el paso y la versión. Evita compartir registros completos, códigos de vinculación, credenciales o archivos de juego. [Canal para asuntos sensibles](../SECURITY.md).
