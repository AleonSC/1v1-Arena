# Dress Code: what it looks like

- **Mannequins, robes, giants, poses:** made for the mockup (`Art/DressCode/source/`: `rig.js`, `looks.js`, `poses.js`), and packed by `node bake.js` into `Resources/DressCode/`. `DressLook.cs` and `DressPoses.cs` read it. `Poses.bytes` is plain text to be changed by hand, and says itself what each word means: only `node bake.js --poses` writes it anew.
- **How they move** between two poses, walk, run and aim: `DressMotion.cs`. `node ../../Tools/DressPress/press.js` with `smooth` puts a number on every jerk, `strip:heel:0.9:8` shows a move in eight pictures.
- **The robes' colours** are in `Assets/Scripts/Scenarios/DressCode/DressLook.cs`, and what hangs from them, and how heavy it is, in `DressCloth.cs`.
- **Shaders:** `Dress.cginc` has the light for all of them. `DressBones.cginc` puts arms, robes and fingers where they belong; hands are packed in three shapes (fist, claw, open) and blend between them. They hand over light rather than colour, and `DressFilm.cs` makes the picture out of it. They read the textures as they are, so `Assets/Editor/DressCode/` switches sRGB off for those.
- **The floor is a mirror:** everything is drawn a second time, upside down (`_Flip`), and the glass over it.
- **Lettering:** Saira Condensed and Tektur (Open Font License, next to them in `Resources/Fonts/`).
- **Pictures without Unity:** `Tools/DressPress`, needs what `Tools/ApexPress/draw.js` says. `python3 menu.py` makes the menu's three with it. After that: `python3 ../Den/tv.py covers`
