# Dress Code: what it looks like

- **Mannequins, robes, giants, poses:** made for the mockup (`Mockups/DressCode/`: `rig.js`, `looks.js`, `poses.js`), and packed by `node bake.js` into `Resources/Dress/`. `DressLook.cs` and `DressPoses.cs` read it. `Poses.bytes` is plain text to be changed by hand, and says itself what each word means: only `node bake.js --poses` writes it anew.
- **The robes' colours** are in `Assets/Scripts/Scenarios/Dress/DressLook.cs`, and what hangs from them, and how heavy it is, in `DressCloth.cs`.
- **Shaders:** `Dress.cginc` has the light for all of them. They hand over light rather than colour, and `DressFilm.cs` makes the picture out of it. They read the textures as they are, so `Assets/Editor/Dress/` switches sRGB off for those.
- **The floor is a mirror:** everything is drawn a second time, upside down (`_Flip`), and the glass over it.
- **Lettering:** Saira Condensed and Tektur (Open Font License, next to them in `Resources/Fonts/`).
- **Pictures without Unity:** `Tools/DressPress`, needs what `Tools/ApexPress/draw.js` says. `python3 menu.py` makes the menu's three with it. After that: `python3 ../Den/tv.py covers`
