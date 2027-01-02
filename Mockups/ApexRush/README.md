# Apex Rush: four new tracks

The pictures the four were first drawn as. **All of them are in the game now**, and each race picks one at random: these four or the city. Each has its own neon and its own hour of the day.

![](pictures/0-plans.jpg)

Yellow line: the start. Yellow triangles: jumps. Coloured roads: the side lanes.

| | Hour | Neon | The road | Side lanes (tunnel, high, narrow) |
|---|---|---|---|---|
| `1-breakwater` | Midnight, in a storm | Harbour bars, cranes traced in light; red and green walls | 4.4 km, square corners, wet, a long bridge | DRY DOCK, CRANEWAY, STACKS |
| `2-switchback` | Sunrise | A ski town: snowflakes, lit trees, cable cars; ice blue and orange walls | 5.4 km, hairpins up, flat out down | OLD MINE, RIDGE, PINES |
| `3-red-mesa` | Hot afternoon | A desert strip: motels, diners, a canyon with drawings of light; teal and pink walls | 5.2 km, long straights, most air | CULVERT, THE ARCH, SLOT |
| `4-high-orbit` | First light at the edge of the Earth | Space motels, sails, a glowing grid in the road; violet and mint walls | 4.0 km, crosses over itself | AIRLOCK, SOLAR SAIL, CARGO BAY |

- Switchback's last jump comes a little earlier in the game than on the plan, so that nobody lands in the turn-off to the PINES.
- The roads are in `Scenarios/ApexRush/Sim/Layout.cs`, what stands along them in `Scenarios/ApexRush/Procedural/Worlds/`. To see the ones in the game without Unity: `Tools/ApexPress`.

# An intro before the countdown

**In the game now**, on all five tracks: `Scenarios/ApexRush/Sim/Intro.cs` has its times. 28 seconds, then the countdown. It can be skipped.

![](pictures/5-intro.jpg)

| | Second |
|---|---|
| The road is laid along its length, slab after slab, from one point. The camera stands still | 0 |
| Cuts to wider and wider still shots; the world rises from the same point and follows the road, until the whole map is there | 2, 3.6, 5.2 |
| Quiet, low on the road, going very slowly from its left side to its right | 8.8 |
| The music starts, a car flies over the camera and lands | 12 |
| The other cars out of their portals, a quick shot each | 13.6 |
| They stand on the grid | 17.6 |
| Red, slowly | 19.2 |
| Blue, slowly | 22.4 |
| Round your own car, until the camera is behind it | 25.6 |
| 3, 2, 1 | 27.6 |

The whole film with sound: `Tools/ApexIntro/film.sh 0 intro.mp4`. The first number is the track.
