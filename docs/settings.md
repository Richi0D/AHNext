# Settings

## In-game settings

Settings are stored **per save game**. To change them:

1. Open your save.
2. Open the **Settings** from the pause menu (Esc) or the Space Center.
3. Click **Difficulty Options** and open the **Antenna Helper Next** tab.

<!-- ![Settings tab](images/settings/difficulty-settings.png) -->

| Option | Default | What it does |
|---|---|---|
| **Enable in the Editor** | on | Show the toolbar button in the VAB and SPH. |
| **Enable in the Tracking Station** | on | Show the toolbar button in the Tracking Station. |
| **Enable in Flight** | on | Show the toolbar button in the normal flight view. |
| **Enable in the MapView** | on | Show the toolbar button in the Map View during flight. |
| **Alternate skin** | off | Use Unity's plain default look instead of the KSP-style windows. |

!!! note "Changes need a scene change"
    New settings take effect the next time you enter that scene. For example, go back to the Space Center and
    into the VAB again.

!!! tip
    Turn **Enable in Flight** off and keep **Enable in the MapView** on to get the button only in the map,
    where the bubbles are.

## Toolbar

The toolbar button is managed by **Toolbar Controller**. You can choose to show it in the stock toolbar, in
Blizzy's toolbar, or in both, from Toolbar Controller's own settings.

## Window positions

You can drag every window anywhere. Their positions are saved in

```
GameData/AntennaHelperNext/Settings.cfg
```

!!! tip "A window is off-screen?"
    Close KSP and delete `Settings.cfg`. It is created again with the default positions on the next start.

## Settings that come from the game

These are not settings of the mod, but they change its numbers:

- **CommNet range modifier** (Difficulty Options → CommNet): scales all antenna power.
- **Tracking Station level**: sets your current DSN power.
