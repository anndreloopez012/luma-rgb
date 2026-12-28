# Luma 16.0 · Prueba nativa 183

[Laboratorio en Windows](https://github.com/anndreloopez012/luma-rgb/actions/workflows/native-lab.yml) · [Comparación gráfica](README.md#validación) · [Recuperar la biblioteca](VALIDACION-182.md#copia-privada-y-verificación) · [Preparar el paquete](VALIDACION-181.md#compilación-y-reproducción)

**Versión de ensayo para Windows x64 sin firma de editor.** El instalador de esta rama se prueba en una máquina desechable. La actualización de equipos existentes se ensaya sobre copias. El canal público continúa en su versión anterior.

## Audio al jugar

| Quiero… | En el mando, desde Casa → Audio | En Audio completo → Salidas |
| --- | --- | --- |
| Escuchar en un solo dispositivo | Selecciona el dispositivo y pulsa **A** | Pulsa **Solo aquí** |
| Usar todos los altavoces | Elige **Todas las salidas** | Pulsa **Todas las físicas** |
| Bajar un altavoz que distorsiona | Resalta su fila y pulsa **←** o **→** en pasos del 2 % | Arrastra su nivel o usa las flechas. Mayús cambia el paso al 5 % |
| Silenciar sin perder el nivel | Pulsa **Y** sobre la salida | Pulsa **Silenciar** y después **Activar** para volver |
| Oír el juego en varias salidas concretas | Abre **Audio completo** | Usa **Añadir** o **Quitar**, nombra la mezcla y pulsa **Guardar y usar** |
| Recuperar una mezcla con sus volúmenes | Abre **Perfiles** y selecciona el perfil guardado | Activa **Recordar niveles**, ajusta los volúmenes y pulsa **Guardar y usar** |

Los controles de volumen y silencio afectan inmediatamente al dispositivo de reproducción de Windows, incluidas otras aplicaciones que lo utilicen. Los niveles quedan excluidos del perfil salvo que se active la opción. Al elegir un perfil manualmente pueden subir o bajar. Una regla automática puede bajarlos y la reconexión de un dispositivo conserva el volumen que tenga. El silencio se controla aparte. Si el dispositivo no admite lectura del volumen, aparece **Fijo**.

**Todas** reúne las salidas identificadas como físicas mediante su nombre en Windows. Los dispositivos virtuales de nombre desconocido pueden requerir selección manual. La combinación de salidas utiliza la mezcla de la principal. Las aplicaciones con una salida propia pueden quedar fuera. Comprueba primero el nivel de los altavoces antes de compartir sonido. Durante la edición de un perfil, los cambios de la combinación se aplican al guardarlo. [Cómo funciona la duplicación](../../docs/AUDIO-MIRROR-113.md).

## Biblioteca y partidas

En **Descargas → Recuperar biblioteca → Comparar biblioteca** se contrastan las fichas de tiendas con el índice recuperado. Luma verifica la identidad por producto y conserva por separado las utilidades históricas. No da por adquirido un producto por haber visto su ficha en una tienda. Si falta una imagen en el origen, el conversor consulta las cachés locales de Steam, Epic o GOG y la ruta canónica del módulo de emulación por identificador. Las imágenes disponibles se guardan en la copia privada. Para Xbox se admite una caché local verificada.

La copia de biblioteca está ligada al usuario de Windows que la creó. No contiene juegos, partidas, credenciales o licencias. Las listas de logros se importan únicamente cuando son válidas y concuerdan con sus totales. Conserva los archivos anteriores mientras queden diferencias. Para exigir la decodificación de cada carátula directamente desde el archivo de prueba, ejecuta este comando.

```powershell
./tests/native/Catalog181.ps1 -LocalSnapshot -PosterCache $cachePrivada -RequireAllCovers
```

En una partida, **Casa → LB → X** abre la confirmación. La opción inicial es **Cancelar**. Para finalizar a la fuerza, baja a **Finalizar ahora**, suelta la cruceta y confirma con **A** en el mismo mando. Se puede perder progreso sin guardar. Si otro mando cancela al mismo tiempo, prevalece la cancelación. Una reconexión requiere volver a confirmar la selección.

El seguimiento de instalaciones conserva por jugador las solicitudes iniciadas en Xbox, GOG y Epic, incluso si tarda en aparecer la ficha. Tras los primeros minutos se comprueba el estado cada minuto durante un máximo de seis horas. Al abrir Luma de nuevo, observar una solicitud no repite la orden de instalación. El cliente original conserva el control de la descarga. La prueba de Moonlight distingue una vinculación pendiente de una caída de red y conserva la última lista disponible.

## Qué se ha verificado

| Área | En el laboratorio | Antes de sustituir la instalación actual |
| --- | --- | --- |
| Diseño | Siete tamaños de ventana e indicador de batería con estados simulados. La comparación registra diferencias en el fotograma de referencia | Contrastar las pantallas restantes, transiciones y escalas con la versión de uso diario |
| Juego, audio y mandos | Dos juegos de PC reales en un escritorio separado. Selección, cierre y regreso. Dispositivos simulados para el mezclador y pruebas de lectura en Windows | Verificar dos mandos físicos activos al mismo tiempo y escuchar la mezcla en equipos distintos |
| Catálogo y comunidad | Recuperación en frío y tras reiniciar, validación de archivos, cuentas locales, consultas públicas y guías | Verificar las compras sin instalar que faltan en la detección independiente, invitaciones y logros de las cuentas vinculadas |
| Red e instalaciones | Hub en Edge con HTTPS, permisos y reconexión. Moonlight en entorno de prueba. Seguimiento de descargas y recuperación simulada | Probar teléfono y portátil vinculados, y la descarga real completa por tienda |
| Distribución | Instalación, inicio y retirada en Windows desechable. Dos ciclos de cambio y reversión sobre una copia del equipo | Confirmar el arranque y los módulos en el equipo de destino y preparar la firma de publicación |

El informe privado con los datos del equipo, las capturas de la biblioteca y el respaldo permanecen fuera del repositorio.
