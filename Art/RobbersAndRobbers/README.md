# Robbers and Robbers: what it looks like

- **House, garden, people, loot, cut paper:** made by script from the models of the mock-up (`Art/RobbersAndRobbers/source/house.py`), and packed into `Resources/RobbersAndRobbers/*.bytes`. What is in there is at the top of `pack.py`:

```bash
pip install bpy==5.3.1 numpy scipy pillow
python3 pack.py
```

- **Walls and furniture** are in `Assets/Scripts/Scenarios/RobbersAndRobbers/Sim/House.cs` a second time, as what you bump into and can't see through. Move something in one, move it in the other.
- **Shaders:** `RobbersInk.shader` writes down for every dot which colour it has, whether it's seen, whose light falls on it and what it belongs to. `RobbersPage.shader` paints that: gouache, violet where you can't see, and the ink line.
- **Lettering:** Fontdiner Swanky (Apache licence, next to it in `Resources/Fonts/`).
- **Pictures without Unity:** `Tools/RobbersPress`, needs what `Tools/ApexPress/draw.js` says. The menu's picture, `Resources/RobbersAndRobbers/Menu.png`, is one of them:

```bash
node ../../Tools/RobbersPress/press.js menu 1024 1024 0 7 0.5 stage --eye -7,48.54,-34.7 --to -7,0.6,0.4 --fov 6.5 --shade 14
```

After a new menu picture: `python3 ../Den/tv.py covers`.
