<h1 align="center">BHL Enemy Spawner</h1>

<p align="center">Fight any enemy or boss in <a href="https://store.steampowered.com/app/1122490">Battleheart Legacy</a>, whenever you like.</p>

<p align="center">
  <img src="screenshots/list.png" alt="The list of enemies, sorted into goblins, humans, undead, beasts, monsters and bosses" width="600">
</p>

<h2>👀・What it does</h2>

Press <kbd>F9</kbd> in a level and click an enemy. It appears next to you, and one more with every click. "Go to the arena" takes you to a place where nobody else is in the way.

Townspeople can't be hurt while spawned enemies are around, because the game never brings them back, not even shopkeepers. If you want it dangerous, switch on Crazy Mode in the game's options.

<p align="center"><img src="screenshots/fight.png" alt="A boss next to the hero" width="600"></p>

<h2>⚙️・Settings</h2>

Change them in [BHL Mod Manager](https://github.com/Master3307/BHL-Mod-Manager), or in the file of this mod in `BepInEx/config`.

| Setting | At first | |
| :--- | :---: | :--- |
| Key | F9 | Opens and closes the list. |
| Drop loot | On | Spawned enemies drop gold and items like all others. |
| Give experience | On | Spawned enemies give experience like all others. |
| Protect townspeople | On | Nobody friendly can be hurt while spawned enemies are around. The game never brings the dead back, not even shopkeepers. Crazy Mode in the game's options switches this protection off. |
| Distance | 8 | How far from you they appear. |
| Most at once | 30 | Too many slow the game down. |

<h2>📦・Install</h2>

**The easy way:** `Battleheart-Legacy-Mods.zip` from [the mod manager's releases](https://github.com/Master3307/BHL-Mod-Manager/releases) has an installer for Windows, Linux and Steam Deck, with this mod and all others from the family.

**By hand:** with [BepInEx 5](https://github.com/BepInEx/BepInEx/releases) (32-bit, `win_x86`) in the game folder, put `BHLEnemySpawner.dll` and `BHLLibrary.dll` from [BHL Library](https://github.com/Master3307/BHL-Library) into `BepInEx/plugins`.

To remove the mod, use the mod manager or delete the file. Your saves keep working.

<h2>🧩・More</h2>

- **[All mods](https://github.com/Master3307/BHL-Mod-List)**: every mod for the game, with pictures of what they do
- **[Mod Manager](https://github.com/Master3307/BHL-Mod-Manager)**: install, update and set up mods inside the game
- **[Library](https://github.com/Master3307/BHL-Library)**: the shared engine behind the mods
- **[Modding guide](https://bhl-modding-guide.master3307.org)**: play with mods or make your own, step by step

<h2>🔨・Build</h2>

With the [.NET SDK](https://dotnet.microsoft.com/download) installed, and the folder of [BHL Library](https://github.com/Master3307/BHL-Library) next to this one:

```sh
dotnet build -c Release
```

You find the mod in `bin/Release/net35`.

<h2>❕・Credits</h2>

Battleheart Legacy is made by Mika Mobile. This is a fan mod, not made or supported by them, and it contains no game files. The mod is vibecoded with [Claude AI](https://claude.com/claude-code) and released under the [MIT License](LICENSE).
