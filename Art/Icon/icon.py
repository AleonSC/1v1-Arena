"""Draws the game's icon: the living room's TV, red against blue. Needs Playwright's Chromium (node) and Pillow.

    python3 Art/Icon/icon.py

Writes Assets/Editor/Icon/Icon.png and IconSmall.png (which GameIcon.cs puts into builds) and Art/Icon/steam/.
"""
import json, os, subprocess, tempfile
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
W, H = 26, 20  # the screen, in its own fat pixels
ONE = ["0110", "1110", "0110", "0110", "0110", "0110", "0110", "1111"]
BOLT = [(5, 4), (4, 4), (4, 4), (3, 4), (3, 4), (2, 4), (2, 4), (1, 9), (1, 9), (2, 9),
        (4, 5), (4, 4), (3, 5), (3, 4), (3, 4), (2, 4), (2, 3), (2, 3), (1, 3), (1, 2)]


def screen(x, y, w, h, small):
    cw, ch = w / W, h / H
    out = []

    def px(cx, cy, cwide, chigh, fill):
        out.append(f'<rect x="{x + cx * cw:.2f}" y="{y + cy * ch:.2f}" width="{cwide * cw + .6:.2f}" height="{chigh * ch + .6:.2f}" fill="{fill}"/>')

    left = W // 2 - 5
    for r, (at, wide) in enumerate(BOLT):
        mid = left + at + wide / 2
        for c in range(W):
            red = c + .5 < mid
            ray = not small and (c + r * (1 if red else -1)) % 6 < 2
            px(c, r, 1, 1, ("#f0443a" if ray else "#d8322c") if red else ("#3585f5" if ray else "#1d6be0"))
    for r, (at, wide) in enumerate(BOLT):  # its edge first, then the bolt
        px(left + at - 1, r, wide + 2, 1, "#0b0a24")
    for r, (at, wide) in enumerate(BOLT):
        px(left + at, r, wide, 1, "#ffd84a")
        if not small:
            px(left + at, r, 1, 1, "#fff6c2")
    for ox in (2, W - 6):
        for shift, fill in ((1, "#0b0a24"), (0, "#ffffff")):
            for r, row in enumerate(ONE):
                for c, bit in enumerate(row):
                    if bit == "1":
                        px(ox + c + shift * .7, 3 + r * 1.75 + shift * .7, 1, 1.75, fill)
    return "".join(out)


def svg(small):
    x, y, w, h = (100, 150, 824, 634) if small else (152, 296, 720, 554)
    body = (28, 78, 968, 868, 130) if small else (64, 214, 896, 726, 120)
    bx, by, bw, bh, br = body
    lines = "" if small else "".join(f'<rect x="{x}" y="{y + i * 9.23:.1f}" width="{w}" height="3" fill="#0b0a24" opacity=".17"/>' for i in range(60))
    antenna = "" if small else '''
      <g stroke-linecap="round" fill="none"><path d="M512 226 300 62M512 226 724 62" stroke="#0b0a24" stroke-width="40"/>
      <path d="M512 226 300 62M512 226 724 62" stroke="#dcd6f7" stroke-width="18"/></g>
      <circle cx="300" cy="62" r="34" fill="#d8322c" stroke="#0b0a24" stroke-width="12"/><circle cx="724" cy="62" r="34" fill="#1d6be0" stroke="#0b0a24" stroke-width="12"/>
      <path d="M392 222a120 74 0 0 1 240 0z" fill="#3a2a66" stroke="#0b0a24" stroke-width="12"/>'''
    ky = by + bh - (74 if small else 44)
    knobs = f'<circle cx="{bx + 130}" cy="{ky}" r="{34 if small else 20}" fill="#d8322c"/><circle cx="{bx + bw - 130}" cy="{ky}" r="{34 if small else 20}" fill="#1d6be0"/>'
    if not small:
        knobs += "".join(f'<rect x="{412 + i * 26}" y="{ky - 14}" width="12" height="28" rx="6" fill="#0b0a24" opacity=".6"/>' for i in range(8))
    return f'''<svg xmlns="http://www.w3.org/2000/svg" width="1024" height="1024" viewBox="0 0 1024 1024"><defs>
      <linearGradient id="b" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#7a5fd0"/><stop offset=".12" stop-color="#52399a"/><stop offset="1" stop-color="#2a1c58"/></linearGradient>
      <linearGradient id="g" x1="0" y1="0" x2=".7" y2="1"><stop offset="0" stop-color="#fff" stop-opacity=".38"/><stop offset=".42" stop-color="#fff" stop-opacity=".05"/><stop offset=".43" stop-color="#fff" stop-opacity="0"/></linearGradient>
      <radialGradient id="v" r=".72"><stop offset=".62" stop-color="#0b0a24" stop-opacity="0"/><stop offset="1" stop-color="#0b0a24" stop-opacity=".6"/></radialGradient>
      <clipPath id="s"><rect x="{x}" y="{y}" width="{w}" height="{h}" rx="70"/></clipPath></defs>{antenna}
      <rect x="{bx}" y="{by}" width="{bw}" height="{bh}" rx="{br}" fill="url(#b)" stroke="#0b0a24" stroke-width="22"/>
      <rect x="{x - 20}" y="{y - 20}" width="{w + 40}" height="{h + 40}" rx="88" fill="#0b0a24"/>
      <g clip-path="url(#s)">{screen(x, y, w, h, small)}{lines}<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="url(#v)"/>
      {"" if small else f'<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="url(#g)"/>'}</g>{knobs}</svg>'''


def draw(pages):
    """[(svg, file)]: each as a 1024 pixel picture without a background."""
    with tempfile.NamedTemporaryFile("w", suffix=".js", delete=False) as f:
        f.write("const {chromium}=require('playwright');(async()=>{const b=await chromium.launch();const p=await b.newPage({viewport:{width:1024,height:1024}});for(const [s,f] of "
                + json.dumps(pages) + "){await p.setContent('<style>*{margin:0}svg{display:block}</style>'+s);await p.screenshot({path:f,omitBackground:true})}await b.close()})()")
    subprocess.run(["node", f.name], check=True)
    os.remove(f.name)


def main():
    unity, steam = os.path.join(ROOT, "Assets/Editor/Icon"), os.path.join(HERE, "steam")
    os.makedirs(unity, exist_ok=True)
    os.makedirs(steam, exist_ok=True)
    big, small = os.path.join(unity, "Icon.png"), os.path.join(unity, "IconSmall.png")
    draw([[svg(False), big], [svg(True), small]])
    a, b = Image.open(big).convert("RGBA"), Image.open(small).convert("RGBA")
    at = lambda n: (b if n <= 48 else a).resize((n, n), Image.LANCZOS)
    at(256).save(os.path.join(steam, "icon.png"))
    sizes = [256, 128, 64, 48, 32, 24, 16]
    at(256).save(os.path.join(steam, "icon.ico"), sizes=[(n, n) for n in sizes], append_images=[at(n) for n in sizes[1:]])
    # Steam's own is a square JPEG, so it gets a background.
    back = Image.new("RGBA", (1024, 1024), "#17123f")
    back.alpha_composite(a.resize((940, 940), Image.LANCZOS), (42, 42))
    back.convert("RGB").resize((184, 184), Image.LANCZOS).save(os.path.join(steam, "community_icon_184.jpg"), quality=95)


main()
