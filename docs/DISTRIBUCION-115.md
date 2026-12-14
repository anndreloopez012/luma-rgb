# Distribución 11.5 · Aplicación instalada y firma

El instalador de Windows x64 crea su propia entrada en **Configuración → Aplicaciones → Aplicaciones instaladas**. Una actualización directa puede reemplazar los binarios sin ejecutar el instalador. Desde 11.5 el actualizador firmado comprueba el arranque y después sincroniza la versión de esa entrada. Las instalaciones nuevas de Inno Setup ya incluyen la versión correcta.

## Comprobación de una actualización directa de prueba

Solo para el responsable de la compilación, desde una copia revisada del proyecto. Conserva `build\Luma.exe` y `build\LumaUpdate.exe` de la misma compilación que instalaste. Utiliza la cuenta que instaló Luma, sin elevación.

```powershell
.\tests\Register115.ps1
.\scripts\Register-Luma115.ps1 -AllowUnsignedTrial
```

Si la vista previa indica la versión esperada y los binarios se han instalado y probado, ejecuta lo siguiente.

```powershell
.\scripts\Register-Luma115.ps1 -AllowUnsignedTrial -Apply
.\scripts\Register-Luma115.ps1 -AllowUnsignedTrial
```

El último paso debe devolver **Registro al día**. Para una versión firmada omite `-AllowUnsignedTrial`. El script usa entonces los archivos de `build\signed` y comprueba las firmas Authenticode, el editor y los sellos de tiempo.

### Protecciones

- Solo se trabaja con la entrada existente de Inno Setup para Luma en la cuenta actual. Si falta, hay que usar el instalador.
- Se verifican rutas, producto, nombres, versión y SHA-256 de ambos binarios. Se rechazan rutas enlazadas de la instalación, firmas incompatibles, una versión inferior o un desinstalador de otro producto.
- Se actualizan el nombre visible si incluye versión, la versión y sus cuatro valores numéricos. Se verifica el resultado y se intenta revertir cada cambio propio si falla la escritura.
- El instalador base, su fecha, las tareas y las órdenes para desinstalar permanecen intactas. La base puede indicar una versión anterior en las propiedades de su ejecutable.
- En el canal automático firmado, el actualizador se conserva y se admite que sea anterior al panel si ambos son del mismo editor y superan las comprobaciones del canal. Si el arranque se valida y el registro falla, el código de salida 7 identifica el problema de metadatos. El panel continúa funcionando.

## Firma y control de publicación

La edición de prueba se entrega **sin firma de editor**. Para preparar la publicación se exige el resumen SHA-256 revisado de cada archivo, incluido el árbol del widget. El script comprueba la identidad del editor de los artefactos ya firmados en la carpeta de salida. Consulta la [guía de firma](FIRMA-80.md) y las referencias de Microsoft para [SignTool](https://learn.microsoft.com/en-us/windows/win32/seccrypto/signtool) y [MSIX](https://learn.microsoft.com/en-us/windows/msix/package/sign-app-package-using-signtool).

Después de compilar los componentes y antes de firmar, indica la ruta al instalador empaquetado con Playnite. Se comprueban los archivos de entrada y el rechazo de huellas incorrectas. Esta prueba puede ejecutarse sin certificado.

```powershell
.\tests\Register115.ps1 -CheckBuild -Bundle (Read-Host 'Ruta del instalador Luma-Bundle')
```

Antes de distribuir una edición firmada hace falta un certificado real y la verificación en una PC limpia de la cadena de confianza, el widget, el instalador y el proceso de actualización.

## Desinstalar y conservar los datos

1. En Audio vuelve a **Normal** con los programas abiertos. Cierra juegos y Luma.
2. Si se han añadido módulos directamente desde una compilación, una instalación completa en la misma carpeta y con los mismos módulos permite a Inno registrarlos para desinstalar.
3. Desinstala desde **Aplicaciones instaladas**. Comprueba el estado de los complementos de Game Bar, Playnite y controladores que utilicen otras aplicaciones.
4. Conserva perfiles, claves propias, bibliotecas y partidas. Evita borrar carpetas completas. Un módulo anterior o un diagnóstico generado durante el uso puede permanecer fuera del inventario de Inno. Para una limpieza adicional conviene usar un inventario de archivos instalados con huellas verificadas y excluir datos del usuario y dispositivos compartidos.
