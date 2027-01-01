<div align="center">

<a id="openarsenal"></a>
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="portada-noche.png">
  <img src="portada.png" alt="OpenArsenal: ARSENAL - Extended Power, on today's computers">
</picture>

**ARSENAL — Extended Power, on today's computers.**<br>
*ARSENAL — Extended Power, en tu computadora de hoy.*

[![Download · Descargar](https://img.shields.io/github/v/release/unjordi/OpenArsenal?label=download%20%C2%B7%20descargar&color=ac0101)](../../releases/latest)

Windows · macOS · Linux

**[English](#english)** · **[Español](#español)**

</div>

---

## English

**ARSENAL — Extended Power** is a real-time strategy game created by Éric Mathiault and published by Tactical Soft: build your base, mine resources, research, negotiate alliances and fight on land, at sea and in the air.

**OpenArsenal** is a free-of-charge engine, with its own code written by studying the original program, to play it with your own copy on a modern system. The goal is for it to play just like the original.

**OpenArsenal requires the original files of ARSENAL — Extended Power to run.** You can buy the game at [tacticalsoft.com](http://www.tacticalsoft.com/arsenal2/purchase/e_purchase.html).

- **Working:** single player, campaigns, scenario generator and editor.
- **Next:** multiplayer.

[What you need](#what-you-need) · [Already have the original?](#already-have-the-original) · [Install](#install) · [Update and uninstall](#update-and-uninstall) · [Report a bug](#report-a-bug) · [Credits](#credits) · [License](#license)

### What you need

**Your own copy of ARSENAL — Extended Power**, version 2.0D, 2.0H or 2.0J. The graphics, sounds, maps and texts are not included: OpenArsenal reads them from `arsenal2.adf`, in the folder where you installed the original.

- **Don't have it?** It is sold at [tacticalsoft.com](http://www.tacticalsoft.com/arsenal2/purchase/e_purchase.html). If you like it, buy it: that supports its author. Then come back here to play it. 😉
- **Respect its license:** it covers a single computer, the one you registered with Tactical Soft. Use OpenArsenal only on that one. To change computers, register the new one with Tactical Soft and delete the copy from the old one. OpenArsenal does not replace that license.

### Already have the original?

OpenArsenal doesn't replace it. It even helps with it:

- **It fixes its full screen on Windows 11,** where it can freeze: tick that box in our Windows installer.
- **A tip for Windows 11:** install the original in your user folder, not in Program Files. There it loses its activation without telling you.

And with that same copy, OpenArsenal gives you:

- **Windows, Mac and Linux.**
- **Any window size:** the game adapts its resolution to it, with several zoom levels for the HUD.
- **Always in full color:** the old 8, 16, 24 and 32-bit color modes are gone, so there is nothing to pick.
- **Deep View,** the map in perspective, also with a 2.0D copy, where it was turned off.
- **Boxes that fit their text:** long names and big guns no longer run over each other, and resting the mouse on a button tells you everything it costs.
- **French and German that fit:** the game's drawers widen when a label needs it.
- **Your own music** in the jukebox, from any folder, plus the first ARSENAL's if you have its CD.
- **Saved games you can share:** each one is a file. Drop it in the folder and it shows up in Load Game, as many as you like.
- **What you already had:** your profiles and the maps you downloaded come along with your copy.
- **An Options page in the main menu,** which the original doesn't have: rules (those of version D, or those of H and J), the cheats of the first ARSENAL if you want them, your music, your player and the uninstaller.
- **Faster menus,** one-click updates, and an uninstall that leaves your things in a folder on the Desktop.

**Next:** multiplayer, with a new server. Later on, renewed graphics, faithful to the original style without reusing its art.

### Install

1. Have your `arsenal2.adf` at hand, or a `.zip` containing it.
2. Download the file for your system from [**Releases**](../../releases/latest).
3. Follow your row:

| System | File | How to install | If the system blocks it |
|---|---|---|---|
| **Windows** (x64) | `.exe` | Open it. The installer asks for your copy of ARSENAL and leaves the game ready to play; if ARSENAL is installed, it finds it by its desktop shortcut. No administrator rights needed. | "Windows protected your PC": *More info → Run anyway*. |
| **macOS** (Apple Silicon) | `.dmg` | Open the `.dmg` and double-click OpenArsenal: it asks for your copy and installs itself in Applications. Dragging it there works too. | *Settings → Privacy & Security → Open Anyway*. |
| **Linux** (x64) | `.AppImage` | Nothing to install: keep it wherever you like and double-click it. It asks for your copy the first time and adds itself to your applications menu. | Right click → *Properties* → allow it to run. |

The block appears because the installers are not signed.

**The music of ARSENAL — Taste of Power**, if you have its CD: when installing, choose its image too (`.cue` or `.bin`) and its songs show up in the jukebox. It is optional.

**Your profiles from the original** (`.apf`) are brought automatically if they are next to your `arsenal2.adf`; if they are in another folder, tell the installer.

**Your own music** (`.mp3`): in the menu, Options → Music, choose the folder where you already keep it. The game plays it from there: it never copies or deletes it.

**The cheats of ARSENAL — Taste of Power** (CRESUS, EUREKA, SPOUTNIK…): off by default. In the menu, Options → Rules, tick Cheats; they work in the games you start after that, and you type the word while playing. A game with cheats leaves your career, reputation and records as they were, and does not move a campaign forward.

Everything of yours lives in one folder, with `perfiles` (profiles) and `partidas` (saved games):

| System | Folder |
|---|---|
| **Windows** | `%APPDATA%\OpenArsenal` (Start menu → OpenArsenal → My saved games and profiles) |
| **macOS** | `~/Library/Application Support/OpenArsenal` |
| **Linux** | `~/.local/share/OpenArsenal` |

### Update and uninstall

**Update:** when there is a new version, the game tells you in the menu and updates itself if you say yes. Your saved games are kept.

**Uninstall:**

| System | How |
|---|---|
| **Windows** | In the game: Options → Uninstall. Or Start menu → OpenArsenal → Uninstall OpenArsenal. |
| **macOS** | In the game: Options → Uninstall. Everything goes to the Trash and leaves the Dock. |
| **Linux** | In the game: Options → Uninstall. Everything goes to the Trash. |

On all three, your things are left in an `OpenArsenal` folder on the Desktop: your `arsenal2.adf`, players, saved games, custom scenarios and records. Clear the box if you do not want them.

### Report a bug

[Report it here](../../issues/new/choose), in Spanish, English or French, with three things: the version at the bottom right of the menu, what you were doing and your log (`godot.log`). The template tells you where it is.

OpenArsenal 0.2.3 shows up in the game as `v2.2.3D`, `v2.2.3H` or `v2.2.3J`: it continues the original's numbering and carries your copy's letter.

### Credits

**The original game.** ARSENAL — Extended Power © 2002–2012 Tactical Soft Inc., Magdalen Islands, Quebec, Canada.

| | |
|---|---|
| Concept, direction and scenarios | **Éric Mathiault** |
| Programming | **Éric Mathiault**, Xavier Andreani |
| Graphics | **Romuald Genevois**, David Castellano, Danny Despres, Mark Radford |
| Music played in OpenArsenal | **Alexel** |
| Voice and sound effects recording | **Éric Mathiault** |

Voices, translations and acknowledgements are in the game's own credits, which OpenArsenal shows in full from your copy: choose EXIT in the main menu.

**All rights to the original game,** its name, graphics, sounds, music, maps and texts, belong to Tactical Soft Inc. and their respective authors. OpenArsenal claims none of them. If you enjoy the game, [buy it](http://www.tacticalsoft.com/arsenal2/purchase/e_purchase.html) and support them.

**OpenArsenal.** Made by [unjordi](https://github.com/unjordi), with:

- [Godot Engine](https://godotengine.org), by Juan Linietsky, Ariel Manzur and contributors ([MIT](https://godotengine.org/license))
- [.NET](https://dotnet.microsoft.com), by the .NET Foundation and contributors ([MIT](https://github.com/dotnet/runtime/blob/main/LICENSE.TXT))
- [NSIS](https://nsis.sourceforge.io), for the Windows installer and [AppImage](https://appimage.org), for the Linux one

### License

OpenArsenal is free to use and to share as is ([license](LICENSE)). That covers nothing from ARSENAL: rights to the original game belong to their owners.

OpenArsenal is an unofficial, free, non-profit fan project. It is not affiliated with Éric Mathiault or Tactical Soft, nor with any other brand named Arsenal.

<div align="right"><a href="#openarsenal">↑ Top</a></div>

---

## Español

**ARSENAL — Extended Power** es un juego de estrategia en tiempo real creado por Éric Mathiault y publicado por Tactical Soft: levantas tu base, extraes recursos, investigas, negocias alianzas y peleas por tierra, mar y aire.

**OpenArsenal** es un motor gratuito, con código propio escrito estudiando el programa original, para jugarlo con tu propia copia en un sistema moderno. La meta es que se juegue igual que el original.

**OpenArsenal necesita los archivos originales de ARSENAL — Extended Power para funcionar.** El juego se compra en [tacticalsoft.com](http://www.tacticalsoft.com/arsenal2/purchase/e_purchase.html).

- **Ya funciona:** partida de un jugador, campañas, generador de escenarios y editor.
- **Sigue:** el multijugador.

[Lo que necesitas](#lo-que-necesitas) · [¿Ya tienes el original?](#ya-tienes-el-original) · [Instalar](#instalar) · [Actualizar y desinstalar](#actualizar-y-desinstalar) · [Reportar un bug](#reportar-un-bug) · [Créditos](#créditos) · [Licencia](#licencia)

### Lo que necesitas

**Tu propia copia de ARSENAL — Extended Power**, versión 2.0D, 2.0H o 2.0J. Los gráficos, sonidos, mapas y textos no vienen incluidos: OpenArsenal los lee de `arsenal2.adf`, en la carpeta donde instalaste el original.

- **¿No lo tienes?** Se compra en [tacticalsoft.com](http://www.tacticalsoft.com/arsenal2/purchase/e_purchase.html). Si te gusta, cómpralo: así apoyas a su autor. Y luego regresa por OpenArsenal para jugarlo. 😉
- **Respeta su licencia:** es para una sola computadora, la que registraste con Tactical Soft. Usa OpenArsenal solo en esa. Para cambiar de computadora, registra la nueva con Tactical Soft y borra la copia de la anterior. OpenArsenal no sustituye esa licencia.

### ¿Ya tienes el original?

OpenArsenal no lo reemplaza. Hasta le ayuda:

- **Le arregla la pantalla completa en Windows 11,** donde puede congelarse: marca esa casilla en nuestro instalador de Windows.
- **Un consejo para Windows 11:** instala el original en tu carpeta de usuario, no en Archivos de programa. Ahí se le borra la activación sin avisar.

Y con esa misma copia, OpenArsenal te da:

- **Windows, Mac y Linux.**
- **Cualquier tamaño de ventana:** el juego ajusta su resolución, con varios tamaños de HUD.
- **Siempre a todo color:** ya no están los viejos modos de 8, 16, 24 y 32 bits, así que no hay nada que elegir.
- **Deep View,** el mapa en perspectiva, también con la copia 2.0D, donde venía apagado.
- **Recuadros a la medida de su texto:** los nombres largos y las armas ya no se enciman, y al dejar el ratón sobre un botón te dice todo lo que cuesta.
- **Francés y alemán sin textos desbordados:** los cajones del juego se ensanchan cuando un rótulo lo necesita.
- **Tu propia música** en la rocola, desde la carpeta que quieras, y la del primer ARSENAL si tienes su CD.
- **Partidas que puedes compartir:** cada una es un archivo. Lo pones en la carpeta y aparece en Load Game, sin límite de cuántas.
- **Lo que ya tenías:** tus perfiles y los mapas que bajaste llegan con tu copia.
- **Una sección de opciones en el menú principal,** que el original no tiene: las reglas (las de la versión D, o las de la H y la J), los trucos del primer ARSENAL si los quieres, tu música, tu jugador y el desinstalador.
- **Menús más rápidos,** actualizaciones con un clic, y una desinstalación que te deja lo tuyo en una carpeta del Escritorio.

**Lo que sigue:** multijugador, con un servidor nuevo. Más adelante, gráficos renovados, fieles al estilo del original sin usar los suyos.

### Instalar

1. Ten a la mano tu `arsenal2.adf`, o un `.zip` que lo traiga.
2. Baja el archivo de tu sistema en [**Releases**](../../releases/latest).
3. Sigue el renglón que te toca:

| Sistema | Archivo | Cómo se instala | Si el sistema lo bloquea |
|---|---|---|---|
| **Windows** (x64) | `.exe` | Ábrelo. El instalador te pide tu copia de ARSENAL y deja el juego listo; si tienes ARSENAL instalado, lo halla por su acceso directo del Escritorio. No necesita permisos de administrador. | "Windows protegió su PC": *Más información → Ejecutar de todas formas*. |
| **macOS** (Apple Silicon) | `.dmg` | Abre el `.dmg` y haz doble clic en OpenArsenal: te pide tu copia y queda en Aplicaciones. También puedes arrastrarlo. | *Ajustes → Privacidad y seguridad → Abrir de todos modos*. |
| **Linux** (x64) | `.AppImage` | No se instala: guárdalo donde quieras y ábrelo con doble clic. Te pide tu copia la primera vez y se agrega solo a tu menú de aplicaciones. | Clic derecho → *Propiedades* → permitir que se ejecute. |

El bloqueo aparece porque los instaladores no están firmados.

**La música de ARSENAL — Taste of Power**, si tienes su CD: al instalar, elige también su imagen (`.cue` o `.bin`) y sus canciones aparecen en la rocola. Es opcional.

**Tus perfiles del original** (`.apf`) se traen solos si están junto a tu `arsenal2.adf`; si los tienes en otra carpeta, dísela al instalador.

**Tu propia música** (`.mp3`): en el menú, Options → Music, elige la carpeta donde ya la tienes. El juego la toca desde ahí: no la copia ni la borra.

**Los trucos de ARSENAL — Taste of Power** (CRESUS, EUREKA, SPOUTNIK…): vienen apagados. En el menú, Options → Rules, marca Cheats; valen en las partidas que empieces después, y la palabra se teclea jugando. Una partida con trucos deja tu carrera, tu reputación y tus récords como estaban, y no avanza una campaña.

Lo tuyo queda en una sola carpeta, con `perfiles` y `partidas`:

| Sistema | Carpeta |
|---|---|
| **Windows** | `%APPDATA%\OpenArsenal` (menú Inicio → OpenArsenal → Mis partidas y perfiles) |
| **macOS** | `~/Library/Application Support/OpenArsenal` |
| **Linux** | `~/.local/share/OpenArsenal` |

### Actualizar y desinstalar

**Actualizar:** cuando hay una versión nueva, el juego te avisa en el menú y se actualiza solo si le dices que sí. Tus partidas se conservan.

**Desinstalar:**

| Sistema | Cómo |
|---|---|
| **Windows** | En el juego: Options → Uninstall. O Menú Inicio → OpenArsenal → Desinstalar OpenArsenal. |
| **macOS** | En el juego: Options → Uninstall. Todo va a la Papelera y se quita del Dock. |
| **Linux** | En el juego: Options → Uninstall. Todo va a la papelera. |

En los tres, lo tuyo queda en una carpeta `OpenArsenal` del Escritorio: tu `arsenal2.adf`, jugadores, partidas, escenarios propios y récords. Si no lo quieres, desmarca la casilla.

### Reportar un bug

[Repórtalo aquí](../../issues/new/choose) con tres cosas: la versión que sale abajo a la derecha del menú, qué hacías y tu registro (`godot.log`). La plantilla te dice dónde está.

La versión 0.2.3 de OpenArsenal se ve dentro del juego como `v2.2.3D`, `v2.2.3H` o `v2.2.3J`: continúa la numeración del original y lleva la letra de tu copia.

### Créditos

**El juego original.** ARSENAL — Extended Power © 2002–2012 Tactical Soft Inc., Islas de la Magdalena, Quebec, Canadá.

| | |
|---|---|
| Idea, dirección y escenarios | **Éric Mathiault** |
| Programación | **Éric Mathiault**, Xavier Andreani |
| Gráficos | **Romuald Genevois**, David Castellano, Danny Despres, Mark Radford |
| Música que suena en OpenArsenal | **Alexel** |
| Grabación de voces y efectos | **Éric Mathiault** |

Las voces, las traducciones y los agradecimientos están en los créditos del propio juego, que OpenArsenal muestra completos desde tu copia: elige EXIT en el menú principal.

**Todos los derechos del juego original,** su nombre, gráficos, sonidos, música, mapas y textos, son de Tactical Soft Inc. y de sus respectivos autores. OpenArsenal no reclama ninguno. Si te gusta el juego, [cómpralo](http://www.tacticalsoft.com/arsenal2/purchase/e_purchase.html) y apóyalos.

**OpenArsenal.** Lo hace [unjordi](https://github.com/unjordi), con:

- [Godot Engine](https://godotengine.org), de Juan Linietsky, Ariel Manzur y sus colaboradores ([MIT](https://godotengine.org/license))
- [.NET](https://dotnet.microsoft.com), de la .NET Foundation y sus colaboradores ([MIT](https://github.com/dotnet/runtime/blob/main/LICENSE.TXT))
- [NSIS](https://nsis.sourceforge.io), para el instalador de Windows y [AppImage](https://appimage.org), para el de Linux

### Licencia

OpenArsenal es gratis para usarse y compartirse tal cual ([licencia](LICENSE)). Eso no cubre nada de ARSENAL: los derechos del juego original son de sus dueños.

OpenArsenal es un proyecto de fans, no oficial, gratuito y sin fines de lucro. No está afiliado a Éric Mathiault ni a Tactical Soft, ni a ninguna otra marca llamada Arsenal.

<div align="right"><a href="#openarsenal">↑ Arriba</a></div>
