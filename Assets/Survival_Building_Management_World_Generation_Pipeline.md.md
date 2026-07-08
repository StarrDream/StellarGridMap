# 生存建造 / 模拟经营通用世界生成系统管线流程设计文档

## 版本

```text
Document Version: 0.1
Target Engine: Unity
Target Game Type: Survival Building / Management Simulation
Architecture: MSV
Runtime Reflection: Forbidden
Network Model: Server Authoritative Optional
```

---

# 1. 文档目标

本文档定义一套面向 **生存建造** 与 **模拟经营** 游戏的通用程序化世界生成管线。

该系统目标不是单纯生成“好看的地形”，而是生成一套可被以下系统稳定消费的 **世界语义数据底盘**：

```text
地形系统
建造系统
资源系统
经营区域系统
农业系统
道路 / 物流系统
AI 导航系统
风险 / 灾害系统
存档系统
Chunk Streaming 系统
联机服务端验证系统
```

---

# 2. 产品定位

## 2.1 系统定位

```text
Procedural World Framework for Survival Building & Management Simulation
```

中文定位：

```text
面向生存建造与模拟经营游戏的程序化世界生成框架
```

## 2.2 目标用户

```text
Unity 生存建造游戏开发者
Unity 模拟经营游戏开发者
沙盒经营游戏开发者
殖民地模拟游戏开发者
农场 / 城镇 / 工业经营游戏开发者
```

## 2.3 核心价值

```text
用同一套管线，通过不同配置生成适配不同项目的经营型世界底盘。
```

例如：

```text
荒野生存
岛屿生存
殖民地经营
农场经营
工业经营
城镇建造
灾后重建
```

---

# 3. 设计原则

## 3.1 数据驱动

所有生成行为都应由配置驱动。

```text
WorldProfile
TerrainProfile
WaterProfile
BiomeProfile
ResourceEconomyProfile
BuildingProfile
ZoneProfile
RoadProfile
RiskProfile
ValidationProfile
RuntimeProfile
```

运行时禁止把具体游戏规则硬编码在生成逻辑中。

---

## 3.2 MSV 架构

系统必须遵循 MSV：

```text
Model：负责数据存储
Service：负责生成逻辑并修改 Model
View：负责表现和调试可视化
```

禁止 View 承载生成规则或玩法判断。

---

## 3.3 组件模式

所有运行时业务结构优先采用组件模式。

```text
一个组件只负责一个明确职责
组合优于继承
避免巨型 Manager
```

---

## 3.4 可复现

地图生成必须可复现。

必须支持：

```text
WorldSeed
StageSeed
ConfigVersion
PipelineVersion
GenerationReport
```

禁止在生成逻辑中直接使用不可控随机源。

---

## 3.5 运行时禁止反射

运行时业务逻辑禁止反射。

推荐方式：

```text
Editor 使用反射扫描扩展类型
Editor 生成静态注册代码
Runtime 使用 Generated Registry 执行
```

---

## 3.6 服务端权威可扩展

如果用于联机项目：

```text
服务端维护权威世界状态
客户端只发送操作请求
服务端验证后修改 Model
服务端通过显式协议事件广播结果
```

禁止信任客户端生成资源、建筑或地形修改结果。

---

# 4. 系统总览

## 4.1 总体管线

```text
01. WorldProfile 加载
    ↓
02. 生成上下文初始化
    ↓
03. 基础地形高度生成
    ↓
04. 地块 / 区域结构生成
    ↓
05. 水源系统生成
    ↓
06. 坡度与可建造性分析
    ↓
07. 局部平整与地块修整
    ↓
08. 语义 Mask 生成
    ↓
09. 经营区域适宜性分析
    ↓
10. Biome / 地表类型分配
    ↓
11. 资源生产链分布
    ↓
12. 道路 / 物流候选网络生成
    ↓
13. 建筑放置规则数据生成
    ↓
14. 风险 / 灾害 / 污染区域生成
    ↓
15. 导航 / 碰撞 / Chunk 数据构建
    ↓
16. 验证报告与调试图导出
```

---

## 4.2 核心输出

```text
HeightMap
SlopeMap
WaterMask
WaterDistanceMap
TerrainTypeMap
BuildableMask
FlattenCostMap
ZoneSuitabilityMap
BiomeMap
ResourceDensityMap
ResourceNodeMap
RoadCandidateMap
BuildingSuitabilityMap
RiskMap
NavigationMask
ChunkData
GenerationReport
DebugTextureSet
```

---

# 5. 核心数据模型

## 5.1 Terrain Data

```text
HeightMap
SlopeMap
NormalMap
TerrainTypeMap
TerrainCostMap
```

用途：

```text
地形显示
坡度判断
建筑放置
AI 移动成本
资源生成条件
```

---

## 5.2 Water Data

```text
WaterMask
RiverMask
LakeMask
PondMask
WaterDistanceMap
WaterAccessMap
FloodRiskMap
```

用途：

```text
饮水
农业
钓鱼
工业用水
洪水风险
水边生态资源
```

---

## 5.3 Building Data

```text
BuildableMask
BlockedMask
FlattenCostMap
FoundationCostMap
FootprintOccupancyMap
BuildingSuitabilityMap
```

用途：

```text
判断建筑能否放置
计算地基成本
判断是否需要平整
判断建筑是否阻挡导航
```

---

## 5.4 Zone Data

```text
ResidentialSuitabilityMap
AgricultureSuitabilityMap
IndustrialSuitabilityMap
StorageSuitabilityMap
CommerceSuitabilityMap
ExpansionScoreMap
RestrictedZoneMap
```

用途：

```text
住宅区选址
农业区选址
工业区选址
仓储区选址
扩张方向推荐
禁建区域判断
```

---

## 5.5 Resource Data

```text
ResourceDensityMap
ResourceNodeMap
RenewableResourceMap
OreDepositMap
ForestDensityMap
SoilQualityMap
FertilityMap
```

用途：

```text
资源采集
生产链输入
农业产出
林业产出
矿业产出
资源再生
```

---

## 5.6 Road / Logistics Data

```text
RoadCandidateMap
PathCostMap
LogisticsCostMap
ConnectionGraph
BridgeCandidateMap
WarehouseCandidateMap
```

用途：

```text
道路生成
物流距离估算
AI 寻路成本
仓库选址
区域连接
```

---

## 5.7 Risk Data

```text
DangerZoneMap
PollutionSensitivityMap
FloodRiskMap
FireRiskMap
DiseaseRiskMap
WildAnimalRiskMap
TemperatureStressMap
```

用途：

```text
灾害生成
危险区控制
污染传播
火灾风险
疾病风险
动物威胁
环境压力
```

---

## 5.8 Runtime Data

```text
ChunkData
ChunkStreamingIndex
RuntimeModificationLayer
SavePatchLayer
NavMeshData
CollisionData
```

用途：

```text
分块加载
玩家修改
存档恢复
服务端权威状态
导航和碰撞
```

---

# 6. 配置体系设计

## 6.1 WorldProfile

WorldProfile 是总入口，用于组织所有配置。

```text
WorldProfile
- ProfileId
- DisplayName
- WorldSize
- ChunkSize
- Resolution
- SeedPolicy
- PipelineProfile
- TerrainProfile
- WaterProfile
- BiomeProfile
- ResourceEconomyProfile
- BuildingProfile
- ZoneProfile
- RoadProfile
- RiskProfile
- ValidationProfile
- RuntimeProfile
```

---

## 6.2 PipelineProfile

PipelineProfile 决定执行哪些阶段以及顺序。

```text
PipelineProfile
- StageList
- StageEnabled
- StageOrder
- StageSeedOffset
- StageDebugEnabled
```

示例：

```text
HeightGenerationStage
RegionPartitionStage
WaterGenerationStage
BuildableAnalysisStage
TerrainFlattenStage
SemanticMaskStage
ZoneSuitabilityStage
BiomeAssignmentStage
ResourceScatterStage
RoadCandidateStage
BuildingRuleStage
RiskGenerationStage
ChunkBuildStage
ValidationStage
```

---

## 6.3 TerrainProfile

```text
TerrainProfile
- NoiseLayers
- HeightCurve
- SeaLevel
- MaxSlopeForBuild
- FlattenPolicy
- TerrainTypeRules
- DesignerMaskReferences
```

---

## 6.4 WaterProfile

```text
WaterProfile
- RiverEnabled
- LakeEnabled
- PondEnabled
- CoastEnabled
- WaterSourceDensity
- MinWaterDistanceFromSpawn
- MaxWaterDistanceFromSpawn
- FarmingWaterRange
- FloodRiskPolicy
```

---

## 6.5 BiomeProfile

```text
BiomeProfile
- BiomeDefinitions
- TemperatureRules
- MoistureRules
- SoilRules
- BiomeBlendRules
- SurfaceRules
```

---

## 6.6 ResourceEconomyProfile

```text
ResourceEconomyProfile
- ResourceDefinitions
- ResourceSpawnRules
- RenewableRules
- DepositRules
- ProductionTags
- EarlyGameResourceRules
- MidGameResourceRules
- LateGameResourceRules
- ResourceBudgetPerChunk
```

---

## 6.7 BuildingProfile

```text
BuildingProfile
- BuildingDefinitions
- PlacementRules
- FootprintRules
- FlattenRules
- RoadConnectionRules
- UtilityConnectionRules
- PollutionRules
- ComfortRules
```

---

## 6.8 ZoneProfile

```text
ZoneProfile
- ZoneDefinitions
- ZoneSuitabilityRules
- ZoneConflictRules
- ExpansionRules
- SettlementAnchorRules
```

---

## 6.9 RoadProfile

```text
RoadProfile
- RoadEnabled
- RoadGenerationMode
- RoadCostRules
- RoadWidth
- RoadSlopeLimit
- ConnectWaterCrossing
- BridgeCandidateRules
- LogisticCostRules
```

---

## 6.10 RiskProfile

```text
RiskProfile
- WildAnimalRisk
- FloodRisk
- FireRisk
- PollutionRisk
- DiseaseRisk
- TemperatureStress
- DisasterZoneRules
```

---

## 6.11 ValidationProfile

```text
ValidationProfile
- MinBuildableAreaRatio
- MinEarlyResourceCount
- MaxEarlyResourceDistance
- MinWaterAccessScore
- MinAgricultureArea
- MaxBlockedAreaRatio
- MaxUnreachableResourceRatio
- MinExpansionArea
```

---

## 6.12 RuntimeProfile

```text
RuntimeProfile
- ChunkStreamingEnabled
- RuntimeModificationEnabled
- SavePatchEnabled
- ServerAuthorityEnabled
- ObjectPoolingEnabled
- DebugOverlayEnabled
```

---

# 7. 管线阶段详细设计

---

# 7.1 阶段 01：WorldProfile 加载

## 目标

加载世界生成配置，构建统一生成入口。

## 输入

```text
WorldProfile
WorldSeed
ConfigVersion
```

## 处理

```text
校验 Profile 是否完整
校验 Stage 是否可用
校验配置版本
生成 StageSeed 列表
创建 GenerationReport
```

## 输出

```text
LoadedWorldProfile
StageSeedTable
GenerationReport
```

## 失败条件

```text
WorldProfile 为空
必需 Profile 缺失
Pipeline 阶段为空
ChunkSize 非法
Resolution 非法
```

---

# 7.2 阶段 02：生成上下文初始化

## 目标

创建生成全局上下文，分配核心 Model。

## 输出

```text
WorldGenerationContext
HeightFieldModel
SemanticMaskModel
ResourceModel
BuildingModel
ZoneModel
RuntimeWorldModel
```

## 要求

```text
所有 Model 只存数据
所有 Service 后续通过 Context 访问 Model
Context 不承载具体生成规则
```

---

# 7.3 阶段 03：基础地形高度生成

## 目标

生成基础 HeightMap。

## 输入

```text
TerrainProfile
WorldSeed
StageSeed
```

## 处理

```text
多层噪声叠加
高度曲线映射
大陆 / 边界 Mask
基础平滑
海平面处理
```

## 输出

```text
HeightMap
TerrainTypeCandidateMap
```

## 调试图

```text
Debug_HeightMap
Debug_BaseNoise
```

---

# 7.4 阶段 04：地块 / 区域结构生成

## 目标

生成地图区域结构，为经营和建造提供空间基础。

## 处理

```text
区域划分
地块中心点生成
平原 / 森林 / 山地 / 水域候选区划分
初始安全区候选
扩张方向候选
```

## 输出

```text
RegionMap
PlotMap
ExpansionCandidateMap
SpawnCandidateMap
```

---

# 7.5 阶段 05：水源系统生成

## 目标

生成水体与水源相关 Mask。

## 处理

```text
湖泊生成
池塘生成
河流候选
水体边缘平滑
水源距离计算
农业供水范围计算
洪水风险初始计算
```

## 输出

```text
WaterMask
RiverMask
LakeMask
PondMask
WaterDistanceMap
WaterAccessMap
FloodRiskMap
```

---

# 7.6 阶段 06：坡度与可建造性分析

## 目标

分析地形是否适合建造。

## 输入

```text
HeightMap
WaterMask
TerrainProfile
BuildingProfile
```

## 处理

```text
计算 SlopeMap
计算 NormalMap
排除水体
排除极端坡度
排除阻挡地形
计算基础可建造区域
计算地基成本
```

## 输出

```text
SlopeMap
NormalMap
BuildableMask
FoundationCostMap
FlattenCostMap
```

---

# 7.7 阶段 07：局部平整与地块修整

## 目标

对出生区、经营核心区、道路候选区进行局部地形修整。

## 处理

```text
出生区平整
核心基地候选区平整
农业候选区缓坡
道路候选路径压平
水岸缓冲区处理
地块边缘平滑
```

## 输出

```text
FinalHeightMap
FlattenMask
AdjustedBuildableMask
AdjustedSlopeMap
```

## 要求

此阶段之后，基础地形高度应基本冻结。

---

# 7.8 阶段 08：语义 Mask 生成

## 目标

统一生成供所有系统消费的世界语义数据。

## 输出

```text
HeightMap
SlopeMap
WaterMask
WaterDistanceMap
TerrainTypeMap
BuildableMask
BlockedMask
FlattenCostMap
ResourceBlockMask
NavigationCandidateMask
```

## 原则

后续系统必须读取语义 Mask，不允许重复各自判断基础地形规则。

---

# 7.9 阶段 09：经营区域适宜性分析

## 目标

分析不同经营区域适合放在哪里。

## 区域类型

```text
Residential
Agriculture
Industry
Storage
Commerce
Defense
Restricted
Expansion
```

## 输入

```text
BuildableMask
WaterDistanceMap
SlopeMap
ResourceDensityMap
RoadCandidateMap
RiskMap
ZoneProfile
```

## 输出

```text
ResidentialSuitabilityMap
AgricultureSuitabilityMap
IndustrialSuitabilityMap
StorageSuitabilityMap
CommerceSuitabilityMap
DefenseSuitabilityMap
ExpansionScoreMap
RestrictedZoneMap
```

---

# 7.10 阶段 10：Biome / 地表类型分配

## 目标

分配生态区和地表类型。

## 输入

```text
HeightMap
SlopeMap
WaterDistanceMap
MoistureMap
TemperatureMap
BiomeProfile
```

## 输出

```text
BiomeMap
TerrainTypeMap
SurfaceWeightMap
SoilQualityMap
FertilityMap
```

## 说明

对生存建造 / 模拟经营而言，Biome 不只是视觉，应驱动：

```text
资源
农业
动物
风险
建筑成本
居民舒适度
```

---

# 7.11 阶段 11：资源生产链分布

## 目标

根据资源配置和生产链标签生成资源节点。

## 输入

```text
BiomeMap
TerrainTypeMap
BuildableMask
WaterDistanceMap
FertilityMap
SoilQualityMap
ResourceEconomyProfile
```

## 处理

```text
基础资源分布
可再生资源分布
矿物资源分布
食物资源分布
早期资源安全范围校验
中后期资源距离控制
每 Chunk 预算控制
```

## 输出

```text
ResourceDensityMap
ResourceNodeMap
RenewableResourceMap
OreDepositMap
ForestDensityMap
EarlyGameResourceMap
```

---

# 7.12 阶段 12：道路 / 物流候选网络生成

## 目标

生成道路与物流连接候选数据。

## 输入

```text
BuildableMask
SlopeMap
WaterMask
ResourceNodeMap
ZoneSuitabilityMap
RoadProfile
```

## 处理

```text
PathCostMap 生成
重要节点提取
区域连接候选
桥梁候选点
仓储节点候选
物流成本估算
```

## 输出

```text
RoadCandidateMap
PathCostMap
LogisticsCostMap
ConnectionGraph
BridgeCandidateMap
WarehouseCandidateMap
```

---

# 7.13 阶段 13：建筑放置规则数据生成

## 目标

生成建筑系统运行时需要的数据。

## 输入

```text
BuildingProfile
BuildableMask
FlattenCostMap
FoundationCostMap
RoadCandidateMap
WaterAccessMap
ZoneSuitabilityMap
```

## 输出

```text
BuildingSuitabilityMap
BuildingCategorySuitabilityMap
FootprintRuleTable
PlacementBlockRuleTable
ConnectionRequirementTable
```

## 注意

本系统不强制负责完整建造玩法，但必须提供建筑放置校验所需数据。

---

# 7.14 阶段 14：风险 / 灾害 / 污染区域生成

## 目标

生成环境压力和风险数据。

## 输入

```text
BiomeMap
WaterMask
ForestDensityMap
IndustrialSuitabilityMap
BuildingProfile
RiskProfile
```

## 输出

```text
DangerZoneMap
FloodRiskMap
FireRiskMap
PollutionSensitivityMap
DiseaseRiskMap
WildAnimalRiskMap
TemperatureStressMap
```

## 说明

风险数据可被以下系统使用：

```text
怪物生成
灾害系统
保险 / 维护成本
居民舒适度
建筑损耗
```

---

# 7.15 阶段 15：导航 / 碰撞 / Chunk 数据构建

## 目标

构建运行时需要的分块数据和导航数据。

## 处理

```text
Chunk 划分
Chunk 边界缝合
Chunk 内资源索引
Chunk 内建筑候选索引
Collision 数据构建
NavigationCandidateMask 生成
StreamingIndex 生成
```

## 输出

```text
ChunkData
ChunkStreamingIndex
CollisionData
NavMeshData
NavigationMask
```

---

# 7.16 阶段 16：验证报告与调试图导出

## 目标

验证生成质量并输出调试数据。

## 必备验证项

```text
可建造面积是否达到最低比例
出生点周围是否有基础资源
出生点距离水源是否合理
早期资源是否可达
农业区域是否足够
道路候选是否被水体完全阻断
Chunk 边界是否有高度裂缝
资源密度是否超预算
高价值资源是否过近
风险区是否覆盖出生安全区
不可达资源比例是否过高
```

## 输出

```text
GenerationReport
ValidationReport
DebugTextureSet
PlacementCsv
ChunkDataExport
```

---

# 8. MSV 模块规划

## 8.1 Model

```text
WorldGenerationContext
HeightFieldModel
WaterModel
SemanticMaskModel
ZoneModel
BiomeModel
ResourceEconomyModel
BuildingPlacementModel
RoadLogisticsModel
RiskModel
RuntimeWorldModel
ChunkModel
GenerationReportModel
```

---

## 8.2 Service

```text
WorldProfileLoadService
GenerationContextService
HeightMapGenerationService
RegionPartitionService
WaterGenerationService
BuildableAnalysisService
TerrainFlattenService
SemanticMaskService
ZoneSuitabilityService
BiomeAssignmentService
ResourceEconomyScatterService
RoadCandidateService
BuildingPlacementRuleService
RiskGenerationService
ChunkBuildService
GenerationValidationService
DebugMapExportService
```

---

## 8.3 View

```text
TerrainView
WaterView
ResourceNodeView
BuildingSuitabilityDebugView
ZoneSuitabilityDebugView
RiskDebugView
RoadDebugView
ChunkStreamingView
GenerationDebugOverlayView
```

---

# 9. 运行时层设计

## 9.1 三层世界状态

生存建造和模拟经营项目必须支持运行时修改。

推荐使用三层状态：

```text
BaseGeneratedLayer
RuntimeModificationLayer
SavePatchLayer
```

查询最终状态时：

```text
FinalWorldState = BaseGeneratedLayer + RuntimeModificationLayer + SavePatchLayer
```

---

## 9.2 RuntimeModificationLayer

用于记录当前运行中的变化：

```text
树被砍伐
矿点被采集
建筑被放置
道路被铺设
地形被平整
污染扩散
火灾烧毁植被
农田改变地表
```

---

## 9.3 SavePatchLayer

用于存档持久化：

```text
ResourceRemovedPatch
BuildingPlacedPatch
TerrainModifiedPatch
RoadBuiltPatch
PollutionPatch
ZoneAssignedPatch
```

---

# 10. 建筑系统接入边界

本系统不强制实现完整建筑玩法，但必须提供建筑放置校验底层能力。

## 10.1 输入

```text
BuildingId
Position
Rotation
BuildingProfile
RuntimeWorldState
```

## 10.2 输出

```text
CanPlaceResult
PlacementFailureReason
FlattenCost
FoundationCost
RequiredConnections
FootprintCells
```

## 10.3 常见失败原因

```text
地形坡度过大
位于水体
位于禁建区
与已有建筑冲突
道路连接不足
水源距离过远
电力范围不足
地块面积不足
风险等级过高
```

---

# 11. 资源系统接入边界

## 11.1 资源节点数据

```text
ResourceNodeData
- ResourceId
- Position
- ChunkCoord
- Amount
- Renewable
- RespawnPolicy
- RequiredToolTier
- OutputItems
- ProductionTags
```

## 11.2 资源使用原则

生成系统负责：

```text
资源在哪里
资源数量多少
是否可再生
适合什么生产链
```

具体经济系统负责：

```text
采集行为
物品入库
工人调度
生产配方
市场价格
```

---

# 12. 联机扩展设计

## 12.1 服务端权威原则

```text
服务端生成或加载权威世界数据
客户端请求 Chunk 数据
客户端发送建造 / 采集 / 修改请求
服务端验证请求合法性
服务端修改权威 Model
服务端广播显式事件
客户端 View 根据事件刷新
```

---

## 12.2 禁止事项

```text
禁止客户端决定资源生成结果
禁止客户端直接生成建筑成功结果
禁止客户端直接修改权威地形
禁止依赖不可审计的自动同步隐藏状态流
```

---

## 12.3 推荐协议事件

```text
RequestChunkData
ResponseChunkData
RequestPlaceBuilding
NotifyBuildingPlaced
RequestHarvestResource
NotifyResourceHarvested
RequestTerrainModify
NotifyTerrainModified
NotifyChunkPatchUpdated
```

---

# 13. 调试工具规划

## 13.1 必备 Debug Overlay

```text
HeightMap Overlay
SlopeMap Overlay
WaterMask Overlay
BuildableMask Overlay
ZoneSuitability Overlay
ResourceDensity Overlay
RoadCandidate Overlay
RiskMap Overlay
ChunkBoundary Overlay
NavigationMask Overlay
```

---

## 13.2 必备 Editor 工具

```text
WorldProfile Editor
Pipeline Stage Editor
Rule Editor
Mask Preview Window
Seed Preview Tool
Chunk Preview Tool
Validation Report Window
Debug Texture Exporter
Static Registry Generator
```

---

# 14. MVP 开发范围

## 14.1 MVP 必做

```text
WorldProfile 配置
PipelineProfile 配置
Seed 系统
HeightMap 生成
SlopeMap 生成
WaterMask 生成
WaterDistanceMap 生成
BuildableMask 生成
ZoneSuitabilityMap 生成
ResourceDensityMap 生成
ResourceNodeData 生成
BuildingPlacementRule 基础校验
ChunkData 生成
DebugTexture 导出
ValidationReport 生成
```

---

## 14.2 MVP 不做

```text
完整经济系统
完整居民 AI
完整灾害模拟
完整天气系统
完整任务系统
完整道路施工系统
真实水力侵蚀
复杂城市交通仿真
```

---

# 15. 推荐默认模板

## 15.1 荒野生存模板

```text
森林比例高
水源中等偏少
基础资源靠近出生区
稀有资源远离出生区
危险区逐渐增强
可建造区中等
```

---

## 15.2 岛屿生存模板

```text
海岸明显
淡水稀缺
可建造区集中
椰树 / 石头 / 鱼类资源
风暴 / 洪水风险
```

---

## 15.3 殖民地经营模板

```text
平原比例高
农业适宜区明显
矿区较远
道路候选清晰
扩张区明显
```

---

## 15.4 工业经营模板

```text
矿物资源丰富
水源和物流重要
工业区适宜性高
住宅区远离污染
污染敏感区明显
```

---

## 15.5 农场经营模板

```text
地形平缓
水源充足
土壤肥力分布明显
耕地区和建筑区清晰
季节系统预留接口
```

---

# 16. 开发里程碑建议

## Milestone 1：基础生成闭环

```text
WorldProfile
HeightMap
SlopeMap
WaterMask
BuildableMask
DebugOverlay
```

目标：

```text
能生成地图
能看到可建造区
能看到水源
```

---

## Milestone 2：经营语义闭环

```text
ZoneSuitabilityMap
ResourceDensityMap
ResourceNodeData
BuildingPlacementRule
ValidationReport
```

目标：

```text
能判断哪里适合住宅、农业、工业
能生成资源节点
能判断建筑是否可放置
```

---

## Milestone 3：Chunk 与运行时闭环

```text
ChunkData
RuntimeModificationLayer
SavePatchLayer
ChunkStreamingIndex
```

目标：

```text
支持分块加载
支持资源采集
支持建筑放置修改
支持存档恢复
```

---

## Milestone 4：模板和工具化

```text
Profile Editor
Rule Editor
Debug Texture Exporter
Static Registry Generator
内置模板
```

目标：

```text
让其他开发者可以不用改代码，通过配置生成不同项目地图。
```

---

# 17. 最终结论

对生存建造和模拟经营通用系统来说，关键不是地形是否足够真实，而是是否能稳定产出：

```text
可建造性
水源可达性
资源生产链分布
区域适宜性
建筑放置规则
道路 / 物流候选
风险 / 灾害语义
Chunk 运行时数据
调试与验证报告
```

推荐最终系统定位为：

```text
可配置、可复现、可调试、可分块、可扩展的经营型程序化世界数据底盘。
```

而不是单一的噪声地形生成器。