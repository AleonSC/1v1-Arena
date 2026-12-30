#!/usr/bin/env python3
"""A web page for every game with the window that explains it (GameManager.Briefing.cs), to comment on.

    python3 Tools/CardPress/press.py            all of them, into Tools/CardPress/work/pages/<game>/index.html
    python3 Tools/CardPress/press.py PostHaste  just these

Needs the .NET 8 SDK, and fontTools, brotli and Pillow for Python. See README.md.
"""
import base64, html, io, json, os, re, subprocess, sys
from fontTools import subset
from fontTools.ttLib import TTFont
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.join(HERE, "..", "..")
SCRIPTS = os.path.join(ROOT, "Assets", "Scripts")
RES = os.path.join(ROOT, "Assets", "Resources")
WORK = os.path.join(HERE, "work")

# Which player has the role: these games have a window for each.
ROLES = {"UntilSunrise": "monster", "SmallTown": "giant", "Monologue": "hero", "Taken": "pilot", "Heist": "thief",
         "ProbableCause": "cop", "Getaway": "cop", "DeadAir": "intruder", "PointedOut": "seeks",
         "FloorModel": "guards", "HardShoulder": "driver"}
MEMBER = re.compile(r"^    public override (?:string Title|int WinsNeeded|float TimeLimit|bool Endless) => .*$", re.M)


def read(path):
    with open(path, encoding="utf-8-sig") as f:
        return f.read().replace("\r\n", "\n")


def order():
    s = read(os.path.join(SCRIPTS, "Core", "GameManager.cs"))
    names = re.findall(r"typeof\((\w+)\)", s[s.index("typeof(ZombieSurvival)"):s.index("static readonly Type wildcard")])
    return names + ["Handoff"]


def first(line):
    """How things are at the start of a round, for the few numbers that go by what's happening in it."""
    if re.search(r"game == null|Stage ==", line):
        return re.sub(r"=> [^?]*\? (.*?) : .*;", r"=> \1;", line)
    if "run != null &&" in line:
        return re.sub(r"=> .*;", "=> false;", line)
    return line


def outer(name, others):
    """A few constants out of files that need all of Unity."""
    for path in others:
        m = re.search(r"\b(?:const|static readonly) (\w+) [^;]*\b%s = ([^,;]+)" % name[1], read(path))
        if m:
            return f"public static class {name[0]} {{ public const {m[1]} {name[1]} = {m[2]}; }}\n"
    raise Exception(name)


def games(names):
    """The part of every game's own file that the window asks for, as a file to compile."""
    files = {}
    for folder, _, found in os.walk(os.path.join(SCRIPTS, "Scenarios")):
        for f in found:
            files[f] = os.path.join(folder, f)
    parts = []
    for name in names:
        s = read(files[name + ".cs"])
        usings = [u for u in re.findall(r"^using .*;$", s, re.M) if re.search(r"System|Unity|\.Sim;|using (?:Fighting|Wizardry);", u)]
        body = [first(m[0]) for m in MEMBER.finditer(s)]
        at = s.index("    public override Briefing Briefing")
        body.append(s[at:s.index("\n    };", at) + 7])
        for m in re.finditer(r"^    (?:static )?(?:string Roles|Briefing\.Binding\[\] (?:Keys|Combos)|Briefing\.Binding Gadget)\(.*$", s, re.M):
            body.append(s[m.start():s.index("\n    }", m.start()) + 6])
        if name in ROLES:
            body.append(f"    int {ROLES[name]} = -1;")
        if name == "UntilSunrise":
            body.append(re.search(r"^.*const float NightSeconds.*$", s, re.M)[0])
        # using goes inside a namespace of its own, so that everybody's Rules are theirs
        parts.append(f"namespace For{name}\n{{\n" + "\n".join(usings) + f"\npublic class {name} : Scenario\n{{\n" + "\n".join(body) + "\n}\n}\n")
    sc = lambda f: files[f]
    alone = [(("Survivor", "MaxTraps"), "NightActors.cs"), (("Medkit", "Amount"), "ZombieSurvival.cs"), (("FpsPlayer", "Magazine"), "ZombieSurvival.cs"),
             (("SniperShade", "StayTime"), "SniperTower.cs"), (("Archer", "Quiver"), "ArcheryDuel.cs"), (("Sniper", "Rounds"), "SniperShowdown.cs"),
             (("SumoBall", "GiantTime"), "SumoRing.cs")]
    head = "".join(f"using For{n};\n" for n in names)
    rows = ", ".join(f"(typeof({n}), {json.dumps(ROLES[n]) if n in ROLES else 'null'})" for n in names)
    code = head + "".join(outer(n, [sc(f)]) for n, f in alone) + f"public static class Games {{ public static readonly (System.Type, string)[] All = {{ {rows} }}; }}\n" + "\n".join(parts)
    with open(os.path.join(WORK, "Games.cs"), "w") as f:
        f.write(code)


def font(name, text):
    path = os.path.join(RES, "Fonts", name + ".ttf")
    o = subset.Options()
    o.flavor = "woff2"
    f = subset.load_font(path, o)
    s = subset.Subsetter(o)
    s.populate(text=text)
    s.subset(f)
    b = io.BytesIO()
    f.flavor = "woff2"
    f.save(b)
    return "data:font/woff2;base64," + base64.b64encode(b.getvalue()).decode()


def film(sheet, names, game):
    """Its twelve pictures side by side."""
    n = names.index(game)
    x, y = n % 2 * 720, n // 2 * 45
    b = io.BytesIO()
    sheet.crop((x, y, x + 720, y + 45)).convert("RGB").quantize(64).save(b, "PNG", optimize=True)
    return "data:image/png;base64," + base64.b64encode(b.getvalue()).decode()


def sheet_of(game):
    """The picture its little signs are in, if it has any. One for each game."""
    found = {q["Name"] for w in game["windows"] for t in w["tabs"] for q in t["pictures"]}
    if not found:
        return ""
    b = io.BytesIO()
    Image.open(os.path.join(RES, *found.pop().split("/")) + ".png").convert("RGB").save(b, "WEBP", quality=88)
    return ".sign{position:absolute;background-image:url(data:image/webp;base64," + base64.b64encode(b.getvalue()).decode() + ")}"


LEFT, TOP, WIDE, HIGH = 176, 101.2, 1568, 972  # the window on a screen of 1920 by 1080, with its edge


def num(v):
    return f"{v:.2f}".rstrip("0").rstrip(".")


def window(w):
    """Both of its tabs, one over the other. The page's script turns them."""
    name = w["name"] or "The window"
    return '<div class="scroll"><div class="hold">' + "\n".join(tab(t, f"{name}, {what}", what) for t, what in zip(w["tabs"], ("keyboard", "controller"))) + "</div></div>"


def tab(w, name, what):
    u = lambda v: f"calc({num(v)}*var(--u))"
    x, y, pw, ph = w["picture"]
    out = [f'<section class="win {what}" aria-label="{html.escape(name)}">',
           f'<svg viewBox="{LEFT} {TOP} {WIDE} {HIGH}" shape-rendering="crispEdges" aria-hidden="true">{w["shapes"]}</svg>',
           f'<div class="film" role="img" aria-label="The game\'s picture" style="left:{u(x - LEFT)};top:{u(y - TOP)};width:{u(pw)};height:{u(ph)}"></div>']
    for q in w["pictures"]:
        x, y, pw, ph = q["box"]
        n, i = round(q["count"]), round(q["at"] * q["count"])
        out.append(f'<div class="sign" style="left:{u(x - LEFT)};top:{u(y - TOP)};width:{u(pw)};height:{u(ph)};background-size:{n}00% 100%;background-position:{num(i * 100 / max(1, n - 1))}% 0"></div>')
    for t in w["texts"]:
        a = t["align"]
        side = "right" if a.endswith("Right") else "center" if a.endswith("Center") else "left"
        lines = t["html"].count("<br>") + 1
        tall = lines * t["line"]
        top = t["y"] if a.startswith("Upper") else t["y"] + t["h"] - tall if a.startswith("Lower") else t["y"] + (t["h"] - tall) / 2
        # A box no larger than the words, so that what's behind it can be pointed at too
        left = t["x"] if side == "left" else t["x"] + t["w"] / 2 if side == "center" else t["x"] + t["w"]
        move = "" if side == "left" else ";translate:-50%" if side == "center" else ";translate:-100%"
        kind = ("b" if t["block"] else "p") + (" ghost" if t["ghost"] else "")
        out.append(f'<span class="{kind}"{" aria-hidden=true" if t["ghost"] else ""} style="left:{u(left - LEFT)};top:{u(top - TOP)};font-size:{u(t["size"])};line-height:{u(t["line"])};color:#{t["color"]}{move}">{t["html"]}</span>')
    for (x, y, tw, th), to in zip(w["clicks"], ("keyboard", "controller")):
        out.append(f'<button data-tab="{to}" aria-label="Show the {to}" aria-pressed="{"true" if to == what else "false"}" style="left:{u(x - LEFT)};top:{u(y - TOP)};width:{u(tw)};height:{u(th)}"></button>')
    out.append("</section>")
    return "\n".join(out)


PAGE = """<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>@TITLE@ window</title>
<meta name="claude:search" content="@ABOUT@">
<style>
@font-face{font-family:Jersey;src:url(@PIXEL@)}
@font-face{font-family:Blocks;src:url(@BLOCK@)}
*{box-sizing:border-box}
body{margin:0;background:#0b0a24;color:#dcd6f7;color-scheme:dark;-webkit-text-size-adjust:none;text-size-adjust:none}
main{max-width:1600px;margin:0 auto;padding:16px;display:grid;grid-template-columns:minmax(0,1fr);gap:16px}
h1,h2{font:400 28px/1.1 Jersey,monospace;margin:0;color:#fff}
h2{margin-top:12px;color:#ffd84a}
h1.only{position:absolute;width:1px;height:1px;overflow:hidden;clip-path:inset(50%)}
.scroll{overflow-x:auto}
.win{--u:calc(100cqw/1568);position:relative}
.hold{container-type:inline-size;min-width:900px}
svg{display:block;width:100%}
.win span{position:absolute;white-space:nowrap;font-kerning:none;font-family:Jersey,monospace}
.win span.b{font-family:Blocks,monospace}
.win span b{font-weight:400}
.win button{position:absolute;padding:0;border:0;background:none;cursor:pointer}
.win button:hover,.win button:focus-visible{outline:3px solid #fff}
main:not(.pad) .controller,.pad .keyboard{display:none}
.ghost{pointer-events:none;user-select:none}
.film{position:absolute;background:url(@FILM@) 0 0/1200% 100%;image-rendering:pixelated;animation:film @LOOP@s steps(12) infinite}
@SIGNS@
@keyframes film{to{background-position:109.0909% 0}}
@media(prefers-reduced-motion:reduce){.film{animation:none}}
</style>
</head>
<body><main>
@BODY@
</main>
<script>
// As in the game: the tabs turn to whatever is pressed, and with a click. Not with Tab: a page needs that itself.
const main = document.querySelector("main"), turn = pad => main.classList.toggle("pad", pad);
main.addEventListener("click", e => { const b = e.target.closest("[data-tab]"); if (b) turn(b.dataset.tab === "controller"); });
addEventListener("keydown", e => { if (!e.target.closest("button")) turn(false); });
let down = "";
addEventListener("gamepadconnected", function look() {
  const pads = [...navigator.getGamepads()].filter(Boolean), now = pads.flatMap(p => p.buttons.flatMap((b, i) => b.pressed ? [i] : [])).join();
  if (now && now !== down) turn(now !== "4");
  down = now;
  if (pads.length) requestAnimationFrame(look);
});
</script>
</body></html>
"""


def main():
    chosen = sys.argv[1:]
    os.makedirs(WORK, exist_ok=True)
    names = order()
    games(names)
    f = TTFont(os.path.join(RES, "Fonts", "Jersey10-Regular.ttf"))
    cmap, wide = f.getBestCmap(), f["hmtx"]
    with open(os.path.join(WORK, "letters.json"), "w") as out:
        json.dump({chr(c): wide[g][0] / f["head"].unitsPerEm for c, g in cmap.items() if c < 65536}, out)
    subprocess.run(["dotnet", "run", "--project", HERE, "--", WORK], check=True)
    rate = float(re.search(r"CoverRate = ([\d.]+)", read(os.path.join(SCRIPTS, "Core", "GameManager.DenTv.cs")))[1])
    sheet = Image.open(os.path.join(RES, "Den", "Tv", "Covers.png")).convert("RGB")
    covers = read(os.path.join(RES, "Den", "Tv", "CoverNames.txt")).split()
    ascii = "".join(map(chr, range(32, 127))) + "·’…é"
    pixel, block = font("Jersey10-Regular", ascii), font("PressStart2P-Regular", ascii)
    with open(os.path.join(WORK, "windows.json")) as f:
        for g in json.load(f):
            if chosen and g["type"] not in chosen:
                continue
            many = len(g["windows"]) > 1
            body = [f'<h1{"" if many else " class=only"}>{html.escape(g["title"])}</h1>']
            for w in g["windows"]:
                if many:
                    n = w["name"]
                    body.append(f"<h2>{html.escape('Normal' if n == '' else n if n == 'Hard mode' else 'You are ' + n)}</h2>")
                body.append(window(w))
            about = f"Mockup of the window that explains {g['title']}, a mini-game of 1v1 Arena, before a round: its goal, rules and controls in blue 16-bit pixel style. For comments on its wording, mechanics and layout."
            page = PAGE
            for key, value in dict(TITLE=html.escape(g["title"]), ABOUT=html.escape(about), PIXEL=pixel, BLOCK=block, SIGNS=sheet_of(g), FILM=film(sheet, covers, g["type"]), LOOP=num(12 / rate), BODY="\n".join(body)).items():
                page = page.replace(f"@{key}@", value)
            folder = os.path.join(WORK, "pages", g["type"])
            os.makedirs(folder, exist_ok=True)
            with open(os.path.join(folder, "index.html"), "w") as out:
                out.write(page)
            print(g["type"], len(page) // 1024, "KB", [w["name"] for w in g["windows"]] if many else "")


main()
