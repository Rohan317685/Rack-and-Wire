# Rack & Wire

**Build it. Wire it. Boot it.**

Rack & Wire is a spatial hardware workshop. Pick components from a bench, snap them into a rack or PC case, and build colour-coded connections. A simulated power-on checks your build and shows what is missing, then lights up a working assembly. All equipment and wiring rules are fictional.

## Features

- Five rack units with bay snapping, relocation, and removal.
- Six PC components with dedicated sockets and a motherboard prerequisite.
- Typed power and data ports, four cable colours, compatible-port highlighting, and cable removal.
- Simulated boot progress, readable validation feedback, status LEDs, and short feedback sounds.
- Rack Rookie, Cable Chaos, First Boot, and Sandbox.
- Local JSON autosave, mission completion tracking, and confirmed reset.

## Testing results

| Check | Result |
| --- | --- |
| Standalone C# gameplay checks | Six passed. Covered rack placement, cable rules and removal, PC placement, mission outcomes, JSON file round trip, and invalid save data. |
| Runtime C# API compatibility | Compiled against Unity 2021.3 reference assemblies with the legacy desktop input branch. |
| Unity 2022.3 project import, Editor Play Mode, and Android player build | Unrun. The cloud machine lacked the Unity Editor and Android build modules. |
| Official PICO emulator, controller input, Unity JSON after restart, and offline play | Unrun. The official emulator and its CLI were unavailable in this environment. |

## Demo outline · 2:35

| Time | Show |
| --- | --- |
| 0:00–0:15 | Enter the workshop and show the rack, PC station, inventory, and console. |
| 0:15–0:55 | Select and snap the five units. Show one invalid drop, move a unit, and boot Rack Rookie. |
| 0:55–1:35 | Select Cable Chaos. Try a mismatched port, wire the three valid links, and boot. |
| 1:35–2:05 | Assemble the PC and complete First Boot. |
| 2:05–2:35 | Relaunch to show the restored workshop, then show Sandbox and the project title. |

## Submission checklist

The official [event page](https://pico-space-program.devpost.com/) and [rules](https://pico-space-program.devpost.com/rules) returned HTTP 403 from the cloud network. This checklist tracks the requested deliverables. The event's current requirements still need to be checked on Devpost.

- [x] Unity/C# source, single workshop scene, and official PICO SDK dependency.
- [x] Setup, build, installation, and test instructions.
- [x] Project description, actual AI usage, and demo outline under three minutes.
- [ ] Confirm the official event's deadline, eligibility, target PICO OS and runtime mode, emulator image, required build format, video limit, repository visibility, and submission fields.
- [ ] Import in Unity, run SDK project validation, and build and sign the APK.
- [ ] Install and validate on the official emulator. Record actual launch, controller interaction, mission completion, persistence, and offline results.
- [ ] Record and upload the demo, attach the required artifacts and links, complete disclosures, and submit on Devpost.
