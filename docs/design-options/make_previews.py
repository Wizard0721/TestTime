"""Draw standalone SVG design proposals; does not load or change the application."""

from html import escape
from pathlib import Path
import math
import sys
import xml.etree.ElementTree as ET


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]

OPTIONS = [
    dict(key="A", file="a-system", name="系统灰白", summary="清楚、规整，接近 Windows 工具的观感。",
         bg="#FAFBFC", card="#F0F2F5", ink="#272C34", muted="#626A75", line="#DDE1E7",
         card_line="none", radius=16, card_radius=12, font="Microsoft YaHei UI",
         number_font="Segoe UI", number_size=56, number_weight=300,
         title_weight=600, buttons="separate", control="#EFF1F4", icon="#626A75",
         notes=["微软雅黑 UI", "Segoe UI Light", "外框 16 / 方块 12", "独立圆角按钮"]),
    dict(key="B", file="b-blue-gray", name="浅蓝灰", summary="延续目前的颜色，轮廓更柔和、数字更舒展。",
         bg="#F8FAFD", card="#EAF0F7", ink="#29394D", muted="#5D6E82", line="#DDE5EF",
         card_line="none", radius=20, card_radius=18, font="Noto Sans SC",
         number_font="Segoe UI", number_size=58, number_weight=400,
         title_weight=500, buttons="grouped", control="#EAF0F7", icon="#5D6E82",
         notes=["Noto Sans SC", "Segoe UI Regular", "外框 20 / 方块 18", "合并式工具按钮"]),
    dict(key="C", file="c-warm-white", name="暖白灰", summary="色温稍暖，字重更实，边界更利落。",
         bg="#FCFAF6", card="#F0ECE3", ink="#37352F", muted="#6B655B", line="#DED8CC",
         card_line="#DED8CC", radius=12, card_radius=8, font="Noto Sans SC",
         number_font="Segoe UI", number_size=54, number_weight=400,
         title_weight=500, buttons="plain", control="#F0ECE3", icon="#6B655B",
         notes=["Noto Sans SC", "Segoe UI Regular", "外框 12 / 方块 8", "细边线、无底色图标"]),
]

COURSES = [
    ("营销原理", 10), ("马原", 11), ("概率统计", 12), ("组织行为", 13),
    ("社会学", 15), ("Python 基础", 16), ("财务管理", 17), ("中级财会", 19),
]


def text(x, y, value, size=12, color="#272C34", family="Microsoft YaHei UI", weight=400, anchor="start"):
    return (f'<text x="{x}" y="{y}" font-family="{escape(family, quote=True)}, sans-serif" '
            f'font-size="{size}" font-weight="{weight}" fill="{color}" text-anchor="{anchor}">'
            f'{escape(str(value))}</text>')


def rect(x, y, w, h, radius, fill, stroke="none"):
    return (f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{radius}" '
            f'fill="{fill}" stroke="{stroke}" stroke-width="1"/>')


def gear(cx, cy, color):
    # Original geometric icon. Both header icons share the same line weight.
    points = []
    for i in range(8):
        for fraction, radius in [(0, 5.7), (.32, 5.7), (.40, 4.5), (.92, 4.5)]:
            angle = (i + fraction) * math.tau / 8 - math.pi / 2
            points.append(f"{cx + math.cos(angle) * radius:.3f},{cy + math.sin(angle) * radius:.3f}")
    return (f'<g fill="none" stroke="{color}" stroke-width="1.2" stroke-linejoin="round">'
            f'<polygon points="{" ".join(points)}"/><circle cx="{cx}" cy="{cy}" r="1.85"/></g>')


def widget(o):
    s = [f'<g font-family="{o["font"]}, sans-serif">']
    s.append(rect(.5, .5, 373, 213, o["radius"], o["bg"], o["line"]))
    s.append(text(13, 25, "考试倒计时", 11.5, o["ink"], o["font"], 600))
    s.append(text(298, 24, "12.27 周日", 10.5, o["muted"], o["font"], anchor="end"))
    if o["buttons"] == "separate":
        s.extend(rect(x, 8, 24, 24, 6, o["control"]) for x in [308, 336])
    elif o["buttons"] == "grouped":
        s.append(rect(308, 8, 52, 24, 8, o["control"]))
        s.append(f'<path d="M334 14V26" stroke="{o["line"]}" stroke-width="1"/>')
    s.append(gear(320, 20, o["icon"]))
    s.append(f'<path d="M343.5 20.5h9" stroke="{o["icon"]}" stroke-width="1.3" stroke-linecap="round"/>')

    if o["card_line"] == "none":
        s.append(rect(12, 42, 160, 160, o["card_radius"], o["card"]))
    else:
        s.append(rect(12.5, 42.5, 159, 159, o["card_radius"], o["card"], o["card_line"]))
    s.append(text(92, 77, "商法", 20, o["ink"], o["font"], o["title_weight"], "middle"))
    # The numeral and unit form one optically centered group, as in the incumbent widget.
    s.append(text(88, 142, "8", o["number_size"], o["ink"], o["number_font"], o["number_weight"], "middle"))
    s.append(text(111, 139, "天", 10.5, o["muted"], o["font"]))
    s.append(text(92, 174, "01.04  周一", 10.5, o["muted"], o["font"], anchor="middle"))
    s.append(text(92, 189, "第 5–7 节", 10, o["muted"], o["font"], anchor="middle"))

    s.append(text(187, 52, "后续", 10.5, o["muted"], o["font"]))
    s.append(text(360, 52, "8 门", 10.5, o["muted"], o["font"], anchor="end"))
    if o["key"] == "C":
        s.append(f'<path d="M187 58.5H360" stroke="{o["line"]}" stroke-width=".7"/>')
    for i, (name, days) in enumerate(COURSES):
        y = 71 + i * 18
        s.append(text(187, y, name, 11.5, o["ink"], o["font"]))
        s.append(text(360, y, f"{days} 天", 11.5, o["muted"], o["font"], anchor="end"))
    s.append('</g>')
    return '\n'.join(s)


def document(body, width, height, title, description):
    return (f'<svg xmlns="http://www.w3.org/2000/svg" width="{width}" height="{height}" '
            f'viewBox="0 0 {width} {height}" role="img" aria-labelledby="title desc">\n'
            f'<title id="title">{escape(title)}</title>\n<desc id="desc">{escape(description)}</desc>\n'
            f'{body}\n</svg>\n')


def main():
    for o in OPTIONS:
        svg = document(widget(o), 374, 214, f'{o["key"]} · {o["name"]}',
                       "静态 SVG 方案。示例日期 2026-12-27，距商法考试 8 天。保持现有横向布局；不修改软件。")
        (HERE / f'{o["file"]}.svg').write_text(svg, encoding="utf-8")

    body = [rect(0, 0, 1200, 1840, 0, "#E9EBEF")]
    body.append(text(52, 65, "浮窗细节方案", 36, "#252B34", weight=600))
    body.append(text(52, 103, "相同布局 · 相同内容 · 对比字体、配色和形状", 22, "#626A75"))
    for i, o in enumerate(OPTIONS):
        y = 158 + i * 552
        body.append(text(52, y, f'{o["key"]}  {o["name"]}', 29, "#252B34", weight=600))
        body.append(text(52, y + 34, o["summary"], 20, "#626A75"))
        body.append(f'<g transform="translate(52,{y + 58}) scale(2)">{widget(o)}</g>')
        nx, ny = 846, y + 103
        body.append(text(nx, ny, "字体与形状", 21, "#626A75", weight=600))
        for j, note in enumerate(o["notes"]):
            body.append(text(nx, ny + 43 + 35 * j, note, 19, "#39414D"))
        for j, token in enumerate(["bg", "card", "ink", "muted"]):
            body.append(rect(nx + j * 62, ny + 218, 48, 36, 5, o[token], "#D5D9DF" if j < 2 else "none"))
        body.append(text(nx, ny + 285, "窗口 374 × 214", 19, "#626A75"))
        body.append(text(nx, ny + 316, "左侧方块 160 × 160", 19, "#626A75"))
    body.append(text(52, 1814, "静态设计稿 · 示例日期 2026-12-27 · 此图按 2 倍展示浮窗 · 软件保持原样", 18, "#626A75"))
    sheet = HERE / "comparison.svg"
    sheet.write_text(document('\n'.join(body), 1200, 1840, "三个浮窗视觉方案对照", "A 系统灰白、B 浅蓝灰、C 暖白灰。仅为 SVG 设计稿。"), encoding="utf-8")

    # Renderer is isolated under artifacts, without adding dependencies to the app.
    sys.path.insert(0, str(ROOT / "artifacts" / "svg-renderer"))
    import resvg_py
    for path in [*(HERE / f'{o["file"]}.svg' for o in OPTIONS), sheet]:
        ET.parse(path)
        png = resvg_py.svg_to_bytes(svg_path=str(path))
        path.with_suffix(".png").write_bytes(png)
        print(path.name, '->', path.with_suffix('.png').name)


if __name__ == "__main__":
    main()
