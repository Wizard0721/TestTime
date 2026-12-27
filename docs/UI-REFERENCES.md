# 界面参考与本项目采用的做法

调研日期：2026-12-27。星标数量来自 GitHub 仓库 API，反映使用者关注程度；具体设计判断基于项目 README 的真实截图。

| 项目 | 当日星标 | 相似之处 | 采用的设计经验 |
| --- | ---: | --- | --- |
| [ClassIsland](https://github.com/ClassIsland/ClassIsland) | 3,008 | 桌面常驻课表浮窗 | 当前事项优先、紧凑排版、少量控制按钮 |
| [Class Widgets](https://github.com/Class-Widgets/Class-Widgets) | 758 | 课表、桌面倒计时组件 | 浅色表面、科目与倒计时分列、信息直接呈现 |
| [Timer](https://github.com/michaelvillar/timer-app) | 2,731 | 桌面计时小工具 | 数字作为焦点、减少按钮和文字、明确的视觉层级 |
| [Pomotroid](https://github.com/Splode/pomotroid) | 5,674 | 桌面计时与托盘工具 | 控制按钮集中、数字清楚、支持紧凑窗口 |

Class Widgets 原仓库已提示用户迁移到 Class Widgets 2。本次参考的是有较多使用者的原版界面截图，未采用其代码或依赖。

## 本次改版

浮窗按用户要求缩小为宽 374、高 214 个设备无关像素，整体面积较初版竖向布局减少约 59%。1.3.0 按用户确认的方案 B 沿用尺寸和布局，中文优先使用本机 Noto Sans SC，回退为微软雅黑 UI；主科目 20、倒计时 58、侧边列表 11.5。数字采用 Segoe UI 常规字重，保留用户认可的较实效果。

最近考试集中在左侧 160 × 160 的浅蓝灰圆角方块中，科目、倒计时、日期和节次沿中心排列。外框圆角 20，方块圆角 18，顶部设置与最小化按钮集中在 52 × 24、圆角 8 的工具区域中。两个按钮保持独立操作，使用与设计稿一致的原创矢量图标。常规倒计时使用深蓝灰色；今天或明天考试使用暗红色。方块以填充色与主窗口分层。

按用户追加要求，1.3.1 将外框阴影加深：WPF `DropShadowEffect` 模糊半径 18、偏移 4、方向 270、不透明度 0.24。效果作用于单独的圆角轮廓，正文不经过阴影效果处理；外框的硬边线改为透明结构边距。四周留 20 的透明空间防止阴影被窗口裁切，原来的内容区域仍为 374 × 214。位置配置继续存储可见内容的左上角坐标，兼容旧版位置。默认启动位置为工作区右上角，上沿与右沿留白均为 28；托盘提供“移到右上角”以恢复该位置。

其他考试放在右侧，每行 18 像素，默认能列出原图中 8 门后续考试。科目和天数分列，数字使用等宽数字特性；表头的科目数与天数右边缘对齐。正文与次要文字提高对比度，次要文字在方块底色上的对比度超过 4.5:1。

按钮悬停显示浅色圆角背景，科目行悬停轻微高亮并显示完整日期与节次。表面为 `#F8FAFD`，方块和科目行悬停底色为 `#EAF0F7`，正文为 `#29394D`，次要文字为 `#5D6E82`。次要文字与外层表面的对比度约 5.00:1，与方块和列表悬停底色约 4.56:1。采用 WPF Display 文本排版，分别渲染 100%、125%、150%、200% 尺度检查细小文字、边缘和布局。

窗口行为按桌面工具设计：位于桌面上方、普通软件后方。使用 `WS_EX_NOACTIVATE` 和 `MA_NOACTIVATE` 保持当前软件的焦点。图钉及“始终置顶”选项已移除，旧配置中保存的置顶设置自动迁移为关闭。主动打开管理窗口时可正常输入。

## 1.2.1：显示桌面时保持原位

调研 [Rainmeter 的桌面状态检测](https://github.com/rainmeter/rainmeter/blob/master/Library/System.cpp)及[窗口顺序处理](https://github.com/rainmeter/rainmeter/blob/master/Library/Skin.cpp)。成熟桌面组件会跟随桌面图标宿主的层级变化，而不只是一次性放到普通应用后方。Rainmeter 同时处理了不同 Windows 版本中 `Progman` 与 `WorkerW` 的桌面图标宿主差异。

本项目据此独立实现：查找包含 `SHELLDLL_DefView` 的 Explorer 顶层窗口，将浮窗放在它的正上方；每 250 毫秒检查一次，仅在层级发生变化时调整。设置工具窗口和不激活样式，阻止外部窗口顺序调整将它移出桌面位置，并用 DWM 的 `DWMWA_EXCLUDED_FROM_PEEK` 保留桌面预览时的显示。调整只使用不移动、不缩放、不激活的窗口参数，位置继续由原有拖动和保存功能管理。主动隐藏时停止维护，管理窗口保持普通应用窗口身份。

同时考察了直接用 [`SetParent`](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setparent) 嵌入 Explorer 的方式；官方文档列出了跨进程 DPI 模式差异的问题。本次沿用顶层 WPF 窗口，通过桌面宿主相对层级实现常驻，保留现有高分屏和拖动行为。

验证使用微软提供的 [`Shell.ToggleDesktop`](https://learn.microsoft.com/en-us/windows/win32/shell/shell-toggledesktop) 调用实际系统“显示桌面”动作，连续切换两轮，检查浮窗未最小化、未隐藏、未被桌面覆盖，卡片所在位置的原生窗口命中属于浮窗，且坐标和尺寸不变；恢复软件后验证层级和焦点，并检查主动收进托盘仍然有效。[`SetWindowPos` 参数说明](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setwindowpos)用于核对不激活及不进入置顶窗口组的行为。

移除首版的绿色大卡片、绿色数字、大标题和“按计划准备”等状态文案。原生应用内不包含第三方截图、壁纸或项目标识。

## 截图来源

这些图片仅作为项目调研资料保留。项目和截图的权利属于各自原作者。

- `references/classisland.png`：[ClassIsland README 引用的整体效果截图](https://res.classisland.tech/screenshots/ClassIsland/Snipaste_2025-03-28_11-47-04.png)
- `references/classwidgets.png`：[Class Widgets 官方仓库截图](https://raw.githubusercontent.com/Class-Widgets/Class-Widgets/master/img/screenshot_0.png)
- `references/timer-light.png`：[Timer 官方仓库浅色模式截图](https://raw.githubusercontent.com/michaelvillar/timer-app/master/screenshots/light-mode.png)
- `references/pomotroid.png`：[Pomotroid 官方仓库截图](https://raw.githubusercontent.com/Splode/pomotroid/main/.github/images/pomotroid-screens.png)

本项目实际界面见根目录下 `artifacts/preview.png`；该图片使用固定日期 2026-12-27 渲染，便于复查。
