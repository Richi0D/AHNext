# Tracking Station & Map View

In the Tracking Station and in flight, the mod looks at vessels that are **already flying**, and draws
[range bubbles](range-visualization.md) in space.

Both scenes use the same window, so they are described together. The differences are listed
[at the end](#differences-between-tracking-station-and-flight).

![Tracking Station overview](images/tracking-station/overview.png)

Open the window with the **Antenna Helper Next** toolbar button. While it is open, the bubbles are drawn.
Close it and they disappear.

---

## Selecting a vessel

=== "Tracking Station"

    - **Flying vessel**: click a vessel in the *Tracked Objects* list, or focus it on the map.
    - **Craft that has not flown yet**: click **Editor Ships VAB** or **Editor Ships SPH** and pick a saved
      craft. You will see how its antennas would reach the DSN and your existing relays.

    If nothing is selected, the window says *"Select a Flying Vessel, or open the Editor Ship List"*.

=== "Flight"

    The selected vessel is always your **active vessel**. When you switch vessels, the window follows.

---

## Vessel information

| Field | Meaning |
|---|---|
| **Selected Vessel** | Name of the vessel the window is showing. |
| **Total Power** | Combined power of all **deployed** antennas. |
| **Relay Power** | Combined power of the deployed **relay** antennas. 0 = this vessel is not a relay. |
| **Antennas ready** | Deployed antennas out of all antennas, e.g. *2 of 3*. |
| **Data rate cur.** | Only with [Kerbalism](kerbalism.md): the vessel's current transfer rate. |

!!! warning "Retracted antennas do not count"
    Here, unlike in the editor, retracted antennas are **not** counted. If **Antennas ready** shows
    *1 of 3*, deploy your antennas to get full power and range.

---

## Bubble controls

<!-- ![Map View controls](images/map-view/controls.png) -->

These controls only appear while you are in the map.

### All Antennas / Relay Antennas

Chooses which power of the selected vessel is used for the bubble size.

- **All Antennas**: the vessel's normal connection. Use this for probes, landers and crewed ships.
- **Relay Antennas**: only its relay antennas. Use this when the selected vessel is a relay and you want to see
  how far it can pass signals along to other relays.

### Signal Strength Bubble

Pick **0**, **25**, **50**, **75** or **100**. The bubbles show the area where you get **at least** this much
signal. **0** shows the maximum range. See [Range Bubbles](range-visualization.md) for the colors.

### Circle type

| Button | What is drawn |
|---|---|
| **First Hop** | One bubble around the first link CommNet **actually uses** right now: the DSN if you are connected directly, otherwise the relay you connect through. Only for flying vessels that are connected. |
| **DSN** | One bubble around your home planet: your range to the DSN. |
| **Relay(s)** | One bubble around every relay: your range to each relay. Opens the [relay list](#relay-list). |
| **DSN and Relay(s)** | Both of the above. Opens the [relay list](#relay-list). |

!!! tip
    If you pick a craft from **Editor Ships VAB/SPH**, **First Hop** switches to **DSN**, because a craft that has
    not flown yet has no real connection.

---

## Relay list

<!-- ![Relay list](images/map-view/relay-list.png) -->

With **Relay(s)** or **DSN and Relay(s)** active, a list of all your relays opens next to the main window.

- **All Relays**: show a bubble for every relay (default).
- **Click a relay** to show only that relay's bubble. This is useful when bubbles overlap.
- Each entry shows the relay's power and the **signal strength** between it and your selected vessel.
  The list is sorted from the strongest signal down and refreshes every 2 seconds.
- **[in use]** marks the relay CommNet is currently using as your first hop.

---

## Differences between Tracking Station and flight

| | Tracking Station | Flight |
|---|---|---|
| Selected vessel | Any vessel you click, or a saved craft | Your active vessel |
| Editor ships (VAB/SPH) | :white_check_mark: | :x: |
| Bubbles | :white_check_mark: | Only in Map View |
| Window outside Map View | n/a | Shows vessel information only |

In flight you can turn the toolbar button off for the normal flight view and keep it for the Map View only. See
[Settings](settings.md).

![Map View in flight](images/map-view/overview.png)
