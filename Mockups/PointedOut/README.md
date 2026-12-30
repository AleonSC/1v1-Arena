# Pointed Out: find the person, from both sides

A mockup for a new game, played like Small Town: one of you hides in a huge crowd, the other looks for them. To the seeker it is an ordinary find-the-person picture. To the one who hides, the seeker's cursor is a mouse pointer as tall as a house, and its shadow falls towards them. It has been built since: `Assets/Scripts/Scenarios/Pointed/`. The name is only a working title.

Open `index.html` in a browser: both sides at once, or either one against a simple bot. Or see `pictures/`:

| | |
|---|---|
| `1-seeker` | The whole hall, with a card of who to find |
| `2-hider` | The same moment from inside the crowd |
| `3-hider-copied` | Wearing somebody else's look, the pointer right overhead |
| `4-seeker-wrong`, `5-hider-wrong` | After a wrong click the pointer is an hourglass, on both sides |

**Asked for:** the picture's style, first person for the hider, Small Town's rules, a hider as big as everybody else, the giant pointer and its shadow, copying a visitor's look to wear for a short while. Your own sleeves show whose look you have on.

**Suggested, all open to change:** golden tickets in place of the gems, a look lasts 8 seconds and then takes 20 to come back, the hourglass after a wrong click (4 seconds), lookalikes with one thing wrong, people stepping aside when somebody shoves through.

- `game.js` has the rules and the bots (numbers at the top), `people.js` the visitors, `hall.js` the hall and the pointer, `view.js` draws, `palette.js` has the 55 colours, `main.js` is the page.
- `node shot.js pictures` takes the pictures again.
- `three.min.js` is three.js r160 (MIT licence), `jersey10.woff2` the font Jersey 10 (SIL Open Font License).
