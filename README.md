# OpenArsenal

Motor libre, escrito desde cero en C# y Godot, para jugar **ARSENAL — Extended Power**, el juego de estrategia en tiempo real de Eric Mathiauth, con tu propia copia en cualquier sistema operativo moderno. La meta es que se juegue igual que el original.

*Free engine, written from scratch in C# and Godot, to play **ARSENAL — Extended Power**, Eric Mathiauth's real-time strategy game, with your own copy on any modern OS. The goal is for it to play just like the original.*

**Necesitas tu propia copia del juego.** OpenArsenal no trae gráficos, sonidos, mapas ni textos de ARSENAL: te pide tu `arsenal2.adf` y los lee de ahí. Reconoce la V2.0D y la V2.0H.

***You need your own copy of the game.** OpenArsenal ships no ARSENAL graphics, sounds, maps or texts: it asks for your `arsenal2.adf` and reads them from there. V2.0D and V2.0H are recognized.*

> Proyecto de fans, no oficial, gratuito y sin fines de lucro. No está afiliado a Eric Mathiauth ni a Tactical Soft, ni a ninguna otra marca llamada Arsenal. Los derechos del juego original son de sus dueños: si te gusta, cómpralo, y luego usa este repo para poder jugarlo. 😅
>
> *Unofficial, free, non-profit fan project. Not affiliated with Eric Mathiauth or Tactical Soft, nor with any other brand named Arsenal. Rights to the original game belong to their owners: if you like it, buy it, and then use this repo to actually play it. 😅*

## Jugar · Play

1. Baja el instalador de tu plataforma en [Releases](../../releases). · *Download the installer for your platform from [Releases](../../releases).*
2. Instálalo y, cuando te lo pida, elige tu `arsenal2.adf` o un `.zip` que lo traiga. · *Install it and, when asked, pick your `arsenal2.adf` or a `.zip` containing it.*
3. Cuando haya una versión nueva, el juego te avisa en el menú y se actualiza solo si le dices que sí. Conserva tus partidas. · *When there is a new version, the game tells you in the menu and updates itself if you say yes. It keeps your saved games.*

| Plataforma · Platform | Archivo · File | La primera vez · First launch |
|---|---|---|
| Windows x64 | `.exe` | Si sale «Windows protegió su PC»: *Más información → Ejecutar de todas formas*. <br> *If you see "Windows protected your PC": More info → Run anyway.* |
| macOS (Apple Silicon) | `.dmg` | Arrastra OpenArsenal a Aplicaciones. Si macOS lo bloquea: *Ajustes → Privacidad y seguridad → Abrir de todos modos*. <br> *Drag OpenArsenal to Applications. If macOS blocks it: Settings → Privacy & Security → Open Anyway.* |
| Linux x64 | `.sh` | `bash OpenArsenal-*-linux-x64.sh` y ábrelo desde tu menú de aplicaciones. <br> *Then open it from your applications menu.* |

Los avisos de Windows y macOS salen porque los instaladores no están firmados. · *The Windows and macOS warnings appear because the installers are not signed.*

**Ya funciona:** partida de un jugador, campañas, generador de escenarios y editor. **Sigue:** el multijugador.
*__Working:__ single player, campaigns, scenario generator and editor. __Next:__ multiplayer.*

## ¿Encontraste un bug? · Found a bug?

[Repórtalo aquí](../../issues/new/choose) con tres cosas: la versión que sale abajo a la derecha del menú (`v2.2.3D`), qué hacías y tu registro (`godot.log`). La plantilla dice dónde está.

*[Report it here](../../issues/new/choose), in Spanish, English or French, with three things: the version at the bottom right of the menu (`v2.2.3D`), what you were doing and your log (`godot.log`). The template tells you where it is.*

**La versión:** OpenArsenal 0.2.3 se ve dentro del juego como la siguiente del original, con la letra de tu copia: `v2.2.3D` o `v2.2.3H`.
*__The version:__ OpenArsenal 0.2.3 shows up in the game as the original's next one, with your copy's letter: `v2.2.3D` or `v2.2.3H`.*

## El código · The code

Cuatro capas, cada una solo conoce a las de abajo: `godot` (dibuja y suena) → `presentacion` (la interfaz, en números) → `motor` (la partida) → `logica` (las reglas). `importador` lee tu copia.

*Four layers, each knowing only the ones below: `godot` (draws and plays sound) → `presentacion` (the interface, in numbers) → `motor` (the match) → `logica` (the rules). `importador` reads your copy. Comments and docs are in Spanish.*

- [Arquitectura · Architecture](docs/arquitectura.md)
- [Compilar y probar · Build and test](docs/compilar.md)
- [Diferencias con el original · Differences from the original](docs/diferencias-con-el-exe.md)
- [Cómo ayudar · How to help](CONTRIBUTING.md)

## Licencia · License

El código es [GPL-3.0](LICENSE). No cubre nada de ARSENAL. · *The code is [GPL-3.0](LICENSE). It covers nothing from ARSENAL.*
