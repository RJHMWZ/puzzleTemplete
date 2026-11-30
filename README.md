# 方块消除游戏模板 (Block Puzzle Template)

> Unity 方块消除游戏开发模板

## 📋 目录

- [环境要求](#环境要求)
- [快速开始](#快速开始)
- [中台试玩打点配置](#中台试玩打点配置)
- [架构设计](#架构设计)
- [项目结构](#项目结构)
- [核心概念详解](#核心概念详解)
- [配置系统详解](#配置系统详解)
- [创建新关卡完整教程](#创建新关卡完整教程)
- [形状系统详解](#形状系统详解)
- [消除规则系统](#消除规则系统)
- [分数与连击系统](#分数与连击系统)
- [收集目标系统](#收集目标系统)
- [教程引导系统](#教程引导系统)
- [反馈系统详解](#反馈系统详解)
- [事件系统](#事件系统)
- [响应式布局系统](#响应式布局系统)
- [预制体配置](#预制体配置)
- [自定义扩展指南](#自定义扩展指南)
- [常见问题](#常见问题)

---

## 环境要求

| 依赖 | 版本 | 说明 |
|------|------|------|
| Unity | 2022.3 LTS+ | 推荐使用 LTS 版本 |
| DOTween | 已包含 | 动画系统依赖 |
| TextMesh Pro | 已包含 | UI 文本渲染 |

---

## 🚀 最近更新与新增模块 (New!)

### 1. Luna Playground 动态配置系统
- **ConfigManager 重构**：核心场景资源（Icon、Logo、背景等）和 7 种方块独立颜色属性（赤橙黄绿青蓝紫）已全面接入 Luna Playground。
- 通过 ConfigManager 的「是否使用中台配置」选择打点及步数、时间规则的来源。[中台试玩打点配置](#中台试玩打点配置)

### 2. 教程引导系统增强 (Tutorial System)
- **UI 文本提示**：新增基于 TextMeshPro 的提示文本，支持步数解耦。通过配置 `HintShowStep`，可在玩家操作达到指定步数后自动隐藏文本，减少视觉干扰。
- **全套拖拽预览特效**：教程手指在到达终点时，现在能够完全模拟真实的玩家操作，触发**网格半透明虚影**、**行列消除线段特效** (`LineClearPreviewEvent`) 以及**形状高亮** (`ShapeDragPreviewEvent`)。

### 3. 主题系统优化 (ThemeManager)
- **动态主题适配**：指引系统的方块颜色现在会自动根据 `ThemeManager.CurrentTheme` 动态变化。
- **性能优化**：增加了 `ShapeView` 实例缓存机制，修复了在热路径（频繁调用的 `ApplyTheme`）中过度执行 `FindObjectsOfType` 导致的性能和 GC 峰值问题。

---

## 快速开始（**使用时请注意创建自己的序列化配置，不要直接修改示例**）

### 1. 打开项目
```
1. 使用 Unity Hub 打开项目
2. 等待资源导入完成
```

### 2. 运行示例
```
1. 打开场景：Assets/Scenes/Example.unity
2. 点击 Play 按钮运行
3. 拖动底部形状到棋盘上放置
4. 完成一行或一列即可消除
```

### 3. 基本操作
- **拖动形状**：点击并拖动形状到目标位置
- **放置形状**：在有效位置释放即可放置
- **消除触发**：填满整行或整列自动消除

---

## 中台试玩打点配置

首次使用时，先用 Luna 构建包含「是否使用中台配置」开关的原包并上传中台。之后切换打点类型，在中台保存配置并重新导出渠道 HTML。

1. 在中台进入 **配置列表 → 添加 → 配置修改**，打开 **ConfigManager → Analytics**。
2. 要使用中台参数，勾选 **「是否使用中台配置」**（默认开启），从 **「进度类型」** 下拉框选择玩法，按下表填写。要沿用打包场景原有的打点、步数和时间规则，取消勾选即可。关卡 JSON、文案和美术可独立配置。
3. 点击 **保存**，从当前配置进入 **导出**，在「请选择导出参数」中选择 AppLovin 并点击 **导出**。用文件名含 `_applovin_` 的成品验证渠道事件。素材详情的 **下载试玩** 提供上传时的原包，文件名通常只有素材编号。

下表按「打点高级设置」中的步数来源和时间来源均为默认值「自动」说明。每成功放置一个形状算一步，多格形状也只算一步。

| 进度类型 | 需要填写的配置 | 25%／50%／75% 的触发时机 |
| --- | --- | --- |
| 有限步数 | 使用关卡已有步限，或在 Game Rules 设置首次跳商店或弹尾卡的步数 | 自动取有效步限中的最小值，三个阶段分别向上取整 |
| 无限步数 | 只选类型，无需填写总步数 | 默认在第 15／20／25 次成功放置时上报 |
| 收集目标 | 使用关卡已有的收集目标，无需重复填写数量 | 按实际收集量计算。例如目标为 20 颗宝石时，分别在收集到 5／10／15 颗时上报 |
| 计时 | 在 Game Rules 设置弹尾卡或跳商店的秒数 | 两个时限都启用时取较早者。例如有效时限为 60 秒，三个阶段对应已过 15／30／45 秒 |
| 分数 | 填写大于开局分的「目标总分（仅分数模式）」 | 例如开局 100 分、目标 1100 分，达到 350／600／850 分时上报，达到 1100 分时判胜 |
| 关闭进度 | 只选类型 | 跳过三个阶段打点，挑战开始、胜负、尾卡等事件仍按实际行为上报 |

### 1004 的三档配置

以下三份中台导出的 AppLovin HTML 均已用浏览器实际拖放验证。两个有限步数成品的「步数来源」均为「弹尾卡步数」，无限步数直接使用三个阶段。除表中尾卡字段外，Game Rules 中其余步数和时间规则均为 0。表中记录的是本地 AppLovin 接口收到进度事件的步数。

| 中台进度类型 | Game Rules 中的「第x步弹尾卡」 | 25%／50%／75% | 尾卡实测 |
| --- | --- | --- | --- |
| 有限步数 | 100 | 第 25／50／75 步 | 第 100 步曝光一次 |
| 有限步数 | 50 | 第 13／25／38 步 | 第 50 步曝光一次 |
| 无限步数 | 0 | 第 15／20／25 步 | 玩到第 26 步仍可继续 |

若保留 1004 默认的第 10 步跳商店，有限步数使用「自动」来源时对应第 3／5／8 步。无限步数仍用第 15／20／25 步，玩家在第 10 步离开时不会补发后续阶段。广告尾卡步数是上限，真实玩法可提前结束，按实际胜负上报。

### 核验渠道打点

原版 IvyAnalyticsChecker v1.2 从编译代码中读取固定总步数和阈值，动态进度可能显示为空或未通过。核验动态配置时，打开导出的渠道 HTML，实际玩到对应步数，检查 `ALPlayableAnalytics.trackEvent` 的 `CHALLENGE_PASS_25`、`CHALLENGE_PASS_50`、`CHALLENGE_PASS_75` 各出现一次。线上收数以渠道后台为准。

各类型的计算规则、1014 场景示例、中台整数字段兼容和渠道包比对命令见 [Ivy 试玩分类打点](IVY_ANALYTICS.md)。

---

## 架构设计

项目采用 **MVC + 事件驱动** 架构，实现高内聚低耦合：

```
┌─────────────────────────────────────────────────────────────┐
│                        配置层 (Configs)                      │
│  LevelConfig │ GridConfig │ ShapeLibrary │ BlockTypeCollection │
└─────────────────────────────────────────────────────────────┘
                              ↓
┌─────────────────────────────────────────────────────────────┐
│                      数据模型层 (Core)                        │
│         Chessboard │ Cell │ Block │ Shape                    │
└─────────────────────────────────────────────────────────────┘
                              ↓
┌─────────────────────────────────────────────────────────────┐
│                       系统层 (Systems)                      │
│  GameSession │ MatchExecutor │ ScoreManager │ ShapeFactory  │
└─────────────────────────────────────────────────────────────┘
                              ↓
┌─────────────────────────────────────────────────────────────┐
│                        视图层 (Views)                        │
│            GridView │ CellView │ ShapeView                   │
└─────────────────────────────────────────────────────────────┘
                              ↓
┌─────────────────────────────────────────────────────────────┐
│                       反馈层 (Feedback)                      │
│  FeedbackDispatcher │ SoundPlayer │ ParticlePlayer │ ...     │
└─────────────────────────────────────────────────────────────┘
```

### 命名约定

| 前缀/名称 | 层级 | 说明 |
|-----------|------|------|
| `Chessboard` | 数据模型 | 棋盘的逻辑状态和数据 |
| `GridConfig` | 配置 | 棋盘的配置参数 |
| `GridView` | 视图 | 棋盘的可视化渲染 |
| `Block` | 数据模型 | 最基础的游戏单位（方块） |
| `Shape` | 数据模型 | 多个方块的组合（形状） |
| `Cell` | 数据模型 | 棋盘上的单个格子 |

### 事件驱动通信

模块间通过 `EventBus` 进行解耦通信：

```csharp
// 发布事件
eventBus.Publish(new ShapePlacedEvent(shape, chessboard, position));

// 订阅事件
eventBus.Subscribe<ShapePlacedEvent>(OnShapePlaced);
```

---

## 项目结构

```
Assets/
├── Scripts/
│   ├── Core/                    # 核心数据模型
│   │   ├── Block.cs             # 方块结构体（类型、状态）
│   │   ├── Cell.cs              # 格子类（位置、状态、方块引用）
│   │   ├── Chessboard.cs        # 棋盘数据模型（格子矩阵、放置逻辑）
│   │   └── Shape.cs             # 形状类（方块数组、偏移、旋转）
│   │
│   ├── Configs/                 # 配置类（ScriptableObject）
│   │   ├── LevelConfig.cs       # 关卡配置（棋盘、形状、轮次、目标）
│   │   ├── GridConfig.cs        # 棋盘配置（尺寸、交互、消除规则）
│   │   ├── ShapeLibrary.cs      # 形状模板库（形状定义）
│   │   ├── BlockTypeCollection.cs # 方块类型集合（颜色、精灵）
│   │   └── LineMatchRuleConfig.cs # 行列消除规则配置
│   │
│   ├── Systems/                 # 游戏系统
│   │   ├── GameSession.cs       # 游戏会话（生命周期管理）
│   │   ├── SceneInitializer.cs  # 场景初始化入口
│   │   ├── MatchExecutor.cs     # 消除执行器（检测、执行消除）
│   │   ├── ScoreManager.cs      # 分数管理（连击、倍率）
│   │   ├── ShapeFactory.cs      # 形状工厂（创建形状实例）
│   │   ├── ShapeQueueManager.cs # 形状队列（轮次、随机池）
│   │   ├── CollectionTracker.cs # 收集追踪器
│   │   ├── LayoutProgressionManager.cs # 布局进度管理
│   │   ├── BoardInteractionController.cs # 棋盘交互控制
│   │   └── OrientationDetector.cs # 屏幕方向检测
│   │
│   ├── Views/                   # 视图层
│   │   ├── GridView.cs          # 棋盘视图（渲染、坐标转换）
│   │   ├── CellView.cs          # 格子视图（方块显示、高亮）
│   │   └── ShapeView.cs         # 形状视图（拖动、预览）
│   │
│   ├── Feedback/                # 反馈系统
│   │   ├── FeedbackDispatcher.cs      # 反馈分发器
│   │   ├── FeedbackPlayer.cs          # 反馈播放器基类
│   │   ├── FeedbackContext.cs         # 反馈上下文数据
│   │   ├── SoundFeedbackPlayer.cs     # 音效播放器
│   │   ├── BlockClearFeedbackPlayer.cs # 方块消除动画
│   │   └── ...                        # 其他反馈播放器
│   │
│   └── Infrastructure/          # 基础设施
│       ├── EventBus.cs          # 事件总线
│       └── ObjectPool.cs        # 对象池
│
├── Resources/
│   └── Config/                  # 配置资源文件
│       ├── Block/               # 方块类型配置
│       ├── Grid/                # 棋盘配置
│       ├── Level/               # 关卡配置
│       ├── Shape/               # 形状模板库
│       └── Rules/               # 消除规则配置
│
└── Scenes/                      # 场景文件
    └── Example.unity            # 示例场景
```


---

## 核心概念详解

### Block（方块）

方块是游戏的最小单位，定义在 `Block.cs` 中：

```csharp
public struct Block
{
    public BlockTypeData Type;  // 方块类型（颜色、精灵等）
    public bool IsValid;        // 是否有效
}
```

**方块类型 (BlockTypeData)** 包含：
- `TypeId`: 类型标识符（如 "Red", "Blue"）
- `Color`: 方块颜色
- `Sprite`: 方块精灵图
- `BackgroundSprite`: 背景精灵（特殊方块用）
- `Behaviors`: 方块行为列表（可扩展）

### Cell（格子）

格子是棋盘的基本单元，定义在 `Cell.cs` 中：

```csharp
public class Cell
{
    public Vector2Int Position;  // 格子位置
    public CellState State;      // 格子状态
    public Block Block;          // 当前方块
}
```

**格子状态 (CellState)**：
| 状态 | 说明 |
|------|------|
| `Available` | 可用，可放置方块 |
| `Unavailable` | 不可用（空洞），不参与游戏 |
| `Locked` | 锁定，暂时不可操作 |

### Shape（形状）

形状是多个方块的组合，定义在 `Shape.cs` 中：

```csharp
public class Shape
{
    public Block[] Blocks;       // 方块数组
    public Vector2Int[] Offsets; // 各方块相对锚点的偏移
    public Vector2Int Pivot;     // 锚点位置
    public int Rotation;         // 当前旋转角度
}
```

### Chessboard（棋盘）

棋盘是游戏的核心数据模型，管理所有格子和方块：

```csharp
public class Chessboard
{
    public Cell[,] Cells;        // 格子二维数组
    public GridConfig Config;    // 棋盘配置
    
    // 核心方法
    public bool CanPlaceShape(Shape shape, Vector2Int position);
    public void PlaceShape(Shape shape, Vector2Int position);
    public void RemoveBlock(Vector2Int position);
}
```

---

## 配置系统详解

所有配置都使用 Unity 的 ScriptableObject，可在编辑器中可视化配置。

### 配置文件位置

```
Assets/Resources/Config/
├── Block/          # 方块类型集合
│   └── BlockTypeCollection.asset
├── Grid/           # 棋盘配置
│   ├── MainGrid.asset      # 主棋盘
│   └── BlockGrid.asset     # 形状槽棋盘
├── Level/          # 关卡配置
│   └── Level.asset
├── Shape/          # 形状模板库
│   └── ShapeLibrary.asset
└── Rules/          # 消除规则
    └── LineMatchRule.asset
```

### BlockTypeCollection（方块类型集合）

定义游戏中所有可用的方块类型：

```
创建方式：右键 → Create → BlockPuzzle → BlockTypeCollection
```

**配置参数**：

| 参数 | 类型 | 说明 |
|------|------|------|
| `TypeId` | string | 唯一标识符，如 "Red", "Blue", "Star" |
| `Color` | Color | 方块颜色（只影响编辑器中颜色） |
| `Sprite` | Sprite | 方块精灵图 |
| `BackgroundSprite` | Sprite | 背景精灵（特殊方块） |
| `Behaviors` | List | 方块行为列表 |

**示例配置**：
```
BlockTypes:
├── Red    (Color: #FF0000, Sprite: red_block.png)
├── Blue   (Color: #0000FF, Sprite: blue_block.png)
├── Green  (Color: #00FF00, Sprite: green_block.png)
├── Yellow (Color: #FFFF00, Sprite: yellow_block.png)
└── Star   (Color: #FFD700, Sprite: star_block.png, 特殊方块)
```

### GridConfig（棋盘配置）

定义单个棋盘的属性和行为：

```
创建方式：右键 → Create → BlockPuzzle → Grid
```

**配置参数详解**：

| 分类 | 参数 | 类型 | 默认值 | 说明 |
|------|------|------|--------|------|
| **尺寸** | Width | int | 10 | 棋盘宽度（格子数） |
| | Height | int | 10 | 棋盘高度（格子数） |
| **布局** | CellSpacing | float | 2 | 格子间隙（像素） |
| | GridPadding | float | 10 | 网格内边距（像素） |
| **自适应** | AutoScale | bool | true | 是否自动缩放 |
| | MaxCellSize | float | 50 | 最大格子尺寸 |
| | MinCellSize | float | 20 | 最小格子尺寸 |
| | FitToArea | Vector2 | (400,400) | 适应区域大小（*在这里调整网格大小*） |
| **交互** | AllowPlaceShape | bool | true | 允许放入形状 |
| | AllowRemoveShape | bool | false | 允许移除形状 |
| | RemoveMode | enum | ByOriginalShape | 移除模式 |
| | ClickAnywhereToPickup | bool | false | 点击任意位置拾取（*勾选后点击网格任意部分都会获取网格内方块*） |
| **自动填充** | AutoRefillWhenEmpty | bool | false | 空时自动填充形状（*该网格用于获取形状*） |
| **消除规则** | MatchRuleConfigs | array | - | 消除规则配置列表 |
| **格子外观** | CellBackgroundSprite | Sprite | null | 格子背景精灵（为空时使用默认白色方块） |
| | CellBackgroundColor | Color | (0.9,0.9,0.9,1) | 格子背景颜色 |
| | CellBackgroundScale | float | 1.0 | 格子背景缩放比例（0.5-1.5） |

**移除模式 (RemoveMode)**：
- `ByOriginalShape`: 按原始形状移除（怎么放就怎么取）
- `ByConnectedBlocks`: 按相连方块移除（洪泛算法*一般不需要使用*）

**典型配置示例**：

```
主棋盘配置 (MainGrid):
├── Width: 8, Height: 8
├── AllowPlaceShape: true
├── AllowRemoveShape: false
└── MatchRuleConfigs: [LineMatchRule]

形状槽配置 (ShapeSlot):
├── Width: 4, Height: 4
├── AllowPlaceShape: false
├── AllowRemoveShape: true
├── ClickAnywhereToPickup: true
└── AutoRefillWhenEmpty: true
```

### ShapeLibrary（形状模板库）

定义所有可用的形状模板：

```
创建方式：右键 → Create → BlockPuzzle → ShapeLibrary
```

**ShapeTemplate 参数**：

| 参数 | 类型 | 说明 |
|------|------|------|
| `TemplateId` | string | 模板ID，如 "L", "T", "I", "O" |
| `TemplateName` | string | 显示名称 |
| `Offsets` | Vector2Int[] | 方块偏移位置数组 |
| `Pivot` | Vector2Int | 锚点位置 |

## 创建新关卡完整教程

### 步骤 1: 创建 LevelConfig

```
1. 在 Project 窗口右键
2. 选择 Create → BlockPuzzle → Level
3. 命名为你的关卡名称（如 "Level_001"）
```

### 步骤 2: 配置基础信息

在 Inspector 中配置：

```
LevelConfig
├── LevelId: "1001"              # 关卡唯一ID
├── LevelName: "第一关"           # 显示名称
├── BlockTypeCollection: [引用]   # 方块类型集合
└── ShapeLibrary: [引用]          # 形状模板库
```

### 步骤 3: 配置棋盘 (GridConfigs)

`GridConfigs` 是一个数组，每个元素是一个 `GridConfigEntry`：

```csharp
GridConfigEntry 完整参数：
├── SlotId: string           # 槽位ID（如 "Main", "ShapeSlot1"）
├── LayoutIndex: int         # 布局序号（0=初始，1=第1次全消后...）（拖拽虚影大小以Grid0大小为准）
├── Config: GridConfig       # 棋盘配置引用
├── ScreenPosition: Vector2  # 屏幕位置
├── GridName: string         # 棋盘名称（调试用）
├── BackgroundSprite: Sprite # 背景图
├── InitialBlocks: array     # 初始方块布局
├── CellStates: array        # 格子状态（空洞、锁定）
└── OrientationLayouts: array # 响应式布局数据

### 步骤 4: 配置初始方块 (InitialBlocks)

在棋盘上预设方块：

```csharp
InitialBlockData 参数：
├── Position: Vector2Int     # 格子位置
├── BlockTypeId: string      # 方块类型ID
├── GroupId: int             # 分组ID（0=单独，相同ID=同组）
├── UseRandomColor: bool     # 是否随机颜色
└── RandomColorPool: string[] # 随机颜色池
```


### 步骤 5: 配置形状变体 (ShapeVariants)

形状变体 = 形状模板 + 颜色配置：

```csharp
ShapeVariant 参数：
├── VariantId: string           # 变体ID（如 "L_Red"）
├── DisplayName: string         # 显示名称
├── TemplateId: string          # 形状模板ID（来自ShapeLibrary）
├── ColorMode: enum             # 颜色模式
├── BlockTypeId: string         # 方块类型ID（SingleColor模式）
├── RandomColorPool: string[]   # 随机颜色池
└── SpecialBlocks: array        # 特殊方块配置
```

**颜色模式 (ShapeColorMode)**：

| 模式 | 说明 |
|------|------|
| `SingleColor` | 单色（指定 BlockTypeId） |
| `RandomSingleColor` | 随机单色（运行时随机选一个颜色，所有方块同色） |
| `RandomPerBlock` | 每个方块随机颜色 |



**特殊方块配置**：
```csharp
SpecialBlockConfig:
├── BlockTypeId: string  # 特殊方块类型ID
├── Count: int           # 数量
└── Chance: float        # 出现概率（0-1）
```

### 步骤 6: 配置轮次 (Rounds)

控制形状出现顺序：

```csharp
RoundConfig 参数：
├── RoundNumber: int      # 轮次编号（0=随机池，1/2/3...=指定轮次）
└── SpawnRules: array     # 出现规则
    ├── VariantId: string # 形状变体ID
    └── Weight: int       # 权重（仅随机池有效）
```

**轮次系统工作原理**：
1. 游戏开始，从轮次 1 开始
2. 按顺序取出轮次 1 的所有形状
3. 轮次 1 用完后，进入轮次 2
4. 所有指定轮次用完后，进入随机池（RoundNumber=0）
5. 随机池根据权重随机选择形状

**示例配置**：
```
Rounds:
├── [0] 随机池 (RoundNumber: 0)
│   └── SpawnRules:
│       ├── L_Red (Weight: 10)
│       ├── T_Blue (Weight: 10)
│       ├── I_Random (Weight: 8)
│       └── O_Rainbow (Weight: 5)
│
├── [1] 第1轮 (RoundNumber: 1)
│   └── SpawnRules:
│       ├── L_Red      # 第1个形状
│       ├── T_Blue     # 第2个形状
│       └── I_Random   # 第3个形状
│
└── [2] 第2轮 (RoundNumber: 2)
    └── SpawnRules:
        ├── O_Rainbow
        └── L_Red
```

### 步骤 7: 配置形状获取模式

```csharp
ShapeFetchMode:
├── Stream  # 流式：放一个取一个，不足时从随机池补充
└── Batch   # 批次：每次取固定数量，当前批次全部放置后再取下一批
```

**相关参数**：
- `ShapeFetchMode`: 形状获取模式
- `FillBatchFromRandomPool`: 批次模式下，指定轮次不足时是否从随机池补充

### 步骤 8: 配置收集目标（可选）

```csharp
CollectionGoal:
├── BlockTypeId: string   # 需要收集的方块类型ID
└── RequiredCount: int    # 需要收集的数量
```

**示例**：
```
CollectionGoals:
├── BlockTypeId: "Star", RequiredCount: 10   # 收集10个星星
└── BlockTypeId: "Red", RequiredCount: 20    # 收集20个红色方块
```

### ExternalPreview：目标块垂直切片

中台 Luna Playground 继续把完整 JSON 写入 `ConfigManager.ExternalPreviewJson`。
第一条特殊机制切片使用现有 `board.blocks[]`，用 `kind: "TargetBlock"` 和稳定的
`resourceId` 表达单格目标块，并在顶层增加可选的 `collectionGoals`：

```json
{
  "version": 5,
  "board": {
    "rows": 3,
    "cols": 3,
    "blocks": [
      {
        "row": 0,
        "col": 0,
        "kind": "TargetBlock",
        "colorIndex": 2,
        "resourceId": "TargetBlock_red"
      }
    ]
  },
  "rounds": [],
  "collectionGoals": [
    { "blockTypeId": "TargetBlock_red", "requiredCount": 1 }
  ]
}
```

`TargetBlock` 必须解析到已打包的 `TargetBlock_*` 类型；解析失败会明确报错，
不会静默降级为 Normal。缺少 `collectionGoals` 时沿用 `LevelConfig` 基线目标，
显式传入空数组则清空本次运行时目标。`isCheckDie` 仍按兼容字段保留，不改变当前
Normal 组装逻辑。

### 收集目标显示（CollectionGoalDisplay）

`CollectionGoalDisplay` 组件用于在 UI 上显示收集目标的进度：

```
CollectionGoalDisplay:
├── [UI 引用]
│   ├── GoalsContainer: Transform      # 目标项容器
│   └── GoalItemPrefab: GameObject     # 目标项预制体（需包含 Image + Text）
│
├── [布局设置]
│   ├── ItemSpacing: float             # 目标项间距（默认 80）
│   └── LayoutDirection: enum          # 布局方向（Horizontal/Vertical）
│
├── [显示设置]
│   ├── DisplayMode: enum              # 显示模式
│   │   ├── Remaining                  # 剩余数量：5
│   │   ├── Progress                   # 进度：3/10
│   │   └── Collected                  # 已收集：3
│   ├── HideCompletedGoals: bool       # 完成后是否隐藏
│   └── DelayedUpdateMode: bool        # 延迟更新（等飞行动画完成）
│
├── [完成状态]
│   ├── CompletedCheckmarkSprite       # 完成时显示的对钩图标
│   ├── CheckmarkAnimDuration          # 对钩动画时长
│   └── CheckmarkScalePeak             # 对钩缩放峰值
│
└── [到达动画]
    ├── BounceScale: float             # 图标弹跳缩放（默认 1.3）
    ├── BounceDuration: float          # 弹跳时间
    ├── ArriveEffectPrefab             # 到达特效预制体
    └── EffectDuration: float          # 特效持续时间
```

**目标项预制体结构**：
```
GoalItemPrefab:
├── Image (图标，自动设置为方块类型的 Sprite)
└── Text (数量文本)
```

**API 使用**：
```csharp
// 获取指定目标的剩余数量
int remaining = collectionGoalDisplay.GetRemainingCount("Star");

// 获取所有目标的总剩余数量
int totalRemaining = collectionGoalDisplay.GetTotalRemainingCount();

// 检查是否所有目标都已完成
bool allDone = collectionGoalDisplay.IsAllCompleted();

// 获取目标图标的世界位置（用于飞行动画）
Vector3 pos = collectionGoalDisplay.GetGoalIconWorldPosition("Star");

// 播放到达动画（方块飞入时调用）
collectionGoalDisplay.PlayArriveAnimation("Star");

// 手动更新进度（延迟更新模式下，飞行动画完成后调用）
collectionGoalDisplay.UpdateGoalProgress("Star");
```

### 步骤 9: 其他配置

```
├── EnableLayoutProgression: bool  # 启用布局切换（全消时切换下一布局）
├── EnableGameOverCheck: bool      # 启用游戏失败检测
```


---

## 形状系统详解

### 形状生成流程

```
ShapeLibrary (模板)  +  ShapeVariant (变体)  →  ShapeFactory  →  Shape (实例)
     ↓                        ↓                      ↓
  形状结构              颜色/特殊方块           创建运行时对象
```

### ShapeFactory（形状工厂）

负责根据变体配置创建形状实例：

```csharp
// 从变体创建形状
Shape shape = shapeFactory.CreateFromVariant(variant, targetChessboard);
```

### ShapeQueueManager（形状队列管理器）

管理形状的生成队列，支持两种模式：

**流式模式 (Stream)**：
```
放置形状 → 立即获取下一个 → 轮次不足时从随机池补充
```

**批次模式 (Batch)**：
```
获取一批形状(3个) → 全部放置完 → 获取下一批
```

**API 使用**：
```csharp
// 获取下一个形状
if (shapeQueueManager.TryGetNextShape(out ShapeVariant variant))
{
    var shape = shapeFactory.CreateFromVariant(variant, chessboard);
}

// 通知形状已放置
shapeQueueManager.OnShapePlaced();

// 获取调试信息
string info = shapeQueueManager.GetDebugInfo();
// 输出: "[ShapeQueue] 流式模式, 轮次 1, 队列: 2, 批次待放置: 1"
```

---

## 消除规则系统

### 规则接口

所有消除规则实现 `IMatchRule` 接口：

```csharp
public interface IMatchRule
{
    List<MatchResult> FindMatches(Chessboard chessboard);
}
```

### LineMatchRuleConfig（行列消除规则）

最常用的消除规则，填满整行或整列即消除：

```
创建方式：右键 → Create → BlockPuzzle → Rules → LineMatchRule
```

**完整参数**：

| 分类 | 参数 | 类型 | 默认值 | 说明 |
|------|------|------|--------|------|
| **基础** | CheckRows | bool | true | 检查行 |
| | CheckColumns | bool | true | 检查列 |
| **分数** | ScorePerLine | int | 100 | 每行/列基础分 |
| | ScorePerBlockPlaced | int | 1 | 每放置一个方块的分数 |
| | SkipPlaceScoreOnMatch | bool | false | 触发消除时跳过放置加分 |
| | ScorePerBlockCleared | int | 0 | 每消除一个方块的额外分数 |
| **连消奖励** | EnableMultiLineBonus | bool | true | 启用多行奖励 |
| | BonusMode | enum | Multiplier | 奖励模式 |
| | MultiplierPerLine | float | 0.5 | 倍率模式：每多消一行增加的倍率 |
| | FixedBonusPerLine | int | 50 | 固定模式：每多消一行增加的分数 |
| | ExponentialBase | float | 1.5 | 指数模式：分数倍率底数 |

**奖励模式 (MultiLineBonusMode)**：

| 模式 | 计算公式 | 示例（基础分100） |
|------|----------|-------------------|
| `Multiplier` | 基础分 × (1 + (行数-1) × 倍率) | 2行=150, 3行=200 |
| `Fixed` | 基础分 × 行数 + 固定奖励 × (行数-1) | 2行=250, 3行=400 |
| `Exponential` | 基础分 × (底数 ^ 行数) | 2行=225, 3行=337 |

### 配置多个消除规则

在 `GridConfig.MatchRuleConfigs` 中可以配置多个规则，按顺序执行：

```
MatchRuleConfigs:
├── [0] LineMatchRule      # 先检查行列消除
└── [1] ColorMatchRule     # 再检查颜色匹配
```

### 自定义消除规则

创建新的消除规则：

```csharp
[CreateAssetMenu(fileName = "MyMatchRule", menuName = "BlockPuzzle/Rules/MyMatchRule")]
public class MyMatchRuleConfig : ScriptableObject, IMatchRule
{
    public int MinMatchCount = 3;
    
    public List<MatchResult> FindMatches(Chessboard chessboard)
    {
        var results = new List<MatchResult>();
        
        // 实现你的匹配逻辑
        // ...
        
        return results;
    }
}
```

---

## 分数与连击系统

### ScoreManager（分数管理器）

统一管理分数计算、连击和事件发布：

```csharp
public class ScoreManager
{
    // 属性
    public int ComboCount { get; }      // 当前连击数
    public int MaxCombo { get; }        // 最大连击数
    public bool IsCombo { get; }        // 是否处于连击状态（>=2）
    public float ComboMultiplier { get; } // 连击倍率
    public float GlobalMultiplier { get; set; } // 全局倍率
    
    // 方法
    public int Submit(int baseScore, ScoreSource source, bool applyCombo = true);
    public void RecordClear(int lineCount = 1);  // 记录消除，增加连击
    public void ResetCombo();                     // 重置连击
}
```

### 连击系统

**连击规则**：
- 连续消除触发连击
- 放置形状但未消除时重置连击
- 连击倍率：每次连击增加 50%，最高 5 倍

**连击倍率计算**：
```
连击数 1: 1.0x
连击数 2: 1.5x
连击数 3: 2.0x
...
连击数 9+: 5.0x (上限)
```

### 分数来源

```csharp
public enum ScoreSource
{
    LineClear,      // 行/列消除
    BlockDestroy,   // 方块销毁
    Combo,          // 连击奖励
    GridClear,      // 全消奖励
    Special,        // 特殊方块
    Bonus           // 其他奖励
}
```

### 分数事件

```csharp
// 分数变化事件
public class ScoreChangedEvent : IEvent
{
    public int CurrentScore;    // 当前总分
    public int PreviousScore;   // 之前总分
    public int Delta;           // 变化量
    public int BaseScore;       // 基础分
    public float Multiplier;    // 应用的倍率
    public ScoreSource Source;  // 分数来源
    public Vector3 Position;    // 位置（用于飘字）
}

// 连击变化事件
public class ComboChangedEvent : IEvent
{
    public int ComboCount;      // 连击数
    public float Multiplier;    // 连击倍率
}
```

---

## 收集目标系统

### CollectionTracker（收集追踪器）

追踪收集型方块的收集进度：

```csharp
public class CollectionTracker
{
    // 初始化
    public void Initialize(CollectionGoal[] goals, IEventBus eventBus);
    
    // 重置进度
    public void Reset();
    
    // 查询进度
    public (int current, int required) GetProgress(string blockTypeId);
    public IEnumerable<(string typeId, int current, int required)> GetAllProgress();
    
    // 检查完成
    public bool IsAllCompleted();
    
    // 属性
    public int GoalCount { get; }        // 目标数量
    public bool IsInitialized { get; }   // 是否已初始化
}
```

### 收集流程

```
方块消除 → BlockDestroyedEvent → CollectionTracker.OnBlockDestroyed()
                                        ↓
                              检查是否是收集目标
                                        ↓
                              更新进度，发布 CollectionProgressChangedEvent
                                        ↓
                    ┌───────────────────┴───────────────────┐
                    ↓                                       ↓
        CollectionGoalDisplay                     检查是否全部完成
        更新 UI 显示                                      ↓
        （延迟模式下等待飞行动画）              触发 GameWinEvent
```

### 收集进度事件

```csharp
public class CollectionProgressChangedEvent : IEvent
{
    public string BlockTypeId;       // 方块类型ID
    public int CurrentCount;         // 当前收集数量
    public int RequiredCount;        // 目标数量
    public bool IsGoalCompleted;     // 该目标是否完成
    public bool IsAllGoalsCompleted; // 所有目标是否完成
}
```

### 收集目标 UI 配置

在场景中添加 `CollectionGoalDisplay` 组件：

1. 创建目标项预制体（包含 Image + Text）
2. 配置 GoalsContainer 和 GoalItemPrefab
3. 选择显示模式（剩余/进度/已收集）
4. 可选：配置完成对钩图标和到达动画

**延迟更新模式**：
- 启用后，数字不会立即更新，而是等待飞行动画完成
- 飞行动画完成时调用 `CollectionGoalDisplay.UpdateGoalProgress(blockTypeId)`
- 适合有方块飞向目标图标的动画效果


---

## 教程引导系统

### TutorialHandIndicator（教程手指示器）

显示拖动方块的引导动画，自动从形状槽读取形状和颜色，支持多步骤引导。

```
TutorialHandIndicator:
├── [引导步骤]
│   └── GuidanceSteps: array
│       └── GuidanceStep
│           ├── [起点设置]
│           │   ├── StartSourceType: enum    # Transform/WorldPosition/GridCell
│           │   ├── StartTransform           # Transform模式使用
│           │   ├── StartPosition            # WorldPosition模式使用
│           │   ├── StartGridIndex           # GridCell模式：棋盘索引
│           │   ├── StartCellPosition        # GridCell模式：格子坐标
│           │   └── StartOffset              # 位置偏移
│           │
│           └── [终点设置]
│               ├── EndSourceType: enum
│               ├── EndTransform
│               ├── EndPosition
│               ├── EndGridIndex
│               ├── EndCellPosition
│               └── EndOffset
│
├── [手指设置]
│   ├── HandSprite: Sprite         # 手指图片
│   ├── HandOffset: Vector3        # 手指相对形状的偏移
│   └── HandSortingOrder: int      # 渲染层级
│
├── [形状虚影设置]
│   ├── GhostAlpha: float          # 虚影透明度（默认 0.5）
│   ├── ShapeSortingOrder: int     # 形状渲染层级
│   └── BackgroundSortingOrder     # 背景渲染层级
│
├── [动画设置]
│   ├── MoveDuration: float        # 移动时长（默认 1.5s）
│   ├── PauseAtStart: float        # 起点暂停时间
│   ├── PauseAtEnd: float          # 终点暂停时间
│   └── MoveCurve: AnimationCurve  # 移动曲线
│
├── [文本提示设置] (New!)
│   ├── HintText: TextMeshProUGUI  # 提示文本引用（必须在Inspector中手动绑定）
│   └── HintShowStep: int          # 文本显示步数阈值（操作达到此步数后自动隐藏文本）
│
└── [显示设置]
    ├── ReappearDelay: float       # 隐藏后重新出现延迟（默认 3s）
    ├── AutoStart: bool            # 自动开始播放
    └── ShowPreviewEffectAtEnd: bool # 是否在终点停留时显示消除预览反馈 (New!)
```

**位置来源类型**：
| 类型 | 说明 |
|------|------|
| Transform | 使用 Transform 组件的位置 |
| WorldPosition | 使用指定的世界坐标 |
| GridCell | 使用棋盘中格子的坐标（自动转换为世界坐标） |

**自动行为**：
- 玩家拿起方块时自动隐藏（`ShapePickedUpEvent`）
- 放置成功后自动切换到下一步（`ShapePlacedEvent`）
- 隐藏后延迟自动重新显示
- 自动从起点位置的棋盘读取形状数据和颜色
- 支持实时修改起点终点
**API 使用**：
```csharp
// 开始播放引导
tutorialHand.Play();

// 停止播放
tutorialHand.Stop();

// 暂时隐藏
tutorialHand.Hide();

// 延迟后重新显示
tutorialHand.ShowAfterDelay(3f);

// 立即显示
tutorialHand.Show();

// 切换到下一步
tutorialHand.NextStep();

// 跳转到指定步骤
tutorialHand.GoToStep(2);

// 运行时设置引导步骤
tutorialHand.SetGuidanceSteps(newSteps);

// 查询状态
int current = tutorialHand.CurrentStepIndex;
int total = tutorialHand.TotalSteps;
bool playing = tutorialHand.IsPlaying;
```

**配置示例**：
```
GuidanceSteps:
├── [0] 第一步：从形状槽拖到棋盘
│   ├── StartSourceType: Transform
│   ├── StartTransform: ShapeSlot_0
│   ├── EndSourceType: GridCell
│   ├── EndGridIndex: 0
│   └── EndCellPosition: (3, 3)
│
└── [1] 第二步：从形状槽拖到另一位置
    ├── StartSourceType: Transform
    ├── StartTransform: ShapeSlot_1
    ├── EndSourceType: GridCell
    ├── EndGridIndex: 0
    └── EndCellPosition: (5, 5)
```


---

## 反馈系统详解（**请根据自己的项目自己选择或编写特效代码**）

反馈系统采用事件驱动设计，统一管理游戏中的音效、特效、动画等反馈。

### 架构概览

```
游戏事件 (EventBus)
      ↓
FeedbackDispatcher (反馈分发器)
      ↓
   转换为 FeedbackContext
      ↓
分发给所有注册的 FeedbackPlayer
      ↓
┌─────────────────────────────────────────┐
│  SoundFeedbackPlayer     (音效)          │
│  BlockClearFeedbackPlayer (消除动画)     │
│  ParticleFeedbackPlayer  (粒子特效)      │
│  ComboArtFeedbackPlayer  (连击艺术字)    │
│  JellyFeedbackPlayer     (果冻效果)      │
│  CollectionFlyFeedbackPlayer (收集飞行)  │
└─────────────────────────────────────────┘
```

### GameEventType（游戏事件类型）

反馈系统支持的事件类型：

| 事件类型 | 说明 | 典型用途 |
|----------|------|----------|
| `ShapePlaced` | 形状放置 | 放置音效 |
| `BlockDestroyed` | 方块销毁 | 消除动画、粒子 |
| `LinesCleared` | 行列消除 | 消除音效、特效 |
| `MatchCleared` | 匹配消除 | 通用消除反馈 |
| `Combo` | 连击 | 连击音效、艺术字 |
| `GridCleared` | 全消 | 全消特效、奖励音效 |
| `GameOver` | 游戏结束 | 失败音效、UI |
| `GameWin` | 游戏胜利 | 胜利音效、UI |
| `ShapePickedUp` | 形状拾取 | 拾取音效 |
| `ShapeDragPreview` | 拖动预览 | 预览效果 |
| `LineClearPreview` | 消除预览 | 高亮即将消除的行列 |
| `CollectionBlockDestroyed` | 收集方块销毁 | 飞行动画 |
| `GridInitialized` | 棋盘初始化 | 初始化效果 |
| `ShapeSlotRefilled` | 形状槽填充 | 填充动画 |

### FeedbackContext（反馈上下文）

包含事件相关的所有信息：

```csharp
public class FeedbackContext
{
    // 基础信息
    public GameEventType EventType;      // 事件类型
    public Vector3 WorldPosition;        // 世界坐标
    public Vector2Int GridPosition;      // 网格坐标
    public Chessboard Chessboard;        // 相关棋盘
    public GridView GridView;            // 相关视图
    
    // 方块信息
    public string BlockTypeId;           // 方块类型ID
    public BlockTypeData BlockType;      // 方块类型数据
    
    // 形状信息
    public Shape Shape;                  // 相关形状
    
    // 消除信息
    public List<int> ClearedRows;        // 消除的行
    public List<int> ClearedColumns;     // 消除的列
    public int ClearScore;               // 消除分数
    public int ClearedBlockCount;        // 消除方块数
    
    // 连击信息
    public int ComboCount;               // 连击数
    
    // 收集信息
    public bool IsCollectionTarget;      // 是否收集目标
    public Vector3 CollectionTargetPosition; // 收集目标位置
    
    // 预览信息
    public bool IsValidPlacement;        // 是否有效放置位置
    public List<int> PreviewRows;        // 预览行
    public List<int> PreviewColumns;     // 预览列
}
```

### FeedbackPlayer（反馈播放器基类）

所有反馈播放器的基类：

```csharp
public abstract class FeedbackPlayer : MonoBehaviour
{
    [SerializeField] protected GameEventType triggerEvent;  // 触发事件
    [SerializeField] protected float delay = 0f;            // 播放延迟
    
    public virtual bool CanPlay(FeedbackContext context);   // 检查是否可播放
    public abstract void Play(FeedbackContext context);     // 播放反馈
}
```

### SoundFeedbackPlayer（音效播放器）

支持多事件、多音效配置：

```csharp
[Serializable]
public class EventSoundConfig
{
    public GameEventType EventType;           // 触发事件
    public bool Enabled;                      // 是否启用
    public AudioClip DefaultClip;             // 默认音效
    public float Volume;                      // 音量
    public float Delay;                       // 延迟
    public bool StopOthersBeforePlay;         // 播放前停止其他音效
    public List<BlockSoundMapping> BlockSounds;   // 方块类型音效映射
    public List<ComboSoundMapping> ComboSounds;   // 连击音效映射
}
```

**配置示例**：
```
EventConfigs:
├── [0] ShapePlaced
│   ├── DefaultClip: place_sound.wav
│   └── Volume: 0.8
│
├── [1] BlockDestroyed
│   ├── DefaultClip: destroy_sound.wav
│   └── BlockSounds:
│       ├── Red → red_destroy.wav
│       └── Star → star_destroy.wav
│
├── [2] Combo
│   ├── DefaultClip: combo_sound.wav
│   └── ComboSounds:
│       ├── MinCombo: 2, MaxCombo: 3 → combo_2.wav
│       ├── MinCombo: 4, MaxCombo: 5 → combo_4.wav
│       └── MinCombo: 6, MaxCombo: 0 → combo_max.wav
│
└── [3] GameWin
    ├── DefaultClip: win_sound.wav
    └── StopOthersBeforePlay: true
```

### BlockClearFeedbackPlayer（方块消除动画）

方块消除时播放旋转缩小动画：

```csharp
[Header("动画设置")]
public float duration = 0.3f;           // 动画时长
public float rotationAngle = 90f;       // 旋转角度
public float endScale = 0f;             // 最终缩放
public Ease rotationEase = Ease.InQuad; // 旋转缓动
public Ease scaleEase = Ease.InQuad;    // 缩放缓动
```

### 创建自定义反馈播放器

```csharp
public class MyFeedbackPlayer : FeedbackPlayer
{
    [Header("自定义设置")]
    [SerializeField] private float effectDuration = 0.5f;
    
    public override void Play(FeedbackContext context)
    {
        // 获取位置
        Vector3 position = context.WorldPosition;
        
        // 获取方块信息
        var blockType = context.BlockType;
        
        // 播放你的效果
        PlayMyEffect(position, blockType);
    }
    
    // 可选：重写 CanPlay 添加额外条件
    public override bool CanPlay(FeedbackContext context)
    {
        if (!base.CanPlay(context)) return false;
        
        // 只对特定方块类型播放
        return context.BlockTypeId == "Star";
    }
    
    private void PlayMyEffect(Vector3 position, BlockTypeData blockType)
    {
        // 实现效果逻辑
    }
}
```

### 注册反馈播放器

反馈播放器在 `OnEnable` 时自动注册到 `FeedbackDispatcher`：

```csharp
protected virtual void OnEnable()
{
    FeedbackDispatcher.Register(this);
}

protected virtual void OnDisable()
{
    FeedbackDispatcher.Unregister(this);
}
```

---

## 事件系统

### EventBus（事件总线）

模块间解耦通信的核心：

```csharp
public interface IEventBus
{
    void Publish<T>(T evt) where T : IEvent;
    void Subscribe<T>(Action<T> handler) where T : IEvent;
    void Unsubscribe<T>(Action<T> handler) where T : IEvent;
}
```

### 游戏事件列表

| 事件类 | 触发时机 | 主要数据 |
|--------|----------|----------|
| `ShapeCreatedEvent` | 形状创建 | Shape, SourceChessboard |
| `ShapePlacedEvent` | 形状放置 | Shape, TargetChessboard, Position |
| `ShapeRemovedEvent` | 形状移除 | Shape, SourceChessboard |
| `ShapePickedUpEvent` | 形状拾取 | Shape, WorldPosition, IsFromBoard |
| `BlockDestroyedEvent` | 方块销毁 | Block, Chessboard, Position |
| `LinesClearedEvent` | 行列消除 | LineCount, ClearedRows, ClearedColumns |
| `MatchClearedEvent` | 匹配消除 | MatchCount, ClearedPositions |
| `ComboEvent` | 连击触发 | ComboCount, Score, Position |
| `GridClearedEvent` | 棋盘全消 | Chessboard, ChessboardIndex |
| `GameStateChangedEvent` | 状态改变 | NewState, OldState |
| `GameOverEvent` | 游戏结束 | Reason, FinalScore |
| `GameWinEvent` | 游戏胜利 | FinalScore |
| `LayoutChangedEvent` | 布局切换 | SlotId, NewLayoutIndex |
| `CollectionProgressChangedEvent` | 收集进度 | BlockTypeId, CurrentCount |
| `ScoreChangedEvent` | 分数变化 | CurrentScore, Delta, Source |
| `ComboChangedEvent` | 连击变化 | ComboCount, Multiplier |

### 事件使用示例

```csharp
// 订阅事件
private void OnEnable()
{
    eventBus.Subscribe<ShapePlacedEvent>(OnShapePlaced);
  eventBus.Subscribe<LinesCleareared);
}

private void OnDisable()
{
    eventBus.Unsubscribe<ShapePlacedEvent>(OnShapePlaced);
    eventBus.Unsubscribe<LinesClearedEvent>(OnLinesCleared);
}

private void OnShapePlaced(ShapePlacedEvent e)
{
    Debug.Log($"形状放置在 {e.Position}");
}

private void OnLinesCleared(LinesClearedEvent e)
{
    Debug.Log($"消除 {e.LineCount} 行，得分 {e.TotalScore}");
}
```


---

## 响应式布局系统

支持横屏/竖屏自动切换布局。

### OrientationDetector（方向检测器）

检测屏幕方向变化：

```csharp
public class OrientationDetector : MonoBehaviour
{
    public event Action<ScreenOrientationType> OnOrientationChanged;
    public ScreenOrientationType CurrentOrientation { get; }
    
    public void Initialize();
    public void CheckForOrientationChange();
}

public enum ScreenOrientationType
{
    Portrait,   // 竖屏
    Landscape   // 横屏
}
```

### OrientationLayoutData（方向布局数据）

为每个方向配置独立的布局：

```csharp
[Serializable]
public class OrientationLayoutData
{
    public ScreenOrientationType Orientation;  // 屏幕方向
    public Vector2 ScreenPosition;             // 该方向下的位置
    public Vector2 FitToArea;                  // 自适应区域大小
    public float ScaleFactor;                  // 缩放因子
}
```

### 配置响应式布局（*配置棋盘布局*）

在 `GridConfigEntry.OrientationLayouts` 中配置：

```
GridConfigEntry:
├── SlotId: "Main"
├── ScreenPosition: (0, 100)  # 默认位置
└── OrientationLayouts:
    ├── [0] Portrait (竖屏)
    │   ├── ScreenPosition: (0, 150)
    │   ├── FitToArea: (350, 350)
    │   └── ScaleFactor: 1.0
    │
    └── [1] Landscape (横屏)
        ├── ScreenPosition: (-200, 0)
        ├── FitToArea: (400, 400)
        └── ScaleFactor: 0.9
```

### 配置其他组件布局（OrientationActiveSwitcher）（*配置编辑器中其他组件布局*）

`OrientationActiveSwitcher` 用于处理棋盘以外的其他组件（如 UI、按钮、面板等）的横竖屏切换：

```
OrientationActiveSwitcher:
└── Layouts: array
    └── [0] OrientationObjectLayout
        ├── Target: GameObject          # 目标物体
        │
        ├── LandscapeActive: true       # 横屏时是否激活
        ├── LandscapePosition: Vector3  # 横屏位置
        ├── LandscapeScale: Vector3     # 横屏缩放
        │
        ├── PortraitActive: true        # 竖屏时是否激活
        ├── PortraitPosition: Vector3   # 竖屏位置
        ├── PortraitScale: Vector3      # 竖屏缩放
        │
        └── [UI专用]
            ├── IsUI: bool                      # 是否为UI组件
            ├── LandscapeAnchoredPosition       # 横屏锚点位置
            ├── LandscapeSizeDelta              # 横屏尺寸
            ├── PortraitAnchoredPosition        # 竖屏锚点位置
            ├── PortraitSizeDelta               # 竖屏尺寸
            └── SwitchAnchors: bool             # 是否切换锚点预设
```

### 布局切换流程

```
屏幕尺寸变化
      ↓
OrientationDetector.CheckForOrientationChange()
      ↓
检测到方向改变
      ↓
触发 OnOrientationChanged 事件
      ↓
发布 LayoutOrientationChangedEvent
      ↓
      ├── LayoutSwitcher 接收事件
      │         ↓
      │   更新所有棋盘位置和大小（OrientationLayouts）
      │
      └── OrientationActiveSwitcher 接收事件
                ↓
          更新其他组件的激活状态、位置和缩放
```

---

## 预制体配置

项目中大部分视图组件都是动态创建的，不再依赖预制体。配置参数通过代码传递或在 ScriptableObject 中配置。

### CellView 运行时子对象

CellView 在运行时会生成 5 个子对象，每个都是带有 SpriteRenderer 的 GameObject：

```
CellView
├── CellBackground      # 格子背景（sortingOrder: 0, Z: 0）
│   └── 显示格子的底色/背景图，通过 GridConfig 配置
│
├── BlockBackground     # 方块背景层（sortingOrder: 1, Z: -0.05）
│   └── 特殊方块的背景精灵，默认隐藏
│
├── Block               # 方块前景（sortingOrder: 2, Z: -0.1）
│   └── 显示实际放置的方块
│
├── PreviewBackground   # 预览背景层（sortingOrder: 3, Z: -0.12）
│   └── 拖动时特殊方块的预览背景，默认隐藏
│
└── Preview             # 预览虚影（sortingOrder: 4, Z: -0.15）
    └── 拖动形状时显示的放置预览，默认隐藏
```

| 子对象 | SortingOrder | 默认状态 | 用途 |
|--------|-------------|----------|------|
| CellBackground | 0 | 启用 | 格子背景，通过 GridConfig 配置 |
| BlockBackground | 1 | 禁用 | 特殊方块的背景层 |
| Block | 2 | 禁用 | 实际方块显示 |
| PreviewBackground | 3 | 禁用 | 预览时特殊方块的背景 |
| Preview | 4 | 禁用 | 拖动形状时的放置预览 |

### 拖动形状外观配置

拖动形状的外观通过 `BoardInteractionController` 组件配置（动态添加到 SceneInitializer 所在的 GameObject）：

| 参数 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| DragShapeAlpha | float | 0.7 | 拖动时形状的透明度 |
| InvalidPlacementColor | Color | (1,0.3,0.3,0.5) | 无法放置时的颜色提示 |
| CellPreviewAlpha | float | 0.5 | 格子预览虚影的透明度 |
| BaseDragOffsetY | float | 30 | 基础拖动偏移（像素） |
| PerBlockOffsetY | float | 15 | 每个方块额外偏移（像素） |

### GoalPanel 预制体

路径：`Assets/Resources/Prefab/GoalPanel.prefab`

收集目标显示面板，包含 `CollectionGoalDisplay` 组件的配置。这是目前唯一需要使用预制体的 UI 组件。

1. 在 Project 窗口中找到预制体
2. 双击打开预制体编辑模式
3. 在 Inspector 中修改属性
4. 点击 Save 保存修改
5. 退出预制体编辑模式

**提示**：修改预制体会影响所有使用该预制体的场景。如果只想修改特定场景的效果，可以在场景中的实例上修改并选择 "Apply Override" 或保持实例覆盖。

---

## 自定义扩展指南

### 添加新的方块类型

1. 打开 `BlockTypeCollection` 配置
2. 添加新的 `BlockTypeData`
3. 设置 TypeId、Color、Sprite

### 添加新的形状

1. 打开 `ShapeLibrary` 配置
2. 添加新的 `ShapeTemplate`
3. 设置 TemplateId 和 Offsets

### 添加方块行为

创建自定义行为脚本：

```csharp
[CreateAssetMenu(fileName = "ExplosiveBehavior", menuName = "BlockPuzzle/Behaviors/Explosive")]
public class ExplosiveBehavior : BlockBehaviorBase
{
    public int ExplosionRadius = 1;
    
    public override void OnDestroyed(Block block, Chessboard chessboard, Vector2Int position)
    {
        // 爆炸时消除周围方块
        for (int dx = -ExplosionRadius; dx <= ExplosionRadius; dx++)
        {
            for (int dy = -ExplosionRadius; dy <= ExplosionRadius; dy++)
            {
                var targetPos = position + new Vector2Int(dx, dy);
                if (chessboard.IsValidPosition(targetPos))
                {
                    chessboard.RemoveBlock(targetPos);
                }
            }
        }
    }
}
```

### 添加新的消除规则

```csharp
[CreateAssetMenu(fileName = "SquareMatchRule", menuName = "BlockPuzzle/Rules/SquareMatch")]
public class SquareMatchRuleConfig : ScriptableObject, IMatchRule
{
    public int SquareSize = 2;
    public int ScorePerSquare = 200;
    
    public List<MatchResult> FindMatches(Chessboard chessboard)
    {
        var results = new List<MatchResult>();
        
        // 检测 NxN 方块区域
        for (int x = 0; x <= chessboard.Config.Width - SquareSize; x++)
        {
            for (int y = 0; y <= chessboard.Config.Height - SquareSize; y++)
            {
                if (IsSquareFilled(chessboard, x, y, SquareSize))
                {
                    var positions = GetSquarePositions(x, y, SquareSize);
                    results.Add(new MatchResult
                    {
                        Positions = positions,
                        Score = ScorePerSquare
                    });
                }
            }
        }
        
        return results;
    }
    
    private bool IsSquareFilled(Chessboard board, int startX, int startY, int size)
    {
        for (int dx = 0; dx < size; dx++)
        {
            for (int dy = 0; dy < size; dy++)
            {
                var cell = board.GetCell(new Vector2Int(startX + dx, startY + dy));
                if (cell == null || !cell.HasBlock) return false;
            }
        }
        return true;
    }
    
    private List<Vector2Int> GetSquarePositions(int startX, int startY, int size)
    {
        var positions = new List<Vector2Int>();
        for (int dx = 0; dx < size; dx++)
        {
            for (int dy = 0; dy < size; dy++)
            {
                positions.Add(new Vector2Int(startX + dx, startY + dy));
            }
        }
        return positions;
    }
}
```

### 添加新的反馈效果

```csharp
public class ScreenShakeFeedbackPlayer : FeedbackPlayer
{
    [Header("震动设置")]
    [SerializeField] private float shakeDuration = 0.2f;
    [SerializeField] private float shakeStrength = 0.1f;
    
    private Camera mainCamera;
    private Vector3 originalPosition;
    
    private void Awake()
    {
        mainCamera = Camera.main;
    }
    
    public override void Play(FeedbackContext context)
    {
        if (mainCamera == null) return;
        
        // 根据消除数量调整震动强度
        float strength = shakeStrength;
        if (context.ClearedBlockCount > 10)
        {
            strength *= 1.5f;
        }
        
        StartCoroutine(ShakeCoroutine(strength));
    }
    
    private IEnumerator ShakeCoroutine(float strength)
    {
        originalPosition = mainCamera.transform.position;
        float elapsed = 0f;
        
        while (elapsed < shakeDuration)
        {
            float x = Random.Range(-1f, 1f) * strength;
            float y = Random.Range(-1f, 1f) * strength;
            
            mainCamera.transform.position = originalPosition + new Vector3(x, y, 0);
            
            elapsed += Time.deltaTime;
            yield return null;
        }
        
        mainCamera.transform.position = originalPosition;
    }
}
```

## 常见问题

### Q: 形状无法放置？

检查以下几点：
1. 目标棋盘的 `AllowPlaceShape` 是否为 true
2. 放置位置是否有足够空间
3. 格子状态是否为 Available

### Q: 消除不触发？

检查以下几点：
1. GridConfig 是否配置了 MatchRuleConfigs
2. 消除规则配置是否正确（CheckRows/CheckColumns）
3. 是否真的填满了整行/整列

### Q: 音效不播放？

检查以下几点：
1. SoundFeedbackPlayer 是否启用
2. EventConfigs 中是否配置了对应事件
3. AudioClip 是否正确引用
4. 全局静音是否开启（SoundFeedbackPlayer.GlobalMuted）

### Q: 响应式布局不生效？

检查以下几点：
1. 棋盘布局：检查 OrientationLayouts 是否配置
2. 其他组件：检查 OrientationActiveSwitcher 是否配置
3. OrientationDetector 是否初始化
4. 是否有 LayoutSwitcher 组件处理棋盘切换

### Q: 如何调试形状队列？

使用 ShapeQueueManager 的调试方法：
```csharp
Debug.Log(shapeQueueManager.GetDebugInfo());
// 输出: "[ShapeQueue] 流式模式, 轮次 1, 队列: 2, 批次待放置: 1"
```

### Q: 如何实现自定义通关条件？

1. 订阅相关事件（如 LinesClearedEvent）
2. 在事件处理中检查条件
3. 满足条件时发布 GameWinEvent

```csharp
private int totalLinesCleared = 0;
private int targetLines = 10;

private void OnLinesCleared(LinesClearedEvent e)
{
    totalLinesCleared += e.LineCount;
    if (totalLinesCleared >= targetLines)
    {
        eventBus.Publish(new GameWinEvent(statistics.TotalScore));
    }
}
