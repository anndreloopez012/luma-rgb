# Luma · Biblioteca clásica nativa

**Rama de investigación.** Esta versión usa el motor de catálogo y lanzamiento de Luma, con la composición WPF de la biblioteca clásica. Sigue pendiente la aceptación completa de [los recorridos de uso](PARIDAD.md). El instalador y el inicio de sesión quedan fuera de esta prueba.

## Qué se conserva

- La cabecera, la identidad del juego, la fila de categorías y las diez carátulas con «Ver todos» proceden de las plantillas de Luma. La cuadrícula muestra 24 títulos por página. Volver desde una ficha mantiene la selección, incluso tras cambiar de título en la ficha.
- Se pueden consultar ficha, logros, guías, amigos, tienda y música. Los datos disponibles dependen de cada proveedor, las sesiones y los archivos locales. Los enlaces web se abren con el navegador configurado en Windows.
- La presentación del lanzamiento usa la imagen, la portada y el logotipo disponibles. Descartar la presentación no finaliza un proceso. Luma comprueba el proceso antes de acreditar una sesión de juego.
- La prueba ofrece ocho perfiles locales, con avatar, historial y favoritos separados. Los perfiles son independientes de los cuatro canales XInput. Los accesos de inicio, búsqueda y ajustes siguen disponibles con el ratón.
- Los fondos admiten rotación o selección manual. Se puede dar prioridad al paisaje o al fondo del juego. Las preferencias de la prueba se guardan bajo `build/classic/Preview`.

## Controles

| Contexto | Mando | Teclado |
| --- | --- | --- |
| Cambiar de colección o página | LB y RB | Re Pág y Av Pág |
| Recorrer portadas | Izquierda y derecha | Flechas |
| Ficha, confirmar o abrir la cuadrícula | A | Intro |
| Jugar o revisar instalación | X | X |
| Favorito en el carril | ↑ en la cruceta | ↑ o F8 |
| Buscar | Y | Y |
| Volver o abrir menú desde el carril | B | Esc |
| Opciones del juego | Start | Inicio |
| Colecciones y filtros | Pulsar LS o RS | Tab o F6 |
| Logros, amigos, tienda y música | RS ↑ ↓ → ← | F7, F9, F10, F11 |
| Ajustes de la biblioteca | Acceso en cabecera | F12 |

El botón de dispositivos de Ajustes rápidos puede avisar a un Luma Hub en ejecución cuando se elige expresamente. La ruta global de Home y la superposición durante una partida dependen del puente de mandos y requieren validación aparte.

## Compilar sin instalar

En Windows x64 con .NET Framework 4.8, Node.js y PowerShell, prepara las dependencias de escritorio del proyecto. El script presupone que `build` contiene SharpDX, SharpDX.DXGI, SharpDX.Direct3D11, NAudio y QRCoder. Desde la raíz del repositorio, ejecuta lo siguiente.

```powershell
pwsh -NoProfile -File .\integrations\native\build.ps1 -Validate
```

El resultado es `build/classic/Luma.Native.exe`. Ejecutarlo sin argumentos imprime la ayuda. La prueba sintetiza entradas, dibuja en memoria y escribe las evidencias en la carpeta de compilación. No necesita cuentas ni clientes abiertos. Los generadores leen los [recursos de Luma Deck](../playnite/) versionados y los integran en el binario. El programa comprueba que no referencia ni carga ensamblados de Playnite durante las pruebas.

### Modos opcionales

| Argumento | Efecto |
| --- | --- |
| `--check` | Prueba con datos ficticios y control de efectos externos. |
| `--import-art` | Importación voluntaria de la exportación local de Luma y carátulas disponibles en la biblioteca anterior. Copia hasta 1 GiB por ejecución. Se omiten identificadores ambiguos y rutas ajenas a la biblioteca. |
| `--import-players` | Convierte perfiles de la exportación local en archivos de prueba. Rechaza sobrescribir perfiles ya existentes. |
| `--compare captura.png` | Lee el catálogo nativo local y compara una escena específica de Steam con una referencia privada de 1920 × 1080 o recortada hasta cuatro píxeles. Se requiere que el título de referencia esté en la primera fila. |
| `--preview` | Abre la interfaz interactiva. Las acciones de juego o instalación, los servicios externos y los perfiles de energía pueden tener efectos reales al usarlos. |

La importación es un paso independiente. La visualización posterior usa el catálogo nativo y la copia de arte. Las fichas importadas no proporcionan comandos ejecutables. Clientes, licencias y cuentas siguen a cargo de cada tienda. Datos de usuario, capturas, juegos, partidas, grabaciones y carátulas permanecen fuera de Git. No compartas la carpeta de compilación.

## Validación

En el equipo de desarrollo se completaron 71 verificaciones del controlador de la interfaz con datos sintéticos y 199 en el recorrido de catálogo. Los recuentos del catálogo varían con el número de juegos. También se comprobaron las fichas y escenarios de tienda con datos de prueba. El recorrido por páginas comprueba las identidades y el orden de los elementos. La carga visual de las 24 carátulas se comprobó en la primera página de la colección de referencia.

Para repetir la comparación en el equipo con la referencia local, usa `build.ps1 -Validate -Reference <archivo.png>`. El comparador fija la hora y la escena para reducir variaciones. Dibuja los elementos desde el catálogo y los recursos de la aplicación. La imagen suministrada solo interviene al medir el resultado. Se compara el rectángulo común, sin escalar ni enmascarar. El informe indica el error absoluto medio por canal RGB, de 0 a 255, y cuántos píxeles coinciden en los tres canales. La ejecución satisfactoria del comparador no certifica igualdad visual.

| Zona | Error medio en la captura de referencia |
| --- | ---: |
| Cabecera | 1,040 |
| Identidad | 0,966 |
| Fondo | 0,277 |
| Acciones | 1,476 |
| Categorías | 0,111 |
| Carril | 1,358 |
| Pie | 4,145 |
| **Conjunto** | **0,950** |

### Pendiente antes de sustituir la clásica

1. Igualar las diferencias restantes y contrastar las pantallas secundarias, animación, accesibilidad, escalado y extremos de resolución con la versión vigente.
2. Verificar con mandos reales el cambio de foco, entradas simultáneas, superposiciones, cierre y retorno en juegos, emuladores y streaming. Probar las rutas móviles y periféricos con un Hub de ensayo.
3. Completar las diferencias de sincronización de cuentas, progreso, invitaciones, presencia, navegador integrado, descargas y reproducción multimedia. Probar servicios en vivo y casos sin conexión.
4. Verificar en un sistema limpio sin Playnite la detección inicial, la actualización del catálogo y la recuperación ante errores. Solo después estudiar su integración en el instalador y el arranque.
