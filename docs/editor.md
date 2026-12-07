# Editor (VAB / SPH)

In the editor you check your antennas **while you build**, before the craft ever leaves the pad.

Open the window with the **Antenna Helper Next** toolbar button. Click it again to close all windows.

![Editor overview](images/editor/overview.png)

!!! info "Retracted antennas count in the editor"
    In the editor, every antenna is counted, even if it is retracted. The mod assumes you will deploy it.
    In flight only **deployed** antennas count (see [Tracking Station & Map View](tracking-station-and-map-view.md)).

!!! warning "Reflector antennas (e.g. Near Future Exploration)"
    Some mods add **reflector dishes** that work together with a feed antenna. These mods calculate the
    antenna power themselves. The power is only counted and calculated correctly when, **in the editor**:

    - the reflector and the feed antenna are **extended**, and
    - the feed antenna has a clear **line of sight** to the reflector.

    Extend them in the editor before you read the values in the Antenna Helper Next window.

The numbers update automatically when you add, remove or move parts, and on undo and redo.

---

## Main window

![Editor main window](images/editor/main-window.png)

### Target

| Field | Meaning |
|---|---|
| **Pick A Target** | Opens the [target window](#pick-a-target). |
| **Current target** | What your ranges are calculated against. By default this is your current DSN level. |
| **Target Power** | Antenna power of the target. |

### Your craft

The window has two columns:

- **Vessel**: all antennas of the craft. This is the craft's own connection.
- **Relay**: only relay antennas. This is how well the craft works as a relay for others.

| Field | Meaning |
|---|---|
| **Status** | How many of the antennas can be combined, e.g. *3 of 5 combinable*. |
| **Strongest** | The strongest single antenna. **(C)** = combinable, **(NC)** = non-combinable. |
| **Power** | Total power of all antennas together (see [Combining antennas](commnet-basics.md#combining-antennas)). |
| **Max Range** | The farthest distance at which you still have a connection to the target (0% signal). |
| **Range at 100%** | Up to this distance you have full signal. |

### Signal bar

The colored bar shows how the signal drops with distance, from 100% on the left to 0% on the right.

- The numbers **above** the bar are the **Vessel Ranges**: the distance at which your signal drops to 75%, 50% and 25%.
- The numbers **below** the bar are the **Relay Ranges**: the same for relay antennas only.

!!! example "Example"
    *Vessel Ranges* `245Mm | 376Mm | 506Mm` means: up to 245 Mm you have at least 75% signal, up to 376 Mm
    at least 50%, and up to 506 Mm at least 25%.

### Signal Strength / Distance

This button opens the [planet window](#signal-strength-distance-window).

---

## Pick A Target

![Pick A Target window](images/editor/target-window.png)

Choose what your craft has to connect to.

### DSN levels

One button per Tracking Station level, with its power, e.g. **DSN Level 2 (40G)**.
Your **current** level is marked with `** **`.

Pick a higher level to see how an upgrade would help.

### In-Flight Ships

![In-Flight Ships list](images/editor/target-in-flight.png)

Lists every **relay** vessel that is flying in your current save, with its relay power.
Pick one to see whether your new craft will be able to connect to it, for example a lander that should talk
to a relay in orbit.

!!! note
    Only antennas that are **deployed** on the flying relay count. If a relay shows lower power than
    expected, check that its antennas are extended.

### VAB / SPH

Lists your **saved crafts** (from the VAB or SPH folder of the current save) that have relay antennas.
Use this to plan a craft **and** the relay it will use at the same time, before either has flown.

!!! note
    Crafts in subfolders of `Ships/VAB` and `Ships/SPH` are listed too.

### Antenna Parts

![Antenna Parts picker](images/editor/target-parts.png)

Build a "virtual" relay out of antenna parts. Use **+** and **-** to add or remove antennas. The total power
is calculated as if they were all on one relay craft.

This is the quickest way to answer *"How many RA-2 antennas does my relay need?"* without building it.
Only relay antennas are listed.

---

## Signal Strength / Distance window

![Signal Strength / Distance window](images/editor/planet-window.png)

This window shows the signal you get **at each planet**, against your current target.

| Column | Meaning |
|---|---|
| **Planet/Moon** | Planets of your star and moons of your home planet. |
| **Vessel Signal Strength: Min / Max** | Signal with all antennas, at the planet's **closest** and **farthest** distance from home. |
| **Relay Signal Strength: Min / Max** | The same with relay antennas only. |

The closest and farthest distances are simple estimates from the orbits. For moons of your home planet
they are the moon's periapsis and apoapsis. For other planets they are the closest possible and the farthest
possible distance between the two orbits.

!!! example "Reading the table"
    `Duna   45.20%   0.00%` means: when Duna is closest to Kerbin you have 45% signal, but when it is on the
    other side of the Sun you lose the connection. You need a stronger antenna or a relay.

### Check the signal at any distance

At the bottom of the window:

1. Type a distance **in meters** into the field.
2. Click **Math !**.
3. The signal for **Vessel** and **Relay** appears next to it.
