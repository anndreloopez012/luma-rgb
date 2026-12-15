# Instalador de Luma Hub 12.2 RC

[Descargar el ZIP](https://github.com/anndreloopez012/luma-rgb/archive/refs/heads/dist/luma-12.2-playnite-1.15.2.zip) · [Primeros pasos](EMPIEZA-AQUI.txt) · [Créditos](TERCEROS.md) · [Guía de Playnite](../installer/Playnite.md)

**Contenido comprobado**. El archivo de distribución incluye un único ejecutable, Luma-Bundle-122.exe, de 12 960 878 bytes. Se descargó la [revisión publicada](https://github.com/anndreloopez012/luma-rgb/tree/277a60381631a0d5536cfb6f8ccca23aeb07872b) y se verificó su SHA-256 frente al binario local. También se comprobó que el [canal de actualizaciones](../updates/windows.json) reconoce 12.2 y conserva 12.1 para recuperación.

```text
F425B5717DDAA3ECFF84ED094CE6AFBF1911AE8C5C41504F7C5A37F6BCFB6BFF  Luma-Bundle-122.exe
```

## Pruebas realizadas

| Parte | Evidencia |
| --- | --- |
| [Asistente de Inno Setup](../tests/Wizard122.ps1) | El ensayo con las tareas reales de la compilación comprueba Completa, retorno sin perder cambios, Personalizada y selección explícita de controladores y Game Bar. |
| [Instalación limpia](https://github.com/anndreloopez012/luma-rgb/actions/runs/49428527467) | Windows Server 2022 temporal. Además de probar la compilación básica, se descargó el instalador publicado y se verificó su huella antes de instalarlo. Se probaron una selección móvil y otra con el puente, las partidas, el administrador de consolas y el paquete de Playnite. Se verificó que reparar y desinstalar conservan las preferencias o el destino de partidas correspondiente. |
| [Integración de Playnite](../tests/PlayniteAddons.ps1) | Los nueve paquetes reales se verificaron en destinos temporales, con comprobación de identidad y hashes, perfil sin inicializar, duplicados y archivos modificados. Otras nueve pruebas cubren el [reintento de instalación](../tests/FinishDeck122.ps1). |
| [Partidas](../tests/PrepareSaves122.ps1) | 60 comprobaciones aisladas. Se conserva la ubicación anterior y se preparan rutas para las consolas seleccionadas. |
| [Game Bar](../tests/Widget122.ps1) | 210 comprobaciones incluidas las dependencias en caché. Se comparó el resultado con la compilación de desarrollo, sin registrar el widget en otro equipo. |
| [Nintendo virtual](../tests/Nintendo122.ps1) | 134 comprobaciones aisladas. Se revisaron los archivos descargados y sus firmas. Las pruebas no ejecutaron instaladores USB ni modificaron controladores. |
| Windows y PWA | 826 pruebas de compilación, 446 mediciones de texto y validación de navegación, modos de mando, permisos, Deck, lectura de QR y uso sin conexión en Edge. |
| Descargas | Los 14 enlaces de motores de emulación y herramientas consultados respondieron. El instalador contrasta las huellas antes de usar los programas. Una respuesta HTTP no demuestra la instalación ni el funcionamiento en todo el hardware. |

## Límites de la candidata

Esta prueba no tiene firma de editor. Se requiere Internet para las dependencias externas. No se probó el recorrido interactivo completo con hardware de todas las marcas, los instaladores de terceros, licencias, cuentas reales ni la elevación de privilegios en una PC nueva.

La configuración se adapta al equipo. Un servidor de transmisión existente se conserva cuando es compatible. En un escritorio nuevo se ofrece Sunshine y en una PC de mano se busca Moonlight. El usuario elige qué compartir. La selección de emuladores no incluye contenido ni archivos privados. Las sesiones y la calibración de un equipo no se transfieren al siguiente. La RAM que requiera [PawnIO y OpenRGB elevado](https://openrgb.org/releases.html) sigue necesitando configuración de acceso al hardware. El asistente no copia tareas elevadas, contraseñas ni certificados de otra PC.

El widget de prueba requiere un equipo ya habilitado para desarrollo y las dependencias indicadas en el asistente. La entrega general de un widget firmado sigue pendiente. El APK Android es una prueba independiente. iPhone requiere firma y permisos de Apple. Consulta la [guía de encendido](../companions/wake/README.md) y los [resultados de 12.1](VALIDACION-121.md).
