using System.Collections.Generic;
using System.Globalization;
using BetterCheatboxV2.Features;
using BetterCheatboxV2.Models;
using UnityEngine;

namespace BetterCheatboxV2.UI
{
    /// <summary>
    /// Spacious Black & Red BetterCheatBox 3-column layout:
    /// - Left: Teleport me to + Satsuma TP
    /// - Middle: Needs, Police, Movement, Money, Save
    /// - Right: Satsuma Refill/Maintenance + F9 Target Guide at top; Side Menus (Timescaler & Skips, Keys) at bottom right
    /// - Extra Refill Overlay allowing selective vehicles/fluids and displaying exact fuel added per vehicle
    /// </summary>
    public class MainWindow
    {
        public bool IsOpen;
        public Rect WindowRect = new Rect(0, 0, 900, 700);

        private const string SatsumaObjName = "SATSUMA(557kg, 248)";

        private bool hasCenteredOnce;
        private SidePanelMode sidePanel = SidePanelMode.None;
        private bool showRefillOverlay;
        private bool hasRefilledOnce;
        private Vector2 locationScroll;
        private Vector2 sideScroll;
        private Vector2 refillReportScroll;

        private float customWaitHours = 3f;
        private string customMoneyInput = "50000";
        private string sunTimescaleInput = "600";
        private string lastSideStatus = string.Empty;

        private readonly bool[] refillVehicleToggles = new bool[PlayerAndWorldCheats.RefillVehicleSpecs.Length];
        private bool refillFuel = true;
        private bool refillOil = true;
        private bool refillCoolant = true;
        private bool refillBrakeClutch = true;
        private bool refillBattery = true;

        private GUIStyle clockBadgeStyle;

        public MainWindow()
        {
            if (refillVehicleToggles.Length > 0) refillVehicleToggles[0] = true; // Satsuma selected by default
        }

        public void ResetTransientOverlays()
        {
            showRefillOverlay = false;
            hasRefilledOnce = false;
        }

        public void Draw(
            TeleportManager teleport,
            TimeManager timeMgr,
            VehicleTuningManager tuning,
            PlayerAndWorldCheats cheats,
            TuningWindow tuningWin)
        {
            if (!IsOpen) return;
            CheatUITheme.EnsureInitialized();

            if (!hasCenteredOnce)
            {
                WindowRect.width = Mathf.Clamp(Screen.width * 0.54f, 880f, 980f);
                WindowRect.height = Mathf.Clamp(Screen.height * 0.84f, 670f, 770f);
                WindowRect.x = Mathf.Max(16f, (Screen.width - WindowRect.width) * 0.5f - 110f);
                WindowRect.y = Mathf.Max(18f, (Screen.height - WindowRect.height) * 0.5f);
                sunTimescaleInput = timeMgr.GetSunTimescale().ToString("F0", CultureInfo.InvariantCulture);
                hasCenteredOnce = true;
            }

            WindowRect.x = Mathf.Clamp(WindowRect.x, 4f, Mathf.Max(4f, Screen.width - WindowRect.width - 4f));
            WindowRect.y = Mathf.Clamp(WindowRect.y, 4f, Mathf.Max(4f, Screen.height - WindowRect.height - 4f));

            WindowRect = GUI.Window(
                9411,
                WindowRect,
                delegate(int id) { DrawMainContents(teleport, timeMgr, tuning, cheats, tuningWin); },
                "Better Cheatbox V2",
                CheatUITheme.WindowStyle
            );

            if (sidePanel != SidePanelMode.None)
            {
                float sideW = 355f;
                float sideX = WindowRect.x + WindowRect.width + 10f;
                if (sideX + sideW > Screen.width - 4f)
                {
                    sideX = Mathf.Max(4f, WindowRect.x - sideW - 10f);
                }
                Rect sideRect = new Rect(sideX, WindowRect.y, sideW, WindowRect.height);

                GUI.Window(
                    9414,
                    sideRect,
                    delegate(int id) { DrawSidePanel(timeMgr, cheats); },
                    GetSidePanelTitle(),
                    CheatUITheme.WindowStyle
                );
            }

            if (showRefillOverlay)
            {
                float rw = 440f;
                float rh = 520f;
                Rect refillRect = new Rect(
                    Mathf.Clamp((Screen.width - rw) * 0.5f, 8f, Screen.width - rw - 8f),
                    Mathf.Clamp((Screen.height - rh) * 0.5f, 8f, Screen.height - rh - 8f),
                    rw,
                    rh);

                GUI.Window(
                    9415,
                    refillRect,
                    delegate(int id) { DrawRefillOverlay(cheats); },
                    "Selective Refill",
                    CheatUITheme.WindowStyle
                );
            }
        }

        private string GetSidePanelTitle()
        {
            switch (sidePanel)
            {
                case SidePanelMode.TimeAndSkips: return "Timescaler & Skips";
                case SidePanelMode.Keys: return "Keys";
                default: return "Menu";
            }
        }

        private void DrawMainContents(
            TeleportManager teleport,
            TimeManager timeMgr,
            VehicleTuningManager tuning,
            PlayerAndWorldCheats cheats,
            TuningWindow tuningWin)
        {
            GUILayout.BeginHorizontal(CheatUITheme.PanelStyle);
            string timeText = timeMgr.FreezeTime
                ? string.Format("{0}  {1} (STOPPED)", timeMgr.GetDayName(), timeMgr.GetFormattedClock())
                : string.Format("{0}  {1}", timeMgr.GetDayName(), timeMgr.GetFormattedClock());
            GUILayout.Label(
                string.Format("{0}     |     Money: {1:F0} mk", timeText, cheats.GetPlayerMoney()),
                CheatUITheme.HeaderStyle,
                GUILayout.ExpandWidth(true));
            if (GUILayout.Button(tuningWin.IsOpen ? "F9 Monitor: ON" : "F9 Monitor: OFF",
                tuningWin.IsOpen ? CheatUITheme.TabActiveStyle : CheatUITheme.ButtonStyle,
                GUILayout.Width(135), GUILayout.Height(25)))
            {
                tuningWin.IsOpen = !tuningWin.IsOpen;
            }
            if (GUILayout.Button("X", CheatUITheme.DangerButtonStyle, GUILayout.Width(32), GUILayout.Height(25)))
            {
                IsOpen = false;
                showRefillOverlay = false;
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(8);

            // Classic 3-column layout
            GUILayout.BeginHorizontal();
            DrawColumnTeleport(teleport);
            GUILayout.Space(10);
            DrawColumnPlayerWorld(cheats);
            GUILayout.Space(10);
            DrawColumnRight(cheats, timeMgr, tuning, tuningWin);
            GUILayout.EndHorizontal();

            GUILayout.Space(6);
            GUILayout.BeginHorizontal(CheatUITheme.PanelStyle);
            string status = !string.IsNullOrEmpty(lastSideStatus) ? lastSideStatus : teleport.LastStatus;
            if (sidePanel == SidePanelMode.TimeAndSkips) status = timeMgr.LastStatus;
            else if (sidePanel == SidePanelMode.Keys) status = cheats.LastStatus;
            GUILayout.Label(status, CheatUITheme.MutedLabelStyle, GUILayout.ExpandWidth(true));
            GUILayout.Label("K: Menu  |  F9: Tuning HUD  |  F10: Quick TP", CheatUITheme.MutedLabelStyle);
            GUILayout.EndHorizontal();

            GUI.DragWindow(new Rect(0, 0, 10000, 26));
        }

        private void DrawColumnTeleport(TeleportManager teleport)
        {
            float colW = (WindowRect.width - 56f) * 0.34f;
            GUILayout.BeginVertical(CheatUITheme.PanelStyle, GUILayout.Width(colW), GUILayout.ExpandHeight(true));

            GUILayout.BeginHorizontal();
            GUILayout.Label("Teleport me to:", CheatUITheme.HeaderStyle);
            GUILayout.FlexibleSpace();
            teleport.SnapToGround = GUILayout.Toggle(teleport.SnapToGround, " Ground Snap", GUILayout.Width(108));
            GUILayout.EndHorizontal();

            GUILayout.Space(4);
            locationScroll = GUILayout.BeginScrollView(locationScroll, GUILayout.ExpandHeight(true));
            for (int i = 0; i < teleport.Locations.Count; i++)
            {
                PredefinedLocation loc = teleport.Locations[i];
                bool isActive = teleport.ActiveLocationId == loc.Id;

                if (GUILayout.Button(isActive ? "* " + loc.Name : loc.Name,
                    isActive ? CheatUITheme.TabActiveStyle : CheatUITheme.ButtonStyle,
                    GUILayout.Height(30)))
                {
                    teleport.ActiveLocationId = loc.Id;
                    teleport.TeleportPlayerToLocation(loc);
                    lastSideStatus = teleport.LastStatus;
                }
                GUILayout.Space(2);
            }
            GUILayout.EndScrollView();

            GUILayout.Space(8);
            PredefinedLocation activeLoc = teleport.GetActiveLocation();
            string activeLocName = activeLoc != null ? activeLoc.Name : "Location";

            GUILayout.Label("Satsuma Teleport:", CheatUITheme.SubHeaderStyle);
            GUILayout.Space(2);
            if (GUILayout.Button("TP Me To Satsuma", CheatUITheme.ButtonStyle, GUILayout.Height(28)))
            {
                teleport.TeleportPlayerToVehicle(SatsumaObjName);
                lastSideStatus = teleport.LastStatus;
            }
            if (GUILayout.Button("Bring Satsuma Here", CheatUITheme.AccentButtonStyle, GUILayout.Height(28)))
            {
                teleport.BringVehicleToPlayer(SatsumaObjName);
                lastSideStatus = teleport.LastStatus;
            }
            if (GUILayout.Button("TP Satsuma -> " + activeLocName, CheatUITheme.ButtonStyle, GUILayout.Height(28)))
            {
                if (activeLoc != null)
                {
                    teleport.TeleportVehicleToLocation(SatsumaObjName, activeLoc, true);
                    lastSideStatus = teleport.LastStatus;
                }
            }
            GUILayout.EndVertical();
        }

        private void DrawColumnPlayerWorld(PlayerAndWorldCheats cheats)
        {
            float colW = (WindowRect.width - 56f) * 0.33f;
            GUILayout.BeginVertical(CheatUITheme.PanelStyle, GUILayout.Width(colW), GUILayout.ExpandHeight(true));

            GUILayout.Label("Needs:", CheatUITheme.HeaderStyle);
            if (GUILayout.Button(cheats.GodMode ? "Needs: frozen (God Mode)" : "Needs: normal",
                cheats.GodMode ? CheatUITheme.TabActiveStyle : CheatUITheme.ButtonStyle,
                GUILayout.Height(28)))
            {
                cheats.GodMode = !cheats.GodMode;
                lastSideStatus = cheats.GodMode ? "God Mode ON (Needs Frozen)" : "God Mode OFF";
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Reset Needs", CheatUITheme.ButtonStyle, GUILayout.Height(27)))
            {
                cheats.ClampNeedsSafe();
                lastSideStatus = "All needs reset to 0.";
            }
            if (GUILayout.Button("Set Full Fatigue", CheatUITheme.ButtonStyle, GUILayout.Height(27)))
            {
                cheats.SetFullFatigue();
                lastSideStatus = cheats.LastStatus;
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(10);
            GUILayout.Label("Police:", CheatUITheme.HeaderStyle);
            if (!cheats.HasRoadPolice)
            {
                GUILayout.Button("Police: not found", CheatUITheme.TabNormalStyle, GUILayout.Height(27));
            }
            else if (GUILayout.Button(cheats.IsRoadPoliceEnabled ? "Police: on road" : "Police: no",
                cheats.IsRoadPoliceEnabled ? CheatUITheme.ButtonStyle : CheatUITheme.AccentButtonStyle,
                GUILayout.Height(27)))
            {
                cheats.ToggleRoadPolice();
                lastSideStatus = cheats.LastStatus;
            }

            if (!cheats.HasCopsAtHome)
            {
                GUILayout.Button("Cops: not found", CheatUITheme.TabNormalStyle, GUILayout.Height(27));
            }
            else if (GUILayout.Button(cheats.IsCopsAtHomeEnabled ? "Cops: at home" : "Cops: no",
                cheats.IsCopsAtHomeEnabled ? CheatUITheme.DangerButtonStyle : CheatUITheme.ButtonStyle,
                GUILayout.Height(27)))
            {
                cheats.ToggleCopsAtHome();
                lastSideStatus = cheats.LastStatus;
            }

            if (GUILayout.Button("Clear Police Fines", CheatUITheme.ButtonStyle, GUILayout.Height(27)))
            {
                cheats.ClearPoliceFines();
                lastSideStatus = cheats.LastStatus;
            }

            GUILayout.Space(10);
            GUILayout.Label("Movement:", CheatUITheme.HeaderStyle);
            if (GUILayout.Button(cheats.NoClipEnabled ? "Noclip: enabled" : "Noclip: disabled",
                cheats.NoClipEnabled ? CheatUITheme.DangerButtonStyle : CheatUITheme.ButtonStyle,
                GUILayout.Height(28)))
            {
                cheats.ToggleNoClip();
                lastSideStatus = cheats.LastStatus;
            }

            GUILayout.Label(string.Format("NoClip Speed: {0:F0} m/s (Scroll Wheel)", cheats.NoClipSpeed), CheatUITheme.MutedLabelStyle);
            cheats.NoClipSpeed = GUILayout.HorizontalSlider(cheats.NoClipSpeed, 1f, 120f);

            GUILayout.FlexibleSpace();
            GUILayout.Label("Money:", CheatUITheme.HeaderStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+5,000", CheatUITheme.ButtonStyle, GUILayout.Height(27))) { cheats.AddMoney(5000f); lastSideStatus = cheats.LastStatus; }
            if (GUILayout.Button("+20,000", CheatUITheme.ButtonStyle, GUILayout.Height(27))) { cheats.AddMoney(20000f); lastSideStatus = cheats.LastStatus; }
            if (GUILayout.Button("+100,000", CheatUITheme.AccentButtonStyle, GUILayout.Height(27))) { cheats.AddMoney(100000f); lastSideStatus = cheats.LastStatus; }
            GUILayout.EndHorizontal();

            GUILayout.Space(2);
            GUILayout.BeginHorizontal();
            customMoneyInput = GUILayout.TextField(customMoneyInput, CheatUITheme.TextFieldStyle, GUILayout.ExpandWidth(true), GUILayout.Height(26));
            if (GUILayout.Button("Apply", CheatUITheme.ButtonStyle, GUILayout.Width(68), GUILayout.Height(26)))
            {
                float amt;
                if (float.TryParse(customMoneyInput, NumberStyles.Float, CultureInfo.InvariantCulture, out amt))
                {
                    cheats.SetMoney(amt);
                    lastSideStatus = cheats.LastStatus;
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(8);
            if (GUILayout.Button("Save game", CheatUITheme.DangerButtonStyle, GUILayout.Height(30)))
            {
                cheats.SaveAndQuitToMenu();
            }
            GUILayout.EndVertical();
        }

        private void DrawColumnRight(
            PlayerAndWorldCheats cheats,
            TimeManager timeMgr,
            VehicleTuningManager tuning,
            TuningWindow tuningWin)
        {
            GUILayout.BeginVertical(CheatUITheme.PanelStyle, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));

            GUILayout.Label("Satsuma:", CheatUITheme.HeaderStyle);
            if (GUILayout.Button("Refill... (Choose Vehicle & Fluids)",
                showRefillOverlay ? CheatUITheme.TabActiveStyle : CheatUITheme.AccentButtonStyle,
                GUILayout.Height(30)))
            {
                showRefillOverlay = !showRefillOverlay;
            }

            GUILayout.Space(2);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Tighten Bolts", CheatUITheme.ButtonStyle, GUILayout.Height(27)))
            {
                cheats.TightenAllSatsumaBolts();
                lastSideStatus = cheats.LastStatus;
            }
            if (GUILayout.Button("Unflip Satsuma", CheatUITheme.ButtonStyle, GUILayout.Height(27)))
            {
                cheats.UnflipVehicle(SatsumaObjName);
                lastSideStatus = cheats.LastStatus;
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(12);
            GUILayout.Label("F9 Tuning Monitor Target:", CheatUITheme.HeaderStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Inspection Pass",
                tuning.GoalMode == TuningGoalMode.Inspection ? CheatUITheme.TabActiveStyle : CheatUITheme.ButtonStyle,
                GUILayout.Height(28)))
            {
                tuning.GoalMode = TuningGoalMode.Inspection;
            }
            if (GUILayout.Button("Power + Reliability",
                tuning.GoalMode == TuningGoalMode.PowerAndReliability ? CheatUITheme.TabActiveStyle : CheatUITheme.ButtonStyle,
                GUILayout.Height(28)))
            {
                tuning.GoalMode = TuningGoalMode.PowerAndReliability;
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(2);
            if (GUILayout.Button(tuningWin.IsOpen ? "Hide F9 Tuning Readout" : "Show F9 Tuning Readout",
                tuningWin.IsOpen ? CheatUITheme.TabActiveStyle : CheatUITheme.ButtonStyle,
                GUILayout.Height(28)))
            {
                tuningWin.IsOpen = !tuningWin.IsOpen;
            }

            // Skips & Submenus on bottom right
            GUILayout.FlexibleSpace();
            GUILayout.Label("Skips:", CheatUITheme.HeaderStyle);
            if (GUILayout.Button("Skip Post Order", CheatUITheme.AccentButtonStyle, GUILayout.Height(28)))
            {
                timeMgr.SkipMailOrderWait();
                lastSideStatus = timeMgr.LastStatus;
            }
            if (GUILayout.Button("Skip Fleetari Work", CheatUITheme.AccentButtonStyle, GUILayout.Height(28)))
            {
                timeMgr.SkipRepairWait();
                lastSideStatus = timeMgr.LastStatus;
            }

            GUILayout.Space(8);
            GUILayout.Label("Menus:", CheatUITheme.HeaderStyle);
            DrawSideToggle("Timescaler & Skips >>", SidePanelMode.TimeAndSkips);
            DrawSideToggle("Keys >>", SidePanelMode.Keys);

            GUILayout.EndVertical();
        }

        private void DrawSideToggle(string label, SidePanelMode mode)
        {
            bool active = sidePanel == mode;
            if (GUILayout.Button(label, active ? CheatUITheme.TabActiveStyle : CheatUITheme.ButtonStyle, GUILayout.Height(30)))
            {
                sidePanel = active ? SidePanelMode.None : mode;
            }
            GUILayout.Space(2);
        }

        private void DrawSidePanel(TimeManager timeMgr, PlayerAndWorldCheats cheats)
        {
            sideScroll = GUILayout.BeginScrollView(sideScroll, GUILayout.ExpandHeight(true));

            if (sidePanel == SidePanelMode.TimeAndSkips)
            {
                DrawSideTimeAndSkips(timeMgr);
            }
            else if (sidePanel == SidePanelMode.Keys)
            {
                DrawSideKeys(cheats);
            }

            GUILayout.EndScrollView();

            GUILayout.Space(4);
            if (GUILayout.Button("Close Side Panel", CheatUITheme.ButtonStyle, GUILayout.Height(28)))
            {
                sidePanel = SidePanelMode.None;
            }
            GUI.DragWindow(new Rect(0, 0, 10000, 26));
        }

        private void DrawSideTimeAndSkips(TimeManager timeMgr)
        {
            GUILayout.BeginVertical(CheatUITheme.PanelStyle);
            GUILayout.Label(
                string.Format("Time: {0}  {1}", timeMgr.GetDayName(), timeMgr.GetFormattedClock()),
                CheatUITheme.HeaderStyle);
            timeMgr.ShowClockHud = GUILayout.Toggle(timeMgr.ShowClockHud, " Show Clock HUD on Screen");
            GUILayout.Space(4);
            if (GUILayout.Button(timeMgr.FreezeTime ? "Stop Time: ON (Time Frozen)" : "Stop Time: OFF (Normal)",
                timeMgr.FreezeTime ? CheatUITheme.TabActiveStyle : CheatUITheme.ButtonStyle,
                GUILayout.Height(28)))
            {
                timeMgr.ToggleFreezeTime();
            }
            GUILayout.Label("Freezes sun & clock without pausing car/world.", CheatUITheme.MutedLabelStyle);
            GUILayout.EndVertical();

            GUILayout.BeginVertical(CheatUITheme.PanelStyle);
            GUILayout.Label(string.Format("Day Speed / Timescale ({0:F1}):", timeMgr.GetSunTimescale()), CheatUITheme.SubHeaderStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("1 hour = 1 sec", CheatUITheme.ButtonStyle, GUILayout.Height(26)))
            {
                timeMgr.SetSunTimescale(2f);
                sunTimescaleInput = "2";
            }
            if (GUILayout.Button("Default (600)", CheatUITheme.ButtonStyle, GUILayout.Height(26)))
            {
                timeMgr.SetSunTimescale(600f);
                sunTimescaleInput = "600";
            }
            GUILayout.EndHorizontal();
            if (GUILayout.Button("1 hour = 1 hour (7200)", CheatUITheme.ButtonStyle, GUILayout.Height(25)))
            {
                timeMgr.SetSunTimescale(7200f);
                sunTimescaleInput = "7200";
            }
            GUILayout.BeginHorizontal();
            sunTimescaleInput = GUILayout.TextField(sunTimescaleInput, CheatUITheme.TextFieldStyle, GUILayout.ExpandWidth(true), GUILayout.Height(25));
            if (GUILayout.Button("Apply", CheatUITheme.AccentButtonStyle, GUILayout.Width(68), GUILayout.Height(25)))
            {
                float ts;
                if (float.TryParse(sunTimescaleInput, NumberStyles.Float, CultureInfo.InvariantCulture, out ts))
                {
                    timeMgr.SetSunTimescale(ts);
                }
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            GUILayout.BeginVertical(CheatUITheme.PanelStyle);
            GUILayout.Label("Fast-Forward Wait:", CheatUITheme.SubHeaderStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+1h", CheatUITheme.AccentButtonStyle, GUILayout.Height(26))) { timeMgr.StartWaitHours(1f); IsOpen = false; }
            if (GUILayout.Button("+2h", CheatUITheme.AccentButtonStyle, GUILayout.Height(26))) { timeMgr.StartWaitHours(2f); IsOpen = false; }
            if (GUILayout.Button("+4h", CheatUITheme.AccentButtonStyle, GUILayout.Height(26))) { timeMgr.StartWaitHours(4f); IsOpen = false; }
            if (GUILayout.Button("+8h", CheatUITheme.AccentButtonStyle, GUILayout.Height(26))) { timeMgr.StartWaitHours(8f); IsOpen = false; }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("-> 08:00", CheatUITheme.ButtonStyle, GUILayout.Height(26))) { timeMgr.StartWaitUntilHour(8); IsOpen = false; }
            if (GUILayout.Button("-> 12:00", CheatUITheme.ButtonStyle, GUILayout.Height(26))) { timeMgr.StartWaitUntilHour(12); IsOpen = false; }
            if (GUILayout.Button("-> 20:00", CheatUITheme.ButtonStyle, GUILayout.Height(26))) { timeMgr.StartWaitUntilHour(20); IsOpen = false; }
            if (GUILayout.Button("-> 22:00", CheatUITheme.ButtonStyle, GUILayout.Height(26))) { timeMgr.StartWaitUntilHour(22); IsOpen = false; }
            GUILayout.EndHorizontal();

            customWaitHours = CheatUITheme.FloatSliderWithInput("w_hrs", "Wait Hours", customWaitHours, 0.5f, 24f, "h", "F1");
            timeMgr.WaitHoursPerSecond = CheatUITheme.FloatSliderWithInput("w_spd", "Speed (h/s)", timeMgr.WaitHoursPerSecond, 0.5f, 10f, "h/s", "F1");
            timeMgr.FreezeNeedsWhileWaiting = GUILayout.Toggle(timeMgr.FreezeNeedsWhileWaiting, " Freeze Needs While Waiting");
            if (GUILayout.Button("Start Custom Wait", CheatUITheme.AccentButtonStyle, GUILayout.Height(26)))
            {
                timeMgr.StartWaitHours(customWaitHours);
                IsOpen = false;
            }
            GUILayout.EndVertical();

            GUILayout.BeginVertical(CheatUITheme.PanelStyle);
            GUILayout.Label("Skips:", CheatUITheme.SubHeaderStyle);
            if (GUILayout.Button("Skip post order", CheatUITheme.AccentButtonStyle, GUILayout.Height(26))) timeMgr.SkipMailOrderWait();
            if (GUILayout.Button("Skip repair work", CheatUITheme.AccentButtonStyle, GUILayout.Height(26))) timeMgr.SkipRepairWait();
            if (GUILayout.Button("Skip kilju wait", CheatUITheme.ButtonStyle, GUILayout.Height(26))) timeMgr.SkipKiljuWait();
            GUILayout.EndVertical();

            GUILayout.BeginVertical(CheatUITheme.PanelStyle);
            GUILayout.Label("Day:", CheatUITheme.SubHeaderStyle);
            int curDay = timeMgr.GetCurrentDayIndex();
            DrawDayRowBtn(timeMgr, 1, "Monday", curDay);
            DrawDayRowBtn(timeMgr, 2, "Tuesday", curDay);
            DrawDayRowBtn(timeMgr, 3, "Wednesday", curDay);
            DrawDayRowBtn(timeMgr, 4, "Thursday", curDay);
            DrawDayRowBtn(timeMgr, 5, "Friday", curDay);
            DrawDayRowBtn(timeMgr, 6, "Saturday", curDay);
            DrawDayRowBtn(timeMgr, 7, "Sunday", curDay);
            GUILayout.EndVertical();
        }

        private static void DrawDayRowBtn(TimeManager timeMgr, int dayIdx, string label, int currentDay)
        {
            if (GUILayout.Button(label, dayIdx == currentDay ? CheatUITheme.TabActiveStyle : CheatUITheme.ButtonStyle, GUILayout.Height(25)))
            {
                timeMgr.SetDay(dayIdx);
            }
        }

        private void DrawSideKeys(PlayerAndWorldCheats cheats)
        {
            GUILayout.BeginVertical(CheatUITheme.PanelStyle);
            GUILayout.Label("Keys:", CheatUITheme.SubHeaderStyle);
            List<PlayerKeyEntry> keys = cheats.GetPlayerKeys();
            for (int i = 0; i < keys.Count; i++)
            {
                PlayerKeyEntry entry = keys[i];
                GUILayout.BeginHorizontal();
                GUILayout.Label(entry.Label, CheatUITheme.LabelStyle, GUILayout.ExpandWidth(true));
                if (entry.KeyValue == null)
                {
                    GUILayout.Button("not found", CheatUITheme.TabNormalStyle, GUILayout.Width(84), GUILayout.Height(26));
                }
                else
                {
                    bool owned = entry.KeyValue.Value > 0;
                    if (GUILayout.Button(owned ? "yes" : "no",
                        owned ? CheatUITheme.TabActiveStyle : CheatUITheme.ButtonStyle,
                        GUILayout.Width(84), GUILayout.Height(26)))
                    {
                        entry.KeyValue.Value = owned ? 0 : 1;
                        cheats.LastStatus = entry.Label + ": " + (entry.KeyValue.Value > 0 ? "yes" : "no");
                    }
                }
                GUILayout.EndHorizontal();
                GUILayout.Space(2);
            }
            GUILayout.EndVertical();
        }

        private void DrawRefillOverlay(PlayerAndWorldCheats cheats)
        {
            GUILayout.BeginVertical(CheatUITheme.PanelStyle);
            GUILayout.BeginHorizontal();
            GUILayout.Label("1. Choose Vehicles:", CheatUITheme.HeaderStyle);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Satsuma Only", CheatUITheme.ButtonStyle, GUILayout.Width(100), GUILayout.Height(22)))
            {
                for (int i = 0; i < refillVehicleToggles.Length; i++) refillVehicleToggles[i] = (i == 0);
            }
            if (GUILayout.Button("All", CheatUITheme.ButtonStyle, GUILayout.Width(50), GUILayout.Height(22)))
            {
                for (int i = 0; i < refillVehicleToggles.Length; i++) refillVehicleToggles[i] = true;
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            for (int i = 0; i < PlayerAndWorldCheats.RefillVehicleSpecs.Length; i++)
            {
                if (i > 0 && i % 2 == 0)
                {
                    GUILayout.EndHorizontal();
                    GUILayout.BeginHorizontal();
                }
                RefillVehicleSpec spec = PlayerAndWorldCheats.RefillVehicleSpecs[i];
                refillVehicleToggles[i] = GUILayout.Toggle(refillVehicleToggles[i],
                    string.Format(" {0} ({1:F0}L)", spec.DisplayName, spec.MaxFuel),
                    GUILayout.Width(195));
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            GUILayout.BeginVertical(CheatUITheme.PanelStyle);
            GUILayout.Label("2. Choose What To Refill:", CheatUITheme.HeaderStyle);
            GUILayout.BeginHorizontal();
            refillFuel = GUILayout.Toggle(refillFuel, " Fuel", GUILayout.Width(120));
            refillOil = GUILayout.Toggle(refillOil, " Motor Oil", GUILayout.Width(120));
            refillCoolant = GUILayout.Toggle(refillCoolant, " Coolant", GUILayout.Width(120));
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            refillBrakeClutch = GUILayout.Toggle(refillBrakeClutch, " Brake & Clutch", GUILayout.Width(140));
            refillBattery = GUILayout.Toggle(refillBattery, " Battery", GUILayout.Width(120));
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            if (GUILayout.Button("Refill Selected", CheatUITheme.AccentButtonStyle, GUILayout.Height(30)))
            {
                cheats.ApplySelectiveRefill(
                    refillVehicleToggles,
                    refillFuel,
                    refillOil,
                    refillCoolant,
                    refillBrakeClutch,
                    refillBattery);
                hasRefilledOnce = true;
                lastSideStatus = cheats.LastStatus;
            }

            GUILayout.BeginVertical(CheatUITheme.PanelStyle, GUILayout.ExpandHeight(true));
            GUILayout.Label("Refill Report (Fuel Added):", CheatUITheme.SubHeaderStyle);
            refillReportScroll = GUILayout.BeginScrollView(refillReportScroll, GUILayout.ExpandHeight(true));
            if (!hasRefilledOnce || cheats.LastRefillReport.Count == 0)
            {
                GUILayout.Label("Pick vehicles and fluids above, then click Refill Selected.", CheatUITheme.MutedLabelStyle);
            }
            else
            {
                for (int i = 0; i < cheats.LastRefillReport.Count; i++)
                {
                    RefillReportEntry entry = cheats.LastRefillReport[i];
                    string line = entry.FuelRefilled
                        ? string.Format("{0}: +{1:F1} L fuel (now {2:F1} / {3:F1} L){4}",
                            entry.DisplayName,
                            entry.FuelAdded,
                            entry.FuelNow,
                            entry.MaxFuel,
                            string.IsNullOrEmpty(entry.ExtraSummary) ? "" : " | " + entry.ExtraSummary)
                        : string.Format("{0}: {1}",
                            entry.DisplayName,
                            string.IsNullOrEmpty(entry.ExtraSummary) ? "Tank/fluids not found" : entry.ExtraSummary + " refilled");

                    GUILayout.Label(line, entry.FuelRefilled ? CheatUITheme.ValueGoodStyle : CheatUITheme.LabelStyle);
                }
            }
            GUILayout.EndScrollView();
            GUILayout.EndVertical();

            if (GUILayout.Button("Close", CheatUITheme.ButtonStyle, GUILayout.Height(28)))
            {
                showRefillOverlay = false;
            }

            GUI.DragWindow(new Rect(0, 0, 10000, 26));
        }

        public void DrawClockHud(TimeManager timeMgr, Rect hudRect)
        {
            if (timeMgr == null || !timeMgr.ShowClockHud) return;
            CheatUITheme.EnsureInitialized();

            if (clockBadgeStyle == null)
            {
                clockBadgeStyle = new GUIStyle(CheatUITheme.GodModeBadgeStyle);
                clockBadgeStyle.normal.textColor = new Color(0.96f, 0.94f, 0.94f);
            }

            string text = timeMgr.FreezeTime
                ? string.Format("{0} {1} [STOP]", timeMgr.GetShortDayName(), timeMgr.GetFormattedClock())
                : string.Format("{0} {1}", timeMgr.GetShortDayName(), timeMgr.GetFormattedClock());
            GUI.Label(hudRect, text, clockBadgeStyle);
        }

        public void DrawWaitOverlay(TimeManager timeMgr)
        {
            if (timeMgr == null || !timeMgr.IsWaiting) return;
            CheatUITheme.EnsureInitialized();

            float w = 360f;
            float h = 160f;
            Rect modalRect = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);

            GUI.Window(
                9413,
                modalRect,
                delegate(int id)
                {
                    int remH = Mathf.FloorToInt(timeMgr.WaitHoursRemaining);
                    int remM = Mathf.FloorToInt((timeMgr.WaitHoursRemaining - remH) * 60f);

                    GUILayout.BeginVertical(CheatUITheme.PanelStyle);
                    GUILayout.Label(
                        string.Format("{0}  {1}   ->   {2}",
                            timeMgr.GetDayName(),
                            timeMgr.GetFormattedClock(),
                            TimeManager.FormatHour24(timeMgr.WaitTargetHour24)),
                        CheatUITheme.HeaderStyle);

                    GUILayout.Space(4);
                    GUILayout.Label(
                        string.Format("Remaining: {0:00}h {1:00}m", Mathf.Max(0, remH), Mathf.Max(0, remM)),
                        CheatUITheme.ValueWarnStyle);

                    float progress = timeMgr.WaitTotalHours > 0.01f
                        ? Mathf.Clamp01(1f - (timeMgr.WaitHoursRemaining / timeMgr.WaitTotalHours))
                        : 1f;
                    GUILayout.Space(4);
                    GUILayout.HorizontalSlider(progress, 0f, 1f);
                    GUILayout.EndVertical();

                    GUILayout.Space(4);
                    if (GUILayout.Button("Cancel Wait [Esc]", CheatUITheme.DangerButtonStyle, GUILayout.Height(28)))
                    {
                        timeMgr.StopWait("Wait cancelled");
                    }
                },
                "Waiting... (Player Locked)",
                CheatUITheme.WindowStyle
            );
        }
    }
}
