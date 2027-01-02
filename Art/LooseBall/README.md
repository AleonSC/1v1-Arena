# Loose Ball: what it looks like

- **Giants, stadium, crowd, ball:** made by script. `man.py` is one giant (five haircuts on the same body, with its bones), `place.py` everything round him. `pack.py` packs both into `Resources/LooseBall/Giants.bytes`, and says at its top what is in there:

```bash
pip install numpy scipy scikit-image pillow fast-simplification
python3 pack.py
```

- **Shaders,** in `Resources/LooseBall/`: `GiantsAir.cginc` is the light and the mist, `GiantsPitch.cginc` where the mud, puddles and lines are. `GiantsMan` draws the men (shirts, numbers, dirt), `GiantsGhost` those who stand in the way, `GiantsTurf` and `GiantsGrass` the pitch and the orange lines, `GiantsPlace` the stadium, `GiantsFx` rain and sparks.
- **How they move** isn't in there: `GiantsBody.cs` works it out.
- **Lettering:** Barlow Condensed (Open Font License), licence next to it in `Resources/Fonts/`. The big sign has letters of its own, in `GiantsSign.cs`.
- **Pictures without Unity:** `Tools/GiantsPress`, needs what `Tools/ApexPress/draw.js` says. The menu's picture, `Resources/LooseBall/Menu.png`, is one of them:

```bash
node ../../Tools/GiantsPress/press.js menu 1024 1024 0 5 0.5 stage --eye -1.5,4,-23 --to 1,5.2,0 --fov 44
```

After a new menu picture: `python3 ../Den/tv.py covers`.
