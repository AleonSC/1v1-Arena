# Nobody's Home: four looks

A mockup for a new game: one of you fills a house with traps, the other breaks in, and then you swap. Nothing of it is in Unity yet, and the name is only a working title.

Each picture shows the same moment: a burglar has just stepped on the toy cars, and the kid upstairs lets the paint can go. The piggy bank is in the attic.

| | |
|---|---|
| ![](pictures/1-dollhouse.jpg) | ![](pictures/2-gingerbread.jpg) |
| ![](pictures/3-crayon.jpg) | ![](pictures/4-lights.jpg) |

- **`1-dollhouse`**: a painted wooden dollhouse at night, with printed wallpaper, peg dolls and lamps that work.
- **`2-gingerbread`**: everything is baked, iced and covered in sweets. Whoever gets hit loses a bite. Health is five gingerbread men, and a used-up one has no head.
- **`3-crayon`**: the whole game is the kid's own plan, in crayon. The notes on it show where your traps are, so only the one who laid them would see those.
- **`4-lights`**: a light display in a front yard, all bulbs on wire. Things move like those signs do, by lighting one shape after the other.

**Asked for:** a home alone game, as a few styles to pick from. One player places traps, the other is the burglar, then you swap, and whoever gets further wins.

**Suggested, all open to change:**
- **Get the piggy bank and get out again.** Reaching the attic is half the way.
- **A minute on the clock and five band-aids.** Out of either, and the break-in is over.
- **Some traps wait** (toy cars, ornaments, glue, a hot doorknob, a rug over a hole). **Others you let go yourself** (paint can, iron), so there's something to do while the other one is in your house.
- **Creep and you see the traps, run and you don't.** There's no time to creep everywhere.

Files: `moment.py` says who stands where, `kit.py` has the boxes, ropes and balls, `house.py` builds the house out of them, and `dollhouse.py` and `gingerbread.py` decide what it's made of. `drawing.py` is the same house as a drawing, which `crayon.py` and `lights.py` start from.

```
pip install bpy==5.3.1 numpy scipy pillow shapely
export NOBODY_WORK=/tmp/nobody
python3 dollhouse.py; python3 gingerbread.py; python3 crayon.py; python3 lights.py   # .5 12 behind it for a quick look
```

The fonts are Lilita One and Gochi Hand (SIL Open Font License, in `fonts/`).
