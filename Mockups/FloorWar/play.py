"""Has the game's own bots fight on each floor, with the game's own rules: python3 play.py [battles]    Needs the .NET 8 SDK.

It copies Sim/ as it was before the game had more than the living room (BEFORE), puts maps.py in the place of the living room's numbers, and writes work/<map>.json: how the battles went, and who stood where in one of them,
for the pictures. Mom, the dog, the vacuum cleaner and the lamp stay away, and what's new in each room isn't in here either: this is about the floors."""
import json, os, re, subprocess, sys
import maps
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '..', '..'); WORK = os.environ.get('FLOOR_WORK', os.path.join(HERE, 'work'))
SIM = 'Assets/Scripts/Scenarios/FloorWar/Sim/'; BEFORE = 'd0badfc'; BUILD = os.path.join(WORK, 'play')


def swap(text, old, new):
    out, n = re.subn(old, lambda _: new, text, count=1, flags=re.S); assert n == 1, 'the game has changed: ' + old; return out


def build():
    os.makedirs(BUILD, exist_ok=True)
    git = lambda *a: subprocess.run(['git', *a], cwd=ROOT, capture_output=True, check=True).stdout.decode('utf-8-sig')
    for f in [os.path.basename(p) for p in git('ls-tree', '--name-only', BEFORE, SIM).split() if p.endswith('.cs')]:
        t = git('show', f'{BEFORE}:{SIM}{f}')
        if f == 'Field.cs':
            t = swap(t, r'Spots = \{.*?\};', 'Spots = Floor.Spots;'); t = swap(t, r'Gate\(int side\) => .*?;', 'Gate(int side) => Floor.Gates[side];'); t = swap(t, r'Box\(int side\) => .*?;', 'Box(int side) => Floor.Boxes[side];')
            t = swap(t, r'Things = Build\(\);', 'Things = Floor.Things;'); t = swap(t, r'(?<=return false;\n)(?=\s+for \(int k = 0; k < Field\.Things\.Length; k\+\+\)\n\s+if \(\(broken)', '            if (Floor.Wet(p)) return false;\n')
        if f == 'Rules.cs': t = swap(t, r'LampFirst = 28f', 'LampFirst = 9999f')
        open(os.path.join(BUILD, f), 'w').write(t)
    tools = os.path.join(ROOT, 'Tools', 'Tests', 'Unity.cs')
    open(os.path.join(BUILD, 'play.csproj'), 'w').write(f'''<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><LangVersion>9.0</LangVersion>
<EnableDefaultCompileItems>false</EnableDefaultCompileItems><DefineConstants>$(DefineConstants);UNITY_6000_0_OR_NEWER</DefineConstants></PropertyGroup>
<ItemGroup><Compile Include="*.cs;{os.path.abspath(tools)};{os.path.join(HERE, 'play', 'Play.cs')}" /><PackageReference Include="NUnit" Version="3.14.0" /></ItemGroup></Project>''')
    r = subprocess.run(['dotnet', 'build', '-c', 'Release', '-o', os.path.join(BUILD, 'out'), '-v', 'q', '--nologo'], cwd=BUILD, capture_output=True, text=True)
    if r.returncode: sys.exit(r.stdout[-3000:])


def floor(m, wet):
    """One map as Play.cs reads it."""
    line = lambda *v: ' '.join(str(x) for x in v); X = lambda x: round(x + maps.MID, 4)
    out = [line('gate', X(x), z) for x, z in m.gates] + [line('box', X(x), z) for x, z in m.boxes] + [line('spot', X(x), z) for x, z in m.spots]
    out += [line('thing', does, X(x), z, turn, hx, hz, int(r)) for does, _, x, z, turn, hx, hz, r in m.things]
    return '\n'.join(out + [line('wet', X(a), b, X(c), d) for a, b, c, d in (m.wet() if wet else [])])


if __name__ == '__main__':
    n = sys.argv[1] if len(sys.argv) > 1 else '200'; build(); runs = []
    for name, f in maps.ALL.items():
        m = f()
        for kind in ('dry', 'wet') if m.land else ('dry',):
            path = os.path.join(WORK, f'{name}-{kind}'); open(path + '.txt', 'w').write(floor(m, kind == 'wet'))
            runs.append((name, kind, subprocess.Popen(['dotnet', os.path.join(BUILD, 'out', 'play.dll'), path + '.txt', path + '.json', n], stdout=subprocess.PIPE, text=True)))
    runs.append(('living room', 'as it is', subprocess.Popen(['dotnet', os.path.join(BUILD, 'out', 'play.dll'), os.path.join(HERE, 'play', 'livingroom.txt'), os.path.join(WORK, 'livingroom.json'), n], stdout=subprocess.PIPE, text=True)))
    for name, kind, p in runs: print(f'{name:12}{kind:9}', p.communicate()[0].strip())
