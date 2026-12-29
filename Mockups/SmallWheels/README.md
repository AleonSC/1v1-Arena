# Small Wheels mockup

A playable sketch of a one-on-one fingerboard game: two hands on tiny skateboards, on a course made of things from a bedroom, all in graffiti style. Open `index.html` in a browser (it loads three.js and fonts from the web), against a bot.

- `sim.js`: the rules and the bot, with no drawing. The numbers to tune are in `Rules`, the park is in `Park`.
- `art.js`: everything sprayed (throw-ups, tags, splats), drawn on canvases.
- `view.js`: hands, boards, park, paint and cameras.
- `main.js`: controls, sound, points on the screen.
- `test.js`: `node test.js` checks a few rules and lets the bots play each other.

The course is one long room: an air bed on the left, a real skateboard leaning on it as the way up and down, a rolled-up towel and a pizza box in the middle, and a donut cushion with a hollow to drop into on the right, with headphones stretched over it. Rails: a broom off the bed, a pencil over the pizza, a toothbrush, a recorder. The rim is a blanket hanging off the bed, posters, record sleeves and toy car track.

Riding, spins, flips, grinds, combos and ramming come from Big Air (`Assets/Scripts/Scenarios/Bmx/Sim`). What's new:

- **Kickflip and shove-it** run side by side. Both at once is a tre flip.
- **Manual**: after a landing, two wheels keep the combo open for up to 1.8 seconds.
- **Paint**, in place of the gold spot: a combo that counts sprays every spot it used in your colour. Tricks off your rival's colour count double, so whoever is behind has more to gain.
