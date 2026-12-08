# AntennaHelperNext – Review TODO

Code review findings (2026-12-08). Tick off as done.

---

## Bugs

- [x] **Active-connection bubble goes stale** – `AHFlight.cs` `CommNetUpdate`, `AHTrackingStation.cs` `CommNetUpdate`
  - `OnCommStatusChange` only fires on connected <-> disconnected. CommNet re-routes constantly (relay A -> relay B, relay -> direct DSN) without firing it, so `FirstHopBubble` / `directconnectedToHome` show an old route.
  - Fix: while map view is open, check `vessel.connection.ControlPath[0]` about once per second (throttled, see watcher section) and call `AHMapCircle.OnVesselChange()` when the first hop changes.

- [x] **Flight addon shuts itself down when the active vessel is destroyed** – `AHFlight.cs:215-219` `VesselDestroy`
  - `Destroy(this)` removes the toolbar button and the whole mod until the next scene load (e.g. a crash where the root part breaks off and KSP switches to the surviving piece, some docking orders).
  - Fix: call `ClearWatcherState(); GetActiveVessel();` instead of `Destroy(this)`. Also remove it from the ship list / relay bubbles like any other vessel.

- [x] **Save paths cached for the whole game session** – `AHShipList.cs:10-11`
  - `VABSavePath` / `SPHSavePath` are static fields, set once. Loading a different save without restarting KSP still lists the craft from the first save.
  - Fix: make them properties (`=> ShipConstruction.GetCurrentGameShipsPathFor(...)`) or compute them inside `UpdateShipLists`.

- [x] **Editor: incremental add misses children of symmetry copies** – `AHEditor.cs:131-165` `PartEvent` / `AddPartAndDescendants`
  - Symmetry copies are added but not their children (e.g. an antenna on a radial decoupler placed with 3x symmetry). Currently hidden because the per-frame watcher rebuilds everything anyway, so every attach is processed twice.
  - Fix: remove the incremental add/remove code (`AddPartAndDescendants`, `RemovePartAndDescendants`, `PartEvent`) and call `RefreshAntennas()` on `GameEvents.onEditorShipModified`. A full rebuild costs well under 1 ms, even on big craft.

---

## State watchers / update loops

- [x] **Editor watcher runs every frame, even with the window closed** – `AHEditor.cs:89-95, 192-210`
  - Currently 60–144+ runs per second. Each run creates a List per part (`FindModulesImplementing`). That is about 30k allocations per second for a 300-part craft at 100 FPS.
  - Fix: run only while `EditorMain` is visible and at most every 0.5 s (`Time.unscaledTime`). Call `RefreshAntennas()` in `ToolbarButtonOnTrue` so changes made while the window was closed are picked up.
  - The watcher is only needed for part-switch/tweakable changes; everything else is covered by `onEditorShipModified`.

- [x] **Flight watcher runs in FixedUpdate (about 50x per second, several times per frame when FPS is low)** – `AHFlight.cs:107-123, 251-284`
  - Move it to `Update()` with a 0.5 s throttle (`Time.unscaledTime`). It has nothing to do with physics.
  - The Kerbalism rate poll moves along with it (same throttle).
  - Optional: cache the `ModuleDeployableAntenna` / `ModuleDataTransmitter` lists in `GetActiveVessel()` instead of calling `FindPartModulesImplementing` twice per check.

- [x] **Replace the `UpdateVesselDataDelayed` coroutine with a dirty flag** – `AHFlight.cs:155-199`
  - Why the delay was needed: `onVesselCreate` fires while the vessel is still being created (parts, `vesselType`, `protoVessel`, CommNet node not ready), and `onVesselDocking` fires before the merge.
  - Hidden bug in the current code: if anything inside the coroutine throws, `vesselUpdateQueued` stays `true` forever and all later vessel changes in that flight are ignored. At minimum use `try/finally`.
  - Fix: event handlers only set `vesselListDirty = true` (or add the vessel to a `HashSet<Vessel> dirtyVessels`). The throttled `Update()` processes it:

    ```csharp
    if (Time.unscaledTime < nextVesselRefresh) return;   // throttle: at most every 0.5 s (real time)
    nextVesselRefresh = Time.unscaledTime + 0.5f;
    if (vesselListDirty)
    {
        vesselListDirty = false;   // reset first -> an exception can't lock it forever
        AHShipList.UpdateShipLists(doSavedShips: false);
        AHMapCircle.InitRelayBubbles();
        GetActiveVessel();
    }
    ```

  - Benefits: always waits at least one frame (KSP has finished the change), merges bursts (staging with lots of debris -> one rescan), can't get stuck, and gives one place for all updates (dock/undock/create/modify/destroy/CommNet first-hop check).
  - Use `onVesselWasModified` (fires after the part tree changed: dock, undock, decouple, part destroyed) + `onVesselCreate` + `onVesselDestroy` to set the flag. Optionally check the `...Complete` events (`onPartCoupleComplete`, `onPartDeCoupleComplete`, `onPartUndockComplete`), but confirm they exist in the KSP versions you support.
  - `VesselSwitch` can still call `GetActiveVessel()` right away (`onVesselChange` fires after the switch is complete).
  - Use separate timer variables (`nextVesselRefresh`, `nextWatcherCheck`) if the vessel refresh and the antenna watcher should run at different rates.
  - Optional (large saves, 200+ vessels): per-vessel updates via `dirtyVessels`. Refetch only those vessels and add/remove them in `FlightShipList` instead of a full `UpdateShipLists`. Ignore debris/EVA/flag/asteroid vessels directly in the handler. Keep a full rescan only for scene start / unexpected cases.

- [ ] **Avoid repeated module walks in `FetchAntennas`** – `AHAntennas.cs:58-79, 146-152`
  - `HasModuleImplementing` + `FindModuleImplementing` + `FindModulesImplementing` each walk the module list again, and the last one creates a new List.
  - Fix: one loop over `part.Modules` with `is ModuleDeployableAntenna` / `is ModuleDataTransmitter`.

---

## Performance

- [x] **`UpdateRanges` does too much for relay bubbles** (done via `AHRangeDetail` flag: Bubbles / Flight / Editor) – `AHAntennas.cs:296-326`, `AHMapCircle.cs:219-234`
  - For every relay it also recalculates planet signals and Kerbalism rates (with reflection calls). Relay bubbles only need the radius.
  - Fix: in the relay loop, compute the radius directly:
    `radius = AHUtil.GetMaxRange(shipAntennas.RelayPower, activePower) * AHUtil.SignalMultipliers[selectedSignalStrength];`

- [x] **Shared `AHShipAntennas` objects get overwritten (latent bug, no visible effect today)** – `AHFlight.cs:288-293`, `AHMapCircle.cs:176-234`
  - After `TriggerUpdate`, `FlightShipList[active]` and `ActiveShipAntennas` are the same object. If the active vessel is a relay, the relay loop calls `UpdateRanges` on it with its own power and overwrites the DSN-based values (`VesselRangesMax`, `RelayRangesMax`, `PlanetSignalStrengths`, ...).
  - No visible effect today: the UI only reads `KerbalismRates`, and those do not depend on the target power. Any future UI that shows ranges or planet signals in flight/TS would be wrong for relay vessels.
  - Fix: same as the item above. Don't call `UpdateRanges` on shared objects in the relay/first-hop code; compute the radius only.

- [x] **Kerbalism rates calculated inside OnGUI (editor planet window)** – `AHEditorWindows.cs:632-657`
  - 4 calculations per planet, each with reflection, for every GUI event (at least 2 per frame).
  - Fix: calculate them once in `UpdateRanges` / `UpdateCustomRange` and store them (e.g. next to `PlanetSignalStrengths`).

- [ ] **Every saved craft file is re-read on every editor / Tracking Station load** – `AHShipList.cs:33-83`
  - Noticeable hitch with hundreds of craft.
  - Fix: cache the results by file path + `File.GetLastWriteTimeUtc`; re-read only changed files.
  - Side effect to fix too: `Guid.NewGuid()` on every rescan loses the highlighted selection. Use a stable id (e.g. derived from the file path).

- [ ] **Full vessel rescan on every `onVesselCreate`** – `AHFlight.cs:165-199`
  - Every staging event that creates debris rescans all vessels, including unloaded ones. It is debounced, so this is low priority.
  - Possible fix: ignore debris/EVA/flag vessels in `Vesselcreated` before queueing the update.

- [ ] **Small GC items in OnGUI**
  - `AHUIStyling.DrawSeparator` creates a new `GUIStyle` on every call -> cache one static style.
  - The `List<float>` allocations in `AHEditorWindows.cs:74-98` are rebuilt on every GUI event.
  - Strings / `Localizer.Format` are built every OnGUI event -> cache the static localized strings.
  - `pointMat.SetColor("POINT_COLOR")` / `SetFloat("POINT_SIZE")` use string names -> cache with `Shader.PropertyToID`.

---

## 3D sphere visualization (AHMapCircle / AHParticleMesh / AHParticleUtil)

- [x] **Remove dead code**
  - `DefinedParticleMeshes.SmallCloud` and `LargeCloud` are never used (but `LargeCloud` still generates 50k points at startup).
  - `Lib.FastRandomFloat` is never used.

- [ ] **Don't decompose/rebuild matrices every frame** – `AHMapCircle.cs:318-397`
  - `UpdateMatrix` / `ToScaledSpace` pull position and scale out of a float `Matrix4x4` every frame and build it again.
  - Fix: store `Vector3d position` + `double radius` per bubble (small struct/class) and build only the scaled-space matrix in `Render()`.

- [x] **Skip bubbles with radius <= 0** – `AHMapCircle.cs:241-315`
  - Otherwise 20k points are drawn on one spot, which shows up as a bright dot (e.g. a first hop with no relay range).

- [ ] **A missing shader floods the log every frame** – `AHParticleUtil.cs:52-83`, `AHMapCircle.cs:49-55, 253-256`
  - If the bundle fails to load, `GetShader` throws and `Render` calls `LoadMat()` again on every frame for every camera.
  - Fix: try once, log once, set a "rendering disabled" flag.
  - Replace the obsolete `WWW` with `AssetBundle.LoadFromFile`.

- [x] **Exclude the active vessel from its own relay bubbles** – `AHMapCircle.cs:59-80`
  - In RELAY mode the active vessel gets a bubble measured against itself, which is meaningless.

- [ ] **(Bigger rework) Better sphere rendering**
  - The random points (`Random.onUnitSphere`) clump unevenly -> a Fibonacci sphere spreads points evenly, so 5–8k points look as good as 20k random ones (quick win).
  - Fixed 4 px points: zoomed out the sphere turns into a solid blob, zoomed in it looks sparse. With "All relays" and 30 relays: 600k points, each expanded to a quad by the geometry shader, with additive overdraw.
  - Alternative: one low-poly sphere mesh per bubble with a fresnel/rim shader (see-through in the middle, bright at the edge). Far cheaper, reads more clearly as a 3D boundary, needs no geometry shader (no Metal/OpenGL workaround in the bundle build).
  - Optional: draw the ring where the sphere crosses the active vessel's orbital plane.

---

## Accuracy / minor

- [ ] **Planet min distance formula** – `AHPlanetList.cs:18-24`
  - Currently `|PeR_home - PeR_target|`. Better:
    - outer planet: `max(0, target.PeR - home.ApR)`
    - inner planet: `max(0, home.PeR - target.ApR)`
  - For moons of the home planet, subtract the home radius (the DSN sits on the surface).

- [ ] **Redundant `Destroy(this)` in `OnDestroy`** – `AHFlight.cs:82`, `AHTrackingStation.cs:90`, `AHEditor.cs:85` (does nothing, remove).

- [ ] **`GetCommPathVessels` loops over `FlightShipList` to find a vessel by id** – `AHCommNet.cs:42-48`
  - Replace with `if (AHShipList.FlightShipList.ContainsKey(v)) vesselsOnPath.Add(v);`
