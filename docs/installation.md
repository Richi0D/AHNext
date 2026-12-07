# Installation

## Requirements

| | |
|---|---|
| **KSP version** | 1.12.x |
| **Dependency** | [Toolbar Controller](https://github.com/linuxgurugamer/ToolbarControl/releases) |
| **Dependency** | [ClickThroughBlocker](https://github.com/linuxgurugamer/ClickThroughBlocker) |
| **Optional** | [Kerbalism](https://github.com/Kerbalism/Kerbalism): adds data rates (see [Kerbalism](kerbalism.md)) |

## Install with CKAN (recommended)

[CKAN](https://github.com/KSP-CKAN/CKAN/releases) is a mod manager for KSP. Download it from the link if you
don't have it yet, then search for **Antenna Helper Next** in CKAN and install it. CKAN installs the dependencies for you.

## Manual install

1. Download the latest `AntennaHelperNext.zip` from the
   [Releases page](https://github.com/Richi0D/AHNext/releases/latest).
2. Unzip it and copy the `AntennaHelperNext` folder into your KSP `GameData` folder.
3. Install **Toolbar Controller** and **ClickThroughBlocker** the same way.

When you are done, the folder should look like this:

```
Kerbal Space Program/
└── GameData/
    ├── AntennaHelperNext/
    │   ├── AntennaHelperNext.dll
    │   ├── Localization/
    │   ├── Shaders/
    │   └── Textures/
    ├── 000_ClickThroughBlocker/
    └── 001_ToolbarControl/
```

## Coming from the original Antenna Helper?

!!! warning "Remove the old mod first"
    Antenna Helper Next **replaces** the original *Antenna Helper*. The two cannot be installed together.
    Delete `GameData/AntennaHelper` (or uninstall it in CKAN) before you install this mod.

Your save games are safe. The mod does not change your vessels, and you can add or remove it at any time.

## Compatibility

Antenna Helper Next works with most mods, as long as they do not change how KSP calculates antenna range.

| Mod | Status |
|---|---|
| **RemoteTech** | :x: Not compatible. RemoteTech replaces stock CommNet. |
| **Kerbalism** | :white_check_mark: Supported, adds data rates |
| Parts mods that add antennas | :white_check_mark: Works. Their antennas are picked up automatically. |
| Planet packs | :white_check_mark: Works. Planets and DSN levels are read from the game. |
| Mods that change the range formula | :warning: Values may not match what the game uses |

## Languages

The mod is translated into English, German, Spanish, French, Italian, Japanese, Russian and
Simplified Chinese. It uses the language KSP is set to.

Want to add or improve a translation? The files are in `GameData/AntennaHelperNext/Localization/`.
Pull requests are welcome.
