<div align="center">

# OpenArsenal

**ARSENAL — Extended Power, en tu computadora de hoy.**<br>
*ARSENAL — Extended Power, on today's computers.*

[![Descargar · Download](https://img.shields.io/github/v/release/unjordi/OpenArsenal?label=descargar%20%C2%B7%20download&color=ac0101)](../../releases/latest)
[![Pruebas · Tests](https://github.com/unjordi/OpenArsenal/actions/workflows/pruebas.yml/badge.svg)](../../actions/workflows/pruebas.yml)
[![GPL-3.0](https://img.shields.io/badge/licencia%20%C2%B7%20license-GPL--3.0-blue)](LICENSE)

Windows · macOS · Linux

**[Español](#español)** · **[English](#english)**

</div>

---

## Español

**ARSENAL — Extended Power** es un juego de estrategia en tiempo real creado por Éric Mathiault y publicado por Tactical Soft: levantas tu base, extraes recursos, investigas, negocias alianzas y peleas por tierra, mar y aire.

**OpenArsenal** es un motor libre, escrito desde cero en C# y Godot, para jugarlo con tu propia copia en un sistema moderno. La meta es que se juegue igual que el original.

- **Ya funciona:** partida de un jugador, campañas, generador de escenarios y editor.
- **Sigue:** el multijugador.

[Lo que necesitas](#lo-que-necesitas) · [Instalar](#instalar) · [Actualizar y desinstalar](#actualizar-y-desinstalar) · [Reportar un bug](#reportar-un-bug) · [El código](#el-código) · [Créditos](#créditos) · [Licencia](#licencia)

### Lo que necesitas

**Tu propia copia de ARSENAL — Extended Power**, versión 2.0D o 2.0H. OpenArsenal no trae gráficos, sonidos, mapas ni textos del juego: los lee del archivo `arsenal2.adf`, que está en la carpeta donde instalaste el original.

- **La demo no basta:** su `arsenal2.adf` viene sin los gráficos ni los mapas del juego completo.
- **¿No lo tienes?** Se compra en [tacticalsoft.com](http://www.tacticalsoft.com/arsenal2/purchase/e_purchase.html). Si te gusta, cómpralo, y luego usa este repo para poder jugarlo. 😅

### Instalar

1. Ten a la mano tu `arsenal2.adf`, o un `.zip` que lo traiga.
2. Baja el archivo de tu sistema en [**Releases**](../../releases/latest).
3. Sigue el renglón que te toca:

| Sistema | Archivo | Cómo se instala | Si el sistema lo bloquea |
|---|---|---|---|
| **Windows** (x64) | `.exe` | Ábrelo. El instalador te pide tu copia de ARSENAL y deja el juego listo. No necesita permisos de administrador. | "Windows protegió su PC": *Más información → Ejecutar de todas formas*. |
| **macOS** (Apple Silicon) | `.dmg` | Ábrelo y arrastra OpenArsenal a Aplicaciones. El juego te pide tu copia la primera vez que lo abres. | *Ajustes → Privacidad y seguridad → Abrir de todos modos*. |
| **Linux** (x64) | `.sh` | `bash OpenArsenal-*-linux-x64.sh`, sin root. Ábrelo desde tu menú de aplicaciones o con `openarsenal`; te pide tu copia la primera vez. | |

El bloqueo aparece porque los instaladores no están firmados.

### Actualizar y desinstalar

**Actualizar:** cuando hay una versión nueva, el juego te avisa en el menú y se actualiza solo si le dices que sí. Tus partidas se conservan.

**Desinstalar:**

| Sistema | Cómo |
|---|---|
| **Windows** | Menú Inicio → OpenArsenal → Desinstalar OpenArsenal. Te pregunta si borras también los datos importados. |
| **macOS** | Arrastra OpenArsenal de Aplicaciones a la Papelera. |
| **Linux** | `~/.local/opt/OpenArsenal/desinstalar.sh` (con `--purgar` borra también los datos importados). |

### Reportar un bug

[Repórtalo aquí](../../issues/new/choose) con tres cosas: la versión que sale abajo a la derecha del menú, qué hacías y tu registro (`godot.log`). La plantilla te dice dónde está.

La versión 0.2.3 de OpenArsenal se ve dentro del juego como `v2.2.3D` o `v2.2.3H`: continúa la numeración del original y lleva la letra de tu copia.

### El código

Cuatro capas, y cada una solo conoce a las de abajo:

| Carpeta | Qué hace |
|---|---|
| `godot` | Dibuja y suena |
| `presentacion` | La interfaz, en números |
| `motor` | La partida |
| `logica` | Las reglas |

Aparte, `importador` lee tu copia.

[Arquitectura](docs/arquitectura.md) · [Compilar y probar](docs/compilar.md) · [Diferencias con el original](docs/diferencias-con-el-exe.md) · [Cómo ayudar](CONTRIBUTING.md) · [Cambios](CAMBIOS.md)

### Créditos

**El juego original.** ARSENAL — Extended Power © 1995–2004 Tactical Soft Inc., Islas de la Magdalena, Quebec, Canadá.

| | |
|---|---|
| Idea, dirección y escenarios | **Éric Mathiault** |
| Programación | **Éric Mathiault**, Xavier Andreani |
| Gráficos | **Romuald Genevois**, David Castellano, Danny Despres, Mark Radford |
| Música que suena en OpenArsenal | **Alexel** |
| Grabación de voces y efectos | **Éric Mathiault** |

Las voces, las traducciones y los agradecimientos están en los créditos del propio juego, que OpenArsenal muestra completos desde tu copia: elige EXIT en el menú principal.

**OpenArsenal.** Lo hacen [sus contribuidores](../../graphs/contributors), con:

- [Godot Engine](https://godotengine.org), de Juan Linietsky, Ariel Manzur y sus colaboradores ([MIT](https://godotengine.org/license))
- [.NET](https://dotnet.microsoft.com), de la .NET Foundation y sus colaboradores ([MIT](https://github.com/dotnet/runtime/blob/main/LICENSE.TXT))
- [NSIS](https://nsis.sourceforge.io), para el instalador de Windows, y [xUnit](https://xunit.net), para las pruebas

### Licencia

El código de OpenArsenal es [GPL-3.0](LICENSE). Esa licencia no cubre nada de ARSENAL: los derechos del juego original son de sus dueños.

OpenArsenal es un proyecto de fans, no oficial, gratuito y sin fines de lucro. No está afiliado a Éric Mathiault ni a Tactical Soft, ni a ninguna otra marca llamada Arsenal.

<div align="right"><a href="#openarsenal">↑ Arriba</a></div>

---

## English

**ARSENAL — Extended Power** is a real-time strategy game created by Éric Mathiault and published by Tactical Soft: build your base, mine resources, research, negotiate alliances and fight on land, at sea and in the air.

**OpenArsenal** is a free engine, written from scratch in C# and Godot, to play it with your own copy on a modern system. The goal is for it to play just like the original.

- **Working:** single player, campaigns, scenario generator and editor.
- **Next:** multiplayer.

[What you need](#what-you-need) · [Install](#install) · [Update and uninstall](#update-and-uninstall) · [Report a bug](#report-a-bug) · [The code](#the-code) · [Credits](#credits) · [License](#license)

### What you need

**Your own copy of ARSENAL — Extended Power**, version 2.0D or 2.0H. OpenArsenal ships none of the game's graphics, sounds, maps or texts: it reads them from the `arsenal2.adf` file in the folder where you installed the original.

- **The demo is not enough:** its `arsenal2.adf` lacks the graphics and maps of the full game.
- **Don't have it?** It is sold at [tacticalsoft.com](http://www.tacticalsoft.com/arsenal2/purchase/e_purchase.html). If you like it, buy it, and then use this repo to actually play it. 😅

### Install

1. Have your `arsenal2.adf` at hand, or a `.zip` containing it.
2. Download the file for your system from [**Releases**](../../releases/latest).
3. Follow your row:

| System | File | How to install | If the system blocks it |
|---|---|---|---|
| **Windows** (x64) | `.exe` | Open it. The installer asks for your copy of ARSENAL and leaves the game ready to play. No administrator rights needed. | "Windows protected your PC": *More info → Run anyway*. |
| **macOS** (Apple Silicon) | `.dmg` | Open it and drag OpenArsenal to Applications. The game asks for your copy the first time you open it. | *Settings → Privacy & Security → Open Anyway*. |
| **Linux** (x64) | `.sh` | `bash OpenArsenal-*-linux-x64.sh`, no root. Open it from your applications menu or with `openarsenal`; it asks for your copy the first time. | |

The block appears because the installers are not signed.

### Update and uninstall

**Update:** when there is a new version, the game tells you in the menu and updates itself if you say yes. Your saved games are kept.

**Uninstall:**

| System | How |
|---|---|
| **Windows** | Start menu → OpenArsenal → Desinstalar OpenArsenal. It asks whether to delete the imported data too. |
| **macOS** | Drag OpenArsenal from Applications to the Trash. |
| **Linux** | `~/.local/opt/OpenArsenal/desinstalar.sh` (`--purgar` deletes the imported data too). |

### Report a bug

[Report it here](../../issues/new/choose), in Spanish, English or French, with three things: the version at the bottom right of the menu, what you were doing and your log (`godot.log`). The template tells you where it is.

OpenArsenal 0.2.3 shows up in the game as `v2.2.3D` or `v2.2.3H`: it continues the original's numbering and carries your copy's letter.

### The code

Four layers, each knowing only the ones below:

| Folder | What it does |
|---|---|
| `godot` | Draws and plays sound |
| `presentacion` | The interface, in numbers |
| `motor` | The match |
| `logica` | The rules |

Separately, `importador` reads your copy. Comments and docs are in Spanish.

[Architecture](docs/arquitectura.md) · [Build and test](docs/compilar.md) · [Differences from the original](docs/diferencias-con-el-exe.md) · [How to help](CONTRIBUTING.md) · [Changes](CAMBIOS.md)

### Credits

**The original game.** ARSENAL — Extended Power © 1995–2004 Tactical Soft Inc., Magdalen Islands, Quebec, Canada.

| | |
|---|---|
| Concept, direction and scenarios | **Éric Mathiault** |
| Programming | **Éric Mathiault**, Xavier Andreani |
| Graphics | **Romuald Genevois**, David Castellano, Danny Despres, Mark Radford |
| Music played in OpenArsenal | **Alexel** |
| Voice and sound effects recording | **Éric Mathiault** |

Voices, translations and acknowledgements are in the game's own credits, which OpenArsenal shows in full from your copy: choose EXIT in the main menu.

**OpenArsenal.** Made by [its contributors](../../graphs/contributors), with:

- [Godot Engine](https://godotengine.org), by Juan Linietsky, Ariel Manzur and contributors ([MIT](https://godotengine.org/license))
- [.NET](https://dotnet.microsoft.com), by the .NET Foundation and contributors ([MIT](https://github.com/dotnet/runtime/blob/main/LICENSE.TXT))
- [NSIS](https://nsis.sourceforge.io), for the Windows installer, and [xUnit](https://xunit.net), for the tests

### License

OpenArsenal's code is [GPL-3.0](LICENSE). That license covers nothing from ARSENAL: rights to the original game belong to their owners.

OpenArsenal is an unofficial, free, non-profit fan project. It is not affiliated with Éric Mathiault or Tactical Soft, nor with any other brand named Arsenal.

<div align="right"><a href="#openarsenal">↑ Top</a></div>
