# Tasks

## 1. Android toolchain and feasibility

- [ ] 1.1 Inventory the Android workload, current .NET/MonoGame compatibility, referenced project target frameworks, required original/localized assets, and package size; record the selected .NET/MonoGame versions, Android API levels, and ABI based on supported tooling.
- [ ] 1.2 Build and install a minimal Android host using the selected stack; verify it launches on an emulator without changing or breaking the existing desktop build.

## 2. Android host foundation

- [ ] 2.1 Add a distinct Android application project and solution configuration with only the required Android-specific dependencies; verify the Android project and existing desktop solution both build.
- [ ] 2.2 Configure an Android launcher activity, app identity, landscape orientation, and lifecycle entry points; install the app and verify it launches into the game host.
- [ ] 2.3 Connect the Android host to shared game logic and language selection; verify startup reaches the existing game entry flow for Polish and English builds.

## 3. Display and touch input

- [ ] 3.1 Implement an aspect-fit landscape viewport for the 640x520 logical game image; verify on differing emulator aspect ratios that the image is neither stretched nor cropped and letterbox areas are excluded from input.
- [ ] 3.2 Add and test deterministic touch-to-pointer coordinate conversion, including viewport offsets and bounds; verify coordinates at all four game-image corners and the center.
- [ ] 3.3 Map a single-finger gesture to a left click and a two-finger gesture to a right click, preserving pressed, released, held, and moved states; verify both click-edge behavior and held-button game interactions with automated tests and on-device taps.

## 4. Resources and save data

- [ ] 4.1 Package the required original assets and localized data, expose them through an app-private filesystem path for existing readers, and handle missing required data explicitly; install a clean build and verify startup works without external-storage permissions.
- [ ] 4.2 Route Android save files to a persistent app-private save directory while preserving desktop save behavior; verify save, application restart, and load retain the saved progress.

## 5. Android lifecycle and audio

- [ ] 5.1 Coordinate game-loop/thread and audio behavior with Android pause/resume, clearing active touch state on interruption; verify repeated background/resume cycles do not leave audio, gameplay, or mouse buttons stuck.

## 6. End-to-end verification and handoff

- [ ] 6.1 Exercise the new game flow on representative phone and tablet emulator/device configurations, including menus, map, town, battle, single-finger actions, two-finger actions, save/load, and pause/resume; record results and fix any Android-only issues found.
- [ ] 6.2 Run the Android package build and existing desktop build/smoke checks together; verify the local-installable Android artifact is produced and desktop launch behavior remains unchanged.
- [ ] 6.3 Document Android prerequisites, chosen SDK/ABI, build/install commands, packaged asset behavior, supported controls, and device-test procedure; verify the documented steps work from a clean checkout.
