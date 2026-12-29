# Outlines in the lobby

A mock-up to pick from: what you can use in the living room gets an outline. Number 1 in gold was picked and is in the game: `Core/Den/DenOutline.cs`, `DenRoom.Outline` and `Resources/Den/DenOutline.shader`. Open `index.html`.

| | When there's an outline |
|---|---|
| ![](pictures/reach.jpg) | **1. In reach only:** just what you're at or pointing at |
| ![](pictures/nearby.jpg) | **2. Nearby:** it fades in as you come close, boldest in reach |
| ![](pictures/everything.jpg) | **3. Everything:** always, boldest in reach |

The room is the game's own, with its models and shaders. Remake it with `python3 frames.py 0 1` (two minutes) and `python3 pack.py`. It needs what `Art/Den/ingame.py` needs, and the poses of `Tools/KidPoses`.

- `shoot.py`: which parts of the room belong to which thing. The bar stools, the light switch, the phone, the boombox and the sliding door are baked into larger parts, so they're cut out by a box.
- `page.html`: the page without its pictures, with the shader that draws the outline.
- What's in reach goes by `Guest.Near` and `Floor.cs`.
