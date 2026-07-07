# GridMap Module

通用网格生存建造地图模块。支持任何同类型游戏项目直接导入使用。

## 安装

将 `Assets/Plugins/GridMapModule/` 复制到你的项目中即可。

## 快速开始

1. 菜单 `Tools/GridMap/配置工具` 打开配置窗口
2. 点击「一键初始化全部」自动创建所有配置和场景对象
3. 切换到「地形」页点「生成地形预览」
4. 按 Play 进入游戏

## 功能

- **地形生成**：多倍频 Perlin 噪声，64×64 到 8192×8192 地图
- **6 种预设**：山谷/平原/水世界/岛屿/山脉/大陆
- **河流生成**：自动追踪高地到海洋
- **起始区域**：地图中心自动平整
- **分布倾向**：水域/山脉/平坦度可调
- **地形编辑**：5 种笔刷（抬高/降低/平整/平滑/水域）
- **网格线**：全局/局部/关闭三态，颜色粗细可调
- **资源散布**：GPU Instancing 渲染，支持自定义预制体
- **建筑系统**：多格建筑，旋转，落差限制
- **建造区域规则**：任一匹配/排除/水域/邻水/全部匹配
- **寻路阈值**：每种地貌的通行成本可配置
- **数据存储**：运行时 JSON 保存/加载
- **配置化**：所有参数通过 ScriptableObject 配置
- **EditorWindow**：可视化配置工具

## 公开 API

```csharp
// 获取模块实例
var module = FindObjectOfType<GridMapRuntime>() as IGridMapModule;

// 生成地形
module.GenerateTerrain(config.terrainConfig);

// 查询
var type = module.GetTerrainAt(x, y);
bool canBuild = module.CanBuildAt(x, y, allowedTypes);

// 建筑
module.PlaceBuilding(building, pos, rotated);
module.RemoveBuilding(pos);

// 资源
module.ScatterResources();
module.ClearResources();

// 存档
module.SaveMapData().SaveToFile();
module.SaveBuildings().SaveToFile();
```

## 目录结构

```
GridMapModule/
├── Runtime/
│   ├── Config/          # 配置 SO
│   ├── Data/            # 数据存储 SO
│   ├── Terrain/         # 地形系统
│   ├── Building/        # 建筑系统
│   ├── Camera/          # 相机
│   ├── UI/              # IMGUI
│   ├── IGridMapModule.cs
│   └── GridMapRuntime.cs
├── Editor/
│   └── GridMapConfigWindow.cs
├── package.json
└── README.md
```
