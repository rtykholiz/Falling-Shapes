# Falling Shapes
 
A casual 3D physics puzzle game made with **Unity 6 (URP)** for **Android, iOS and Web (WebGL)**.
 
Shapes fall onto the play field. Drag shapes of the same kind together to build groups, and when a group's numbers add up to one of the level's target sums, the group disappears and you score points.
 
<!-- Add a screenshot or GIF here, e.g. ![Gameplay](Docs/gameplay.gif) -->
 
## Gameplay
 
- Each shape has a **form** (sphere, cube, rhombus), a **color** and a **number**.
- Drag a shape with your finger or mouse and release it to throw it.
- When the shape you hold touches a matching shape, the two **stick together** into a group. The matching rule is set per level: by color, by form, or by both.
- If the group's numbers add up to one of the level's **target sums**, the group disappears and the sum is added to your score.
- If the shape you hold hits a shape that does not match, you **lose points**. When your score drops to 0, you lose the level.
- Reach the level's target score to win.
- **Bomb skill:** clears every shape on the field, with no points gained or lost, and then recharges. It can be set per level.
- **Hints:** a hints screen shows the level's numbers and every way to make each target sum, e.g. `4 = 2 + 2 or 3 + 1 or 2 + 1 + 1`.
 
## Features
 
- 20 levels, each with its own shapes, colors, numbers, fall speed, rebound force, target sums and matching rule
- Physics-based joining with Rigidbody and joints
- Day / twilight / night cycle with random weather and animated clouds
- Particle effects, score popups and sound effects
- Localization: English, German, Ukrainian (Unity Localization)
- Progress saved with `PlayerPrefs`, so it also works on WebGL
- Mobile-ready UI with safe-area support
- Ads abstraction (`IAdProvider`) with AdSense and Facebook providers for web builds, plus an in-game fallback window
- Data-driven design: levels, game rules, ads and nature settings are ScriptableObjects in `Assets/Data`
 
## Tech stack
 
- Unity **6000.4.10f1** with the Universal Render Pipeline
- C#
- Input System, Localization, TextMesh Pro, ProBuilder
 
## Project structure
 
```
Assets/
├── Data/            # ScriptableObject assets: levels, game config, ads, nature
├── Scenes/          # Main scene
├── Scripts/
│   ├── Ads/         # Ad service and platform providers
│   ├── Data/        # Data classes and enums (levels, colors, shapes, weather)
│   ├── Editor/      # Editor tools ("Falling Shapes" menu)
│   ├── Effects/     # Particles, sounds, explosion, score popups
│   ├── Field/       # Play area and physics materials
│   ├── Game/        # Game session, state, save data, bomb skill, sum combinations
│   ├── Input/       # Drag & throw controller
│   ├── Nature/      # Day cycle, weather, clouds
│   ├── Shapes/      # Shape spawning, motion, collisions, registry
│   └── UI/          # Screens, HUD, settings, hints, language selection
├── Localization/    # Locales and string tables (UI.csv)
├── WebGLTemplates/  # Custom WebGL template (Facebook)
└── Plugins/WebGL/   # JS bridge for web ads
```
 
## Getting started
 
1. Install **Unity 6000.4.10f1** (or a newer Unity 6 patch) through Unity Hub, with the modules for the platforms you need (Android, iOS, WebGL).
2. Clone the repository:
   ```
   git clone https://github.com/rtykholiz/Falling-Shapes.git
   ```
3. Open the project folder in Unity Hub.
4. Open `Assets/Scenes/SampleScene.unity` and press **Play**.
 
The **Falling Shapes** menu in the editor has helper tools for rebuilding the scene, screens, HUD, nature, fonts and localization setup.
 
## Building
 
`File → Build Profiles` → select the platform → **Switch Platform** → **Build**.
 
For WebGL, choose the custom template under `Player Settings → Resolution and Presentation → WebGL Template`.
 
## License
 
<!-- Choose a license, e.g. MIT, and add a LICENSE file. Third-party assets in Assets/ (skyboxes, particle packs) keep their own licenses. -->
All rights reserved.
 
