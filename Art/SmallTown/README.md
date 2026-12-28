# Small Town's models, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/SmallTown/`; Unity reads the files as set in `Assets/Editor/SmallTown/TownImport.cs`.

```
pip install bpy==5.3.1 numpy scipy pillow
```

| Changed | Run | Takes |
|---|---|---|
| The houses, streets, cracks, railway (`town.py`) | `python3 export.py town` | a minute |
| A car, tree, figure, gem, the train (`things.py`) | `python3 export.py props` | seconds |
| The giant's laser, cuffs and magnifying glass, the table and the room (`gear.py`, `room.py`) | `python3 export.py gear room` | seconds |
| The plan of the town (`Town.cs`) | in Unity: **Tools → 1v1 Arena → Write Town Layout For Blender**, then `python3 export.py town props` | |
| The menu picture (`menu.py`) | `python3 menu.py` (`draft` = a rough one in `work/`), then `python3 ../Den/tv.py covers` | a few minutes |

- `python3 look.py street` draws a quick preview into `work/`; the views are listed in it.
- There are no textures: a vertex carries its colour, how much light gets there, and what it is made of (`KINDS` in `bench.py`). `Town.cginc` draws the bricks, tiles, grass and wood, and has the same list.
- The game finds parts by name: every house has its walls and a `Roof` part that the giant lifts off.
- The giant has no arms, only two hands that float: the living room kid's own (`Art/Den`, `DenKid.Loose`), with a `Cuff` from `gear.py`. `TownPeople.cs` puts them on a roof or round the glass's handle. How wide the glass is and which way its handle goes stands in `gear.py` and in `TownPeople.cs`: change both.
- `kids.json` is only for the menu picture: two poses and outfits of the kids from the living room.
- `work/` (not in git) is for previews. Set `TOWN_WORK` to put it elsewhere.
