# TANK COMMANDER 3D (قائد الدبابة)

**Developer:** AL-AWNI LAB  **Engine:** Unity 2022.3 LTS (2022.3.45f1)  **Language:** C#  
**Target:** Android (ARM64, IL2CPP, landscape)  **Render pipeline:** Universal Render Pipeline (URP 14.0.11)

A mobile 3D tank combat game prototype. The first version contains one playable tank, one desert
battlefield (MISSION 01 - DESERT OUTPOST), one enemy tank type, touch controls, three camera modes,
a garage, a main menu and an offline save system.

## Validation status (read this first)

| Check | Status |
|---|---|
| File structure and `.meta` files written | Done |
| Static review of C# source (by reading) | Done, **not** compiler-verified |
| Unity Editor compilation | **NOT run** (no Unity Editor was available when this project was generated) |
| Play-testing on a device or in the Editor | **NOT done** |
| Android APK build | **NOT run.** No APK exists yet. The GitHub workflow is what builds it. |

The first GitHub Actions run (or the first time you open the project in Unity) is the first real
compilation. If it reports a compile error, fix it from the log; nothing is hidden or suppressed.

## Game features that are implemented in code

- Tank drive: forward, reverse, left/right rotation (Rigidbody, rotation frozen on X/Z, arcade velocity control).
- Independent turret yaw and cannon elevation, ballistic arcade projectiles (kinematic ray-swept shells with gravity).
- Reload timer, ammo counter, direct + splash damage with armor, destruction state (wreck, darkened, turret displaced).
- Enemy AI: Patrol, Chase, Attack, Dead. Detection (range + line of sight) evaluated 4x per second, decisions 5x per second.
- Mission 01: destroy all 5 enemy tanks, then reach the extraction marker. Victory and defeat panels.
- Touch UI (uGUI, built in code): move stick, turret stick, FIRE, CAM, zoom +/-, pause, health bar, ammo, reload bar, objective. Multitouch via per-pointer tracking. Pressed colors on all buttons. Safe-area aware, scaled from a 1600x720 reference.
- Cameras: third person, commander, gunner. Smoothed transitions, zoom, spherecast collision avoidance (third person). The camera yaw follows the turret, which the right stick rotates.
- Object pooling (projectiles and effects), particle effects built in code (muzzle flash, smoke, sparks, explosions, impact).
- Audio: all sounds are synthesized at runtime (`ProceduralAudio`): engine, tracks, cannon, reload, explosion, ambient wind, UI click. No audio files, no copyright issues. They are simple prototype sounds.
- Save system (JSON in `persistentDataPath`): mission progress, volumes, sensitivity, graphics preset, unlocked/selected tank.
- Graphics presets Low (30 FPS cap, no shadows) and Medium (60 FPS cap, soft shadows, 2x MSAA), via two URP assets created by an Editor script.
- Menu, Garage (3D preview, drag to rotate, pinch/+/- zoom, specs, selection foundation).

## Assets: what is real and what is a prototype

- **No 3D models, textures or audio files are bundled.** The tank, enemy, buildings, watchtowers, barriers, rocks and dunes
  are **Unity primitives**. They are functional placeholders, **not realistic military models**.
- The `Models`, `Textures`, `Audio`, `UI` and `Resources` folders are empty (`.gitkeep`) and ready for CC0 assets (FBX/GLB/OBJ).
- Scenes contain camera, light and a bootstrap object. The battlefield, UI and gameplay objects are created at scene start
  by `BattleSceneBuilder`, `MenuSceneBuilder`, `GarageController`. Scenes and prefabs are hand-written Unity YAML.
- Lighting is real-time (one directional light, limited soft shadows on Medium). **No lightmaps are baked.**
- LOD: the watchtowers use a `LODGroup` that culls them at long range. Static geometry is combined with `StaticBatchingUtility`.

## Project structure

```
Assets/
  Scenes/      MainMenu, TankGarage, BattleDesert
  Scripts/
    Core/      GameManager, SceneLoader, GameSettings(+TankSpec), ObjectPool, ProceduralAudio,
               BattleSceneBuilder, MenuSceneBuilder
    Tank/      TankController, TankTurretController, TankWeaponSystem, TankHealth, TankTrackAnimation, TankAudioController
    Camera/    TankCameraController, CameraModeManager
    Weapons/   ProjectileController, ExplosionController, DamageSystem
    Enemy/     EnemyTankAI, EnemyDetection, EnemyCombat
    UI/        MobileControls, VirtualJoystick(+HoldButton), HUDController, MainMenuController, GarageController, UIFactory
    Missions/  MissionManager, MissionObjective(+MissionMarker)
    Save/      SaveSystem
  Editor/      AndroidBuilder (CI build), ProjectBootstrap (URP assets), ProjectValidator
  Prefabs/     PlayerTank, EnemyTank, TankProjectile, Explosion
  Materials/   TankOlive, TrackDark, EnemySand, ProjectileGlow
  Models/ Textures/ Audio/ UI/ Resources/   (empty placeholders)
Packages/manifest.json
ProjectSettings/   ProjectSettings.asset, QualitySettings, TagManager, TimeManager, EditorBuildSettings, ProjectVersion
.github/workflows/unity-android-build.yml
```

## C# architecture

- `BattleSceneBuilder` (in `BattleDesert.unity`, with serialized prefab references) builds the world, then creates the `Systems`
  object (`GameManager`, `MissionManager`, `MobileControls`, `HUDController`), the player, the camera rig and the enemies.
- Tanks are modular: `TankController` (drive), `TankTurretController` (aim), `TankWeaponSystem` (fire/reload/ammo),
  `TankHealth` (damage/death). The same components power player and enemy tanks; `isPlayer` switches input source.
  Scripts find parts by name: `Hull`, `TrackL`, `TrackR`, `Turret/Barrel/Muzzle`, `Turret/CameraMount`.
- `ProjectileController` and `ExplosionController` are pooled by `ObjectPool`. `DamageSystem` applies team-aware damage.
- UI is created in code by `UIFactory` (legacy uGUI `Text`; the Arabic title is not shaped by this font, so in-game text is English).
- Input: Editor keyboard fallback is built in: WASD/arrows, Q/E turret, R/F elevation, Space fire, C camera, Z/X zoom, Esc pause.

## How to open the project

1. Install Unity Hub and Unity **2022.3.45f1** (or a later 2022.3 LTS) with **Android Build Support** (SDK, NDK, OpenJDK).
2. Unity Hub > Add > select this folder (the one that contains `Assets/`).
3. On first open, `ProjectBootstrap` creates `Assets/Settings/TankCommander-URP-Low|Medium.asset` and assigns them. Commit these files.
4. Run **Tank Commander > Validate Project** from the menu (checks scenes, prefabs and missing scripts).
5. Open `Assets/Scenes/MainMenu.unity` and press Play.

If the Unity version differs from 2022.3, change `ProjectSettings/ProjectVersion.txt`, the `UNITY_VERSION` in the workflow and the URP version in `Packages/manifest.json` together.

## Android configuration

Applied in `ProjectSettings.asset` and re-applied by `AndroidBuilder.ConfigurePlayer()`:
package `com.alawnilab.tankcommander3d`, IL2CPP, ARM64, min API 24, target API = highest installed by Unity (auto),
landscape (auto-rotate left/right), release build (no development flag), ASTC texture subtarget, no INTERNET permission, offline.

Release signing: with no keystore configured Unity signs with its debug keystore, which is fine for sideloading but **not for Google Play**.
For Play, add a keystore and extend `ConfigurePlayer()` (never commit keystores; they are git-ignored).

## GitHub Actions: building the APK

Upload the **contents of this folder** to the **root** of a GitHub repository (keep `.github`).
Workflow: `.github/workflows/unity-android-build.yml` (GameCI `unity-builder@v4`, Ubuntu runner, Unity 2022.3.45f1, Android build support).

Required secrets (Settings > Secrets and variables > Actions):

| Secret | Purpose |
|---|---|
| `UNITY_EMAIL` | Unity account e-mail (always required) |
| `UNITY_PASSWORD` | Unity account password (always required) |
| `UNITY_LICENSE` | Personal license: contents of the `.ulf` file, created with the GameCI activation steps (https://game.ci/docs/github/activation) |
| `UNITY_SERIAL` | Plus/Pro serial, used instead of `UNITY_LICENSE` |

Unity licensing is required; GitHub runners do not include it. The workflow fails early with a clear message if secrets are missing.

**Build:** Actions > *Unity Android Build* > *Run workflow*. It runs `AlAwniLab.Build.AndroidBuilder.Build`, which validates the project
(scenes, prefabs, missing scripts), configures Android, builds, writes `Build/logs/build-report.txt`, and exits non-zero on failure.
The workflow then checks that `Build/Android/TANK-COMMANDER-3D.apk` exists, uploads logs (`TANK-COMMANDER-BUILD-LOGS`) and the APK
artifact **`TANK-COMMANDER-ANDROID-APK`**. Compilation errors fail the job.

## Adding a mission

1. Duplicate `BattleDesert.unity`; add it to Build Settings (`EditorBuildSettings.asset`).
2. Create a new builder (copy `BattleSceneBuilder`) with new layout, spawns and marker position.
3. Generalize `MissionManager` (`MissionNumber`, objectives) and `SaveSystem.CompleteMission`; add a mission selector to `MainMenuController`.

## Adding a tank

1. Create a prefab with the hierarchy `Hull`, `TrackL`, `TrackR`, `Turret/(TurretMesh, Barrel/(MainGun, Muzzle), CameraMount)` and the components from `PlayerTank.prefab`.
2. Add a `TankSpec` entry in `GameSettings.cs` (`playable = true`) and unlock it through `SaveData.unlockedTanks`.
3. `BattleSceneBuilder` currently always spawns the single `playerTankPrefab`; extend it to choose a prefab per `TankSpec.id`.

## Performance guidelines

Target is a stable 30 FPS on mid-range Android (reference: Android 12, 6 GB RAM, 720x1504, ARM64) but **this has not been measured**.
Keep real-time shadows to one directional light, keep textures at or below 1K (ASTC), pool anything spawned in combat,
use LOD groups on new props, never use per-frame `Find` or allocation in `Update`, and load scenes one at a time (`SceneLoader` uses Single mode).

## Known limitations

- Not compiled and not play-tested by the author (see Validation status). Expect to fix small issues on first run.
- Primitive placeholder art; no real 3D models, textures or recorded audio.
- URP pipeline assets are generated by an Editor script on first open/build, so the first project load applies them.
- Shader GUID used by the `.mat` files is the standard URP Lit GUID; if materials appear pink after opening, re-assign the shader.
- Track animation is UV scrolling on primitives; hull/terrain physics is flat (dunes are visual only).
- Enemy AI uses simple steering with a forward obstacle probe, no navmesh.
- One mission, one tank, one enemy type; the second garage tank is a locked placeholder.
- No ammo resupply in Mission 01 (40 shells). No pause-menu settings. No gamepad support. No localization (Arabic text is not rendered in-game).
- No keystore; APK is debug-signed.
