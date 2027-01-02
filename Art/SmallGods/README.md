# Small Gods' hallway and the two who sit in it

Scripts for Blender's own Python. They write straight into `Assets/Resources/SmallGods/`; Unity reads the files as set in `Assets/Editor/SmallGods/GodsImport.cs`.

```
pip install bpy==5.3.1 numpy scipy pillow
export MODEL_STORAGE=/path/to/Model-Storage   # the repository, with its large files; ../model-storage if you leave this out
```

| Changed | Run | Takes |
|---|---|---|
| A picture on something (`textures.py`), or a face (`faces.py`) | `python3 textures.py` | seconds |
| The hallway, the table and its light (`room.py`) | `python3 room.py` | seconds |
| The gods, their hands, the spoon, the bulb, the cloud, the goose (`gods.py`) | `python3 gods.py` | seconds |

- **It should look like a console from 1998:** few triangles, tiny pictures without filtering, light in the corners only, and corners that jump from pixel to pixel. The last bit is done by `Gods.cginc` and `GodsFilm.shader`, so leave the models clean.
- **Every mesh is named after its picture:** `Room_Wall` uses `Wall.png`, `Flat0_Skin` uses `Skin.png`. A corner's color is its light. Its alpha is 0 where it shines by itself.
- **Faces** are drawn as a height map and seen from the front. Each has four looks side by side (calm, shut, oh, upset), and `GodsBody.cs` picks one.
- **The planets, their houses and people** aren't here: `GodsWorld.cs` builds them while you play, with the pictures in `World.png`.
- **The hallway gets longer** during a round: `Gods.cginc` stretches everything that is far from the table.
- **From Model-Storage:** the goose.
- **The menu's picture** is the game itself, drawn with its own shaders: `Menu0.png` the hallway and the god across the table, `Menu1.png` their planet, `Menu2.png` your own hand. The last two are see-through. To replace them, use any square pictures with those names, then run `python3 ../Den/tv.py covers`.
- `work/` (not in git) is for trying things out.
