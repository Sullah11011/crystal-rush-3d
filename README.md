# Crystal Rush 3D

A third-person 3D collect-a-thon made in **Unity 6 (URP, C#)**. Explore a floating island, climb the spiral tower, ride launch pads to sky platforms and collect every crystal before the 3-minute timer runs out, while dodging drones and spinning bars. The island, character, hazards, HUD and sounds are all built from code at runtime.

**[Play it in your browser on Hugging Face](https://huggingface.co/spaces/Saadullah11011/crystal-rush-3d)**

**[Download the Android app (APK)](https://github.com/Sullah11011/crystal-rush-3d/raw/main/android/CrystalRush3D.apk)**: on-screen touch controls, works offline, Android 7 and newer.

![Crystal Rush 3D screenshot](docs/screenshot.png)

## How to play

Collect every crystal before time runs out. Gold crystals are worth more and add 10 seconds. Red drones and spinning bars cost a life, and so does falling into the sea. You have 3 lives and 3 minutes.

| Action | Keys |
|---|---|
| Move | W A S D / arrow keys |
| Look | Mouse (Q / E also turn the camera) |
| Jump / double jump | Space (hold for a higher jump) |
| Sprint | Left Shift |
| Zoom | Mouse wheel |
| Pause | Esc |
| Restart (end screen / pause) | R or Enter |

Tip: yellow pads launch you up to the floating sky platforms, each with a gold crystal.

## Android app

[`android/CrystalRush3D.apk`](android/CrystalRush3D.apk) is a signed Android build of this game with on-screen touch controls. It runs the same HTML5 port as the browser version, full screen and offline.

To install it, download the APK on your phone and tap it. The first time, Android asks you to allow installs from that app (for example Chrome or Files).

## Code (`Assets/CrystalRush/Scripts`)

| Script | What it does |
|---|---|
| `CrystalRushGame.cs` | Starts itself, builds the level and HUD, runs the game loop |
| `CRPlayer.cs` | Character controller: sprint, coyote time, jump buffer, double jump, knockback |
| `CROrbitCamera.cs` | Mouse-orbit camera with collision, zoom and a title fly-around |
| `CRCrystal.cs`, `CRDrone.cs`, `CRSpinner.cs`, `CRPad.cs` | World objects |
| `CRArt.cs` | Materials (URP Lit or Standard) and a primitive builder |
| `CRSfx.cs`, `CRFx.cs` | Procedural sound effects and shard bursts |
| `CRInput.cs` | Works with the old Input Manager, the new Input System, or both |

## Open the project

1. Install **Unity 6000.6** (Unity 6).
2. In Unity Hub choose **Add > Add project from disk** and select this folder.
3. Open `Assets/Scenes/SampleScene.unity` and press **Play**. The game starts itself.

Tune the level in `CrystalRushGame.BuildWorld()` and the movement feel in the `CRPlayer` fields.

## Build for the web

Menu **Build > WebGL (browser build)**, or:

```
Unity.exe -batchmode -quit -projectPath . -executeMethod WebGLBuildTool.Build -logFile build.log
```

## Web version

`web/index.html` is a faithful HTML5 port of this game (same level, rules and controls), so it runs instantly in any browser and powers the [Hugging Face Space](https://huggingface.co/spaces/Saadullah11011/crystal-rush-3d). Open the file locally to play offline.

## Author

Made by **Saad Ullah**: AI engineer, trainer and game developer.
[GitHub](https://github.com/Sullah11011) · [Hugging Face](https://huggingface.co/Saadullah11011) · [LinkedIn](https://www.linkedin.com/in/saadullah-/)

Licensed under the MIT License.
