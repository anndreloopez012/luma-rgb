# Luma RGB en Xbox Game Bar

Abre Game Bar con Windows + G o Casa. Elige **Luma RGB** y fíjalo si quieres dejarlo visible. El foco inicial cae en el modo actual. Usa la cruceta o las flechas y acepta con A o Intro.

- Las diez muestras eligen color y pasan a **Fijo**.
- **Pantalla** sigue la imagen. **Solo en juegos** utiliza la detección de Luma.
- La cabecera muestra el color de base, incluso si la pantalla está enviando otros tonos a los LED. Al reducir la altura por debajo de 139 unidades, el panel dedica el espacio a los botones.
- Si aparece **Abre Luma**, comprueba el icono en la bandeja y repite el cambio. El widget conserva el último estado guardado hasta que intenta comunicarse.

El widget se registra por separado. La identidad del paquete se conserva para que Luma reconozca su carpeta de intercambio. Consulta [Desarrollo](DESARROLLO.md) para ver las dependencias.

## Pruebas antes del registro

Desde la raíz del repositorio, con Windows x64, ejecuta lo siguiente.

```powershell
.\scripts\widget.ps1
.\scripts\review-widget.ps1
```

La segunda orden carga la misma vista UWP en un host XAML de escritorio y la conecta a archivos temporales. Activa por automatización los 13 botones, compara sus órdenes, simula la confirmación y comprueba seis tamaños, datos inválidos, recuperación y tiempo de espera. Revisa las capturas en `build/widget-*.png`. Este ensayo no necesita modificar la instalación ni los LED.

Tras registrar el paquete, comprueba la apertura en Game Bar y la navegación con tu mando. La respuesta física depende del perfil del mando y de los dispositivos conectados.
