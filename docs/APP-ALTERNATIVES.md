# Windows 桌面待办、日历与倒计时软件选型

查阅日期：2026-12-27。依据为软件官网、官方 GitHub 的 README、发布页及官方界面图片。本次下载了 11 张官方图片，未安装这些软件；窗口行为中标为“官方说明”的内容仍需在本机试用确认。

这类工具可以用“桌面小组件”“桌面待办”“桌面日历”“纪念日倒计时”检索。“待办”指要完成的事情，“日程”指某一天的安排，“倒计时”指距目标日期还有多久。

![六款软件官方界面对照](app-alternatives/ui-comparison.jpg)

## 按当前需要选

| 软件 | 适合的用途 | 已核对的功能 | 与考试浮窗的差异 | 官方获取入口 |
| --- | --- | --- | --- | --- |
| Widget Hub / 桌面组件 | 圆角倒计时卡片与待办自由组合 | 官方图片有按天倒计时和待办；提供 Windows x64 安装包，官网区分桌面与悬浮窗组件 | 未确认能自动把最近一门放大、其余考试集中成列表；Win+D 行为需试用 | [官网](https://widgetjs.cn/) · [GitHub 发布页](https://github.com/widget-js/widgets/releases/latest) |
| 滴答清单 | 同时安排复习任务和考试日程 | Windows 官方页展示任务、日历桌面挂件、便签、快速录入和专注计时 | 本次未确认有与本项目一致的考试剩余天数方块；挂件在 Win+D 后的行为需试用 | [Windows 官方页](https://dida365.com/about/windows) · [会员说明](https://dida365.com/upgrade) |
| DesktopClock | 尽量小、只显示日期倒计时 | 官方说明免费开源；支持目标日期倒计时、多个独立时钟、字体颜色透明度和主题；声音可选 | 主要是时钟及倒计时，不是完整待办管理器；桌面层级需试用核对 | [项目主页](https://github.com/danielchalmers/DesktopClock) · [安装包与免安装 ZIP](https://github.com/danielchalmers/DesktopClock/releases/latest) |
| 敬业签 | 中文便签、待办、日历和多端同步 | 官网说明支持倒计时、透明界面、嵌入桌面，并明确写明“回桌面时纹丝不动” | 整体功能较多；当前会员页提供新用户 30 天全功能试用，多个核心功能属于会员权益 | [官网](https://www.jingyeqian.com/) · [会员与试用说明](https://www.jingyeqian.com/vip/) |
| DesktopCal / 桌面日历 | 在桌面查看整个月的考试安排 | 官网提供免费 Windows 版及绿色版本；支持桌面双击记事、日期背景色、导入导出和云同步 | 主要是月历，所查官方页未确认有醒目的数字倒计时；界面占地比小浮窗大 | [中文官网及下载](https://www.desktopcal.com/chs/) |
| desktop-todo-widget | 喜欢透明、嵌入桌面的任务清单 | README 明确说明 Desktop 模式作为桌面宿主子窗口，支持锁定、独立位置与大小；有简体中文和免安装 ZIP | 以待办为主，未确认支持考试日期倒计时；项目较小，README 说明目前验证的是 Windows 11 | [项目与使用说明](https://github.com/alanfloyd-dev/desktop-todo-widget) · [免安装发布包](https://github.com/alanfloyd-dev/desktop-todo-widget/releases/latest) |

针对“圆角小方块突出考试剩余天数”，优先试 Widget Hub；针对“每天复习什么、考试怎么排”，优先试滴答清单；针对“只留一行很小的倒计时”，优先试 DesktopClock。敬业签对桌面保留行为的官方说明最明确，同时需要考虑会员成本。

## 原图与界面判断

### 1. Widget Hub / 桌面组件

圆角卡片、较大的剩余天数，与现有需求最接近。官方整体图同时展示待办和倒计时。首页有 AI 生成组件的开发功能；这里推荐的是现成客户端及其已展示的小组件。

![Widget Hub 官方整体截图](app-alternatives/widgethub-overview.jpg)

![Widget Hub 官方倒计时样式](app-alternatives/widgethub-countdown.png)

### 2. 滴答清单

我认为这组界面在六款中最适合长期管理学习任务：文字层级清楚，清单与月历可以同时查看。图中为 Windows 官网展示的挂件样式。它有免费版与高级会员，完整日历等能力需核对会员权益。

![滴答清单官方桌面挂件截图](app-alternatives/dida-widgets.jpg)

[便签原图](app-alternatives/dida-sticky-notes.jpg) · [主窗口原图](app-alternatives/dida-overview.png)

### 3. DesktopClock

可以做成很轻的文字浮窗。官方图片左下角直接展示了目标日期倒计时；字体、颜色、背景和大小可以调整，不限于截图中的高亮青色。

![DesktopClock 官方截图](app-alternatives/desktopclock.png)

### 4. 敬业签

偏透明办公便签风格。下面是官网的功能宣传图，含实际界面及叠加的功能说明元素。

![敬业签官方日历展示图](app-alternatives/jingyeqian-calendar.png)

[待办与提醒展示原图](app-alternatives/jingyeqian-tasks.png)

### 5. DesktopCal / 桌面日历

适合一眼看完整个月。视觉较传统；官网当前仍展示下面这张使用旧版 Windows 壁纸的图片，因此不能把图片日期当成当前软件版本日期。

![DesktopCal 官方截图](app-alternatives/desktopcal.jpg)

### 6. desktop-todo-widget

半透明深色清单，支持不同窗口模式。适合作为偏好透明待办界面的备选；它与前三款相比更小众。

![desktop-todo-widget 官方桌面模式截图](app-alternatives/todo-desktop.png)

[悬浮模式原图](app-alternatives/todo-floating.png)

## 来源记录

每张图片的官方来源、图片尺寸及下载结果记录在 [sources.json](app-alternatives/sources.json)。对照图只添加名称说明并进行缩放或局部裁切，原图均保留。各软件和截图的权利属于其原作者。

GitHub 发布页核对时，Widget Hub 最新发布标签为 `26.11.9`，DesktopClock 为 `v5.7.0`，desktop-todo-widget 为 `v1.2.1`；后续下载应以官方发布页为准。
