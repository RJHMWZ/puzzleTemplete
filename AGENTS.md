# 项目协作准则

## 大动作开始前的必做核对

本项目的“大动作”包括：整套机制迁移、协议改造、资源批量迁移、运行时架构调整、场景替换和 WebGL/Luna 发布改动。每次开始前必须完成以下步骤：

1. 明确最终用户流程、变更范围和逐项验收点；不要因为“看起来合理”就默认需求细节。
2. 可以与 ChatGPT 讨论方案，但 ChatGPT 的建议只是待核对方案，不是项目事实。必须在本地源码、资源、场景和配置中逐项确认。
3. 对每个入口、类、方法、字段、资源和场景记录真实路径，并标记为：`已存在可复用`、`存在但不足`、`需要扩展`、`需要新建` 或 `未知`。
4. 任何关键事实未知时，采用苏格拉底式提问向用户确认；禁止凭字段名、图片名称、类型编号或相似项目推测玩法语义。
5. 先做可回滚的小垂直切片和基线回归，再扩大到完整迁移；保留 Normal/Jewel、版本兼容和现有中台试玩链路。

## 本项目固定边界

- 中台直接粘贴完整 JSON，Unity WebGL 负责直接试玩；不把 Unity 编辑器 UI 搬到 WebGL，也不为了编辑器另建一套运行时。
- 外部关卡数据应沿用单一链路：
  `ConfigManager.ExternalPreviewJson` → `ExternalPreviewJsonModels` → 校验 → `ExternalPreviewConfigAdapter.Build` → `ExternalBlockTypeResolver` → `LevelConfig` → `SceneInitializer.LoadLevel` → 真实运行时。
- `version` 只做兼容字段；缺失、1、5、999 等版本在字段结构合法时都不能被版本号拦截。
- `isCheckDie` 必须保留，但当前不增加任何新玩法语义；只验证 `true/false` 不改变现有 Normal 方块组装结果。
- 未知或不支持的特殊机制必须明确失败（fail closed），不能跳过、静默降级为 Normal，或用视觉相似性冒充运行时支持。

## 资源与机制迁移规则

- 资源迁移必须同时核对 PNG、`.meta`、GUID、路径、Sprite 设置及 Luna Resources 导出范围；“文件已复制”不等于“运行时已引用”。
- Prefab、材质、动画、字体、特效等只有在源码或场景中确认存在实际依赖后才能迁移；不得从文件名猜测资源用途。
- 完整特殊机制必须分别验证：JSON 协议、解析/校验、稳定业务身份、运行时行为、表现资源和中台 WebGL 链路。只实现其中一层时，状态只能是 `PARTIAL`。
- 原编辑器若只有定义、校验和 JSON 导出而没有真实玩法代码，不能据此推导 TargetBox、Curtain、Gopher、Ice、Path 或多格 Anchor 的行为；必须找到真实运行时项目或规则文档，或先向用户确认。

## 验收与停止条件

- EditMode：覆盖 Normal/Jewel 基线、任意/缺失 version、`isCheckDie` 等价、合法/非法资源、重复坐标和不支持机制 fail-closed。
- PlayMode：验证真实 `Chessboard`、`Block`、匹配/销毁事件、目标进度和胜利状态；不得用直接 `Destroy` 代替真实玩家路径。
- 资源/场景：确认 Sprite/Prefab 引用有效、目标外观与 Normal 可区分、源 `LevelConfig` 未被外部 JSON 永久污染。
- WebGL/Luna：最终必须用中台完整 JSON 端到端验证；EditMode 或 PlayMode 通过但 WebGL 失败时只能标记 `PARTIAL`。
- 以下任一事实未确认时停止扩大范围并向用户提问：特殊机制的真实规则、稳定 runtime identity、目标与收集目标的稳定对应、正确美术资源映射、真实目标消费者。

## 工作安全

- 开始批量修改或删除前先检查工作区状态、文件归属和精确目标；保留用户已有改动，不使用破坏性 Git 操作覆盖未知内容。
- 每个阶段都要报告：已验证事实、实际改动、未运行的验证、阻塞问题和下一步需要用户确认的事项。

