using System;
using System.Collections.Generic;
using BetterCheatboxV2.Models;
using HutongGames.PlayMaker;
using UnityEngine;

namespace BetterCheatboxV2.Features
{
    /// <summary>
    /// Predefined map location teleportation for Player, Vehicles, and common Items.
    /// Uses safe exterior/SpawnTo coordinates and preserves held items across teleports.
    /// </summary>
    public class TeleportManager
    {
        public readonly List<PredefinedLocation> Locations = new List<PredefinedLocation>();
        public readonly List<BringableItemEntry> BringableItems = new List<BringableItemEntry>();
        public readonly List<string> DiscoveredVehicleNames = new List<string>();

        public string ActiveLocationId = string.Empty;
        public bool SnapToGround = false;
        public string LastStatus = "Ready";

        private class HeldItemSnapshot
        {
            public GameObject Item;
            public Rigidbody Body;
            public Transform AnchorTransform;
            public Vector3 LocalPos;
            public Quaternion LocalRot;
            public Joint AttachedJoint;
            public float OriginalBreakForce;
            public float OriginalBreakTorque;
        }

        private readonly List<HeldItemSnapshot> stabilizedHeldItems = new List<HeldItemSnapshot>();
        private int stabilizeFramesLeft;

        public static readonly string[] KnownVehicleObjects = new string[]
        {
            "SATSUMA(557kg, 248)",
            "GIFU(750/450psi)",
            "HAYOSIKO(1500kg, 250)",
            "KEKMET(350-400psi)",
            "FERNDALE(1630kg)",
            "RUSCKO",
            "RCO_RUSCKO12(270)",
            "JONNEZ ES(Clone)",
            "BOAT"
        };

        public void Initialize()
        {
            stabilizedHeldItems.Clear();
            stabilizeFramesLeft = 0;
            BuildPredefinedLocations();
            BuildBringableItems();
            RefreshVehicleList();
        }

        public void FixedUpdate()
        {
            SyncStabilizedItems(true);
        }

        public void Update()
        {
            SyncStabilizedItems(false);
        }

        private void SyncStabilizedItems(bool decrementFrame)
        {
            if (stabilizeFramesLeft <= 0)
            {
                if (stabilizedHeldItems.Count > 0) RestoreJointBreakLimits();
                return;
            }

            for (int i = 0; i < stabilizedHeldItems.Count; i++)
            {
                HeldItemSnapshot snap = stabilizedHeldItems[i];
                if (snap.Item == null || snap.AnchorTransform == null) continue;

                Vector3 worldPos = snap.AnchorTransform.TransformPoint(snap.LocalPos);
                Quaternion worldRot = snap.AnchorTransform.rotation * snap.LocalRot;
                snap.Item.transform.position = worldPos;
                snap.Item.transform.rotation = worldRot;

                if (snap.Body != null)
                {
                    snap.Body.velocity = Vector3.zero;
                    snap.Body.angularVelocity = Vector3.zero;
                    snap.Body.position = worldPos;
                    snap.Body.rotation = worldRot;
                }
            }

            if (decrementFrame)
            {
                stabilizeFramesLeft--;
                if (stabilizeFramesLeft <= 0)
                {
                    RestoreJointBreakLimits();
                }
            }
        }

        private void RestoreJointBreakLimits()
        {
            for (int i = 0; i < stabilizedHeldItems.Count; i++)
            {
                HeldItemSnapshot snap = stabilizedHeldItems[i];
                if (snap.AttachedJoint != null)
                {
                    snap.AttachedJoint.breakForce = snap.OriginalBreakForce;
                    snap.AttachedJoint.breakTorque = snap.OriginalBreakTorque;
                }
            }
            stabilizedHeldItems.Clear();
        }

        private void BuildPredefinedLocations()
        {
            Locations.Clear();

            // Safe ground-level coordinates (Home uses original BetterCheatBox yard coord away from car)
            AddLocation("home", "Home", "Home", null, -14.0f, -0.25f, 10.0f, 0f);
            AddLocation("teimo", "Teimo's Shop", "Town", "SpawnToStore", -1551.0f, 3.8f, 1175.0f, 90f);
            AddLocation("lindell", "Lindell Inspection", "Town", null, -1535.0f, 4.2f, 1254.0f, 0f);
            AddLocation("fleetari", "Fleetari Repair Shop", "Service", "SpawnToRepair", 1553.0f, 5.2f, 728.0f, 180f);
            AddLocation("haunted_mansion", "Haunted Mansion", "Loppe", null, 1360.0f, 8.8f, 796.0f, 0f);
            AddLocation("loppe_house", "Loppe House (Mod)", "Loppe", null, 1354.0f, 8.8f, 804.0f, 0f);
            AddLocation("drag_strip", "Airfield Drag Strip", "Racing", "SpawnToDrag", -1295.0f, 4.0f, -940.0f, 45f);
            AddLocation("dirt_rally", "Dirt Rally Course", "Racing", null, -284.0f, 4.0f, -813.0f, 0f);
            AddLocation("landfill_couch", "Landfill (Couch)", "Dump", null, -782.0f, 14.5f, -642.0f, 0f);

            if (Locations.Count > 0 && string.IsNullOrEmpty(ActiveLocationId))
            {
                ActiveLocationId = Locations[0].Id;
            }
        }

        private void AddLocation(string id, string name, string category, string spawnObjName, float x, float y, float z, float yaw)
        {
            Locations.Add(new PredefinedLocation
            {
                Id = id,
                Name = name,
                Category = category,
                SpawnObjectName = spawnObjName,
                X = x,
                Y = y,
                Z = z,
                Yaw = yaw
            });
        }

        private void BuildBringableItems()
        {
            BringableItems.Clear();
            AddBringItem("Envelope", "envelope(xxxxx)");
            AddBringItem("Shopping bag", "shopping bag(itemx)");
            AddBringItem("Spanner set", "spanner set(itemx)");
            AddBringItem("Socket set", "ratchet set(Clone)");
            AddBringItem("Floor jack", "floor jack(itemx)");
            AddBringItem("Diesel jerrycan", "diesel(itemx)");
            AddBringItem("Gasoline jerrycan", "gasoline(itemx)");
            AddBringItem("Warning triangle", "warning triangle(Clone)");
            AddBringItem("Helmet", "helmet(itemx)");
            AddBringItem("Kilju bucket", "bucket(itemx)");
            AddBringItem("Wiring mess", "wiring mess(itemx)");
        }

        private void AddBringItem(string label, string objName)
        {
            BringableItems.Add(new BringableItemEntry { Label = label, ObjectName = objName });
        }

        public void RefreshVehicleList()
        {
            DiscoveredVehicleNames.Clear();
            for (int i = 0; i < KnownVehicleObjects.Length; i++)
            {
                if (GameObject.Find(KnownVehicleObjects[i]) != null)
                {
                    DiscoveredVehicleNames.Add(KnownVehicleObjects[i]);
                }
            }
        }

        public PredefinedLocation GetActiveLocation()
        {
            for (int i = 0; i < Locations.Count; i++)
            {
                if (Locations[i].Id == ActiveLocationId) return Locations[i];
            }
            return Locations.Count > 0 ? Locations[0] : null;
        }

        private Vector3 ResolveLocationTarget(PredefinedLocation loc)
        {
            if (loc == null) return Vector3.zero;
            if (!string.IsNullOrEmpty(loc.SpawnObjectName))
            {
                GameObject spawnObj = GameObject.Find(loc.SpawnObjectName);
                if (spawnObj != null) return spawnObj.transform.position;
            }
            return loc.Position;
        }

        public bool TeleportPlayerToLocation(PredefinedLocation loc)
        {
            if (loc == null) return false;
            return TeleportPlayer(ResolveLocationTarget(loc), loc.Yaw);
        }

        public bool TeleportPlayer(Vector3 targetPos, float yaw)
        {
            GameObject player = GameObject.Find("PLAYER");
            if (player == null)
            {
                LastStatus = "PLAYER not found.";
                return false;
            }

            List<HeldItemSnapshot> heldItems = CaptureHeldItems(player);
            Vector3 finalPos = SnapToGround ? ResolveGroundPosition(targetPos, 0.9f) : targetPos;

            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;

            player.transform.position = finalPos;
            player.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            if (cc != null) cc.enabled = true;

            ApplyHeldItemsAfterTeleport(heldItems);

            LastStatus = heldItems.Count > 0
                ? string.Format("Teleported with {0} held item(s): {1}", heldItems.Count, heldItems[0].Item.name)
                : string.Format("Teleported to ({0:F1}, {1:F1}, {2:F1})", finalPos.x, finalPos.y, finalPos.z);
            return true;
        }

        private List<HeldItemSnapshot> CaptureHeldItems(GameObject player)
        {
            List<HeldItemSnapshot> results = new List<HeldItemSnapshot>();
            List<GameObject> seen = new List<GameObject>();
            Transform handAnchor = FindBestHandAnchor(player);

            // 1. Check Joints on PLAYER / 1Hand_Assemble / ItemPivot
            Joint[] playerJoints = player.GetComponentsInChildren<Joint>(true);
            for (int i = 0; i < playerJoints.Length; i++)
            {
                Joint j = playerJoints[i];
                if (j == null || j.connectedBody == null) continue;
                TryAddHeldCandidate(player, handAnchor, j.connectedBody.gameObject, j, seen, results);
            }

            // 2. Check Joints on world items pointing back to PLAYER / 1Hand_Assemble / FPSCamera
            Joint[] allJoints = UnityEngine.Object.FindObjectsOfType<Joint>();
            for (int i = 0; i < allJoints.Length; i++)
            {
                Joint j = allJoints[i];
                if (j == null || j.connectedBody == null) continue;
                if (j.connectedBody.transform.IsChildOf(player.transform))
                {
                    TryAddHeldCandidate(player, handAnchor, j.gameObject, j, seen, results);
                }
            }

            // 3. Check global PlayMaker PickedObject / HeldObject variables
            if (FsmVariables.GlobalVariables != null)
            {
                FsmGameObject[] globalObjs = FsmVariables.GlobalVariables.GameObjectVariables;
                if (globalObjs != null)
                {
                    for (int i = 0; i < globalObjs.Length; i++)
                    {
                        FsmGameObject gv = globalObjs[i];
                        if (gv == null || gv.Value == null) continue;
                        string vn = gv.Name ?? string.Empty;
                        if (vn.IndexOf("Picked", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            vn.IndexOf("Held", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            vn.IndexOf("Grab", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            vn.IndexOf("HandObject", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            TryAddHeldCandidate(player, handAnchor, gv.Value, null, seen, results);
                        }
                    }
                }
            }

            // 4. Check PlayMakerFSM held-object references on PLAYER's 1Hand_Assemble/Hand & PickUp FSMs
            PlayMakerFSM[] playerFsms = player.GetComponentsInChildren<PlayMakerFSM>(true);
            for (int i = 0; i < playerFsms.Length; i++)
            {
                PlayMakerFSM fsm = playerFsms[i];
                if (fsm == null || fsm.FsmVariables == null) continue;

                string goName = fsm.gameObject.name;
                string fsmName = fsm.FsmName;
                bool isHandFsm =
                    goName.IndexOf("Hand", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    goName.IndexOf("Pick", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    goName.IndexOf("ItemPivot", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    fsmName.IndexOf("Pick", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    fsmName.IndexOf("Hand", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    fsmName.IndexOf("Grab", StringComparison.OrdinalIgnoreCase) >= 0;

                if (!isHandFsm) continue;

                FsmGameObject[] objVars = fsm.FsmVariables.GameObjectVariables;
                if (objVars == null) continue;

                for (int v = 0; v < objVars.Length; v++)
                {
                    FsmGameObject gv = objVars[v];
                    if (gv == null || gv.Value == null) continue;
                    string varName = gv.Name ?? string.Empty;

                    bool isHeldVar =
                        varName.IndexOf("Picked", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        varName.IndexOf("Held", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        varName.IndexOf("Hold", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        varName.IndexOf("Grab", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        varName.IndexOf("Carry", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        string.Equals(varName, "Object", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(varName, "Item", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(varName, "Obj", StringComparison.OrdinalIgnoreCase);

                    if (!isHeldVar) continue;
                    if (Vector3.Distance(gv.Value.transform.position, handAnchor.position) <= 4.0f)
                    {
                        TryAddHeldCandidate(player, handAnchor, gv.Value, null, seen, results);
                    }
                }
            }

            // 5. Fallback: items inside ItemPivot / 1Hand_Assemble / Hand OR zero-gravity loose bodies near hand
            Transform[] children = player.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                Transform t = children[i];
                if (t == null) continue;
                if (t.name.IndexOf("ItemPivot", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    t.name.IndexOf("1Hand", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    Rigidbody[] handBodies = t.GetComponentsInChildren<Rigidbody>(true);
                    for (int b = 0; b < handBodies.Length; b++)
                    {
                        if (handBodies[b] != null)
                        {
                            TryAddHeldCandidate(player, handAnchor, handBodies[b].gameObject, null, seen, results);
                        }
                    }
                }
            }

            if (results.Count == 0)
            {
                Rigidbody[] allBodies = UnityEngine.Object.FindObjectsOfType<Rigidbody>();
                for (int i = 0; i < allBodies.Length; i++)
                {
                    Rigidbody rb = allBodies[i];
                    if (rb == null || rb.gameObject == null) continue;
                    if (rb.isKinematic || rb.useGravity) continue;
                    if (rb.transform.IsChildOf(player.transform)) continue;

                    float dist = Vector3.Distance(rb.transform.position, handAnchor.position);
                    if (dist <= 2.4f)
                    {
                        TryAddHeldCandidate(player, handAnchor, rb.gameObject, null, seen, results);
                    }
                }
            }

            return results;
        }

        private static Transform FindBestHandAnchor(GameObject player)
        {
            Transform handObj = player.transform.Find("Pivot/AnimPivot/Camera/FPSCamera/1Hand_Assemble/Hand");
            if (handObj != null) return handObj;

            Transform[] children = player.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i] != null && children[i].name.IndexOf("ItemPivot", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return children[i];
                }
            }
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i] != null && children[i].name.IndexOf("1Hand", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return children[i];
                }
            }
            return Camera.main != null ? Camera.main.transform : player.transform;
        }

        private static void TryAddHeldCandidate(
            GameObject player,
            Transform anchor,
            GameObject candidate,
            Joint joint,
            List<GameObject> seen,
            List<HeldItemSnapshot> results)
        {
            if (candidate == null || candidate == player) return;
            if (seen.Contains(candidate)) return;

            string cname = candidate.name;
            for (int k = 0; k < KnownVehicleObjects.Length; k++)
            {
                if (string.Equals(cname, KnownVehicleObjects[k], StringComparison.OrdinalIgnoreCase)) return;
            }

            Rigidbody rb = candidate.GetComponent<Rigidbody>();
            if (rb == null) rb = candidate.GetComponentInParent<Rigidbody>();
            if (rb == null) return;

            GameObject targetGo = rb.gameObject;
            if (seen.Contains(targetGo) || targetGo == player) return;

            seen.Add(candidate);
            seen.Add(targetGo);

            float origForce = joint != null ? joint.breakForce : Mathf.Infinity;
            float origTorque = joint != null ? joint.breakTorque : Mathf.Infinity;
            if (joint != null)
            {
                joint.breakForce = Mathf.Infinity;
                joint.breakTorque = Mathf.Infinity;
            }

            results.Add(new HeldItemSnapshot
            {
                Item = targetGo,
                Body = rb,
                AnchorTransform = anchor,
                LocalPos = anchor.InverseTransformPoint(targetGo.transform.position),
                LocalRot = Quaternion.Inverse(anchor.rotation) * targetGo.transform.rotation,
                AttachedJoint = joint,
                OriginalBreakForce = origForce,
                OriginalBreakTorque = origTorque
            });
        }

        private void ApplyHeldItemsAfterTeleport(List<HeldItemSnapshot> heldItems)
        {
            if (stabilizedHeldItems.Count > 0) RestoreJointBreakLimits();

            if (heldItems == null || heldItems.Count == 0)
            {
                stabilizeFramesLeft = 0;
                return;
            }

            for (int i = 0; i < heldItems.Count; i++)
            {
                HeldItemSnapshot snap = heldItems[i];
                if (snap.Item == null || snap.AnchorTransform == null) continue;

                Vector3 worldPos = snap.AnchorTransform.TransformPoint(snap.LocalPos);
                Quaternion worldRot = snap.AnchorTransform.rotation * snap.LocalRot;

                snap.Item.transform.position = worldPos;
                snap.Item.transform.rotation = worldRot;

                if (snap.Body != null)
                {
                    snap.Body.velocity = Vector3.zero;
                    snap.Body.angularVelocity = Vector3.zero;
                    snap.Body.position = worldPos;
                    snap.Body.rotation = worldRot;
                }

                stabilizedHeldItems.Add(snap);
            }

            stabilizeFramesLeft = 5;
        }

        public bool BringItemToPlayer(string objectName, string label)
        {
            GameObject player = GameObject.Find("PLAYER");
            if (player == null) return false;

            GameObject item = GameObject.Find(objectName);
            if (item == null)
            {
                LastStatus = label + " not found.";
                return false;
            }

            item.SetActive(true);
            Rigidbody rb = item.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            Vector3 dropPos = player.transform.position + player.transform.forward * 1.4f + Vector3.up * 0.6f;
            item.transform.position = dropPos;
            LastStatus = "Brought " + label + " to player.";
            return true;
        }

        public bool TeleportVehicleToLocation(string vehicleObjName, PredefinedLocation loc, bool alsoBringPlayer)
        {
            if (loc == null) return false;
            return TeleportVehicle(vehicleObjName, ResolveLocationTarget(loc), loc.Yaw, alsoBringPlayer);
        }

        public bool TeleportVehicle(string vehicleObjName, Vector3 targetPos, float yaw, bool alsoBringPlayer)
        {
            GameObject vehicle = GameObject.Find(vehicleObjName);
            if (vehicle == null)
            {
                LastStatus = "Vehicle not found: " + vehicleObjName;
                return false;
            }

            Vector3 finalPos = SnapToGround ? ResolveGroundPosition(targetPos, 1.1f) : targetPos + Vector3.up * 0.4f;

            Rigidbody rb = vehicle.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.Sleep();
            }

            vehicle.transform.position = finalPos;
            vehicle.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            if (alsoBringPlayer)
            {
                Vector3 beside = finalPos + vehicle.transform.right * -2.2f + Vector3.up * 0.3f;
                TeleportPlayer(beside, yaw);
            }

            LastStatus = "Teleported " + vehicleObjName;
            return true;
        }

        public bool BringVehicleToPlayer(string vehicleObjName)
        {
            GameObject player = GameObject.Find("PLAYER");
            if (player == null) return false;

            Vector3 forwardPos = player.transform.position + player.transform.forward * 4.5f + Vector3.up * 0.4f;
            return TeleportVehicle(vehicleObjName, forwardPos, player.transform.eulerAngles.y + 90f, false);
        }

        public bool TeleportPlayerToVehicle(string vehicleObjName)
        {
            GameObject vehicle = GameObject.Find(vehicleObjName);
            if (vehicle == null)
            {
                LastStatus = "Vehicle not found: " + vehicleObjName;
                return false;
            }

            Vector3 beside = vehicle.transform.position + vehicle.transform.right * -2.0f + Vector3.up * 0.4f;
            return TeleportPlayer(beside, vehicle.transform.eulerAngles.y);
        }

        private Vector3 ResolveGroundPosition(Vector3 pos, float heightOffset)
        {
            RaycastHit hit;
            Vector3 rayOrigin = new Vector3(pos.x, pos.y + 1.5f, pos.z);
            if (Physics.Raycast(rayOrigin, Vector3.down, out hit, 6.0f))
            {
                return hit.point + Vector3.up * heightOffset;
            }
            return pos;
        }
    }
}
