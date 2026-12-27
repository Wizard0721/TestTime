# 浮窗 SVG 方案

本目录保留原始静态设计稿。用户选择方案 B 后，程序 1.3.0 已按该方向实施；倒计时数字按用户补充要求采用较实的常规字重，整体外框另外加了柔和阴影。原生渲染结果见 [preview-b-200.png](../../artifacts/preview-b-200.png)。

- [三版 SVG 对照](comparison.svg) · [PNG 预览](comparison.png)
- [A：系统灰白](a-system.svg)：微软雅黑 UI + Segoe UI Light；外框圆角 16、主方块圆角 12、独立按钮。
- [B：浅蓝灰](b-blue-gray.svg)：Noto Sans SC + Segoe UI Regular；倒计时采用用户确认的较实字重，外框圆角 20、主方块圆角 18、合并工具按钮区域。
- [C：暖白灰](c-warm-white.svg)：Noto Sans SC + Segoe UI Regular；外框圆角 12、主方块圆角 8、主方块细边线和无底色图标。

三版均保持 374 × 214 的横向结构、160 × 160 的最近考试方块，以及右侧 8 门后续考试。统一用 2026-12-27 作为演示日期：商法 8 天后考试。数据来自本项目已录入的考试表。

对照图将每个浮窗放大到 2 倍以便比较；单独的 SVG 使用原始尺寸。字体引用本机已安装的字体，不内嵌字体文件。PNG 是从对应 SVG 直接渲染的静态预览；实际 WPF 字体渲染可能略有不同。

SVG 为可编辑的矢量图，包含文本和图形，没有嵌入截图。设置与最小化图标为本次绘制的矢量几何图形；本次未引入组件库。

生成脚本为 `make_previews.py`；PNG 渲染器 `resvg-py` 隔离保存在项目的 `artifacts/svg-renderer/`。从项目根目录运行 `python docs/design-options/make_previews.py` 可以重新生成。组件库与字体配色调研见 [COMPONENT-LIBRARIES.md](../COMPONENT-LIBRARIES.md)。
