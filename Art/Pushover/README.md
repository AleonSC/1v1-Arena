# Pushover's machine, statue, coins and paintings

Python makes them all and writes straight into `Assets/Resources/Pushover/`; Unity reads the pictures as set in `Assets/Editor/Pushover/PushImport.cs`. Nothing comes from elsewhere.

```
pip install bpy==5.1.0 numpy scipy scikit-image pillow skia-python moderngl
sudo apt install glslang-tools spirv-cross
```

| Changed | Run | Takes |
|---|---|---|
| The machine, coin, ram, gate or chute (`models.py`) | `python3 models.py` | seconds |
| The statue (`statue.py`) | `python3 models.py statue` | half a minute |
| A painting, the coin's faces or the icons (`pictures.py`) | `python3 pictures.py` and which: `panels table sign coin icons` | seconds |
| The menu's picture (`menu.py`) | see below | seconds |

The menu's picture is the game itself, drawn without Unity by its own shaders. That is also the quickest way to see what a change to a shader or a model looks like:

```
dotnet run --project ../../Tools/PushFrames -c Release -- 7 14 work/game.bin
python3 look.py work/game.bin work/out.png 60,130 end
python3 menu.py
```

After a new menu picture, run `python3 Art/Den/tv.py covers` for the one on the TV.

- `work/` (not in git) keeps what's in between. Set `PUSH_WORK` to put it elsewhere.
- **All models are in one file,** `Models.bytes`: `mesh.py` writes it and `PushLook.cs` reads it. A corner knows its colour, how open to the light it is, and how smooth and metallic it is, how much it glows, and whether it takes the player's colour.
- **The statue is a formula:** `statue.py` says for any spot how far it is from the surface. It has a face on both sides, so that both of you see one.
- **Sizes** that matter to the game are at the top of `models.py` and have to match `Sim/Rules.cs`: the table, the ram, the gate. The statue has to fit `StatueR`, `StatueBody` and `StatueHigh`.
- `Coin.png` has no colours in it but slopes: which way the coin's face looks (red, green), how deep a spot lies (blue). The colour of the metal comes from `PushView.cs`.
- `look.py` does only roughly what Unity and `PostFx` do. If you change the shaders' light, look at it in Unity too.
- If you move the eye in `menu.py`, `Teetering` in `Core/GameArt.cs` has to know where the rubies are now.
