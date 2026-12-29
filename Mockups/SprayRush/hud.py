"""What the game writes on the screen, in each look's own hand."""
from base import *


def put(im, xy, text, f, fill, anchor='mm', stroke=0, edge=None, angle=0, shadow=None):
    """Lettering, turned if need be. xy, sizes: in the picture's own pixels."""
    w, h = int(f.getlength(text)) + 4 * stroke + 40, int(f.size * 1.8) + 4 * stroke
    q = Image.new('RGBA', (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(q)
    if shadow: d.text((w / 2 + shadow[0], h / 2 + shadow[1]), text, font=f, fill=shadow[2], anchor='mm', stroke_width=stroke, stroke_fill=shadow[2])
    d.text((w / 2, h / 2), text, font=f, fill=fill, anchor='mm', stroke_width=stroke, stroke_fill=edge)
    if angle: q = q.rotate(angle, Image.BICUBIC, expand=True)
    n = f.getlength(text) / 2; x = xy[0] + (n if anchor[0] == 'l' else -n if anchor[0] == 'r' else 0); im.alpha_composite(q, (int(x - q.width / 2), int(xy[1] - q.height / 2))); return n * 2


def layer(im): return Image.new('RGBA', im.size, (0, 0, 0, 0))


def smoothed(im, fn, over=2):
    """Draw shapes larger, then shrink them, so that edges are soft."""
    q = Image.new('RGBA', (im.width * over, im.height * over), (0, 0, 0, 0)); fn(ImageDraw.Draw(q), over); im.alpha_composite(q.resize(im.size, Image.LANCZOS))
