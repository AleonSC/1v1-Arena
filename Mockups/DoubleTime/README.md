# Double Time

A playable mockup for a new game, one against one: a rhythm shooter that you run through in first person. Nothing of it is in Unity yet. "Double Time" is a working title.

Open `index.html` in a browser. Space or click shoots, the arrows (or W A S D) aim, Esc quits.

- **The course has fixed places** for every target, gap, beam and bend, and the song is laid out along it. The band plays whatever is written where you are, so running faster is a faster song.
- **Shoot on the beat.** Perfect shots speed you up, late ones slow you down.
- **Miss** and you fall flat on the spot. The music grinds to a halt, and two clicks count you back in where you got up.
- **Two bullseyes**, after the first and the second leg: pull the sights in on the beat, then fire. The closer to the middle, the faster you set off again.
- **Reload** after each: one shell a beat, a perfect one puts in two, a miss drops it.
- First over the line wins, after about a minute. The rival runs the same course on the road next to yours.

Five looks, each with its own music, gun and words for your speed: `jazz` (Bebop), `metal` (Thrash), `mariachi`, `orchestra` (Mountain King) and `jungle`. Six moments of each are in `pictures`.

Ideas that are open to change: the names, that the gun is an instrument, the jumps and slides (they happen by themselves), two shells for a perfect one, the flying start, three legs.

- `audio.js` makes all the sound and holds the songs. *In the Hall of the Mountain King* is by Edvard Grieg (1875); the other tunes were written for this.
- `game.js` has the course and the rules, `eyes.js` the first-person view, `looks1.js` and `looks2.js` the colours, clothes and targets, `rig.js` the figures, `draw.js` what's written on the screen, `main.js` the page.
- `node sim.js` plays 1200 matches without a picture and says how long they last and who wins. `node shot.js` takes the pictures again (needs Playwright).

The fonts come from Google Fonts while you're online: Archivo, Archivo Black, New Rocker, Ranchers, Playfair Display, Dela Gothic One, Noto Music.
