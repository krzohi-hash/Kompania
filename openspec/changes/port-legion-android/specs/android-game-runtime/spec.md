# Spec Delta

## Purpose

The Android runtime makes the existing Legion game playable on Android devices while preserving its desktop game behavior and providing touch controls, reliable resources, saves, and lifecycle handling.

## ADDED Requirements

### Requirement: Android build launches with required game resources
The Android application SHALL start the game using the required game data and localized resources without requiring users to provide desktop filesystem paths or permissions to browse external storage.

#### Scenario: First launch on a supported device
- **WHEN** a user launches an installed Android build with its packaged game resources
- **THEN** the game starts and presents the existing game in its configured language

#### Scenario: Required game resource is unavailable
- **WHEN** the game cannot load a required resource at startup
- **THEN** the application reports a startup failure instead of presenting a playable but incomplete game

### Requirement: Android display preserves the game image in landscape
The Android application SHALL lock play to landscape orientation and initially scale the game image to fit the available display while preserving its aspect ratio and keeping touch coordinates aligned with the rendered game area. Pinch zoom MAY magnify and crop the view.

#### Scenario: Device display has a different aspect ratio
- **WHEN** the game is displayed on a landscape device whose aspect ratio differs from the game image
- **THEN** the full game image remains visible without distortion or cropping, and any unused display area does not receive game input

### Requirement: Touch gestures provide the game's mouse controls
The Android application SHALL translate a single-finger tap into a left click, a long press into a right click and held right-button state, and a one-finger drag into held right-button map scrolling. A two-finger pinch SHALL zoom the view without emitting a mouse click.

#### Scenario: Single-finger tap
- **WHEN** the user taps a point inside the displayed game image with one finger
- **THEN** the game receives one left mouse click at the corresponding game coordinate

#### Scenario: Long press
- **WHEN** the user holds one finger inside the game image for 500 ms without dragging
- **THEN** the game receives one right click followed by a held right button until release

#### Scenario: Touch is held or moved
- **WHEN** the user drags one finger across the displayed game image
- **THEN** the game receives a held right button and updated pointer coordinates until the gesture ends

#### Scenario: Pinch zoom
- **WHEN** the user pinches with two fingers
- **THEN** the view zooms between 1x and 3x without generating a mouse click

### Requirement: Android saves persist in app storage
The Android application SHALL store game saves in a writable location owned by the application and retain them across application restarts and device reboots.

#### Scenario: Save and restart
- **WHEN** a user saves progress, closes the application, and launches it again
- **THEN** the saved progress remains available to the game

### Requirement: Android lifecycle does not leave input or audio active in the background
The Android application SHALL safely suspend foreground gameplay and audio when backgrounded and restore a usable game state when resumed.

#### Scenario: Background and resume
- **WHEN** the user backgrounds the application and later resumes it
- **THEN** gameplay and audio do not continue uncontrolled in the background, no stale touch remains pressed, and the game can be played again
