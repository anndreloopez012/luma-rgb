# Arquitectura de Luma

## Flujo de iluminación

1. La clase Luz en `src/Desktop/Luma.cs` dibuja el panel, administra la bandeja y conserva preferencias en `HKCU\Software\LumaPC`.
2. Worker consulta la ventana activa. Game combina rutas de bibliotecas, nombres conocidos y filtros para lanzadores. Playing incorpora las excepciones del usuario. Xbox a pantalla completa cuenta como juego, incluidos sus menús.
3. ScreenColor reduce la captura a 48 × 27 píxeles. Extract agrupa tonos en doce sectores y un grupo neutro. Da más peso a colores saturados y omite píxeles casi negros. Si no hay muestra útil devuelve negro.
4. Mix combina un 60 % del valor anterior con un 40 % del nuevo. La espera entre ciclos es de 80 ms en sincronización y 430 ms en reposo, más el tiempo de procesamiento.
5. Shade resuelve el estado de cada zona. Identificar la ilumina temporalmente en blanco. El apagado y los colores fijos tienen prioridad sobre la sincronización. El brillo individual se multiplica por el general.
6. Motor usa el protocolo TCP de OpenRGB, activa Direct y envía solo cambios. La instancia de RAM mantiene una conexión separada.

## Mapa de referencia

| Controlador | Zonas | LED |
| --- | --- | --- |
| MSI GeForce RTX 4070 Gaming X Trio | Gráfica | 1 |
| NZXT Kraken X3 Series | Tres tramos de 8, aro de 8 y logotipo | 33 |
| NZXT Smart Device V2 | Dos tramos de 10 y 6 | 16 |
| Corsair DDR4 | Módulos 0x5A y 0x5B | 20 |
| TEAMGROUP con ENE DRAM | Módulos 0x70 y 0x71 | 16 |

Las direcciones son del bus local. No indican el orden físico de las ranuras. Los tramos de ventiladores dependen del cableado. Para adaptar otro equipo, revisa Motor.names, Motor.Open, Zone, group y defaults antes de activar las luces. La ilustración del chasis es orientativa.

## Comunicación con Game Bar

`src/Widget/LumaPanel.cs` crea un panel XAML por activación. El widget y la app leen y escriben en LocalState del paquete. No se intercambian imágenes.

| Archivo | Responsable | Contenido |
| --- | --- | --- |
| state.txt | Escritorio | Color RGB decimal y modo |
| click.txt | Widget | Ticks UTC, color decimal, modo y operación C o M |
| widget.txt | Widget | Estado local de activación o error |

Los modos 0, 1 y 2 corresponden a Fijo, Pantalla y Solo en juegos. Quick consulta el último cambio cada 350 ms. Una orden de color selecciona Fijo. Los cambios muy seguidos pueden sustituirse entre sí. No existe cola de mensajes.

## Privacidad y alcance

El muestreo de pantalla se procesa en memoria. El panel conserva rutas de juegos añadidos por el usuario en el registro. Evita compartir exportaciones personales, registros, capturas de escritorio o configuraciones de OpenRGB. Los servidores deben escuchar exclusivamente en la interfaz de bucle local. El código controla iluminación y no ajusta refrigeración, voltajes o frecuencias.
