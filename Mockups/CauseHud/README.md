# Probable Cause, what's written over the picture

Three looks for its HUD. **1, the poster, was picked** and is built into the game (`CauseHud.cs`, `CausePrint.cs`). Each shows the same four moments: the driver has to answer, the driver has to stay calm while they search, the officer sees something, and the officer's radio wants its code.

- **`1-poster`**: slabs cut out of the poster. Suspicion is a police car's lights, coming on from both ends.
- **`2-paperwork`**: a ticket, a notepad, sticky notes and stamps. The heartbeat is a lie detector's strip.
- **`3-dashboard`**: gauges, radio buttons and rockers, as in the car. The heartbeat is a needle.

What stands behind them is the game's look as it was picked, `Mockups/Cause/pictures/3-noir.jpg`, not a frame of the game. The inks are those of `Cause.cginc` (the paper look and the wood add a few), the letters are fonts the game has.

```
node shot.js                     # all twelve, to pictures/; needs Playwright
node shot.js 1-poster/driver     # only that one
```

`hud.js` has the three looks, `shot.js` takes the pictures.
