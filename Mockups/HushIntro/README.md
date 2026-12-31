# Hush: the intro

**A mockup, not in the game yet.** 24.5 seconds, drawn with the game's station, people and music.

![](pictures/shots.jpg)

| | Shot | From | To | What happens |
|---|---|---|---|---|
| 1 | Feet | 0.0 | 3.9 | Down at floor level, feet go by |
| 2 | The first train | 3.9 | 7.8 | Seen from across the track. Red shows in its windows, then stands clear |
| 3 | Red | 7.8 | 10.4 | Their face. They look one way, then the other |
| 4 | The second train | 10.4 | 13.7 | The same from the other side: blue |
| 5 | Blue | 13.7 | 16.3 | Their face, looking round |
| 6 | Overhead | 16.3 | 18.3 | The crowd, with red in it. The music starts to climb |
| 7 to 9 | Further and further | 18.3 | 20.9 | Three cuts, each higher and shorter than the last |
| 10 | HUSH | 20.9 | 24.5 | The whole station, a train on each side. The title lands on the blow |

The film with sound: `Tools/HushIntro/film.sh intro.mp4` (about a quarter of an hour).

To change it:

- `Tools/HushIntro/Intro.cs` is the cutscene: each shot's length (in beats), camera, people and trains.
- `Sound.cs` is what it sounds like, `finish.py` the soft background, the trains' blur, the bars and the title.

If it goes into the game:

- The soft background and the blur on the trains would have to be built: the game has neither.
- The two should not start the round where the film showed them, or it gives them away.
