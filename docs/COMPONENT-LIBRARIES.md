# 现有浮窗的组件库选择与形状精修建议

已绘制 [A/B/C 三种 SVG 视觉方案](design-options/comparison.svg)，以及 [PNG 对照预览](design-options/comparison.png)。用户随后选择方案 B，1.3.0 已按该方向实施，并按用户补充要求保留较实的倒计时字重。以下保留前期选型依据。

调研日期：2026-12-27。现有程序使用 .NET 8 / WPF；本次保留 374 × 214 的窗口、160 × 160 的主科目方块和右侧后续考试列表，研究范围是形状和控件细节。

## 推荐顺序

| 组件库 | GitHub 星标，查询时 | 风格及可借鉴部分 | 本项目适配判断 |
| --- | ---: | --- | --- |
| [WPF UI](https://github.com/lepoco/wpfui) | 9,827 | Windows Fluent 风格，卡片、图标按钮、工具提示、浅深色主题；MIT 许可 | 首选。与现有 WPF 技术兼容，适合统一浮窗和设置界面的细节 |
| [iNKORE.UI.WPF.Modern](https://github.com/iNKORE-NET/UI.WPF.Modern) | 1,054 | 官方定位为 Fluent 2 风格，较完整的现代 WPF 控件体系 | 备选。适合后续把设置窗口也整理为统一的 Windows 风格 |
| [Material Design in XAML](https://github.com/MaterialDesignInXAML/MaterialDesignInXamlToolkit) | 16,314 | Material 控件、卡片、按钮和完整主题体系 | 成熟，但默认控件的留白、强调方式和尺寸，更适合完整应用界面；不作为此次小浮窗的首选 |

星标数量只用于说明社区关注程度，不等同于质量评测。截图来自官方项目。实装采用现有 WPF 原生控件和共享主题值，没有增加组件库依赖。

## 官方示例

### WPF UI

![WPF UI 官方示例](component-libraries/wpf-ui.png)

[官方文档](https://wpfui.lepo.co/documentation/) · [NuGet](https://www.nuget.org/packages/WPF-UI/)

检查了官方 [Card 模板](https://github.com/lepoco/wpfui/blob/main/src/Wpf.Ui/Controls/Card/Card.xaml) 和 [Button 模板](https://github.com/lepoco/wpfui/blob/main/src/Wpf.Ui/Controls/Button/Button.xaml)：圆角引用统一的 `ControlCornerRadius`，内边距和边框使用命名资源，按钮有独立的悬停与按下状态。值得采用的是这套统一的规则；具体数值应按我们的紧凑浮窗调整。

### iNKORE.UI.WPF.Modern

![iNKORE 官方项目展示](component-libraries/inkore.png)

[官方介绍](https://docs.inkore.net/ui-wpf-modern/introduction)

### Material Design in XAML

[官方控件与卡片示例入口](https://github.com/MaterialDesignInXAML/MaterialDesignInXamlToolkit#readme)

## 当前形状可以怎样调整

现有布局已经解决了主次关系。当前可以观察到的是：外框和主方块都用了 14 的圆角；图标按钮背景用 5，列表悬停背景用 4；这些值分散在窗口与主题代码中。相同圆角放在不同大小、不同嵌套关系的形状上，产生的视觉重量不同，因此还有整理空间。

下面是针对本项目的建议，不是组件库的默认数值。

| 部位 | 当前 | 建议 | 目的 |
| --- | --- | --- | --- |
| 整体外框 | 圆角 14 | 圆角 16 | 让外轮廓稍柔和，仍保留矩形感 |
| 160 × 160 主科目方块 | 圆角 14 | 圆角 12 | 与外框形成尺寸层次，减少两个轮廓都同样圆的感觉 |
| 顶部按钮 | 23 × 23，圆角 5 | 24 × 24，圆角 6，两个按钮间距 2 | 按钮更规整，两个点击区域更容易区分 |
| 列表悬停背景 | 圆角 4 | 保留 4 | 小面积形状保持轻巧，与大方块区分 |
| 边框与表面 | 外框细边线，主方块浅灰蓝 | 保留单层细边线，适度减小两块表面的色差 | 保留分组，同时减轻“白底上另贴一块卡片”的感觉 |
| 内容与数字 | 当前居中、系统字体 | 保留位置；微调数字与“天”的光学基线 | 改善观看时的平衡，避免只按控件边界机械居中 |

实施时把这些值集中到 `Theme.cs` 中，统一普通、悬停和按下状态，并在 100%、125%、150% 缩放下看实际渲染。

## 接入范围

建议采用 WPF UI 的视觉规则，先整理当前浮窗的主题值和两个图标按钮。如果之后需要更完整的设置界面，再使用它的表单控件。外框仍由现有 `Window` 与 `DesktopLayer` 管理，保留已经实现的桌面层级、不抢焦点及“显示桌面”时保持位置的行为。

这个浮窗的主体是定制的信息展示区。组件库能够提供统一的控件和形状规则；主科目方块与列表之间的比例、留白和数字位置，仍需要针对实际内容精修。引入整个库本身不会自动完成这些调整。

## 字体与配色也纳入方案，暂不修改软件

前期用户补充：字体、配色同样需要考虑，先不要改软件。研究阶段据此只做研究和样张。用户选定 B 并要求开始修改后，已进入该方案的实施阶段。

### 字体

根据微软 [Windows 字体规范](https://learn.microsoft.com/en-us/windows/apps/design/style/typography)，简体中文界面推荐 `Microsoft YaHei UI`；`Segoe UI Variable` 主要面向拉丁字母等文字，并不能直接替代中文字体。本机已安装 `Microsoft YaHei UI`、`Noto Sans SC`、`Segoe UI` 及 `Segoe UI Variable` 系列，因此可以先比较现有字体。

| 方案 | 中文 | 数字 | 需要比较的细节 |
| --- | --- | --- | --- |
| 系统风格 | Microsoft YaHei UI | Segoe UI / Segoe UI Variable | 小字号清晰度、中文与日期数字的基线；Variable 在现有 WPF 中仍需实际渲染确认 |
| 较简洁的字形 | Noto Sans SC | Segoe UI Semilight | 科目名笔画是否更均衡、长科目名占宽、数字是否显得过细 |
| 接近当前版本 | Microsoft YaHei UI | 现有 Segoe UI | 主要比较字重和字号，保留熟悉的字形 |

重点是 11–12 的侧边科目字、19 左右的主科目字，以及约 52 的倒计时数字如何搭配。不能只放大字体样张判断；后续实施前应以实际 WPF 的 100%、125%、150% 渲染比较。以上均为研究候选，尚未更换字体。

### 配色

根据微软 [Windows 配色规范](https://learn.microsoft.com/en-us/windows/apps/design/style/color)，以中性表面承载内容，强调色少量使用。继续保留目前的浅色方向，比较三组颜色，不添加渐变或装饰性模糊。

| 候选 | 外层背景 | 主科目底色 | 正文 | 次要文字 | 观看感受 |
| --- | --- | --- | --- | --- | --- |
| 中性灰白 | `#FAFBFC` | `#F0F2F5` | `#272C34` | `#626A75` | 更接近简洁的系统工具 |
| 浅蓝灰 | `#F8FAFD` | `#EAF0F7` | `#29394D` | `#5D6E82` | 接近现有版本，层次略清楚 |
| 暖白灰 | `#FCFAF6` | `#F0ECE3` | `#37352F` | `#6B655B` | 色温稍暖，适合与浅暖壁纸搭配 |

今天、明天的考试继续使用现有暗红色表达临近状态；颜色应传递日期紧迫程度。方案选择时把字体、表面颜色、圆角、边框和按钮状态放在一起比较。

微软的 [圆角规范](https://learn.microsoft.com/en-us/windows/apps/design/style/rounded-corner) 默认区分 8 的外层容器与 4 的普通控件，说明尺寸分层比所有形状采用同一圆角更重要。本项目上文的 16 / 12 / 6 / 4 是紧凑浮窗的候选方案，仍需看实际效果，不是直接照搬库的默认值。

## 来源记录

官方示例图片的地址、文件大小和下载结果见 [sources.json](component-libraries/sources.json)。图片权利属于各项目原作者。本次仅作为选型资料保存，未复制组件库源代码。
