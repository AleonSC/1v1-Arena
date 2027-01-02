# Spare Parts: what it looks like

- **Robots, box, workshop:** made by the game itself, in `Assets/Scripts/Scenarios/SpareParts/` (`ScrapRobot.cs`, `ScrapPlace.cs`, with the tools in `ScrapShop.cs`). Nothing to export.
- **Props and crowd:** from [Model-Storage](https://github.com/AleonSC/model-storage), packed into `Resources/SpareParts/Kit.bytes`. To add one, put its name in the lists at the top of `kit.py`, then:

```bash
python3 kit.py <folder of model-storage>
```

- **Shaders:** `Resources/SpareParts/` — `Scrap.cginc` (light, haze, what metal mirrors), `ScrapMetal.shader` (everything solid), `ScrapAir.shader` (sparks, smoke, fire, panes, beams).
- **Pictures without Unity:** `Tools/ScrapPress`, needs what `Tools/ApexPress/draw.js` says. The menu's picture, `Resources/SpareParts/Menu.png`, is one of them:

```bash
node ../../Tools/ScrapPress/press.js menu 1024 1024 0 7 0 1.3 --eye -0.35,0.62,-3.3 --to -0.12,0.62,0 --fov 42
```

After a new menu picture: `python3 ../Den/tv.py covers`.
