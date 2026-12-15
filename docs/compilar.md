# Compilar y probar

## Lo necesario
- [.NET SDK](https://dotnet.microsoft.com/download) 8 o posterior.
- [Godot 4.7.2, la versión **.NET**](https://godotengine.org/download) para abrir el juego y exportarlo.
- Tu `arsenal2.adf`, para jugar.

## Las pruebas
```bash
for p in logica-pruebas motor-pruebas presentacion-pruebas importador-pruebas; do dotnet test $p; done
```
Muchas salen como omitidas: comparan contra datos del juego original, que no están en este repo. Las del importador corren si tu copia está en `~/.arsenal/arsenal2.adf`.

## Jugar desde el código
Abre la carpeta `godot/` en el editor de Godot y dale ▶. La primera vez el juego te pide tu `arsenal2.adf`.

## Armar los instaladores
Con las plantillas de exportación .NET de Godot 4.7.2 instaladas y, si `godot-mono` no está en tu PATH, `GODOT=/ruta/a/godot`:

```bash
herramientas/exportar-godot.sh --solo windows-x64   # o linux-x64, macos-arm64 (este, en una Mac)
herramientas/instalador-windows.sh                  # o instalador-linux.sh, instalador-macos.sh
```
- El de Windows usa NSIS (`makensis`) y se arma en Linux o macOS: `brew install makensis` en la Mac.
- El ícono necesita ImageMagick (`magick`).
- Salen en `dist/instaladores/`.

La versión vive en `godot/project.godot`; `herramientas/version.sh siguiente` la sube.
