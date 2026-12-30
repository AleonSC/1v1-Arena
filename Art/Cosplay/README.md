# Say Cheese's hall, its crowd, and the light in there

Scripts in plain Python that put the hall and the people together from Model-Storage's models, work out the light and write it all to `Assets/Resources/Cosplay/`. A web page draws it with the game's own light, so you can see it without Unity.

```
pip install numpy pillow scipy trimesh embreex fast_simplification meshoptimizer
export MODEL_STORAGE=/path/to/Model-Storage   # the repository, with its large files; ../model-storage if you leave this out
```

| Changed | Run | Takes |
|---|---|---|
| The hall or its signs (`hall.py`), or its lamps (`Light` in `build.py`) | `python3 build.py`, then `node see.mjs pictures` | 3 minutes |
| The costumes or the visitors (`folk.py`) | `python3 build.py people`, then `node see.mjs pictures` | 2 minutes |
| The phone, the icons, the menu's pictures (`see.html`) | `node see.mjs pictures`, then `python3 ../Den/tv.py covers` | a minute |

To see the crowd move: `node see.mjs film out.mp4 '{"yaw":-4,"pitch":-21,"tall":9}' 3 4`, the last two being which crowd and how many seconds. It needs ffmpeg as well as what's below.

To see a round: `node see.mjs moment out.png start,focus,found,wrong,called 3`. The number picks the crowd. It needs [Playwright](https://playwright.dev) with its Chromium, and .NET: `Tools/ConPress` plays the real rules up to that moment, and the page draws what the HUD would. It should look like `Mockups/ConSpy/pictures/1-real.jpg`.

- **`World.bytes`** holds everything: colors, people at four distances, the hall, the signs and where people can stand. `build.py` writes it; `Sim/Venue.cs` and `see.html` read it. Change all three together.
- **The light is worked out beforehand.** Every corner of the hall has how much falls on it, `Floor.png` has it for the floor, and every spot has how much there is and from where. People have how much of that reaches each corner of them with others around.
- **`Cosplay.cginc`** turns light into the picture. The game's three shaders and `see.html` both use it as it is, so keep to what HLSL and GLSL have in common: no `mul`, no casts, and decimals everywhere.
- **The crowd moves by itself.** Where people walk is in `Sim/Walks.cs`, in the hall's own metres: if something in `hall.py` ends up in their way, the tests say where. Those who don't walk turn and shift about: `Sim/Life.cs`.
- **Nobody has bones.** `Stride` in `Cosplay.cginc` moves the legs and arms of the finished shapes. `arms.py` finds the arms that hang down; `build.py` runs it at the end.
- **People have ten heads and ten bodies**, which makes a hundred costumes. To add one, add it to `HEADS` or `BODIES` in `folk.py`.
- `work/` is only there to be quick the next time. It isn't in the repository.
