# Luma 13.1 · validación de la integración

Esta compilación de prueba carece de firma de editor. El canal de descargas se mantiene en la versión anterior mientras se valida la nueva integración. No hay que importar configuraciones de otros usuarios.

## Biblioteca

1. Usa Playnite 10.67 en pantalla completa con el tema y la extensión Luma Deck 1.17. Entra en una colección con más de diez títulos. Deben aparecer diez portadas y **Ver todos**. La colección nativa sigue conteniendo todos sus juegos, en su orden y sin registros añadidos.
2. Confirma la tarjeta final. Recorre una página completa de 24 títulos y una última página parcial. Comprueba cintas, carátulas completas, nombre seleccionado y logros. **Y** abre el teclado en pantalla. La búsqueda admite tildes y distingue los filtros activos de la búsqueda local.
3. Abre una ficha de la segunda página o posterior y vuelve. La selección debe permanecer en el mismo juego. Al cerrar la galería se recupera la fila. Prueba también una colección de diez títulos o menos mediante **Biblioteca**.
4. La prueba de escritorio usa entradas sintéticas con 0, 10, 11 y 67 juegos. La comprobación visual local incluyó 33 títulos de Switch y 299 de Steam. Las portadas y los datos de las bibliotecas se quedan en el equipo.

## Ratón

Sigue la [guía de botones](MAPAS-53.md) para identificar el receptor y hacer una prueba de pulsación. La comprobación de protocolo del G604 incluye lectura del perfil, verificación del mapa en la sesión y restauración al salir. Esa comprobación por sí sola no certifica la respuesta de cada botón en todos los juegos. El adaptador de otros ratones se prueba con eventos simulados. Para habilitar un botón adicional se exige una señal real de Windows en el equipo de destino.

## Compilación local

Usa las [instrucciones de Playnite](../integrations/playnite/README.md), el SDK de esa instalación y las dependencias de compilación de Luma. Ejecuta desde la raíz con PowerShell 7 en Windows x64, Edge y Playwright Core. La prueba del Hub usa datos locales simulados.

```powershell
pwsh -NoProfile -File scripts/validate80.ps1 -WithPlaynite
pwsh -NoProfile -File integrations/playnite/deploy.ps1 -Trial
pwsh -NoProfile -File scripts/setup.ps1 -WithPlaynite -Compiler ISCC.exe
Get-FileHash -Algorithm SHA256 build/Luma-Bundle-131.exe
```

La prueba de despliegue utiliza un perfil temporal. Para actualizar una PC existente termina la partida y cierra Playnite antes de instalar. En un teléfono ya vinculado abre **Más → Este dispositivo → Actualizar aplicación** y comprueba que la cabecera indica **13.1**.
