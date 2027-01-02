# Eye Spy's island, what's hidden on it, and how it's printed

Scripts in plain Python that put the island together from Model-Storage's models and write it to `Assets/Resources/EyeSpy/`. The pictures are printed by a web page that does the same as the game's shaders.

```
pip install numpy pillow bpy==5.3.1      # bpy only to look for hiding places
export MODEL_STORAGE=/path/to/Model-Storage   # the repository, with its large files; ../model-storage if you leave this out
```

| Changed | Run | Takes |
|---|---|---|
| The island (`island.py`), or what stands on it | `python3 build.py`, then `node print.mjs menu` | seconds |
| What there is to find (`things.py`), or the inks (`inks.py`) | `python3 build.py quick`, then `node print.mjs icons` and `menu` | a minute |
| The list's cards, stamps, blots and glass (`marks.py`) | `python3 marks.py` | seconds |
| The menu's picture (`menu()` in `print.html`) | `node print.mjs menu`, then `python3 ../Den/tv.py covers` | a minute |

To see what a player would see: `node print.mjs preview out.png '{"yaw": 20, "pitch": 34, "zoom": 1, "seed": 5}'`. It needs [Playwright](https://playwright.dev) with its Chromium.

- **`World.bytes`** holds everything: 256 colors as amounts of ink, the shapes, what stands where, the things to find and the places to hide them. `build.py` writes it and `Sim/Isle.cs` reads it. Change both together.
- **Four inks** on cream paper: yellow, pink, blue and a dark one. `inks.py` works out how much of each comes nearest to a color of the models. The same four stand in `inks.py`, `print.html`, `SpyPrint.shader` and `SpyLook.cs`.
- **Hiding places** (`spots.py`): level, with room for a thing, seen from some sides but not from all. They go by the island, so run `build.py` without `quick` after changing it.
- **Nothing on the island may look like something on the list.** That's why there are no ducks at the fair.
- **To add a thing:** a line in `things.py` with its name, its model, its size (1 is usual) and how far it leans back, for flat ones. `Icons.png` has room for 120.
- `print.html` and the two shaders do the same thing twice. Change both.
