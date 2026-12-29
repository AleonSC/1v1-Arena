# Moonshadow: the villages, ninja and weapons, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/Moonshadow/`; Unity reads the files as set in `Assets/Editor/Moonshadow/MoonImport.cs`. They build on `kit.py` in `Art/Heist` and `base.py` in `Art/Broadside`.

It is meant to look like a PlayStation game: few triangles, small textures, big dots.

```
pip install bpy==5.3.1 numpy scipy pillow
```

| Changed | Run | Takes |
|---|---|---|
| The first village: a house, the ground, the trees (`village.py`) | `python3 export.py Dojo` (its name) | seconds |
| The lake, gorge, temple or town (`places.py`) | `python3 export.py LakeSide LakeRest` (its names) | seconds |
| A door, lantern, weapon or tool (`things.py`) | `python3 export.py Katana` (its name) | seconds |
| The ninja (`ninja.py`) | `python3 export.py Ninja` | seconds |
| Where something stands (`Sim/VillageLake.cs` and so on) | in Unity: **Tools → 1v1 Arena → Write Moonshadow Villages For Blender**, then `python3 export.py` | a minute |
| A texture (`textures.py`) | `python3 textures.py Kawara` (its name) | seconds |
| The icons (`menu.py`) | `python3 menu.py icons`, or with one name behind it | seconds |
| The menu's picture (`menu.py`) | `python3 menu.py`, or `python3 menu.py draft` for a quick look in `work/` | seconds |

- `work/` (not in git) keeps a `.blend` of every model, to open in Blender. `look.py` and `menu.py` need them, so run `export.py` first. Set `MOON_WORK` to put it elsewhere.
- **What is seen is built round what is stood on.** `village.json` and `village-*.json` are written from the villages in `Sim/`; never move a house by hand.
- **Lake, Gorge, Temple and Town come in parts:** `Earth`, `Side` (half of what stands there: the game puts it in twice, half a turn round the middle), `Rest` (what is there only once) and `Trees`. `MoonPlace.cs` says which models a village has, and its water, snow and sound.
- Every mesh is named `Part_Material`. `base.py` and `MoonLook.cs` have the same table of materials. Doors, lanterns and tools are put in their places by `MoonVillage.cs`, not here.
- Colour is in the vertices, and their alpha is how open a spot is to the sky. Textures lie round mid grey, so that colours come out as they were picked.
- **Textures** are 64 x 64 dots in 16 colours; how many metres each covers is in `base.py`. Never smooth them. Leaves, railings and paper have holes: alpha is all or nothing. `Leaf.png` holds four kinds: pine, cherry, bamboo, grass.
- **Few corners:** `base.py` leaves out bevels and gives round things few sides. Trees and bamboo are flat cards.
- **The ninja** is first made in detail, then `shrink` (`ninja.py`) puts a skin of under 1000 triangles round it and paints `Skin.png` with whatever most of the detail under each dot was. Nothing thinner than some 3 cm shows up, so cords and laces are in the colour of their cloth; the strip with its eyes is painted by rule (`face`). Alpha there means: in the player's colour.
- **The screen:** `MoonScreen.cs` tells the shaders how large a dot is; `Moon.cginc` moves corners onto whole dots (`MoonSnap`) and bends textures a little (`MoonFlat`); `MoonScreen.shader` makes 32 shades of each colour out of the picture.
- Lanterns are not baked: `Moon.cginc` works out their light and every shadow in it while you play. A room's walls have to be straight and stand on whole metres.
- The ninja has 24 bones and no armature: sixteen, and one between two of them at each shoulder, elbow, hip and knee. The joints are in `ninja.py` and in `MoonBody.cs`; change both.
- To see how it moves without Unity: `dotnet run` in `Tools/MoonPoses` plays bits of the game, then `python3 poses.py LightKatana Dodge` draws them in `work/`, a picture every few hundredths of a second.
- `poses.json` has a few poses out of the game, for the menu's picture and the icons.
- Faces must point outwards: Blender shows both sides, the game only one.
- `python3 look.py Dojo+Earth 2 1.7 8  9 1.5 11  out.png day` draws a quick preview: from where, towards where. `python3 look.py Lake 40 18 -20  0 0 3  out.png` shows a whole village, with its doors and lanterns (`draft`: smaller).
