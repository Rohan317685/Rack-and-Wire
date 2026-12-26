using System;
using System.Collections.Generic;
using System.Linq;

namespace RackWire
{
    public enum Mission { FirstBoot, RackRookie, CableChaos, Sandbox }
    public enum PortKind { Data, Power }

    public sealed class Part
    {
        public readonly string Name;
        public readonly int PcSlot;
        public readonly PortKind[] Ports;

        public Part(string name, int pcSlot, params PortKind[] ports)
        {
            Name = name;
            PcSlot = pcSlot;
            Ports = ports;
        }
    }

    [Serializable]
    public sealed class Cable
    {
        public int a;
        public int b;
        public int color;
    }

    [Serializable]
    public sealed class WorkshopState
    {
        public const int RackSlots = 5;
        public const int SlotCount = 11;
        public const int ColorCount = 4;
        public static readonly Part[] Parts =
        {
            new Part("Server", -1, PortKind.Data, PortKind.Power),
            new Part("Switch", -1, PortKind.Data, PortKind.Data),
            new Part("Patch panel", -1, PortKind.Data),
            new Part("PDU", -1, PortKind.Power),
            new Part("Blank panel", -1),
            new Part("Motherboard", 5),
            new Part("CPU", 6),
            new Part("RAM", 7),
            new Part("Graphics card", 8),
            new Part("Storage", 9),
            new Part("Power supply", 10)
        };

        public int version = 1;
        public int[] slots = Enumerable.Repeat(-1, Parts.Length).ToArray();
        public List<Cable> cables = new List<Cable>();
        public int completed;
        public Mission mission = Mission.RackRookie;

        public static int PortId(int part, int port) => part * 10 + port;
        public static int Owner(int port) => port / 10;

        public bool CanPlace(int part, int slot)
        {
            if (part < 0 || part >= Parts.Length || slot < 0 || slot >= SlotCount)
                return false;

            int required = Parts[part].PcSlot;
            return (required < 0 ? slot < RackSlots : slot == required)
                && !slots.Where((position, index) => index != part).Contains(slot)
                && (slot <= RackSlots || slots[5] == RackSlots);
        }

        public bool Place(int part, int slot)
        {
            if (!CanPlace(part, slot))
                return false;

            slots[part] = slot;
            return true;
        }

        public void Remove(int part)
        {
            if (part < 0 || part >= Parts.Length)
                return;

            slots[part] = -1;
            cables.RemoveAll(cable => Owner(cable.a) == part || Owner(cable.b) == part);
            if (part == 5)
                for (int index = 6; index < Parts.Length; index++)
                    slots[index] = -1;
        }

        public bool CanConnect(int a, int b)
        {
            return HasPort(a) && HasPort(b) && Owner(a) != Owner(b)
                && Parts[Owner(a)].Ports[a % 10] == Parts[Owner(b)].Ports[b % 10]
                && !cables.Any(cable => cable.a == a || cable.b == a || cable.a == b || cable.b == b);
        }

        public bool HasPort(int id)
        {
            return id >= 0 && Owner(id) < Parts.Length && slots[Owner(id)] >= 0
                && id % 10 < Parts[Owner(id)].Ports.Length;
        }

        public bool Connect(int a, int b, int color)
        {
            if (!CanConnect(a, b) || color < 0 || color >= ColorCount)
                return false;

            cables.Add(new Cable { a = a, b = b, color = color });
            return true;
        }

        public bool Disconnect(int port) => cables.RemoveAll(cable => cable.a == port || cable.b == port) > 0;

        public string[] Missing(Mission mode)
        {
            var missing = new List<string>();
            if (mode == Mission.Sandbox && slots.All(slot => slot < 0))
                missing.Add("Install any component");
            if (mode == Mission.FirstBoot)
                for (int part = 5; part < Parts.Length; part++)
                    if (slots[part] < 0)
                        missing.Add("Install " + Parts[part].Name);
            if (mode == Mission.RackRookie || mode == Mission.CableChaos)
                for (int part = 0; part < RackSlots; part++)
                    if (slots[part] < 0)
                        missing.Add("Rack " + Parts[part].Name);
            if (mode == Mission.CableChaos)
            {
                if (!Linked(0, 10) && !Linked(0, 11))
                    missing.Add("Data: Server to Switch");
                if (!Linked(20, 10) && !Linked(20, 11))
                    missing.Add("Data: Patch to Switch");
                if (!Linked(1, 30))
                    missing.Add("Power: Server to PDU");
            }
            return missing.ToArray();
        }

        public bool IsComplete(Mission mode) => (completed & (1 << (int)mode)) != 0;

        public bool TryBoot()
        {
            if (Missing(mission).Length != 0)
                return false;
            if (mission != Mission.Sandbox)
                completed |= 1 << (int)mission;
            return true;
        }

        private bool Linked(int a, int b)
        {
            return cables.Any(cable => (cable.a == a && cable.b == b) || (cable.a == b && cable.b == a));
        }

        public static WorkshopState Restore(WorkshopState saved)
        {
            var state = new WorkshopState();
            if (saved == null || saved.version != 1)
                return state;

            if (Enum.IsDefined(typeof(Mission), saved.mission))
                state.mission = saved.mission;
            state.completed = saved.completed & 7;
            if (saved.slots != null)
                for (int part = 0; part < Math.Min(saved.slots.Length, Parts.Length); part++)
                    state.Place(part, saved.slots[part]);
            if (saved.cables != null)
                foreach (Cable cable in saved.cables)
                    if (cable != null)
                        state.Connect(cable.a, cable.b, cable.color);
            return state;
        }
    }
}
