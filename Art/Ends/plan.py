"""The station's plan, in Unity's metres: x to the right, y up, z ahead. Sim/Station.cs has the same numbers, and a test compares them
with slots.txt, which this writes: python3 plan.py
"""
import os
HALF = 1.45
NEAR = 1.6
FAR = 2
END = 8.2
HATCH = 0.8
BAY = 1.1
BAY_END = 3.2
CORD = 2.5

GALLEY, NODE, LAB, CARGO, CUPOLA = 'Galley', 'Node', 'Lab', 'Cargo', 'Cupola'
WAYS = {GALLEY: (0, 0, -1), LAB: (0, 0, 1), CARGO: (1, 0, 0), CUPOLA: (-1, 0, 0)}

ON = HALF - 0.02


def lay():
    out = []
    for s, room in ((-1, GALLEY), (1, LAB)):
        out += [('Item', room, (-ON, 0.50, s * 3.2), (1, 0, 0), (0, 1, 0)), ('Item', room, (-ON, -0.45, s * 6.3), (1, 0, 0), (0, 1, 0)),
                ('Item', room, (ON, 0.45, s * 4.7), (-1, 0, 0), (0, 1, 0)), ('Item', room, (ON, -0.50, s * 7.2), (-1, 0, 0), (0, 1, 0)),
                ('Item', room, (0.45, ON, s * 5.6), (0, -1, 0), (0, 0, s)), ('Item', room, (-0.45, -ON, s * 4.0), (0, 1, 0), (0, 0, s))]
    out += [('Plug', NODE, (-0.75 + 0.5 * i, HALF, 0.55), (0, -1, 0), (0, 0, 1)) for i in range(4)]
    out += [('Plug', LAB, (-0.75 + 0.5 * i, 0.55, END), (0, 0, -1), (0, 1, 0)) for i in range(4)]
    out += [('Bag', CARGO, (3.3 + 1.75 * i, 0, s * (HALF + 0.06)), (0, 0, -s), (0, 1, 0)) for s in (-1, 1) for i in range(3)]
    return out


SLOTS = lay()
ROOTS = [(-0.5 + 0.5 * i, HALF, -0.75) for i in range(3)] + [(-0.5 + 0.5 * i, -0.75, END) for i in range(3)]


def number(v):
    return f'{v + 0.0:.4f}'.rstrip('0').rstrip('.').replace('-0', '0') if abs(v) < 5e-5 else f'{v:.4f}'.rstrip('0').rstrip('.')


if __name__ == '__main__':
    say = lambda p: ' '.join(number(v) for v in p)
    with open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'slots.txt'), 'w', newline='\n') as f:
        f.write('\n'.join([f'{k} {r} {say(p)} {say(o)} {say(u)}' for k, r, p, o, u in SLOTS] + [f'Root {say(p)}' for p in ROOTS]) + '\n')
