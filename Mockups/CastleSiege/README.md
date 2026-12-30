# Castle Siege: four layouts for its UI

**`1-tabs` is the one that was built** (`SiegeHud.cs`); `Tools/SiegeFrames` draws it as it is in the game. Each layout is shown at the same two moments: building in the truce, and at war with the catapult in hand.

- **`1-tabs`**: one bar along the bottom with four tabs, up to four large buttons on each.
- **`2-flanks`**: everything at once, in groups down the left side, with the troops on the right.
- **`3-wheel`**: nothing but the gold until a key is held, which brings up all the tools in a wheel.
- **`4-truce-and-war`**: the bar holds what there is to build in the truce, and changes to the weapons and troops once the war starts.

Different in the game from the mock-up: the kings are on either side of the match score, which was left out of the mock-ups, with the clock and the wind under it.

`behind-build.jpg` and `behind-war.jpg` in `pictures/`, and the pictures of the tools in `pictures/icons/`, are for `Tools/SiegeFrames`.
