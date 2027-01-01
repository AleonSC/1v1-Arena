# Quiet Please: four looks

A mockup for a new game, one against one: a library after closing time, and a librarian who can't see but hears everything. Find your four books before your rival finds theirs, and throw things so that she goes for them instead. Nothing of it is in Unity yet. Each picture shows the same moment: you (blue) have thrown a bell next to your rival (red).

- **`1-lamplight`**: moonlight, dust and green lamps, like an animated film.
- **`2-popup`**: the whole library is a pop-up book. Score, rules and the things you throw are part of the book.
- **`3-words`**: everything is made of print, and you only see what a sound lights up.
- **`4-paperback`**: the painted cover of a 90s horror paperback for kids.

All of it is open to change: her looks, four books, the time limit, holding your breath, what there is to throw and where the camera is. The words in the third are from Poe's *The Tell-Tale Heart*.

Shelves, furniture and props are from [Model-Storage](https://github.com/AleonSC/Model-Storage) (`packs/`), the two players have Hush's bodies, and the librarian is new (`librarian()` in `library.py`).

```
pip install bpy==5.3.1 numpy scipy pillow OpenEXR
export MODEL_STORAGE=/path/to/Model-Storage QUIET_WORK=/tmp/quiet
python3 popup.py cut                         # the paper pieces and the icons, needed first
python3 popup.py book 1 20; python3 looks.py lamplight 1 24   # or words, paperback; .5 16 for a quick look
python3 finish.py                            # glow, paint, grain and worn edges
node shot.js /tmp/quiet                      # the words on top, into pictures/
```

`folk.py`, `stage.py` and `press.py` are the ones in `../Shotgun`. The fonts are from Google Fonts (SIL Open Font License; Special Elite: Apache License 2.0).
