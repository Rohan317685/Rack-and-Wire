using UnityEngine;
using UnityEngine.Rendering;

namespace RackWire
{
    public sealed partial class Workshop
    {
        private static readonly Color Graphite = new Color(0.10f, 0.14f, 0.19f);
        private static readonly Color Steel = new Color(0.23f, 0.30f, 0.38f);
        private static readonly Color Blue = new Color(0.20f, 0.68f, 1f);
        private static readonly Color Green = new Color(0.27f, 1f, 0.60f);
        private static readonly Color Amber = new Color(1f, 0.67f, 0.29f);
        private static readonly Color[] CableColors = { Blue, Amber, Green, new Color(0.94f, 0.38f, 0.74f) };
        private static readonly string[] ColorNames = { "BLUE", "AMBER", "GREEN", "PINK" };
        private static readonly string[] MissionNames = { "FIRST BOOT", "RACK ROOKIE", "CABLE CHAOS", "SANDBOX" };
        private static readonly string[] Goals =
        {
            "Install the motherboard and five PC parts, then power on.",
            "Install all five units in any rack order, then power on.",
            "Rack five units. Link Server and Patch to Switch. Link Server to PDU.",
            "Build freely. Power on to light installed hardware."
        };

        private readonly Vector3[] homes = new Vector3[WorkshopState.Parts.Length];
        private readonly Vector3[] sockets = new Vector3[WorkshopState.SlotCount];
        private readonly GameObject[] models = new GameObject[WorkshopState.Parts.Length];
        private readonly GameObject[] slotMarkers = new GameObject[WorkshopState.SlotCount];
        private readonly Renderer[] lights = new Renderer[WorkshopState.Parts.Length];
        private readonly Transform[,] ports = new Transform[WorkshopState.Parts.Length, 2];
        private readonly LineRenderer[] wires = new LineRenderer[3];
        private readonly TextMesh[] buttons = new TextMesh[7];
        private readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
        private Material solid;
        private Material lineMaterial;
        private LineRenderer pointer;
        private Transform preview;
        private Renderer previewSurface;
        private TextMesh feedback;
        private TextMesh objective;
        private AudioSource speaker;
        private AudioClip chime;
        private float referenceLetterHeight;

        private void BuildWorkshop()
        {
            solid = new Material(Shader.Find("Standard"));
            solid.SetFloat("_Glossiness", 0.34f);
            lineMaterial = new Material(Shader.Find("Sprites/Default"));
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.49f, 0.53f, 0.62f);

            origin = new GameObject("Tracking Origin").transform;
            origin.SetParent(transform, false);
            origin.position = new Vector3(0f, 0f, -2.65f);
            view = new GameObject("Player Camera").AddComponent<Camera>();
            view.tag = "MainCamera";
            view.transform.SetParent(origin, false);
            view.transform.localPosition = new Vector3(0f, 1.46f, 0f);
            view.transform.localRotation = Quaternion.Euler(3f, 0f, 0f);
            view.nearClipPlane = 0.035f;
            view.farClipPlane = 20f;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(0.036f, 0.05f, 0.075f);
            view.gameObject.AddComponent<AudioListener>();
            var key = new GameObject("Soft Workshop Key").AddComponent<Light>();
            key.transform.SetParent(transform, false);
            key.type = LightType.Directional;
            key.intensity = 0.95f;
            key.color = new Color(0.83f, 0.91f, 1f);
            key.transform.rotation = Quaternion.Euler(35f, -25f, 0f);

            Box("Floor", 0f, -0.07f, -1.1f, 7f, 0.14f, 6f, Graphite);
            Box("Back wall", 0f, 1.45f, 0.44f, 6f, 3f, 0.20f, Graphite);
            Box("Workbench", 0f, 0.73f, -0.29f, 2.84f, 0.09f, 0.92f, Steel);
            for (int side = -1; side <= 1; side += 2)
                Box("Workbench foot", side * 1.20f, 0.35f, -0.23f, 0.10f, 0.70f, 0.52f, Graphite);
            Box("Rack shell", -0.67f, 1.27f, 0.07f, 1.03f, 0.95f, 0.24f, Steel);
            Box("Rack recess", -0.67f, 1.26f, -0.06f, 0.94f, 0.80f, 0.04f, Graphite);
            Box("PC case", 0.67f, 1.27f, 0.07f, 1.03f, 0.95f, 0.24f, Steel);
            Box("PC tray", 0.67f, 1.26f, -0.06f, 0.94f, 0.80f, 0.04f, Graphite);
            Label("SERVER RACK", new Vector3(-0.67f, 1.695f, -0.078f), 0.036f, transform);
            Label("PC STATION", new Vector3(0.67f, 1.695f, -0.078f), 0.036f, transform);

            for (int slot = 0; slot < sockets.Length; slot++)
            {
                bool rack = slot < WorkshopState.RackSlots;
                int pc = slot - WorkshopState.RackSlots;
                sockets[slot] = rack
                    ? new Vector3(-0.67f, 1.58f - slot * 0.15f, -0.15f)
                    : new Vector3(0.45f + pc % 2 * 0.44f, 1.53f - pc / 2 * 0.25f, -0.15f);
                Vector3 size = rack ? new Vector3(0.87f, 0.113f, 0.03f) : new Vector3(0.39f, 0.15f, 0.03f);
                GameObject marker = Block("Socket", sockets[slot], size, Graphite, transform);
                Register(marker, TargetKind.Slot, slot);
                slotMarkers[slot] = marker;
                string title = rack ? "BAY " + (slot + 1) : WorkshopState.Parts[slot].Name;
                Label(title, new Vector3(0f, 0f, -0.021f), 0.026f, marker.transform, true);
            }

            BuildInventory();
            BuildBoard();
            preview = Block("Held component", Vector3.zero, Vector3.one, Blue, transform).transform;
            previewSurface = preview.GetComponent<Renderer>();
            preview.GetComponent<Collider>().enabled = false;
            pointer = Line("Controller ray", 2, 0.005f);
            for (int index = 0; index < wires.Length; index++)
                wires[index] = Line("Cable " + (index + 1), 14, 0.009f);
            BuildAudio();
        }

        private void BuildInventory()
        {
            Box("Inventory tray", 0f, 0.68f, -0.67f, 2.83f, 0.38f, 0.05f, Graphite);
            Label("INVENTORY", new Vector3(0f, 0.81f, -0.73f), 0.027f, transform);
            for (int id = 0; id < models.Length; id++)
            {
                homes[id] = new Vector3((id % 6 - 2.5f) * 0.445f, 0.71f - id / 6 * 0.14f, -0.74f);
                var holder = new GameObject(WorkshopState.Parts[id].Name).transform;
                holder.SetParent(transform, false);
                var face = Block("Faceplate", Vector3.zero, PartSize(id, false), Steel, holder);
                Register(face, TargetKind.Part, id);
                Label(WorkshopState.Parts[id].Name, new Vector3(-0.177f, 0f, -0.065f), 0.024f, holder, anchor: TextAnchor.MiddleLeft);
                lights[id] = Block("Status LED", new Vector3(0.165f, 0.032f, -0.063f),
                    new Vector3(0.022f, 0.012f, 0.012f), Blue, holder).GetComponent<Renderer>();
                lights[id].GetComponent<Collider>().enabled = false;
                for (int j = 0; j < WorkshopState.Parts[id].Ports.Length; j++)
                {
                    PortKind kind = WorkshopState.Parts[id].Ports[j];
                    GameObject port = Block(kind + " port", new Vector3(0.22f + j * 0.095f, 0f, -0.081f),
                        new Vector3(0.072f, 0.066f, 0.036f), kind == PortKind.Data ? Blue : Amber, holder);
                    Register(port, TargetKind.Port, WorkshopState.PortId(id, j));
                    ports[id, j] = port.transform;
                    Label(kind == PortKind.Data ? "D" : "P", new Vector3(0f, 0f, -0.021f),
                        0.028f, port.transform, true, ink: Color.black);
                }
                models[id] = holder.gameObject;
            }
        }

        private void BuildBoard()
        {
            Box("Mission console", 0f, 2.25f, 0.01f, 2.50f, 0.91f, 0.14f, Graphite);
            Label("RACK & WIRE", new Vector3(0f, 2.62f, -0.074f), 0.065f, transform);
            Label("Build it. Wire it. Boot it.", new Vector3(0f, 2.55f, -0.074f), 0.028f, transform);
            for (int id = 0; id < buttons.Length; id++)
            {
                bool missionButton = id < 4;
                float x = missionButton ? (id - 1.5f) * 0.58f : (id - 5) * 0.60f;
                var button = Box("Console button", x, missionButton ? 2.47f : 1.87f, -0.096f,
                    0.54f, 0.075f, 0.04f, Steel);
                Register(button, TargetKind.Button, id);
                buttons[id] = Label("", new Vector3(0f, 0f, -0.024f), 0.026f, button.transform, true);
            }
            objective = Label("", new Vector3(0f, 2.39f, -0.076f), 0.026f, transform);
            feedback = Label("", new Vector3(-1.04f, 2.33f, -0.076f), 0.033f, transform,
                anchor: TextAnchor.UpperLeft);
            Label("TRIGGER  Select / place    •    B / Y  Cancel / remove",
                new Vector3(0f, 1.80f, -0.074f), 0.024f, transform);
        }

        private GameObject Box(string name, float x, float y, float z, float width, float height, float depth, Color color)
        {
            return Block(name, new Vector3(x, y, z), new Vector3(width, height, depth), color, transform);
        }

        private GameObject Block(string name, Vector3 position, Vector3 size, Color color, Transform parent)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = position;
            box.transform.localScale = size;
            box.GetComponent<Collider>().enabled = false;
            var surface = box.GetComponent<Renderer>();
            surface.sharedMaterial = solid;
            surface.shadowCastingMode = ShadowCastingMode.Off;
            Tint(surface, color);
            return box;
        }

        private TextMesh Label(string content, Vector3 position, float size, Transform parent,
            bool cancelScale = false, TextAnchor anchor = TextAnchor.MiddleCenter, Color? ink = null)
        {
            var label = new GameObject("Label").AddComponent<TextMesh>();
            label.transform.SetParent(parent, false);
            if (cancelScale)
            {
                Vector3 scale = parent.localScale;
                label.transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
                position = Vector3.Scale(position, label.transform.localScale);
            }
            label.transform.localPosition = position;
            label.fontSize = 48;
            label.fontStyle = FontStyle.Bold;
            if (referenceLetterHeight <= 0f)
            {
                label.characterSize = 1f;
                label.text = "H";
                referenceLetterHeight = Mathf.Max(label.GetComponent<Renderer>().localBounds.size.y, 0.01f);
            }
            label.characterSize = size / referenceLetterHeight;
            label.anchor = anchor;
            label.alignment = anchor == TextAnchor.MiddleCenter ? TextAlignment.Center : TextAlignment.Left;
            label.color = ink ?? new Color(0.91f, 0.96f, 1f);
            label.text = content;
            return label;
        }

        private LineRenderer Line(string name, int points, float width)
        {
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.sharedMaterial = lineMaterial;
            line.positionCount = points;
            line.widthMultiplier = width;
            line.shadowCastingMode = ShadowCastingMode.Off;
            return line;
        }

        private void Register(GameObject obj, TargetKind kind, int id)
        {
            var collider = obj.GetComponent<Collider>();
            collider.enabled = true;
            targets.Add(collider, new Target { Kind = kind, Id = id, Surface = obj.GetComponent<Renderer>() });
        }

        private void Tint(Renderer target, Color color)
        {
            properties.SetColor("_Color", color);
            target.SetPropertyBlock(properties);
        }

        private static Vector3 PartSize(int part, bool mounted)
        {
            return new Vector3(mounted && part < WorkshopState.RackSlots ? 0.84f : 0.39f, 0.10f, 0.12f);
        }

        private void BuildAudio()
        {
            speaker = gameObject.AddComponent<AudioSource>();
            speaker.playOnAwake = false;
            const int sampleRate = 22050;
            var samples = new float[sampleRate / 7];
            for (int i = 0; i < samples.Length; i++)
                samples[i] = Mathf.Sin(2f * Mathf.PI * 440f * i / sampleRate) * Mathf.Pow(1f - (float)i / samples.Length, 2f);
            chime = AudioClip.Create("Workshop feedback", samples.Length, 1, sampleRate, false);
            chime.SetData(samples, 0);
        }

        private void Beep(float frequency)
        {
            speaker.pitch = frequency / 440f;
            speaker.PlayOneShot(chime, 0.18f);
        }
    }
}
