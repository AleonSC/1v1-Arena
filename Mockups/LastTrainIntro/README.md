# Last Train: the intro

**In the game.** 21.6 seconds, between the briefing and the 3-2-1, with the game's own train, desert, gunslingers, print look and
music. Ready button to skip; online it takes both.

![](pictures/shots.jpg)

| | Shot | From | To | What happens |
|---|---|---|---|---|
| 1 | The track | 0.0 | 5.5 | Low beside the rails, at an angle. A tumbleweed rolls in and sits down on the track. The train comes over the horizon, and the tumbleweed is blown on |
| 2 | The train | 5.5 | 9.2 | It comes right at the camera and past it, until there is nothing else to see |
| 3 | Red's eyes | 9.2 | 12.2 | The last carriage wipes them into view. A glance aside, then they narrow, to a jaw harp, a guitar and a whistle |
| 4 | Blue's eyes | 12.2 | 15.0 | A whip cracks and the picture whips over. A blink, then they narrow, to a muted horn and a rattlesnake |
| 5 | LAST TRAIN | 15.0 | 21.6 | The two on the roof, facing each other. The camera climbs until it looks straight down. LAST rolls in above the train and TRAIN below it, a letter at a time, coupling up like carriages |

The film without Unity: `Tools/TrainIntro/film.sh intro.mp4` (some minutes).

To change it, in `Assets/Scripts/Scenarios/LastTrain/`:

- `TrainIntro.cs`: when everything happens (at the top), the camera, the tumbleweed, the train and the eyes.
- `TrainIntroSound.cs`: everything you hear, all made in code.
- `TrainView.Intro.cs`: how it gets on screen, with smoke, dust and sand.
- `TrainCut.cs` and `Resources/LastTrain/TrainCut.shader`: the smear of the passing train, the wipe, the whip and the title.
- `Stare` in `Resources/LastTrain/TrainSolid.shader`: how the eyes move. The title's letters come from `Art/LastTrain/title.py`.
