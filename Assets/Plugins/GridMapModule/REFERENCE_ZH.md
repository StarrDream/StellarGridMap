# GridMapModule 完整参考文档（全脚本 / 全字段 / 全方法 / 用法 / 修改指南）

> 本文档逐脚本覆盖 `Assets/Plugins/GridMapModule/` 下所有 C# 代码，包括：命名空间、类继承、每个字段的默认值与含义、每个方法的签名与用途、类之间的关联关系、以及"怎么用 / 怎么改"的开发指南。
>
> 配套阅读：`README.md`（快速上手）、`README_EN.md`（English）、`Assets/Survival_Building_Management_World_Generation_Pipeline.md.md`（管线设计文档）。

---

## 目录

1. [总体架构与命名空间](#1-总体架构与命名空间)
2. [公共入口层（模块门面）](#2-公共入口层模块门面)
3. [配置层（Config / ScriptableObject）](#3-配置层)
4. [地形系统（Terrain）](#4-地形系统)
5. [世界生成管线（Generation）](#5-世界生成管线)
6. [建筑系统（Building）](#6-建筑系统)
7. [经济系统（Economy）](#7-经济系统)
8. [居民与生存（Citizens / Survival）](#8-居民与生存)
9. [时间系统（Time）](#9-时间系统)
10. [相机系统（Camera）](#10-相机系统)
11. [选择与 UI（Selection / UI）](#11-选择与-ui)
12. [数据与存档（Data）](#12-数据与存档)
13. [编辑器工具（Editor）](#13-编辑器工具)
14. [测试（Tests）](#14-测试)
15. [系统关联图与数据流](#15-系统关联图与数据流)
16. [扩展与自定义开发指南](#16-扩展与自定义开发指南)

---

## 1. 总体架构与命名空间

### 1.1 程序集结构

| 程序集 (asmdef) | 路径 | 平台 | 引用 |
|---|---|---|---|
| `GridMapModule.Runtime` | `Runtime/GridMapModule.Runtime.asmdef` | 全平台 | 无外部引用（纯净） |
| `GridMapModule.Editor` | `Editor/GridMapModule.Editor.asmdef` | 仅 Editor | 引用 Runtime |
| `GridMapModule.Tests` | `Tests/GridMapModule.Tests.asmdef` | 仅 Editor | 引用 Runtime |

> `autoReferenced = true`，任何游戏程序集无需手动引用即可 `using GridMap.*`。

### 1.2 命名空间地图

| 命名空间 | 职责 | 主要类 |
|---|---|---|
| `GridMap.Module` | 模块门面 / 场景引用 | `IGridMapModule`, `GridMapRuntime`, `GridMapSceneRefs` |
| `GridMap.Module.Config` | 配置 SO | `GridMapConfigSO`, `TerrainConfigSO`, `BiomeTextureConfigSO`, `PresetConfigSO` |
| `GridMap.Module.Data` | 存档数据 | `MapDataSO`, `BuildingSaveDataSO`, `BuildingPlacementData` |
| `GridMap.Terrain` | 地形 | `TerrainGenerator`, `TerrainMeshGenerator`, `TerrainEditor`, `ResourceScatterer`, `BiomeRegistrySO`, `BiomeDef`, `TypeDefRegistrySO`, `TerrainDataSO`, `TerrainCell`, `NoiseGenerator`, `RiverGenerator`, `TerrainTextureGenerator`, `GridLineOverlay` |
| `GridMap.Building` | 建筑 | `GridBuildingSystem`, `BuildingDataSO`, `BuildZoneRule`, `BuildingDataHolder` |
| `GridMap.Economy` | 经济 | `ResourceInventory`, `ResourceHarvestSystem`, `BuildingEconomySystem`, `BuildingEconomyData`, `ProductionRecipeSO`, `ResourceHarvestResult` |
| `GridMap.Citizens` | 居民 | `CitizenSystem`, `CitizenHousing` |
| `GridMap.Survival` | 生存 | `SurvivalSystem` |
| `GridMap.WorldTime` | 时间 | `DayNightCycle` |
| `GridMap.CameraController` | 相机 | `TopDownCameraController` |
| `GridMap.Selection` | 网格选择 | `GridSelectionSystem` |
| `GridMap.UI` | 游戏 UI | `GameUI` |
| `GridMap.Generation` | 生成管线 | 13 个 Model + 11 个 Service + `WorldGenerationContext` + `WorldProfileSO` + `DebugOverlayView` |
| `GridMap.Core` | 游戏组织 | `GameManager` |
| `GridMap.Module.Generated` | 代码生成产物 | `GridMapGenerated`（勿手改） |
| `GridMap.Module.Editor` | 编辑器工具 | `GridMapConfigWindow`, `GridMapSetupMenu`, `GridMapCodeGenerator` |

### 1.3 依赖方向

```
Editor ──► Runtime ──► UnityEngine
Tests  ──► Runtime

运行时内部（自底向上）：
Terrain/Data ──► Generation ──► Building ──► Economy ──► Citizens ──► Survival
     └───────────────► GameManager（组织者）► UI / Camera
```

---

## 2. 公共入口层（模块门面）

### 2.1 `IGridMapModule` — `Runtime/IGridMapModule.cs`

**命名空间**：`GridMap.Module` · **类型**：interface

对外暴露的**唯一公开接口**，外部开发者通过 `FindObjectOfType<GridMapRuntime>() as IGridMapModule` 获取。

| 成员 | 签名 | 用途 |
|---|---|---|
| `GenerateTerrain` | `void GenerateTerrain(TerrainConfigSO config)` | 用指定配置生成地形 |
| `GetBiomeAt` | `int GetBiomeAt(int x, int y)` | 获取坐标地貌 ID |
| `MapWidth / MapHeight` | `int` (get) | 地图尺寸 |
| `CanBuildAt` | `bool CanBuildAt(int x, int y, int[] allowedBiomes)` | 是否可建造（按地貌白名单） |
| `SaveMapData` | `MapDataSO SaveMapData()` | 保存地图到 SO |
| `LoadMapData` | `void LoadMapData(MapDataSO data)` | 从 SO 加载地图 |
| `PlaceBuilding` | `void PlaceBuilding(BuildingDataSO, Vector2Int pos, bool rotated)` | 程序化放置建筑 |
| `RemoveBuilding` | `void RemoveBuilding(Vector2Int pos)` | 移除建筑 |
| `GetAllBuildings` | `List<BuildingPlacementData> GetAllBuildings()` | 枚举所有建筑 |
| `SaveBuildings / LoadBuildings` | `BuildingSaveDataSO / void` | 建筑存档读写 |
| `ScatterResources / ClearResources` | `void` | 散布 / 清除资源 |
| `GetConfig / ApplyConfig` | `GridMapConfigSO / void` | 配置读写 |

**怎么用**：游戏逻辑只依赖此接口，不依赖具体实现，方便替换/模拟。
**怎么改**：新增能力（如道路、任务）时在此接口加方法，并在 `GridMapRuntime` 实现。

---

### 2.2 `GridMapRuntime` — `Runtime/GridMapRuntime.cs`

**命名空间**：`GridMap.Module` · **继承**：`MonoBehaviour, IGridMapModule`

| SerializedField | 类型 | 含义 |
|---|---|---|
| `config` | `GridMapConfigSO` | 总配置 |
| `terrainGenerator` | `TerrainGenerator` | 地形生成器 |
| `terrainMesh` | `TerrainMeshGenerator` | 地形网格 |
| `terrainEditor` | `TerrainEditor` | 地形编辑器 |
| `resourceScatterer` | `ResourceScatterer` | 资源散布 |
| `buildingSystem` | `GridBuildingSystem` | 建筑系统 |
| `cameraController` | `TopDownCameraController` | 相机 |

**实现要点**：
- `GenerateTerrain`：调用 `terrainGenerator.SetTerrainData(terrainConfig)` → `SetBiomeRegistry()` → `Generate()` → `terrainMesh.GenerateMesh()`。**零反射**，通过公开 setter 注入。
- `LoadMapData`：`terrainGenerator.LoadFromMapData(data)` → `terrainMesh.RebuildMesh()`。
- `PlaceBuilding`：`buildingSystem.StartPlacement(building)` → `buildingSystem.PlaceBuilding(pos)`（`PlaceBuilding` 已 public 化）。
- `LoadBuildings`：先 `ClearAllBuildings()`，再按 `buildingName` 从 `AvailableBuildings` 匹配重建。

**怎么改**：挂在任意 GameObject 上，拖拽引用即可；也可完全不使用 GameManager，单独用此组件做纯 API 接入。

---

### 2.3 `GridMapSceneRefs` — `Runtime/GridMapSceneRefs.cs`

**命名空间**：`GridMap.Module` · **继承**：`MonoBehaviour`

场景内所有核心组件的**中央引用缓存**（替代 FindObjectOfType 的约定）。由 `AutoInitScene` 创建在 `GridMapRoot` 上并填充。

| 字段 | 类型 | 字段 | 类型 |
|---|---|---|---|
| `gameManager` | `GameManager` | `citizenSystem` | `CitizenSystem` |
| `gridMapRuntime` | `GridMapRuntime` | `dayNightCycle` | `DayNightCycle` |
| `terrainGenerator` | `TerrainGenerator` | `survivalSystem` | `SurvivalSystem` |
| `terrainMesh` | `TerrainMeshGenerator` | `cameraController` | `TopDownCameraController` |
| `terrainEditor` | `TerrainEditor` | `gameUI` | `GameUI` |
| `resourceScatterer` | `ResourceScatterer` | `selectionSystem` | `GridSelectionSystem` |
| `harvestSystem` | `ResourceHarvestSystem` | `debugOverlay` | `DebugOverlayView` |
| `inventory` | `ResourceInventory` | | |
| `buildingSystem` | `GridBuildingSystem` | | |
| `economySystem` | `BuildingEconomySystem` | | |

**静态方法**：
- `public static GridMapSceneRefs Find()` — 查找场景中的 `GridMapRoot` 并返回其 `GridMapSceneRefs` 组件。

**怎么用**：编辑器工具 / 运行时代码统一通过 `GridMapSceneRefs.Find()` 获取引用，**避免 FindObjectOfType**。
**怎么改**：新增系统组件后在此追加字段，并在 `AutoInitScene` 中填充。

---

### 2.4 `GameManager` — `Runtime/GameManager.cs`

**命名空间**：`GridMap.Core` · **继承**：`MonoBehaviour`

游戏组织的**入口编排者**。`Start()` 中依次执行：清理 → 生成地形 → 散布资源 → 初始化 UI → 居中相机。

| SerializedField | 类型 | 含义 |
|---|---|---|
| `config` | `GridMapConfigSO` | 总配置 |
| `terrainData` | `TerrainDataSO` | 地形数据 |
| `terrainGenerator` | `TerrainGenerator` | 地形生成器 |
| `terrainMesh` | `TerrainMeshGenerator` | 地形网格 |
| `terrainEditor` | `TerrainEditor` | 地形编辑器 |
| `resourceScatterer` | `ResourceScatterer` | 资源散布 |
| `harvestSystem` | `ResourceHarvestSystem` | 采集系统 |
| `inventory` | `ResourceInventory` | 资源库存 |
| `buildingSystem` | `GridBuildingSystem` | 建筑系统 |
| `economySystem` | `BuildingEconomySystem` | 经济系统 |
| `gameUI` | `GameUI` | UI |
| `citizenSystem` | `CitizenSystem` | 居民 |
| `dayNightCycle` | `DayNightCycle` | 昼夜 |
| `survivalSystem` | `SurvivalSystem` | 生存 |
| `cameraController` | `TopDownCameraController` | 相机 |

**方法**（全部 private，由 Start 驱动）：
- `CleanupScene()` — 清空残留资源子对象 + `buildingSystem.ClearAllBuildings()` + GC。
- `GenerateTerrain()` — 调用 `terrainGenerator.Generate()` + `terrainMesh.GenerateMesh()`。
- `ScatterResources()` — 设置起始区域中心/半径/种子/密度后 `Scatter()`。
- `InitializeSystems()` — `gameUI.Initialize(...)` + 注入 inventory / citizen / dayNight / survival。
- `CenterCamera()` — 按地图尺寸计算中心点与缩放距离，`cameraController.SetBounds/SetDistance/FocusOn`。

> ⚠️ 历史：旧版有 `EnsureWiring()`（用反射接线），已在重构中删除。所有接线改为编辑器 `SerializedObject` 完成。

**怎么改**：如果不需要全系统启动流程，可不用 GameManager，改用 `GridMapRuntime` 手动编排。

---

## 3. 配置层

### 3.1 `GridMapConfigSO` — `Runtime/Config/GridMapConfigSO.cs`

**命名空间**：`GridMap.Module.Config` · **继承**：`ScriptableObject` · 菜单：`GridMap/总配置`

总配置的**根节点**，聚合所有注册表与子配置。

| 字段 | 类型 | 含义 |
|---|---|---|
| `biomeRegistry` | `BiomeRegistrySO` | 地貌注册表 |
| `resourceTypeRegistry` | `TypeDefRegistrySO` | 资源类型注册表 |
| `buildingCategoryRegistry` | `TypeDefRegistrySO` | 建筑分类注册表 |
| `terrainConfig` | `TerrainConfigSO` | 地形配置 |
| `biomeTextureConfig` | `BiomeTextureConfigSO` | 贴图全局参数 |
| `buildings` | `BuildingDataSO[]` | 建筑列表 |
| `resources` | `ResourceNodeSO[]` | 资源列表 |
| `presets` | `PresetConfigSO[]` | 预设列表 |

**静态方法**：`CreateDefault()` — 创建带默认注册表/配置的空实例。

**怎么用**：游戏逻辑通过 `GetConfig()` 获取，或直接在 Inspector 引用。
**怎么改**：新增全局配置项时在此加字段。

---

### 3.2 `TerrainDataSO` — `Runtime/Terrain/TerrainDataSO.cs`

**命名空间**：`GridMap.Terrain` · **继承**：`ScriptableObject`

**地形生成核心数据资产**（`TerrainConfigSO` 继承自它）。全部地形参数在此。

| 字段 | 类型 | 默认 | 含义 |
|---|---|---|---|
| `mapSize` | `MapSize` | Medium | 地图尺寸枚举 |
| `customWidth / customHeight` | `int` | 256 | 自定义模式尺寸 |
| `terrainType` | `TerrainPreset` | Valley | 预设类型 |
| `heightScale` | `float` | 18 | 高程→世界 Y 缩放 |
| `flatness` | `float` | 0.2 | 平坦度 [0,1] |
| `mountainStrength` | `float` | 0.25 | 山峦强度 [0,0.5] |
| `smoothness` | `float` | 0.55 | 平滑度 [0,1] |
| `moisture` | `float` | 0.5 | 全局湿度 [0,1] |
| `useBorderWall` | `bool` | true | 边界山脉（山谷预设） |
| `borderWidth` | `int` | 14 | 边界墙宽度 |
| `effectiveBorderWidth` | `int` (get) | — | 实际边界宽 = `useBorderWall ? Max(borderWidth, coreWidth*0.1) : 0` |
| `waterMode` | `WaterMode` | 陆地为主 | 水系统模式 |
| `landRatio` | `float` | 0.3 | 水域模式陆地占比 |
| `seaLevel` | `float` | 0.18 | 水位基准 |
| `riverCount` | `int` | 2 | 河流数量 |
| `riverWidth` | `int` | 1 | 河道宽度 |
| `effectiveRiverWidth` | `int` (get) | — | `Max(riverWidth, coreWidth/64)` |
| `riverMinLength` | `float` | 1.2 | 河流最小长度倍率 |
| `riverMeander` | `float` | 0.55 | 蜿蜒度 |
| `generateLakes` | `bool` | true | 是否生成湖泊 |
| `lakeCount` | `int` | 6 | 湖泊数量上限 |
| `lakeMinRadius` | `float` | 0.03 | 湖泊最小半径（相对地图） |
| `lakeMaxRadius` | `float` | 0.08 | 湖泊最大半径 |
| `lakeIrregularity` | `float` | 0.5 | 岸线不规则度 |
| `startingAreaRadius` | `float` | 10 | 起始区域半径（格） |
| `startingAreaElevation` | `float` | 0.5 | 起始区高程 |
| `seedString` | `string` | "" | 字符串种子（优先） |
| `seed` | `int` | 1337 | 数字种子 |
| `effectiveSeed` | `int` (get) | — | 字符串种子 HashCode 或数字种子 |
| `resourceDensity` | `float` | 0.4 | 资源密度 |
| `coreWidth/coreHeight/totalWidth/totalHeight` | `int` (get) | — | 核心/总尺寸计算 |

**隐藏字段（旧版兼容，编辑器不显示）**：`elevationScale=28, elevationOctaves=3, elevationPersistence=0.30, elevationLacunarity=2, useFalloff=false, falloffStrength=2.5, falloffStart=0.35, moistureScale=28, moistureOctaves=3, moisturePersistence=0.5, moistureLacunarity=2`。

**兼容别名（计算属性）**：`flatnessBias↔flatness`, `mountainBias↔mountainStrength`, `terrainSmoothness↔smoothness`, `moistureBias↔moisture` 等。

**方法**：
- `GetMapWidth() / GetMapHeight()` — 按枚举返回尺寸。
- `ApplyPreset(TerrainPreset)` — 应用预设（Valley/Plains/WaterWorld/Islands/Mountains/Continental）。

**怎么改**：新增地形参数在此加字段，并在 `ApplyPreset()` 为各预设设默认值。

---

### 3.3 `TerrainConfigSO` — `Runtime/Config/TerrainConfigSO.cs`

**继承**：`TerrainDataSO`。无新增字段，作为配置资产类型标识存在。

**怎么改**：要给地形配置加独立参数（如版本号），在此类加字段。

---

### 3.4 `BiomeTextureConfigSO` — `Runtime/Config/BiomeTextureConfigSO.cs`

**继承**：`ScriptableObject` · 菜单：`GridMap/地貌贴图配置`

| 字段 | 类型 | 默认 | 含义 |
|---|---|---|---|
| `textureTileSize` | `int` | 256 | 贴图块尺寸（目前代码中未直接使用，见 TerrainTextureGenerator 说明） |
| `pixelsPerCell` | `int` | 8 | 每格像素数 [2,16] |

**怎么改**：`textureTileSize` 目前是预留项，若接入需在 `TerrainTextureGenerator.BuildSplatTexture` 中用它替换硬编码 256。

---

### 3.5 `PresetConfigSO` — `Runtime/Config/PresetConfigSO.cs`

**继承**：`ScriptableObject` · 菜单：`GridMap/预设配置`

| 字段 | 类型 | 含义 |
|---|---|---|
| `presetName` | `string` | 预设名称 |
| `presetType` | `TerrainPreset` | 预设类型 |
| `terrainConfig` | `TerrainConfigSO` | 引用的源配置 |

**方法**：`ApplyTo(TerrainConfigSO target)` — 用 `JsonUtility` 深拷贝源配置到目标。

---

### 3.6 `BiomeRegistrySO` — `Runtime/Terrain/BiomeRegistrySO.cs`

**命名空间**：`GridMap.Terrain` · **继承**：`ScriptableObject` · 菜单：`GridMap/地貌注册表`

| 字段 | 类型 | 含义 |
|---|---|---|
| `biomes` | `List<BiomeDef>` | 地貌定义列表 |

**方法**：
- `AddBiome(string)` / `RemoveBiome(int)` — 增删地貌（ID 自动递增）。
- `Get(id) / GetName(id) / GetColor(id) / GetPathCost(id) / IsWater(id)` — 查询。
- `GetAllIds() / GetAllNames()` — 枚举。
- `static Contains(int id, int[] ids)` — 集合包含判断。
- `DetermineBiome(float elevation, float moisture)` — **核心判定**：按优先级取第一个匹配的地貌。
- `static CreateDefault()` — 创建 10 种默认地貌（深水/浅水/雪地/岩石/雨林/密林/森林/草地/沙地/滩涂）。

---

### 3.7 `BiomeDef` — `Runtime/Terrain/BiomeDef.cs`

`BiomeRegistrySO` 内的**单个地貌定义**（`[Serializable]` 类）。

| 字段 | 类型 | 默认 | 含义 |
|---|---|---|---|
| `id` | `int` | 0 | 唯一 ID |
| `displayName` | `string` | 新地貌 | 显示名 |
| `color` | `Color` | green | 标识色 |
| `isWater` | `bool` | false | 是否水域 |
| `pathCost` | `int` | 50 | 寻路成本 [0,255] |
| `minElevation / maxElevation` | `float` | 0/1 | 高度阈值 |
| `minMoisture / maxMoisture` | `float` | 0/1 | 湿度阈值 |
| `priority` | `int` | 0 | 匹配优先级（高者先匹配） |
| `customTexture` | `Texture2D` | null | 自定义贴图（有则优先） |
| `variationColor` | `Color` | gray | 变化色 |
| `noiseScale` | `float` | 0.05 | 变化噪声缩放 |
| `variationStrength` | `float` | 0.4 | 变化强度 |
| `spotCount` | `int` | 0 | 斑点数量 |
| `spotColor` | `Color` | black | 斑点色 |

**方法**：`Matches(float elevation, float moisture)` — 是否命中高度+湿度区间。

**怎么改**：加新地貌判定维度（如温度）时在此加字段并在 `Matches` 中扩展。

---

### 3.8 `TypeDefRegistrySO` — `Runtime/Terrain/TypeDefRegistrySO.cs`

**继承**：`ScriptableObject` · 菜单：`GridMap/类型注册表`

通用 ID 注册表（用于资源类型、建筑分类）。含嵌套类 `TypeDef { id, displayName, color }`。

**方法**：`Add/Remove/Get/GetName/GetColor/GetAllIds/GetAllNames/Contains`，以及重构新增的：
- `GetByName(string name)` — 按名称查定义（null 若无）。
- `GetIdByName(string name)` — 按名称查 ID（-1 若无）。

**怎么改**：新增资源类型/建筑分类直接 `Add()`，ID 自动递增；**运行时逻辑请用名称匹配而非硬编码 ID**。

---

## 4. 地形系统

### 4.1 `TerrainGenerator` — `Runtime/Terrain/TerrainGenerator.cs`

**继承**：`MonoBehaviour`

**地形生成主控**，按 16 阶段管线驱动 `WorldGenerationContext` + Services。对外暴露大量查询 API。

| SerializedField | 类型 | 含义 |
|---|---|---|
| `terrainData` | `TerrainDataSO` | 地形配置 |
| `biomeRegistry` | `BiomeRegistrySO` | 地貌注册表 |
| `resourceConfigs` | `ResourceNodeSO[]` | 资源配置 |
| `buildingConfigs` | `BuildingDataSO[]` | 建筑配置 |

**公开属性**：`Width/Height/Grid/HeightMap/MoistureMap/SlopeMap/BiomeMap/IsGenerated/Data/BiomeRegistry/Rivers/WaterMask/RiverMask/WaterDistanceMap/BuildableMask/BlockedMask/FlattenCostMap/Context/Report/Zones/Resources/Buildings/Chunks/RuntimeMod`。

**查询方法**（对外常用）：
- `GetBiomeId(x,y)` / `GetHeight(x,y)` / `IsWater(x,y)` / `IsWalkable(x,y)`
- `GetSlope(x,y)` / `GetWaterDistance(x,y)` / `IsBuildableCell(x,y)` / `IsBlocked(x,y)` / `GetFlattenCost(x,y)`
- `GetPathfindingCost(x,y)` — 寻路成本
- `GetZoneSuitability(x,y,ZoneType)` — 区域适宜性
- `CheckBuildingPlacement(building, pos, rotated)` — 建筑放置校验
- `GetChunk(cx,cy)` / `GetChunkAtWorld(x,y)` — Chunk 查询

**编辑方法**：`ModifyHeight / SetHeight / FlattenTowards / SmoothCell / FloodCell`（地形笔刷底层）。

**生成方法**：`Generate()` — 按管线顺序调用全部 Service；`Regenerate(preset, mapSize, seed)`。

**运行时状态**：`SaveRuntimeState() / LoadRuntimeState()` — 通过 `SavePatchLayer` 存/读运行时修改。

**重构新增的公开注入方法**：
- `SetTerrainData(TerrainDataSO)` / `SetBiomeRegistry(BiomeRegistrySO)` / `SetResourceConfigs` / `SetBuildingConfigs`
- `LoadFromMapData(MapDataSO)` — 从存档恢复地形。

**怎么改**：管线顺序在 `Generate()` 中硬编码，如需增删阶段改这里；各阶段算法在各 Service 中。

---

### 4.2 `TerrainMeshGenerator` — `Runtime/Terrain/TerrainMeshGenerator.cs`

**继承**：`MonoBehaviour`（挂在 "Terrain" 物体上）

把 `TerrainGenerator` 的网格数据转为**可见 3D Mesh**（分块 chunk 网格 + 水面 + 顶点色）。

| 字段 | 类型 | 默认 | 含义 |
|---|---|---|---|
| `heightScale` | `float` (public) | 18 | 高度缩放 |
| `seaLevel` | `float` (public) | 0.22 | 水位 |
| `deepWaterColor / shallowWaterColor` | `Color` | 深蓝/浅蓝 | 水面颜色 |
| `chunkSize` | `int` | 16 | 每块格子边长 |
| `gridDisplayMode` | `GridDisplayMode` | Off | 网格线模式 |
| `gridLineColor / gridLineThickness` | `Color/float` | 红/0.02 | 网格线样式 |
| `biomeRegistry` | `BiomeRegistrySO` | (SerializeField) | 地貌注册表 |

**关键方法**：
- `GenerateMesh(TerrainCell[,] grid, int w, int h, int seed)` — 建网格。
- `RebuildMesh()` / `RebuildChunksAround(x,y,r)` — 局部重建（建筑放置/地形编辑后）。
- `Raycast(Ray, out RaycastHit, float)` — 射线检测（鼠标选格）。
- `WorldToGrid(Vector3)` / `GridToWorldCenter(x,y)` / `GetCellWorldHeight(x,y)` — 坐标换算。
- `Clear()` — 清理所有 chunk。
- `SetBiomeRegistry(BiomeRegistrySO)` — 重构新增注入。

**怎么改**：换地形材质/水效果在此类改；顶点点色逻辑在 `GenerateMesh` 内。

---

### 4.3 `TerrainEditor`（类名）— `Runtime/Terrain/TerrainEditorSystem.cs`

**继承**：`MonoBehaviour`（文件名为 TerrainEditorSystem.cs，**类名是 TerrainEditor**）

**基于笔刷的实时地形编辑器**（抬升/降低/平整/平滑/淹没）。

| 字段 | 类型 | 默认 | 含义 |
|---|---|---|---|
| `terrainMesh` | `TerrainMeshGenerator` | SerializeField | 网格 |
| `terrainGenerator` | `TerrainGenerator` | SerializeField | 生成器 |
| `mainCamera` | `Camera` | SerializeField | 相机 |
| `currentTool` | `TerrainTool` | None | 当前工具 |
| `brushRadius` | `float` | 3 | 笔刷半径（格） |
| `brushStrength` | `float` | 0.02 | 强度 |
| `continuousEdit` | `bool` | true | 按住持续编辑 |

**枚举 `TerrainTool`**：`None, Raise, Lower, Flatten, Smooth, Flood`。
**事件**：`OnEditorActiveChanged(bool)`、`OnToolChanged(TerrainTool)`。
**方法**：`SetActive(bool)` / `SetTool(TerrainTool)` / 内部 `ApplyBrush()` 等。
**工具颜色**：Raise=绿, Lower=橙, Flatten=浅蓝, Smooth=灰, Flood=蓝。

**怎么改**：新增笔刷在 `TerrainTool` 加枚举值 + `ApplyBrush` 加分支；笔刷效果调用 `terrainGenerator` 的编辑方法。

---

### 4.4 `ResourceScatterer` — `Runtime/Terrain/ResourceScatterer.cs`

**继承**：`MonoBehaviour`

**资源节点散布器**（树/石头），实例化为真实 GameObject + 距离 LOD 分块。

| 字段 | 类型 | 默认 | 含义 |
|---|---|---|---|
| `terrainGenerator / terrainMesh` | SerializeField | — | 地形引用 |
| `treeResource / stoneResource / ironResource` | `ResourceNodeSO` | — | 三类资源配置 |
| `globalDensity` | `float` | 1 | 全局密度倍率 |
| `startingAreaCenter / startingAreaRadius` | `Vector2Int/float` | (-1,-1)/8 | 起始区保护 |
| `seed` | `int` | 1337 | 散布种子 |
| `renderScale` | `float` | 2.5 | 全局缩放 |
| `lodNearDistance / lodFarDistance` | `float` | 40/80 | LOD 距离 |
| `lodUpdateInterval` | `float` | 0.5 | LOD 刷新间隔 |

**公开属性**：`ResourceCount / RemainingCount / ResourceParent`（重构新增）。
**方法**：
- `Scatter()` / `Clear()` / `SetSeed(int)` / `ResetResourceParent()`（重构新增）。
- `HasResourceAt(pos)` / `GetResourceTypeIdAt(pos)` / `HarvestAt(pos)` — 采集 API。

**内部实现**：程序化树/石头网格（`AddCylinder/AddCone/AddBox`），`ResourceEntry` 结构 + LOD chunk 索引。

**怎么改**：换资源外观用 `ResourceNodeSO.prefab`；调 LOD 距离控制性能；`ironResource` 字段当前无默认配置，可在配置窗口添加。

---

### 4.5 `TerrainCell` — `Runtime/Terrain/TerrainCell.cs`

**类型**：`struct`（值类型）

| 字段 | 类型 | 含义 |
|---|---|---|
| `x / y` | `int` | 网格坐标 |
| `height` | `float` | 高程 [0,1] |
| `moisture` | `float` | 湿度 [0,1] |
| `biomeId` | `int` | 地貌 ID |

**怎么改**：需给格子加运行时数据（如所有权）在此 struct 加字段，所有引用处需重新编译。

---

### 4.6 `NoiseGenerator` — `Runtime/Terrain/NoiseGenerator.cs`

**类型**：`static class`

| 方法 | 用途 |
|---|---|
| `GenerateNoiseMap(w,h,scale,octaves,persistence,lacunarity,seed,offset)` | 多八度 Perlin FBM |
| `ApplySmoothing(map,w,h,smoothness)` | 盒式模糊 |
| `ApplyBiases(map,w,h,waterBias,mountainBias,flatnessBias,seaLevel)` | 分布偏置 |

**怎么改**：换 Simplex/OpenSimplex 只需改 `GenerateNoiseMap`。

---

### 4.7 `RiverGenerator` — `Runtime/Terrain/RiverGenerator.cs`

**类型**：`static class`

| 方法 | 用途 |
|---|---|
| `GenerateRivers(heightMap,w,h,riverCount,riverWidth,seaLevel,seed,minLengthMultiplier,meanderStrengthRatio)` | 主入口：样条路径 + 统一雕刻 |

内部：`CatmullRom` 样条插值 + Perlin 偏移控制点；雕刻三层（河道 `seaLevel-0.06` → 河岸 `seaLevel+0.03` → 过渡带）。

**怎么改**：调雕刻半径常量（`channelRadius/bankRadius/blendRadius`）改变河道观感。

---

### 4.8 `TerrainTextureGenerator` — `Runtime/Terrain/TerrainTextureGenerator.cs`

**类型**：`static class`

| 方法 | 用途 |
|---|---|
| `GenerateBiomeTextures(BiomeRegistrySO, seed)` | 从注册表生成地貌贴图（优先 customTexture） |
| `BuildSplatTexture(grid, mapW, mapH, textures, pixelsPerCell, showGrid)` | 构建最终 splat 贴图（含边界混合） |
| 旧版兼容：`GenerateBiomeTextures(int seed)` / `GenerateBiomeTexturesDict` / 数组版 `BuildSplatTexture` | 8 张硬编码贴图 |

**怎么改**：新代码请用注册表版本；`pixelsPerCell≥4` 时启用边界混合平滑过渡。

---

### 4.9 `GridLineOverlay` — `Runtime/Terrain/GridLineOverlay.cs`

**继承**：`MonoBehaviour`

**网格线渲染器**（全局/局部/关闭三态）。

| 字段 | 类型 | 默认 | 含义 |
|---|---|---|---|
| `lineColor` | `Color` | (0.85,0.15,0.15,0.6) | 线色 |
| `lineHalfWidth` | `float` | 0.02 | 线宽一半 |
| `yOffset` | `float` | 0.12 | Y 偏移 |
| `displayMode` | `GridDisplayMode` | Off | 模式 |
| `localRadius` | `int` | 5 | 局部模式半径 |

**枚举 `GridDisplayMode`**：`Off / Full / Local`。
**方法**：`Build(w,h,transform,verts,vertCountX)` / `SetDisplayMode(mode)` / `UpdateLocal(center)` / `SetVisible(bool)` / `Toggle()` / `Cleanup()`。

**怎么改**：建造/编辑对齐时调 `UpdateLocal(鼠标格)`。

---

### 4.10 枚举文件

| 文件 | 枚举 | 值 |
|---|---|---|
| `TerrainPreset.cs` | `TerrainPreset` | `Custom, Valley, Plains, WaterWorld, Islands, Mountains, Continental` |
| `TerrainType.cs` | `TerrainType` | `DeepWater, ShallowWater, Sand, Grass, Forest, DenseForest, Rock, Snow`（旧版分类，新系统用 biomeId） |
| `MapSize.cs` | `MapSize` | `Tiny(64), Small(128), Medium(256), Large(512), Huge(1024), Giant(2048), Colossal(4096), Mega(8192), Custom` |

---

## 5. 世界生成管线

### 5.1 核心：`WorldGenerationContext` — `Runtime/Generation/WorldGenerationContext.cs`

**类型**：普通类（非 MonoBehaviour）

**所有生成阶段的数据总线**。构造函数 `(TerrainConfigSO, BiomeRegistrySO, ResourceNodeSO[], BuildingDataSO[])` 创建全部 Model 并预生成 9 个阶段种子。

| 属性 | 类型 | 含义 |
|---|---|---|
| `TerrainConfig / BiomeRegistry` | 配置 | 只读 |
| `WorldSeed / Width / Height` | `int` | 世界种子/尺寸 |
| `HeightField` | `HeightFieldModel` | 高度/湿度/坡度/地貌/河流 |
| `Water` | `WaterModel` | 水体掩码 + 水距离 |
| `Masks` | `SemanticMaskModel` | 语义掩码 |
| `Zones` | `ZoneModel` | 区域适宜性 |
| `Resources` | `ResourceModel` | 资源密度 + 节点 |
| `Buildings` | `BuildingModel` | 建筑适宜性 |
| `Chunks` | `ChunkModel` (set) | Chunk（ChunkBuildService 填充） |
| `RuntimeMod` | `RuntimeModificationLayer` | 运行时修改层 |
| `Report` | `GenerationReportModel` | 生成报告 |
| `ResourceConfigs / BuildingConfigs` | 数组 | 配置 |

**方法**：`GetStageSeed(string stageName)` — 阶段独立种子。

### 5.2 各 Model（数据容器，构造即分配数组）

| 文件 | 类 | 数据 |
|---|---|---|
| `HeightFieldModel.cs` | `HeightFieldModel` | `HeightMap[,]`, `MoistureMap[,]`, `SlopeMap[,]`, `BiomeMap[,]`, `Rivers` |
| `WaterModel.cs` | `WaterModel` | `WaterMask[,]`, `RiverMask[,]`, `LakeMask[,]`, `WaterDistanceMap[,]` |
| `SemanticMaskModel.cs` | `SemanticMaskModel` | `BuildableMask[,]`, `BlockedMask[,]`, `FlattenCostMap[,]`, `NavigationCandidateMask[,]`, `StartAreaMask[,]` |
| `ZoneModel.cs` | `ZoneModel` | `ResidentialSuitability[,]`, `AgricultureSuitability[,]`, `IndustrialSuitability[,]`, `StorageSuitability[,]`, `ExpansionScore[,]`, `RestrictedZone[,]` |
| `ResourceModel.cs` | `ResourceModel` | `ResourceDensityMap[,]`, `ForestDensity[,]`, `Fertility[,]`, `OreWeight[,]`, `Nodes`（含 `ResourceNodeData`：ResourceId/DisplayName/Position/Amount/Renewable/RequiredToolTier/ProductionTags） |
| `BuildingModel.cs` | `BuildingModel` | `BuildingSuitability[,]`, `FootprintOccupancy[,]`, `PlacementBlocked[,]`；同文件 `PlacementResult`（CanPlace/FailureReason/FlattenCost/FoundationCost/FootprintCells） |
| `ChunkModel.cs` | `ChunkModel` + `ChunkData` | Chunks 网格 + `Loaded[,]` + `ResourceIndex[,]` + `BuildingIndex[,]`；`WorldToChunk/ChunkToWorld/TotalChunks`；`ChunkData` 含 HeightMap/BiomeMap/BuildableMask/WaterMask |
| `GenerationReportModel.cs` | `GenerationReportModel` | WorldSeed/Width/Height/SeaLevel/TotalCells/WaterCells/BuildableCells/BlockedCells/RiverCells/比例/ChunkCount/ChunkSize/Warnings/Errors/QualityScore/QualityGrade/HasErrors/HasWarnings |
| `RuntimeModificationLayer.cs` | `RuntimeModificationLayer` | `RemovedResources`, `PlacedBuildings`（含 `BuildingPlacement`）, `HeightModifications`, `RoadCells`；`GetFinalHeight/GetFinalBuildable` 计算最终状态 |
| `SavePatchLayer.cs` | `SavePatchLayer` | 存档序列化层：`FromRuntime()/ToRuntime()/SaveToFile()/LoadFromFile()/HasSaveFile()` |
| `WorldProfileSO.cs` | `WorldProfileSO` + `PipelineProfile` | 模板资产：ProfileId/DisplayName/Description/terrainConfig/biomeRegistry/resources/buildings/pipeline；`ApplyTemplate(TemplateType)`；嵌套枚举 `TemplateType`（荒野生存/岛屿生存/殖民地经营/工业经营/农场经营/自定义）+ `PipelineProfile`（9 阶段开关 + debugOverlay + chunkSize） |
| `ZoneType.cs` | `ZoneType` (enum) | `Residential, Agriculture, Industrial, Storage, Commerce, Defense, Expansion, Restricted` |
| `DebugOverlayView.cs` | `DebugOverlayView` | 运行时调试图层：`DebugLayer` 枚举（10 层）+ `currentLayer/opacity` + `SetLayer/CycleLayer`；`terrainGen` 为 SerializeField |

### 5.3 各 Service（静态类，输入 `WorldGenerationContext`，无状态）

| 文件 | 阶段 | 职责 |
|---|---|---|
| `HeightMapService.cs` | 3-4 | 噪声高度 + 湿度 + 平滑 + 偏置 + 衰减 + 中心平坦 + 边界墙；写 `HeightField.HeightMap/MoistureMap`、`Report.SeaLevel` |
| `WaterService.cs` | 5 | 水系统主控：陆地为主（起始区平整→填坑→湖泊→河流）/水域为主（噪声排序分割）；BFS 计算 `WaterDistanceMap` |
| `LakeService.cs` | 5a | 湖泊雕刻（3 层 Perlin 不规则岸线） |
| `TerrainFlattenService.cs` | 7 | 起始区不规则平整（Perlin 扰动半径），写 `StartAreaMask` |
| `BuildableAnalysisService.cs` | 6 | 坡度计算（有限差分）+ `BuildableMask`（坡度≤0.15 非水）+ `BlockedMask`（水或坡度>0.45）+ `FlattenCostMap` + `NavigationCandidateMask` |
| `ZoneSuitabilityService.cs` | 9 | 住宅（平坦+水距 3-15 最佳）/农业（平坦+近水+湿度+肥力）/工业（岩石+远离水源）/仓储（平坦+近中心）/扩张评分 |
| `BiomeAssignmentService.cs` | 10 | 按高度+湿度+水距+坡度修正（河旁+0.15 湿度、陡坡排水）分配地貌；水域强制水域地貌 |
| `ResourceScatterService.cs` | 11a/11b | 密度图（森林 0.4 + 肥力 0.3 + 矿物 0.3）；节点散布（密度×坡度修正×区域修正，曼哈顿<2 去重） |
| `BuildingRuleService.cs` | 13 | 建筑适宜性（低坡度 50% + 住宅 30% + 近水 20%）；`CheckPlacement` 校验（越界/水域/占用/坡度差/地貌规则）；`CheckBiomeRule` 按 `zoneRule` 判定 |
| `ChunkBuildService.cs` | 15 | 分块 + 资源/建筑索引 + 边界一致性校验 |
| `ValidationService.cs` | 16 | 统计/警告（可建造<25%、出生点水距异常、河流断裂、资源<20、农业<5%）+ 质量评分（100 分起扣）+ `ExportDebugTextures`（9 张调试图） |

### 5.4 管线执行顺序（`TerrainGenerator.Generate()` 硬编码）

```
01-02 WorldGenerationContext（上下文+种子）
03-04 HeightMapService（高度+湿度）
05    WaterService（水系统：平整/湖泊/河流/水距）
06    BuildableAnalysisService（坡度+可建造+阻挡+平整成本）
07    TerrainFlattenService（起始区平整）
09    ZoneSuitabilityService（区域适宜性）
10    BiomeAssignmentService（地貌分配）
11a   ResourceScatterService.GenerateDensityMaps（密度图）
11b   ResourceScatterService.ScatterNodes（节点散布）
13    BuildingRuleService（建筑适宜性+规则）
15    ChunkBuildService（分块+索引）
16    ValidationService（验证+评分）
输出：TerrainCell Grid + ChunkData + ResourceNodeData + 报告
```

> 注意：文档中规划的 Stage 12（道路/物流）、Stage 14（风险/灾害）**尚未实现**；`RuntimeModificationLayer` 已预留 `RoadCells/AddRoad/IsRoad` 接口。

---

## 6. 建筑系统

### 6.1 `GridBuildingSystem` — `Runtime/Building/GridBuildingSystem.cs`

**继承**：`MonoBehaviour`

**网格建筑放置系统**（幽灵预览、地形平整、放置动画、成本消耗）。

| SerializedField | 类型 | 含义 |
|---|---|---|
| `terrainMesh / terrainGenerator / mainCamera` | 引用 | 地形与相机 |
| `inventory` | `ResourceInventory` | 成本检查 |
| `economySystem` | `BuildingEconomySystem` | 经济注册 |
| `categoryRegistry` | `TypeDefRegistrySO` | 建筑分类注册表（重构新增） |
| `resourceTypeRegistry` | `TypeDefRegistrySO` | 资源类型注册表（重构新增） |
| `availableBuildings` | `BuildingDataSO[]` | 可放置建筑列表 |
| `buildingParent` | `Transform` | 建筑父节点 |
| `dropAnimationDuration / dropHeight` | `float` | 掉落动画参数 |

**内部状态**：`occupiedCells`(HashSet), `placedBuildings`(Dictionary), `originalHeights`(字典用于拆除恢复)。

**公开属性**：`IsPlacing / AvailableBuildings / PlacedCount`。
**事件**：`OnBuildingPlaced(BuildingDataSO, Vector2Int)`、`OnPlacementModeChanged(bool)`。
**公开方法**：
- `StartPlacement(building)` / `CancelPlacement()` — 进入/退出放置模式。
- `PlaceBuilding(Vector2Int origin)` — **public（重构改）**，程序化放置。
- `RemoveBuilding(Vector2Int origin)` — 拆除（恢复地形+注销经济）。
- `IsCellOccupied(cell)` / `GetBuildingAt(origin)` — 查询。
- `GetPlacedBuildings()` / `GetOccupiedCells()` / `ClearAllBuildings()` — **重构新增**，存档与清理用。
- 内部：`CanPlace`（地貌规则+坡度+成本）、`FlattenTerrainForBuilding`、`RestoreTerrainForBuilding`、`DropAnimation`、`CreateBuildingGameObject`（有 prefab 实例化，否则程序化方块）、`CreateGhost`（幽灵预览）。

**住宅判定（重构后）**：`categoryName == "住房"` 或配方输出名含 "食物" → 添加 `CitizenHousing` 组件。

**怎么改**：新增建筑规则在 `CanPlace` 的 `switch(zoneRule)` 扩展；建筑外观走 `BuildingDataSO.prefab`。

---

### 6.2 `BuildingDataSO` — `Runtime/Building/BuildingDataSO.cs`

**继承**：`ScriptableObject` · 菜单：`GridMap/Building Data`

| 字段 | 类型 | 默认 | 含义 |
|---|---|---|---|
| `buildingName` | `string` | 新建筑 | 名称（存档匹配键） |
| `categoryId` | `int` | — | 分类 ID |
| `categoryName` | `string` | "" | **分类名（重构新增）**，运行时逻辑用此匹配 |
| `description` | `string` | "" | 描述 |
| `size` | `Vector2Int` | (1,1) | 占格尺寸 |
| `zoneRule` | `BuildZoneRule` | 任一匹配 | 建造区域规则 |
| `requiredBiomes` | `int[]` | {3} | 需要地貌 |
| `forbiddenBiomes` | `int[]` | {1} | 禁止地貌 |
| `maxSlopeDiff` | `float` | 1.5 | 最大落差 |
| `costTypeIds / costAmounts` | `int[]` | — | 建造消耗 |
| `availableRecipes` | `ProductionRecipeSO[]` | — | 生产配方 |
| `maxWorkers` | `int` | 3 | 最大工人 |
| `prefab` | `GameObject` | null | 3D 模型（无则程序化方块） |
| `color / height` | `Color/float` | 棕/1.5 | 方块外观 |
| `validColor / invalidColor` | `Color` | 绿/红 | 幽灵预览色 |

**枚举 `BuildZoneRule`**：`任一匹配 / 全部匹配 / 排除地貌 / 必须水域 / 必须邻水`。

**怎么改**：新建建筑 = 右键 Create > GridMap > Building Data，拖 prefab，配 cost/recipe/zoneRule。

---

### 6.3 `BuildingDataHolder` — `Runtime/Building/GridBuildingSystem.cs`（同文件）

挂在已放置建筑上的数据组件：`data`（BuildingDataSO）+ `placedSize`（Vector2Int）。存档系统通过它读建筑信息。

---

## 7. 经济系统

### 7.1 `ResourceInventory` — `Runtime/Economy/ResourceInventory.cs`

**继承**：`MonoBehaviour` · **单例**：`Instance`

| SerializedField | 类型 | 默认 | 含义 |
|---|---|---|---|
| `baseCapacity` | `int` | 500 | 基础容量 |
| `capacityPerWarehouse` | `int` | 300 | 每仓库加成 |

**事件**：`OnResourceChanged(int typeId, int newAmount)`、`OnCapacityChanged`。
**方法**：`Get/Add/TryConsume/CanAfford/CanAffordAll/TryConsumeAll/AddWarehouseBonus/RemoveWarehouseBonus/GetAll/TotalCapacity/UsedCapacity`。

**怎么改**：全局单例访问 `ResourceInventory.Instance`；容量上限逻辑在 `Add` 内。

---

### 7.2 `ResourceHarvestSystem` — `Runtime/Economy/ResourceHarvestSystem.cs`

**继承**：`MonoBehaviour`（`[RequireComponent(typeof(Camera))]`，挂在主相机）

**点击采集**：射线→查资源→入库存→飘字→尘土粒子→更新 RuntimeModificationLayer。

| SerializedField | 类型 | 默认 | 含义 |
|---|---|---|---|
| `terrainGenerator / terrainMesh / resourceScatterer / inventory` | 引用 | — | 核心引用 |
| `buildingSystem` | `GridBuildingSystem` | — | **重构新增**（放置模式下不采集） |
| `terrainEditor` | `TerrainEditor` | — | **重构新增**（编辑模式下不采集） |
| `resourceTypeRegistry` | `TypeDefRegistrySO` | — | **重构新增**（资源名显示） |
| `maxRaycastDistance` | `float` | 500 | 射线距离 |
| `harvestPerClick / harvestCooldown` | `int/float` | 1/0.15 | 采集参数 |
| `floatTextDuration / floatTextHeight` | `float` | 1.2/2 | 飘字 |
| `dustParticleCount` | `int` | 12 | 粒子数 |

**音效**：`PlayHarvestSound` 按资源名变调（树=1.0、石=0.7、其他=0.85，重构后按名称判断）。

---

### 7.3 `BuildingEconomySystem` — `Runtime/Economy/BuildingEconomySystem.cs`

**继承**：`MonoBehaviour`

**生产循环驱动**：每 `updateInterval` 推进所有已注册建筑的生产进度，到期检查输入→消耗→产出。

| SerializedField | 类型 | 含义 |
|---|---|---|
| `inventory` | `ResourceInventory` | 库存 |
| `buildingSystem` | `GridBuildingSystem` | 建筑系统 |
| `categoryRegistry` | `TypeDefRegistrySO` | **重构新增**（仓储判定） |

**公开属性**：`BuildingCount / Buildings(IReadOnlyList)`。
**事件**：`OnBuildingProduced(BuildingEconomyData)`。
**方法**：`RegisterBuilding / UnregisterBuilding / SetRecipe / SetWorkers / GetProductionSummary`。
**仓储判定（重构后）**：`categoryName == "仓库"` → `AddWarehouseBonus()`。

---

### 7.4 `BuildingEconomyData` — `Runtime/Economy/BuildingEconomyData.cs`

挂在建筑上的**运行时经济状态**组件。

| 字段 | 类型 | 含义 |
|---|---|---|
| `buildingDef` | `BuildingDataSO` | 建筑定义 |
| `gridPosition / gridSize / isRotated` | — | 网格状态 |
| `activeRecipe` | `ProductionRecipeSO` | 当前配方 |
| `productionProgress` | `float` | 进度 |
| `assignedWorkers` | `int` | 工人 |
| `isActive` | `bool` | 激活 |

**属性**：`HasRecipe / Progress01 / HasEnoughWorkers`；**方法**：`ResetProgress()`。

---

### 7.5 `ProductionRecipeSO` — `Runtime/Economy/ProductionRecipeSO.cs`

**继承**：`ScriptableObject` · 菜单：`GridMap/Production Recipe`

| 字段 | 类型 | 默认 | 含义 |
|---|---|---|---|
| `recipeName` | `string` | 新配方 | 名称 |
| `inputTypeIds / inputAmounts` | `int[]` | — | 输入资源 |
| `inputTypeNames` | `string[]` | — | **重构新增**（输入资源名） |
| `outputTypeIds / outputAmounts` | `int[]` | {1}/{1} | 输出资源 |
| `outputTypeNames` | `string[]` | — | **重构新增**（输出资源名，住宅判定用） |
| `productionTime` | `float` | 5 | 生产秒数 |
| `workersRequired` | `int` | 1 | 所需工人 |
| `description` | `string` | "" | 描述 |

**方法**：`HasInputs` / `GetSummary()`（用名称数组拼摘要，替代旧硬编码 switch）。

---

### 7.6 `ResourceHarvestResult` — `Runtime/Economy/ResourceHarvestResult.cs`

**类型**：`struct`

| 字段 | 类型 | 含义 |
|---|---|---|
| `ResourceId` | `int` | 资源 ID |
| `DisplayName` | `string` | 显示名 |
| `Amount` | `int` | 数量 |
| `Depleted` | `bool` | 是否枯竭 |
| `WorldPosition` | `Vector3` | 世界坐标 |

---

## 8. 居民与生存

### 8.1 `CitizenSystem` — `Runtime/Citizens/CitizenSystem.cs`

**继承**：`MonoBehaviour`

| SerializedField | 类型 | 默认 | 含义 |
|---|---|---|---|
| `inventory` | `ResourceInventory` | — | 食物 |
| `economySystem` | `BuildingEconomySystem` | — | 工人调度 |
| `initialPopulation` | `int` | 4 | 初始人口 |
| `foodPerCitizenPerDay` | `int` | 2 | 每人每日食物 |
| `foodSurplusPerCitizen` | `int` | 20 | 每新居民需盈余 |
| `growthInterval` | `float` | 30 | 增长检查间隔 |
| `homelessLimit` | `int` | 6 | 无住房人口上限 |

**公开属性**：`TotalPopulation / TotalHousing / AvailableWorkers / AssignedWorkers / IdleCitizens / HousingCapacity`。
**事件**：`OnPopulationChanged`、`OnWorkerAssigned`。
**方法**：`ProcessGrowth()`（食物盈余→+1 人，断粮→-1 人）、`ConsumeFood()`、`AssignWorker(building)`、`UnassignWorker(building)`、`GetWorkBuildings()`、`AutoAssignWorkers()`。

> ⚠️ 注意：`CalculateHousingCapacity()` 仍用 `FindObjectsOfType<CitizenHousing>()` 扫描（每周期调用，大图有性能隐患）；食物类型按 `typeId=4` 硬编码（建议改成配置项）。

### 8.2 `CitizenHousing` — `Runtime/Citizens/CitizenHousing.cs`

纯数据组件，挂在可住人建筑上。字段：`housingCapacity`（int，默认 4，范围 [1,20]）。

---

### 8.3 `SurvivalSystem` — `Runtime/Survival/SurvivalSystem.cs`

**继承**：`MonoBehaviour`

| SerializedField | 类型 | 默认 | 含义 |
|---|---|---|---|
| `citizenSystem` | `CitizenSystem` | — | 人口 |
| `inventory` | `ResourceInventory` | — | 食物 |
| `dayNightCycle` | `DayNightCycle` | — | 昼夜事件 |
| `starvationDamage` | `float` | 0.15 | 饥饿扣血 |
| `wellFedRegen` | `float` | 0.05 | 饱食回血 |
| `threatPerNight` | `float` | 0.08 | 每晚威胁 |
| `threatDecayPerDay` | `float` | 0.03 | 每日威胁衰减 |

**公开属性**：`settlementHealth / threatLevel / IsGameOver / GameOverReason`。
**事件**：`OnHealthChanged(float)`、`OnThreatChanged(float)`、`OnGameOver(string)`。
**方法**：`OnDayPassed(int)`（威胁衰减+人口归零判负）、`OnNightStart()`（威胁增加+食物检查）、`OnDawn()`（占位）、`TriggerGameOver(reason)`、`Reset()`、`GetThreatLabel()`（安全/低/中/高/危险）。

---

## 9. 时间系统

### 9.1 `DayNightCycle` — `Runtime/Time/DayNightCycle.cs`

**继承**：`MonoBehaviour`

| SerializedField | 类型 | 默认 | 含义 |
|---|---|---|---|
| `dayLengthSeconds` | `float` | 300 | 一天真实秒数 |
| `startTimeOfDay` | `float` | 0.25 | 起始时刻（0=黎明, 0.25=正午, 0.5=黄昏） |
| `directionalLight` | `Light` | — | 方向光（未设则从 GridMapSceneRefs 找） |
| `dayAmbient / nightAmbient` | `Color` | 亮/暗 | 环境光 |
| `dayLightColor / nightLightColor` | `Color` | 暖/冷 | 灯光色 |
| `dayLightIntensity / nightLightIntensity` | `float` | 1.2/0.15 | 强度 |

**枚举 `TimeSpeed`**：`Paused(0x) / Normal(1x) / Fast(3x) / VeryFast(10x)`。
**属性**：`Speed / CurrentTimeOfDay / CurrentDay / IsNight / DayProgress / TimeString`。
**事件**：`OnDayPassed(int day)`、`OnNightStart()`、`OnDawn()`。
**方法**：`SetSpeed(TimeSpeed)`、`TogglePause()`、`CycleSpeed()`、内部 `UpdateLighting()`（旋转太阳 + 平滑渐变 + 全局环境光）。

**怎么改**：改 `startTimeOfDay=0.25` 对应正午 12:00（06:00 为黎明偏移）；`IsNight` 阈值为 `>0.5`。

---

## 10. 相机系统

### 10.1 `TopDownCameraController` — `Runtime/Camera/TopDownCameraController.cs`

**命名空间**：`GridMap.CameraController` · **继承**：`MonoBehaviour`

**2.5D 俯视角相机**：WASD 平移、滚轮缩放、中键拖拽、Q/E 旋转、边缘滚动。

| 字段 | 类型 | 默认 | 含义 |
|---|---|---|---|
| `pitch` | `float` | 55 | 俯仰角 |
| `distance` | `float` | 45 | 距离 |
| `keyboardPanSpeed` | `float` | 30 | 键盘平移 |
| `edgeScrollSpeed` | `float` | 20 | 边缘滚动 |
| `edgeThreshold` | `float` | 20 | 边缘像素阈值 |
| `edgeScrollStartDelay` | `float` | 2 | 启动延迟 |
| `enableEdgeScroll` | `bool` | true | 开关 |
| `zoomSpeed` | `float` | 5 | 缩放速度 |
| `minDistance / maxDistance` | `float` | 10/120 | 缩放范围 |
| `dragSpeed` | `float` | 0.08 | 拖拽灵敏度 |
| `rotationSpeed` | `float` | 60 | 旋转速度 |
| `clampPosition` | `bool` | true | 边界钳制 |
| `minBounds / maxBounds` | `Vector2` | (0,0)/(308,308) | XZ 边界 |

**公开方法**：
- `FocusOn(Vector3 worldPos)` — 聚焦点。
- `SetDistance(float dist)` — 缩放。
- `SetBounds(float mapWidth, float mapHeight, float offset=0)` — 设边界（GameManager/编辑器调用）。
- `GetGroundForward() / GetGroundRight()` — 地面方向（供移动逻辑）。

**怎么改**：相机跟随地形高程（当前 `focusPoint.y` 恒为 0）；接入 Cinemachine 可移除本组件。

---

## 11. 选择与 UI

### 11.1 `GridSelectionSystem` — `Runtime/Selection/GridSelectionSystem.cs`

**继承**：`MonoBehaviour`

**网格选择**（框选/点选），`OnGUI` 绘制高亮。

| 枚举 `SelectionMode` | 含义 |
|---|---|
| `关闭` | 禁用 |
| `框选` | 拖框选择 |
| `点选` | 单击选择（Shift/Ctrl 增减） |

| 字段 | 类型 | 默认 | 含义 |
|---|---|---|---|
| `mode` | `SelectionMode` | 关闭 | 模式 |
| `selectionColor / borderColor` | `Color` | 青 | 高亮色 |
| `borderWidth` | `float` | 2 | 边框宽 |
| `terrainMesh / mainCamera` | SerializeField | — | 网格换算/相机 |

**事件**：`OnSelectionChanged(IReadOnlyList<Vector2Int>)`。
**方法**：`SetMode / CycleMode / ClearSelection / SetSelection(min,max) / IsSelected / TryGetBounds`。

**怎么改**：大范围选择时 OnGUI 高亮开销大，可换 mesh 高亮。

---

### 11.2 `GameUI` — `Runtime/UI/GameUI.cs`

**继承**：`MonoBehaviour`

**中文多窗口 IMGUI 面板**。绑定全部游戏系统。

**SerializedField**：`buildingSystem / terrainEditor / terrainGenerator / terrainMesh / resourceScatterer / selectionSystem / resourceTypeRegistry`（registry 为重构新增）。

**Setter 注入**（由 GameManager 调用）：`SetInventory / SetCitizenSystem / SetDayNightCycle / SetSurvivalSystem / SetSelectionSystem`。

**GUI 区块**：
- **建筑窗口**（ID 1）：可放置建筑列表（含成本显示）+ 取消放置 + 网格线开关。
- **地形窗口**（ID 2）：5 种笔刷 + 半径/强度滑条 + 连续编辑；地图重生成区（预设/尺寸/种子/高级参数）+ 生成/重散布按钮。
- **资源栏**：右上角人口/工人 + 全部资源类型（**从 registry 动态读取，重构后无硬编码名称**）。
- **时间面板**：中央第 N 天 HH:MM + 速度按钮（⏸/1×/3×/10×）+ 健康/威胁迷你条。
- **状态栏**：底部根据模式显示提示。
- **游戏结束屏**：覆灭标题 + 原因 + 重开按钮（重载场景）。

**快捷键**：Tab=开关窗口、V=循环选择模式、Space=暂停时间。

> ⚠️ IMGUI 不适合移动端/高频刷新场景，生产项目建议升级 uGUI（参考 `ugui` 技能）。

---

## 12. 数据与存档

### 12.1 `MapDataSO` — `Runtime/Data/MapDataSO.cs`

**继承**：`ScriptableObject`

地形快照存档。大数组用 **JSON 字符串** 存储（绕过 Unity 序列化限制）。

| 字段 | 类型 | 含义 |
|---|---|---|
| `width / height / seed` | `int` | 尺寸与种子 |
| `heightMapJson / moistureMapJson / terrainTypesJson / riversJson` | `string` | 序列化数据 |

**懒加载属性**：`HeightMap / MoistureMap / TerrainTypes`（首次访问反序列化）。
**方法**：`SaveFromGenerator(gen)` / `HasData` / `SaveToFile(fileName)` / `static LoadFromFile` / `static HasSaveFile`。

**怎么改**：超大图（8K×8K）JSON 体积大，生产环境建议二进制序列化。

---

### 12.2 `BuildingSaveDataSO` + `BuildingPlacementData` — `Runtime/Data/BuildingSaveDataSO.cs`

| BuildingPlacementData 字段 | 类型 | 含义 |
|---|---|---|
| `originX / originY` | `int` | 原点 |
| `sizeX / sizeY` | `int` | 放置尺寸 |
| `rotated` | `bool` | 旋转 |
| `buildingName` | `string` | 建筑名 |
| `category` | `string` | 分类 |

**方法**：`SaveFromSystem(Dictionary<Vector2Int, GameObject>)`（读 `BuildingDataHolder`）/ `HasData` / `SaveToFile` / `LoadFromFile` / `HasSaveFile`。

> ⚠️ 提示：`rotated` 由 `placedSize != data.size` 推断，非方形建筑旋转时可能误判；`category` 存 string 建议改 int。

---

## 13. 编辑器工具

### 13.1 `GridMapConfigWindow` — `Editor/GridMapConfigWindow.cs`

**类型**：`EditorWindow` · 菜单：`Tools/GridMap/配置工具`

8 个 Tab 页：初始化 / 地形 / 地貌贴图 / 资源 / 建筑 / 数据 / 模板 / 调试。

**关键行为**：
- `AutoInitAll()`：建目录 → `AutoInitConfigs`（创建全部 SO）→ `AutoInitBuildings`（7 个默认建筑，含 `categoryName`）→ `AutoInitResources`（树/石头）→ `AutoInitScene`（创建 GridMapRoot + 全部场景对象，**全部用 SerializedObject 接线**）→ `GridMapCodeGenerator.Generate()`。
- `AutoInitScene()`：创建 `GridMapRoot`（挂 `GridMapSceneRefs`）+ Terrain/TerrainGenerator/TerrainEditor/Main Camera/ResourceScatterer/BuildingSystem/GameUI/Directional Light/GameManager，并填充 SceneRefs 全部字段。
- `GenerateTerrainPreview()`：用公开 setter（`SetTerrainData/SetBiomeRegistry`）替代反射。
- `ClearTerrainPreview()`：用 `mesh.Clear()` + `rs.Clear()/ResetResourceParent()` + `bs.ClearAllBuildings()` 替代反射。
- 数据 Tab：地图/建筑 JSON 存档的保存按钮（用 `GridMapSceneRefs.Find()` 找组件）。
- 调试 Tab：`DebugOverlayView` 图层应用 + 生成报告展示。

> 重构后**零反射**：所有私有字段注入用 `SerializedObject`，场景对象查找用 `GridMapSceneRefs`。

### 13.2 `GridMapSetupMenu` — `Editor/GridMapSetupMenu.cs`

**类型**：`static class` · 菜单：
- `Tools/GridMap/一键安装运行时系统` — 创建 ResourceInventory/HarvestSystem/Economy/Citizen/DayNightCycle/Survival 并**用 SerializedObject 接线到 GameManager**（重构后无 `SetPrivateField` 反射）。
- `Tools/GridMap/创建默认配方资产` — 5 个配方（含 `outputTypeNames/inputTypeNames`）。
- `Tools/GridMap/配置建筑成本与配方` — 给 7 个建筑配成本/配方/工人。

### 13.3 `GridMapCodeGenerator` — `Editor/GridMapCodeGenerator.cs`

**类型**：`static class` · 菜单：`Tools/GridMap/Generate Static Code`

扫描 `Assets/GridMapConfig/` 生成 `Runtime/Generated/GridMapGenerated.cs`：
- 资产路径常量（`ConfigPath` 等，带 `// exists` 注释）。
- `BuildingPaths / ResourcePaths / RecipePaths` 数组。
- `BiomeIds / ResourceIds / CategoryIds`（中文常量名，如 `BiomeIds.草地`）。
- `BuildingNames`（英文常量，如 `BuildingNames.House`）。

**SanitizeIdentifier**：中文/特殊字符转合法 C# 标识符。

**怎么改**：配置资产增删后重新运行此工具；生成的常量供运行时引用（**替代硬编码 ID**）。

---

## 14. 测试

`Tests/`（EditMode，引用 `GridMapModule.Tests.asmdef`）：

| 文件 | 覆盖 |
|---|---|
| `TerrainGeneratorTests.cs` | 生成后 IsGenerated、尺寸匹配、GetBiomeId 有效、越界判断、SetTerrainData 覆盖 |
| `BuildingSystemTests.cs` | StartPlacement/CancelPlacement 状态、ClearAllBuildings、字典/集合非空 |
| `SaveLoadTests.cs` | MapDataSO.HasData、SaveFromGenerator、BuildingSaveDataSO 序列化往返 |

运行：`Unity -batchmode -runTests -testPlatform editmode` 或 Test Runner 窗口。

---

## 15. 系统关联图与数据流

### 15.1 运行时依赖

```
                        ┌─────────────────────────────┐
                        │  GridMapSceneRefs (中央引用) │
                        └─────────────┬───────────────┘
        ┌──────────┬──────────┬───────┴───────┬──────────┬──────────┐
        ▼          ▼          ▼               ▼          ▼          ▼
  TerrainGenerator   TerrainMesh   TerrainEditor   BuildingSystem  ResourceScatterer  GridMapRuntime
        │              │              │               │   │             │
        │              │              │               │   ▼             ▼
        │              │              │               │  EconomySystem   ResourceHarvest
        │              │              │               │   │
        │              │              │               ▼   ▼
        │              │              └──► GameUI ◄── CitizenSystem
        │              ▼                                 │
        └────► WorldGenerationContext ◄── 11 Services     ▼
                    (16 阶段)                          SurvivalSystem ◄── DayNightCycle
                                                              │
                                                              ▼
                                                         GameManager (Start 编排)
```

### 15.2 生成数据流（单向）

```
TerrainConfigSO ─┐
BiomeRegistrySO ─┼─► WorldGenerationContext ─► [各 Service 依次写入 Model] ─► TerrainCell Grid ─► TerrainMeshGenerator ─► 渲染
ResourceNodeSO ──┤        ▲ 读取/写入                 │
BuildingDataSO ──┘        └──────────────────────────┘
```

### 15.3 存档流

```
运行时状态 ──► RuntimeModificationLayer ──► SavePatchLayer ──► gridmap_savepatch.json (persistentDataPath)
地图快照 ──► MapDataSO ──► gridmap_mapdata.json
建筑列表 ──► BuildingSaveDataSO ──► gridmap_buildings.json
```

---

## 16. 扩展与自定义开发指南

### 16.1 新增一种资源类型

1. 配置窗口「资源」页 →「+ 添加资源类型」（注册表）。
2.「+ 新建资源 SO」→ 设 `displayName`（=注册表名）、`validBiomes`、`density`、`prefab`。
3. `Tools/GridMap/Generate Static Code` → `GridMapGenerated.ResourceIds.新资源` 可引用。
4. 若需配方产出该资源：创建 `ProductionRecipeSO`，填 `outputTypeIds/outputTypeNames`。
5. UI 资源栏自动显示（从 registry 读取）。

### 16.2 新增一种建筑

1. Create > GridMap > Building Data；设 `buildingName`、`categoryName`（=注册表分类名）、`size`、`prefab`、`costTypeIds/costAmounts`、`zoneRule`、`availableRecipes`、`maxWorkers`。
2. 加到 `GridMapConfigSO.buildings` 数组。
3. 重新 `AutoInitScene` 或手动把 prefab 挂到 BuildingSystem 的 `availableBuildings`。
4. 代码生成后 `GridMapGenerated.BuildingNames.X` 可引用。

### 16.3 新增地貌

配置窗口「地貌贴图」页 →「+ 添加地貌」，设高度/湿度阈值与优先级（数值冲突时按 priority 匹配），可拖 `customTexture`。**注意**：新增地貌 ID 会插入注册表末尾，已有 SO 的 `requiredBiomes` 引用的是 ID，改动顺序前请先确认（推荐用名称匹配的新代码风格）。

### 16.4 自定义地形外观

- 每地貌贴图：`BiomeDef.customTexture`。
- 全局清晰度：`BiomeTextureConfigSO.pixelsPerCell`。
- 地形材质/水色：`TerrainMeshGenerator` 上改（chunk 网格顶点色）。

### 16.5 替换生成算法

- 噪声：改 `NoiseGenerator.GenerateNoiseMap`。
- 河流：改 `RiverGenerator` 雕刻常量。
- 湖泊：改 `LakeService`。
- 区域适宜性：改 `ZoneSuitabilityService`。
- 质量门槛：改 `ValidationService` 的警告阈值与扣分表。

### 16.6 开发约定（必须遵守）

1. **禁止 `System.Reflection`** — 用 `[SerializeField]` + `SerializedObject`，或 `GridMapGenerated` 常量。
2. **禁止运行时 `FindObjectOfType`** — 用 `GridMapSceneRefs` 或序列化引用。
3. **禁止硬编码类型 ID** — 逻辑用名称匹配（`categoryName == "住房"`）或 registry 查询。
4. **禁止硬编码 UI 像素判断** — 用 `EventSystem.IsPointerOverGameObject()`。
5. 新配置资产加入后**重新生成静态代码**。
6. 修改后必须通过编译门禁（`compile_and_validate` 0 error）并跑 EditMode 测试。

### 16.7 性能提示

- 大图（≥1024）：`ResourceScatterer` LOD 参数调大（`lodFarDistance`）、`chunkSize` 调大。
- `CitizenSystem.CalculateHousingCapacity` 每周期 `FindObjectsOfType` — 大图建议改为注册/缓存机制。
- `GameUI` IMGUI 在高频更新下开销大 — 生产项目建议迁移 uGUI。
- 存档 JSON 对大图偏大 — 建议二进制序列化。

---

*文档生成日期：2026-08-04 · 对应提交：96daa9a（重构）+ 0adf523（README）+ c6b9cc2（根 README）*
