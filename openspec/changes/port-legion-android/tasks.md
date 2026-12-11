# Tasks

## 1. Android toolchain and feasibility

- [x] 1.1 Inventory the Android workload, current .NET/MonoGame compatibility, referenced project target frameworks, required original/localized assets, and package size; record the selected .NET/MonoGame versions, Android API levels, and ABI. The requested .NET 8 Android stack is out of support.
- [x] 1.2 Build and install an Android host; verify it launches on an emulator and the existing desktop project still builds.

## 2. Android host foundation

- [x] 2.1 Add a distinct Android application project and solution configuration; verify the Android and desktop projects build.
- [x] 2.2 Configure a launcher activity, app identity, landscape orientation, and lifecycle entry points; verify emulator launch.
- [ ] 2.3 Connect the Android host to shared game logic and language selection; verify startup reaches the existing game entry flow for Polish and English locales. PL/EN resource loading is tested; both locales need on-device verification.

## 3. Display and touch input

- [ ] 3.1 Implement an aspect-fit landscape viewport for the 640x520 logical game image; verify on differing emulator aspect ratios that the image is neither stretched nor cropped and letterbox areas are excluded from input. One emulator aspect ratio and multiple unit-test sizes verified.
- [x] 3.2 Add and test deterministic touch-to-pointer coordinate conversion, including viewport offsets, all corners, center, and bounds.
- [ ] 3.3 Map tap to left click, long press to right click, drag to map scroll and pinch to zoom. Automated tests and emulator tap/long-press/drag pass; pinch and held-button interactions across game screens need device tests.

## 4. Resources and save data

- [x] 4.1 Package original assets and localized data in app-private storage, report missing startup resources and verify clean emulator startup without external-storage permissions.
- [ ] 4.2 Route Android save files to a persistent app-private save directory while preserving desktop save behavior; save/load serialization is tested, but UI save, restart and load still need device verification.

## 5. Android lifecycle and audio

- [ ] 5.1 Coordinate game-loop/thread and audio behavior with Android pause/resume, clearing active touch state on interruption; one emulator background/resume and automated worker tests pass. Repeated cycles and audio still require device verification.

## 6. End-to-end verification and handoff

- [ ] 6.1 Exercise the new game flow on representative phone and tablet emulator/device configurations, including menus, map, town, battle, single-finger actions, two-finger actions, save/load, and pause/resume; record results and fix any Android-only issues found.
- [ ] 6.2 Run Android build/publish and desktop build/smoke checks; Android APKs and desktop build verified, desktop launch remains unverified.
- [ ] 6.3 Document Android prerequisites, chosen SDK/ABI, build/install commands, packaged asset behavior, supported controls, and device-test procedure; documentation added, clean-checkout reproduction remains unverified.
