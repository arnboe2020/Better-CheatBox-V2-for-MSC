namespace BetterCheatboxV2.Models
{
    public enum SidePanelMode
    {
        None = 0,
        TimeAndSkips = 1,
        Keys = 2
    }

    public enum TuningGoalMode
    {
        PowerAndReliability = 0,
        Inspection = 1
    }

    public class PredefinedLocation
    {
        public string Id;
        public string Name;
        public string Category;
        public string SpawnObjectName;
        public float X;
        public float Y;
        public float Z;
        public float Yaw;

        public UnityEngine.Vector3 Position
        {
            get { return new UnityEngine.Vector3(X, Y, Z); }
        }
    }

    public class BringableItemEntry
    {
        public string Label;
        public string ObjectName;
    }

    public class LiveTuningReadout
    {
        public string VehicleName = "None";
        public bool VehicleFound;

        // Drivetrain & Engine Telemetry
        public float SpeedKmh;
        public float Rpm;
        public int Gear;
        public float FinalDriveRatio;
        public float EngineTemp;
        public float OilPressure;
        public bool HasBatteryData;
        public float BatteryCharge;
        public float BatteryMaxCharge;
        public bool BatteryDeadFlag;

        // Engine Timing & Fueling (Read-Only from PlayMakerFSM)
        public bool HasCamshaftData;
        public float CamshaftAngleDeg;
        public bool HasDistributorData;
        public float DistributorAngleDeg;
        public bool HasCarburetorData;
        public float CarburetorAfr;
        public bool HasAlternatorBeltData;
        public float AlternatorBeltTension;

        // Rocker Shaft Valve Lash (8 Valves)
        public bool HasRockerData;
        public float[] IntakeValves = new float[4];
        public float[] ExhaustValves = new float[4];

        // Suspension & Springs (Front / Rear)
        public bool HasSuspensionData;
        public float FrontSpringRate;
        public float FrontBump;
        public float FrontRebound;
        public float FrontTravel;
        public float FrontAntiRoll;
        public float FrontCamber;

        public float RearSpringRate;
        public float RearBump;
        public float RearRebound;
        public float RearTravel;
        public float RearAntiRoll;
        public float RearCamber;
    }
}
