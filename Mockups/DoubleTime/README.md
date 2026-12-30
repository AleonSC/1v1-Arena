# Double Time

A playable mockup for a new game, one against one: a rhythm shooter that you run through in first person. Nothing of it is in Unity yet. "Double Time" is a working title.

Open `index.html` in a browser. Space or click shoots, the arrows (or W A S D) aim, Esc quits.

- **The course has fixed places** for every target, gap, beam and bend, and the song is laid out along it. The band plays whatever is written where you are, so running faster is a faster song.
- **Shoot on the beat.** Perfect shots speed you up, late ones slow you down.
- **When to shoot** shows at the target itself: a ring closes and meets the band on the beat. The strip at the bottom says the same.
- **Miss** and you stumble: you lose one of your five bars of speed, and the song slows down with you. Miss on your last bar and you fall flat on the spot. The music grinds to a halt, and two clicks count you back in where you got up.
- **Two bullseyes**, after the first and the second leg: pull the sights in on the beat, then fire. The closer to the middle, the faster you set off again.
- **Reload** after each: one shell a beat, a perfect one puts in two, a miss drops it.
- First over the line wins, after about a minute. The rival runs the same course on the road next to yours.

Six looks, each with its own music, gun and words for your speed: `sector` (Sector 7), `jazz` (Bebop), `metal` (Thrash), `mariachi`, `orchestra` (Mountain King) and `jungle`. Six moments of each are in `pictures`.

Ideas that are open to change: the names, that the gun is an instrument (not in Sector 7), the jumps and slides (they happen by themselves), two shells for a perfect one, the flying start, three legs.

- **Sector 7** is a neon city in the rain for a recorded track, "Sector 7 Loop" (made with Suno). The gun is a rail rifle, and energy cells float around its drum and snap in on the beat. `sector.js` is the look and `track.js` the parts of the song that the course uses, evened out to exactly 108 beats a minute. The three legs run over beats 16, 144 and 208 of the song, the bullseyes over the quiet part from 176, the reloads over the build-ups at 136 and 200, and the targets stand on hits you hear. `Tape` in `audio.js` plays it faster or slower without changing its pitch.
- `audio.js` makes all the other sound and holds the songs. *In the Hall of the Mountain King* is by Edvard Grieg (1875); the other tunes were written for this.
- `game.js` has the course and the rules, `eyes.js` the first-person view, `looks1.js` and `looks2.js` the colours, clothes and targets, `rig.js` the figures, `draw.js` what's written on the screen, `main.js` the page.
- `node sim.js` plays 1440 matches without a picture and says how long they last and who wins. `node shot.js` takes the pictures again (needs Playwright).

The fonts come from Google Fonts while you're online: Archivo, Archivo Black, New Rocker, Ranchers, Playfair Display, Dela Gothic One, Noto Music, Tektur.
