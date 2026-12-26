# Again's ship and everybody on it

Scripts for Blender's own Python. They write straight into `Assets/Resources/Loops/`; Unity reads the files as set in `Assets/Editor/Loops/LoopsImport.cs`.

```
pip install bpy==5.3.1 numpy scipy pillow xatlas
```

| Changed | Run | Takes |
|---|---|---|
| A sign, a poster, the strokes of the brush, the numbers on their backs (`signs.py`) | `python3 signs.py` | seconds |
| Something that moves (`things.py`) | `python3 things.py` | seconds |
| The suit, or the pencil lines (`suit.py`) | `python3 suit.py` | a minute |
| A color on the ship (`ship.py`) | `python3 light.py build` | seconds |
| Its shape, or a lamp | `python3 light.py build`, then `bake 0`, `bake 1`, `bake 2`, then `pack` | 20 minutes |

- **It should look like a frame from a cartoon:** plain shapes, few colors, a line of ink on every edge that matters. No textures, no gloss. Strokes, steps of light and paper are done while you play, by the shaders.
- **Where things are** comes from `Deck.cs` (`plan.py` reads it), so the rules and the picture can't disagree.
- **Colors sit in the corners** of the triangles. Their alpha says what's special: 0 shines by itself, 0.5 is round and gets its outline from the shader.
- **Lines aren't in the models:** Unity would throw loose lines away. They are in `ShipInk.bytes`, `ThingsInk.bytes` and `Pencil.bytes`, and `LoopsLook.cs` turns them into strokes.
- **`Light.png`** is the light on the ship, baked once, as the square root of a fifth of it.
- **The suit** bends in the shader. `Figure.cs` knows the same 15 bones by their numbers, so change both.
- **The menu's picture** is the game itself, drawn with its own shaders: `Menu0.png` the ship, `Menu1.png` whoever they were, `Menu2.png` who they are. The last two are see-through. To replace them, use any square pictures with those names, then run `python3 ../Den/tv.py covers`.
- `work/` (not in git) is for whatever comes up in between.
