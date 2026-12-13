# Arquitectura de Luma

## Flujo de iluminación

1. La clase Luz en `src/Desktop/Luma.cs` dibuja el panel, administra la bandeja y conserva preferencias en `HKCU\Software\LumaPC`.
2. Worker consulta la ventana activa. Game combina rutas de bibliotecas, nombres conocidos y filtros para lanzadores. Playing incorpora las excepciones del usuario. Xbox a pantalla completa cuenta como juego, incluidos sus menús.
3. ScreenColor reduce la captura a 48 × 27 píxeles. Extract agrupa tonos en doce sectores y un grupo neutro. Da más peso a colores saturados y omite píxeles casi negros. Si no hay muestra útil devuelve negro.
4. Mix combina un 60 % del valor anterior con un 40 % del nuevo. La espera entre ciclos es de 80 ms en sincronización y 430 ms en reposo, más el tiempo de procesamiento.
5. Shade resuelve el estado de cada zona. Identificar la ilumina temporalmente en blanco. El apagado y los colores fijos tienen prioridad sobre la sincronización. El brillo individual se multiplica por el general.
6. Motor usa el protocolo TCP de OpenRGB, activa Direct y envía solo cambios. La instancia de RAM mantiene una conexión separada.

## Componentes 2.0

- Studio.cs conserva escenas por ruta de ejecutable en ProfilesV2. Cada escena guarda el color base, el brillo, la velocidad, el efecto, la distribución espacial y las excepciones de grupos y zonas. El hilo de iluminación consulta una instantánea sin reescribir el escritorio al cambiar de ventana.
- ScreenFeed.cs usa Desktop Duplication de DXGI. Direct3D 11 genera niveles reducidos en la GPU. Solo se leen los píxeles de un nivel pequeño, que se remuestrea a 48 × 27. Ante un error se libera la sesión y se reintenta tras 12 segundos con GDI como alternativa. No se conserva la captura en disco.
- OutputLevel consulta el pico de la salida multimedia mediante NAudio y suaviza el descenso. El efecto sigue la amplitud agregada y no distingue instrumentos ni aplicaciones. No se leen muestras del micrófono. La salida predeterminada se vuelve a consultar cada cinco segundos.
- Hardware.cs enlaza accesorios de modo Direct al color final de la gráfica por decisión del usuario. Los vínculos se identifican por puerto, nombre, cantidad de LED y orden entre dispositivos del mismo nombre. Revisa los vínculos si reordenas dispositivos iguales.
- Chassis.cs construye mallas 3D en WPF, con cámara orbital, selección por intersección del puntero y materiales emisivos. La representación usa el mapa de referencia. El widget conserva la interfaz de tres modos.
- Los efectos esperan 65 ms por ciclo. El efecto de fuego y los demás patrones son visuales y no consultan temperaturas.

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

El muestreo de pantalla se procesa en memoria. El panel conserva rutas de juegos añadidos por el usuario en el registro. Evita compartir exportaciones personales, registros, capturas de escritorio o configuraciones de OpenRGB. Los servidores de OpenRGB deben escuchar exclusivamente en la interfaz de bucle local. El código controla iluminación y no ajusta refrigeración, voltajes o frecuencias.

## Luma Hub

HubDesktop gestiona la bandeja, el QR, los permisos y las órdenes admitidas. HubServer atiende HTTPS con TLS 1.2 en una IPv4 privada /24 seleccionada. Solo sirve recursos integrados y acepta órdenes POST del mismo origen con cabecera de aplicación. La interfaz móvil consulta el estado mientras está visible.

HubIdentity guarda la clave del servidor protegida con DPAPI para el usuario actual. El directorio Hub de LumaPC contiene el certificado público y los identificadores de sesión derivados con SHA-256. El QR transporta un secreto efímero en el fragmento de la URL. La sesión usa una cookie Secure, HttpOnly y SameSite Strict. Solo se habilitan los controles tras la aprobación local.

## Hub 4.0

HubServer asigna a cada ruta avanzada uno de ocho permisos. Las órdenes se procesan fuera del bloqueo de sesiones. RemoteSuite despacha operaciones y diálogos en Windows. Library construye el catálogo local y accede a las sesiones de audio. Metrics toma muestras en segundo plano. Automations procesa reglas y telemetría. DisplayHub restringe la selección a modos enumerados por el controlador. HubPanel presenta el panel de bandeja y suite.js contiene la interfaz adaptable.

Las transferencias entrantes se limitan a 16 MiB por solicitud. Los archivos de la biblioteca privada, las sesiones y la telemetría viven fuera del repositorio. Los permisos de control remoto otorgan capacidad de interacción con el escritorio. Usa la sesión solo en una red de confianza y con teléfonos propios.

## Distribución por dispositivo

DeckStore valida el modelo de cada teléfono. DeckEditor y la interfaz móvil trabajan en copias y envían la revisión de origen. La escritura solo se realiza si coincide con la vigente. La ruta POST /layout sin cuerpo devuelve el modelo vinculado a la cookie. Un cuerpo JSON permite guardar cambios y no debe exceder 64 KiB. El servidor comunica el número de revisión en /state y conserva las comprobaciones de permisos para cada acción.
