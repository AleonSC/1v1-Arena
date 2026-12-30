# Hard Shoulder: four looks

A mockup for a new game, one against one (the name is a working title). An action hero drives a truck with an EMP in the trailer out of the city; an assassin climbs along the outside to get into the cab. Nothing of it is in Unity yet. The driver is blue, the assassin red.

| | Look |
|---|---|
| `1` summer | 90s summer blockbuster: golden hour, lens flare, black bars |
| `2` rain | 80s Hong Kong action film: neon, rain, film grain, two rows of subtitles |
| `3` cover | the painted box of an 80s rental tape |
| `4` titles | a 60s thriller's title sequence in cut paper |

Four moments in each: `a` the drive (first person, the assassin is only seen in the mirrors), `b` an attack through the window, `c` the climb (the assassin, third person), `d` after the truck has stopped.

**The idea**
- Mostly on rails: the truck drives itself, you steer around what's in the way. Hits don't damage it, they slow it for a while. Too slow, and the EMP goes off.
- The truck's speed is the wind: the faster it goes, the slower the assassin climbs. They choose which window to go for.
- Attacks can be dodged, countered or blocked with things from the cab. Dodging is hold and push, as in Sold Separately.
- Driver: pistol, shotgun and bat. Assassin: silenced pistol, knife and gadgets. Ammo is limited for both. Bandages heal, but you have to stop what you're doing: the assassin on the roof, the driver without steering.
- When the EMP's battery is dead the truck stops, and it's a fight with what's left.

**Open to change** (added for the mockup): third person for both after the stop, the steel clipboard as a shield, the roof as the mirrors' blind spot, the roof hatch as a third way in, gas canister and shaped charge, 30 mph as the limit, and every number.

```
pip install bpy==5.3.1 numpy scipy scikit-image pillow
export WORK=/tmp/hardshoulder
python3 shots.py summer drive .4 12     # look, moment, size, samples; the pictures are .75 28, titles 1 12
python3 press.py summer-drive           # film, rain, paint and paper
node shot.js $WORK summer-drive         # the UI on top, into pictures/
```

`cast.py` makes the two people (with shapes from `../HangTime/make_people.py`), `truck.py` the truck and what's in it, `road.py` the city, traffic (the cars are Getaway's) and fire, `paper.py` the cut-paper look. The fonts are from Google Fonts under the SIL Open Font License; Noto Sans TC is cut down to the characters used here.
