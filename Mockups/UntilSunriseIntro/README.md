# Until Sunrise: the intro

**In the game:** it plays before every round, between the window that explains the game and the 3-2-1, and can be skipped.
Half a minute of horror film, with the game's graveyard, monster, survivor, bear trap and old-film look. The pictures here are
from the mockup it was built from, which had no lunge (shot 7).

![](pictures/shots.jpg)

| | Shot | From | To | What happens |
|---|---|---|---|---|
| 1 | Lightning | 0.0 | 4.8 | Black and wind. A bolt shows the whole graveyard from high up, then a second |
| 2 | The build | 4.8 | 9.0 | Strings climb and a heart hurries as the camera drops on the one light that moves |
| 3 | The face | 9.0 | 13.0 | Backing away in front of the survivor as they run and look over their shoulder. It's back there |
| 4 | The monster | 13.0 | 16.4 | Through its eyes, gaining, claws out. One swipe comes up short |
| 5 | The trap | 16.4 | 19.6 | Low by the bear trap. It snaps, and the monster throws its head back and howls |
| 6 | Far off | 19.6 | 22.5 | The survivor running. The howl comes over the chapel; they pull up and look back |
| 7 | The lunge | 22.5 | 24.0 | Over their shoulder: eyes in the chapel door, then it leaps at them with a bolt. Black |
| 8 | UNTIL SUNRISE | 24.0 | 31.3 | Their flashlight on the ground where they stood, then one move up and away to the whole graveyard. The name lands with the last bolt |

The film with sound, from the game's own code: `Tools/NightIntro/film.sh intro.mp4` (half an hour on four cores).

To change it, in `Assets/Scripts/Scenarios/UntilSunrise/`:

- `UntilSunriseFilm.cs` is the cutscene: when each shot begins (at the top), the camera, where both of them run and what
  they act.
- `UntilSunriseFilmSound.cs` is what it sounds like.
- `UntilSunriseFilmView.cs` puts it on screen.

The coats are whoever's turn it is, and the yard is turned as that round has it, so the moon falls differently from round
to round.
