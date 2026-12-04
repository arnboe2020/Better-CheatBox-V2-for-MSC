using System;
using System.Collections.Generic;
using BetterCheatboxV2.Features;
using BetterCheatboxV2.Models;
using BetterCheatboxV2.UI;
using BetterCheatboxV2.Utils;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using MSCLoader;
using UnityEngine;

namespace BetterCheatboxV2
{
    /// <summary>
    /// Better Cheatbox V2 — Full MSCLoader integration (OnMenuLoad, OnLoad, Settings, Keybinds, ModUI, ModConsole).
    /// </summary>
    public class BetterCheatboxV2 : Mod
    {
        public override string ID => "BetterCheatboxV2";
        public override string Name => "Better Cheatbox V2";
        public override string Author => "Custom";
        public override string Version => "2.0.0";
        public override string Description => "Successor to Better CheatBox with predefined teleports, working time skip/wait, and read-only F9 tuning monitor.";

        private SettingsKeybind toggleMenuKey;
        private SettingsKeybind toggleTuningKey;
        private SettingsKeybind quickTpKey;
        private SettingsKeybind toggleNoClipKey;

        private SettingsCheckBox godModeSetting;
        private SettingsCheckBox groundSnapSetting;
        private SettingsCheckBox freezeNeedsWaitSetting;
        private SettingsSlider waitSpeedSetting;
        private SettingsSlider noClipSpeedSetting;

        private readonly TeleportManager teleportManager = new TeleportManager();
        private readonly TimeManager timeManager = new TimeManager();
        private readonly VehicleTuningManager tuningManager = new VehicleTuningManager();
        private readonly PlayerAndWorldCheats playerCheats = new PlayerAndWorldCheats();

        private readonly MainWindow mainWindow = new MainWindow();
        private readonly TuningWindow tuningWindow = new TuningWindow();

        private bool isInGame;
        private bool isPlayerInputFrozen;
        private bool isPlayerRbLocked;
        private bool prevPlayerKinematic;
        private Rigidbody lockedPlayerRb;
        private readonly List<Behaviour> disabledMovementScripts = new List<Behaviour>();

        private class SavedHandMouseAction
        {
            public GetMouseButtonDown Action;
            public MouseButton OriginalButton;
        }

        private readonly List<SavedHandMouseAction> savedHandMouseActions = new List<SavedHandMouseAction>();

        // Cached references to MSC's GUI/HUD/Day for positioning GOD MODE and Clock HUD badges
        private GameObject dayHudObj;
        private Camera guiHudCamera;

        public override void ModSetup()
        {
            SetupFunction(Setup.OnMenuLoad, OnMenuLoad);
            SetupFunction(Setup.ModSettings, OnModSettings);
            SetupFunction(Setup.ModSettingsLoaded, OnModSettingsLoaded);
            SetupFunction(Setup.OnLoad, OnGameLoad);
            SetupFunction(Setup.Update, OnGameUpdate);
            SetupFunction(Setup.FixedUpdate, OnGameFixedUpdate);
            SetupFunction(Setup.OnGUI, OnGameGUI);
        }

        private void OnMenuLoad()
        {
            isInGame = false;
            mainWindow.IsOpen = false;
            mainWindow.ResetTransientOverlays();
            tuningWindow.IsOpen = false;
            isPlayerInputFrozen = false;
            isPlayerRbLocked = false;
            lockedPlayerRb = null;
            disabledMovementScripts.Clear();
            savedHandMouseActions.Clear();
            dayHudObj = null;
            guiHudCamera = null;
            timeManager.SetFreezeTime(false);
            timeManager.StopWait("Returned to menu");
            tuningManager.Reset();
            Time.timeScale = 1.0f;
            Time.fixedDeltaTime = 0.02f;
            Time.maximumDeltaTime = 0.333333f;
        }

        private void OnModSettings()
        {
            Keybind.AddHeader("Better Cheatbox V2 Hotkeys");
            toggleMenuKey = Keybind.Add("bcb2_toggle_menu", "Toggle Better Cheatbox V2 Menu", KeyCode.K);
            toggleTuningKey = Keybind.Add("bcb2_toggle_tuning", "Toggle Read-Only Tuning Monitor", KeyCode.F9);
            quickTpKey = Keybind.Add("bcb2_quick_tp", "Quick Teleport to Selected Location", KeyCode.F10);
            toggleNoClipKey = Keybind.Add("bcb2_noclip", "Toggle NoClip", KeyCode.None);

            Settings.AddHeader("Player & World Cheats");
            godModeSetting = Settings.AddCheckBox("bcb2_godmode", "God Mode (Freeze Player Needs)", false, delegate
            {
                playerCheats.GodMode = godModeSetting.GetValue();
            });
            noClipSpeedSetting = Settings.AddSlider("bcb2_noclip_speed", "NoClip Fly Speed (m/s)", 1f, 120f, 16f, delegate
            {
                playerCheats.NoClipSpeed = noClipSpeedSetting.GetValue();
            }, 0);

            Settings.AddHeader("Teleport & Time Skip");
            groundSnapSetting = Settings.AddCheckBox("bcb2_ground_snap", "Safe Ground Snap on Teleport", false, delegate
            {
                teleportManager.SnapToGround = groundSnapSetting.GetValue();
            });
            freezeNeedsWaitSetting = Settings.AddCheckBox("bcb2_wait_freeze_needs", "Freeze Needs While Waiting", true, delegate
            {
                timeManager.FreezeNeedsWhileWaiting = freezeNeedsWaitSetting.GetValue();
            });
            waitSpeedSetting = Settings.AddSlider("bcb2_wait_speed", "Wait Countdown Speed (hours/sec)", 1f, 12f, 4f, delegate
            {
                timeManager.WaitHoursPerSecond = waitSpeedSetting.GetValue();
            }, 1);

            Settings.AddHeader("Quick Actions (In-Game)");
            Settings.AddButton("Open Better Cheatbox V2 Menu", delegate
            {
                if (!EnsureInGame()) return;
                mainWindow.IsOpen = true;
            });
            Settings.AddButton("Toggle F9 Tuning Monitor", delegate
            {
                if (!EnsureInGame()) return;
                tuningWindow.IsOpen = !tuningWindow.IsOpen;
            });
            Settings.AddButton("Refill Satsuma Fuel & Fluids", delegate
            {
                if (!EnsureInGame()) return;
                playerCheats.ApplySelectiveRefill(
                    new bool[] { true, false, false, false, false, false, false, false },
                    true, true, true, true, true);
                ModUI.ShowMessage(playerCheats.LastStatus, "Better Cheatbox V2");
            });
            Settings.AddButton("Reset Needs & Clear Fines", delegate
            {
                if (!EnsureInGame()) return;
                playerCheats.ClampNeedsSafe();
                playerCheats.ClearPoliceFines();
                ModUI.ShowMessage("Player needs reset and police fines cleared!", "Better Cheatbox V2");
            });
        }

        private void OnModSettingsLoaded()
        {
            ApplySettingsFromMscLoader();
        }

        private void OnGameLoad()
        {
            isInGame = true;
            mainWindow.IsOpen = false;
            mainWindow.ResetTransientOverlays();
            tuningWindow.IsOpen = false;
            isPlayerInputFrozen = false;
            disabledMovementScripts.Clear();

            teleportManager.Initialize();
            timeManager.Initialize();
            tuningManager.Initialize();
            playerCheats.Initialize();
            FindDayHudTargets();
            BindHandMouseActions();

            ApplySettingsFromMscLoader();
            ModConsole.Print("<color=lime>[Better Cheatbox V2]</color> Loaded correctly in-game! (K: Menu | F9: Tuning Readout | F10: Quick TP)");
        }

        private bool IsGameplayActive()
        {
#pragma warning disable 0618
            return isInGame && !string.Equals(Application.loadedLevelName, "MainMenu", StringComparison.OrdinalIgnoreCase);
#pragma warning restore 0618
        }

        private void OnGameUpdate()
        {
            if (!IsGameplayActive()) return;

            if (timeManager.IsWaiting && Input.GetKeyDown(KeyCode.Escape))
            {
                timeManager.StopWait("Wait cancelled");
            }
            else if (mainWindow.IsOpen && Input.GetKeyDown(KeyCode.Escape))
            {
                mainWindow.IsOpen = false;
            }

            if (!timeManager.IsWaiting && toggleMenuKey != null && toggleMenuKey.GetKeybindDown())
            {
                mainWindow.IsOpen = !mainWindow.IsOpen;
            }
            if (toggleTuningKey != null && toggleTuningKey.GetKeybindDown())
            {
                tuningWindow.IsOpen = !tuningWindow.IsOpen;
            }
            if (!timeManager.IsWaiting && quickTpKey != null && quickTpKey.GetKeybindDown())
            {
                PredefinedLocation active = teleportManager.GetActiveLocation();
                if (active != null) teleportManager.TeleportPlayerToLocation(active);
            }
            if (!timeManager.IsWaiting && toggleNoClipKey != null && toggleNoClipKey.GetKeybindDown())
            {
                playerCheats.ToggleNoClip();
            }

            teleportManager.Update();
            timeManager.Update(playerCheats);
            playerCheats.Update();
            UpdatePlayerInputAndCursor();
        }

        private void OnGameFixedUpdate()
        {
            if (!IsGameplayActive()) return;

            teleportManager.FixedUpdate();
            tuningManager.FixedUpdate();
        }

        private void OnGameGUI()
        {
            if (!IsGameplayActive()) return;

            CheatUITheme.EnsureInitialized();

            Rect badgeRect = GetGodModeBadgeRect();
            if (playerCheats.GodMode)
            {
                GUI.Label(badgeRect, "GOD MODE", CheatUITheme.GodModeBadgeStyle);
            }

            Rect clockRect = new Rect(
                Mathf.Min(badgeRect.x + badgeRect.width + 6f, Screen.width - 118f),
                badgeRect.y,
                112f,
                18f);
            mainWindow.DrawClockHud(timeManager, clockRect);

            mainWindow.Draw(teleportManager, timeManager, tuningManager, playerCheats, tuningWindow);
            mainWindow.DrawWaitOverlay(timeManager);
            tuningWindow.Draw(tuningManager);
        }

        private void FindDayHudTargets()
        {
            dayHudObj = GameObject.Find("GUI/HUD/Day");
            if (dayHudObj == null)
            {
                GameObject guiRoot = GameObject.Find("GUI");
                if (guiRoot != null)
                {
                    Transform dayT = guiRoot.transform.Find("HUD/Day");
                    if (dayT != null) dayHudObj = dayT.gameObject;
                }
            }

            GameObject guiObj = GameObject.Find("GUI");
            if (guiObj != null)
            {
                guiHudCamera = guiObj.GetComponentInChildren<Camera>();
            }
        }

        private Rect GetGodModeBadgeRect()
        {
            if (dayHudObj == null || guiHudCamera == null)
            {
                FindDayHudTargets();
            }

            if (dayHudObj != null && guiHudCamera != null && dayHudObj.activeInHierarchy)
            {
                Renderer dayRenderer = dayHudObj.GetComponentInChildren<Renderer>();
                if (dayRenderer != null)
                {
                    Vector3 bMin = guiHudCamera.WorldToScreenPoint(dayRenderer.bounds.min);
                    Vector3 bMax = guiHudCamera.WorldToScreenPoint(dayRenderer.bounds.max);
                    if (bMin.z > 0f && bMax.z > 0f)
                    {
                        float left = Mathf.Clamp(bMin.x, 4f, Screen.width - 90f);
                        float width = Mathf.Clamp(bMax.x - bMin.x, 78f, 140f);
                        float topOfDay = Screen.height - bMax.y;
                        float badgeY = Mathf.Clamp(topOfDay - 18f, 2f, Screen.height - 20f);
                        return new Rect(left, badgeY, width, 18f);
                    }
                }

                Vector3 screenPos = guiHudCamera.WorldToScreenPoint(dayHudObj.transform.position);
                if (screenPos.z > 0f)
                {
                    float guiX = Mathf.Clamp(screenPos.x - 26f, 4f, Screen.width - 90f);
                    float guiY = Mathf.Clamp((Screen.height - screenPos.y) - 21f, 2f, Screen.height - 20f);
                    return new Rect(guiX, guiY, 84f, 18f);
                }
            }

            return new Rect(Screen.width * 0.213f, Screen.height * 0.025f, 84f, 18f);
        }

        private void ApplySettingsFromMscLoader()
        {
            if (godModeSetting != null) playerCheats.GodMode = godModeSetting.GetValue();
            if (noClipSpeedSetting != null) playerCheats.NoClipSpeed = noClipSpeedSetting.GetValue();
            if (groundSnapSetting != null) teleportManager.SnapToGround = groundSnapSetting.GetValue();
            if (freezeNeedsWaitSetting != null) timeManager.FreezeNeedsWhileWaiting = freezeNeedsWaitSetting.GetValue();
            if (waitSpeedSetting != null) timeManager.WaitHoursPerSecond = waitSpeedSetting.GetValue();
        }

        private bool EnsureInGame()
        {
            if (isInGame && GameObject.Find("PLAYER") != null) return true;
            ModUI.ShowMessage("Please load into the game world first.", "Better Cheatbox V2");
            return false;
        }

        private void UpdatePlayerInputAndCursor()
        {
            bool shouldFreezeInput = mainWindow.IsOpen || timeManager.IsWaiting;

            if (shouldFreezeInput)
            {
                if (!isPlayerInputFrozen)
                {
                    FreezePlayerControls(true);
                    isPlayerInputFrozen = true;
                }
                SetPlayerRigidbodyLock(timeManager.IsWaiting);
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
            }
            else if (isPlayerInputFrozen)
            {
                SetPlayerRigidbodyLock(false);
                FreezePlayerControls(false);
                isPlayerInputFrozen = false;
                Cursor.visible = false;
                Cursor.lockState = CursorLockMode.Locked;
            }
        }

        private void SetPlayerRigidbodyLock(bool lockBody)
        {
            if (lockBody)
            {
                if (!isPlayerRbLocked)
                {
                    GameObject player = GameObject.Find("PLAYER");
                    if (player != null)
                    {
                        lockedPlayerRb = player.GetComponent<Rigidbody>();
                        if (lockedPlayerRb != null)
                        {
                            prevPlayerKinematic = lockedPlayerRb.isKinematic;
                            lockedPlayerRb.velocity = Vector3.zero;
                            lockedPlayerRb.angularVelocity = Vector3.zero;
                            lockedPlayerRb.isKinematic = true;
                            isPlayerRbLocked = true;
                        }
                    }
                }
            }
            else if (isPlayerRbLocked)
            {
                if (lockedPlayerRb != null)
                {
                    lockedPlayerRb.isKinematic = prevPlayerKinematic;
                    lockedPlayerRb.velocity = Vector3.zero;
                }
                lockedPlayerRb = null;
                isPlayerRbLocked = false;
            }
        }

        private void BindHandMouseActions()
        {
            savedHandMouseActions.Clear();
            GameObject handObj = GameObject.Find("PLAYER/Pivot/AnimPivot/Camera/FPSCamera/1Hand_Assemble/Hand");
            if (handObj == null) return;

            PlayMakerFSM[] fsms = handObj.GetComponents<PlayMakerFSM>();
            for (int i = 0; i < fsms.Length; i++)
            {
                PlayMakerFSM fsm = fsms[i];
                if (fsm == null || fsm.FsmStates == null) continue;
                for (int s = 0; s < fsm.FsmStates.Length; s++)
                {
                    FsmState state = fsm.FsmStates[s];
                    if (state == null || state.Actions == null) continue;
                    for (int a = 0; a < state.Actions.Length; a++)
                    {
                        GetMouseButtonDown clickAction = state.Actions[a] as GetMouseButtonDown;
                        if (clickAction != null && (clickAction.button == MouseButton.Left || clickAction.button == MouseButton.Right))
                        {
                            savedHandMouseActions.Add(new SavedHandMouseAction
                            {
                                Action = clickAction,
                                OriginalButton = clickAction.button
                            });
                        }
                    }
                }
            }
        }

        private void FreezePlayerControls(bool freeze)
        {
            FsmHelper.SetGlobalBool(freeze, "PlayerInMenu");

            if (savedHandMouseActions.Count == 0) BindHandMouseActions();
            for (int i = 0; i < savedHandMouseActions.Count; i++)
            {
                SavedHandMouseAction entry = savedHandMouseActions[i];
                if (entry.Action != null)
                {
                    entry.Action.button = freeze ? MouseButton.None : entry.OriginalButton;
                }
            }

            if (freeze)
            {
                disabledMovementScripts.Clear();
                GameObject player = GameObject.Find("PLAYER");
                if (player != null) DisableMatchingBehaviours(player);
                if (Camera.main != null) DisableMatchingBehaviours(Camera.main.gameObject);
            }
            else
            {
                for (int i = 0; i < disabledMovementScripts.Count; i++)
                {
                    Behaviour b = disabledMovementScripts[i];
                    if (b != null) b.enabled = true;
                }
                disabledMovementScripts.Clear();
            }
        }

        private void DisableMatchingBehaviours(GameObject root)
        {
            Behaviour[] behaviours = root.GetComponentsInChildren<Behaviour>(true);
            for (int i = 0; i < behaviours.Length; i++)
            {
                Behaviour b = behaviours[i];
                if (b == null || !b.enabled) continue;

                string typeName = b.GetType().Name;
                if (typeName.IndexOf("MouseLook", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    typeName.IndexOf("CharacterMotor", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    typeName.IndexOf("FPSInputController", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    typeName.IndexOf("FPSCamera", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    b.enabled = false;
                    disabledMovementScripts.Add(b);
                }
            }
        }
    }
}
