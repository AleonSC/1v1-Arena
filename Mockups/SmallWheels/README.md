# Small Wheels mockup

A playable sketch of a one-on-one fingerboard game: two hands on tiny skateboards, on a parkour course made of things from a bedroom, all in graffiti style. Open `index.html` in a browser (it loads three.js and fonts from the web), against a bot. It is now a game in Unity: `Assets/Scripts/Scenarios/SmallWheels.cs`. Its room and hands still come from here (`Art/Wheels/bake.js`).

- `sim.js`: the rules and the bot, with no drawing. The numbers to tune are in `Rules`, the course is in `Tops`, `Rails` and `Way`.
- `art.js`: everything sprayed (throw-ups, tags, splats), drawn on canvases.
- `view.js`: hands, boards, course, paint and cameras.
- `main.js`: controls, sound, points on the screen.
- `test.js`: `node test.js` checks a few rules and lets the bots play each other.

The course is a race over the furniture, from the top of the bookcase down to the rug: books, dresser, ruler, shelf, bed, a skateboard, desk, cereal box, toy track, shoebox, air bed, atlas, rug. Touch the floor and you go back to the last thing you reached. Only somebody who finishes can win; if both do, the most points win. A quick finish is worth points, and the second rider has 30 seconds once the first is home. Rails: a broom, headphones over a donut cushion, a toothbrush, a recorder.

Riding, grinds, combos and ramming come from Big Air (`Assets/Scripts/Scenarios/Bmx/Sim`). What's new:

- **Leaning and rotating**, tighter than Big Air: steering in the air leans the hand and shifts where it lands. Rotating has its own buttons and goes in half turns with some weight, at most a 360 a jump, squared up by itself. After a 180 you ride on backwards. No front or back flips.
- **One button a trick**: a trick asked for on the ground pops the board as well. An ollie goes at once, and one pressed slightly early or late still counts.
- **Kickflip and shove-it** run side by side. Both at once is a tre flip.
- **Manual**: after a landing, two wheels keep the combo open for up to 1.8 seconds.
- **Paint**, in place of the gold spot: a combo that counts sprays every spot it used in your colour. Tricks off your rival's colour count double, so whoever is behind has more to gain.
- **No milking one spot**: each thing pays for two jumps per rider.
- **Flicked tricks**: pull a stick (or the mouse, or a thumb) down to set, then flick it. The way it goes is the trick, how quick is how high. `Flick` in `sim.js` reads it; every trick has a key as well.
- **Pushing**: it only rolls on what the pushes give it.
