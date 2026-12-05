# HORSEPOWER — Retro Horse Racing (Unity)

A pseudo-3D, 16-bit style racer in which you drive a horse that behaves like a car: its legs spin like wheels (with hubcaps), it has brake lights, a chrome exhaust that backfires on gear shifts, a 5-gear engine sound, tyre screech and a horn.

Every graphic and sound effect is generated in code. The only asset is the background music (`Assets/Resources/Music`), which loops for as long as the game runs.

## Download
Get the Windows installer (`RetroHorseRacing-vX.Y.Z-Setup.exe`) from the [Releases](https://github.com/AliKarali/Retro-Horse-Racing/releases) page.

## Opening the project
1. Install **Unity 6** (any 6000.x version, or 2022.3 LTS) through Unity Hub.
2. In Unity Hub, choose **Add → Add project from disk** and select this folder. If Hub asks which editor to use, pick any installed version.
3. On first import, `Assets/Scenes/Main.unity` is created and opened automatically. If it isn't, use the menu **HorsePower → Create Main Scene**.
4. Press **Play**. The game also starts in an empty scene because it bootstraps itself.

To build the Windows game, use the menu **HorsePower → Build Windows** (output: `Builds/Windows`). To package it, compile `Installer/HorsePower.iss` with [Inno Setup](https://jrsoftware.org/isinfo.php): `ISCC.exe Installer\HorsePower.iss` (output: `Builds/Installer`).

## Controls
| Key | Action |
|---|---|
| W / ↑ | Accelerate (hold during the countdown to rev the engine) |
| S / ↓ | Brake (the rump's brake lights come on) |
| A / D / ← / → | Steer |
| Space | Jump over obstacles |
| H | Horn |
| C | Toggle CRT scanlines |
| R | Restart the race |
| M | Mute / unmute the music (remembered) |
| Backspace | Back to the title screen |
| Esc | Exit the game |
| Enter | Start / continue |

## Rules
- The track runs through three zones: **Sunset City → Whisper Forest → Sunny Coast**. The backgrounds cross-fade between zones.
- Driving on the grass slows you down. Hitting the forest, the buildings or the sea (beyond the grass) counts as hitting a wall.
- Crashing into a wall or an obstacle (cone, barrel, crate, rock, hay bale, or a fallen log across the whole road) triggers an explosion. Your speed drops to zero, and the sooty horse floats slowly back to the middle of the road, then blinks for a moment while it can't be hit.
- Every obstacle can be jumped over.
- The race ends at the FINISH arch. Your time is recorded, and the 5 best times are saved with PlayerPrefs.

## Code layout (`Assets/Scripts/HorseRacer`)
| File | Purpose |
|---|---|
| `RaceGame.cs` | Main component: game states, driving physics, collisions, pseudo-3D road projection, HUD |
| `Track.cs` | Road segments (curves and hills), zones, scenery and obstacle placement |
| `SpriteFactory.cs` | Procedurally painted pixel-art sprites |
| `Backgrounds.cs` | Parallax skies and backgrounds for each zone |
| `HorseDrawer.cs` | The horse "car" (rear view in the race, side view on the title screen) |
| `Effects.cs` | Explosions, smoke, dust, exhaust, dizzy stars, screen shake |
| `GameAudio.cs` | Looping background music, real-time engine synthesizer and generated sound effects |
| `PixelBuffer.cs`, `PixelFont.cs` | Software renderer and 5×7 bitmap font |
| `GameInput.cs` | Keyboard input (old or new Input System) and the best-times table |

The game renders at 384×216 into a texture that is scaled up with point filtering for crisp pixels. To tune the feel, edit the constants at the top of `RaceGame.cs` (`MaxSpeed`, `Accel`, `JumpVelocity`, `Centrifugal`, …) or the layout in `Track.Build()`.
