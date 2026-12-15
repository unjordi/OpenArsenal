# OpenArsenal

[English](README.en.md)

OpenArsenal es un motor libre, escrito desde cero en C# y Godot, para jugar **ARSENAL — Extended Power**, el juego de estrategia en tiempo real de Eric Mathiauth, en computadoras de hoy. La meta es que se juegue igual que el original.

**Necesitas tu propia copia del juego.** OpenArsenal no trae gráficos, sonidos, mapas ni textos de ARSENAL: al instalarlo te pide tu `arsenal2.adf` y los lee de ahí. Reconoce la V2.0D y la V2.0H.

> Proyecto de fans, no oficial, gratuito y sin fines de lucro. No está afiliado a Eric Mathiauth ni a Tactical Soft, ni a ninguna otra marca llamada Arsenal. Los derechos del juego original son de sus dueños: si te gusta, cómpralo, y luego usa este repo para poder jugarlo. 😅

## Jugar

1. Baja el instalador de la sección **Releases**.
2. Córrelo y elige tu `arsenal2.adf` (o un `.zip` que lo traiga).
3. Listo. Para actualizar, corre el instalador nuevo encima: conserva tus partidas y no vuelve a pedir la copia.

En Windows puede salir «Windows protegió su PC», porque el instalador no está firmado: *Más información → Ejecutar de todas formas*.

| Plataforma | Estado |
|---|---|
| Windows x64 | instalador publicado; en prueba |
| macOS (Apple Silicon), Linux x64 | se compilan desde el código ([docs/compilar.md](docs/compilar.md)) |

La partida de un jugador, las campañas, el generador de escenarios y el editor ya funcionan. El multijugador todavía no: es lo siguiente.

## ¿Encontraste un bug?

Justo para eso está abierto este repo. [Repórtalo aquí](../../issues/new/choose) con tres cosas: la versión que sale abajo a la derecha del menú (`v2.2.1D`), qué hacías y tu registro (`godot.log`). La plantilla dice dónde está.

**La versión:** el proyecto va en la 0.2.1. Dentro del juego la misma se ve como la siguiente del original, con la letra de tu copia: `v2.2.1D` o `v2.2.1H`.

## El código

Cuatro capas, cada una solo conoce a las de abajo: `godot` (dibuja y suena) → `presentacion` (la interfaz, en números) → `motor` (la partida) → `logica` (las reglas). `importador` lee tu copia. Para entrarle: [docs/arquitectura.md](docs/arquitectura.md), [docs/compilar.md](docs/compilar.md) y [CONTRIBUTING.md](CONTRIBUTING.md).

Lo que cambia a propósito respecto al original está en [docs/diferencias-con-el-exe.md](docs/diferencias-con-el-exe.md).

## Licencia

El código es [GPL-3.0](LICENSE). No cubre nada de ARSENAL.
