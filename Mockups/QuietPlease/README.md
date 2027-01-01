# Quiet Please

A mockup for a new game, one against one: a library after closing time, and a librarian who can't see but hears everything. Find your four books before your rival finds theirs, and throw things so that she goes for them instead.

Open `index.html` in a browser to play it against a bot, or see `pictures/play-*.jpg`. It also takes a gamepad or a phone's touch screen. There is no second player here: the game in Unity has one (`Assets/Scripts/Scenarios/Quiet/`).

| | Keys |
|---|---|
| Walk, run, sneak | WASD, Shift, C |
| Look | Mouse or arrows |
| Hold your breath | Space |
| Take a book, stamp them out | Hold E |
| Choose, throw | 1 2 3, hold click or F and let go |

Rules it plays by, all open to change (at the top of `sim.js`):

- **Everything is print, and only sounds light it up.** Each sound is written on the floor in rings, as big as it is loud.
- **Four books each.** Yours are blue and whisper "here" when you're near. Then stamp them out at the front desk, or have the most at midnight (3 minutes).
- **She goes to the loudest sound near her**: running, creaking boards, taking a book, and breathing if she's close. She gets faster towards midnight.
- **If she catches you**, you're sent to the door and one book goes back on a shelf.
- **Holding your breath** lasts 6 seconds. Hold it too long and you gasp.
- **Things to throw**: a bell rings at once, an alarm clock after 2 seconds, a stapler clacks once, and a paper plane is quiet but flies furthest. You carry three and find more.

Files: `sim.js` has the rules, the building and the bot, `view.js` draws, `sound.js` makes the sounds, `main.js` has the keys and menus. `node check.js` lets bots play 60 matches and checks that they end and nobody gets stuck. `node shot.js` takes the pictures again. `python3 pack.py` makes `models.js` (needs the same as below). `three.min.js` is three.js r160 (MIT licence).

## The four looks

It's played in the third, which was picked. Each picture shows the same moment: you (blue) have thrown a bell next to your rival (red).

- **`1-lamplight`**: moonlight, dust and green lamps, like an animated film.
- **`2-popup`**: the whole library is a pop-up book. Score, rules and the things you throw are part of the book.
- **`3-words`**: everything is made of print, and you only see what a sound lights up.
- **`4-paperback`**: the painted cover of a 90s horror paperback for kids.

The words in the third are from Poe's *The Tell-Tale Heart*.

Shelves, furniture and props are from [Model-Storage](https://github.com/AleonSC/Model-Storage) (`packs/`), the two players have Hush's bodies, and the librarian is new (`librarian()` in `library.py`).

```
pip install bpy==5.3.1 numpy scipy pillow OpenEXR
export MODEL_STORAGE=/path/to/Model-Storage QUIET_WORK=/tmp/quiet
python3 popup.py cut                         # the paper pieces and the icons, needed first
python3 popup.py book 1 20; python3 looks.py lamplight 1 24   # or words, paperback; .5 16 for a quick look
python3 finish.py                            # glow, paint, grain and worn edges
node hud.js /tmp/quiet                       # the words on top, into pictures/
```

`folk.py`, `stage.py` and `press.py` are the ones in `../Shotgun`. The fonts are from Google Fonts (SIL Open Font License; Special Elite: Apache License 2.0).
