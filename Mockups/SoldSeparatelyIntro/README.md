# Sold Separately: the intro

**In the game.** 23 seconds, between the briefing and the 3-2-1, with the game's yard, players, blaster, moves, music and
sounds. Ready button to skip; online it takes both.

![](pictures/shots.jpg)

| | Shot | From | To | What happens |
|---|---|---|---|---|
| 1 | From above | 0.0 | 4.7 | Straight down on the yard, a mat at each side. Both walk in from out of frame, one with the blaster |
| 2 | The blaster | 4.7 | 6.3 | Close up. Ten darts click into the drum |
| 3 | The face | 6.3 | 7.9 | Eyes narrow, then a grin |
| 4 | All of them | 7.9 | 9.5 | From down low. The blaster comes up |
| 5 | Across the yard | 9.5 | 11.1 | One smooth turn over to the other one |
| 6 | The warm-up | 11.1 | 17.4 | A backflip on the spot, then stretches with the lean: left, right, back. The camera goes round |
| 7 | Up again | 17.4 | 20.5 | Up and over to straight down, with a drum roll |
| 8 | SOLD SEPARATELY | 20.5 | 23.3 | The title lands on the last chord |

Whoever shoots first has the blaster (red in the pictures), and each wears their own clothes.

The film without Unity: `Tools/FoamIntro/film.sh intro.mp4` (some minutes). A fourth number 1 starts with blue. It looks a
little different from the game: no videotape look, no wind.

To change it, all in `Assets/Scripts/Scenarios/SoldSeparately/`:

- `FoamFilm.cs`: each shot's length (in bars of the music), the camera, and what both players do. The warm-up is the game
  itself, fed the button presses and the stick.
- `FoamFilmSound.cs`: what it sounds like.
- `FoamView.Film.cs`: how it gets on screen, and the title's fades. `FoamHud.Logo` is the title.

The backflip is held on the spot. In a round it takes them 1.2 m back.
