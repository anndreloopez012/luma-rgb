# Luma 16.0 · Prueba nativa 184

[Pruebas de Windows](https://github.com/anndreloopez012/luma-rgb/actions/workflows/native-lab.yml) · [Medición visual](README.md#validación) · [Recuperar la biblioteca](VALIDACION-182.md#copia-privada-y-verificación) · [Compilar el paquete](VALIDACION-181.md#compilación-y-reproducción)

**Candidato de laboratorio para Windows x64, sin firma de editor.** El ensayo se ejecuta en una máquina desechable o sobre copias privadas. El canal público continúa con la versión anterior.

## Audio al jugar

| Objetivo | Casa → Audio | Audio completo → Salidas |
| --- | --- | --- |
| Usar una salida | Selecciona el dispositivo con **A** | **Solo aquí** |
| Usar todas | **Todas las salidas** | **Todas las físicas** |
| Quitar distorsión por exceso de volumen | Marca esa salida y baja con **←** en pasos del 2 % | Baja su deslizador. Usa **Probar** para identificarla |
| Silenciar una salida sin perder su nivel | Pulsa **Y** | **Silenciar** y **Activar** |
| Elegir un subconjunto | Abre **Audio completo** | **Añadir** o **Quitar** y **Guardar y usar** |
| Repetir una mezcla | Selecciona un perfil en **Perfiles** | Activa **Recordar niveles** y guarda el perfil |

Los controles de volumen y silencio se aplican inmediatamente a la salida de Windows, incluidas las demás aplicaciones que la usan. Los volúmenes se guardan en un perfil solo si se solicita. Elegir manualmente un perfil puede subirlos o bajarlos. Una regla automática solo puede reducirlos. Si no se puede leer el volumen de una salida, aparece **Fijo**.

**Probar** envía un pulso breve a bajo nivel. Si la salida principal ya se está duplicando, **Probar grupo** indica que la señal también irá a las secundarias activas. Una salida silenciada o a cero conserva su estado. La detección de salidas físicas usa los nombres de Windows y puede incluir un dispositivo virtual desconocido. Las aplicaciones con una ruta propia pueden quedar fuera de la mezcla.

## Biblioteca y logros

Desde **Descargas → Recuperar biblioteca → Recuperar fichas de Luma**, revisa el resumen antes de aceptar. Luma consulta el índice anterior de esta cuenta de Windows y completa las fichas que falten con una exportación local. **Comparar biblioteca** permite identificar los productos que aún dependen de esa copia. Se conserva la actividad local adicional. La operación evita sobrescribir importaciones existentes. Una ficha recuperada no acredita la propiedad del juego.

El conversor admite `-ClientAwards` al preparar un respaldo con `Rescue182.ps1 -Action Save` o al ensayar la migración. Usa listas completas de Steam y GOG disponibles localmente, comprueba la cuenta y el producto y rechaza totales contradictorios. Los registros nuevos se vinculan a la cuenta de la tienda. Al cambiar de usuario no se muestran los logros de la cuenta anterior. No copia sesiones de las tiendas. Las fichas y sus imágenes quedan en la copia privada del usuario de Windows. Mantén aparte las partidas guardadas.

## Cierre desde el mando

Con una partida en curso, **Casa → LB → X** abre la confirmación en **Cancelar**. Baja a **Finalizar ahora**, suelta la cruceta y confirma con **A** en el mismo mando. El cierre forzado puede perder progreso. Si se pierde el foco, cambia la sesión o se desconecta el mando, el panel descarta la decisión pendiente. La cancelación simultánea tiene prioridad.

## Reproducir las pruebas

Con las dependencias de escritorio preparadas, desde la raíz del proyecto, en PowerShell para Windows x64, ejecuta las pruebas sin reproducción de audio.

```powershell
./integrations/native/build.ps1 -Integrated -Validate
./tests/native/Catalog184.ps1
./tests/native/AudioMix183.ps1
./tests/native/AudioPath184.ps1
```

Para ensayar la recuperación de datos locales autorizados, añade estas pruebas en el laboratorio privado. La segunda requiere la ruta de la caché verificada de imágenes locales.

```powershell
./tests/native/Catalog184.ps1 -LocalSnapshot
./tests/native/Catalog181.ps1 -LocalSnapshot -ClientAwards -PosterCache $cachePrivada -RequireAllCovers
```

Para comprobar dos salidas físicas, pausa cualquier audio y elige una secundaria por su nombre exacto de Windows. La prueba duplica temporalmente la mezcla principal, incluidos los sonidos de otras aplicaciones. Mide la señal digital en ambas salidas, la atenuación, la retirada de la secundaria y la conservación de niveles, silencio y roles de Windows. La medición no determina la distorsión acústica.

```powershell
./tests/native/AudioPath184.ps1 -PlayProbe -Secondary $nombreExactoDeLaSalida
```

## Criterios que siguen abiertos

| Área | Evidencia del laboratorio | Validación pendiente |
| --- | --- | --- |
| Diseño | Las 23 zonas de referencia quedaron alineadas. Persisten diferencias de píxeles | Comparar las pantallas secundarias, animaciones, escalas y superposiciones |
| Juego y sonido | Dos juegos de PC reales en escritorio aislado, medición de dos dispositivos y pruebas de mandos simulados | Dos mandos activos a la vez en este candidato, cierre desde el mando y escucha física |
| Biblioteca y comunidad | Recuperación en dos procesos, integridad del respaldo, contactos y consultas públicas | Compras sin copias previas, invitaciones y cambios de presencia con cuentas reales |
| Red y tiendas | Hub por HTTPS en navegador, recuperación de conexión, cliente de streaming simulado y transferencia local interrumpida | Teléfono y portátil vinculados, vídeo y mandos en red y descarga completa por proveedor |
| Distribución | Instalación y retirada en Windows desechable, actualización sobre copias | Arranque y módulos en destino, validación de publicación y firma |

Los datos de biblioteca, capturas privadas, archivos de juegos, partidas y copias locales quedan fuera del repositorio.
