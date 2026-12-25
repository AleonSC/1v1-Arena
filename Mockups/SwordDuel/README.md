# Sword duel mockup

A playable sketch of precise sword fighting, to try the idea before it becomes a Unity game. Open `index.html` in a browser.

- `sim.js`: the rules, with no drawing. The numbers to tune are in `Rules`, the anatomy is in `Kinds`, the bots are in `Levels`.
- `index.html`: the picture, sound and controls. Bodies are drawn exactly where the rules test them.
- `test.js`: `node test.js` checks the rules.

How a hit works: the edge or point meets the body with some speed, and that energy is spent going through skin, flesh and bone.
Whatever it touches on the way in stops working. There are no hit points and there is no attack button.
