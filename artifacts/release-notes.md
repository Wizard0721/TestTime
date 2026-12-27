# 考试倒计时 1.3.1

Windows 10/11 x64 原生桌面浮窗，自包含单文件 EXE，无需安装 .NET。

- `TestTime-1.3.1-win-x64.zip`：完整使用包，保留目录结构解压后，运行 `dist/考试倒计时.exe`。
- `ExamCountdown.exe`：单独下载的可执行文件；下载包和源码仓库中的文件名为 `考试倒计时.exe`，其默认考试表包含原始 10 门考试。
- `exams.json`、`exams.json.bak`：从本机实际数据目录复制的当前配置及上一次保存备份；当前配置有 9 门考试，保留科目、日期、节次及偏好。
- 恢复本次保存的配置：从托盘菜单退出软件后，在解压目录执行 `powershell -NoProfile -ExecutionPolicy Bypass -File .\restore-data.ps1`。脚本会先备份已有配置，再恢复此次快照。
- 最初的 10 门考试表、完整源码、构建脚本、设计资料、界面预览和验证报告均保存在仓库。源码版本为 1.3.1。
- EXE 通过项目自带的 30 项验证；桌面窗口启动与层级检查报告见 `artifacts/smoke-published.json`。

配置中的开机启动偏好也会保留；换电脑后如需开机启动，应在设置中重新保存以登记新的 EXE 路径。软件运行期间本地数据不会自动同步到 GitHub。

分发参考：[GitHub 大文件说明](https://docs.github.com/en/repositories/working-with-files/managing-large-files/about-large-files-on-github)、[GitHub Release 说明](https://docs.github.com/en/repositories/releasing-projects-on-github/about-releases)。源码和正式 EXE 一并进入仓库，可下载使用包通过 Release 分发；可重复生成的编译缓存、临时测试数据和 SVG 渲染工具依赖由 `.gitignore` 排除。
