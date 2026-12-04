using System.Globalization;
using BetterCheatboxV2.Features;
using BetterCheatboxV2.Models;
using UnityEngine;

namespace BetterCheatboxV2.UI
{
    /// <summary>
    /// Read-only F9 Tuning Monitor HUD.
    /// Starts in Lindell Inspection mode, colors each valve individually when in target,
    /// computes estimated 4th-gear top speed range from final drive ratio, and replaces
    /// suspension readout in Inspection mode with an in-depth inspection, belt & sound guide.
    /// </summary>
    public class TuningWindow
    {
        public bool IsOpen;
        public Rect WindowRect = new Rect(Screen.width - 480, 20, 460, 760);
        private bool initializedPos;
        private Vector2 hudScroll;

        private GUIStyle mutedRightStyle;
        private GUIStyle wrappedLabelStyle;
        private GUIStyle wrappedMutedStyle;

        public void Draw(VehicleTuningManager tuning)
        {
            if (!IsOpen) return;
            CheatUITheme.EnsureInitialized();
            EnsureLocalStyles();

            if (!initializedPos)
            {
                WindowRect.height = Mathf.Clamp(Screen.height - 40f, 540f, 790f);
                WindowRect.x = Mathf.Max(20f, Screen.width - WindowRect.width - 20f);
                WindowRect.y = 20f;
                initializedPos = true;
            }

            WindowRect.height = Mathf.Clamp(WindowRect.height, 420f, Mathf.Max(420f, Screen.height - 24f));
            WindowRect.x = Mathf.Clamp(WindowRect.x, 0, Mathf.Max(0, Screen.width - WindowRect.width));
            WindowRect.y = Mathf.Clamp(WindowRect.y, 0, Mathf.Max(0, Screen.height - WindowRect.height));

            WindowRect = GUI.Window(
                9412,
                WindowRect,
                delegate(int id) { DrawReadOnlyHud(tuning.Readout, tuning.GoalMode); },
                "Live Tuning Monitor [F9] (Read-Only)",
                CheatUITheme.HudWindowStyle
            );
        }

        private void EnsureLocalStyles()
        {
            if (mutedRightStyle == null || mutedRightStyle.normal.textColor != CheatUITheme.MutedLabelStyle.normal.textColor)
            {
                mutedRightStyle = new GUIStyle(CheatUITheme.MutedLabelStyle);
                mutedRightStyle.alignment = TextAnchor.MiddleRight;

                wrappedLabelStyle = new GUIStyle(CheatUITheme.LabelStyle);
                wrappedLabelStyle.wordWrap = true;

                wrappedMutedStyle = new GUIStyle(CheatUITheme.MutedLabelStyle);
                wrappedMutedStyle.wordWrap = true;
            }
        }

        private void DrawReadOnlyHud(LiveTuningReadout r, TuningGoalMode goalMode)
        {
            CultureInfo inv = CultureInfo.InvariantCulture;

            if (!r.VehicleFound)
            {
                GUILayout.BeginVertical(CheatUITheme.PanelStyle);
                GUILayout.Label("Target not found: " + r.VehicleName, CheatUITheme.ValueWarnStyle);
                GUILayout.Label("Waiting to bind Satsuma telemetry...", wrappedMutedStyle);
                GUILayout.EndVertical();
                GUI.DragWindow(new Rect(0, 0, 10000, 24));
                return;
            }

            bool isInspection = goalMode == TuningGoalMode.Inspection;
            hudScroll = GUILayout.BeginScrollView(hudScroll, GUILayout.ExpandHeight(true));

            // Drivetrain & Telemetry
            GUILayout.BeginVertical(CheatUITheme.PanelStyle);
            GUILayout.Label(r.VehicleName.Split('(')[0] + " - Live Telemetry", CheatUITheme.HeaderStyle);
            CheatUITheme.DrawReadoutRow("Speed / Gear", string.Format(inv, "{0:F0} km/h  |  Gear {1}", r.SpeedKmh, r.Gear));
            CheatUITheme.DrawReadoutRow("Engine RPM", string.Format(inv, "{0:F0} RPM", r.Rpm));
            CheatUITheme.DrawReadoutRow("Final Drive Ratio", r.FinalDriveRatio > 0.01f ? string.Format(inv, "{0:F3}:1", r.FinalDriveRatio) : "N/A");

            string topSpeedText = "N/A";
            if (r.FinalDriveRatio > 0.01f)
            {
                float kmhPer1000Rpm = 109.2f / r.FinalDriveRatio;
                float minTop = kmhPer1000Rpm * 6.7f;
                float maxTop = kmhPer1000Rpm * 7.1f;
                topSpeedText = string.Format(inv, "~{0:F0} - {1:F0} km/h", minTop, maxTop);
            }
            CheatUITheme.DrawReadoutRow("Est. Top Speed (4th)", topSpeedText);

            // Engine Temp (Green when 75-105 C)
            bool tempGood = r.EngineTemp >= 75f && r.EngineTemp <= 105f;
            bool tempHot = r.EngineTemp > 105f;
            GUIStyle tempStyle = tempGood ? CheatUITheme.ValueGoodStyle : (tempHot ? CheatUITheme.ValueWarnStyle : CheatUITheme.ValueStyle);
            string tempText = tempGood
                ? string.Format(inv, "{0:F0} C (OK 75-105)", r.EngineTemp)
                : (tempHot ? string.Format(inv, "{0:F0} C (HOT!)", r.EngineTemp) : string.Format(inv, "{0:F0} C (Target 75-105)", r.EngineTemp));
            CheatUITheme.DrawReadoutRow("Engine Temp", tempText, tempStyle);

            // Oil Pressure (Green when 2.0-6.0 bar)
            bool oilGood = r.OilPressure >= 2.0f && r.OilPressure <= 6.0f;
            bool oilWarn = (r.Rpm > 300f && r.OilPressure < 1.5f) || r.OilPressure > 6.5f;
            GUIStyle oilStyle = oilGood ? CheatUITheme.ValueGoodStyle : (oilWarn ? CheatUITheme.ValueWarnStyle : CheatUITheme.ValueStyle);
            string oilText = oilGood
                ? string.Format(inv, "{0:F1} bar (OK 2.0-6.0)", r.OilPressure)
                : (oilWarn ? string.Format(inv, "{0:F1} bar (CHECK!)", r.OilPressure) : string.Format(inv, "{0:F1} bar (Target 2-6)", r.OilPressure));
            CheatUITheme.DrawReadoutRow("Oil Pressure", oilText, oilStyle);

            // Battery (Dead vs Low vs Healthy across MSC CurrentCharge / Voltage / % scales)
            if (!r.HasBatteryData)
            {
                CheatUITheme.DrawReadoutRow("Battery", "Not detected", CheatUITheme.MutedLabelStyle);
            }
            else if (float.IsNaN(r.BatteryCharge) || r.BatteryDeadFlag)
            {
                CheatUITheme.DrawReadoutRow("Battery", "DEAD (Corrupted / Replace)", CheatUITheme.ValueWarnStyle);
            }
            else if (r.BatteryCharge <= 0.1f)
            {
                CheatUITheme.DrawReadoutRow("Battery", "DEAD (0.0 - Flat)", CheatUITheme.ValueWarnStyle);
            }
            else if (r.BatteryCharge >= 145.0f)
            {
                CheatUITheme.DrawReadoutRow(
                    "Battery",
                    string.Format(inv, "{0:F0} (DEAD / Needs Charge)", r.BatteryCharge),
                    CheatUITheme.ValueWarnStyle);
            }
            else if (r.BatteryCharge >= 100.0f)
            {
                bool battWeak = r.BatteryCharge > 136.0f;
                CheatUITheme.DrawReadoutRow(
                    "Battery",
                    string.Format(inv, "{0:F0} ({1})", r.BatteryCharge, battWeak ? "LOW - Charge" : "OK (Healthy)"),
                    battWeak ? CheatUITheme.ValueWarnStyle : CheatUITheme.ValueGoodStyle);
            }
            else if (r.BatteryCharge <= 16.0f)
            {
                bool battOk = r.BatteryCharge >= 11.5f;
                CheatUITheme.DrawReadoutRow(
                    "Battery",
                    string.Format(inv, "{0:F1}V ({1})", r.BatteryCharge, battOk ? "OK" : "LOW / DEAD"),
                    battOk ? CheatUITheme.ValueGoodStyle : CheatUITheme.ValueWarnStyle);
            }
            else
            {
                bool battOk = r.BatteryCharge >= 40.0f;
                CheatUITheme.DrawReadoutRow(
                    "Battery",
                    string.Format(inv, "{0:F0}% ({1})", r.BatteryCharge, battOk ? "OK" : "LOW"),
                    battOk ? CheatUITheme.ValueGoodStyle : CheatUITheme.ValueWarnStyle);
            }
            GUILayout.EndVertical();

            // Engine Timing & Fueling
            GUILayout.BeginVertical(CheatUITheme.PanelStyle);
            GUILayout.Label("Engine Timing & Fueling", CheatUITheme.HeaderStyle);

            if (r.HasCamshaftData)
            {
                bool camOk = Mathf.Abs(r.CamshaftAngleDeg) <= 0.6f;
                CheatUITheme.DrawReadoutRow(
                    "Camshaft Gear",
                    camOk ? "ALIGNED (OK)" : "MISALIGNED (Align)",
                    camOk ? CheatUITheme.ValueGoodStyle : CheatUITheme.ValueWarnStyle);
            }
            else
            {
                CheatUITheme.DrawReadoutRow("Camshaft Gear", "Not detected", CheatUITheme.MutedLabelStyle);
            }

            if (r.HasDistributorData)
            {
                bool inBaseRange = r.DistributorAngleDeg >= 13.0f && r.DistributorAngleDeg <= 15.0f;
                bool inNosRange = !isInspection && r.DistributorAngleDeg >= 11.0f && r.DistributorAngleDeg <= 12.6f;
                bool distGood = inBaseRange || inNosRange;
                string distTarget;
                if (isInspection)
                {
                    distTarget = "Target 13-15 deg";
                }
                else if (r.DistributorAngleDeg >= 11.0f && r.DistributorAngleDeg <= 11.9f)
                {
                    distTarget = "NOS 1000+ PSI";
                }
                else if (r.DistributorAngleDeg > 11.9f && r.DistributorAngleDeg <= 12.6f)
                {
                    distTarget = "NOS ~750 PSI";
                }
                else
                {
                    distTarget = "NA 14.8-15 / NOS 11-12.5";
                }
                CheatUITheme.DrawReadoutRow(
                    "Distributor Timing",
                    string.Format(inv, "{0:F1} deg ({1})", r.DistributorAngleDeg, distTarget),
                    distGood ? CheatUITheme.ValueGoodStyle : CheatUITheme.ValueWarnStyle);
            }
            else
            {
                CheatUITheme.DrawReadoutRow("Distributor Timing", "Not detected", CheatUITheme.MutedLabelStyle);
            }

            if (r.HasCarburetorData)
            {
                bool afrGood = isInspection
                    ? (r.CarburetorAfr >= 14.1f && r.CarburetorAfr <= 15.8f)
                    : (r.CarburetorAfr >= 12.9f && r.CarburetorAfr <= 13.4f);
                string afrTarget = isInspection ? "Target 14.7-15.0" : "Target 13.1";
                CheatUITheme.DrawReadoutRow(
                    "Carburetor AFR",
                    string.Format(inv, "{0:F2}:1 ({1})", r.CarburetorAfr, afrTarget),
                    afrGood ? CheatUITheme.ValueGoodStyle : CheatUITheme.ValueWarnStyle);
            }
            else
            {
                CheatUITheme.DrawReadoutRow("Carburetor AFR", "Not detected", CheatUITheme.MutedLabelStyle);
            }

            if (r.HasAlternatorBeltData)
            {
                bool beltGood = r.AlternatorBeltTension >= 6.5f && r.AlternatorBeltTension <= 7.5f;
                string beltState = beltGood
                    ? "OK (2 ticks loose)"
                    : (r.AlternatorBeltTension < 6.5f ? "Too Loose" : "Too Tight (2 back)");
                CheatUITheme.DrawReadoutRow(
                    "Alternator Belt",
                    string.Format(inv, "{0:F1} ({1})", r.AlternatorBeltTension, beltState),
                    beltGood ? CheatUITheme.ValueGoodStyle : CheatUITheme.ValueWarnStyle);
            }
            else
            {
                CheatUITheme.DrawReadoutRow("Alternator Belt", "Not detected", CheatUITheme.MutedLabelStyle);
            }
            GUILayout.EndVertical();

            // Rocker Shaft Valves (Each cylinder highlighted separately + aligned Perfect targets)
            GUILayout.BeginVertical(CheatUITheme.PanelStyle);
            GUILayout.Label("Rocker Shaft Valves (Intake / Exhaust)", CheatUITheme.HeaderStyle);
            if (r.HasRockerData)
            {
                DrawValveRow("Intake 1 - 4", r.IntakeValves, 7.0f, 8.5f, inv);
                DrawValvePerfectRow("  Perfect (Intake)", "8.00");
                DrawValveRow("Exhaust 1 - 4", r.ExhaustValves, 6.5f, 7.5f, inv);
                DrawValvePerfectRow("  Perfect (Exhaust)", "7.00");
            }
            else
            {
                CheatUITheme.DrawReadoutRow("Valves", "Not detected", CheatUITheme.MutedLabelStyle);
            }
            GUILayout.EndVertical();

            if (isInspection)
            {
                // In Inspection mode, hide Suspension & Dampers and show physical/legal inspection requirements only
                GUILayout.BeginVertical(CheatUITheme.PanelStyle);
                GUILayout.Label("Target Guide: Lindell Inspection Pass", CheatUITheme.HeaderStyle);
                GUILayout.Label("Tires: Standard or Gommer Gobra ONLY (NO Rally/Slicks/Old Mansion).", wrappedLabelStyle);
                GUILayout.Label("Safety: Warning triangle MUST be placed inside the vehicle.", wrappedLabelStyle);
                GUILayout.Label("Parts: Stock/Twin Carb + Stock or Dual-Tip Exhaust (NO Racing Carb, Steel Headers, Racing Muffler, or N2O).", wrappedMutedStyle);
                GUILayout.Label("Body & Lights: All panels, bumpers, windshield, mirrors & headlights installed and intact.", wrappedLabelStyle);
                GUILayout.Label("Checks: All bolts tight, handbrake working, and choke pushed IN.", wrappedMutedStyle);
                GUILayout.EndVertical();
            }
            else
            {
                // Suspension & Dampers (Power mode only, readout only)
                GUILayout.BeginVertical(CheatUITheme.PanelStyle);
                GUILayout.Label("Suspension & Dampers (Live Readout)", CheatUITheme.HeaderStyle);
                if (r.HasSuspensionData)
                {
                    CheatUITheme.DrawReadoutRow("Front Spring / ARB", string.Format(inv, "{0:F0} N/m | {1:F0}", r.FrontSpringRate, r.FrontAntiRoll));
                    CheatUITheme.DrawReadoutRow("Front Bump / Reb", string.Format(inv, "{0:F0} / {1:F0}", r.FrontBump, r.FrontRebound));
                    CheatUITheme.DrawReadoutRow("Rear Spring / ARB", string.Format(inv, "{0:F0} N/m | {1:F0}", r.RearSpringRate, r.RearAntiRoll));
                    CheatUITheme.DrawReadoutRow("Rear Bump / Reb", string.Format(inv, "{0:F0} / {1:F0}", r.RearBump, r.RearRebound));
                }
                else
                {
                    CheatUITheme.DrawReadoutRow("Suspension", "Not detected", CheatUITheme.MutedLabelStyle);
                }
                GUILayout.EndVertical();

                GUILayout.BeginVertical(CheatUITheme.PanelStyle);
                GUILayout.Label("Target Guide: Race / Power & NOS", CheatUITheme.HeaderStyle);
                GUILayout.Label("AFR: 13.1:1 (Safe max power: 13.0 - 13.3) | Cam: ALIGNED", wrappedLabelStyle);
                GUILayout.Label("Valves: Intake 8.0 | Exhaust 7.0 (Oil 2-6 bar | Temp 75-105C)", wrappedLabelStyle);
                GUILayout.Space(2);
                GUILayout.Label("Racing (Without NOS): 14.8 - 15.0 deg", CheatUITheme.SubHeaderStyle);
                GUILayout.Label("15.0 is the hard ceiling before pinging starts on a fully upgraded NA engine. If you hear chirping at high RPM, drop to 14.5-14.8.", wrappedMutedStyle);
                GUILayout.Label("Racing (With NOS ~750 PSI / 3/4 Valve): 12.5 deg", CheatUITheme.SubHeaderStyle);
                GUILayout.Label("Best balance for highway runs; gives high boost power without completely crippling off-NOS driving.", wrappedMutedStyle);
                GUILayout.Label("Racing (With NOS ~1000+ PSI / Full Valve): 11.0 - 11.8 deg", CheatUITheme.SubHeaderStyle);
                GUILayout.Label("Required for full bottle pressure. Engine feels sluggish and loses ~15-20 HP whenever the NOS switch is off.", wrappedMutedStyle);
                GUILayout.Space(2);
                GUILayout.Label("Struts Guide: Soft Bump absorbs dirt/bumps; Stiff helps tarmac turn-in. Higher Rebound reduces bounce over jumps; Lower keeps tires planted.", wrappedMutedStyle);
                GUILayout.EndVertical();
            }

            GUILayout.EndScrollView();
            GUILayout.Label("Read-only HUD: switch target guide in K menu.", CheatUITheme.MutedLabelStyle);
            GUI.DragWindow(new Rect(0, 0, 10000, 24));
        }

        private static void DrawValveRow(string label, float[] vals, float minOk, float maxOk, CultureInfo inv)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, CheatUITheme.LabelStyle, GUILayout.ExpandWidth(true));
            for (int i = 0; i < 4; i++)
            {
                float v = vals[i];
                bool ok = v >= minOk && v <= maxOk;
                GUILayout.Label(
                    string.Format(inv, "{0:F2}", v),
                    ok ? CheatUITheme.ValueGoodStyle : CheatUITheme.ValueWarnStyle,
                    GUILayout.Width(50));
            }
            GUILayout.EndHorizontal();
        }

        private void DrawValvePerfectRow(string label, string perfectVal)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, CheatUITheme.MutedLabelStyle, GUILayout.ExpandWidth(true));
            for (int i = 0; i < 4; i++)
            {
                GUILayout.Label(perfectVal, mutedRightStyle, GUILayout.Width(50));
            }
            GUILayout.EndHorizontal();
        }
    }
}
