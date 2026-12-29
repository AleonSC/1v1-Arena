# Apex Rush: four new tracks

Mockups to pick from. **Nothing is in the game yet.** Each has its own neon and its own hour of the day.

![](pictures/0-plans.jpg)

Yellow line: the start. Yellow triangles: jumps. Coloured roads: the side lanes.

| | Hour | Neon | The road | Side lanes (tunnel, high, narrow) | Winner's race |
|---|---|---|---|---|---|
| `1-breakwater` | Midnight, in a storm | Harbour bars, cranes traced in light; red and green walls | 4.4 km, square corners, wet, a long bridge | DRY DOCK, CRANEWAY, STACKS | 133-138 s |
| `2-switchback` | Sunrise | A ski town: snowflakes, lit trees, cable cars; ice blue and orange walls | 5.4 km, hairpins up, flat out down | OLD MINE, RIDGE, PINES | 169-178 s |
| `3-red-mesa` | Hot afternoon | A desert strip: motels, diners, a canyon with drawings of light; teal and pink walls | 5.2 km, long straights, most air | CULVERT, THE ARCH, SLOT | 153-162 s |
| `4-high-orbit` | First light at the edge of the Earth | Space motels, sails, a glowing grid in the road; violet and mint walls | 4.0 km, crosses over itself | AIRLOCK, SOLAR SAIL, CARGO BAY | 116-129 s |

- The roads are real: the game's own track code builds them, and its bots raced each one 8 times. Every car finished every race inside the game's 240 s. Switchback comes closest: its last car came home at up to 222 s.
- In 7 of High Orbit's 8 races the bots left one of the four roads unused.
- The pictures are drawn outside Unity, with the game's cars and its shaders carried over. The cars in them are placed by hand.

```
./run.sh          # tracks, test races and pictures, under a minute; ./run.sh .5 for a quick look
```

Needs .NET 8 and Playwright. `Layouts.cs` has the four roads, `Themes.cs` and `shaders.js` the light and weather, `Harbour.cs`, `Pass.cs`, `Mesa.cs` and `Orbit.cs` what stands along them, `Neon.cs` the signs, `sheets.js` the finished pictures.
