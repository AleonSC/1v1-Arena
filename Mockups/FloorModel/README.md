# Floor Model: four looks

A mockup for a new game, one against one: a furniture showroom at night. One of you is a piece of furniture on two legs and wants to get to the exit; the other is the guard with a torch, who has to notice what has moved. Stand still in the light and you're only a chair. Nothing of it is in Unity yet. Each picture shows the same moment.

- **`1-manual`**: the wordless instructions in a flat-pack box, seen from a corner. Black lines, blue is you, yellow is the torch.
- **`2-inlay`**: a picture made of wood veneer. The torch turns dark woods into pale ones.
- **`3-catalogue`**: a page of a 1974 furniture catalogue, badly printed.
- **`4-glass`**: stained glass. The torch is what lights it up.

Ideas in the pictures that are open to change: the wingback chair, the gap it left in its row, arrows on the floor, the clock and the distances. Only the first look sees the whole floor; the others are from behind you.

```
pip install bpy==5.3.1 numpy scipy pillow scikit-image OpenEXR
export FLOOR_WORK=/tmp/floormodel
for v in view iso walk still; do python3 looks.py data $v 2 4; done    # 1 instead of 2 for a quick look
python3 looks.py photo view 1 40                                       # the catalogue's photograph; .5 16 is quick
python3 press.py manual panels inlay page glass                        # wood, glass, ink and print
node shot.js /tmp/floormodel                                           # the words on top, into pictures/
```

`store.py` has the furniture and the two players (shapes from `../MoonRace/kit.py`), `photo.py` the 1974 cloth and light, `hud.html` the words. The fonts (Caprasimo, Federo, Limelight, Hanken Grotesk) are from Google Fonts under the SIL Open Font License.
