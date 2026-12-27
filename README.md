# 考试倒计时

一个原生 Windows 桌面浮窗。已录入考试时间日程表中的 10 门考试，按本机日期显示剩余天数。

## GitHub 下载与当前考试数据

- [项目源码](https://github.com/Wizard0721/TestTime)：包含全部应用源码、构建脚本、设计资料、验证报告，以及 `dist/考试倒计时.exe`。
- [下载发布版](https://github.com/Wizard0721/TestTime/releases/latest)：下载 `TestTime-1.3.1-win-x64.zip`，解压后保留目录结构，双击 `dist/考试倒计时.exe`。
- `data/exams.json` 和 `data/exams.json.bak` 是此次上传时从本机实际数据目录复制的当前配置和上次保存备份，包含当前的 **9 门考试**、日期、节次及显示偏好。最初的 **10 门考试**仍完整保留在 `ExamCountdown/Models.cs` 和 `PLAN.md` 中。

换电脑或恢复此次保存的配置时，先从托盘菜单彻底退出软件，再在项目或下载包根目录打开 PowerShell，执行：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\restore-data.ps1
```

脚本会先将目标电脑已有配置备份到 `%LOCALAPPDATA%/ExamCountdown/before-restore-时间戳/`，再恢复打包的配置。也可以手动将 `data/exams.json` 和 `data/exams.json.bak` 复制到 `%LOCALAPPDATA%/ExamCountdown/`。恢复后重新启动 EXE；如需在新电脑开机启动，在软件设置中重新保存该选项。

此仓库公开保存上述考试数据。程序运行时仍在本地读写配置；之后在软件中修改的数据，需要另行备份才能同步到 GitHub。

## 直接使用

双击 `dist/考试倒计时.exe`。Windows 10/11 x64 可用，无需安装 .NET 或 Python。EXE 为自包含版本，体积较大，首次启动会解压所需运行库。

- 浮窗内容区域为 374 × 214 的紧凑横向布局，外侧留有透明阴影空间。左侧 160 × 160 圆角方块突出最近考试，右侧按日期列出后续科目。悬停科目可查看日期和节次。
- 1.3.0 采用已确认的方案 B：浅蓝灰配色、外框圆角 20、主方块圆角 18、合并工具按钮。中文优先使用 Noto Sans SC，未安装时回退到微软雅黑 UI；倒计时为 Segoe UI 常规字重，保留方案中的清晰、较实效果。
- 整体外框使用轻微向下的柔和阴影。阴影单独绘制，正文保持清晰；原有保存位置对应可见内容的左上角。
- 首次启动默认位于右上角，可见外框距工作区上沿、右沿均为 28 个设备无关像素。拖动后会记住位置；右键托盘图标选择“移到右上角”可恢复对齐。
- 拖动顶部移动浮窗，软件会记住位置。点击任务栏右下角“显示桌面”或按 Win+D 后，浮窗仍保留在原位；重新打开其他软件时，浮窗保持在软件后方。点击浮窗或从托盘恢复时保持当前软件的焦点。
- 点击齿轮可以修改科目、日期、节次和显示偏好。双击表格单元格修改，点击“保存并应用”生效。主动打开管理窗口时可以正常编辑。
- 点击最小化图标收进托盘；双击托盘图标恢复。右键托盘图标可彻底退出。
- 按用户选择，默认关闭主动弹出提醒。开机启动默认也关闭，可在设置中自行开启。

剩余天数按日历日期计算。当天显示“今天”，次日归入历史。图片中的税法日期为 **2026-12-01**，因此当前列入历史；如图片日期有误，可在考试表中直接修改。节次来自原图，未推算具体考试时刻。

## 数据与备份

数据保存在 `%LOCALAPPDATA%/ExamCountdown/exams.json`。上一次保存内容备份为 `exams.json.bak`。软件可以离线运行，不上传考试数据。

开启开机启动后，请将 EXE 留在固定位置。移动位置后，在设置中重新保存一次，会更新启动路径。

## 设计与开发

- `PLAN.md`：开发方案与识别后的考试表。
- `docs/UI-REFERENCES.md`：ClassIsland、Class Widgets、Timer、Pomotroid 的 GitHub 链接与截图参考。
- `artifacts/preview.png`：本项目原生界面预览，固定使用 2026-12-27 作为演示日期。
- `artifacts/preview-125.png`、`artifacts/preview-150.png`：精修界面在 125%、150% 尺度下的原生渲染预览。
- `artifacts/preview-b-200.png`：方案 B 实装后的两倍原生渲染；`docs/design-options/` 保留可编辑的 SVG 方案。
- `artifacts/verification.json`：30 项日期、提醒规则、配置恢复、紧凑界面与旧配置迁移检查。
- `artifacts/smoke-published.json`：最终自包含 EXE 的实际窗口启动、两轮系统“显示桌面”、位置保持、普通软件恢复后的层级、不抢焦点、主动隐藏与保存测试。

源码采用 .NET 8 / WPF。安装 .NET 8 SDK 后，在 PowerShell 中运行 `./build.ps1` 重新编译、验证并发布。程序的验证模式写入项目验证目录，不修改日常使用的数据。
