# Last Two Standing: what it looks like

- **Soldiers, weapons, wrecks, textures:** made for the mockup (`Art/LastTwoStanding/source/`: `make_models.py`, `make_textures.py`), and packed from its `art_data.js` into `Resources/LastTwoStanding/`. The medkit is made in `pack.py`, and the format is at its top. After changing either: `python3 pack.py`
- **Icons of the kit:** `python3 icons.py` draws them with the mockup's own view, into `Resources/LastTwoStanding/Icons/`.
- **The street** is in `Assets/Scripts/Scenarios/LastTwoStanding/Sim/Street.cs`: what stands there, stops bullets and can be climbed. `StandingStreet.cs` builds what there is to see from it.
- **Shaders:** `Standing.cginc` has the light, the haze and the film for all of them. They read the textures as they are, so `Assets/Editor/LastTwoStanding/` switches sRGB off for those.
- **Lettering:** Saira Condensed and Saira Stencil One (Open Font License, next to them in `Resources/Fonts/`).
- **Pictures without Unity:** `Tools/StandingPress`, needs what `Tools/ApexPress/draw.js` says. `python3 menu.py` makes the menu's three with it. After that: `python3 ../Den/tv.py covers`
