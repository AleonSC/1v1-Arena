# Small Wheels mockup

A playable sketch of a one-on-one fingerboard game: two hands on tiny skateboards, on a course made of things from a bedroom, all in graffiti style. Open `index.html` in a browser (it loads three.js and fonts from the web), against a bot.

- `sim.js`: the rules and the bot, with no drawing. The numbers to tune are in `Rules`, the park is in `Park`.
- `art.js`: everything sprayed (throw-ups, tags, splats), drawn on canvases.
- `view.js`: hands, boards, park, paint and cameras.
- `main.js`: controls, sound, points on the screen.
- `test.js`: `node test.js` checks a few rules and lets the bots play each other.

The course: a cardboard box with its flaps out (funbox), a book lying face down (spine), a pillow (pyramid), two bent comics (rolls), a pencil, a toothbrush and drumsticks (rails), headphones (arch). The rim is a blanket hanging off the bed, posters, record sleeves and toy car track.

Riding, spins, flips, grinds, combos and ramming come from Big Air (`Assets/Scripts/Scenarios/Bmx/Sim`). What's new:

- **Kickflip and shove-it** run side by side. Both at once is a tre flip.
- **Manual**: after a landing, two wheels keep the combo open for up to 1.8 seconds.
- **Paint**, in place of the gold spot: a combo that counts sprays every spot it used in your colour. Tricks off your rival's colour count double, so whoever is behind has more to gain.
