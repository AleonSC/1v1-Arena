# A treehouse for the backyard

Three to pick from. Each stands where the yard's tree is now, in the corner past the patio, and the string lights end at it.

| | What it is |
|---|---|
| ![](pictures/now-yard.jpg) | **Today:** the tree with the tire swing |
| ![](pictures/fort-close.jpg) | **1. Clubhouse:** scrap boards and tin, rope ladder up, slide down, soda hatch, tire swing |
| ![](pictures/ship-close.jpg) | **2. Pirate ship:** a hull in the branches, cargo net up, plank, two cannons, crow's nest, a lawn flamingo for a figurehead |
| ![](pictures/cabin-close.jpg) | **3. Cabin:** spiral stairs round the trunk, porch with a telescope, wood stove, window seat. No posts: beams on the trunk and ropes from the branches carry it, so the lawn under it stays clear (1.9 m high, with the props close to the trunk) |
| ![](pictures/cabin-under.jpg) | The cabin from underneath |

`index.html` turns each of them round in 3D, lets you look about inside, and has pictures of each. It also works when it's opened as a file.

- `fort.py`, `ship.py` and `cabin.py` are the models, each in its own measures: the trunk at (0, 0), its front at -y. `parts.py` has what they share: boards, rope, lanterns, the oak and its leaves.
- `treehouse.py` puts one into the yard (`Art/Den/yard.py`), with the game's materials and light, and takes the pictures. Everything else is the game's own. `./run.sh` makes it all again.
- `model.py` paints the light on for the page and writes `models/`. `view.js` shows them.

## What the one that's picked would need in the game

- `yard.py`: the model instead of `Tree()`, the lights' ends, and the yard's light baked again.
- `Floor.cs`: it has only one floor today. The deck, 2.1 to 2.3 m up, needs a height of its own, with a way up and down.
- **The camera:** from where it looks into the yard now, the roof would be cut off. `From above` in the page is taken 1.3 m higher and a little further back.
- `Stance`: climbing for the clubhouse's ladder and the ship's net, sliding for the slide. The cabin's stairs only need walking.
- The players are about 1.25 m tall, so all three have room to stand up in.
