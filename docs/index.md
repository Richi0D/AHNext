# Antenna Helper Next

**Antenna Helper Next** shows you how far your antennas reach, and how strong your signal will be,
**before** you launch and **while** you fly.

KSP's CommNet only tells you whether you have a connection right now. This mod answers the questions you
have while planning:

- *Will this probe still have a signal at Duna?*
- *Is this relay strong enough to reach my lander on the far side of the Mun?*
- *Where do I need to put my relay satellites?*

![Editor windows](images/editor/overview.png)

## What it does

| Where | What you get |
|---|---|
| **Editor (VAB / SPH)** | Combined antenna power, maximum range and signal strength of the craft you are building, against the DSN, a relay in flight, a saved craft or a set of antenna parts. Also a table of the signal you get at every planet. |
| **Tracking Station** | 3D range bubbles around the DSN and your relays for any vessel in flight, or for a craft that has not flown yet. |
| **Flight / Map View** | The same bubbles and information for your active vessel. |
| **With Kerbalism** | The data rate (transfer speed) for each signal strength. |

## Quick start

1. Install the mod and its dependencies ([Installation](installation.md)).
2. Build a probe in the VAB and click the **Antenna Helper Next** button in the toolbar.
3. Click **Pick A Target** and choose your current **DSN Level**.
4. Read **Max Range** and the colored signal bar. Open **Signal Strength / Distance** to see the signal you get at each planet.
5. Launch, open the **Map View** and click the toolbar button again to see your range bubbles.

!!! tip "New to CommNet?"
    Read [CommNet Basics](commnet-basics.md) first. It explains antenna power, relays and signal strength in
    a few minutes, and the rest of this guide will make much more sense.

## Where to go next

- [Installation](installation.md): requirements and compatibility
- [CommNet Basics](commnet-basics.md): how ranges are calculated
- [Editor](editor.md): plan antennas while you build
- [Tracking Station & Map View](tracking-station-and-map-view.md): check vessels that are already flying
- [Range Bubbles](range-visualization.md): how to read the 3D spheres
- [FAQ & Troubleshooting](faq.md)

## Credits

Antenna Helper Next is a complete rework of the original
[Antenna Helper](https://github.com/Li0n-0/Antenna-Helper) by **Li0n-0**, later maintained by
[linuxgurugamer](https://github.com/linuxgurugamer/Antenna-Helper).
The 3D bubble shader and the idea for it come from [Kerbalism](https://github.com/Kerbalism/Kerbalism).
