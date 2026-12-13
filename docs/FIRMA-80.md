# Firma opcional para publicar Luma 8.0

[Instalador](../installer/Playnite.md) · [Código del proceso](../scripts/Sign-Luma80.ps1) · [Créditos](TERCEROS.md)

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

Comprueba que el repositorio, el manifiesto y la compilación son los que quieres publicar antes de aceptar el resumen SHA-256. Para el widget, el resumen se calcula sobre la lista ordenada de nombres relativos y huellas de los archivos. El script comprueba la identidad de desarrollo `Luma.RGB.Widget`, versión `6.5.0.0`, arquitectura `x64`, aplicación `Panel` y extensión `LumaRGB`. La versión del widget se mantiene separada de la de Luma Hub.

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
.\scripts\setup.ps1 -WithPlaynite -WidgetMsix .\build\signed\LumaWidget.msix
```

## 3. Firmar el instalador ya compilado

Conserva la huella SHA-256 producida por la compilación revisada del instalador. Si utilizaste `-SplitMedia`, indica la ruta del ejecutable que devolvió esa compilación.

```powershell
$installer = '.\build\Luma-Bundle-80.exe'
$approved = Read-Host 'SHA-256 de la compilación revisada'
.\scripts\Sign-Luma80.ps1 -Bundle $installer -ExpectedSha256 $approved -CheckInputs
.\scripts\Sign-Luma80.ps1 -Bundle $installer -ExpectedSha256 $approved @editor
Get-AuthenticodeSignature -LiteralPath .\build\signed\Luma-Bundle-80.exe
Get-FileHash -LiteralPath .\build\signed\Luma-Bundle-80.exe -Algorithm SHA256
```

La salida firmada se escribe en `build\signed\`. Si el destino ya existe, se detiene para que puedas conservarlo. No se sobrescriben originales. El ejecutable firmado debe conservar su nombre y permanecer junto a los volúmenes `.bin` de la misma compilación. La firma del ejecutable no cubre los volúmenes externos. Genera y publica huellas nuevas para el conjunto completo y comprueba cada volumen tras descargarlo.

## Antes de publicar

- Comprueba el editor y el sello de tiempo del MSIX y del EXE. Verifica los paquetes desde otra PC sin el certificado privado.
- Prueba Game Bar, el estado del widget, la actualización y la desinstalación en un perfil limpio. Si el equipo ya tiene la edición de desarrollo, el instalador puede conservarla para evitar un conflicto.
- Si el servicio de sellado o la comprobación de la cadena fallan, corrige el requisito y vuelve a generar la salida. Evita distribuir archivos parciales.
- El flujo solo firma el paquete del widget y el instalador. No vuelve a firmar componentes de terceros, ejecutables internos ni controladores. No garantiza que SmartScreen reconozca la publicación.

En la edición de prueba se verificaron la comprobación previa del widget y rechazos por ruta, producto, huella, servicio de tiempo y certificado ausente. La firma real queda pendiente de un certificado del editor y su servicio de sellado.
