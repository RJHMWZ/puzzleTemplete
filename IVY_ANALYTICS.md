# Ivy 试玩分类打点

本工程在 ConfigManager 中选择进度类型，从真实玩法读取计数、目标、时间和分数，通过固定的 Ivy 全局函数上报。制作原包保留空函数，由公司网站替换上报实现。

## ChristmasBlockBlast 目标达成类（2026-12-01）

此独立场景固定使用 `CollectionGoals`，由 `Assets/ChristmasBlockBlast/Scripts/GameFlowController.cs` 复用 `IvyPlayableAnalytics`，不依赖旧场景的 `SceneInitializer` 或 `ConfigManager` 进度选择。

- 中台 `Collection Settings` 的 `FirstTargetCountOverride` / `SecondTargetCountOverride` 分别设置左、右目标数量；正整数覆盖，0 沿用 `ChristmasBlockBlastConfig.asset`。默认关卡为 15/15。
- 每轮统计基准 N 为开局实际两项目标数量之和。有效完成量为 N 减去两项目标剩余量；超额和非目标收集不增加进度，飞行动画也不计数。整数收集达到 `ceil(N/4)`、`ceil(N/2)`、`ceil(3N/4)` 时各发送一次；N=30 时为 8/15/23。单次跨越多个阈值先依次发送进度，再发送真实胜负。
- 有效拾取发送 Started；真实双目标完成发送 Solved，无处放置发送 Failed。没有新增按步数或时间自动结束规则。
- TRY AGAIN 只重新读取目标并重置挑战状态；按本次用户确认，Retry 保留空占位，不主动调用。加载、首屏和尾卡的曝光去重保留。
- 安装文字按钮和应用图标均绑定 `OnCtaClicked`，先调用 Ivy，再跳商店；同帧重复回调合并。尾卡复用 `IvyAnalyticsVisibilityObserver.ObserveForSession`，检查实际渲染、透明度和屏幕相交，再交给既有浏览器可见性门控。
- 安装入口与模板 `SceneInitializer.AdSkip` 一致，直接调用 Luna `Playable.InstallFullGame()` 和 `LifeCycle.GameEnded()`，不通过 Editor/Standalone 宏移除；SDK 自行处理平台。场景序列化两个 Button 的持久绑定并开启射线检测，`InstallOverlay` 位于结算遮罩上方。导出链接使用 ExportTools 的 iOS/Android 配置，由既有模板选择设备链接并调用 MRAID/open；Unity Editor 的 SDK 桩不代表真实商店已经打开。
- 开局动画完成并经过一帧后调用 SceneReady；Loading/Loaded/Displayed 继续由现有导出脚本和生命周期门控处理。12 个占位函数及两个固定 script ID 合同不变。

接入状态为 **PARTIAL**：源码、静态引用与编译检查可单独证明；实际 Unity 操作事件、全新 Luna ZIP/HTML、中台端到端、网站实现与平台收数须分别验收。重新构建 Luna 包，再由 ExportTools 生成新 HTML；旧 ZIP/HTML 不会自动包含此次修改。当前没有本次交付 HTML 的路径、SHA256 或 ZIP 版本，均为未验证。

## 配置入口

配置组件为 `Assets/Scripts/Manger/ConfigManager.cs`。Analytics 分组顶部是“是否使用中台配置”（`UsePlatformConfig`），默认开启；下面保留“进度类型”和“目标总分（仅分数模式）”。来源、无限阶段和日志位于“打点高级设置”，通常无需修改。

新原包的使用步骤：

1. 使用中台打点及步数／时间参数时，保持“是否使用中台配置”开启，选择中文“进度类型”。使用打包场景原有设置时关闭此开关，无需再改中台的打点或步数／时间字段。在“配置列表”选择或添加配置，进入“配置修改”并保存。验证 AppLovin 时从该配置进入“导出”，在“请选择导出参数”中选择 AppLovin，再点击“导出”。素材详情的“下载试玩”提供带空打点占位的原包。
2. 按下表保留该类型必要的玩法配置；关卡来自外部配置时，将完整关卡 JSON 粘入“试玩配置 JSON”。

下表适用于“是否使用中台配置”开启时：

| 进度类型 | 必要配置与默认行为 |
| --- | --- |
| 关闭进度 | 无需填进度参数；公共加载、展示、挑战和真实结果仍按实际条件上报 |
| 有限步数 | 使用素材实际生效的步数限制；默认自动选择有效来源，无需再选来源。当前 1004 保留 10 步跳转时，在第 3／5／8 次成功放置上报 |
| 无限步数 | 默认第 15／20／25 次成功放置上报，无需填写总步数。如果素材仍在第 10 步跳转，则尚未达到阶段，不会补发；需要继续试玩时，应在 Game Rules 中明确调整原有跳转规则 |
| 收集目标 | 关卡须有真实收集目标；直接读取运行时目标和完成量，无需重复填写目标数 |
| 计时 | 在 Game Rules 设置实际使用的尾卡秒数或商店跳转秒数；默认自动使用较早到期的有效时钟 |
| 分数 | 填写大于开局分的目标总分；该目标同时作为真实得分胜利条件 |

切换类型不会自动新增步限、开启时限、清除跳转或替换收集目标；分数模式沿用既有的目标分数胜利绑定。没有有效基准时只停发进度，不猜测总量。

### “是否使用中台配置”的范围

| 开关 | 打点设置与步数／时间规则 |
| --- | --- |
| 显式开启（新原包默认） | 使用中台打点及步数／时间参数，优先于旧规则来源字段，无需再设置第二个开关 |
| 关闭 | 使用打包时场景原有的打点设置，以及 SceneInitializer 原有步数／时间规则；中台填写的这些参数不覆盖它们 |

关闭时保留场景的进度类型、步数／时间来源、无限阶段、目标总分和调试日志等打点设置。步数／时间包括 TimeLimit、AutoSkipStep 及其现有拾取、循环、尾卡、定时和递进规则。此开关不等于“关闭打点”：真实生命周期、挑战、结果、CTA 和尾卡仍按原有条件报告，场景原本启用的进度也继续使用其原设置。

关卡 JSON、美术、文案及其他独立配置仍可使用中台参数。`Score` 是开局分，`maxScore` 是最高分展示初值，二者不随本开关冻结；冻结的分数打点参数是 `AnalyticsTargetScore`。因此场景原有分数目标仍须大于实际开局分，收集进度也继续读取独立 JSON 进入运行时后的真实目标。

开关在保存配置、重新下载并打开试玩时生效，不支持在已经开始的一局中来回切换后恢复原规则。

### 可选高级设置与兼容

原打点字段名和 Luna 字段顺序编号 52 至 59 保留；原编号 60 的旧规则开关仅保留序列化兼容，不再导出为表单字段。既有枚举数值不变，“自动”追加为步数来源 4、时间来源 2，不复用旧值。新场景默认选自动；旧配置保存了明确来源时，继续使用该来源。

| 字段 | 配置含义 |
| --- | --- |
| UsePlatformConfig | “是否使用中台配置”；默认 true，仅控制打点和步数／时间参数的来源 |
| AnalyticsProgressType | 下拉选择：关闭进度、有限步数、无限步数、收集目标、计时、分数 |
| AnalyticsStepSource | 默认“自动”；也可明确选择关卡总步限、试玩提前结束步数、首次商店跳转步数、弹尾卡步数 |
| AnalyticsTimeSource | 默认“自动”；也可明确选择尾卡时限（TimeLimit）或商店跳转时限（AutoSkipStep6） |
| AnalyticsUnlimited25 / 50 / 75 | 无限模式三个成功放置阶段，默认 15、20、25，须为正数并递增 |
| AnalyticsTargetScore | 分数模式的目标总分，须大于开局分 |
| AnalyticsDebugLog | 输出 `[IvyAnalytics]` 开发日志；原包全局函数仍为空 |
| UseConfigManagerGameRules | 兼容旧快照的规则来源字段，新 Inspector 和中台表单均隐藏。显式开启新开关即可使用中台参数 |

选择“关闭进度”只关闭进度统计，加载、展示、挑战开始、真实结果、尾卡和 CTA 仍按各自条件触发。无效类型、无效基准或不存在的来源不猜默认值，不发送进度。Unity Inspector 和新 Luna 字段结构均提供中文下拉。

使用新开关、自动来源和新分组须重新构建原包，并在中台保存配置后重新下载。旧快照缺少 `UsePlatformConfig` 时，按原包内的开关默认值处理。原包默认开启时沿用旧快照保存的规则来源和数值，原包默认关闭时使用场景原有设置。需要自动口径时，将高级来源改为“自动”，并核对 Game Rules。`deliverables/analytics-test-configs-2026-11-19` 的 18 套配置及其基准原包属于旧显式来源流程，不能用于证明本次自动来源或新开关已通过。

### 场景配置

- 1004：UsePlatformConfig 默认 true；UI 和关卡引用保留 main（635342cc）版本，进度类型默认“关闭进度”。ConfigManager 与 SceneInitializer 的首次商店跳转步数均为 10，仍在第 10 步自动跳转；关闭新开关时也保留 SceneInitializer 原有第 10 步规则。步数／时间来源默认“自动”，常用切换无需额外设置来源或旧规则开关。
- 1014：UsePlatformConfig 默认 true；进度类型默认“关闭进度”，步数／时间来源默认“自动”；选择类型后从真实关卡和实际生效规则取值。“关闭进度”仅关闭三个进度事件，公共生命周期、挑战、尾卡和 CTA 仍按各自条件触发。
- 1014：保留 test 关卡的真实 40 步上限。若通过配置选择有限步数、来源为关卡总步限，则阶段对应第 10／20／30 次成功放置。第 40 步先结算真实消除和目标；达成目标则胜利，未达成则真实失败。邮箱等复用既有待收集队列的目标须等待原动画收集回调；等待期间禁止新放置，取消时释放等待，不虚构收集。
- 当前 1004／1014 的新开关默认开启，中台步数和时间会同步至玩法；关闭时使用 SceneInitializer 原有步数／时间规则。JSON 的关卡步数和目标仍独立沿现有解析链路进入运行时 LevelConfig。旧 UseConfigManagerGameRules 仅用于兼容已有序列化数据和缺少新开关的旧配置快照，不是新流程的操作步骤。

## 各类型进度

### 有限步数

一步是一次成功放置形状，多格形状也只算一步。空白点击、拾取、取消拖动和无效放置不计步。数据取自 GameSession.SuccessfulPlacements，不使用小方块数量 TotalBlocksPlaced。

三个阈值为 `ceil(N × 0.25)`、`ceil(N × 0.5)`、`ceil(N × 0.75)`。N 来自选定且实际启用的运行规则；例如 N 为 15 时，阈值为 4／8／12。

默认“自动”从已启用的关卡总步限、试玩提前结束步限、首次商店跳转步数、弹尾卡步数中取最小有效正值。秒数、拾取次数、循环跳转和递进跳转不作为这个分母。高级设置明确选定来源时，只使用该来源，不自动回退。

### 无限步数

默认在第 15、20、25 次成功放置时依次调用 `IvyChallengePass25`、`IvyChallengePass50`、`IvyChallengePass75`。无限模式直接使用这三个阶段，无需填写总步数或切换高级步数来源。达到最后一个阶段后可以继续试玩。若试玩在某一阶段之前结束，只会上报已经达到的阶段。

### 收集目标

使用真实 CollectionTracker 的最终运行时目标和完成量。总进度为 `Σmin(已完成量,需求量) / Σ需求量`，即按数量加权；多收集某一种目标不能补偿另一种目标的欠缺。JSON 目标替换后，以运行时追踪器为准。

三星没有已确认的运行规则，本版不根据星图片或分数名称推断三星进度。

### 计时

复用选定玩法时钟，不另开浏览器计时器。默认“自动”从实际生效的 TimeLimit 和 AutoSkipStep6 中选较短的正时限及其对应时钟；同值时使用尾卡时钟。高级设置明确选定来源时，只使用该时钟。时限 60 秒时，在该时钟经过 15／30／45 秒发送三个进度事件。

当前时钟从场景初始化完成开始计时，采用 Time.deltaTime，沿用现有 timeScale／暂停行为；浏览器后台是否停表仍应在目标设备实测。挑战开始前不发送挑战进度；首次有效操作后按当时已达到的真实时间检查阈值。

TimeLimit 和 AutoSkipStep6 是现有广告尾卡／跳转规则，到时不据此伪造挑战失败。若素材需要“倒计时耗尽即真实失败”，须明确修改玩法口径。

### 分数

进度为 `(当前总分 − 开局分) / (目标总分 − 开局分)`。例如开局 100、目标 1100，阈值对应总分 350／600／850。降分后再次达到已上报阶段不重复发送。

选择分数模式且目标有效时，将同一目标绑定给现有 ScoreWinCondition，真实得分达标后由 GameSession 产生胜利。Score 是开局分，maxScore 是最高分展示初值，都不充当目标分数。

## 挑战与去重

首次有效拾取发送 IvyChallengeStarted。每轮每个进度只发送一次，一次操作跨越多个阈值时依次发送。结束前读取本次真实放置、分数或收集快照，先发送实际跨越的进度，再发送真实结果；结束后不补未达到的阶段。

GameOverEvent.IsPlayableAutoEnd 区分广告结束与真实失败。提前尾卡、TimeLimit 和自动跳转不记录挑战失败；真实胜利和失败互斥。关卡总步限与提前尾卡同值时，真实总步限优先，并在消除和收集结算后判定。

异步末步回归覆盖邮箱的真实行消除入队与无视觉动画回退路径；其他未进入同一待收集队列的特殊机制回调不在本次异步终局验收范围。

配置在首次有效操作前刷新；之后不支持本轮热改进度基准。发现生效基准或计时时钟被热改重置后，关闭该轮后续进度并提示重新打开试玩，保留真实结果上报。配置变化不会伪造 Retry。真实 LoadLevel 重建才重置挑战状态，曝光级去重保留。

当前没有玩家真实重试入口，IvyChallengeRetry 只保留空占位。

## CTA 与尾卡

1004 的四处下载按钮和 1014 的下载入口都绑定 `OnCtaClicked`。一次用户点击先上报 `IvyCtaClicked`，再执行 `AdSkip` 跳商店。同帧多个监听回调合并为一次。第 10 步等自动跳转直接走 `AdSkip`，只统计玩家主动点击的 CTA。

初始化时同时监听即时尾卡面板和延迟 Canvas。面板激活后至少等一帧，确认有实际可见的 UI，并结合浏览器及 MRAID 的可见状态上报 `IvyEndcardShown`。同一试玩内，先显示即时面板、再显示延迟 Canvas，只计一次曝光。Luna 导出配置保留了检查透明度、相机和屏幕范围所需的 SDK 方法。

## 导出与检查

ExportTools 的最终 HTML 转换统一调用 IvyAnalyticsExport.Inject，在 head 最前插入唯一的 ivy-analytics-placeholders 和 ivy-analytics-runtime，先于资源脚本执行。12 个 window.Ivy 全局函数保留空函数体；生命周期脚本负责 Loading、luna:build Loaded 和首屏就绪／可见性联合的 Displayed。

菜单 `ExportTools / Generate Local HTML (No Upload)` 从新 Luna ZIP 生成本地 HTML，不打开原来会联网的导出窗口。正常上传流程复用同一转换方法。发现已有网站非空实现、重复 ID 或未知版本 runtime 时会拒绝覆盖。

原生 Luna ZIP 的压缩后插件钩子尚未确认。本版持久注入覆盖 ExportTools 最终转换路线；单独生成 Luna ZIP 不代表其中已有 Ivy 占位脚本。源码变化后须重新构建 ZIP，再转换新 HTML，不能用旧 ZIP 证明新方法已导出。

LunaRuntimeCodeProtection 会明确保留 CTA、胜败桥接、可见观察器等类和方法，即使旧 Runtime Analysis 中没有这些条目。新构建仍需检查最终 JS 的实际实现。

使用原版 IvyAnalyticsChecker v1.2 检查最终的单文件 HTML。它从游戏代码和场景读取加载、加载完成、展示、挑战开始、胜利、失败、尾卡曝光和 CTA 的调用链。三个进度事件另有固定步数要求：它读取编译时常量 `ChallengeTotalSteps` 和三个数值阈值。项目从 ConfigManager 和实际生效的玩法规则计算进度，所以原版的这三项会显示未通过。默认包的第 10 步自动跳转还会出现在提前跳转提示中。重试是预留接口。

原版 v1.2 在本轮三个渠道成品中均识别出 8 条活动调用链、4 处下载按钮绑定和 1 个预留重试接口。三个进度函数及其渠道上报实现均存在，但检查器无法静态确定生效阈值，仍将这三项标为“调用链缺失或未识别”。[1004 默认原包的 v1.2 报告](deliverables/1004-v12-2026-11-23/default-v12.txt)

### 1004 渠道成品的配置与实测

三份 AppLovin 成品来自同一原包 `1795417809307`，均开启“是否使用中台配置”。下表记录浏览器中实际拖放方块时，本地 `ALPlayableAnalytics.trackEvent` 接口收到事件的成功放置次数。表中每个阶段都只收到一次。

| 渠道素材 | 中台配置 | 25% | 50% | 75% | 本局结束情况 |
| --- | --- | ---: | ---: | ---: | --- |
| 20311_50311 | 有限步数，步数来源选“弹尾卡步数”，“第x步弹尾卡”填 100 | 25 | 50 | 75 | 第 100 步曝光尾卡一次 |
| 2750双端 | 同上，将“第x步弹尾卡”改为 50 | 13 | 25 | 38 | 第 50 步曝光尾卡一次 |
| 2446 | 无限步数，阶段使用 15、20、25，“第x步弹尾卡”填 0 | 15 | 20 | 25 | 第 26 步仍可放置，本局验证期间未曝光尾卡 |

复现表中配置时，将首次跳商店、其他自动跳转和时限设为 0。另一次 100 步试玩在第 26 步因无处放置而失败，当局只上报了 25% 进度，随后收到 `CHALLENGE_FAILED` 和 `ENDCARD_SHOWN`。

50 步和 100 步成品均在到达尾卡时调用了两次 `InstallFullGame`，尾卡曝光各一次，玩家点击事件为零。核对点击数时应查看 `CTA_CLICKED`。本轮实测覆盖本地 AppLovin 接口，线上入库仍需在渠道后台核对。

### 公司网站导出后提示“调用链不完整”

对同一素材，先下载网站上的原包 HTML 和 AppLovin 渠道 HTML。在项目根目录运行下面的命令，将文件名换成这两份文件的实际路径。

```powershell
node tools/CompareIvyWebsiteExport.cjs "原包.html" "渠道包.html"
```

工具会比对游戏载荷、Ivy 生命周期脚本和网站写入的 AppLovin 事件映射。两个文件应来自同一次构建，素材名后相同的编号可用来配对。比对通过说明所检查的调用链在网站导出时得到保留。验证玩家操作时还应打开渠道成品，按该包实际启用的规则操作，观察对应的 `ALPlayableAnalytics.trackEvent`。平台收数以渠道后台为准。

此前下载的 20317 安卓素材（编号 1795412026551）采用旧导出格式。v1.2 对该素材可识别的活动调用链为 0。浏览器实测第 1 步手点底部 PLAY NOW，先收到 `CTA_CLICKED` 再跳转。另一次试玩全程只放置方块，第 10 步自动跳转，点击数为 0。要验证新版格式，须从新构建的中台原包重新导出。[旧成品的浏览器实测及原版检测结果](deliverables/1004-analytics-repair-2026-11-23/20317-website-chain.json)

## 代码位置

| 位置 | 职责 |
| --- | --- |
| Assets/Scripts/Systems/IvyPlayableAnalytics.cs | 挑战状态、阈值、去重、安全浏览器桥接 |
| Assets/Scripts/Systems/SceneInitializer.Analytics.cs | 生效配置、真实玩法快照、分数胜利、CTA |
| Assets/Scripts/Systems/SceneInitializer.cs | 原有玩法入口及事件接入 |
| Assets/Scripts/Systems/GameSession.cs | 权威成功放置数、真实步限与广告截断分类 |
| Assets/Scripts/Systems/IvyAnalyticsVisibilityObserver.cs | Unity 尾卡 UI 可见状态 |
| Assets/Scripts/Editor/IvyAnalyticsExport.cs | 原包 HTML 合同与浏览器生命周期 |
| Assets/Scripts/Editor/PlayableTools.cs | 共用最终转换、本地生成和原有上传流程 |
| Assets/Scripts/Editor/LunaRuntimeCodeProtection.cs | 防止旧分析缓存裁剪新调用 |

## 验收范围

EditMode 测试覆盖五类进度、非法配置、终局互斥、无效放置、最后一步真实消除收集胜利、分数条件绑定、HTML 合同和防裁剪。`node tools/IvyAnalyticsRuntimeTests.cjs` 只执行本工程自建 runtime 与模拟 DOM，覆盖生命周期、MRAID、可见性和异常隔离。

Luna 二次诊断编译兼容修复仅包含 GridView 条件分支的显式 Vector2 转换，以及 SkeletonRenderer 的 SpriteMask 材质重置代码补齐与声明相同的条件宏保护，保持 Unity 2022 的现有行为。

最终交接应分别记录：占位入口、编译调用链、真实操作事件、网站替换实现、平台接收和设备渲染。只有本地测试或源码通过时，WebGL／中台完整 JSON 端到端仍为 PARTIAL；不得写成“平台已收数”。验证产物位于 Library/CodexAnalytics/2026-11-18。

本轮本地验证：56 项 Ivy EditMode 用例、17 项运行状态下的真实玩法用例、8 项自建浏览器脚本用例和 6 项编译桥接检查通过。全量 EditMode 为 120 通过、3 项原有机制／关卡失败，详见 verification.json。最终原包 HTML 为同目录 index.html，已从新构建 ZIP 经共用转换器生成，12 个全局占位均唯一且为空，注入位于 head 最前。隔离验证副本归档在同目录 validation-project。

上述全量玩法测试与 HTML 是清除场景预设前的历史验证产物。清除预设时仅修改两个场景的进度类型并检查精确差异，未重新构建 HTML；发布新配置前须重新构建。

下拉框改造已单独通过 Unity 编译、Luna 代码编译、3 个 SDK 中文选项导出、12 项旧数值 JSON 兼容、12 项 Unity 序列化数值兼容及 6 项编译桥接检查。结果位于同目录 dropdown-validation。此轮未重新构建最终 HTML，尚未验证公司中台实际渲染；旧包需重新导出才能包含新 enum 字段结构。

### 1004 单文件 HTML 包体优化

2026-11-18 已按当前 1004 配置重新构建，最终 `LunaTemp/stage4/create-hub/Unity/index.html` 为 **4,831,613 字节**，低于 5,000,000 字节；优化前为 7,581,276 字节。此处指单文件 HTML 的实际 UTF-8 文件大小，原生 Luna ZIP 另计。

当前 `luna.json` 排除 13 个已不被 1004 使用的 Bamboo UI 图片和配置，并移除对应强制包含项；源资源和 meta 均保留。Unity 对当前场景的 194 项依赖检查确认与这些资源无交集。其余机制导出筛选保持原样；以后重新启用 Bamboo UI 时，应重新配置其资源包含范围。

最终转换器通过 `PlayableHtmlImageOptimizer` 调用 SDK 的 cwebp，以 `-lossless -exact -z 9` 将导出副本中的 PNG 转为更小的 WebP，保持原资源 ID、尺寸及 RGBA 像素。缓存位于 Library，工具缺失或转换失败会警告并保留 PNG。新版使用 Luna 配对缓存中的 Base64/Brotli 游戏代码和场景文本，二进制资源继续用 Base122。每份载荷只加载一次。对于内容完全相同且中台不能单独替换的图片，HTML 复用图片数据并保留各自的 DOM ID。中台可配置图片保留独立来源。

本次通过 Unity／Luna 编译、312 张包内资源图片逐像素核对（其中 258 张转为无损 WebP）、3 个原生 Base122 缓存脚本内容一致性、12 个唯一空 Ivy 占位函数及本地 Edge 浏览器验收。浏览器共解码 313 张图片（含加载图），并通过两次真实鼠标拖放与消除，成功放置数从 0 到 2，无页面或控制台错误。证据与旧包备份位于 `Library/CodexPackageSize/2026-11-18`。本次未重跑全量玩法测试；公司中台完整 JSON、网站替换后的包体及手机端仍待端到端验收，状态为 PARTIAL。

### 中台 int32 参数兼容

中台将 C# 整数字段导出为 `["int32", 数值]`，本机 Luna 7.0.0 的覆盖器只识别 `["int", 数值]`。这会令目标分数保留 0，也会令自定义无限阶段保留打包默认值。枚举下拉框使用的 `enum` 类型可以正常注入。

导出器现通过 `Assets/Scripts/Editor/PlayableConfigCompatibilityExport.cs` 添加唯一的 `ivy-playable-config-compat` 脚本，顺序为 Ivy 空函数、Ivy 生命周期脚本、配置兼容脚本、原包配置与 SDK。其中整数兼容逻辑在 SDK 读取 `window.playgroundOverrides` 时仅将标量 `int32` 标签改为 `int`，保持原数值和其他类型不变；它覆盖启动前已有配置、后续整对象替换及嵌套参数更新。整数归一逻辑不设置任何玩法默认值；是否采用中台打点和步数／时间参数，另受上文 UsePlatformConfig 开关控制。重复安装保持幂等，已有属性访问器会保留。若宿主把该全局属性设为不可配置，会警告并仅对当前值和 `luna:build` 提供兜底，不能保证任意时机的后续替换。

重新生成原包 HTML 后，需要将新原包交给中台，再保存配置并下载，已有下载文件不会自动获得新脚本。当前简化流程在 UsePlatformConfig 开启时由“自动”选择统计基准，关闭时保留场景原有设置；int32 标签归一本身不替用户开启规则或改写来源。旧原包仍使用其原有显式来源流程。SDK、公司中台代码及关卡 JSON 协议均保持原有链路。

验证入口为 `node tools/PlayableConfigCompatibilityTests.cjs`，使用已安装 SDK 的独立真实覆盖方法，覆盖目标分数、自定义阶段、枚举／字符串／浮点数保持、配置替换与属性边界。Unity 中的 `PlayableConfigCompatibilityExportTests` 和 `IvyAnalyticsExportTests` 检查唯一注入、脚本顺序、重复导出及未知同 ID 脚本拒绝。实际中台公开配置函数的本地 DOM 重放也保留兼容脚本。完整证据、原包与中台下载副本位于 `Library/CodexInt32Compat/2026-11-19`；生产中台上传后的完整链路及手机端仍待验证。
