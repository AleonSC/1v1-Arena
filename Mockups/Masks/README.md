# Masks for the wardrobe

Twelve masks on the living room's kids. **Nothing here is in the game yet.**

![](pictures/1-masks.jpg)

**A mask is a head, not something on one.** While it's on, their own head, hair, face, hat and glasses aren't drawn at all, so nothing can poke through. Its neck is their own neck, spot for spot, and bends the same way, so it fits every collar and hood.

- `1-masks`: all of them. `2-room`: at home. `3-moves`: in poses out of the game. `4-behind`: where they meet the clothes.
- `masks.py` has the masks, made with the tools of `Art/Den`. `parts()` in `pictures.py` is the rule for what's left out.
- `python3 check.py` looks for anything that still goes through, in every pose the game has.

```
pip install bpy==5.3.1 numpy scipy pillow xatlas
cd ../../Tools/KidPoses && dotnet run && cd -    # once: the poses
./run.sh                                         # all the pictures, some minutes
```

## Before they go in

- **Hands:** a mask is bigger than a head, so in up to 46 of the 1,056 poses a hand goes over 12 mm into one: facepalms, the moonwalk, eating and leaning over a board game. The horse's muzzle is the worst (69 mm). `Stance` has to keep hands further out while a mask is on.
- **Collars:** none goes much deeper into a collar than their own head already does (about 15 mm more at most, crawling).
- **Faces:** a mask doesn't blink, smile or scowl. The TV's screen could do it instead.
- **Triangles:** 5,000 to 48,000 each here. The burger and the gorilla need fewer.
- **Wardrobe:** outfits are saved and sent by number, one for each kind of thing. As new items at the end of `Hat`, masks need no change to either.
