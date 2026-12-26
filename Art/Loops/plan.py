"""The ship's plan, read from Assets/Scripts/Scenarios/Loops/Sim/Deck.cs, so that nothing is written down twice."""
import os, re
_deck = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Scripts', 'Scenarios', 'Loops', 'Sim', 'Deck.cs'), encoding='utf-8').read()
_rules = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Scripts', 'Scenarios', 'Loops', 'Sim', 'Rules.cs'), encoding='utf-8').read()
P = {n: float(v) for line in re.findall(r'public const float ([^;]+);', _deck + _rules) for n, v in re.findall(r'(\w+) = (-?[\d.]+)f', line)}
globals().update(P)
SIDES = (-1, 1)
# The corridor's cross-section, from the floor up on the right: floor, where the walls are furthest out, ceiling
EDGE, WIDE, TOP = (3.2, 0.0), (4.0, 1.72), (2.5, 3.75)
HEX = [(-EDGE[0], EDGE[1]), (-WIDE[0], WIDE[1]), (-TOP[0], TOP[1]), TOP, WIDE, EDGE]
RED, BLUE = '#d8352a', '#2b62d9'
