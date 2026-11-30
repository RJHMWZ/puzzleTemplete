# 特殊关卡完整迁移核对矩阵

本文件记录“原编辑器定义”与 `puzzleTemplete` 运行时之间已经从源码核对到的事实。它不是把未知机制标成已支持的承诺；只有协议、运行时、资源和 WebGL 验收全部通过，状态才可改为 `SUPPORTED`。

## 核对范围

- 原编辑器：`Assets/Scripts/Definitions/BlockDefinitionCatalog.cs`、`Assets/Scripts/LevelData/BlockPuzzleLevelConfig.cs`、`Assets/Scripts/Services/LevelJsonExportService.cs`。
- 目标运行时：`Assets/Scripts/Systems/ExternalPreviewConfigAdapter.cs`、`ExternalBlockTypeResolver.cs`、`SceneInitializer.cs`、`ShapeFactory.cs`、`GameSession.cs`、`MatchExecutor.cs`、`CollectionTracker.cs`、`Assets/Scripts/Core/Cell.cs`、`Chessboard.cs`。
- 资源入口：目标 `Assets/Resources`（由 `luna.json` 的 `unity.assets.export` 配置导出）。

## 能力矩阵（迁移前目标承载点快照）

下表保留最初探查目标工程时的缺口快照；客户端运行时迁入后的最新结论以“客户端玩法核验与迁移状态”章节为准，不能把本表的“未知/需新建”误读成当前仍未复制源码。

| 原类型 | variant 数量/资源文件 | 原编辑器几何与语义 | 目标承载点核对结果 | 状态 |
|---|---:|---|---|---|
| Normal (1) | 7 定义；`Image/1-0..1-7.png` | base，单格；普通匹配方块 | `ExternalPreviewConfigAdapter.IsValidBlock`、`ExternalBlockTypeResolver.Resolve`、`Block`/`Cell`/`MatchExecutor` | 已存在可复用 |
| Gem (2) | 6 定义；`Image/2-0..2-6.png` | base，单格；可作为目标 | 目标只明确有 `kind=Jewel` 的外部解析，未发现旧 `Gem` 语义适配 | 存在但不足 |
| FruitBasket (3) | 3 定义；资源另有 `Image/3-0..3-4.png` | base，单格；可作为目标 | 未找到目标运行时类型、行为或协议映射 | 未知/需新建 |
| MailBox (4) | 1 定义；`Image/4-0..4-1.png` | base，单格；可作为目标 | 未找到目标运行时类型、行为或协议映射 | 未知/需新建 |
| GiftBox (5) | 5 定义；`Image/5-0..5-5.png` | base，2x2 anchor；可作为目标 | 目标 `Cell` 只有单格 `Block?`，未找到多格 anchor/拆解行为 | 未知/需新建 |
| TargetBox (6) | 1 定义；`Image/6-0..6-1.png` | base，2x2 anchor；不可作为目标 | 客户端 `MechanicMultiCellRuntime.TargetBoxContainerHandler` 已迁移；视觉依赖现位于 `Assets/Effect/Targetbox`（源 `Assets/Effect/block/Targetbox`） | 待 Unity 验收 |
| JewelryBox (7) | 2 定义；`Image/7-0..7-2.png` | base，单格；可作为目标 | 未找到目标运行时类型、行为或协议映射 | 未知/需新建 |
| CupHolder (8) | 12 定义；`Image/8-0..8-12.png` | base，多格 anchor（1x3/1x4/1x5/1x6/1x7/1x8 及横向） | 未找到多格占用、旋转/消除语义承载点 | 未知/需新建 |
| BirdNest (9) | 5 定义；`Image/9-0..9-5.png` | base；variant 1-4 为 2x2 鸟窝 anchor，variant 5 为 1x1 孵化小猫；可作为目标 | 客户端 `MechanicResolver`/`MechanicBoardRuntime` 已迁移；注册表明确 9-5 为单格状态 | 待 Unity 验收 |
| Pointer (10) | 2 定义；`Image/10-0..10-2.png` | base，单格；横/纵指针 | 客户端 `MechanicResolver.TriggerBaseFromLineClearEvent`、`MechanicOverlayView` 已迁移；视觉依赖现位于 `Assets/Effect/Pointer`（源 `Assets/Effect/block/Pointer`） | 待 Unity 验收 |
| Rabbit (11) | 3 定义；`Image/11-0..11-3.png` | base，单格；可作为目标 | 客户端 `MechanicResolver.HandleRabbit`、`MechanicBoardRuntime.ApplyRabbitGravity` 已迁移；视觉依赖现位于 `Assets/Effect/rabbit`（源 `Assets/Effect/block/rabbit`） | 待 Unity 验收 |
| Penguin (12) | 1 定义；`Image/12-0..12-1.png` | base，单格；可作为目标 | 客户端 `MechanicResolver.HandlePenguinClearEvent`、`MechanicBoardRuntime.ApplyPenguinGravity` 已迁移；视觉依赖现位于 `Assets/Effect/Penguin`（源 `Assets/Effect/block/Penguin`） | 待 Unity 验收 |
| Pipe (13) | 12 定义；`Image/13-0..13-12.png` | base，单格 path-like 部件；起点/拐角/延伸 | 未找到路径连通、旋转或消除实现 | 未知/需新建 |
| Crystal (14) | 8 定义；`Image/14-0..14-8.png` | base，单格 path-like 部件 | 未找到路径连通或特殊消除实现 | 未知/需新建 |
| BlockGroup (15) | 1 定义；`Image/15-0..15-1.png` | base，组块；不可作为目标 | 目标 `Shape`/`ShapeId` 可表示普通形状归属，但未找到旧 BlockGroup 语义/不可嵌套约束 | 存在但不足 |
| Curtain (20) | 23 定义；`Image/20-0..20-23.png` | overlay，多格 anchor；颜色与 `requiredClearCount` | 目标 `Cell` 只有一个 `CurrentBlock`；未找到 overlay 层、幕布计数/解锁行为 | 未知/需新建 |
| Gopher (21) | 3 定义；`Image/21-0..21-3.png` | overlay，单格；可作为目标 | 未找到 overlay 或地鼠行为 | 未知/需新建 |
| Ice (22) | 2 定义；`Image/22-0..22-2.png` | overlay，单格；1/2 HP，不可作为目标 | 未找到 HP/受击/overlay 行为 | 未知/需新建 |

## 已确认的目标链路

目标工程真实存在：

`ConfigManager.ExternalPreviewJson` → `SceneInitializer.Initialize` → `ExternalPreviewConfigAdapter.Build` → `ExternalBlockTypeResolver` → `LevelConfig.GridConfigs/InitialBlocks` → `SceneInitializer.LoadLevel`。

目标工程真实存在：

- `ShapeFactory.CreateWithColorMode` 会读取 `ShapeVariant.SpecialBlocks`，但它只按 `Count/Chance` 随机替换 `BlockTypeData`，不是 18 类旧机制的行为实现。
- `GameSession.Initialize`、`MatchExecutor.ExecuteMatches`、`CollectionTracker.OnBlockDestroyed` 已形成收集目标的运行时事件链。
- `GridConfigEntry.CellStates` 由 `LayoutProgressionManager.ApplyCellStates` 应用，可承载普通可用/不可用/锁定格；它不能证明 overlay/multi-cell/path 已迁移。
- `isCheckDie` 在 `ExternalGroup` 中保留；当前没有新增语义，必须仅做 true/false 对 Normal 组装等价回归。
- `version` 不作为校验门槛，缺失、1、5、999 的兼容测试已存在。

## 客户端玩法核验与迁移状态

原“当前硬缺口”结论只针对编辑器工程本身；本次已按用户补充的客户端工程重新核验，真实玩法来源是：

`C:/workspace/unityProject/moreblockpuzzleclient-release-v1/moreblockpuzzleclient-release-v1`

客户端已确认存在并已迁移到目标的运行时模块：

### 协议边界（已从客户端源码确认）

- 客户端 `MechanicBlockTypes.cs` 定义的真实机制类型码为 `1/2/3/4/5/6/7/8/9/10/11/12/13/14/15/20/21/22`，分别覆盖 Normal、Gem、FruitBasket、MailBox、GiftBox、TargetBox、JewelryBox、CupHolder、BirdNest、Pointer、Rabbit、Penguin、Pipe、Crystal、BlockGroup、Curtain、Gopher、Ice。
- 客户端这套 `MechanicLevelConfig`/`MechanicJsonCodec` 使用 legacy `board` 数组协议；这些机制的玩法由 `MechanicBoardRuntime`、`MechanicMultiCellRuntime`、`MechanicResolver` 和 `MechanicPreviewBridge` 实现。
- 客户端源码中没有名为 `TargetBlock` 的机制类型码。目标工程已有的 `TargetBlock_red/green` 属于目标项目原有的 modern `BlockTypeCollection` 资产，不是客户端上述机制的证据；不得用它替代或推断客户端特殊玩法。
- 因此当前正确结论是：客户端 18 类机制的源码/资源已迁移，行为仍须 Unity PlayMode/WebGL 逐类验收；modern `kind=TargetBlock` 只能作为目标工程既有能力单独维护，不能宣称为客户端机制迁移完成。

- `MechanicShared/MechanicBlockDefs.cs`、`MechanicRuntimeData.cs`、`MechanicJsonCodec.cs`、`MechanicValidator.cs`。
- `MechanicPreview/MechanicBoardRuntime.cs`、`MechanicResolver.cs`、`MechanicMultiCellRuntime.cs`、`MechanicProjectAdapter.cs`、`MechanicPreviewBridge.cs`。
- `MechanicVisualRegistry`、`MechanicAudioRegistry` 及其 Resources 资源、`Resources_Ivy` 依赖、`Effect prefabs` 缺失文件；4 个引用客户端 `SpineEffectPlayer` 的机制/行消除预制体已改挂目标模板适配器 `MechanicSpineEffectAdapter`，未直接复制客户端脚本。
- 目标 `MatchExecutor` 已提供 `BeforeBlockClear` 接管点，`GameEvents` 已补齐顺序视觉到达和清除位置字段，收集追踪/飞行反馈/机制层级/步数接口已接回。

协议接线：

- 客户端/编辑器原生导出的 `version/target/board/curtains/blockQueue` legacy JSON，由 `SceneInitializer` 识别后交给 `MechanicPreviewBridge`。
- 中台现有的 `board` 对象 + `rounds` envelope 仍由 `ExternalPreviewConfigAdapter` 处理；`version` 缺失或任意值不作为门槛。
- 不支持的机制不会再回退为 Normal；legacy JSON 结构校验失败时拒绝部分应用。
- `isCheckDie` 保留在 `ExternalGroup` 协议中，当前仍按原 Normal 组装链路传递，未擅自增加语义。

资源迁移记录：

- 编辑器 Image：232 个文件（116 PNG + 116 `.meta`），SHA-256 全部一致。
- 客户端 Resources：只补齐目标不存在的 2726 个文件，避免覆盖目标现有配置；`Resources_Ivy` 补齐 44 个依赖文件；`Effect prefabs` 补齐 53 个文件。
- `MechanicVisualRegistry` 的 107 个 GUID 在目标 Assets 中已全部可解析。
- 为闭合 Spine 预制体依赖，已将客户端 `Assets/Effect/block` 的 245 个文件（PNG/材质/图集/SkeletonData/JSON/TXT 及对应 `.meta`）完整复制到目标 `Assets/Effect` 下的对应机制目录，保留源 GUID；其中指针、TargetBox、企鹅、兔子的 SkeletonData GUID 已逐项存在。此前目标仅有 `Assets/Effect prefabs/block/*.prefab` 的引用，缺少这些 SkeletonData，导致棋盘特殊元素被透明占位且 Unity 报缺失引用。
- 机制预制体中原客户端 `SpineEffectPlayer` 的 4 个挂载点已替换为目标模板适配器；客户端资源中的 `adship.prefab` 仍引用无目标对应物的 `AdSkipTrigger`，因不属于机制玩法且未被 1014 链路引用，暂不猜测其广告语义。

### 1014/special_4 数据语义核验（必须先看这一条）

原客户端 `Assets/Resources/MechanicLevels/special_4.json` 的 `target.values` 是
`10_1 x100、6_1 x10、12_1 x10、11_1 x10`，但其 `board`/`curtains` 中实际只出现了
`10`、普通块/冰覆盖、`15` 和 `20`，没有 `6`、`11`、`12` 实体。原客户端源码也没有
“从指针或 BlockGroup 自动生成 TargetBox/兔子/企鹅”的路径：TargetBox 只有在显式
`type=6` 多格实体存在时才会产生箱内收集；兔子/企鹅只处理显式 `type=11/12` 实体。
因此这份 JSON 在原运行时同样会显示四个目标，但其中三项目标没有来源，不能靠补图片
或改锚点解决。目标桥接已增加 warning，明确指出缺失实体；未擅自改写中台 JSON 或新增
协议外的生成规则。要让 1014 成为可完成关卡，需要提供包含 `6/11/12` 实体的正式
JSON，或提供中台约定的生成字段后再按该协议实现。

当前仍需 Unity 真机验收的项目：

1. Unity AssetDatabase 重新导入后检查 Sprite/Prefab/Spine 引用和场景实例化。
2. EditMode/PlayMode 覆盖至少 Normal、FruitBasket、GiftBox、Curtain、Gopher、Ice、Pipe、Crystal、BirdNest、BlockGroup、Penguin、Pointer、CupHolder、TargetBox、MailBox、JewelryBox。
3. 用中台粘贴 legacy 特殊关卡 JSON 运行 1004/1014 场景并导出 WebGL，确认桥接日志、棋盘视觉、目标收集和失败/胜利状态。

## LevelConfig Inspector 首个可验收样板

已在 `LevelConfig` Inspector 增加“特殊关卡编辑器（完整 JSON）”区域。当前 1014 使用的
`Assets/Resources/Config/Level/ChallengeLevel.asset` 已写入 `Assets/Resources/MechanicLevels/all_special_elements.json`，
用于一次性展示客户端确认的 18 类机制；`special_4.json` 仍可通过 Inspector 按钮载入回归。不改变原有
Normal/Jewel 编辑字段。编辑区
可直接粘贴完整 JSON，也可按真实 legacy 编码编辑 8x8 基础/覆盖层、目标、窗帘和 5x5 候选队列。
多格基础元素遵循客户端 legacy 约定，只在 JSON 顶部锚点写入一组 `[type, variant]`，其余 footprint
格仅在 Inspector 中以 `↳` 预览；解析旧的重复 footprint 时仅对无歧义的同值占用做归一化。橡皮擦点击
footprint 任意格会尝试删除同一逻辑实体；窗帘仍
使用独立 `curtains` 锚点，不伪造到 board 数组中。

“加载全类型样例”按钮对应 `Assets/Resources/MechanicLevels/all_special_elements.json`，该样例经
客户端类型码和目标校验器验证，覆盖 18 个已确认机制类型（1–15、20–22），用于逐类检查资源绑定和
footprint/路径编码；它是编辑器覆盖样例，不宣称所有目标组合都已经具备可通关规则。

`MechanicLevelDocument` 只把已知 legacy 字段映射到运行时模型，导出时保留原始根对象，因此：

- `version` 缺失、1、5、999 均不被编辑器强制改写；
- `rounds`、`rounds.groups[].isCheckDie` 和未知根字段原样保留；
- `isCheckDie` 只允许写回 JSON，不新增或推断玩法行为；
- `SceneInitializer` 在没有中台输入时也可使用 `LevelConfig.SpecialMechanicJson` 走同一个
  `MechanicPreviewBridge`，方便本地 PlayMode 验收；中台输入存在时仍以中台输入优先。

## 可执行验收点

1. 在 Unity 选中任意 `LevelConfig`，点击“加载 special_4”，确认出现 8x8 棋盘、4 个窗帘、4 个候选和目标三元组；点击“回写 JSON”后用文本工具比较 `board/curtains/blockQueue` 语义不变。
2. 粘贴包含 `version:999`、`rounds`、`isCheckDie` 和未知字段的 JSON，应用、修改一个已知棋盘格、回写并再次导入；确认上述字段仍存在且未知字段值未变。
3. 在“特殊元素工具”点击“加载全类型样例”，确认类型码 1–15、20–22 均可生成；切换 registry 中的至少一个多格元素，点击 footprint 内任意格擦除，再回写 JSON，确认只保留顶部锚点且校验器不得报告越界或半 footprint。
4. 执行菜单 `Tools/Puzzle/Validate Mechanic Assets`：所有迁移目录 `.meta`/GUID、VisualRegistry 序列化引用和预制体依赖闭包通过；已知 `AdSkipTrigger` 仅作为非机制广告 warning。
5. EditMode 运行 `MechanicLevelDocumentTests` 与既有 `ExternalPreviewConfigAdapterTests`；必须覆盖 special_4 round-trip、版本缺失/1/5/999、Normal/Jewel、`isCheckDie` true/false 等价。
6. PlayMode 打开 1014（或 1004），不粘贴时使用 Inspector 中的 `SpecialMechanicJson`；再以中台粘贴同一 JSON，确认两次均由 `MechanicPreviewBridge` 应用且目标、窗帘、队列和至少一个特殊元素行为一致。对 `special_4` 必须同时确认日志指出 `6/11/12` 没有显式实体；可用目标工程已导入的 `Assets/Resources/MechanicLevels/special_2.json` 作为显式 TargetBox/兔子/企鹅的可视化回归样本。
7. 以相同 JSON 构建 WebGL，通过中台完整粘贴替换；确认 WebGL 只承担“接收 JSON 并游玩”，不要求运行 Unity 编辑器 UI。
