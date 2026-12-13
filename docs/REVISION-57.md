# Luma 5.7 · Deck, navegación e instalación

La revisión 5.7.1 de Windows declara la escala de pantalla antes de iniciar la interfaz para que títulos, botones y listas usen las mismas medidas. El Hub del teléfono y Xbox Game Bar conservan la versión 5.7.

## Una sola ventana en Windows

En la barra superior entra en **Periféricos**. Para volver, pulsa **Volver** o Esc. El icono de la bandeja permite reabrir la ventana. Los editores de iluminación, el estudio 3D, Deck, el panel rápido, el acceso móvil, los permisos, las secuencias y el selector con búsqueda comparten la misma ventana. Los cuadros del sistema, como los de archivos, color, seguridad o confirmación siguen siendo independientes.

## Crear una tecla con datos en vivo

1. En PC, entra en **Deck**, selecciona el teléfono y una casilla. Pulsa **Widgets**. En el teléfono abre **Deck → Editar**, pulsa la casilla y elige **Ver widgets**.
2. Elige la información que quieres ver. Cada tarjeta muestra una vista previa. **Sin señal** indica que la fuente todavía no ofrece datos. **Sin acceso** indica que falta un permiso del teléfono.
3. Revisa **Al pulsar**. Por ejemplo, puedes ver la temperatura de la GPU y abrir Estadísticas. El widget y la acción se guardan de forma independiente. Si reemplazas el icono de una casilla, se conserva la acción existente.
4. En Windows pulsa **Asignar → Guardar en el móvil**. En el Hub pulsa **Aplicar al Deck → Guardar**. Las casillas existentes mantienen sus acciones, perfiles, carpetas y secuencias.
5. Para volver al diseño anterior elige **Icono de la acción**. Los favoritos tienen su propia pestaña en el editor de PC.

| Grupo | Lecturas |
| --- | --- |
| Rendimiento | CPU, GPU, RAM y VRAM |
| Partida | FPS, 1 % low, tiempo de sesión y reloj local |
| Sensores | Temperatura de GPU y CPU, ventilador de GPU, potencia de GPU, bomba y ventilador en RPM |
| Red | Descarga, subida y progreso de Steam |
| Iluminación | Brillo, modo, color base y número de LED |

Los gráficos de tendencia conservan hasta 18 muestras en memoria. La escala de cada minigráfica se adapta a su serie. Los porcentajes y los medidores de memoria usan su capacidad como referencia. FPS y algunos sensores requieren una fuente compatible. El reloj usa la hora local de cada pantalla. Los datos de iluminación y estadísticas están sujetos a sus respectivos permisos en el móvil.

## Instalar

Ejecuta `Luma-Setup-571.exe` en Windows x64. Abre el Hub desde la ruta `/actualizar` del dispositivo vinculado. No borres el almacenamiento del sitio para actualizar. En una cuadrícula densa puedes deslizar el área de teclas lateralmente.

El instalador incluye la integración de **Luma RGB** para Xbox Game Bar. El registro es por usuario. Requiere Windows 10 2004 o posterior, Xbox Game Bar y VCLibs 140 x64. Se incluye la dependencia UWP Microsoft.NET.CoreRuntime.2.2 y se verifica su firma antes de instalarla si falta. El panel RGB de Game Bar mantiene sus diez colores y tres modos. El catálogo de datos pertenece a Luma Deck.

El resultado del registro queda en `%LOCALAPPDATA%\LumaPC\GameBar\5.7\estado.txt`. Si Windows bloquea el registro, las demás funciones de Luma permanecen disponibles. La integración no modifica las políticas del equipo ni la confianza de certificados.

## Compilar y publicar

- Ejecuta `scripts\setup.ps1` con el compilador de Inno Setup. La compilación predeterminada incluye el widget de desarrollo para máquinas que ya permiten registrar aplicaciones de desarrollo.
- Para distribuir fuera del entorno de desarrollo, prepara un MSIX x64 firmado por un editor de confianza o distribúyelo por Microsoft Store. Para incluir el MSIX en el instalador, pasa `-WidgetMsix` con la ruta del paquete firmado a `scripts\setup.ps1`. Conserva el nombre Luma.RGB.Widget, la versión 5.7.0.0, Panel y la extensión LumaRGB. El publicador debe coincidir con el certificado. Verifica también la firma del instalador final antes de distribuir.
- Las dos variantes requieren pruebas independientes en una instalación limpia. No distribuyas las claves privadas. La ruta de desarrollo no sustituye la firma para distribución pública.

## Pruebas

`scripts\build.ps1 -Test -Widget` valida el formato de las teclas, las 21 lecturas y el rechazo de identificadores no admitidos. `scripts\review-widget.ps1` ejecuta la [prueba aislada de Game Bar](WIDGET-56.md). La prueba de navegación abre la ventana fuera del área visible con un teléfono de ejemplo y verifica la reapertura, el catálogo y la persistencia. Ejecútala desde la raíz del proyecto con el mismo manifiesto de escala que usa Luma.

```powershell
.\build\Checks.exe --review-shell
```

Las pruebas con un navegador local y datos de ejemplo no cubren la configuración de hardware de terceros, todos los teléfonos físicos o la distribución con un certificado público.
