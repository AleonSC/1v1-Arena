# Kick the Can, in three looks

Pictures from before the game was made, to settle on its look. **It became the camcorder first, and then the clay**, still seen through that fisheye lens: see `Assets/Scripts/Scenarios/KickTheCan.cs` and `Art/Tin`. Two kids fight over one can: whoever has kicked it the most when time runs out wins, and both can sabotage the other.

- **`1-clay`**: a stop-motion set. The can hangs on the animator's wire. Sabotage: banana peel, a can full of bricks, a dog that runs off with it.
- **`2-chalk`**: everything is drawn on the street, only the can is real. Sabotage is drawn too: a hole, a banana peel, a spring.
- **`3-camcorder`**: a home video from 1996, through a fisheye lens. Sabotage: a string on the can.

```
pip install bpy==5.3.1 numpy scipy pillow Hershey-Fonts
./run.sh .4        # all three at once, small; ./run.sh for full size
```

`kids.py` has the kids, the can, the dog and the street. It builds on `Mockups/Carnival/kit.py`.
