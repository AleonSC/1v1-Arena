# Sold Separately: the intro

**A mockup, not in the game yet.** 23 seconds, drawn with the game's yard, players, blaster, moves, music and sounds.

![](pictures/shots.jpg)

| | Shot | From | To | What happens |
|---|---|---|---|---|
| 1 | From above | 0.0 | 4.7 | Straight down on the yard, a mat at each side. Both walk in from out of frame, red with the blaster |
| 2 | The blaster | 4.7 | 6.3 | Close up. Ten darts click into the drum |
| 3 | Red's face | 6.3 | 7.9 | Their eyes narrow, then a grin |
| 4 | All of red | 7.9 | 9.5 | From down low. The blaster comes up |
| 5 | Across the yard | 9.5 | 11.1 | One smooth turn over to blue |
| 6 | The warm-up | 11.1 | 17.4 | Blue does a backflip on the spot, then stretches with the lean: left, right, back. The camera goes round |
| 7 | Up again | 17.4 | 20.5 | Up and over to straight down, with a drum roll |
| 8 | SOLD SEPARATELY | 20.5 | 23.3 | The title lands on the last chord |

The film with sound: `Tools/FoamIntro/film.sh intro.mp4` (some minutes).

To change it:

- `Tools/FoamIntro/Intro.cs` is the cutscene: each shot's length (in bars of the music), the camera, and what both players do. The warm-up is the game itself, fed the button presses and the stick.
- `Sound.cs` is what it sounds like, `finish.py` the soft background, the glow and the title.

If it goes into the game:

- The soft background behind the close-ups would have to be built: the game has none.
- Red holds the blaster here. In the game it would be whoever shoots first, and the players would wear their own clothes.
- The mockup leaves out the videotape look and the wind.
- The backflip is held on the spot. In a round it takes them 1.2 m back.
