# NIKKE TPS Fan Game

A Unity third-person shooter (TPS) fan game inspired by **GODDESS OF VICTORY: NIKKE**. The project aims to bring Nikkes into larger combat environments with room to explore, fight enemies, and take on bosses.

The project is in early development. The repository currently contains modular gameplay foundations and test scenes; the NIKKE-specific content below is planned for future updates.

## Planned updates

- Wide maps with more space for exploration and combat.
- Boss encounters.
- Playable Nikkes based on the MMD models made by SHIFT UP.
- Continued expansion and refinement of third-person shooter gameplay.

## Current gameplay foundation

- Shared player movement, camera, animation, stats, interactions, audio, and HUD systems.
- Shooter components for aiming, firing, reloading, weapon switching, and projectiles.
- Modular weapon behavior, including hitscan, projectile, and shotgun shooting, plus single-shot, burst, and automatic firing mechanisms.
- Networking components and multiplayer test scenes.
- Platformer sample systems for movement abilities and environmental interactions.

These are the systems present in the source tree, rather than a claim that the planned game content is complete.

## Getting started

1. Install Unity Hub and **Unity 6000.4.10f1**, the editor version recorded in `ProjectSettings/ProjectVersion.txt`.
2. Clone or download this repository.
3. In Unity Hub, add the repository root as an existing project and open it with that editor version.
4. Allow Unity to import assets and restore the dependencies listed in `Packages/manifest.json`.
5. Open `Assets/Shooter/TestScenes/[BB] Shooter.unity` to inspect the shooter foundation, then enter Play mode.

Other test scenes are available in each module's `TestScenes` folder, including scenes named `MultiplayerSession`. Input bindings are defined by the project's Input System assets; inspect them in Unity when adjusting controls.

The project uses C# and the Universal Render Pipeline (URP), with packages including Cinemachine, the Input System, Animation Rigging, and Netcode for GameObjects. Package versions are recorded in the package manifest and lockfile.

## Project hierarchy

```text
nikke_tps/
|-- Assets/                         # Game assets and source code
|   |-- Core/                       # Shared gameplay systems
|   |   |-- Art/                    # Shared visual assets
|   |   |-- Audio/                  # Shared audio assets
|   |   |-- Data/                   # Shared gameplay data/configuration
|   |   |-- GameEvents/             # Event assets for gameplay communication
|   |   |-- Prefabs/                # Reusable shared GameObjects
|   |   |-- Scripts/
|   |   |   |-- Editor/            # Custom Unity inspectors and editor tools
|   |   |   `-- Runtime/           # Components, framework, events, generated code
|   |   |-- Settings/              # Module settings assets
|   |   |-- TestScenes/            # Core and multiplayer test scenes
|   |   `-- TextMesh Pro/          # TextMesh Pro resources
|   |-- Shooter/                    # Shooting and weapon systems
|   |   |-- Art/                    # Shooter visual assets
|   |   |-- Audio/                  # Shooter audio assets
|   |   |-- Data/                   # Shooter gameplay data/configuration
|   |   |-- GameEvents/             # Shooter event assets
|   |   |-- Prefabs/                # Reusable shooter GameObjects
|   |   |-- Scripts/
|   |   |   |-- Editor/            # Weapon and projectile editor tools
|   |   |   `-- Runtime/           # Aiming, weapons, projectiles, input, HUD, events
|   |   `-- TestScenes/            # Shooter and multiplayer test scenes
|   `-- Platformer/                 # Platformer sample gameplay and abilities
|       |-- Audio/
|       |-- Data/
|       |-- GameEvents/
|       |-- Prefabs/
|       |-- Scripts/               # Movement abilities and interaction effects
|       `-- TestScenes/            # Platformer and multiplayer test scenes
|-- Packages/
|   |-- manifest.json              # Unity package dependencies
|   `-- packages-lock.json         # Resolved dependency versions
|-- ProjectSettings/               # Shared Unity project and build settings
|-- Library/                       # Generated Unity cache (ignored)
|-- Logs/                          # Generated logs (ignored)
|-- Temp/                          # Temporary Unity files (ignored)
|-- UserSettings/                  # Local editor preferences (ignored)
|-- .gitignore                     # Git exclusions for generated/local files
`-- README.md                      # Project overview and setup
```

Inside the runtime code, `Components` contains behaviors attached to GameObjects, `Framework` contains supporting systems and interfaces, and `GameEvents` contains event types. `.asmdef` files define the module assemblies. Unity generates `.csproj` and solution files for IDE integration.

Keep `Assets/` (including its `.meta` files), `Packages/`, and `ProjectSettings/` in version control. Unity's `.meta` files preserve asset identities and references. The ignored cache and local settings folders are regenerated when the project opens.

## Fan project and credits

This is an unofficial fan project and is not affiliated with or endorsed by SHIFT UP or the official NIKKE team. NIKKE characters and associated original assets belong to their respective rights holders.

Planned playable character models are based on SHIFT UP's MMD models. Their inclusion remains subject to the applicable model usage terms; this repository does not grant rights to those models or other third-party assets. Add asset-specific credits and usage terms as content is introduced.
