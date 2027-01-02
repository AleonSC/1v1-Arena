"""Takes the menu's picture of Split the Party: six moments of the dragon's breath, as Resources/SplitTheParty/Menu0 to Menu5.png. README.md says more.

    python3 Art/SplitTheParty/menu.py
"""
import os, subprocess
from PIL import Image
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../..')
moments = ['Blast', 'Blast+0.12', 'Blast+0.24', 'Blast+0.38', 'Blast+0.54', 'Blast+0.72']
subprocess.run(['node', 'Tools/SplitPress/press.js', 'menu', '768', '768', '-1', '4', *moments, '--eye', '3.2,8.5,-10.5', '--to', '3.6,1.1,1.6', '--fov', '42'],
               cwd=ROOT, check=True, env={**os.environ, 'ROOM': '3', 'PARTY': 'rogue,cleric,ranger', 'RIVAL': '1'})
for i, name in enumerate(moments):
    Image.open(os.path.join(ROOT, f'Tools/SplitPress/out/menu/{name}.png')).convert('RGB').resize((600, 600), Image.LANCZOS).save(os.path.join(ROOT, f'Assets/Resources/SplitTheParty/Menu{i}.png'), optimize=True)
