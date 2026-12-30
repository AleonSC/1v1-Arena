# Hang Time: four looks for a swinging fight

A mockup for a new game: you both swing down an endless avenue between skyscrapers and fight on the way. Whoever touches the street first loses. `noir` was picked, and is now a game in Unity: `Assets/Scripts/Scenarios/HangTime.cs`. Its models still come from here (`Art/Hang/pack.py`).

Open `index.html` in a browser to play it in any of the four, against a simple bot, or see `pictures/`.

| | The city | The players (blue, red) |
|---|---|---|
| `comic` | Halftone dots, thick ink, sunset | Kite, Brick |
| `noir` | 1933 film: rain, grain, black and white; only the players have colour | The Gumshoe, The Magpie |
| `summer` | Painted anime sky, glass and balconies | Aoi, Ren |
| `yarn` | Everything knitted, with buttons and stitches for windows | Bobble, Purl |

Rules it plays by, all open to change:

- **Swing** (hold Space): your line frays after about three seconds, sooner as the round goes on, so you have to keep moving.
- **Kick** (left click): homes in when close and cuts the rival's line. Each hit stuns a little longer.
- **Yank** (right click): your line catches the rival, pulls them down and lifts you.
- **Dodge** (Shift): at the last moment it slows time and leaves the attacker open.
- Best of three.

Files:

- `game.js` has the rules, `city.js` the avenue, `looks.js` the four looks, `people.js` the poses and cloth, `view.js` draws.
- `node check.js` lets two bots fight 100 rounds and checks that they are fair, end in good time, and that swinging alone keeps you up.
- `node shot.js comic,noir,summer,yarn chase 5.2` takes pictures again (see the top of the file; one or two at a time without a graphics card).
- `make_people.py` makes the characters (`people_*.js`). `make_props.py <Model-Storage>` packs the cars, bus, blimp, balloon, water towers, crane and lamps from the Model-Storage repo into `props_data.js`.
- `three.min.js` is three.js r160 (MIT licence).
