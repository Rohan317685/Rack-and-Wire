# Rack & Wire

**Build it. Wire it. Boot it.** Rack & Wire is a compact, offline Unity workshop for building PCs, racking equipment, and wiring a fictional server room.

## Open in Unity

1. Install Unity **2022.3.62f1** with **Android Build Support**, **Android SDK & NDK Tools**, and **OpenJDK**. Use an activated Unity installation. Git must be available to Unity Package Manager.
2. Open the checkout root. Package Manager resolves the pinned [official PICO Unity XR SDK](https://github.com/Pico-Developer/PICO-Unity-SDK/tree/a4010e79840d27b66e1dc564784217f7a1ea6654/XR) and its Unity dependencies.
3. Open `Assets/RackWire/Scenes/Workshop.unity` and press **Play** for mouse testing. The scene contains the PICO tracking rig. The workshop, components, console, and cable visuals are assembled when the scene starts.

| Action | PICO controller | Unity Game view |
| --- | --- | --- |
| Aim | Move the tracked controller | Move the mouse |
| Select, place, connect, or press a console button | Trigger | Left click |
| Clear the current selection, remove a mounted component, or unplug a port | B on right / Y on left | Right click |

Select a component from inventory, aim at an available bay or its matching PC socket, then select again to snap it in. Installed equipment can be selected and moved to another compatible slot. Install the motherboard first. Data ports are blue and marked **D**. Power ports are amber and marked **P**. Select an installed port and one of the highlighted compatible ports to connect them. The cable button cycles four colours.

Select a mission above the status area. **Power** shows missing components and connections, then simulates boot when the selected mission's checks pass. Workshop changes and mission completions save automatically to `rack-wire.json` in Unity's `Application.persistentDataPath`. **Reset** requires a second selection.

## Build the PICO APK

1. Switch to **Android** under **File → Build Settings** and run **Rack & Wire → Configure PICO Android**. This configures the official PICO XR loader, OpenGL ES 3, API 29 minimum, and ARM64 IL2CPP.
2. Review **Project Settings → XR Plug-in Management → Project Validation** for the installed SDK and intended emulator image. Use Unity's debug signing for a local APK if accepted by that SDK and image. If a custom signing key is required, configure it locally under **Player → Publishing Settings**. Keep credentials and keystores outside Git.
3. Run **Rack & Wire → Build PICO APK**. The expected output is `Builds/Android/RackAndWire.apk`.

With Android tools configured in Unity, the same build entry point can run in batch mode from the project root:

```sh
Unity -batchmode -quit -projectPath "$PWD" -buildTarget Android \
  -executeMethod RackWire.Editor.AndroidBuild.BuildApk -logFile -
```

## Install and test in the emulator

Start the official PICO emulator image specified by the event. Use its official CLI for launching and installing when the matching release documents those commands. The PICO CLI and contest image were unavailable in the development machine, so CLI flags remain to be checked against the installed version. If the emulator exposes Android Debug Bridge, the standard installation flow is:

```sh
adb devices
adb install -r Builds/Android/RackAndWire.apk
```

Launch **Rack & Wire** from the emulator launcher and use its simulated controller.

1. On **Rack Rookie**, press **Power** with an empty rack. Install the server, switch, patch panel, PDU, and blank panel, then confirm boot progress, a completion indicator and green LEDs.
2. Switch to **Cable Chaos**. Confirm that a data-to-power pairing is rejected. Connect Server data → Switch, Patch panel → the other Switch port, and Server power → PDU. Boot, unplug a cable, and confirm power validation detects the missing link.
3. Select **First Boot**. Install the motherboard, CPU, RAM, graphics card, storage, and power supply. Boot and verify completion.
4. Close and relaunch the app. Confirm equipment, wiring, and mission completions persist. Test Sandbox and the two-step reset. Repeat the rack mission with internet disconnected.

## Headless gameplay checks

```sh
dotnet run --project Tests/WorkshopChecks.csproj
```

This .NET 8 check exercises the shared C# state and saves a JSON file using the .NET serializer. See [SUBMISSION.md](SUBMISSION.md) for actual results and outstanding Unity and emulator validation.
