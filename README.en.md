# Granja en vivo (Live Farm)

[Español](README.md) · **English**

A Stardew Valley mod that shows your save in real time in a browser panel, together with a full guide to the game. In English and Spanish. It only reads data, never changes your save, and can only be opened from your own PC. For Windows and, experimentally, for Mac.

## Install

Choose **one** download:

| Your computer | Download | Size |
|---|---|---|
| **Windows with internet** (recommended) | **[Instalar-Granja-en-vivo.exe](https://github.com/f4r4on/granja-en-vivo/releases/latest/download/Instalar-Granja-en-vivo.exe)** | Less than 1 MB; it downloads the rest |
| **Windows without internet** | **[GranjaEnVivo-sin-conexion.zip](https://github.com/f4r4on/granja-en-vivo/releases/download/v1.0.0-sin-conexion/GranjaEnVivo-sin-conexion.zip)** | 111 MB, everything included. [How to use it](#without-internet) |
| **Mac** (experimental) | **[Instalar-Granja-en-vivo-Mac.zip](https://github.com/f4r4on/granja-en-vivo/releases/latest/download/Instalar-Granja-en-vivo-Mac.zip)** | Less than 1 MB; it downloads the rest. [How to use it](#mac) |

They all install the same mod. `GranjaEnVivo.zip` and `GranjaEnVivo-Mac.zip`, on the releases page, are used by the installers: you don't need to download them.

On Windows:

1. Open `Instalar-Granja-en-vivo.exe`. It starts in the language of your Windows; the first page has a button to change it.
2. Choose your store (Steam, GOG, Xbox or another) and follow the steps. The installer finds the game, checks its version, installs SMAPI if it is missing, downloads the latest version of the mod and creates the guide from your own game's data.
3. At the end it tells you what to set in your store so the game opens with the mod.

**If Windows shows a blue window** ("Windows protected your PC"), click **More info → Run anyway**. It appears because the program has no signing certificate, which costs money. The code is in [`instalador/`](instalador).

**If your antivirus blocks it**, see [what to do](#if-your-antivirus-blocks-it).

You can install it directly or with **Vortex**. The mod is not on the Nexus Mods website yet: either way it is downloaded from GitHub.

### Mac

**Experimental:** the installer is tested on Macs with Apple Silicon and with Intel, but not with the real game, because I don't have a Mac with Stardew Valley. If you try it, [tell me how it went](https://github.com/f4r4on/granja-en-vivo/issues).

It needs macOS 12 or later, internet and the Steam or GOG game. The App Store and Apple Arcade versions do not support mods.

1. Download the zip, open it and double-click **Instalar Granja en vivo**.
2. macOS will say it cannot verify it, because it is not signed with an Apple certificate, which costs money. Close the message, go to **System Settings → Privacy & Security**, scroll down to the file name and click **Open Anyway**. On macOS 14 or earlier: right-click the file → **Open**.
3. Choose your store and wait. It installs SMAPI if it is missing and creates the guide from your game's data.
4. Open the game as usual: on Mac there are no launch options to set. A Terminal window also opens; keep it open while you play.

If you prefer not to use the file, open **Terminal** and paste this line, which does the same:

```bash
curl -fsSL https://raw.githubusercontent.com/f4r4on/granja-en-vivo/main/instalador/mac/Instalar.command | bash
```

- **Desktop permission:** the first time you play, macOS asks for it to create the "My farm" icon.
- **If the game updates and opens without mods:** the update removed SMAPI. Open the installer again.
- **If it cannot write to the game folder:** turn on Terminal in **System Settings → Privacy & Security → App Management**.
- **Where it is:** in `Contents/MacOS/Mods/GranjaEnVivo`, inside the game's folder or app. To update by hand, open `Actualizar.command` there.
- **Remove it:** the same zip includes **Desinstalar Granja en vivo** (the uninstaller). It opens the same way as the installer, and can also remove SMAPI.
- **Differences from Windows:** there is no offline version or Vortex option, and with another game version the mod is not recompiled: the panel says what cannot be read.

### Language

The panel, the in-game messages and the desktop icon follow the language of the game: Spanish if you play in Spanish, English in any other language. To always use one, set `Idioma` to `en` or `es` in [`config.json`](#settings). The **ES/EN** button at the top of the panel changes only the panel. Quest texts always appear in the language of the game.

### Without internet

Download the zip on another computer. It contains the mod, SMAPI and everything needed, and its installer never uses the internet.

1. Right-click the zip → **Extract All**. Don't open the installer from inside the zip.
2. Copy the extracted folder to the computer without internet, for example with a USB drive.
3. Open `Instalar-sin-conexion.exe` and follow the same steps. Don't delete the `archivos` folder.

It includes the SMAPI for Stardew Valley 1.6.14 or later. With 1.6.0 to 1.6.13, the installer tells you which SMAPI to download and which folder to put it in.

### Game outside a store

If you have the DRM-free GOG copy installed without Galaxy, or you moved the game:

1. On the first page choose **Another one, or let me choose the folder**.
2. Select the folder that contains `Stardew Valley.dll`.
3. When it finishes, open the game with `StardewModdingAPI.exe`, in that same folder, instead of the usual shortcut.

### If your antivirus blocks it

The installer is an unsigned, little-known program that downloads files, so some antivirus programs may mistake it for a virus (a false positive). It happened to version 0.8.0 with Microsoft Defender, which flagged it as `Wacatac.H!ml`: the `!ml` ending means an automatic model decided it, not that a specific virus was recognised. Since 0.8.1 the installer no longer runs other downloaded installers of the mod.

If it happens to you:

1. Check that you downloaded it from [this GitHub](https://github.com/f4r4on/granja-en-vivo/releases) and not from another website, and that it is the latest version.
2. Compare its hash with the one GitHub shows next to each file of the release. If they differ, don't open it:

   ```powershell
   Get-FileHash "$env:USERPROFILE\Downloads\Instalar-Granja-en-vivo.exe"
   ```

3. If they match and you decide to trust it, allow **only that file**: **Windows Security → Virus & threat protection → Protection history**, open the alert and choose **Actions → Allow** or **Restore**. There is no need to turn your antivirus off.
4. If you prefer not to run the installer, you can [build it yourself](#build-it-yourself).

If it happens with the latest version, [let me know here](https://github.com/f4r4on/granja-en-vivo/issues) with the name your antivirus gives.

### Requirements on Windows

| What | Version |
|---|---|
| Windows | 10 or 11, 64-bit |
| Stardew Valley for PC | 1.6.0 or later. Tested with 1.6.15; [what happens with others](#other-game-versions) |
| Internet connection | The first time, about 70 MB of tools, plus 42 MB of SMAPI if you don't have it. After that, only to look for new versions of the mod. There is also an [offline version](#without-internet) |

Nothing else to install. The installer uses copies of [Node.js](https://nodejs.org) and [.NET](https://dotnet.microsoft.com) from their official websites, without installing them. It keeps them in `%LOCALAPPDATA%\GranjaEnVivo` (about 70 MB); you can delete that folder whenever you like. The published mod contains no graphics or texts from the game: they are taken from the one you have installed.

### Update and remove

- **Updating the mod:** automatic. When the game starts, it checks this GitHub for a new version, installs it in the background and uses it the next time you play. It sends none of your data. Your settings and saves are kept. To turn it off, set `ActualizarSolo` to `false`.
- **Updating by hand:** open `Actualizar.exe`, in the mod folder, or the installer you already have.
- **When the game is updated:** the mod notices at startup and rebuilds the guide by itself.
- **Removing it:** open [Desinstalar-Granja-en-vivo.exe](https://github.com/f4r4on/granja-en-vivo/releases/latest/download/Desinstalar-Granja-en-vivo.exe) (the uninstaller), or the installer and click **Uninstall the mod…**. It shows what it will delete and asks whether to remove SMAPI too. It doesn't touch your saves, SMAPI's backups or other mods. If you remove SMAPI and use Steam, delete the line in the launch options afterwards: with it, Play doesn't work.

### Build it yourself

With SMAPI, Node.js 18+ and .NET Runtime 6+ installed, download the repository and run:

```powershell
powershell -ExecutionPolicy Bypass -File preparar.ps1
```

If it can't find the game, add `-Juego "C:\path\Stardew Valley"`.

## Steam launch options

By default Steam opens the game without mods. To make the **Play** button use SMAPI, keeping your achievements and play time:

1. In your Steam library, right-click **Stardew Valley → Manage → Browse local files**. The game folder opens: copy its path from the address bar.
2. Right-click **Stardew Valley → Properties → General → Launch Options**.
3. Paste this line, including the quotes, replacing the path with yours:

   ```text
   "C:\Program Files (x86)\Steam\steamapps\common\Stardew Valley\StardewModdingAPI.exe" %command%
   ```

4. Close the window and click **Play**. A SMAPI console with text opens before the game: that is normal, don't close it.

| If this happens | Try this |
|---|---|
| The game opens without the console or the panel | The line was not saved or something is missing: check the quotes and `%command%` |
| Nothing happens when you click Play | The path is wrong: check that `StardewModdingAPI.exe` is in that folder |
| You want to play without mods | Delete the line from the launch options |

- **GOG:** in Galaxy, **Manage installation → Configure → Custom executables**, and choose `StardewModdingAPI.exe`.
- **Vortex:** if you installed SMAPI with Vortex using symbolic links, double-clicking `StardewModdingAPI.exe` doesn't work. Open it from Vortex, Steam or a terminal.

## What it shows

- **To do today:** plants to water and to harvest, machines, animals, birthdays. It reminds you when the day changes, also inside the game, and again at 18:00 if something still needs watering.
- **Watering and energy:** how many plants you can water with the energy you have.
- **Money:** what you have, what the shipping bin will pay and tomorrow's total.
- **Crops:** how long each one needs and which won't be ready before the season changes.
- **What people need:** the “Help Wanted” request, special orders and your quests, with your progress.
- **Effects:** the ones you have, what they add and how long they last. If you get the Blessing Of The Butterfly, where the prismatic butterfly is.
- **Machines, animals and a chest search.**
- **Achievements:** all 49, with their requirements, how to get them, your progress and what is missing. Plus a list of easter eggs, hidden to avoid spoilers.
- **The full guide**, in sync with your save: prices, items, villagers, map, fish, museum, Community Center, quests, festivals and upgrades.

**“My farm” shortcut.** If the game is open with the mod, it opens the live panel; if not, your last save. If you delete it, it doesn't come back unless you delete `acceso-directo-creado.txt` from the mod folder.

**In-game buttons.** A little house opens the panel in your browser: it is in the bottom left corner of the title screen and after the last tab of the inventory.

**With the game closed.** It shows each save as it was the last time the game saved, along with the guide.

## Settings

SMAPI creates `config.json` in the mod folder the first time:

| Setting | Default | What it does |
|---|---|---|
| `Idioma` | `auto` | Language: `auto` (the game's), `en` or `es` |
| `Puerto` | `8732` | Port of the panel's address |
| `AbrirPanel` | `true` | Opens the browser when the game starts |
| `BotonesEnElJuego` | `true` | Shows the little house buttons |
| `AvisosEnElJuego` | `true` | Shows messages in the game when the day changes |
| `ActualizarSolo` | `true` | Looks for new versions of the mod at startup and installs them |
| `AdaptarAlJuego` | `true` | Rebuilds the guide if the game changes version |
| `HoraRecordatorio` | `1800` | Time of the second reminder; `0` turns it off |

## Limitations

- Not tested in multiplayer or on Linux. On macOS it still has to be tested with the real game. It does not work on consoles or mobile.
- The in-game buttons are made for the mouse; with a controller, the cursor doesn't snap to them.
- Achievements that only exist on Steam or GOG are not stored in the save: the mod works them out with the same conditions the game uses.
- The names of files, settings and code comments are in Spanish.

## With other mods

- **Items and villagers from other mods:** the mod finds them when a save loads and adds them to the guide, with their picture, price, birthday, home and tastes. They are marked “From another mod”.
- **What is not shown:** their routines, their events, where to get the items and plans of new places.
- **If another mod changes something that already existed** (a price, a taste), the guide still shows the original game's. The “Live” panel does use your save's data.
- **Tested with simulated content**, including a broken item, not with specific mods.

## Other game versions

- **Newer than 1.6.15:** the guide includes the new items, villagers and achievements it can read, and the mod is recompiled against your game.
- **Older (1.6.0 to 1.6.14):** the guide only has what exists in your version, and the matching SMAPI is installed.
- **Before 1.6:** it doesn't work, because the game stores its data differently.
- **If the game changes something the mod reads**, only that block fails: its card says it could not be read and everything else keeps working.
- **What was written by hand** (quests, tips and locations) doesn't update by itself: it needs a new version of the mod.
- **Tested with simulated versions**, not with real copies of other versions.

## Notice

Unofficial personal project, not affiliated with ConcernedApe. Stardew Valley, its graphics and its texts belong to ConcernedApe. The development notes are in the [Spanish README](README.md#desarrollo).
