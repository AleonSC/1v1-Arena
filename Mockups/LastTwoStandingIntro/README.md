# Last Two Standing: the intro

This is in the game now: `Assets/Scripts/Scenarios/LastTwoStanding/StandingFilm.cs`, with the same shots and numbers.

A mockup of an 18 second cutscene that plays before the first round of Last Two Standing (its first version, in a browser, is `Art/LastTwoStanding/source`). It is drawn live with that game's street, soldiers and sounds. The kit choice would come right after it.

Open `index.html` in a browser and press "Play the intro". Sound needs that click.

- Click the picture or press Space, Enter or Escape to skip to the end.
- Drag along the bar to scrub. Left and right arrows go shot by shot, comma and full stop by a tenth of a second.
- R replays, P pauses.

| | Shot | From | To | What happens |
|---|---|---|---|---|
| 1 | The street | 0.0 | 3.0 | High over the ruins. A shell lands behind the tank |
| 2 | The fallen | 3.0 | 5.2 | At ground level by a dead soldier. Your boots walk past |
| 3 | You | 5.2 | 7.5 | You walk into view, hear something and turn |
| 4 | Your rival | 7.5 | 9.5 | In a broken window, the sniper rifle comes up. The scope glints |
| 5 | The shot | 9.5 | 11.0 | Through that scope. You run, the bullet misses |
| 6 | Cover | 11.0 | 12.3 | You slide in behind the tank |
| 7 | Last two standing | 12.3 | 15.6 | From above: one of you at each end of the tank. The title lands |
| 8 | Your round | 15.6 | 18.0 | You check your rifle at your end of the street. The black bars open and the camera settles where it is in play |

`pictures/` has one picture of each shot.

To change it:

- `film.js` is the cutscene: each shot's length, camera, soldiers, sounds and title time. The notes at the top explain it. Shots can be moved, dropped or added there, and the bar follows.
- `player.js` plays it, `index.html` has the page and the title's words.
- `node build.js` writes everything as one file, `dist/index.html` (about 6 MB). `node build.js <file>` writes it elsewhere.
- `node shot.js` takes the pictures again and says if the page reports an error. It needs Playwright.

With reduced motion switched on, the camera holds still in each shot and nothing shakes.
