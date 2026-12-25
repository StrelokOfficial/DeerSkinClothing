# DeerSkinClothing

[Русский](README_RUS.md) | **English**

> **Auto-updates:** this mod can update itself through the [STRELOKmodsAutoUpdater](https://github.com/StrelokOfficial/STRELOKmodsAutoUpdater) plugin. Install the plugin once into the `Plugins` folder (not `Mods`); on every game launch it checks fresh GitHub releases of STRELOK mods and replaces the installed dll with the new one, keeping the old version as a backup. See the plugin README for installation and details.

A mod for **The Long Dark** (MelonLoader, IL2CPP) that finishes three unfinished deerskin items from the Tales from the Far Territory (TFTFT) expansion: a vest, a hat and mittens. Author: STRELOK.

## Features

- **Three deerskin items:** a vest, a hat and mittens. They get names and descriptions, stats, crafting recipes, repair and breaking down for materials.
- **First-person hands:** the vest and mittens are shown on your hands. On the clothing paper doll, the mittens stay on top of the vest while the vest is worn as the top layer.
- **Icons:** item icons in the inventory and preview, plus custom icons for the crafting recipes.
- **Any difficulty:** the items are available on every difficulty.
- **One file:** everything is embedded in `DeerSkinClothing.dll`; no other mods or extra files are needed.
- **[DebugPanels](https://github.com/StrelokOfficial/DebugPanels) console:** with that mod installed, you can add the items from its console (F1) with `add deerskincoat`, `add deerskinhat` and `add deerskingloves`.
- **Languages:** Russian and English are built in, and the mod follows the game language. Other languages fall back to English; you can provide a translation in `%LOCALAPPDATA%\Hinterland\TheLongDark\DeerSkinClothing\lang\<code>.txt` (create the `lang` folder yourself; UTF-8, `key<TAB>text` lines; the keys are in `src/DeerSkinClothing/Loc.cs`).

## Installation

1. Requires The Long Dark with the Tales from the Far Territory (TFTFT) expansion and [MelonLoader](https://melonwiki.xyz/) (IL2CPP) installed for the game. Tested on version **0.7.5**.
2. Download the ready-made `DeerSkinClothing.dll` from [Releases](https://github.com/StrelokOfficial/DeerSkinClothing/releases/latest) — the file is attached to the release.
3. Put the file into the `Mods` folder inside the game folder (the game must be closed).
4. Launch the game. `MelonLoader/Latest.log` should contain the mod's startup line: `DSC: DeerSkinClothing загружен` (the log message is in Russian).

## Building from source (for developers)

This section is only needed if you modify the code yourself. To play, just download the ready-made `DeerSkinClothing.dll` from [Releases](https://github.com/StrelokOfficial/DeerSkinClothing/releases/latest).

You will need the .NET 6 SDK and The Long Dark installed with MelonLoader (IL2CPP; tested on 0.7.5). In the project folder, run in PowerShell:

```powershell
dotnet build src/DeerSkinClothing -c Release -p:TLDDir="C:\path\to\TheLongDark\"
```

Set `TLDDir` to your game folder; the trailing backslash is required. The built `DeerSkinClothing.dll` will appear in `src/DeerSkinClothing/bin/Release/net6.0/` — copy it to the game's `Mods` folder, the same as the ready-made one.

## Repository contents

- `src/DeerSkinClothing` — mod source code and embedded resources: textures and meshes.
- `README_RUS.md` — this description in Russian.
- `README_EN.md` — this description in English.

The ready-made `DeerSkinClothing.dll` is not stored in the repository; download it from [Releases](https://github.com/StrelokOfficial/DeerSkinClothing/releases/latest). The public repository contains only source code and READMEs: no DLL, no logs, no development notes, no helper scripts.
