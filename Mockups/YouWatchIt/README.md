# You Watch It

A mockup for a new horror game, one against one. There's a thing in the room that only moves while nobody's looking at it. You each have a padlock to pick, and you have to look down to do that. So who keeps watching?

**The tailor's workshop won, and it can be played:** open `index.html` in a browser, against the computer. It is in the game now: see You Watch It in the main README. There it turns away faster the nearer it is.

- **Hold Space** (or the mouse button) to look down and pick. Let go to look up. A pin takes 3.6 seconds, and one you leave half done drops back. Five pins and you're out.
- **It only moves while nobody's looking**, and it's always after one of you: first whoever looks down first. When you look up you see who it is, because it's facing them.
- **Stare it down:** if it's after you, look at it for 2 seconds without a break and it turns on your rival. Just glancing up stops it, but it's still after you.
- **Your head is down, so you listen.** Steps that get louder are coming for you. When it's right behind your box, you see its shadow and its fingers.
- **The bulb is dying.** After 14 seconds it starts to blink, and while it's dark nobody can see. After 45 seconds it goes out, and whoever it's after then has lost.
- First to win two rounds.

How near you let it come is the whole game. If you ride it out you get more picking done, but it starts your rival's turn a long way from them. If you send it back at once, they have less time, and so have you.

`sim.js` has the rules and your rival without any pictures, and `node check.js` lets it play against itself and against people with one habit each, to see that no habit always wins. Everything you see is a picture made in Blender (`play.py`): your head only ever turns and it only ever stands still while you look, so there's one of the whole room around you, one for each place it can stand, and a few with your head down.

![](pictures/play-after-you.jpg)

| | |
|---|---|
| ![](pictures/play-lock.jpg) | ![](pictures/play-grab.jpg) |

## The four looks

Each picture shows the same moment: you (blue) have just looked up from your lock, and it's a lot closer than it was. Your rival (red) is still busy picking. An open eye means somebody's watching, a shut one that they're working on their lock.

| | |
|---|---|
| ![](pictures/1-doomtown.jpg) | ![](pictures/2-tailor.jpg) |
| ![](pictures/3-ink.jpg) | ![](pictures/4-mall.jpg) |

- **`1-doomtown`**: a fake house in the desert in 1955, built to be blown up. The time limit is the bomb in the window, the way out is the shelter, and it's broad daylight.
- **`2-tailor`**: a tailor's workshop with one bulb. It has no legs, only a stand, and it leaves scratches on the floor. A tape measure shows how far away it is.
- **`3-ink`**: a page out of an old picture book. Only the two of you have a colour, and the verse tells you what's going on.
- **`4-mall`**: a shopping mall in 1986, after closing. When the time's up, the lights go out.

The furniture is from [Model-Storage](https://github.com/AleonSC/Model-Storage) (`packs/`), and the two players have Hush's bodies. The four mannequins, the hands and the padlock are new (`figure.py`).

```
pip install bpy==5.3.1 numpy scipy pillow OpenEXR scikit-image
export MODEL_STORAGE=/path/to/Model-Storage WATCH_WORK=/tmp/watch
python3 looks.py doomtown 1 40     # or tailor, mall; ink 1 3; .5 10 for a quick look
python3 finish.py                  # glow, grain and the pen
node hud.js /tmp/watch             # what's on the screen, into pictures/

python3 play.py room '' 16         # the playable one: then down '' 14 .8334, grab '' 10 .6667 and it '' 10 (20 minutes in all)
python3 pack.py                    # -> pictures.js
node shot.js                       # pictures of it -> pictures/play-*.jpg, and a game with a real key
```
