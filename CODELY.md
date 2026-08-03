# CODELY.md — GridMap Unity Project

## Project Overview

**GridMap** is an early-stage 2D Unity project set up with the Universal Render Pipeline (URP) and the full Unity 2D feature set. The project currently contains only the default template scene and URP settings — no custom scripts, prefabs, or gameplay logic have been added yet. The project name suggests an intended focus on grid-based map or tilemap gameplay.

| Property | Value |
|---|---|
| **Unity Version** | 2022.3.62f3c1 (Tuanjie/Unity China variant) |
| **Render Pipeline** | URP 14.0.12 (2D Renderer) |
| **Project Type** | 2D Game |
| **Color Space** | Linear |
| **Default Resolution** | 1920×1080 |
| **Company Name** | DefaultCompany |
| **Product Name** | GridMap |

## Key Scenes & Entry Point

| Scene | Path | In Build |
|---|---|---|
| SampleScene | `Assets/Scenes/SampleScene.unity` | ✅ (index 0, enabled) |

**Scene Hierarchy** (`SampleScene.unity`):
- `Main Camera` — Standard 2D camera at (0, 0, -10)
- `Global Light 2D` — URP 2D global light at origin

A URP 2D scene template also exists at `Assets/Settings/Scenes/URP2DSceneTemplate.unity` and `Assets/Settings/Lit2DSceneTemplate.scenetemplate` for creating new lit 2D scenes.

## Core Assets

### URP Settings (`Assets/Settings/`)
- `UniversalRP.asset` — Universal Render Pipeline asset (URP global settings)
- `Renderer2D.asset` — 2D Renderer data (enables 2D lighting, sprite layers)
- `UniversalRenderPipelineGlobalSettings.asset` — URP global settings (root-level)

> **No custom prefabs, ScriptableObjects, materials, or shaders exist yet.**

## Building & Running

### Editor
1. Open the project in Unity 2022.3.62f3c1 (or compatible Tuanjie Editor).
2. The active scene `Assets/Scenes/SampleScene.unity` loads automatically.
3. Press **Play** ▶ in the Editor toolbar to enter Play Mode.

### Unity CLI (Batchmode)
No custom build script exists yet. Use standard Unity CLI:
```bash
Unity -batchmode -quit -projectPath . -buildTarget Windows -logFile build.log
```

### Codely CLI Tools
With Unity Editor running and the Codely Bridge connected:
- **Play/Stop**: `unity_editor` with action `play` / `stop`
- **Compile & Validate**: `unity_workflow` with action `compile_and_validate`
- **Scene Save**: `unity_scene` with action `ensure_scene_saved`
- **Screenshot**: `unity_screenshot` with action `capture_game_view` or `capture_scene_view`

### Testing
- **Unity Test Framework** (v1.1.33) is installed.
- No test assemblies or test scripts exist yet.
- To run tests via CLI:
  ```bash
  Unity -batchmode -quit -projectPath . -runTests -testPlatform editmode -testResults TestResults.xml -logFile
  ```

## Development Conventions

### Folder Structure
```
Assets/
├── Scenes/              # Scene files (.unity)
│   └── SampleScene.unity
├── Settings/            # URP & renderer settings
│   ├── Renderer2D.asset
│   ├── UniversalRP.asset
│   ├── Lit2DSceneTemplate.scenetemplate
│   └── Scenes/
│       └── URP2DSceneTemplate.unity
└── UniversalRenderPipelineGlobalSettings.asset
```

> **Note**: No `Scripts/`, `Prefabs/`, `Materials/`, `Shaders/`, `Audio/`, or `UI/` folders exist yet. These should be created as the project grows.

### Naming Conventions
- **Scenes**: `PascalCase.unity` (e.g., `SampleScene.unity`)
- **Assets**: `PascalCase` (e.g., `Renderer2D.asset`, `UniversalRP.asset`)
- **Scripts** (when added): Follow Unity convention — `PascalCase` for class names and file names (e.g., `GameManager.cs`)

### Assembly Definitions
No `.asmdef` files exist yet. When the codebase grows, consider creating assembly definitions to separate runtime, editor, and gameplay modules.

### Render Pipeline
- **Pipeline**: URP 14.0.12 with 2D Renderer
- **Lighting**: 2D lighting system (Light2D components)
- **Shaders**: Use URP-compatible shaders (e.g., `Universal Render Pipeline/2D/Sprite-Lit-Default`)

## Package & Dependency List

### Unity Registry Packages
| Package | Version | Purpose |
|---|---|---|
| `com.unity.feature.2d` | 2.0.1 | 2D feature set (Animation, IK, Tilemap, Sprite Shape, Pixel Perfect, PSD Importer, Aseprite) |
| `com.unity.render-pipelines.universal` | 14.0.12 | Universal Render Pipeline (URP) |
| `com.unity.textmeshpro` | 3.0.7 | Text rendering (TMP) |
| `com.unity.timeline` | 1.7.7 | Timeline sequencer |
| `com.unity.visualscripting` | 1.9.4 | Visual scripting (Bolt) |
| `com.unity.test-framework` | 1.1.33 | Unity Test Framework |
| `com.unity.ugui` | 1.0.0 | UI (uGUI) system |
| `com.unity.collab-proxy` | 2.7.1 | Version control (Plastic SCM) |
| `com.unity.toolchain.win-x86_64-linux-x86_64` | 2.0.11 | Linux cross-compilation toolchain |
| `com.unity.ide.rider` | 3.0.36 | JetBrains Rider IDE integration |
| `com.unity.ide.visualstudio` | 2.0.22 | Visual Studio IDE integration |

### Third-Party / Custom Packages
| Package | Version | Purpose |
|---|---|---|
| `cn.tuanjie.codely.bridge` | 1.0.66 | Codely CLI ↔ Unity Editor bridge |

### Built-in Modules
Standard Unity modules enabled: `ai`, `animation`, `audio`, `physics`, `physics2d`, `tilemap`, `particlesystem`, `ui`, `uielements`, `video`, `vr`, `xr`, and others.

## Version-Control Tips

- **No `.gitignore` exists yet** — create one before initial commit.
- **Ignore**: `Library/`, `Temp/`, `obj/`, `Build/`, `Logs/`, `UserSettings/`, `*.csproj`, `*.sln`
- **Track**: `Assets/`, `ProjectSettings/`, `Packages/manifest.json`, `Packages/packages-lock.json`, `.codelyignore`, `.com-unity-codely.json`
- Always commit `.meta` files alongside their assets.

Recommended `.gitignore` for Unity:
```gitignore
/[Ll]ibrary/
/[Tt]emp/
/[Oo]bj/
/[Bb]uild/
/[Bb]uilds/
/[Ll]ogs/
/[Uu]ser[Ss]ettings/
*.csproj
*.sln
*.suo
*.user
*.pidb
*.booproj
*.svd
*.mdb
*.opendb
*.VC.db
*.apk
*.aab
*.unitypackage
crashlytics-build.properties
sysinfo.txt
```

## TODO / Open Questions

- [ ] **No build targets configured** — no platform-specific build settings (Windows, Android, iOS, WebGL, etc.) have been set in `ProjectSettings.asset`.
- [ ] **No custom scripts** — the project has zero `.cs` files; gameplay logic needs to be created.
- [ ] **No `.gitignore`** — should be added before version control initialization.
- [ ] **No `README.md`** — project documentation should be created.
- [ ] **No build script** — no `BuildScript.cs` or automated build pipeline exists.
- [ ] **No test assemblies** — no edit-mode or play-mode test folders/scripts exist.
- [ ] **Project purpose** — "GridMap" suggests a grid/tilemap-based game, but the exact genre and gameplay design are undocumented.
- [ ] **Target platforms** — no platforms have been explicitly configured; the Linux cross-compilation toolchain package suggests potential Linux server builds.

## Codely Structured Memories

### User

### Feedback
- [2026-08-03 10:35:17] User requirement: Zero reflection allowed at runtime. Editor-time code generation is the preferred pattern — EditorWindow tools generate static C# code (e.g., GridMapGenerated.cs) that runtime code references directly. Asset paths, type IDs, biome IDs, building names etc. should all be code-generated constants, not runtime reflection lookups. **Why:** User wants type safety, IDE navigability, and zero silent failures from field renames. **How to apply:** All new runtime code must avoid System.Reflection; use [SerializeField] + SerializedObject in editor, or generated static classes.

### Project
- [2026-08-03 10:35:11] Project: GridMap has evolved from a blank 2D template into a full 3D grid-based survival building module. The core plugin lives at Assets/Plugins/GridMapModule/ with 68+ C# files across Runtime/ and Editor/ assemblies (GridMapModule.Runtime.asmdef + GridMapModule.Editor.asmdef). Features: 16-stage MSV world generation pipeline, terrain editing, grid building, resource harvesting, economy, citizens, survival system, day/night cycle. Config assets live at Assets/GridMapConfig/. The project still uses URP 14.0.12 but is now 3D (not 2D).
- [2026-08-03 14:30:59] Project: GridMapModule refactoring COMPLETED (2026-08-03). All reflection, FindObjectOfType (runtime), hardcoded UI pixel checks, and hardcoded integer ID checks eliminated. New files: GridMapSceneRefs.cs, GridMapCodeGenerator.cs (editor code gen), Generated/GridMapGenerated.cs, README_EN.md, Tests/ (3 test files + asmdef). Key changes: GameManager.EnsureWiring() deleted; all wiring via SerializedObject; type ID lookups replaced with registry GetByName/GetName; BuildingDataSO gained categoryName field; ProductionRecipeSO gained inputTypeNames/outputTypeNames. Compiles 0 error 0 warning. Code generator produces asset paths + BiomeIds/ResourceIds/CategoryIds/BuildingNames constants from SO configs.


### Reference

