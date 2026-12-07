# Bunker 17

Bunker 17 is a seven-day, single-player shelter-management game built with Unity 6.6.

## Repository layout

- `Sources/` — complete editable Unity project
- `Builds/Windows/Bunker17-Windows-x64.zip` — ready-to-play Windows x86-64 build

## Game Design Document

[Download the Game Design Document (PDF)](docs/Bunker17.pdf)

## Open the project

1. Install Unity `6000.6.12f1` through Unity Hub.
2. In Unity Hub, select **Add project from disk**.
3. Select the repository's `Sources` folder.
4. Open `Assets/Scenes/BunkerGame.unity` and press Play.

Unity recreates the ignored `Library`, `Temp`, and IDE project files when the project is opened. Install the Windows Build Support (Mono) module to create new Windows builds.

## Play the Windows build

1. Download `Builds/Windows/Bunker17-Windows-x64.zip`.
2. Extract the complete archive.
3. Run `Bunker 17.exe` and keep all extracted files together.

## Controls

- Mouse — select actions and buttons
- `Esc` — pause or resume
- `M` — mute or unmute audio

## Gameplay

- Seven-day run with persistent food, energy, medicine, survivor, generator, illness, and radio state
- Twelve authored incident definitions with three resource-dependent decisions each
- Shuffled middle-day incidents plus scripted opening, conditional, and final events
- Full evacuation, partial evacuation, and failed-rescue endings

## Art and audio

The pixel-art rooms, equipment states, HUD elements, and audio were created specifically for this university project. The repository contains only assets used by the current game or required to edit and rebuild it. Font license files are included beside the bundled fonts.
