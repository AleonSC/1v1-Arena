# CardPress

The window that explains a game before a round, for every game, as web pages to look at and comment on. It runs the game's own code (`GameManager.Briefing.cs`, `GameManager.Controls.cs` and every game's `Briefing`) without Unity, so after a change to those the pages show it.

```bash
python3 Tools/CardPress/press.py            # all of them
python3 Tools/CardPress/press.py PostHaste  # just these
```

The pages end up in `Tools/CardPress/work/pages/<game>/index.html`. It needs the .NET 8 SDK, and `fonttools`, `brotli` and `pillow` for Python.

- Shown as against the bot, before round 1, with a tab for the keyboard and one for the controller, as in the game: click them, or press something on either. A game with roles has a window for each, and one with a hard mode has a second window with that on.
- A new game is picked up by itself. If its roles aren't known until the round, add the field that says who is who to `ROLES` in `press.py`.
- The words, sizes and line breaks come out as in Unity. The labels round the keyboard may take other places than there: which one wins can hang on half a pixel.
