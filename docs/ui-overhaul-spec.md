# 动作队列（ActionQueue）窗口界面优化调研与验收规范

## 0. 实施后记（2027-01-01）

> 下文 §1–§4 是实施前的只读调研基线（针对一阶段 WIP `0069333`），行号与“现状”描述保留作为决策依据，不代表最终实现。最终代码以 `main` 上的 `QueueWindow.cs` 为准。

- 已合入 `main` 的实现提交：`0069333`（一阶段布局）、`4425097`（预览夹具：`--aq-state / --lang / --aq-out`）、`96db42d`（队列置顶与视觉层级重构）、`4133bcb`（`添加步骤 / 计划按钮` 移至表单底部），以及本调研文档提交。
- 已落地的主要改动：
  - 队列卡置顶为 `1`，步骤/计划/已保存区域为 `2`/`3` 并在下方；
  - 主操作唯一化：顶栏“开始队列”保留绿色，其余主按钮改强调色；
  - 状态列增加 `— / ▶ / …` 非颜色标记与 tooltip，空队列、就绪状态、页脚提示均有明确文案；
  - 队列选项（空闲动作、整队停止条件、结束后继续）默认折叠并显示摘要，表格最小高度 150 保证展开时仍能完整看到 3 行；
  - 步骤表单的提交行（分道、取消编辑、添加/保存步骤）移到所有字段和“仅当”之后；计划表单的“将这些步骤添加到队列”移到选项与预览表之后；
  - 中英文文案同步更新，修正随布局变化的“上方/下方”方位描述；
  - 预览壳支持 `--aq-state=empty|single|list|long|plan|saved`、`--aq-options=open|closed`、`--aq-out=<后缀>`，用于可重复截图验收；`--lang` 参数仍接受但会被忽略（见下条）。
- 2027-01-01 后续需求：启用的四个模组（PhoneScreen、CheatMenu、ActionQueue、SaveBackup）、Loader 与预览壳的界面固定为简体中文，移除语言下拉与英文示例投影；`Dev/TestHarness` 中依赖多语言切换的旧用例未在 macOS 运行，见本轮交付说明。
- 2027-01-01 语言清理续：彻底移除多语言遗留实现（语言下拉、游戏语言自动跟随与环境变量覆盖、`Lang.T/F/P` 的英文回退参数、`lang/en.json`、`Dev/lang-extract.py`、`Dev/TestHarness/LangTests.cs`）。固定简体中文；缺失文案显示占位符并记录日志。§1–§4 中引用的 `en.json`、语言下拉、旧 `Lang` 多语言 API 与旧测试属于清理前的历史基线，当前代码已不存在。
- 已执行的验证（macOS）：
  - `bash scripts/preview-mac.sh --build-only` 通过（Loader、ActionQueue、CheatMenu、PhoneScreen、SaveBackup、Preview）；
  - 从 `main` 生成并目视检查了 `list / empty / single / long / plan / saved / en / open` 截图，命令退出码均为 0；
  - 运行时语言静态检查：`QueueWindow.cs` 的 319 个字面量 key 在 `zh-CN.json`、`en.json` 中齐全且占位符一致；两份 JSON 通过 `python3 -m json.tool`；`git diff --check` 通过。
- 未执行 / 已知边界：
  - `Dev/TestHarness` 依赖 Windows 游戏数据，本机 macOS 未运行；
  - 预览壳使用注入的示例步骤与技能数据，未在真实存档/真实游戏进程中验证运行时行为；
  - 未执行 `scripts/deploy.sh` 部署到本地游戏目录；
  - `--aq-state=edit` 在独立预览中依赖真实技能列表，暂回退到 `list`（已在预览帮助中注明）。
- 仍可作为后续打磨（P2，非本轮阻塞）：更窄窗口（<1000px）下工具条与 `仅当` 行的换行策略、真实运行态的完整动态截图（等待材料/跳过/完成）、键盘焦点环与禁用态对比度。

- 基线：`feat/ui-research` 分支 HEAD `0069333`（`WIP: first-pass ActionQueue window layout`，父 `d849a94`）。
- 调研方式：只读静态阅读源码 + 已有截图。按任务约定**未编译、未运行、未执行测试**；本文所有"现状"结论均来自源码行号或既有截图；§2 的所有验收条目都是**待实现阶段产出证据**的要求，本文不声明任何条目已通过。
- 截图来源（主 worktree 既有产物，只读）：
  - `/Users/curleaf/Project/melvor2-cn-ui/tools/onestyle-preview/shots/preview-actionqueue.png`（1300×1000，界面语言中文，预览种子 3 步，状态/时间列为空）
  - `/Users/curleaf/Project/melvor2-cn-ui/tools/onestyle-preview/shots/preview-cheatmenu.png`、`preview-mods.png`（共享顶栏/页脚/卡片风格参照）
- 涉及文件：`Mods/ActionQueue/QueueWindow.cs`（3336 行，下称 QW）、`Mods/ActionQueue/QueueWindowList.cs`（578 行）、`Mods/ActionQueue/Queue.cs`、`tools/onestyle-preview/Preview.cs`（356 行）、`Mods/CheatMenu/Style.cs`（由 `Mods/ActionQueue/ActionQueue.csproj:21` `<Compile Include="..\CheatMenu\Style.cs" Link="Style.cs" />` 链接，下称 Style）、`Mods/ActionQueue/lang/zh-CN.json`、`Mods/ActionQueue/lang/en.json`、`Mods/ActionQueue/Lang.cs`、`Dev/TestHarness/Tests.cs`。

---

## 1. 当前界面事实清单

### 1.0 窗口骨架与构造顺序

按 `QueueWindow` 构造函数与 `Build*` 的构造顺序：

| 序号 | 区块 | 代码位置 | 现状关键事实 |
|---|---|---|---|
| 1 | 面板、主题、拖拽、尺寸/列宽持久化 | QW:27、QW:211-247、QW:1017-1067、QW:1112-1205 | `Style.Build()` 主题；`Panel.CustomMinimumSize = (1000, 700)`（QW:222）；`Place()` 以 `Panel.GetCombinedMinimumSize()` 为下限（QW:1017-1045），窗口不能被拖到内容最小尺寸以下，超屏时只夹位置不缩放；`queue-window.json` 存 `X/Y/W/H/Do/Until`；默认列宽 `UntilNormal=290, DoLeast=120, UntilLeast=140, StateLeast=140, TimeWidth=112`（QW:1149-1150） |
| 2 | 顶栏 `header/head` | QW:257-290 | 左侧标题 20px Accent（QW:268）＋副标题 Muted/ExpandFill/ClipText（QW:269-273）；右侧语言下拉 `_language`（QW:187、QW:274-277）、快速切换 `_quick`（QW:192、QW:283-285）、主按钮 `_run`（QW:279-282，开始队列/暂停，QW:3312）、关闭 `_close`（QW:287） |
| 3 | 主体 `root` 内容 VBox | QW:293-299 | margin 16 |
| 4 | 步骤卡（`Style.Surface()`）与模式页签 | QW:301-307、QW:309-331 | 三页签：添加一个步骤/计划物品/已保存队列（ButtonGroup）；右侧 12px Muted 提示 `modeHint`，ClipText（QW:325-330） |
| 5 | 步骤表单 `_stepForm` | QW:333-515 | "1 做什么"（QW:333-358）：技能 `_skillPick`、目标 `_target`、模式 `_mode`、`使用我当前正在做的事`（QW:355）；"2 做到什么条件"（QW:359-433）：`直到` 标签（最小宽 50，QW:363-364）、`_untilPick`、按条件类型显隐的 amount/item/level/node/event/taskPick(最小 400)/toolPick(最小 300)/foodSkill、`或` 复选框、`_lanePick`、提交 `_addButton`（Good 绿，QW:425-429）、`_cancelEdit`（QW:430-432）；或条件行（QW:435-471，含 `+ or`/`-` 按钮）；仅当行（QW:473-507，`_ifBox`、ifKind 220、ifAmount 110、ifLevel 170、ifItem 280、ifThan 210、ifNow）；`nowRow`（QW:509-514，`_now`＋`_thenEquip`）；挂载 QW:515 |
| 6 | 计划物品表单 `BuildPlanForm` | QW:715-771 | 第一行：planKind 132、planAmount 120、"of" 标签、planPick 340、spacer、planLanePick、`_planAdd`（Good 绿，QW:735-738）；三个复选框 `_planAll/_planSkip/_planSell`；`_planTable` 4 列（最小列宽 130/130，最小高 184）；`_planNote` 单行 ClipText |
| 7 | 已保存队列表单 `BuildSavedForm` | QW:773-832 | 第一行：名称 label 50、`_presetName` 260、`save`（Good 绿，QW:784-787）、`saveSelected`（QW:788-789）、tip（ExpandFill ClipText，QW:790-792）；`_presetTable` 3 列（最小宽 250/70，最小高 150）；第二行：`载入`、`删除`、分隔符、`复制分享码`、`_code`（ExpandFill）、`导入`（QW:816-829） |
| 8 | 队列卡（`Style.Surface()`） | QW:519-637 | 队列头（QW:526-548）：标题"3 当前队列"（QW:528）、摘要 `_queueSummary`（QW:528-531，文本见 QW:3319）、`结束时重新开始 _repeat`（QW:533-534）、`并行 _side`（QW:535-541，文案 QW:1651-1658）、`移除已完成 _removeDone`（QW:544-547，禁用见 QW:3318）；空提示 `_emptyHint`（QW:549-552，显隐 QW:3320）；队列表 `_table`（QW:554-580：列标题 QW:560、时间列右对齐 QW:564、ClipContent QW:565-567、列 0 最小 44 QW:568、`ApplyColumns` QW:569/1160-1183、列宽分隔条 QW:570/1186-1205、选择事件 QW:572-575）；空闲区（QW:583-611）；行操作条（QW:613-634）；`_laneRepeats`（QW:635-637） |
| 9 | 整个队列停止条件行 | QW:640-681 | 标签＋`_stopPick` 250＋`_stopAmount` 110/`_stopItem` 240/`_stopLevel` 170/`_stopTask` 300＋`_stopTiming`（仅条件类型非空可见，QW:1436-1455） |
| 10 | 队列结束后继续行 | QW:685-694 | 标签＋`_thenPick` 260、ClipText |
| 11 | 页脚状态栏 | QW:696-707 | `Style.Sidebar` 底条；单个 `_status` 标签，单行 ClipText，tooltip 全文（QW:703） |
| 12 | 运行时刷新/表现层 | QW:2260-2262、QW:2998-3087、QW:3146-3168、QW:3175-3213、QW:3217、QW:3237-3335、QW:1651-1664、QW:1726-1755、QW:1840-1858 | `Repaint` 逐行渲染（QW:3265-3304）；列表面板/状态文本/按钮可用性/摘要更新（QW:3312-3320）；`EditSelected/EndEdit`（QW:3016-3087/2998-3013）；`PaintLaneButton` 计算禁用（QW:3203-3213）；`PaintRoom`（QW:1651-1664）；`PaintSaved`（QW:1726-1755）；`PaintQuick`（QW:1840-1858） |

### 1.1 顶栏（QW:257-290）

**展示逻辑/层级**
- 同一窗口存在 3–4 个同权重的 Good 绿实心按钮：`_run`（QW:279-282）、`_addButton`（QW:425-429）、`_planAdd`（QW:735-738）、已保存页 `save`（QW:784-787）。截图 `preview-actionqueue.png` 中顶栏"开始队列"与表单"添加步骤"同时为绿色，主操作唯一性被稀释。
- `关闭`（QW:287 `MakeButton`）与普通次按钮同权重，没有退出/弱化层级。
- 副标题 "先做这个，再做那个，再做那个。"（QW:269-273）是装饰性文案，占 ExpandFill 并被 `ClipText`，被压缩时无 tooltip。

**密度/可发现性/状态反馈**
- `_quick`（QW:192、QW:283-285）本质是"当前队列"切换器，却放在窗口 chrome（顶栏）；空预设时显示 "队列：未保存（请选择一个）"（QW:1847），英文 "Queue: not saved (pick one)" 更长，与语言下拉、主按钮、关闭同排。
- 未保存/已修改只在 `_quick` 文本上以 `Queue: not saved` / 名称加 `*` 表达（`PaintQuick` QW:1840-1858），没有独立的状态徽标；`_quick` 带 tooltip，可读性尚可。
- 语言下拉（QW:274-277）兼作设置项；编辑中语言被锁定（QW:1372-1377），界面没有解释禁用原因（需补 tooltip）。
- 运行态主按钮文案会切换（QW:3312），状态文本存在；但按钮没有非颜色运行标记（图标/前缀）。

**中英文/长文本/禁用态/对比度**
- 英文下顶栏更宽（"Action Queue"、"Start the queue"/"Pause"、"Close"），在 1000px 下副标题首先被裁；更窄宽度（860）无换行策略。
- 禁用态字色 = Muted×0.55（Style:58-73），按 Style:11-24 色值以 WCAG 相对亮度计算：Muted on Card 5.45:1、Muted on Field 6.40:1、Text on Card 13.30:1、Accent on Card 9.26:1 达标；但**禁用文字叠在 Card/Field 上仅 2.62:1 / 2.75:1**。按钮 focus 样式为 `StyleBoxEmpty`（无键盘焦点环）。

### 1.2 步骤卡与模式页签（QW:301-331）

- 三个页签（添加一个步骤/计划物品/已保存队列）位于表单卡顶部；切换页签会改变卡片内容高度，**下方队列卡整体上下跳动**（布局稳定性/层级）。
- 选中页签为整块金色实心（截图），与 Accent 主按钮/保存按钮视觉接近，"选中"与"可执行主操作"两种语义被混用。
- 右侧 `modeHint` 12px Muted、ClipText、无 tooltip（QW:325-330）：英文或 860px 下先被截断，而这段文字正是"逐步构建/计划推算/保存队列"的功能说明（可发现性）。
- 页签内无"收起"入口；表单常驻展开，直接占用首屏高度（与 1.6 的队列位置问题叠加）。

### 1.3 步骤表单 `_stepForm`（QW:333-515）

**字段与标签（可发现性/中英文）**
- 只有两个 12–13px 小标题"1 做什么"/"2 做到什么条件"（QW:333、QW:359）；行内除 `直到`（最小宽 50，QW:363-364）与 `仅当`（复选框文本，QW:473-477）外，技能、目标、条件类型、数量/等级/物品/技能/节点/事件/任务/工具/食物均无字段标签，靠默认值猜测含义。
- 标签宽度用固定 px（50/55/220/110/170/280/210 等，QW:363-507），不是按语言测量的 grid；英文长词、未来语种会挤压或换行。

**按钮优先级/提交位置**
- `_addButton`（Green，QW:425-429）与 `_cancelEdit`（QW:430-432）位于 `直到` 这一行的最右；`或` 复选框夹在条件控件与提交按钮之间（截图第一行），提交按钮视觉上像条件行的附属控件，而不是表单动作。
- 编辑时只改 `_addButton.Text` 为"保存步骤 N"（QW:3084）并显示 `_cancelEdit`（QW:3085），没有独立动作条；"保存/取消"不同排、不同风格。

**行宽与溢出（窄宽度/按钮不溢出）**
- 所有按条件显隐的控件都在同一个 `until` HBox 里（QW:361-433）。仅可见字段合计：Until 标签 50＋`_untilPick` 250＋（amount 120 或 item 120+280 或 level 120+170 或 task 400 或 tool 300 或 food 150）＋or 复选框＋`_lanePick`＋`_addButton`＋`_cancelEdit`；再加分隔 8px、Surface pad 28、body margin 32。选择 Item/Task/Tool 时合计已贴近 944px 可用宽，英文文案（"Until"、"Add step"、"Save step 2"、长字段文本）下会在 1000px 顶宽/溢出。
- 或条件行（QW:435-471）与仅当行（QW:473-507）字段更多（如 ifItem 280＋ifThan 210＋ifKind 220），在 1000px 及更窄宽度下几乎必然超宽；`_now` 使用 ClipText，长句被截断（QW:509-514）。
- 两张长 tooltip 的复选框/模式项（如 `_mode` 文案随目标变化）在窄宽下无换行规划。

**密度/编辑态**
- `仅当` 行（QW:473-507）视觉孤立，缺少"仅当满足什么时才开始"的说明层级；与主条件区之间没有分组线/小标题。
- 编辑态没有"正在编辑第 N 步"的常驻横幅、表单卡没有专属状态标记；仅在状态栏写一句 "Editing step N: change it above…"（QW:3086，`window.editing_step_change_above_press`），随后任何 `Say` 都会覆盖它；原行高亮在表单下方（队列卡），滚动后编辑上下文丢失；`_cancelEdit` 藏在条件行末尾，首次编辑不易发现。
- 两个 `使用我当前正在做的事` 按钮（表单 QW:355 与空闲动作 QW:595-598）共用 key `window.use_what_i_am_doing`，同屏同文案、语境不同（歧义）。

### 1.4 计划物品页 `BuildPlanForm`（QW:715-771）

- 第一行控件固定最小宽合计 132＋120＋"of"＋340＋lanePick＋`_planAdd`，加选项行三个复选框（各带长 tooltip）与卡片内边距，在 1000px 下已偏紧，英文/860px 下溢出（按钮不溢出/窄宽度）。
- `_planNote` 是解释"计划如何自动推算"的关键文字，却为单行 ClipText（QW:765-770），只能靠悬停看全文（长文本/可发现性）。
- `_planAdd` 为 Good 绿（QW:735-738），与顶栏"开始队列"同权重。
- 空计划（Steps/Covered 为 0）时仍会显示空表头与空表格，而不是空状态引导（空状态）。
- 表格行数 = `Steps.Count + Covered.Count` 是测试断言（Tests.cs:4373），重构不得加装饰行；`_planNote` 需保留 "step" 子串（en，Tests.cs:4373）。
- 表头/列名走语言键（`window.column.saved_queue` 等）；覆盖/缺料行样式需保持可辨。

### 1.5 已保存队列页 `BuildSavedForm`（QW:773-832）

- 保存页第一行：名称 50＋输入 260＋保存（绿）＋保存所选＋提示（ClipText）；第二行：载入、删除、分隔条、复制分享码、分享码输入（ExpandFill）、导入——6 个交互控件挤在一行，英文按钮更长，`_code` 输入被压窄（密度/长文本/窄宽度）。
- `保存`（Green）与 `保存所选` 主次不分；`保存所选` 文本较长，0 选中时的行为/提示全靠状态栏。
- `_presetTable` 空列表时以一行 muted 文本 "Nothing saved yet" 作为表格行显示（`PaintSaved` QW:1726-1755），不是空状态块；未选中行时 `载入/删除/复制` 的禁用策略未在代码中显式保护（可发现性/禁用态）。
- 删除已保存队列有二次点击确认（QW:1774-1791）——是当前窗口唯一的破坏性保护；但确认态只改按钮文本并 3 秒超时，没有颜色/倒计时等强提示。
- 当前载入项以 Good 文本＋"(loaded)"/"(loaded, changed since)" 后缀（QW:1738），`*` 后缀在 `_quick`（QW:1850-1852）；这些反馈可保留并在重设计中强化。
- 提示 `tip`（QW:790-792）为 ExpandFill ClipText，窄宽/英文被截断。

### 1.6 队列卡（当前队列，QW:519-637）

**队列头（QW:526-548）**
- 标题"3 当前队列"＋摘要"3 个步骤"并排（截图），两个"3"连读；编号体系把队列当成"步骤 3"，而它其实是主对象（信息层级/文案）。
- `并行`、`结束时重新开始` 以 pressed 底色 GoodDim＋Good 的切换按钮放在标题右侧（QW:533-541、QW:1651-1658）；它们改变队列结构/全局行为，却与摘要混排，没有分组标签。
- `移除已完成` 默认禁用（QW:3318），其 tooltip 只解释功能（"Takes out the steps that are over…"，QW:545-546），没有说明当前为何不可用；完成数 >0 时才启用。
- 摘要只给总步数（QW:3319），没有已选数、分道数、完成数（状态反馈）。

**空状态（QW:549-552、QW:3320）**
- 0 步时仅在表格上方显示一行 muted 提示 `_emptyHint`（文案 `window.queue.empty`："还没有步骤：在上方选好技能和行动，再点「添加步骤」。"），同时空表头、空表格、行操作条、空闲区、全局停止、结束后继续全部可见；空队列首屏没有清晰的"下一步"焦点与引导块。
- 文案里的"在上方"与当前布局绑定；若按 §3 把队列移到构建区上方，此文案必须同步改为"下方/在「构建步骤」里"，否则方向错误（中英文都要改：`window.queue.empty`）。

**队列表格 `_table`（QW:554-580、QW:3265-3304）**
- 5 列：#（44）、执行（`Queue.Shown(step)`＋18px 图标）、直到（`step.Goal`）、状态、时间（112，右对齐）；默认 Until 290、State 最小 140（QW:1149-1150）；`ClipContent` 仅用于非 0 列（QW:565-567）；单元格 tooltip 存在于 col1/2/3/4（QW:3291-3294）——**这是长文本可读性的现有优点，验收要求保留**。
- 状态列：`state` 为空串时直接空白（截图 3 行状态与时间列全空）；否则显示 `step.State` 或 `last time: {lastResult}`（QW:3278-3280）；缺料警示可能替换状态文本（QW:3282-3288）；颜色：Bad=跳过、Good=当前、Accent=等待或短料、Muted=其他（QW:3296-3301）；当前行整行 GoodDim×0.55 底色（QW:3302-3303）。
  - 问题：空白无占位符（"列坏了"的错误暗示）；状态完全靠文本＋颜色，无符号/图标前缀，灰度下当前/等待/缺料难区分；当前行只有底色高亮，没有非颜色标记；长队列中当前行若在滚动区外不会自动可见。
- 列标题 `Time` 与 zh `时间` 语义弱（实际为耗时/预计耗时）；表头是 Tree 的列标题按钮样式（Style:113-127），字号小，与卡片内小标题同级，层级不足。
- 行高由 `v_separation=5`（Style:113-127）与 18px 图标决定；Tree 最小高 150（QW:557），3 步时约 4 行可见；表单展开时被进一步压缩。

**空闲动作区（QW:583-611、QW:2260-2262）**
- 分隔线＋`当队列等待或结束执行` 标签＋`_idleSkill` 170＋`_idleTarget` 220＋`使用我当前正在做的事` 按钮在同一行（QW:584-598）；下一行 `_idleAlways`、`_gameCreate` 两个复选框，前组间隔 24（QW:601-609）；`_idleState` 反馈标签可见时按 Good/Bad/Muted 着色并带 "Idle action: {state}" 文本（QW:2260-2262）。
- 问题：无分组标题、直接暴露在队列操作下方，与当前队列操作混在一起（信息层级/密度）；`_idleAlways`/`_gameCreate` 是全局/角色级行为却放在"当前队列"卡里；两个选择器固定最小宽 170/220，英文/窄宽下挤压；`_idleState` 会在无空闲动作时隐藏，不解释"空闲时将不会执行任何动作"的默认含义。

**行操作条（QW:613-634、QW:3175-3213）**
- 组成：`所选步骤：`（`_selectedLabel`）＋上移＋下移＋`从此处运行`＋编辑＋移除＋spacer＋`全部移除`。
- 禁用态不一致：`_runFrom` 仅单选启用（QW:3203-3213）；`_editButton.Disabled = count > 1`（QW:3209）→ **0 选中时"编辑"可用**，点击后只写状态栏提示；上移/下移/移除从不设禁用；`_removeButton` 在 0 选中时也可点（走提示路径）。与"不可用就禁用并说明"的常规相反。
- `全部移除` 直接调用 `Queue.Clear`（QW:633），**无二次确认**；而删除一条已保存队列有二次确认（QW:1774-1791）——破坏性操作保护不一致，误点会清空整个队列。
- 编辑、移除、全部移除与上移/下移同权重；`移除已完成` 在标题行、`移除` 在操作条、`全部移除` 在操作条最右，三个"移除"分散且语义未在样式中区分。
- `_selectedLabel` 截图只显示"所选步骤："（未选择），没有"未选择步骤"或已选名称/数量提示，用户不知道按钮变灰的原因（状态反馈/可发现性）。
- `_laneButton` 仅多道时显示（QW:1660）；`_laneRepeats` 仅多道场景（QW:635-637）。

**全局停止条件行（QW:640-681、QW:1436-1455）**
- 默认只显示标签＋`_stopPick`（截图），状态尚宽松；当条件类型展开时，`_stopPick` 250＋amount 110/item 240/level 170/task 300＋`_stopTiming` 150 同在单行、无字段标签，合计约 930px＋间距＋边距，超过 1000px 可用宽、英文更宽 → 溢出/拥挤。
- `_stopTiming` 按类型显隐造成行宽跳变（QW:1436-1455）。

**队列结束后继续行（QW:685-694）**
- 标签＋`_thenPick` 260，`_thenPick` 为 ClipText；它的 `TooltipText` 复用标签的解释性说明（"A saved queue to start from…"，QW:689-691），**没有当前选中项的全文 tooltip**（对比 `_quick` 有当前项 tooltip，QW:1854-1855）。长预设名被截断后无法看全文 → 长文本缺陷。

**页脚状态栏（QW:696-707）**
- 单个 `_status` 标签，单行 ClipText，tooltip 给全文（QW:703）；保存/载入/复制/无效操作/暂停等全部反馈共用这一条。
- 无成功/信息/警告/错误语义区分（无前缀、无颜色/图标分层），长消息默认截断；状态栏位于窗口最底，视觉权重低（反馈可发现性）。
- 与 CheatMenu 的页脚（右对齐 muted 说明）风格一致，宜保留在底部。

### 1.7 宽窄、缩放与溢出

- 面板最小尺寸固定 (1000, 700)（QW:222），且 `Place()` 的下限是内容最小尺寸（QW:1017-1045）：内容最小宽 >1000 时窗口被顶宽；屏幕小于最小尺寸时窗口只贴 (0,0)，右侧/底部出屏。
- 现有测试 `Tests.cs:1234` 只覆盖 PickList 弹层在游戏 UI 缩放 1.2 下 fit，**未覆盖窗口本身**在 1280×720 或 UI 缩放 1.25/1.5 下的表现。
- 预览的 `FitQueue`（Preview.cs:218-236）会把整窗等比缩小塞进 1300×1000；缩小会掩盖 1000px 宽度下的溢出/截断，验收必须记录缩放值并在未缩放状态下检查（见 §2.0）。

### 1.8 多道/并行、语言与测试依赖

**多道/并行**
- `_side`、`_repeat` 在队列头（QW:533-541）；`PaintRoom` 在 room>1 且非分道模式时显示 `_side`（QW:1651-1658）；分道标题行作为 Tree 行插入（QW:3250-3264）；`_lanePick`/`_planLanePick` 在 room>1 或分批模式可见（QW:1662-1664）。
- 摘要只有总步数（QW:3319），没有每道步数/当前步；分道标题行与步骤行视觉权重相同（需强化为分组标题）；`_laneRepeats` 无分组。

**中英文与硬编码**
- 仅 `en`、`zh-CN` 两种语言（`Mods/ActionQueue/lang/`）；`Lang.T/F/P` 缺失翻译会静默回退英文（Lang.cs:62-68），不会报错。
- `window.queue.summary` 英文由 `Lang.P` 的 one/other 参数按计数生成（Lang.cs:93、QW:3319），en.json 的值对英文不生效；zh 使用 `{count} 个步骤`（对 1 也是"1 个步骤"）。
- 步骤名 `AddStep` 中：`Name = loadout ? $"Loadout: {gear.Text}" : $"Equip: {gear.Text}"`（QW:2886），与同方法上方可堆叠装备使用的 `Lang.F("step.name.equip", …)` 不一致 → 英文/中文界面都会出现写死的 "Loadout:"/"Equip:"；普通步骤名 `Name = $"{entity.DisplayName.Text}: {target.Name}"`（QW:2908）属游戏实体名拼接，按 Lang.cs 策略保留游戏原文可接受。
- 步骤 `Name` 是创建时写入的数据（Do 列显示 `Queue.Shown(step)`），切换语言不会重译，属既有数据行为；验收英文界面截图需用英文新建步骤或注明数据来源。
- `window.section.queue` zh 为 "3  当前队列"、en 为 "3  The queue"（值内带编号 3，见 en.json:641 / zh-CN.json:618）；`window.section.until` zh "2  做到什么条件" vs en "2  When it is done" 语义略有偏差；`window.queue.empty` 文案含 "上方" 方向词（见 1.6）。
- **含方位词的既有文案（布局改动后必须同步审校，否则文案与界面矛盾）**：
  - `window.queue.empty`："在上方选好…"/"choose a skill and an action above"（zh-CN.json:579、en.json:602）；
  - `window.shows_selected_step_form_above`（`_editButton` tooltip "in the form above"，QW:624；en.json:659、zh-CN.json:636）；
  - `window.build_queue_below_type_name`（已保存空行 "Build a queue below, type a name above and press Save."，QW:1751；en.json:398、zh-CN.json:375）；
  - `window.editing_step_change_above_press`（编辑提示 "change it above…"，QW:3086；en.json:450、zh-CN.json:427）；
  - `window.idle_action_above_also_runs`（`_idleAlways` tooltip "the idle action above…"，QW:603；en.json:475、zh-CN.json:452）；
  - `window.saved_queue_start_from_first`（`thenLabel` tooltip "its own stop above… the idle action above…"，QW:689；en.json:638、zh-CN.json:615）。
  新布局把构建区移到队列下方后，前四条必须改文案（"上方"→"下方/在「构建步骤」里"等）；后两条需保持"空闲动作在上、停止条件/结束后继续在下"的分组顺序，或改写为不依赖方位的表述。
- `Dev/TestHarness/LangTests.cs` 只覆盖 CheatMenu 自身的 Lang；未发现 ActionQueue `en.json`/`zh-CN.json` 键集合、占位符一致性的自动化测试。

**测试与预览的硬依赖（重构约束）**
- `Preview.cs:155-161` 通过反射读取字段 `_skillPick`（OptionButton）注入示例技能 → 不能重命名/移除该字段；`Preview.SeedSampleQueue`（Preview.cs:148-162）硬编码中文步骤名与 "Oak Logs"/"橡木原木" 等，英文预览截图会出现中文种子数据。
- `Tests.cs` 对窗口的既有断言（节选）：`Tests.cs:152`（`Shown`）、`Tests.cs:180-184`（选择＋直到物品）、`Tests.cs:429-441`（空闲动作 `IdleShown`/`ChooseIdle("","")`/`PressUseCurrentForIdle`）、`Tests.cs:488-672`（`IdleStateShown`/`StatusShown`/`Choose`/`ChooseUntil`/`PressAddStep`/`PressRun`）、`Tests.cs:966-984`（Times/ItemPickerShown）、`Tests.cs:1124-1234`（`PlanProbe`/`PlanFor`/`PlanNote` 含 "step"/`IdleProbe`）、`Tests.cs:2237`（已保存队列窗口 fit、行数、`quickAtStart=="Queue: "+A`、`quickChanged` 以 `*` 结尾、`savedThird`、`copied.StartsWith("AQ1:")`）、`Tests.cs:2418`（窗口分页示例行）、`Tests.cs:4252`（队列窗口在屏幕内）、`Tests.cs:4373`（计划窗口行数 == `Steps.Count + Covered.Count`、`plNote.Contains("step")`、在屏幕内）。
- 公开测试钩子（`QueueWindow*.cs` 的 `public` 成员，实现前需重新生成完整清单并逐项对照）：`ChooseLanguage, Page, ShowPage, ShowSavedFace, ShowStepForm, PressRun, PressAddStep, PressAddPlan, PressLoad, PressDelete, PressCopy, PressSide, PressIdleAlways, PressGameCreate, PressRemoveFinished, PressRunFrom, PressStepMenu, PressNextLane, PressMode, PressOr, PressAddOr, PressRemoveOr, PressLaneRepeat, SetPlanSell, Choose, ChooseUntil, ChooseOrUntil, ChooseOrItem, ChooseOrLevel, ChooseNodes, ChooseEvent, ChooseLane, ChooseTask, ChooseToolGoal, ChooseThen, ChooseStopItem, ChooseStopLevel, ChooseStopTask, ChooseIdle, PressUseCurrentForIdle, ChooseSell, ChooseEquip, ChooseSwitch, ChooseFood, ChooseLevel, ClearIf, IfTicked, PlanSkipTicked, ClickPlanSkip, ShowStepForm`；属性/只读钩子 `StatusText, SideText, ThenShown, StopShown, StopTimingShown, StopTaskShown, StatusShown, IdleShown, IdleStateShown, AddButtonText, PlanNote, PlanSkipShown, ModeShown, AmountShown, SellFaceShown, PseudoNoteShown, KeepShown, RunFromEnabled, StepMenuItems, LanguagesShown, RowName, RowHasIcon`。另有 `RowName(int)/RowHasIcon(int)`（QW:574-575 一带的 `QueueWindowList.cs` 辅助）依赖 Tree 行元数据，不得向 Tree 插入无数据行。

### 1.9 问题归类速查（对应任务要求的 12 个维度）

| 维度 | 主要问题位置 |
|---|---|
| 展示逻辑/层级 | 1.1 多个 Good 主按钮；1.2 页签选中实心与主按钮混淆；1.6 队列排在"步骤 3"、表单常驻占首屏、标题"3 当前队列 3 个步骤" |
| 密度 | 1.3 表单控件全挤单行；1.5 保存页两行 6+ 控件；1.6 空闲/停止/之后全部平铺在队列卡内 |
| 可发现性 | 1.3 无字段标签、仅当行孤立；1.6 右键菜单（QW:545-547、QW:192-197）仅在 `_runFrom` 的 tooltip 末尾被提及（"Also on the right-click menu of a step."，QW:619-621 一带），其余菜单项与快捷键无入口说明；禁用控件不解释原因；`全部移除` 保护缺失 |
| 状态反馈 | 1.6 状态列空白、仅颜色、当前行无标记/不自动可见；摘要无已选/分道；1.7 状态栏无色调分层 |
| 按钮优先级 | 1.1/1.3/1.4/1.5/1.6：Good 绿复用 4 处；危险/次要/主要同权重；删除保护不一致 |
| 空状态 | 1.6 队列空态只有一行小字＋空表、进度与引导弱；1.4/1.5 空表行、无引导；文案"上方"方向错误 |
| 编辑状态 | 1.3 无编辑横幅、取消在条件行末、保存=原添加按钮、上下文丢失、编辑中语言被锁无解释 |
| 窄宽度 | 1.7 最小 1000 固定；1.3/1.4/1.5/1.6 多处单行 HBox 固定最小宽合计超 1000；无 860–1000 策略 |
| 长文本 | 1.1 副标题；1.2 模式提示；1.3 `_now`；1.4 `_planNote`；1.5 tip；1.6 `_thenPick`（tooltip 只有解释文字、无选中项全文）；1.7 状态栏均为 ClipText 且部分无全文 tooltip |
| 中英文 | 1.3 标签固定 px；1.4/1.5 英文按钮更长；1.8 硬编码 "Loadout:/Equip:"、6 处含 "above/below/上方/下方" 的既有文案、en/zh section 标题语义差；预览种子硬编码中文 |
| 禁用态 | 1.6 编辑/移除/上移/下移 0 选中未禁用、`移除已完成` 无原因说明；禁用文字对比度 2.62/2.75:1；无 focus 样式（Style:58-73） |
| 无功能回归风险 | 1.8 预览反射 `_skillPick`；Tree 行数/行元数据被测试与钩子依赖；`PlanNote` 含 "step"；`_quick` 文本语义；`全部移除` 若加确认改变行为；共享 `Style.cs` 被 CheatMenu 链接 |

---

## 2. 可量化验收标准（P0 / P1 / P2）

### 2.0 验收环境、夹具与证据约定

**本调研未执行任何构建/运行/测试；下列检查由实现阶段执行并附证据。** 若某条无法执行，必须写明原因与替代证据，不得以"目视没问题"代替。

**窗口宽度档（面板实际宽度）**

| 代号 | 面板尺寸 | 用途 |
|---|---|---|
| W1000 | 1000×700（最小）与 1000×820 | 正常宽度（P0 主档） |
| W900 | 900×700 | 较窄（P1） |
| W860 | 860×640 | 目标最窄（P1） |
| V1280 | 1280×720 视口 × 界面缩放 1.0/1.25/1.5 | 小屏/高缩放（P1） |
| V1300 | 1300×1000 | 预览画布（仅供对照，须记录 `FitQueue` 缩放值） |

**数据夹具（zh-CN 与 en 各跑一遍；en 下步骤名用英文实体名新建，或注明为既有数据）**

| 代号 | 构造 |
|---|---|
| F0 空队列 | 0 步，未运行；未保存；已保存列表 0 条 |
| F1 单步 | 1 个最短步骤（如 砍伐→橡树，直到仓库 100 个橡木原木） |
| F2 三步 | 等价现有预览种子（砍伐/生火/锻造），中/英各一 |
| F3 十二步 | 覆盖 Times/Item/ItemLeft/Level/Task/Tool/Node/Event 等 Until 条件与工具/装备/食物类目标（"设备"），并含 40 字符队列名（`_presetName.MaxLength=40`） |
| F4 编辑中 | F2 下单选第 2 步并进入编辑（`EditSelected` 路径） |
| F5 计划物品 | F5a 空计划；F5b 2–3 行计划（含缺料行、含出售/保留/跳过选项） |
| F6 已保存队列 | F6a 空；F6b 2 条保存队列，其中 1 条已载入且被修改（`*`/`(loaded, changed since)`） |
| F7 多道并行 | `并行` 开启、2 道；`结束时重新开始` 开/关两态 |
| F8 队列行为非默认 | 空闲动作=等待时执行、停止条件=某种物品/等级/任务条件、结束后继续=某预设 |
| F9 长消息 | 触发 ≥120 字符的状态/错误/缺料信息（中英文各一条） |
| F10 长名称 | 物品/目标取游戏内合法最长名称；已保存队列名 40 字符；状态栏 120 字符 |

**测量定义**

- **越界**：可见控件 `get_global_rect()` 不能被 `Panel.get_global_rect()` 包住（容差 0.5px，忽略阴影/装饰性绘制）；任何越界即失败。
- **按钮文字被裁**：Button 的 `get_combined_minimum_size().x > rect.size.x + 0.5`，或 `clip_text == true` 且无 `tooltip_text`；任一即失败。
- **关键标签** = 所有 Button 文本、表单字段标签、卡片/分组标题、页签、表头、顶栏标题与摘要。关键标签不截断 = `clip_text == false` 且最小尺寸不超过可用宽（或按设计换行、完整可见）；数据单元格（Tree 的 col1–col4）允许省略号，但必须有完整原文 tooltip。
- **对比度**：按 WCAG 相对亮度公式用 Style:11-24 的 sRGB 色值计算；正文/按钮 ≥4.5:1，大字号或非文本图形 ≥3:1；禁用态文字 ≥3:1 且必须有解释性 tooltip。
- **语义主操作** = Good 实心样式按钮（`Style.GoodDim` 底 + `Style.Good` 描边）或 Accent 实心（`Style.AccentDim` 底 + `Style.Accent` 描边）。
- **探针（伪代码，Godot 4 Control API 以项目 4.8 为准；由实现阶段在 Preview 或 TestHarness 中实现，本文不假定已存在）**：

```
audit(panel):
    P = panel.get_global_rect()
    for n in panel.find_children("*", "Control", true, false):
        if not n.is_visible_in_tree(): continue
        R = n.get_global_rect()
        if not P.encloses(R): report("OUT_OF_BOUNDS", n, R)
        if n is Button and n.get_combined_minimum_size().x > R.size.x + 0.5: report("BUTTON_TEXT_CLIPPED", n)
        if (n is Button or n is Label) and n.clip_text and n.tooltip_text.strip() == "": report("CLIPPED_NO_TIP", n)
        if n is OptionButton and n.get_combined_minimum_size().x > R.size.x + 0.5 and n.tooltip_text.strip() == "": report("PICKER_CLIPPED_NO_TIP", n)
        if n is Button: record("STYLE", n.text, normal_stylebox.bg_color, normal_stylebox.border_color, n.disabled)
    report("PANEL_MIN", panel.get_combined_minimum_size())
```

**证据形式与命名**

- 截图：`tools/onestyle-preview/shots/ui-overhaul/<验收编号>-<夹具>-<宽度档>-<zh|en>.png`（目录与文件由实现阶段创建，本任务不创建）。截图须是**未整窗缩放**的窗口实拍；若来自 Preview 的 `_shots`，须同时记录 `FitQueue` 缩放值，缩放 <1 视为 P0-06 缺陷证据而非通过证据。
- 探针输出：`OUT_OF_BOUNDS/...` 列表 + `PANEL_MIN` + Button 样式表（日志或 CSV），随 PR 附上。
- 测试输出：实现阶段构建与 `Dev/TestHarness` 运行的完整命令与结果（失败给原文）。
- 静态检查输出：§2.3 P0-09 的脚本结果。
- 所有证据仅记录实际执行结果；未执行项标注"未执行"及原因。

### 2.1 P0（必须通过，否则不合并）

| 编号 | 验收点 | 检查方法 | 通过条件 | 证据形式 |
|---|---|---|---|---|
| P0-01 | 首屏信息层级一眼可读：队列是主对象 | F2、W1000×820、zh/en；截图 + `audit` + 读取各区块 `get_global_rect()` | 纵向顺序：队列卡 → 构建步骤页签条 → 队列行为组 → 状态栏；首屏不操作即可见：顶栏主按钮、队列摘要、表头、≥3 行完整数据、行操作条；队列表 top 距 Panel top ≤ 0.45×Panel 高；构建表单默认收起（非空队列）或空队列自动展开（F0）；3 行完整无半行裁切 | 截图 `SC-P0-01a/b`（zh/en）+ 区块 rect 输出 |
| P0-02 | 主操作与次操作/危险操作区分 | 全夹具 × zh/en × W1000；截图 + `audit` 的 STYLE 表 | 任一视图 Good 实心按钮恰为 1 个（顶栏"开始队列/暂停"）；表单/计划/保存的提交为 Accent 实心（bg=AccentDim、border=Accent）且每页 ≤1 个；关闭/取消/上移/下移/使用当前… 为中性按钮；`移除`/`全部移除`/`删除` 为 Bad 描边或二次确认态，且与主按钮/提交按钮不在同一视觉组；"添加步骤"不再使用 Good 绿 | 截图 + STYLE 表（按钮文本/bg/border/disabled） |
| P0-03 | 空队列 F0 | F0、W1000×700、zh/en；截图 + `audit` + 钩子断言 | 空队列时构建卡自动展开于"添加步骤"页；队列卡显示空状态块（标题＋说明＋可操作引导，高度 ≥100px，文字完整不截断），不显示空表头/空 Tree/行操作条；编辑、移除、上移、下移、从此处运行、移除已完成、全部移除全部禁用或隐藏；摘要文本 == `Lang.P("window.queue.summary", 0, "{count} step", "{count} steps")`；空态文案方向与布局一致（不得写"上方"）；状态栏/页脚无残留错误 | 截图 `SC-P0-03a/b` + 断言输出 + 空状态文本 |
| P0-04 | 1 步 / 3 步 / 12 步的步数与滚动 | F1、F2、F3 × zh/en × W1000×700；截图 + 钩子文本 + `audit` | 摘要严格为 `1 step`/`3 steps`/`12 steps`（en）、`1 个步骤`/`3 个步骤`/`12 个步骤`（zh）——即 Lang.P 结果；Tree 行数 == `Queue.Steps.Count`（无装饰行，lane 标题行除外）；12 步时 Tree 内部纵向滚动、窗口高度 ≤ 视口且无越界；12 步首屏仍可见 ≥3 行完整数据 + 表头；空行不出现 | 截图 `SC-P0-04a–f` + 摘要/行数输出 + `audit` |
| P0-05 | 不截断关键标签、长文本可读 | F10、F9、F3、F6b × zh/en × W1000；`audit` + 截图 | 关键标签（定义见 §2.0）`clip_text==false` 且完整可见；Tree 数据单元格可省略但 tooltip == 原文（保留 QW:3291-3294 行为）；`_thenPick`、`_quick`、`_lanePick`、`_idleTarget` 等选择器截断时 `tooltip_text == 当前选中项完整文本`；副标题、模式提示、已保存 tip、`_planNote`、状态栏不得仅靠单行截断（换行完整显示，或截断且有完整 tooltip——P1-07 对状态栏要求完整显示）；英文无单词被拦腰截断；`audit` 中 `CLIPPED_NO_TIP` 与 `PICKER_CLIPPED_NO_TIP` 计数均为 0 | 截图 `SC-P0-05a–d` + `audit` 日志 |
| P0-06 | 1000px 正常宽度不溢出、按钮不溢出 | F0–F10 全部 × zh/en × W1000×700 与 W1000×820；`audit` + 截图；记录 `FitQueue` 缩放值（若用 Preview） | 可见控件越界数 == 0；`BUTTON_TEXT_CLIPPED` == 0；`Panel.get_combined_minimum_size().x ≤ 1000`；无水平滚动条；表单/计划/已保存/停止条件/仅当/或条件展开时同样 0 越界（必要时换行，而不是把窗口顶宽）；`FitQueue` 缩放值 == 1（被整窗缩小即失败） | `audit` 全量输出 + 代表性截图（F0/F2/F3/F5b/F6b/F8 × zh/en） |
| P0-07 | 编辑态清晰、可保存/可取消 | F4 × zh/en × W1000×820；连续截图（进入编辑 → 保存后 → 取消后）+ 文本/状态断言 | 进入编辑：构建卡自动展开并在"添加步骤"页；表单顶部显示常驻编辑横幅（含"正在编辑第 N 步"与步骤名，Accent 左边条/AccentDim 底，非仅颜色也可读）；横幅内或旁边有"取消编辑"按钮；提交按钮为 Accent 主样式且文案为"保存步骤 N"/"Save step N"；被编辑行有非颜色标记（如 col0 "✎ N"）且尽量滚动可见；语言下拉为禁用并带解释 tooltip；保存后：横幅消失、提交按钮恢复"添加步骤"、行内容更新、状态栏出现成功类消息；取消后：步骤内容不变、横幅消失、状态栏显示未更改类消息（原文案可保留） | 截图 `SC-P0-07a–d` + AddButtonText/StatusText/行文本断言 |
| P0-08 | 状态列与禁用矩阵正确 | F1、F2、F4 × zh/en × W1000；多组选择（0 选/单选首行/单选中间行/单选末行/多选 2 行）× 运行中/未运行；`audit` + 按钮 Disabled 读取 + 灰度截图 | 未运行且无状态的行状态列显示占位" — "（Muted），不空白；状态列始终有可见文本，等待/当前/跳过/缺料除颜色外有非颜色区分（前缀符号或状态词本身），当前行有非颜色标记（如 "▶"），灰度截图下仍可区分；禁用矩阵：编辑=仅单选启用，移除=≥1 选启用，从此处运行=仅单选启用，上移/下移=仅单选且非首/非尾启用，移除已完成=仅 `FinishedCount>0` 启用，全部移除=仅 `Steps.Count>0` 启用（且二次确认）；禁用按钮 100% 带 `tooltip_text` 解释原因；`_selectedLabel` 显示"未选择步骤"/"第 N 步 · 名称"/"已选 K 步"之一（由选中数决定） | 禁用矩阵表（场景 × 按钮 × disabled/tooltip）+ 选中/未选中截图 `SC-P0-08a–f` + 灰度截图 |
| P0-09 | 语言键无硬编码、en/zh 对齐、方位词与新布局一致 | 静态脚本 + F0–F10 zh/en 截图 + 文案走查 | 修改/新增的可见文案 100% 经 `Lang.T/F/P`；`QueueWindow*.cs` 中可见 UI 字面量 0 处（`AddStep` 的 `"Loadout:"/"Equip:"` 前缀必须先改为 `Lang.F`；注释/日志/调试文本除外）；`en.json` 与 `zh-CN.json` 的 key 集合完全一致；所有被 `Lang.*("key"…)` 引用的 `window.*` key 在两种语言都存在；新增 key 占位符集合一致（脚本提取 `{name}`/`{count}` 比较）；en 新增值非空且不含中文；英文界面截图中无未翻译中文（游戏实体名/用户数据/种子数据除外，需在证据里注明）；`window.queue.summary` 保留 `{count}` 占位；§1.8 列出的 6 个含方位词 key 在新布局下逐条核对（前四条必须改文案，后两条与分组顺序一致或已改写） | 脚本输出（对称差、缺失 key、占位符差异、字面量扫描命中清单）+ 文案对照表 + 截图 `SC-P0-09-*`（en/zh 成对） |
| P0-10 | 无功能回归与兼容 | 实现阶段（非本调研）构建并运行 `Dev/TestHarness`；`git diff --stat`；旧 `queue-window.json` 启动 | 既有全部用例通过（尤其 §1.8 列出的 Tests.cs 引用）；既有用例零修改（若必须修改需 lead 批准并在 PR 说明，不得削弱断言）；§1.8 公开钩子签名与语义不变；`Preview.cs` 无需改动即可产出三张截图（`_skillPick` 仍在）；旧 `queue-window.json`（含 W=1000 与 W=0/缺字段）可读取不崩溃，窗口在屏幕内；`Style.cs` 既有 token/函数行为不变（diff 仅新增）或改动经批准且 CheatMenu/Mods 窗口回归截图通过；仅列出的允许文件被改 | 构建/测试完整命令与原始输出（失败给原文）、`git diff --stat`、旧配置启动记录、CheatMenu/Mods 截图对照 |

### 2.2 P1（应通过；未通过需记录风险与负责人）

| 编号 | 验收点 | 检查方法 | 通过条件 | 证据形式 |
|---|---|---|---|---|
| P1-01 | 更窄宽度（900/860）不溢出、按钮不溢出、关键操作可达 | F0、F2、F3、F6b、F8 × zh/en × W900×700、W860×640；`audit` + 截图 | 面板可拖到 860×640（最小宽 ≥860 时 `get_combined_minimum_size().x ≤ 860` 且不高于 1000×700 时的内容最小要求被换行化解）；越界数 == 0；`BUTTON_TEXT_CLIPPED` == 0；无水平滚动条；顶栏"开始/暂停"与"关闭"可见可点；"并行""移除已完成"可见或收进一个可点击的"更多"菜单（菜单项可点、无越界）；工具条/表单/操作条/行为组按 §3.11 换行，字段组不拆散；Time 列在 <900 时隐藏（数据可通过行 tooltip/状态列获得）或缩到 ≥84px 且表头完整；关键标签完整 | 3 档宽度 × 2 语言截图 `SC-P1-01-*` + `audit` |
| P1-02 | 1280×720 视口 + UI 缩放 1.25/1.5 下不丢控件 | F2 展开表单、F4 编辑中、V1280；`audit` + 截图 | 窗口完整位于视口内，或内容区按设计内部滚动而顶栏/提交动作条/状态栏可见；越界数 == 0；不依赖整窗缩放；表单主体可滚动且提交按钮固定可见；文字未缩小到不可读（字号不随视口变化） | 截图 `SC-P1-02-*`（3 个缩放值）+ `audit` + 窗口 rect |
| P1-03 | 步骤表单信息架构与所有 Until 类型 | 全部 Until 类型 × 工具/装备/食物目标 × zh/en × W1000/W860；`audit` + 截图矩阵（可合并） | 每个输入控件都有可见字段标签或组合标签（如"直到 [等级] [技能] 达到 [10]"）；字段按"标签＋控件"成组换行，不把标签与控件拆到两行；或条件区与仅当区各有说明/tooltip 且视觉成组（有间距/分隔线/小标题）；提交按钮固定在表单动作条最右，添加与取消（编辑时）并排；可见控件越界 0、按钮裁切 0；切换条件类型不导致窗口溢出 | 每类型的截图/合并矩阵 `SC-P1-03-*` + `audit` |
| P1-04 | 计划物品页 | F5a/F5b × zh/en × W1000/W860；截图 + 断言 + `audit` | 空计划显示空状态引导，不显示空表头/空 Tree；有数据时 Tree 行数 == `Steps.Count + Covered.Count`（无装饰行）；表头完整；`_planNote` 完整换行显示（不单行截断，tooltip 同步全文）；三个选项复选框换行不溢出；`_planAdd` 为 Accent 主样式；多道时 `_planLanePick` 可见；`PlanNote` 仍含 "step"（en） | 截图 `SC-P1-04a–d` + 行数/`PlanNote` 断言 + `audit` |
| P1-05 | 已保存队列页 | F6a/F6b × zh/en × W1000/W860；截图 + 断言 + `audit` | 空列表显示空状态块（替代 Tree 内空行），Tree 行数 == 保存队列数；当前载入行有高亮/前缀且保留 `(loaded)`/`(loaded, changed since)` 信息；未选中行时 载入/删除/复制 禁用并带 tooltip；删除二次确认有可见确认态（按钮文案变化＋Bad 描边/实心强调，3 秒内可点第二次，超时恢复，tooltip 保留）；名称行、提示行、表格、队列操作行分行不溢出；保存 Accent 主样式、保存所选为次级；空名称保存沿用现有行为并在状态栏提示或禁用＋tooltip（二选一并记录） | 截图 `SC-P1-05a–d` + 按钮状态/行数断言 + `audit` |
| P1-06 | 空闲/停止/之后 归组与摘要 | F2、F8 × zh/en × W1000/W860；折叠/展开截图 + 摘要断言 + `audit` | 空闲动作、全局停止、结束后继续三组收进"队列行为"折叠组；折叠摘要一行给出当前有效值（空闲/停止/之后/重新开始四项），非默认值以 Accent 文本或"●"标出；展开后三组各有分组标题与对齐标签，停止条件字段在第二行/换行组内，控件越界 0；`结束时重新开始` 移入该组且摘要可见其状态；`并行` 保留在队列工具条常驻；`_idleState` 保留可读；摘要文本与 `StatusShown`/`ThenShown`/`IdleShown` 等钩子读到的实际状态一致 | 折叠/展开截图 `SC-P1-06a–d` + 摘要文本与钩子对照输出 |
| P1-07 | 状态反馈可读、有语义、不丢 | F9 四类消息（成功/信息/警告/错误）各 1 条 × zh/en × W1000/W860；截图 + 灰度截图 + `StatusText` 断言 | 长消息（≥120 字符）完整可读（换行 ≥2 行完整显示，或至少两行内完整，不以"仅悬停 tooltip"通过）；四类消息有非颜色区分的语义标识（前缀符号/图标标签）＋可配颜色，灰度下可辨；消息保持到下一次消息（不自动消失）；切页/切语言不清空最近消息；`_status.Text` 仍为纯消息文本（符号由独立子节点/前缀标签表达，避免改 `StatusText` 语义）；状态栏完整位于窗口内 | 四类消息截图 `SC-P1-07a–d` + 灰度截图 + StatusText/StatusShown 输出 |
| P1-08 | 多道/并行与"设备"目标 | F7、F3 × zh/en × W1000/W860；截图 + 钩子断言 + `audit` | 并行开启时工具条文本正确（"并行：同时 N 个"/"Side by side: N at once"；关闭时"并行：关闭"/"Side by side: OFF"），语义由 `SideText` 保留；分道标题行与步骤行可区分（强调色/加粗/底色＋文字"分道 N"）且不计入步骤数据行（RowName/行数断言仍通过）；摘要显示"N 个步骤 · M 个分道"（Lang.P）；`_laneRepeats` 位于并行/行为组内并有标签；每道步骤状态列可辨（含当前/等待）；`_lanePick`/`_planLanePick` 在 room>1 时可见且有标签；工具/装备/食物目标选择器有字段标签且不溢出 | 双道开/关与 repeat 开/关截图 `SC-P1-08a–d` + SideText/行数断言 + `audit` |
| P1-09 | 右键菜单与隐藏操作可发现 | F2；截图 + 菜单项文本输出 | 行右键菜单（QW:545-547、QW:192-197）项可被找到：至少在行操作条 tooltip、页签提示或一个"帮助/快捷键"入口里说明右键菜单与快捷键的存在；菜单项与操作条文案一致；不新增弹窗 | 截图 + 菜单项文本输出 |

### 2.3 P2（可选优化；作为质量收尾）

| 编号 | 验收点 | 检查方法 | 通过条件 | 证据形式 |
|---|---|---|---|---|
| P2-01 | 可访问性收尾 | 计算/探针 + 灰度截图 + 键盘操作 | Button 键盘焦点有可见样式（非 `StyleBoxEmpty`）；禁用态文字对比度 ≥3:1（现 2.62/2.75:1）；全部状态信息灰度下可区分；Tab 可遍历所有可交互控件且焦点不被陷阱捕获 | 对比度计算表 + 灰度截图 + 键盘走查记录 |
| P2-02 | 文案审校 | diff + 人工审阅记录 | `window.section.until` zh/en 语义一致；`window.section.queue` 去掉"3"编号；`window.queue.empty`、`window.shows_selected_step_form_above`、`window.build_queue_below_type_name`、`window.editing_step_change_above_press` 与新布局方向一致；`window.idle_action_above_also_runs`、`window.saved_queue_start_from_first` 的"上方"指代仍成立或已改写；两个"使用我当前正在做的事"上下文可区分（改名或加标签）；新增/修改 key 中英文均经审阅；无重复/矛盾说明 | diff 摘录 + 审阅记录 |
| P2-03 | 100 步规模性能与滚动 | F3×10 步（100 步）；`Time.GetTicksMsec()` 计时输出 | 打开窗口、切页、添加/编辑保存、切换语言后重建 ≤100ms（冷启动首次除外，单独记录）；Tree 滚动流畅 | 计时日志 + 简短说明 |
| P2-04 | 保存布局兼容 | 旧 `queue-window.json` 三种（W/H 缺失、W=1000、W=1500）× 新最小尺寸；三次启动 | 窗口在屏幕内且不小于新最小尺寸；新拖拽宽度重启后保留；旧 Do/Until 列宽仍生效或被夹到合理范围；隐藏列不写入持久化字段；`Place()` 对超屏只夹位置不写坏 `_size` | 启动输出 + `queue-window.json` 内容 |
| P2-05 | 空状态/状态标记视觉不引入外部资源 | F0/F5a/F6a + 运行态；截图 | 前缀/空状态图形使用现有图标机制（QW:3293 一带 `IconOf` 同类）或 Unicode 符号且字体可见（无 tofu）；不新增未授权美术/字体资源 | 截图 + 资源 diff |
| P2-06 | 长队列运行中当前步骤可见 | F3（12 步）与 100 步运行中，滚动到顶部/其他行；截图 + 文本断言 | 当前步骤被滚动进可视区，或摘要/状态栏持续显示"正在运行第 N 步：…"；用户无需手动寻找当前行 | 截图 + 摘要/状态栏文本 |

---

## 3. 重设计提案

### 3.1 设计原则（与验收一一对应）

1. **队列优先**：打开窗口第一眼是"当前队列 + 开始/暂停"，构建与高级行为渐进披露（P0-01、P1-06）。
2. **主操作唯一**：Good 绿只属于顶栏"开始队列/暂停"；卡片内主操作用 Accent；危险操作 Bad 描边 + 二次确认；其余中性（P0-02、P0-08）。
3. **状态不只靠颜色**：状态列永远有文本（空态用"—"），当前/等待/跳过/缺料有前缀符号；当前行有非颜色标记；灰度可辨（P0-08、P2-01）。
4. **完整可读**：关键标签换行不截断；数据单元格省略号 + 完整 tooltip（保留现有 tooltip）；状态栏完整换行（P0-05、P1-07）。
5. **一个宽度体系**：1000×700 完整可用；860×640 可缩；1280×720 缩放下不出屏，靠换行与内部滚动解决，不靠整窗缩放（P0-06、P1-01、P1-02）。
6. **不弹窗、不杜撰 API**：仅使用仓库已有控件/样式函数与 Godot 4 内置容器（`HBoxContainer/VBoxContainer/PanelContainer/ScrollContainer` 等，项目 Godot 版本为 4.8，见 `tools/onestyle-preview/project.godot`）；改动限定在 `QueueWindow*.cs`、`lang/*.json` 与必要的新增测试，不改业务逻辑（`Queue.cs`/`Planner.cs` 等）。

### 3.2 窗口级布局 wireframe

**默认态（F2，W1000×820，构建收起）**

```
┌─ 动作队列 ────────────────────────────────────────────────────────────────────────────────────────┐
│ 动作队列  先做这个，再做那个，再做那个。                         [简体中文 ▾]  [■ 开始队列]  [关闭] │ 顶栏 56
├────────────────────────────────────────────────────────────────────────────────────────────────────┤
│ 队列  3 个步骤 · 已选 0      [队列：未保存 ▾]              [并行：关闭]     [移除已完成 (1)]    │ 工具条 44
│ ┌──────────────────────────────────────────────────────────────────────────────────────────────────┐ │
│ │ #    执行                      直到                          状态            时间                 │ │ Tree
│ │ ▶ 1  砍伐：橡树                仓库中有 100 个橡木原木       ▶ 运行中        约 12 分钟           │ │ 内部滚动
│ │   2  生火：橡木原木            生火达到 10 级               … 等待           —                   │ │ ≥3 行可见
│ │   3  锻造：青铜锭              5 次                         ⊘ 跳过           —                   │ │
│ │  （选中第 2 行：AccentDim 底，行首“▍”标记，不是唯一状态线索）                                    │ │
│ └──────────────────────────────────────────────────────────────────────────────────────────────────┘ │
│ 所选步骤：第 2 步 · 生火：橡木原木   [上移][下移][▶ 从此处运行][编辑][移除]       [全部移除…]      │ 行操作条 40
│ ▸ 构建步骤   [＋ 添加步骤][计划物品][已保存队列]                                  逐步构建，…   │ 页签条 44
│ ▸ 队列行为   空闲：无 · 停止：由步骤决定 · 之后：无 · 重新开始：关                                │ 折叠 40
├────────────────────────────────────────────────────────────────────────────────────────────────────┤
│ ✓ 已保存到「我的伐木计划」。                                                                        │ 状态栏 28
└────────────────────────────────────────────────────────────────────────────────────────────────────┘
```

- 顺序变化：队列卡（工具条 + 表格 + 行操作）在最上，构建步骤（页签条 + 可展开表单）居中，队列行为（默认折叠）靠下，状态栏固定底部。顶部窗口 chrome 保留 CheatMenu 一致的标题/语言/主按钮/关闭结构。
- `_quick` 从顶栏移到队列工具条左端；`并行` 从队列头移到工具条右端；`移除已完成` 留在工具条右端；`结束时重新开始` 移入"队列行为"。
- 队列工具条摘要由 `Repaint` 更新：`Lang.P("window.queue.summary", count, "{count} step", "{count} steps")` +（已选 >0 时）`" · " + Lang.P("window.queue.selected_count", selected, "{count} selected", "{count} selected")` +（lanes>1 时）`" · " + Lang.P("window.queue.lane_count", lanes, "{count} lane", "{count} lanes")`。新增 key 须同步 en/zh。

**空队列态（F0，W1000×700；构建自动展开）**

```
┌─ 动作队列 ────────────────────────────────────────────────────────────────────────┐
│ 动作队列                    [简体中文 ▾]  [■ 开始队列]  [关闭]                      │
├───────────────────────────────────────────────────────────────────────────────────┤
│ 队列  0 个步骤             [队列：未保存 ▾]        [并行：关闭]  [移除已完成 (禁用+tooltip)] │
│ ┌───────────────────────────────────────────────────────────────────────────────┐ │
│ │                              队列还是空的                                      │ │
│ │        在下方「构建步骤」里选好技能和行动，再点「添加步骤」。                    │ │
│ │                          [ 添加第一步 ]（滚动/聚焦到下方"技能"选择器）          │ │
│ └───────────────────────────────────────────────────────────────────────────────┘ │
│ ▴ 构建步骤   [● 添加步骤][计划物品][已保存队列]                      逐步构建，… │
│   ┌ 1 做什么 ─────────────────────────────────────────────────────────────────┐ │
│   │ 技能 [砍伐 ▾]   目标 [选择要做什么 ▾]   [使用我当前正在做的事]              │ │
│   │ 2 做到什么条件                                                             │ │
│   │ 直到 [自停止 ▾] …                                        [✓ 添加步骤]      │ │
│   └────────────────────────────────────────────────────────────────────────────┘ │
│ ▸ 队列行为   空闲：无 · 停止：由步骤决定 · 之后：无 · 重新开始：关                 │
├───────────────────────────────────────────────────────────────────────────────────┤
│ 状态栏                                                                            │
└───────────────────────────────────────────────────────────────────────────────────┘
```

- 空队列时隐藏 Tree 与行操作条（用空状态块占位，避免空表头/空网格）；"移除已完成"禁用并带 tooltip；顶部"开始队列"在 0 步时保持现有可用性/提示逻辑（`Queue.Start` 行为不变）。
- 空状态块内文案：标题用新 key `window.queue.empty_title`（zh "队列还是空的" / en "The queue is empty"）；正文更新现有 `window.queue.empty` 的 zh/en 值（"在上方"→"在下方「构建步骤」里" / "under Build steps below"）；引导按钮 `window.queue.add_first_step`（"添加第一步"/"Add the first step"），点击仅聚焦/滚动到下方表单的"技能"选择器，不弹窗。

**展开的构建步骤（F4 编辑中；表单动作条固定在表单底部）**

```
│ ▴ 构建步骤   [● 添加步骤][计划物品][已保存队列]                                  逐步构建，… │
│ ┌────────────────────────────────────────────────────────────────────────────────────────────┐ │
│ │ ▌ 正在编辑第 2 步 · 生火：橡木原木                                          [取消编辑]        │ │
│ │ 1  做什么                                                                                    │ │
│ │   技能 [生火 ▾]    目标 [橡木原木 ▾]     [使用我当前正在做的事]                              │ │
│ │ 2  做到什么条件                                                                              │ │
│ │   直到  [等级 ▾]  [生火 ▾] 达到 [ 10 ]                         ☐ 或条件（勾选后展开或条件行）  │ │
│ │   ── 仅当（可选） ────────────────────────────────────────────────────────────────────────    │ │
│ │   ☐ 仅当 [等级 ▾] [技能 ▾] [ 10 ]   仅当满足时才执行本步骤（说明/tooltip 完整）              │ │
│ │                                                                                              │ │
│ │ ───────────────────────────────────────────────────────────────────────────────────────────  │ │
│ │                                               [取消编辑]   [✓ 保存步骤 2]（Accent 主按钮）    │ │
│ └────────────────────────────────────────────────────────────────────────────────────────────┘ │
```

- 表单主体高度超过可用高度时放入 `ScrollContainer`，底部动作条固定在滚动区之外；非编辑态动作条为 `[添加步骤]`（Accent 实心，表单唯一主按钮）。
- 编辑横幅使用 `Style.Row(true)` 同款视觉（Card 底 + Accent 边/左边条）或 `Style.Box(Style.AccentDim, 5, Style.Accent, 1, 14, 7)`；横幅文本含步骤序号与 `Queue.Shown(step)`；不引入弹窗。
- 编辑中：页签（除当前"添加步骤"）、语言下拉、"添加步骤"入口禁用并带 tooltip 说明；保存/取消后恢复。**这是行为收紧**：编辑中不可切页/切语言/重复进入编辑，若实现后与既有测试冲突，降级为"切页不丢编辑态但显示横幅"，并记录到 §3.13 风险表。

**更窄宽度（W860，示意同一状态）**

```
┌─ 动作队列 ─────────────────────────────────────────────── 860 ─┐
│ 动作队列                                [简体中文 ▾] [■ 开始队列] [关闭] │  副标题隐藏（tooltip 保留）
│ 队列  3 个步骤 · 已选 0    [队列：未保存 ▾]                                │
│ [并行：关闭]  [移除已完成 (1)]                    ← 换到第二行              │
│ ┌───────────────────────────────────────────────────────────────┐ │
│ │ #    执行              直到               状态        时间     │ │  <900：Time 列隐藏或 ≥84px
│ │ ▶ 1  砍伐：橡树        …                   ▶ 运行中            │ │  其余列按剩余宽分配
│ │   2  生火：橡木原木    …                   … 等待              │ │
│ └───────────────────────────────────────────────────────────────┘ │
│ 所选步骤：第 2 步 · 生火…                                              │
│ [上移][下移][▶ 从此处运行][编辑][移除]                                 │
│ [全部移除…]                                       ← 换行到第二行        │
│ ▸ 构建步骤   [＋ 添加步骤][计划物品][已保存队列]                        │
│ ▸ 队列行为   空闲：无 · 停止：由步骤决定 …  （摘要可两行）               │
└─────────────────────────────────────────────────────────────────┘
```

### 3.3 顶栏

- 左：标题（Accent 20，`window.action_queue`）＋副标题（Muted，`window.do_then_then`，ExpandFill；≥1000 显示，<1000 隐藏并保留 `TooltipText`）。
- 右：语言下拉（`_language`；编辑中 `Disabled`，tooltip = 新增 key `window.language_locked_while_editing`，非编辑时恢复原 tooltip）→ 主按钮 `_run`（Good 实心，仅此一个；文案继续用 `window.start_queue`/`window.pause`，QW:3312；可加"■/‖"前缀但须确认不破坏按文本查询的测试）→ `关闭`（中性按钮，`Style.MakeButton` 默认样式；保留 `CloseText`）。
- 为什么：主操作、设置（语言）、退出三者分层；`_quick` 离场给副标题与语言留出空间；窄宽时只隐藏装饰副标题，不隐藏任何操作。
- 风险/影响：`_quick` 只改父容器，`PaintQuick`/`QuickShown` 文本语义不变（Tests.cs:2237 的 `quickAtStart`/`quickChanged` 仍成立）；`_close` 从默认按钮改为中性不改变 `CloseText`。

### 3.4 队列工具条

- 左：`队列` 小标题（Accent 13）＋摘要标签（Muted 13；内容见 §3.2）＋`_quick`（当前队列下拉，最小宽 160、ExpandFill 到可用空间；tooltip 保留 QW:1854-1855；文本 `PaintQuick` 不变）。
- 右：`并行：关闭 / 并行：同时 N 个`（`_side`，文本规则 QW:1651-1658 保留；只有它改变表格结构，必须常驻可见）＋`移除已完成 (N)`（`_removeDone`；禁用时 tooltip `window.remove_finished_none`="没有已完成的步骤"/"No finished steps yet"）。
- 为什么：把"当前是哪个队列、多少步、选了谁、能否并行、能否清理"集中在一行；结构性开关（并行）常驻，全局行为（重新开始）下沉到行为组。
- 长文本：`_quick` 截断时 `TooltipText = 当前选中项全文`；`移除已完成` 带计数。

### 3.5 队列表格

- 保留 `_table`（Tree，5 列，多选）与现有 `ApplyColumns`/分隔条/列宽持久化；默认列宽不变（Until 290、Time 112、# 44、Do≥120、Until≥140、State≥140，QW:1149-1150）。
- 列头（`window.column.*`）保持本地化；zh `时间` 可审校为 `预计时间`/`耗时`（P2-02），en 保持 `Time`（如需避免测试/翻译变更可保留）。
- 行渲染（在 `Repaint` QW:3265-3304 基础上）：
  - col0：序号；当前行显示"▶ "前缀（非颜色标记）。
  - col1/col2：保持图标 18px + `Queue.Shown(step)` / `step.Goal`；单元格 tooltip 为原文（现有 QW:3291-3294）。
  - col3 状态：按 §3.5 状态矩阵生成 `state` 文本与颜色；空状态 → `"—"`（Muted）；缺料告警保留现有"替换状态文本/tooltip 补充"逻辑（QW:3282-3288），并强制前缀 `"! "`；颜色叠加前缀符号，不只靠颜色。前缀符号属于表现层，不改 `step.State` 字符串，不新增硬编码英文词。
  - col4：`TimeOf(step)`，当前行 Good、其余 Muted，右对齐；tooltip 保留。
  - 当前行底色 `new Color(Style.GoodDim, 0.55f)` 保留（QW:3302-3303），叠加 ▶ 前缀；运行中若当前行不在可视区，滚动到当前行（`_table.ScrollToItem` 等价 API 以 Godot 4.8 为准）或按 P2-06 在摘要/状态栏提示。**滚动需避免打断用户手动浏览**：仅在运行状态从非当前变为当前、或步骤切换时滚动一次。
- 状态矩阵（设计）：

| 状态来源 | 状态列文本（示意） | 颜色 | 非颜色标记 | 行装饰 |
|---|---|---|---|---|
| `current`（运行中且 RunState.Running） | 前缀 "▶ " + `step.State` | Good | ▶ | GoodDim×0.55 底色 + col0 "▶" |
| `waiting`（运行中且 RunState.Waiting） | 前缀 "… " + `step.State` | Accent | … | 无 |
| `step.Status == Skipped` | 前缀 "⊘ " + `step.State` | Bad | ⊘ | 无 |
| 缺料（`shortShown`） | 前缀 "! " + warning 文本 | Accent | ! | 无 |
| 有状态/历史但非以上 | `step.State` 或 "last time: …"（现有 `window.last_time`） | Muted（完成可用 Good，保持现有） | 文本本身 | 无 |
| 未运行且无状态/无历史 | `—`（新增 key `window.column.none` 或字面 "—" 不需翻译；建议常量 "—"） | Muted | — | 无 |
| lane 标题行 | `分道 N...`（现有 key `window.lane`/`window.lane_2`） | Accent 加粗/AccentDim 底 | 文本 | 不可选中（若非步骤行） |

- 行操作条（QW:613-634 重排）：
  - `_selectedLabel`：0 选 → `window.selected.none`（"未选择步骤"/"No step selected"）；单选 → `Lang.F("window.selected.step", "Step {number}: {name}", …)`；多选 → `Lang.P("window.selected.count", n, "{count} step selected", "{count} steps selected")`。
  - 按钮顺序保持 `上移 / 下移 / 从此处运行 / 编辑 / 移除`，右侧 spacer + `全部移除…`。
  - 样式：上移/下移/从此处运行/编辑 = 中性；移除 = Bad 描边；全部移除 = Bad 描边（二次确认态可 Bad 实心/加深描边）。
  - 禁用矩阵见 §2.1 P0-08；禁用按钮 tooltip：`window.enable.select_one`（"先在列表中选中一个步骤"/"Select one step in the list first"）、`window.enable.select_any`（"先选中至少一个步骤"）、`window.enable.not_first/last`、`window.enable.no_finished`。
  - `全部移除…`：第一次点击不执行清空，改为按钮文本 `window.confirm.remove_all`（"再次点击确认全部移除（{count} 步）"/"Click again to remove all {count} steps"）并进入确认态（3 秒超时恢复，点击其他按钮/切换选中/按 Esc 取消）；第二次点击才 `Queue.Clear()`，随后状态栏成功消息。复用 `_deletePreset` 的二次确认模式（QW:1774-1791）。**行为变化**，见 §3.13。
- 为什么：把破坏性操作从"一次误点"变为"两步确认"；把 0 选中时不可执行的操作真正禁用并解释原因；让用户始终知道"选了谁/选了没有"。

### 3.6 构建步骤区（页签条 + 可折叠表单）

**页签条（常驻）**：`[添加步骤] [计划物品] [已保存队列]` + 右侧提示（可换行/tooltip）+ 展开/收起按钮；选中态用 AccentDim 底 + Accent 边（同 `Style.Row(true)` 视觉），不再整块 Accent 实心，避免与主按钮混淆。
- 默认展开规则：队列为空（F0）→ 自动展开并选中"添加步骤"，焦点/滚动定位到技能选择器；非空队列 → 默认收起（仅显示页签条）；用户手动展开后保持其选择（不强制收起）；进入编辑（`EditSelected`）→ 强制展开并切到"添加步骤"，同时滚动窗口使表格中被编辑行与编辑横幅同时可见（若高度不足，优先保证横幅与表单动作条可见，表格行由非颜色标记 + 选中态标识）。
- 切换页签不改变队列卡位置与高度（队列卡在上、构建区在下），页面高度差只影响构建区自身（窗口可伸缩，但窗口最小高按当前页计算；`Place()` 现有逻辑在内容变高时自动长高；若当前 `_size` 小于新最小高则取 min，用户拖高后保持）。
- 为什么：渐进披露；默认视线停留在"队列 + 开始"，需要添加时再展开；下方展开不会把队列挤出屏幕。

**"添加步骤"页结构**（替换 QW:333-515 的单行 HBox 排布）
1. **编辑横幅**（仅编辑时）：`Style.Row(true)` 同款容器；文本 `Lang.F("window.edit.banner", "Editing step {number}: {name}", …)`；右侧 `取消编辑` 按钮（复用现有 `window.stop_editing_step_stays_as`/`window.cancel` 之一并在 en/zh 审校）。
2. **1 做什么**：`技能` 标签 + `_skillPick`、`目标` 标签 + `_target`、`_mode` 复选框、`使用我当前正在做的事`（次级按钮，最小宽按内容）。整行用可换行容器（Godot 4 `HFlowContainer` 或手动两行 `HBoxContainer`；二选一，实现以项目 4.8 验证）。
3. **2 做到什么条件**：
   - 主条件字段组：`直到` 标签 + `_untilPick` + 条件字段（amount/item/level/node/event/task/tool/foodSkill 按类型显示，每个字段带短标签或 tooltip）。字段组作为不可拆单元进入可换行容器。
   - `或`：单独一行复选框 `☑ 或条件`（`_orBox`）；勾选后展开或条件子区：每行 `或 #k` 标签 + 条件字段组 + `[－ 删除]`，末尾独立 `[＋ 添加或条件]` 按钮。子区有 8px 上间距与左侧缩进/分隔线，与主条件分组。
   - `仅当`：单独子区（`── 仅当（可选） ──` 小标题或细分隔线）＋ `_ifBox` 复选框 + 条件字段组 + 说明 tooltip（保留现有长说明 key）；不再与主条件字段同一行混排。
4. **表单动作条**（固定于构建区底部，右对齐）：`[取消编辑]`（仅编辑时，次级）`[添加步骤 / 保存步骤 N]`（Accent 实心，表单唯一主按钮；文案沿用 `window.add_step` 与 `window.save_step`（"Save step {number}"，QW:3084，`Lang.F` 占位 `{number}`））。同时更新 `window.shows_selected_step_form_above`（"form above"→"form in Build steps below"）与 `window.editing_step_change_above_press`（"change it above"→"change it below/in Build steps"）的 en/zh 文案。
- 控件宽度策略：所有固定 `CustomMinimumSize.X` 从"行内硬编码"改为"字段组最小宽 + ExpandFill/换行"；建议下限：技能 150、目标 220、untilPick 200、amount 110、item 180、level 140、task/tool 220、food 120；仅作为窄宽换行阈值，最终以 `audit` 在 W1000/W860 × zh/en 全条件类型下 0 越界为准。
- 不改业务：字段控件本身（`_skillPick` 等）、事件绑定、`AddStep`/`EditSelected`/`EndEdit` 逻辑保持；只改父容器、可见性与样式。`_cancelEdit` 移动父容器但仍为同一 Button 字段，`_addButton` 文本逻辑保留（QW:3084）。
- 编辑态展示逻辑（与 P0-07 对齐）：编辑横幅常驻；被编辑行 Tree 选中 + col0 "✎ N" 非颜色标记；保存=动作条主按钮；取消=横幅按钮；语言下拉/其他页签/添加步骤入口在编辑中禁用并带 tooltip；保存后清除横幅与标记、按钮恢复"添加步骤"、焦点回到队列表被编辑行；取消后清除横幅与标记、状态栏显示未更改（QW:431 现有 `window.nothing_was_changed`）。

### 3.7 计划物品页

- 保持 `BuildPlanForm` 的控件与字段（`planKind, planAmount, planPick, planLanePick, _planAll, _planSkip, _planSell, _planTable, _planNote, _planAdd`）。
- 重排：
  1. 目标行（可换行）：`制作` 标签 + `_planKind` + `_planAmount` + `of` + `_planPick`（ExpandFill，截断带 tooltip）；多道时 `_planLanePick` 带标签。
  2. 选项组：`_planAll/_planSkip/_planSell` 三条各占一行或两列流式排布（含现有长 tooltip），不再一行三连。
  3. 表格：空计划（`Steps.Count + Covered.Count == 0`）显示空状态块（"先在上面选择要制作什么，计划会在这里列出步骤。"/新增 key `window.plan.empty`），不渲染空表头/空 Tree；有数据时保持 4 列与行数（不加装饰行）。
  4. 说明 `_planNote`：`AutowrapMode = WordSmart` 全宽完整显示 + tooltip 同步全文；en 文案保留 "step" 子串（Tests.cs:4373）。
  5. 动作条：`_planAdd` 为 Accent 实心，放在表单动作条最右（与步骤表单一致）。
- 为什么/风险：选项长说明与计划说明是"计划推算"可理解性的关键，不能被单行截断；行数不变确保 `plRows == Steps + Covered` 与 `PlanNote` 断言通过；空表换空态块不影响空计划时行数 0 的断言。

### 3.8 已保存队列页

- 重排：
  1. 名称行：`名称` 标签 + `_presetName`（ExpandFill，最小宽 200，MaxLength 40 不变）+ `保存`（Accent 实心）+ `保存所选`（次级按钮，tooltip 保留 QW:789）。
  2. 提示行：整行全宽、自动换行（替代 ExpandFill ClipText），含快捷键/保存所选说明。
  3. 表格 `_presetTable`：保持 3 列与行数（行 == 已保存队列数）；空列表用空状态块（标题 + "在上方输入名称并保存" + 下一步提示）替代 Tree 内空行；当前载入行前缀 "● " + Accent 文本，保留 `(loaded)`/`(loaded, changed since)` 后缀（QW:1738）与 `*` 语义（QW:1850-1852）。
  4. 队列操作行（可换行）：`[载入]`（次级）`[删除]`（Bad 描边；二次点击确认，确认态：按钮文本变化 + Bad 实心/加深，3 秒超时恢复，tooltip 保留）`┃` `[复制分享码]` `[导入]` + `_code`（ExpandFill，最小宽 180）。提示 `To switch quickly, use the list at the top of the window.` 文案随 `_quick` 新位置审校（"list at the top of the window"仍成立：工具条在窗口上部）。
  5. 禁用：未选中保存队列行时 载入/删除/复制 禁用并带 tooltip（若现有实现允许点击后提示，改为禁用并列 P1-05；行为收紧需记入风险表）。
- 风险：`Tests.cs:2237` 中 `savedThird`、`quickAtStart`、`quickChanged` 与已保存列表的交互需回归；空态块不写入 Tree，保证空列表时行数为 0。

### 3.9 队列行为组（空闲动作 / 停止条件 / 后续动作）

- 位置：队列卡下方、构建步骤页签条之后（P0-01 顺序）；默认折叠；折叠行常驻摘要。
- 折叠摘要（例）：`▸ 队列行为   空闲：无 · 停止：由步骤决定 · 之后：无 · 重新开始：关`；当某项为非默认（空闲技能/目标任一非空、停止条件类型非 null、`_thenPick` 非"无"、`_repeat` 开启）时，该项用 Accent 文本并前缀 "● "（非颜色可辨）。摘要由 `PaintRoom` 或新 `PaintBehaviour` 在与开关/选择器变化相同的刷新路径里更新（`Repaint` 末尾，QW:3312-3320 附近）。
- 展开后三组（自上而下，每组有分组标题、字段标签与换行）：
  1. **空闲时做什么**：`当队列等待或结束时执行` 标签 + `_idleSkill`（带"技能"标签）+ `_idleTarget`（带"目标"标签，ExpandFill，截断带 tooltip）+ `使用我当前正在做的事`（次级）+ `_idleState`（保留现有可见性/颜色与文本 `window.idle_action`，QW:2260-2262）；其下 `_idleAlways`、`_gameCreate` 各占一行（带现有长 tooltip），不再间隔 24 挤在一行。
  2. **整个队列的停止条件**：`_stopPick`（250→最小 200）+ 条件字段组另起一行/换行（amount/item/level/task/`_stopTiming` 各带标签或 tooltip）；`_stopTiming` 仅在类型非空时可见（QW:1436-1455）的规则保留。
  3. **队列结束后**：`_thenPick`（ExpandFill，截断带当前选中项全文 tooltip＋保留解释性 tooltip）+ `结束时重新开始` 切换按钮（`_repeat`，文本含"关闭/开启"状态）+ `_laneRepeats`（仅多道显示）带分组标签；`_thenEquip` 等条件控件保留现有逻辑。
- 顺序与方位词：空闲动作组在停止条件组之上、结束后续行组在最下，因此 `window.idle_action_above_also_runs` 的 "the idle action above" 与 `window.saved_queue_start_from_first` 的 "its own stop above / the idle action above" 仍成立；若实现时调整组内顺序，必须同步改写这两条 en/zh 文案（P2-02 核对）。
- 为什么：三组开关只在少数场景使用，却占据队列卡下半部并把"当前队列"变成混合面板；折叠 + 摘要让默认视图干净，同时非默认设置不会被"藏起来看不见"。
- 风险：`PaintRoom`（QW:1651-1664）中 `_side` 的可见性依赖 `room>1 && !LaneMode`，移动容器后仍要保证；`_repeat` 移入行为组后 `PaintRoom`/`Repaint` 对 pressed 样式的设置不变；`StatusShown`/`ThenShown`/`IdleShown`/`StopShown` 等钩子读的是控件值，不受父容器影响；若折叠组让控件 `Visible=false`，钩子若以 `Visible` 判断显示状态（如 `StopTimingShown` 检查 `_stopTiming.Visible`）会变化——**实现时折叠用容器可见性而非逐控件 Visible，或让钩子语义只依赖内部控件，实现后核对 `StopTimingShown`、`ModeShown`、`KeepShown` 等依赖 `.Visible` 的钩子**。

### 3.10 状态栏（反馈）

- 结构：页脚 `Style.Sidebar` 内 `[语义图标 Label（前缀）] [消息 Label]`；`_status` 仍是消息 Label 字段，文本保持纯消息（`Say` 写入原文），避免改变 `StatusText`/`StatusShown` 语义；新增 `Say(tone, text)` 或内部 `_statusTone` 控制图标/颜色：成功 "✓"+Good，警告 "!"+Accent，错误 "×"+Bad，信息 "•"+Muted（符号为表现层常量，不翻译）。
- `_status.AutowrapMode = WordSmart`，`CustomMinimumSize.Y` 至少一行高，随文本长高到内容所需（不设单行上限）；`TooltipText` 仍为全文；窗口高度由 `Place()` 吸收（内容变高则窗口长高，直到视口策略 P1-02）。
- 保留 `Say` 的所有现有文案与调用点（QW:3217 及各处）；仅在需要语义分类的调用点传入 tone（或按调用点分组），不改文案 key。
- 为什么：状态栏是唯一反馈通道，必须完整可读且能区分成功/失败；用独立前缀节点避免破坏纯文本断言。

### 3.11 窄宽度与长文本策略

- 断点（按面板宽度）：

| 宽度 | 顶栏 | 工具条 | 表格 | 表单/页签 | 行为组 |
|---|---|---|---|---|---|
| ≥1000 | 全显 | 单行 | 5 列，Time 112，Until 默认 290 | 字段组自然流式换行 | 单行摘要 |
| 900–999 | 副标题隐藏（保留 tooltip） | 右侧按钮可换第二行 | Time 隐藏（ApplyColumns 按可用宽分配 4 列；Do≥120、Until≥200、State≥120），行 tooltip 仍给状态/时间数据 | 字段组换行；控件最小宽降低但 ≥160 | 摘要两行 |
| 860–899 | 同上 | 同上 | Until ≤240，其余同上 | 控件宽度=min(设计值, 可用宽) | 摘要两行 |
| <860 | 不允许（`CustomMinimumSize = (860, 620)` 为下限） | | | | |

- 实现落点：`Panel.CustomMinimumSize` 改 (860, 620)（QW:222）；`ApplyColumns`（QW:1160-1183）增加按 `_table.Size.X` 的隐藏/压缩 Time 列分支（运行时隐藏，不写入 `queue-window.json` 的 Do/Until 持久化；`ReadLayout` 逻辑不变）；顶栏副标题按可用宽隐藏（容器自动即可）；工具条/表单/操作条/行为组使用可换行容器（Godot 4 `HFlowContainer` 或两行 `HBoxContainer` 手动分档，二选一，实现时验证）。
- 视口小于内容最小高（V1280）：表单主体进 `ScrollContainer`（动作条固定在滚动容器外，始终可见）；`Place()` 可将显示尺寸夹到 `area` 并把夹取结果只用于当次显示（不写回 `_size`），或至少保证窗口顶部/底部可见且所有操作可滚动到达——两者择一，以 P1-02 探针 0 越界为准。
- 长文本规则：关键标签换行优先；选择器（OptionButton）选中项截断必须带完整 tooltip；Tree 数据列省略号 + 完整 tooltip（现有机制保留）；新增/修改的 Label 一律 `AutowrapMode = WordSmart`，不再使用 `ClipText`（装饰性副标题除外，且必须带 tooltip）。

### 3.12 实施步骤与文件范围（小步、可回滚）

允许改动：`Mods/ActionQueue/QueueWindow.cs`、`Mods/ActionQueue/QueueWindowList.cs`（仅当分栏/菜单辅助需要）、`Mods/ActionQueue/lang/en.json`、`Mods/ActionQueue/lang/zh-CN.json`；`Dev/TestHarness/Tests.cs` 仅新增用例或经 lead 批准的断言同步；`Mods/CheatMenu/Style.cs` 仅新增函数/常量（不改既有颜色/主题值，避免波及 CheatMenu 与 Mods 窗口）。不改 `Queue.cs`/`Planner.cs`/`Share.cs` 等业务逻辑；不改 `Preview.cs`（`_skillPick` 反射依赖必须保留；如确需改种子，先征得 lead 同意）。

建议顺序（每步可单独 revert、每步后跑 TestHarness）：
1. **先建测量**：验收探针（矩形/最小尺寸/ClipText/tooltip/按钮样式清单）＋截图脚本＋`FitQueue` 缩放记录；对当前 HEAD 产出基线报告（预期命中：多处溢出/截断/可点击但禁用缺失）。不改 UI。
2. **布局骨架**：队列卡上移到构建区之上；构建区改为"常驻页签条＋可折叠表单"；`_quick` 移入工具条；`_repeat` 与空闲/停止/之后移入可折叠"队列行为"；顶栏去掉 `_quick`、副标题保 tooltip。保持所有控件字段与钩子，跑测试。
3. **按钮与视觉层级**：Good 只留 `_run`；`_addButton/_planAdd/save` 改 Accent 实心；tabs 选中态改 Accent 描边/底；危险操作（移除/全部移除/删除）Bad 样式；`全部移除` 二次确认；禁用矩阵（编辑/移除/上移/下移/移除已完成/全部移除）＋原因 tooltip；`_selectedLabel` 文案。
4. **状态列与行**：空状态 "—"；非颜色前缀；当前行 ▶ 标记 + 可选自动滚动；col0 序号在当前行前缀 ▶。
5. **表单与两个次级页**：字段标签与可换行字段组；`或`/`仅当` 子区；表单动作条（主按钮 Accent、取消并排）；编辑横幅 + 非颜色行标记 + 语言/页签锁定说明；计划/已保存页空态块、`_planNote` 换行、选项/操作行分行；表格空态用外部空状态块（不向 Tree 加行）。
6. **宽窄适配**：降最小宽到 860；`ApplyColumns` 窄宽分支；各容器换行；视口夹取/表单滚动（P1-01、P1-02）。
7. **反馈与文案**：状态栏前缀节点 + 换行；`window.queue.empty`、`window.shows_selected_step_form_above`、`window.build_queue_below_type_name`、`window.editing_step_change_above_press`、`window.section.queue`、`window.section.until`、新增 key 的 en/zh 文案；`AddStep` 的 "Loadout:/Equip:" 改 `Lang.F`；语言一致性静态脚本/测试。
8. **收尾**：对比度/焦点（不改共享 token 时用局部 `AddThemeColorOverride`/`AddThemeStyleboxOverride`）；性能计时；全文证据归档。

### 3.13 上下游影响与风险

| # | 变更 | 影响的调用方/依赖 | 风险 | 缓解与验收 |
|---|---|---|---|---|
| 1 | 控件父容器搬迁（`_quick`、`_cancelEdit`、`_repeat`、tabs 等） | `Preview.cs:155-161` 反射 `_skillPick`；§1.8 公开钩子；`Paint*` 方法里的路径假设 | 重命名/删除字段破坏预览种子或钩子 | 保持全部字段名、类型与公开成员签名；`_skillPick` 不动；实现前重新生成 public 清单逐项对照；预览三张截图作为 P0-10 证据 |
| 2 | 0 选中时禁用 编辑/移除/上移/下移；未选保存行时禁用载入/删除/复制 | 现有"点击后写状态栏提示"的行为（QW:3175-3180、QW:3217）与可能的测试断言 | 依赖"点击产生提示"的测试失败 | 先 grep Tests.cs 中对应断言；如存在，保留点击路径或经 lead 批准同步用例并在 PR 说明；不削弱断言 |
| 3 | `全部移除` 二次确认 | 现有 `Queue.Clear()` 调用路径（QW:633）与可能的测试 | 行为变化：一次点击不再清空；测试/用户预期变化 | 采用与 `_deletePreset`（QW:1774-1791）一致的 3 秒确认态 + 其他操作取消；新增 `PressRemoveAllConfirm` 测试钩子（新增不破坏既有）；P0-08 验证 |
| 4 | 空队列隐藏 Tree＋行操作条、空态块取代空表 | `RowName/RowHasIcon`（空队列返回默认值）、`Tests.cs:4252`（窗口在屏幕内）、测试遍历 StepRows | 若测试直接检查 Tree 可见性/表头文本可能失败；空态块若加入 Tree 会改变行数 | 空态块放在 Tree 之外；Tree 只 `Visible=false`，不删除；核对 `StepRows` 过滤逻辑与 `RowName/RowHasIcon` 默认分支 |
| 5 | 已保存/计划空态块取代"Nothing saved yet"行 | `PaintSaved`（QW:1726-1755）、`Tests.cs:2237` 的 `savedThird`/空态相关断言、`Tests.cs:4373` 行数断言 | 若测试从 Tree 行读取空态文本会失败；行数变化 | 空态块不入 Tree；保留空态 key 语义（`window.nothing_saved_yet` 等）在块内显示；实现后核对 `savedButAtStart` 等测试内部取值来源（先读 Tests.cs:2170-2240）再定 |
| 6 | 状态列 "—" 占位、前缀符号、当前行 ▶、滚动定位 | `Repaint`（QW:3265-3304）、测试读取行文本（如 `RowName`）、状态内部字符串 | 若测试断言 col3 文本等于 `step.State` 或空串会失败；`step.State` 已包含本地化文本时不重复前缀 | 前缀只在表现层拼接；实现前 grep Tests.cs 中 col3/State 文本断言；空态 "—" 为新常量，不改 `step.State`；滚动仅在步骤切换时触发 |
| 7 | 队列行为折叠组（空闲/停止/之后/重新开始） | `PaintRoom`（QW:1651-1664）、`StopTimingShown`/`ModeShown`/`KeepShown` 等依赖 `.Visible` 的钩子、`Tests.cs:429-441`/`488-672`/`1124-1234` | 折叠容器隐藏子控件导致依赖 `.Visible` 的钩子返回值变化（如 `StopTaskShown` 检查 `_stopTask.Control.Visible`） | 折叠态用整体容器可见性控制，但被钩子查询的控件在展开逻辑上仍按原规则设 `Visible`；实现后逐项跑钩子断言；必要时在折叠时仅隐藏容器而不隐藏其子项 |
| 8 | Good→Accent 样式调整、按钮样式局部覆盖 | `Style.cs` 被 `CheatMenu` 链接（ActionQueue.csproj:21）；CheatMenu/Mods 窗口截图 | 修改共享 `Style.cs` 的颜色/Button 主题会改变 CheatMenu/Mods 窗口外观 | 只新增函数/常量或在 QueueWindow 内 `AddThemeStyleboxOverride`；不改 Style.cs 既有 token 值（Style:11-24）与主题方法（Style:58-73）；CheatMenu/Mods 截图对照 |
| 9 | 最小尺寸改 860、列宽/列隐藏逻辑改 `ApplyColumns` | `Place()`（QW:1017-1045）、`queue-window.json` 的 `Do/Until` 持久化（QW:1112-1143）、`ApplyColumns`（QW:1160-1183） | 内容最小宽 >860 时窗口仍被顶宽；隐藏列若写入持久化会污染列宽；旧布局文件 `_doWidth/_untilWidth` 夹取逻辑 | 先完成换行再降最小宽；隐藏列只影响运行时，不写回文件；P0-06/P1-01/P2-04 验证；旧配置三态启动 |
| 10 | 状态栏换行 + 语义前缀节点 | `Say`（QW:3217）、`StatusText`/`StatusShown` 读取 `_status.Text`、QW:430-432 等处的状态文案 | 前缀若拼进 `_status.Text` 会改变测试读到的文本；多行高度改变窗口最小高 | 前缀用独立子 Label/图标；`_status.Text` 保持纯消息；核对依赖状态文本的测试；`Place()` 吸收高度变化，P1-02 覆盖小视口 |
| 11 | 文案修改（`window.queue.empty`、`window.shows_selected_step_form_above`、`window.build_queue_below_type_name`、`window.editing_step_change_above_press`、`window.section.queue/until`、新增 key）、`AddStep` 硬编码前缀 | `Tests.cs:4373`（`PlanNote` 含 "step"）、任何按英文文案断言的用例、翻译文件、`_editButton`/`thenLabel`/`_idleAlways` tooltip 与已保存空行文本（QW:603/624/689/1751/3086） | 改了被测试依赖的英文子串或占位符 → 测试失败或翻译回退；zh/en 文案与界面方向矛盾（"在上方"但实际在下方）；漏改含方位词的既有 key | en/zh 同步；保留 `{count}`/`{number}` 等占位符；`PlanNote` en 文案保留 "step"；按 §1.8 的 6 个方位词 key 逐条核对；静态脚本检查 key/占位符对齐；P0-09 与 P2-02 验证 |
| 12 | 编辑中锁定语言/页签/再次进入编辑 | `FillLanguages`/`LanguagePicked`（QW:1372-1377）、`ShowStepForm`/`ShowSavedFace` 钩子、既有编辑测试 | 收紧行为可能让依赖"编辑中切页/切语言"的测试或用户流程失败 | 若测试冲突：语言锁定保留（现状已有），页签切换降级为"允许但保持编辑态并显示横幅"；在 PR 记录最终选择；P0-07 验证 |
| 13 | 预览 `FitQueue` 整窗缩放 | Preview.cs:218-236；验收截图 | 缩放掩盖 1000px 下的溢出/截断，造成"假通过" | 验收必须记录缩放值，<1 即失败；优先在 TestHarness/真实 1000px 窗口截图；`audit` 直接测面板与控件矩形 |
| 14 | 不改业务逻辑但视觉重构可能暴露隐藏耦合 | `QueueWindowList.cs`（`StepRows`/`RowName` 等，行元数据）、`QueueWindow` 的 `_table` 事件（QW:572-575） | 行元数据/选择事件/列重置逻辑被新容器影响（如 `ResetColumns`、分隔条拖动） | 不向 Tree 加行；保留 `SetMetadata` 与 `ResetColumns` 逻辑；拖动分隔条/重置列宽纳入 P0-06 探针场景（一次手动回归）；TestHarness 全量回归 |

### 3.14 明确不做（防止范围蔓延）

- 不引入新弹窗/确认对话框（二次确认在按钮内完成，沿用 `_deletePreset` 模式）。
- 不改队列执行/计划推算/分享码/存档等业务逻辑与数据格式（`queue-window.json` 键名不变）。
- 不新增第三方库、不改主题整体色板（`Style.cs` 既有 token 值不动）、不新增美术资源。
- 不重写 Tree 为自绘列表（保留现有列宽/分隔条/多选/右键菜单机制）。
- 不在本任务里运行构建或修改除本文档之外的文件。

---

## 4. 外部调研（简短）

- **本次环境限制**：`web_search` 工具不可用（调用返回 HTTP 401，搜索服务拒绝）；`web_fetch` 成功访问 Godot 官方 Containers 文档 <https://docs.godotengine.org/en/stable/tutorials/ui/gui_containers.html>（HTTP 200，但工具返回只含导航未含正文，未逐段引用）。因此下面除该链接外均为通用 UX 原则整理，未附更多外链，不冒充外部查证结果。
- **Godot 容器（据官方文档主题与项目现状）**：`HBoxContainer/VBoxContainer` 自动排列子项、`SizeFlags`（ExpandFill/Fill）决定伸缩；`HFlowContainer` 在空间不足时自动换行；`ScrollContainer` 用于内容超出视口的滚动；`PanelContainer` 提供带 `StyleBox` 的背景/边框分组。这四项正好对应本提案的"字段组换行、表单内部滚动、卡片分组、宽窄断点"，且不需要引入新组件库。使用前由实现方按项目 Godot 4.8 文档核对 API 名与行为（本文不假定仓库存在额外封装）。
- **通用队列/任务列表 UX 原则（通行设计知识，非本次外部检索结论）**：
  1. **单一主操作**：主操作实心强调色、次操作中性、破坏性操作危险色且带确认/撤销——对应 P0-02/P0-08。
  2. **渐进披露**：低频设置默认折叠、折叠时摘要常显当前非默认值——对应 P1-06。
  3. **空状态三要素**：说明为空、给出下一步、提供可操作入口（避免空表/空白）——对应 P0-03、P1-04、P1-05。
  4. **状态不只靠颜色**（WCAG 2.1 SC 1.4.1 Use of Color；正文对比度 SC 1.4.3 ≥4.5:1）：文本＋符号＋颜色三通道——对应 P0-08、P2-01。
  5. **错误预防**（Nielsen 启发式 #5）：破坏性操作二次确认——对应 P0-08 的"全部移除"。
  6. **对象—操作邻近**：操作条紧跟其作用对象（选中步骤名称＋操作按钮同条），全局操作（全部移除）与单项操作分隔——对应 §3.5。

---

## 附录 A：本文引用的关键事实索引（便于实现阶段核对）

- 面板/尺寸/持久化：QW:222、QW:1017-1045、QW:1112-1143、QW:1149-1150、QW:1160-1205。
- 顶栏：QW:257-290、QW:274-277、QW:279-282、QW:283-288、QW:3312。
- 页签/表单：QW:301-331、QW:333-515、QW:425-432、QW:430-432、QW:473-507、QW:509-515、QW:3084-3086。
- 计划/已保存：QW:715-771、QW:773-832、QW:784-789、QW:816-829、QW:1726-1755、QW:1774-1791、QW:1840-1858。
- 队列卡：QW:519-637、QW:526-548、QW:549-552、QW:554-580、QW:583-611、QW:603、QW:613-634、QW:624、QW:635-637、QW:640-681、QW:685-694（含 QW:689-691）、QW:696-707、QW:1436-1455、QW:1651-1664、QW:1751、QW:3086、QW:3175-3213、QW:3250-3264、QW:3265-3304、QW:3312-3320。
- 样式/语言：Style:11-24、Style:26-34、Style:37-42、Style:45-46、Style:49-56、Style:58-73、Style:113-127、Style:161-162；Lang.cs:62-68、Lang.cs:93；lang/zh-CN.json、lang/en.json。
- 预览/测试：Preview.cs:148-162、Preview.cs:218-236、Tests.cs:152、Tests.cs:180-184、Tests.cs:429-441、Tests.cs:488-672、Tests.cs:966-984、Tests.cs:1124-1234、Tests.cs:2237、Tests.cs:2418、Tests.cs:4252、Tests.cs:4373。

## 附录 B：待实现阶段补充的证据清单（本文未产出）

- `audit` 探针基线报告（当前 HEAD 的越界/裁切/禁用矩阵/最小尺寸/FitQueue 缩放值）与重构后对比。
- SC-P0-01～SC-P0-10、SC-P1-01～SC-P1-09 截图与日志。
- 构建与 TestHarness 全量运行的命令及原始输出（含失败原文）。
- i18n 静态检查脚本输出（key 对称差、占位符差异、字面量扫描）。
- 旧 `queue-window.json` 兼容性启动记录、CheatMenu/Mods 窗口截图对照。
