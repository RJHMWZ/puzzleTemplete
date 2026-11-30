# ChallengeLevel 特殊关卡移植交接

更新时间：2026-09-16

> **2026-09-16 候选形状混色根因修正（未构建）**：`ChallengeLevel.asset` 的 `ShapeVariants` 虽然已配置 `ColorMode: 2`（`RandomSingleColor`）和 `RandomColorPool: Green/Orange`，但每个变体仍残留 `SpecialBlocks`（`TargetBlock_red/green`，概率 0.15），`ShapeFactory` 会在普通颜色生成后逐格覆盖这些特殊类型，造成截图中一个候选形状同时出现多种颜色。现将规则收敛到 `ShapeFactory` 的 ChallengeLevel 分支：即使旧变体误设 `RandomPerBlock` 也只为整个候选形状抽取一次颜色；同时 ChallengeLevel 候选队列不再注入 `SpecialBlocks`，特殊元素仍由棋盘/特殊关卡 JSON 生成。1004 的原生 `ShapeFactory` 逻辑不变。未构建，需用户重新生成后确认三个候选形状各自单色且只出现绿色或橙色。

> **2026-09-16 编译错误修复（未构建）**：`ExternalPreviewConfigAdapter.ResolveBlockType` 误调用了 `ExternalBlockTypeResolver` 内部私有的 `MarkUsed`，导致 `CS0103`。现改为在当前适配器内直接安全登记 `forcedNormalType.TypeId`，不改变 Green/Orange 选色逻辑。已静态确认该文件不再含未解析的 `MarkUsed` 调用，未执行 Unity/Luna/WebGL 构建。

> **2026-09-16 候选队列对齐修正（未构建）**：复核发现不是把 1004 的 `ScreenPosition` 生搬到 1014；ChallengeLevel B/C/D 的 `x=-3/0/3,y=-4.5` 是当前特殊关卡竖屏布局，保留不改。真正的几何错位在 `MechanicProjectAdapter.CalculateCenteredPosition`：legacy 特殊队列把候选形状垂直居中，而 `GameSession`/`LayoutProgressionManager` 及客户端队列都是“水平居中、底边贴合”。现已统一为 `y=-minY`，使编辑器 legacy 队列、modern envelope 队列和原生 1004 队列使用同一锚点；同时 `LevelConfig.GetAllSlotIds()` 改为保留 `GridConfigs` 序列化顺序，避免 Editor 与 WebGL/IL2CPP 中 A/B/C/D 槽位顺序变化造成数据槽位错配。新增 Editor 回归测试覆盖顺序保持。未执行 Unity/Luna/WebGL 构建。

> **2026-09-16 随机方块颜色与队列模式收敛（未构建）**：复核发现候选队列本身已按槽位选绿色/橙色，但 `ChallengeLevel.asset` 的原生随机池仍配置了 Red/Green/Blue/Yellow/Purple/Pink，JSON 队列耗尽后会回退该池而产生杂色；同时 `MechanicBoardRuntime.QueueBlockGroupScatter` 固定写入 3/2/4/6 四种颜色。现将 ChallengeLevel 全部随机形状池限制为 `Green`/`Orange`，候选槽位会把非零队列标记同步改写为该槽位的单一颜色，BlockGroup 随机路径的每个落点也只从绿色/橙色中选择；并补齐 `TargetBlockTypeCollection` 的 `Orange` 类型，保证原生随机池回退可解析。新增的 `ResolveRandomNormalVariant` 已登记到 `luna.json`。同时将 ChallengeLevel 的 `ShapeFetchMode` 统一为与 1004 相同的 Batch（特殊关卡 JSON 队列仍优先，耗尽后才走原生池）。本次又补上现代 envelope `rounds.groups` 路径：1014 的每个候选 group 在适配时只给 Normal 格子选择一个 Green/Orange，并复用到该形状全部格子；1004 的现代 JSON 仍保留原配置。1004 未改，未执行 Unity/Luna/WebGL 构建。

> **2026-09-16 小猫点击动画恢复（未构建）**：确认一格小猫使用 `BirdNest 9_5`，但该注册项原先只有 `target_catbed` 静态图片、没有 Spine/点击动画，因此 `MechanicBoardRuntime.TryCreateClickAnimationRequest` 会按设计返回 false。客户端已有的可用动画链在 `BirdNest 9_1` 的 `hp=0` 状态（`cat_stand`、`cat_click`、`cat_dead`）。现为 9_5 增加同一 `hp=0` 视觉状态，保留 9_5 的 `width=1/height=1`，点击仍由已有 `MechanicClickInputRouter -> HandleMechanicCellClick -> PlayAnimationRequest` 链路触发；未改 1004。未执行 Unity/Luna/WebGL 构建，用户需重新构建后点击一格小猫确认 `cat_click` 播放及收集逻辑不受影响。

> **2026-09-16 特殊关卡资源替换与规则链修正（未构建）**：`SceneInitializer` 仅在 `ChallengeLevel` 的 legacy 特殊 JSON 下接入 ConfigManager 的尾卡规则（`TimeLimit`/`AutoSkipStep4`）、显示 1014 的 `EndCardWindow 1`、应用 `BGPic`/`WinPic` 和普通方块贴图替换；ConfigManager 的 Game Rules 动态值也仅在该特殊分支读取。这样即使 1004 的 `1004Level.asset` 留有历史 JSON 文本，也不会被误判为特殊关卡，1004 保留场景序列化的原有跳转与资源链；共享的 modern JSON 适配器同样不会用 ConfigManager 覆盖 1004 普通方块。1014 的 `UIManager.hintTextComponent` 已绑定场景 TMP 文本，`HintText`、`EnableHintText`、`HintShowStep` 可驱动提示。ConfigManager/1014 YAML/PlayableTools 中旧 End Card 文本字段已删除。1014 `SoundFeedbackPlayer` 的消除音配置为 `lianji1`→`lianji5`（1~5 连续消除，窗口 999 秒）；legacy blockQueue 的非零值只保留形状占用/编辑器协议，实际候选按客户端规则整形统一为单一颜色，并且每个候选只从绿色/橙色中选一种。另修正特殊运行时镜像普通块的颜色映射，并移除 Luna 不支持的 `AudioClip.LoadAudioData` 调用。未执行 Unity/Luna/WebGL 构建，需用户构建后逐项验收尾卡、提示、资源替换和音效，且回归 1004。

> **2026-09-16 预览框尺寸根因与修正（未构建）**：用户确认当前画面实际只有一列，但预览框尺寸明显越界。复核发现 1014 场景 `scaleWithCell: 0`，`LineClearPreviewFeedbackPlayer.GetEffectScale` 因而直接使用固定 `baseScaleX=1.52/baseScaleY=1.5`；`stretchToLineLength` 在已绑定 Spine 预制体时不会参与缩放。现新增 `fitSpinePreviewToGrid`，在 Spine 首帧网格初始化后读取实际 `Renderer.bounds`，将目标行/列的世界长度与预览框当前世界长度做统一比例适配，保留客户端原始厚度/光晕比例，额外增加 `lineLengthPaddingCells=1` 的首尾余量，避免 Canvas/父级缩放差异再次越界或把边框压成细线；首帧后再补一次适配，行/列分别传入方向，且仅对绑定 Spine 行列预制体生效，1004 旧 `effectPrefab` 不受影响，lineclear2 不走该适配。`luna.json` 已登记新方法，1014 场景显式开启该开关。未执行 Unity/Luna/WebGL 构建，需用户构建后确认预览框完整包住一列且上下边界与 8 格棋盘对齐，光晕宽度与客户端参考图一致。

> **2026-09-16 用户运行日志复核**：用户提供的实际日志为 `rows=0 columns=3 lineCount=3 useLineClear2=False prefab=duo Preview skin=duoxiao`，随后三次均为 `skin=duoxiao applied=True actual=duoxiao`。用户已确认同一画面实际只有一列，因此该日志只能证明事件载荷错误地报告了 3 列，不能作为“三列画面”的依据；紫黄边框是错误载荷触发的 `duoxiao`，后续必须以画面列数和棋盘边界验收，不能继续把日志数字当作视觉事实。

> **2026-09-16 最新预览截图复核（未构建）**：用户最新截图 `codex-clipboard-30e69668-cac8-4379-b249-d04386773a99.png`（09:53）仍呈现 `gx_02/duoxiao` 的紫黄边框；这次截图时间晚于源码与 `luna.json`（09:52-09:53），因此不能再归因于此前的旧产物。当前已将皮肤选择从“根据克隆对象名猜测”改为由客户端行数契约显式传入：`lineCount<=1` 固定 `danxiao`，`lineCount>1` 固定 `duoxiao`；同时写入 `SkeletonAnimation.initialSkinName` 后再显式 `SetSkin`，防止 Spine 延迟初始化把皮肤改回预制体默认值。Editor/Luna 日志输出 `rows/columns/lineCount/prefab/skin` 及 `applied/actual`。`luna.json` 已登记新方法 `GetPreviewSkinName`。源码括号、JSON 解析和 `git diff --check` 已通过；未执行构建。下一次必须提供同一拖动操作的 `[LineClearPreview]` 两行日志：若 `lineCount=1` 且 `actual=duoxiao`，是 Spine 运行时换肤未生效；若 `lineCount>1`，当前紫黄边框是客户端契约结果，需先确认该操作在客户端是否确实只清一条线，不能再凭截图猜测。

> **2026-09-16 预览截图复核（未构建）**：最新用户截图 `codex-clipboard-8f873f80-031c-44b4-afc3-401c2fb4f2d7.png` 的文件时间为 09:38；工作区 `luna.json` 的 `forceSourcesBasedCompilation=true` 与预览选择链修正写入时间为 09:40，当前磁盘没有 `LunaTemp` 生成物。因此该截图来自修正前的 WebGL 产物，不能作为 09:40 后源码的验收证据。`LineClearPreviewFeedbackPlayer` 现增加 WebGL 调试日志（行/列数量、lineCount、实际预制体）以及按所选 `dan/duo` 预制体显式重设客户端 `danxiao/duoxiao` 皮肤；未执行构建。下一次用户生成包后，先在控制台确认 `[LineClearPreview] ... prefab=dan Preview/duo Preview` 与同一拖动位置的颜色，再判断是否还有运行时选择偏差。

> **2026-09-16 预览资源选择编译阻塞修复（未构建）**：静态复核 `LineClearPreviewFeedbackPlayer.CountPreviewCollectedTargets` 时发现拖动形状目标计数分支误用了不存在的 `counts` 变量，已改为该方法实际返回的 `result` 字典；此前 Luna 生成物仍是旧播放器，不能据此判断当前 `dan/duo` 选择链。客户端资源与 GUID 已逐项确认无误：`danxiao`=`gx_01`（截图中的黄-青-紫渐变边框），`duoxiao`=`gx_02`（紫/黄边框），1014 场景两者引用均存在且未被 `luna.json` 排除。未改变客户端规则：单行/单列选 dan，多行选 duo，完成全部收集目标才选 lineclear2；未构建，需用户在本修复后重新生成，再以同一拖动位置验收颜色与尺寸。

> **2026-09-16 预览样式与客户端选择链修正（未构建）**：对照两张截图确认当前出现的紫色整列边框来自 `block_tips1` 的 `duo` 皮肤，而客户端在对应单行/单列预览应按实际预览行数选择 `dan`；若本次放置同时满足全部收集目标，才切换到 `lineclear2` 的青色 `stand1/stand2`。此前目标播放器只从棋盘现有方块统计收集数量，且 `LineClearPreview` 没有携带拖动锚点，导致包含“将要放入”的目标方块时无法进入客户端的 `lineclear2` 分支。现已在 `FeedbackDispatcher` 缓存最近一次有效拖动网格坐标并传入预览上下文，`LineClearPreviewFeedbackPlayer` 按客户端逻辑把拖动形状落在线/列中的目标方块计入判定；未强行替换或自制特效，也未修改 1004 的回退槽位。源码括号/预处理分支、`luna.json` 解析和 `git diff --check` 均通过；没有执行 Unity/Luna/WebGL 构建，需用户重新生成后在同一拖动位置对照预览颜色、单行 dan、多行 duo 和最终收集 lineclear2。

> 当前状态说明（2026-09-09 后续接手）：项目已被其他 Agent 修改，且现已存在 `.git`。下方旧章节中的实现描述可能是历史状态；涉及音频、铅笔和企鹅粒子时，以本节和当前 Git 工作区源码为准。

## 当前工作区最新检查点（尚待用户构建验收）

> **2026-09-16 客户端预览预制体选择链补齐（未构建）**：静态对照确认客户端 `LineClearPreviewFeedbackPlayer` 并非始终实例化单一 `dan`：单行使用 `dan Preview`，多行使用 `duo Preview`，当本次预览会完成全部收集目标时，行/列分别播放 `lineclear2` 的 `stand1`/`stand2`。目标播放器已保留 1004 的 `effectPrefab` 回退，同时恢复这三种 1014 预制体选择、客户端比例参数、行列中心坐标和收集目标判定；`MechanicSpineEffectAdapter.Play`/完成回调在 `luna.json` 中设为可保留。`1014.unity` 已写入客户端 GUID（dan=`f32c...`、duo=`b5ea...`、lineclear2=`42e633...`）及比例配置。`lineclear2` 的 SkeletonData、Atlas、两套材质、JSON、atlas 文本和贴图已按客户端 SHA-256 原样复制到 `Assets/Resources/Effect/lineclear/lineclear2/`，直接引用的 prefab 也加入 Luna include；不存在同 GUID 复制。未执行 Unity/Luna/WebGL 构建，用户需重新生成后在单行、多行、收集目标即将完成三种拖动位置分别验收预览。现有 `LunaTemp` 仍是旧生成物，不能用于判断本修正是否生效。


> **2026-09-15 预览层首帧复压（未构建）**：最新 `LunaTemp/stage4/develop` 已证明 `LineClearPreviewFeedbackPlayer`、`1014` 场景引用、`dan Preview`、`block_tips1` 图集/材质/SkeletonData/贴图以及 `Spine/Skeleton` 与 `Spine/Blend Modes/Skeleton PMA Additive` shader 均已进入资源 bundle；因此当前“仍不可见”不是 `luna.json` 再次漏包。对照项目已有 `SpineFeedbackPlayer` 的初始化生命周期，预览对象在 `SetActive`/`MechanicSpinePlayer.Play` 后又执行一次 `GameplaySortingOrders.ApplyToHierarchy(LineClearPreview=340)`，并在下一帧再压回 340，防止 Spine 首次 LateUpdate 重建 MeshRenderer 时恢复客户端预制体的排序值 9，导致特效被棋盘遮挡。`luna.json` 已登记 `ReapplyPreviewSortingNextFrame`，源码括号/JSON 解析检查通过；未执行构建，需用户用新产物在可填满一行或一列的拖动位置验证。

> **2026-09-15 预览首帧网格显式初始化（未构建）**：静态检查发现 WebGL 预览路径此前只调用 `MechanicSpinePlayer.Play`；该方法会应用 Spine 姿态，但不会保证 `SkeletonAnimation.Update(0)`/`LateUpdate()` 已经生成首帧网格。`PrepareSpinePreview` 现会在必要时初始化 Skeleton，显式执行 `Update(0)`、`LateUpdate()`，再压回预览排序层；`luna.json` 中该方法也已设为 `excluded:false`，确保下次生成物保留这条路径。未执行构建，用户需重新生成 WebGL 后测试预览。

> **2026-09-15 预览特效资源闭包与初始化（未构建）**：针对 WebGL 仍无行列预览特效，已确认原客户端 `dan Preview.prefab` 的 Spine 数据此前不在目标资源闭包内，且目标预览播放器只实例化预制体、没有走现有 `MechanicSpinePlayer` 的显式初始化链。现将客户端同 SHA-256 的 `dan Preview.prefab`（保留 GUID `f32c5de76552b37468888c20399c4f0f`）及 `block_tips1` 的 Atlas/材质/SkeletonData/JSON/图集贴图和 `.meta` 原样放入 `Assets/Resources`；`luna.json` 的 include 已同步为这些 Resources 路径。`LineClearPreviewFeedbackPlayer` 在实例激活后对 `SkeletonAnimation` 挂载/复用 `MechanicSpinePlayer`，按客户端 `stand1` 播放，并在 Luna 下启用已有的 blend-mode 兼容路径；序列化场景引用 GUID 未改变，行列方向仍按客户端横向预制体（行 0°、列 90°）。静态检查通过：luna JSON 可解析、客户端资源哈希一致、场景/预制体 GUID 闭包完整、`git diff --check` 通过；没有执行 Unity/Luna/WebGL 构建，需用户重新构建后在会触发完整行/列的拖动位置验收。现有 `LunaTemp` 仍可能是旧缓存，不能作为本修正结果。

> **2026-09-15 本轮修正（未构建）**：为响应 1014 当前问题，`SceneInitializer` 已移除游戏失败/胜利完成流程中的默认 `AdSkip()`，保留按钮和明确配置的 AutoSkip 入口；`PlayableTools` 在打开窗口及导出前自动确保 `Manager.ConfigManager` 进入脚本列表，以便生成尾卡 `playgroundOverrides`。`LineClearArtFeedbackPlayer.LineClearArtEntry` 新增 `ScaleMultiplier`，1014 的 cool/sweet/brilliant/wonderful 均设为 1.2；`GameplaySortingOrders` 新增 340 的 `LineClearPreview` 层，拖动方块 360 层会覆盖该预览特效；`CollectionGoalDisplay` 的 1014 容器 `layoutOffset.y` 调整为 -58.4，使 100 高度的 GoalPanel 在 216.8 高度的 GoalsBG 内垂直居中，目标数字仍使用 GoalPanel 右下角锚点。`GameSession.TryPlaceShape` 现在只执行与本次实际放置格相交的匹配，预先已完整的行/列不再被第一块方块误清；特殊方块的 `MatchFoundEvent/BeforeBlockClear` 链路保持不变。仅完成源码/场景静态检查与 `git diff --check`，未执行 Unity、Luna 或 WebGL 构建，需用户自行构建验收上述行为。

> **2026-09-15 1014 艺术字配置纠正（当前最新）**：已对照原客户端确认，1014 的多行消除必须按 2 行=`cool`、3 行=`sweet`、4 行=`brilliant`、5 行以上=`wonderful`，并按拖动方块颜色选择对应的 7 个颜色预制体；不再使用旧的 `Good/Great/Amazing/unbelievable`。`LineClearArtFeedbackPlayer` 保留 1004 的旧配置回退，同时新增客户端颜色选择链路；`FeedbackDispatcher` 在拖动预览时缓存颜色并传给消除事件。`luna.json` 对四个新艺术字目录执行强制包含，使其引用的静态艺术字贴图不会被 `Journey/newduoxiao/` 的历史排除裁掉。1014 场景的尾卡图片引用统一为 `Art/End/1.png`，不删除源文件，仅在 `luna.json` 排除 End/2-9。

- **2026-09-15 艺术字误用根因复核**：现存 `LunaTemp/Assemblies/stage_2/decompiled/BlockPuzzle/Feedback/LineClearArtFeedbackPlayer.cs` 仍是旧编译物（只有 `singleLineArt/multiLineConfigs`，没有 `coolArt/sweetArt/brilliantArt/wonderfulArt`），且其 `project-config.json`/stage4 bundle 仍列出 `Good/Great/Amazing/unbelievable`。这证明旧 WebGL 产物来自过期的 Luna 增量缓存，而不是当前 1014 场景配置。已在 `luna.json` 开启 `forceSourcesBasedCompilation`，并显式排除四个旧艺术字 prefab/PNG；同时显式包含 28 张 1014 静态第 15 帧 PNG。不要把现存 LunaTemp 产物当作修复后的结果，用户下一次构建必须先确认 decompiled 脚本包含 `coolArt/sweetArt/brilliantArt/wonderfulArt`，bundle 不再出现旧四个 prefab。

- 1014 与 1004 的 Combo 资源已隔离：新增无视觉依赖的 `Config/Effect/ChallengeComboConfig.asset`，`ScoreManager` 仅在活动场景名为 1014 时加载它，1004 仍加载原 `ComboConfig`。1014 包可排除旧 ComboConfig、Combo prefab、combo/digit 图片；源文件和 1004 引用保留。
- 1014 场景不再序列化旧 `singleLineArt/multiLineConfigs` 艺术字引用；1004 场景仍保留旧 `Good/Great/Amazing` 配置。新艺术字的 28 个颜色预制体 GUID 与原客户端逐项一致。
- 本轮静态扫描确认新增 48 条排除均不被 1014 场景直接引用，且对应图片/Confetti 资源在当前 1014 运行时代码入口中无调用；`luna.json` 无重复排除。没有为了瘦身删除源文件或 `.meta`。
- 当前 `luna.json` 的 1014 资源候选静态有效载荷约 5.75MB（非 `.meta` 源文件，排除数 267）；静态艺术字迁移后已排除不再被运行时引用的 `ARLRDBD SDF.asset`（源文件和 `.meta` 仍保留），并新增排除 1014 场景/代码均无引用的旧背景、旧块图、旧目标胜利图、旧图标、候选阴影和 Confetti 资源（源文件与 `.meta` 均保留）。剩余主要项为 End/1 约 1.02MB、BGM 约 0.69MB、UI 图标/背景、当前机制和音频。该值不是 Unity 压缩后的最终 bundle 大小。
- 本轮没有删除任何源资源或 `.meta`，也没有执行 Unity/Luna/WebGL 构建；用户构建后应记录资源 bundle 体积并确认首次加载、四档艺术字缩放、End/1 尾卡和 1004 原 Combo 视觉未受影响。

- 本轮追加特殊关卡规则与资源替换修正：`ConfigManager` 保留 `TimeLimit`/`AutoSkipStep4` 作为特殊关卡尾卡规则，移除旧的 End Card 文本字段；`SceneInitializer` 仅在检测到 legacy 特殊 JSON 时显示场景尾卡 Canvas、应用 BGPic/WinPic 与普通方块替换，并移除默认游戏结束跳转。1014 的消除音效序列改为 `lianji1`→`lianji5`，1004 配置未改。
- `GoalPanel.prefab` 与 `Effect/GoalPanel.prefab` 具备相同的数字布局：数字锚点为图标右下侧（`x=40.5,y=-41.7`，50×50），未修改任何 GUID，避免破坏现有 Unity 引用。
- 1014 的 Luna 资源字段此前有 19 个空默认值（会产生 LP1009，字段不会出现在 Playground）；本轮为它们补上已在当前场景/艺术字闭包中的默认纹理与音频，未删除源资源。四个新艺术字的图片默认值复用其静态颜色预制体所引用的原始 PNG。
- 本轮仍未构建；需用户在 Playworks 构建后检查特殊关卡尾卡规则、提示文本、背景/棋盘/普通方块替换和逐级消除音效；1004 需回归确认原配置不变。

> **2026-09-14 1014 资源闭包复查（当前工作区）**：以 `Assets/Scenes/1014.unity`、`ChallengeLevel.asset`、当前 `Resources.Load` 常量和运行时注册表做静态交叉核对。当前关卡 JSON 实际包含 Normal(1)、MailBox(4)、CupHolder(8)、Gopher(21)；当前目标是 Gopher、MailBox、CupHolder；队列矩阵中的非零值仅用于形状占位，当前候选颜色由 `MechanicCandidateQueue` 槽位级随机规则统一为绿色/橙色。

- 已确认必须保留：1014 场景直接资源、ChallengeLevel 的 `MainGrid/BlockGrid/ShapeLibrary/LineMatchRule`、当前四类机制的视觉/粒子/Spine/目标资源、当前场景消除音与艺术字音频、胜利 Spine 和 1014 统一使用的尾卡 `Art/End/1.png`，以及场景实际使用的 TMP 字体资产。`ARLRDBD SDF.asset` 已通过静态引用扫描确认不再使用，仅在 `luna.json` 排除，未删除源文件或 `.meta`。
- 本轮在用户反馈后将 1014 的消除艺术字绑定纠正为客户端的 `cool/sweet/brilliant/wonderful` 颜色预制体，保留原有缩放/淡出动画和四条音效；同时将 1014 尾卡统一到 `Art/End/1.png`。1004 的原 ComboConfig 和艺术字场景引用不改。
- 用户本轮明确选择：1014 尾卡只保留一张；1014 不需要 Combo 视觉资源。可据此从 `luna.json` 裁掉 1014 不可达的 End/2-9、随机艺术字动画帧及 Combo 视觉依赖；不得裁掉 1004 场景的原始引用。
- 当前工作区配置仍未构建；`luna.json` 可由 `ConvertFrom-Json` 解析。由于资源注册表包含跨关卡条目，剩余排除必须按调用链逐项确认；不能把“资源在注册表中但当前四类不触发”直接等价为“可以批量删除”。

> **2026-09-14 音频恢复与包体编码修正（本轮）**：用户反馈“场景中的音频没了、包体仍约 15MB”。复核发现 `LunaTemp/stage4/develop` 是 14:28 生成的旧产物，其内嵌 `luna.json` 仍有 227 条排除，并明确排除了 40 个机制音频；该产物的 `assets/bundles` 为 14,854,321 bytes、引擎为 19,880,577 bytes，不能代表当前工作区配置。

- 已从当前 `luna.json` 移除那批机制音频排除；现在音频排除仅保留未被 1014 场景配置使用的 `Assets/Resources/Audio/new/duoxiao_5.mp3`。静态核对确认 1014 场景直接引用的 11 个音频、`MechanicAudioRegistry` 的 46 个音频引用均存在且未命中排除；配置可由 `ConvertFrom-Json` 解析，当前资源排除数为 151。
- （历史快照）当时曾将 `forceBase64` 改为 `false` 试用 Base122；当前工作区该设置已回到 `true`，本轮未再改动编码策略，避免把未重新构建的历史结果当作当前包体证据。
- 不能静态承诺“整个 WebGL 包 <5MB”：旧产物仅引擎文件已约 19.88MB，且旧资源 bundle 约 14.85MB。当前配置尚未重新构建，新的实际 zip/HTML 大小必须由用户构建后记录；本轮未执行 Unity/Luna/WebGL 构建。若仍需继续压缩，必须以新构建的资源/引擎分项统计为依据，不能再通过猜测删除运行时资源。

> **2026-09-14 首载消除音与灯泡玻璃碎片数据通路复核（当前最新）**：本节覆盖下方 2026-09-11 对“测试包已包含修复”和粒子根因的判断。下方历史仍保留作排除记录，但不能再当作当前结论。

- 基础消除音的实际调用链已经逐段核对为 `LinesClearedEvent -> FeedbackDispatcher.OnLinesCleared -> Dispatch -> SoundFeedbackPlayer.Play -> GetClipForContext -> lianji1.mp3 -> PlayLunaSoundNow`。1014 场景配置为启用、音量 1、延迟 0、无 StopOthers；`lianji1.mp3`、GUID、Luna sound 资源及场景引用均存在。因此当前没有证据支持继续改事件、音量或替换音频资源。
- 关键构建证据纠偏：当前 `Assets/Scripts/Feedback/SoundFeedbackPlayer.cs` 修改时间为 2026-09-11 15:57，Luna 反编译文件与最终脚本生成时间为 15:40/15:41。当前源码的 `PlayLunaSoundNow` 是 `PlayOneShot`，但现存 `LunaTemp/Assemblies/stage_2/decompiled/.../SoundFeedbackPlayer.cs` 第 124 行仍是 `source.clip = clip` 后 `source.Play()`。所以现存 WebGL 产物明确早于音频源码修正；任何基于该产物得出的“PlayOneShot 仍失败”结论都不成立。2026-09-11 顶部旧记录中“15:41 包已包含 PlayOneShot”的说法与磁盘产物矛盾，已被本次复核否决。
- 本轮没有继续修改音频代码。下一次用户构建后，必须先在新的 decompiled 文件中确认出现 `source.PlayOneShot(clip, volume)`，再做首次打开/刷新后的声音对比；若生成物仍是 `clip + Play`，应先查 Luna 构建输入或缓存，而不是继续改运行逻辑。
- 灯泡玻璃的真实状态链为 `MechanicBoardRuntime.CupHolderLightRemoved -> MechanicOverlayView.HandleCupHolderLightRemoved -> 原客户端 light_dead.prefab`。目标与原客户端仍使用同一 prefab/资源，不存在替代手绘特效。本次进一步核对到该 prefab 有 5 个独立 ParticleSystem，全部时长 1 秒、非循环；玻璃系统用 time=0 Burst。
- 已检查“最后一颗灯”分叉：它确实还会排队播放整座灯架的 `lightbase_dead`，但该 prefab 的两个有效 Renderer 使用的是 `xl3-ys_0005` 紫色灯架碎片材质，内部没有 `light_dead` 的白色 Glow 子系统，因此它不能单独解释“强白光出现但玻璃为零”。本轮没有改灯架死亡粒子或其层级。
- 间歇缺片的引擎根因来自 Luna 的明确更新顺序：`Play()` 只把 time=0 Burst 复位，真正发射要等下一次 `update(dt)`；而 `update` 会先累加 lifetime，并在 `lifetime > duration && !loop` 时先把 `_shouldEmit` 置 false，随后才判断是否执行 emission。WebGL 首帧/卡顿帧若一次跨过 1 秒，碎片系统会以 0 粒子结束。Glow 与玻璃是独立系统，因此会出现“白光已显示、碎片为 0”的分叉。现有兼容层还逐个调用默认 `Play()`，Luna 默认会递归启动后代，导致同一子系统被父级和显式循环重复重置。
- 当前修正只改变 Luna 的启动时序：显式遍历每个 ParticleSystem 后使用受 Luna 桥支持的 `Play(false)`，不再递归重启子系统；仅对 `CupHolderLightRemoved` 的 `light_dead` 调用，在显示前用 `Simulate(0.001f, false, false, true)` 同步触发 time=0 Burst，再 `Play(false)` 从该状态继续。没有修改 prefab、贴图、材质、位置、方向、速度、尺寸、数量或寿命。Unity/非 Luna 分支仍保持客户端原来的 `Clear(true) + Play(true)`。
- 静态检查：`Play(bool)` 和四参数 `Simulate` 均在当前 Luna `UnityEngine.js` 桥中真实存在；Luna 仅提供无参 `Clear()`，源码已遵守这一限制。`git diff --check` 通过。本轮按用户要求未执行 Unity/Luna/WebGL 构建，运行验收仍由用户完成。

> **历史基线（已被当前静态单图方案覆盖）**：此前按 `Assets/Scenes/1014.unity`、`ChallengeLevel.asset`、`MechanicVisualRegistry`、`MechanicAudioRegistry` 和 `ComboConfig` 做的扫描得到 1450 个可解析资源路径；当时艺术字动画和九张尾卡仍是候选依赖。当前 ChallengeLevel 内嵌 JSON 的实体类型仍为 Normal(1)、MailBox(4)、CupHolder(8)、Gopher(21)；VisualRegistry 仍保留全部 18 类机制绑定，以支持中台后续替换 JSON。

- 发现原 `luna.json` 曾把 14 个 `Assets/Effect/*` 特效目录和 16 个 `Assets/Effect prefabs/block/*.prefab` 列入排除，但这些路径均在 1014 的 VisualRegistry/预制体依赖闭包中；本轮已移除这 30 条误排除，避免再次裁掉 Spine、粒子和机制预制体。
- （历史记录，已被本轮音频恢复覆盖）当时新增的排除只针对闭包之外、且没有运行时代码 `Resources.Load` 入口的资源，其中包含 4 个未被当时音频注册表引用的 element 音频；本轮已撤销这批音频排除，仅保留未被 1014 配置使用的 `duoxiao_5.mp3`。其余 `Resources/Image`、旧 ArtWord/UI/Texture 目录、旧 BlockDestroy/手势/灯带 Animator、旧 Journey button/caisexiaochu/combo/UI/yuzhiti 目录和样例 JSON 排除仍按当时静态依据保留。`Resources/Audio/element/ele_pencil_loop.mp3` 因已存在于 `luna.json` 的 sound override 而保留；`Resources/Journey/font` 中的 `ARLRDBD SDF.asset` 后续经静态艺术字迁移复核已无引用，当前改为排除但仍保留源文件。`Resources/Art/digit/combo.png`、`MechanicLevels/all_special_elements.json` 和 `MechanicLevels/demo_level.json` 因仍存在运行时/回退入口而保留。
- `luna.json` 已通过 `ConvertFrom-Json` 解析；扫描复核确认新增排除项没有命中上述 1014 依赖闭包。未执行 Unity/Luna/WebGL 构建，需由用户构建后观察包体和 1014 运行时资源是否正常。

> **2026-09-14 包体复核（当前工作区最新）**：重新按 1014 场景实际入口核对后，确认 `luna.json` 的 `assets.export: ["resources"]` 会把 `Assets/Resources` 作为整体候选；而场景序列化的完整 `MechanicVisualRegistry` 又包含 18 类机制绑定，不能把“注册表存在引用”直接等同于“当前关卡已加载”。`ChallengeLevel.asset` 当前内嵌 JSON 的实体类型只有 Normal(1)、MailBox(4)、CupHolder(8)、Gopher(21)。

- 历史闭包中的约 49.01MB 主要来自艺术字动画帧和九张尾卡；当前改动已将它们从 1014 的场景可达链中移除，新的 `luna.json` 排除项需在静态解析通过后再更新。
- 本轮已在 `luna.json` 新增可由源码/场景静态确认的排除：非 ARLRDBD SDF 的旧字体、`Resources/Screenshot`、`fog.png`、未被 1014 场景引用的旧 Spine 消除预制体及其资源、四个未被场景引用的旧方向粒子预制体。`ConvertFrom-Json` 与 `git diff --check` 通过；没有执行 Unity/Luna/WebGL 构建。
- 不能在未确认产品范围的情况下继续排除其它机制资源：完整 `MechanicVisualRegistry` 确实序列化了企鹅、铅笔、窗帘等未来中台替换入口，且 `SceneInitializer`/`MechanicPreviewBridge` 仍保留 `all_special_elements`、`demo_level` 的回退 `Resources.Load`。若要做 1014 专用瘦身包，必须明确允许牺牲这些替换/回退能力；即便排除它们，当前 1014 仍会保留约 38.8MB 的艺术字与胜利资源，5MB 目标还需要压缩或裁剪实际使用资源。`LunaTemp/stage4/develop` 的现有构建产物还显示引擎脚本本身约 19MB，因此“5MB”必须先明确是资源 bundle 还是整个 WebGL 包。

> **（历史记录，已被本轮音频恢复覆盖）用户已确认 2026-09-14：允许 1014 专用瘦身包，仅要求当前游戏实际使用资源正常加载。** 当时 `luna.json` 排除了非当前四类机制的 `Assets/Effect`、`Effect prefabs/block`、Journey block 子目录、target 图标、`Resources_Ivy/Prefabs/Elements` 旧死亡预制体、element 音频，以及 `all_special_elements.json`/`demo_level.json` 回退样例。当前音频排除已撤销（除 `duoxiao_5.mp3`），Visual/JSON 排除仍保留；当前保留 Normal(1)、MailBox(4)、CupHolder(8)、Gopher(21) 所需资源、当前消除/目标/胜利/艺术字链路。ARLRDBD SDF 已在静态艺术字迁移后确认无引用，当前仅由 `luna.json` 排除，源文件未删除。

- 1014 专用排除会使注册表中被裁掉的其它机制条目在本包中不可用；这不是全元素包，后续若再次粘贴企鹅、铅笔、窗帘等 JSON，需要重新打开相应资源。排除列表未删除源文件或 `.meta`，仅影响 Luna 导出。
- （历史快照）当时 `luna.json` 的 `excludeCount=191`；当前最新配置以顶部 2026-09-15 检查点为准。未执行 Unity/Luna/WebGL 构建；用户构建后需分别记录资源 bundle 与整个 zip/index 的体积。已有 `LunaTemp/stage4/develop` 静态产物显示 engine 目录约 18.96MB，故若“整个 WebGL 包”仍要求小于 5MB，需要进一步在 Luna 引擎模块/压缩策略层处理，不能靠资源排除单独实现。
- 最终静态复核：`ChallengeLevel.asset` 内嵌 JSON 可解析，`SpecialMechanicDataVersion=2`，棋盘 8×8、队列 9 项、目标 9 项，实际类型集合为 `1,4,8,21`；从 1014 场景直接引用及四类视觉/音频注册条目解析出的 133 个 GUID 均未命中排除（`excludedRequired=0`），排除项无重复，`git diff --check` 通过。
- 按当前通配规则估算，`Assets` 非 `.meta` 资源从约 105.85MB 降至约 60.09MB，`Assets/Resources` 从约 80.82MB 降至约 48.84MB；这是源资源有效载荷估算，不等同于压缩后的 WebGL zip 大小。

> **已被 2026-09-14 复核覆盖：2026-09-11 首载消除音与灯泡碎片历史判断**：用户已确认 15:41 的 Luna 包仍同时复现“首次基础消除音不响”和“强白光时玻璃碎片缺失”。该段保留用于记录当时的排查方向；其中“包已包含后续音频源码”的判断已被上方磁盘时间戳和反编译代码否决。

- 音频资源本身不是首载缺失：Luna 的 sound loader 在 `_loadSimpleAssetsAsync` 中调用 `decodeAudioData`，只有成功回调写入 `AudioClip.buffer` 后对应 Promise 才完成；场景加载发生在 `Simple assets loaded successfully` 之后。`block_pick`、`block_putdown`、`lianji1` 和艺术字音频的导出记录及文件均存在。
- 真正的首载分叉在 Luna 音频 API：目标项目此前为了 WebGL 把原客户端的 `AudioSource.PlayOneShot` 改成 `source.clip = clip; source.Play()`。Luna 的 `SoundInstance.play()` 在 AudioContext 首次仍 suspended 时会启动后立即 `_onManagerSuspend -> pause`；首次 resume 又在 `resume(true)` 中把 `UnityEngine.Time.unscaledTime` 当作音频 offset，短 SFX 的 offset 已越过结尾，因而首次 cue 静音。`InputHandler` 通过 `Update()` 轮询输入，所谓 `UnlockWebAudioFromUserGesture` 并不处在浏览器 DOM 回调中，也不能修复这条引擎路径。
- 同时确认不能简单恢复 `PlayOneShot` 后继续使用 `isPlaying` 池扫描：Luna 的 `playOneShot()` 不把 `SoundInstance._state` 改为 playing，所以 `AudioSource.isPlaying` 保持 false；同一 AudioSource 又只保存最新 `BufferSource`，旧 one-shot 的 `onended -> stop()` 会停止该源上更新的 cue。这能精确解释同帧顺序 `ShapePlaced -> LineClearArt -> LinesCleared` 中艺术字可听、基础消除音被较早短音效截断，也解释上一版“扫描 !isPlaying 再扩池”为什么用户实测无效。
- 当前修正：1014 的一次性基础音、艺术字音和机制音全部恢复原客户端 `PlayOneShot` API，以绕过首载 pause/resume offset；Luna 启动时直接预建客户端上限 15 个 AudioSource，并确定性轮转，完全不再依赖失真的 `isPlaying`。首交互的静音 warm-up 也改为 PlayOneShot，避免它自己进入错误 resume 链。循环音效仍保留 clip + Play，因为它需要 loop 语义，且不是本次基础消除音问题。
- 灯泡粒子根因是适配器实际上从未被禁用。源码用 `adapter.GetType().Name == "UIParticle"` 识别 Coffee；但当前 Luna 编译器把这句生成成 `Bridge.Reflection.getTypeName(...)`，而该函数直接返回 `getTypeFullName`，运行值是 `Coffee.UIExtensions.UIParticle`，条件永远为 false。导出预制体明确反序列化该完整类型；它的 `OnEnable -> RefreshParticles -> UIParticleRenderer.Set` 会禁用原生 `ParticleSystemRenderer` 并创建 Canvas 烘焙 Renderer。随后兼容层又手工启用原生 Renderer，形成 Coffee 与原生两条并存路径，Glow 强时的双重/不稳定渲染与碎片缺失来自这里，不是 burst 随机数。
- 当前修正：Coffee 识别同时接受 Unity 的简单名 `UIParticle` 与 Luna 实际完整名 `Coffee.UIExtensions.UIParticle`，使 WebGL 中 `adapter.enabled = false` 真正执行；Coffee 的 `OnDisable` 会 reset 并恢复原生 Renderer，之后只由兼容层统一设置 scaling/sorting 并 `Clear/Play`。没有修改 `light_dead.prefab`、4 张纹理、burst 数量、位置、速度、寿命或自制任何替代特效。
- 静态核对：目标源码的预处理分支闭合，`git diff --check` 通过；Luna 当前产物中 `PlayOneShot`、15 源所需的 AudioSource API、Coffee 完整类型反序列化、`getTypeName -> getTypeFullName` 和原生 ParticleSystem 均真实存在。本轮没有执行 Unity/Luna/WebGL 构建，运行结果必须由用户新构建后确认。

> **已被上方彻查否决：2026-09-11 `isPlaying` 空闲池 + 粒子 sortingOrder 偏移假设**。最新包确实包含两项改动但仍复现。排序偏移本身保留用于保持 `light_dead` 内碎片 0 / Glow 100 的 authored 层级，但它不是间歇缺片的根因；`isPlaying` 扫描在 Luna `PlayOneShot` 下不可用。

> **已被 2026-09-14 复核覆盖：2026-09-11 WebGL 数据通路历史判断**：该轮没有继续调整音量、粒子尺寸或自制表现，而是核对了当时 Luna 最终 JS、Luna 音频/粒子引擎实现、原客户端源码和 `light_dead.prefab` 的真实子系统。

- 消除音效通路是 `LinesClearedEvent -> FeedbackDispatcher`。`LineClearArtFeedbackPlayer` 先播放艺术字音效，`SoundFeedbackPlayer` 随后播放基础消除音效，特殊机制音效也进入同一个共享池。当前 Luna 分支此前固定轮转 5 个 `AudioSource`，不检查 `isPlaying`；Luna 的 `AudioSource.clip` 赋值会停止该 Source 正在播放的声音，而首次加载的 `MechanicAudioPlayer` 最多会同帧补放 8 个 pending cue。因此后续 cue 会截断刚开始的基础消除音效。Luna 引擎已确认 `AudioSource.isPlaying` 有真实实现。现恢复原客户端语义：优先找未播放的 Source，没有空闲时按需扩至客户端相同的 15 个，只有池确实耗尽才轮转抢占。没有改 1004/1014 的选音配置或音频资源。
- 灯泡效果通路是 `MechanicBoardRuntime.CupHolderLightRemoved -> MechanicOverlayView.HandleCupHolderLightRemoved -> light_dead.prefab`。事件、GUID、预制体、4 个材质和 4 张纹理均存在于最新 Luna 产物。`light_dead` 内部 `sp/sp_2` 是玻璃碎片（authored sortingOrder 0），`glow/glow_add` 是强白光（authored sortingOrder 100）；当前 Luna 兼容层此前把所有子 Renderer 两次压平成同一个 500，导致同序原生 Renderer 的绘制先后不稳定，亮光强时尤其会遮掉碎片。现不再压平层级，而把每个 Renderer 的原 authored order 整体偏移进 DestroyEffect 区间，即碎片 500、白光 600，保留客户端资源内部关系。没有修改 prefab、粒子随机参数、位置、尺寸或运动。
- 静态确认：Luna 引擎的 ParticleSystem `Play()` 会重置 lifetime、缓存和 burst 数据，所以本轮没有采用未经证实的“反复 Stop/Clear/Play”修补；两组碎片均是 probability=1 的 time=0 burst，贴图每个图集格都含非透明像素，不是随机发射为零或空白帧。
- 本轮未运行 Unity/Luna/WebGL 构建。用户需要在首次打开（不刷新）时验收一次普通消除：艺术字音效与基础消除音效必须同时存在；再连续触发多种特殊机制音效，基础消除音不得被截断。灯泡至少连续消除 5 个，强白光出现时每次都必须同时看到从灯泡位置持续下落的 `sp/sp_2` 碎片。

> **已被上方根因分析取代：2026-09-11 胜利清场时序假设**。延后胜利清场只能保护“最后一个目标触发胜利”这一种情形，无法解释非胜利灯泡也会随亮度间歇缺片，不能再把它当作当前问题的完整根因。保留的胜利 Spine 改动仍待独立验收。

- 已从原客户端完整迁移 `Assets/Effect/win/` 及文件夹 `.meta`，16 个文件逐个 SHA-256 相同；胜利 SkeletonData 使用原 GUID `ab89bf6304a744344b849754c0ebfad4`，其 12 个直接/间接 GUID 依赖在目标项目全部可解析。
- 已迁移并适配原客户端 `WinSpineController`：仍播放原 `map_medal_victory` 的 `show` 动画，仍以原 Spine 的 `clear` 事件清普通棋盘；但特殊机制 Overlay 不在 `clear` 时销毁，而是在 `show` 动画真实完成回调中统一清理并调用 `AdSkip()`。因此最后一次 `light_dead` 能在胜利阶段继续播放，粒子不会被强行挂到尾卡。
- `CollectionGoalDisplay` 新增与原客户端同名的 `RunAfterFinalTickShow`，胜利 Spine 会等待最后一个目标对钩动画完成后再开始。1014 场景已序列化引用胜利 SkeletonData；未配置该资源的其他场景仍立即执行原先的清场/尾卡流程。
- 本轮没有修改 `light_dead.prefab`、灯泡坐标、粒子尺寸、亮度或随机参数；没有执行 Unity/Luna/WebGL 构建。需要用户构建后重点验证“非最后一个灯泡”和“触发胜利的最后一个灯泡”都能完整看到持续下落的碎片。

> **2026-09-11 最新纠偏（覆盖下方所有 WebAudio 桥和手工玻璃碎片旧记录）**：用户指出此前没有按原客户端表现实现。现已删除 `LunaWebAudioBridge` 和 `SpawnLunaCupHolderLightBreakSprite` 整条自制替代链路，后续不得恢复或继续调其位移/尺寸参数。

- 灯泡破碎严格回到客户端资源：已逐行核对原客户端 `PlayCupHolderLightDeath`，其唯一实现是在 `ResolveMechanicLocalPosition(instance.x, instance.y, 1, 1)` 处实例化 `particleVisual.itemDieParticlePrefab`；目标与客户端的 `light_dead.prefab` SHA-256 均为 `F7F951673DA11E7581A32921601E99B3565C2A3FF760F7C93BDDB4CBE1366EC2`。该 prefab 直接引用的 4 个材质，以及材质引用的 4 张碎片/Glow 纹理，其资源文件与 `.meta` 也已逐个哈希一致。Luna 仍用真实状态事件避免视觉对象先被刷新掉，但事件处理现在实例化这份完全相同的原 prefab，不再绘制静态碎片、猜运动或猜消散。为旧兜底新增的第二碎片字段、注册表引用以及两张纹理的 Sprite 导入修改一并撤销。尚未构建和运行验收。
- 首载音频严格回到已工作的拖动链路：此前所谓“统一”实际统一到了自定义 JS WebAudio，并被 `IsUnlocked` 回调门控，和用户确认能响的拖动音效不是同一运行链路。现删除该桥和门控，`SoundFeedbackPlayer` 在 Luna 也预建并轮询自己的 `AudioSource` 池，基础音效直接走 `source.clip/source.volume/source.pitch/source.Play()`；机制、CollectionFly、LineClearArt、BlockTransform 的一次性音效统一调用同一个活动 `SoundFeedbackPlayer` 池。机制注册表未就绪时仍保留 pending，注册表到位即重放，不再等待 JS 解锁回调；循环音效也恢复为客户端的 `AudioSource` 方式。尚未构建和运行验收。

- 【已否决历史】WebGL 玻璃破碎位置与运动纠错（2026-09-11）：这一版仍是手工碎片兜底，已经被上方“原 `light_dead.prefab`”方案完全替代，不得恢复。
- 【已否决历史】首载音频链路统一（2026-09-11）：这一版仍依赖自定义 WebAudio 桥，已经被上方“拖动音效同一 AudioSource 池”方案完全替代，不得恢复。
- WebGL 流畅度继续优化（2026-09-11 当前）：保留此前 Sprite 对象池、VisualRegistry 查询缓存、四帧交错 Spine mesh 与 4Hz 安全轮询。本轮把 Spine 骨骼对齐从“每帧遍历全部特殊元素 Spine”收敛为只遍历实际需要骨骼跟随的实例，idle 跟随频率与四帧 mesh 更新一致，动作/提示仍逐帧对齐；目标箱 item 的 `stand2` 直接作为解析后的 idle，不再每次 Refresh 先播注册表 idle 再重复重播 `stand2`；棋盘灯带仅在棋盘世界位置/旋转/缩放变化时重算所有节点，不再每帧空转；并删除 `BoardInteractionController` 完全为空的 Update。Luna 的 `disableAntiAliasing` 改为 true，与项目 WebGL 质量档已有的 0x MSAA 对齐，避免 2D 场景在 Luna 端额外开启多重采样；未降低画布分辨率、贴图质量或粒子数量。没有运行 profiler，也没有构建，因此只能记为低风险静态优化，实际帧率由用户验证。
- WebGL 灯泡玻璃资源选择修正（2026-09-11 第四次继续）：用户重建第三次方案后仍看不到玻璃碎片；09:07 最新 Luna 最终 JS 已确认事件、专用 Canvas 和三份 Image 动画完整进入产物。继续核对当前测试数据发现 `ChallengeLevel` 使用 CupHolder variant 2，而注册表只有 variant 1 配置了真正的玻璃 `flySprite`；variant 2 的 `flySprite` 为空但 `goalSprite` 非空。旧选择顺序会立刻回退到 variant 2 的完整 `target_light` 目标图标，因而永远不会继续取 variant 1 的玻璃碎片。现已改为严格使用“当前变体 flySprite -> variant 1 flySprite”，不再用 goalSprite 冒充玻璃资源。仍未由 Agent 构建，等待用户 WebGL 实测。
- WebGL 灯泡玻璃破碎可见性修正（2026-09-11 第三次继续）：最后静态核对发现第二次方案虽已改用 `Image`，却仍挂在 Luna 专供原生 `ParticleSystemRenderer` 的无 Canvas 根节点 `MechanicLunaParticleRoot` 下；`MechanicOverlayView` 本身是运行时挂到世界空间 `GridView` 的普通对象，并不位于 UI Canvas 内，因此该 Image 没有可靠渲染载体。现为玻璃碎片单独创建 `MechanicLunaCupHolderBreakCanvas` 世界空间 Canvas，保持与棋盘相同的 100 像素/格坐标换算并设置 DestroyEffect 排序；三组碎片 Image 改挂到该 Canvas，退出/重绑时一并清理。灯泡真实状态事件及 `RemoveBase` 旁路触发保留。仍未执行构建，必须由用户 WebGL 实测确认。
- WebGL 灯泡玻璃破碎 + 性能（2026-09-11 第二次继续）：用户确认事件版仍无玻璃碎片且 WebGL 仍卡。最新 `LunaTemp` 已再次证明 `CupHolderLightRemoved` 的声明、Bind 订阅、RemoveCupHolderCup 触发、处理函数和三组 SpriteRenderer 动画都进入最终 JS，Spine `OnlyAnimationStatus` 也进入产物；不能再归因于未构建。补查发现 `TryConsumeCupHolderBeforeNativeClear` 还保留独立 `hp=0` CupHolder 直接 `RemoveBase` 的旁路，因此 `RemoveBase` 现也在清除这类灯泡前发送同一事件。显示实现从连续实测失败的动态 `SpriteRenderer` 改为项目已有 `MechanicUiParticleCanvas` 下的标准 `Image + CanvasGroup`，继续使用已确认导出的 44x42 原玻璃碎片 Sprite，三组扩散持续 0.9 秒。性能侧将安全签名轮询由 10Hz 降至 4Hz；循环待机 Spine 改为四帧交错、跳帧只推进 AnimationState；零时长静态待机在保证切换帧及后一帧完整出图后，将 `SkeletonAnimation` 和 `MechanicSpinePlayer` 一并禁用，动作开始时自动恢复。一次性动作仍为逐帧 `FullUpdate`。尚待用户重建验收。
- WebGL 灯泡玻璃破碎（2026-09-11 继续修正）：用户再次重建后仍看不到请求入口版 Sprite 兜底。已检查该次 `LunaTemp`：新调用确实进入 decompiled C# 和最终 `UnityScriptsCompiler.js`；`MechanicVisualRegistry` 在导出后的 ScriptableObject 中把 CupHolder `8_1.flySprite` 正确序列化为 Sprite 77858，而对应导出文件确实是 44x42 的 `xl3-ys_0006.png`，因此不再把原因归为未构建或资源空引用。当前改为从 `MechanicBoardRuntime.RemoveCupHolderCup` 的真实状态变更发出 `CupHolderLightRemoved`，`MechanicOverlayView` 在 Luna 下随 Bind 订阅、换 runtime/销毁时退订，直接播放反馈，不再等待动画请求队列。原 `light_dead` 两组碎片粒子寿命实际为约 0.4-1.0/0.6-1.2 秒；旧兜底仅 0.34 秒。现使用同一原始玻璃碎片 Sprite 做三组扩散、旋转、缩放和 0.9 秒淡出，使低帧率浏览器也有足够可见帧。请求入口的重复兜底已移除，Editor 的原粒子路径未改。尚待用户重建验收，不能标为运行通过。
- WebGL 灯泡破碎反馈（2026-09-10 继续修正）：用户重建后仍看不到上一版 Sprite 兜底。已核对同一次 Luna 产物，`SpawnLunaCupHolderLightBreakSprite`、调用代码以及 `xl3-ys_0006.png` 都确实进入了产物，排除“代码/纹理没有被导出”。真实漏播窗口在调用链：灯泡是 CupHolder 子物件，旧代码先要求请求能解析出 board Spine，随后又要求对应 `cupholder-light` Spine 实例仍存在，并受 `itemDieParticlePrefab != null` 约束；Luna 异步刷新若先移除视觉对象，请求会直接完成而不生成效果。现把灯泡死亡请求提前到 board Spine 校验之前分流，并在请求处理入口无条件创建 WebGL Sprite 碎裂反馈；不再依赖 Coffee 粒子引用或灯泡 Spine 是否仍在字典中。Editor 仍走客户端原 `light_dead` 粒子。尚待用户重建实测。
- WebGL 性能（2026-09-10 继续优化）：用户反馈上一检查点之后帧数仍低。前一版三帧交错只跳过 mesh 生成，但跳帧仍使用 `EverythingExceptMesh`，意味着 Spine 每帧仍会 ApplyAnimation、更新全部骨骼和 world transform。现将非出图帧改为 Spine 运行库真实存在的 `UpdateMode.OnlyAnimationStatus`：动画时间继续正常推进，但 2/3 帧不再应用骨骼姿态和世界变换；显示帧仍 `FullUpdate`，一次性动作仍每帧 `FullUpdate`，因此不会改变现有 20fps 待机视觉采样或动作事件路径。尚待用户重建实测。
- WebGL 性能（2026-09-10 最新）：上一版将循环待机 Spine 的 mesh 生成分到两个交错帧组后，用户已明确确认优化有效但帧数仍偏低。当前继续沿同一已验证路径收敛：非零时长待机动画改为三个交错帧组；对实际 Spine JSON 已确认时长为 0、只有 setup attachment 的静态待机（例如 CupHolder `light_stand`）在首帧完整渲染后使用 `UpdateMode.Nothing` 完全停止空转，Play/PlayOnce 切换动作时立即恢复 `FullUpdate`。同时 `MechanicVisualRegistry` 的运行时 type/variant 查询由每次线性扫描改为保留首项语义的字典缓存，Editor 非 Play 状态仍线性读取以支持 Inspector 即时编辑。尚待用户重建实测。
- WebGL 灯泡破碎粒子（2026-09-10 最新）：用户实测确认恢复 Coffee `m_Scale3D` 后仍不可见，因此该假设已被否定。进一步对比企鹅与灯泡预制体：企鹅子粒子共用单一透明材质；`light_dead` 混用四套内置透明/加法材质且根粒子材质为空。旧 Luna 产物只证明 4 张灯泡粒子纹理已导出，不能证明 ParticleSystemRenderer 实际显示。现保留 Editor 的原 `light_dead`，仅在 `UNITY_LUNA` 下绕开 Coffee/ParticleSystemRenderer，直接使用原灯泡粒子中的 `xl3-ys_0006.png` 碎片图，通过短时 SpriteRenderer 放大、旋转、上移和淡出形成确定性破碎兜底；资源已作为 Sprite 导入并由 CupHolder variant 1 的 `flySprite` 直接序列化引用。尚待用户重建验收，不能标记为运行通过。
- WebGL 音频：用户最新澄清为“只有从出块队列拿起方块的声音，落盘、消除及特殊元素音效都没有”，不是此前记录的“放置音正常”。最新 Luna 产物已确认 1014 的 7/7 个基础音频和机制注册表 46/46 个唯一音频均已导出，`ShapePickedUp`、`ShapePlaced`、`LinesCleared` 生产与订阅链也都存在，问题不是配置或资源漏导。进一步读取当前 Luna 引擎实现确认：`AudioSource.Play()` 在 `sound.buffer` 尚未解码时直接返回；现将 `SoundFeedbackPlayer` 的一次性音效、`MechanicAudioPlayer` 的一次性及循环音效改走 `LunaWebAudioBridge` 的原生 WebAudio BufferSource，并在首次加载时最多等待导出 buffer 4 秒。非 Luna/Editor 路径以及 1004/1014 的选音配置均未改。仍待用户重建实测。
- WebGL 铅笔：用户明确否决此前“能看到尖头即通过”的判断。对照截图确认 WebGL 的尖头轮廓、宽度和底座上方整体比例仍与客户端不一致；现已撤销 `target_pencil` 叠加方案，改为从方向完整贴图裁出原始尖头和直身两段，尚待用户构建实测，绝不能写成已通过。
- 企鹅落地粒子：用户已确认修复。本轮后续没有再修改企鹅逻辑或资源。
- 资源导出复核：1014 `SoundFeedbackPlayer` 引用的 7/7 个音频、`MechanicAudioRegistry` 引用的 46/46 个唯一音频均存在 `.meta` 且出现在当前 `LunaTemp/stage2/assets/sounds`。铅笔四张方向贴图也有完整资源和 `.meta`；`target_pencil.png` 仅是目标栏图标，不能再拿来充当棋盘铅笔尖头。
- 本检查点只做了源码、资源 GUID、预制体 YAML、预处理分支和 `git diff --check` 静态核对；没有执行 Unity/Luna/WebGL 构建，也没有宣称运行时已验收。
- 用户首次构建上述铅笔裁切方案后 WebGL 黑屏。检查生成的 `UnityScriptsCompiler.js` 已定位为对运行时裁切 Sprite 执行 `sprite.name = ...`：当前 Luna `UnityEngine.Sprite.name` 映射只有 getter，且生成脚本为 strict mode，赋值会在 1014 铅笔初始化时抛异常并中断首帧。已移除两处 Sprite 命名；`Sprite.Create$3`、`Sprite.rect`、`Sprite.texture` 和 `Sprite.pixelsPerUnit` 均在当前 Luna 引擎文件中有实际实现。等待用户重新构建确认黑屏消失。
- 黑屏修正后的用户截图只剩铅笔 Spine 底座，运行时裁切出的尖头和直身均透明。原因是 Luna 将静态 Sprite 打入图集：`Sprite.rect` 返回源 Sprite 的局部矩形（通常从 0,0 开始），但 `Sprite.texture` 指向整张图集；用局部坐标在图集上创建新 Sprite 会采样错误区域。现已改用 Luna 实际实现的 `Sprite.textureRect` 图集坐标，等待用户重建确认。
- 用户在 2026-09-10 重建后确认改用 `textureRect` 仍只显示粉色 Spine 底座，说明当前 Luna 的运行时 `Sprite.Create` 结果没有形成稳定可渲染资源；该方案已撤销。现从客户端原始 `pencil1~4.png` 无损预裁出四方向的 `*_body.png` 与 `*_tip.png`（共 8 张，均有独立 `.meta`/GUID），序列化到 `MechanicVisualRegistry` 的 Crystal 5-8 变体：`boardSprite` 保留完整图作 fallback，`contentSprite` 为笔杆，`flySprite` 为尖头。`CrystalPathAnimator` 只绑定这些构建前静态 Sprite，不再调用 `Sprite.Create`，也不会销毁项目资产。尚待用户构建验收，不能标记为运行时通过。
- 用户随后指出静态铅笔在切除帧覆盖了粉色底座。对照原客户端 `CrystalPathAnimator` 确认其笔杆会在 SpriteMask 中向底座缩回，且笔杆排序层为 `MechanicBase`；目标项目此前却把 Luna 笔杆/尖头设为 `MechanicContent` 200/201，高于底座的 100，必然覆盖底座。Luna 路径现保留 `ApplyLunaWood` 的逐格缩回动画，但将笔杆/尖头分别设为 98/99，始终位于 Spine 底座 100 后方，让底座承担出口遮挡；非 Luna 路径恢复客户端的 `MechanicBase` 排序。尚待用户构建验证切除全过程。

## 项目与参照

- 目标项目：`C:\workspace\puzzleTemplete\puzzleTemplete`
- 原客户端玩法参照：`C:\workspace\unityProject\moreblockpuzzleclient-release-v1\moreblockpuzzleclient-release-v1`
- 当前测试关卡：`Assets/Resources/Config/Level/ChallengeLevel.asset`（1014 特殊关卡）
- 全元素样例：`Assets/Resources/MechanicLevels/all_special_elements.json`
- 目标项目当前已有 `.git`；接手时必须先查看 `git status` 和相关文件差异，并保留用户及其他 Agent 的已有修改。

## 用户约束（必须遵守）

1. 不要由 Agent 自行执行 Unity/Luna/WebGL 构建；修改完成后通知用户，由用户构建和运行。
2. 不要用截图或静态检查声称运行问题已经解决。WebGL 结果只能由用户实测确认。
3. 1014/ChallengeLevel 的特殊玩法需要与原客户端一致；1004 原有普通玩法和音效配置不能被全局替换。
4. 不要回退其他 Agent 或用户已有改动；目标目录已有 Git，修改前后都要用 `git status`/`git diff` 区分本轮内容与既有脏文件。

## 本轮明确要求与已落地修复

### 1. WebGL 铅笔（水晶柱，type=14）顶部变平

修改文件：`Assets/Scripts/MechanicPreview/CrystalPathAnimator.cs`

已确认的原因与处理：

- 客户端预制体同时包含 Spine 的 `wood` 槽、SpriteMask 和独立 `wood` SpriteRenderer。
- Luna/WebGL 的 SpriteMask/透明边缘路径与 Editor 不一致，且用户实测表明复用导入预制体的 `wood` SpriteRenderer 后，即使运行时赋予完整方向贴图，仍显示为通用平头圆柱。
- `UNITY_LUNA` 下改为直接使用已迁移的四张完整方向贴图：
  - direction 1 -> `pencil4.png`（尖端向上）
  - direction 2 -> `pencil1.png`（尖端向右）
  - direction 3 -> `pencil2.png`（尖端向下）
  - direction 4 -> `pencil3.png`（尖端向左）
- Luna 下不再旋转一张通用竖图，而是使用与方向一致的完整贴图作为裁切源。
- Luna 下禁用预制体导入的 `Mask` 和 `wood` 对象，改由运行时新建、无 SpriteMask 依赖的 `LunaPencilWood` Renderer 显示路径主体。
- 由于 `pencil1~4` 是 `845x120`/`120x845` 的约 7 格整图，整张压缩到短路径会把原始尖头压成几像素；现用 `Sprite.Create` 从同一方向贴图的末端裁出一个正方形原始尖头，从中段裁出不带尖头的直身。直身只覆盖尖头之前的格数，尖头单独占最后一格，二者不再相互覆盖。
- `LunaPencilTip` 不再使用 `target_pencil.png`，也不再旋转另一张图；它直接使用对应方向贴图的末端像素，保持源图宽高比，并在 z 轴与 sortingOrder 上都位于直身前方。
- Spine 自带的 `wood` 槽仍被隐藏，避免圆柱状附件重新覆盖完整铅笔贴图。

静态证据：四张 `pencil1~4.png` 及对应 `.meta` 均存在于 `Assets/Resources/Journey/block/中层/水晶柱/`。

### 2. WebGL 企鹅落地石头破碎粒子异常大

修改文件：`Assets/Scripts/MechanicPreview/MechanicOverlayView.cs`

已确认的原因与处理：

- type=12 的 `dieParticlePrefab` 指向 GUID `b34f3172a32d1a747867123a903da189`。
- 该资源是从 Coffee UIParticle 迁移的层级粒子。部分子 ParticleSystem 使用 Local scaling；Luna 改用原生 ParticleSystemRenderer 后，会绕过 Canvas/root 的缩放修正，导致碎片放大到多格甚至接近全屏。
- `UNITY_LUNA` 下在播放每个子 ParticleSystem 前强制：
  `main.scalingMode = ParticleSystemScalingMode.Hierarchy`。
- 这样子粒子会继承 `uiParticleRoot` 的棋盘像素到世界单位换算，以及现有 Coffee UI 粒子的 `0.05` 校正。

静态证据：`MechanicVisualRegistry.asset` 与 `MechanicAudioRegistry.asset` 合计 154 个唯一 GUID 引用，当前 154/154 均能解析到目标项目中的 `.meta`，缺失引用为 0。

## 同一工作区中尚未由用户验证的关联改动

以下改动是在用户收紧到“铅笔 + 企鹅粒子”之前，根据上一条问题描述已经写入源码；不要误当成已验收：

- `MechanicAudioPlayer.cs`：预加载机制音频，并在第一次真实指针手势中用 `AudioSource.Play()` 触发 Luna 自身的音频恢复；机制一次性音效随后复用 `SoundFeedbackPlayer` 的同一 AudioSource 池。
- `BoardInteractionController.cs`：在 pointer-down 最前面调用 WebAudio 解锁，不受游戏状态/点击冷却提前返回影响。
- `MechanicOverlayView.cs`：临时 Spine 对象增加有界超时销毁；主 Spine 销毁前显式禁用全部 Renderer；窗帘主体和飞入对象增加明确归属清理。
- `MechanicPreviewBridge.cs`：窗帘死亡完成时显式移除对应可视对象，再移除 runtime entity。
- `CrystalPathAnimator.cs`：水晶柱死亡增加兜底销毁，销毁前立即隐藏对象。
- `ChallengeLevel.asset` 与 `all_special_elements.json`：窗帘 `requiredClearCount` 从 1 提高为 20。原值 1 会按客户端真实逻辑在第一次同色收集后死亡，容易被误判为随机消失。
- `MechanicOverlayView.cs`：窗帘缩放已拆成平台分支。Unity Editor 恢复原客户端的统一 design-cell 缩放，避免完整 Spine 边界被非等比压扁；`UNITY_LUNA` 暂时保留按运行时占格尺寸适配的 WebGL 分支，仍需用户分别验收。

## 本轮没有执行的操作

- 没有执行 Unity Editor 编译。
- 没有执行 Luna/WebGL 构建。
- 没有启动或刷新 WebGL 页面。
- 没有宣称运行时问题已通过。

## 最新 Luna 构建兼容修正（等待用户重建确认）

- `MechanicAudioPlayer.cs`：`AudioClip.LoadAudioData()` 仅在非 `UNITY_LUNA` 下调用。Luna 的裁剪版 `AudioClip` 不提供该 API；Luna 首次真实手势内的静音播放解锁逻辑保留。
- `MechanicPreviewBridge.cs`：将杯架逻辑局部变量 `entity` 改为 `cupHolderOwner`，并将同文件窗帘循环里的同名变量改为 `curtainCandidate` / `curtainTarget`，消除 Luna 对保留字 `Entity`（不区分大小写）的 LP3005 告警及后续同类告警。
- `1004.unity`、`1014.unity`：`ConfigManager.LogPic` 原先分别指向两个项目内不存在 `.meta` 的 GUID，现统一改为现存 `Assets/Resources/Art/Icon/Log.png`（GUID `281c5fd6df82dbc49bb490a5fb210501`），用于消除 LP1009“Playground 资源没有默认值”。
- 本次仍未执行 Unity/Luna 构建；由用户重建确认。

## 用户构建后的验收点

1. 首次打开 WebGL（不要先刷新）进入 ChallengeLevel，依次确认拿起、放置、普通消除/连击，以及至少两个由 `MechanicAudioPlayer` 驱动的特殊元素音效；不能只验拿起音效。随后刷新再重复一次，首次与刷新后结果必须一致。
2. 灯架上的灯泡被消除时，碎片必须从客户端代码使用的灯泡格中心产生，不能从灯架原点或偏移的 Spine 根节点产生；效果应从破裂点持续向下坠落，不得再径向爆开后淡出。横向和纵向灯架至少各验一个。
3. 用同一设备、同一浏览器和同一关卡比较本版与上一版：静置及连续拖放阶段都不能出现新的队列闪烁、Spine 跳位或灯带错位；记录主观卡顿是否下降，未采集 profiler 数据前不要填写具体帧率提升百分比。
4. type=14 direction=1 的橙色铅笔不能只满足“看见尖头”：尖头轮廓、宽度、尖头占单格的比例和底座上方总高度都必须与同一关卡的客户端/Editor 对照图一致；其余三个方向同理。
5. 铅笔被切短时，完整贴图长度随剩余路径变化，尖端不应被 Spine 基座遮挡，也不应出现第二根圆柱形 `wood`。
6. 企鹅落到棋盘底部触发死亡/破碎时，碎片范围应限制在约一个棋盘格附近，不得覆盖多格或屏幕大区域。
7. 修正粒子缩放后仍必须能看见破碎粒子；如果完全不可见，记录 WebGL 画面和控制台信息，不要盲目继续叠加比例常量。
8. 对比同一轮 Unity Editor 与 WebGL。Editor 的铅笔逻辑不应因 `UNITY_LUNA` 分支发生变化。

## 下一位 Agent 的接手顺序

1. 先等待用户完成构建并给出上述音频验收项的实测结果；Agent 不自行构建。
2. 若出现 Luna 编译错误，只修正对应 API 兼容性，不要顺手重构其他机制。
3. 若铅笔仍不一致，先确认运行时的 `LunaPencilPoint_*` 是否由对应 `pencil1~4.png` 末端矩形生成，以及 `LunaPencilWood` 是否只覆盖尖头前方的格数；不要再用 `target_pencil` 或仅靠放大完整长图近似。
4. 若企鹅粒子仍过大，先检查子 ParticleSystem 的运行时 `scalingMode` 与 lossyScale，再决定是否需要只对 GUID `b34f...` 的企鹅粒子做模块级 startSize/startSpeed 缩放。
5. 企鹅当前已由用户确认恢复；铅笔尚未通过，必须等待用户基于同一画面并排对比确认。音频 AudioSource 同链路仍待用户构建验收，Spine 残留和窗帘生命周期保持后续独立问题。
