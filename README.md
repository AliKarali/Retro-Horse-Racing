# HORSEPOWER — Retro Horse Racing (Unity)

A pseudo-3D, 16-bit style racer in which you drive a horse that behaves like a car: its legs spin like wheels (with hubcaps), it has brake lights, a chrome exhaust that backfires on gear shifts, a 5-gear engine sound, tyre screech and a horn.

Every graphic and sound effect is generated in code. The only asset is the background music (`Assets/Resources/Music`), which loops for as long as the game runs.

## Download
Get `RetroHorseRacing-vX.Y.Z-Windows.rar` from the [Releases](https://github.com/AliKarali/Retro-Horse-Racing/releases) page, extract it anywhere (WinRAR, 7-Zip or Windows 11) and run `Retro Horse Racing.exe`. There is nothing to install.

## Opening the project
1. Install **Unity 6** (any 6000.x version, or 2022.3 LTS) through Unity Hub.
2. In Unity Hub, choose **Add → Add project from disk** and select this folder. If Hub asks which editor to use, pick any installed version.
3. On first import, `Assets/Scenes/Main.unity` is created and opened automatically. If it isn't, use the menu **HorsePower → Create Main Scene**.
4. Press **Play**. The game also starts in an empty scene because it bootstraps itself.

To build the Windows game, use the menu **HorsePower → Build Windows** (output: `Builds/Windows`). For a release, copy that folder, rename it to `Retro Horse Racing` and pack it into a RAR, leaving out any `*_DoNotShip` or `*_BackUpThisFolder` folders.

## Controls
The menus work with the mouse or the keyboard.

| Key | Action |
|---|---|
| W / ↑ | Accelerate (hold during the countdown to rev the engine) |
| S / ↓ | Brake (the rump's brake lights come on) |
| A / D / ← / → | Steer (and move through menus) |
| Space | Jump, or the horse's special move (see Horses) |
| H | Horn |
| C | Toggle CRT scanlines |
| R | Restart the race |
| M | Mute / unmute the music (remembered) |
| Esc | Pause: resume (3-second countdown), settings or main menu |
| Backspace | Back to the previous menu / title screen |
| Enter | Start / confirm |

To quit, choose **QUIT** on the main menu. **SETTINGS** (main menu or pause menu) has music and sound volume sliders and the CRT toggle.

## Modes
- **Arcade:** the original race through Sunset City, Whisper Forest and Sunny Beach. Your 5 best times are saved.
- **Timegate:** go as far as you can before the clock runs out. Every checkpoint you pass adds time; the track runs through all 10 regions and gets busier as you go. Your best distance is saved.
- **Career:** 10 races, one per region, each against that region's rival. It starts with the three arcade regions; after those the rivals get faster. Every race is longer and has more obstacles than the one before. The rival's position also shows on the progress bar at the top. First to the finish wins, and winning unlocks the rival's horse. Early rivals make lots of mistakes; later ones are more careful. A rival you have passed ignores obstacles and catches up at an average pace.

| Race | Region | Rival |
|---|---|---|
| 1 | Sunset City | Blue Horse |
| 2 | Whisper Forest | Mustang |
| 3 | Sunny Beach | Sea Horse |
| 4 | Kingdom | Armored Horse |
| 5 | Dead Forest | Zombie Horse |
| 6 | Desert | No Honor Among Horses |
| 7 | Space | Alien Horse |
| 8 | Facility | Toxic Horse |
| 9 | Neon City | Nitro Horse |
| 10 | Mountains | CV 9040 BILL |

In the final race the CV 9040 never stops firing. Its rockets only fly forwards: they home in on you when you are ahead of it, and clear its road when you are behind. When a rocket or bullet is coming, a warning flashes, a beep speeds up and an arrow marks its lane (red: it will hit you, yellow: it will miss). Change lanes or jump over it.

Neon City has bridges with gaps: hit the ramp fast enough to fly across, or fall and respawn on the far side.

## Horses
Pick your horse under **HORSES** on the main menu. All but the first are unlocked by winning the career race shown.

| Horse | Unlocked by | Top speed | Special |
|---|---|---|---|
| Standard Horse | – | 240 | Jumps |
| Blue Horse | Race 1 | 240 | None. Why are you blue? |
| Mustang | Race 2 | 200 | Can't jump. Space starts a screaming charge that smashes obstacles: 3 charges back to back, then an 8 s rest |
| Sea Horse | Race 3 | 240 | None |
| Armored Horse | Race 4 | 180 | Survives 3 obstacles; walls still destroy it instantly |
| Zombie Horse | Race 5 | 200 | Recovers from crashes faster |
| No Honor Among Horses | Race 6 | 240 | Fires a bullet forward every 8 seconds |
| Alien Horse | Race 7 | 240 / 120 as saucer | Space turns it into a saucer that hovers over obstacles; walls still hurt |
| Toxic Horse | Race 8 | 280 | Once past 180 km/h, dropping below 180 blows it up |
| Nitro Horse | Race 9 | 240 / 300 boosting | Space boosts and smashes obstacles; needs 30% fuel to start (fuel gauge on screen) |
| CV 9040 BILL | Race 10 | 200 | Never explodes, grinds along walls; Space fires a missile that clears obstacles |

CV 9040 BILL is a Swedish infantry fighting vehicle and a nod to the menu music, which plays in its demonstration video; the version in the game is a remix by Tachy Bunker.

## Rules
- Driving on the grass slows you down. Hitting the scenery beyond it counts as hitting a wall.
- Crashing into a wall or an obstacle triggers an explosion. Your speed drops to zero and the horse floats back to the road, then blinks for a moment while it can't be hit.
- Horses can crash into each other. Two horses left inside each other pulse and can't collide again until they separate.
- Progress (unlocked horses, selected horse, records, volumes) is saved with PlayerPrefs.

## Code layout (`Assets/Scripts/HorseRacer`)
| File | Purpose |
|---|---|
| `RaceGame.cs` | Main component: game states, pause, pseudo-3D road projection and rendering |
| `RaceGame.Racers.cs` | Driving physics for the player and AI rival, horse abilities, collisions, missiles and bullets, AI |
| `RaceGame.Ui.cs` | Menus (mouse and keyboard), HUD, settings, pause and results screens |
| `HorseCatalog.cs` | The 11 horses, the 10 regions and saved progress |
| `Track.cs` | Arcade, career and timegate tracks: curves, hills, bridges, checkpoints, scenery and obstacles |
| `SpriteFactory.cs` | Procedurally painted pixel-art sprites |
| `Backgrounds.cs` | Parallax skies and backgrounds for each of the 10 regions |
| `HorseDrawer.cs` | Every horse, from the rear (in the race) and the side (menus) |
| `Effects.cs` | Explosions, smoke, dust, exhaust, dizzy stars, screen shake |
| `GameAudio.cs` | Looping background music, real-time engine synthesizer and generated sound effects |
| `PixelBuffer.cs`, `PixelFont.cs` | Software renderer and 5×7 bitmap font |
| `GameInput.cs` | Keyboard input (old or new Input System) and the best-times table |

The game renders at 384×216 into a texture that is scaled up with point filtering for crisp pixels. To tune the feel, edit the constants at the top of `RaceGame.cs` (`MaxSpeed`, `Accel`, `JumpVelocity`, `Centrifugal`, …) or the track builders in `Track.cs`.
