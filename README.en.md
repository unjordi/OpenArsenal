# OpenArsenal

[Español](README.md)

OpenArsenal is a free engine, written from scratch in C# and Godot, to play **ARSENAL — Extended Power**, Eric Mathiauth's real-time strategy game, on today's computers. The goal is for it to play just like the original.

**You need your own copy of the game.** OpenArsenal ships no ARSENAL graphics, sounds, maps or texts: the installer asks for your `arsenal2.adf` and reads them from there. V2.0D and V2.0H are recognized.

> Unofficial, free, non-profit fan project. Not affiliated with Eric Mathiauth or Tactical Soft, nor with any other brand named Arsenal. Rights to the original game belong to their owners: if you like it, buy it, and then use this repo to actually play it. 😅

## Play

1. Download the installer from **Releases**.
2. Run it and pick your `arsenal2.adf` (or a `.zip` containing it).
3. Done. To update, run the new installer on top: it keeps your saved games and does not ask for the copy again.

On Windows you may see "Windows protected your PC" because the installer is not signed: *More info → Run anyway*.

Single player, campaigns, the scenario generator and the editor work. Multiplayer does not yet: it comes next. Windows x64 has an installer; macOS (Apple Silicon) and Linux x64 build from source ([docs/compilar.md](docs/compilar.md), in Spanish).

## Found a bug?

That is what this repository is for. [Report it here](../../issues/new/choose), in English, Spanish or French, with the version shown at the bottom right of the menu (`v2.2.1D`), what you were doing, and your log (`godot.log`).

## Code

Four layers, each knowing only the ones below: `godot` → `presentacion` (interface) → `motor` (the match) → `logica` (the rules). `importador` reads your copy. Comments and docs are in Spanish.

## License

The code is [GPL-3.0](LICENSE). It covers nothing from ARSENAL.
