# Luma 15.0 RC · Preparar y verificar la entrega

La edición de prueba se compila para Windows x64. La rama pública de descarga y el canal de actualización se mantienen independientes. No se promueve una candidata sin firma mediante actualización automática.

## 14.0 · Recuperar

En Inicio de Windows, busca **Luma · Modo seguro**. Esta ventana no arranca servicios, macros ni luces. Puedes revisar el diagnóstico del inicio o preparar una copia. Para restaurar, sal de Playnite y de la aplicación de bandeja. La recuperación conserva en la cuenta los originales dañados para los que existe un sustituto válido. Las copias antiguas conservan las preferencias nuevas. El panel de recuperación no desinstala complementos.

El lanzador de la sesión comprueba si el proceso que acaba de iniciar sufrió una excepción grave durante la primera ventana de observación. Con una partida en curso o ante un cierre normal no reintenta. El [modo seguro de Playnite](https://api.playnite.link/docs/manual/cmdlineArguments.html) permite abrir una sesión con tema predeterminado y extensiones integradas. El reintento es único. No recupera un bloqueo sin salida del proceso.

El panel HTTPS mantiene sus conexiones dentro de Luma. La prueba local comprueba el atributo de herencia de Windows en el puerto de escucha y en una conexión entrante. Así, al actualizar, el motor RGB puede seguir funcionando sin retener el puerto del móvil. Si no hay servidor pese a tener una dirección configurada, Diagnóstico indica que hay que revisar la red o el puerto.

## 14.5 · Probar en la consola

- [Centro de juegos y álbumes](CENTRO-145.md). Prueba una cola vacía, otra en marcha y las capturas en modo álbum.
- [Colecciones](../integrations/playnite/Colecciones-145.md) y [reanudación](../integrations/playnite/Reanudar-145.md). Verifica el perfil correcto y guarda antes de suspender. La reconexión de servidores depende del juego.
- **Modo noche** comienza apagado. Permite horario o activación continua. Se conserva el valor inferior cuando la salida ya está baja. Si cambias el volumen manualmente, Luma respeta el ajuste al salir del modo. El monitor principal requiere DDC/CI. El volumen se aplica a la salida predeterminada. Luma debe estar en ejecución para cambiar de horario.
- [Monitor del widget](WIDGET-129.md). Comprueba tres páginas, la presencia de valores ausentes y el detalle con mando.

## 15.0 · Compilar la edición de prueba

Usa los [requisitos del proyecto](../README.md) y Playnite 10.67 para la compilación con Deck. El paquete de prueba opcional de Game Bar requiere un equipo ya habilitado para desarrollo.

```powershell
pwsh -NoProfile -File scripts/validate80.ps1 -WithPlaynite
pwsh -NoProfile -File scripts/setup.ps1 -WithPlaynite -OnlineWidget -Compiler ISCC.exe
pwsh -NoProfile -File scripts/review-widget.ps1
pwsh -NoProfile -File scripts/Package150.ps1 -Channel Trial
```

El último paso valida identidad, versión, huella y contenido. Genera el ZIP y SHA256.txt en una carpeta nueva dentro de build. El verificador de contenido inspecciona el índice Git y el ZIP. Los ejecutables de Inno son opacos para esta comprobación. Se revisa el contenido del instalador por separado mediante las listas de compilación y pruebas de instalación.

## Pruebas de publicación

| Control | Evidencia y límites |
| --- | --- |
| Sesión de escritorio y móvil | Simulaciones locales de recuperación, dispositivos, permisos y recursos de la PWA. No sustituyen las pruebas de cámara y red en dos teléfonos reales. |
| Instalación limpia | [Luma Clean](https://github.com/anndreloopez012/luma-rgb/actions/workflows/clean.yml) prueba en Windows Server temporal el instalador base, accesos de Inicio, rechazo de paquetes de desarrollo, conservación de perfiles, reparación y retirada. La comprobación de los binarios públicos antiguos se ejecuta aparte. |
| Hardware | Verificar en Windows 10 y 11 x64, PC de mano y escritorio, varios fabricantes y jugadores físicos. Registrar únicamente datos técnicos sin cuentas o rutas privadas. |
| Distribución firmada | Usa Sign-Luma80.ps1 y setup.ps1 con el editor autorizado. Package150.ps1 -Channel Signed exige el SHA-256 aprobado y comprueba el firmante del panel, actualizador e instalador. El [widget](https://learn.microsoft.com/en-us/xbox/game-bar/guide/distribution) necesita publicación independiente en Microsoft Store. |
| Derechos y soporte | Revisar [procedencia](TERCEROS.md), [privacidad](PRIVACIDAD.md) y [criterios de lanzamiento](LANZAMIENTO.md) antes de distribuir una edición estable. |
