# Firma opcional de Luma para Windows

[Instalador](../installer/Playnite.md) · [Código del proceso](../scripts/Sign-Luma80.ps1) · [Registro y pruebas de distribución](DISTRIBUCION-115.md) · [Créditos](TERCEROS.md)

**La edición de prueba se publica sin firma.** Esta guía sirve para preparar una edición posterior con el certificado del editor. La comprobación previa no firma, registra ni instala ningún paquete. No se crean claves ni se modifica la confianza de Windows.

## Preparar el entorno

Usa una copia de trabajo limpia y una revisión de código conocida. Los comandos se ejecutan desde la raíz del proyecto en Windows x64, con PowerShell 7. Instala las herramientas x64 de firma y empaquetado del SDK de Windows en su ruta habitual. El script comprueba la firma de Microsoft de ambas herramientas.

El editor necesita un certificado válido para firma de código en `Cert:\CurrentUser\My`, su clave accesible desde Windows y la URL HTTPS del servicio RFC 3161 de su proveedor. Se necesita acceso a la red para verificar la cadena, la revocación y el sello de tiempo. No pases una contraseña, un PFX o una clave privada al script. El proveedor de la clave puede pedir al titular que autorice el uso de su dispositivo.

Microsoft explica la [correspondencia entre el editor de MSIX y el sujeto del certificado](https://learn.microsoft.com/en-us/windows/msix/package/create-certificate-package-signing), la [creación de paquetes con MakeAppx](https://learn.microsoft.com/en-us/windows/msix/package/create-app-package-with-makeappx-tool) y la [firma de paquetes](https://learn.microsoft.com/en-us/windows/msix/package/sign-app-package-using-signtool). El proceso emplea SHA-256 tanto para el contenido como para el sello de tiempo. La opción `/sha1` de [SignTool](https://learn.microsoft.com/en-us/windows/win32/seccrypto/signtool) selecciona el certificado por su huella de 40 caracteres.

## 1. Comprobar la compilación del widget

```powershell
.\scripts\build.ps1 -Test -Widget
$widget = .\scripts\Sign-Luma80.ps1 -WidgetDirectory .\build\Widget -CheckInputs
$widget
```

Comprueba el repositorio, el manifiesto y la compilación antes de aceptar el resumen SHA-256. Para el widget, el resumen se calcula sobre una lista de huellas y nombres relativos en orden ordinal. El script comprueba la identidad de desarrollo `Luma.RGB.Widget`, la versión del [manifiesto](../src/Widget/AppxManifest.xml), arquitectura `x64`, aplicación `Panel` y extensión `LumaRGB`. La versión del widget se mantiene separada de la de Luma Hub. Todos los artefactos del editor requieren una huella previa.

`-CheckInputs` no requiere certificado ni herramientas de firma. Solo comprueba las entradas. Si se omite el parámetro, el proceso exige todas las credenciales y herramientas de publicación.

## 2. Firmar el widget y compilar el instalador

Elige el certificado de tu editor y proporciona la dirección de su servicio de sellado. Comprueba la huella directamente con el titular.

```powershell
$editor = @{
    CertificateThumbprint = Read-Host 'Huella exacta del certificado de firma'
    TimestampUrl = Read-Host 'URL HTTPS del servicio RFC 3161'
}
.\scripts\Sign-Luma80.ps1 -WidgetDirectory .\build\Widget -ExpectedSha256 $widget.InputSha256 @editor
```

El script utiliza una copia temporal para cambiar `CN=LumaLocal` por el sujeto del certificado y generar `build\signed\LumaWidget.msix`. Verifica la firma, el sello de tiempo y la identidad del paquete resultante. Se conserva intacto el manifiesto de desarrollo. Un editor distinto puede producir otra familia de paquete. Comprueba una actualización desde una versión anterior y una instalación limpia con Xbox Game Bar antes de distribuirla.

Compila y prueba primero el módulo de Playnite según [su guía](../integrations/playnite/README.md). Desde la raíz ejecuta lo siguiente con el compilador de Inno Setup disponible en la ruta de herramientas.

```powershell
foreach ($name in 'Luma.exe','LumaUpdate.exe') {
    $core = .\scripts\Sign-Luma80.ps1 -Core $name -CheckInputs
    $core
    $approved = Read-Host 'SHA-256 del binario que acabas de revisar'
    .\scripts\Sign-Luma80.ps1 -Core $name -ExpectedSha256 $approved @editor
}
.\scripts\setup.ps1 -WithPlaynite -SignedCore -WidgetMsix .\build\signed\LumaWidget.msix
```

## 3. Firmar el instalador ya compilado

Conserva la huella SHA-256 producida por la compilación revisada del instalador. Si utilizaste `-SplitMedia`, indica la ruta del ejecutable que devolvió esa compilación.

```powershell
$installer = Read-Host 'Ruta del ejecutable Luma-Bundle generado por Inno'
$approved = Read-Host 'SHA-256 de la compilación revisada'
.\scripts\Sign-Luma80.ps1 -Bundle $installer -ExpectedSha256 $approved -CheckInputs
.\scripts\Sign-Luma80.ps1 -Bundle $installer -ExpectedSha256 $approved @editor
$signed = Join-Path .\build\signed (Split-Path $installer -Leaf)
Get-AuthenticodeSignature -LiteralPath $signed
Get-FileHash -LiteralPath $signed -Algorithm SHA256
```

La salida firmada se escribe en `build\signed\`. Si el destino ya existe, se detiene para que puedas conservarlo. No se sobrescriben originales. El ejecutable firmado debe conservar su nombre y permanecer junto a los volúmenes `.bin` de la misma compilación. La firma del ejecutable no cubre los volúmenes externos. Genera y publica huellas nuevas para el conjunto completo y comprueba cada volumen tras descargarlo.

## Antes de publicar

- Comprueba el editor y el sello de tiempo del MSIX y del EXE. Verifica los paquetes desde otra PC sin el certificado privado.
- Prueba Game Bar, el estado del widget, la actualización y la desinstalación en un perfil limpio. Si el equipo ya tiene la edición de desarrollo, el instalador puede conservarla para evitar un conflicto.
- Si el servicio de sellado o la comprobación de la cadena fallan, corrige el requisito y vuelve a generar la salida. Evita distribuir archivos parciales.
- El flujo anterior firma el paquete del widget, el panel, el actualizador y el instalador. Los componentes y controladores externos conservan sus firmas. La reputación en SmartScreen depende también de otros factores.

En la edición de prueba se verificaron la comprobación previa del widget y rechazos por ruta, producto, huella, servicio de tiempo y certificado ausente. La firma real queda pendiente de un certificado del editor y su servicio de sellado.

## Actualización automática del panel y del Hub desde 10.0

En **Más → Mantenimiento** hay controles separados para recibir avisos y aplicar versiones firmadas. La instalación requiere aprobación inicial. Al iniciar en la bandeja, la aplicación espera 30 segundos y revisa el canal. Si la pantalla está abierta, hay un juego detectado o está abierto Playnite, la actualización se pospone al siguiente inicio. El instalador completo y los controladores se gestionan aparte.

Completa los pasos anteriores para firmar con la misma identidad todos los componentes.

La propiedad opcional `current.core` del canal lleva `name` igual a `Luma.exe`, `size` en bytes y `sha256` del panel firmado en la raíz de la rama de distribución. Publícala solo si la versión nueva funciona con las mismas DLL y el mismo actualizador. El panel contiene la PWA. El paquete de prueba omite esa propiedad. Una nueva firma exige volver a instalar con el paquete completo.

1. Si falta la firma válida con sello de tiempo del mismo certificado en los tres ejecutables, se rechaza el cambio. Se verifica el hash, el nombre y que la versión aumente.
2. Tras la copia local de perfiles, el ayudante espera la salida del panel y vuelve a comprobar los archivos. Usa un reemplazo atómico en el mismo volumen.
3. El panel nuevo debe responder después de ocho segundos de actividad en su hilo de interfaz. Si sale con error o incumple el plazo de 45 segundos se recupera el binario anterior y se evita repetir la actualización en esa apertura.
4. La copia anterior queda en `%LOCALAPPDATA%\LumaPC\Updates\Core\<id>\anterior.exe`. Un corte de alimentación, corrupción del disco o bloqueo externo durante la recuperación puede requerir instalar de nuevo la versión anterior. La prueba automatizada cubre el reemplazo, alteración de contenido, fallos y recuperación en archivos temporales. La cadena completa requiere dos versiones firmadas.
