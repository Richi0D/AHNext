using System;
using System.Collections;
using System.Linq;
using System.Collections.Generic;
using CommNet;
using UnityEngine;

namespace AntennaHelperNext
{
    public class AHShipAntennas
    {
        public List<ModuleDataTransmitter> VesselAntennas = new List<ModuleDataTransmitter>();
        public List<ModuleDataTransmitter> VesselCombAntennas = new List<ModuleDataTransmitter>();
        public List<ModuleDataTransmitter> RelayAntennas = new List<ModuleDataTransmitter>();
        public List<ModuleDataTransmitter> RelayCombAntennas = new List<ModuleDataTransmitter>();
        public List<Part> AntennasNotExtended = new List<Part>();
        public ModuleDataTransmitter StrongestVesselAntenna = null;
        public ModuleDataTransmitter StrongestRelayAntenna = null;
        public ModuleDataTransmitter StrongestVesselAntennaNonCombinable = null;    
        public ModuleDataTransmitter StrongestRelayAntennaNonCombinable = null;
        public double VesselPower = 0;
        public double RelayPower = 0;
        public Dictionary<double, double> VesselRangesMax;
        public Dictionary<double, double> RelayRangesMax;
        public Dictionary<double, double> KerbalismRates;
        public Dictionary<double, double> KerbalismRelayRates;
        public Dictionary<string, (double minVesselSignal, double maxVesselSignal, double minRelaySignal, double
            maxRelaySignal)> PlanetSignalStrengths;
        public Dictionary<string, (double minVesselRate, double maxVesselRate, double minRelayRate, double
            maxRelayRate)> PlanetKerbalismRates;
        public double KerbalismRate = 0;
        public double KerbalismRelayRate = 0;

        
        public AHShipAntennas()
        {
            // init planet signal strengths
            PlanetSignalStrengths =
                new Dictionary<string, (double minVesselSignal, double maxVesselSignal, double minRelaySignal, double maxRelaySignal)>();
            PlanetKerbalismRates =
                new Dictionary<string, (double minVesselRate, double maxVesselRate, double minRelayRate, double maxRelayRate)>();
            foreach (var planet in AHPlanetList.PlanetList)
            {
                string planetName = planet.Key.bodyName;
                PlanetSignalStrengths.Add(planetName, (0, 0, 0, 0));
                PlanetKerbalismRates.Add(planetName, (0, 0, 0, 0));
            }
            // init vessel ranges
            RelayRangesMax = new Dictionary<double, double>();
            VesselRangesMax = new Dictionary<double, double>();
            KerbalismRates = new Dictionary<double, double>();
            KerbalismRelayRates = new Dictionary<double, double>();
            foreach (var signal in AHUtil.SignalMultipliers)
            {
                double interval = signal.Key;
                RelayRangesMax.Add(interval, 0);
                VesselRangesMax.Add(interval, 0);
                KerbalismRates.Add(interval, 0);
                KerbalismRelayRates.Add(interval, 0);
            }
        }
        
        public void FetchAntennas(List<Part> parts, bool includeNotExtended = false)
        {
            VesselAntennas.Clear();
            AntennasNotExtended.Clear();
            foreach (Part part in parts)
            {
                // skip not extended antennas
                if (!includeNotExtended)
                {
                    if (part.HasModuleImplementing<ModuleDeployableAntenna>()) {
                        ModuleDeployableAntenna antDep = part.FindModuleImplementing<ModuleDeployableAntenna> ();
                        if ((antDep.deployState != ModuleDeployablePart.DeployState.EXTENDED) 
                            && (antDep.deployState != ModuleDeployablePart.DeployState.EXTENDING)) {
                            AntennasNotExtended.Add(part);
                            continue;
                        }
                    }
                }
                AddAntenna(part);
            }
            UpdateAntennas();
        }
        
        public void FetchAntennas(List<ProtoPartSnapshot> protParts, bool includeNotExtended = false)
        {
            VesselAntennas.Clear();
            AntennasNotExtended.Clear();
            foreach (ProtoPartSnapshot protPart in protParts)
            {
                Part part = protPart.partPrefab;
                // // skip not extended antennas
                // if (!includeNotExtended)
                // {
                //     if (part.HasModuleImplementing<ModuleDeployableAntenna>()) {
                //         ModuleDeployableAntenna antDep = part.FindModuleImplementing<ModuleDeployableAntenna> ();
                //         Debug.Log("Antenna DEploy state:  " + antDep.deployState);
                //         if ((antDep.deployState != ModuleDeployablePart.DeployState.EXTENDED) 
                //             && (antDep.deployState != ModuleDeployablePart.DeployState.EXTENDING)) {
                //             Debug.Log("Skip Antenna:  " + part.partInfo.title);
                //             AntennasNotExtended.Add(part);
                //             continue;
                //         }
                //     }
                // }
                // AddAntenna(part);   
                
                // IMPORTANT: DO USE THIS METHOD INSTEAD OF THE ABOVE ONE. Above method does not get the status of the antennas properly
                // skip not extended antennas
                bool skipPart = false;
                if (!includeNotExtended)
                {
                    // find deploy state of part
                    foreach (ProtoPartModuleSnapshot protoModule in protPart.modules)
                    {
                        if (protoModule.moduleName == "ModuleDeployableAntenna")
                        {
                            ConfigNode moduleValues = protoModule.moduleValues;
                            if (moduleValues.HasValue("deployState"))
                            {
                                // RETRACTED, EXTENDED, RETRACTING, EXTENDING or BROKEN
                                string deployState = moduleValues.GetValue("deployState");
                                if (deployState != "EXTENDED" && deployState != "EXTENDING")
                                {
                                    AntennasNotExtended.Add(part);
                                    skipPart = true;
                                    break;
                                }
                            }
                        }
                    }
                }
                
                if (skipPart) continue; // skip not extended antennas
                AddAntenna(part);
            }
            UpdateAntennas();
        }        
        
        public void ClearAntennas()
        {
            VesselAntennas.Clear();
        }
        
        public void AddAntenna(ModuleDataTransmitter antenna)
        {
            VesselAntennas.Add(antenna);
        }       
        
        public void AddAntenna(Part part)
        {
            foreach (ModuleDataTransmitter antenna in part.FindModulesImplementing<ModuleDataTransmitter>())
            {
                VesselAntennas.Add(antenna);
            }
        }
        public void RemoveAntenna(ModuleDataTransmitter antenna)
        {
            if (VesselAntennas.Contains(antenna))
            {
                VesselAntennas.Remove(antenna);
            }
        }
        public void RemoveAntenna(Part part)
        {
            foreach (ModuleDataTransmitter antenna in part.FindModulesImplementing<ModuleDataTransmitter>())
            {
                if (VesselAntennas.Contains(antenna))
                {
                    VesselAntennas.Remove(antenna);
                }
            }
        }

        public int countantennas(ModuleDataTransmitter antenna)
        {
            if (antenna is null) return 0;
            return VesselAntennas.Count(a => a == antenna);
        }
        
        public void UpdateAntennas()
        {
            // reset everything
            RelayAntennas.Clear();
            VesselCombAntennas.Clear();
            RelayCombAntennas.Clear();
            StrongestVesselAntenna = null;
            StrongestRelayAntenna = null;
            StrongestVesselAntennaNonCombinable = null;   
            StrongestRelayAntennaNonCombinable = null;
            VesselPower = 0;
            RelayPower = 0;
            double SumAntennaPower = 0;
            double SumRelayAntennaPower = 0;
            
            // find the strongest antenna and the sum of all antennas
            foreach (ModuleDataTransmitter antenna in VesselAntennas)
            {
                if (StrongestVesselAntenna is null || antenna.antennaPower > StrongestVesselAntenna.antennaPower)
                {
                    StrongestVesselAntenna = antenna;
                }
                if (antenna.antennaCombinable)
                {
                    VesselCombAntennas.Add(antenna);
                    SumAntennaPower += antenna.GetTruePower(); // only add combinable antennas to the sum
                }      
                if (!antenna.antennaCombinable && (StrongestVesselAntennaNonCombinable is null || 
                                                   antenna.antennaPower > StrongestVesselAntennaNonCombinable.antennaPower))
                {
                    StrongestVesselAntennaNonCombinable = antenna;
                }              
                
                if (antenna.antennaType == AntennaType.RELAY)
                {
                    RelayAntennas.Add(antenna);
                    if (StrongestRelayAntenna is null || antenna.antennaPower > StrongestRelayAntenna.antennaPower)
                    {
                        StrongestRelayAntenna = antenna;
                    }                      
                    if (antenna.antennaCombinable)
                    {
                        RelayCombAntennas.Add(antenna);
                        SumRelayAntennaPower += antenna.GetTruePower(); // only add combinable antennas to the sum
                    }
                    if (!antenna.antennaCombinable && (StrongestRelayAntennaNonCombinable is null || 
                        antenna.antennaPower > StrongestRelayAntennaNonCombinable.antennaPower))
                    {
                        StrongestRelayAntennaNonCombinable = antenna;
                    }                      
                }
                // else if (antenna.antennaType == AntennaType.INTERNAL)
                // {
                //     // nothing to do here
                // }
                // else
                // {
                //     Debug.Log(antenna.part.partInfo.title + " has an unknown antenna type: " + antenna.antennaType);
                // }
            }
            
            // with all the data we can calculate the total antenna powers
            if (VesselAntennas.Count == 0)
            {
                VesselPower = 0; // no antennas on Vessel
            }
            else if (VesselAntennas.Count == 1)
            {
                VesselPower = VesselAntennas[0].GetTruePower(); // only a single antenna on Vessel
            }
            else
            {
                // mutliple antennas on Vessel calculate the total power
                if (VesselCombAntennas.Count > 0)
                {
                    // only calculate if we have combinable antennas
                    VesselPower = AHUtil.CalcVesselPower(StrongestVesselAntenna.GetTruePower(), SumAntennaPower, AHUtil.GetAWCE(VesselCombAntennas));
                }
                else
                {
                    // fallback to the strongest vessel antenna
                    VesselPower = StrongestVesselAntenna.GetTruePower();
                }
                
                if (StrongestVesselAntennaNonCombinable != null && StrongestVesselAntennaNonCombinable.GetTruePower() > VesselPower)
                {
                    // there exists a stronger non-combinable antenna on Vessel
                    VesselPower = StrongestVesselAntennaNonCombinable.GetTruePower();
                }
            }
            // now we need the same for the relay antennas
            if (RelayAntennas.Count == 0)
            {
                RelayPower = 0; // no antennas on Vessel
            }
            else if (RelayAntennas.Count == 1)
            {
                RelayPower = RelayAntennas[0].GetTruePower(); // only a single antenna on Vessel
            }
            else
            {
                // mutliple antennas on Vessel calculate the total power
                if (RelayCombAntennas.Count > 0)
                {
                    // only calculate if we have combinable antennas
                    RelayPower = AHUtil.CalcVesselPower(StrongestRelayAntenna.GetTruePower(), SumRelayAntennaPower, AHUtil.GetAWCE(RelayCombAntennas));
                }
                else
                {
                    // fallback to the strongest relay antenna
                    RelayPower = StrongestRelayAntenna.GetTruePower();
                }                
                if (StrongestRelayAntennaNonCombinable != null && StrongestRelayAntennaNonCombinable.GetTruePower() > RelayPower)
                {
                    // there exists a stronger non-combinable antenna on Vessel
                    RelayPower = StrongestRelayAntennaNonCombinable.GetTruePower();
                }
            }
        }
        /// <param name="detail">
        /// Bubbles: only VesselRangesMax / RelayRangesMax (relay and first-hop bubbles).
        /// Flight: + Kerbalism rates per signal step (active vessel in flight / tracking station).
        /// Editor: + planet signal strengths and planet Kerbalism rates (editor).
        /// </param>
        public void UpdateRanges(double targetPower, AHRangeDetail detail = AHRangeDetail.Editor)
        {
            double maxRelayRange = AHUtil.GetMaxRange(RelayPower, targetPower);
            RelayRangesMax = AHUtil.GetDistancesBySignalFixed(maxRelayRange);
            double maxVesselRange = AHUtil.GetMaxRange(VesselPower, targetPower);
            VesselRangesMax = AHUtil.GetDistancesBySignalFixed(maxVesselRange);
            if (detail == AHRangeDetail.Bubbles)
                return;

            // Kerbalism settings and base rates are the same for every distance: fetch them once
            bool kerbalism = KerbalismApi.usingKerbalism;
            double dampingExponent = 0, vesselBaseRate = 0, relayBaseRate = 0;
            if (kerbalism)
            {
                dampingExponent = KerbalismApi.KerbalismDampingExponent?.Invoke() ?? 6.0;
                double transmitFactor = KerbalismApi.KerbalismTransmitFactor?.Invoke() ?? 1.0;
                vesselBaseRate = GetKerbalismBaseRate(transmitFactor);
                relayBaseRate = GetKerbalismBaseRate(transmitFactor, true);
            }
            double VesselRate(double distance) => kerbalism
                ? CalculateKerbalismEditorRate(targetPower, distance, VesselPower, vesselBaseRate, dampingExponent, false)
                : 0;
            double RelayRate(double distance) => kerbalism
                ? CalculateKerbalismEditorRate(targetPower, distance, RelayPower, relayBaseRate, dampingExponent, true)
                : 0;

            foreach (var signal in AHUtil.SignalMultipliers)
            {
                KerbalismRates[signal.Key] = VesselRate(VesselRangesMax[signal.Key]);
                KerbalismRelayRates[signal.Key] = RelayRate(RelayRangesMax[signal.Key]);
            }
            if (detail == AHRangeDetail.Flight)
                return;

            // update ranges for planets
            foreach (var planet in AHPlanetList.PlanetList)
            {
                string planetName = planet.Key.bodyName;
                double minDistance = planet.Value.minDistance;
                double maxDistance = planet.Value.maxDistance;

                double minVesselSignal = AHUtil.GetSignalStrength(AHUtil.GetNormalizedRange(minDistance, maxVesselRange));
                double maxVesselSignal = AHUtil.GetSignalStrength(AHUtil.GetNormalizedRange(maxDistance, maxVesselRange));
                double minRelaySignal = AHUtil.GetSignalStrength(AHUtil.GetNormalizedRange(minDistance, maxRelayRange));
                double maxRelaySignal = AHUtil.GetSignalStrength(AHUtil.GetNormalizedRange(maxDistance, maxRelayRange));

                PlanetSignalStrengths[planetName] = (minVesselSignal, maxVesselSignal, minRelaySignal, maxRelaySignal);
                PlanetKerbalismRates[planetName] = (VesselRate(minDistance), VesselRate(maxDistance),
                    RelayRate(minDistance), RelayRate(maxDistance));
            }
        }
        
        public void GetKerbalismRate(Vessel v)
        {
            if (KerbalismApi.usingKerbalism && v != null)
            {
                KerbalismRate = KerbalismApi.KerbalismConnectionRate(v);
                //Debug.Log($"[AH] Kerbalism Connection Rate: {AHUtil.HumanReadableDataRate(rate)}");
            }
        }

        public void UpdateKerbalismEditorRates(double targetPower, double distance)
        {
            KerbalismRate = 0;
            KerbalismRelayRate = 0;
            if (!KerbalismApi.usingKerbalism)
                return;

            double dampingExponent = KerbalismApi.KerbalismDampingExponent?.Invoke() ?? 6.0;
            double transmitFactor = KerbalismApi.KerbalismTransmitFactor?.Invoke() ?? 1.0;
            double baseRate = GetKerbalismBaseRate(transmitFactor);
            KerbalismRate = CalculateKerbalismEditorRate(targetPower, distance, VesselPower,
                baseRate, dampingExponent, false);
            baseRate = GetKerbalismBaseRate(transmitFactor, true);
            KerbalismRelayRate = CalculateKerbalismEditorRate(targetPower, distance, RelayPower,
                baseRate, dampingExponent, true);
        }

        private double CalculateKerbalismEditorRate(double targetPower, double distance,
            double antennaPower, double baseRate, double dampingExponent, bool relay)
        {
            double signal = AHUtil.GetSignalStrength(AHUtil.GetNormalizedRange(distance,
                AHUtil.GetMaxRange(antennaPower, targetPower)));
            return baseRate * Math.Pow(signal, dampingExponent);
        }

        private double GetKerbalismBaseRate(double transmitFactor, bool relay = false)
        {
            double product = 1.0;
            int transmitterCount = 0;
            bool editorPreview = HighLogic.LoadedSceneIsEditor;
            List<ModuleDataTransmitter> antennas = relay ? RelayAntennas : VesselAntennas;
            foreach (ModuleDataTransmitter antenna in antennas)
            {
                if (antenna.antennaType == AntennaType.INTERNAL || !antenna.isEnabled ||
                    (!editorPreview && !antenna.CanComm()))
                    continue;

                product *= antenna.DataRate;
                transmitterCount++;
            }

            if (transmitterCount == 0)
                return 0;

            return Math.Pow(product, 1.0 / transmitterCount) * transmitFactor;
        }
    }
}