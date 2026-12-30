"""From work/ into the page: pictures/ and play/."""
import os
from PIL import Image, ImageFilter
W = os.environ.get('DEN_WORK', 'work'); os.makedirs('pictures', exist_ok=True); os.makedirs('play', exist_ok=True)
for g in ('now', 'work', 'band', 'hall'):
    for v in ('kitchen', 'inside', 'back', 'plan'):
        if os.path.exists(f := f'{W}/{g}-{v}.png'): Image.open(f).convert('RGB').save(f'pictures/{g}-{v}.jpg', quality=88)
    for v in ('around', 'top', 'sides', 'lamp'):
        if os.path.exists(f := f'{W}/{g}-{v}.png'):
            im = Image.open(f).convert('RGB'); (im.filter(ImageFilter.MedianFilter(3)) if v in ('sides', 'lamp') else im).save(f'play/{g}-{v}.jpg', quality=86)
