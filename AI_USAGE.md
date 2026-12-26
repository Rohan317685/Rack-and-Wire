# AI usage

OpenAI Codex implemented Rack & Wire from the supplied concept, gameplay rules, visual direction, and platform constraints. It authored the Unity project, procedural workshop layout, C# interactions and state model, Android build utility, test harness, and documentation. It inspected the official PICO SDK source and package metadata before selecting the loader and configuring the XR rig. After locating the current PICO Unity XR SDK, it switched the project from the earlier PICO OpenXR package.

Codex ran six standalone C# gameplay checks and performed a runtime API compatibility compile against Unity 2021.3 reference assemblies. The cloud machine had no Unity Editor or official PICO emulator. It generated no Unity build log, APK, emulator footage, or compatibility result.

The game contains no runtime AI service or model. Workshop geometry and short feedback sound effects are created locally by the C# code. The PICO XR SDK is a pinned external development dependency from PICO's official repository.
