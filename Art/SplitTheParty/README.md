# Split the Party: what it looks like

- **Figures, furniture, dice and the dragon** are those of the mock-up (`Art/SplitTheParty/source/minis.py` sculpts them). `pack.py` puts them into `Resources/SplitTheParty/Split.bytes`, with the letters for the HUD and the numbers on the die; what is in there is at its top:

```bash
pip install numpy scipy pillow fonttools brotli
python3 pack.py
```

- **Paint** isn't in the models: the colours are in `SplitLook.cs`. Floors, walls and ledges are built by `SplitBoard.cs` from the rooms in `Sim/Room.cs`.
- **How they move** isn't either: a hand picks them up, so `SplitFigure.cs` only tilts, lifts and turns them.
- **Faces and icons:** `node pictures.js` takes them from the mock-up.
- **Shaders:** `SplitTable.shader` paints everything solid, by candlelight. `SplitGlow.shader` has rings, flames, smoke, sparks and jelly.
- **Lettering:** Grenze and Grenze Gotisch (Open Font License, next to them in `Resources/Fonts/`).
- **The menu's picture** is the dragon's breath, six moments one after the other: `python3 menu.py`. It takes them with `Tools/SplitPress`, which needs what `Tools/ApexPress/draw.js` says. Afterwards: `python3 ../Den/tv.py covers`.
