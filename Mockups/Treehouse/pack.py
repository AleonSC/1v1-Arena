"""The pictures from work/ into pictures/."""
import os
from PIL import Image
W = os.environ.get('DEN_WORK', 'work'); os.makedirs('pictures', exist_ok=True)
for g in ('now', 'fort', 'ship', 'cabin'):
    for v in ('yard', 'close', 'inside', 'game', 'under'):
        if os.path.exists(f := f'{W}/{g}-{v}.png'): Image.open(f).convert('RGB').save(f'pictures/{g}-{v}.jpg', quality=88, optimize=True)
