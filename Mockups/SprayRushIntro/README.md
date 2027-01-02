# Spray Rush: the intro

**In the game: it plays after the briefing.** The ready button skips it (online it takes both). 33 seconds to
drum and bass (174 beats a minute), always over the same Rooftops map, whichever map the round is on.

![](pictures/shots.jpg)

| | Part | From | To | What happens |
|---|---|---|---|---|
| 1 | The words | 0.0 | 8.3 | Out of black the red can writes SPRAY, then the blue one RUSH, while the bare map fades in far below. The music opens up |
| 2 | Three pulses | 8.3 | 11.0 | The words jump on the beat three times, each one bigger, then rush past the camera into the drop |
| 3 | Bare map | 11.0 | 17.2 | Third person. Four shots of one player each: a bridge, a hoarding, the tower wall, a billboard |
| 4 | They meet | 17.2 | 22.1 | Six shots of both: each takes an end of a wall, then they spray over each other's |
| 5 | The same spots | 22.1 | 24.8 | Twelve cuts, a third of a second and then a sixth, down to one last block |
| 6 | All painted | 24.8 | 33.1 | The music settles, and the camera floats up to where it began: the whole map red and blue |

The film with sound: `Tools/SprayIntro/film.sh intro.mp4` (about ten minutes on four cores).

The film is made from the game's own code. To change it, in `Assets/Scripts/Scenarios/SprayRush/Film/`:

- `SprayFilm.cs`: when everything happens, in beats (at the top), every shot with its camera, and how big the pulses are (`High`).
- `FilmLetters.cs`: how the words are written.
- `SprayFilmSound.cs`: the music and the cans, all made in code.

The cuts stop at a sixth of a second on purpose: red and blue flashing any faster can set off seizures.
