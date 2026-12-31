# Hush: the intro

**A mockup, not in the game yet.** 28 seconds, drawn with the game's station, people, pistol and music.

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

The film with sound: `Tools/HushIntro/film.sh intro.mp4` (about a quarter of an hour).

To change it:

- `Tools/HushIntro/Intro.cs` is the cutscene: each shot's length (in beats), camera, people and trains.
- `Sound.cs` is what it sounds like, `finish.py` the soft background, the trains' blur, the bars and the title.

If it goes into the game:

- The soft background and the blur on the trains would have to be built: the game has neither.
- The two should not start the round where the film showed them, or it gives them away.
