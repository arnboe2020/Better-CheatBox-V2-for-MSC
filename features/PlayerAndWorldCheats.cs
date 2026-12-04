using System;
using System.Collections.Generic;
using BetterCheatboxV2.Utils;
using HutongGames.PlayMaker;
using UnityEngine;

namespace BetterCheatboxV2.Features
{
    public class PlayerKeyEntry
    {
        public string Label;
        public string GlobalVarName;
        public FsmInt KeyValue;
    }

    public class RefillVehicleSpec
    {
        public string DisplayName;
        public string VehicleObjName;
        public string TankPath;
        public float MaxFuel;
    }

    public class RefillReportEntry
    {
        public string DisplayName;
        public bool FuelRefilled;
        public float FuelAdded;
        public float FuelNow;
        public float MaxFuel;
        public string ExtraSummary;
    }

    public class PlayerAndWorldCheats
    {
        public bool GodMode;
        public bool NoClipEnabled;
        public float NoClipSpeed = 16.0f;
        public string LastStatus = "Ready";

        private GameObject playerObj;
        private CharacterController charController;
        private GameObject copController;
        private GameObject copsAtHome;
        private readonly List<PlayerKeyEntry> playerKeys = new List<PlayerKeyEntry>();

        public readonly List<RefillReportEntry> LastRefillReport = new List<RefillReportEntry>();

        public static readonly RefillVehicleSpec[] RefillVehicleSpecs = new RefillVehicleSpec[]
        {
            new RefillVehicleSpec { DisplayName = "Satsuma", VehicleObjName = "SATSUMA(557kg, 248)", TankPath = "Database/DatabaseMechanics/FuelTank", MaxFuel = 36f },
            new RefillVehicleSpec { DisplayName = "Hayosiko", VehicleObjName = "HAYOSIKO(1500kg, 250)", TankPath = "HAYOSIKO(1500kg, 250)/FuelTank", MaxFuel = 40f },
            new RefillVehicleSpec { DisplayName = "Gifu", VehicleObjName = "GIFU(750/450psi)", TankPath = "GIFU(750/450psi)/FuelTank", MaxFuel = 300f },
            new RefillVehicleSpec { DisplayName = "Kekmet", VehicleObjName = "KEKMET(350-400psi)", TankPath = "KEKMET(350-400psi)/FuelTank", MaxFuel = 65f },
            new RefillVehicleSpec { DisplayName = "Ferndale", VehicleObjName = "FERNDALE(1630kg)", TankPath = "FERNDALE(1630kg)/FuelTank", MaxFuel = 79f },
            new RefillVehicleSpec { DisplayName = "Ruscko", VehicleObjName = "RCO_RUSCKO12(270)", TankPath = "RCO_RUSCKO12(270)/FuelTank", MaxFuel = 30f },
            new RefillVehicleSpec { DisplayName = "Jonnez ES", VehicleObjName = "JONNEZ ES(Clone)", TankPath = "JONNEZ ES(Clone)/FuelTank", MaxFuel = 3.4f },
            new RefillVehicleSpec { DisplayName = "Boat", VehicleObjName = "BOAT", TankPath = "BOAT/GFX/Motor/Pivot/FuelTank", MaxFuel = 4f }
        };

        public void Initialize()
        {
            playerObj = GameObject.Find("PLAYER");
            if (playerObj != null) charController = playerObj.GetComponent<CharacterController>();

            GameObject policeRoot = GameObject.Find("TRAFFIC/Police");
            if (policeRoot != null && policeRoot.transform.childCount > 0)
            {
                copController = policeRoot.transform.GetChild(0).gameObject;
            }
            else
            {
                copController = policeRoot;
            }

            copsAtHome = FindInactiveOrActiveByName("COPS");

            playerKeys.Clear();
            AddKeyEntry("Ferndale Key", "PlayerKeyFerndale");
            AddKeyEntry("Gifu Key", "PlayerKeyGifu");
            AddKeyEntry("Hayosiko Key", "PlayerKeyHayosiko");
            AddKeyEntry("Home Key", "PlayerKeyHome");
            AddKeyEntry("Ruscko Key", "PlayerKeyRuscko");
            AddKeyEntry("Satsuma Key", "PlayerKeySatsuma");
        }

        private void AddKeyEntry(string label, string globalVarName)
        {
            playerKeys.Add(new PlayerKeyEntry
            {
                Label = label,
                GlobalVarName = globalVarName,
                KeyValue = FsmHelper.FindGlobalInt(globalVarName)
            });
        }

        private static GameObject FindInactiveOrActiveByName(string exactName)
        {
            GameObject active = GameObject.Find(exactName);
            if (active != null) return active;

            Transform[] all = Resources.FindObjectsOfTypeAll<Transform>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && string.Equals(all[i].name, exactName, StringComparison.Ordinal))
                {
                    return all[i].gameObject;
                }
            }
            return null;
        }

        public List<PlayerKeyEntry> GetPlayerKeys()
        {
            for (int i = 0; i < playerKeys.Count; i++)
            {
                if (playerKeys[i].KeyValue == null)
                {
                    playerKeys[i].KeyValue = FsmHelper.FindGlobalInt(playerKeys[i].GlobalVarName);
                }
            }
            return playerKeys;
        }

        public bool HasRoadPolice { get { return copController != null; } }
        public bool IsRoadPoliceEnabled { get { return copController != null && copController.activeSelf; } }

        public void ToggleRoadPolice()
        {
            if (copController == null) Initialize();
            if (copController == null) { LastStatus = "Road police object not found."; return; }
            copController.SetActive(!copController.activeSelf);
            LastStatus = copController.activeSelf ? "Road police: ON" : "Road police: OFF";
        }

        public bool HasCopsAtHome { get { return copsAtHome != null; } }
        public bool IsCopsAtHomeEnabled { get { return copsAtHome != null && copsAtHome.activeSelf; } }

        public void ToggleCopsAtHome()
        {
            if (copsAtHome == null) Initialize();
            if (copsAtHome == null) { LastStatus = "Home cops object not found."; return; }
            copsAtHome.SetActive(!copsAtHome.activeSelf);
            LastStatus = copsAtHome.activeSelf ? "Cops at home: ON" : "Cops at home: OFF";
        }

        public void Update()
        {
            if (playerObj == null) Initialize();

            if (GodMode) ClampNeedsSafe();
            if (NoClipEnabled && playerObj != null) RunNoClip();
        }

        public void ClampNeedsSafe()
        {
            FsmHelper.SetGlobalFloat(0f, "PlayerHunger");
            FsmHelper.SetGlobalFloat(0f, "PlayerThirst");
            FsmHelper.SetGlobalFloat(0f, "PlayerStress");
            FsmHelper.SetGlobalFloat(0f, "PlayerFatigue");
            FsmHelper.SetGlobalFloat(0f, "PlayerDirtiness");
            FsmHelper.SetGlobalFloat(0f, "PlayerUrine");
            FsmHelper.SetGlobalBool(false, "PlayerDead");
        }

        public void SetFullFatigue()
        {
            GodMode = false;
            FsmHelper.SetGlobalFloat(100f, "PlayerFatigue");
            LastStatus = "Fatigue set to 100% (God Mode paused so you can sleep).";
        }

        public void SaveAndQuitToMenu()
        {
            PlayMakerFSM.BroadcastEvent("SAVEGAME");
#pragma warning disable 0618
            Application.LoadLevel("MainMenu");
#pragma warning restore 0618
        }

        public float GetPlayerMoney()
        {
            FsmFloat money = FsmHelper.FindGlobalFloat("PlayerMoney");
            return money != null ? money.Value : 0f;
        }

        public void AddMoney(float delta)
        {
            FsmFloat money = FsmHelper.FindGlobalFloat("PlayerMoney");
            if (money != null)
            {
                money.Value = Mathf.Max(0f, money.Value + delta);
                LastStatus = string.Format("Money: {0:F0} mk", money.Value);
            }
        }

        public void SetMoney(float exact)
        {
            if (FsmHelper.SetGlobalFloat(Mathf.Max(0f, exact), "PlayerMoney"))
            {
                LastStatus = string.Format("Money set to {0:F0} mk", exact);
            }
        }

        public void ClearPoliceFines()
        {
            FsmHelper.SetGlobalFloat(0f, "PlayerFines", "FineTotal", "PoliceFine");
            FsmHelper.SetGlobalInt(0, "Wanted", "PoliceWanted", "JailDays");
            FsmHelper.SetGlobalBool(false, "PlayerWanted", "PoliceChasing");
            LastStatus = "Cleared police fines & wanted status.";
        }

        public void ToggleNoClip()
        {
            if (playerObj == null) Initialize();
            NoClipEnabled = !NoClipEnabled;
            if (charController != null) charController.enabled = !NoClipEnabled;
            LastStatus = NoClipEnabled ? "NoClip ENABLED (WASD + Space/Ctrl, Scroll = Speed)" : "NoClip DISABLED";
        }

        private void RunNoClip()
        {
            if (charController != null && charController.enabled) charController.enabled = false;

            Transform cam = Camera.main != null ? Camera.main.transform : playerObj.transform;
            Vector3 move = Vector3.zero;

            if (Input.GetKey(KeyCode.W)) move += cam.forward;
            if (Input.GetKey(KeyCode.S)) move -= cam.forward;
            if (Input.GetKey(KeyCode.D)) move += cam.right;
            if (Input.GetKey(KeyCode.A)) move -= cam.right;
            if (Input.GetKey(KeyCode.Space)) move += Vector3.up;
            if (Input.GetKey(KeyCode.LeftControl)) move -= Vector3.up;

            float wheel = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(wheel) > 0.001f)
            {
                float step = Input.GetKey(KeyCode.LeftAlt) ? 5f : 20f;
                NoClipSpeed = Mathf.Clamp(NoClipSpeed + wheel * step, 1f, 120f);
            }

            float boost = Input.GetKey(KeyCode.LeftShift) ? 2.5f : 1.0f;
            if (move.sqrMagnitude > 0.0001f)
            {
                playerObj.transform.position += move.normalized * (NoClipSpeed * boost * Time.unscaledDeltaTime);
            }
        }

        public void UnflipVehicle(string vehicleName)
        {
            GameObject v = GameObject.Find(vehicleName);
            if (v == null) { LastStatus = "Vehicle not found: " + vehicleName; return; }

            Rigidbody rb = v.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            v.transform.position += Vector3.up * 1.1f;
            v.transform.rotation = Quaternion.Euler(0f, v.transform.eulerAngles.y, 0f);
            LastStatus = "Unflipped " + vehicleName.Split('(')[0];
        }

        public List<RefillReportEntry> ApplySelectiveRefill(
            bool[] selectedVehicles,
            bool refillFuel,
            bool refillOil,
            bool refillCoolant,
            bool refillBrakeClutch,
            bool refillBattery)
        {
            LastRefillReport.Clear();
            float totalFuelAdded = 0f;
            int refilledCount = 0;

            for (int i = 0; i < RefillVehicleSpecs.Length; i++)
            {
                if (selectedVehicles == null || i >= selectedVehicles.Length || !selectedVehicles[i]) continue;

                RefillVehicleSpec spec = RefillVehicleSpecs[i];
                RefillReportEntry report = new RefillReportEntry
                {
                    DisplayName = spec.DisplayName,
                    MaxFuel = spec.MaxFuel
                };

                bool touchedAnything = false;

                if (refillFuel)
                {
                    FsmFloat fuelVar = FindFuelVarForSpec(spec);
                    if (fuelVar != null)
                    {
                        float before = fuelVar.Value;
                        fuelVar.Value = spec.MaxFuel;
                        float added = Mathf.Max(0f, spec.MaxFuel - before);
                        report.FuelRefilled = true;
                        report.FuelAdded = added;
                        report.FuelNow = spec.MaxFuel;
                        totalFuelAdded += added;
                        touchedAnything = true;
                    }
                }

                List<string> extras = new List<string>();
                if (refillOil || refillCoolant || refillBrakeClutch || refillBattery)
                {
                    List<PlayMakerFSM> candidateFsms = CollectFluidFsmsForVehicle(spec);
                    bool didOil = false, didCoolant = false, didBrake = false, didBatt = false;
                    float targetCoolant = GetTargetCoolantLiters(spec);

                    for (int f = 0; f < candidateFsms.Count; f++)
                    {
                        PlayMakerFSM fsm = candidateFsms[f];
                        if (fsm == null || fsm.gameObject == null) continue;
                        string goName = fsm.gameObject.name;
                        string fsmName = fsm.FsmName;

                        if (refillOil && TryRefillOil(fsm, goName, fsmName)) didOil = true;
                        if (refillCoolant && TryRefillCoolant(fsm, goName, fsmName, targetCoolant)) didCoolant = true;
                        if (refillBrakeClutch && TryRefillBrakeClutch(fsm, goName, fsmName)) didBrake = true;
                        if (refillBattery && TryRefillBattery(fsm, goName, fsmName)) didBatt = true;
                    }

                    if (didOil) extras.Add("Oil");
                    if (didCoolant) extras.Add("Coolant");
                    if (didBrake) extras.Add("Brake/Clutch");
                    if (didBatt) extras.Add("Battery");
                    if (extras.Count > 0) touchedAnything = true;
                }

                report.ExtraSummary = extras.Count > 0 ? string.Join(", ", extras.ToArray()) : string.Empty;
                if (touchedAnything) refilledCount++;
                LastRefillReport.Add(report);
            }

            LastStatus = refilledCount > 0
                ? string.Format("Refilled {0} vehicle(s) (+{1:F1} L fuel total)", refilledCount, totalFuelAdded)
                : "No selected vehicle tanks/fluids were found.";
            return LastRefillReport;
        }

        private static float GetTargetCoolantLiters(RefillVehicleSpec spec)
        {
            if (spec != null && spec.DisplayName == "Satsuma")
            {
                if (GameObject.Find("racing radiator(Clone)") != null) return 7.5f;
                return 5.5f;
            }
            return 100f;
        }

        private static List<PlayMakerFSM> CollectFluidFsmsForVehicle(RefillVehicleSpec spec)
        {
            List<PlayMakerFSM> result = new List<PlayMakerFSM>();
            if (spec == null) return result;

            GameObject v = GameObject.Find(spec.VehicleObjName);
            if (v != null)
            {
                PlayMakerFSM[] childFsms = v.GetComponentsInChildren<PlayMakerFSM>(true);
                for (int i = 0; i < childFsms.Length; i++)
                {
                    if (childFsms[i] != null && !result.Contains(childFsms[i])) result.Add(childFsms[i]);
                }
            }

            if (spec.DisplayName == "Satsuma")
            {
                GameObject db = GameObject.Find("Database");
                if (db != null)
                {
                    PlayMakerFSM[] dbFsms = db.GetComponentsInChildren<PlayMakerFSM>(true);
                    for (int i = 0; i < dbFsms.Length; i++)
                    {
                        if (dbFsms[i] != null && !result.Contains(dbFsms[i])) result.Add(dbFsms[i]);
                    }
                }

                string[] satsumaPartNames = new string[]
                {
                    "radiator(Clone)",
                    "racing radiator(Clone)",
                    "battery(Clone)",
                    "oilpan(Clone)",
                    "brake master cylinder(Clone)",
                    "clutch master cylinder(Clone)"
                };

                for (int p = 0; p < satsumaPartNames.Length; p++)
                {
                    GameObject part = GameObject.Find(satsumaPartNames[p]);
                    if (part == null) continue;
                    PlayMakerFSM[] pFsms = part.GetComponentsInChildren<PlayMakerFSM>(true);
                    for (int i = 0; i < pFsms.Length; i++)
                    {
                        if (pFsms[i] != null && !result.Contains(pFsms[i])) result.Add(pFsms[i]);
                    }
                }
            }

            return result;
        }

        private static bool TryRefillOil(PlayMakerFSM fsm, string goName, string fsmName)
        {
            FsmFloat oilVar = FsmHelper.FindFsmFloat(fsm, "OilLevel", "Oil");
            if (oilVar == null) return false;

            if (string.Equals(oilVar.Name, "Oil", StringComparison.OrdinalIgnoreCase) &&
                goName.IndexOf("Oil", StringComparison.OrdinalIgnoreCase) < 0 &&
                fsmName.IndexOf("Oil", StringComparison.OrdinalIgnoreCase) < 0 &&
                goName.IndexOf("Engine", StringComparison.OrdinalIgnoreCase) < 0)
            {
                return false;
            }

            FsmFloat maxOil = FsmHelper.FindFsmFloat(fsm, "MaxOil", "OilMax", "Capacity");
            oilVar.Value = (maxOil != null && maxOil.Value > 0.1f) ? maxOil.Value : 100f;
            return true;
        }

        private static bool TryRefillCoolant(PlayMakerFSM fsm, string goName, string fsmName, float defaultWaterTarget)
        {
            FsmFloat coolantVar = FsmHelper.FindFsmFloat(fsm, "Coolant", "WaterLevel", "CoolantLevel", "RadiatorWater");
            if (coolantVar != null)
            {
                FsmFloat maxVar = FsmHelper.FindFsmFloat(fsm, "MaxWater", "MaxCoolant", "WaterMax", "Capacity");
                float val = (maxVar != null && maxVar.Value > 0.1f) ? maxVar.Value : 100f;
                coolantVar.Value = val;
                return true;
            }

            bool isCoolingContext =
                goName.IndexOf("Radiat", StringComparison.OrdinalIgnoreCase) >= 0 ||
                goName.IndexOf("Cool", StringComparison.OrdinalIgnoreCase) >= 0 ||
                fsmName.IndexOf("Radiat", StringComparison.OrdinalIgnoreCase) >= 0 ||
                fsmName.IndexOf("Cool", StringComparison.OrdinalIgnoreCase) >= 0 ||
                fsmName.IndexOf("Water", StringComparison.OrdinalIgnoreCase) >= 0;

            if (isCoolingContext)
            {
                FsmFloat waterVar = FsmHelper.FindFsmFloat(fsm, "Water", "Fluid", "FluidLevel", "Level");
                if (waterVar != null)
                {
                    FsmFloat maxVar = FsmHelper.FindFsmFloat(fsm, "MaxWater", "WaterMax", "MaxLevel", "Capacity");
                    waterVar.Value = (maxVar != null && maxVar.Value > 0.1f) ? maxVar.Value : defaultWaterTarget;
                    return true;
                }
            }

            return false;
        }

        private static bool TryRefillBrakeClutch(PlayMakerFSM fsm, string goName, string fsmName)
        {
            bool changed = false;
            if (FsmHelper.SetFloat(fsm, 100f, "BrakeFluid", "ClutchFluid")) changed = true;

            if (goName.IndexOf("Brake", StringComparison.OrdinalIgnoreCase) >= 0 ||
                goName.IndexOf("Clutch", StringComparison.OrdinalIgnoreCase) >= 0 ||
                fsmName.IndexOf("Brake", StringComparison.OrdinalIgnoreCase) >= 0 ||
                fsmName.IndexOf("Clutch", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                FsmFloat fluid = FsmHelper.FindFsmFloat(fsm, "Fluid", "FluidLevel", "Level");
                if (fluid != null)
                {
                    FsmFloat maxVar = FsmHelper.FindFsmFloat(fsm, "MaxFluid", "MaxLevel", "Capacity");
                    fluid.Value = (maxVar != null && maxVar.Value > 0.05f) ? maxVar.Value : 1.0f;
                    changed = true;
                }
            }

            return changed;
        }

        private static bool TryRefillBattery(PlayMakerFSM fsm, string goName, string fsmName)
        {
            FsmFloat chargeVar = FsmHelper.FindFsmFloat(fsm, "CurrentCharge", "BatteryCharge", "Charge");
            if (chargeVar == null) return false;

            if (string.Equals(chargeVar.Name, "Charge", StringComparison.OrdinalIgnoreCase) &&
                goName.IndexOf("Battery", StringComparison.OrdinalIgnoreCase) < 0 &&
                goName.IndexOf("Electric", StringComparison.OrdinalIgnoreCase) < 0 &&
                fsmName.IndexOf("Battery", StringComparison.OrdinalIgnoreCase) < 0 &&
                fsmName.IndexOf("Electric", StringComparison.OrdinalIgnoreCase) < 0)
            {
                return false;
            }

            if (string.Equals(chargeVar.Name, "CurrentCharge", StringComparison.OrdinalIgnoreCase))
            {
                chargeVar.Value = 125f;
            }
            else
            {
                FsmFloat maxVar = FsmHelper.FindFsmFloat(fsm, "ChargeMax", "MaxCharge");
                if (maxVar != null && !float.IsNaN(maxVar.Value) && maxVar.Value > 1f)
                {
                    if (maxVar.Value < 100f) maxVar.Value = 125f;
                    chargeVar.Value = maxVar.Value;
                }
                else
                {
                    chargeVar.Value = 125f;
                }
            }

            FsmBool deadBool = FsmHelper.FindFsmBool(fsm, "Dead", "BatteryDead", "Broken");
            if (deadBool != null) deadBool.Value = false;
            return true;
        }

        private static FsmFloat FindFuelVarForSpec(RefillVehicleSpec spec)
        {
            if (spec == null) return null;

            GameObject tankObj = GameObject.Find(spec.TankPath);
            if (tankObj != null)
            {
                PlayMakerFSM tankFsm = tankObj.GetComponent<PlayMakerFSM>();
                FsmFloat fv = FsmHelper.FindFsmFloat(tankFsm, "FuelLevel", "Fuel");
                if (fv != null) return fv;
            }

            GameObject v = GameObject.Find(spec.VehicleObjName);
            if (v != null)
            {
                PlayMakerFSM[] fsms = v.GetComponentsInChildren<PlayMakerFSM>(true);
                for (int i = 0; i < fsms.Length; i++)
                {
                    FsmFloat fv = FsmHelper.FindFsmFloat(fsms[i], "FuelLevel", "Fuel");
                    if (fv != null) return fv;
                }
            }
            return null;
        }

        public void TightenAllSatsumaBolts()
        {
            PlayMakerFSM[] fsms = UnityEngine.Object.FindObjectsOfType<PlayMakerFSM>();
            int tightened = 0;
            for (int i = 0; i < fsms.Length; i++)
            {
                PlayMakerFSM fsm = fsms[i];
                if (fsm == null || fsm.FsmVariables == null) continue;
                if (fsm.FsmName.IndexOf("Bolt", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    FsmInt stage = FsmHelper.FindFsmInt(fsm, "Stage", "Tightness", "Bolts");
                    if (stage != null && stage.Value < 8) { stage.Value = 8; tightened++; }

                    FsmBool bolted = FsmHelper.FindFsmBool(fsm, "Bolted", "Tight", "Tightened");
                    if (bolted != null && !bolted.Value) { bolted.Value = true; tightened++; }
                }
            }
            LastStatus = "Tightened " + tightened + " bolt stage(s).";
        }
    }
}
