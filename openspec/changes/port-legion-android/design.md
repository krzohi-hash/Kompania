# Design

## Context

The game is launched by `AmigaNet.Legion.DesktopApp` (D:\krzohi\priv\Kompania\amiga-dotnet-legion-main\src\AmigaNet.Legion\AmigaNet.Legion.DesktopApp), a `net6.0` executable using `MonoGame.Framework.DesktopGL` 3.8.1.303. Its `LegionGame` implements `IGameEngine`, polls desktop mouse and keyboard state, and renders into a 640x520 backbuffer. The game logic calls `MouseClick` and `MouseKey` for both left- and right-button actions. `Program` resolves the original game data from a desktop filesystem path, while localized game data is copied to the output by the core project. Save files currently use the relative `archiwum` directory. There are no existing OpenSpec capability specs to extend.

## Goals / Non-Goals

**Goals:**
- Add an installable Android host while retaining the existing desktop host and game logic.
- Adapt rendering, pointer input, packaged resources, saves, and lifecycle behavior to Android.
- Establish a repeatable local Android build and device validation path.

**Non-Goals:**
- Redesign game screens or add portrait support.
- Publish to an app store or change desktop behavior.
- Rewrite game rules or convert all core file readers to stream-based APIs.

## Decisions

1. **Keep Android as a distinct host and reuse the game/core projects.** The current host is tightly coupled to DesktopGL, mouse/keyboard polling, SDL loading, and desktop file paths. A separate Android app project avoids destabilizing the desktop executable. Share existing game and data logic where target-framework compatibility allows; add only platform-specific host adapters. A multi-target conversion of the desktop executable was considered but would couple Android changes to its native desktop setup.

2. **Resolve framework and SDK compatibility with an early build/run spike.** Verify the currently installed .NET Android workload, a compatible MonoGame Android backend, and the target frameworks needed by referenced projects before selecting versions. Record the chosen minimum/target Android API and supported ABI in the project documentation based on that verification. Keep platform-specific dependencies in the Android host where feasible; do not assume the existing DesktopGL package can run on Android.

3. **Fit the existing logical game image to a landscape viewport.** Lock the Android activity to landscape and render the 640x520 game surface using aspect-fit scaling, with unused display area letterboxed. Convert touch coordinates through the same viewport transform and ignore touches in the letterbox. This preserves current pixel-based game logic; stretching or cropping was rejected because it distorts or hides existing screens.

4. **Adapt native touch state to the existing mouse contract.** Track active touch points in the Android host and expose logical pointer coordinates plus button-down and click-edge state through the existing `IGameEngine` boundary. A single-finger gesture maps to left mouse; a two-finger gesture maps to right mouse, as requested. Keep the gesture handling in the host so game logic remains platform-neutral. Validate gesture classification and press/release semantics against screens that rely on held buttons, not only menus that use click edges.

5. **Stage bundled game data into app-private storage.** Include all required original game assets and localized data in the Android package, then make them available through an app-private files directory if existing readers need filesystem paths. Keep user save files in a separate persistent app-private subdirectory. This avoids external-storage permissions and avoids a broad rewrite of file readers; verify the packaged asset inventory and installed package size before settling packaging details.

6. **Tie pause/resume to the Android host lifecycle.** On backgrounding, stop or suspend audio and gameplay updates, clear active input, and coordinate with the existing game worker thread. Resume rendering and input only after the activity is foregrounded. Avoid creating a second game loop or leaving a touch marked pressed after interruption.

## Risks / Trade-offs

- [The existing .NET 6 and MonoGame package versions may not support the selected Android toolchain] -> Make framework/workload compatibility the first gated task and select versions before creating the host project.
- [The original asset bundle may make an installable package large] -> Inventory required files and package size in the spike; defer store-specific delivery schemes because store publication is out of scope.
- [Two-finger gestures may be misclassified if click edges are emitted before the second pointer arrives] -> Test one- and two-finger interaction, pointer cancellation, and release behavior on device; define recognition timing in the Android adapter.
- [The game runs logic on a worker thread and uses blocking input loops] -> Review lifecycle synchronization early and prove pause/resume behavior in an on-device smoke test before finalizing.
- [Fixed legacy screens may be small on some device displays] -> Preserve full image and pixel aspect ratio as specified; assess representative phone and tablet sizes without changing game UI scope.

## Migration Plan

1. Validate Android toolchain, MonoGame backend, shared-project target compatibility, asset inventory, and a minimal Android launch.
2. Add the Android host and platform adapters without replacing the desktop executable.
3. Package assets, route saves to app-private storage, and implement landscape viewport, touch, audio, and lifecycle behavior.
4. Build and install a local APK; run functional and lifecycle checks on representative emulator/device configurations.
5. Keep desktop build and smoke checks green. Roll back Android-only project and adapter changes if the Android host cannot be shipped without affecting the desktop application.
