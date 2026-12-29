# Spray Rush at midnight

The look of Spray Rush, as pictures made before it went into the game: black light, where paint is the brightest thing in town. Whoever paints a roof lights it up in their colour. No lettering in the paint.

`pictures/roof.jpg` is taking back a block of your rival's (gold round the crosshair), `pictures/wall.jpg` running along a wall. The rooftops are made as the game makes them (`SprayMap.cs`), and every score is a count of the painted blocks.

```
pip install bpy==5.3.1 numpy scipy pillow OpenEXR
./run.sh .4 8      # small and quick; ./run.sh for full size, some minutes
```

`city.py` makes the rooftops, `moments.py` says who stands where and what is painted, `scene.py` builds it, `base.py` and `looks.py` are the look, and `hud.py` helps with what is written on the screen.

In the game it's `Assets/Resources/Spray/` (shaders), `SprayNight.cs` (colours) and `SprayGlow.cs` (light).
