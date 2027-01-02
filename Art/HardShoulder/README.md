# Hard Shoulder: what it looks like

- **Models:** `python3 pack.py` puts all of them into `Resources/HardShoulder/Models.bytes`; the format is at the top of it. Run it after changing any of these:
    - `people.py`: the driver and the assassin. What takes longest is kept in `$WORK`; delete `hero-game.pkl` or `villain-game.pkl` there after changing one of them
    - `rig.py`: the truck's hood, lamps, tyres, cab and trailer, on top of what the mockup has (`Art/HardShoulder/source/truck.py`)
    - `traffic.py`: the cars
    - `roadside.py`: palms, billboards, what stands on roofs, the bridge
    - Weapons, cones, barriers and signs come from the mockup. Houses and neon are put together in the game (`ShoulderStreet.cs`), their windows in `ShoulderCity.shader`
- **Neon signs, and the font of the subtitles:** `python3 neon.py` draws the signs, and cuts the font down to the letters the subtitles use. Run it after changing a subtitle in `ShoulderHud.cs`: a letter that isn't in the font doesn't show.
- **Icons:** `node icons.js`
- **Shaders:** `Shoulder.cginc` has the light, the haze and the wet for all of them, for both films. `ShoulderFilm.shader` makes a film of it: glare and black bars, or grain.
- **Lettering:** Barlow Condensed, Anton and Noto Sans TC (Open Font License, next to them in `Resources/Fonts/`, and in `source/fonts/`).
- **Pictures without Unity:** `Tools/ShoulderPress`, needs what `Tools/ApexPress/draw.js` says. `python3 menu.py` makes the menu's three with it. After that: `python3 ../Den/tv.py covers`
