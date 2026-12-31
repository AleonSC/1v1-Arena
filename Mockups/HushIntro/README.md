# Hush: the intro

**In the game.** 28 seconds, between the briefing and the 3-2-1, with the game's station, people, pistol and music. Ready
button to skip; online it takes both.

![](pictures/shots.jpg)

| | Shot | From | To | What happens |
|---|---|---|---|---|
| 1 | Feet | 0.0 | 3.9 | Down at floor level, feet go by |
| 2 | The first train | 3.9 | 7.8 | Seen from across the track. Red shows in its windows, then stands clear |
| 3 | Red's face | 7.8 | 10.4 | They look one way, then the other |
| 4 | Red's hip | 10.4 | 12.4 | The pistol, held along the leg and drawn back behind the coat |
| 5 | The second train | 12.4 | 15.7 | The same from the other side: blue |
| 6 | Blue's face | 15.7 | 18.3 | Looking round |
| 7 | Blue's hip | 18.3 | 20.2 | The other pistol |
| 8 | Overhead | 20.2 | 22.2 | The crowd, with red in it. The music starts to climb |
| 9 to 11 | Further and further | 22.2 | 24.8 | Three cuts, each higher and shorter than the last |
| 12 | HUSH | 24.8 | 28.4 | The whole station, a train on each side. The title lands on the blow |

The two are filmed at the sides of the platform, nowhere near where they start the round, so it gives nothing away.

The film without Unity: `Tools/HushIntro/film.sh intro.mp4` (a few minutes). It looks a little different from the game: the
title's lettering is another.

To change it, all in `Assets/Scripts/Scenarios/Hush/`:

- `HushFilm.cs`: each shot's length (in beats), camera, people and trains.
- `HushFilmSound.cs`: what it sounds like.
- `HushFilmView.cs`: how it gets on screen, and the bars and the title.

The soft background of the close shots and the smear of the passing trains are `HushBlur.shader` and `HushSmear.shader`, in
`Assets/Resources/Hush/`.
