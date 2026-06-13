# WinPDFium 大型 App 重构后续执行计划与验收标准

## 1. 完成状态（2026-06-13 收口）

本执行计划承接 `docs/large-app-refactor-plan.md`，本文定义的阶段 77–85 已全部完成。

- 阶段 77（Deferred Chrome Update Actions 验收收口）：完成并验证，见原方案执行记录 83。
- 阶段 78（Tab Collection Binding Context/Actions）：完成并验证，见记录 84。
- 阶段 79（Open Document Session Actions）：完成并验证，见记录 85。
- 阶段 80–84（剩余 Handler/Factory 边界评估）：按“收益不明显则仅记录评估、不强拆”原则完成评估，见记录 86。
- 阶段 85（文档同步与完成度审计）+ §9 最终完成判定：完成，见记录 87。

最终完整验证（`scripts\verify.ps1 -RunUiSmoke -NoRestore`）通过：build 0/0、451 单元测试、892 页 export smoke、远程 HEAD=1/range GET=14、UI launch smoke 启动并退出；`git diff --check` 无 whitespace error；无 `testhost`/`WinPDFium` 残留进程。

下文（第 2 节起）保留原执行计划的原则、标准流程、验收命令、阶段建议与回滚策略，作为后续若再扩展时的执行规范参考。

## 2. 执行原则

后续每一阶段都按小步、可回退、可验收执行。

- 每阶段只处理一个明确边界：一个 controller、一个 factory、一个 workflow，或一组强相关 wiring。
- 优先做依赖分组、composition root 收敛、UI 事件边界收敛；暂不做跨层大迁移或行为重写。
- 每阶段必须保持外部行为不变，除非原方案明确要求行为改变。
- 每阶段必须更新 `docs/large-app-refactor-plan.md` 的执行记录。
- 每阶段必须通过完整本地验证后才算完成。
- 如果任一验证失败，先修复本阶段引入的问题；不要继续下一阶段。

## 3. 标准阶段流程

每个阶段按以下顺序执行：

1. 读取目标 controller/factory/workflow 当前代码和调用点。
2. 明确本阶段只改什么、不改什么。
3. 修改代码，优先新增 `Context`、`Actions`、`Surfaces`、`Providers`、`Request` 等 record，沿用现有命名风格。
4. 更新 composition root wiring。
5. 运行构建。
6. 运行完整验证脚本。
7. 运行 diff 与进程检查。
8. 将阶段记录追加到 `docs/large-app-refactor-plan.md`。
9. 只有全部通过后进入下一阶段。

## 4. 固定验收命令

每个阶段至少执行：

```cmd
dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore
```

```cmd
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore
```

```cmd
git diff --check
```

```cmd
powershell -NoProfile -Command Get-Process testhost
powershell -NoProfile -Command Get-Process WinPDFium
```

通过标准：

- build exit code 为 0。
- build 输出 `0 Warning(s)`、`0 Error(s)`。
- verify exit code 为 0。
- 单元测试全部通过；当前基线为 451 tests。
- export smoke 成功，`jls25.pdf` 页数为 892。
- remote range smoke 成功，当前基线为 HEAD=1、range GET=14。
- UI launch smoke 成功并能退出。
- `git diff --check` 无 whitespace error；LF/CRLF warning 可记录但不阻塞。
- `testhost` 和 `WinPDFium` 无残留进程；若 UI smoke 刚退出后短暂存在，等待 2 秒复查。

## 5. 阶段记录模板

每阶段完成后，在 `docs/large-app-refactor-plan.md` 末尾追加：

```markdown
## N. 2026-06-13 执行记录：<阶段名称>

本阶段处理 `<类型/文件>` 的 <问题描述>，将 <职责> 分组/收敛。

- 新增 `<RecordName>` record，聚合 <职责>。
- `<ControllerName>` 构造器从 <旧形态> 收敛为 <新形态>。
- `<FactoryOrMainWindowFile>` 更新 wiring，composition root 仍负责连接 <字段/服务>。
- 保持行为不变：<列出关键行为顺序>。
- 验证：已执行并通过 `dotnet build ...`、`powershell ... verify.ps1 ...`、`git diff --check`；完整验证包含 451 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。
```

## 6. 后续阶段建议顺序

### 阶段 77：Deferred Chrome Update Actions 验收收口

当前已改动但未验收。

目标：

- 确认 `ReaderDeferredChromeUpdateController` 使用 `ReaderDeferredChromeUpdateActions`。
- 确认 `MainWindow.PageSurfaceInitialization.cs` 中 deferred chrome wiring 正确。
- 运行完整验收并追加阶段记录。

验收重点：

- deferred chrome update 的调度顺序不变。
- document/sidebar overlay scrollbar 仍先立即刷新，再二次 enqueue 刷新。

### 阶段 78：Tab Collection Binding Context/Actions 收敛

目标文件：

- `ReaderTabCollectionBindingController.cs`
- `MainWindow.PageSurfaceInitialization.cs`

建议改法：

- 新增 `ReaderTabCollectionBindingContext`：`GetActiveTab`。
- 新增 `ReaderTabCollectionBindingActions`：`UpdateVisiblePageWindow`。
- 保留 `VisiblePageWindowController` 和 `ReaderDocumentSurfaceController` 作为核心依赖。

验收重点：

- active tab collection binding 仍仅在目标 tab 是 active tab 时更新 visible page window。
- 页面、缩略图、大纲、书签集合绑定不变。

### 阶段 79：Open Document Session Actions 收敛

目标文件：

- `OpenDocumentSessionController.cs`
- `MainWindow.DocumentWorkflowFactories.cs`

建议改法：

- 新增 `OpenDocumentSessionActions`：`ApplySearchQuery`。
- 保留 `ReaderZoomOptions` 作为配置依赖。

验收重点：

- 初始化文档时仍清空 search query。
- reset 文档时仍按 `clearPath` 决定是否清空路径和标题。
- zoom、rotation、page index、selection、offset reset 行为不变。

### 阶段 80：Page Surface Factory 后续拆分评估

目标文件：

- `ReaderPageSurfaceFactory.cs`
- `MainWindow.PageSurfaceInitialization.cs`

建议方向：

- 若 `ReaderPageSurfaceFactory.Create` 仍承担过多对象创建，可再拆为：
  - `ReaderPageInteractionFactory`
  - `ReaderPageSurfaceEventFactory`
  - `TextSelectionCompletionFactory`
- 若拆分会增加间接层且收益不明显，则仅记录评估结果，不强拆。

验收重点：

- 页面 pointer/tap 行为不变。
- text selection、comment annotation、annotation gesture save 行为不变。

### 阶段 81：Command/Input Handler 剩余边界扫描

目标文件：

- `MainWindow.CommandSurfaceInitialization.cs`
- `ReaderCommandInputHandlerController.cs`
- `ReaderSidebarNavigationHandlerController.cs`
- `ReaderCommandBindingController.cs`

建议方向：

- 查找仍直接注入多个 `Func`/`Action` 的 controller。
- 对高层 UI event handler 做 `Context`/`Actions` 分组。

验收重点：

- Open/Save/Print/Search/Page input/Sidebar click 快捷入口仍可触发对应 command。
- XAML 中不重新引入普通 `Click=` 事件处理器。

### 阶段 82：Overlay Scrollbar Handler/Factory 扫描

目标文件：

- `ReaderOverlayScrollbarFactory.cs`
- `ReaderOverlayScrollbarEventController.cs`
- `ReaderOverlayScrollbarHandlerController.cs`
- `ReaderOverlayScrollbarWorkflowController.cs`

建议方向：

- 检查 factory 和 handler 是否仍有散列 delegate。
- 已有 context/surfaces/actions 的 controller 不重复调整。

验收重点：

- document/sidebar scrollbar thumb size、track click、drag、hover 行为不变。
- size changed、view changed 后 overlay scrollbar 仍刷新。

### 阶段 83：Annotation Workflow 剩余边界扫描

目标文件：

- `MainWindow.AnnotationWorkflowFactories.cs`
- `ReaderAnnotationWorkflowController.cs`
- `ReaderAnnotationCommandController.cs`
- `ReaderClipboardController.cs`

建议方向：

- 继续只做构造器依赖分组。
- 不改 annotation layout、export mapper、restore planner 行为。

验收重点：

- 默认批注、评论批注、复制文本、批注状态保存行为不变。
- text selection 与 annotation tool 切换不互相破坏。

### 阶段 84：MainWindow 剩余职责复盘

目标文件：

- `MainWindow.xaml.cs`
- `MainWindow.*.cs` partials

建议方向：

- 统计 `MainWindow` 仍直接持有的运行态字段和 controller wiring。
- 只移动清晰的 composition 状态或 factory 方法。
- 不在此阶段做行为改动。

验收重点：

- `MainWindow.xaml.cs` 继续只保留窗口生命周期和公开入口。
- 初始化顺序无回归。

### 阶段 85：文档计划同步与完成度审计

目标：

- 更新 `docs/large-app-refactor-plan.md` 顶部“当前执行进度”和“仍未完成”部分。
- 标记已经完成的主题。
- 列出剩余未完成项，不夸大完成度。

验收重点：

- docs 与当前代码状态一致。
- 没有把未验证阶段标记为完成。

## 7. 暂停条件

遇到以下情况必须暂停继续推进，先处理当前问题：

- build 失败。
- verify 失败。
- UI smoke 无法启动或无法退出。
- `git diff --check` 出现 whitespace error。
- `testhost` 或 `WinPDFium` 复查后仍残留。
- 当前阶段改动需要跨多个业务域才能通过。
- 发现用户未授权的 unrelated dirty changes 影响本阶段判断。

## 8. 回滚策略

优先不使用破坏性 git 命令。

推荐顺序：

1. 用 `git diff -- <file>` 定位本阶段改动。
2. 用 `apply_patch` 手动撤销本阶段新增 record/wiring。
3. 重新 build。
4. 若撤销后仍失败，检查是否存在本阶段外的未验证改动。

禁止默认执行：

- `git reset --hard`
- `git checkout --`
- 删除未确认来源的文件

## 9. 最终完成判定

只有同时满足以下条件，才能认为大型 App 重构方案完成：

- 原方案文档中的核心阶段目标均已落地或有明确“评估后不执行”的记录。
- 顶部“仍未完成”部分已经重新审计，并且不再列出未处理的结构性阻塞项。
- `MainWindow.xaml.cs` 与 partials 的职责边界清晰，主要业务流程已在 controller/workflow/service 中。
- Core/Pdfium/Application/WinUI 边界无明显反向依赖回归。
- 本地完整验证通过。
- docs 中最后一个阶段记录包含完整验收结果。
- 没有未完成但已开始的阶段代码遗留在工作树中。
