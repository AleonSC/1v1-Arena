# The trailer

`trailer.mp4` (a small 540p copy; `cut.py` makes it in 1080p): three minutes, sorted by kind of game. Each of the 11 kinds gets a title card with how many games it has and an excuse, then its games. It names 76 of the 84 games and The Handoff; all 84 covers are on the wall near the end.

![](pictures/sheet.jpg)

Made without Unity:

- **Filmed:** most clips are the game's own code and shaders, drawn by the tools in `Tools/` and `Art/`, mostly with bots playing.
- **From their intros:** Zombie Survival, Spray Rush, Sold Separately and the second Until Sunrise shot.
- **From their mockups:** Skysunder, Castle Siege and Heist.
- **Moving menu pictures:** the slanted pairs, and Flesh Wound, Big Air, Claim Jumpers, Again, Small Town and Dead Air.
- **Only on the wall:** Sniper Showdown, Archery Duel, Crown Climb, Square Up, Saber Duel, Wizard Duel, Crash Test, Air Hockey.
- **Sound:** the game's own soundtrack. Cuts are on the beat.

`cut.py` is the edit: what is in it, in which order, for how long, and every caption (`SECT` at the top). It needs the filmed clips as numbered pictures in `$S/raw/<clip>/`, and they aren't kept here. A screen recording from Unity can take the place of any clip.

```
S=work python3 cut.py plan              # what's in it and what's missing
S=work python3 cut.py part 0 14         # one of 14 parts, then the others
S=work python3 cut.py sound
S=work python3 cut.py join trailer.mp4
```
