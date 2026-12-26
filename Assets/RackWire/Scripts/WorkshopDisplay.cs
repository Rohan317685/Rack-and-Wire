using UnityEngine;

namespace RackWire
{
    public sealed partial class Workshop
    {
        private void Refresh()
        {
            for (int id = 0; id < models.Length; id++)
            {
                int slot = state.slots[id];
                models[id].SetActive(id != held);
                var model = models[id].transform;
                model.localPosition = slot < 0 ? homes[id] : sockets[slot];
                model.GetChild(0).localScale = PartSize(id, slot >= 0);
                lights[id].gameObject.SetActive(slot >= 0);
                Tint(lights[id], online ? Green : Blue);
                for (int port = 0; port < WorkshopState.Parts[id].Ports.Length; port++)
                    ports[id, port].gameObject.SetActive(slot >= 0);
            }
            for (int slot = 0; slot < slotMarkers.Length; slot++)
            {
                int part = System.Array.IndexOf(state.slots, slot);
                slotMarkers[slot].SetActive(part < 0 || part == held);
            }
            preview.gameObject.SetActive(held >= 0);
            RefreshWires();
            UpdateBoard();
        }

        private void RefreshWires()
        {
            for (int i = 0; i < wires.Length; i++)
            {
                var line = wires[i];
                line.enabled = false;
                if (i >= state.cables.Count)
                    continue;

                Cable cable = state.cables[i];
                if (WorkshopState.Owner(cable.a) == held || WorkshopState.Owner(cable.b) == held)
                    continue;

                var a = ports[WorkshopState.Owner(cable.a), cable.a % 10].position;
                var b = ports[WorkshopState.Owner(cable.b), cable.b % 10].position;
                a += Vector3.back * 0.021f;
                b += Vector3.back * 0.021f;
                line.enabled = true;
                line.startColor = line.endColor = CableColors[cable.color];
                for (int p = 0; p < line.positionCount; p++)
                {
                    float t = (float)p / (line.positionCount - 1);
                    float curve = 4f * t * (1f - t);
                    line.SetPosition(p, Vector3.Lerp(a, b, t) + new Vector3(0.05f, -0.075f, -0.18f) * curve);
                }
            }
        }

        private void UpdateHighlights()
        {
            foreach (Target target in targets.Values)
            {
                if (!target.Surface.gameObject.activeInHierarchy)
                    continue;

                Color color = Steel;
                if (target.Kind == TargetKind.Slot)
                    color = held >= 0 && state.CanPlace(held, target.Id) ? Blue * 0.7f : Graphite;
                if (target.Kind == TargetKind.Port)
                {
                    PortKind kind = WorkshopState.Parts[WorkshopState.Owner(target.Id)].Ports[target.Id % 10];
                    color = kind == PortKind.Data ? Blue : Amber;
                    if (target.Id == pendingPort)
                        color = Color.white;
                    else if (pendingPort >= 0)
                        color = state.CanConnect(pendingPort, target.Id) ? Green : color * 0.35f;
                    else if (state.cables.Exists(cable => cable.a == target.Id || cable.b == target.Id))
                        color *= 0.48f;
                }
                Tint(target.Surface, target == hover ? Color.Lerp(color, Color.white, 0.28f) : color);
            }
        }

        private void UpdateBoard()
        {
            for (int index = 0; index < MissionNames.Length; index++)
            {
                bool selected = index == (int)state.mission;
                string completed = state.IsComplete((Mission)index) ? "  ✓" : "";
                buttons[index].text = MissionNames[index] + completed;
                buttons[index].color = selected ? Blue : Color.white;
            }
            buttons[4].text = "CABLE  " + ColorNames[cableColor];
            buttons[4].color = CableColors[cableColor];
            buttons[5].text = "POWER";
            buttons[5].color = online ? Green : Color.white;
            buttons[6].text = "RESET";
            buttons[6].color = Amber;
            objective.text = Goals[(int)state.mission];
        }

        private void Status(string message)
        {
            feedback.text = message;
        }

        private void Aim(Vector3 end)
        {
            pointer.enabled = input.Spatial;
            pointer.startColor = pointer.endColor = hover == null ? Blue : Green;
            pointer.SetPosition(0, input.Ray.origin);
            pointer.SetPosition(1, end);
        }

        private void MovePreview(Vector3 end)
        {
            int slot = hover != null && hover.Kind == TargetKind.Slot ? hover.Id : FindSnap(end);
            bool snap = state.CanPlace(held, slot);
            preview.localScale = PartSize(held, snap);
            preview.position = snap ? transform.TransformPoint(sockets[slot]) + Vector3.back * 0.025f
                : end + Vector3.back * 0.082f;
            Tint(previewSurface, snap ? Green : Blue);
        }

        private int FindSnap(Vector3 position)
        {
            const float Radius = 0.13f;
            int closest = -1;
            float best = Radius * Radius;
            for (int slot = 0; slot < sockets.Length; slot++)
            {
                float distance = (transform.TransformPoint(sockets[slot]) - position).sqrMagnitude;
                if (distance < best && state.CanPlace(held, slot))
                {
                    closest = slot;
                    best = distance;
                }
            }
            return closest;
        }
    }
}
