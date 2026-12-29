# Bag of Tricks for Tyranny

Edit your party's attributes and skills, adjust movement speeds, manage copper, and use combat and exploration cheats from an in-game menu. Press **Ctrl+F8** or **Numpad 0** to open it.

**[Download Bag of Tricks 3.0.0 for BepInEx 5](https://github.com/ramonomar/Tyranny-Bag-of-Tricks/releases/download/v3.0.0/BagOfTricks-3.0.0-BepInEx5.zip)** · [Release notes](https://github.com/ramonomar/Tyranny-Bag-of-Tricks/releases/tag/v3.0.0) · [Report an issue](https://github.com/ramonomar/Tyranny-Bag-of-Tricks/issues)

This unofficial community port continues the work of [ThatsItSirYoureLeaving](https://www.nexusmods.com/profile/ThatsItSirYoureLeaving) ([nikbola on GitHub](https://github.com/nikbola)), who created the [original Bag of Tricks](https://www.nexusmods.com/tyranny/mods/38) and started the BepInEx port. It is published with the original author's permission.

> [!WARNING]
> **Back up your saves before experimenting.** By default, **Numpad 1** immediately kills hostile enemies on the current map. This can affect quests. Deaths, character edits, and currency changes can persist through autosaves. Achievement unlocks can be permanent, even if you reload a save.

## Installation

You need **Tyranny on 64-bit Windows** and **BepInEx 5 for Unity Mono**. The plugin uses the copy of HarmonyX supplied with BepInEx. You do not need Unity Mod Manager or a .NET SDK to play.

1. Close Tyranny and open the folder containing `Tyranny.exe`.
2. If BepInEx is missing, extract `BepInEx_win_x64_5.4.23.6.zip` from the [BepInEx 5 release](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.6) into that folder. Check that `BepInEx\core\BepInEx.dll` exists.
3. Extract [`BagOfTricks-3.0.0-BepInEx5.zip`](https://github.com/ramonomar/Tyranny-Bag-of-Tricks/releases/download/v3.0.0/BagOfTricks-3.0.0-BepInEx5.zip) into the same folder. The plugin should be at `BepInEx\plugins\BagOfTricks\BagOfTricks.dll`. Keep only one copy of Bag of Tricks active.
4. Launch the game and press **Ctrl+F8**. If the menu does not appear, check `BepInEx\LogOutput.log` for `Bag of Tricks 3.0.0` and any errors that follow.

The menu, settings descriptions, and log messages are in English. The mod leaves the game's language unchanged. Drag the title bar to move the window. Opening the menu pauses the game when allowed.

## Default shortcuts

| Key | Action |
| --- | --- |
| Ctrl+F8 or Numpad 0 | Toggle the menu |
| Numpad 1 | Kill hostile enemies on the current map |
| Numpad 2 | Toggle god mode for the active party |
| Numpad 3 | Clear fog of war on the current map |
| Numpad 4 | Toggle party invisibility |
| Numpad 5 | Repeat the last copper adjustment, initially +500 |
| Esc | Cancel the current edit or confirmation. Otherwise, close the menu. |

In **Keybinds**, click a shortcut and press a new key. Press **Delete** to clear it. **Ctrl+F8** always remains available. The mod checks for duplicate shortcuts within its own menu. Avoid keys already used by Tyranny or other plugins. Gameplay shortcuts are suspended while the menu is open.

## Characters

Load a game, open **Characters**, and use the arrows to select an active party member. The six attributes stay visible on the left. Choose **General Skills** or **Magic Skills** on the right.

Click the number between **−** and **+** to select it, then type a whole number. The minimum is **1** for attributes and **0** for skills.

| Key | While editing a value |
| --- | --- |
| Tab | Apply the value and select the next number. |
| Shift+Tab | Apply the value and select the previous number. |
| Enter or Numpad Enter | Apply the value and leave the field. |
| Esc | Discard the current edit and keep the menu open. |

**Tab** moves down the attributes, then down the visible skills, and returns to **Might** after the last skill. **Shift+Tab** follows the same order in reverse. A mint underline marks the active field when the value is valid. You can type over the selected number immediately.

Click elsewhere in the menu to apply a value. The **Close** button applies a valid edit and closes the menu in one click. To discard the current edit and then close the menu, press **Esc** twice.

The game keeps the previous value while you type. A red underline marks invalid input. Empty, negative, fractional, or out-of-range entries revert to the previous value when you leave the field. The **−** and **+** buttons still adjust a value by one. If you just typed a valid number, they adjust that number.

- **General Skills** includes One-Handed Weapons, Unarmed Combat, Bows, Dual Wield, Magic Staff, Two-Handed Weapons, Athletics, Dodge, Lore, Parry, and Subterfuge.
- **Magic Skills** includes Control Atrophy, Control Emotions, Control Fire, Control Force, Control Frost, Control Gravelight, Control Illusions, Control Life, Control Lightning, Control Stone, and Control Vigor. **Tidecasting** also appears when you select Eb.

You can edit a magic skill even if the character has no experience in it. Raising the rank does not unlock a sigil. The editor shows base ranks, so the totals on the in-game character sheet can differ after attribute and equipment bonuses.

## Other controls

- **Cheats** lets you prevent party damage, stop enemies from targeting party members, or adjust the party's copper balance. Enter a negative whole number to remove copper. The optional telemetry filter blocks calls to `Game.OnlineServicesProvider_Paradox.SendTelemetry` while enabled. Other online services remain available.
- **Movement** accepts values from 0 to 25, with a period or comma as the decimal separator. Zero can prevent movement. **Reset** restores the game's control of that speed. The default settings are 8 for running, 4 for walking, and 2.5 for stealth.
- **Achievements** lets you search by title or description. The plugin reads the English achievement table from the game and includes fallback text for Bastard's Wound. It asks for confirmation before sending an unlock request. Your platform determines the result.
- **Logs** shows the last 100 events from the current session. See `BepInEx\LogOutput.log` for exception details.

Active party effects follow the group between maps and when companions join or leave. Continuous cheats and the telemetry filter start disabled.

## Settings and removal

BepInEx stores preferences for all playthroughs in `BepInEx\config\org.thatsitsiryoureleaving.plugins.bagoftricks.cfg`. The mod saves changes when you close the menu or use a shortcut.

To reset your preferences, close the game and rename the configuration file. To uninstall, remove the `BepInEx\plugins\BagOfTricks` folder. Uninstalling leaves existing saves and platform achievements unchanged.

## Build and offline verification

The plugin targets .NET Framework 3.5. The local build uses Tyranny 1.2.1 (build 0160), Unity 5.4.4p4, BepInEx 5.4.23.6, and HarmonyX 2.9.0.0. Both projects read dependencies from the local installation. The archives exclude all game and loader binaries.

Use a current .NET SDK and PowerShell 7. Run the following commands from the project directory, adjusting the installation path as needed.

```powershell
$game = Join-Path ${env:ProgramFiles(x86)} 'Steam\steamapps\common\Tyranny'
dotnet build .\BagOfTricks.csproj -c Release "-p:TyrannyDir=$game"
pwsh -NoProfile -File .\tests\Verify.ps1 -TyrannyDir $game
```

The first build may download .NET 3.5 reference assemblies from NuGet. The plugin is built at `bin\Release\net35\BagOfTricks.dll`. To build, verify, and package both ZIP files in `dist`, run `pwsh -NoProfile -File .\Package.ps1 -TyrannyDir $game`.

The verifier checks plugin discovery, assembly references, the Unity text editor overload, and the Harmony target. Simulated interactions cover all six menu pages, character selection, keybindings, party effects, and settings upgrades. The character tests cover typed values, buttons, transient focus loss, cancellation, and party changes. They exercise Tab and Shift+Tab through keyboard polling, text editor events, and both sources together, including missing release notifications. Test configuration files stay in `tests\obj`. These commands do not start Tyranny, install the plugin, or access saved games.

Offline checks cannot verify rendering in Unity, changes during real gameplay, runtime patching, or compatibility with other loaded plugins.

## Credits and license

[ThatsItSirYoureLeaving](https://www.nexusmods.com/profile/ThatsItSirYoureLeaving) ([nikbola](https://github.com/nikbola)) created Bag of Tricks for Tyranny and wrote both upstream projects.

- [Original mod on Nexus Mods](https://www.nexusmods.com/tyranny/mods/38)
- [Unity Mod Manager source](https://github.com/nikbola/Bag-of-Tricks)
- [Original BepInEx source](https://github.com/nikbola/BagOfTricks)

[ramonomar](https://github.com/ramonomar) maintains this community port. It extends the character editor with magic skills, direct numerical input, and keyboard navigation.

Distributed under the [MIT License](LICENSE). See the [third-party notices](Third-Party%20Notices.md) for attribution and dependency details.
