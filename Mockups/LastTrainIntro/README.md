# Last Train: the intro

**In the game.** 26.8 seconds, between the briefing and the 3-2-1, with the game's own train, desert, gunslingers, print look and
music. Ready button to skip; online it takes both.

![](pictures/shots.jpg)

| | Shot | From | To | What happens |
|---|---|---|---|---|
| 1 | The station | 0.0 | 5.2 | From across the track, over the platform of Copper Creek and up to its notice board: both of them are WANTED. A telegraph ticks LAST TRAIN in Morse |
| 2 | The track | 5.2 | 10.7 | Low beside the rails, at an angle. A tumbleweed rolls in and sits down on the track. The train comes over the horizon, and the tumbleweed is blown on |
| 3 | The train | 10.7 | 14.4 | It comes right at the camera and past it, until there is nothing else to see |
| 4 | Red's eyes | 14.4 | 17.4 | The last carriage wipes them into view. A glance aside, then they narrow, to a jaw harp, a guitar and a whistle |
| 5 | Blue's eyes | 17.4 | 20.2 | A whip cracks and the picture whips over. A blink, then they narrow, to a muted horn and a rattlesnake |
| 6 | LAST TRAIN | 20.2 | 26.8 | The two on the roof, facing each other. The camera climbs until it looks straight down. LAST rolls in above the train and TRAIN below it, a letter at a time, coupling up like carriages |

The film without Unity: `Tools/TrainIntro/film.sh intro.mp4` (some minutes).

To change it, in `Assets/Scripts/Scenarios/LastTrain/`:

- `TrainIntro.cs`: when everything happens (at the top), the camera, the posters, the tumbleweed, the train and the eyes.
- `TrainIntroSound.cs`: everything you hear, all made in code.
- `TrainView.Intro.cs`: how it gets on screen, with smoke, dust and sand.
- `TrainCut.cs` and `Resources/Train/TrainCut.shader`: the posters on the board, the smear of the passing train, the wipe, the whip and the title.
- `Stare` in `Resources/Train/TrainSolid.shader`: how the eyes move. The title's letters come from `Art/Train/title.py`, the posters from
  `wanted.py` and the station from `station.py`, there as well.
