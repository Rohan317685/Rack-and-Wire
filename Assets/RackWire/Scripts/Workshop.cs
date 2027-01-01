using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace RackWire
{
    public sealed partial class Workshop : MonoBehaviour
    {
        private enum TargetKind { Part, Slot, Port, Button }

        private sealed class Target
        {
            public TargetKind Kind;
            public int Id;
            public Renderer Surface;
        }

        private readonly Dictionary<Collider, Target> targets = new Dictionary<Collider, Target>();
        private readonly WorkshopInput input = new WorkshopInput();
        private WorkshopState state;
        [SerializeField] private Camera view = null;
        private Target hover;
        private int held = -1;
        private int pendingPort = -1;
        private int cableColor;
        private bool online;
        private bool confirmReset;
        private Coroutine boot;
        private string SavePath => Path.Combine(Application.persistentDataPath, "rack-wire.json");

        private void Start()
        {
            if (view == null)
            {
                Debug.LogError("Assign the PICO rig camera to Workshop before playing.", this);
                enabled = false;
                return;
            }

            state = new WorkshopState();
            Load();
            BuildWorkshop();
            Refresh();
            Status("Select a component or choose a mission.");
        }

        private void Update()
        {
            input.Read(view);
            bool hitTarget = Physics.Raycast(input.Ray, out RaycastHit hit, 6f);
            hover = hitTarget && targets.TryGetValue(hit.collider, out Target target) ? target : null;
            Vector3 end = hitTarget ? hit.point : PointOnWorkshopPlane();
            Aim(end);
            if (held >= 0)
                MovePreview(end);
            UpdateHighlights();

            if (input.Remove)
                RemoveOrCancel();
            else if (input.Select)
                SelectTarget();
        }

        private Vector3 PointOnWorkshopPlane()
        {
            var front = new Plane(Vector3.back, transform.TransformPoint(new Vector3(0, 0, -0.15f)));
            return front.Raycast(input.Ray, out float distance) && distance < 6f
                ? input.Ray.GetPoint(distance) : input.Ray.GetPoint(4f);
        }

        private void SelectTarget()
        {
            if (hover != null && hover.Kind == TargetKind.Button)
            {
                Button(hover.Id);
                return;
            }
            confirmReset = false;
            if (held >= 0)
            {
                int slot = hover != null && hover.Kind == TargetKind.Slot ? hover.Id : FindSnap(preview.position);
                if (!state.Place(held, slot))
                {
                    Status("Aim at an outlined, compatible slot.");
                    return;
                }
                string partName = WorkshopState.Parts[held].Name;
                held = -1;
                Changed(partName + " installed.");
                Beep(520f);
                return;
            }

            if (hover == null)
                return;

            switch (hover.Kind)
            {
                case TargetKind.Part:
                    held = hover.Id;
                    pendingPort = -1;
                    Refresh();
                    Status(WorkshopState.Parts[held].Name + " selected. Aim at a slot and select again.");
                    break;
                case TargetKind.Port:
                    SelectPort(hover.Id);
                    break;
                case TargetKind.Slot:
                    Status("Select a component first.");
                    break;
            }
        }

        private void SelectPort(int port)
        {
            if (pendingPort < 0)
            {
                if (state.cables.Exists(cable => cable.a == port || cable.b == port))
                {
                    Status("Port occupied. Use Remove to disconnect.");
                    return;
                }
                pendingPort = port;
                Status("Select a green port to connect the cable.");
                return;
            }
            if (pendingPort == port)
            {
                pendingPort = -1;
                Status("Cable selection cleared.");
                return;
            }
            if (!state.Connect(pendingPort, port, cableColor))
            {
                Status("Choose a free port of the same type on another unit.");
                return;
            }
            pendingPort = -1;
            Changed(ColorNames[cableColor] + " cable connected.");
            Beep(650f);
        }

        private void RemoveOrCancel()
        {
            confirmReset = false;
            if (held >= 0 || pendingPort >= 0)
            {
                held = pendingPort = -1;
                Refresh();
                Status("Selection cleared.");
                return;
            }
            if (hover == null)
                return;
            if (hover.Kind == TargetKind.Port && state.Disconnect(hover.Id))
                Changed("Cable disconnected.");
            if (hover.Kind == TargetKind.Part && state.slots[hover.Id] >= 0)
            {
                state.Remove(hover.Id);
                Changed(WorkshopState.Parts[hover.Id].Name + " returned to inventory.");
            }
        }

        private void Button(int id)
        {
            if (id != 6)
                confirmReset = false;
            if (id < 4)
            {
                state.mission = (Mission)id;
                held = pendingPort = -1;
                Changed("Selected " + MissionNames[id] + ".");
            }
            else if (id == 4)
            {
                cableColor = (cableColor + 1) % WorkshopState.ColorCount;
                UpdateBoard();
                Status(ColorNames[cableColor] + " cable selected.");
            }
            else if (id == 5 && boot == null)
            {
                string[] missing = state.Missing(state.mission);
                if (missing.Length > 0)
                {
                    Status("CHECK ASSEMBLY\n" + string.Join("\n", missing));
                    Beep(160f);
                }
                else
                {
                    held = pendingPort = -1;
                    Refresh();
                    boot = StartCoroutine(Boot());
                }
            }
            else if (id == 6)
            {
                if (confirmReset)
                {
                    confirmReset = false;
                    state = new WorkshopState();
                    held = pendingPort = -1;
                    Changed("Workshop reset.");
                }
                else
                {
                    confirmReset = true;
                    Status("Select RESET again to erase this workshop.");
                }
            }
        }

        private IEnumerator Boot()
        {
            online = false;
            Refresh();
            for (int step = 1; step <= 4; step++)
            {
                Status("SIMULATED BOOT  " + step * 25 + "%");
                yield return new WaitForSeconds(0.3f);
            }
            boot = null;
            if (!state.TryBoot())
                yield break;
            online = true;
            Refresh();
            Status(state.mission == Mission.Sandbox ? "WORKSHOP ONLINE" : MissionNames[(int)state.mission] + " COMPLETE");
            Save();
            Beep(880f);
        }

        private void Changed(string message)
        {
            if (boot != null)
                StopCoroutine(boot);
            boot = null;
            online = false;
            Refresh();
            Status(message);
            Save();
        }

        private void Load()
        {
            try
            {
                if (File.Exists(SavePath))
                    state = WorkshopState.Restore(JsonUtility.FromJson<WorkshopState>(File.ReadAllText(SavePath)));
            }
            catch (System.Exception error)
            {
                Debug.LogWarning("Workshop save could not be loaded: " + error.Message);
            }
        }

        private void Save()
        {
            string temp = SavePath + ".tmp";
            try
            {
                File.WriteAllText(temp, JsonUtility.ToJson(state, true));
                if (File.Exists(SavePath))
                    File.Replace(temp, SavePath, null);
                else
                    File.Move(temp, SavePath);
            }
            catch (System.Exception error)
            {
                Status("Local save failed. See the Unity log.");
                Debug.LogWarning("Workshop save failed: " + error.Message);
            }
        }
    }
}
