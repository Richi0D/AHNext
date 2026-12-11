using System;
using System.Collections.Generic;
using UnityEngine;
using KSP.Localization;
using CommNet;


namespace AntennaHelperNext
{
    public static class AHMapCircle
    {
        // Material
        public static Material pointMat;
        
        // Vessel variables
        public static (string name, Guid id, Vessel vessel) activeVessel; // we need an extended type for editor vessels. There vessel can be null
        public static AHShipAntennas ActiveShipAntennas = new AHShipAntennas();
        public static List<Vessel> activeCommPathVessels = new List<Vessel>(); // save here the vessels from the commpath
        public static double DSNPower = 0;
        public static bool connectedToHome = false;
        public static bool directconnectedToHome = false;
        
        // Selector variables
        public static AHDisplayType displayType = AHDisplayType.ACTIVE;
        public static AHTargetType selectedShipType = AHTargetType.FLIGHT;
        public static double selectedSignalStrength = 0;
        public static AHAntennaType selectedAntennaType = AHAntennaType.ALL;
        public static Vessel selectedRelay = null; // null shows all relays
        public static bool inMapView = false;
        
        // ParticleMeshes and Position Matrices for each entity
        public static (ParticleMesh mesh, Matrix4x4 matrix) DirectConDSNBubble;
        public static (Vessel vessel, ParticleMesh mesh, Matrix4x4 matrix) FirstHopBubble; // this can be either the DSN or a relay vessel
        public static List<(Vessel vessel, ParticleMesh mesh, Matrix4x4 matrix)> RelayBubbles = new List<(Vessel vessel, ParticleMesh mesh, Matrix4x4 matrix)>();
        
        // call this before whenever the scene is loaded
        public static void Init()
        {
            float trackingStationLevel = ScenarioUpgradeableFacilities.GetFacilityLevel (SpaceCenterFacility.TrackingStation);
            DSNPower = GameVariables.Instance.GetDSNRange (trackingStationLevel);
            LoadMat();
            
            // init the single bubbles
            DirectConDSNBubble = (DefinedParticleMeshes.MediumCloud, Matrix4x4.identity);
            FirstHopBubble = (null, DefinedParticleMeshes.MediumCloud, Matrix4x4.identity);
            selectedRelay = null; // vessels from the previous scene are not valid anymore
            InitRelayBubbles();
        }
        
        public static void LoadMat()
        {
            if (pointMat == null)
            {
                pointMat = Lib.GetShader("PointParticle");
            }
        }
        
        
        // Relay list can change if any vessel is destroyed or added
        public static void InitRelayBubbles()
        {
            List<(Vessel vessel, ParticleMesh mesh, Matrix4x4 matrix)> bubbles = new List<(Vessel vessel, ParticleMesh mesh, Matrix4x4 matrix)>();
            // Flying ship list should be up to date
            foreach (var vessel in AHShipList.FlightShipList)
            {
                Vessel protoVessel = vessel.Key;
                AHShipAntennas shipAntennas = vessel.Value;
                if (shipAntennas.RelayPower > 0)
                {
                    bubbles.Add((protoVessel, DefinedParticleMeshes.MediumCloud, Matrix4x4.identity));
                }
            }
            RelayBubbles = bubbles;

            // selected relay could be destroyed, fall back to all relays
            if (selectedRelay != null && !RelayBubbles.Exists(b => b.vessel == selectedRelay))
            {
                selectedRelay = null;
            }
            RefreshSortedRelays();
        }


        // Relays sorted by signal strength to the active vessel, signal is -1 if it can not be calculated.
        // Without a flying active vessel (editor ship or nothing selected) sort by relay power only.
        // Refreshed on relay list changes, vessel changes, range updates and when the selector opens.
        public static List<(Vessel vessel, AHShipAntennas antennas, double signal)> SortedRelays =
            new List<(Vessel vessel, AHShipAntennas antennas, double signal)>();

        public static void RefreshSortedRelays()
        {
            var relays = new List<(Vessel vessel, AHShipAntennas antennas, double signal)>();
            Vessel active = selectedShipType == AHTargetType.FLIGHT ? activeVessel.vessel : null;
            double activePower = selectedAntennaType == AHAntennaType.ALL
                ? ActiveShipAntennas.VesselPower
                : ActiveShipAntennas.RelayPower;

            foreach (var bubble in RelayBubbles)
            {
                if (IsActiveVessel(bubble.vessel)) continue;
                if (!AHShipList.FlightShipList.TryGetValue(bubble.vessel, out AHShipAntennas shipAntennas)) continue;
                double signal = -1;
                if (active != null)
                {
                    double distance = Vector3d.Distance(active.GetWorldPos3D(), bubble.vessel.GetWorldPos3D());
                    double maxRange = AHUtil.GetMaxRange(activePower, shipAntennas.RelayPower);
                    signal = AHUtil.GetSignalStrength(AHUtil.GetNormalizedRange(distance, maxRange));
                }
                relays.Add((bubble.vessel, shipAntennas, signal));
            }

            relays.Sort((a, b) =>
            {
                int compare = b.signal.CompareTo(a.signal);
                return compare != 0 ? compare : b.antennas.RelayPower.CompareTo(a.antennas.RelayPower);
            });
            SortedRelays = relays;
        }


        // relay vessel which CommNet actually uses as first hop for the active vessel, null if none
        public static Vessel GetCommNetFirstHopRelay()
        {
            if (selectedShipType != AHTargetType.FLIGHT ||
                activeVessel.vessel == null ||
                directconnectedToHome ||
                !AHCommNet.IsConnected(activeVessel.vessel))
                return null;
            return FirstHopBubble.vessel;
        }

        
        // CommNet re-routes all the time (relay A -> relay B, relay -> direct DSN) without firing
        // OnCommStatusChange (that one only fires on connected <-> disconnected). So the update loops
        // poll this and call OnVesselChange() when the first hop of the control path changed.
        private static CommNode lastFirstHopNode;

        private static CommNode GetFirstHopNode(Vessel v)
        {
            if (v == null) return null;
            CommPath path = v.connection?.ControlPath;
            // ControlPath starts at the vessel: [0].a is the vessel itself, [0].b the first hop
            return path != null && path.Count > 0 ? path[0].b : null;
        }

        public static bool FirstHopChanged() => GetFirstHopNode(activeVessel.vessel) != lastFirstHopNode;

        // Get current commnet path and set bubbles
        public static void GetCommNetPathBubbles()
        {
            lastFirstHopNode = GetFirstHopNode(activeVessel.vessel);
            if (activeVessel.vessel != null)
            {
                activeCommPathVessels = AHCommNet.GetCommPathVessels(activeVessel.vessel);
                // Debug.Log("Connected direct to home:" + directconnectedToHome);
                // Debug.Log("Connected to anything:" + activeVessel.vessel.connection.IsConnected);
                if (directconnectedToHome)
                {
                    FirstHopBubble = (null, DefinedParticleMeshes.MediumCloud, Matrix4x4.identity);
                }
                else
                {
                    // get first ship on path, no vessels on path if not connected!
                    if (AHCommNet.IsConnected(activeVessel.vessel) && activeCommPathVessels.Count > 0)
                    {
                        Vessel commnetVessel = activeCommPathVessels[0];
                        FirstHopBubble = (commnetVessel, DefinedParticleMeshes.MediumCloud, Matrix4x4.identity);
                    }
                    else
                    {
                        // not connected or first hop not in our relay list
                        FirstHopBubble = (null, DefinedParticleMeshes.MediumCloud, Matrix4x4.identity);
                    }
                }
            }
        }


        // The active vessel gets no relay bubble of its own (it would be measured against itself).
        // RelayBubbles keeps all relays, since the active vessel changes without the list being rebuilt;
        // every user of the list skips it with this check. Editor ships have no Vessel, so never match.
        private static bool IsActiveVessel(Vessel v) => v != null && v == activeVessel.vessel;

        // this should be called when the vessel changes or any update on the commnet path
        public static void OnVesselChange()
        {
            // the new active vessel may be the selected relay, which is no longer shown
            if (IsActiveVessel(selectedRelay))
                selectedRelay = null;

            GetCommNetPathBubbles();
            UpdateBubbleRanges();
        }

        
        // here we update the ranges of the bubbles
        public static void UpdateBubbleRanges()
        {
            double radiusBubble = 0;
            CelestialBody homeBody = FlightGlobals.GetHomeBody();
            
            // DSN Bubble for active connection
            // active vessel also needs the Kerbalism rates per signal step (tracking station window)
            ActiveShipAntennas.UpdateRanges(DSNPower, AHRangeDetail.Flight);
            if (selectedAntennaType == AHAntennaType.ALL)
            {
                radiusBubble = homeBody.Radius + ActiveShipAntennas.VesselRangesMax[selectedSignalStrength];
            }
            else
            {
                radiusBubble = homeBody.Radius + ActiveShipAntennas.RelayRangesMax[selectedSignalStrength];
            }     
            DirectConDSNBubble.matrix = UpdateMatrix(DirectConDSNBubble.matrix, newRadius: radiusBubble);
            
            
            // CommPath Bubbles
            if (activeVessel.vessel != null)
            {
                if (directconnectedToHome)
                {
                    // is direct connected to home. Use radius from above
                    FirstHopBubble.matrix = UpdateMatrix(FirstHopBubble.matrix, newRadius: radiusBubble);
                }
                else
                {
                    if (AHCommNet.IsConnected(activeVessel.vessel) &&
                        FirstHopBubble.vessel != null &&
                        AHShipList.FlightShipList.TryGetValue(FirstHopBubble.vessel, out AHShipAntennas firstHopShipAntennas))
                    {
                        // this is first hop. so we can use all antennas or only relay antennas from active ship
                        if (selectedAntennaType == AHAntennaType.ALL)
                        {
                            firstHopShipAntennas.UpdateRanges(ActiveShipAntennas.VesselPower, AHRangeDetail.Bubbles);
                        }
                        else
                        {
                            firstHopShipAntennas.UpdateRanges(ActiveShipAntennas.RelayPower, AHRangeDetail.Bubbles);
                        }
                        radiusBubble = firstHopShipAntennas.RelayRangesMax[selectedSignalStrength];
                        FirstHopBubble.matrix = UpdateMatrix(FirstHopBubble.matrix, newRadius: radiusBubble);
                    }
                }
            }
            
            
            // Relay Bubbles
            for (int i = 0; i < RelayBubbles.Count; i++)
            {
                var bubble = RelayBubbles[i];
                if (IsActiveVessel(bubble.vessel)) continue;
                AHShipAntennas shipAntennas = AHShipList.FlightShipList[bubble.vessel];
                if (selectedAntennaType == AHAntennaType.ALL)
                {
                    shipAntennas.UpdateRanges(ActiveShipAntennas.VesselPower, AHRangeDetail.Bubbles);
                }
                else
                {
                    shipAntennas.UpdateRanges(ActiveShipAntennas.RelayPower, AHRangeDetail.Bubbles);
                }
                radiusBubble = shipAntennas.RelayRangesMax[selectedSignalStrength];
                Matrix4x4 newMatrix = UpdateMatrix(bubble.matrix, newRadius: radiusBubble);
                RelayBubbles[i] = (bubble.vessel, bubble.mesh, newMatrix);
            }

            // active vessel or antenna type could be changed
            RefreshSortedRelays();
        }
        
        
        public static void Render()
        {
            // only render when we have a valid target
            if (selectedShipType != AHTargetType.FLIGHT && 
                selectedShipType != AHTargetType.EDITORVAB && 
                selectedShipType != AHTargetType.EDITORSPH) return;
            
            // render only if we have relay power if relay is selected
            if (selectedAntennaType == AHAntennaType.RELAY && ActiveShipAntennas.RelayPower <= 0) return;
            
            
            // check mat type
            if (pointMat == null)
            {
                LoadMat();
            }
            
            // set color for selection
            switch (selectedSignalStrength)
            {
                case 0:
                    pointMat.SetColor("POINT_COLOR", AHColors.Bubble0);
                    break;
                case 25:
                    pointMat.SetColor("POINT_COLOR", AHColors.Bubble25);
                    break;
                case 50:
                    pointMat.SetColor("POINT_COLOR", AHColors.Bubble50);
                    break;
                case 75:
                    pointMat.SetColor("POINT_COLOR", AHColors.Bubble75);
                    break;
                case 100:
                    pointMat.SetColor("POINT_COLOR", AHColors.Bubble100);
                    break;
                default:
                    pointMat.SetColor("POINT_COLOR", AHColors.Bubble100);
                    break;
            }
            pointMat.SetFloat("POINT_SIZE", 4.0f);				
            // enable material
            pointMat.SetPass(0);
            
            // update bubble positions
            UpdatePosition();
            
            // bubbles around the home planet have radius = planet radius + range
            double homeRadius = FlightGlobals.GetHomeBody().Radius;

            // render DSN if selected
            if ((displayType == AHDisplayType.DSN ||
                 displayType == AHDisplayType.DSNRELAY) &&
                HasRange(DirectConDSNBubble.matrix, homeRadius))
            {
                // always scale in render time to get correct camera scale!
                DirectConDSNBubble.mesh.Render(ToScaledSpace(DirectConDSNBubble.matrix));            }

            // render active connection and only on Flight ships.
            if (displayType == AHDisplayType.ACTIVE &&
                selectedShipType == AHTargetType.FLIGHT &&
                activeVessel.vessel != null &&
                AHCommNet.IsConnected(activeVessel.vessel) &&
                (directconnectedToHome || FirstHopBubble.vessel != null) &&
                HasRange(FirstHopBubble.matrix, directconnectedToHome ? homeRadius : 0))
            {
                FirstHopBubble.mesh.Render(ToScaledSpace(FirstHopBubble.matrix));            }
            
            // render relay bubbles
            if (displayType == AHDisplayType.RELAY ||
                displayType == AHDisplayType.DSNRELAY)
            {
                foreach (var bubble in RelayBubbles)
                {
                    if (selectedRelay != null && bubble.vessel != selectedRelay) continue;
                    if (IsActiveVessel(bubble.vessel)) continue;
                    if (!HasRange(bubble.matrix)) continue;
                    bubble.mesh.Render(ToScaledSpace(bubble.matrix));                }
            }
        }

        // A bubble without range would draw all its points on one spot (a bright dot).
        // centerRadius: radius of the body the bubble is centered on (home planet for DSN), else 0.
        private static bool HasRange(Matrix4x4 matrix, double centerRadius = 0)
        {
            return matrix.GetColumn(0).magnitude > centerRadius;
        }

        
        public static Matrix4x4 ToScaledSpace(Matrix4x4 worldMatrix)
        {
            // Extract position and scale
            Vector3 position = worldMatrix.GetColumn(3);
            Vector3 scale = new Vector3(
                worldMatrix.GetColumn(0).magnitude,
                worldMatrix.GetColumn(1).magnitude,
                worldMatrix.GetColumn(2).magnitude
            );

            // Convert position and scale to ScaledSpace
            Vector3 scaledPos = ScaledSpace.LocalToScaledSpace(position);
            float scaledFactor = ScaledSpace.InverseScaleFactor;

            return Matrix4x4.TRS(
                scaledPos,
                Quaternion.identity,
                Vector3.one * scaledFactor * scale.x // assume uniform scale
            );
        }
        
        public static Matrix4x4 UpdateMatrix(Matrix4x4 current, Vector3? newWorldPos = null, double? newRadius = null)
        {
            // If nothing to update, just return the original
            if (newWorldPos == null && newRadius == null)
                return current;

            // --- Extract old values ---
            Vector3 oldWorldPos = current.GetColumn(3);
            Vector3 oldRadius = new Vector3(
                current.GetColumn(0).magnitude,
                current.GetColumn(1).magnitude,
                current.GetColumn(2).magnitude
            );

            // --- Determine what to use ---
            Vector3 worldPos = newWorldPos ?? oldWorldPos;
            float radius = (float)(newRadius ?? oldRadius.x);
            
            // --- Rebuild matrix ---
            return Matrix4x4.TRS(
                worldPos,
                Quaternion.identity,
                Vector3.one * radius
            );
        }        
        
        
        // The world is moving, we need to update positions
        public static void UpdatePosition()
        {
            
            // DSN Bubble
            CelestialBody homeBody = FlightGlobals.GetHomeBody();
            DirectConDSNBubble.matrix = UpdateMatrix(DirectConDSNBubble.matrix, newWorldPos: homeBody.position);
            
            // Active Connection
            if (directconnectedToHome)
            {
                FirstHopBubble.matrix = UpdateMatrix(FirstHopBubble.matrix, newWorldPos: homeBody.position);
            }
            else
            {
                // first hop is a relay
                if (FirstHopBubble.vessel != null)
                {
                    Vessel v = FirstHopBubble.vessel;
                    FirstHopBubble.matrix = UpdateMatrix(FirstHopBubble.matrix, newWorldPos: v.GetWorldPos3D());                    
                }
            }
            
            // Relay Bubbles
            for (int i = 0; i < RelayBubbles.Count; i++)
            {
                var bubble = RelayBubbles[i];
                Vessel v = bubble.vessel;
                if (IsActiveVessel(v)) continue;
                Matrix4x4 newMatrix = UpdateMatrix(bubble.matrix, newWorldPos: v.GetWorldPos3D());
                RelayBubbles[i] = (bubble.vessel, bubble.mesh, newMatrix);
            }
        }
    }


    // Draws the bubbles from the map camera itself (same approach as Kerbalism's MapCameraScript).
    // Unity calls OnPostRender on components of the camera's own GameObject. This is more robust than
    // the global Camera.onPostRender event, which other mods can overwrite or clear, and which needs a
    // camera identity check that fails when a mod swaps or wraps cameras.
    public class AHMapCameraRenderer : MonoBehaviour
    {
        // scene specific visibility check (window open etc.), set by the scene addon
        public Func<bool> ShouldRender;

        // Attach the renderer to the current planetarium camera; returns the instance or null.
        // Call it every frame: if the camera was replaced (KSP or another mod), the renderer moves along.
        public static AHMapCameraRenderer Attach(AHMapCameraRenderer current, Func<bool> shouldRender)
        {
            Camera cam = PlanetariumCamera.Camera;
            if (cam == null) return current;
            if (current != null && current.gameObject == cam.gameObject) return current;

            // camera changed or first attach
            if (current != null) Destroy(current);
            AHMapCameraRenderer renderer = cam.gameObject.GetComponent<AHMapCameraRenderer>();
            if (renderer == null) renderer = cam.gameObject.AddComponent<AHMapCameraRenderer>();
            renderer.ShouldRender = shouldRender;
            return renderer;
        }

        public static void Detach(AHMapCameraRenderer current)
        {
            if (current != null) Destroy(current);
        }

        void OnPostRender()
        {
            // Draw only in Map View
            if (!MapView.MapIsEnabled || HighLogic.LoadedScene == GameScenes.SPACECENTER) return;
            if (ShouldRender != null && !ShouldRender()) return;
            AHMapCircle.Render();
        }
    }
}