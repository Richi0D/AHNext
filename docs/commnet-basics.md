# CommNet Basics

This page explains, in short, how KSP's CommNet works. You do not need it to use the mod, but it helps you
understand the numbers you see.

## Antenna types

| Type | What it does |
|---|---|
| **Direct** | Connects your vessel to the DSN or to a relay. Most small antennas are direct antennas. |
| **Relay** | Can also pass the signal of **other** vessels along. Only relay antennas turn a vessel into a relay. |
| **Internal** | The small built-in antenna of command pods and probe cores. Very short range. |
| **DSN** | The Deep Space Network: the ground stations on Kerbin. Its strength depends on your **Tracking Station level**. |

In the mod's windows you often see two columns or two buttons:

- **Vessel** / **All Antennas**: all antennas of the craft. This is what the craft uses for its **own** connection.
- **Relay** / **Relay Antennas**: only the relay antennas. This is what counts when the craft **relays** for other vessels.

## Antenna power

Every antenna has a **power** rating, shown in the part info (for example *2M*, *15G*). The mod shows
power with short suffixes:

| Suffix | Meaning | Example |
|---|---|---|
| k | thousand | 500k = 500,000 |
| M | million | 2M = 2,000,000 |
| G | billion | 15G = 15,000,000,000 |

Distances use the same suffixes: **km**, **Mm** (megameter = 1,000 km) and **Gm** (gigameter = 1,000,000 km).

!!! note "Difficulty setting"
    The CommNet **Range Modifier** in your game's difficulty settings scales antenna power. The mod
    applies it for you, so all numbers match your current save.

## Combining antennas

Putting several antennas on one craft makes it stronger, but **only if they are combinable**.

- **Combinable** antennas add up, with some loss. Two antennas are not twice as strong.
- **Non-combinable** antennas never add up. Only the single strongest one counts.
- If your strongest non-combinable antenna is stronger than all combinable antennas together, the game uses that one.

The editor window shows this as **Status: 3 of 5 combinable** and marks the strongest antenna with
**(C)** for combinable or **(NC)** for non-combinable.

??? info "The exact formula (for the curious)"
    $$
    P_{total} = P_{strongest} \cdot \left( \frac{\sum P}{P_{strongest}} \right)^{\bar{e}}
    $$

    $\sum P$ is the sum of all combinable antennas. $\bar{e}$ is their average *combinability exponent*,
    weighted by power (usually about 0.75).

## Range

The range of a link depends on **both** ends: your craft and the thing you connect to (DSN or relay).

$$
\text{Max Range} = \sqrt{P_{you} \cdot P_{target}}
$$

This is why the editor always asks you to **pick a target**. The same probe reaches much farther with the
level 3 DSN than with the level 1 DSN, or with a small relay.

## Signal strength

The signal is not "full or nothing". It drops as you get farther away and reaches 0% at **Max Range**.
The curve is S-shaped. You keep a strong signal for a long time, then it falls off quickly.

![Signal strength bar](images/basics/signal-bar.png)

| Signal | Reached at this share of Max Range |
|---|---|
| 100% (really 99%) | 5.9% |
| 75% | 32.6% |
| 50% | 50% |
| 25% | 67.4% |
| 0% | 100% (Max Range) |

So **half of the max range still gives you 50% signal**, while the last third of the range is weak.

??? info "The exact formula"
    With $x = 1 - \frac{distance}{\text{Max Range}}$:

    $$
    \text{signal} = (3 - 2x) \cdot x^2
    $$

## Relays and multiple hops

A probe far away does not need to reach Kerbin directly. It can connect to a **relay**, which then connects
onward to the DSN, possibly through more relays. Each link (hop) has its own range and signal strength.

The mod shows you the **first hop**: the first link from your vessel, either straight to the DSN or to the
relay that CommNet actually uses. See [Range Bubbles](range-visualization.md).
