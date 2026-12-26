using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using RackWire;

Run("Rack Rookie: bay constraints, moves and boot", () =>
{
    var state = new WorkshopState();
    Check(state.Missing(Mission.RackRookie).Length == 5);
    Check(!state.Place(0, 5));
    Check(state.Place(0, 2));
    Check(!state.Place(1, 2));
    Check(state.Place(0, 0));
    for (int part = 1; part < 5; part++)
        Check(state.Place(part, part));
    Check(state.TryBoot() && state.IsComplete(Mission.RackRookie));
});

Run("Cable Chaos: typing, occupancy, topology and removal", () =>
{
    var state = FullRack();
    Check(!state.TryBoot());
    Check(!state.Connect(0, 30, 0));
    Check(!state.Connect(10, 11, 0));
    Check(!state.Connect(0, 10, 9));
    Check(state.Connect(10, 0, 1));
    Check(!state.Connect(10, 20, 1));
    Check(state.Connect(20, 11, 2));
    Check(state.Connect(30, 1, 3));
    Check(state.TryBoot() && state.IsComplete(Mission.CableChaos));
    Check(state.Disconnect(30));
    Check(state.Missing(Mission.CableChaos).SequenceEqual(new[] { "Power: Server to PDU" }));
    state.Remove(1);
    Check(state.cables.Count == 0);
    Check(!state.TryBoot());
});

Run("First Boot: motherboard prerequisite and PC slot types", () =>
{
    var state = new WorkshopState { mission = Mission.FirstBoot };
    Check(!state.Place(6, 6));
    Check(state.Place(5, 5));
    Check(!state.Place(6, 7));
    for (int part = 6; part < 11; part++)
        Check(state.Place(part, part));
    Check(state.TryBoot() && state.IsComplete(Mission.FirstBoot));
    state.Remove(5);
    Check(state.Missing(Mission.FirstBoot).Length == 6);
});

Run("Sandbox: unrestricted layouts and its own boot result", () =>
{
    var state = new WorkshopState { mission = Mission.Sandbox };
    Check(!state.TryBoot());
    Check(state.Place(4, 0));
    Check(state.TryBoot());
    Check(!state.IsComplete(Mission.Sandbox));
});

Run("JSON file round trip: arrangement, colour and completion survive reload", () =>
{
    var state = FullRack();
    Check(state.Connect(0, 11, 3));
    Check(state.Connect(20, 10, 1));
    Check(state.Connect(1, 30, 2));
    Check(state.TryBoot());

    var options = new JsonSerializerOptions { IncludeFields = true };
    string file = Path.GetTempFileName();
    try
    {
        File.WriteAllText(file, JsonSerializer.Serialize(state, options));
        var loaded = WorkshopState.Restore(JsonSerializer.Deserialize<WorkshopState>(File.ReadAllText(file), options));
        Check(loaded.slots.SequenceEqual(state.slots));
        Check(loaded.cables.Select(c => c.color).SequenceEqual(new[] { 3, 1, 2 }));
        Check(loaded.mission == Mission.CableChaos && loaded.IsComplete(Mission.CableChaos));
        Check(loaded.Missing(loaded.mission).Length == 0);
    }
    finally
    {
        File.Delete(file);
    }
});

Run("Restore: rejects incompatible saves and discards invalid entries", () =>
{
    var broken = new WorkshopState { version = 2 };
    Check(WorkshopState.Restore(broken).slots.All(slot => slot == -1));
    broken.version = 1;
    broken.slots[0] = broken.slots[1] = 0;
    broken.slots[6] = 6;
    broken.mission = (Mission)200;
    broken.completed = 255;
    broken.cables.Add(new Cable { a = -1, b = 900, color = 3 });
    var fixedState = WorkshopState.Restore(broken);
    Check(fixedState.slots[0] == 0 && fixedState.slots[1] == -1 && fixedState.slots[6] == -1);
    Check(fixedState.cables.Count == 0 && fixedState.mission == Mission.RackRookie && fixedState.completed == 7);
});

static WorkshopState FullRack()
{
    var state = new WorkshopState { mission = Mission.CableChaos };
    for (int part = 0; part < WorkshopState.RackSlots; part++)
        Check(state.Place(part, part));
    return state;
}

static void Run(string name, Action check)
{
    check();
    Console.WriteLine("PASS " + name);
}

static void Check(bool condition)
{
    if (!condition)
        throw new InvalidOperationException("Workshop assertion failed.");
}
