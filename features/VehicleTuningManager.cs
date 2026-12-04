using System;
using System.Collections.Generic;
using BetterCheatboxV2.Models;
using BetterCheatboxV2.Utils;
using HutongGames.PlayMaker;
using UnityEngine;

namespace BetterCheatboxV2.Features
{
    /// <summary>
    /// Pure read-only live tuning sensor for My Summer Car.
    /// Reads live suspension, spring, damper, camshaft alignment, distributor advance,
    /// rocker valve lash, carburetor AFR, and engine temp/oil without modifying the car.
    /// </summary>
    public class VehicleTuningManager
    {
        public readonly LiveTuningReadout Readout = new LiveTuningReadout();
        public TuningGoalMode GoalMode = TuningGoalMode.Inspection;
        public string TargetVehicleName = "SATSUMA(557kg, 248)";

        private GameObject vehicleObj;
        private Component drivetrain;
        private Component axlesComponent;
        private object frontAxleObj;
        private object rearAxleObj;
        private readonly List<WheelCollider> wheelColliders = new List<WheelCollider>();

        private PlayMakerFSM camshaftFsm;
        private FsmFloat camshaftVar;

        private PlayMakerFSM distributorFsm;
        private FsmFloat distributorVar;

        private PlayMakerFSM carburetorFsm;
        private FsmFloat afrVar;
        private readonly List<FsmFloat> racingCarbVars = new List<FsmFloat>();

        private PlayMakerFSM alternatorBeltFsm;
        private FsmFloat alternatorBeltVar;

        private PlayMakerFSM rockerFsm;
        private readonly FsmFloat[] intakeVars = new FsmFloat[4];
        private readonly FsmFloat[] exhaustVars = new FsmFloat[4];

        private PlayMakerFSM finalGearFsm;
        private FsmFloat engineTempVar;
        private FsmFloat oilPressureVar;
        private PlayMakerFSM batteryFsm;
        private FsmFloat batteryChargeVar;
        private FsmFloat batteryMaxChargeVar;
        private FsmBool batteryDeadVar;
        private readonly List<PlayMakerFSM> suspensionFsms = new List<PlayMakerFSM>();

        private float rescanCooldown;

        public void Reset()
        {
            vehicleObj = null;
            drivetrain = null;
            axlesComponent = null;
            frontAxleObj = null;
            rearAxleObj = null;
            wheelColliders.Clear();
            suspensionFsms.Clear();
            racingCarbVars.Clear();

            camshaftFsm = null;
            camshaftVar = null;
            distributorFsm = null;
            distributorVar = null;
            carburetorFsm = null;
            afrVar = null;
            alternatorBeltFsm = null;
            alternatorBeltVar = null;
            rockerFsm = null;
            finalGearFsm = null;
            engineTempVar = null;
            oilPressureVar = null;
            batteryFsm = null;
            batteryChargeVar = null;
            batteryMaxChargeVar = null;
            batteryDeadVar = null;

            for (int i = 0; i < 4; i++)
            {
                intakeVars[i] = null;
                exhaustVars[i] = null;
                Readout.IntakeValves[i] = 0f;
                Readout.ExhaustValves[i] = 0f;
            }

            Readout.VehicleName = TargetVehicleName;
            Readout.VehicleFound = false;
            Readout.SpeedKmh = 0f;
            Readout.Rpm = 0f;
            Readout.Gear = 0;
            Readout.FinalDriveRatio = 0f;
            Readout.EngineTemp = 0f;
            Readout.OilPressure = 0f;
            Readout.HasBatteryData = false;
            Readout.BatteryCharge = 0f;
            Readout.BatteryMaxCharge = 0f;
            Readout.BatteryDeadFlag = false;
            Readout.HasCamshaftData = false;
            Readout.CamshaftAngleDeg = 0f;
            Readout.HasDistributorData = false;
            Readout.DistributorAngleDeg = 0f;
            Readout.HasCarburetorData = false;
            Readout.CarburetorAfr = 0f;
            Readout.HasAlternatorBeltData = false;
            Readout.AlternatorBeltTension = 0f;
            Readout.HasRockerData = false;
            Readout.HasSuspensionData = false;
            Readout.FrontSpringRate = 0f;
            Readout.FrontBump = 0f;
            Readout.FrontRebound = 0f;
            Readout.FrontTravel = 0f;
            Readout.FrontAntiRoll = 0f;
            Readout.FrontCamber = 0f;
            Readout.RearSpringRate = 0f;
            Readout.RearBump = 0f;
            Readout.RearRebound = 0f;
            Readout.RearTravel = 0f;
            Readout.RearAntiRoll = 0f;
            Readout.RearCamber = 0f;
            rescanCooldown = 0f;
        }

        public void Initialize()
        {
            Reset();
            BindVehicle(TargetVehicleName);
        }

        public void BindVehicle(string vehicleName)
        {
            TargetVehicleName = vehicleName;
            Reset();
            vehicleObj = GameObject.Find(vehicleName);
            Readout.VehicleName = vehicleName;
            Readout.VehicleFound = vehicleObj != null;

            if (vehicleObj == null) return;

            drivetrain = ReflectionHelper.FindComponentByTypeName(vehicleObj, "Drivetrain");
            axlesComponent = ReflectionHelper.FindComponentByTypeName(vehicleObj, "Axles");

            if (axlesComponent != null)
            {
                frontAxleObj = ReflectionHelper.GetMemberValue(axlesComponent, "frontAxle");
                rearAxleObj = ReflectionHelper.GetMemberValue(axlesComponent, "rearAxle");
            }

            WheelCollider[] wcs = vehicleObj.GetComponentsInChildren<WheelCollider>(true);
            for (int i = 0; i < wcs.Length; i++)
            {
                if (wcs[i] != null) wheelColliders.Add(wcs[i]);
            }

            DiscoverTuningFsms();
            RefreshReadout();
        }

        private void DiscoverTuningFsms()
        {
            if (vehicleObj == null) return;

            // Scan installed child FSMs on the vehicle first (higher priority than loose spare parts)
            PlayMakerFSM[] childFsms = vehicleObj.GetComponentsInChildren<PlayMakerFSM>(true);
            for (int i = 0; i < childFsms.Length; i++) ClassifyFsm(childFsms[i]);

            // Scan Database mechanics second (handles fluids/battery/electrics under Database)
            GameObject dbObj = GameObject.Find("Database");
            if (dbObj != null)
            {
                PlayMakerFSM[] dbFsms = dbObj.GetComponentsInChildren<PlayMakerFSM>(true);
                for (int i = 0; i < dbFsms.Length; i++) ClassifyFsm(dbFsms[i]);
            }

            // Fallback global search for any MSC parts or gauge FSMs whose hierarchy sits outside the car root
            string[] partSearches = new string[]
            {
                "camshaft", "distributor", "carburat", "carburet", "racingcarb",
                "alternator", "rocker", "gear", "strut", "shock", "rally", "cooling",
                "afr", "oil", "gauge", "engine", "radiator", "water", "databasemotor",
                "carsimulation", "battery", "electric"
            };

            PlayMakerFSM[] allFsms = UnityEngine.Object.FindObjectsOfType<PlayMakerFSM>();
            for (int i = 0; i < allFsms.Length; i++)
            {
                PlayMakerFSM fsm = allFsms[i];
                if (fsm == null || fsm.gameObject == null) continue;
                string goName = fsm.gameObject.name;

                for (int k = 0; k < partSearches.Length; k++)
                {
                    if (goName.IndexOf(partSearches[k], StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        ClassifyFsm(fsm);
                        break;
                    }
                }
            }

            // Global variable fallbacks for EngineTemp / OilPressure
            if (engineTempVar == null)
            {
                engineTempVar = FsmHelper.FindGlobalFloat("EngineTemp", "WaterTemp", "CoolantTemp");
            }
            if (oilPressureVar == null)
            {
                oilPressureVar = FsmHelper.FindGlobalFloat("OilPressure");
            }
        }

        private void ClassifyFsm(PlayMakerFSM fsm)
        {
            if (fsm == null || fsm.gameObject == null || fsm.FsmVariables == null) return;
            string goName = fsm.gameObject.name;
            string fsmName = fsm.FsmName;

            // 1. Camshaft Gear
            if (goName.IndexOf("Camshaft", StringComparison.OrdinalIgnoreCase) >= 0 && camshaftVar == null)
            {
                FsmFloat f = FindFloatByKeysOrSubstrings(fsm,
                    new string[] { "Angle", "CamshaftAngle", "Timing", "Adjust" },
                    new string[] { "angle", "timing", "adjust" });
                if (f != null)
                {
                    camshaftFsm = fsm;
                    camshaftVar = f;
                }
            }

            // 2. Distributor (MSC uses SparkAngle)
            if (goName.IndexOf("Distributor", StringComparison.OrdinalIgnoreCase) >= 0 && distributorVar == null)
            {
                FsmFloat f = FindFloatByKeysOrSubstrings(fsm,
                    new string[] { "SparkAngle", "Angle", "Timing", "Advance", "SparkTiming", "Adjust", "Rotation", "Deg" },
                    new string[] { "spark", "angle", "timing", "advance", "adjust" });
                if (f != null)
                {
                    distributorFsm = fsm;
                    distributorVar = f;
                }
            }

            // 3. Carburetor / AFR (MSC spells it "carburator", "twin carburator", "racing carburators")
            bool isCarbObject =
                goName.IndexOf("Carburat", StringComparison.OrdinalIgnoreCase) >= 0 ||
                goName.IndexOf("Carburet", StringComparison.OrdinalIgnoreCase) >= 0 ||
                goName.IndexOf("RacingCarb", StringComparison.OrdinalIgnoreCase) >= 0;

            bool isAfrSource =
                isCarbObject ||
                goName.IndexOf("AFR", StringComparison.OrdinalIgnoreCase) >= 0 ||
                goName.IndexOf("CarSimulation", StringComparison.OrdinalIgnoreCase) >= 0 ||
                fsmName.IndexOf("AFR", StringComparison.OrdinalIgnoreCase) >= 0 ||
                fsmName.IndexOf("Fuel", StringComparison.OrdinalIgnoreCase) >= 0 ||
                fsmName.IndexOf("Carb", StringComparison.OrdinalIgnoreCase) >= 0;

            if (isAfrSource)
            {
                // Prefer live Air-Fuel Ratio variable if present
                FsmFloat liveAfr = FindFloatByKeysOrSubstrings(fsm,
                    new string[] { "AFR", "AirFuelRatio", "AirFuel", "FuelRatio", "CurrentAFR" },
                    new string[] { "afr", "airfuel" });

                if (liveAfr != null)
                {
                    carburetorFsm = fsm;
                    afrVar = liveAfr;
                }
                else if (isCarbObject && afrVar == null)
                {
                    // Fallback to screw setting (IdleAdjust / Adjust / Mixture / Adjust1..4)
                    FsmFloat adj = FindFloatByKeysOrSubstrings(fsm,
                        new string[] { "IdleAdjust", "Mixture", "Adjust", "Screw" },
                        new string[] { "idleadjust", "mixture", "mix", "adjust" });
                    if (adj != null)
                    {
                        carburetorFsm = fsm;
                        afrVar = adj;
                    }

                    if (racingCarbVars.Count == 0)
                    {
                        for (int b = 1; b <= 4; b++)
                        {
                            FsmFloat barrel = FsmHelper.FindFsmFloat(fsm,
                                "Adjust" + b, "IdleAdjust" + b, "Carb" + b, "Barrel" + b);
                            if (barrel != null) racingCarbVars.Add(barrel);
                        }
                    }
                }
            }

            // 3b. Alternator Belt Tightness / Rotation (MSC saves alternatorrotation ~7.0 at 2 ticks loose)
            if (goName.IndexOf("Alternator", StringComparison.OrdinalIgnoreCase) >= 0 &&
                goName.IndexOf("Wire", StringComparison.OrdinalIgnoreCase) < 0 &&
                alternatorBeltVar == null)
            {
                FsmFloat beltFloat = FsmHelper.FindFsmFloat(fsm,
                    "BeltTension", "BeltTightness", "AlternatorRotation", "Rotation", "Tension", "Belt", "Angle", "Adjust");

                if (beltFloat == null && fsm.FsmVariables.FloatVariables != null)
                {
                    FsmFloat[] floats = fsm.FsmVariables.FloatVariables;
                    for (int i = 0; i < floats.Length; i++)
                    {
                        FsmFloat f = floats[i];
                        if (f == null || string.IsNullOrEmpty(f.Name)) continue;
                        string lower = f.Name.ToLowerInvariant();
                        if (lower.IndexOf("wear", StringComparison.Ordinal) >= 0 ||
                            lower.IndexOf("bolt", StringComparison.Ordinal) >= 0 ||
                            lower.IndexOf("tight", StringComparison.Ordinal) >= 0 ||
                            lower.IndexOf("charge", StringComparison.Ordinal) >= 0 ||
                            lower.IndexOf("volt", StringComparison.Ordinal) >= 0 ||
                            lower.IndexOf("amp", StringComparison.Ordinal) >= 0 ||
                            lower.IndexOf("rpm", StringComparison.Ordinal) >= 0) continue;

                        if (lower.IndexOf("rotat", StringComparison.Ordinal) >= 0 ||
                            lower.IndexOf("belt", StringComparison.Ordinal) >= 0 ||
                            lower.IndexOf("tension", StringComparison.Ordinal) >= 0 ||
                            lower.IndexOf("angle", StringComparison.Ordinal) >= 0)
                        {
                            beltFloat = f;
                            break;
                        }
                    }
                }

                if (beltFloat != null)
                {
                    alternatorBeltFsm = fsm;
                    alternatorBeltVar = beltFloat;
                }
            }

            // 4. Rocker Shaft Valves (MSC uses Cyl1In..Cyl4In / Cyl1Ex..Cyl4Ex or Intake1..4 / Exhaust1..4)
            if (goName.IndexOf("Rocker", StringComparison.OrdinalIgnoreCase) >= 0 && rockerFsm == null)
            {
                if (TryBindRockerVariables(fsm))
                {
                    rockerFsm = fsm;
                }
            }

            // 5. Final Drive Ratio
            if (goName.IndexOf("FinalGear", StringComparison.OrdinalIgnoreCase) >= 0 && finalGearFsm == null)
            {
                finalGearFsm = fsm;
            }

            // 6. Engine Temp & Oil Pressure (avoid generic non-engine temp or OilLevel)
            if (engineTempVar == null)
            {
                bool isThermalFsm =
                    goName.IndexOf("Cool", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    goName.IndexOf("Engine", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    goName.IndexOf("Water", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    goName.IndexOf("Radiator", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    fsmName.IndexOf("Cool", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    fsmName.IndexOf("Temp", StringComparison.OrdinalIgnoreCase) >= 0;

                engineTempVar = isThermalFsm
                    ? FindFloatByKeysOrSubstrings(fsm,
                        new string[] { "EngineTemp", "WaterTemp", "CoolantTemp", "Temp" },
                        new string[] { "enginetemp", "watertemp", "coolanttemp" })
                    : FsmHelper.FindFsmFloat(fsm, "EngineTemp", "WaterTemp", "CoolantTemp");
            }

            if (oilPressureVar == null)
            {
                bool isOilFsm =
                    goName.IndexOf("Oil", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    fsmName.IndexOf("Oil", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    fsmName.IndexOf("Engine", StringComparison.OrdinalIgnoreCase) >= 0;

                oilPressureVar = isOilFsm
                    ? FindFloatByKeysOrSubstrings(fsm,
                        new string[] { "OilPressure", "Pressure" },
                        new string[] { "oilpressure" })
                    : FsmHelper.FindFsmFloat(fsm, "OilPressure");
            }

            // 6b. Battery Charge / Dead State (installed battery(Clone), Electrics, or DatabaseMechanics)
            if (batteryChargeVar == null)
            {
                bool isBatteryFsm =
                    (goName.IndexOf("Battery", StringComparison.OrdinalIgnoreCase) >= 0 &&
                     goName.IndexOf("Charger", StringComparison.OrdinalIgnoreCase) < 0) ||
                    goName.IndexOf("Electric", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    fsmName.IndexOf("Battery", StringComparison.OrdinalIgnoreCase) >= 0;

                if (isBatteryFsm)
                {
                    FsmFloat ch = FsmHelper.FindFsmFloat(fsm, "CurrentCharge", "BatteryCharge", "Charge", "Voltage", "BatteryVoltage");
                    if (ch != null)
                    {
                        batteryFsm = fsm;
                        batteryChargeVar = ch;
                        batteryMaxChargeVar = FsmHelper.FindFsmFloat(fsm, "MaxCharge", "ChargeMax", "BatteryMax");
                        batteryDeadVar = FsmHelper.FindFsmBool(fsm, "Dead", "BatteryDead", "Broken", "Damaged");
                    }
                }
            }

            // 7. Rally / Aftermarket Suspension Struts
            if (goName.IndexOf("Strut", StringComparison.OrdinalIgnoreCase) >= 0 ||
                goName.IndexOf("Shock", StringComparison.OrdinalIgnoreCase) >= 0 ||
                goName.IndexOf("Rally", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                if (!suspensionFsms.Contains(fsm)) suspensionFsms.Add(fsm);
            }
        }

        private bool TryBindRockerVariables(PlayMakerFSM fsm)
        {
            FsmFloat[] inFound = new FsmFloat[4];
            FsmFloat[] exFound = new FsmFloat[4];

            inFound[0] = FsmHelper.FindFsmFloat(fsm, "Cyl1In", "Cylinder1In", "Intake1", "In1", "Valve1", "ValveIn1", "Adjust1", "Screw1");
            inFound[1] = FsmHelper.FindFsmFloat(fsm, "Cyl2In", "Cylinder2In", "Intake2", "In2", "Valve3", "ValveIn2", "Adjust3", "Screw3");
            inFound[2] = FsmHelper.FindFsmFloat(fsm, "Cyl3In", "Cylinder3In", "Intake3", "In3", "Valve5", "ValveIn3", "Adjust5", "Screw5");
            inFound[3] = FsmHelper.FindFsmFloat(fsm, "Cyl4In", "Cylinder4In", "Intake4", "In4", "Valve7", "ValveIn4", "Adjust7", "Screw7");

            exFound[0] = FsmHelper.FindFsmFloat(fsm, "Cyl1Ex", "Cylinder1Ex", "Exhaust1", "Ex1", "Valve2", "ValveEx1", "Adjust2", "Screw2");
            exFound[1] = FsmHelper.FindFsmFloat(fsm, "Cyl2Ex", "Cylinder2Ex", "Exhaust2", "Ex2", "Valve4", "ValveEx2", "Adjust4", "Screw4");
            exFound[2] = FsmHelper.FindFsmFloat(fsm, "Cyl3Ex", "Cylinder3Ex", "Exhaust3", "Ex3", "Valve6", "ValveEx3", "Adjust6", "Screw6");
            exFound[3] = FsmHelper.FindFsmFloat(fsm, "Cyl4Ex", "Cylinder4Ex", "Exhaust4", "Ex4", "Valve8", "ValveEx4", "Adjust8", "Screw8");

            int matched = 0;
            for (int i = 0; i < 4; i++)
            {
                if (inFound[i] != null) matched++;
                if (exFound[i] != null) matched++;
            }

            // Fallback substring scan across FloatVariables if naming differs slightly
            if (matched < 4 && fsm.FsmVariables.FloatVariables != null)
            {
                FsmFloat[] floats = fsm.FsmVariables.FloatVariables;
                for (int i = 0; i < floats.Length; i++)
                {
                    FsmFloat f = floats[i];
                    if (f == null || string.IsNullOrEmpty(f.Name)) continue;
                    string n = f.Name.ToLowerInvariant();

                    int cylIdx = -1;
                    if (n.IndexOf("1", StringComparison.Ordinal) >= 0) cylIdx = 0;
                    else if (n.IndexOf("2", StringComparison.Ordinal) >= 0) cylIdx = 1;
                    else if (n.IndexOf("3", StringComparison.Ordinal) >= 0) cylIdx = 2;
                    else if (n.IndexOf("4", StringComparison.Ordinal) >= 0) cylIdx = 3;

                    if (cylIdx < 0) continue;

                    if ((n.IndexOf("in", StringComparison.Ordinal) >= 0) && inFound[cylIdx] == null)
                    {
                        inFound[cylIdx] = f;
                        matched++;
                    }
                    else if ((n.IndexOf("ex", StringComparison.Ordinal) >= 0) && exFound[cylIdx] == null)
                    {
                        exFound[cylIdx] = f;
                        matched++;
                    }
                }
            }

            if (matched == 0) return false;

            for (int i = 0; i < 4; i++)
            {
                intakeVars[i] = inFound[i];
                exhaustVars[i] = exFound[i];
            }
            return true;
        }

        private static FsmFloat FindFloatByKeysOrSubstrings(PlayMakerFSM fsm, string[] exactKeys, string[] lowerSubstrings)
        {
            FsmFloat exact = FsmHelper.FindFsmFloat(fsm, exactKeys);
            if (exact != null) return exact;

            if (fsm == null || fsm.FsmVariables == null || fsm.FsmVariables.FloatVariables == null || lowerSubstrings == null)
            {
                return null;
            }

            FsmFloat[] allFloats = fsm.FsmVariables.FloatVariables;
            for (int i = 0; i < allFloats.Length; i++)
            {
                FsmFloat f = allFloats[i];
                if (f == null || string.IsNullOrEmpty(f.Name)) continue;
                string lower = f.Name.ToLowerInvariant();
                if (lower.IndexOf("wear", StringComparison.Ordinal) >= 0 ||
                    lower.IndexOf("bolt", StringComparison.Ordinal) >= 0 ||
                    lower.IndexOf("tight", StringComparison.Ordinal) >= 0) continue;

                for (int s = 0; s < lowerSubstrings.Length; s++)
                {
                    if (lower.IndexOf(lowerSubstrings[s], StringComparison.Ordinal) >= 0)
                    {
                        return f;
                    }
                }
            }

            return null;
        }

        public void FixedUpdate()
        {
            if (vehicleObj == null)
            {
                rescanCooldown -= Time.fixedDeltaTime;
                if (rescanCooldown <= 0f)
                {
                    rescanCooldown = 1.5f;
                    BindVehicle(TargetVehicleName);
                }
                return;
            }

            if (distributorVar == null || (afrVar == null && racingCarbVars.Count == 0) ||
                alternatorBeltVar == null || rockerFsm == null || engineTempVar == null ||
                oilPressureVar == null || batteryChargeVar == null)
            {
                rescanCooldown -= Time.fixedDeltaTime;
                if (rescanCooldown <= 0f)
                {
                    rescanCooldown = 2.0f;
                    try { DiscoverTuningFsms(); } catch { }
                }
            }

            RefreshReadout();
        }

        public void RefreshReadout()
        {
            Readout.VehicleName = TargetVehicleName;
            Readout.VehicleFound = vehicleObj != null;
            if (vehicleObj == null) return;

            try
            {
                Rigidbody rb = vehicleObj.GetComponent<Rigidbody>();
                if (rb != null) Readout.SpeedKmh = rb.velocity.magnitude * 3.6f;

                if (drivetrain != null)
                {
                    Readout.Rpm = ReflectionHelper.GetFloat(drivetrain, 0f, "rpm");
                    Readout.Gear = ReflectionHelper.GetInt(drivetrain, 0, "gear");
                    Readout.FinalDriveRatio = ReflectionHelper.GetFloat(drivetrain, 0f, "finalDriveRatio");
                }

                if (finalGearFsm != null && Readout.FinalDriveRatio <= 0.01f)
                {
                    FsmFloat fg = FsmHelper.FindFsmFloat(finalGearFsm, "Ratio", "FinalDrive", "GearRatio");
                    if (fg != null) Readout.FinalDriveRatio = fg.Value;
                }

                Readout.EngineTemp = engineTempVar != null ? engineTempVar.Value : 0f;
                Readout.OilPressure = oilPressureVar != null ? oilPressureVar.Value : 0f;

                Readout.HasBatteryData = batteryFsm != null && batteryChargeVar != null;
                if (Readout.HasBatteryData)
                {
                    Readout.BatteryCharge = batteryChargeVar.Value;
                    Readout.BatteryMaxCharge = batteryMaxChargeVar != null ? batteryMaxChargeVar.Value : 0f;
                    Readout.BatteryDeadFlag = batteryDeadVar != null && batteryDeadVar.Value;
                }

                Readout.HasCamshaftData = camshaftFsm != null && camshaftVar != null;
                if (Readout.HasCamshaftData) Readout.CamshaftAngleDeg = camshaftVar.Value;

                Readout.HasDistributorData = distributorFsm != null && distributorVar != null;
                if (Readout.HasDistributorData) Readout.DistributorAngleDeg = distributorVar.Value;

                if (carburetorFsm != null && afrVar != null)
                {
                    Readout.HasCarburetorData = true;
                    Readout.CarburetorAfr = afrVar.Value;
                }
                else if (racingCarbVars.Count > 0)
                {
                    float sum = 0f;
                    for (int i = 0; i < racingCarbVars.Count; i++) sum += racingCarbVars[i].Value;
                    Readout.HasCarburetorData = true;
                    Readout.CarburetorAfr = sum / racingCarbVars.Count;
                }
                else
                {
                    Readout.HasCarburetorData = false;
                }

                Readout.HasAlternatorBeltData = alternatorBeltFsm != null && alternatorBeltVar != null;
                if (Readout.HasAlternatorBeltData) Readout.AlternatorBeltTension = alternatorBeltVar.Value;

                // Rocker Shaft 8 valves
                Readout.HasRockerData = rockerFsm != null;
                if (Readout.HasRockerData)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        Readout.IntakeValves[i] = intakeVars[i] != null ? intakeVars[i].Value : 0f;
                        Readout.ExhaustValves[i] = exhaustVars[i] != null ? exhaustVars[i].Value : 0f;
                    }
                }

                // Suspension & Springs (UnityCar Axles + WheelColliders fallback + Rally FSMs)
                bool hasValidWheel = wheelColliders.Count >= 4 && wheelColliders[0] != null && wheelColliders[2] != null;
                Readout.HasSuspensionData = frontAxleObj != null || rearAxleObj != null || hasValidWheel;
                if (frontAxleObj != null)
                {
                    Readout.FrontSpringRate = ReflectionHelper.GetFloat(frontAxleObj, 0f, "springRate", "suspensionRate");
                    Readout.FrontBump = ReflectionHelper.GetFloat(frontAxleObj, 0f, "bumpRate", "shockRate", "damper");
                    Readout.FrontRebound = ReflectionHelper.GetFloat(frontAxleObj, 0f, "reboundRate", "shockRate", "damper");
                    Readout.FrontTravel = ReflectionHelper.GetFloat(frontAxleObj, 0f, "suspensionTravel");
                    Readout.FrontAntiRoll = ReflectionHelper.GetFloat(frontAxleObj, 0f, "antiRollBarRate");
                    Readout.FrontCamber = ReflectionHelper.GetFloat(frontAxleObj, 0f, "camber");
                }
                if (rearAxleObj != null)
                {
                    Readout.RearSpringRate = ReflectionHelper.GetFloat(rearAxleObj, 0f, "springRate", "suspensionRate");
                    Readout.RearBump = ReflectionHelper.GetFloat(rearAxleObj, 0f, "bumpRate", "shockRate", "damper");
                    Readout.RearRebound = ReflectionHelper.GetFloat(rearAxleObj, 0f, "reboundRate", "shockRate", "damper");
                    Readout.RearTravel = ReflectionHelper.GetFloat(rearAxleObj, 0f, "suspensionTravel");
                    Readout.RearAntiRoll = ReflectionHelper.GetFloat(rearAxleObj, 0f, "antiRollBarRate");
                    Readout.RearCamber = ReflectionHelper.GetFloat(rearAxleObj, 0f, "camber");
                }

                if (hasValidWheel && Readout.FrontSpringRate <= 0.01f)
                {
                    Readout.FrontSpringRate = wheelColliders[0].suspensionSpring.spring;
                    Readout.FrontBump = wheelColliders[0].suspensionSpring.damper;
                    Readout.FrontRebound = wheelColliders[0].suspensionSpring.damper;
                    Readout.FrontTravel = wheelColliders[0].suspensionDistance;

                    Readout.RearSpringRate = wheelColliders[2].suspensionSpring.spring;
                    Readout.RearBump = wheelColliders[2].suspensionSpring.damper;
                    Readout.RearRebound = wheelColliders[2].suspensionSpring.damper;
                    Readout.RearTravel = wheelColliders[2].suspensionDistance;
                }

                for (int i = 0; i < suspensionFsms.Count; i++)
                {
                    PlayMakerFSM sf = suspensionFsms[i];
                    if (sf == null) continue;
                    bool isFront = sf.gameObject.name.IndexOf("Front", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   sf.gameObject.name.IndexOf("FL", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   sf.gameObject.name.IndexOf("FR", StringComparison.OrdinalIgnoreCase) >= 0;

                    FsmFloat bump = FsmHelper.FindFsmFloat(sf, "Bump", "Compression");
                    FsmFloat reb = FsmHelper.FindFsmFloat(sf, "Rebound", "Extension");
                    if (isFront)
                    {
                        if (bump != null) Readout.FrontBump = bump.Value;
                        if (reb != null) Readout.FrontRebound = reb.Value;
                    }
                    else
                    {
                        if (bump != null) Readout.RearBump = bump.Value;
                        if (reb != null) Readout.RearRebound = reb.Value;
                    }
                }
            }
            catch
            {
                // Safe fallback when switching or resetting saves mid-frame
                Reset();
            }
        }
    }
}
