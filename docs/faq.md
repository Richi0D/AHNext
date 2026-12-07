# FAQ & Troubleshooting

## Ranges and numbers

??? question "My vessel shows 0 power or 0 range in flight"
    Your antennas are probably **retracted**. In the Tracking Station and in flight, only deployed antennas
    count. Check **Antennas ready**. It should show e.g. *3 of 3*.

??? question "Relay Power is 0, but my craft has antennas"
    Only **relay** antennas count as relay power. Direct antennas (like the Communotron 16) give your craft a
    connection, but do not make it a relay.

??? question "The editor says I have range, but in flight I have no connection"
    - Did you pick the right **target** in the editor? The default is your current DSN level.
    - Are all antennas deployed in flight?
    - Is a planet or moon blocking the line of sight? The mod shows range, not line of sight.

??? question "The numbers do not match another tool or the wiki"
    The mod applies your save's **CommNet range modifier** and the real **combining** rules. Tools that ignore
    these show different values. If you use a mod that changes the range formula, the values can also differ.

??? question "Why does half the range still give 50% signal?"
    That is how CommNet's signal curve works. See [Signal strength](commnet-basics.md#signal-strength).

## Lists and windows

??? question "My saved craft does not appear in the VAB/SPH list"
    - Only crafts of the **current save** are listed (`saves/<your save>/Ships/VAB` or `Ships/SPH`, including subfolders).
    - As an editor **target**, only crafts with **relay** antennas are listed.
    - The list is read when you enter the scene. Leave and re-enter to refresh it.

??? question "My relay does not appear in the In-Flight Ships or relay list"
    Only vessels with deployed **relay** antennas are listed. Debris, EVA kerbals, flags and asteroids are ignored.

??? question "I don't see any bubbles"
    - The Antenna Helper Next window must be **open**.
    - Bubbles are only drawn in the **Map View** or the **Tracking Station**.
    - Check that a vessel is selected.
    - **First Hop** shows nothing if the vessel has no connection.
    - **Relay Antennas** shows nothing if the selected vessel has no relay antennas.

??? question "A window disappeared off the screen"
    Close KSP and delete `GameData/AntennaHelperNext/Settings.cfg`. See [Settings](settings.md#window-positions).

??? question "The toolbar button is missing"
    Check that the scene is enabled in the [settings](settings.md), and that **Toolbar Controller** and
    **ClickThroughBlocker** are installed.

## Compatibility

??? question "Does it work with RemoteTech?"
    No. RemoteTech replaces CommNet with its own system.

??? question "Does it work with planet packs?"
    Yes. Planets, moons and DSN levels are read from the game.

## Reporting a bug

Please open an issue on [GitHub](https://github.com/Richi0D/AHNext/issues) and include:

1. What you did, what you expected, and what happened.
2. Your KSP version and the Antenna Helper Next version.
3. Your log file, `KSP.log`, from the KSP main folder. The mod's lines start with `[AH]`.
4. A screenshot, if it helps.

## Feedback and ideas

Feedback is always welcome, not only bug reports. If something is unclear, missing from this guide, or you
have an idea for a new feature, open an [issue on GitHub](https://github.com/Richi0D/AHNext/issues).
