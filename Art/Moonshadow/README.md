# Moonshadow: the village, ninja and weapons, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/Moonshadow/`; Unity reads the files as set in `Assets/Editor/Moonshadow/MoonImport.cs`. They share `kit.py` with `Art/Heist` and timber with `Art/Broadside`.

```
pip install bpy==5.3.1 numpy scipy pillow
```

| Changed | Run | Takes |
|---|---|---|
| A house, the ground, the trees (`village.py`) | `python3 export.py Dojo` (its name) | seconds |
| A door, lantern, weapon or tool (`things.py`) | `python3 export.py Katana` (its name) | seconds |
| The ninja (`ninja.py`) | `python3 export.py Ninja` | seconds |
| Where something stands (`Village.cs`) | in Unity: **Tools → 1v1 Arena → Write Moonshadow Village For Blender**, then `python3 export.py` | a minute |
| Roof tiles, tatami, thatch, earth (`textures.py`) | `python3 textures.py Kawara` (its name) | seconds |
| The icons (`menu.py`) | `python3 menu.py icons`, or with one name behind it | a minute |
| The menu's picture (`menu.py`) | `python3 menu.py`, or `python3 menu.py draft` for a quick look in `work/` | minutes |

- `work/` (not in git) keeps a `.blend` of every model, to open in Blender. `look.py` and `menu.py` need them, so run `export.py` first. Set `MOON_WORK` to put it elsewhere.
- **What is seen is built round what is stood on.** `village.json` is written from `Village.cs`; never move a house by hand.
- Every mesh is named `Part_Material`. `base.py` and `MoonLook.cs` have the same table of materials. Doors, lanterns and tools are put in their places by `MoonVillage.cs`, not here.
- Colour is in the vertices, and their alpha is how open a spot is to the sky. Textures lie round mid grey, so that colours come out as they were picked.
- Lanterns are not baked: `Moon.cginc` works out their light and every shadow in it while you play. A room's walls have to be straight and stand on whole metres.
- The ninja has 24 bones and no armature: sixteen, and one between two of them at each shoulder, elbow, hip and knee. The joints are in `ninja.py` and in `MoonBody.cs`; change both.
- To see how it moves without Unity: `dotnet run` in `Tools/MoonPoses` plays bits of the game, then `python3 poses.py LightKatana Dodge` draws them in `work/`, a picture every few hundredths of a second.
- `poses.json` has a few poses out of the game, for the menu's picture and the icons.
- Faces must point outwards: Blender shows both sides, the game only one.
- `python3 look.py Dojo+Earth 2 1.7 8  9 1.5 11  out.png day` draws a quick preview: from where, towards where.
