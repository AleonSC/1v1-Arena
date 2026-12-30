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
- The roads are in `Scenarios/Racing/Sim/Layout.cs`, what stands along them in `Scenarios/Racing/Procedural/Worlds/`. To see the ones in the game without Unity: `Tools/ApexPress`.

# An intro before the countdown

A mock-up; **it isn't in the game**. Neon City, 30 seconds with the countdown.

![](pictures/5-intro.jpg)

| | Second |
|---|---|
| The road is laid along its length, slab after slab, from one point | 0 |
| The city rises from the same point and follows the road round | 2.2 |
| Quiet, low on the road, looking down it | 7.3 |
| The music starts, a car flies over the camera and lands | 10.2 |
| The other cars out of their portals, a quick shot each | 11.8 |
| They stand on the grid | 15.8 |
| Red, slowly | 17.4 |
| Blue, slowly | 20.6 |
| Behind the player's car | 23.8 |
| 3, 2, 1 | 25.8 |

The whole film with sound: `Tools/ApexIntro/film.sh 0 intro.mp4`. The first number is the track; only the city (0) has been looked at.
