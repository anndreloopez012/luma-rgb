# Luma 15.2 RC · Preparar una partida

[Paquete completo](https://github.com/anndreloopez012/luma-rgb/archive/refs/heads/dist/luma-15.2-playnite-1.23.0.zip) · [Huellas de archivos](https://github.com/anndreloopez012/luma-rgb/blob/dist/luma-15.2-playnite-1.23.0/SHA256.txt) · [Solo Playnite](https://github.com/anndreloopez012/luma-rgb/tree/dist/deck-1.23.0-playnite) · [Cambios anteriores](VALIDACION-150.md)

**Candidata de prueba sin firma de editor**, para Windows x64. Antes de iniciar, guarda el trabajo, termina la partida y cierra Playnite. Extrae el ZIP y comprueba la huella del ejecutable. Los componentes externos opcionales pueden requerir Internet, permisos o una cuenta del proveedor. No se incluye una firma de confianza ni se activa el modo de desarrollador.

| Archivo | SHA-256 |
| --- | --- |
| Luma-Bundle-152.exe | `15F2969ABD7C1EC82BBF2F53CE2D0BEDEF295E2561C5C71B6B94D3E82E6DFECB` |
| Luma-Deck-1.23.0-Playnite.zip | `052141DA3EED07553A191F237356B125BAD3E21BE6DC08B88CBA81CB4D54AF40` |

## De la instalación a la partida

1. En **Menú → Jugar → Preparar partida** elige una sesión en esta PC, en grupo o en streaming. Comprueba la salida predeterminada de Windows, los puestos de mando disponibles y los módulos seleccionados. Cada tarjeta abre su configuración. En **Diagnóstico**, revisa los efectos de reconectar servicios antes de confirmar.
2. En **Sala de jugadores** identifica cada mando con A y organiza los puestos. El orden se conserva según las identidades disponibles. Los mandos que comparten modelo y serie pueden depender también de su puerto. El límite de ocho puestos de Luma está sujeto al proveedor de entrada y al juego.
3. En Playnite a pantalla completa abre **Extensiones → Inicio Luma** y pulsa X. Puedes ordenar filas por usuario, usar negro OLED, reducir animaciones y elegir los sonidos o el resumen al volver. Invitados es una presentación compartida. Para separar datos personales usa cuentas de Windows y de las tiendas independientes.
4. En el móvil abre **Deck → nombre del panel** y [vincula un panel a cada título](HUB-152.md). En Windows abre [Galería de escenas](GALERIA-152.md) para combinar una paleta con la iluminación. Se requiere hardware compatible para ver los cambios de luz.
5. En la PC de mano usa **Streaming → Probar conexión**. Se envían seis solicitudes de eco al anfitrión de la red local. Una respuesta lenta o ausente también puede deberse al filtrado de red. Confirma la calidad con una sesión de Moonlight.
6. En **Emuladores** elige un motor compatible y usa **Guardar ahora** o activa copias automáticas. Los perfiles de RetroArch, Switch y PS2 admiten historial local de su carpeta de partidas. Para importar se requiere una carpeta de destino vacía. Conserva además una copia independiente. Los motores con discos mixtos, como PS3 y PS4, quedan fuera.

## Qué se comprobó

| Área | Prueba y alcance |
| --- | --- |
| Escritorio | 1.545 comprobaciones, incluidas las de menús, mandos, controles y escenas. La navegación integrada y las tres vistas de preparación se revisaron en una sesión de prueba. |
| Mandos | 407 comprobaciones del puente, con ocho dispositivos SDL simulados y reconexiones. La prueba física por modelo y el orden final dentro del juego son independientes. |
| Móvil | Edge con tamaños de teléfono, horizontal y tableta. Paneles por juego, visualización de cambios, permisos y reconexión con datos de prueba. La vibración física depende del navegador y dispositivo. |
| Playnite | 262 verificaciones nuevas de Inicio Luma y ocho vistas de prueba. Se comprobaron los 38 recursos del paquete y la reconstrucción del audio original. |
| Publicación | El ZIP de GitHub se descargó y se comprobaron sus 19 archivos contra el inventario. La prueba aislada de Windows comprueba cada migración tras publicar el manifiesto. Consulta el [resultado de la ejecución de GitHub](https://github.com/anndreloopez012/luma-rgb/actions/workflows/clean.yml). |

## Reproducir las pruebas

En una copia de trabajo de Windows, instala los requisitos de desarrollo de la [guía anterior](VALIDACION-150.md). Usa PowerShell 7 en la raíz del proyecto.

```powershell
./scripts/validate80.ps1 -WithPlaynite
./build/Checks.exe --review-shell
./scripts/setup.ps1 -WithPlaynite -OnlineWidget -Compiler 'ISCC.exe'
./scripts/Package150.ps1 -Channel Trial
```

La comprobación de instalación y desinstalación se ejecuta únicamente en la máquina temporal de GitHub. Antes de firmar una entrega estable quedan las pruebas físicas en otros equipos, el canal de distribución del widget, la firma de editor y las revisiones indicadas en [Lanzamiento](LANZAMIENTO.md).
