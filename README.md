# Cellblock Escape 3D

A first-person shooter set in a prison, built in **Unity 6**. You are inmate 4471: fight through **12 levels** of guards, riot police, snipers, attack dogs and brutes, find the yellow and red keys, and break out. Every level ends with its own **boss**.

![Corridor](docs/corridor.png)

## Levels and bosses
1. Cellblock 9 - Warden Hargrove
2. Infirmary & Kitchens - The Butcher
3. The Perimeter - Captain Mercer
4. Maintenance Tunnels - The Rat King
5. Prison Pharmacy - Doctor Voss
6. Power Plant - The Electrician
7. Isolation Block - Sergeant Kane
8. Death Row - The Ghost
9. The Quarry - Mad Ox
10. Guard Barracks - Commander Rourke
11. Control Tower - The Gemini Twins
12. Director's Bunker - Director Black

Levels 1-3 are hand-built; 4-12 are procedurally generated with locked doors, keys and secrets.

![Butcher](docs/butcher.png) ![Rat King](docs/ratking.png)

## Controls
| Key | Action |
|---|---|
| W A S D / arrows | Move (Shift to run) |
| Mouse | Look |
| Space / left click | Fire |
| 1 / 2 | Pistol / shotgun |
| Tab | Map |
| Esc | Pause |
| F11 | Fullscreen |

## Difficulty

Pick EASY, NORMAL or HARD on the title screen (click, or Left/Right). Easy: enemies have 70% health, you take 60% damage, pickups help more. Hard: enemies have 140% health, you take 140% damage, pickups help less. Beat level 12 for the victory fanfare and fireworks.

## Name and full screen

Type your name on the title screen and press ENTER. The game starts full screen; press F11 (or use the button) to switch to a window.

## High scores

Your score counts kills, level bonuses and a big bonus for escaping. The top 10 runs are kept on your computer: open the table from the title screen (button or F2). Press Q on the pause screen to end a run and save its score.

## Download
**Windows installer:** grab `CellblockEscape3D-Setup.zip` from the [latest release](../../releases/latest), unzip it and run `CellblockEscape3D-Setup.exe` (adds a Start menu entry and an uninstaller). Or use the portable zip below.

Grab `CellblockEscape3D-win-x64.zip` from the [latest release](../../releases/latest), unzip and run `CellblockEscape3D.exe`.

**macOS (Intel and Apple Silicon):** grab `CellblockEscape3D-mac.zip`, unzip, then right-click **Cellblock Escape 3D** and choose **Open** (the app is unsigned, so macOS asks you to confirm the first time).

## Edit the levels in Visual Studio
Open `CellblockEscape3D.slnx`. Levels 1-3 are hand-drawn tile maps in `Assets/Scripts/World.cs` (`Level0`/`Level1`/`Level2`); levels 4-12 come from `World.Generate`, and the boss table is in `Bosses.cs`. If the C# projects are missing, open the folder in Unity once (or use the menu **Cellblock Escape > Regenerate C# project files**).

## Build from source
Open `CellblockEscape3D.slnx` in Visual Studio and press F5 on the **PlayLauncher** project: it rebuilds the game with Unity if the code changed, then starts it.

Open the folder in Unity 6000.6 (or run the editor menu **Cellblock Escape > Build Windows player**; for macOS run `PrisonBreak.BuildTools.BuildMac` with `-executeMethod`). Everything is generated in code: scenery, dogs, textures and sounds are generated; the human enemies are Microsoft Rocketbox avatars (see [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)).

### Real photo faces
Human enemies now use the Rocketbox avatars' own faces. Photos are only used if an avatar is removed from `Assets/Resources/Avatars`, which brings back the code-built character.

Put tight face crops (square, 512x512 is ideal: forehead to chin, ear to ear, face looking at the camera) as png/jpg in the `Faces` folder next to the game (`CellblockEscape3D_Data/StreamingAssets/Faces/`, or `Assets/StreamingAssets/Faces/` in the project) and they are wrapped onto the characters' heads at start-up. Names: `guard`, `riot`, `sniper`, `brute`, `boss_0` ... `boss_12` (add `guard_2.png` etc. for variety). See the README in that folder. Only use photos you have the rights to use, of people who agreed to appear.

## License
MIT - see [LICENSE](LICENSE).
