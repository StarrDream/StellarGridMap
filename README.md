# StellarGridMap 🌍

**网格生存建造地图** — 一个基于 Unity URP 的 3D 网格建造 / 生存经营游戏框架，核心能力打包为可复用插件 **[GridMap Module](Assets/Plugins/GridMapModule/README.md)**。

> 玩法定位：俯视角 2.5D 生存城市建造（survival city-builder）。程序化生成地形 → 采集资源 → 建造建筑 → 发展经济 → 人口增长 → 抵御威胁。

---

## 🎮 项目概览

| | |
|---|---|
| **引擎** | Unity 2022.3.62f3c1 (Tuanjie) |
| **渲染管线** | URP 14.0.12 |
| **项目类型** | 3D 网格建造 / 生存经营 |
| **核心插件** | [`Assets/Plugins/GridMapModule/`](Assets/Plugins/GridMapModule/) |
| **许可证** | MIT |

### 核心玩法循环

```
🌍 程序化地形生成 → 🌳 采集资源(树/石) → 🏠 建造建筑(住房/农场/伐木场...)
→ ⚙️ 生产经济(配方/工人) → 👥 人口增长 → 🌗 昼夜循环 → ⚔️ 生存威胁
```

---

## 🚀 运行项目

1. 用 **Unity 2022.3.62f3c1** 打开项目
2. 打开场景 `Assets/Scenes/3D.unity`
3. 菜单 **`Tools > GridMap > 配置工具`** → 点击 **「🚀 一键初始化全部」**
4. 「地形」页 → **「🌱 生成地形预览」**
5. 按 **Play** 进入游戏

---

## 🧩 核心系统

| 系统 | 说明 | 位置 |
|---|---|---|
| **地形生成** | 16 阶段 MSV 管线，Perlin 噪声 + 河流/湖泊雕刻 | `Runtime/Terrain/` `Runtime/Generation/` |
| **地貌系统** | 高度+湿度双阈值判定，10 种默认地貌，寻路成本 | `Runtime/Terrain/` |
| **地形编辑** | 5 种笔刷（抬高/降低/平整/平滑/水域） | `Runtime/Terrain/TerrainEditorSystem.cs` |
| **建筑系统** | 多格放置、旋转、落差限制、5 种区域规则 | `Runtime/Building/` |
| **资源采集** | 点击采集、GPU Instancing + LOD、程序化模型 | `Runtime/Terrain/ResourceScatterer.cs` |
| **经济系统** | 生产配方、工人分配、仓储加成 | `Runtime/Economy/` |
| **居民生存** | 人口增长、住房、食物消耗、威胁/健康 | `Runtime/Citizens/` `Runtime/Survival/` |
| **昼夜循环** | 时间推进、光照渐变、3 档速度 | `Runtime/Time/` |
| **存档系统** | 地图 + 建筑 JSON 存档（运行时） | `Runtime/Data/` |
| **配置工具** | 可视化 EditorWindow + 一键初始化 + 代码生成 | `Editor/` |

---

## 📚 文档

| 文档 | 说明 |
|---|---|
| [**插件完整文档 (中文)**](Assets/Plugins/GridMapModule/README.md) | 安装、快速开始、自定义资产、公开 API |
| [**Plugin Documentation (English)**](Assets/Plugins/GridMapModule/README_EN.md) | English version |
| [**管线设计文档**](Assets/Survival_Building_Management_World_Generation_Pipeline.md.md) | MSV 架构、16 阶段管线详细设计 |

---

## 🎨 自定义能力（无需改代码）

- **地形贴图** — 每个地貌 SO 拖入自己的 Texture2D
- **建筑模型** — 建筑 SO 的 `prefab` 字段拖入自己的 3D 模型
- **散落资源** — 资源 SO 的 `prefab` 字段拖入树木/石头/矿脉模型
- **新地貌 / 新资源类型 / 新建筑分类** — 配置窗口可视化添加，ID 自动递增
- **生产配方** — 创建 `ProductionRecipeSO` 并挂到建筑上

> 所有自定义资产变更后运行 **`Tools > GridMap > Generate Static Code`** 刷新静态常量（运行时零反射）。

---

## 🧭 技术亮点

- ✅ **零运行时反射** — 所有接线走 `[SerializeField]` + 编辑器代码生成
- ✅ **零 `FindObjectOfType`（运行时）** — 通过 `GridMapSceneRefs` 缓存
- ✅ **零硬编码类型 ID** — 逻辑按注册表名称匹配
- ✅ **MSV 管线架构** — Model / Service / View 分离
- ✅ **单元测试** — `Tests/` 下 EditMode 测试

---

## 📁 仓库结构

```
StellarGridMap/
├── Assets/
│   ├── Scenes/               # 场景 (3D.unity)
│   ├── GridMapConfig/        # 可配置资产 (地貌/建筑/资源/配方)
│   ├── ScriptableObjects/    # 数据资产
│   ├── Plugins/GridMapModule/   # ★ 核心插件（可独立分发）
│   └── Settings/             # URP 设置
├── Packages/
├── ProjectSettings/
└── CODELY.md                 # 项目开发备忘录
```

---

## ❤️ 致谢 / 许可

MIT License — 自由使用于商业与非商业项目。欢迎 Star ⭐ 与 Issue 反馈。
