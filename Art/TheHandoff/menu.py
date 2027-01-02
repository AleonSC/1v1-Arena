"""The picture of the Handoff on its briefing: Menu0.png with the lids down, Menu1.png with them up. GameArt.cs goes from one to the other.

    dotnet run --project ../../Tools/HandoffPoses -- 1      where everything is, first (1: in a square picture)
    python3 menu.py                                         needs what look.py needs

Run the first again without the 1 before drawing anything else with look.py, and ../Den/tv.py covers after this.
"""
from look import *

IN = 0.33                            # how much closer they stand to each other here than in the game
EYE = (0.0, 1.06, -3.35, 1.0, 30.0)  # x, y, z, degrees down, how wide


def closer(S):
    for side, x in zip(S['sides'], (IN, -IN)): side['root'][0] += x
    for c in S['cases']: c['at'][0] += IN if c['at'][0] < 0 else -IN
    for c in S['cases']: c['moth'][0] += IN if c['moth'][0] < 0 else -IN
    return S


if __name__ == '__main__':
    scenes = json.load(open(os.path.join(WORK, 'scenes.json'))); kit.clear(); stage = Stage()
    for i, name in enumerate(('wait', 'sold')):
        path = os.path.join(RES, 'TheHandoff', f'Menu{i}.png'); stage.picture(closer(scenes[name]), path, (1024, 1024), EYE)
        print(os.path.basename(path), os.path.getsize(path) >> 10, 'KB', flush=True)
