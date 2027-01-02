# Wish You Were Here: what it looks like

- **Beach, people, containers:** made by script from the models of the mock-up (`Art/WishYouWereHere/source/`), and packed into `Resources/WishYouWereHere/*.bytes`. What is in there is at the top of `pack.py`. It needs a copy of the Model-Storage repository:

```bash
pip install bpy==5.3.1 numpy scipy pillow
MODEL_STORAGE=/path/to/Model-Storage python3 pack.py
```

- **The water's edge, the tanks and what stands in the way** are in `Assets/Scripts/Scenarios/WishYouWereHere/Sim/Shore.cs` a second time. Move something in one, move it in the other. The edge is in `BeachPoster.shader` too.
- **Shaders:** `BeachPoster.shader` gives everything three flat tones of its colour, and paints the sand and the sea. `BeachPage.shader` puts the sun and its rays behind that, and paper over it.
- **Lettering:** Limelight (Open Font License, next to it in `Resources/Fonts/`).
- **Pictures without Unity:** `Tools/BeachPress`, needs what `Tools/ApexPress/draw.js` says. The menu's picture, `Resources/WishYouWereHere/Menu.png`, is one of them:

```bash
node ../../Tools/BeachPress/press.js menu 1024 1024 0 7 0.5 stage --eye 0,2.5,-9.6 --to 0,1.3,0 --fov 27
```

After a new menu picture: `python3 ../Den/tv.py covers`.
