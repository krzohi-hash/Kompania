# Proposal

## Why

Legion is currently launched through a .NET 6 MonoGame DesktopGL application that expects desktop mouse/keyboard input and file paths. An Android host would make the playable game available on phones and tablets while preserving the existing desktop application.

## What Changes

- Add an Android application host using a .NET and MonoGame combination verified to build and run on Android.
- Support landscape-only play, preserve the game's aspect ratio, and translate screen touches into the game's existing mouse-click interaction.
- Package or otherwise make the required game data and localized resources available to the Android application.
- Store save data in an app-writable persistent location and handle Android pause/resume without leaving input or audio in an invalid state.
- Document and verify Android build, installation, and device-test steps.

The initial deliverable is an installable Android build for local testing. Store publication, redesigned touch UI, portrait mode, and changes to desktop behavior are out of scope.

## Capabilities

### New Capabilities
- `android-game-runtime`: Launch and play Legion on Android with landscape rendering, touch-as-click interaction, packaged game resources, persistent saves, and lifecycle handling.

### Modified Capabilities

None.

## Impact

The desktop host project and MonoGame dependency setup, a new Android host/build target, shared game input and asset/save path integration, Android-specific packaging and lifecycle behavior, and build/device-test documentation. Existing game logic and the desktop launch flow should remain compatible.
