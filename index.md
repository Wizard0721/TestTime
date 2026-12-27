# 文件索引

| 路径 | 用途 |
| --- | --- |
| `index.md` | 根目录文件索引 |
| `.gitignore` | Git 上传范围：保留正式 EXE，忽略构建缓存、临时测试数据及本地工具依赖 |
| `.gitattributes` | 文本换行与二进制文件规则；当前配置快照保持原始字节 |
| `PLAN.md` | 开发方案、考试数据核对与参考来源 |
| `README.md` | 启动方式、浮窗操作、数据位置与开发说明 |
| `build.ps1` | 编译、验证、自包含 EXE 发布与启动检查脚本 |
| `restore-data.ps1` | 退出软件后恢复打包的考试数据，覆盖前自动备份已有配置 |
| `data/exams.json` | 本机当前实际使用的 9 门考试、日期、节次和偏好配置快照 |
| `data/exams.json.bak` | 本机上一次保存的实际配置备份快照 |
| `artifacts/release-notes.md` | GitHub 1.3.1 发布说明及打包、数据来源、分发方式说明 |
| `dist/TestTime-1.3.1-win-x64.zip` | GitHub Release 下载包，包含 EXE、当前考试数据、恢复脚本、说明及文件索引 |
| `ExamCountdown/ExamCountdown.csproj` | 原生 WPF 项目与发布配置 |
| `ExamCountdown/app.manifest` | Windows 权限与高分屏配置 |
| `ExamCountdown/Models.cs` | 原始考试数据、日期计算、提醒规则及配置存储 |
| `ExamCountdown/Theme.cs` | 原生界面主题、方案 B 字体与圆角、矢量图标和控件辅助函数 |
| `ExamCountdown/Program.cs` | 程序入口、单实例、托盘、可选提醒及开机启动 |
| `ExamCountdown/FloatingWindow.cs` | 紧凑横向浮窗、最近考试圆角方块与侧边列表 |
| `ExamCountdown/DesktopLayer.cs` | 桌面图标宿主层级跟随、显示桌面时保留浮窗、不抢焦点及原生命中验证 |
| `ExamCountdown/SettingsWindow.cs` | 考试编辑、偏好设置及软件内说明 |
| `ExamCountdown/Verification.cs` | 日期与存储检查、原生界面构建及预览生成 |
| `ExamCountdown/Assets/app.ico` | 本项目原创日历图标，用于 EXE 和系统托盘 |
| `docs/UI-REFERENCES.md` | GitHub 同类工具调研、截图来源与本次改版依据 |
| `docs/APP-ALTERNATIVES.md` | 可直接使用的 Windows 桌面待办、日历和倒计时软件对比及官方入口 |
| `docs/COMPONENT-LIBRARIES.md` | WPF 组件库调研、当前浮窗形状诊断与局部精修建议 |
| `docs/design-options/` | A/B/C 三种浮窗 SVG 方案、SVG 对照图、PNG 预览、生成脚本和设计说明；仅为设计稿 |
| `docs/component-libraries/` | 组件库官方示例图片及记录来源的 `sources.json` |
| `docs/app-alternatives/` | 本次选型的官方界面原图、截图对照图及记录来源的 `sources.json`，按目录登记 |
| `docs/references/` | 四个参考项目的官方界面截图，仅用于调研 |
| `ExamCountdown/bin/`、`ExamCountdown/obj/` | 编译产物与构建缓存，按目录登记 |
| `artifacts/` | 验证报告、测试数据、100%/125%/150% 渲染；`preview-before-b.png` 为改版前预览，`preview-b-200.png` 为方案 B 实装两倍渲染，`preview-b-desktop.png` 为原生渲染叠于中性底色的阴影预览；`svg-renderer/` 为独立 SVG 预览工具依赖；`smoke-desktop.json` 与 `smoke-published.json` 分别为开发版及发布版桌面回归报告 |
| `dist/考试倒计时.exe` | 最终交付的 Windows x64 单文件软件 |

后续源代码、说明、发布产物及验证产物在生成时补充登记；编译缓存使用目录说明。
