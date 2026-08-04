# GridMap Module

**通用网格生存建造地图插件** — 面向任何同类 3D 网格建造/经营游戏的即插即用模块。

内置完整的地形生成、地形编辑、建筑放置、资源采集、生产经济、居民生存与昼夜循环系统。所有内容均可通过 ScriptableObject 配置，无需改代码即可替换为自己的美术资产。

---

## ✨ 特性一览

| 系统 | 能力 |
|---|---|
| 🏔 **地形生成** | 16 阶段 MSV 生成管线；多倍频 Perlin 噪声；64×64 ~ 8192×8192 地图 |
| 🌊 **水系统** | 河流自动追踪、湖泊雕刻、水域/陆地主模式切换、水距离图 |
| 🖌 **地形编辑** | 5 种笔刷（抬高/降低/平整/平滑/水域）、网格线覆盖 |
| 🗺 **地貌系统** | 高度+湿度双阈值判定，10 种默认地貌，寻路成本可配置 |
| 🏠 **建筑系统** | 多格建筑、旋转、落差限制、5 种建造区域规则、经济成本 |
| 🌳 **资源系统** | 程序化网格/自定义预制体，GPU Instancing + LOD 分块加载 |
| ⚙️ **经济系统** | 生产配方、输入/输出资源、工人分配、仓储容量加成 |
| 👥 **居民系统** | 人口增长、住房分配、食物消耗、劳动力 |
| 🌗 **昼夜循环** | 时间推进、光照/环境色渐变、3 档速度 |
| 💾 **存档系统** | 地图数据 + 建筑数据 JSON 保存/加载（运行时） |
| 🧰 **编辑器工具** | 可视化配置窗口、一键初始化、静态代码生成 |

---

## 📦 安装

### 方式一：复制目录（推荐）

将 `Assets/Plugins/GridMapModule/` 整个文件夹复制到你的项目 `Assets/` 下即可。

### 方式二：UPM 包

`package.json` 已就绪，可通过 Git URL 或本地路径安装：

```json
// Packages/manifest.json
"dependencies": {
    "com.gridmap.module": "https://github.com/StarrDream/StellarGridMap.git#path=Assets/Plugins/GridMapModule"
}
```

**要求**：Unity 2022.3+，URP 14.0+（`com.unity.render-pipelines.universal`）。

---

## 🚀 快速开始（30 秒接入）

1. 打开菜单 **`Tools > GridMap > 配置工具`**
2. 点击 **「🚀 一键初始化全部」** — 自动创建所有配置资产 + 场景对象 + 静态代码
3. 切到 **「地形」页**，点击 **「🌱 生成地形预览」**
4. 按 **Play** 进入游戏

> 初始化完成后，配置资产生成在 `Assets/GridMapConfig/`，场景对象挂在 `GridMapRoot` 下。

---

## 🎨 自定义你的资产（无需改代码）

### 1. 地形贴图

打开 `Assets/GridMapConfig/BiomeTextureConfig.asset`（或配置窗口「地貌贴图」页）：

- 每个地貌（草地/森林/沙地...）有独立的 `customTexture` 字段
- **拖入你自己的 Texture2D** 即替换该地貌的贴图；留空则自动生成程序化纹理
- 调整每格像素 `pixelsPerCell` 控制贴图清晰度

### 2. 建筑模型

打开任一建筑 SO（如 `Assets/GridMapConfig/Buildings/House.asset`）：

- **`prefab` 字段**：拖入你自己的 3D Prefab（FBX + 材质 + Collider），放置时自动实例化
- 未设置 prefab 时回退为程序化方块（用 `color`/`height` 控制外观）
- `size` 控制占格大小，`maxSlopeDiff` 控制允许的地形落差
- `categoryName` / `zoneRule` / `requiredBiomes` 控制建造规则

### 3. 散落资源（树木/石头/矿脉...）

打开资源 SO（如 `Assets/GridMapConfig/Resources/Tree.asset`）：

- **`prefab` 字段**：拖入自己的资源模型，散布时自动提取 Mesh + Material
- 无 prefab 时用 `proceduralMeshType`（0=树 / 1=石）生成程序化模型
- `density` 控制密度，`validBiomes` 控制分布地貌，`minHeight/maxHeight` 控制缩放范围
- 想要新资源类型：配置窗口「资源」页 →「+ 新建资源 SO」

### 4. 新地貌 / 新建筑分类 / 新资源类型

在配置窗口对应的注册表页可视化添加：
- 地貌 ID、资源类型 ID、建筑分类 ID **自动递增，无需手动分配**
- 运行时逻辑按**名称**匹配（如"住房""仓库"），改 ID 顺序不会失效
- 添加后点击 **「⚙ 生成静态代码」** 刷新常量

### 5. 生产配方

创建 `ProductionRecipeSO`（菜单 `Assets > Create > GridMap > Production Recipe`）：

- 配置输入/输出资源、数量、耗时、工人需求
- 在建筑 SO 的 `availableRecipes` 数组中引用

---

## 📖 公开 API

```csharp
using GridMap.Module;

// 获取模块实例
var module = FindObjectOfType<GridMapRuntime>() as IGridMapModule;

// ─── 地形 ───
module.GenerateTerrain(config.terrainConfig);
int biome = module.GetBiomeAt(x, y);
bool canBuild = module.CanBuildAt(x, y, allowedBiomes);

// ─── 地图数据 ───
module.SaveMapData().SaveToFile();                       // 存到 persistentDataPath
module.LoadMapData(MapDataSO.LoadFromFile());            // 读档

// ─── 建筑 ───
module.PlaceBuilding(building, pos, rotated);
module.RemoveBuilding(pos);
var all = module.GetAllBuildings();                      // 查询所有建筑
module.SaveBuildings().SaveToFile();
module.LoadBuildings(BuildingSaveDataSO.LoadFromFile());

// ─── 资源 ───
module.ScatterResources();
module.ClearResources();

// ─── 配置 ───
var config = module.GetConfig();
module.ApplyConfig(newConfig);
```

更多查询接口（`TerrainGenerator` 直接暴露）：

```csharp
var terrain = FindObjectOfType<GridMap.Terrain.TerrainGenerator>();
terrain.GetBiomeId(x, y);           // 地貌 ID
terrain.IsWater(x, y);              // 是否水域
terrain.GetHeight(x, y);            // 高度 [0,1]
terrain.IsBuildableCell(x, y);      // 语义可建造掩码
terrain.GetPathfindingCost(x, y);   // 寻路成本
terrain.Context;                    // 完整生成上下文（16 阶段数据）
```

---

## ⚙️ 静态代码生成

运行时**零反射**。编辑器通过 `Tools > GridMap > Generate Static Code` 扫描配置资产，生成 `Runtime/Generated/GridMapGenerated.cs`：

```csharp
GridMapGenerated.BiomeRegistryPath;        // 资产路径常量
GridMapGenerated.BuildingPaths;            // 建筑路径数组
GridMapGenerated.BiomeIds.草地;             // 地貌 ID 常量
GridMapGenerated.ResourceIds.树木;          // 资源类型 ID 常量
GridMapGenerated.CategoryIds.住房;          // 建筑分类 ID 常量
GridMapGenerated.BuildingNames.House;      // 建筑名称常量
```

配置变更后重新生成即可，改注册表顺序/增删条目不会导致运行时静默失效。

---

## 🏗 架构

```
GridMapModule/
├── Runtime/
│   ├── Config/          # 配置 ScriptableObject
│   ├── Data/            # 存档数据 SO (JSON 序列化)
│   ├── Terrain/         # 地形生成/编辑/Mesh/资源散布
│   ├── Building/        # 网格建筑放置系统
│   ├── Economy/         # 采集/生产/库存
│   ├── Citizens/        # 人口与住房
│   ├── Survival/        # 威胁/健康/游戏结束
│   ├── Time/            # 昼夜循环
│   ├── Camera/          # 俯视角相机
│   ├── Selection/       # 网格框选
│   ├── UI/              # IMGUI 游戏面板
│   ├── Generation/      # 16 阶段 MSV 生成管线
│   ├── Generated/       # 自动生成的静态代码（勿手改）
│   ├── GridMapSceneRefs.cs   # 场景引用缓存
│   ├── IGridMapModule.cs     # 公开接口
│   └── GridMapRuntime.cs     # 运行时入口
├── Editor/
│   ├── GridMapConfigWindow.cs    # 配置窗口
│   ├── GridMapSetupMenu.cs       # 一键安装菜单
│   └── GridMapCodeGenerator.cs   # 静态代码生成器
├── Tests/                # 单元测试 (EditMode)
├── package.json
└── README.md / README_EN.md
```

---

## 🧭 设计原则

- **零运行时反射** — 所有接线走 `[SerializeField]` + 编辑器 `SerializedObject`，或用生成的静态常量
- **零 `FindObjectOfType`（运行时）** — 通过 `GridMapSceneRefs` 缓存或序列化引用
- **零硬编码 UI 像素判断** — 统一用 `EventSystem.IsPointerOverGameObject()`
- **零硬编码类型 ID** — 逻辑按注册表名称匹配，注册表可自由增删
- **MSV 管线架构** — Model（纯数据）/ Service（无状态静态）/ View（调试覆盖层）

---

## 📄 许可证

MIT License（随包附送）。欢迎用于商业项目。

---

## ❓ 常见问题

**Q: 初始化后 Play 没反应？**
先点「地形」页的「生成地形预览」，确认 Scene 视图中生成了地形 Mesh。

**Q: 我添加了新的地貌/资源/建筑，代码里怎么引用？**
运行 `Tools > GridMap > Generate Static Code`，新类型会自动成为 `GridMapGenerated` 中的常量。

**Q: 支持 2D Tilemap 项目吗？**
不支持。本模块基于 3D 网格（XZ 平面）设计。2D 项目请考虑 Tilemap 方案。

**Q: 存档存在哪里？**
`Application.persistentDataPath`，文件名 `gridmap_mapdata.json` / `gridmap_buildings.json`。
