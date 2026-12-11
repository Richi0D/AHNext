using System;
using System.Collections.Generic;
using UnityEngine;
using KSP.Localization;
using ToolbarControl_NS;
using CommNet;

namespace AntennaHelperNext
{
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class AHFlight : MonoBehaviour
    {
		public void Start()
		{
			if ((!HighLogic.CurrentGame.Parameters.CustomParams<AntennaHelperGameSettings> ().enableInFlight) 
			    && !HighLogic.CurrentGame.Parameters.CustomParams<AntennaHelperGameSettings> ().enableInMapView) {
				Destroy (this);
				return;
			}
			
			// Toolbar
			GameEvents.onGUIApplicationLauncherReady.Add(AddToolbarButton);
			GameEvents.onGUIApplicationLauncherDestroyed.Add(RemoveToolbarButton);			
			
			// get all flying
			AHShipList.UpdateShipLists(doSavedShips: false);
			// get all planets
			AHPlanetList.LoadPlanetList();
			
			// Cloud points
			DefinedParticleMeshes.Init(); // init mesh before circles!
			AHMapCircle.Init();
			
			// fetch active Vessel and Antennas
			AHMapCircle.inMapView = false;
			GetActiveVessel();	
			
			GameEvents.onVesselCreate.Add(Vesselcreated);
			//GameEvents.onVesselWasModified.Add (VesselModified); // fires also on docking and undocking
			GameEvents.onVesselDocking.Add(Vesseldocked);
			// GameEvents.onVesselsUndocking.Add(Vesselundocked);
			GameEvents.onVesselChange.Add (VesselSwitch);
			GameEvents.onVesselDestroy.Add (VesselDestroy);

			GameEvents.OnMapEntered.Add(EnteringMap);
			GameEvents.OnMapExited.Add(ExitingMap);
			
			GameEvents.onGameSceneSwitchRequested.Add(QuitEditor);
			
			// Hook into rendering (map camera may not exist yet, Update retries)
			cameraRenderer = AHMapCameraRenderer.Attach(cameraRenderer, ShouldRenderBubbles);

		}


		public void OnDestroy()
		{
			// Remove Hook into rendering
			AHMapCameraRenderer.Detach(cameraRenderer);
			cameraRenderer = null;
			
			// Toolbar
			GameEvents.onGUIApplicationLauncherReady.Remove (AddToolbarButton);
			GameEvents.onGUIApplicationLauncherDestroyed.Remove (RemoveToolbarButton);
			RemoveToolbarButton();
			
			GameEvents.onVesselCreate.Remove(Vesselcreated);
			// GameEvents.onVesselWasModified.Remove (VesselModified); // fires also on docking and undocking
			GameEvents.onVesselDocking.Remove(Vesseldocked);
			// GameEvents.onVesselsUndocking.Remove(Vesselundocked);
			GameEvents.onVesselChange.Remove (VesselSwitch);
			GameEvents.onVesselDestroy.Remove (VesselDestroy);

			GameEvents.OnMapEntered.Remove(EnteringMap);
			GameEvents.OnMapExited.Remove(ExitingMap);
			
			GameEvents.onGameSceneSwitchRequested.Remove(QuitEditor);
			// save positions and at last destroy the instance
			AntennaHelperSettings.Save();
			Destroy(this);
		}
		
		
		// renderer component on the map camera, draws the bubbles
		private AHMapCameraRenderer cameraRenderer;

		// Draw when Button is active (map view check is done in the renderer)
		private bool ShouldRenderBubbles()
		{
			return !FlightWindows.ContainsKey("FlightMain") || FlightWindows["FlightMain"].IsVisible;
		}
		
		
		// Update loop: events only set dirty flags, the work is done here, throttled and only
		// while the window is open (nothing is shown or drawn otherwise). Opening the window
		// processes everything that piled up while it was closed.
		private const float UpdateInterval = 0.5f;
		private float nextUpdate;
		private bool vesselListDirty;    // vessels created / docked: rescan all flight vessels
		private bool activeVesselDirty;  // active vessel switched / destroyed: refetch active vessel
		private int dirtyFrame = -1;     // frame the last flag was set, see SetDirty

		private static bool IsMainWindowVisible => FlightWindows["FlightMain"].IsVisible;

		public void Update()
		{
			cameraRenderer = AHMapCameraRenderer.Attach(cameraRenderer, ShouldRenderBubbles);
			if (!IsMainWindowVisible) return;
			if (Time.unscaledTime < nextUpdate) return;
			nextUpdate = Time.unscaledTime + UpdateInterval;
			ProcessUpdates();
		}

		private void SetDirty(ref bool flag)
		{
			flag = true;
			dirtyFrame = Time.frameCount;
		}

		private void ProcessUpdates()
		{
			// Events like onVesselCreate / onVesselDocking fire while KSP is still building / merging
			// the vessel. Wait at least one frame so the change is complete before reading it.
			bool activeRefreshed = false;
			if (Time.frameCount > dirtyFrame)
			{
				// reset flags before the work, so an exception can't lock them forever
				if (vesselListDirty)
				{
					vesselListDirty = false;
					activeVesselDirty = true;
					AHShipList.UpdateShipLists(doSavedShips: false);
					AHMapCircle.InitRelayBubbles();
				}
				if (activeVesselDirty)
				{
					activeVesselDirty = false;
					ClearWatcherState();
					GetActiveVessel(); // also rebuilds the comm path
					activeRefreshed = true;
				}
			}

			// CommNet re-routed (other first hop, relay <-> direct, connected <-> disconnected)
			if (!activeRefreshed && AHMapCircle.FirstHopChanged())
			{
				AHMapCircle.OnVesselChange();
			}

			// right after a refresh the watcher only records its baseline (antennas were just fetched)
			AntennaStateWatcher(triggerUpdate: !activeRefreshed);

			// Kerbalism antenna rate calculation lags a bit behind, so we poll it here
			if (KerbalismApi.usingKerbalism)
			{
				Vessel v = FlightGlobals.ActiveVessel;
				if (v != null)
				{
					AHMapCircle.ActiveShipAntennas.GetKerbalismRate(v);
				}
			}
		}
		
		private void EnteringMap ()
		{
			AHMapCircle.inMapView = true;
		}

		private void ExitingMap ()
		{
			AHMapCircle.inMapView = false;
		}		
		
		public void GetActiveVessel()
		{
			Vessel v = FlightGlobals.ActiveVessel;
			if (v != null)
			{
				AHMapCircle.activeVessel = (v.vesselName, v.id, v);
				AHMapCircle.ActiveShipAntennas = new AHShipAntennas(); // create new instance, otherwise we overwrite another one.
				AHMapCircle.ActiveShipAntennas.FetchAntennas(AHMapCircle.activeVessel.vessel.parts, false);
				AHMapCircle.selectedShipType = AHTargetType.FLIGHT;
				AHMapCircle.OnVesselChange();
			}
			else
			{
				AHMapCircle.activeVessel = (null, Guid.Empty, null);
				AHMapCircle.ActiveShipAntennas = new AHShipAntennas();
				AHMapCircle.selectedShipType = AHTargetType.DSN; // we just set it to DSN, because we don't have a vessel selected.
				AHMapCircle.OnVesselChange();
			}
		}

		private void Vesseldocked(uint v1, uint v2) => SetDirty(ref vesselListDirty);

		private void Vesselcreated(Vessel v) => SetDirty(ref vesselListDirty);

		// onVesselChange fires after the switch is complete
		private void VesselSwitch (Vessel v) => SetDirty(ref activeVesselDirty);

		private void VesselDestroy (Vessel v = null)
		{
			if (v == null || v == AHMapCircle.activeVessel.vessel) {
				// KSP switches to another vessel (if any) right after this; pick it up then
				SetDirty(ref activeVesselDirty);
				if (v == null) return;
			}
			// remove right away, not deferred: a destroyed vessel must not stay in the
			// relay bubbles, they read its position every rendered frame
			AHShipList.RemoveVessel(v.id);
			AHMapCircle.InitRelayBubbles();
		}

		public void QuitEditor (GameEvents.FromToAction<GameScenes, GameScenes> eData)
		{
			AntennaHelperSettings.Save();
			foreach (var win in FlightWindows.Keys)
				WindowInfo.CloseWindow(win, FlightWindows);
		}
		
		
		// watch for antenna state changes and update the list of antennas
		private readonly Dictionary<ModuleDeployableAntenna, ModuleDeployablePart.DeployState> lastStates =
			new Dictionary<ModuleDeployableAntenna, ModuleDeployablePart.DeployState>();
		private double lastTotalAntennaPower = -1;

		public void AntennaStateWatcher(bool triggerUpdate = true)
		{
			Vessel vessel = AHMapCircle.activeVessel.vessel;
			if (vessel == null) return;

			// one pass over all modules: deploy states and total antenna power
			// (FindPartModulesImplementing would allocate a new list on every check)
			bool changed = false;
			double totalPower = 0;
			foreach (Part part in vessel.parts)
			{
				foreach (PartModule module in part.Modules)
				{
					if (module is ModuleDeployableAntenna antenna)
					{
						var currentState = antenna.deployState;
						if (lastStates.TryGetValue(antenna, out var prevState) && prevState != currentState)
							changed = true;
						lastStates[antenna] = currentState;
					}
					else if (module is ModuleDataTransmitter transmitter)
					{
						totalPower += transmitter.antennaPower;
					}
				}
			}

			if (Math.Abs(totalPower - lastTotalAntennaPower) > 0.01)
			{
				lastTotalAntennaPower = totalPower;
				changed = true;
			}

			// several antennas can change at once: update only once
			if (changed && triggerUpdate)
				TriggerUpdate();
		}
		
		private void TriggerUpdate()
		{
			AHMapCircle.ActiveShipAntennas.FetchAntennas(AHMapCircle.activeVessel.vessel.parts, false);
			if (AHShipList.FlightShipList.ContainsKey(AHMapCircle.activeVessel.vessel))
			{
				AHShipList.FlightShipList[AHMapCircle.activeVessel.vessel] = AHMapCircle.ActiveShipAntennas;
			}
			AHMapCircle.UpdateBubbleRanges();
		}
		
		public void ClearWatcherState()
		{
			lastTotalAntennaPower = -1;
			lastStates.Clear();
		}		
		
        #region GUI
        // window positions
        public static readonly Dictionary<string, WindowInfo> FlightWindows = new Dictionary<string, WindowInfo>()
        {
	        { "FlightMain", new WindowInfo(
		        835862,
		        new Rect(AntennaHelperSettings.WindowPositions["flight_main_window_position"], new Vector2(250, 150)),
		        AHTrackingStationWindows.MainWindow,
		        Localizer.Format ("#autoLOC_AH_0001"),
		        saveKey:"flight_main_window_position")
	        },
	        { AHTrackingStationWindows.RelayListWindowName, new WindowInfo(
		        724520,
		        new Rect (new Vector2 (
				        AntennaHelperSettings.WindowPositions["flight_main_window_position"].x-260,
				        AntennaHelperSettings.WindowPositions["flight_main_window_position"].y)
			        , new Vector2 (260, 200)),
		        AHTrackingStationWindows.RelayListWindow,
		        Localizer.Format ("#autoLOC_AH_0118"),
		        parentWindow: "FlightMain",
		        minHeight: 100,
		        lockDragToParent: true,
		        lockLower: false,
		        lockBottom: true
		        )
	        }
        };
        
		public void OnGUI ()
		{
			WindowInfo.onGuiWindow(FlightWindows);		
		}
		#endregion	
		
		#region ToolbarButton
		private ToolbarControl toolbarControl;
		internal const string MODID = "AntennaHelper_NS";
		internal const string MODNAME = "#autoLOC_AH_0001";
		private void AddToolbarButton ()
		{
			KSP.UI.Screens.ApplicationLauncher.AppScenes scenes = 
				KSP.UI.Screens.ApplicationLauncher.AppScenes.FLIGHT 
				| KSP.UI.Screens.ApplicationLauncher.AppScenes.MAPVIEW;

			if (!HighLogic.CurrentGame.Parameters.CustomParams<AntennaHelperGameSettings> ().enableInFlight) {
				scenes = KSP.UI.Screens.ApplicationLauncher.AppScenes.MAPVIEW;
			}
			if (!HighLogic.CurrentGame.Parameters.CustomParams<AntennaHelperGameSettings> ().enableInMapView) {
				scenes = KSP.UI.Screens.ApplicationLauncher.AppScenes.FLIGHT;
			}			
			
			
			toolbarControl = gameObject.AddComponent<ToolbarControl> ();

			toolbarControl.AddToAllToolbars (
				ToolbarButtonOnTrue,
				ToolbarButtonOnFalse,
				scenes,
				MODID,
				"823779",
				"AntennaHelperNext/Textures/icon_dish_on",
				"AntennaHelperNext/Textures/icon_off",
				"AntennaHelperNext/Textures/icon_dish_on_small",
				"AntennaHelperNext/Textures/icon_dish_off_small",
				Localizer.Format (MODNAME));
		}

		private void RemoveToolbarButton ()
		{
			foreach (var win in FlightWindows.Keys)
				WindowInfo.CloseWindow(win, FlightWindows);

			if (toolbarControl != null) {
				toolbarControl.OnDestroy ();
				Destroy (toolbarControl);
			}
		}

		private void ToolbarButtonOnTrue ()
		{
			WindowInfo.ShowWindow("FlightMain", FlightWindows);
			// pick up everything that changed while the window was closed, right away
			// (not on the next tick, so the first drawn frame is already up to date)
			activeVesselDirty = true;
			ProcessUpdates();
			nextUpdate = Time.unscaledTime + UpdateInterval;
		}

		private void ToolbarButtonOnFalse ()
		{
			foreach (var win in FlightWindows.Keys)
				WindowInfo.CloseWindow(win, FlightWindows);
		}
		#endregion		        
        
    }
}