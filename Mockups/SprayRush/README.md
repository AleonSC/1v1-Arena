# Spray Rush at midnight

The look of Spray Rush, as pictures made before it went into the game: black light, where paint is the brightest thing in town. Whoever paints a roof lights it up in their colour. No lettering in the paint.

`pictures/roof.jpg` is taking back a block of your rival's (gold round the crosshair), `pictures/wall.jpg` running along a wall. The rooftops are made as the game makes them (`SprayMap.cs`), and every score is a count of the painted blocks.

```
pip install bpy==5.3.1 numpy scipy pillow OpenEXR
./run.sh .4 8      # small and quick; ./run.sh for full size, some minutes
```

`city.py` makes the rooftops, `moments.py` says who stands where and what is painted, `scene.py` builds it, `base.py` and `looks.py` are the look, and `hud.py` helps with what is written on the screen.

In the game it's `Assets/Resources/SprayRush/` (shaders), `SprayNight.cs` (colours) and `SprayGlow.cs` (light).

# Four new maps

Pictures from before they went into the game. The same night, paint and net, but each with its own neon and something that moves.

![](pictures/maps/0-plans.jpg)

Red and blue dots: where the two begin. Yellow squares: pads.

| | What it is | What's new |
|---|---|---|
| `1-yard` | Long lanes: two viaducts beside a station, parked carriages, a footbridge over it all | **A train runs through each way**: ride on the roof |
| `2-docks` | A cargo ship between two quays stacked with containers | **Cranes swing containers across**: a lift from quay to ship |
| `3-funfair` | A big top you can climb, with a roller coaster to run round it | **The big wheels turn**: the way to the highest spots |
| `4-factory` | Saw-tooth roofs, silos, pipes and conveyors | **Chimneys puff**: step on one and be blown up |

- As large as the rooftops, and the same after half a turn, so fair for both.
- `python3 maps.py` goes over each by the rules of the game's own `SprayNav.cs`, with nothing moving: 99 to 100 of 100 places can be reached and left again (99 or more on the rooftops), and there are 3,600 to 4,800 blocks to paint (3,300 to 3,700 on the rooftops).
- All four are in the game now, block for block (`SpraySites.cs`), with everything that moves. Each match gets one of them or the rooftops, at random. `Tools/SprayPress` checks them and draws them as the game does.

`./maps.sh` makes the pictures (`./maps.sh .4 8` for a quick look). `maps.py` has the four designs, `sites.py` their looks, `mapshot.py` the camera, `mapsheet.py` the finished pictures.
