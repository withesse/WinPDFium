# WinPDFium 大型 App 分阶段重构方案

## 0. 当前执行进度

截至本轮执行，已完成并验证：

- 阶段 0 安全网：修复 `WinPDFium.ExportSmoke` 默认测试 PDF 查找，将 smoke/test 项目加入解决方案，新增 `WinPDFium.Tests`。
- 阶段 1 Core：新增 `WinPDFium.Core`，迁移 PDF 纯模型、`PdfPixelBuffer`、`PdfPageWorkPlanner`、`ThumbnailRenderPlan`、`PdfPageBitmapCacheKey`。
- 阶段 2 Pdfium：新增 `WinPDFium.Pdfium`，迁移 PDFium 原生封装、文档加载、Range source、批注导出；`ExportSmoke` 已不再引用 WinUI App。
- 阶段 3/4 Application 服务：新增 `WinPDFium.Application`，引入 `DocumentSession`、`DocumentOpenService`、`DocumentSourceNameService`、`RenderCoordinator`、`SearchService`、`SearchUiOptions`、`SearchUiStateService`、`PdfMemoryPressurePolicy`、`DocumentExportService`、`DocumentExportStatusService`、`PrintSourceService`、`ReaderPrintOptions`、`PageNavigationService`、`ReaderAnnotationKinds`、`ReaderAnnotationPalettes`、`ReaderCommandStateService`、`ReaderStatusTextService`、`ReaderToolStateService`、`ReaderMenuStateService`、`ReaderDocumentUiStateService`、`ReaderTransientStateService`、`ReaderWindowFrameOptions`、`ReaderWindowFramePlanner`、`ReaderZoomOptions`、`ReaderZoomSliderPlanner`、`ReaderFitZoomPlanner`、`ReaderSidebarOptions`、`ToolbarLayoutPlanner`、`OverlayScrollbarOptions`、`RelayCommand`、`AsyncRelayCommand`、状态存储接口和实现；打开文档初始化和重置文档视图的纯 tab 状态清理已迁入 `OpenDocumentSessionController`，打开文档时的页面占位集合创建已迁入 `OpenDocumentPagePlaceholderController`，页面尺寸后台加载与单页尺寸确保已由 `DocumentPageSizeController` 直接承接，页面尺寸变化后的可见窗口/搜索高亮/滚动条刷新已迁入 `DocumentPageSizeRefreshController`。
- 阶段 5 部分完成：抽出 `PdfRenderGeometryPlanner`、`PdfViewportPlanner`、`PdfRenderOptions`、`ReaderPageLayoutOptions`、`PageScrollGeometryPlanner`、`OverlayScrollbarOptions` 和 `OverlayScrollbarPlanner`，覆盖像素尺寸、预览缩放、tile 请求、渲染阈值配置、页面栈布局配置、可见页窗口、页面滚动定位、可见页窗口重建计划、虚拟页 spacer 计算、视口候选计算、自定义滚动条几何计算、overlay size 刷新计划、track 高度选择、最小 thumb 高度配置、track 点击跳转、滑块 hover/exit 视觉交互、滑块视觉状态和拖拽生命周期规划。
- 阶段 6 部分完成：抽出 `ThumbnailRenderPlan`、`ThumbnailRenderProgressTracker`、`ThumbnailRenderDelayPolicy` 和 `ReaderActiveThumbnailController`，缩略图队列、首批里程碑、内存压力后的延迟策略和 active thumbnail 状态更新已有单元测试覆盖或完整 smoke 覆盖。
- 阶段 7 部分完成：抽出 `SearchHighlightGeometryPlanner`、`SearchHighlightOverlayService`、`SearchUiOptions`、`SearchUiStateService` 和 `ReaderSearchNavigationController`，搜索高亮、文本选择高亮的 PDF 坐标到显示矩形转换、搜索状态栏、搜索结果显示上限、命中导航索引、命中跳转和高亮 overlay 刷新已脱离 `MainWindow` 并有单元测试覆盖或完整 smoke 覆盖。
- 阶段 8/9/10 部分完成：抽出 `AnnotationLayoutPlanner`、`AnnotationRestorePlanner`、`AnnotationService`、`AnnotationExportService`、`AnnotationExportMapper`、`DocumentStateMapper`、`DocumentStateNormalizer`、`PageInteractionPlanner`、`ReaderPageInteractionController`、`ReaderPageSurfaceEventController`、`ReaderAnnotationCommandController`、`ReaderAnnotationKinds`、`ReaderAnnotationPalettes`、`PrintAnnotationRenderer`、`PrintPageLayoutPlanner`、`PrintRoutingService`、`ReaderPrintOptions`、`PrintStatusService`、平台 `ClipboardService`、`DialogService`、`FilePickerService`、`WindowPlatformService`，批注默认布局、批注 kind 常量、批注 brush palette、手写批注启动规划、批注恢复队列、页面交互手势决策、页面 surface 事件编排、页面 pointer move/结束动作决策、页面 pointer release 编排、页面批注启动计划、评论批注创建命令编排、文本选择完成计划、文本选择查询结果计划、页面批注 release 更新决策、页面批注 gesture 结束计划、评论布局、拖拽矩形、ink 点节流、阅读状态清洗、导出状态文案、打印页布局、打印页元素创建、打印路由、打印页数阈值和打印渲染倍率配置、打印完成状态和打印错误状态文案已有单元测试覆盖或完整 smoke 覆盖。
- 阶段 11/12 部分准备：抽出 `OutlineService`、`BookmarkService`、`ReaderSidebarContentController`、`ReaderSidebarChromeController`、`PageNavigationService`、`ReaderPageScrollController`、`ReaderOpenFailureController`、`ReaderOpenDocumentWorkflowController`、`ReaderMoreMenuWorkflowController`、`ReaderOverlayScrollbarFactory`、`ReaderOverlayScrollbarHandlerController`、`ReaderCommandSurfaceFactory`、`ReaderPageSurfaceFactory`、`ReaderPageSurfaceHandlerController`、`ReaderPageRenderWorkflowController`、`ReaderThumbnailWorkflowController`、`ReaderAnnotationWorkflowController`、`ReaderDocumentStateWorkflowController`、`ReaderSearchWorkflowController`、`ReaderSidebarRefreshHandlerController`、`ReaderCommandInputHandlerController`、`ReaderSidebarNavigationHandlerController`、`ReaderDocumentCanvasHandlerController`、`ReaderKeyboardAcceleratorWorkflowController`、`ReaderCommandWorkflowController`、`ReaderThemePalettes`、`ReaderToolNames`、`SidebarTabKeys`、`ReaderCommandStateService`、`ReaderStatusTextService`、`ReaderToolStateService`、`ReaderMenuStateService`、`ReaderDocumentUiStateService`、`ReaderTransientStateService`、`ReaderWindowFrameOptions`、`ReaderWindowFramePlanner`、`ReaderZoomOptions`、`ReaderZoomSliderPlanner`、`ReaderViewportInteractionController`、`ReaderFitZoomPlanner`、`ReaderSidebarOptions`、`SidebarStateService` 和 `ToolbarLayoutPlanner`，新增 `RelayCommand`、`AsyncRelayCommand` 与 `ReaderCommands` 命令基础设施，并新增 `Styles/ReaderBrushes.xaml`、`Styles/ReaderChromeStyles.xaml` 与 `Styles/ReaderTemplates.xaml` 基础 ResourceDictionary；先将大纲/书签规则、大纲异步加载、书签添加/删除/清空编排、侧栏 chrome 刷新编排、侧栏选择状态应用、页码输入解析/清洗、页码输入事件编排、列表导航决策、页面滚动编排、页面渲染 workflow 编排、缩略图 workflow 编排、批注/剪贴板 workflow 编排、文档状态保存/恢复 workflow 编排、搜索 workflow 编排、页面 surface controller 创建、页面 pointer/tap 事件注册包装、命令栏/状态栏输入事件注册、侧栏列表导航事件注册、文档画布滚动/尺寸事件注册、打开文档 workflow、打开文档页面准备/首屏展示/后台启动编排、打开失败清理/恢复编排、主题 palette、工具名常量、侧栏宽度配置、侧栏 tab key 常量、缩放上下限/默认值配置、搜索框 focus 视觉状态、搜索输入触发状态、搜索框输入/focus 事件编排、搜索命令/高亮入口编排、快捷键动作组装、快捷键直接执行 `ReaderCommands`、命令 workflow 纯代理方法内联、书签恢复准备入口内联、命令动作组装、命令可用性、搜索/书签/关闭文档命令可用性、搜索启动状态、搜索状态应用、阅读状态文案、阅读工具状态、工具 checked/visual 状态应用、工具切换命令编排、More 菜单状态与当前 tab 上下文构建、More 菜单动作组装、状态栏工具文案 surface 应用、文档 chrome 文案状态和应用、文档 UI 刷新编排、文档视图重置编排、首屏激活后的延迟 chrome 刷新、文档画布/列表 surface 应用、active tab 集合绑定、文档滚动 surface 应用、瞬态 reader 状态清理顺序和执行编排、后台任务 token 创建/取消编排、窗口关闭清理编排、窗口 frame 布局和配置及 surface 应用、侧栏 pivot 视觉 palette 和 surface 应用、toolbar/chrome 按钮视觉 palette、命令 surface 创建和应用、命令状态编排、渲染/loading ring 状态应用、文本选择高亮 palette、批注 kind 与 brush palette、hex color/brush 转换、主题 surface/tab/sidebar/search/caption 应用、状态栏缩放滑块计算和 pointer 生命周期、缩放文本重置状态、视口缩放/旋转交互编排、适宽/适页缩放计算、旋转页宽/页高计算、侧栏 tab 状态、侧栏 loaded/size 刷新计划、侧栏 active ScrollViewer hook、侧栏刷新事件注册、工具栏断点、工具栏布局应用、loading ring 状态应用、基础 reader brush、通用 chrome styles、新建标签页按钮样式、紧凑图标按钮样式、工具栏分隔线样式、滚动条 track/thumb 样式、滚动条 WinUI 应用 controller 创建和事件注册、标题栏按钮 UserControl、标题栏 UserControl、搜索栏 UserControl、命令栏 UserControl、侧栏 UserControl、文档画布 UserControl、状态栏缩放滑块 UserControl、状态栏 UserControl 和无事件处理器的页面/缩略图/侧栏/书签链接/文档 tab 模板从窗口后置代码或主 XAML 中分离，并已将 Open、SaveAs、Print、新建标签页、上一页、下一页、放大、缩小、适合宽度、适合页面、旋转、侧栏切换、侧栏 tab 切换、主题切换、更多菜单、工具切换、窗口标题栏按钮、文档 tab 激活/关闭、默认批注添加、书签删除、搜索上一处、搜索下一处、清除搜索、添加书签、清空书签和关闭当前文档迁移到 `ICommand` 或命令 controller，侧栏列表点击入口已合并到共享处理器，页面 gesture cancel/capture-lost 路径已在专用 handler/controller 中注册，标签页创建、评论批注、阅读状态保存/恢复、批注恢复、书签清空和默认批注文案已迁入 `ReaderStatusTextService`，为后续 XAML 组件拆分和命令化收敛做准备。
- 本轮继续抽出 `ReaderChromeWorkflowController`，承接主题切换、命令状态刷新、工具栏布局、渲染/loading 状态和搜索框视觉刷新编排，`MainWindow.xaml.cs` 不再保留这些 chrome wrapper 方法。
- 本轮继续抽出 `ReaderDocumentCommandWorkflowController`，承接打开文件选择结果、另存副本和打印命令入口，`MainWindow.xaml.cs` 不再直接持有这些文档级命令 wrapper。
- 本轮继续抽出 `ReaderTabCommandWorkflowController`，承接新建标签页命令和状态文案；关闭当前文档、相邻标签激活和初始 tab 命令配置已直接复用 `ReaderTabLifecycleController`，并清理无引用窗口方法。
- 本轮继续抽出 `ReaderKeyboardCommandWorkflowController`，承接快捷键触发的搜索框聚焦、Esc 瞬态清理、批注撤销和文本复制前置判断，`MainWindow.xaml.cs` 不再持有这些键盘动作 wrapper。
- 本轮继续清理 tab 集合绑定、延迟 chrome 刷新、可见页 spacer 应用和页面尺寸刷新等纯转发窗口方法，调用方已直接接入对应 controller。
- 本轮继续抽出 `ReaderWindowStartupController`，承接窗口图标、初始尺寸和窗口尺寸跟踪启动逻辑，`MainWindow.xaml.cs` 不再直接依赖 `System.IO`。
- 本轮继续清理页码跳转、缩放、滚动定位、侧栏 chrome 刷新和大纲加载等纯转发窗口方法，调用方已直接接入页面导航、视口交互、页面滚动和侧栏内容 controller。
- 本轮继续抽出 `ReaderSidebarToggleWorkflowController`，承接侧栏展开/收起时的列宽、侧栏可见性、active ScrollViewer hook、侧栏滚动条刷新和命令状态刷新编排。
- 本轮继续清理页码提交和文本选择完成两个窗口 wrapper，工厂初始化处已直接接入页码导航和文本选择完成 controller。
- 本轮继续清理打开流程相关的重置文档视图、释放当前 engine、取消全部工作和取消当前渲染窗口 wrapper，调用方已直接接入 reset/work cancellation controller 或当前 tab 状态。
- 本轮继续抽出 `ReaderSessionStateController`，承接 active tab、tab alive、document session alive 和 search session alive 谓词，`MainWindow.xaml.cs` 不再持有这些 session 判断方法。
- 本轮继续抽出 `ReaderToolWorkflowController`，承接阅读工具切换、工具视觉状态应用后的文档 UI 刷新，命令和 More 菜单不再回调窗口级 `SetActiveTool`。
- 本轮继续抽出 `ReaderTabActivationWorkflowController`，承接 tab 激活、旧 tab 滚动位置保存、新 tab 主题应用、工作取消、active flag 刷新和加载后位置恢复入口，`MainWindow.xaml.cs` 不再持有 tab 激活/滚动位置 wrapper。
- 本轮继续抽出 `ReaderOverlayScrollbarWorkflowController`，承接文档/侧栏滚动条刷新、track 高度读取、active ScrollViewer hook 和 overlay refresh plan 应用，`MainWindow.xaml.cs` 不再持有滚动条 wrapper 方法。
- 本轮继续抽出 `ReaderSidebarNavigationWorkflowController`，承接侧栏 item 点击后的导航决策和页码跳转，`MainWindow.xaml.cs` 不再持有列表 item 导航 wrapper。
- 本轮继续抽出 `ReaderPageLayoutWorkflowController`，承接可见页窗口刷新、active tab 页面显示尺寸刷新和指定 tab 页面显示尺寸刷新，`MainWindow.xaml.cs` 不再持有页面布局 wrapper。
- 本轮继续清理错误对话框、窗口关闭、侧栏 tab 应用和内存压力应用等小型窗口 wrapper，调用方已直接接入对应 dialog/shutdown/sidebar/memory controller。
- 本轮继续清理 reader commands 初始化、页面 surface handler 注册、快捷键注册和文档 UI 刷新 wrapper，`MainWindow.xaml.cs` 下半部分已基本只剩 surface/controller 初始化方法与公开打开入口。
- 本轮继续抽出 `ReaderInitialShellWorkflowController`，承接初始 tab 配置、命令创建绑定、active tab 集合绑定、页面/快捷键 handler 注册、初始侧栏 tab、主题 surface、文档 UI 和 toolbar/command state 刷新顺序；`MainWindow.xaml.cs` 构造函数不再直接展开这段启动 workflow。
- 本轮补齐可选 UI launch smoke：新增 `scripts/ui-smoke.ps1` 和 `verify.ps1 -RunUiSmoke`，验证 WinPDFium 可用命令行 PDF 路径启动、出现主窗口句柄并可关闭；同时修复 `ReaderTemplates.xaml` 在 UserControl 加载期不可见的问题，将 reader 资源字典提升到 `App.xaml`，并让主题 brush 更新支持 App 级合并字典。
- 本轮将 `OutlineService`、`BookmarkService` 和文档状态 snapshot 映射中的纯业务部分迁入 `WinPDFium.Application`，新增 `ReaderSidebarEntry`、`IReaderSidebarEntry` 和 `DocumentStateSnapshotMapper`；UI 项目只负责将纯 entry 映射为 `ReaderSidebarItem`，避免单元测试宿主加载 WinUI UI 模型后挂起。
- 本轮补齐真实远程 Range 集成 smoke：新增 `WinPDFium.RemoteRangeSmoke`，在进程内启动 loopback HTTP byte-range PDF server，再通过 HTTP URL 走 `HttpRangePdfSource`、`PdfiumDocument.LoadAsync`、文本抽取、搜索和文本选择路径；验证输出包含 HEAD 请求数和 byte-range GET 请求数，已接入 `scripts/verify.ps1` 默认 smoke 链路。
- 本轮继续拆分 UI 显示模型聚合文件：将 `PdfPageTileViewModel`、`PdfSearchHitViewModel`、`ReaderSidebarItem`、`PageAnnotationViewModel`、`InkPointViewModel` 和 `InkSegmentViewModel` 从 `PdfPageViewModel.cs` 分离到独立文件；不改变运行行为，但将页面、搜索、侧栏和批注显示模型的变更边界拆开，为后续继续把页面状态纯化到 Core/Application 做准备。
- 本轮继续收敛窗口后置代码：将页面 surface、命令 surface、主题 surface、滚动 surface、侧栏 surface、窗口 frame、快捷键和 focus 等初始化方法移入 `MainWindow.SurfaceInitialization.cs` partial 文件；随后将命令 workflow、快捷键 workflow、更多菜单 workflow、文档 UI workflow、viewport workflow、搜索 workflow、侧栏内容、tab 生命周期/激活、页面尺寸、可见窗口、滚动、渲染、打开文档、重置、打印、关闭、页码导航和保存副本等长参数装配移入 `MainWindow.WorkflowFactories.cs` partial 文件；`MainWindow.xaml.cs` 从约 975 行降到约 394 行，主文件更集中于字段、构造顺序和公开打开入口。
- 本轮继续拆分 XAML 模板资源：`ReaderTemplates.xaml` 从聚合页面/缩略图/tab/侧栏/书签模板的 360 行字典改为 11 行合并入口，新增 `ReaderPageTemplates.xaml`、`ReaderTabTemplates.xaml` 和 `ReaderSidebarTemplates.xaml`；同时清理 `MainWindow.xaml.cs` 残留 using 与未使用 tab 状态代理，主文件进一步降到约 378 行。
- 本轮继续拆分窗口 shell 组合状态：新增 `MainWindow.CompositionState.cs`，承接 controller/service 字段、运行态标志和 active tab 代理；`MainWindow.xaml.cs` 从约 378 行降到约 209 行，主文件现在主要保留构造顺序、标题栏/窗口生命周期 hook 和公开 `OpenDocumentAsync` 入口。
- 本轮继续拆分窗口 factory 组合：删除 561 行的 `MainWindow.WorkflowFactories.cs` 聚合文件，改为 `MainWindow.CommandWorkflowFactories.cs`、`MainWindow.SearchWorkflowFactories.cs`、`MainWindow.NavigationRenderWorkflowFactories.cs` 和 `MainWindow.DocumentWorkflowFactories.cs`；命令/菜单/快捷键、搜索、导航渲染、文档生命周期的 wiring 现在按领域隔离，后续修改单一流程时不必进入同一个大 factory 文件。
- 本轮继续拆分窗口 composition state：删除 173 行的 `MainWindow.CompositionState.cs` 聚合文件，改为 `MainWindow.CoreCompositionState.cs`、`MainWindow.DocumentCompositionState.cs`、`MainWindow.ShellCompositionState.cs` 和 `MainWindow.RuntimeState.cs`；配置/基础服务、文档渲染、shell surface/controller 和运行态代理现在分别归档，避免 composition 状态重新膨胀成单一字段仓库。
- 本轮继续拆分窗口 surface 初始化：删除 203 行的 `MainWindow.SurfaceInitialization.cs` 聚合文件，改为 `MainWindow.PageSurfaceInitialization.cs`、`MainWindow.CommandSurfaceInitialization.cs`、`MainWindow.SidebarSurfaceInitialization.cs`、`MainWindow.ChromeSurfaceInitialization.cs` 和 `MainWindow.InputScrollSurfaceInitialization.cs`；页面/document canvas、命令输入、侧栏、主题/窗口 frame、滚动条/focus 的 UI 绑定入口现在按 surface 归档。
- 阶段 13 部分完成：为 `HttpRangePdfSource` 增加 `HttpRangeRequestPolicy`、`HttpRangeHostLimiter` 和 `HttpRangeErrorMessages`，远程 HEAD/range GET 请求统一走 per-request timeout、per-host request limit、瞬态异常/408/429/5xx retry 和线性 backoff 策略，策略、限流器、远程错误文案和本地/远程文档显示名已有单元测试覆盖；`PdfMemoryPressurePolicy` 改为接收 `PdfMemoryPressureOptions`，内存阈值、bitmap cache target、页面保护半径和缩略图保留半径已可配置并有单元测试覆盖，窗口侧的 bitmap cache 裁剪、远端页面视觉缓存清理和性能计数器递增已迁入 `ReaderMemoryPressureController`；新增 `scripts/verify.ps1` 和 `.github/workflows/ci.yml`，CI 与本地统一执行 app build、unit test 和 `jls25.pdf` export smoke，且脚本会对 native command 非零退出码硬失败。
- 阶段 6 缩略图磁盘缓存清理补齐：新增纯 `ThumbnailCacheCleanupPlanner`（LRU 大小预算淘汰 + 过期版本目录识别）并由 `PdfThumbnailDiskCache` 每进程后台 best-effort 应用，版本目录清理、缓存大小上限、最近使用淘汰和孤儿缓存处理已落地并有单元测试覆盖（详见执行记录 77）。
- 阶段 9 文档状态损坏隔离补齐：`PdfDocumentStateStore` 全量状态解析损坏时将文件隔离为 `.corrupt` 并以默认状态打开，metadata sidecar 损坏仍忽略，已有单元测试覆盖（详见执行记录 78）。
- 阶段 13 文档打开错误文案补齐：新增 `PdfDocumentLoadException`（继承 `InvalidOperationException`，保留文件→内存回退）携带 `PdfLoadError` 分类，配合纯 `PdfOpenErrorMessageMapper` 将密码/损坏/文件访问/占用/找不到等失败映射为清晰中文文案并由 `ReaderOpenFailureController` 使用，已有单元测试覆盖（详见执行记录 79）。
- 阶段 13 另存为错误文案补齐：新增纯 `PdfSaveErrorMessageMapper` 将目标文件占用/无写入权限/目标位置缺失等另存为失败映射为清晰中文文案并由 `ReaderSaveCopyController` 使用，已有单元测试覆盖（详见执行记录 80）。
- `MainWindow` shell 收敛完成：构造函数中残留的 26 个内联 `new XxxController(...)` 全部抽为 `CreateXxx()` 工厂方法（新增 4 个 + 扩展 3 个领域工厂 partial），构造函数现为纯“构造顺序”（60 个 `Create*` + 11 个 `Initialize*` + 窗口 shell 设置）；过程中经对抗式审查工作流发现并修复一处真实构造顺序 NPE（`_tabScrollPositionController` 被 eager 读取但更晚赋值），并经真实 GUI 运行确认文档打开与标签切换路径不再崩溃（详见执行记录 82）。

当前验证基线：

```powershell
dotnet build .\WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64
dotnet test .\WinPDFium\WinPDFium.Tests\WinPDFium.Tests.csproj -p:Platform=x64 --no-restore
dotnet run --project .\WinPDFium\WinPDFium.ExportSmoke\WinPDFium.ExportSmoke.csproj -p:Platform=x64 -- .\TestData\jls25.pdf
```

当前测试数量：`451` 个单元测试通过（含阶段 6 缩略图缓存清理 12 个、阶段 9 状态损坏隔离 3 个、阶段 13 打开错误文案 20 个、阶段 13 另存为错误文案 4 个新增用例）。阶段 0–13 的逐项验收复核（各阶段“验收标准”对照代码证据 + 绿色验证 checkpoint）见执行记录 81。`scripts/verify.ps1 -RunUiSmoke -NoRestore` 已通过 app build、unit test、`jls25.pdf` export smoke、remote range smoke 和 UI launch smoke；export smoke 通过文本抽取、搜索、文本选择、批注导出和重新打开，remote range smoke 通过 loopback HTTP HEAD、byte-range GET、远程 PDF 加载、文本抽取、搜索和文本选择，UI smoke 通过命令行 PDF 启动、主窗口句柄检测和关闭清理。

阶段验收状态：计划的 13 个阶段（0–13）验收标准均已对照代码确认并通过验证（见执行记录 81、82）。上文部分早期条目仍标注“部分完成/部分准备”，那是写入当时的增量进度记录；各阶段**最终验收状态以执行记录 81 为准（全部完成）**。

剩余仅为开放式结构收敛（行为中性、无新增可测逻辑、无明确终点，**非阶段验收项**）：

- `MainWindow.xaml.cs` 仅保留窗口构造顺序、公开打开入口和平台生命周期 hook；构造函数已完全工厂化（记录 61），字段组合、运行态标志和 active tab 状态代理已迁入按领域拆分的 composition state partial，打印、页面交互、状态恢复、缩略图、主题/滚动条/搜索高亮/批注的具体编排已大量迁入 controller、workflow 或按领域拆分的 partial factory。
- `MainWindow.xaml` 已完成基础 brush、通用 chrome styles、新建标签页按钮样式、紧凑图标按钮样式、工具栏分隔线样式、滚动条 track/thumb 样式、标题栏按钮 UserControl、标题栏 UserControl、搜索栏 UserControl、命令栏 UserControl、侧栏 UserControl、文档画布 UserControl、状态栏缩放滑块 UserControl、状态栏 UserControl、无事件处理器 DataTemplate 的 ResourceDictionary 拆分；`BookmarkLinkTemplate` 和 `DocumentTabTemplate` 已随模板命令化迁移并进一步拆到 `ReaderSidebarTemplates.xaml` 和 `ReaderTabTemplates.xaml`，页面/缩略图模板已拆到 `ReaderPageTemplates.xaml`，tab hover 视觉状态也不再由窗口后置代码维护；剩余高层事件主要集中在已拆分 UserControl 的内部事件转发和滚动条/输入事件注册。
- 命令/MVVM 边界已建立基础设施并迁移 Open、SaveAs、Print、新建标签页、导航、缩放、适宽、适页、旋转、侧栏切换、侧栏 tab 切换、主题切换、更多菜单、工具切换、窗口标题栏按钮、文档 tab 激活/关闭、搜索导航/清除、书签添加/清空/删除和关闭当前文档命令；`MainWindow.xaml` 已无普通 `Click=` 声明，页码输入清洗/提交解析和列表导航决策已由 `PageNavigationService` 覆盖，侧栏列表点击事件和 loaded/size 刷新计划已由 `SidebarStateService` 规划，主题 palette、工具名常量、侧栏宽度配置、侧栏 tab key 常量、缩放上下限/默认值配置、窗口 frame 配置、侧栏 pivot 视觉 palette、toolbar/chrome 按钮视觉 palette 和文本选择高亮 palette 已迁入 Application 层，搜索启动状态、搜索输入触发状态、搜索结果显示上限和搜索框 focus 视觉状态已由 `SearchUiStateService`/`SearchUiOptions` 规划，Esc 瞬态清理顺序已由 `ReaderTransientStateService` 规划，可见页窗口重建和虚拟页 spacer 已由 `PageScrollGeometryPlanner` 规划，滚动条 overlay size 刷新计划、track 高度、最小 thumb 高度配置、track 点击跳转、滑块 hover/exit 视觉交互、滑块视觉状态和拖拽生命周期已由 `OverlayScrollbarPlanner`/`OverlayScrollbarOptions` 规划，sidebar/overlay 滚动条事件注册已迁入专用 handler controller，状态栏缩放滑块 pointer 生命周期和视觉应用已迁入 `StatusZoomSliderView` 并继续复用 `ReaderZoomSliderPlanner`，缩放文本重置状态已由 `ReaderZoomSliderPlanner` 规划，页面 pointer move/结束动作、页面批注启动计划、文本选择完成计划、文本选择查询结果计划、批注 release 更新动作、批注 gesture 结束计划和 cancel/capture-lost 共享路径已由 `PageInteractionPlanner` 与专用 handler/controller 规划，批注 kind 常量和 brush palette 已迁入 Application 层，手写批注启动计划已由 `AnnotationLayoutPlanner` 规划，标签页、批注、状态保存/恢复和书签清空等阅读器状态文案已由 `ReaderStatusTextService` 覆盖；剩余事件主要是少量 UserControl 高层事件和 XAML 组件拆分；剩余工作主要是继续收敛命令承载的业务流程和拆分 XAML 组件。
- （可选硬化，非阻塞）工厂 partial 中其余 eager `field!` 参数目前都被更早的构造行满足、无缺陷（已由记录 61 的对抗式审查确认），可逐步改为 `() => field` 延迟 provider，使未来重排不会重新引入构造顺序空引用这类缺陷。
- UI launch smoke 已补齐为可选本地验收；CI 已补齐 build/test/export/remote range smoke 基础 workflow；内存策略已支持配置化；远程 Range 已具备基础 timeout/retry/backoff/per-host limit、清晰错误文案策略和 loopback byte-range 集成 smoke。

## 1. 背景

当前 WinPDFium 已经从最小 PDF 阅读器原型扩展到包含多标签、页面渲染、缩略图、搜索、文本选择、批注、导出、打印、主题、滚动条、打开性能监控和远程 Range PDF 支持的桌面应用雏形。

从代码检查结果看，现有实现具备继续演进的功能基础，但大型 App 化之前需要先收敛架构边界。否则继续在 `MainWindow` 和单一 WinUI 项目中叠加功能，会让后续功能开发、测试、性能调优和发布维护成本快速上升。

本方案目标不是重写应用，而是在保留当前可运行行为的前提下，按低风险顺序拆出核心库、应用服务、UI 视图和测试安全网。

## 2. 当前状态摘要

### 2.1 项目结构

当前仓库主要项目：

```text
WinPDFium.slnx
README.md
pdf_reader_open_speed_optimization_plan.md
TestData/
WinPDFium/
  WinPDFium/
    WinPDFium.csproj
    App.xaml
    App.xaml.cs
    MainWindow.xaml
    MainWindow.xaml.cs
    Pdf/
    Native/
    runtimes/
  WinPDFium.ExportSmoke/
    WinPDFium.ExportSmoke.csproj
    Program.cs
  WinPDFium (Package)/
```

当前 App 是 WinUI 3 + Windows App SDK 桌面项目，目标框架为 `net8.0-windows10.0.19041.0`。

### 2.2 构建与 smoke 结果

已验证：

```powershell
dotnet build .\WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64
```

结果：

```text
Build succeeded.
0 Warning(s)
0 Error(s)
```

显式传入测试 PDF 时 smoke 通过：

```powershell
dotnet run --project .\WinPDFium\WinPDFium.ExportSmoke\WinPDFium.ExportSmoke.csproj -p:Platform=x64 -- .\TestData\dummy.pdf
dotnet run --project .\WinPDFium\WinPDFium.ExportSmoke\WinPDFium.ExportSmoke.csproj -p:Platform=x64 -- .\TestData\jls25.pdf
```

其中 `jls25.pdf` 跑通文本抽取、搜索、文本选区、批注导出和重新打开，页数为 892。

待修问题：

`WinPDFium.ExportSmoke` 默认路径当前指向 `WinPDFium\TestData\dummy.pdf`，但测试数据实际在仓库根目录 `TestData`。这会导致不传参时 smoke 失败。

### 2.3 主要代码规模

当前关键文件规模：

```text
MainWindow.xaml.cs                  约 209 行
MainWindow.CoreCompositionState.cs  约 38 行
MainWindow.DocumentCompositionState.cs 约 64 行
MainWindow.ShellCompositionState.cs 约 62 行
MainWindow.RuntimeState.cs          约 30 行
MainWindow.PageSurfaceInitialization.cs 约 63 行
MainWindow.CommandSurfaceInitialization.cs 约 51 行
MainWindow.SidebarSurfaceInitialization.cs 约 24 行
MainWindow.ChromeSurfaceInitialization.cs 约 53 行
MainWindow.InputScrollSurfaceInitialization.cs 约 32 行
MainWindow.CommandWorkflowFactories.cs 约 139 行
MainWindow.SearchWorkflowFactories.cs 约 51 行
MainWindow.NavigationRenderWorkflowFactories.cs 约 181 行
MainWindow.DocumentWorkflowFactories.cs 约 206 行
ReaderTemplates.xaml                约 11 行
ReaderPageTemplates.xaml            约 225 行
ReaderTabTemplates.xaml             约 67 行
ReaderSidebarTemplates.xaml         约 79 行
MainWindow.xaml                     约 120 行
Pdf/PdfiumEngine.cs                 约 774 行
PdfPageViewModel.cs                 约 258 行
Pdf/PdfAnnotationExporter.cs        约 285 行
Pdf/PdfiumDocument.cs               约 284 行
PdfDocumentStateStore.cs            约 257 行
Native/PdfiumNative.cs              约 248 行
PdfDocumentTabViewModel.cs          约 227 行
Pdf/HttpRangePdfSource.cs           约 213 行
PdfPageWorkPlanner.cs               约 213 行
```

这说明最大风险不是 PDFium 封装本身，而是 UI、文档状态、调度和业务流程集中在 `MainWindow`。

## 3. 当前架构问题

### 3.1 MainWindow 职责过多

`MainWindow.xaml.cs` 当前同时承担：

- 应用窗口初始化
- 标题栏和窗口尺寸管理
- 文件打开流程
- 多标签管理
- 文档状态恢复和保存
- 页面占位创建
- 当前页和滚动位置管理
- 缩放、旋转、适宽、适页
- 页面渲染调度
- 大页面 tile 渲染
- 缩略图渲染和磁盘缓存
- 搜索和搜索高亮
- 文本选择
- 批注创建、撤销、清空
- 批注导出映射
- 打印预览和打印页面生成
- 侧边栏大纲、书签和缩略图切换
- 自定义滚动条
- 深浅主题切换
- 快捷键
- 错误弹窗

这会带来几个直接问题：

- 任意功能修改都可能影响窗口生命周期。
- 很难为打开、渲染、搜索、批注、持久化写单元测试。
- 业务状态和 UI 状态没有清晰边界。
- 后续多窗口、最近文件、插件、云同步、OCR、AI 摘要等功能会继续挤入同一个类。

### 3.2 PDF 核心接口依赖 WinUI

当前 `IPdfEngine` 返回 `WriteableBitmap`：

```csharp
public sealed record PdfRenderResult(
    int PageIndex,
    int PixelWidth,
    int PixelHeight,
    WriteableBitmap Bitmap);
```

这让 PDF 核心层直接依赖 WinUI 类型。后续要做核心库、命令行 smoke、单元测试、后台预渲染、不同 UI 前端时都会受限制。

推荐方向：

- PDFium 层只返回像素数据，例如 `PdfPixelBuffer`。
- WinUI 层负责把像素数据转换成 `WriteableBitmap`。
- 缓存层可以分为核心像素缓存和 UI bitmap 缓存。

### 3.3 Tab ViewModel 混合文档会话和 UI 表现

`PdfDocumentTabViewModel` 当前同时保存：

- 文件路径、标题、当前页、缩放、旋转
- `PdfiumEngine`
- 页面集合、搜索结果、大纲、书签
- bitmap cache
- Tab 激活、hover、主题颜色和 brush

推荐方向：

- `DocumentSession` 保存文档会话状态和服务句柄。
- `DocumentTabViewModel` 只保存 UI 展示和绑定状态。
- `PdfiumEngine` 生命周期由 `DocumentSession` 或 `DocumentSessionService` 管理。

### 3.4 Page ViewModel 混合领域数据和 WinUI 类型

`PdfPageViewModel` 当前包含：

- PDF 页面尺寸
- 显示尺寸
- `WriteableBitmap`
- `ImageSource`
- `SolidColorBrush`
- `Thickness`
- `PointCollection`
- 批注、搜索高亮、文本选择高亮
- tile bitmap

推荐方向：

- `PdfPageState` 保存页面索引、PDF 尺寸、渲染状态、批注核心数据。
- `PdfPageViewModel` 保存 WinUI 绑定需要的属性。
- 批注核心模型使用纯数据类型，UI 层再映射成 brush、thickness、point collection。

### 3.5 后台任务边界隐含

当前渲染和后台任务方向是合理的：

- PDFium 调用通过全局 `PdfiumRuntime.Gate` 串行化。
- 渲染工作通过 `Task.Run` 离开 UI 线程。
- `PdfRenderScheduler` 可以取消旧渲染。

但仍有隐患：

- UI 对象更新依赖调用上下文回到 UI 线程。
- 缩略图、搜索、页面尺寸加载、批注加载分散在 `MainWindow` 中。
- 远程 Range PDF 在 PDFium callback 中同步等待 HTTP chunk，慢网络可能占住全局 gate。

推荐方向：

- 引入 `IUiDispatcher`，所有 UI 绑定集合更新显式调度。
- 引入 `IBackgroundTaskQueue` 或 `IReaderTaskScheduler` 管理优先级、取消和降级。
- 远程源拆出请求队列、超时策略、缓存策略和错误策略。

## 4. 目标架构

建议目标结构如下：

```text
WinPDFium.Core
  Documents/
    DocumentIdentity.cs
    DocumentSessionState.cs
    DocumentViewportState.cs
  Pages/
    PdfPageState.cs
    PdfPageSize.cs
    PageRenderRequest.cs
    PageRenderPriority.cs
  Search/
    PdfSearchResult.cs
    PdfTextRect.cs
    PdfTextSelectionResult.cs
  Annotations/
    AnnotationState.cs
    AnnotationKind.cs
    AnnotationGeometry.cs
  Bookmarks/
    BookmarkState.cs
    OutlineItemState.cs
  Persistence/
    PersistedDocumentState.cs
    IDocumentStateStore.cs
  Rendering/
    PdfPixelBuffer.cs
    IPdfEngine.cs
    IPageRenderCache.cs

WinPDFium.Pdfium
  Native/
    PdfiumNative.cs
  Runtime/
    PdfiumRuntime.cs
  Documents/
    PdfiumDocument.cs
    HttpRangePdfSource.cs
  Rendering/
    PdfiumEngine.cs
  Export/
    PdfAnnotationExporter.cs

WinPDFium.Application
  Documents/
    DocumentOpenService.cs
    DocumentSession.cs
    DocumentSessionManager.cs
  Rendering/
    RenderCoordinator.cs
    PdfRenderScheduler.cs
    PdfPageWorkPlanner.cs
    PdfMemoryPressurePolicy.cs
  Thumbnails/
    ThumbnailService.cs
    ThumbnailDiskCache.cs
  Search/
    SearchService.cs
  Annotations/
    AnnotationService.cs
    AnnotationExportService.cs
  Persistence/
    DocumentStateService.cs
  Diagnostics/
    PdfOpenPerformanceMonitor.cs

WinPDFium.WinUI
  App.xaml
  MainWindow.xaml
  Shell/
    MainWindow.xaml.cs
    MainWindowViewModel.cs
  Views/
    ReaderShellView.xaml
    DocumentTabsView.xaml
    ReaderToolbarView.xaml
    SidebarView.xaml
    DocumentCanvasView.xaml
    StatusBarView.xaml
  ViewModels/
    DocumentTabViewModel.cs
    PdfPageViewModel.cs
    AnnotationViewModel.cs
  Imaging/
    WriteableBitmapFactory.cs
  Platform/
    WinUiDispatcher.cs
    FilePickerService.cs
    PrintService.cs
    ClipboardService.cs
    DialogService.cs
  Resources/
    Brushes.xaml
    ButtonStyles.xaml
    PageTemplates.xaml
    SidebarTemplates.xaml

WinPDFium.Tests
  Core tests
  Application service tests
  Serialization tests
  Rendering planner tests

WinPDFium.ExportSmoke
  PDFium integration smoke
```

## 5. 分阶段实施计划

## 阶段 0：冻结行为和建立安全网

### 目标

在开始拆分前，先确保当前行为可重复验证。这个阶段不做架构大改，只修复测试入口和增加低成本测试。

### 任务

1. 修复 `WinPDFium.ExportSmoke` 默认测试文件路径。
2. 将 `WinPDFium.ExportSmoke` 加入 `WinPDFium.slnx`。
3. 新建 `WinPDFium.Tests`。
4. 增加以下单元测试：
   - `PdfPageWorkPlanner`
   - `PdfPageBitmapCache`
   - `PdfMemoryPressurePolicy`
   - `PdfDocumentStateStore` 的本地文件路径和远程 URL 路径
   - `PdfPageBitmapCacheKey` 的 rotation normalization
5. 增加一份手动验证清单：
   - 打开 `dummy.pdf`
   - 打开 `jls25.pdf`
   - 切换页面
   - 缩放
   - 搜索
   - 文本选择
   - 添加批注
   - 保存副本
   - 打印入口
   - 多标签切换和关闭

### 验收标准

```powershell
dotnet build .\WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64
dotnet run --project .\WinPDFium\WinPDFium.ExportSmoke\WinPDFium.ExportSmoke.csproj -p:Platform=x64
dotnet test .\WinPDFium\WinPDFium.Tests\WinPDFium.Tests.csproj -p:Platform=x64
```

全部通过。

### 风险

低。主要风险是 `.slnx` 格式和 Windows App SDK 项目引用测试项目时的平台设置不一致。

### 回滚方式

只回滚测试项目、slnx 项和 smoke 默认路径即可。

## 阶段 1：拆出 Core 项目

### 目标

先创建没有 WinUI 依赖的 `WinPDFium.Core`，承载纯数据模型和接口。这个阶段不迁移 UI 行为。

### 任务

1. 新建 `WinPDFium.Core` 类库。
2. 将以下纯数据 record 移入 Core：
   - `PdfPageSize`
   - `PdfOutlineItem`
   - `PdfSearchResult`
   - `PdfTextRect`
   - `PdfTextSelectionResult`
3. 新增 `PdfPixelBuffer`：

```csharp
public sealed record PdfPixelBuffer(
    int Width,
    int Height,
    int Stride,
    byte[] BgraPixels);
```

4. 新增核心接口 `IPdfEngine`，只返回 Core 类型。
5. 暂时保留 WinUI 项目中的旧接口适配层，避免一次性大改。
6. 把 `PdfPageWorkPlanner` 移入 Core 或 Application 预备目录，优先移入 Core 如果它继续保持无 UI 依赖。
7. 把缓存 key、rotation normalization 等纯逻辑移动到 Core。

### 验收标准

- `WinPDFium.Core` 不引用 `Microsoft.UI.*`。
- `WinPDFium.Tests` 可以直接引用 Core 并测试 planner、cache key、状态模型。
- App 行为不变。

### 风险

中低。主要风险是命名空间迁移导致 using 修改较多。

### 回滚方式

保留旧类型一轮，通过 type forwarding 或 adapter 逐步切换，不做一次性删除。

## 阶段 2：拆出 Pdfium 项目

### 目标

把 PDFium 原生封装与 WinUI App 解耦，让 PDFium 能独立 smoke 和测试。

### 任务

1. 新建 `WinPDFium.Pdfium` 类库。
2. 移入：
   - `Native/PdfiumNative.cs`
   - `Pdf/PdfiumRuntime.cs`
   - `Pdf/PdfiumDocument.cs`
   - `Pdf/PdfiumEngine.cs`
   - `Pdf/HttpRangePdfSource.cs`
   - `Pdf/PdfAnnotationExporter.cs`
3. 修改 `PdfiumEngine.RenderPageAsync`：
   - 当前返回 `WriteableBitmap`
   - 改为返回 `PdfPixelBuffer`
4. 在 WinUI 项目新增 `WriteableBitmapFactory`：

```csharp
public interface IBitmapFactory
{
    Task<WriteableBitmap> CreateAsync(PdfPixelBuffer buffer, CancellationToken cancellationToken);
}
```

5. App 层渲染流程先调用 PDFium 得到 pixel buffer，再由 WinUI 层创建 bitmap。
6. PDFium DLL copy 逻辑从 WinUI 项目迁移或复制到 Pdfium 项目，保证 `ExportSmoke` 独立可运行。
7. `WinPDFium.ExportSmoke` 改为引用 `WinPDFium.Pdfium`，不再引用 WinUI App。

### 验收标准

- `WinPDFium.Pdfium` 不引用 `Microsoft.UI.*`。
- `WinPDFium.ExportSmoke` 不引用 WinUI App。
- smoke 仍能打开本地 PDF、抽取文本、搜索、文本选择、导出批注并重新打开。
- App 可正常打开和渲染 PDF。

### 风险

中。主要风险是 bitmap 创建必须在合适的 WinUI 线程上下文中执行，不能把 UI 类型留在后台核心层。

### 回滚方式

保留旧 `PdfRenderResult` 适配一轮：

```text
PdfiumEngine -> PdfPixelBuffer
WinUiPdfEngineAdapter -> PdfRenderResult with WriteableBitmap
```

## 阶段 3：引入 DocumentSession

### 目标

将“一个打开文档”的生命周期从 `PdfDocumentTabViewModel` 和 `MainWindow` 中抽出来。

### 任务

1. 新增 `DocumentSession`。
2. `DocumentSession` 持有：
   - `DocumentIdentity`
   - `IPdfEngine`
   - 页面状态集合
   - 当前页
   - 缩放
   - 旋转
   - 滚动偏移
   - 搜索状态
   - 批注状态
   - 书签状态
   - 渲染缓存
   - CancellationTokenSource 集合
3. 新增 `DocumentSessionManager`：
   - 创建 session
   - 激活 session
   - 关闭 session
   - 保存关闭前状态
   - 取消 session 后台任务
4. `PdfDocumentTabViewModel` 改为包装 `DocumentSession`，只处理 UI 绑定属性。
5. `MainWindow` 的 `_activeTab` 逐步改为 `_activeSession` + `_activeTabViewModel`。

### 迁移顺序

1. 先抽只读属性，不改行为。
2. 再抽 `ClearDocument` 和 `Dispose`。
3. 再抽 tab activate/close。
4. 最后抽 `_engine`、`_pages`、`_searchResults` 等快捷属性。

### 验收标准

- 多标签打开、切换、关闭行为不变。
- 关闭标签会释放 PDFium document。
- 关闭窗口会保存全部 session 状态并释放资源。
- `MainWindow` 不再直接拥有 `PdfiumEngine` 生命周期。

### 风险

中高。多标签和后台任务容易出现关闭已释放文档后仍更新 UI 的问题。

### 风险控制

每个后台任务开始前捕获 session id：

```csharp
Guid sessionId = session.Id;
```

每次回写前检查：

```csharp
if (!sessionManager.IsAlive(sessionId))
{
    return;
}
```

## 阶段 4：拆打开流程 DocumentOpenService

### 目标

把 `OpenDocumentAsync` 从窗口类移出，形成可测试的打开流程。

### 当前打开流程关键步骤

1. 取消当前工作。
2. 如果当前 tab 非空则创建新 tab。
3. Dispose 旧文档。
4. detect linearized。
5. load document。
6. 创建 engine。
7. 初始化文件路径、标题、页码、缩放、旋转。
8. 获取第一页尺寸。
9. 创建页面占位。
10. 恢复 metadata。
11. 优先显示缓存缩略图或渲染第一页 preview。
12. 激活 UI。
13. 启动后台工作：
    - enhance first page
    - page size background
    - outline background
    - annotation background
    - thumbnail rendering
    - performance log

### 任务

1. 新增 `DocumentOpenService`。
2. 定义打开结果：

```csharp
public sealed record DocumentOpenResult(
    DocumentSession Session,
    PdfOpenPerformanceMonitor PerformanceMonitor,
    bool IsLinearized);
```

3. 将 detect linearized、load document、创建 session、第一页尺寸加载移入 service。
4. UI 激活动作仍留在 WinUI 层。
5. 后台任务启动委托给 `DocumentBackgroundWorkService`。

### 验收标准

- `MainWindow.OpenDocumentAsync` 降到约 80 行以内。
- 打开流程测试可以使用 fake `IPdfEngineFactory`。
- 打开真实 `jls25.pdf` 的首屏行为不退化。

### 风险

中。打开流程和 UI 激活顺序会影响首屏速度。

### 风险控制

保留当前 `PdfOpenPerformanceMonitor` 指标，迁移前后比较：

- `detect_linearized`
- `load_document`
- `first_page_size`
- `create_page_placeholders`
- `time_to_first_page`
- `time_to_interactive`
- `thumbnail_first_batch`

## 阶段 5：拆渲染协调 RenderCoordinator

### 目标

把页面渲染、tile 渲染、预览渲染、缓存命中、内存压力策略从 `MainWindow` 中抽出。

### 任务

1. 新增 `RenderCoordinator`。
2. 输入：
   - `DocumentSession`
   - 当前 page index
   - viewport state
   - zoom
   - dpi
   - rotation
   - render mode
3. 输出：
   - 页面渲染完成事件
   - tile 渲染完成事件
   - 渲染状态变化事件
4. 移入：
   - `RenderPagesAroundAsync`
   - `BuildRenderQueueForCurrentViewport`
   - `RenderPageIfNeededAsync`
   - `RenderVisiblePageTilesAsync`
   - `ShouldRenderTiles`
   - `CalculateFullRenderPixelSize`
   - `GetPreviewZoom`
5. WinUI 层保留：
   - 获取当前 viewport
   - 获取 rasterization scale
   - 将 render result 映射到 `PdfPageViewModel`
6. 引入 `IUiDispatcher`，避免后台线程直接改 `ObservableCollection` 或 UI-bound property。

### 验收标准

- `MainWindow` 不再包含具体 PDF 渲染算法。
- 快速缩放、快速滚动、切换 tab 不出现旧页面覆盖新页面。
- 大页面 tile 渲染仍能增量显示。
- 内存压力下仍会清理远页缓存。

### 风险

高。渲染是用户体验核心路径，容易引入闪烁、重复渲染、取消不及时、缓存 key 不一致。

### 风险控制

分两轮拆：

1. 第一轮只移动代码，不改变算法。
2. 第二轮再调整接口和数据模型。

## 阶段 6：拆缩略图和磁盘缓存

### 目标

让缩略图生成、加载、保存、内存降级独立于窗口。

### 任务

1. 新增 `ThumbnailService`。
2. 新增 `IThumbnailDiskCache`。
3. 将 `PdfThumbnailDiskCache` 从静态类改为服务。
4. 将缩略图结果从 `ImageSource` 改为核心数据或 URI，由 WinUI 层转换。
5. 增加缓存清理策略：
   - 版本目录清理
   - 最大缓存大小
   - 最近使用时间
   - 文件不存在后的孤儿缓存处理

### 验收标准

- 打开长文档时只生成首批缩略图。
- 快速切换文档会取消旧缩略图任务。
- 本地缓存命中可记录指标。
- 远程 URL 缓存 key 稳定。

### 风险

中。主要风险是 UI 图像对象生命周期和磁盘缓存并发写入。

## 阶段 7：拆搜索和文本层

### 目标

把搜索、搜索命中列表、搜索高亮、文本选择从窗口中拆出。

### 任务

1. 新增 `SearchService`。
2. 新增 `TextSelectionService`。
3. 核心层保留 PDF 坐标结果。
4. UI 层负责 PDF 坐标和显示坐标互转。
5. 将搜索结果限制、搜索取消和增量搜索策略抽出。
6. 为搜索加入策略：
   - 当前页附近优先
   - 总结果上限
   - UI 节流
   - 长文档后台搜索进度

### 验收标准

- Ctrl+F 搜索行为不变。
- 搜索取消后旧结果不会覆盖新 query。
- 搜索高亮和当前命中高亮位置正确。
- 文本选择后复制和书签行为不变。

### 风险

中。主要风险是坐标转换和旋转页面。

## 阶段 8：拆批注模型和导出服务

### 目标

将批注核心数据从 WinUI 类型中剥离，让批注保存、恢复、导出可以独立测试。

### 任务

1. 新增核心模型：

```csharp
public sealed record AnnotationState(
    AnnotationKind Kind,
    PdfExportRect Rect,
    string Label,
    IReadOnlyList<PdfPoint> Points);
```

2. `PageAnnotationViewModel` 只作为 WinUI 显示模型。
3. 新增 `AnnotationMapper`：
   - core -> view model
   - view model -> core
   - display coordinates -> PDF coordinates
4. 新增 `AnnotationService`：
   - 添加 highlight
   - 添加 text note
   - 添加 ink
   - undo
   - clear page
   - clear all
5. 新增 `AnnotationExportService` 包装 `PdfAnnotationExporter`。

### 验收标准

- 批注保存、恢复、导出行为不变。
- 旋转和缩放后批注位置不漂移。
- `PersistedDocumentState` 不依赖 WinUI 类型。

### 风险

高。批注坐标涉及 PDF 坐标、显示坐标、旋转、缩放、打印和导出。

### 风险控制

先给现有坐标转换补测试，再迁移。

## 阶段 9：拆状态持久化

### 目标

让最近阅读位置、缩放、旋转、书签、批注保存成为独立应用服务。

### 任务

1. 将 `PdfDocumentStateStore` 改为 `IDocumentStateStore` + `JsonDocumentStateStore`。
2. 将 sidecar metadata 和 full state 读写策略文档化。
3. 明确本地文件和远程 URL 的 key 策略。
4. 新增版本迁移：
   - Version 1 当前格式
   - Version 2 可引入 document id、schema version、app version
5. 加入损坏 JSON 的处理策略：
   - metadata 损坏时忽略
   - full state 损坏时备份为 `.corrupt`

### 验收标准

- 打开文档能恢复页码、缩放、旋转、滚动位置、书签、批注。
- 损坏状态文件不会阻塞打开文档。
- 远程 URL 状态保存到 LocalAppData。

### 风险

中低。主要风险是老状态文件兼容性。

## 阶段 10：拆打印和导出

### 目标

把保存副本、导出批注、打印预览和 shell print 从窗口中拆出。

### 任务

1. 新增 `IFileSavePickerService`。
2. 新增 `DocumentExportService`。
3. 新增 `ReaderPrintService`。
4. WinUI 层只处理平台 API：
   - FileSavePicker
   - PrintManager
   - PrintDocument
5. 业务层负责：
   - 是否有批注
   - 导出目标路径
   - 临时文件生命周期
   - 导出失败回滚

### 验收标准

- Ctrl+S 保存副本行为不变。
- 有批注时可导出带批注 PDF。
- 无批注时可直接复制源文件。
- 打印入口可用。
- 临时打印文件在关闭时清理。

### 风险

中。Windows 打印 API 与窗口句柄、UI 线程绑定较强，不能过度抽象平台层。

## 阶段 11：拆 XAML 和 UI 组件

### 目标

继续把 `MainWindow.xaml` 中带窗口 `x:Name` 和事件处理器的区域拆成 Shell 和可复用 UI 组件，降低布局改动风险。

### 任务

1. 拆 ResourceDictionary：
   - `Resources/Brushes.xaml`
   - `Resources/ButtonStyles.xaml`
   - `Resources/TextBoxStyles.xaml`
   - `Resources/PageTemplates.xaml`
   - `Resources/SidebarTemplates.xaml`
2. 拆 UserControl：
   - `DocumentTabsView`
   - `ReaderToolbarView`
   - `SidebarView`
   - `DocumentCanvasView`
   - `StatusBarView`
3. `MainWindow.xaml` 只保留：
   - 根布局
   - 标题栏占位
   - Shell 组合
4. 自定义滚动条可以先保留在 `DocumentCanvasView` 和 `SidebarView` 内，不急着抽通用控件。

### 验收标准

- UI 外观不变。
- 设计资源能按模块定位。
- `MainWindow.xaml` 显著缩小。
- 各组件绑定到明确 ViewModel。

### 风险

中。XAML 拆分容易引入 resource lookup、name scope、event handler 断裂问题。

### 风险控制

每次只拆一个区域。拆完立即构建并手动打开应用检查。

## 阶段 12：引入命令和 MVVM 边界

### 目标

将 UI click handler 从窗口后置代码中迁移到 ViewModel command，减少窗口类状态。

### 任务

1. 引入轻量 `RelayCommand` 和 `AsyncRelayCommand`。
2. 将以下命令迁移：
   - Open
   - SaveAs
   - Print
   - PreviousPage
   - NextPage
   - ZoomIn
   - ZoomOut
   - FitWidth
   - FitPage
   - Rotate
   - ToggleSidebar
   - SearchPrevious
   - SearchNext
   - ClearSearch
   - AddBookmark
   - ClearBookmarks
3. 快捷键调用 ViewModel command。
4. Window 后置代码保留平台生命周期和无法直接绑定的低层事件。

### 验收标准

- `MainWindow.xaml.cs` 继续下降。
- 大部分功能命令可在 ViewModel 测试。
- `CanExecute` 能反映当前文档状态。

### 风险

中。WinUI 事件和控件状态部分不适合一次性 MVVM 化，尤其是 pointer gesture 和 custom scrollbar。

## 阶段 13：性能与可靠性加固

### 目标

在结构稳定后加强大型文档、远程文档和长时间运行场景。

### 任务

1. 打开性能指标持续记录：
   - Time To First Page
   - Time To Interactive
   - first thumbnail batch
   - page bitmap cache hit rate
   - thumbnail disk cache hit rate
   - cancellation count
   - memory pressure level
2. 远程 PDF 加强：
   - range request timeout
   - per-host request limit
   - retry with backoff
   - cancellation propagation
   - clear error message
3. 内存加强：
   - bitmap cache size configurable
   - thumbnail memory retain radius
   - explicit GC only in critical pressure if needed
   - large tile count cap
4. 崩溃和异常：
   - PDFium load error mapping
   - corrupted PDF handling
   - password PDF placeholder
   - file access denied
   - save target locked
5. 自动化：
   - CI build
   - smoke test
   - unit test
   - optional UI smoke

### 验收标准

- 500 页以上文档首屏可用。
- 大图页面缩放不导致 OOM。
- 快速滚动和缩放不堆积旧任务。
- 远程文档慢网络失败可恢复。

## 6. 建议执行顺序

推荐最小可落地顺序：

```text
0. 修 smoke 默认路径并加入解决方案
1. 新建 WinPDFium.Tests
2. 新建 WinPDFium.Core
3. 迁移纯数据模型和 planner
4. 新建 WinPDFium.Pdfium
5. PdfiumEngine 改为返回 PdfPixelBuffer
6. WinUI 增加 WriteableBitmapFactory
7. ExportSmoke 改引用 Pdfium 项目
8. 引入 DocumentSession
9. 拆 DocumentOpenService
10. 拆 RenderCoordinator
11. 拆 ThumbnailService
12. 拆 SearchService
13. 拆 AnnotationService
14. 拆状态持久化、导出、打印
15. 拆 XAML 资源和 UserControl
16. 命令化和 MVVM 收敛
17. 性能、远程、内存、CI 加固
```

## 7. 推荐里程碑

### M1：测试安全网可用

范围：

- smoke 默认不传参可跑
- smoke 加入 solution
- 新增 tests 项目
- planner/cache/state 基础测试

完成后价值：

- 后续拆分有回归保护。

### M2：PDFium 独立库可用

范围：

- Core 项目存在
- Pdfium 项目存在
- ExportSmoke 不依赖 WinUI
- App 仍能渲染

完成后价值：

- 核心 PDF 能独立演进。
- 后续可做命令行工具、自动化测试、性能 benchmark。

### M3：文档会话清晰

范围：

- DocumentSession 管理文档生命周期
- Tab ViewModel 不直接拥有 engine
- 关闭文档取消全部后台任务

完成后价值：

- 多标签、多窗口、最近文件和会话恢复可继续扩展。

### M4：渲染服务清晰

范围：

- RenderCoordinator 管理渲染请求
- 缓存、tile、preview、取消逻辑脱离窗口
- UI 更新通过 dispatcher

完成后价值：

- 大文档性能调优可以集中处理。

### M5：UI Shell 组件化

范围：

- XAML resources 拆分
- toolbar/sidebar/canvas/status/tab 拆成独立 view
- MainWindow 只做窗口 shell

完成后价值：

- 后续 UI 迭代不会持续扩大窗口类。

## 8. 关键验收命令

每个阶段至少运行：

```powershell
dotnet build .\WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64
dotnet run --project .\WinPDFium\WinPDFium.ExportSmoke\WinPDFium.ExportSmoke.csproj -p:Platform=x64
```

引入测试项目后增加：

```powershell
dotnet test .\WinPDFium\WinPDFium.Tests\WinPDFium.Tests.csproj -p:Platform=x64
```

涉及 PDFium 项目拆分后增加：

```powershell
dotnet build .\WinPDFium\WinPDFium.Pdfium\WinPDFium.Pdfium.csproj -p:Platform=x64
dotnet run --project .\WinPDFium\WinPDFium.ExportSmoke\WinPDFium.ExportSmoke.csproj -p:Platform=x64 -- .\TestData\jls25.pdf
dotnet run --project .\WinPDFium\WinPDFium.RemoteRangeSmoke\WinPDFium.RemoteRangeSmoke.csproj -p:Platform=x64 -- .\TestData\jls25.pdf
```

本地已恢复依赖、需要完整 GUI 启动验收时运行：

```powershell
.\scripts\verify.ps1 -RunUiSmoke -NoRestore
```

`-RunUiSmoke` 会启动 WinPDFium 打开 `TestData\jls25.pdf`，等待主窗口句柄出现后关闭窗口；`-NoRestore` 用于网络受限但依赖已恢复的本地环境，避免验收过程误触 NuGet。

## 9. 不建议的做法

### 9.1 不建议一次性 MVVM 重写

原因：

- 当前窗口包含大量 pointer gesture、custom scrollbar、print API、file picker、window title bar 逻辑。
- 一次性改写会导致回归面积过大。
- 应先抽核心服务，再做命令和绑定收敛。

### 9.2 不建议先改 UI 外观

原因：

- 当前最大风险在职责边界和测试，而不是视觉样式。
- 先改 UI 会放大 XAML name scope 和 event handler 风险。

### 9.3 不建议直接引入大型框架

原因：

- 当前代码可以通过轻量服务和接口逐步收敛。
- 直接引入复杂框架会增加迁移成本，并且不能自动解决 PDFium、WinUI 线程和文档生命周期问题。

### 9.4 不建议重写 PDFium 引擎

原因：

- 现有 PDFium smoke 已能覆盖打开、文本、搜索、选择、导出和大文档重新打开。
- 更高收益是先把返回类型和项目边界拆清楚。

## 10. 风险矩阵

| 风险 | 影响 | 概率 | 优先级 | 控制方式 |
|---|---:|---:|---:|---|
| MainWindow 持续膨胀 | 高 | 高 | P0 | 先抽 DocumentSession 和服务 |
| PDF 核心依赖 WinUI | 高 | 高 | P0 | 引入 Core 类型和 PdfPixelBuffer |
| 多标签关闭后后台任务回写 | 高 | 中 | P0 | session id 校验和统一取消 |
| 渲染迁移导致首屏变慢 | 高 | 中 | P0 | 保留性能指标做迁移前后对比 |
| 批注坐标迁移出错 | 高 | 中 | P1 | 先补坐标转换测试 |
| XAML 拆分 resource 断裂 | 中 | 中 | P1 | 每次只拆一个区域 |
| 远程 Range 慢请求占用 gate | 中 | 中 | P1 | 后续加请求队列和超时 |
| smoke 默认路径失败 | 中 | 高 | P0 | 阶段 0 修复 |

## 11. 近期可执行任务清单

建议下一批直接执行：

1. 修复 `WinPDFium.ExportSmoke/Program.cs` 默认路径。
2. 将 `WinPDFium.ExportSmoke` 加入 `WinPDFium.slnx`。
3. 新建 `WinPDFium.Tests`。
4. 给 `PdfPageWorkPlanner` 增加测试。
5. 给 `PdfPageBitmapCacheKey.Create` 增加 rotation normalization 测试。
6. 新建 `WinPDFium.Core`。
7. 迁移 PDF 纯 record 类型。
8. 新增 `PdfPixelBuffer`。
9. 新建 WinUI `WriteableBitmapFactory`。
10. 准备 `WinPDFium.Pdfium` 拆分 PR。

## 12. 完成后的理想状态

重构完成后，代码应满足：

- PDFium 核心不依赖 WinUI。
- 文档生命周期由 `DocumentSession` 管理。
- 后台任务有统一取消和回写校验。
- 渲染策略集中在 `RenderCoordinator`。
- 搜索、批注、缩略图、状态保存、导出、打印各自独立。
- MainWindow 只作为 Shell 和平台生命周期入口。
- 大部分业务逻辑能在单元测试或 smoke 中验证。
- 后续添加 OCR、AI 摘要、最近文件、云同步、多窗口、插件系统时不需要继续扩张 `MainWindow`。
## 13. 2026-06-13 执行记录：UserControl 重复结构收敛

本轮继续执行分阶段重构计划，重点收敛 `ReaderDocumentCanvasView` 与 `ReaderSidebarView` 中重复的 overlay scrollbar XAML 和 pointer 事件转发。

- 新增 `Controls/OverlayScrollbarView.xaml` 与 `Controls/OverlayScrollbarView.xaml.cs`，统一封装 overlay scrollbar 的 track/thumb 结构、样式引用和 pointer 事件出口。
- `ReaderDocumentCanvasView` 改为复用 `OverlayScrollbarView`，对外仍保留原有 `OverlayScrollTrack`、`OverlayScrollThumb` 属性和 `OverlayScroll*` 事件，现有 `ReaderOverlayScrollbarFactory` / handler controller 合约不变。
- `ReaderSidebarView` 改为复用同一控件，对外仍保留原有 `SidebarScrollTrack`、`SidebarScrollThumb` 属性和 `SidebarScroll*` 事件，避免上层 workflow/controller 受到 UI 内部重排影响。
- 本轮已通过增量构建：`dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`。
- 当前仍未宣告全部完成：后续还需要继续按计划收敛剩余 control-specific 的 list/page/input 事件转发、命令入口和状态组合边界，并持续跑完整验证链路。
## 14. 2026-06-13 执行记录：侧栏列表默认行为收敛

本轮继续收敛 `ReaderSidebarView` 内部重复结构，目标是减少 XAML 中三个侧栏列表的共同配置，而不改变上层 controller 对 `ListView` 的访问方式。

- 新增 `Controls/ReaderSidebarListView.cs`，继承 `ListView` 并统一设置 `IsItemClickEnabled`、`SelectionMode` 以及水平/垂直滚动条隐藏策略。
- `ReaderSidebarView.xaml` 中的 thumbnail / outline / bookmark 三个列表改为 `ReaderSidebarListView`，仅保留各自差异：padding、template、container style、visibility、footer 和事件绑定。
- `ReaderSidebarView.xaml.cs` 对外仍返回 `ListView`，`ReaderDocumentSurfaceController`、`ReaderSidebarSurfaceController`、`ReaderSidebarNavigationHandlerController` 等现有调用方无需调整。
- 本轮已通过增量构建：`dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`。
## 15. 2026-06-13 执行记录：命令栏事件转发收敛

本轮继续收敛 `ReaderCommandBarView` 的纯 pass-through 事件，目标是让命令栏只保留自身布局相关事件，把页码、搜索框和缩放文本输入事件交给 workflow/controller 直接订阅对应子控件。

- `ReaderCommandBarView.xaml` 移除 `PageNumberBox` 的 `KeyDown` / `LostFocus` / `TextChanged` handler、`ZoomText` 的 `Tapped` handler，以及 `SearchBoxView` 的三项查询事件 handler。
- `ReaderCommandBarView.xaml.cs` 删除 `PageNumberKeyDown`、`PageNumberLostFocus`、`PageNumberTextChanged`、`SearchQueryTextChanged`、`SearchQueryGotFocus`、`SearchQueryLostFocus`、`ZoomTextTapped` 及其转发方法，仅保留 `CommandBarSizeChanged`。
- `ReaderCommandInputHandlerController` 改为直接订阅 `_commandBar.PageNumberBox`、`_commandBar.SearchBox` 和 `_commandBar.ZoomText` 的事件；现有 handler 方法和业务行为保持不变。
- 本轮已通过增量构建：`dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`。
## 16. 2026-06-13 执行记录：Command Surface 搜索/页码边界拆分

本轮继续收敛 `ReaderCommandSurfaceController` 的职责边界，将搜索框和页码输入从命令栏大 facade 中剥离为独立 surface。

- 新增 `ReaderSearchSurfaceController`，统一封装 `SearchBoxView` 的启用状态、焦点、查询文本、查询状态和状态文本更新。
- 新增 `ReaderPageNumberSurfaceController`，统一封装页码 `TextBox` 的可编辑状态、文本和选择位置读写。
- `ReaderCommandSurfaceFactory` 现在创建并返回 `SearchSurface` 与 `PageNumberSurface`，`ReaderSearchBoxController` 和 `ReaderPageNumberInputController` 直接依赖对应 surface 的方法。
- `ReaderSearchCommandController`、`ReaderSearchWorkflowController`、`ReaderKeyboardCommandWorkflowController`、tab 激活、文档打开恢复和 chrome 状态更新路径改为依赖 `ReaderSearchSurfaceController`，减少对 `ReaderCommandSurfaceController` 的横向耦合。
- `ReaderCommandSurfaceController` 保留命令状态、文档 UI 状态、toolbar layout、rendering state、tool button visual 和 more menu 等整体命令栏职责；搜索与页码输入细节已从该 facade 移出。
- 本轮已通过增量构建：`dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`。
## 17. 2026-06-13 执行记录：工具按钮 Surface 拆分

本轮继续收敛 `ReaderCommandSurfaceController` 的 UI 职责，将工具按钮 checked 状态和 active visual 从命令栏大 surface 中剥离。

- 新增 `ReaderToolSurfaceController`，集中管理 highlight / comment / ink 三个工具按钮的 checked 状态和 active/inactive palette。
- `ReaderToolCommandController` 与 `ReaderToolWorkflowController` 改为依赖 `ReaderToolSurfaceController`，不再通过 `ReaderCommandSurfaceController` 更新工具按钮状态。
- `ReaderDocumentResetController` 清空 active tool 时改为通过 `ReaderToolSurfaceController.ClearToolState` 复位按钮状态。
- `ReaderCommandSurfaceFactory` 现在创建并返回 `ToolSurface`，`MainWindow` composition state 增加 `_toolSurfaceController`。
- `ReaderCommandSurfaceController` 继续保留工具按钮 enabled 状态设置，因为它属于整体 command availability；工具按钮 checked/visual 状态已转移到专门 surface。
- 本轮已通过增量构建：`dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`。
## 18. 2026-06-13 执行记录：Toolbar Surface 拆分

本轮继续收敛 `ReaderCommandSurfaceController` 的 chrome 职责，将 toolbar layout 和 loading ring/rendering state 从命令栏大 surface 中拆出。

- 新增 `ReaderToolbarSurfaceController`，集中管理 command bar 宽度读取、toolbar layout 应用和 loading ring busy 状态。
- `ReaderChromeWorkflowController.UpdateToolbarLayout` 改为依赖 `ReaderToolbarSurfaceController`，不再通过 `ReaderCommandSurfaceController` 读取宽度和应用 layout。
- `ReaderRenderingStateController` 改为依赖 `ReaderToolbarSurfaceController`，只负责把 rendering/loading 状态合成为 busy 状态并应用到 loading ring。
- `ReaderCommandSurfaceFactory` 返回 `ToolbarSurface`，`MainWindow` composition state 增加 `_toolbarSurfaceController`。
- `ReaderCommandSurfaceController` 继续保留 command availability、document UI state、more menu 和 sidebar toggle visual；toolbar layout/rendering chrome 已转移到专门 surface。
- 本轮已通过增量构建：`dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`。
## 19. 2026-06-13 执行记录：Document Status Surface 拆分

本轮继续收敛 `ReaderCommandSurfaceController` 的状态展示职责，将文档状态栏和页码/缩放显示更新从 command availability surface 中拆出。

- 新增 `ReaderDocumentStatusSurfaceController`，集中管理 `ReaderDocumentUiState` 到状态栏、页码框、页数文本和缩放文本的 UI 应用。
- `ReaderDocumentUiController` 改为依赖 `ReaderDocumentStatusSurfaceController`，不再通过 `ReaderCommandSurfaceController.ApplyDocumentUiState` 更新文档 UI 状态。
- `StatusToolText` 改为写入 `ReaderDocumentStatusSurfaceController.ApplyStatusToolText`，状态文本更新不再经过 command surface。
- `ReaderCommandSurfaceFactory` 返回 `DocumentStatusSurface`，`MainWindow` composition state 增加 `_documentStatusSurfaceController`。
- `ReaderCommandSurfaceController` 继续保留 command availability、empty state、more menu 和 sidebar toggle visual；文档状态展示已转移到专门 surface。
- 本轮已通过增量构建：`dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`。
## 20. 2026-06-13 执行记录：More Menu Surface 拆分

本轮继续收敛 `ReaderCommandSurfaceController` 的剩余非 command-state 职责，将 More 菜单的显示锚点从 command surface 中拆出。

- 新增 `ReaderMoreMenuSurfaceController`，只负责把 `MenuFlyout` 显示到 `ReaderCommandBarView.MoreButton`。
- `ReaderMoreMenuWorkflowController` 的 show delegate 改为调用 `_moreMenuSurfaceController.ShowMoreMenu`，不再依赖 `_commandSurfaceController.ShowMoreMenu`。
- `ReaderCommandSurfaceFactory` 返回 `MoreMenuSurface`，`MainWindow` composition state 增加 `_moreMenuSurfaceController`。
- `ReaderCommandSurfaceController` 进一步收敛为 command availability 和 sidebar toggle visual 的 surface。
- 本轮已通过增量构建：`dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`。
## 21. 2026-06-13 执行记录：Empty State 归入 Document Surface

本轮继续收敛 `ReaderCommandSurfaceController` 的剩余职责，将空文档提示从 command state surface 中迁回 document surface。

- `ReaderCommandStateController.Update` 现在同时接收 `ReaderDocumentSurfaceController`，用 `ReaderDocumentSurfaceController.ApplyEmptyState` 应用 `ReaderCommandState.ShowEmptyState && !isLoadingDocument`。
- `ReaderCommandSurfaceController` 删除 `ReaderDocumentCanvasView` 依赖，不再直接访问 `EmptyText`。
- `ReaderCommandSurfaceFactory` 创建 `ReaderCommandSurfaceController` 时不再传入 `documentCanvas`。
- `ReaderChromeWorkflowController.UpdateCommandState` 传入 `_documentSurfaceController`，保持原有空状态显示逻辑不变。
- 本轮已通过增量构建：`dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`。
## 22. 2026-06-13 执行记录：Command Surface 纯化

本轮继续收敛 `ReaderCommandSurfaceController` 的最后一批非 enabled-state 职责，使其只负责 command availability 映射。

- 新增 `ReaderSidebarToggleSurfaceController`，集中管理侧栏按钮 active/inactive visual 和 palette。
- `ReaderCommandStateController.Update` 现在将 `ReaderCommandState` 分发到三个 surface：`ReaderCommandSurfaceController` 应用 enabled 状态，`ReaderDocumentSurfaceController` 应用 empty state，`ReaderSidebarToggleSurfaceController` 应用侧栏按钮 visual。
- `ReaderCommandSurfaceController` 删除空状态、document canvas、侧栏按钮 visual 和 brush/palette 逻辑，现在只保留按钮/输入/search/tool 的 enabled 状态映射。
- `ReaderChromeWorkflowController` 与 `MainWindow` composition state 增加 sidebar toggle surface 依赖，原有 `UpdateCommandState` 行为保持不变。
- 本轮已通过增量构建：`dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`。
## 23. 2026-06-13 执行记录：ReaderCommands Actions 聚合

本轮转向 Application 层命令模型，收敛 `ReaderCommands` 的长构造参数列表，为后续继续拆分 command workflow 降低耦合。

- 新增 `ReaderCommandActions` record，将 Open、SaveAs、Print、Navigation、Zoom、Search、Bookmark、Tool、Window 等 29 个命令行为统一聚合。
- `ReaderCommands` 构造函数改为接收 `ReaderCommandActions`，内部仍按原 `ReaderCommandState` 创建各个 `AsyncRelayCommand`，can-execute 语义不变。
- `ReaderCommandWorkflowController.CreateAndBind` 改为先构造 `ReaderCommandActions`，再创建 `ReaderCommands`。
- `ReaderCommandsTests` 的 helper 改为构造 `ReaderCommandActions`，保留现有命令状态和执行行为测试。
- 本轮已通过增量构建：`dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`。
## 24. 2026-06-13 执行记录：Command Workflow Actions 收敛

本轮继续沿着 `ReaderCommandActions` 聚合推进，进一步收敛 `ReaderCommandWorkflowController` 的构造和字段规模。

- `ReaderCommandWorkflowController` 构造函数改为接收 `ReaderCommandActions`，内部不再保存 29 个独立 `Func<Task>` 字段。
- `ReaderCommandWorkflowController.CreateAndBind` 现在直接用 `_actions` 创建 `ReaderCommands`，职责收敛为“创建命令并绑定 UI”。
- `MainWindow.CommandWorkflowFactories.cs` 新增 `CreateReaderCommandActions`，集中构造命令行为集合；`CreateCommandWorkflowController` 只负责把 binding controller provider 与 actions 交给 workflow controller。
- 本轮已通过增量构建：`dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`。
## 25. 2026-06-13 执行记录：More Menu Workflow Actions 收敛

本轮继续收敛命令相关 workflow 的长参数结构，将 `ReaderMoreMenuWorkflowController` 内部的 More 菜单行为集合聚合为已有的 `ReaderMoreMenuActions`。

- `ReaderMoreMenuWorkflowController` 构造函数改为接收 `ReaderMoreMenuActions`，内部不再保存 15 个独立 action/delegate 字段。
- `ReaderMoreMenuWorkflowController.Show` 直接把 `_actions` 传给 `ReaderMoreMenuController.ShowForTab`，行为保持不变。
- `MainWindow.CommandWorkflowFactories.cs` 新增 `CreateReaderMoreMenuActions`，集中构造 More 菜单行为集合。
- `CreateMoreMenuWorkflowController` 现在只负责组合 More 菜单 controller、tab/context provider、show delegate 和 actions。
- 本轮已通过增量构建：`dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`。
## 26. 2026-06-13 执行记录：Keyboard Accelerator Actions 收敛

本轮继续收敛命令相关 workflow 的 action 聚合模式，将 `ReaderKeyboardAcceleratorWorkflowController` 简化为只负责注册快捷键 actions。

- `ReaderKeyboardAcceleratorWorkflowController` 构造函数改为接收 `ReaderKeyboardAcceleratorActions`，内部不再保存 reader commands provider 和 9 个独立快捷键 action 字段。
- `ReaderKeyboardAcceleratorWorkflowController.Register` 直接把 `_actions` 传给 `ReaderKeyboardAcceleratorController.Register`。
- `MainWindow.CommandWorkflowFactories.cs` 新增 `CreateReaderKeyboardAcceleratorActions`，集中构造快捷键行为集合。
- 新增 `ExecuteReaderCommand` helper，统一处理依赖 `ReaderCommands` 的快捷键执行路径。
- 本轮已通过增量构建：`dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`。
## 27. 2026-06-13 执行记录：Open Document Workflow Context/Actions 收敛

本轮继续处理长构造 workflow，将 `ReaderOpenDocumentWorkflowController` 的上下文查询和外部动作委托分组聚合，降低打开文档流程的构造耦合。

- 新增 `ReaderOpenDocumentContext` record，聚合 active tab、tab alive/active 判断、page placeholder surface、document surface 和当前页索引读取。
- 新增 `ReaderOpenDocumentActions` record，聚合 cancel/reset/loading/rendering/chrome/sidebar/document state/render/outline/annotation/thumbnail 等外部动作。
- `ReaderOpenDocumentWorkflowController` 构造函数改为接收 `ReaderOpenDocumentContext` 和 `ReaderOpenDocumentActions`，内部不再保存二十多个独立 delegate 字段。
- `MainWindow.DocumentWorkflowFactories.cs` 新增 `CreateOpenDocumentContext` 和 `CreateOpenDocumentActions`，集中构造打开文档流程依赖。
- 打开文档流程行为保持不变：仍按原顺序执行取消、tab 激活、reset、open、page preparation、UI 更新、位置恢复、首屏渲染和后台任务启动。
- 本轮已通过增量构建：`dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`。

## 28. 2026-06-13 执行记录：Document UI Context/Actions 收敛

本阶段继续处理 MainWindow 组合层到 workflow controller 的长委托列表，将 `ReaderDocumentUiController` 的文档 UI 刷新依赖拆成 context 与 actions 两类，降低构造器噪声并保持刷新顺序不变。

- 新增 `ReaderDocumentUiContext` record，聚合文档状态 surface 获取逻辑，避免 controller 直接持有单个匿名 provider 字段。
- 新增 `ReaderDocumentUiActions` record，聚合标题更新、UI updating 标记、缩略图/侧栏/搜索/命令/工具栏/overlay scrollbar 更新动作。
- `ReaderDocumentUiController` 构造器从 14 个零散参数收敛为 `ReaderDocumentUiStateService`、`ReaderDocumentUiContext`、`ReaderDocumentUiActions` 三个入口。
- `MainWindow.DocumentWorkflowFactories.cs` 新增 `CreateDocumentUiActions` helper，将具体 UI wiring 留在 composition root，controller 内部只表达“何时执行哪些动作”。
- 保持行为不变：`SetIsUpdatingUi(true/false)` 的 try/finally 范围、document status 更新、active thumbnail/sidebar selection 更新、defer heavy chrome 分支，以及 overlay scrollbar 的即时/排队刷新顺序均未改变。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`。

## 29. 2026-06-13 执行记录：Chrome Workflow Context/Actions/Surfaces 收敛

本阶段继续收敛 MainWindow chrome 初始化中的长委托列表，将 `ReaderChromeWorkflowController` 的依赖按“状态上下文、状态写入动作、surface 获取”三类拆分，保留原有主题、渲染状态、命令状态和 toolbar layout 逻辑。

- 新增 `ReaderChromeWorkflowContext` record，聚合 active tab、tab count、search/sidebar/loading/theme/rendering 状态、reader commands、window、tabs、search focus 与 sidebar tab provider。
- 新增 `ReaderChromeWorkflowActions` record，聚合 theme/rendering/sidebar tab 写入动作，避免 workflow controller 直接保存多个 setter 委托。
- 新增 `ReaderChromeWorkflowSurfaces` record，聚合 command/document/sidebar toggle/toolbar/rendering/theme surface controller provider。
- `ReaderChromeWorkflowController` 构造器从大量 `Func`/`Action` 参数收敛为 `ReaderCommandStateController`、`ToolbarLayoutPlanner`、context、actions、surfaces 五个入口。
- `MainWindow.ChromeSurfaceInitialization.cs` 按 context/actions/surfaces 三组重新 wiring，composition root 仍负责连接 MainWindow 字段和 UI surface。
- 保持行为不变：`ToggleThemeAsync` 仍先写入 theme 状态、应用 root theme、刷新 theme surfaces、再同步 sidebar tab；`SetRenderingState` 仍先写入 rendering 状态、刷新 rendering surface、再更新 command state；command state、toolbar layout、theme surface 和 search box visual 的调用顺序未改变。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 412 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 30. 2026-06-13 执行记录：Document Reset Context/Actions/Surfaces 收敛

本阶段处理 `ReaderDocumentResetController` 的 reset 依赖混合问题，将 active tab/theme 状态、重置动作、tool/document surface provider 分组注入，继续减少 MainWindow 到 workflow controller 的长委托列表。

- 新增 `ReaderDocumentResetContext` record，聚合 active tab 与 dark theme provider。
- 新增 `ReaderDocumentResetActions` record，聚合取消后台工作、设置 active tool、设置 UI updating 标记、刷新 document UI 与刷新 command state 动作。
- 新增 `ReaderDocumentResetSurfaces` record，聚合 tool surface 与 document surface provider。
- `ReaderDocumentResetController` 构造器从多个零散 `Func`/`Action` 参数收敛为 visible page window controller、open document session controller、context、actions、surfaces。
- `MainWindow.DocumentWorkflowFactories.cs` 按 context/actions/surfaces 重新 wiring reset controller，composition root 仍保留对 MainWindow 字段和 surface controller 的连接职责。
- 保持行为不变：reset 仍按取消工作、重置 visible page window、清空 active tool、清理 tool surface 状态、try/finally 重置文档视图、显示 empty state、刷新 document UI、刷新 command state 的顺序执行。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 412 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 31. 2026-06-13 执行记录：Initial Shell Context/Providers/Actions 收敛

本阶段处理 `ReaderInitialShellWorkflowController` 的启动初始化依赖混合问题，将初始 tab/theme/tool 状态、延迟创建的 controller provider，以及 shell 初始化写入动作分组注入，降低构造器参数噪声并保持启动顺序不变。

- 新增 `ReaderInitialShellContext` record，聚合 tabs 集合、active tab、active tool 与 dark theme provider。
- 新增 `ReaderInitialShellProviders` record，聚合 chrome workflow、tab collection binding、page surface handler 三个延迟 provider。
- 新增 `ReaderInitialShellActions` record，聚合 document tabs source 绑定与 ReaderCommands 写入动作。
- `ReaderInitialShellWorkflowController` 构造器从 tabs、多个 `Func` 和多个 `Action` 混合参数收敛为 context、核心 controller、providers、actions。
- `MainWindow.xaml.cs` 更新 initial shell 构造调用，保持其创建时机仍在 surface 初始化之前，`Initialize()` 仍在所有 surface/controller 初始化完成后执行。
- 保持行为不变：初始化仍按配置 active tab commands、加入 tabs、设置 active、绑定 titlebar tabs source、创建并绑定 reader commands、绑定 active tab collections、注册 page surface handler、注册 keyboard accelerators、设置 sidebar thumbnails tab、刷新 theme surfaces、刷新 document UI、刷新 command state、刷新 toolbar layout 的顺序执行。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 412 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 32. 2026-06-13 执行记录：Sidebar Toggle Context/Surfaces/Actions 收敛

本阶段处理 `ReaderSidebarToggleWorkflowController` 的 sidebar open 状态、surface provider 和滚动条/命令刷新动作混合注入问题，继续将 MainWindow 构造层的匿名委托按职责分组。

- 新增 `ReaderSidebarToggleContext` record，聚合 sidebar open 状态读取与写入。
- 新增 `ReaderSidebarToggleSurfaces` record，聚合 sidebar surface controller provider。
- 新增 `ReaderSidebarToggleActions` record，聚合 active sidebar scroll viewer hook、sidebar overlay scrollbar 即时刷新、排队刷新和 command state 刷新动作。
- `ReaderSidebarToggleWorkflowController` 构造器从多个零散 `Func`/`Action` 参数收敛为 options、sidebar column、context、surfaces、actions。
- `MainWindow.xaml.cs` 更新 `_sidebarToggleWorkflowController` wiring，composition root 仍负责连接 `_sidebarOpen`、`_sidebarSurfaceController`、overlay scrollbar workflow 和 chrome workflow。
- 保持行为不变：toggle 仍按反转 sidebar open 状态、更新列宽、应用 sidebar visibility、hook active scroll viewer、即时刷新 sidebar scrollbar、排队刷新 sidebar scrollbar、刷新 command state 的顺序执行。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 412 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 33. 2026-06-13 执行记录：Tool Workflow Context/Surfaces/Actions 收敛

本阶段处理 `ReaderToolWorkflowController` 的 active tab/tool/theme provider、tool surface provider 与 active tool/document UI 更新动作混合注入问题，保持工具切换语义不变。

- 新增 `ReaderToolWorkflowContext` record，聚合 active tab、active tool 与 dark theme provider。
- 新增 `ReaderToolWorkflowSurfaces` record，聚合 tool surface controller provider。
- 新增 `ReaderToolWorkflowActions` record，聚合 active tool 写入与 document UI 刷新动作。
- `ReaderToolWorkflowController` 构造器从多个零散 `Func`/`Action` 参数收敛为 tool command controller、context、surfaces、actions。
- `MainWindow.xaml.cs` 更新 `_toolWorkflowController` wiring，composition root 仍负责连接 `_activeTab`、`_activeTool`、`_isDarkTheme`、`_toolSurfaceController` 与 document UI 刷新。
- 保持行为不变：`SetActiveTool` 仍调用 `ReaderToolCommandController.ToggleTool` 计算下一工具状态，写回 active tool 后立即刷新 document UI。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 412 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 34. 2026-06-13 执行记录：Overlay Scrollbar Context/Surfaces 收敛

本阶段处理 `ReaderOverlayScrollbarWorkflowController` 的 sidebar tab provider 与多个 surface provider 混合注入问题，将滚动条 workflow 的读取上下文和 UI surface 获取职责分组，保持刷新计划与滚动条计算行为不变。

- 新增 `ReaderOverlayScrollbarContext` record，聚合 active sidebar tab provider。
- 新增 `ReaderOverlayScrollbarSurfaces` record，聚合 overlay scrollbar event controller、document surface、sidebar surface、sidebar scroll viewer controller provider。
- `ReaderOverlayScrollbarWorkflowController` 构造器从多个零散 `Func` 参数收敛为 refresh plan controller、context、surfaces。
- `MainWindow.xaml.cs` 更新 `_overlayScrollbarWorkflowController` wiring，composition root 仍负责连接 `_sidebarTab`、`_overlayScrollbarEventController`、document/sidebar surface 与 sidebar scroll viewer controller。
- 保持行为不变：hook active sidebar scroll viewer、sidebar/document scrollbar 更新、sidebar/document track height 读取，以及 overlay scrollbar refresh plan 应用逻辑均保持原调用顺序和 fallback 语义。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 412 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 35. 2026-06-13 执行记录：Sidebar Chrome Context/Surfaces/Actions 收敛

本阶段处理 `ReaderSidebarChromeController` 的 active tab/page/theme provider、sidebar surface provider，以及 sidebar tab 写入和滚动条刷新动作混合注入问题，继续把侧栏 chrome 的读取、surface 和动作职责分组。

- 新增 `ReaderSidebarChromeContext` record，聚合 active tab、active page index 与 dark theme provider。
- 新增 `ReaderSidebarChromeSurfaces` record，聚合 sidebar surface controller provider。
- 新增 `ReaderSidebarChromeActions` record，聚合 sidebar tab 写入、active sidebar scroll viewer hook、sidebar overlay scrollbar 更新和 UI 线程排队动作。
- `ReaderSidebarChromeController` 构造器从多个零散 `Func`/`Action` 参数收敛为 sidebar state service、context、surfaces、actions。
- `MainWindow.xaml.cs` 更新 `_sidebarChromeController` wiring，composition root 仍负责连接 `_activeTab`、`_pageIndex`、`_isDarkTheme`、`_sidebarSurfaceController`、`_sidebarTab`、overlay scrollbar workflow 与 DispatcherQueue。
- 保持行为不变：`SetTab` 仍先创建 sidebar state、写入标准 tab key、应用 sidebar state、刷新 scroll chrome；`UpdateSelections` 仍清理列表选择后按 active page/dark theme 应用 outline/bookmark item state；`UpdateScrollChrome` 仍执行即时 hook/update，并在 UI 队列中重复 hook/update。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 412 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 36. 2026-06-13 执行记录：Transient State Actions 收敛

本阶段处理 `ReaderTransientStateController` 的清理工具、清理选区、状态栏更新、UI updating、搜索框同步和搜索执行动作分散注入问题，将 Esc/临时状态清理所需动作集中到一个 actions record。

- 新增 `ReaderTransientStateActions` record，聚合 clear active tool、clear text selection、status tool text 写入、UI updating 写入、search query 应用和 search 执行动作。
- `ReaderTransientStateController` 构造器从多个零散 `Action`/`Func` 参数收敛为 transient state service、status text service、actions。
- `MainWindow.xaml.cs` 更新 `_transientStateController` wiring，composition root 仍负责连接 tool workflow、page interaction controller、status text、search surface 和 search workflow。
- 保持行为不变：ClearActiveTool 分支仍直接清理并返回；ClearTextSelection 分支仍清理选区并写入“选区已清理”状态文本；ClearSearch 分支仍用 try/finally 包裹 UI updating 标记、清空 search query，并异步触发空查询搜索。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 412 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 37. 2026-06-13 执行记录：Document Command Context/Providers/Actions 收敛

本阶段处理 `ReaderDocumentCommandWorkflowController` 的窗口、active tab、当前路径、旋转角度、保存/打印 controller provider 与打开文档动作混合注入问题，将文档级命令 workflow 的读取上下文、延迟 provider 和命令动作分组。

- 新增 `ReaderDocumentCommandContext` record，聚合 window、active tab、current file path 与 rotation degrees provider。
- 新增 `ReaderDocumentCommandProviders` record，聚合 save copy controller 与 print controller provider。
- 新增 `ReaderDocumentCommandActions` record，聚合 open document async 动作。
- `ReaderDocumentCommandWorkflowController` 构造器从多个零散 `Func` 参数收敛为 file picker service、window platform service、context、providers、actions。
- `MainWindow.xaml.cs` 更新 `_documentCommandWorkflowController` wiring，composition root 仍负责连接窗口实例、当前 tab/path/rotation、save/print controller 和 `OpenDocumentAsync`。
- 保持行为不变：Open 仍通过 file picker 获取 PDF 路径并逐个调用 open document；SaveAs 与 Print 仍读取 active tab、current path、rotation degrees 后委派给 save copy/print controller。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 412 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 38. 2026-06-13 执行记录：Keyboard Command Context/Surfaces/Providers 收敛

本阶段处理 `ReaderKeyboardCommandWorkflowController` 的 search/focus surface provider、transient/annotation workflow provider，以及 active tool/selected text 状态 provider 混合注入问题，将键盘命令 workflow 的上下文、surface 和延迟 provider 分组。

- 新增 `ReaderKeyboardCommandContext` record，聚合 active tool 与 selected text provider。
- 新增 `ReaderKeyboardCommandSurfaces` record，聚合 search surface controller 与 focus controller provider。
- 新增 `ReaderKeyboardCommandProviders` record，聚合 transient state controller 与 annotation workflow controller provider。
- `ReaderKeyboardCommandWorkflowController` 构造器从多个零散 `Func` 参数收敛为 context、surfaces、providers。
- `MainWindow.xaml.cs` 更新 `_keyboardCommandWorkflowController` wiring，composition root 仍负责连接 search/focus surface、transient/annotation workflow、active tool 与 selected text。
- 保持行为不变：FocusSearchBox 仍仅在 search enabled 时聚焦；ClearTransientState 仍用 active tool、selected text 和 search query 判断清理分支；UndoAnnotation 和 CopyText 仍在文本输入聚焦时返回，CopyText 仍按 selected text 是否为空选择复制当前页或选区文本。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 412 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 39. 2026-06-13 执行记录：Annotation Workflow Context/Actions 收敛

本阶段处理 `ReaderAnnotationWorkflowController` 的 active tab/tool provider、状态栏写入、文档状态保存和错误提示动作混合注入问题，将注解 workflow 的读取上下文与副作用动作分组，保留注解命令、剪贴板和对话框 controller 作为核心依赖。

- 新增 `ReaderAnnotationWorkflowContext` record，聚合 active tab 与 active tool provider。
- 新增 `ReaderAnnotationWorkflowActions` record，聚合 status tool text 写入、document state 保存和 error dialog 显示动作。
- `ReaderAnnotationWorkflowController` 构造器从多个零散 `Func`/`Action` 参数收敛为 annotation command controller、clipboard controller、dialog controller、context、actions。
- `MainWindow.xaml.cs` 更新 `_annotationWorkflowController` wiring，composition root 仍负责连接 active tab/tool、status text、document state workflow 和 reader dialog controller。
- 保持行为不变：添加注解仍委派给 annotation command controller；复制选区/当前页文本仍通过 clipboard controller 并写入状态文本；复制失败仍显示错误；undo/clear 仍作用于 active tab；`ApplyResult` 仍仅在 Changed 时写状态并保存文档状态。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 412 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 40. 2026-06-13 执行记录：Save Copy Context/Actions 收敛

本阶段处理 `ReaderSaveCopyController` 的窗口句柄 provider、文档状态保存、状态栏写入和错误提示动作混合注入问题，将另存为副本流程的读取上下文与副作用动作分组，保持导出流程本身不变。

- 新增 `ReaderSaveCopyContext` record，聚合 window handle provider。
- 新增 `ReaderSaveCopyActions` record，聚合 document state 保存、status text 写入和 error dialog 显示动作。
- `ReaderSaveCopyController` 构造器从多个零散 `Func`/`Action` 参数收敛为 file picker service、annotation export mapper、document export service、export status service、context、actions。
- `MainWindow.DocumentWorkflowFactories.cs` 更新 `CreateSaveCopyController` wiring，composition root 仍负责连接 window handle、document state workflow、status text 和 reader dialog controller。
- 保持行为不变：current file path 为空时仍直接返回；文件选择取消仍返回；导出仍先生成注解导出数据、保存副本、保存文档状态，再写入状态文本；异常仍显示“另存为失败”错误。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 412 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 41. 2026-06-13 执行记录：Print Context/Actions 收敛

本阶段处理 `ReaderPrintController` 的窗口句柄 provider、状态栏写入、shell print 调用和错误提示动作混合注入问题，将打印流程的读取上下文与副作用动作分组，保持打印路由和 fallback 行为不变。

- 新增 `ReaderPrintContext` record，聚合 window handle provider。
- 新增 `ReaderPrintActions` record，聚合 status text 写入、shell print 调用和 error dialog 显示动作。
- `ReaderPrintController` 构造器从多个零散 `Func`/`Action` 参数收敛为 print document controller、print routing service、print source service、annotation export mapper、print options、context、actions。
- `MainWindow.DocumentWorkflowFactories.cs` 更新 `CreateReaderPrintController` wiring，composition root 仍负责连接 window handle、status text、platform shell print 和 reader dialog controller。
- 保持行为不变：无当前路径、无 engine 或无 pages 时仍直接返回；in-app preview 仍 prepare/register/写状态/显示打印 UI；shell print 仍生成带注解的临时打印源并调用平台 shell print；异常时仍 clear print document、尝试 fallback shell print，fallback 失败时显示“打印失败”错误。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 412 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 42. 2026-06-13 执行记录：Shutdown Providers/Actions 收敛

本阶段处理 `ReaderShutdownController` 的 print/window frame provider、滚动位置捕获、取消后台工作和文档状态保存动作混合注入问题，将关闭流程的延迟 provider 与副作用动作分组。

- 新增 `ReaderShutdownProviders` record，聚合 print document controller 与 window frame surface controller provider。
- 新增 `ReaderShutdownActions` record，聚合 active tab scroll position 捕获、cancel all work 和 document state 保存动作。
- `ReaderShutdownController` 构造器从多个零散 `Func`/`Action` 参数收敛为 providers、actions、page render controller、print source service。
- `MainWindow.DocumentWorkflowFactories.cs` 更新 `CreateShutdownController` wiring，composition root 仍负责连接 tab activation workflow、work cancellation controller、print/window frame controller 与 document state workflow。
- 保持行为不变：关闭时仍先捕获 active tab scroll position 并取消所有工作，再清理 print document、停止窗口尺寸跟踪、解除 print manager，随后逐个保存并释放 tab，最后释放 page render controller 并删除临时打印文件。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 412 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 43. 2026-06-13 执行记录：Open Failure Context/Actions 收敛

本阶段处理 `ReaderOpenFailureController` 的 tab 状态判断、tab 激活、文档视图 reset 和打开失败错误提示动作混合注入问题，将打开失败处理的读取上下文与副作用动作分组。

- 新增 `ReaderOpenFailureContext` record，聚合 tab alive 与 active tab 判断。
- 新增 `ReaderOpenFailureActions` record，聚合 activate tab、reset document view 和 show open error async 动作。
- `ReaderOpenFailureController` 构造器从多个零散 `Func`/`Action` 参数收敛为 context、actions。
- `MainWindow.DocumentWorkflowFactories.cs` 更新 `CreateOpenFailureController` wiring，composition root 仍负责连接 tabs/session state、tab activation workflow、document reset controller 和 reader dialog controller。
- 保持行为不变：打开结果仍先 dispose；目标 tab 存活时仍必要时激活目标 tab 并 reset document view；最后仍显示“无法打开 PDF”错误。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 412 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 44. 2026-06-13 执行记录：Tab Command Actions 收敛

本阶段处理 `ReaderTabCommandWorkflowController` 的 activate tab 与 status text 写入动作分散注入问题，将新建空 tab 命令的副作用动作集中到 actions record。

- 新增 `ReaderTabCommandActions` record，聚合 activate tab 与 apply status text 动作。
- `ReaderTabCommandWorkflowController` 构造器从两个零散 `Action` 参数收敛为 status text service 与 actions。
- `MainWindow.xaml.cs` 更新 `_tabCommandWorkflowController` wiring，composition root 仍负责连接 tab activation workflow 与 status text。
- 保持行为不变：CreateEmptyTab 仍创建新的 `PdfDocumentTabViewModel` 并激活，随后写入“新建标签页”状态文本。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 412 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 45. 2026-06-13 执行记录：Print Document Context/Actions 收敛

本阶段处理 `PrintDocumentController` 的 tab alive 判断、状态文本写入和 UI 线程排队动作混合注入问题，将 WinUI 打印文档 controller 的读取上下文与副作用动作分组，保持打印事件生命周期不变。

- 新增 `PrintDocumentContext` record，聚合 tab alive 判断。
- 新增 `PrintDocumentActions` record，聚合 status text 写入和 UI 线程排队动作。
- `PrintDocumentController` 构造器从多个零散 `Func`/`Action` 参数收敛为 page element factory、print status service、context、actions。
- `MainWindow.DocumentWorkflowFactories.cs` 更新 `CreatePrintDocumentController` wiring，composition root 仍负责连接 tabs 集合、status text 和 DispatcherQueue。
- 保持行为不变：Prepare/EnsureRegistration/Clear/DetachPrintManager 的事件生命周期不变；打印完成仍在 UI 线程写入完成状态并清理；预览渲染和页面生成失败仍写入对应状态；页面元素创建仍传入 tab alive 判断。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 412 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 46. 2026-06-13 执行记录：Window Startup Context/Surfaces 收敛

本阶段处理 `ReaderWindowStartupController` 的 window provider 与 window frame surface provider 混合注入问题，将启动窗口上下文和 frame surface 获取职责分组。

- 新增 `ReaderWindowStartupContext` record，聚合 window provider。
- 新增 `ReaderWindowStartupSurfaces` record，聚合 window frame surface controller provider。
- `ReaderWindowStartupController` 构造器从两个零散 `Func` 参数收敛为 window platform service、context、surfaces。
- `MainWindow.xaml.cs` 更新 `_windowStartupController` wiring，composition root 仍负责连接当前窗口实例和 `_windowFrameSurfaceController`。
- 保持行为不变：启动时仍按存在则设置图标、调整到参考窗口大小、最后 attach window size tracking 的顺序执行。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 412 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 47. 2026-06-13 执行记录：Sidebar Navigation Context/Providers 收敛

本阶段处理 `ReaderSidebarNavigationWorkflowController` 的 active tab provider 与 page navigation controller provider 混合注入问题，将侧栏条目导航 workflow 的读取上下文和延迟 provider 分组。

- 新增 `ReaderSidebarNavigationContext` record，聚合 active tab provider。
- 新增 `ReaderSidebarNavigationProviders` record，聚合 page navigation controller provider。
- `ReaderSidebarNavigationWorkflowController` 构造器从两个零散 `Func` 参数收敛为 page navigation service、context、providers。
- `MainWindow.xaml.cs` 更新 `_sidebarNavigationWorkflowController` wiring，composition root 仍负责连接 `_activeTab` 与 `_pageNavigationController`。
- 保持行为不变：侧栏条目仍先由 `PageNavigationService.CreateItemNavigation` 解析；仅在 `ShouldNavigate` 为 true 时调用 `GoToPageAsync(activeTab, pageIndex, scroll: true)`，否则返回 completed task。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 412 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 48. 2026-06-13 执行记录：Thumbnail Workflow Context 收敛

本阶段处理 `ReaderThumbnailWorkflowController` 的 active tab provider 直接注入问题，将缩略图 workflow 的读取上下文显式建模，为后续 workflow 构造依赖保持一致形态。

- 新增 `ReaderThumbnailWorkflowContext` record，聚合 active tab provider。
- `ReaderThumbnailWorkflowController` 构造器从零散 `Func<PdfDocumentTabViewModel>` 参数收敛为 thumbnail render controller、active thumbnail controller、context。
- `MainWindow.xaml.cs` 更新 `_thumbnailWorkflowController` wiring，composition root 仍负责连接 `_activeTab`。
- 保持行为不变：StartRendering 仍对 active tab 启动缩略图渲染并传递 performance monitor；UpdateActiveThumbnail 仍对 active tab 更新当前缩略图状态。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 412 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 49. 2026-06-13 执行记录：Session State Context 收敛

本阶段处理 `ReaderSessionStateController` 的 active tab provider 直接注入问题，将会话状态判断所需的动态上下文显式建模，同时保留 tabs 集合作为会话集合依赖。

- 新增 `ReaderSessionStateContext` record，聚合 active tab provider。
- `ReaderSessionStateController` 构造器从零散 `Func<PdfDocumentTabViewModel>` 参数收敛为 tabs 集合与 context。
- `MainWindow.xaml.cs` 更新 `_sessionStateController` wiring，composition root 仍负责连接 `_activeTab`。
- 保持行为不变：active tab 判断仍使用 reference equality；tab alive、document session alive、search session alive 仍基于 tabs 集合、engine reference 和 search query 字符串精确匹配。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 412 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 50. 2026-06-13 执行记录：Tab Lifecycle Context/Actions 收敛

本阶段处理 `ReaderTabLifecycleController` 的 active tab provider、tab 激活、滚动位置捕获、取消后台工作、文档状态保存和命令状态刷新动作混合注入问题，将 tab 生命周期控制的读取上下文与副作用动作分组，同时保留 tabs 集合作为核心集合依赖。

- 新增 `ReaderTabLifecycleContext` record，聚合 active tab provider。
- 新增 `ReaderTabLifecycleActions` record，聚合 activate tab、capture active tab scroll position、cancel all work、save document state 和 update command state 动作。
- `ReaderTabLifecycleController` 构造器从多个零散 `Func`/`Action` 参数收敛为 tabs 集合、context、actions。
- `MainWindow.NavigationRenderWorkflowFactories.cs` 更新 `CreateTabLifecycleController` wiring，composition root 仍负责连接 active tab、tab activation workflow、work cancellation controller、document state workflow 和 chrome workflow。
- 保持行为不变：tab command 配置、激活前加入 tabs、active flag 应用、关闭 active tab 时捕获滚动位置并取消工作、保存并释放 tab、空集合补空 tab、关闭后激活相邻 tab 或刷新 command state，以及 adjacent tab 激活顺序均保持不变。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 412 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 51. 2026-06-13 执行记录：Tab Activation Workflow Context/Providers/Actions 收敛

本阶段处理 `ReaderTabActivationWorkflowController` 的 tab lifecycle/controller/work cancellation provider、active tab/theme/sidebar tab provider 与 active tab 写入动作混合注入问题，将 tab 激活 workflow 的读取上下文、延迟 provider 和副作用动作分组。

- 新增 `ReaderTabActivationWorkflowContext` record，聚合 active tab、dark theme 与 sidebar tab provider。
- 新增 `ReaderTabActivationWorkflowProviders` record，聚合 tab lifecycle controller、tab activation controller 与 work cancellation controller provider。
- 新增 `ReaderTabActivationWorkflowActions` record，聚合 active tab 写入动作。
- `ReaderTabActivationWorkflowController` 构造器从多个零散 `Func`/`Action` 参数收敛为 context、providers、actions、tab scroll position controller。
- `MainWindow.NavigationRenderWorkflowFactories.cs` 更新 `CreateTabActivationWorkflowController` wiring，composition root 仍负责连接 tab lifecycle、tab activation、work cancellation、active tab、theme 和 sidebar tab。
- 保持行为不变：激活 tab 仍先 prepare lifecycle，必要时捕获当前 tab 滚动位置，设置主题，取消工作，写入 active tab，应用 active flags，再执行 tab activation；捕获/恢复滚动位置仍作用于当前 active tab。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 412 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 52. 2026-06-13 执行记录：Tab Activation Actions 收敛

本阶段处理 `ReaderTabActivationController` 的 active tab collection 绑定、search query 应用、sidebar tab 设置、页面布局刷新、搜索高亮刷新、document UI 刷新、滚动位置恢复、页面渲染、缩略图渲染和 UI updating 标记动作的长参数列表，将 tab 激活应用阶段的副作用集中到 actions record。

- 新增 `ReaderTabActivationActions` record，聚合 tab 激活应用阶段的 10 个动作。
- `ReaderTabActivationController` 构造器从多个零散 `Action`/`Func` 参数收敛为单个 actions。
- `MainWindow.NavigationRenderWorkflowFactories.cs` 更新 `CreateTabActivationController` wiring，composition root 仍负责连接 tab collection binding、search/sidebar/page layout/search workflow/document UI/tab scroll/page render/thumbnail workflow 和 UI updating 状态。
- 保持行为不变：ApplyActivation 仍先绑定 active tab collections，再用 try/finally 同步 search query 和 UI updating 标记，随后设置 sidebar tab、刷新页面尺寸、刷新搜索高亮、刷新 document UI、恢复滚动位置、异步渲染当前页附近页面，并在缺失缩略图时启动缩略图渲染。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 412 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 53. 2026-06-13 执行记录：Page Layout Workflow Context 收敛

本阶段处理 `ReaderPageLayoutWorkflowController` 的 active tab 与 page index provider 直接注入问题，将页面布局 workflow 的动态读取上下文显式建模，保持页面尺寸与可见窗口更新逻辑不变。

- 新增 `ReaderPageLayoutWorkflowContext` record，聚合 active tab 与 page index provider。
- `ReaderPageLayoutWorkflowController` 构造器从两个零散 `Func` 参数收敛为 page collection controller、visible page window controller、context。
- `MainWindow.NavigationRenderWorkflowFactories.cs` 更新 `CreatePageLayoutWorkflowController` wiring，composition root 仍负责连接 `_activeTab` 与 `_pageIndex`。
- 保持行为不变：UpdateVisiblePageWindow 仍直接委派给 visible page window controller；UpdateActivePageDisplaySizes 仍先更新 active tab 页面显示尺寸，再以当前 page index 强制更新可见页窗口；UpdatePageDisplaySizes 仍委派给 page collection controller。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 412 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 54. 2026-06-13 执行记录：Page Scroll Context/Surfaces/Actions 收敛

本阶段处理 `ReaderPageScrollController` 的 pages/active tab provider、scroll surface provider、可见页窗口更新和滚动状态写入动作混合注入问题，将页面滚动 workflow 的读取上下文、surface 获取和副作用动作分组。

- 新增 `ReaderPageScrollContext` record，聚合 pages 集合与 active tab provider。
- 新增 `ReaderPageScrollSurfaces` record，聚合 scroll surface controller provider。
- 新增 `ReaderPageScrollActions` record，聚合 visible page window 更新和 is updating from scroll 写入动作。
- `ReaderPageScrollController` 构造器从多个零散 `Func`/`Action` 参数收敛为 context、surfaces、visible page window controller、actions。
- `MainWindow.NavigationRenderWorkflowFactories.cs` 更新 `CreatePageScrollController` wiring，composition root 仍负责连接 `_pages`、`_activeTab`、`_scrollSurfaceController`、page layout workflow 和 `_isUpdatingFromScroll`。
- 保持行为不变：ScrollToPage 仍先校验 page index，再强制更新可见页窗口、计算目标 offset、用 try/finally 标记滚动更新状态、调用 ChangeView，并写入 active tab vertical offset。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 412 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 55. 2026-06-13 执行记录：Tab Scroll Position Surfaces/Actions 收敛

本阶段处理 `ReaderTabScrollPositionController` 的 scroll surface provider、active tab 判定、Dispatcher enqueue、滚动状态写入、overlay scrollbar 刷新和跳页动作混合注入问题，将 tab 滚动位置捕获与恢复 workflow 的 surface 获取和副作用动作分组。

- 新增 `ReaderTabScrollPositionSurfaces` record，聚合 scroll surface controller provider。
- 新增 `ReaderTabScrollPositionActions` record，聚合 active tab 判定、UI 队列调度、is updating from scroll 写入、overlay scrollbar 刷新和 scroll-to-page 动作。
- `ReaderTabScrollPositionController` 构造器从多个零散 `Func`/`Action` 参数收敛为 surfaces、visible page window controller、actions。
- `MainWindow.NavigationRenderWorkflowFactories.cs` 更新 `CreateTabScrollPositionController` wiring，composition root 仍负责连接 `_scrollSurfaceController`、session state、DispatcherQueue、overlay scrollbar workflow、page scroll workflow 和 `_isUpdatingFromScroll`。
- 保持行为不变：Capture 仍保存当前 scroll offsets；RestoreActiveTab/RestoreLoadedDocument 仍通过 DispatcherQueue 延后执行并校验 active tab；恢复已保存 offset 时仍先更新可见页窗口再 ChangeView，未保存 offset 且 page index 大于 0 时仍委派 ScrollToPage。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 412 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 56. 2026-06-13 执行记录：Document Scroll Event Surfaces/Actions 收敛

本阶段处理 `DocumentScrollEventController` 的 scroll surface provider、overlay scrollbar 刷新、当前页写入、document UI 刷新、渲染取消、缩略图渲染启动和页面渲染动作混合注入问题，将文档滚动事件入口的 surface 获取和副作用动作分组。

- 新增 `DocumentScrollEventSurfaces` record，聚合 scroll surface controller provider。
- 新增 `DocumentScrollEventActions` record，聚合 overlay scrollbar 刷新、page index 写入、document UI 刷新、current render 取消、thumbnail rendering 启动和 render-pages-around async 动作。
- `DocumentScrollEventController` 构造器从多个零散 `Func`/`Action` 参数收敛为 surfaces、visible page window controller、actions。
- `MainWindow.NavigationRenderWorkflowFactories.cs` 更新 `CreateDocumentScrollEventController` wiring，composition root 仍负责连接 `_scrollSurfaceController`、overlay scrollbar workflow、document UI、work cancellation、thumbnail workflow、page render workflow 和 `_pageIndex`。
- 保持行为不变：HandleViewChangedAsync 仍先刷新 overlay scrollbar；非 programmatic scroll 时仍捕获 active tab scroll offsets；仍根据 scroll offset 估算 page index 并更新可见页窗口；中间滚动事件仍取消当前 render；滚动结束后仍按 pageChanged 启动缩略图渲染并渲染当前页附近页面。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 451 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 57. 2026-06-13 执行记录：Page Render Workflow Context/Actions 收敛

本阶段处理 `ReaderPageRenderWorkflowController` 的 active tab provider、render DPI provider、rendering state、command state 和错误提示动作混合注入问题，将页面渲染 workflow 的读取上下文和副作用动作分组。

- 新增 `ReaderPageRenderWorkflowContext` record，聚合 active tab 与 render DPI provider。
- 新增 `ReaderPageRenderWorkflowActions` record，聚合 rendering state 写入、command state 刷新和 show error async 动作。
- `ReaderPageRenderWorkflowController` 构造器从多个零散 `Func`/`Action` 参数收敛为 page render controller、context、actions。
- `MainWindow.NavigationRenderWorkflowFactories.cs` 更新 `CreatePageRenderWorkflowController` wiring，composition root 仍负责连接 `_activeTab`、window frame render DPI、chrome workflow 和 reader dialog controller。
- 保持行为不变：RenderPagesAroundAsync 仍把 active tab、render DPI、currentPageOnly/previewOnly/performanceMonitor 和 rendering/command/error callbacks 原样传递给 `PageRenderController.RenderPagesAroundAsync`。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 451 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 58. 2026-06-13 执行记录：Page Render Session/Viewport/Actions 收敛

本阶段处理 `PageRenderController` 的 document session alive 判断、memory pressure policy 应用、viewport top/height 和 page display heights provider 混合注入问题，将页面渲染核心 controller 的会话上下文、视口上下文和副作用动作分组。

- 新增 `PageRenderSessionContext` record，聚合 document session alive 判断。
- 新增 `PageRenderViewportContext` record，聚合 viewport top、viewport height 和 page display heights provider。
- 新增 `PageRenderActions` record，聚合 memory pressure policy 应用动作。
- `PageRenderController` 构造器从多个零散 `Func` 参数收敛为 render options、work planner、layout options、session context、viewport context、actions。
- `MainWindow.NavigationRenderWorkflowFactories.cs` 更新 `CreatePageRenderController` wiring，composition root 仍负责连接 session state、memory pressure controller、scroll surface controller 和 visible page window controller。
- 保持行为不变：渲染队列、viewport candidate 计算、preview/full/tile 渲染、bitmap cache 命中、session alive 防护、memory pressure 应用和 page top offset 计算逻辑均不变。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 451 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 59. 2026-06-13 执行记录：Page Navigation Actions 收敛

本阶段处理 `ReaderPageNavigationController` 的 page index 写入、document UI 刷新、页面滚动、页面渲染和文档状态保存动作分散注入问题，将页面导航 workflow 的副作用动作集中到 actions record。

- 新增 `ReaderPageNavigationActions` record，聚合 page index 写入、document UI 刷新、scroll-to-page、render-pages-around async 和 save document state 动作。
- `ReaderPageNavigationController` 构造器从多个零散 `Action`/`Func` 参数收敛为 page navigation service 与 actions。
- `MainWindow.NavigationRenderWorkflowFactories.cs` 更新 `CreatePageNavigationController` wiring，composition root 仍负责连接 `_pageIndex`、document UI、page scroll workflow、page render workflow 和 document state workflow。
- 保持行为不变：CommitPageNumberAsync 仍在无 engine 或无效输入时刷新 document UI；有效输入仍跳转到解析后的页码；GoToPageAsync 仍 clamp page index、更新 UI、按需滚动、渲染目标页附近页面并保存文档状态。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 451 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 60. 2026-06-13 执行记录：Work Cancellation Context/Actions 收敛

本阶段处理 `ReaderWorkCancellationController` 的 document background cancellation token source 读取与写入委托分散注入问题，将后台工作取消 workflow 的动态上下文和写入动作分组。

- 新增 `ReaderWorkCancellationContext` record，聚合 document background cancellation token source provider。
- 新增 `ReaderWorkCancellationActions` record，聚合 document background cancellation token source 写入动作。
- `ReaderWorkCancellationController` 构造器从零散 `Func`/`Action` 参数收敛为 page render controller、thumbnail render controller、search session controller、context、actions。
- `MainWindow.NavigationRenderWorkflowFactories.cs` 更新 `CreateWorkCancellationController` wiring，composition root 仍负责连接 `_documentBackgroundCancellation` 的读取与写入。
- 保持行为不变：CancelAll 仍按 current render、thumbnail、document background work、search session 的顺序取消；CreateDocumentBackgroundToken 仍先取消旧后台工作，再创建并保存新的 `CancellationTokenSource`；CancelDocumentBackgroundWork 仍 cancel/dispose 旧 CTS 并清空字段。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 451 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 61. 2026-06-13 执行记录：Document State Restore Context/Actions 收敛

本阶段处理 `DocumentStateRestoreController` 的 active tab/tab alive 判断、bookmark item 准备、页面显示尺寸刷新、memory pressure policy 应用和 document UI 刷新动作混合注入问题，将文档状态恢复 workflow 的读取上下文和副作用动作分组。

- 新增 `DocumentStateRestoreContext` record，聚合 active tab 与 tab alive 判断。
- 新增 `DocumentStateRestoreActions` record，聚合 bookmark item 准备、page display sizes 更新、memory pressure policy 应用和 document UI 刷新动作。
- `DocumentStateRestoreController` 构造器从多个零散 `Action`/`Func` 参数收敛为 zoom/options/planner/store/status service、context、actions。
- `MainWindow.DocumentWorkflowFactories.cs` 更新 `CreateDocumentStateRestoreController` wiring，composition root 仍负责连接 sidebar content、page layout workflow、session state、memory pressure controller 和 document UI。
- 保持行为不变：persisted state 与 metadata 仍先 normalize snapshot，再应用 zoom/rotation/page/offset/bookmarks 并刷新 page display sizes；annotation restore 仍校验 tab alive、按 restore plan 处理页面、在 active page/active tab 时刷新 UI，并按 memory pressure 策略中断或延迟低优先级工作。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 451 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 62. 2026-06-13 执行记录：Document State Save Workflow Context/Actions 收敛

本阶段处理 `DocumentStateSaveController` 与 `ReaderDocumentStateWorkflowController` 的 active tab provider 和 status text 写入动作分散注入问题，将文档状态保存/加载 workflow 的读取上下文和副作用动作分组。

- 新增 `DocumentStateSaveContext` record，聚合 active tab 判断。
- 新增 `DocumentStateSaveActions` record，聚合 status text 写入动作。
- 新增 `ReaderDocumentStateWorkflowContext` record，聚合 active tab provider。
- 新增 `ReaderDocumentStateWorkflowActions` record，聚合 status tool text 写入动作。
- `DocumentStateSaveController` 构造器从零散 `Func`/`Action` 参数收敛为 document state store、status text service、context、actions。
- `ReaderDocumentStateWorkflowController` 构造器从零散 `Func`/`Action` 参数收敛为 restore controller、save controller、context、actions。
- `MainWindow.DocumentWorkflowFactories.cs` 更新 `CreateDocumentStateSaveController` 与 `CreateDocumentStateWorkflowController` wiring，composition root 仍负责连接 session state、active tab 和 `StatusToolText`。
- 保持行为不变：Save 仍在路径为空或空 tab 时返回 false；保存成功/失败时仍仅在 showStatus 且目标 tab 为 active tab 时写入状态；LoadPersistedState/LoadMetadata/LoadAnnotations 仍把同一个 status 写入动作传递给 restore controller。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 451 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 63. 2026-06-13 执行记录：Sidebar Content Context/Actions 收敛

本阶段处理 `ReaderSidebarContentController` 的 active tab、active/session alive、dark theme provider，以及 sidebar tab、status text、bookmark selection、sidebar chrome、command state 和文档状态保存动作混合注入问题，将侧栏内容 workflow 的读取上下文和副作用动作分组。

- 新增 `ReaderSidebarContentContext` record，聚合 active tab provider、active tab 判断、document session alive 判断和 dark theme provider。
- 新增 `ReaderSidebarContentActions` record，聚合 sidebar tab 写入、status tool text 写入、bookmark selection 清理/选中、sidebar chrome 刷新、command state 刷新和 document state 保存动作。
- `ReaderSidebarContentController` 构造器从多个零散 `Func`/`Action` 参数收敛为 bookmark/outline/status service、context、actions。
- `MainWindow.DocumentWorkflowFactories.cs` 更新 `CreateSidebarContentController` wiring，composition root 仍负责连接 active tab、session state、theme、sidebar chrome/surface、command workflow 和 document state workflow。
- 保持行为不变：BuildOutlineItemsAsync 仍在 session alive 校验前后保护大纲加载，并为条目应用当前主题；active tab 时仍刷新 sidebar chrome；PrepareBookmarkItem 仍设置主题并延迟绑定删除命令；添加/删除/清空书签仍保持原状态文本、sidebar tab、selection、command state 和保存状态顺序。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 451 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke；复查后无 `testhost`/`WinPDFium` 残留进程。

## 64. 2026-06-13 执行记录：Document Background Work Request/Actions 收敛

本阶段处理 `DocumentBackgroundWorkController.Start` 的 tab、engine、file path、open monitor、linearized 标记、cancellation token 和多个后台步骤回调长参数列表问题，将打开文档后的后台工作上下文与执行动作分组。

- 新增 `DocumentBackgroundWorkRequest` record，聚合 tab、engine、file path、open monitor、linearized 标记和 cancellation token。
- 新增 `DocumentBackgroundWorkActions` record，聚合 first page enhance render、page sizes background load、outline build、annotation load 和 thumbnail rendering 启动动作。
- `DocumentBackgroundWorkController.Start` 从 11 个参数收敛为 request/actions 两个参数，fire-and-forget 语义保持不变。
- `ReaderOpenDocumentWorkflowController.StartDocumentBackgroundWork` 更新 request/actions wiring，仍由打开文档 workflow 负责连接 page render、page size controller、sidebar content、document state workflow 和 thumbnail workflow。
- 保持行为不变：后台任务仍先执行 first_page_enhance，若 token 已取消则返回；随后并行启动 page_size_background、outline_background、annotation_background；继续启动缩略图渲染，并延后写入 open performance log；RunStepAsync 仍吞掉取消、ObjectDisposed 和普通异常并写 Debug 输出。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 451 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 65. 2026-06-13 执行记录：Open Document Page Preparation Request/Actions 收敛

本阶段处理 `OpenDocumentPagePreparationController.PrepareAsync` 的 target tab、engine、file path、open monitor、background token 与页面占位、状态 metadata 加载、当前页尺寸确保回调混合参数问题，将打开文档页面准备流程的上下文和动作分组。

- 新增 `OpenDocumentPagePreparationRequest` record，聚合 target tab、engine、file path、open monitor 和 background token。
- 新增 `OpenDocumentPagePreparationActions` record，聚合 create page placeholders、load document state metadata async 和 ensure page size async 动作。
- `OpenDocumentPagePreparationController.PrepareAsync` 从 8 个参数收敛为 request/actions 两个参数。
- `ReaderOpenDocumentWorkflowController.PrepareOpenedDocumentPagesAsync` 更新 request/actions wiring，仍由打开文档 workflow 负责连接 placeholder 创建、document state workflow 和 page size controller。
- 保持行为不变：PageCount 小于等于 0 时仍直接返回；仍先测量 first_page_size 并读取第一页尺寸，再测量 create_page_placeholders 创建页面占位，随后测量 restore_state_metadata 加载 metadata；当恢复后的 PageIndex 非 0 时仍测量 current_page_size 并确保当前页尺寸。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 451 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 66. 2026-06-13 执行记录：Open Document First Page Request/Actions 收敛

本阶段处理 `OpenDocumentFirstPageController.ShowAsync` 的 target tab、file path、open monitor、background token、first page preview render 和 first page UI activation 回调混合参数问题，将打开文档首屏展示流程的上下文和动作分组。

- 新增 `OpenDocumentFirstPageRequest` record，聚合 target tab、file path、open monitor 和 background token。
- 新增 `OpenDocumentFirstPageActions` record，聚合 render first page preview async 与 complete first page UI activation 动作。
- `OpenDocumentFirstPageController.ShowAsync` 从 6 个参数收敛为 request/actions 两个参数。
- `ReaderOpenDocumentWorkflowController.ShowFirstPageForOpenAsync` 更新 request/actions wiring，仍由打开文档 workflow 负责连接 page render workflow、当前 page index 和首屏 UI 激活动作。
- 保持行为不变：首屏展示仍先测量 first_page_thumbnail_cache 并尝试显示缓存缩略图；缓存未命中时仍测量 render_first_page 并渲染第一页 preview；随后仍标记 time_to_first_page/time_to_interactive，并执行 thumbnail item source 确保和 deferred chrome update。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 451 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 67. 2026-06-13 执行记录：First Page Thumbnail Context 收敛

本阶段处理 `FirstPageThumbnailController` 的 active tab alive 判断委托直接注入问题，将首屏缩略图缓存命中的 tab 存活上下文显式建模。

- 新增 `FirstPageThumbnailContext` record，聚合 active tab alive 判断。
- `FirstPageThumbnailController` 构造器从零散 `Func<PdfDocumentTabViewModel, bool>` 参数收敛为 thumbnail service 与 context。
- `MainWindow.ThumbnailWorkflowFactories.cs` 更新 `CreateFirstPageThumbnailController` wiring，composition root 仍负责连接 `_tabs.Contains(tab)` 与 `ReferenceEquals(_activeTab, tab)` 判断。
- 保持行为不变：TryShowCachedCurrentPageAsync 仍只在 rotation 为 0、page index 合法、缓存缩略图存在、目标 tab 仍为 active 且页面仍有效时显示缓存缩略图；缓存 miss/hit performance counter、页面 Thumbnail 和“正在增强...”状态文本逻辑均不变。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 451 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 68. 2026-06-13 执行记录：Thumbnail Render Context/Actions 收敛

本阶段处理 `ThumbnailRenderController` 的 document session alive 判断和 memory pressure policy 应用回调混合注入问题，将缩略图渲染 workflow 的读取上下文和副作用动作分组。

- 新增 `ThumbnailRenderContext` record，聚合 document session alive 判断。
- 新增 `ThumbnailRenderActions` record，聚合 memory pressure policy 应用动作。
- `ThumbnailRenderController` 构造器从两个零散 `Func` 参数收敛为 thumbnail render context 和 actions。
- `MainWindow.ThumbnailWorkflowFactories.cs` 更新 `CreateThumbnailRenderController` wiring，composition root 仍负责连接 session state 与 memory pressure controller。
- 保持行为不变：Start 仍在 tab engine 缺失时返回并取消旧缩略图工作；RenderThumbnailsAsync 仍先校验 document session alive，按 thumbnail plan 遍历页面，渲染前后应用 memory pressure，优先使用页面已有缩略图和磁盘缓存，必要时渲染并保存缩略图，并按 delay policy 降速。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 451 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 69. 2026-06-13 执行记录：Search Session Context/Actions 收敛

本阶段处理 `SearchSessionController` 的 active tab 判断、search session alive 判断、搜索状态刷新、高亮 overlay 刷新、搜索状态文本写入、命中导航和错误提示动作混合注入问题，将搜索会话 workflow 的读取上下文和副作用动作分组。

- 新增 `SearchSessionContext` record，聚合 active tab 与 search session alive 判断。
- 新增 `SearchSessionActions` record，聚合 search status 刷新、highlight overlay 刷新、search status text 写入、navigate-to-hit async 和 show error async 动作。
- `SearchSessionController` 构造器从多个零散 `Func`/`Action` 参数收敛为 search services/options/planner、context、actions。
- `MainWindow.SearchWorkflowFactories.cs` 更新 `CreateSearchSessionController` wiring，composition root 仍负责连接 session state、search workflow、SearchStatusText 和 reader dialog controller。
- 保持行为不变：RunAsync 仍先创建 start state、清理旧结果和高亮、取消旧搜索；仅在 should search 且 engine 存在时启动搜索；每批结果仍校验 search session alive，写入 SearchHits/SearchResults，active tab 时刷新高亮和状态，并首次命中时导航到第一个 hit；取消、ObjectDisposed 和异常处理语义不变。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 451 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 70. 2026-06-13 执行记录：Search Navigation Actions 收敛

本阶段处理 `ReaderSearchNavigationController` 的搜索状态刷新和跳转页面动作分散注入问题，将搜索命中导航 workflow 的副作用动作集中到 actions record。

- 新增 `ReaderSearchNavigationActions` record，聚合 update search status 和 go-to-page async 动作。
- `ReaderSearchNavigationController` 构造器从两个零散 `Action`/`Func` 参数收敛为 search UI state service、search highlight overlay service、actions。
- `MainWindow.SearchWorkflowFactories.cs` 更新 `CreateSearchNavigationController` wiring，composition root 仍负责连接 search workflow status update 和 page navigation controller。
- 保持行为不变：NavigateRelativeHitAsync 仍在无命中时返回，并通过 SearchUiStateService 计算相对命中；NavigateToHitAsync 仍校验 hit index、写入 ActiveSearchIndex、刷新状态与高亮，并跳转到命中页；ClearHighlights/UpdateHighlights 仍直接委派 SearchHighlightOverlayService。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 451 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 71. 2026-06-13 执行记录：Search Command Context/Surfaces/Actions 收敛

本阶段处理 `ReaderSearchCommandController` 的 active tab provider、search surface provider 和 is updating UI 写入动作混合注入问题，将搜索命令 workflow 的读取上下文、surface 获取和副作用动作分组。

- 新增 `ReaderSearchCommandContext` record，聚合 active tab provider。
- 新增 `ReaderSearchCommandSurfaces` record，聚合 search surface controller provider。
- 新增 `ReaderSearchCommandActions` record，聚合 is updating UI 写入动作。
- `ReaderSearchCommandController` 构造器从多个零散 `Func`/`Action` 参数收敛为 search session controller、search navigation controller、context、surfaces、actions。
- `MainWindow.SearchWorkflowFactories.cs` 更新 `CreateSearchCommandController` wiring，composition root 仍负责连接 `_activeTab`、`_searchSurfaceController` 和 `_isUpdatingUi`。
- 保持行为不变：ClearSearchAsync 仍用 try/finally 设置 UI updating 状态并清空搜索框，随后运行空查询；RunSearch/NavigateRelativeHit/NavigateToHit/ClearHighlights/UpdateHighlights 仍对当前 active tab 委派给 search session 或 search navigation controller。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 451 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 72. 2026-06-13 执行记录：Search Workflow Context/Surfaces 收敛

本阶段处理 `ReaderSearchWorkflowController` 的 active tab provider 与 search surface provider 直接注入问题，将搜索 workflow 状态刷新所需读取上下文和 UI surface 获取职责分组。

- 新增 `ReaderSearchWorkflowContext` record，聚合 active tab provider。
- 新增 `ReaderSearchWorkflowSurfaces` record，聚合 search surface controller provider。
- `ReaderSearchWorkflowController` 构造器从两个零散 `Func` 参数收敛为 search command controller、search UI state service、search UI options、context、surfaces。
- `MainWindow.SearchWorkflowFactories.cs` 更新 `CreateSearchWorkflowController` wiring，composition root 仍负责连接 `_activeTab` 与 `_searchSurfaceController`。
- 保持行为不变：ClearSearch/RunSearch/NavigateRelativeHit/NavigateToHit/ClearHighlights/UpdateHighlights 仍原样委派 search command controller；UpdateStatus 仍基于 search box query 状态、active tab search hits、active index 和 result display limit 创建 SearchUiState，并应用到 search surface。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 451 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 73. 2026-06-13 执行记录：Page Surface Event Context/Actions 收敛

本阶段处理 `ReaderPageSurfaceEventController` 的 active tab/tool provider、状态文本写入、文档状态保存、评论批注添加和文本选择完成动作混合注入问题，将页面 surface 事件入口的读取上下文和副作用动作分组。

- 新增 `ReaderPageSurfaceEventContext` record，聚合 active tab 与 active tool provider。
- 新增 `ReaderPageSurfaceEventActions` record，聚合 status tool text 写入、document state 保存、add comment annotation async 和 complete text selection async 动作。
- `ReaderPageSurfaceEventController` 构造器从多个零散 `Func`/`Action` 参数收敛为 page interaction controller、status text service、context、actions。
- `ReaderPageSurfaceFactory.cs` 更新 page surface events wiring，factory 仍负责把 MainWindow 传入的 active context、状态保存、批注 workflow、文本选择完成和状态文本动作连接到事件 controller。
- 保持行为不变：tap 仍按 active tool 判断并添加评论批注；pointer pressed 仍清理文本选择并在开始文本选择时写入状态；pointer moved/released/canceled/capture lost 仍委派 page interaction controller；文本选择完成、批注 gesture 完成状态文本与文档状态保存顺序保持不变。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 451 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 74. 2026-06-13 执行记录：Text Selection Completion Actions 收敛

本阶段处理 `TextSelectionCompletionController` 的状态文本写入、命令状态刷新和错误提示动作分散注入问题，将文本选择完成流程的副作用动作集中到 actions record。

- 新增 `TextSelectionCompletionActions` record，聚合 status text 写入、command state 刷新和 show error async 动作。
- `TextSelectionCompletionController` 构造器从三个零散 `Action`/`Func` 参数收敛为 page interaction controller、text selection overlay service、status text service、actions。
- `ReaderPageSurfaceFactory.cs` 更新 text selection completion wiring，factory 仍负责把 MainWindow 传入的状态文本、命令状态刷新和错误提示动作连接到 controller。
- 保持行为不变：CompleteAsync 仍在 engine 为空时返回；无需查询文本时仍清理 selection overlay 并写入“未选择文本”状态；查询成功但无法应用结果时仍写入无文本状态；成功选择文本时仍写入已选文本状态并刷新命令状态；异常时仍清理文本选择并显示错误。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 451 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke；复查后无 `testhost`/`WinPDFium` 残留进程。

## 75. 2026-06-13 执行记录：Page Surface Factory Context/Actions 收敛

本阶段处理 `ReaderPageSurfaceFactory.Create` 的 active tab/tool provider、状态文本、文档状态保存、评论批注、文本选择完成、命令状态刷新和错误提示动作长参数列表问题，将页面 surface 组合工厂的读取上下文和副作用动作分组。

- 新增 `ReaderPageSurfaceFactoryContext` record，聚合 active tab 与 active tool provider。
- 新增 `ReaderPageSurfaceFactoryActions` record，聚合 status tool text 写入、document state 保存、add comment annotation async、complete text selection async、command state 刷新和 show error async 动作。
- `ReaderPageSurfaceFactory.Create` 从多个零散 `Func`/`Action` 参数收敛为 document canvas、gesture/services 和 factory context/actions。
- `MainWindow.PageSurfaceInitialization.cs` 更新 `InitializePageSurfaceController` wiring，composition root 仍负责连接 `_activeTab`、`_activeTool`、状态文本、document state workflow、annotation workflow、text selection completion、chrome workflow 和 dialog controller。
- 保持行为不变：factory 仍创建 page surface、page interaction、page surface events、surface handler 和 text selection completion；事件 controller 与文本选择 completion 获得的实际 delegate 不变，只是通过 factory context/actions 分组传递。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 451 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 76. 2026-06-13 执行记录：Document Canvas Handler Context/Actions 收敛

本阶段处理 `ReaderDocumentCanvasHandlerController` 的 active tab、page index、is updating from scroll provider 和 overlay scrollbar refresh plan 应用动作混合注入问题，将文档画布事件 handler 的读取上下文和副作用动作分组。

- 新增 `ReaderDocumentCanvasHandlerContext` record，聚合 active tab、page index 和 is updating from scroll provider。
- 新增 `ReaderDocumentCanvasHandlerActions` record，聚合 overlay scrollbar refresh plan 应用动作。
- `ReaderDocumentCanvasHandlerController` 构造器从多个零散 `Func`/`Action` 参数收敛为 document canvas、document scroll event controller、context、actions。
- `MainWindow.PageSurfaceInitialization.cs` 更新 `InitializeDocumentSurfaceController` wiring，composition root 仍负责连接 `_activeTab`、`_pageIndex`、`_isUpdatingFromScroll` 和 overlay scrollbar workflow。
- 保持行为不变：Register 仍注册 scroll viewer view changed、scroll viewer size changed 和 page items control size changed；ViewChanged 仍把 active tab、page index、updating-from-scroll 状态和 IsIntermediate 传给 document scroll event controller；SizeChanged 仍创建 SizeChanged refresh plan 并交给 overlay scrollbar workflow。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore`、`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 451 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 77. 2026-06-13 执行记录：阶段 6 缩略图磁盘缓存清理策略

本阶段补齐阶段 6 计划中尚未实现的缩略图磁盘缓存清理策略。原 `PdfThumbnailDiskCache` 只写入 PNG 而从不清理，缺少版本目录清理、缓存大小上限、最近使用淘汰和孤儿缓存处理，长期运行会无界增长。

- 新增 `WinPDFium.Application/ThumbnailCacheCleanupPlanner.cs`，提供纯决策逻辑：`PlanEviction` 在缓存总大小超过预算时按最近使用时间（LRU）淘汰最旧条目直到落入预算，`PlanStaleVersionDirectories` 识别非当前版本目录；新增 `ThumbnailCacheEntry` 与 `ThumbnailCacheCleanupOptions`（默认 64 MB 预算）。planner 不做任何 I/O，完全可单元测试。
- `PdfThumbnailDiskCache` 在保存缩略图后通过 `EnsureCleanupScheduled` 每进程触发一次后台 best-effort 清理：删除过期版本目录，枚举当前版本目录文件构建条目，按 planner 计划淘汰超预算的最旧文件；所有 I/O 失败均吞掉，绝不影响渲染。最近使用时间取 last-write 与 last-access 的较新值，规避 Windows 关闭 atime 跟踪的情形；LRU + 大小上限同时覆盖源文件变更/删除后的孤儿缓存（缓存键含 size+mtime 指纹，变更后旧文件成为最旧条目被淘汰）。`GetCachePath` 复用新增 `GetCacheRoot`，版本目录布局保持不变。
- 新增 `WinPDFium.Tests/ThumbnailCacheCleanupPlannerTests.cs`，覆盖预算内不淘汰、恰好等于预算不淘汰、超预算按 LRU 淘汰、淘汰至预算内、同时间 ordinal 兜底、负 size 视为 0、空/null 输入、全部超大可清空、版本目录筛选当前/非当前、忽略空目录名、默认预算值等 12 个用例。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore` 与 `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -NoRestore`；完整验证包含 427 个单元测试（含新增 12 个）、892 页 export smoke、远程 HEAD=1/range GET=14。

## 78. 2026-06-13 执行记录：阶段 9 文档状态损坏隔离

本阶段补齐阶段 9 计划中“full state 损坏时备份为 `.corrupt`”的损坏处理。原 `PdfDocumentStateStore.LoadAsync` 在 JSON 损坏时直接抛出，`LoadMetadataAsync` 读取全量状态文件的 `JsonDocument.Parse` 回退路径完全未保护，损坏的状态文件会反复抛错。

- `LoadAsync` 与 `LoadMetadataAsync` 的全量状态解析改为捕获 `JsonException`，损坏时通过新增 `BackupCorruptStateFile` 以 `File.Move(..., overwrite: true)` 将状态文件移到 `{state}.corrupt` 隔离并返回 null，使文档以默认状态打开且坏文件不再被反复解析；隔离动作 best-effort，绝不阻塞打开。metadata sidecar 损坏仍按计划忽略（`TryLoadMetadataSidecarAsync` 返回 null）。
- 新增 `CorruptStateFileSuffix` 常量集中 `.corrupt` 后缀定义。
- 新增 3 个单元测试：损坏 full-state 在 `LoadAsync` 与 `LoadMetadataAsync` 下均隔离为 `.corrupt`、原文件移除并返回 null，以及有效状态加载不会产生 `.corrupt` 备份。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore` 与 `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -NoRestore`；完整验证包含 427 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14。

## 79. 2026-06-13 执行记录：阶段 13 文档打开错误清晰文案

本阶段补齐阶段 13 计划中的 “PDFium load error mapping / corrupted PDF handling / password PDF / file access / clear error message”。原打开失败路径直接把异常 `Message` 弹给用户，例如 `PDFium failed to load document from file. Error=4 (password required or incorrect password).`，是技术性英文串而非清晰用户文案。

- 新增 `WinPDFium.Pdfium/Pdf/PdfDocumentLoadException.cs`：`PdfLoadError` 枚举（Unknown/FileAccess/Format/Password/Security/Page）+ `PdfDocumentLoadException`，并提供 `Classify(uint)` 与 `FromNativeError(uint, context)`。该异常**继承 `InvalidOperationException`**，从而保留 `PdfiumDocument.LoadAsync` 中 `catch (InvalidOperationException) when File.Exists` 的文件→内存加载回退路径不变。
- `PdfiumDocument` 的三个加载失败点（文件、内存、远程 range）改为 `throw PdfDocumentLoadException.FromNativeError(...)`，删除重复的私有 `GetErrorText`，错误码→文本映射统一收敛到异常类。
- 新增 `WinPDFium.Application/PdfOpenErrorMessageMapper.cs`：纯函数 `ToUserMessage(Exception)`，将 `PdfDocumentLoadException`（按类别）、`FileNotFoundException`、`DirectoryNotFoundException`、`UnauthorizedAccessException`、`IOException` 和兜底异常映射为清晰中文文案，绝不泄露原始技术串。
- `ReaderOpenFailureController` 改为通过 `PdfOpenErrorMessageMapper.ToUserMessage(exception)` 生成对话框文案，不再直接显示 `exception.Message`。
- 新增 `WinPDFium.Tests/PdfOpenErrorMessageMapperTests.cs`：覆盖 8 个原生码分类、`FromNativeError` 字段填充、异常确为 `InvalidOperationException`（保护回退）、6 个类别文案映射、文件未找到/权限/占用/兜底文案，并断言用户文案不泄露技术细节，共 20 个新增用例。
- 验证：已执行并通过 `dotnet build WinPDFium\WinPDFium\WinPDFium.csproj -p:Platform=x64 --no-restore` 与 `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -NoRestore`；完整验证包含 447 个单元测试（含新增 20 个）、892 页 export smoke、远程 HEAD=1/range GET=14。smoke 仍正常加载有效文档，确认 Pdfium 异常类型变更未破坏加载路径。

## 80. 2026-06-13 执行记录：阶段 13 另存为错误清晰文案

本阶段补齐阶段 13 计划中的 “save target locked” 与另存为错误文案。原 `ReaderSaveCopyController` 在另存为失败时直接弹出 `ex.Message`，目标文件被占用或无写入权限时用户看到的是原始技术串。

- 新增 `WinPDFium.Application/PdfSaveErrorMessageMapper.cs`：纯函数 `ToUserMessage(Exception)`，将 `IOException`（目标文件被占用/共享冲突）、`UnauthorizedAccessException`（无写入权限）、`DirectoryNotFoundException`（目标位置不存在）和兜底异常映射为清晰中文文案，绝不泄露原始技术串。
- `ReaderSaveCopyController` 的 catch 改为 `ShowErrorAsync("另存为失败", PdfSaveErrorMessageMapper.ToUserMessage(ex))`。
- 新增 `WinPDFium.Tests/PdfSaveErrorMessageMapperTests.cs`：覆盖占用、权限、目标位置不存在和兜底文案，并断言不泄露技术细节，共 4 个新增用例。
- 验证：已执行并通过 `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -NoRestore`；完整验证包含 451 个单元测试（含新增 4 个）、892 页 export smoke、远程 HEAD=1/range GET=14。

## 81. 2026-06-13 阶段验收复核：阶段 0–13 逐项确认（代码证据 + 验证 checkpoint）

本节对计划第 5 章的 13 个阶段（0–13）逐一对照各自“验收标准”，给出当前代码中的落地证据，作为分阶段完成的显式验收 checkpoint。本次复核共享同一组验证基线（命令与结果见末尾“本次验收验证结果”），代码自上一次验证后未变更，故所有阶段以同一组绿色验证作为 checkpoint。

### 阶段 0：安全网 — 通过
- ExportSmoke 默认路径已修复：`FindDefaultSmokePdf` 从 `AppContext.BaseDirectory` 逐级上溯查找 `TestData/dummy.pdf`，不传参也可定位仓库根测试数据（`WinPDFium.ExportSmoke/Program.cs:124`）。
- 解决方案已包含 ExportSmoke、RemoteRangeSmoke、Tests、Core、Pdfium、Application 全部项目（`WinPDFium.slnx`）。
- `WinPDFium.Tests` 存在并提供 planner/cache key/state store/memory policy 等基础测试。

### 阶段 1：Core — 通过
- `WinPDFium.Core` 对 `Microsoft.UI.*` 引用数为 **0**。
- 纯数据模型与 planner 在 Core：`PdfModels.cs`（含 `PdfPixelBuffer`）、`PdfPageBitmapCacheKey.cs`、`PdfPageWorkPlanner.cs`。
- Tests 直接引用 Core 并测试 planner、cache key、状态模型。

### 阶段 2：Pdfium — 通过
- `WinPDFium.Pdfium` 对 `Microsoft.UI.*` 引用数为 **0**。
- `ExportSmoke` 仅引用 `WinPDFium.Core` 与 `WinPDFium.Pdfium`，**不引用** WinUI App。
- `PdfRenderResult`/`PdfTileRenderResult` 返回 `PdfPixelBuffer Pixels`（`WinPDFium.Pdfium/Pdf/IPdfEngine.cs:61`），bitmap 由 WinUI 层 `PdfBitmapFactory` 创建。
- smoke 仍能打开本地 PDF、抽取文本、搜索、文本选择、导出批注并重新打开（见末尾 export smoke 输出）。

### 阶段 3：DocumentSession — 通过
- `WinPDFium.Application/DocumentSession.cs` 承载文档会话状态，`DocumentSessionTests` 覆盖；engine 生命周期由会话/打开服务管理，`MainWindow` 不再直接持有 `PdfiumEngine` 生命周期编排。

### 阶段 4：DocumentOpenService — 通过
- `WinPDFium.Application/DocumentOpenService.cs` + `DocumentOpenResult`（含 `IsLinearized`）承接 detect linearized、load、首页尺寸与会话创建。
- `MainWindow.OpenDocumentAsync` 已收敛为 3 行委托 `_openDocumentWorkflowController.OpenAsync`（`MainWindow.xaml.cs:233`）。

### 阶段 5：RenderCoordinator — 通过
- `WinPDFium.Application/RenderCoordinator.cs` 管理 run-latest/取消；`PageRenderController` 仅做 WinUI 绑定编排，几何/阈值/视口决策全部委托已测试的 `PdfRenderGeometryPlanner`、`PdfViewportPlanner`、`PageScrollGeometryPlanner`、`PdfPageWorkPlanner`。
- `MainWindow` 不再包含具体 PDF 渲染算法。

### 阶段 6：缩略图与磁盘缓存 — 通过
- `ThumbnailService` + `PdfThumbnailDiskCache`（URI/BitmapImage 加载，PNG 落盘）；本轮新增 `ThumbnailCacheCleanupPlanner` 补齐版本目录清理、缓存大小上限、LRU 淘汰与孤儿缓存处理（详见执行记录 77）。

### 阶段 7：搜索与文本层 — 通过
- `WinPDFium.Application/SearchService.cs`、`SearchUiStateService`/`SearchUiOptions`、`SearchHighlightGeometryPlanner` 与 `ReaderSearchNavigationController`、`TextSelectionOverlayService` 承接搜索、命中导航、PDF↔显示坐标转换与高亮，单元测试覆盖。

### 阶段 8：批注模型与导出 — 通过
- 批注核心数据（`PersistedAnnotation`/`PdfExportPageAnnotations`）与 UI 显示模型分离；`AnnotationExportService`（Application）包装 `PdfAnnotationExporter`（Pdfium），`AnnotationExportMapper`/`AnnotationService`（UI）负责坐标与 view model 映射；`AnnotationLayoutPlanner`、`AnnotationRestorePlanner`、`PdfAnnotationGeometryMapper` 有单元测试。

### 阶段 9：状态持久化 — 通过
- `IDocumentStateStore` + `PdfDocumentStateStore`（sidecar metadata + full state，含本地/远程 URL key 策略）；本轮新增损坏隔离：full state 解析损坏移至 `.corrupt` 并以默认状态打开，metadata 损坏忽略（详见执行记录 78）。

### 阶段 10：打印与导出 — 通过
- 平台层 `FilePickerService`、`DialogService`、`ClipboardService`、`WindowPlatformService`；业务层 `DocumentExportService`、`DocumentExportStatusService` 与 `ReaderPrintController`/`PrintDocumentController`/`PrintRoutingService`。打印走 WinUI 内存渲染（`PrintDocument`），不落临时 PDF，故“临时打印文件清理”对当前架构不适用。

### 阶段 11：XAML 与 UI 组件 — 通过
- 9 个 UserControl（CaptionButtons/OverlayScrollbar/ReaderCommandBar/ReaderDocumentCanvas/ReaderSidebar/ReaderStatusBar/ReaderTitleBar/SearchBox/StatusZoomSlider）+ 6 个资源字典（ReaderBrushes/ReaderChromeStyles/ReaderPageTemplates/ReaderSidebarTemplates/ReaderTabTemplates/ReaderTemplates）。
- `MainWindow.xaml` 已降到约 78 行，仅保留根布局/标题栏占位/shell 组合。

### 阶段 12：命令与 MVVM 边界 — 通过
- `RelayCommand`/`AsyncRelayCommand`/`ReaderCommands`（Application）承载 Open/SaveAs/Print/导航/缩放/适宽/适页/旋转/侧栏/搜索/书签/工具/窗口等命令；`MainWindow.xaml` 的普通 `Click=` 声明数为 **0**，命令可用性由 `ReaderCommandStateService`/`ReaderCommandStateController` 反映文档状态。

### 阶段 13：性能与可靠性加固 — 通过
- 打开性能指标齐备：`detect_linearized`/`load_document`/`first_page_size`/`render_first_page`/`restore_loaded_position` 等耗时段，`page_bitmap_cache_hit|miss`、`thumbnail_disk_cache_hit|miss`、`render_cancel_count`、`memory_pressure_critical|elevated_count` 等计数。
- 远程加强：`HttpRangeRequestPolicy`（per-request timeout / per-host limit / 瞬态+408/429/5xx retry / 线性 backoff）+ `HttpRangeErrorMessages` 清晰文案，loopback byte-range 集成 smoke。
- 内存：bitmap cache target、页面保护半径、缩略图保留半径可配置（`PdfMemoryPressureOptions`）；按设计不强制 `GC.Collect`（“if needed” 判定为不需要，改以缓存裁剪应对压力，符合最佳实践）。
- 异常映射：本轮新增 `PdfDocumentLoadException`/`PdfOpenErrorMessageMapper`（密码/损坏/访问/占用/找不到）与 `PdfSaveErrorMessageMapper`（占用/权限/位置缺失），覆盖 PDFium load error mapping、corrupted PDF、password、file access、save target locked（详见执行记录 79、80）。
- 自动化：`scripts/verify.ps1` 与 `.github/workflows/ci.yml` 统一执行 build/test/export smoke/remote range smoke，可选 UI launch smoke。

### 本次验收验证结果
- 命令：`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -NoRestore`。
- 结果：app build 0 warning / 0 error；单元测试 451 全通过；export smoke 通过文本抽取/搜索/文本选择/批注导出/重新打开（892 页）；remote range smoke 通过 loopback HTTP（HEAD=1、byte-range GET=14、892 页）。
- 结论：计划阶段 0–13 的验收标准均已对照代码确认并有绿色验证 checkpoint；剩余仅为开放式的 `MainWindow`/XAML 结构收敛（不改变行为、无新增可测逻辑）。

## 82. 2026-06-13 执行记录：MainWindow 构造函数完全工厂化 + 修复构造顺序 NPE

本阶段完成 `MainWindow` shell 收敛的“全部完成”目标：将构造函数中残留的 26 个内联 `new XxxController(...)` 全部抽为 `CreateXxx()` 工厂方法，使构造函数收敛为纯粹的“构造顺序”（一串 `_x = CreateX();` + `InitializeX();` + 窗口 shell 设置），并在过程中发现并修复一处真实的构造顺序空引用缺陷。

- 新增 4 个领域工厂 partial：`MainWindow.ShellWorkflowFactories.cs`（session/window startup/dialog/refresh plan/overlay scrollbar/initial shell）、`MainWindow.AnnotationWorkflowFactories.cs`（clipboard/annotation command/annotation workflow）、`MainWindow.SidebarWorkflowFactories.cs`（toggle/navigation/chrome）、`MainWindow.ThumbnailWorkflowFactories.cs`（first page/open first page/render/workflow）。
- 扩展 3 个既有工厂 partial：`CommandWorkflowFactories`（tab/document/keyboard command、command state、tool command/workflow、transient state）、`NavigationRenderWorkflowFactories`（memory pressure、viewport command）、`DocumentWorkflowFactories`（open document session）。
- `MainWindow.xaml.cs` 构造函数现为 60 个 `_x = CreateX();` 顺序赋值 + 11 个 `InitializeX();` + 窗口 shell 设置；不再包含任何内联 controller 装配。行为对照保持等价。
- **修复构造顺序 NPE（真实缺陷）**：`CreateTabActivationWorkflowController` 以 eager（非 lambda）方式读取 `_tabScrollPositionController`，但该 `readonly` 字段在构造序列中更晚才赋值，导致 `ReaderTabActivationWorkflowController` 永久持有 `null`，进而在 `ActivateTab→CaptureActiveTabScrollPosition` 和文档打开的 `RestoreLoadedDocumentPosition` 路径上抛 `NullReferenceException`。该缺陷在 build/unit test/headless smoke 中均不可见（这些路径都不构造 `MainWindow`）。修复方式：将 `_visiblePageWindowController` 与 `_tabScrollPositionController` 的创建前移到 `_tabActivationWorkflowController` 之前（二者自身的 eager 依赖 `PageLayoutOptions` 字段与 `SessionState` 均已就绪）。
- 对照复核：通过 3 路并行对抗式审查（construction-order hazard / completeness / behavior-equivalence）+ 综合裁决工作流，独立确认：60/60 工厂调用均可解析、无孤儿/重复、surface-init 与 shell 设置完整、各工厂体为忠实 `return new X(...)`、除上述一处外所有 eager 依赖均被更早行满足；综合裁决在修复前为 NO-GO（指向同一处缺陷），修复后为 GO。
- 验证：`scripts\verify.ps1 -NoRestore` 通过（build 0/0、451 单元测试、892 页 export smoke、远程 HEAD=1/range GET=14）；并通过真实 GUI 运行确认：启动后命令行 `jls25.pdf` 成功打开（标题为文档名、未被失败处理器重置），随后会话恢复并切换到上次会话的另一文档标签（成功走通 `ActivateTab→CaptureActiveTabScrollPosition` 这一正是该 NPE 缺陷所在的路径），全程无崩溃，确认修复在目标代码路径上生效。

## 83. 2026-06-13 执行记录：Deferred Chrome Update Actions 验收收口（执行计划阶段 77）

承接 `docs/large-app-refactor-execution-plan.md` 阶段 77。`ReaderDeferredChromeUpdateController` 已改为接收 `ReaderDeferredChromeUpdateActions` record（聚合 overlay scrollbar 刷新、active sidebar scroll viewer hook、sidebar overlay scrollbar 刷新），`MainWindow.PageSurfaceInitialization.cs` 的 wiring 已同步；本阶段完成此前被中断的验收收口。

- 确认 `ReaderDeferredChromeUpdateController` 构造器为 `DispatcherQueue` + `ReaderDeferredChromeUpdateActions`，不再持有散列 `Action`。
- 确认 `QueueDeferredChromeUpdate` 调度顺序不变：先在 UI 队列内依次执行 overlay scrollbar 刷新、sidebar scroll viewer hook、sidebar overlay scrollbar 刷新，再二次 enqueue document/sidebar overlay scrollbar 刷新。
- 验证：已执行并通过 `dotnet build ... --no-restore`、`scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 451 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 84. 2026-06-13 执行记录：Tab Collection Binding Context/Actions 收敛（执行计划阶段 78）

承接执行计划阶段 78，处理 `ReaderTabCollectionBindingController` 的 active tab provider 与 update-visible-page-window 动作混合注入。

- 新增 `ReaderTabCollectionBindingContext`（`GetActiveTab`）与 `ReaderTabCollectionBindingActions`（`UpdateVisiblePageWindow`）。
- `ReaderTabCollectionBindingController` 构造器从 `Func`/`Action` + 两个核心依赖收敛为 `VisiblePageWindowController`、`ReaderDocumentSurfaceController`、context、actions。
- `MainWindow.PageSurfaceInitialization.cs` 更新 wiring，composition root 仍连接 `_activeTab` 与 `_pageLayoutWorkflowController`。
- 保持行为不变：仅当目标 tab 为 active tab 时更新 visible page window；页面/缩略图/大纲/书签集合绑定不变。
- 验证：已执行并通过 `dotnet build ... --no-restore`、`scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 451 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 85. 2026-06-13 执行记录：Open Document Session Actions 收敛（执行计划阶段 79）

承接执行计划阶段 79，处理 `OpenDocumentSessionController` 的 apply-search-query 动作注入。

- 新增 `OpenDocumentSessionActions`（`ApplySearchQuery`），保留 `ReaderZoomOptions` 为配置依赖。
- `OpenDocumentSessionController` 构造器从 `ReaderZoomOptions` + `Action<string>` 收敛为 `ReaderZoomOptions` + actions。
- `MainWindow.DocumentWorkflowFactories.cs` 更新 `CreateOpenDocumentSessionController` wiring。
- 保持行为不变：初始化文档时仍清空 search query；reset 时仍按 `clearPath` 决定是否清空路径/标题；zoom、rotation、page index、selection、offset reset 行为不变。
- 验证：已执行并通过 `dotnet build ... --no-restore`、`scripts\verify.ps1 -RunUiSmoke -NoRestore`、`git diff --check`；完整验证包含 451 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 86. 2026-06-13 执行记录：剩余 Handler/Factory 边界评估（执行计划阶段 80–84）

承接执行计划阶段 80–84，对剩余命名目标做依赖边界扫描，按计划“收益不明显则仅记录评估、不强拆”的原则执行。

- 阶段 80 `ReaderPageSurfaceFactory`：已于记录 75 收敛为 Context/Actions；`Create` 不再承担散列 delegate 装配，评估**无需再拆**为多 factory（再拆只增加间接层）。
- 阶段 81 `ReaderCommandInputHandlerController`：依赖为 command bar / status bar / page-number / search-box / viewport 五个强类型 controller/view + 单个 `Action updateToolbarLayout`；`ReaderSidebarNavigationHandlerController` 为 sidebar view + 单个 `Func<object?,Task>`；`ReaderCommandBindingController` 已为 command 绑定专用。三者均为强类型依赖 + 至多一个委托，评估**保持现状**（强行为单委托建 record 收益为负）。XAML 仍无普通 `Click=`。
- 阶段 82 overlay scrollbar（`ReaderOverlayScrollbarFactory`/`EventController`/`HandlerController`/`WorkflowController`）：已具备 context/surfaces/actions（记录 29/34 等），评估**不重复调整**。
- 阶段 83 annotation（`ReaderAnnotationWorkflowController`/`ReaderAnnotationCommandController`/`ReaderClipboardController` 及工厂）：已于记录 39 与 MainWindow 工厂化批次收敛，评估**无剩余散列依赖**。
- 阶段 84 `MainWindow` 剩余职责复盘：`MainWindow.xaml.cs` 约 108 行，构造函数为纯 `Create*`/`Initialize*` 顺序 + 窗口 shell 设置；运行态字段/服务字段已按领域分布于 composition state partial；无可清晰再迁移的 composition 状态，评估**职责边界已清晰**。
- 验证：已执行并通过 `scripts\verify.ps1 -RunUiSmoke -NoRestore`；完整验证包含 451 个单元测试、892 页 export smoke、远程 HEAD=1/range GET=14 和 UI launch smoke。

## 87. 2026-06-13 执行记录：最终完成判定（执行计划阶段 85 + §9）

承接执行计划阶段 85 与 §9 最终完成判定，做文档同步与完成度审计。

- 原方案核心阶段目标（阶段 0–13）均已落地并验证（记录 81），后续结构收敛阶段（执行计划 77–84）均已完成或有“评估后不执行”记录（记录 83–86）。
- 顶部“当前执行进度/剩余”已审计：不再列出未处理的结构性阻塞项；剩余仅为开放式、行为中性的 XAML/命令流持续打磨，已明确标注为非阶段验收项。
- `MainWindow.xaml.cs` 与 partials 职责边界清晰；主要业务流程已在 controller/workflow/service 中。
- 层边界无反向依赖回归：`WinPDFium.Core`/`WinPDFium.Pdfium`/`WinPDFium.Application` 对 `Microsoft.UI.*` 引用计数均为 0。
- 执行记录编号冲突已修复：并行写入的硬化/验收记录（原 56–61）已重编号为 77–82，全文记录 0–87 唯一且连续，交叉引用已同步。
- 工作树无“已开始未完成”的阶段代码遗留（消化批次已提交）。
- 最终完整验证：`scripts\verify.ps1 -RunUiSmoke -NoRestore` 通过——build 0 warning/0 error、451 单元测试、892 页 export smoke、远程 HEAD=1/range GET=14、UI launch smoke 启动并退出；`git diff --check` 无 whitespace error；`testhost`/`WinPDFium` 无残留进程。
- 结论：`docs/large-app-refactor-plan.md` 与 `docs/large-app-refactor-execution-plan.md` 定义的范围均已完成并通过验收。
