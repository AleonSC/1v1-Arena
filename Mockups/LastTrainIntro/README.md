# Last Train: the intro

**A mockup, not in the game yet.** 21.6 seconds with sound, with the game's own train, desert, gunslingers, print look and music.

![](pictures/shots.jpg)

| | Shot | From | To | What happens |
|---|---|---|---|---|
| 1 | The track | 0.0 | 5.5 | Low beside the rails, at an angle. A tumbleweed rolls in and sits down on the track. The train comes over the horizon, and the tumbleweed is blown on |
| 2 | The train | 5.5 | 9.2 | It comes right at the camera and past it, until there is nothing else to see |
| 3 | Red's eyes | 9.2 | 12.2 | The last carriage wipes them into view. A glance aside, then they narrow, to a jaw harp, a guitar and a whistle |
| 4 | Blue's eyes | 12.2 | 15.0 | A whip cracks and the picture whips over. A blink, then they narrow, to a muted horn and a rattlesnake |
| 5 | LAST TRAIN | 15.0 | 21.6 | The two on the roof, facing each other. The camera climbs until it looks straight down. LAST rolls in above the train and TRAIN below it, a letter at a time, coupling up like carriages |

The film: `Tools/TrainIntro/film.sh intro.mp4` (about four minutes on four cores).

To change it, in `Tools/TrainIntro/`:

- `Film.cs`: when everything happens (at the top), the camera, the tumbleweed, the train and the two.
- `Sound.cs`: everything you hear, all made in code.
- `film.py`: how the eyes move, the smear of the passing train, the wipe, the whip and the title.
