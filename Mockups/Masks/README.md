# Masks for the wardrobe

Twelve masks on the living room's kids. **All of them are in the game**, at the end of the wardrobe's hats. The models are in [`Art/Den/masks.py`](../../Art/Den/masks.py); this folder only makes pictures of them.

![](pictures/1-masks.jpg)

**A mask is a head, not something on one.** While it's on, their own head, hair, face, hat and glasses aren't drawn at all, so nothing can poke through. Its neck is their own neck, spot for spot, and bends the same way, so it fits every collar and hood.

- `1-masks`: all of them. `2-room`: at home. `3-moves`: in poses out of the game. `4-behind`: where they meet the clothes.

```
pip install bpy==5.3.1 numpy scipy pillow xatlas
cd ../../Tools/KidPoses && dotnet run && cd -    # once: the poses
./run.sh                                         # all the pictures, some minutes
```

## How they behave

- **Hands** stay out of a mask in all of the game's 1,056 poses, by going round it a little further out: `Stance.Mask.cs`. What they hold comes along.
- **Faces:** a mask doesn't blink, smile or scowl. The TV's screen could do it instead.
- **To check them** after a change: `python3 maskcheck.py` in `Art/Den`.
