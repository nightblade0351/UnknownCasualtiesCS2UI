# CSTCU

> **AI 生成内容声明 / AI-Generated Content Notice**：本仓库的**代码、界面文案、文档与提交内容包含 AI 生成或 AI 辅助修改**的内容。详情、人工审核范围与使用提醒见 [AI_GENERATED_CONTENT.md](AI_GENERATED_CONTENT.md)。

> BepInEx 5 插件 · 游戏版本 Casualties Unknown V1.1.0 · 插件 GUID `com.everywhere.unknowncasualties.cs2ui` · 当前版本 0.2.2
>
> 项目名已从 `UnknownCasualtiesCS2UI` 改为 **CSTCU**：插件显示名、DLL 文件名（`CSTCU.dll`）、安装目录（`BepInEx\plugins\CSTCU\`）、制作人员页与文档均已改名。为避免旧配置失效，插件 GUID（`com.everywhere.unknowncasualties.cs2ui`）和配置文件路径保持不变；仓库目录名暂时保留 `UnknownCasualtiesCS2UI`。

把《Casualties Unknown》原有的主菜单换成 Counter-Strike 2 布局的界面。当前版本使用**游戏原版 2D 美术**（坐姿 EXP + 洞口睡袋背景），不启用 3D 舞台；联机页在保留本模组顶栏的前提下，通过反射映射 `Together / CasualtiesMP`（修饰版 v5.5.9）原有的按钮、列表、规则与设置项。

![总览](media/showcase.png)

## 发布版说明

**0.2.2 更新**：
- 商城说明渲染：清理 Nexus 描述里混入的 BBCode、HTML 标签、`<br />`、HTML 实体与 Markdown 残留（修复 CSTCU 等模组的说明显示成源码的问题）；
- 首启音乐盒：修复全新电脑/全新设置下 CSTCUMB 设置被原版重建导致误报“未安装该模组”；保留插件实例检测并自动补注入/恢复选曲与音量；
- 商城下载量：修复首次启动全部显示 0；后台刷新改走 Nexus v2 GraphQL，请求串行+重试，缓存合并保留下载量，不再用 v1 的 0 覆盖；
- 主机联机：启动服务器后不再被 Together 自动弹出的 Stock 角色页/设置页带偏，避免误播角色选择音乐；主机点新手教程直接进入原版教程/沙盒世界；首次教程提示允许主机开始教程；
- 客机选角返回：拦截原生联机主菜单/设置界面，避免选完角色后短暂闪现原版设置界面；
- 更新弹窗：修饰版原生更新界面直接覆盖在 CSTCU 上，不再整页替换；
- 踢出玩家：修复 `knetid` 玩家 ID 解析，主机/管理员玩家列表行右侧现在正常显示封禁、踢出、信任按钮；
- 开始页：预设卡片简介字号放大并支持独立上下滚动；修复拖动左侧难度滑块时右侧预设滚动条反复闪烁；
- 模组设置：CuSaveManager 改为直接打开完整原生存档管理界面；补全英文 Back 按钮与 Music Box 标题；
- 本版代码、界面文案与文档仍包含 AI 生成内容，详见 [AI_GENERATED_CONTENT.md](AI_GENERATED_CONTENT.md)。

**0.2.1 更新**：模组列表新增禁用/启用（`.disabled` 后缀）与彻底删除（含确认窗、残留清理）；资料页新增信任/封禁入口；皮肤槽改为打开 Together 皮肤图形界面；聊天预览尺寸对齐实际 HUD；修复英文界面按钮文字溢出与标签重叠；补齐英文界面（存档名、模组操作、商城状态、联机状态等）；移除指定的说明类文案；“音乐盒装备”改为“音乐盒”。本版代码与文档仍包含 AI 生成内容，详见 [AI_GENERATED_CONTENT.md](AI_GENERATED_CONTENT.md)。

**0.2.1 更新**：模组列表新增禁用/启用（`.disabled` 后缀）与彻底删除（含确认窗、残留清理）；资料页新增信任/封禁入口；皮肤槽改为打开 Together 皮肤图形界面；聊天预览尺寸对齐实际 HUD；修复英文界面按钮文字溢出与标签重叠；补齐英文界面（存档名、模组操作、商城状态、联机状态等）；移除指定的说明类文案；“音乐盒装备”改为“音乐盒”。本版代码与文档仍包含 AI 生成内容，详见 [AI_GENERATED_CONTENT.md](AI_GENERATED_CONTENT.md)。

- 适用：**Casualties Unknown V1.1.0** + Together **官方版 5.5.11** / 修饰版 **5.5.9-Coop1**。
- 安装：下载 [Releases](../../releases) 里的 `CSTCU.dll`，放到 `BepInEx\plugins\CSTCU\CSTCU.dll`（官方版也可直接放 `BepInEx\plugins\CSTCU.dll`），启动游戏即可。
- 已实现：CS2 风格主界面与联机页、难度/预设管理、音乐盒背景与角色、Nexus 商城（10 条分页 + 搜索）、模组列表/设置/CU Mod Manager 检测启动、联机规则预设自动保存、按版本分开的存档列表与联机槽位读取、触屏拖动滚动、官方/修饰双版本适配。
- 已知限制：联机槽位自动启动主机加载、真实触屏硬件、真实第二名玩家踢/封/信任等仍需实机验证；详见 [docs/测试清单.md](docs/测试清单.md)。
- 仓库范围：**不包含** 游戏原版美术/音频、反汇编/反编译参考、用户存档、日志与 API Key。`art/`、`screenshots/`、`obj/`、`_ref/`、`tools/`、`dist/` 已排除；历史轮次里提到的部分编号截图未随仓库发布，本页只保留 `media/` 精选截图。
- **AI 声明**：见 [AI_GENERATED_CONTENT.md](AI_GENERATED_CONTENT.md)。代码含 AI 生成内容，使用前请自行评估并备份存档/配置。

## 精选截图

| 主界面 / 资料 | 商城列表 |
|---|---|
| ![资料](media/profile.png) | ![商城列表](media/store-list.png) |

| 商城详情（更新态） | 原版界面记忆 |
|---|---|
| ![商城详情](media/store-detail.png) | ![原版界面](media/original-ui.png) |

![开始页](media/start.png)

## 第三十一轮（2026-12-28：触屏适配 + 联机预设自动保存）

- **触屏**：
  - `WheelScroller` 增加 `IBeginDrag/IDrag/IEndDrag`：所有滚动列表/弹窗/模组设置/规则/设置/音乐盒/开始页都可用手指拖动滚动（上滑看下面，松手带少量惯性；`snapStep` 列表松手吸附到整行）。
  - `HoverFx` 接受触屏指针点击（不再要求鼠标左键）；按下高亮、抬手清除，避免手指离开后按钮常亮。
  - 滚动条可触控拖动，命中宽度 14→20；Unity Slider / InputField 继续走原生触控事件。
  - 未在真实触屏硬件上手工验证（我这边只做编译与安装）。
- **联机预设**：修复“改完预设退出/切回还是初始”：
  - 选中预设后改规则，0.35 秒后自动写回当前预设并记住 `LastRulePreset`；切换预设前先保存当前预设；离开联机页再强制保存一次。
  - 显式“保存”也更新 `RememberRulePreset`；删除/重置清空。
- **构建**：`60293F1AFE23C91137AFACB9105123C2AEE73A2840652F1F7A10559F0E0B0957`；官方/修饰均已安装，官方已重启。
- **保留**：背景只去“等待画面/加载画面”前缀且保留“来自加载等待画面”；联机槽位可点击读取；存档底部废话已删、显示“第 N 层”；CUMM 1.3.3 已装并识别。

## 第三十轮（2026-12-28：背景文字清理 + 存档层数/底部废话 + 联机槽位可读 + CU Mod Manager 识别）

- **背景选择**：移除“来自加载等待画面”提示，以及所有“等待画面 · … / 加载画面 · 星舱”图注；等待/加载背景图改为铺满缩略图；“原版洞口”图注保留。
- **存档列表**：
  - 删除底部整段说明文字（“单机存档可直接读取……”），列表区向下延伸。
  - 联机存档行去掉“只读”字样/标题，改为可点击；信息里的“第 7”改为“第 7 层”。
  - 单机存档仍走 `LoadRun`（CuSaveManager 旁路；日志已验证位置写回）。
  - 官方版联机槽位：点击后 `TogetherApi.Host()` 启动本机主机，等待 `NetRunning && NetServer` 后反射调用 `SavesystemPatch.TrySelectSlot(slot)` + `CharacterSelectWait.HostBeginLoadRun()`。
  - 修饰版 `.coop` 槽位：启动主机后反射调用 `SaveSlots.StartPreparedSlot(slot)`；旧版 `_session` / `save.sv` / `coop4-*.sv` 保留并走 `LoadRun` 兜底。
  - 失败/超时会 toast；日志关键字 `CSTCU：请求…读取联机槽位` / `读取联机槽位失败`。
- **CU Mod Manager 1.3.3**：已解压到两版游戏目录 `CU Mod Manager\CU Mod Manager.exe`；模组页按钮检测到后点亮，点击需二次确认再启动外部管理器；未安装时置灰。未把外部管理器状态/配置方案反向读入游戏。
- **构建**：`FD5125599C9B917348C295E3B931A400EA9132E6E1166B3B65A6F0F4711515B2`；官方/修饰均已安装；保留 Nexus Key、商城缓存、存档与 CuSaveManager 数据；无 mock。
- **待用户实测**：联机槽位启动主机+反射加载（官方/修饰）、旧版修饰会话 `LoadRun`、CUMM 按钮点亮。测试时若失败请发 `Player.log` 中 `读取联机槽位|读取旧版联机会话|启动主机|CSTCU：请求` 段。

## 第二十九轮（2026-12-27：商城列表空行/“这么少”修复 + 10 行分页滚动加载）

- **空行原因**：Nexus v1 `latest_added`/`trending` 每页固定只返回 10 条，且会带上未公开/隐藏上传者的条目（本次为 1742、1740、1738 等），这些条目 `name`、`summary` 为空，旧代码仍画成 90px 高的整行 → 列表里出现只有作者/版本的“空行”，看起来就是大段空隙。
- **修复**：
  - 列表改用 Nexus **GraphQL v2** 查询：`filter: {gameDomainName: "scavprototype"}, viewUploaderHidden: true`，并兜底跳过空标题；隐藏条目不再出现。
  - **列表底部空白**：视口由“居中 920 高、底部留 130 设计像素”改为向下延伸到页面底部（只留 34 安全边，`anchoredPosition -58 / sizeDelta -184`）；行高 90、间距 92，10 行 + 底部进度/按钮正好撑满一屏（`178`）；加载第 2 批后列表继续铺满到底（`179`），不再有下方大块空白。
  - 每页 10 条；底部显示 `已显示 10 / 944 · 继续向下滚动加载更多` 与“加载更多”按钮。
  - 滚到列表底部附近自动请求下一页（`LoadMore`，按 modId 去重）；失败显示原因 + “重试”；全部加载后显示“已加载全部 N 个模组”。实测加载到第 2 批 20 条（`177`），第 11 行 MP3-Player plus 起为第二页内容；顶部 10 行无空行。
  - “热门”按下载量、最新按创建时间排序；GraphQL 失败时回退 v1（仅 10 条，不再翻页重复）；自定义 API mock 仍走 v1。
- **暂缓/未继续**：按用户要求先只修空行/底部空白；存档分版本列表与 CU Mod Manager 集成暂不推进/验证。当前构建 `82101B61BE7D038871FAD2CC0FA5C2B6BE673579D9AE206B5791BB83F784EAC7`；官方/修饰版均已安装；保留用户 Nexus Key 与商城缓存，无 mock。
- **备注**：`t3` 截图顺带发现商城详情正文 BBCode `[br /]` 未清理（显示为文本）；本轮未改，待下一轮。

## 第二十八轮（2026-12-27：存档列表差异说明 + 界面模式记忆 + 设计快速修复落地）

- **存档列表差异（官方版）**：
  - 我们“继续冒险”读 `persistentDataPath` 根目录的原生 `.sv`；`getSaves` 会解析并**跳过旧版/损坏格式**。当前根目录 6 个 `.sv` 中只有 `784399eb-686e-42ca-b341-c13ea72610e5.sv` 可解析（`SAW-01`，runId 97561，1 条）；`autosave.sv`、`save.sv`、`slot_1..3.sv` 为旧格式，日志报 `Value cannot be null` 被跳过（**不显示，不是丢失**）。
  - CuSaveManager v1.4.0「存档位」是**备份/回档槽位**：共 13 项 = 当前存档 1 + 备份 12（`-1657104883` 10 个联机备份、`68238` 2 个联机备份、`97561` 1 个单人备份）；联机存档 2.7MB 存于 `mp_save`/`mp_saves`，我们的单人读档列表不混入联机与备份。
  - 两边「当前存档」同源（`784399eb...sv` / 运行 ID #97561），因此不是文件不同步；我们只列**可直接读取的单人原生存档**，CuSaveManager 列**备份槽位**。已在读档弹窗加说明：“仅列出可读取的原生存档（旧版/损坏 .sv 已跳过）；CuSaveManager 的备份槽位在它自己的面板管理。”截图 `166`/`167`。
  - 未做：在弹窗内直接读取/还原 CuSaveManager 备份（需调它的还原接口；备份还原后仍走它自己的加载流程）；如需要可改成“备份/回档”入口。
- **界面模式记忆（进地图再退出也会保持）**：
  - 根因：`Cs2UiEnabled` 默认每进程为 true，且切到原版只写原生 `cstcu_enabled`；离开地图后 `BuildMenu` 重建的新菜单 `_modUiDisabled=false`，于是又显示 CSTCU。
  - 修复：新增配置 `[General] EnableCstcuUi`（切换时立即保存）；首次迁移读取原生设置 `cstcu_enabled`；`LoadUiModeOnce` 启动恢复；`BuildMenu` 每次重建都检查当前模式，原版模式直接 `SetModUiEnabled(false,false)` 保持原版 + 恢复条，不再显示 CSTCU。
  - 实测：设原版 → 重启 → 仍是原版 + 恢复条（`168`）→ 点恢复条 → 回到 CSTCU 并写回 true（`169`）。
  - **未手测**：直接进一局地图再退出——CuSaveManager 的当前单人备份没有“读取”按钮（仅 MP 备份可读），未拿 MP 存档做单人测试；退出地图回主菜单走的是同一个 `BuildMenu` 重建入口，理论已覆盖，请进一局确认，若仍回 CSTCU 再查。
- **设计快速修复（P0-3 + 商城/安全区）**：
  - 危险操作二次确认（3 秒内再点才执行，否则自动恢复）：封禁→`确认封禁`、踢出→`确认踢出`、重置规则→`确认重置`、删除预设→`确认删除`；保存预设/删除/重置/信任/踢出/封禁均有 toast；`Esc` 不触发（非模态）。实测空预设点删除出现 toast“先填写或选择预设”、重置一次变“确认重置”并在 3 秒后恢复（`170`/`171`）；封禁/踢出/信任需真实第二名玩家，未实测。
  - 商城详情去重：删除操作栏“下载并安装主文件”，只保留文件行主按钮（更新态 `更新并安装`/普通态 `下载安装`）；更新提示改“可更新至 vX”，meta 不再整行橙色；列表 meta 只把“已装→最新”染色；列表按钮改 `安装…`/`更新…`；任务条加 3px 进度条、完成后“关闭”按钮，完成态只显示“重启后生效”。mock 实测（`173`/`174`/`175`）；修掉列表“已装”重复显示。
  - 安全区对齐 1800：商城 API 设置/刷新/状态、任务条宽 1740、引导卡居中 320；模组页设置按钮与提示、设置页恢复默认与 toast、开始页开始按钮与 toast 右缘 1800；Profile 信任列头 900→880；玩家管理按钮 32 高/14 号。`172` 开始页；商城 `173`。
- **仍待做**：API 弹层顶层模态化（遮罩未盖顶栏/好友栏/聊天）；P1 其余（统一状态组件、规则工具条、模组名/设置搜索、音乐盒点击区、字号/对比度、超宽屏、API 状态语义）；P2；存档弹窗内备份还原入口。
- **构建/状态**：`E6A467F2E21C16AA78CD45C5BEE8048702B470EE88C708A9089769D67BD559C6`；官方/修饰版同哈希；配置默认（`EnableCstcuUi=true`、Key 空、API 默认）；无 `CSTCU_store.json`/mock/测试插件；官方版已重新启动。

## 第二十七轮（2026-12-27：子代理精简废话文案 + 子助理界面审查 + P0 快速修复）

- **子代理 `copy-trimmer`（已完成，只改用户可见文案）**：
  - 改 9 个文件、142 行字符串替换；未改逻辑/布局/坐标/颜色/控件数量/日志/JSON；未碰 README/docs；`build.ps1` Build OK。备份 `%TEMP%\cstcu-copy-backup\src`，完整 diff `%TEMP%\cstcu-copy-final.diff`。
  - 主要精简：I18n 24 个 key（`退出确认/外观/恢复默认/自定义难度保存覆盖复制删除/等待房主`等）；开始页教程/编辑提示；模组设置占位/通用配置/音乐盒说明；联机模式/连接帮助/关于/空态；商城 API 弹层/引导/空态/作业条/按钮；Config 描述；Nexus 401/403/429/安装文案；大逃杀原因。
  - 关键保留：免费账号下载限制、zip-only、7z/rar 手动、下载目录、需重启、API Key 获取 URL、UDP/FRP/7790、20 秒大逃杀自动开局、教程入口、`credits.body`。
  - 例：`保存自定义难度/保存为新难度/覆盖当前配置`→`保存难度/另存为/覆盖保存`；`复制到剪贴板/从剪贴板读取`→`复制难度/读取难度`；`打开 Nexus 模组页`→`Nexus 模组页`；`下载并安装主文件`→`下载安装`/更新态`更新`；`完成（重启后生效）`→`重启后生效`；`MP 模式`→`游戏模式`；`停止服务器→停止`、`连接客户端→加入房间`（仅 Together 语言键缺失时回退）。
  - 已知：英文模式仍有既有中文单语（NexusStore 错误/作业阶段、Gamemode 原因、`成功启动`等）；本次未扩写翻译。`start.edit.valuehint`、`start.saved.hint` 等改写需主代理复核（已保留含义）。
- **子助理 `ui-reviewer`（只读，未改任何文件）**：输出完整审查报告；核心结论：
  - **P0-1 API 设置弹层**：整页发灰/低对比（根因：`_keyDim` 的 HoverFx 默认白色 hover 层叠在面板上）、页面内子层未覆盖顶栏/好友栏/聊天、Esc 直接回首页。
  - **P0-2 中文回退英文**：官方 zh-CN 缺 13 个 `mmct_` 页面键 + 19 个同意项键 + `LobbyTimeoutSeconds`；顶栏/好友栏硬编码 `HOST/CLIENT`；`MP 模式` 缩写；官方聊天/状态英文。
  - **P0-3 危险操作无确认/无反馈**：封禁、踢出、重置规则、删除预设一键执行；无 toast。
  - **P1 重点**：右侧安全区不统一（商城 API 设置右缘距好友栏仅 8px、任务条宽 1620）；商城详情同一文件两个安装入口、版本重复三处；列表“安装/更新”按钮实际只开详情、更新行整行染橙、任务条暴露“4 线程共享分块”；收藏空态/错误/加载各自为政；玩家按钮偏小、Profile 信任列头偏 20px；规则页工具条 9 控件/描述 12px 不换行；模组列表跑马灯截半、本页只读与设置/更新矛盾；模组设置开发术语/英文键、折叠箭头灰色 hover；音乐盒名称在点击区外、滚动条距好友栏 2px；字号 11–13 过低、`#5d686f` 对比度不足；超宽屏/低分辨率固定锚点脱节；`Nexus 已连接` 仅凭有 Key。
  - **快速见效 5 项**：① 官方缺键中文覆盖 + HOST/CLIENT 本地化；② API 弹层真正顶层模态（暗遮罩、Esc/Enter、隐藏聊天/rail）；③ 统一右侧安全区；④ 危险操作确认 + toast；⑤ 商城详情去重 + 列表按钮语义/任务条进度。
  - 完整报告含 P0/P1/P2 逐条改法、统一设计规范（内容区 60..1800/中心 930、二级条 54/20、三级 42/16、字号/颜色/按钮/状态/文案）与复测清单。
- **本轮已落地的 P0 快速修复**：
  1. **官方中文覆盖**（`TogetherApi.L` 前置 `ZhKeys` 表）：13 个资料/空态键 + 19 个 Allow/Sleep/动作键 + `rule_name_LobbyTimeoutSeconds`→`大厅超时（秒）`；Profile/规则/资料 Tab 全中文（`160`/`161`）；顶栏 `主机 · 1 人`、好友栏 `主机/客户端`；官方按钮 `MP 模式`→`游戏模式`。
  2. **API 弹层**：`_keyDim.whiteHover=false` 去掉整屏白色 hover 叠层，面板恢复深色高对比（`162`）；输入框 Enter 保存、Esc 关闭且不再跳回首页（`163`）；`_detailMsg` 等不变。弹层仍是页面内子层（未覆盖顶栏/好友栏/聊天），完整顶层模态列入后续方案。
  3. 文案精简（上）已合入；构建 `Build OK`，官方/修饰版均安装。
- **待确认后实施（未改）**：P0-3 确认弹层/toast；P1-1 全站安全区、P1-2 商城详情单安装入口、P1-3 按钮语义/任务条、P1-4 统一状态组件、P1-5 Profile 列对齐/按钮尺寸、P1-6 规则工具条、P1-7 模组名/tooltip、P1-8 设置搜索/中文键、P1-9 音乐盒点击区、P1-10 字号/对比度；P2 项（官方 MP Gamemodes 替换、聊天 HUD、响应式 ContentRoot 等）。
- **当前状态**：官方版运行中，停在商城无 Key 引导页；最新构建哈希 `3B54BFFB21DD3A35C0D70723669755291EAC725C054EF9B9D006A6DF5347EBDC`；官方/修饰版均已安装；客机需更新同 DLL；配置默认、无 mock/测试状态。

## 第二十六轮（2026-12-27：商城二级横向菜单按联机页样式重做）

- **问题**：上一版商城把“热门/最新/收藏”做成了页内标题旁的小文字按钮，并且进入商城后还重复显示“商城”页标题；用户要求直接照联机页的二级横向菜单样式（整条深蓝底板 + 居中页签 + 选中底板/白字）。
- **修复**：
  - 删除商城页内重复的“商城”标题与旧按钮组。
  - 直接复用联机页同一套 `TabStrip`：`TabStrip.Backdrop(Root, 2, 64f, 54f)` 做整条二级深蓝底板；`TabStrip.Create(Root, {热门,最新,收藏}, _tab, primary=true, -64f, ...)` 做居中横向菜单（字号 20、选中深蓝灰底板+白字、未选中浅灰字、页签间细分隔线、底部亮线、hover 高亮），与联机页“服务器列表/连接/设置/关于”完全同款。
  - 右侧仍在二级菜单同一行放 `API 状态 · 刷新 · API 设置`（小号深蓝按钮），不再占用额外标题行。
  - 详情页：二级菜单左侧显示“返回”（同一底板、同一行高、选中式下划线），右侧保持状态/刷新/API；点返回回到上一层（商城列表或模组列表）。`TabStrip` 的选中态在创建时写死，因此切换后 `RebuildTabs()` 重建页签，保证选中高亮与列表一致（修掉了“点最新/收藏后高亮还在热门”的问题）。
  - 内容区顶从 150px 开始；无 Key 引导卡片、列表行、详情页、API 设置弹层逻辑不变。
- **实测（mock Nexus）**：`154`（热门，选中热门；无“商城”页标题）、`155`（最新，高亮最新）、`156`（收藏，高亮收藏）、`157`（详情，二级菜单左侧“返回”）、`158`（返回后热门高亮且列表为热门顺序）、`159`（最终无 Key 引导页，二级横向菜单同款）。mock 状态/配置已清理，配置恢复默认。
- **当前状态**：官方版运行在商城无 Key 引导页；最新构建哈希 `B0F1587CEE700124EBB9DA6B17E83A835973B949515B83B47BAEE13576B36C0F`；官方版/修饰版均已安装；客机需更新同 DLL。

## 第二十五轮（2026-12-27：官方资料页睡眠/白名单修复、玩家管理（踢出/封禁/信任）、商城界面统一重做）

- **官方版“允许睡眠”/白名单点不动（根因 + 修复）**：
  - 根因：资料页最初按修饰版 API 写（`Together.ProfilePreferences` + `ProfileSleep`），官方 5.5.11 用的是 `Together.ProfileConsent`（`Data` 结构体 + `PlayerPrefs` 的 `KrokoshaMultiplayer_ProfileConsent` + 私有 `Save()`）。所以官方版 `GetProfileActionCount()` 读到 0（白名单 10 项不显示），`SetSleep()` 找不到 `ProfileSleep` 直接 return（睡眠按钮点不动）。
  - 修复：`TogetherApi` 对官方版改走 `ProfileConsent`：反射读写 `_data`、按官方 `Allow` 枚举/每动作可选集合（Standard/Ask/Touch/AskTouch/Amputate）循环、调用私有 `Save()`（写入 PlayerPrefs 并 `PublishLocal`）；官方 `Allow` 文案键单独映射（Always/UnconsciousOnly/InfectedOnly/Never/Prompt）；修饰版仍走 `ProfilePreferences`，未改动。
  - 实测官方版：10 条白名单动作全部显示，各自 `< 值 >` 可循环；`Enable Sleep` 点 Enabled 后高亮切到 Enabled、点 Host Decision 恢复；把 pickup 的 Strangers 从 Always → Unconscious Only → 恢复 Always；测试后已恢复默认设置（`144`–`146`）。
  - 官方版 Trusted/Banned 列表改读 `TrustList.TrustEntry`（name/steamid/notes）与 `BanList.BanEntry`（含 reason）；移除/解除封禁走官方 `Remove`；修饰版沿用字典/`Set(key,null)`。非空列表尚未造数据实测。
- **玩家管理（补官方/修饰版缺失）**：
  - 玩家行（非本地）新增：**信任/取消信任**（两版都有；官方 `TrustList.AddOrUpdate/IsTrusted/Get/Remove`，修饰 `TrustList.IdFor/Set`）；主机/管理员额外显示 **踢出 / 封禁**（调用 `Together.Con.CanExecuteAdminCommands` 判定，执行 `Con.ExecuteCommandAdminNoLog("kick id:<id>" / "ban id:<id>")`，与官方/修饰版自己的控制台命令一致）。
  - 资料页里可移除信任、解除封禁；`MpPlayer` 增加 `playerId/steamId/raw` 供管理使用；`MpBanEntry` 增加 reason/steamId。
  - 说明：**未双开真实客机**实测踢出/封禁/信任（本机只有主机本地玩家，按钮不会出现）；官方/修饰版非空信任/封禁列表也未构造数据实测。当前仍未接入：IP 封禁、封禁原因/信任备注编辑弹窗、Ban/Kick Safety 开关、待准入玩家拒绝。
- **商城界面统一重做（解决文字/按钮抢位置与叠加）**：
  - 页头压缩为一行：`商城` + 二级文字按钮 `热门/最新/收藏`（详情时换成 `返回`）+ 右侧一行 `状态 · 刷新 · API 设置`；删除副标题、长篇状态/提示、API Key 输入框不再占用页头。
  - API Key、本地安装目录、免费账号说明全部收进 **“API 设置”弹层**（含输入框、保存、状态、获取 Key/模组页、复制路径/打开目录、关闭；点面板空白不再误关）。
  - 列表行只保留：图标、名称、单行元信息（作者/版本/分类/下载/点赞/更新，并在已安装时显示“已装 vX → 最新 vY”）、摘要、**一个主操作按钮**、收藏星标；删除独立的统计列/冗余“NEW”/提示文字；行高 90，元信息允许完整显示（之前 `已装 v2.0.0 → 最新 …` 被截断的问题已修）。
  - 详情页：标题（自动换行）、元信息、统计、更新横幅、**统一操作栏**（主文件安装/更新、收藏、Nexus 页面、本地安装）、文件列表（每行安装）、说明；删除散布的“免费账号…”提示与重复按钮；底部只保留下载/安装进度条（有任务时出现）。
  - 引导页改为一张简洁卡片（标题/两行说明/三个按钮/一行提示），不再铺满长文；无 Key 时不再显示假数据。
  - 实测（仍用本地 mock Nexus）：热门/最新/收藏列表（`150`–`152`）、更新行与收藏、详情（`153`）、无 Key 引导（`148`）、API 设置弹层与完整下载目录（`149`）；mock 状态/配置已清理，真实 Nexus 仍未实测（无 API Key）。
- **当前状态**：官方版运行中：`HOST · 1P`，停在 **Profile** 页（验证用默认偏好已恢复）；官方版/修饰版都已安装最终构建，哈希 `5B95146A274F17D88C9C397B2BDA31CE69B09FF7D2669D0B549A1D4DBCD99E62`；客机需更新同 DLL；无 mock 残留。

## 第二十四轮（2026-12-27：Nexus 商城第一版：热门/最新/收藏、收藏、详情、4 线程下载安装、更新按钮）

- **目标**：把“商城”从占位页做成可用第一版，调用 Nexus Mods 官方 API 读取未知伤亡（Nexus 游戏域 **`scavprototype`**）模组；支持热门/最新/收藏、收藏、详情返回、下载+安装（4 线程共享分块）、更新按钮。
- **数据与配置**：
  - `Store.NexusApiKey`（`com.everywhere.unknowncasualties.cs2ui.cfg` 的 `[Store]`；也读环境变量 `NEXUS_API_KEY`）；`Store.NexusApiBase`（默认 `https://api.nexusmods.com/v1`，本地/mock 测试可改）；`Store.NexusGameDomain`（默认 `scavprototype`）。
  - 接口：`/games/scavprototype/mods/trending.json`（热门）、`/latest_added.json`（最新）、`/mods/{id}.json` + `/files.json`（详情/文件）、`/download_link.json`（下载直链；需要 Nexus 账号权限）。请求带 `apikey`、`Application-Name: CSTCU`、`Application-Version: 0.2.0`。
  - 状态：`BepInEx/config/CSTCU_store.json`（收藏、安装记录、已缓存的最新模组/版本）；下载缓存 `BepInEx/config/CSTCU_store/downloads/`，解压暂存 `staging/`。
- **UI（`PageStore`）**：
  - 二级文字按钮 **热门 / 最新 / 收藏**；选中项高亮+下划线；右上 API Key 输入框 + 保存 + 刷新 + 状态提示。
  - 列表行：名称、作者、版本、分类、摘要、下载/点赞/更新日期、**空/实心五角星收藏**（未收藏=灰、已收藏=金色）、操作按钮（安装 / 已安装 / **更新**）；标题/行点击进入详情。
  - 详情页：完整名称、作者/版本/已安装版本、下载/点赞/创建/更新时间、收藏、打开 Nexus 页面、本地安装 zip、文件列表（每个文件可“下载并安装”）、模组说明（BBCode 转纯文本）；**返回按钮回到上一层**（从商城列表进入→回商城列表；从模组列表“更新”进入→回模组列表）。
  - 页底固定下载/安装进度条：显示 `[下载] 名称 45% · 阶段（4 线程共享分块）` / `[完成]` / `[失败] 原因`；失败信息含 401/403/429 解释。
  - 无 API Key 时显示设置引导页（获取 Key 地址、保存步骤、下载权限/本地安装说明、下载目录），不会伪造数据。
- **下载/安装（`NexusStore`）**：
  - **4 个共享下载线程**（`CSTCU-StoreDL-0..3`）从所有任务的分块队列领取 512KB Range 分块；任何线程空闲都会继续领取剩余分块（工作窃取式）；分块写入临时 part 文件，最后合并、解压、安装。
  - 安装布局：压缩包含 `BepInEx/` → 合并到游戏根；含 `plugins/` → 放入 `BepInEx/plugins`；否则放入 `BepInEx/plugins/<模组名>/`；记录安装文件相对路径、版本、fileId、时间；**安装后需重启游戏**新插件才会加载。
  - 自动安装仅支持 `.zip`；`.7z/.rar` 提示手动解压。免费 Nexus 账号可能被 API 拒绝下载直链（403），可浏览器下载 zip 放到 `.../CSTCU_store/downloads/` 后点详情页“本地安装 zip”；本地安装会按文件名/模组 ID 在 downloads 里找 zip。
  - 解压/复制无备份、无卸载；更新会覆盖同名文件。
- **更新按钮**：
  - **模组列表**：已加载插件匹配到 Nexus 模组且 Nexus 版本更高时，在“设置”左侧显示橙色“更新”按钮（`139`）；点击进入商城详情页，返回回模组列表（`140`/`141`）。
  - **商城列表**：已安装（商城安装记录或按名称匹配已加载插件）且 Nexus 版本更高时，操作按钮变“更新”，版本行显示“已装 vX → 最新 vY”（`134`）；详情页显示棕色更新横幅（`136`）；安装新文件后恢复“已安装”（`137`/`138`）。
  - 版本比较按数字段（`1.13.0.0 < 9.9.9`）；热门列表滞后版本不会把已缓存最新版本降级（`133`：已装 2.1.0 的热门列表不提示降级更新）；名称匹配要求完全相同（≥4 字符）或较短名≥8 且包含，避免 `CSTCU` 误匹配 `CSTCU Store Test Mod`（已修复）。
  - 手动安装的模组（如 More NPCs 1.13.0.0）也能通过插件名匹配显示更新（`133`/`134`）。
- **验证方式（重要：使用本地 mock Nexus 服务，非真实 Nexus 数据）**：
  - 本机无 Nexus API Key，启动真实 API 返回 401；因此用 `obj/mock_nexus.py`（`127.0.0.1:8799`）模拟 trending/latest_added/detail/files/download_link 与支持 Range 的 zip 下载；`Store.NexusApiBase` 临时指向 mock。测试完已恢复官方配置、删除测试安装/状态/缓存，**当前游戏内没有 mock 状态或测试模组**。
  - 4 线程验证：mock 服务器日志显示 2.7MB zip 的 6 个分块中 4 个同时被请求（4 个线程），随后空闲线程领取剩余 2 个分块；合并后 zip 解压到 `BepInEx/plugins/CSTCUStoreTest/`（3 个文件，含 2.8MB payload），`InstallCheck.txt` 为 2.1.0；`CSTCU_store.json` 记录版本/文件；验证后已删除。
  - UI 验证：热门/最新/收藏切换、空/实心星收藏与收藏列表（`133`–`135`）、详情与返回（`136`/`141`）、下载完成条（`142`）、更新前/后（`137`/`138`）、模组列表更新按钮与返回（`139`–`141`）、无 Key 引导页（`143`）。
  - 未实测：真实 Nexus API 的列表/详情/下载（需要你的 API Key；免费/付费账号的 download_link 权限不同）、真实模组压缩包布局差异、`.7z/.rar`、大文件/断线重试、多任务并发安装。
- **当前状态**：官方版运行在商城“无 API Key”引导页；官方版/修饰版均已安装最终构建，哈希 `875E2A662EE9DB7B3B48E4FFE52E517EDAC417613588FB7C5BAA2CA9FD827E47`；客机需更新同 DLL。配置已恢复（无 mock API 地址、无测试状态）；用户数据未改动。

## 第二十三轮（2026-12-27：模组长名自动滚动 / 通用 BepInEx 配置设置 / 官方版 MP Gamemodes 入口）

- **模组列表长名称显示**：原先名称直接压在版本/GUID 上。现在名称放进固定 420px 裁切视口（`RectMask2D`）；短名直接显示，长名（如 `Casualties: Unknown - More NPCs Mod (SFW)`）按 32px/s 自动横向滚动，走完停 1.2s 再回开头循环；版本列移到 x=500、GUID 列 x=640，不再重叠（`124`/`125`）。
- **More NPCs 等模组的设置适配（通用 BepInEx 配置编辑器）**：
  - `ModSettingsRegistry` 现在对**任何已加载且带 BepInEx ConfigFile 的模组**自动生成“BepInEx 配置”设置页（`PageModSettings.TryCreateGenericProvider`）；模组列表中这些行的“设置”按钮自动变蓝可用。
  - 支持的控件：`bool` → 开关；整数/浮点/字符串/枚举 → 文本框（保存时用 `SetSerializedValue` 解析并写入 cfg）；每项带分组标题、键名和配置文件描述；修改立即 `ConfigFile.Save()` 并写 CSTCU 日志。
  - 配置项多的模组（>40 项，如 More NPCs 325 项/30 组）默认**分组折叠**，点击分组标题展开/收起（重建页面）；少于 40 项的默认展开。
  - 当前自动适配：**More NPCs (com.cu.morenpcmod，325 项/30 组)**、**CuSaveManager**、**Gun Hotkeys**、**Quick Pickup**、**Together (CasualtiesMP 高级配置)**；加上专用的 **CSTCU**、**音乐盒**，模组设置入口共列出 7 个已适配模组（`126`）。
  - 已验证：More NPCs 设置页分组列表（`129`）、CuSaveManager 设置页开关/数值/描述/分组展开收起（`127`/`128`）；未改动任何模组配置值（只展开/收起过分组）。
  - **暂未适配**：CUCoreLib（仅 4 项启动覆盖：`launchInSandbox` 等，其配置未通过实例 Config 暴露，当前仍是占位说明）、NoDeleteOnLoad / No Self-Destruct（无配置文件）、SpriteReplacer（当前官方版未加载）。颜色/按键组合/列表等复杂类型不在通用编辑器中显示，留给模组原生界面。
- **官方版 MP Gamemodes**：官方版玩家页新增 **“MP 模式 / MP Gamemodes”** 按钮（与修饰版的“联机游戏模式”位置对应；修饰版仍显示合作/大逃杀）。点击调用官方 `Together.MpGamemodesMenu.OpenIfHost()`，打开官方自己的 CUCoreLib 菜单：`Legally Distinct Imposter Hunt`、`Prop Hunt`、`PvP [Teams]`、`PvP [FFA]`（`130`/`131`）；官方版没有合作/大逃杀，因此仍不显示 CSTCU 的 GM 面板。已验证官方主机可打开该菜单并关闭。
- **当前状态**：官方版主机 `HOST · 1P` 停在玩家页（IP `127.0.0.1:7790`），哈希 `54EB60448843C717E8AB9D50A24B8682981DF37A11D3A1FE801ABAF7843E76C6`；官方版/修饰版均已安装；客机需更新同 DLL。

## 第二十二轮（2026-12-27：官方版 Together 5.5.11 与修饰版 5.5.9 双版本适配）

- **对比结论（官方版 `CasualtiesMP.dll` 8.2MB / 5.5.11 vs 修饰版 4.8MB / 5.5.9）**：
  - 修饰版独有：`CharacterLobby`、`StockCharacterSelectUI`、`PendingCharacterAdmission`、`CharacterReadyGate`、`BattleRoyale`/`GamemodeManager`、`LoadReconnect`、`RoomChat` 等；有“联机游戏模式（合作/大逃杀）”，角色页由 Stock 面板接管（确认 + 芯片），客机待准入/自动准备。
  - 官方版独有：`CharacterSelectWait`（准备阶段：主机点开始 → `Ready up`；所有人 Ready 后自动开局）、`MpGamemodesMenu`（官方自己的 MP Gamemodes：Imposter/Prop Hunt/PvP Teams/PvP FFA，不是合作/大逃杀）、`NewNewMultiplayerUI`、`ItemChat`、IMGUI 的 `UIMainMenu` 左侧玩家/联机面板、`Chat` 右上角聊天窗口。**官方版没有合作/大逃杀模式**。
  - 官方版只要“在菜单里且联机运行”就会绘制 IMGUI 左侧面板（`Util.IsInPauseMenuOrMainMenu()` 为 true，即使 `UIMainMenu` 已关闭），所以仅 `CloseTogetherMenu` 不够；官方角色页/准备页同样会显示。官方聊天窗口由 `Chat._GUI_DrawChat` 独立绘制。
- **适配实现**：
  - `TogetherApi.Coop`（`Together.ModSync` 是否存在）；`OfficialWait`（`CharacterSelectWait.Waiting`）。`LocalPlayerChosen`：官方版在大厅内以“本地 ScavPlayer 存在”为准（官方没有 characterChosen/待确认），修饰版仍用 `LocalChosen`。
  - **官方版流程**：关闭修饰版专用的客机自动选角/Stock/待准入/选完回 CSTCU 流程；`UpdateClientFlow` 走官方分支——主机点开始后仍由我们的开始页交还原版角色页；**官方准备阶段（`CharacterSelectWait.Waiting`）开启时，若我方界面仍盖着，自动渐隐交还原版角色/准备页**（Ready 按钮）；不在选角后自动回 CSTCU、不自动准备；所有玩家 Ready 后由官方自行进图。
  - **官方版守卫禁用**：`StartRunGuard`/`WorldLoadGuard` 在官方版直接放行（官方 StartRun 是“开启准备阶段/切换 Ready”的入口，不是世界开始）；`RunSettingsGuard` 不安装（否则会关掉官方角色页，导致 `CharacterSelectWait` 误判不在角色页而 `AbortLobbyGate`）；`TickBattleRoyaleGuard` 在官方版直接返回。修饰版保持原逻辑。
  - **官方版界面**：
    - 新增 `OfficialOverlayGuard`：运行时对官方 `UIMainMenu._GUI_DrawSideMenuWithPlayerList` / `_GUI_DrawMPMainMenu` 加 Harmony 前缀，在 CSTCU 界面接管（含选角/准备页）时跳过官方 IMGUI 左/主联机面板；手动切回原版、更新弹窗、世界内不拦截。**官方聊天窗口保留**（位置/开关遵循官方聊天设置，不受影响）。
    - 隐藏“联机游戏模式”按钮和整个面板（官方无合作/大逃杀）；玩家行不显示“已准备/未准备”（官方无此状态）；客机开始页不再锁定/显示“选择角色”（官方由准备阶段驱动）。
    - 返回按钮：官方版保留 Together 自己的 Back 监听（主机返回会 `AbortLobbyGate` 取消准备），再追加我们的“返回 CSTCU”；客户端在准备阶段按返回会记住主动收起，不会立刻被自动交还逻辑弹回角色页（再次点开始可回到准备页）。
    - 联机规则页直接读取官方规则字段（如 `LobbyTimeoutSeconds`、官方 6 类规则），玩家数上限严格取官方规则（默认 5）→ 右侧成员栏 5 槽位；官方版无联机游戏模式按钮。
  - 修饰版回归：GM 按钮、Stock 角色页（确认+芯片）、返回 CSTCU 均保持正常。
- **验证（本机，官方版主机侧）**：
  - 官方版启动：`官方版联机 IMGUI 面板拦截补丁已应用（左侧玩家/联机面板隐藏，聊天窗口保留）`；主界面/联机页不再出现官方左侧叠层；联机页无“联机游戏模式”，规则/玩家数/官方版本显示正确（`118`）。
  - 官方版开始流程：开始 → 原版角色页（左栏隐藏、聊天保留、`Ready up [0/1]`）→ 点开始 `Ready up to start...`（`119`）→ 点返回：Together 日志 `Left character select.`（官方监听取消准备）→ CSTCU 开始页（`120`）。
  - 官方版主机单人 Ready 流程：开房 1/5 → 开始 → Ready → `All ready - starting...` → `SCENE CHANGE: Is In World` → 进图（`123`，验证 `StartRunGuard/WorldLoadGuard` 未拦截官方开局）。
  - 修饰版回归：GM 按钮仍在、Stock 角色页正常、返回正常（`121`/`122`）。
- **未真实验证/边界**：
  - 官方版**客机**侧（主机开准备阶段 → 客机自动交还角色/准备页 → Ready → 开始；客机 Back 收起）未双开实测；逻辑与主机侧同一套代码，建议客机换新 DLL 实测。
  - 官方版自带的 MP Gamemodes（Imposter/Prop Hunt/PvP）仍在官方原版 RunSettings 的 “MP Gamemodes” 列里；CSTCU 的开始页目前只暴露难度预设，不暴露这列；需要时可再加适配。
  - 聊天窗口保留为官方 IMGUI 叠层（位置/大小按官方聊天设置）；左侧官方玩家面板在本模组界面内隐藏。若希望保留官方左侧面板，可手动切回原版界面。
  - 官方版/修饰版入口与安装：官方版在 `... - 副本\BepInEx\plugins\CSTCU.dll`（根），修饰版在 `...\BepInEx\plugins\CSTCU\CSTCU.dll`；两边均已安装最新构建（哈希 `8A9C70C7…3EDFA0A`）。客机也需更新同一 DLL。

## 第二十一轮（2026-12-27：选角确认后闪现原版联机界面 / 右侧成员栏严格槽位+滚动条 / 模组设置入口与接口）

- **选角确认后短暂露出原版多人界面**
  - 原因：Together 的 `CharacterLobby.ConfirmPanel()` 在下一帧延迟执行 `StockCharacterSelectUI.Hide(); UIMainMenu.OpenConnectedRoom();`，会打开 Together 自己的房间界面；我们选角确认后原先还要等约 0.4 秒才渐隐回 CSTCU，期间我们的界面层只剩透明黑幕，于是原版联机房间界面露出（房主 .12s、客机 .40s，客机更明显）。
  - 修复：一旦检测到角色已确认，立即用顶层**不透明黑幕**遮住并 `CloseTogetherMenu()`；确认后的 2.5 秒窗口内每帧检查并关闭 Together 原版房间界面（防它延迟打开/覆盖）；回 CSTCU 的延迟缩短为客机 0.16s / 房主 0.06s。返回/取消原版角色页时也先落黑幕，再渐显回 CSTCU。
  - 验证：房主选角确认日志出现 `选角已确认：立即黑幕遮罩并拦截 Together 原版联机界面（防闪现），准备返回 CSTCU。`，随后直接回 CSTCU（`117`）；`CloseTogetherMenu` 关闭窗口内无原版房间闪现。客机侧同逻辑（回调路径相同），建议用新 DLL 实测确认。
- **右侧大厅成员槽位（严格对应人数上限 + 滚动条）**
  - 之前：`LobbyRail` 固定 `MaxSlots=12`、`GameBridge` 又把 `PLAYER_COUNT_LIMIT` 夹在 12；超过约 10~12 个后右侧不再新增槽位。
  - 修复：`GameBridge` 读取人数上限上限改为 Together 的 200；`LobbyRail` 改为按规则上限**动态创建槽位**（本地玩家占第 1 个 + 在线成员 + “空位”，总数严格 = 玩家人数上限；会话文字显示 `HOST/CLIENT n / max`）。成员区放进 `RectMask2D` 可滚动视口；展开时若内容超过可视高度，右侧显示滚动条（支持滚轮与拖动/点击轨道），收起时不显示；滚动时头像/空位与展开的名字/角色一起移动。背景改为完全不透明（之前 92% 会透出下方“v5.5.9 · 主机”等文字）。
  - 验证：临时把人数上限设为 25，右侧严格出现 25 个槽位（1 个本地 + 24 空位）并出现滚动条，滚轮与拖动均能滚动（`113`、`114`）；随后已把人数上限恢复为 6、重启验证默认 6 槽位（`116`）。测试用 25 人规则已还原，未改动其它规则。
- **模组列表：设置按钮 + 模组设置页 + 预留接口**
  - 模组列表右上新增 **“模组设置”** 入口；每一行（包括其它模组）右侧新增 **“设置”** 按钮：已适配=蓝色可用，未适配=暗色，点进去显示“该模组暂未适配设置界面”的占位说明并提示接口已预留。
  - 新增 `ModSettingsRegistry`：`Register(guid, 标题, (content, menu) => { 绘制并返回高度; })`；适配后模组列表的“设置”按钮会自动进入对应页面，无需改模组列表。以后要适配别的模组时在此注册即可。
  - 新增 `PageModSettings`：
    - 首页（`模组设置`）列出已适配模组：**CSTCU**、**音乐盒**；
    - **CSTCU 设置**：玩家显示名（`Lobby.DisplayName`）、界面字体覆盖（`General.Font`，留空跟随游戏字体）、直连 IP 记忆（`Multiplayer.LastDirectIp`），以及游戏设置/音乐盒装备/联机游戏快捷入口；
    - **音乐盒设置**：一键跳转 `设置 → 音频`（音乐盒/音量项已合并于此）与音乐盒装备页；
    - 未适配模组占位页（`112`）；CSTCU 页（`111`）、入口列表（`110`）、模组列表（`109`）。
  - 验证：模组列表入口、CSTCU/音乐盒打开设置、CuSaveManager 未适配占位、返回模组列表均正常；未修改任何设置值（显示名/字体保持原值，IP 仍 `127.0.0.1:7790`）。
- **顺带修的隐藏问题**
  - 服务器列表连接按钮：未连接=连接客户端；连接中=红色“中止连接”；已连接=红色“断开连接”；主机=红色“停止服务器”；连接成功“已连接”绿字 3 秒后渐隐。此前已实现，本轮日志确认成功路径触发（`服务器列表：连接成功，显示“已连接”`）。
  - 连接日志：正常首次连接误写“（待确认/重连）”→ 改为“（待确认）”；用户点“中止连接”不再记成“连接失败/已断开”，改为“客机已取消连接”。
  - 右侧成员栏展开背景 92% → 100%，避免透出下方页面文字。
  - 客机选角确认/返回的防闪现、重连待确认（用 `LocalChosen` 而非旧 `ScavPlayer`）均为同一套流程；**重连待确认仍未真实双开复测**。
- **仍需注意**：本轮修复大部分在客户端 DLL（模组设置页、成员栏滚动、服务器列表按钮、选角防闪现均需**客机也更新**新 `CSTCU.dll`，哈希 `274D48DC9E13C68E44C8571D9D110402ED6E256E88620F2CA0F674DFC71A17A7`）。客机日志本次在选角确认前截断，未包含确认/ready/返回段，下次请在复现后等 2~3 秒再复制日志；日志里 `Steamworks.NET: Init failed` 是该电脑未识别 Steam（只影响 Steam 服务器列表，不影响 IP 直连）；CuSaveManager 的 Harmony 排序/Liquids 反射警告属于其它模组，本模组未改其文件。

## 第二十轮（2026-12-27：重连待确认不同步 / 去掉玩家行头像与问号 / 服务器列表连接按钮与“已连接”提示）

- **真实 2 人已连上（第十九轮结论）**：17:18 我开房（`启动主机：监听 127.0.0.1:7790`）后，客机 Player4465 立刻连上并成功确认 Milky、`lobbyReady=True`（`104-host-2p-client-connected.png`）；此前 17:02 失败是**主机这边当时没有真正开房**（停在主界面，FRP 本地 7790 没有监听），不是樱花/UDP 不通。FRP 的 TCP 探测被拒对 UDP 隧道是正常现象，我之前的判断有误。`HostBindIpPort()` 另加保护：若主机字段填的是 FRP/公网地址且端口≠7790，则主机自动监听 `0.0.0.0:7790`（保留字段显示给客机参考；本机尚未有机会用真实 FRP 字段验证）。
- **问题 1：重启后客机重连显示“已选角色”，主机却待确认，客机成员列表还没有主机**
  - 根因：客机判断“已选角色”用了 `ScavPlayer.LocalPlayer.characterChosen`；主机重启/重连时旧 LocalPlayer 可能仍保留 `chosen=true`（上一局 Milky），但 Together 新会话的 `CharacterLobby.LocalChosen` 仍是 false（待确认）。我们的自动流程因此误以为已选、渐隐回大厅，客机不再弹确认页；主机端 `PendingCharacterAdmission` 一直等确认（无新 ScavPlayer → 客机拿不到主机实体，成员列表只剩空/自己）。
  - 修复：客机在大厅内以本会话 `CharacterLobby.LocalChosen` 为准（`TogetherApi.LocalChosen` / `ClientNeedsConfirm`）；`ClientSession` 存在且 `LocalChosen=false` 时按“未选角”处理，强制弹出 Together Stock 确认页；确认后主机准入，主机与成员列表随即同步。连上但尚未建立会话（`ClientSession=false`）也按未确认处理，不再信旧玩家对象；世界内仍用 ScavPlayer 回退。
  - 客机成员列表为空且处于待确认时显示“已连接主机，正在等待确认角色后同步成员…”，不再只显示“服务器为空”。
- **问题 2：不要在两行交界处放问号和头像**
  - 已把**玩家行里的头像/问号整个移除**（不是换位置/加框）：行内只剩左侧色条、名字、身份/角色/芯片/“已准备/未准备”与“正在选择角色”。角色头像仍由右侧玩家栏/角色页显示。行高 64、间距 8，文字从左侧 18px 开始，不再有贴在行缝的图标（`107`）。
- **问题 3：服务器列表里“连接客户端”没状态、只能回连接页看**
  - 服务器列表的直连按钮改为与“连接”页一致：未连接=蓝色“连接客户端”；连接中=红色“中止连接”（点击即中止）；已连接=红色“断开连接”（点击断开）；主机中=红色“停止服务器”。状态变化自动重建按钮（`105`→`106`，实测可中止，日志 `Disconnected by the user`）。
  - 连接成功后按钮右侧显示绿色“已连接”，保持 3 秒后 0.5 秒渐隐（`SrvConnectedToast`；成功路径需真实客机验证）。
- **重要**：这些修复都在新 `CSTCU.dll` 里（哈希 `FCFBE7FC…D94BE87`）；**客机那台电脑也必须复制新 DLL 并重启**，否则客机还是旧界面/旧重连逻辑。本轮重启后主机已开房（`HOST · 1P`，停在玩家页），客机换新 DLL 后重新连接即可；首次真实 2 人连接已由 104 证明可行。
- **未实测**：真实“主机重启→客机重连→待确认→确认后成员同步”（需两台电脑各跑新 DLL）；服务器列表“已连接”提示的成功路径（本机只能验证连接中/中止）；主机字段为真实 FRP 地址时的自动监听 7790。

## 第十八轮（2026-12-27：客机用 FRP 地址仍连不上——直连是 UDP，必须 UDP 转发）

- **新客机日志**（17:02–17:03）：目标地址已正确打印为 `frp-ski.com:64715`，`连接客机结果：started=True`；但约 16 秒后 `Disconnected: ConnectionFailed : Success :`，两次均如此，全过程没有 `lobby session started`。`frp-ski.com` 解析为 `120.233.122.226`。
- **关键结论**：Together 的“通过 IP 直接连接”走 `TransportLiteNetLib`，即 **LiteNetLib UDP**（不是 TCP）。16 秒 `ConnectionFailed` = 客户端发出的 UDP 握手没有收到任何回应。**FRP/端口映射如果只做 TCP 隧道，UDP 包无法通过，地址/端口全对也连不上**。另外该客机 `Steamworks.NET: Init failed: Could not determine Steam client install directory`，所以 Steam 服务器列表/Steam 加入也不可用（直连不依赖 Steam，但不要走 Steam 加入）。
- **从本机对 `frp-ski.com:64715` 的探测**（17:09 左右）：TCP 连接被拒绝（ConnectionRefused）；UDP 无回应。若该 FRP 是 TCP 隧道，TCP 被拒绝说明隧道当时并未在线；若是 UDP 隧道，则 TCP 被拒绝属正常，需要看主机侧 frpc/服务商面板是否显示 UDP 代理在线。无论哪种，都需要主机侧确认。
- **模组侧新增**（不能替代网络修复，但可直接提示/定位）：
  - 联机→连接页底部提示：“直连为 UDP：FRP/端口映射必须 UDP 转发（TCP 隧道连不上）；同一局域网填主机局域网 IP”（`102`）。
  - 客机连接诊断日志：`客机连接中：目标 …（Together 直连为 UDP；FRP/端口映射必须是 UDP 转发）`、`客机连接失败/已断开：目标 …（耗时 16.0s）；…请检查 FRP 是否 UDP 转发、主机是否已启动主机、主机防火墙 UDP 7790`（`103` 模拟失败验证）。
- **需要主机侧检查**：
  1. 主机日志：新构建启动主机应打印 `启动主机：监听 <ip:port>`，Together 应有 `Succesfully started: Host`，并保持在房间。
  2. FRP 配置：`type = "udp"`（或服务商面板选 **UDP** 协议），`localIP = 127.0.0.1`、`localPort = 7790`、`remotePort = 64715`；确认面板显示在线。TCP 隧道无论端口怎么填都不行。
  3. 主机防火墙：放行 `CasualtiesUnknown.exe` 的 **UDP 7790**（入站），FRP 客户端保持运行。
  4. 先用**同一局域网**直连主机局域网 IP:7790 验证；能连上即说明 FRP 是问题。跨网最省事是改用 **ZeroTier / Tailscale / Radmin VPN** 等虚拟局域网，再填虚拟 IP:7790，绕开 FRP 的 UDP 限制。
- **仍无法由本机验证**：本地无第二台机器，真实成功连接后的客机选角界面仍未复测；本机只验证了连接失败提示/诊断日志与“不提前进角色页”。

## 第十七轮（2026-12-27：客机日志定位“根本没连上”；连接中不再提前进角色页）

- **客机日志结论**：上传的 `LogOutput.log` 里没有 `lobby session started ... client=True`，只有反复 `CHARACTER: panel reopen requires an active lobby session.` / `Status: 请先连接服务器。`，约 16 秒后 `Status: Disconnected: ConnectionFailed : Success :`。即**客机到主机的连接从未建立**（IP/端口不对、主机未开房、防火墙/UDP 7790 未放行等），角色页自然无法确认。此前我们的 `ClientConnected` 只用 `NetRunning && NetClient && !NetConnecting`，握手失败/未完成时也为 true，于是连接刚开始就把界面切到角色页；此时 Together 的 `OnTransportConnected` 没跑、`ClientSession/PanelRequested` 为空，`ReopenPanel()` 返回 false，Stock 面板永远不接管，只剩原版“开始冒险” → 点开始/返回都像无效。
- **修复**：
  - `ClientConnected` 改为 `NetRunning && NetClient && Net.IsConnected && !NetConnecting`；只有真正连上才自动进入角色页/自动准备/锁定开始页。
  - `UpdateClientFlow` 的联机流程也改为“真正连上（或主机）才进入”；正在连接/连接失败不会进角色页，也不会触发 `ReopenPanel`。
  - 客机**正在连接**时开始页也进入客机模式：左侧/预设锁定、顶部“正在连接主机，请稍候…”，开始按钮置灰显示“连接中…”；连接失败/中止后自动恢复单人状态（开始按钮重新为绿色“开始”）。
  - 新增连接日志：`启动主机：监听 <ip:port>`、`连接客机：目标 <ip:port>`、`连接客机结果：started=…`，下次可直接从日志确认连的是哪个地址。
- **实测（本机模拟连接失败）**：无主机时点“连接客户端”，开始页显示 `CLIENT` + “正在连接主机，请稍候…” + 置灰“连接中…”（`100`）；约 16 秒后 `ConnectionFailed`，界面恢复“单人游戏”/绿色“开始”（`101`）；全程没有自动角色页、没有 `ReopenPanel` 失败日志、没有返回流程。
- **仍需确认**：连接不上的根因在客机与主机之间的网络/地址；请确认：主机已点“启动主机”并停在房间；客机填的是**主机的局域网/公网 IP:7790**（另一台电脑不能填 `127.0.0.1`）；主机 Windows 防火墙允许 `CasualtiesUnknown.exe`（UDP 7790），跨网络需端口转发；两边 Together 均 v5.5.9。若连接成功后仍显示“开始冒险”，再按第十六轮日志（`确保 Together 角色面板接管` / `原版角色页返回请求`）继续查。

## 第十六轮（2026-12-27：客机角色页“开始冒险/返回”无反应）

- **现象**：客机连接后进入角色页，页面仍显示原版“开始冒险”，点它没反应，点“返回”也无效。
- **根因**：
  1. 我们自动交接时只打开了原版 `CharSelect`，并可能早于 Together 的 `StockCharacterSelectUI` 接管；页面上仍是原版“开始冒险”。客机点它时，Together 的客户端保护会拒绝 `StartRun`（只有服务器能开始），也不会确认角色 → 看起来“没反应”。只有 Together 的 Stock 面板（`确认` + `有芯片/无芯片`）点确认才会走 `ConfirmPanel` 选角。
  2. 之前判断“角色页已显示”用的是 `StockCharacterSelectUI.IsVisible`——它只代表 `CharSelect` 激活，普通原版角色页同样为 true，导致我们误以为 Stock 已接管而不再强制 `ReopenPanel()`。
  3. 返回按钮可能被 Together 后执行的 `StockCharacterSelectUI.Show` 覆盖成它自己的 `DismissAndReturnToRoom`；或在我们渐隐交接未完成时 `_handedOver` 还是 false，`ReturnFromOriginal` 直接返回 → 看起来无效。
- **修复**：
  - 新增 `StockCharacterShown`（读 Together `StockCharacterSelectUI.shown` 私有静态字段，真正代表已挂确认/芯片/返回）；`EnsureCharPanel()` 在未 shown 时强制调用 `CharacterLobby.ReopenPanel()`，交接前/渐隐中/角色页期间每 0.35 秒重试，直到 Stock 面板真正接管。
  - `HandOverToOriginal` 在放开 `RunSettingsGuard` 后、渐隐回调里都先确保 Stock 面板接管，再 `OpenOriginalCharacterSelectOnly`，并重新挂我们的返回钩子；角色页期间每 0.25 秒重新挂 `RunSettingsBackHook`，防止被后执行的 Together Show 覆盖。
  - `ReturnFromOriginal` 支持在渐隐交接未完成时取消交接，并立即调用 `DismissCharacterPanel()`（`CharacterLobby.DismissPanel` + `StockCharacterSelectUI.Hide`）复位面板；未选角色返回时标记客机“主动取消”，不会立刻又自动弹回角色页。
  - 取消/返回/掉线走同一路径；`EnsureCharPanel` 与返回请求新增日志（“确保 Together 角色面板接管…”、“原版角色页返回请求：chosen=… handedOver=… pending=… stockShown=…”），便于下次直接按客户端日志定位。
- **回归验证（本机，房主侧）**：房主选角页显示 Together Stock 面板（`确认` + 芯片，`97`）；点返回立即回 CSTCU（`98`）；再次点开始可重新打开 Stock 面板；点确认后 `WorldLoadGuard` 拦截自动加载、回到 CSTCU（`99`），日志确认没有进图。单机流程不受影响（原生“开始冒险”正常开始；返回正常）。
- **未真实验证**：本机不能双开，客机侧这次修复未在真实客机客户端复测；按根因逻辑，客机应显示 `确认` + 芯片、点确认由 Together 发选择并由我们渐隐回 CSTCU、自动准备；点返回立即回 CSTCU 且不自动重弹。若仍异常，请提供**客机**的 `BepInEx\LogOutput.log`（包含上述两条 CSTCU 日志）与角色页截图。

## 第十五轮（2026-12-27：字体跟随 / 音乐盒设置 / 大逃杀保护 / 直连 IP / 教程集成 / 自定义难度保存 / 细节修复）

- **字体跟随游戏字体（跨设备）**：`GameFont.Pick()` 不再固定优先 `RetroGaming_100`，改为读取游戏 TMP 默认字体及其 `sourceFontFile`（如本机 TMP='NotoAscii'、源='RetroGaming_100'），按源字体名匹配旧版 Font；若语言 `forceUnifont` 或游戏 TMP 使用 unifont 则用 unifont。菜单每次重建都 `Ui.ResetFont()` 重新解析，换语言/换设备/字体模组后跟随。旧版 `Text` 只能使用游戏里存在的旧版 Font，无法直接使用 TMP SDF 资源；如仍有个别字形不跟随，可用 `com.everywhere.unknowncasualties.cs2ui.cfg` 的 `General.Font` 指定字体名。
- **设置页纳入音乐盒模组的游戏设置**：设置列表由“仅原版白名单”改为“原版项（固定顺序）+ 其它模组注入到原版 Settings 的项”，排除 `cstcu_enabled` 与联机 `casualtiestogether_*`（联机键位仍单独置顶）。设置→音频现在能看到并调整：**音乐盒**（下拉，CS2默认音乐盒-Valve）、**大厅音乐音量 60%**、角色选择界面 40%、加载地图 50%、进入地图 50%、攻击/受伤 50%、濒死 50%、暂停/死亡/结局 1/2/3 等全部音量，标签与原始值来自音乐盒模组本地化与设置。重置默认也覆盖这些注入项。
- **设置项悬停副文本**：每行设置加了整行悬停热区（`SettingTip`），鼠标停在标签/空白/控件上 2 秒后显示 `gameset<name>dsc` 说明（如“全屏泛光特效：让光源看起来更好。也会影响镜头污垢。”）；空说明不显示。
- **大逃杀自动开局/自动选角修复**（用户日志已定位）：
  - 原问题：选大逃杀时房主未选角，`BattleRoyale.Awake` 把 `AutoContinue` 设为 true；Together 的 `ServerMain` 自动开局只检查“待准入”不检查房主/客机是否选角，于是自动调用 `StartRun`，被 Stock 补丁自动 `ConfirmPanel` 把房主默认角色确认掉并进图；退出后 `AutoContinue` 仍为 true，约 20 秒后又自动重进。
  - 修复：`GamemodeReady` 要求**房主已选角、所有客机已选角且已准备、无待准入玩家**；未满足时“大逃杀”按钮置灰，点击仅在面板提示原因，不会改角色/进图。切换时重置 `ServerMain._ded_server_switch_counter=0` 并确认 `AutoContinue=true`，约 20 秒后正常自动开局。退出地图回主菜单后由 `TickBattleRoyaleGuard` 关闭 `AutoContinue`，不再自动重进；当前大逃杀下再点一次“大逃杀”可重新启用（约 20 秒）。
  - 房主从开始页进入角色页选角：`StartRunGuard`（Harmony，优先级 950）与 `WorldLoadGuard`（运行时给 `Together.WorldMP.LoadVanillaGeneratedWorld` 打补丁）在“刚选完角色、正在渐隐回 CSTCU”的窗口内拦截误触发的开始/直接加载地图；已实测房主确认角色后回到 CSTCU 开始页、没有自动进图（`94-host-after-char-return.png`），随后可选大逃杀（`93-gamemode-battle-host-chosen.png`，等 21 秒无自动进图/仍是合作模式→大逃杀当前）。
  - 说明：Together 的 `StartRun` 补丁链会在同一调用中直接加载地图，单靠 `StartRun` 前缀拦不住（日志确认 `WorldMP` 仍被调用），因此必须有 `WorldLoadGuard`。真实“房主+客机各 1 人”的 2 人自动开局/退出重进时序未能双开复测，仅按日志与门控验证。
- **直连 IP 持久化**：新增配置 `Multiplayer.LastDirectIp`；连接页与服务器列表的 IP 输入以“上次记住的 IP”优先，输入/失焦/连接/断开/启动主机时写入，退出、切页签、重开游戏后由 `PreferredIpPort()` 写回 Together，避免被重置回 `127.0.0.1:7790`。实测输入 `10.0.0.5:7790` → 切页签/重启后仍保留（`85-ip-persisted.png`）；测试后已还原为 `127.0.0.1:7790`。
- **首次启动教程“在你走之前…”集成**：
  - 不再让原版 `tutorialWarning` 把界面切回原版：点“开始/继续冒险”且 `didbasiccourse==0` 时，在 CSTCU 内弹自己的“在你走之前…”窗口（`86-tutorial-integrated.png`），可“开始新手教程”（直接 `StartTutorial`）或“跳过教程，直接开始”（`MarkTutorialCompleted` + 落盘后继续原动作）；联机房间内只提供“跳过教程并继续”。
  - 读档同样先弹 CSTCU 提示（联机下只给跳过）；`MenuRoot.Update` 每帧兜底：若仍出现原生 `tutorialWarning`（例如外部 CuSaveManager 自行弹出），隐藏并标记已处理，不让它切回原版；`OpenOriginalCharacterSelectOnly` 只显示原版角色选择页、不再恢复整张原版主菜单（`96-charselect-original-only.png`）。`StartRunGuard`/`WorldLoadGuard` 防止原生教程警告被 StartRun 触发。
  - 已知边界：外部 mod（本机 CuSaveManager 1.4.0）在特定 `LoadRun` 场景可能自行弹原生警告；兜底会隐藏并静默标记，可能表现为“点了读档没反应/以后不再提示”，正常从 CSTCU 开始/读档路径会先走我们的提示。
- **保存自定义难度先编辑名称/图片/简介**：点“保存自定义难度/保存为新难度”先打开编辑窗口（名称、图片 [原版 6 张图]、简介 [可留空，留空不显示]），确认后才加入列表；编辑已有自定义难度同样可改简介。主界面“当前难度”卡片同步：自定义名称显示为“自定义名称（自定义难度）”、图片用所选图片、简介有才显示（无简介不显示，仍显示“选择难度”提示），见 `87/88`。测试用的“我的难度”与简介已清理，保留原来的“自定义难度 1”。
- **预设卡片/选择框细节**：预设人物图上移、标题下移（不再与图片重叠，`90-start-presets-borders-fixed.png`）；预设卡、自定义编辑缩略图、音乐盒卡、背景/角色选择卡的选中描边统一改为“内缩并扣除边框厚度”，四角齐平不再凸出小角；复选框保持卡内。
- **主界面音乐盒问号居中**：无封面时改用 96×96 居中框 + 半角 `?`（`91-home-music-question-centered.png`）；测试时临时装备“游戏默认”验证，随后恢复为当前 `CS2默认音乐盒-Valve`。
- **文档/截图**：新增 `84–96`；`01/42/53` 更新为最终主界面（普通预设 + CS2默认音乐盒，背景 wg3）。

## 第十四轮（2026-12-27：客机自动选角 / 客机开始页锁定 / 待选成员 / 音乐盒检测与问号居中）

- **客机连接成功 → 自动渐隐到角色选择；选完/返回 → 渐隐回原页面**：
  - `MenuRoot` 新增客机流程：检测到 `NetRunning && NetClient && !NetConnecting` 且未选角色时，自动调用 `HandOverToOriginal(当前页)` 渐隐到原版角色选择页；选好角色后约 0.4 秒渐隐回进入前的页面（从联机页连接就回联机页，从开始页点“选择角色”就回开始页）。
  - 点“返回”关闭角色页也会渐隐回我们的界面，并记住“本次主动取消”，不会立刻又自动弹回角色页；开始页“选择角色”按钮可重新打开。
  - 选完角色回到 CSTCU 后自动调用 `CharacterLobby.ToggleReady()`（已准备则不重复），这样房主可直接开始；若在角色页期间掉线也会渐隐回我们的界面。
  - **注意**：本机无法真实启动第二个游戏实例（第二个实例弹出 `Fatal error`），所以“真实客机连接→自动角色页→选完返回→自动准备”的完整联机链路没有实际双开验证；客机界面状态是用临时测试开关模拟验证后移除的，详见已知限制。
- **客机开始页锁定**：
  - 联机 → 连接 → 开始：开始页可正常进入；左侧难度列表每隔一段时间比对 `PreRunScript.runSettings` 并在变化时重建，跟随房主调整；但整条左栏（难度控件/复制/保存/覆盖）、预设网格（含自定义“编辑”）、继续/教程按钮都加了半透明遮罩并挡住点击，顶部显示“已连接主机：难度跟随房主，预设与左侧调整已锁定”。
  - 右下按钮：客机未选角色时为绿色“**选择角色**”，点击渐隐到角色选择页；选完角色后变为置灰的“**开始**”，不可点击，悬停显示副文本“**请等待房主配置**”。
  - 正常/主机模式不受影响（开始页未锁定、绿色“开始”可点）；断开客机连接后自动恢复。
- **加入但没选角色的成员显示**：
  - `GetPlayers()` 现在读取 `characterChosen`，并合并 `PendingCharacterAdmission.Snapshot()` 里尚未生成 `ScavPlayer` 的待准入玩家名字。
  - 右侧大厅成员栏与 联机→连接→玩家：未选角色成员显示“**？**”头像、玩家名字、第二行“**正在选择角色**”；选好角色后自动变为角色头像、角色名、芯片/颜色。主机名/颜色/芯片显示保持不变。
  - 实测（模拟状态，见 `79–82`）：`Tester_等待选人` 显示 `?` + 正在选择角色；`Tester_已选人` 显示 Milky 头像、颜色条、名字颜色与“有芯片”；选好后签名字段变化会自动刷新。
- **其它设备音乐盒模组已装但顶部仍置灰**：
  - 根因：之前只认 `ucmb.box` 这个设置名，且顶部页签只在构建时判断一次；不同设备设置注册顺序/名称/插件目录可能不同，或模组比本模组晚加载。
  - 修复：`FindMusicBoxPlugin()` 先按 GUID，再按程序集名/显示名/类型名含 `musicbox` 或存在 `SetMusicBox` 方法兜底；`MusicBoxInstalled` 同时接受“插件存在 / 找到音乐盒下拉设置 / 数据目录存在”；`MusicBoxDropdown` 找不到 `ucmb.box` 时会扫描设置里的 `ucmb/musicbox` 下拉项及“选项很多”的下拉项；`MusicBoxDataDir()` 优先取插件程序集旁的 `data`，再兼容旧目录并扫描 `BepInEx/plugins` 下曲目最多的 `data` 目录。
  - 顶部页签每 0.8 秒刷新一次可用状态，不再只在启动时判断。`ApplyMusicBox` 也改用插件兜底查找。
- **音乐盒封面问号居中**：
  - 缺失封面时的 `?` 由“铺满文本域”改为固定 96×96 的正方形居中框（MC 锚点/轴心），并改用半角 `?`，不再受全角标点留白与行高影响。
  - 实测：音乐盒页 109 首封面正常加载；第一项“游戏默认”无封面的 `?` 在方框内水平/垂直居中；顶部“音乐盒装备”页签可用（`78-music-tab-enabled.png`）。
- **截图说明**：`79–82` 是在 `CSTCU_TEST_CLIENT` / `CSTCU_TEST_PENDING` 临时环境变量下渲染的客机界面状态，测试后已彻底移除这些开关并重新构建；最终版本（`83`）为未加载任何测试开关的正常开始页。

## 第十三轮追加（2026-12-27：原版设置里 CSTCU 开关往返后卡在“是”）

- **现象**：切到原版 → 在原版设置里勾选 CSTCU 切回我们界面 → 再从我们界面切回原版时，原版设置里的 CSTCU 开关仍显示“是”；必须手动点一次（是→否）再点一次（否→是）才能切回我们界面。
- **原因**：在原版设置里勾选 CSTCU 时，`SettingsMenu` 这个原版设置页只是被我们的界面遮住、**并没有关闭**。之后从我们界面切回原版时，内存里的 `SettingBool.value` 和 `settings.json` 已是 `false`，但我们只重建了设置值，没有更新原版设置页里那个 `Toggle` 的显示状态；它仍保持上次点击后的“是”。于是第一次点击只是把 UI 从“是”拨回“否”（`Apply` 时值本来就是 false，不切换界面），第二次点击才变成 true 并切回我们界面。
- **修复**：切回原版并恢复原版 Canvas 后，调用 `GameBridge.RefreshNativeSettingsIfOpen()`：在原版设置页里找到标签含 `CSTCU` 的那一行，直接对它行内的 `Toggle` 执行 `SetIsOnWithoutNotify(false)`，**就地刷新、不重建整页、不重置滚动条位置**（找不到行时才退回重建视频页）。
- **实测完整往返**（`76/77`）：
  1. 本模组取消勾选 → 原版设置底部开关显示未勾选；
  2. 在原版设置勾选它 → 切回 CSTCU 且本模组开关已勾选；
  3. 再从 CSTCU 取消勾选 → 原版设置页保持原来的滚动位置，CSTCU 开关立即变成**未勾选**（不再卡在“是”）；
  4. 在原版设置里**单击一次**该开关 → 直接切回 CSTCU，不需要再“是→否→是”。

## 第十三轮（2026-12-27：大厅成员显示玩家名 / 原版界面解除限制 / CSTCU 开关同步 / 联机游戏模式）

- **大厅成员栏显示玩家名，不再拿角色名当成员名**：
  - 单人/离线时也显示玩家自己的名字：`DisplayName` 配置 → 联机用户名（如 `Nightblade351`）→ “玩家”；头像仍用当前所选角色，第二行只显示“本地玩家”，不再出现 `Experiment` 当成员名。
  - 联机时主名称同样是玩家名字（`ScavPlayer.playerName`）；第二行保留角色 + 有/无芯片（之前要求的信息）。
  - 实测单人：`Nightblade351` / `本地玩家`（`68-rail-player-name.png`）。
- **切回原版界面后不再受本模组限制**：
  - 原因：切到原版时 `SuppressOriginalRunSettings` 仍为 `true`，原版 `runSettingsScreen` 一激活就被我们的 `RunSettingsGuard` 关掉，于是“打开多人模式模组菜单”/原版设置没反应。
  - 修复：切到原版时把 `SuppressOriginalRunSettings=false`；切回 CSTCU 时再置回 `true`（恢复本模组对原版角色选择/联机页的拦截）。
  - 实测：切到原版后点击“打开多人模式模组菜单”能正常打开修饰版联机菜单；经 设置→游戏设置 可打开原版设置（`69-original-multiplayer-menu.png`）。
- **原版设置里的 CSTCU 开关状态不同步**：
  - 原因：从本模组切到原版时没有走 `PageSettings.OnHide`，`settings.json` 里 `cstcu_enabled` 仍是旧的 `true`；原版设置重新读取/显示时就会显示“是”，与本模组状态不一致。
  - 修复：`GameBridge.SyncCstcuSetting` 同步内存值后立即 `Settings.SaveSettings()`；`EnsureCstcuSetting` 每次校对内存值与当前界面状态一致。
  - 实测：在本模组取消勾选 → 原版界面下打开原版设置→图形，底部“是否启用CSTCU界面”正确显示**未勾选**（`70-native-cstcu-unchecked.png`）；在原版设置里勾选它 → 渐显回 CSTCU 视频页，且本模组开关为已勾选（`71-native-cstcu-returns.png`）；`settings.json` 的 `cstcu_enabled` 随开关同步 true/false。
- **补上修饰版联机模组的“联机游戏模式”**：
  - 联机 → 连接 → 玩家 页顶部新增“**联机游戏模式**”按钮；点开是页内面板（对应修饰版 Together 的 `P6GamemodeMenu` 的合作/大逃杀模式）：
    - 当前模式：合作模式 / 大逃杀；
    - 主机在房间内时可点“合作模式”（`GamemodeManager.DeleteGamemode()`）或“大逃杀”（`GamemodeManager.SetGamemode<BattleRoyale>()` + `Init`），并调用 `Multiplayer.ApplyGameRules()`；
    - 非主机/离线时只提示“仅主机在房间内可切换；请先启动主机”。
  - 实测：离线打开显示提示（`72-gamemode-offline.png`）；启动主机后显示两个模式按钮（`73-gamemode-host.png`）；切到大逃杀后当前模式、高亮、提示同步，日志出现 `Battleroyale Layer: 0` / `Battleroyal gamemode activated`（`74-gamemode-battle.png`）；切回合作模式后恢复；停止主机后回离线、当前模式回合作模式（`75-gamemode-stopped.png`）。
  - 说明：这是我们在 CSTCU 界面里做的同功能面板，不是直接弹出修饰版的 P6 原生窗口；底层调用的是修饰版同一套 `GamemodeManager` / `BattleRoyale` / `ApplyGameRules`。

## 第十二轮（2026-12-27：项目更名 CSTCU / 去掉 CSTCU 开关下方说明）

- **项目名改为 CSTCU**：
  - 插件显示名：`UnknownCasualtiesCS2UI` → `CSTCU`；启动日志改为“CSTCU 0.2.0 已加载。”
  - 产物：`dist\CSTCU.dll`；安装目录：`BepInEx\plugins\CSTCU\CSTCU.dll`；`build.ps1 -Install` 会自动清理旧的 `BepInEx\plugins\UnknownCasualtiesCS2UI\` 目录/旧 DLL，避免同一 GUID 被加载两次。
  - 界面制作人员页：标题与正文改为 `CSTCU`（中文说明为“CSTCU（未知伤亡 CS2 风格界面）”）；README、测试清单、总览图标题同步改名。
  - 为兼容旧配置，插件 GUID（`com.everywhere.unknowncasualties.cs2ui`）和 `BepInEx\config\com.everywhere.unknowncasualties.cs2ui.cfg` 路径保持不变；仓库目录名暂时仍为 `UnknownCasualtiesCS2UI`。
- **去掉“是否启用CSTCU界面”下面的说明文字**：设置→视频该行只保留名称与开关，行高恢复为普通开关行的 52；注入原版设置的同一项也不再带说明；已删除 `set.cstcu.desc` 词条。

## 第十一轮反馈修复（2026-12-27：启动闪现 / 当前难度居中 / 联机成员与按键 / 公制单位 / CSTCU 开关 / 页签动画）

- **点得快时原版页面闪一下**：
  - 原因：玩家点掉开场内容警告后，旧流程还要等 2 帧才构建本模组主界面，这两帧里原版主菜单会露出来；另外快速连点“开始”时 `HandOverToOriginal` 没有重入保护，可能重复触发交接淡出。
  - 修复：若本次启动等过开场警告，警告消失后的**同一帧**直接构建主界面并以黑幕覆盖；`HandOverToOriginal` 增加 `_handoverPending` 防重入。
  - 实测：点掉警告后 60ms 起连拍 8 帧（`64-warning-click-frames.png`），画面始终是黑幕→本模组主界面淡入，没有再出现原版紫色主菜单。
- **主界面“当前难度”图片不居中**：
  - 徽章由原来的靠右放置（`TR, 0, -8, 226×226`，人物被右缘裁切）改为在标题栏与底部文字之间居中：`TC, 0, -42, 202×202`；同时取消 `SetAsLastSibling`，不再盖住标题/底部遮罩。
  - 实测：普通难度徽章完整、水平垂直居中（`53-home-difficulty-centered.png`）。
- **“公制单位”位置偏移**：
  - 原因：设置页下拉行的值文本（右侧 `-360..-110`）与左侧 `<` 按钮（`-300..-262`）重叠。
  - 修复：值文本改到两个箭头之间（`-54, 250` 宽）；`<` 移到 `-308`，`>` 保持 `-8`。
  - 同时检查了设置页整数（`-`/数字/`+`）、浮点（滑条/数字）、布尔、按键行，联机聊天/语音滑条与选择行，以及开始页左栏各行，没有发现其它文字压箭头/压按钮的重叠。
- **“当前聊天按键”不显示按键、点了直接跳设置**：
  - 原版 Together 的聊天按键按钮本身就是“显示按键名 + 点击跳到设置→键盘/鼠标修改”；之前我们只显示了“当前聊天按键：”，没有拼上按键名，而且设置→键盘/鼠标里只有原版按键，没有联机按键，所以跳过去看不到。
  - 现在：聊天页底部显示“当前聊天按键：Slash”，点击跳到 设置→键盘/鼠标；该页顶部新增“多人模式按键”区，含“多人模式：聊天”（Slash）与“多人模式：语音聊天”（V），用原有的按键捕获逻辑即可改键。
  - “语音聊天”页底部新增“当前语音发言按键：V”按钮和提示，点击同样跳到键盘页顶部修改。
  - 实测：`57/58/59`；聊天键按钮文字与实际绑定键一致（Slash / V）。
- **“连接客户端”按钮**：
  - 作用：以客户端身份连接上方 IP:端口 的主机；连接中顶部状态显示 `CLIENT · 连接中……`，右侧红色按钮会变成“**中止连接**”（原来叫“中止”，容易误解为按钮本身只会中止）。
  - 没有主机在监听时，点“连接客户端”会停在连接中，需要点“中止连接”取消；面板底部新增说明：“启动主机=创建房间；连接客户端=用上方 IP 加入；‘中止连接’=取消本次连接。”
  - 实测：无主机时点击→“CLIENT · 连接中……”+“中止连接”；点击中止→回离线，状态 `Disconnected by the user.`（`61/65`）。
- **联机成员列表显示（名字/颜色/角色/芯片/头像）**：
  - `TogetherApi.GetPlayers()` 现在从联机模组的真实玩家对象读取：`characterSelected`、`modUnchipped/unchipped`、`playerColor(r,g,b)`。
  - 全局大厅成员栏（右侧滑出）与 联机→连接→玩家 列表均改为：
    - 头像按角色使用 `charhead1/2/3`（本地玩家按自己的角色）；
    - 名字使用玩家颜色（过暗时自动提亮保证可读）+ 左侧颜色条；
    - 第二行/标签显示角色名与“有芯片/无芯片”；主机/本地标签保留。
  - 自动刷新：大厅栏 0.55s 一次；连接页监听玩家签名（名字/角色/芯片/颜色/在线状态）变化后 0.25s 自动重建，不再需要手动点刷新。
  - 实测：启动主机后，玩家列表与大厅栏显示 `Nightblade351`、颜色 `00FFFF`、角色 `Experiment`、`有芯片`、对应头像及主机/本地标签（`62-host-players.png`）；停止主机后列表回“离线”、大厅栏不再保留成员（`63-host-stopped.png`）。
  - **未测到的部分**：本机只能启动一个游戏实例（第二个 `CasualtiesUnknown.exe` 会直接退出），因此无法在当前环境真实模拟“第二名玩家加入/退出”。成员字段读取与自动刷新、停主机清空已按上述验证；真实加入/退出的残留需要你用两个账号或两台机器再确认一次，如有问题我再查。
- **设置→视频新增“是否启用CSTCU界面”**：
  - 位于 视频 页最上方，默认勾选；**下面不再显示说明文字**，只保留这一行名称和开关。
  - 取消勾选：黑幕淡出 → 隐藏本模组界面、恢复原版主菜单 → 只保留左上角恢复条“CSTCU 界面已关闭 · 点击恢复（Ctrl+F9）”；点击恢复条、按 Ctrl+F9，或在原版设置→视频里打开同一开关都会渐显回本模组界面。
  - 恢复条/快捷键用 **Ctrl+F9** 而不是单独 F9：实测 F9 已被其它模组（MEDICAL HUD 的设置窗口）占用，单独 F9 会同时弹出它的窗口。
  - 同时把同一个开关注入原版 `Settings` 的视频分类（`cstcu_enabled`，带中文标签、不再带说明）并写入 `settings.json`；若你的原版菜单能打开设置→视频，会看到同名开关。第十一轮时未点验原版那一项；**第十三轮已通过 原版联机菜单→设置→游戏设置 实际打开原版设置，并验证开关同步，详见第十三轮说明**。
  - 该开关默认每次启动都启用 CS2 界面（仅本次运行内切换，不把“关闭”持久化，避免重启后找不到恢复入口）。
- **设置二级页签切换动画**：
  - 旧内容约 0.10s 向左轻移并淡出 → 重建新页 → 新内容约 0.16s 从右侧轻滑入并淡入；页签高亮立即切换；连续点击时忽略重复触发；首次进入页面不播放动画。
  - 实测：视频→音频切换连拍（`60-settings-tab-animation.png`）可见旧内容左移淡出、新内容滑入淡入。
- 其它：`set.cstcu` 等词条已加入中英文本；`Control` / `Ctrl+F9` 逻辑只在关闭 CS2 界面时生效。

## 第十轮反馈修复（2026-12-27：自定义难度编辑/覆盖、滑条点击定位、提示等待缩短）

- **编辑自定义难度时图片飞出方框**：
  - 原因：`BuildEditThumbs` 里图片按顶部锚点定位时 `y` 写成了 `+22`（应向下为负），六张图整体被顶到方框上方；另外 96×96 的图相对 110×150 的方块偏高，视觉上更明显。
  - 修复：图片改为从方块顶部向下 22px 放置（`y=-22`，96×96），六张图全部落在各自方框内；选中白框、名称和标签位置不变。
  - 编辑弹窗里新增一行提示：“数值：在左侧栏调整后，点下方「覆盖当前配置」保存。”
- **悬停副文字等待缩短**：从 2 秒缩短为 **2 秒**（悬停满 2 秒开始渐显约 0.2 秒；移出仍直接渐出约 0.07 秒；点击不可用功能的即时提示仍立即出现）。
- **滑条点击任意位置握把不会跳过去**：
  - 原因：三个自定义滑条（开始页左栏、设置页、联机页规则/设置/聊天）的滑轨背景 `raycastTarget=false`，只有握把本身接收鼠标事件；点空白滑轨时 Slider 收不到 PointerDown，所以握把不动。
  - 修复：三种滑条都加了一层覆盖整条滑轨的透明命中区（`HitArea`，`raycastTarget=true`，位于视觉元素之下）；现在点击滑轨任意位置，握把会立即跳到该位置并可继续拖动。
  - 实测：开始页“物资丰度”点击滑轨 → 1x 跳到 1.73x；设置页“胶片颗粒”点击滑轨 → 0% 跳到 50%；联机“聊天位置 Y”点击滑轨 → 0 跳到 0.5，聊天预览同步移动。
- **自定义难度可修改并“覆盖当前配置”**：
  - 选中一个自定义难度后，左侧栏会载入它的数值；现在修改左侧栏（开关、滑条、数值、下拉）**不会再取消该自定义难度的选中**，而是保留选中状态，方便把修改写回。
  - 左栏底部按钮：
    - 未选中自定义时：整宽“保存自定义难度”（新建条目）。
    - 选中自定义时：左侧“保存为新难度”（新建一个副本），右侧蓝色“覆盖当前配置”（把当前左侧栏数值写回当前选中的自定义难度，保留名称/图片）。
  - “覆盖当前配置”会更新该自定义难度全部 52 项数值并保存、弹出提示；切换卡片或重启后重新选中会读回覆盖后的值。
  - 编辑弹窗改名/换图：若编辑的是当前选中的自定义难度，会保留左侧栏尚未覆盖的数值修改；若编辑的是另一个自定义难度，则切到它并载入它保存的数值。
  - 自定义难度卡片副标题更新为“可改数值 / 重命名 / 换图 / 删除”。
  - 实测：从“普通”新建临时自定义难度 2（自动选中）→ 左栏点滑轨把“物资丰度”改到 1.73x → 点“覆盖当前配置” → `uc2ui_difficulties.json` 中该条 `v.baselootdensity` 由 1 变为 1.7336309，名称/图片保留；原“自定义难度 1”未变；测试后临时条目已删除（用备份还原），当前难度回到“普通”。

## 第九轮追加修复（2026-12-27：右下按钮圆圈内高亮 / 悬停副文字渐显）

- **右下角白色按钮悬停不再叠浅白方块**：
  - 之前 `HoverFx` 的通用悬停层会在 42×42 按钮上叠一层白色方块，白色圆圈外会多出一个方形浅白底。
  - 现在该按钮关闭通用白色叠层，改为在白色圆圈**内部**叠一个 38px 的圆形高亮（悬停约 16% 白、按下约 26% 白）；只让圆圈内略微变亮，不再出现方形浅白，也不改变图标。
  - 提示文字“更换背景与角色”仍保留，但改为下面的 2 秒规则。
- **所有悬停副文字统一为“悬停 2 秒渐显、移出直接渐出”**：
  - 适用范围：顶栏图标（主界面 / 设置 / 返回桌面）、右下角“更换背景与角色”、不可用页签的“未安装该模组”提示等所有悬停提示（`SetTip`）。
  - 悬停保持 2 秒后开始渐显（约 0.2 秒渐显完成）；移出后直接快速渐出（约 0.07 秒），没有停留；从一个提示按钮直接移到另一个提示按钮时，旧文字先渐出，新文字重新计时 2 秒。
  - 点击不可用功能时的即时错误提示（如“未安装该模组”）仍会立即显示，不受 2 秒限制。
  - 说明：卡片和设置项里**常驻**的副文字（如“选择难度”“打开音乐盒”、预设卡描述、联机设置项说明）本轮没有隐藏，仍常显；本轮改的是悬停提示文本。

## 第九轮反馈修复（2026-12-27：内容警告必须由玩家点击 / 主页图标不再常亮白块）

- **“本游戏包含暴力、自残和各种痛苦场景…”启动警告被自动跳过**：
  - 原因有两处：
    1. 启动时本模组调用 `GameBridge.HideOriginal()`，它会隐藏 `/Canvas` 下的全部原版子物体——其中包括 `/Canvas/Warning`（内容警告页）；因此菜单一建好，警告就被藏掉了。
    2. `OpenRunSettings()` 和 `RestoreOriginal()` 里还分别显式 `contentWarning/tutorialWarning.SetActive(false)`，也会在交接时直接跳过警告。
  - 修复：
    - 启动流程现在会先检查 `PreRunScript.contentWarning`、`tutorialWarning` 和原版开场文本 `ScrollableText.textExists`；只要这些还在显示，本模组**不隐藏原版界面、不构建自己的菜单**，让玩家自己点击。
    - 删除了 `OpenRunSettings()` / `RestoreOriginal()` 中自动关闭 `contentWarning`/`tutorialWarning` 的代码；不再替玩家跳过任何警告。
    - 实测：启动后等待 15 秒、20 秒，警告页都保持原样（两帧截图哈希一致）；左键点击后才关闭并构建主界面。若原版设置/状态本身就不显示警告（如 `didIntro` 已为真），则按原版行为直接进入菜单。
- ** “主界面按钮一直显示悬停亮白状态”**：
  - 原因：上一轮把顶栏左侧“主页 / 设置”图标的**当前页高亮**做成了白色方块（`IconHover` 的 active 态），在主界面时“主页”按钮一直是亮白方块，看起来就像鼠标悬停卡住了；真正的悬停（hover）也是白底，两者几乎一样。
  - 修复：当前页状态改为**图标略亮 + 底部 2px 白色细下划线**；只有鼠标悬停时才出现白色半透明底块；移开即消失。主页/设置图标不再常亮白块；顶栏选中的文字页签（开始/联机/商城等）不变。
  - 说明：右下角白色圆形按钮本身是白色（更换背景与角色按钮），不是悬停高亮；只有悬停时才会多一层浅白并显示“更换背景与角色”提示。

## 第八轮追加修复（2026-12-27：保持白色按钮原图标 / 聊天框设置实时预览）

- **主界面右下角白色按钮图标保持原样**：继续使用原来的白色圆形滑条图标（`sliders`），不再换成图片图标；只有点击行为改为打开“更换背景与角色”，悬停提示为“更换背景与角色”。设置入口仍是顶栏齿轮。
- **修复“设置里调整聊天框数值没有预览”**：
  - 位置：`联机游戏 → 设置 → 聊天`。原版联机模组在打开聊天设置页时会把聊天 HUD 当作预览显示；本模组用自己的 CS2 风格设置页替代了联机模组界面，所以原版的预览条件（原版设置界面处于打开状态）不再成立，预览消失。
  - 现在在聊天设置页直接叠加一个只读的**聊天框预览**（在顶栏/好友栏之上，鼠标可穿透，不挡点击）：
    - 按原版同一套公式实时应用 `聊天栏位置 X/Y`（0–1）、`聊天栏尺寸 X/Y`（0–3）、`聊天栏缩放`（0–2）；拖动滑条时预览的位置、大小、字号立即变化。
    - 预览包含标题“聊天框预览”、示例聊天记录（系统/Experiment/Milky）和底部输入栏，方便判断位置、宽度、高度和字号。
    - `聊天栏预览`（语言障碍/听损时的吐字预览）开启时，在聊天框内显示一行“预览：……”示例；`横向显示聊天栏预览框` 开启时，该预览移到聊天框侧边（聊天框在右半屏则放左侧，否则放右侧）；关闭“聊天栏预览”则只隐藏这行预览，聊天框仍显示。
    - 尺寸 X/Y 或缩放为 0 时预览自动隐藏；切换设置分组/离开联机设置页时自动销毁。预览只读取当前值，不会改动设置值。
  - 测试后已把你的联机聊天设置**精确恢复**（`sizeX=1.091342`、`sizeY=0.7`、`posX=1`、`posY=0`、`scale=0.7674797`、`预览横向=关`；`聊天预览` 保持默认开）。

## 第八轮反馈修复（2026-12-27：磨砂背景 / 更换背景与角色 / 删除主界面角色标志）

- **设置和其它界面后面改为磨砂材质**：
  - 非主界面页面（设置、开始、联机、音乐盒、商城、模组列表等）不再只是把洞口背景压暗显示，而是使用**磨砂背景**：把当前主界面所选背景做高斯模糊 + 深色玻璃罩 + 冷色微光 + 细颗粒，生成预烘焙的磨砂图（`frostcave` / `frostcaveholiday` / `frostload` / `frostwg2..11`），随主界面背景选择一起切换。
  - 实测设置页、开始页：背景呈明显雾化玻璃质感，文字和控件可读；页面内容本身仍保持原有布局。
  - 主界面保持清晰背景，只有非主界面页面使用磨砂。
- **主界面右下角白色按钮改为“更换背景与角色”**：
  - **保持原来的白色圆形滑条图标不变**；悬停显示“更换背景与角色”提示；点击打开面板（设置仍在顶栏齿轮）。
  - **背景**：可选“原版洞口”（即原版洞口 + 节日/Glow/Overlay 效果）、“加载画面 · 星舱”（由原版加载等待界面的 `genbacknew + genpodnew + genover` 合成），以及 10 张“等待画面 · …”（原版加载资源里的 `worldgen2..11`：荧光洞穴、沙地洞窟、水泽树根、巨木森林、雪地营火、蘑菇林地、晶矿洞室、熔岩洞窟、深蓝洞窟、赤红洞窟）。
  - **角色**：可选 Experiment / Milky / Dune，使用原版三套主界面坐姿+眨眼帧（`back15` / `back15milky` / `back15dune` 及各自眨眼帧）；选择只改变主界面展示，不影响游戏内角色选择。
  - 选择会即时应用并保存到 `uc2ui_appearance.json`（`background`、`homeCharacter`）；面板内有“恢复默认”。旧版 appearance 的 `character`/`map`/`weapons` 字段保留但不再使用。
  - 选加载/等待背景时，主界面的默认 Glow/Overlay/节日层会隐藏，只显示所选背景 + 所选角色 + 左下两张卡；选“原版洞口”时恢复这些默认叠加。
- **删除主界面下方“Experiment / 当前角色”文字标志**：主界面不再绘制这两行标签，人物、卡片与右下角按钮保持不变。

## 第七轮反馈修复（2026-12-27：主界面背景/人物色调、开始页签高亮、白色悬停）

- **主界面背景与人物比未装时偏色、更暗**：
  - 原因有两部分：
    1. 原版主菜单在当前日期（12/10–1/4）会自动启用 **Holidays 节日层**：`CaveBackground/ChristmasLights`（彩灯）与 `Floor/ChristmasLights`（圣诞树/礼物/小睡袋）；未装本模组时显示的是圣诞场景，暖光更多、画面更亮。
    2. 原版 `MenuBackground` 在 `Experiment` 之上还有两层**常驻**叠加：`Glow`（`back16`，颜色 0.48/0.37/1.0，α 0.69）与 `Overlay`（`back18`，蓝色）。之前提取 `cavefar` 只用 `back1..14`，漏了这两层和节日层，所以主界面显得更冷、更平、更暗。
  - 修复：主界面现在常驻叠加 `Glow` + `Overlay`（覆盖洞口背景与 EXP，卡片/文字仍在其上）；当游戏处于 Holidays 季节时再加入原版彩灯与圣诞树（`holidaylights` / `holidaytree`）。光晕、节日层和天空色调现在与未装时的图层一致。
  - 说明：按你之前的要求，主界面仍保留“睡袋左下 / EXP 居中 / 两卡左下”的布局；未装时的节日场景是“EXP 在左 / 大睡袋在中间”，所以两者不是逐像素一致，但缺失的图层、色调和节日元素已经补回。Halloween 节日层未单独还原。
- **不在开始页时“开始”页签一直白色高亮**：
  - 原因：`SwitchNow` 里把主界面（Home）映射成了“开始”页签选中（`id == PageHome && pageId == PageStart`），所以主界面和从 Home 进入的其它状态都会高亮“开始”。
  - 修复：只有真正在 `开始` 页时该页签才高亮；主界面/设置不再借用“开始”页签。改为给左侧“主页 / 设置”图标做当前页高亮（Active），选中/悬停的页签才显示白色底板 + 白色下划线。（第九轮已把图标当前页高亮从白块改为底部细下划线，避免看起来像悬停。）
- **按钮悬停不要放大，改为白色高亮**：
  - 移除了所有 `HoverFx` 的悬停/按下缩放，以及顶栏页签文字悬停时的 `1.055` 放大；按钮不再因鼠标移入而变大。
  - 统一改为白色高亮：普通按钮/行悬停叠一层白色（约 12%，按下 20%）；顶栏页签悬停为白色底板 + 白色文字/下划线；主页/设置图标、卡片、预设卡、数值、页面横向页签也各自改为白色高亮层。选中态与悬停态仍能区分。
  - 主界面与设置页实测：“开始”不再常亮，主页图标 / 设置齿轮显示当前页白色高亮。

## 第六轮反馈修复（2026-12-27：预设显示修复 / 角色选择返回 / 更新弹窗关闭）

- **切换预设后主界面显示“自定义”、头像不变**：
  - 原因：预设卡片点击委托里捕获了 `for` 循环变量 `i`（C# 闭包），点击时 `i` 已经是循环结束后的值（7）；`SelectPreset` 用它写 `currentPreset`，于是变成越界值 7。主界面判断 `currentPreset` 不在 0..5 内，就回退成“自定义”和“普通”头像。
  - 修复：每轮用独立的 `presetIdx` 捕获；`SelectPreset` 再按预设名重新定位索引并 `Clamp`；日志会打印“选择预设：relaxed index=1（传入 1）”。已验证切到“惬意”/“荒芜”后主界面显示对应名称与人物图画，再切回“普通”也正确。
- **角色选择页点“返回”回到原版界面**：
  - 新增 `RunSettingsBackHook` 挂在 `CharSelect/Bottom/Back` 上，接管该按钮的 `onClick`（不再执行原版本来的返回），改为调用 `MenuRoot.ReturnFromOriginal()`：关闭原版角色选择/联机界面、重新隐藏原版主菜单、恢复 CS2 开始页并渐显。
  - 交还原版后本模组 Canvas 保持激活但只留透明遮罩（不拦截输入），以便“返回”时恢复；单机与开服状态都已验证：开服时点返回会回到显示 `HOST` 的 CS2 开始页，再点开始仍能重新进入联机角色选择页（“确认”）。
  - 注意：只接管了界面上的“返回”按钮；按 `Esc` 仍走原版/联机模组自己的返回逻辑。
- **更新窗口点“关闭”后回到原版联机界面**：
  - 原因：`Together.UpdateChecker.OpenPopup()` 会顺手打开 `UIMainMenu`；弹窗的“关闭”只关掉弹窗，`UIMainMenu` 仍留在屏幕上（原版联机界面）。我们之前只监听 `UIMainMenu.IsOpen()`，所以看起来像是“回到了原来的多人联机界面”。
  - 修复：更新按钮流程改为监听 `UpdateChecker.PopupOpen`；弹窗关闭后调用 `UIMainMenu.SetOpen(false)` 关闭原版联机界面，再恢复 CS2 页面（联机规则页）并渐显。已实测关闭后回到 `联机游戏 → 连接 → 规则`，日志为“更新界面已关闭，关闭原版联机界面并恢复本菜单”。

## 第五轮反馈修复（2026-12-27：开始页重做 / 角色选择交付 / 自定义难度管理 / 好友栏头像与人数 / 启动主机不切歌）

- **开始页重做**：
  - 左侧栏从顶栏下方一直铺到屏幕底部，并**贴住屏幕左边缘**（和 CS2 一样整条占满左侧，不再留空）；底部依次是“保存自定义难度”和“复制到剪贴板 / 从剪贴板读取”。
  - 右侧预设难度改为 **7 列高卡**（每张约 186×430），直接使用原版六张难度图画（`normal/relaxed/paradise/desolate/unchipped/endless`），不再用星形/地球等简单图标代替；选中仍有白框 + 勾。
  - 介绍文字固定在卡片底部的一定高度内并截断（不再溢出卡片）；“无尽”等带补充说明的长文本也能完整放进卡片。
  - 预设网格**一次滚动一排**：滚轮每次移动一行，拖动滚动条松手后也吸附到整排（`WheelScroller.snapStep`）。超过两排时右侧出现滚动条。
  - 之前跑到屏幕外的“继续冒险 / 新手教程”已移回左侧栏右边的底部；右下“开始”按钮保留，并为好友栏让位。
  - **开始按钮**：点“开始”→ 黑场渐隐 → 恢复原版并直接切到 `RunSettings/CharSelect`（角色选择页，即原版“下一步”后的页面；不再停留在原版主菜单或重复的预设页）→ 渐显。单机时按钮为“开始冒险”，开服/联机时由联机模组接管为“确认”。
- **自定义难度管理**：每张自定义卡片左上角新增“编辑”，打开后可：
  - 重命名（最多 24 字，InputField 可直接输入）；
  - 从六张原版难度图画中选择一张作为卡片图片（默认沿用保存时所在预设的图画，旧数据默认 `normal`）；
  - 删除（第一次点击变为“再次点击确认删除”，第二次才删除）；
  - 保存修改/删除后卡片即时刷新，数据写入 `uc2ui_difficulties.json`（新增 `icon` 字段）。
- **复制 / 读取难度**：开始页左侧栏新增“复制到剪贴板”“从剪贴板读取”，直接调用原版 `PreRunScript.CopyToClipboard()` / `PasteFromClipboard()`，使用原版同样的 GZip+Base64 压缩 JSON 格式（已用真实剪贴板验证，可与原版/其他玩家互通）；粘贴后自动刷新侧栏与卡片并显示提示。
- **启动服务器不切歌**：联机模组（Together）在开服后会在后台打开原版 `runSettingsScreen`（角色选择页），音乐盒模组因此误判并切到“角色选择音乐”。新增 `RunSettingsGuard` 挂在 `runSettingsScreen` 上：CS2 菜单仍在前台时暂缓激活该页，音乐盒保持大厅音乐；点“开始”交还原版前解除守卫并打开角色选择页，此时才切角色选择音乐。已实测开服后日志仍为 `Hall`，点开始后才变为 `ChoosePart`。
- **好友栏头像与加号**：
  - 头像改用**玩家选择角色界面**的原版角色头部（`char1/2/3` 裁出头部，`charhead1/2/3`）；本地玩家按当前所选角色显示，其他成员默认 Experiment 头像。
  - 加号（空位）数量跟随联机规则 **“玩家人数上限”**：总槽位 = 上限值，本地占 1 个，其余在线成员依次填充，剩余为“+”；上限改到 4 时显示 3 个加号，改回 6 时显示 5 个（已实测 6→4→6 并还原）。最高按 12 槽显示。
- **主界面**：左侧“当前难度 / 音乐盒”两张卡从左上角移到**左下角**（底边距 24px），不再占住上方；其余（标题条不凸出、小封面、全局好友栏）保持。

## 第四轮反馈修复（2026-12-27：贴合顶栏 / 数值可编辑 / 音乐盒居中 / 滚动条 / 全局好友栏 / 主界面精简）

- **顶栏下方不再留空**：二级横向菜单紧贴顶栏（一级页签 y=64 起，不再有 8px 顶部空隙）；三级菜单紧贴二级；本机设置页签同样贴顶栏。
- **数字与步进**：
  - 规则滑条的数值右边缘与下方开关框右边缘对齐；本机设置整数步进的数字放回 − / + 中间（原来数字块压住减号、显示被裁成 “60/00/00/30”），并将所有整数/浮点显示改为可编辑数字。
  - 所有数值项（规则滑条、联机设置浮点、本机设置浮点/整数、开始页数值）**点击即可编辑**；按 Enter 或点击别处保存；开始编辑时输入框清空、用占位显示旧值，避免拼接成 500 之类的错误。
  - 百分比项（胶片颗粒、亮度增益、屏幕抖动等）：输入 `50` 即 50%，自动补 `%`；底层 0..1 的字段会正确换算后写回。
  - 滑条竖条手柄长度改为 24px（开始页 18px）：比最初 40px 短、比之前 14px 长，取中间值。
- **是/否开关去掉勾**：打开=纯白底黑边方块，关闭=黑底白边方块；不再在白色块里画勾。
- **音乐盒页**：
  - 封面/“？”在方框内**居中铺满**（去掉底部原本多留的 34px，它导致所有封面和问号整体偏上）。
  - 删除顶部提示行和右上角说明，只保留一行“共 109 首音乐盒”；无二级/三级菜单，列表上移占满高度，底部只留 24px。
  - 移除右下 ▲▼；改用自动滚动条 + 滚轮。
- **滚动条与阻尼**：`WheelScroller` 自动在视口右缘生成可鼠标左键拖动的滚动条（悬停/点击轨道/拖动都可用）；滚轮滚动使用 `SmoothDamp` 阻尼动画。已实测音乐盒、规则列表、开始页侧栏的滚动条。
- **全局好友/大厅成员栏**：从 PageHome 移到 MenuRoot 顶部层级，**所有页面右侧都显示**（主界面、联机、设置、开始、音乐盒、模组、商城），悬停展开；联机全屏更新弹窗、退出确认、淡出时自动隐藏/收起。联机/设置/开始/模组等页面右侧控件与内容已为 64px 好友栏让位。
- **主界面精简**：左侧只保留“当前难度”和“音乐盒”两卡（删掉“联机游戏”卡）；标题底条宽度改为与卡片一致 260px，不再向右凸出；音乐盒封面缩为 108×108 小图，名称与“打开音乐盒”放在下方。

## 第三轮反馈修复（二级/三级横向菜单深色底条）

- **二级横向菜单**（联机页 `服务器列表/连接/设置/关于`、本机设置页签）增加**整宽深蓝灰底条**（`#12273a`，约 95% 不透明）。
- **三级横向菜单**（联机页 `玩家/规则/资料`、`常规/聊天/语音聊天/用户界面/皮肤`）增加**整宽近黑底条**（`#08131d`，约 97% 不透明）。
- 两层之间有细分隔线；顶栏保持原有暗色纹理。效果类似 CS2 的阶梯式菜单栏，层级一眼可分。
- 已实机验证：联机规则页、联机设置页、本机设置页。

## 第二轮反馈修复（2026-12-26 晚）

- **规则分类可展开 / 收起**：分类标题整行命中区修复（原来只有居中的 100×100 可点，点左侧标题无反应）；展开/收起后保持原滚动位置，不会跳回列表顶部；切换规则后“已改动”数量刷新。已实机验证“大厅与加入”“文字聊天”等分类的展开与收起。
- **更新按钮位置**：从左上角（与一级页签同一行）移到**规则搜索框正上方**、右对齐；左上角不再有按钮抢位置。关于页仍保留“查看版本、下载地址与联机群”入口。已复测点状态按钮打开原生“版本与联机信息”弹窗、关闭恢复本菜单。
- **字号层级**：顶栏一级页签 23px（“开始”31px）> 页面一级横向页签 20px（服务器列表/连接/设置/关于）> 二级横向菜单 16px（玩家/规则/资料、常规/聊天/语音聊天/用户界面/皮肤，以及本机设置页签）。
- **是/否开关更明显**：打开（是）= **白底黑边方块**；关闭（否）= **黑底白边方块**（第四轮按反馈去掉白块里的勾）。规则、联机设置、本机设置、开始页自定义难度、隐藏 IP/显示密码全部统一。已实机验证切换、写回与“已改动”计数。

## 本期改动（相对上一版）

- **列表滚动**：`WheelScroller` 修正为“内容顶部锚定、向下滚动让内容上移”，范围改为 `[0, max(0, 内容高度 - 视口高度)]`；另加 `Input.mouseScrollDelta` 兜底，指针在子按钮上也能滚。第四轮起每个可滚动列表都会自动生成右缘滚动条并带阻尼（原来的右下 ▲▼ 已移除），已验证可以滚到第 109 个（最后一行完整可见）。
- **去掉重复标题**：联机页不再在左上角重复写“联机游戏”；音乐盒页也不再重复“音乐盒装备”；顶栏页签即页面标题。本机设置页的二级页签移到顶栏下方。
- **背景往左下移**：发现睡袋是独立图层（`back12`），现在在生成 `cavefar` 时把睡袋层单独放到**左下角**，原来的中间区域露出地面；**EXP 人物保持原位置**。鼠标视差保留。
- **游戏原生开关**：用游戏素材 `uiBlockSmall`（黑底白边像素方块，关闭）+ 反色版 `gameblockon`（白底黑边，打开）替换自绘胶囊开关；联机页、设置页、开始页自定义难度统一使用。第四轮起打开状态不再显示勾。
- **游戏字体**：所有文本（含设置项、联机项、输入框）改用游戏已加载字体；日志显示当前选用 `RetroGaming_100`。详见“字体与配色”。
- **更新按钮**：显示修饰版自带的更新状态按钮 +“重新检查”；状态按钮打开联机模组原生“版本与联机信息”弹窗，关闭后恢复本菜单。第二轮已将其从左上角移到规则搜索框正上方；关于页也加了“查看版本、下载地址与联机群”。
- **音乐盒立即生效 + 持久化**：点击封面直接反射调用 `SetMusicBox(name, true)`，并立即写入音乐盒模组自己的私有 `_cfg` 配置与游戏 `settings.json`；已验证重启后仍保持所选音乐盒。
- **规则改动计数**：切换规则开关后重建规则列表，分类头的“已改动”数量会刷新。

## 构建 / 安装

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 `
  -GameDir "D:\Application\游戏\Casualties Unknown V1.1.0" -Install
```

- 使用系统自带 .NET Framework `csc.exe`（C# 5 语法）离线编译，不联网。
- `-Install` 会把 `dist\CSTCU.dll` 复制到
  `<游戏目录>\BepInEx\plugins\CSTCU\`，并清理旧的 `UnknownCasualtiesCS2UI` 插件目录。
- 只新增这一个文件夹，不修改其它模组与游戏文件；卸载时删除该文件夹即可。
- 若 `obj\Lobby2D\cavefar.png` 不存在，`build.ps1` 会自动调用 `tools\lobby-art.py` 从游戏本体提取素材。
- 素材重新生成（需要 Python + UnityPy + Pillow + numpy）：

  ```powershell
  python .\tools\lobby-art.py "D:\Application\游戏\Casualties Unknown V1.1.0"
  ```

  输出到 `obj\Lobby2D\`，构建时以 `Lobby.<key>` 资源内嵌进 DLL。

## 素材（全部来自游戏本体）

| 资源 | 来源 | 说明 |
|---|---|---|
| `cavefar.png` | `sharedassets0.assets` 的 `back1..back14` | 洞口背景。`back12`（睡袋）单独取出后覆盖到左下角 `(380,720)`，其余层保持原构图 |
| `seat0/1/2.png`、`seatface.png` | `back15` 系列 | 原版 EXP 坐姿与眨眼帧；`seatface` 为旧版成员栏头像（保留兜底） |
| `charhead1/2/3.png` | `char1/2/3` | 玩家选择角色界面三个角色的头部裁剪（截取头部区域后居中成方图，用于好友栏头像） |
| `glow.png`、`overlayback.png` | `back16`、`back18` | 原版主菜单常驻的 Glow（紫蓝叠加）与 Overlay（蓝色叠加）图层 |
| `holidaylights.png`、`holidaytree.png` | `christmaslights`、`christmastree` | 原版 12/10–1/4 节日层的彩灯与圣诞树/礼物（主界面按季节叠加） |
| `loadbg.png` | `genbacknew`+`genpodnew`+`genover` | 原版地图加载等待画面（星舱+星空，不含角色）；作为可选主界面背景“加载画面 · 星舱” |
| `bgwg2..11.png` | `worldgen2..11` | 原版地图生成/等待画面插画；作为可选背景“等待画面 · …” |
| `seatm0..2.png`、`seatd0..2.png` | `back15milky*`、`back15dune*` | Milky / Dune 的主界面坐姿与眨眼帧（与 Experiment 的 `seat0..2` 对应） |
| `charthumb1/2/3.png` | 由三套坐姿裁剪 | 更换角色面板的头像/缩略图 |
| `frostcave.png`、`frostcaveholiday.png`、`frostload.png`、`frostwg2..11.png` | 由对应背景模糊/压暗 | 非主界面页面的磨砂背景（随主界面所选背景切换） |
| `campcard.png` | 洞口背景 + 坐姿 EXP | 主界面“单人游戏 / 联机游戏”卡片封面 |
| `normal/relaxed/paradise/desolate/unchipped/endless.png` | 原版难度徽章 | 当前难度卡片与预设方块 |
| `gameblock.png`、`gameblockon.png` | `uiBlockSmall` | 游戏原生像素开关：关闭=黑底白边；打开=反色白底黑边（无勾） |
| `lines/shadow/sliders.png` | 游戏 UI 装饰 | 细线、阴影、滑条底图 |

> 仓库中的 `src/Stage/`、`src/Ui/StageView.cs`、`tools/preview/` 是早期 3D 舞台实验遗留，**当前界面不实例化、不接入**；当前主界面只使用上述 2D 图片与 uGUI 控件。

## 界面说明

### 顶栏

- 左：`主界面`（房子）、`设置`（齿轮）、`返回桌面`（电源）。电源弹出灰色遮罩确认框（取消 / 返回桌面）。
- 中：`模组列表` `联机游戏` `开始` `音乐盒装备` `商城`。
  - 未检测到联机模组（`CasualtiesMP`）时“联机游戏”置灰并提示；未检测到音乐盒模组（`ucmb.box`）时“音乐盒装备”置灰并提示。
  - 悬停提亮 + 底部指示条滑入；选中为深蓝灰背板 + 白色指示条。
- 右：当前会话状态（单人游戏 / HOST / CLIENT + 人数）与游戏版本。
- `Esc`：关闭弹窗 → 回到主界面 → 再按弹出返回桌面确认。
- 顶栏图标与文字使用游戏字体；左上角图标已修正（home / gear / power 均为线框，不再变成实心方块）。

### 主界面（房子）

- 背景：默认“原版洞口”场景（可在右下角白色按钮里换成原版加载/等待画面）；睡袋在左下方；背景视图略微放大（overscan 60）并跟随鼠标做原版风格视差（两段阻尼 + Perlin 漂移）。
  - 按原版 `MenuBackground` 的图层顺序补回了常驻的 **Glow**（`back16`，紫蓝 0.48/0.37/1.0，α .69）与 **Overlay**（`back18`，蓝色）叠加层，覆盖背景和 EXP；
  - 12/10–1/4（游戏 `SeasonalManager` 的 Holidays）会再叠加原版 **彩灯** 与 **圣诞树/礼物**，与未装时的节日氛围一致；其它季节/日期只保留 Glow + Overlay。
- 人物：原版 EXP 坐姿（`seat0/1/2` 眨眼循环），位置固定在画面中下方（不随背景移动）；下方名字“Experiment / 当前角色”。
- 左侧两张卡片（高度 330 / 232）**贴在左下角**（底边距 24px，不再占据左上角）：
  1. **当前难度**：难度徽章、名称、“选择难度”；标题条与卡片同宽 260。
  2. **音乐盒**：108×108 小封面（读取 `data\<name>\cover.*`，带缓存）；无封面时“？”居中；多后缀/损坏封面显示“封面无法正常显示”；名称与“打开音乐盒”在下方；标题条同样 260 宽。
- 右下角滑杆按钮 → 本机设置页。
- 好友/大厅成员栏：由 `LobbyRail` 全局显示在所有页面右侧（本页也显示），位于顶栏下方，悬停从 64 展开到 324，延迟 0.16s 收回；显示大厅成员头像/名称与空位；头像来自原版角色选择界面的头部（本地按当前角色）；加号数量跟随联机规则“玩家人数上限”；底部有“单人游戏”“联机游戏”入口；右侧控件已让位。
- 背景默认洞口 + 单人 EXP；**不实现**“多人加入后背景多一个人/队友站到身后”。

### 音乐盒装备

- 列表来自音乐盒模组 `ucmb.box` 下拉选项（当前环境为 109 个，含第 0 项“游戏默认”）。
- 点击方框立即装备：反射调用 `SetMusicBox(name, true)`，写游戏 `ucmb.box` 设置并保存音乐盒模组 `_cfg`，**立即切歌并刷新主界面封面/名称**；重启后保持。
- 顶部只有一行 **“共 109 首音乐盒”**（无提示行、无右上角说明）；没有二级/三级菜单，列表直接占用上方空间，底部仅留 24px。
- 封面：每个方框内 4px 内边距等比铺满并**居中裁切**；“？”也在方框中心（原来的底部 34px 留白已去掉）。
- 滚动：鼠标滚轮 + 自动生成的右缘滚动条（可鼠标左键拖动）；滚轮带阻尼动画；已实测滚到底部后最后一项完整可见。
- 封面状态：无 cover → “？”；单个 cover → 等比铺满；同名多后缀 → “封面无法正常显示”；解码失败按异常处理。
- 装备反馈通过选中高亮/“已装备”徽标与日志体现，不再占用顶部文字行。

### 联机游戏（映射联机模组原窗口）

保留本模组顶栏，联机内容放在顶栏下方；使用 CS2 二级横向页签，点击切换：

- 一级页签（主）：`服务器列表` / `连接` / `设置` / `关于`；紧贴顶栏（y=64 起，无顶部空隙），下方是整宽深蓝灰底条（二级横向菜单）。
- 二级页签：
  - `连接` → `玩家` / `规则` / `资料`
  - `设置` → `常规` / `聊天` / `语音聊天` / `用户界面` / `皮肤`
  - 紧贴上一级，下方是整宽近黑底条（三级横向菜单），与上一级之间有细分隔线。
- 页面右侧预留 40px，加上原有 46px 边距，共为全局 64px 好友栏让出约 86px；在 1920 宽画布上内容右边缘约 1834。
- **更新按钮**：位于规则页**搜索框正上方**（右对齐）：联机模组 `UpdateChecker` 的状态按钮（如“离线信息 · 查看”“有新版本推送”“检查中…”）+“重新检查”。状态按钮调用 `UpdateChecker.OpenPopup()` 打开原生更新/版本弹窗，期间隐藏本菜单；关闭后自动恢复本菜单。关于页也提供“查看版本、下载地址与联机群”；其它一级页可从“关于”进入更新入口。
- **连接**：
  - 右侧“通过 IP 直接连接”面板：服务器名称、IP:端口 + 隐藏 IP、用户名 + 颜色 + 色块、密码 + 显示、启动主机 / 连接客户端（运行中变为断开/停止）、状态消息、模组版本。
  - `玩家`：离线提示或在线玩家列表。
  - `规则`：预设名称、保存/删除/上一下一选择/重置、搜索框；分类手风琴（默认 `大厅与加入` 展开）——**整行标题可点**，点击展开/收起，重建后保持滚动位置；每个规则按其类型显示游戏原生开关（白=是/黑=否，无勾）、滑条、可编辑数值、数值步进、文本输入或只读值；数值/开关改动后分类头“已改动”即时刷新（数值编辑不会重建整页）；内容溢出时右侧出现可拖动滚动条。
  - `资料`：睡眠三选、10 项同意矩阵（陌生/信任 `< >`）、信任列表、封禁列表。
- **设置**：
  - `常规`：游戏设置入口、重新加载界面贴图。
  - 其余分类：联机模组设置项（bool / float / choice），使用游戏原生开关/滑条/步进；浮点数值点击可编辑（Enter/失焦保存）；底部“恢复默认设置”“保存”；内容溢出时右侧出现可拖动滚动条。
- **服务器列表**：搜索、刷新、离线提示、IP 直连与列表（离线时不会伪造服务器）。
- **关于**：版本/构建/更新状态、GitHub/下载/联机群按钮、打开本模组设置。
- **启动主机时的音乐**：`启动主机` 后联机模组会在后台激活原版 `runSettingsScreen`（角色选择页）——`RunSettingsGuard` 在 CS2 菜单仍在前台时把它暂缓，音乐盒保持大厅音乐；点“开始”渐隐到角色选择页时守卫解除，此时才播放角色选择音乐。已实测开服后日志保持 `Hall`，点开始后变为 `ChoosePart`。
- **更新/版本窗口**：状态按钮打开的更新窗口会同时打开联机模组的 `UIMainMenu`；关闭弹窗后本模组会自动关闭该原版联机界面并回到 CS2 当前页面（例如规则页），不再停在原版联机界面。
- **角色选择返回**：角色选择页的“返回”会回到 CS2 开始页；开服时保留大厅角色选择状态，可再点开始进入。
- 所有联机操作通过 `src\Compat\TogetherApi.cs` 反射调用联机模组现有方法/属性，不改联机模组代码、不修改它的设置界面文件。

### 设置（本机游戏设置）

- 二级横向页签：`视频` / `音频` / `游戏` / `键盘·鼠标` / `语言` / `制作人员`；紧贴顶栏，字号 16px（小于顶栏与页面一级页签），背后是整宽深蓝灰底条。
- 只列原版设置（按原版名字白名单），改动即时生效并写回 `settings.json`。
- bool 项使用游戏原生方形开关：**打开=纯白块（无勾），关闭=黑底白边**；滑条手柄为 24px 高的竖向小胶囊。
- 整数步进：数字在 − / + 正中间（不再压住减号）；数字和浮点值都可点击编辑。
- 浮点/百分比：点数字输入 `50` 并 Enter/点击别处 → 显示 `50%`（底层 0..1 的设置会按百分比换算）；亮度增益等同样可编辑。
- 内容溢出时右侧出现可拖动滚动条；字体统一为游戏字体。
- 语言页读取游戏 `Lang` 目录；切换走原版 `Locale.ChangeLanguage`，场景重载后回到设置页。
- 制作人员页静态文案。

### 开始（难度）

- **左侧栏**：从顶栏下方一直铺到屏幕底部并贴住屏幕左边缘（底下不留空），标题“自定义难度”，内容为原版 `RunSettings.settingTypes` 全部项（开关 / 滑条 / 下拉循环），与 `PreRunScript.runSettings` 实时同步；bool 项使用游戏原生开关（白=是/黑=否，无勾）；浮点/百分比数值点击可编辑（如输入 50 → 50%）；内容溢出时右侧出现可拖动滚动条（手柄 18px）。
- 左侧栏底部：**“保存自定义难度”** + **“复制到剪贴板” / “从剪贴板读取”**（与原版 `PreRunScript` 的压缩剪贴板格式互通）。
- **右侧预设**：7 列高卡（约 186×430，和 CS2 卡片一样竖长），共 6 个原版预设 + 若干自定义难度；卡面使用原版难度人物图画（`normal/relaxed/paradise/desolate/unchipped/endless`）而不是简单图标；选中为白框 + 勾；点击预设走原版 `PreRunScript.ApplyPreset`。
- 每张卡片底部固定区域显示名称与介绍（超出截断，不会溢出卡片）；自定义卡片左上角有“编辑”按钮。
- **自定义难度管理**：保存后可在卡片“编辑”里改名（≤24 字）、换图（六张原版图画之一）、删除（两次点击确认）；保存修改/删除后即时刷新。自定义数据存到 `uc2ui_difficulties.json`（`name` / `icon` / `values`）。
- **滚动**：预设网格超过两排时出现右侧滚动条；滚轮一次移动一排，拖动滚动条松手后吸附到整排（`snapStep`）。自定义超过 7 个时自动换到下一排。
- **继续冒险 / 新手教程**：位于左侧栏右边的底部（不再跑到屏幕外）；“继续冒险”打开存档列表；“新手教程”走原版。
- **开始**：黑场渐隐 → 恢复原版并直接进入 `RunSettings/CharSelect` **角色选择页**（不是 Presets 页，不回到原版主菜单）→ 渐显。单机显示“开始冒险”；联机大厅中由联机模组接管为“确认”。（联机模组启用时会拦截原版单人开始并提示停用联机模组或先开服，这是 Together 自身行为。）
- **返回**：角色选择页左下角“返回”已接管——点它不会回原版页面，而是关闭原版角色选择/原版联机界面、恢复 CS2 开始页并渐显；开服状态下会保留大厅角色选择状态，再点“开始”可重新进入。`Esc` 仍按原版/联机模组逻辑。

### 模组列表 / 商城

- 模组列表：只读列出 BepInEx 已加载插件（名称 / 版本 / GUID），本模组带蓝条；不启停。
- 商城：置灰占位“商城暂未开放”。

## 字体与配色

- 字体从游戏当前已加载的 `Font` 中挑选：优先 `RetroGaming_100`；其次 `Retro Gaming`、`unifont` 等；日志会列出全部可用字体与最终选择。所有 `Ui.Txt`（设置项、联机项、输入框、滑条数值等）共用 `Ui.Font`。
- BepInEx 配置 `General.Font` 可强制指定字体名（例如 `unifont-17.0.04`）；留空跟随游戏当前字体。
- 当语言强制 `forceUnifont` 时回退到 unifont，保证中文可读。
- 字号层级：顶栏一级 23px（“开始”31px）> 页面一级横向页签 20px > 二级横向菜单 16px；`TabStrip` 里 `primary=true` 为 20px，`primary=false` 为 16px。
- 横向菜单背景层级：顶栏为暗色纹理；二级为整宽深蓝灰条 `#12273a`；三级为整宽近黑条 `#08131d`；两层底部各有一条细分隔线（`TabStrip.Backdrop`）。
- 游戏使用线性色彩空间；半透明浅色会明显变亮，顶栏/页签选中底板已按实测调到深蓝灰。
- 开关：关闭 = 黑底白边（`uiBlockSmall`）；打开 = 纯白底黑边（反色 `gameblockon`，**无勾**）；悬停时底板泛青并叠加白色高亮。白/黑对比明显。
- 悬停反馈：按钮/卡片/页签**不再缩放**；统一使用白色高亮：
  - 顶栏页签：悬停白色底板 + 白色文字/白色下划线；选中页签同样白色文字 + 白色下划线；
  - 主页/设置图标：当前页为更亮的白色方块，悬停为浅白方块；
  - 卡片、预设卡、数值、页面横向页签：各自带白色叠加/白色底板；
  - 其余按钮/行：`HoverFx` 自动在最上层加一层白色（悬停 12%、按下 20%），不拦截点击。
- 滑块手柄：规则/联机设置/本机设置 24px 高（宽 12），开始页 18px 高（宽 10）；Slider 的 Handle 会被拉到 HandleArea 高度，因此用负的 `sizeDelta.y` 取中间长度。
- 数值编辑（`EditableNumber`）：点击数字 → 输入框清空并以占位显示旧值 → 输入新数字 → Enter 或点击别处保存；百分号/后缀由页面格式化补回；输入过程中合法值即时应用，失焦/页面重建也不会丢。

## 配置

`BepInEx\config\com.everywhere.unknowncasualties.cs2ui.cfg`

| 键 | 默认 | 说明 |
|---|---|---|
| `General.Font` | 空 | 强制 UI 字体名；空 = 跟随游戏加载字体（当前为 RetroGaming_100） |
| `Lobby.DisplayName` | 空 | 仅本地显示的玩家名；空 = 使用角色名“Experiment” |

音乐盒的连接与配置仍然由音乐盒模组自己的 `BepInEx\config\com.everywhere.unknowncasualties.musicbox.cfg` 管理；本模组只是在其上写入选择并立即生效。联机模组的规则/设置写入其原有的 `mp_settings.json` 等文件。

## 目录结构

```
src/
  Plugin.cs              BepInEx 入口：发现原版菜单 → 隐藏 → 建 Canvas；注册 Font / DisplayName 配置
  Ui/
    MenuRoot.cs          总控：Canvas、顶栏、背景/视差、页面切换、提示、退出确认、更新弹窗交接、开始→角色选择渐隐/渐显
    Theme.cs Icons.cs SpriteBank.cs Ui.cs HoverFx.cs IconHover.cs
    HoverFx.cs           悬停白色高亮（不再缩放）；IconHover.cs 顶栏图标白色当前页/悬停高亮
    HomeLook.cs          主界面背景/角色素材 key、磨砂背景 key 与标签映射（src/Data）
    Store.cs             保存 background / homeCharacter；旧 appearance 字段保留未用
    PreviewLayer         联机设置→聊天 的聊天框预览层（MenuRoot 根节点，顶栏/好友栏之上）
    PageMultiplayer.cs   BuildChatPreview / RefreshChatPreview / ClearChatPreview 实现实时聊天框预览
    GameFont.cs          从游戏已加载字体中选择并缓存
    GameToggle.cs        游戏原生开关（关闭 uiBlockSmall / 打开 gameblockon；不画勾）
    EditableNumber.cs    可点击编辑的数值（清空+占位、Enter/失焦保存、即时应用）
    TabStrip.cs          CS2 横向页签（主/次两种样式 + 整宽深色底条 Backdrop）
    WheelScroller.cs     滚轮滚动（顶部锚定 + 范围 [0,maxY] + mouseScrollDelta 兜底 + 阻尼 + 自动滚动条 + 按行吸附）
    ScrollBarHandle.cs   自动滚动条的鼠标左键拖动/点击轨道处理
    LobbyRail.cs         全局好友/大厅成员栏（所有页面右侧，悬停展开；角色头部头像；加号跟随人数上限）
    LobbyArt.cs          内嵌素材加载、封面缓存、封面裁切、GameBlock/GameBlockOn
    PageHome.cs          主界面：洞口+睡袋背景、EXP 坐姿、左下角当前难度/音乐盒两卡
    PageMusic.cs         音乐盒列表、立即生效、居中封面、单行数量、自动滚动条
    PageMultiplayer.cs   联机模组映射（服务器/连接/设置/关于、规则/资料/玩家、更新按钮、可编辑数值）
    PageSettings.cs      本机游戏设置（二级页签、游戏开关、可编辑数字、百分比换算）
    PageStart.cs         开始页：全高侧栏、7 列原版图画高卡、自定义难度改名/换图/删除、复制/读取剪贴板、行吸附滚动
    PageMods.cs PageStore.cs PageBase.cs
  Compat/GameBridge.cs   原版/其它模组桥接（隐藏恢复菜单、设置、存档、音乐盒、联机模组检测、立即切歌+配置保存、角色选择页开关/守卫）
  Compat/RunSettingsGuard.cs  联机模组在后台打开原版角色选择页时暂缓显示，避免音乐盒误切“角色选择音乐”
  Compat/RunSettingsBackHook.cs  接管原版角色选择页“返回”按钮：关闭原版页面并恢复 CS2 开始页
  Compat/TogetherApi.cs  联机模组反射封装（网络、规则、设置、资料、服务器、更新按钮）
  Data/Store.cs          本模组持久化（自定义难度 name/icon/values 等）
  Stage/ StageView.cs    （遗留 3D 实验，不接入当前界面）
tools/lobby-art.py       从游戏本体提取并生成 2D 素材
build.ps1                离线 csc 构建脚本（-GameDir / -Install）
docs/测试清单.md          实机验收清单
screenshots/             本版实机截图与总览图
dist/                    输出 DLL
```

## 已知限制 / 未完成

1. 等待界面、角色选择界面、进入世界后的界面仍为原版；点“开始”会渐隐到原版**角色选择页**（`CharSelect`）。点“返回”会回到本模组的 CS2 开始页；点“开始冒险/确认”则交给原版/联机模组流程（本模组菜单不再显示）。联机模组（Together）启用时会拦截原版单人开始（提示需停用联机模组或先开服），这不是本模组导致的。
2. 联机大厅不渲染多人背景/队友站身后；全局好友/大厅成员栏只显示成员列表（本地成员用当前所选角色的角色选择头部，其他成员默认 Experiment 头部）。跨客户端自定义形象同步未做。
3. 服务器列表在离线/未连 Steam 时只显示提示与 IP 直连；开服/联机逻辑仍由联机模组负责。
4. 更新检查依赖联机模组的 GitHub/备用发布页网络；离线时显示缓存/“离线信息 · 查看”或“暂时无法检查”。更新弹窗为联机模组原生界面。
5. 音乐盒封面只读取模组 `data\<name>\cover.*`；音乐盒数量以当前安装数据为准。
6. UI 使用游戏 legacy `Font`（`RetroGaming_100`），不是 TMP SDF；与游戏内 TMP 字形可能有细微差异；语言强制 unifont 时按 unifont 显示。
7. 本机设置页只列原版游戏设置，不列其它模组注入项；联机模组设置走联机页。
8. 滚轮依赖真实鼠标输入；在不能注入鼠标滚轮的远程/无焦点环境中，可拖动每个列表右缘的滚动条（音乐盒、规则、设置、开始页、模组列表都支持）。滚轮另带 `Input.mouseScrollDelta` 兜底与阻尼动画。
9. 好友/大厅成员栏是全局浮层：收起时各页已为其让出右侧 64px；悬停展开到 324px 时会盖住当前页右侧内容（联机连接面板等），移开后恢复。
10. 百分比字段的编辑按显示单位输入（50 → 50%）：本机设置中底层为 0..1 的百分比字段（胶片颗粒、亮度增益、屏幕抖动等）会自动除以 100 写回；联机规则/设置与开始页按其显示单位直接写回。
11. 商城为占位。
12. 自定义难度的图片只能从六张原版难度图画中选择（不能导入任意图片文件）；名称最长 24 字；旧版本保存的自定义难度没有 `icon` 字段时默认使用 `normal`。
13. 好友栏总槽位按“玩家人数上限”显示（最高 12 槽），空位为“+”；在线成员超过上限时按上限截断。其他成员的精确角色形象未从联机模组读取，统一用 Experiment 头部。
14. 预设难度滚动“一次一排”在滚轮与滚动条拖动松手时生效；滚动条拖动过程中仍可自由拖动，松手后吸附到整排。
15. 复制/读取难度使用原版 `PreRunScript` 的压缩剪贴板格式；如果剪贴板被其他程序占用或内容不是该格式，会提示读取失败。
16. 角色选择页的“返回”按钮已接管（单机/开服都回 CS2 开始页）；`Esc` 仍按原版/联机模组逻辑，可能回到原版界面。开服时按 `Esc` 可能同时触发联机模组的返回房间逻辑。
17. 更新弹窗关闭时会自动关闭 `UIMainMenu` 并回到本模组当前页面；如果联机模组之后自行再次打开它的界面，本模组不会强行关闭，除非再次进入更新/联机界面流程。
18. 主界面的节日层只在 Holidays（12/10–1/4）叠加；Halloween 未单独还原。节日装饰只加在主界面，其它页面仍是普通的洞口背景。
19. 主界面保留“睡袋左下 / EXP 居中 / 两卡左下”的布局，与未装时节日场景的“EXP 在左 / 大睡袋居中”构图不同；补回的是图层、色调和节日元素，不是逐像素原版构图。
20. 悬停反馈统一改为白色高亮；页面/弹窗内所有 `HoverFx` 按钮不再做悬停/按下缩放（含顶栏页签字号放大）。
21. 非主界面页面的磨砂背景是**预生成**的模糊图（随主界面所选背景切换），不是运行时实时高斯模糊；主界面保持清晰。切换背景/角色时磨砂图会同步换。
22. “加载画面 · 星舱”由原版加载等待界面的星舱与星空层合成，去掉了原本站在星舱里的小角色（主界面会叠加你选中的坐姿角色）；`等待画面` 10 张来自 `worldgen2..11`。Halloween 节日层仍未单独还原。
23. 主界面角色（Experiment/Milky/Dune）只改变主界面展示；不会改动游戏内的角色选择（`PreRunScript.characterSelected`）或存档。旧版 `uc2ui_appearance.json` 里的 `character/map/weapons` 保留但不再参与本模组界面。
24. 右下角白色按钮现在是“更换背景与角色”，不再打开设置；设置入口改为顶栏齿轮图标（原来就有）。
25. 选“加载画面/等待画面”背景时，主界面会隐藏原版洞口的节日层与 Glow/Overlay（这些层只适用于原版洞口），只显示所选背景、所选角色、阴影与左下两张卡；切回“原版洞口”后恢复。
26. 聊天框预览是本模组在自定义联机设置页里补的**只读示例预览**（不是原版聊天 HUD 本体，也不模拟真实打字/语言障碍规则）；它按原版位置/尺寸/缩放公式摆放，并让两个“预览”开关有可见反馈。聊天设置值本身仍由原版联机模组保存。
27. 聊天框预览叠在顶栏/好友栏上方（与原版聊天 HUD 一致，位置 Y=0 时会盖住顶栏）；鼠标可穿透预览操作下面的设置控件。
28. 启动时的内容警告/教程警告/开场文本由原版显示与关闭；本模组只在它们全部关闭后才接管菜单。若原版状态本身跳过（`didIntro`、跳过开场设置、教程状态等），则不会出现警告，这是原版行为，本模组不额外干预。
29. 当前页图标（主页/设置）只用底部细下划线 + 图标略亮表示，不再用常亮白块；悬停时才是白色半透明底。右下角白色圆形按钮本身是白色，不是悬停态。
30. 悬停副文字（tooltip）现在需要悬停满 2 秒才渐显，移出立即渐出；点击不可用功能的即时错误提示不受影响。卡片/设置项里常驻的说明文字仍常显；若希望它们也改为悬停显示需另行调整。
31. 右下角按钮悬停高亮限制在圆圈内部（圆形 38px，悬停约 16% 白），不会再出现方形白色叠层。
32. “覆盖当前配置”只覆盖数值，不修改名称/图片；改名/换图仍走自定义卡片左上角“编辑”。修改左栏后如果不点“覆盖当前配置”而切换到其它难度，未覆盖的临时修改不会写回该自定义难度。
33. 滑条点击定位作用于整条滑轨（高约 18–26px 的可点击区域）；点击后握把直接跳过去，仍可继续拖动。若想微调单个数值，也可使用右侧数字输入框。
34. 悬停副文字等待已按反馈从 3 秒缩短为 2 秒；渐显约 0.2 秒，移出渐出约 0.07 秒；点击不可用功能的即时提示仍立即出现。
35. 真实“第二名玩家加入/退出”未能在本机验证：第二个游戏实例会直接退出（当前环境只能跑一个实例）。成员字段读取、自动刷新与停止主机后的清空已实现并验证；建议用两台机器或两个账号实际加入/退出一次确认无残留。
36. “是否启用CSTCU界面”的切换只在本次运行内生效，每次启动默认启用 CS2 界面；关闭后可通过左上恢复条、Ctrl+F9 或原版设置→视频的同一开关切回。原版设置里的同一开关已在第十三轮实际打开验证：原版模式下显示未勾选，勾选后渐显回 CSTCU 界面；`settings.json` 的 `cstcu_enabled` 随开关同步。第十三轮追加修复了“原版设置里勾选切回 CSTCU 后再切回原版，原版开关 UI 仍显示是”的问题：现会就地刷新原版 Toggle，保持滚动位置，单击一次即可切回。
37. 恢复快捷键是 Ctrl+F9；单独 F9 会同时触发 MEDICAL HUD 的设置窗口（已实测冲突）。
38. 二级页签动画只加在 设置 页（视频/音频/游戏/键盘鼠标/语言/制作人员）；联机页一级/二级页签仍是即时切换；若也要动画可再扩展。
39. 联机聊天/语音按键现在在“设置→键盘/鼠标”顶部的“多人模式按键”区修改；聊天/语音页底部按钮负责显示当前键并跳到那里（与原版 Together 的跳转逻辑一致）。
40. “连接客户端”只负责发起连接；没有主机监听时会停在“连接中……”，需要点“中止连接”。真实连上主机并进入房间的完整流程未能用第二实例验证。
42. 大厅成员栏：单人/离线时主名称显示玩家名（配置的本地显示名 → 联机用户名），第二行只显示“本地玩家”；联机时主名称同样是玩家名，第二行仍保留角色 + 有/无芯片（之前要求的信息）。不再用角色名当成员名。
43. “联机游戏模式”面板是 CSTCU 自己实现的同功能 UI（不是弹出修饰版 P6 原生窗口），底层调用相同的 `GamemodeManager` / `BattleRoyale` / `ApplyGameRules`；只有主机在房间内时可切换。
44. 切到原版界面时会关闭本模组的 `RunSettingsGuard`，原版联机菜单/原版设置可正常打开；切回 CSTCU 时恢复拦截。原版模式下本模组仍保留左上恢复条与 Ctrl+F9 作为返回入口。
45. 客机完整联网链路未真实双开验证：第二个游戏实例在本机会弹出 `Fatal error`，无法同时开主机+客机。客机自动角色流程、自动准备、真实待准入玩家名字读取均按代码逻辑实现；客机开始页锁定、待选成员“？”显示等 UI 用临时测试开关模拟验证后已移除开关，最终版本未带任何测试钩子。
46. 客机选完角色后会自动准备（`ToggleReady`），以便房主直接开始；如果房主希望客机手动点准备，需要再调整。客机期间没有单独的“准备/取消准备”按钮，开始按钮按需求保持置灰并提示“请等待房主配置”。
47. 客机开始页的锁定是“半透明遮罩 + 挡住点击”，难度/预设列表仍可用滚轮浏览；顶部有“难度跟随房主，预设与左侧调整已锁定”提示。
48. 音乐盒模组的跨设备检测已按“GUID → 程序集/显示名/类型/SetMusicBox → 设置扫描 → 数据目录扫描”兜底，顶部页签每 0.8 秒刷新；本机已验证可用，但没有第二台设备可实际验证其它安装形态。
49. 联机真实加入后待准入玩家的名字来自主机 `PendingCharacterAdmission.Snapshot()`；其它客机在对方尚未准入前能否看到该待选名字取决于联机模组是否同步，当前只能保证主机侧与本地客机侧。
50. 大逃杀：已实测“房主未选角时切大逃杀被拦截、不改角色不进图”（`92`）、“房主选角后不再自动进图并回到 CSTCU”（`94`）、“房主已选角/客机已准备条件下可切大逃杀且 20 秒计时自动开局（本机仅房主 1 人，未达到 AutoMin 人数，所以 21 秒后仍未进图）”（`93`）。**真实 2 人（主机+客机各 1 人）的自动开局、退出后不重进未做真实双开复测**；退出重进保护依据 Together 日志与代码（退出地图后 `TickBattleRoyaleGuard` 将 `AutoContinue=false`）实现。当前大逃杀下再点“大逃杀（当前）”可重新启用自动开局。
51. 字体跟随：本机已验证日志显示跟随游戏 TMP 源字体 `RetroGaming_100`；其它设备/自定义 TMP 字体仅按“forceUnifont + TMP 源字体名匹配 + 旧版 Font 兜底”逻辑实现，未在第二台设备实测。旧版 `Text` 无法直接使用 TMP SDF 资源，只能匹配游戏内旧版 Font；可用 `General.Font` 手动指定。
52. 设置说明副文本：使用游戏本地化 `gameset<name>dsc`，说明为空的项（如主音量）不显示；音乐盒音量与其它注入项同样支持。
53. 自定义难度简介：旧条目没有 `desc` 字段时按空处理，不显示简介；保存/编辑新简介上限 160 字、名称 24 字。图片仍只能从原版 6 张难度图里选，尚未支持自定义导入图片。
54. 首次教程提示：开始/读档主路径已改为 CSTCU 内提示；但外部 mod（如 CuSaveManager 1.4.0 在特定 LoadRun 场景自行弹原生 `tutorialWarning`）只能走兜底“隐藏并标记已处理”，可能表现为读档未继续或之后不再提示；联机房间内不提供“开始新手教程”。正常从 CSTCU 开始/读档会先弹提示。
55. 文字溢出/长简介：主界面简介限 2 行截断；卡片简介高度有限，长文本会截断；如需查看全文可进入编辑窗口。自定义名称过长（>约 10 个汉字）在主界面可能换行并挤压图片下缘，暂未做自动缩字号。
56. 2 人以上联机的房主选角后自动返回、客机待选成员真实显示仍未真实双开验证（本机第二实例 `Fatal error`）；客机相关界面为上轮临时测试开关模拟（开关已移除）。
82. 第二十八轮（地图进出未手测）：界面模式记忆已覆盖每次 `BuildMenu`（含退出地图回主菜单），但本轮只实测了“设原版→重启→原版+恢复条→恢复”；没有真正跑一局地图再退出（CuSaveManager 当前单人备份无读取按钮，MP 备份不适合单人测）。若实测仍回 CSTCU，请提供时间点/日志。
81. 第二十八轮（存档弹窗边界）：我们的读档弹窗仍只列根目录可解析的原生 `.sv`，不列 CuSaveManager 的备份/回档槽位，也不在弹窗里还原备份；CuSaveManager 的 MP 备份不能用于单人继续。旧版根目录 `.sv` 已被跳过（日志 `跳过损坏存档 ... Value cannot be null`），不要在清理时当作用户存档删除。
80. 第二十八轮（设计快速修复边界）：封禁/踢出/信任二次确认与 toast 只验证了按钮/重置/删除路径；真正踢人/封人需第二名玩家，未实测。任务条进度条因 mock 2.8MB 完成太快未截到中间态，只验证了完成态+关闭；进度条按首个进行中任务更新，4 线程并发时显示整体近似进度。商城操作栏“本地安装”仍在；更新按钮“更新并安装”在文件行，操作栏不再有主文件安装。
79. 第二十八轮（存档说明）：官方根目录旧 `.sv`（autosave/save/slot_1..3）与当前 UUID 存档不是同一代格式，旧文件解析失败被跳过；CuSaveManager 显示“当前存档+备份槽位”，与“可直接读取的原生存档”不是同一概念。CuSaveManager v1.4.0 备份槽位共 13 项（1 当前 + 12 备份，其中 12 个联机、1 个单人备份）；联机存档在 `mp_save`/`mp_saves`。
78. 第二十八轮（界面模式）：`EnableCstcuUi` 写入 BepInEx 配置；原生 `cstcu_enabled` 仍同步；旧版本只有原生设置时首次启动会迁移；若手工删除配置里的 `EnableCstcuUi` 行，会再次从原生设置迁移。
77. 第二十七轮（审查未全量实施）：`ui-reviewer` 只读报告中的 P0-3（封禁/踢出/重置规则/删除预设确认与 toast）、P1（安全区/详情去重/状态组件/设置搜索/音乐盒/字号/响应式等）尚未修改；本轮只落地官方中文覆盖、API 弹层白色 hover 修复 + Esc/Enter、顶栏/好友栏/按钮本地化。API 弹层仍是页面内子层，未覆盖顶栏、好友栏与官方聊天，Esc 关闭为快速修复；完整顶层模态需按方案迁移。商城详情两个安装入口、列表“安装/更新”只开详情、任务条技术文案等仍存在。
76. 第二十七轮（文案精简边界）：`copy-trimmer` 只改用户可见字符串，未改逻辑/布局；英文模式仍有既有中文单语（Nexus 错误/作业阶段、Gamemode 原因、部分状态）；`stop server→停止`、`connect→加入房间` 为 Together 语言键缺失时的回退文案；`start.edit.valuehint`/`start.saved.hint` 表述已改写，建议以实际操作为准；备份/diff 在 `%TEMP%\cstcu-copy-backup\src`、`%TEMP%\cstcu-copy-final.diff`。
75. 第二十七轮（官方缺键覆盖）：`TogetherApi.ZhKeys` 覆盖官方 zh-CN 缺的 13+19 个 `mmct_` 键与 `LobbyTimeoutSeconds`；官方聊天 HUD、`Successfully started: Host`、官方 MP Gamemodes 弹窗等原生层仍为英文/官方原文；其余规则若官方缺中文仍会回退英文（仅处理了已知 `LobbyTimeoutSeconds`）。若官方后续补全/改名键，覆盖表仍会优先返回本模组中文文案。
74. 第二十六轮（商城二级菜单）：已完全复用联机页 `TabStrip`（Backdrop tier2 64/54 + primary 页签）；切换页签会销毁并重建页签以更新选中态；详情页“返回”位于同一二级条左侧。其余商城限制同第二十四/二十五轮（真实 Nexus 未实测、仅 `.zip`、无分页/图片/卸载/备份、免费账号直链可能 403 等）。
73. 第二十五轮（玩家管理未双人实测）：踢出/封禁/信任只在本机主机（仅本地玩家）编译与界面验证；按钮仅对 `playerId>0` 的非本地玩家显示，本机看不到，**未在真实 2 人房间验证**；官方/修饰版非空 Trusted/Banned 列表未造数据实测。尚未接入：IP 封禁、封禁原因/信任备注编辑、Ban/Kick Safety 开关、待准入玩家拒绝；`ban id:`/`kick id:` 走各自模组控制台命令，与官方/修饰版原生行为一致但无二次确认弹窗。
72. 第二十五轮（资料页/官方设置）：官方版白名单 `Allow` 枚举与修饰版 `ConsentChoice` 数值/文案不同，已分开映射；修改后写官方 `PlayerPrefs` 并 `PublishLocal`。若官方后续把 `ProfileConsent._data`/`Save` 改名，反射会失效（会日志警告并保持原值）。`Enable Sleep` 等设置修改后在本机已恢复默认，未留下测试改动。
71. 第二十五轮（商城仍为 mock 验证）：重做后的热门/最新/收藏/详情/API 面板用本地 mock 数据验证（`150`–`153`）；真实 Nexus 列表/详情/下载仍需你的 API Key；免费账号直链可能 403，走本地安装；自动安装仅 `.zip`；无分页/图片/卸载/备份；更新识别为安装记录路径或名称启发式；API Key 仍明文存 BepInEx 配置。
70. 第二十四轮（商城真实 Nexus 未实测）：本机无 Nexus API Key，真实 `api.nexusmods.com` 返回 401；本次仅用本地 mock 服务验证了 UI/收藏/详情/4 线程下载/zip 安装/更新按钮。需要你在商城顶部填入自己的 API Key 后才能确认真实热门/最新列表与详情；免费账号的 `download_link` 可能 403（需 Premium 或浏览器手动下载 + 本地安装）。
69. 第二十四轮（商城限制）：Nexus v1 的 trending/latest_added 只返回接口默认数量，**没有分页/搜索/更多排序**；未加载缩略图/图片；自动安装仅 `.zip`（`.7z/.rar` 手动）；无卸载/备份/回滚，更新直接覆盖同名文件；安装后必须重启游戏新插件才加载；不校验压缩包来源/签名；更新识别靠安装记录文件路径或插件名（同名≥8 字符/完全相同）启发式，极小概率误匹配；API Key 以明文保存在 BepInEx 配置；下载/安装进度条最多显示 3 个任务；无断点续传/重试（失败需重点）；商城只支持一个 zip 源；`LocalInstall` 依赖 downloads 目录内的 zip 命名匹配。
68. 第二十四轮：`PageStore` 在运行时从 Nexus 拉取列表/详情（后台线程），首次进入会有短暂加载；更新按钮依赖已缓存的最新版本（启动自动刷新或打开过商城），完全离线时不会显示更新；`NexusStore` 使用 `HttpWebRequest` + TLS1.2，未处理代理/系统证书异常；mock 服务只用于测试，已从游戏配置/状态/安装目录清理，当前无 mock 残留。
67. 第二十三轮：通用配置编辑器只处理 bool/数值/字符串/枚举；More NPCs 的 325 项中复杂类型（颜色/按键/列表等）不显示；修改后部分项需重开世界/重启。CUCoreLib 4 项启动覆盖尚未接入（当前占位）；NoDeleteOnLoad / No Self-Destruct 无配置文件。模组名滚动仅在名称超出 420px 时启动；鼠标悬停不暂停（持续循环）。官方版 MP Gamemodes 菜单由官方 CUCoreLib 绘制；其模式/地图的实际生效由官方实现，CSTCU 只提供入口；选中模式后官方会进地图菜单，本次未选择（只验证打开/关闭）。
66. 第二十三轮：`PageMods` 的 `preferredWidth` 若在首帧测量为 0 会用字符数估算，极长/极短名称的滚动幅度可能略有差异；名称裁剪视口固定 420px，版本/GUID 位置相应调整。`ModSettingsRegistry` 自动通用配置缓存到 `_map`，若模组在运行时才创建 Config 条目，需重开模组设置页重新发现。
65. 第二十二轮：官方版客机（准备阶段自动交还角色页、Ready、Back 收起）未双开实测；官方版自带的 MP Gamemodes（Imposter/Prop Hunt/PvP）仍在原版 RunSettings，未接入 CSTCU 开始页；官方聊天保留其 IMGUI 位置/设置。官方版左侧官方玩家面板在 CSTCU 界面内隐藏（手动切回原版可见）；如果希望官方版也显示官方左面板可再改策略。
64. 第二十二轮：`OfficialOverlayGuard` 是运行时 Harmony 前缀（不修改 Together 文件），只在 CSTCU 界面接管时跳过官方两个 IMGUI 面板绘制；`StartRunGuard`/`WorldLoadGuard` 在官方版直接放行；`RunSettingsGuard` 官方版不安装。修饰版行为保持不变（GM/Stock/待确认/防闪现）。两边安装路径不同：官方版 `plugins\CSTCU.dll`，修饰版 `plugins\CSTCU\CSTCU.dll`。
63. 第二十一轮：客机选角确认后防闪现（黑幕 + 关闭 Together 房间菜单）与客机侧逻辑相同，本机只在房主侧验证（日志确认黑幕/关闭），真实客机需更新 DLL 后确认。右侧成员栏滚动在 25 人上限下本机验证（23→25 槽位、滚轮/拖动），滚动条只在展开且超出时显示；收起状态仍可滚轮但无滚动条。模组设置页只适配了 CSTCU 与音乐盒，其它模组为占位；新增模组适配需在 `ModSettingsRegistry` 注册。
62. 第二十一轮日志审计：`Steamworks.NET: Init failed` 属客机未识别 Steam（只影响 Steam 服务器列表，不影响 IP 直连）；CuSaveManager 的 Harmony 排序与 Liquids 反射警告来自其它模组；本次客机日志在选角确认前截断，无法核对确认/ready/返回；`服务器列表：连接成功` 已触发。未改其它模组文件（仅临时把本机主机规则人数上限调 25 测试，已还原 6）。
61. 第二十轮：重连待确认修复在**客机侧**（以 `CharacterLobby.LocalChosen` 为准）；本机无法真实双开验证“主机重启→客机重连→确认→成员同步”，需要两台电脑都换新 DLL。服务器列表“已连接”绿字成功提示同样只在真实连上时触发，本机仅验证了连接中/中止/按钮文案与颜色。玩家行头像已彻底移除；如仍希望显示头像，请明确位置（右侧玩家栏已有头像）。
60. 第十九轮确认：FRP 可用时 Together 直连是 UDP；用 TCP 端口探测无法验证 UDP 隧道。本机 `frp-ski.com:64715` 的 TCP 被拒/UDP 超时是因为当时 UDP 隧道已在线，TCP 被拒属正常，不能据此判断隧道离线（此前结论已更正）。真实 2 人连接成功的证据是主机日志 `player=Player4465 chose chr=1 ... lobbyReady=True` 与 `104`。
59. 第十八轮日志证明客机目标地址正确（`frp-ski.com:64715`），但 UDP 握手 16 秒无回应；Together 直连为 LiteNetLib **UDP**，FRP 若为 TCP 隧道则必然连不上。需主机侧确认 FRP 为 UDP 转发/在线、主机已启动主机、防火墙 UDP 7790；本机无法替用户验证其 FRP/主机网络。本机已验证连接失败提示与诊断日志；真实成功连接后的客机选角仍未复测。
58. 第十七轮日志证明客机此前**没有连上主机**；已修复“未连上也进角色页”的问题，并模拟失败连接验证。真实成功连接后的 Stock 面板/确认/返回仍未在真实客机复测；若连接成功仍异常，请上传新的客机日志（含 `启动主机：监听…` / `连接客机：目标…` / `ensure Together…` 行）。
57. 第十六轮客机角色页修复按根因实现并在房主侧做了回归（Stock 面板/返回/确认/防自动进图）；**真实客机侧未复测**。若客机仍显示“开始冒险”而非“确认”，请优先检查客户端日志里的“确保 Together 角色面板接管：…（ReopenPanel=…）”与“原版角色页返回请求：… stockShown=…”两行，并确认 Together 版本为修饰版 v5.5.9（不同版本 `StockCharacterSelectUI` 内部字段/`ReopenPanel` 行为可能不同）。
41. 联机成员名字颜色过暗时会自动提亮 12% 左右并加左侧色条，避免在深色背景上看不清；色条使用原始玩家颜色。

## 测试与截图

- 实机验收项见 [docs/测试清单.md](docs/测试清单.md)。
- 本页截图在 [media/](media/)；总览图 [media/showcase.png](media/showcase.png)（历史编号截图与 `screenshots/` 目录未随仓库发布）。本轮新增：`12-charselect.png`（开始→角色选择）、`13-custom-edit.png`（自定义难度编辑）、`14-custom-saved.png` / `15-custom-deleted.png`（改名/换图/删除测试，测试数据已删）、`16-rail-max4.png`（加号跟随人数上限）、`17-host-page.png`（启动主机后仍留在联机页）、`18-clipboard-copy.png` / `20-clipboard-paste.png`（复制/读取难度）、`19-start-rows.png`（四排卡片时按排滚动，测试数据已还原）、`21-home-relaxed.png`（切到“惬意”后主界面显示正确名称与头像）、`22-back-to-start.png`（开服状态角色选择点“返回”回到 CS2 开始页）、`23-update-closed.png`（更新窗口关闭后回到 CS2 联机规则页）、`24-home-holiday.png`（加入 Glow/Overlay/节日层后的主界面；开始页签不再常亮、主页显示当前页标记）、`25-home-tab-hover.png`（未选中页签悬停：白色底板，不放大）、`26-card-hover.png`（预设卡悬停：白色高亮、不放大）、`27-startbtn-hover.png`（开始按钮悬停：白色高亮、不放大）、`28-settings-active.png`（设置页：开始页签不高亮，齿轮图标显示当前页标记）。
- 第八轮新增：`29-appearance.png`（更换背景与角色面板：12 个背景 + 3 个角色）、`30-home-loading-milky.png`（加载画面·星舱 + Milky）、`31-home-wg7-milky.png`（等待画面·蘑菇林地 + Milky）、`32-settings-frost-wg7.png`（设置页磨砂背景随“等待画面·蘑菇林地”切换）、`33-settings-frost-cave.png`（设置页磨砂背景=默认洞口/节日）、`34-home-dune.png`（主角展示 Dune）、`35-start-frost.png`（开始页磨砂背景）、`36-home-default.png`（恢复默认：无角色标签、原版白色滑条按钮、原版洞口/节日层）。
- 第八轮追加：`37-chat-preview.png`（联机 → 设置 → 聊天：按当前/你的聊天框参数实时预览）、`38-chat-preview-moved.png`（拖动位置与尺寸后预览实时移动/变宽，含侧边“预览：”）、`39-chat-preview-onside.png`（开启“横向显示聊天栏预览框”后“预览：”移到聊天框左侧）、`40-chat-preview-scale.png`（缩放 1.4 时字号与整体同步变大）。
- 第九轮新增：`41-content-warning.png`（启动内容警告：等待 20 秒仍保持，只有左键点击才继续）、`42-home-icon-active.png`（点击后进入主界面；主页图标为底部细线 + 图标略亮，不再常亮白块；保留你当前的等待画面·雪地营火背景）、`43-home-icon-hover.png`（悬停主页图标 4 秒后：白色底 + “主界面”提示）。
- 第九轮追加：`44-look-hover-circle.png`（右下按钮悬停约 1.2 秒：只有圆圈内高亮，无方形浅白，提示尚未出现）、`45-look-tooltip-2s.png`（悬停约 2.7 秒：提示“更换背景与角色”出现）、`46-look-tooltip-out.png`（移出后约 0.25 秒：提示已直接渐出）。
- 第十轮新增：`47-custom-edit-fixed.png`（编辑自定义难度：六张图全部回到方框内，并新增数值提示）、`48-custom-selected-overwrite.png`（选中自定义难度：下方出现“保存为新难度”+“覆盖当前配置”）、`49-custom-slider-click.png`（点击左栏滑轨任意位置，握把直接跳到该处；自定义仍保持选中）、`50-custom-overwrite.png`（点击“覆盖当前配置”后的状态）、`51-settings-slider-click.png`（设置页滑条点击定位：胶片颗粒 50%）、`52-mp-slider-click.png`（联机聊天位置 Y 点击定位到 0.5，聊天预览同步移动）。
- 第十一轮新增：`53-home-difficulty-centered.png`（当前难度图片居中）、`54-unit-dropdown-fixed.png`（公制单位不再压箭头）、`55-cstcu-video-option.png`（设置→视频的 CSTCU 开关，下面不再有说明文字）、`56-cstcu-original-restore-chip.png`（切到原版界面后的恢复条）、`57-chat-key-button.png`（聊天按键显示 Slash）、`58-voice-key-button.png`（语音发言按键显示 V）、`59-input-multiplayer-keys.png`（键盘页顶部多人模式按键）、`60-settings-tab-animation.png`（二级页签切换动画连拍）、`61-connect-in-progress-abort.png`（连接中→中止连接+说明）、`62-host-players.png`（主机成员列表字段）、`63-host-stopped.png`（停止主机后清空）、`64-warning-click-frames.png`（点掉警告后连拍无原版闪现）、`65-connect-aborted.png`（中止连接后）、`66-ctrl-f9-back.png`（Ctrl+F9 切回 CS2 界面）。
- 第十二轮新增/更新：`55-cstcu-video-option.png` 已更新为去掉说明文字后的视频页；新增 `67-cstcu-credits.png`（制作人员页标题与正文改为 CSTCU）；`01`、`42`、`53` 已更新为当前主界面。
- 第十三轮新增：`68-rail-player-name.png`（大厅成员显示玩家名 Nightblade351 + 本地玩家）、`69-original-multiplayer-menu.png`（切原版后联机菜单可打开）、`70-native-cstcu-unchecked.png`（原版设置里 CSTCU 开关未勾选）、`71-native-cstcu-returns.png`（原版勾选后回 CSTCU 界面、开关已勾选）、`72-gamemode-offline.png`（联机游戏模式离线提示）、`73-gamemode-host.png`（主机下合作/大逃杀按钮）、`74-gamemode-battle.png`（切大逃杀）、`75-gamemode-stopped.png`（停止主机后回合作模式）；`01`、`42`、`53` 更新为当前 wg8 主界面。
- 第十三轮追加：`76-native-off-after-roundtrip.png`（从原版设置勾选回 CSTCU 后再切回原版，原版开关就地变为未勾选、滚动位置保持）、`77-native-one-click-return.png`（在原版设置单击一次即切回 CSTCU）。
- 第二十九轮新增：`176-store-clean-10rows.png`（10 行无空行 + 进度/加载更多）、`177-store-loaded20-clean.png`（滚到底加载第 2 批 20 条、无空行）、`178-store-fill-bottom.png`（列表延伸到页面底部）、`179-store-loadmore-fill.png`（加载更多后继续铺满底部）。
- 第二十八轮新增：`166-saves-native-note.png`（读档弹窗说明）、`167-cusave-slots-diff.png`（CuSaveManager 备份槽位）、`168-ui-mode-remember-original.png`、`169-ui-mode-restore-chip.png`、`170-rules-toast.png`、`171-rules-confirm.png`、`172-start-safearea.png`、`173-store-list-update.png`、`174-store-detail-single-install.png`、`175-store-taskbar-close.png`。
- 第二十七轮新增：`160-copy-rules-cn.png`、`161-profile-cn.png`（官方中文覆盖）、`162-api-modal-fixed.png`（API 弹层不再发灰）、`163-api-esc-stays-store.png`（Esc 只关弹层）、`164-copy-start.png`、`165-modsettings-copy.png`（精简后的开始页/模组设置）。
- 第二十六轮新增：`154-store-secondary-hot.png`、`155-store-secondary-latest.png`、`156-store-secondary-favorites.png`、`157-store-secondary-detail-back.png`、`158-store-secondary-back-hot.png`、`159-store-secondary-setup-final.png`（均为 mock 数据或无 Key 引导）。
- 第二十五轮新增：`144-official-profile-fixed.png`（官方资料页 10 项白名单 + 睡眠可用）、`145-official-sleep-enabled.png`、`146-official-whitelist-cycled.png`、`147-official-players-host.png`（主机本地玩家行；踢出/封禁/信任按钮仅在有非本地玩家时出现）、`148-store-setup-redesign.png`、`149-store-api-panel.png`、`150-store-hot-redesign.png`、`151-store-latest-redesign.png`、`152-store-favorites-redesign.png`、`153-store-detail-redesign.png`。
- 第二十四轮新增（截图均为本地 mock Nexus 数据，模组名/简介带 mock 标识）：`133-store-hot.png`、`134-store-latest-updates.png`、`135-store-favorites.png`、`136-store-detail-update.png`、`137-store-update-installed.png`、`138-store-after-update.png`、`139-modlist-update-button.png`、`140-modlist-update-to-store.png`、`141-modlist-back-from-store.png`、`142-store-install-done.png`、`143-store-setup-no-key.png`。
- 第二十三轮新增：`124-modlist-marquee-start.png`/`125-modlist-marquee-scrolled.png`（长模组名自动滚动裁切，不再压版本/GUID）、`126-modsettings-adapted-list.png`（自动适配的模组列表）、`127-cusavemanager-config-settings.png`/`128-cusavemanager-section-toggle.png`（通用配置编辑器：开关/数值/描述/分组折叠）、`129-morenpc-settings-groups.png`（More NPCs 325 项/30 组折叠）、`130-official-mp-gamemodes-button.png`（官方版“MP 模式”按钮）、`131-official-mp-gamemodes-dialog.png`（官方 Multiplayer Gamemodes 菜单）、`132-official-final-host.png`（最终官方版主机页）。
- 第二十二轮新增：`118-official-mp-clean.png`（官方版联机页：官方左叠层已隐藏、无联机游戏模式、官方规则/5 人上限）、`119-official-char-ready-clean.png`（官方版角色准备页：左栏隐藏、聊天保留、Ready up [0/1]）、`120-official-back-cstcu.png`（官方版返回→CSTCU 开始页，官方取消准备）、`121-coop-regression-gm.png`（修饰版 GM 面板回归）、`122-coop-char-stock.png`（修饰版 Stock 角色页回归）、`123-official-world-from-ready.png`（官方版主机 Ready 后自动进图）。
- 第二十一轮新增：`109-modlist-settings-buttons.png`（模组列表“模组设置”+每行“设置”）、`110-modsettings-chooser.png`（已适配模组 CStCU/音乐盒）、`111-cstcu-modsettings.png`（CSTCU 设置页）、`112-unadapted-mod-placeholder.png`（未适配占位）、`113-lobbyrail-25-slots-scrollbar.png`（人数上限 25：严格 25 槽位+滚动条）、`114-lobbyrail-dragged.png`（拖动滚动条后）、`115-player-rows-final.png`（玩家行无头像/问号，仅文字+状态）、`116-lobbyrail-opaque-6slots.png`（恢复 6 人上限后的成员栏，背景不透明）、`117-after-confirm-no-original-room.png`（房主确认后直接回 CSTCU，无原版房间闪现）。
- 第二十轮新增：`104-host-2p-client-connected.png`（真实 2 人：客机 Player4465 已选 Milky 并准备，主机待选角）、`105-serverlist-connect-idle.png`（服务器列表：连接客户端）、`106-serverlist-connecting-abort.png`（连接中：按钮变红色“中止连接”）、`107-player-rows-no-avatars.png`（玩家行已移除头像/问号，只留文字/色条/状态）。`108` 为中间方案（已废弃，删除）。
- 第十八轮新增：`102-connect-udp-frp-hint.png`（连接页底部 UDP/FRP 提示）、`103-client-connect-diagnostic.png`（连接中状态 + 新诊断日志；本机模拟无主机失败）。
- 第十七轮新增：`100-client-start-connecting.png`（客机连接中：开始页锁定、顶部“正在连接主机”、按钮“连接中…”）、`101-client-start-after-connect-failed.png`（连接失败后恢复单人状态；不发角色页）。
- 第十六轮新增：`97-host-char-stock-confirm.png`（房主角色页为 Together Stock 面板：确认+有芯片/无芯片）、`98-host-after-back-cstcu.png`（点返回立即回 CSTCU，主机仍在房间）、`99-host-after-confirm-cstcu.png`（点确认后回到 CSTCU，未自动进图）。
- 第十五轮新增：`84-audio-mod-settings.png`（设置→音频纳入音乐盒设置/音量）、`85-ip-persisted.png`（直连 IP 重启后保留，测试用 10.0.0.5，已还原）、`86-tutorial-integrated.png`（“在你走之前…”集成在 CSTCU 内）、`87-custom-save-dialog.png`（保存新难度先编辑名称/图片/简介）、`88-home-custom-sync.png`（主界面同步自定义名称/图片/简介）、`89-settings-hover-desc.png`（设置悬停说明）、`90-start-presets-borders-fixed.png`（预设标题/选择框修复）、`91-home-music-question-centered.png`（主界面无封面问号居中）、`92-gamemode-blocked-unselected.png`（未选角切大逃杀被拦截）、`93-gamemode-battle-host-chosen.png`（房主已选角/客机已准备后切大逃杀）、`94-host-after-char-return.png`（房主选角后回到 CSTCU，不自动进图）、`96-charselect-original-only.png`（点开始只显示原版角色选择页）。
- 第十四轮新增：`78-music-tab-enabled.png`（音乐盒页签可用、109 首封面、缺封面“?”居中）、`79-client-start-selecting-sim.png`（模拟客机未选角：开始页锁定+“选择角色”）、`80-client-start-chosen-sim.png`（模拟客机已选角：置灰“开始”+锁定提示）、`81-client-start-wait-tooltip-sim.png`（悬停显示“请等待房主配置”）、`82-client-rail-pending-sim.png`（模拟待选成员“？”+名字+正在选择角色，选好后正常显示）、`83-start-normal-unlocked.png`（最终版本正常开始页未锁定）。`01`、`42`、`53` 更新为当前主界面。
- 截图来自验收过程不同时间点，仅用于展示界面与交互；截图中的节日背景（圣诞树/彩灯）来自游戏当前的 Holidays 季节层；测试后已还原：规则人数上限=6、胶片颗粒=0%、最大帧率=100、自定义难度仅保留原有“自定义难度 1”（临时测试条目已删除）、当前难度回到“普通”。主界面外观**保留你当前的选择**：背景=`wg8`（等待画面 · 晶矿洞室）、展示角色=`Experiment`；旧版 `uc2ui_appearance.json` 里的 `character=2` 保留未用，不影响本模组界面。测试**没有改动**你的音乐盒选择（当前为“CS2默认音乐盒-Valve”）。剪贴板里保留的是测试时复制的难度数据，可直接点“从剪贴板读取”验证原版格式互通。联机聊天框设置（位置/尺寸/缩放/横向预览等）测试后已按备份精确还原；`37` 是还原后的实际值，`38–40` 是临时拖动验证。`41` 是修复后启动等待 20 秒的警告页原样；`42/43` 是点击警告后进入的当前主界面与悬停提示；`44–46` 验证右下按钮圆圈高亮与提示 2 秒渐显/移出渐出（`44` 悬停 1.2 秒无提示、`45` 悬停约 2.7 秒出现、`46` 移出 0.25 秒消失）。第十轮测试用临时自定义难度 2 已用备份删除，仅保留原“自定义难度 1”；`51` 中胶片颗粒 50% 已还原为 0%；`52` 中聊天位置 Y 0.5 已按备份还原为 0；当前难度回到“普通”。第十一轮测试后同样恢复了 `settings.json`、`mp_settings.json`、`uc2ui_difficulties.json` 的测试前备份：胶片颗粒=0%、最大帧率=100、规则人数上限=6、聊天位置 Y=0、自定义难度仅原“自定义难度 1”；当前难度“普通”、背景=`wg8`、角色=`Experiment`。第十一轮的连通性测试只验证到主机启动/停止；未能启动第二个游戏实例做真实加入/退出。第十二轮测试后同样恢复上述三个配置文件；**音乐盒未由本轮脚本改动**——测试期间你在游戏里更换过；检查时当前为“闪光舞-The Verkkars & n0thing”，此前记录的“CS2默认音乐盒-Valve”“万众瞩目-TWERL & Ekko & Sidetrack”均为当时状态。`67` 为更名后的制作人员页。第十三轮测试后同样恢复 `settings.json`、`mp_settings.json`、`uc2ui_difficulties.json`；背景/角色与音乐盒**保留你当前的选择**（背景=`wg8` 晶矿洞室、角色=`Experiment`、音乐盒“万众瞩目-TWERL & Ekko & Sidetrack”），未由本轮脚本改动；`68–75` 为本轮验收截图。第十四轮期间你在游戏里继续更换过外观/音乐盒，脚本未改这些选择；检查时背景=`wg3`、音乐盒=`CS2默认音乐盒-Valve`（`01/42/53` 截图拍摄时为 `wg8`，以你当前选择为准）。`79–82` 是临时测试开关模拟的客机界面状态，最终版本已移除测试开关；`83` 是最终正常开始页。第十五轮测试数据已清理：临时自定义难度“我的难度/这是自定义简介”已删除、`cstcu_selected_custom` 已清除、`didbasiccourse` 恢复 1、直连 IP 恢复 `127.0.0.1:7790`、音乐盒恢复 `CS2默认音乐盒-Valve`；最终主界面为“普通”预设 + 当前背景 `wg3`、`Experiment`（`01/42/53` 已更新为最终主界面）。
- 日志：`<游戏目录>\BepInEx\LogOutput.log`，搜索 `CSTCU`、`CS2 风格主界面已构建`、`检测到联机模组`、`UI 字体`、`音乐盒已立即切换`、`音乐盒模组配置已写入`、`已打开联机模组更新界面`。

## 历史说明

- 2026-12 之前版本曾做 3D 角色舞台与“更改外观”面板；因效果不被接受，本版已完全改用原版 2D 坐姿素材，3D 代码仅保留在仓库中不再接入。
- 本版音乐盒编号/封面、联机模组版本（修饰版 v5.5.9）均以本机实测为准。
