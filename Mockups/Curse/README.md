# The Curse as Skinamarink

A mockup of a new look for The Curse, after the film: a dark 1990s home at night, lit by televisions, shot on bad film. Nothing in the game has changed. Open `index.html` in a browser to walk around in it, or see `pictures/` (`0-now.jpg` is the game as it is).

- **The house:** same rooms, doors and hiding places. Plain walls, white door frames and carpet in place of the wallpaper and boards, televisions and night-lights in place of the candles, toy bricks on the floor.
- **The light:** television blue on wine-dark shadows. You never see much, and the grain keeps moving in the dark.
- **Cursed:** everything turns bluer, night-lights go out as it comes near, and your own hand goes black with static in it.
- **Caught:** its face, with burnt-out eyes. No green anywhere.
- **On screen:** a camcorder's date and clock (it runs out at midnight), and film subtitles in place of messages.

The house, people and moves are the game's own, taken from `Assets/Scripts/Scenarios/Curse` without Unity. The rules in `walk.js` are a simple stand-in for the real ones.

```
cd press && dotnet run        # after a change to the house or the figures: writes models/curse.js
node build.js                 # after a change to CurseLit.cginc: writes models/house.js
node shot.js pictures cursed:1 safe:1 caught:1 cursed:0 w=1920 h=1080
```

- `looks.js`: the new surfaces (`HOME`) and the film (`FINISH[1]`). These two are what the game would need, in `CurseLit.cginc` and the finishing pass.
- `press/Press.cs`: the redecorated house, for `Rooms` and `House`.
- `view.js` draws, `walk.js` plays, `index.html` has the words and controls.
