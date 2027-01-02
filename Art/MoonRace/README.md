# Moon Race: what it looks like

- **Landers, children, room, samples:** made by script from the models of the mock-up (`Art/MoonRace/source/`), and packed into `Resources/MoonRace/Lunar.bytes`. What is in there is at the top of `pack.py`:

```bash
pip install bpy==5.3.1 numpy
python3 pack.py
```

- **The ground** isn't in there: the game makes it from `Assets/Scripts/Scenarios/MoonRace/Sim/Luna.cs`, which the rules walk on as well.
- **Shaders:** `LunarCard.shader` is cardboard, foil, tape, sheet, wool and fairy lights, and draws the rings onto the ground. `LunarFire.shader` is the tissue paper that comes out of an engine.
- **Lettering:** Permanent Marker (Apache License) and Gochi Hand (Open Font License), licences next to them in `Resources/Fonts/`. Tape, plates and paper of the HUD are drawn by `LunarPaper.cs`.
- **Pictures without Unity:** `Tools/LunarPress`, needs what `Tools/ApexPress/draw.js` says. The menu's picture, `Resources/MoonRace/Menu.png`, is one of them:

```bash
node ../../Tools/LunarPress/press.js menu 1024 1024 0 5 0.5 stage --eye -4.6,2.6,-10.2 --to -14.6,4.4,-2.2 --fov 44
```

After a new menu picture: `python3 ../Den/tv.py covers`.
