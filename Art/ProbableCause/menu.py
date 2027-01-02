"""The menu's picture: the driver points at nothing at all, the officer falls for it, and the package is on its way.
A moment out of a real round, drawn by the game's own shaders (Tools/CauseFrames), in pictures from the same eye so that GameArt.cs can move
them by themselves: Menu0 what's behind, Menu1 the car with its driver, Menu2 the officer, Menu3 and Menu4 what's behind in the red and in the blue.
python menu.py [seed] [seconds] [eye x y z] [at x y z] [angle]; draft in front of that writes into work/ instead."""
import os, subprocess, sys

HERE = os.path.dirname(os.path.abspath(__file__)); TOOL = os.path.join(HERE, '..', '..', 'Tools', 'CauseFrames')
MOMENT = ['3', '38.4']  # another seed or second: dotnet run -- list [seed] says what happens when, "LookThere" is what this is

if __name__ == '__main__':
    asked = sys.argv[1:]; draft = asked[:1] == ['draft']; asked = asked[draft:] or MOMENT
    out = os.path.join(HERE, 'work', 'menu') if draft else os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'ProbableCause')
    for run in ([sys.executable, 'models.py'], ['dotnet', 'run', '--', 'menu', *asked], [sys.executable, 'see.py', 'menu', os.path.abspath(out)]): subprocess.run(run, cwd=TOOL, check=True)
