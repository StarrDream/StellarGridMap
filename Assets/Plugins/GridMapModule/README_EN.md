# GridMap Module

A modular grid-based survival building map system for Unity. Drop into any project and use immediately.

## Installation

Copy `Assets/Plugins/GridMapModule/` into your project. Requires Unity 2022.3+ and URP 14.0+.

## Quick Start

1. Open the config tool via menu `Tools > GridMap > 配置工具`
2. Click **「一键初始化全部」** (Init All) to auto-create all configs and scene objects
3. Switch to the **「地形」(Terrain)** tab and click **「生成地形预览」(Generate Terrain Preview)**
4. Press **Play** to enter game mode

## Features

- **Terrain Generation**: Multi-octave Perlin noise, 64×64 to 8192×8192 maps
- **6 Presets**: Valley / Plains / Water World / Islands / Mountains / Continent
- **River Generation**: Auto-traced from highlands to sea
- **Starting Area**: Auto-flattened map center
- **Terrain Editing**: 5 brush modes (Raise / Lower / Flatten / Smooth / Flood)
- **Grid Overlay**: Global / Local / Off, adjustable color and thickness
- **Resource Scattering**: GPU Instancing with custom prefab support
- **Building System**: Multi-cell buildings, rotation, slope limits
- **Build Zone Rules**: Any-match / Exclude / Water-required / Adjacent-water / All-match
- **Pathfinding Cost**: Per-biome traversal cost configurable
- **Save/Load**: Runtime JSON save/load for map and building data
- **ScriptableObject Config**: All parameters via SO
- **Editor Window**: Full visual configuration tool
- **Code Generation**: Static code generation for asset paths and type IDs (no runtime reflection)

## Public API

```csharp
using GridMap.Module;

// Get module instance
var module = FindObjectOfType<GridMapRuntime>() as IGridMapModule;

// Terrain
module.GenerateTerrain(config.terrainConfig);
int biome = module.GetBiomeAt(x, y);
bool canBuild = module.CanBuildAt(x, y, allowedBiomes);

// Buildings
module.PlaceBuilding(building, pos, rotated);
module.RemoveBuilding(pos);
var allBuildings = module.GetAllBuildings();

// Save / Load
module.SaveMapData().SaveToFile();
module.SaveBuildings().SaveToFile();
module.LoadMapData(MapDataSO.LoadFromFile());
module.LoadBuildings(BuildingSaveDataSO.LoadFromFile());

// Resources
module.ScatterResources();
module.ClearResources();

// Config
var config = module.GetConfig();
module.ApplyConfig(newConfig);
```

## Architecture

```
GridMapModule/
├── Runtime/
│   ├── Config/          # Configuration ScriptableObjects
│   ├── Data/            # Save/load data SOs
│   ├── Terrain/         # Terrain generation, editing, mesh
│   ├── Building/        # Grid building placement system
│   ├── Economy/         # Resource harvesting, production
│   ├── Citizens/        # Population and housing
│   ├── Survival/        # Threat and health mechanics
│   ├── Time/            # Day/night cycle
│   ├── Camera/          # Top-down camera controller
│   ├── Selection/       # Grid box/point selection
│   ├── UI/              # IMGUI game panels
│   ├── Generation/      # 16-stage MSV world generation pipeline
│   ├── Generated/       # Auto-generated static code (do not edit)
│   ├── GridMapSceneRefs.cs   # Scene reference cache
│   ├── IGridMapModule.cs     # Public interface
│   └── GridMapRuntime.cs     # Runtime entry point
├── Editor/
│   ├── GridMapConfigWindow.cs    # Configuration window
│   ├── GridMapSetupMenu.cs       # One-click setup
│   └── GridMapCodeGenerator.cs   # Static code generator
├── Tests/               # Unit tests
├── package.json
└── README.md
```

## Code Generation

Run `Tools > GridMap > Generate Static Code` to scan all config assets and generate `Runtime/Generated/GridMapGenerated.cs` with:
- Asset path constants for all SOs
- Type ID constants (biome IDs, resource IDs, category IDs)
- Building name constants

This replaces runtime reflection — all lookups use compile-time constants.

## Design Principles

- **Zero runtime reflection** — all wiring via `[SerializeField]` or generated static code
- **No `FindObjectOfType` in runtime code** — use `GridMapSceneRefs` or serialized references
- **No hardcoded UI pixel checks** — use `EventSystem.IsPointerOverGameObject()`
- **MSV architecture** for generation pipeline — Models (pure data), Services (stateless static), Views (debug overlay)

## Dependencies

- Unity 2022.3+
- URP 14.0+ (`com.unity.render-pipelines.universal`)
