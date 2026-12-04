using System;
using BetterCheatboxV2.Utils;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;

namespace BetterCheatboxV2.Features
{
    /// <summary>
    /// Time & Skips controller using native MSC PlayMaker paths:
    /// - Real clock via MAP/SUN/Pivot/SUN (Time) + SuomiClock (SecondHour) + Global ClockMinutes
    /// - Stop Time (freezes SUN FSM & clock while keeping physics/world running at 1.0x)
    /// - Day Speed (MAP/SUN/Pivot/SUN Timescale: 2 = 1h/1s, 600 = default 5m/1h, 7200 = real-time)
    /// - Fast-Forward Wait via SUN Timescale (keeps Time.timeScale = 1.0f so PhysX never crashes)
    /// - Exact skips for Sheets/OrderList/Timer (Mail), REPAIRSHOP/Order (Repairs), and bucket(itemx) (Kilju)
    /// </summary>
    public class TimeManager
    {
        public bool ShowClockHud = true;
        public bool FreezeTime { get; private set; }

        public bool IsWaiting { get; private set; }
        public float WaitHoursRemaining { get; private set; }
        public float WaitTotalHours { get; private set; }
        public float WaitTargetHour24 { get; private set; }
        public float WaitHoursPerSecond = 2.0f;
        public bool FreezeNeedsWhileWaiting = true;
        public string LastStatus = "Clock synced";

        private float lastClockSample24;
        private float savedSunTimescale = 600f;

        private int frozenHour;
        private bool frozenSecondHour;
        private float frozenMinutes;
        private Quaternion frozenSunRotation = Quaternion.identity;

        private GameObject sunObj;
        private PlayMakerFSM sunFsm;
        private FsmFloat sunTimescaleVar;
        private FsmInt sunHourIntVar;
        private FsmBool secondHourVar;
        private FsmFloat clockMinutesVar;
        private FsmInt globalDayVar;

        private PlayMakerFSM orderFsm;
        private PlayMakerFSM workOrderFsm;
        private FloatCompare repairDistCheck1;
        private FloatCompare repairDistCheck2;
        private FsmFloat kiljuTimeVar;

        private const float DefaultSunTimescale = 600f;
        private const float DefaultFixedDelta = 0.02f;
        private const float DefaultMaxDelta = 0.333333f;

        public void Initialize()
        {
            FreezeTime = false;

            sunObj = GameObject.Find("MAP/SUN/Pivot/SUN");
            if (sunObj == null) sunObj = GameObject.Find("SUN");
            if (sunObj != null)
            {
                sunFsm = FsmHelper.FindFsm(sunObj, "Color");
                if (sunFsm == null)
                {
                    PlayMakerFSM[] fsms = sunObj.GetComponents<PlayMakerFSM>();
                    if (fsms != null && fsms.Length > 0) sunFsm = fsms[0];
                }
            }

            if (sunFsm != null)
            {
                sunTimescaleVar = FsmHelper.FindFsmFloat(sunFsm, "Timescale", "TimeScale");
                sunHourIntVar = FsmHelper.FindFsmInt(sunFsm, "Time", "Hour", "Hours");
            }

            GameObject clockObj = GameObject.Find("YARD/Building/Dynamics/SuomiClock/Clock");
            if (clockObj != null)
            {
                PlayMakerFSM[] clockFsms = clockObj.GetComponents<PlayMakerFSM>();
                if (clockFsms != null && clockFsms.Length > 1)
                {
                    secondHourVar = FsmHelper.FindFsmBool(clockFsms[1], "SecondHour");
                }
                else if (clockFsms != null && clockFsms.Length > 0)
                {
                    secondHourVar = FsmHelper.FindFsmBool(clockFsms[0], "SecondHour");
                }
            }

            clockMinutesVar = FsmHelper.FindGlobalFloat("ClockMinutes", "GlobalTime", "Minutes");
            globalDayVar = FsmHelper.FindGlobalInt("GlobalDay", "Day", "WeekDay");

            GameObject orderObj = GameObject.Find("Sheets/OrderList/Timer");
            if (orderObj != null) orderFsm = orderObj.GetComponent<PlayMakerFSM>();

            GameObject repairObj = GameObject.Find("REPAIRSHOP/Order");
            if (repairObj != null)
            {
                workOrderFsm = repairObj.GetComponent<PlayMakerFSM>();
                BindRepairDistanceChecks();
            }

            GameObject kiljuObj = GameObject.Find("bucket(itemx)");
            if (kiljuObj != null)
            {
                PlayMakerFSM kFsm = kiljuObj.GetComponent<PlayMakerFSM>();
                kiljuTimeVar = FsmHelper.FindFsmFloat(kFsm, "Time");
            }
        }

        private void BindRepairDistanceChecks()
        {
            repairDistCheck1 = null;
            repairDistCheck2 = null;
            if (workOrderFsm == null || workOrderFsm.FsmStates == null) return;

            for (int i = 0; i < workOrderFsm.FsmStates.Length; i++)
            {
                FsmState state = workOrderFsm.FsmStates[i];
                if (state == null || state.Actions == null) continue;

                if (string.Equals(state.Name, "Distance player", StringComparison.OrdinalIgnoreCase))
                {
                    for (int a = 0; a < state.Actions.Length; a++)
                    {
                        FloatCompare fc = state.Actions[a] as FloatCompare;
                        if (fc != null) repairDistCheck1 = fc;
                    }
                }
                else if (string.Equals(state.Name, "Wait day", StringComparison.OrdinalIgnoreCase))
                {
                    for (int a = 0; a < state.Actions.Length; a++)
                    {
                        FloatCompare fc = state.Actions[a] as FloatCompare;
                        if (fc != null) repairDistCheck2 = fc;
                    }
                }
            }
        }

        public void SetFreezeTime(bool freeze)
        {
            if (sunObj == null) Initialize();
            if (freeze && IsWaiting) StopWait("Wait stopped (Time frozen)");

            FreezeTime = freeze;

            if (freeze)
            {
                if (sunHourIntVar != null) frozenHour = sunHourIntVar.Value;
                frozenSecondHour = secondHourVar != null && secondHourVar.Value;
                if (clockMinutesVar != null) frozenMinutes = clockMinutesVar.Value;
                if (sunObj != null) frozenSunRotation = sunObj.transform.rotation;

                if (sunTimescaleVar != null)
                {
                    if (sunTimescaleVar.Value > 0.2f && sunTimescaleVar.Value < 100000f)
                    {
                        savedSunTimescale = sunTimescaleVar.Value;
                    }
                }
                if (sunFsm != null) sunFsm.enabled = false;
                LastStatus = "Time STOPPED at " + GetFormattedClock();
            }
            else
            {
                if (sunFsm != null) sunFsm.enabled = true;
                if (sunTimescaleVar != null)
                {
                    sunTimescaleVar.Value = savedSunTimescale > 0.2f ? savedSunTimescale : DefaultSunTimescale;
                }
                LastStatus = "Time resumed (" + GetFormattedClock() + ")";
            }
        }

        public void ToggleFreezeTime()
        {
            SetFreezeTime(!FreezeTime);
        }

        public float GetCurrentHour24()
        {
            if (sunObj == null) Initialize();

            if (sunHourIntVar != null)
            {
                int h = sunHourIntVar.Value;
                if (secondHourVar != null && secondHourVar.Value) h++;
                float mins = clockMinutesVar != null ? Mathf.Clamp(clockMinutesVar.Value, 0f, 59.99f) : 0f;
                return Mathf.Repeat(h + mins / 60f, 24f);
            }

            if (sunObj != null)
            {
                float xRot = sunObj.transform.eulerAngles.x;
                return Mathf.Repeat((xRot + 90f) / 15f, 24f);
            }

            return 12.0f;
        }

        public int GetCurrentDayIndex()
        {
            if (globalDayVar != null) return Mathf.Clamp(globalDayVar.Value, 1, 7);
            return 1;
        }

        public void SetDay(int dayIndex)
        {
            if (globalDayVar == null) Initialize();
            if (globalDayVar != null)
            {
                globalDayVar.Value = Mathf.Clamp(dayIndex, 1, 7);
                LastStatus = "Day set to " + GetDayName();
            }
        }

        public string GetDayName()
        {
            switch (GetCurrentDayIndex())
            {
                case 1: return "Monday";
                case 2: return "Tuesday";
                case 3: return "Wednesday";
                case 4: return "Thursday";
                case 5: return "Friday";
                case 6: return "Saturday";
                case 7: return "Sunday";
                default: return "Day " + GetCurrentDayIndex();
            }
        }

        public string GetShortDayName()
        {
            switch (GetCurrentDayIndex())
            {
                case 1: return "MON";
                case 2: return "TUE";
                case 3: return "WED";
                case 4: return "THU";
                case 5: return "FRI";
                case 6: return "SAT";
                case 7: return "SUN";
                default: return "DAY";
            }
        }

        public string GetFormattedClock()
        {
            return FormatHour24(GetCurrentHour24());
        }

        public static string FormatHour24(float h24)
        {
            float wrapped = Mathf.Repeat(h24, 24f);
            int hh = Mathf.FloorToInt(wrapped) % 24;
            int mm = Mathf.FloorToInt((wrapped - Mathf.Floor(wrapped)) * 60f);
            return string.Format("{0:00}:{1:00}", hh, mm);
        }

        public float GetSunTimescale()
        {
            if (sunTimescaleVar == null) Initialize();
            return sunTimescaleVar != null ? sunTimescaleVar.Value : DefaultSunTimescale;
        }

        public void SetSunTimescale(float value)
        {
            if (sunTimescaleVar == null) Initialize();
            if (FreezeTime) SetFreezeTime(false);

            float clamped = Mathf.Clamp(value, 0.25f, 86400f);
            savedSunTimescale = clamped;
            if (sunTimescaleVar != null)
            {
                sunTimescaleVar.Value = clamped;
                LastStatus = string.Format("Day Speed (Timescale) = {0:F1} (600 = default)", sunTimescaleVar.Value);
            }
        }

        public void Update(PlayerAndWorldCheats playerCheats)
        {
            if (sunObj == null) Initialize();

            // Keep Unity physics fixed at safe 1.0x
            if (Mathf.Abs(Time.timeScale - 1.0f) > 0.005f) Time.timeScale = 1.0f;
            if (Mathf.Abs(Time.fixedDeltaTime - DefaultFixedDelta) > 0.0001f) Time.fixedDeltaTime = DefaultFixedDelta;
            if (Mathf.Abs(Time.maximumDeltaTime - DefaultMaxDelta) > 0.001f) Time.maximumDeltaTime = DefaultMaxDelta;

            if (FreezeTime && !IsWaiting)
            {
                if (sunFsm != null && sunFsm.enabled) sunFsm.enabled = false;
                if (sunHourIntVar != null) sunHourIntVar.Value = frozenHour;
                if (secondHourVar != null) secondHourVar.Value = frozenSecondHour;
                if (clockMinutesVar != null) clockMinutesVar.Value = frozenMinutes;
                if (sunObj != null) sunObj.transform.rotation = frozenSunRotation;
                return;
            }

            if (IsWaiting)
            {
                if (sunFsm != null && !sunFsm.enabled) sunFsm.enabled = true;

                if (sunTimescaleVar != null)
                {
                    // Use MSC's native MAP/SUN/Pivot/SUN Timescale (2f = 1 game hour per ~1 sec)
                    float desiredSunScale = Mathf.Clamp(2.0f / Mathf.Max(0.5f, WaitHoursPerSecond), 0.35f, 10.0f);
                    sunTimescaleVar.Value = desiredSunScale;

                    float current24 = GetCurrentHour24();
                    float elapsed = Mathf.Repeat(current24 - lastClockSample24, 24f);
                    if (elapsed > 12f) elapsed = 0f;
                    lastClockSample24 = current24;
                    WaitHoursRemaining -= elapsed;
                }
                else
                {
                    float stepHours = Mathf.Clamp(WaitHoursPerSecond, 0.5f, 12f) * Mathf.Min(Time.unscaledDeltaTime, 0.1f);
                    if (stepHours > WaitHoursRemaining) stepHours = WaitHoursRemaining;
                    WaitHoursRemaining -= stepHours;
                }

                if (FreezeNeedsWhileWaiting && playerCheats != null)
                {
                    playerCheats.ClampNeedsSafe();
                }

                if (WaitHoursRemaining <= 0.03f)
                {
                    StopWait("Wait complete (" + GetFormattedClock() + ")");
                }
            }
        }

        public void StartWaitHours(float hours)
        {
            if (hours <= 0.01f) return;
            if (sunObj == null) Initialize();
            if (FreezeTime) SetFreezeTime(false);

            if (sunTimescaleVar != null && !IsWaiting)
            {
                savedSunTimescale = sunTimescaleVar.Value > 10f ? sunTimescaleVar.Value : DefaultSunTimescale;
            }

            lastClockSample24 = GetCurrentHour24();
            WaitTotalHours = hours;
            WaitHoursRemaining = hours;
            WaitTargetHour24 = Mathf.Repeat(lastClockSample24 + hours, 24f);
            IsWaiting = true;
            LastStatus = string.Format("Waiting {0:F1}h at {1:F1}h/s...", hours, WaitHoursPerSecond);
        }

        public void StartWaitUntilHour(int targetHour)
        {
            if (sunObj == null) Initialize();
            if (FreezeTime) SetFreezeTime(false);

            float current = GetCurrentHour24();
            float delta = Mathf.Repeat(targetHour - current, 24f);
            if (delta < 0.05f) delta = 24f;

            if (sunTimescaleVar != null && !IsWaiting)
            {
                savedSunTimescale = sunTimescaleVar.Value > 10f ? sunTimescaleVar.Value : DefaultSunTimescale;
            }

            lastClockSample24 = current;
            WaitTotalHours = delta;
            WaitHoursRemaining = delta;
            WaitTargetHour24 = Mathf.Repeat(targetHour, 24f);
            IsWaiting = true;
            LastStatus = string.Format("Waiting until {0:00}:00...", targetHour % 24);
        }

        public void StopWait(string reason = "Wait cancelled")
        {
            IsWaiting = false;
            WaitHoursRemaining = 0f;

            if (sunFsm != null && !FreezeTime) sunFsm.enabled = true;
            if (sunTimescaleVar != null && !FreezeTime)
            {
                sunTimescaleVar.Value = savedSunTimescale > 10f ? savedSunTimescale : DefaultSunTimescale;
            }

            Time.timeScale = 1.0f;
            Time.fixedDeltaTime = DefaultFixedDelta;
            Time.maximumDeltaTime = DefaultMaxDelta;
            LastStatus = reason;
        }

        public void SkipMailOrderWait()
        {
            if (orderFsm == null)
            {
                GameObject orderObj = GameObject.Find("Sheets/OrderList/Timer");
                if (orderObj != null) orderFsm = orderObj.GetComponent<PlayMakerFSM>();
            }

            if (orderFsm != null)
            {
                orderFsm.SendEvent("FINISHED");
                LastStatus = "Post order timer finished (Sheets/OrderList/Timer).";
                return;
            }

            FsmFloat envGlobal = FsmHelper.FindGlobalFloat("EnvelopeTimeCurrent", "envelopetimecurrent");
            if (envGlobal != null)
            {
                envGlobal.Value = 5500f;
                LastStatus = "Mail order timer skipped.";
                return;
            }

            LastStatus = "Order timer FSM not found (place an order first).";
        }

        public void SkipRepairWait()
        {
            if (workOrderFsm == null)
            {
                GameObject repairObj = GameObject.Find("REPAIRSHOP/Order");
                if (repairObj != null)
                {
                    workOrderFsm = repairObj.GetComponent<PlayMakerFSM>();
                    BindRepairDistanceChecks();
                }
            }

            if (workOrderFsm != null)
            {
                FsmFloat orderTime = FsmHelper.FindFsmFloat(workOrderFsm, "_OrderTime", "OrderTime");
                if (orderTime != null) orderTime.Value = 0f;
                if (repairDistCheck1 != null && repairDistCheck1.float2 != null) repairDistCheck1.float2.Value = -1f;
                if (repairDistCheck2 != null && repairDistCheck2.float2 != null) repairDistCheck2.float2.Value = -1f;
                LastStatus = "Fleetari repair timer skipped (_OrderTime = 0).";
                return;
            }

            LastStatus = "REPAIRSHOP/Order FSM not found.";
        }

        public void SkipKiljuWait()
        {
            if (kiljuTimeVar == null)
            {
                GameObject kiljuObj = GameObject.Find("bucket(itemx)");
                if (kiljuObj != null)
                {
                    kiljuTimeVar = FsmHelper.FindFsmFloat(kiljuObj.GetComponent<PlayMakerFSM>(), "Time");
                }
            }

            if (kiljuTimeVar != null)
            {
                kiljuTimeVar.Value = 1000f;
                LastStatus = "Kilju fermentation finished.";
            }
            else
            {
                LastStatus = "Kilju bucket not found.";
            }
        }
    }
}
