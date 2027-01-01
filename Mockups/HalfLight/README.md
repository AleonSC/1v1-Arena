# Half Light: a light cycle race up to 1000 mph

A mockup for a new game: two light cycles race down a half pipe that sometimes closes into a tunnel, where you can ride right round the roof. It looks like a PlayStation 1 game with a smooth layer of light underneath. Nothing of it is in Unity yet, and the name is only a working title.

Open `index.html` in a browser to play it against a simple bot. A / D steer, S brakes, R restarts.

Rules it plays by, all open to change:

- The bike speeds up by itself. Green arrows add 32 mph, a red gate costs 42% of your speed.
- (Since then the game in Unity has got a dash, and bikes of its own. The track is still the same in both.)
- Riding close along the rival's wall of light pulls you on, touching it costs 10%.
- The light under the track shows your speed: blue, violet, pink, white. From about 860 mph the pixels fade and only the light is left.
- First over the line wins, after about a minute to a minute and a half. There is one loop and five tunnels.

`pictures/` has the PS1 version (`ps1-*`) and the same race in five other styles:

| | Style |
|---|---|
| `anime` | Painted cels from 1988: hard shadows, ink lines, a night city |
| `ice` | A bobsled run cut in a glacier; the light travels inside the ice |
| `day` | White porcelain in the sun; only the bikes have colour |
| `neon` | Neon signs: glass tubes in front of a brick wall |
| `photo` | One photo with the shutter left open: star trails and ribbons of light |

- `track.js` has the track and what stands in it, `game.js` the rules, `bike.js` the bike, `world.js` builds the pieces, `view.js` draws the PS1 version, `hud.js` the words, `sound.js` the engine, `stills.js` the other styles.
- `node shot.js game pictures` and `node shot.js looks pictures` take the pictures again. `node shot.js check` drives two whole races and says how fast they got.
- `three.min.js` is three.js r160 (MIT licence).
