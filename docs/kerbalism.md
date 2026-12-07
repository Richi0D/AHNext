# Kerbalism

If [Kerbalism](https://github.com/Kerbalism/Kerbalism) is installed, Antenna Helper Next detects it
automatically. There is nothing to set up.

With Kerbalism, signal strength decides more than *connected or not*: it decides **how fast science data is
transmitted**. That is why the mod then also shows **data rates**.

![Kerbalism data rate](images/kerbalism/data-rate.png)

## Where data rates appear

Data rates are shown in parentheses in a dimmer color, e.g. `(505.1 B/s)`.

### Editor

<!-- ![Editor with Kerbalism data rates](images/kerbalism/editor.png) -->

- Under **Range at 100%**: the data rate at full signal.
- Under the **Vessel Ranges** and **Relay Ranges** of the signal bar: the data rate at 75%, 50% and 25% signal.
- In the [Signal Strength / Distance window](editor.md#signal-strength-distance-window): the data rate at each
  planet's closest and farthest distance, and at your custom distance.

### Tracking Station and Map View

| Field | Meaning |
|---|---|
| **Data rate cur.** | The rate Kerbalism reports for the selected vessel **right now**. |
| **Data rate calc.** | The calculated rate at the selected **Signal Strength Bubble**. For example, pick **25** to see the rate at the edge of the 25% bubble. |

## How exact is it?

In flight, **Data rate cur.** comes straight from Kerbalism.

All other values are **estimates**. They use Kerbalism's own settings (data rate damping and transmit
factor), but Kerbalism can also take other things into account, for example multiple hops or an antenna
that is turned off. Use them for planning and expect small differences in the real game.

Units go from `b/s` (bits) and `B/s` (bytes) up to `kB/s`, `MB/s` and so on. `n/a` means no
connection, or a data rate too small to show.
