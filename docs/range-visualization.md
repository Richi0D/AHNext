# Range Bubbles

In the Tracking Station and the Map View, the mod draws **3D bubbles** made of thousands of small dots.
Each bubble is a sphere around the **other end** of a link (the DSN or a relay).

> **If your vessel is inside the bubble, you have at least the selected signal strength to that station.**

![Bubbles in Map View](images/map-view/overview.png)

## Colors

The color tells you which signal strength the bubble shows. The colors are chosen to be readable for
color-blind players.

| Button | Color | Meaning |
|---|---|---|
| **100** | <span style="color:#00998a">■</span> teal green | Full signal (99%) |
| **75** | <span style="color:#59b3e6">■</span> light blue | At least 75% |
| **50** | <span style="color:#f2e640">■</span> yellow | At least 50% |
| **25** | <span style="color:#e69900">■</span> orange | At least 25% |
| **0** | <span style="color:#cc5400">■</span> reddish brown | Maximum range: any connection at all |

<!-- ![All five bubble sizes](images/map-view/bubble-colors.png) -->

## What the bubble size depends on

A bubble's size depends on **both** ends of the link:

- **DSN bubble**: your selected vessel's power and your DSN level. It is centered on your home planet.
- **Relay bubbles**: your selected vessel's power and that relay's relay power. They move with the relay.
- **First Hop bubble**: the link you are using right now.

So when you select a different vessel, **all bubbles change size**, because they always show what *that*
vessel can reach.

## Tips

!!! tip "Planning a relay network"
    1. Select one of your relays in the Tracking Station.
    2. Choose **Relay Antennas** and **Relay(s)**.
    3. The bubbles now show which other relays it can link to.
       Pick **25** or **50** instead of **0** to keep a safety margin.

!!! tip "Will my new probe work out there?"
    In the Tracking Station, choose **Editor Ships VAB** and pick the saved probe. Choose **DSN and Relay(s)**.
    Any place inside a bubble is a place where the probe will have a connection.

!!! tip "Too many bubbles?"
    In the [relay list](tracking-station-and-map-view.md#relay-list), click one relay to show only its bubble.

<!-- ![Relay network example](images/map-view/relay-network.png) -->

!!! note
    Bubbles are only drawn while the Antenna Helper Next window is open, and only in the map.
