# Hard Shoulder: what it looks like

- **Truck, cars, the two of them, weapons, houses:** made for the mockup (`Mockups/HardShoulder/`: `truck.py`, `cast.py`, `road.py`), and packed with fewer corners into `Resources/Shoulder/Shoulder.bytes`. The format is at the top of `pack.py`. After changing any of it: `python3 pack.py`
- **Neon signs, and the font of the subtitles:** `python3 neon.py` draws the signs, and cuts the font down to the letters the subtitles use. Run it after changing a subtitle in `ShoulderHud.cs`: a letter that isn't in the font doesn't show.
- **Icons:** `node icons.js`
- **Shaders:** `Shoulder.cginc` has the light, the haze and the wet for all of them, for both films. `ShoulderFilm.shader` makes a film of it: glare and black bars, or grain.
- **Lettering:** Barlow Condensed, Anton and Noto Sans TC (Open Font License, next to them in `Resources/Fonts/`).
- **Pictures without Unity:** `Tools/ShoulderPress`, needs what `Tools/ApexPress/draw.js` says. `python3 menu.py` makes the menu's three with it. After that: `python3 ../Den/tv.py covers`
