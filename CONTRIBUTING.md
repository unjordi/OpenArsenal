# Cómo ayudar

**Jugando.** Lo que más sirve es jugar y reportar lo que no se comporta como el original. Si tienes el original, di qué hace él y qué hace OpenArsenal.

**Con código:**
1. Abre un issue o comenta en uno que exista, para no trabajar doble.
2. Haz tu rama desde `develop` y manda el pull request a `develop`.
3. Las pruebas tienen que pasar: `dotnet test` (ver [docs/compilar.md](docs/compilar.md)).

## Reglas

- **Nada del juego original.** Ni gráficos, sonidos, mapas, textos, partidas guardadas, archivos `.adf` ni código descompilado. Una captura en un issue está bien; en el código, no.
- **Fiel al original.** Si el original hace algo, OpenArsenal lo hace igual. Una diferencia a propósito se anota en [docs/diferencias-con-el-exe.md](docs/diferencias-con-el-exe.md) con su porqué.
- **Nada de licencias ni activación** del juego original.
- **Un arreglo trae su prueba** cuando se puede probar, y la prueba falla sin el arreglo.
- El código y los comentarios van en español, como el resto. Los issues, en español, inglés o francés.

Los comentarios citan funciones como `FUN_0041adfe`: es la dirección de la función del programa original cuyo comportamiento reproduce ese código.
