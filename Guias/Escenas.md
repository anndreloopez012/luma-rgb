# Galería de escenas

En Luma para Windows, abre **Apariencia → Galería de escenas**. Puedes recorrer las doce escenas de la colección o importar la de otra persona. La tira animada representa la iluminación global. Las imágenes y los efectos de la vista previa se calculan localmente. Mientras exploras, Luma conserva tus ajustes y el estado de tus luces.

## Probar y aplicar

1. Selecciona una tarjeta. El panel de la derecha muestra el color principal, la paleta, el efecto y el brillo.
2. Elige qué quieres cambiar. **Interfaz** conserva la iluminación. **Luces** conserva la paleta de la aplicación. **Todo** aplica ambos. Si instalaste Luma sin el módulo de iluminación, sigue disponible **Interfaz**.
3. Pulsa **Aplicar**. Si prefieres volver a los valores anteriores, pulsa **Deshacer** antes de abandonar la galería. Si otra pantalla cambió alguno de esos ajustes, Luma protege los cambios recientes.
4. Usa **Capturar actual** para preparar una copia de tu configuración. Edita el nombre de la escena y pulsa **Guardar copia** para añadirla a **Guardadas**.

La paleta se comparte con las interfaces compatibles de Luma, Game Bar, móvil y Playnite por los mecanismos habituales de sincronización. La selección de símbolos del mando se conserva.

Con un mando conectado al puente de Luma usa la cruceta para recorrer los controles, A para seleccionar, B para volver y LB o RB para pasar de página. Puedes conservar el nombre sugerido de la escena. Los diálogos del sistema para elegir archivos pueden requerir teclado o ratón.

## Qué ocurre con las luces

La galería solo cambia el color principal, el brillo, el efecto, su velocidad y el modo de iluminación. Las luces que estaban apagadas continúan apagadas. Los ajustes por zona, los perfiles de juego, los automatismos y el modo noche siguen teniendo prioridad donde corresponda.

* **Pantalla** sincroniza las luces con la imagen del monitor al aplicar el modo y tener las luces encendidas. La vista previa usa colores de ejemplo.
* **En juego · pantalla** activa la sincronización al jugar. Fuera de una partida se utiliza el efecto base.
* **Audio** sigue el nivel de la salida de sonido. La vista previa usa un pulso simulado.
* La vista previa respeta la preferencia de movimiento reducido de Luma y los ajustes de animación y alto contraste de Windows.

## Guardar y compartir

**Exportar** crea un archivo nuevo con extensión `.lumascene`. Usa un nombre de archivo libre en una carpeta local de tu PC o de una memoria USB. Para evitar reemplazar datos, Luma rechaza archivos existentes, carpetas de red y rutas con puntos de reanálisis. Si tu carpeta sincronizada no admite la operación, utiliza una carpeta local normal.

**Importar** abre una vista previa. Después puedes guardarla, aplicarla o elegir otra escena. **Quitar** pide una segunda pulsación y elimina únicamente la copia guardada en esta PC. La galería admite 36 escenas personales y las guarda en `%LOCALAPPDATA%\LumaPC\Galeria152`. El nombre visible de la escena es independiente del nombre del archivo local.

El formato se limita a 512 bytes de texto UTF-8 sin BOM. Admite finales de línea LF o CRLF, en el orden del ejemplo, con un salto final.

```text
LUMA-SCENE/1
name=Aurora polar
ui=palette:aurora
rgb=5AF5D3
level=65
fx=3
speed=70
mode=0
```

| Campo | Valores admitidos |
| --- | --- |
| `name` | 1 a 24 letras latinas del alfabeto español o dígitos. Permite espacios interiores, guion y guion bajo después de la primera letra o cifra. |
| `ui` | `palette:` seguido de aurora, ocean, ember, orchid, forest o solar, o `custom:RRGGBB:RRGGBB`. La interfaz ajusta el contraste de los colores personalizados. |
| `rgb` | Seis cifras hexadecimales del color de luz principal. |
| `level` | Brillo de 1 a 100. |
| `fx` | 0 fijo, 1 arcoíris, 2 respiración, 3 onda, 4 fuego o 5 audio. |
| `speed` | Velocidad de 25 a 300 en porcentaje. |
| `mode` | 0 efecto base, 1 pantalla o 2 solo en juegos. |

El lector rechaza campos desconocidos o repetidos y números fuera de rango. Las escenas carecen de acciones ejecutables, rutas a programas, identificadores de dispositivos, perfiles de juegos, credenciales o enlaces de descarga.

## Verificación

`tests/Gallery152.cs` comprueba conservación de paletas, rechazo de entradas malformadas, intercambio de archivos, lectura de escenas guardadas, selección independiente de luz e interfaz y protección de cambios recientes. El ejecutable de revisión `GalleryReview152`, compilado con las dependencias de las pruebas del escritorio, también acepta una carpeta de salida para evaluar las pantallas con entradas simuladas. Estas pruebas usan almacenamiento temporal y no modifican las luces del equipo.
