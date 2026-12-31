# Until Sunrise: the intro

**A mockup, not in the game yet.** 30 seconds of horror film, with the game's graveyard, monster, survivor, bear trap and
old-film look. The score is made for the mockup; the trap's snap, the howl, the growl and the heartbeat follow the game's.

![](pictures/shots.jpg)

| | Shot | From | To | What happens |
|---|---|---|---|---|
| 1 | Lightning | 0.0 | 4.8 | Black and wind. A bolt shows the whole graveyard from high up, then a second |
| 2 | The build | 4.8 | 9.0 | Strings climb and a heart hurries as the camera drops on the one light that moves |
| 3 | The face | 9.0 | 13.0 | Backing away in front of the survivor as they run and look over their shoulder. It's back there |
| 4 | The monster | 13.0 | 16.4 | Through its eyes, gaining, claws out. One swipe comes up short |
| 5 | The trap | 16.4 | 19.6 | Low by the bear trap. It snaps, and the monster throws its head back and howls |
| 6 | Far off | 19.6 | 23.2 | The survivor running. The howl comes over the chapel; they pull up and look back |
| 7 | UNTIL SUNRISE | 23.2 | 30.5 | One move up and away to the whole graveyard. The name lands with the last bolt |

The film with sound: `Tools/NightIntro/film.sh intro.mp4` (half an hour on four cores).

To change it:

- `Tools/NightIntro/Intro.cs` is the cutscene: when each shot begins (at the top), the camera, where both of them run and
  what they act.
- `Tools/NightIntro/sound.py` is what it sounds like.

If it goes into the game:

- It would be a `UntilSunriseFilm` next to the other intros, with the Ready button to skip it.
- The sound would have to be made in the game, as Hush's is: the mockup's is made in Python.
- The survivor here has the first player's coat. In the game it would be whoever isn't the monster, and the roles swap.
- Lightning and the longer view (less fog, high up) are new. The game has neither.
