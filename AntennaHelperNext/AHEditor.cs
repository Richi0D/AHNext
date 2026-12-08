using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using KSP.Localization;
using ToolbarControl_NS;
using ClickThroughFix;
using KSP.UI.Screens;

namespace AntennaHelperNext
{
    [KSPAddon(KSPAddon.Startup.EditorAny, false)]
    public class AntennaHelperEditor : MonoBehaviour
    {
	    
	    // Editor variables for GUI
	    public static float trackingStationLevel;
	    // Target variables
	    public static (string targetName, Guid targetID, double targetPower, AHTargetType targetType) selectedTarget = ("", Guid.Empty, 0, AHTargetType.DSN);
	    // Vessel variables
	    public static AHShipAntennas EditorShipAntennas = new AHShipAntennas();
	    public static AHShipAntennas EditorAntennasPicker = new AHShipAntennas();
	    public static (double customDistance, double customVesselSignal, double customRelaySignal) EditorCustomRange = (0, 0, 0);
	    
        // Start is called before the first frame update
        public void Start()
        {
            if (!HighLogic.CurrentGame.Parameters.CustomParams<AntennaHelperGameSettings>().enableInEditor)
            {
                Destroy(this);
                return;
            }
            
            // init editor variables for GUI
            trackingStationLevel = ScenarioUpgradeableFacilities.GetFacilityLevel (SpaceCenterFacility.TrackingStation);
            double targetPower = GameVariables.Instance.GetDSNRange (trackingStationLevel);
            string targetName = Localizer.Format ("#autoLOC_AH_0015") + " " + (int)(trackingStationLevel * 2 + 1);
            selectedTarget = (targetName, Guid.Empty, targetPower, AHTargetType.DSN);
            
            // Toolbar
            GameEvents.onGUIApplicationLauncherReady.Add (AddToolbarButton);
            GameEvents.onGUIApplicationLauncherDestroyed.Add (RemoveToolbarButton);
            
            // get all flying and editor vessels
            AHShipList.UpdateShipLists(editorOnlyRelayShips: true);
            AHShipList.GetAntennaPartList();
            // get all planets
            AHPlanetList.LoadPlanetList();            
            
            // fetch Antennas
            EditorShipAntennas.FetchAntennas(EditorLogic.fetch.ship.Parts, true);
            EditorShipAntennas.UpdateRanges(selectedTarget.targetPower);
			
            // attach editor logic to each event
            GameEvents.onEditorLoad.Add (VesselLoad);
            GameEvents.onEditorShipModified.Add (ShipModified);
            GameEvents.onEditorPodPicked.Add (PodPicked);
            GameEvents.onEditorPodDeleted.Add (PodDeleted);
            GameEvents.onEditorUndo.Add (EditorUndo);
            GameEvents.onEditorRedo.Add (EditorUndo);
            
            GameEvents.onGameSceneSwitchRequested.Add (QuitEditor);
            
        }
        
        // onDestroy is called when the instance is being destroyed
        public void OnDestroy ()
        {
	        // Toolbar
            GameEvents.onGUIApplicationLauncherReady.Remove (AddToolbarButton);
            GameEvents.onGUIApplicationLauncherDestroyed.Remove (RemoveToolbarButton);
            RemoveToolbarButton();

	        // remove editor logic from each event
            GameEvents.onEditorLoad.Remove (VesselLoad);
            GameEvents.onEditorShipModified.Remove (ShipModified);
            GameEvents.onEditorPodPicked.Remove (PodPicked);
            GameEvents.onEditorPodDeleted.Remove (PodDeleted);
            GameEvents.onEditorUndo.Remove (EditorUndo);
            GameEvents.onEditorRedo.Remove (EditorUndo);
            
            GameEvents.onGameSceneSwitchRequested.Remove (QuitEditor);
            // save positions and at last destroy the instance
			AntennaHelperSettings.Save();
            Destroy(this);
        }
        
        
        private void Update()
        {
	        if (HighLogic.LoadedSceneIsEditor && IsMainWindowVisible)
	        {
		        EditorAntennaStateWatcher();
	        }
        }

        private static bool IsMainWindowVisible => EditorWindows["EditorMain"].IsVisible;
        
        public void QuitEditor (GameEvents.FromToAction<GameScenes, GameScenes> eData)
        {
	        AntennaHelperSettings.Save();
	        foreach (var win in EditorWindows.Keys)
		        WindowInfo.CloseWindow(win, EditorWindows);
        }
        
        // All editor events just trigger a full rebuild (cheap, < 1 ms even on big craft).
        // While the window is hidden nothing is shown, so skip the work; ToolbarButtonOnTrue refreshes on open.
        public void VesselLoad (ShipConstruct ship, KSP.UI.Screens.CraftBrowserDialog.LoadType screenType)
        {
	        if (screenType == CraftBrowserDialog.LoadType.Normal)
		        RefreshIfVisible();
        }
        public void ShipModified (ShipConstruct ship) => RefreshIfVisible();
        public void PodDeleted () => RefreshIfVisible();
        public void PodPicked (Part part = null) => RefreshIfVisible();
        public void EditorUndo (ShipConstruct ship) => RefreshIfVisible();

        private void RefreshIfVisible()
        {
	        if (IsMainWindowVisible)
		        RefreshAntennas();
        }

        private void RefreshAntennas()
        {
	        if (EditorLogic.fetch?.ship?.Parts == null) return;
	        EditorShipAntennas.FetchAntennas(EditorLogic.fetch.ship.Parts, true);
	        EditorShipAntennas.UpdateRanges(selectedTarget.targetPower);
	        UpdateCustomRange(EditorCustomRange.customDistance);
        }


        public static void UpdateCustomRange(double range)
        {
	        double maxVesselRange = AHUtil.GetMaxRange(EditorShipAntennas.VesselPower, selectedTarget.targetPower);
	        double maxRelayRange = AHUtil.GetMaxRange(EditorShipAntennas.RelayPower, selectedTarget.targetPower);
	        double VesselSignal = AHUtil.GetSignalStrength(AHUtil.GetNormalizedRange(range, maxVesselRange));
	        double RelaySignal = AHUtil.GetSignalStrength(AHUtil.GetNormalizedRange(range, maxRelayRange));
	        EditorCustomRange = (range, VesselSignal, RelaySignal);
	        EditorShipAntennas.UpdateKerbalismEditorRates(selectedTarget.targetPower, range);
        }
        
        
        // Catches changes that fire no editor event, e.g. mods that change antennaPower when an
        // antenna is extended in the editor (part switch / tweakables).
        private const float WatcherInterval = 0.5f;
        private float nextWatcherCheck;
        private double lastEditorTotalAntennaPower = -1;
        private void EditorAntennaStateWatcher()
        {
	        if (Time.unscaledTime < nextWatcherCheck) return;
	        nextWatcherCheck = Time.unscaledTime + WatcherInterval;

	        if (EditorLogic.fetch?.ship?.parts == null) return;

	        double totalPower = 0;
	        foreach (var part in EditorLogic.fetch.ship.parts)
	        {
		        // loop modules directly: FindModulesImplementing allocates a new List per part
		        foreach (PartModule module in part.Modules)
		        {
			        if (module is ModuleDataTransmitter transmitter)
				        totalPower += transmitter.antennaPower;
		        }
	        }

	        if (Math.Abs(totalPower - lastEditorTotalAntennaPower) > 0.01)
	        {
		        lastEditorTotalAntennaPower = totalPower;
		        RefreshAntennas();
	        }
        }
        
        
        #region GUI
        // window positions
        private static readonly Vector2 defaultTargetSize = new Vector2 (400, 80);
        private static readonly float targetWindowHeight = 200;
        public static readonly Dictionary<string, WindowInfo> EditorWindows = new Dictionary<string, WindowInfo>()
        {
	        { "EditorMain", new WindowInfo(
		        835298,
		        new Rect(AntennaHelperSettings.WindowPositions["editor_main_window_position"], new Vector2(450, 250)),
		        AHEditorWindows.MainWindow,
		        Localizer.Format ("#autoLOC_AH_0001"),
		        saveKey:"editor_main_window_position")
	        },
	        { "EditorTarget", new WindowInfo(
			        419256,
			        new Rect(AntennaHelperSettings.WindowPositions["editor_target_window_position"], defaultTargetSize),
			        AHEditorWindows.TargetWindow,
			        Localizer.Format ("#autoLOC_AH_0007"),
			        saveKey:"editor_target_window_position",
			        parentWindow: "EditorMain"
			        )
	        },
	        { "EditorPlanet", new WindowInfo(
			        332980,
			        new Rect(AntennaHelperSettings.WindowPositions["editor_signal_strenght_per_planet_window_position"], new Vector2(520, 450)),
			        AHEditorWindows.PlanetWindow,
			        Localizer.Format ("#autoLOC_AH_0060") + " / " + Localizer.Format ("#autoLOC_AH_0059"),
			        saveKey:"editor_signal_strenght_per_planet_window_position",
			        parentWindow: "EditorMain"
			        )
	        },
	        { "EditorTargetShipEditorVAB", new WindowInfo(
			        415014,
			        new Rect (new Vector2 (
					        AntennaHelperSettings.WindowPositions["editor_target_window_position"].x, 
					        AntennaHelperSettings.WindowPositions["editor_target_window_position"].y + defaultTargetSize.y)
				        , new Vector2 (defaultTargetSize.x, targetWindowHeight)),
			        AHEditorWindows.TargetWindowShipEditorVAB,
			        Localizer.Format ("#autoLOC_AH_0017"),
			        parentWindow: "EditorTarget",
			        minHeight: defaultTargetSize.y,
			        lockDragToParent: true
		        )
	        },
	        { "EditorTargetShipEditorSPH", new WindowInfo(
			        415015,
			        new Rect (new Vector2 (
					        AntennaHelperSettings.WindowPositions["editor_target_window_position"].x, 
					        AntennaHelperSettings.WindowPositions["editor_target_window_position"].y + defaultTargetSize.y)
				        , new Vector2 (defaultTargetSize.x, targetWindowHeight)),
			        AHEditorWindows.TargetWindowShipEditorSPH,
			        Localizer.Format ("#autoLOC_AH_0017"),
			        parentWindow: "EditorTarget",
			        minHeight: defaultTargetSize.y,
			        lockDragToParent: true
		        )
	        },
	        { "EditorTargetShipFlight", new WindowInfo(
			        892715,
			        new Rect (new Vector2 (
					        AntennaHelperSettings.WindowPositions["editor_target_window_position"].x, 
					        AntennaHelperSettings.WindowPositions["editor_target_window_position"].y + defaultTargetSize.y)
				        , new Vector2 (defaultTargetSize.x, targetWindowHeight)),
			        AHEditorWindows.TargetWindowShipFlight,
			        Localizer.Format ("#autoLOC_AH_0016"),
			        parentWindow: "EditorTarget",
			        minHeight: defaultTargetSize.y,
			        lockDragToParent: true
			        )
	        },
	        { "EditorTargetPart", new WindowInfo(
			        595592,
			        new Rect (new Vector2 (
					        AntennaHelperSettings.WindowPositions["editor_target_window_position"].x, 
					        AntennaHelperSettings.WindowPositions["editor_target_window_position"].y + defaultTargetSize.y)
				        , new Vector2 (defaultTargetSize.x, targetWindowHeight)),
			        AHEditorWindows.TargetWindowPart,
			        Localizer.Format ("#autoLOC_AH_0031"),
			        parentWindow: "EditorTarget",
			        minHeight: defaultTargetSize.y,
					lockDragToParent: true
			        )
	        }
        };
        
		public void OnGUI ()
		{
			WindowInfo.onGuiWindow(EditorWindows);
		}
		#endregion
        
		
        #region ToolbarButton
        private ToolbarControl toolbarControl;
        internal const string MODID = "AntennaHelper_NS";
        internal const string MODNAME = "#autoLOC_AH_0001";
        private void AddToolbarButton ()
        {
            toolbarControl = gameObject.AddComponent<ToolbarControl> ();

            toolbarControl.AddToAllToolbars (
                ToolbarButtonOnTrue,
                ToolbarButtonOnFalse,
                KSP.UI.Screens.ApplicationLauncher.AppScenes.VAB | KSP.UI.Screens.ApplicationLauncher.AppScenes.SPH,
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
	        foreach (var win in EditorWindows.Keys)
		        WindowInfo.CloseWindow(win, EditorWindows);

            if (toolbarControl != null) {
                toolbarControl.OnDestroy ();
                Destroy (toolbarControl);
            }
        }

        private void ToolbarButtonOnTrue()
        {
	        WindowInfo.ShowWindow("EditorMain", EditorWindows);
	        // pick up everything that changed while the window was closed
	        RefreshAntennas();
	        lastEditorTotalAntennaPower = -1;
	        nextWatcherCheck = 0;
        }

        public void ToolbarButtonOnFalse()
        {
	        foreach (var win in EditorWindows.Keys)
		        WindowInfo.CloseWindow(win, EditorWindows);
        }
        #endregion
    }
}