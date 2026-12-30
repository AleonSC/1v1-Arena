# Robbers and Robbers

The pictures that settled the look of a game about two burglars who happen to rob the same mansion on the same night. **This look was picked**, and the game was built after it: `Assets/Scripts/Scenarios/Robbers/`. Its models are made from the ones here, see [Art/Robbers](../../Art/Robbers/README.md).

- **`pictures/0-title`**: the name, and the two of them.
- **`pictures/1-play`**: as you play it, here as red. You've thrown a vase into the living room, and a guard comes to look where blue is.
- **`pictures/2-shove`**: close by. A shove into a suit of armour, and the guard has seen it.

The look is the cartoon behind the titles of a sixties caper: flat gouache, one colour a room, and an ink line that sits a little beside it.

- **What you can't see into** is violet, with thin lines. You see the furniture, but no guards, loot or rival; only the rings of the sounds they make.
- **Red and blue** belong to the two thieves. Nothing else has them.
- **A guard's torch** is a flat slice of light: yellow while looking, orange once they've seen somebody.

```
pip install bpy==5.3.1 numpy scipy pillow
./run.sh        # all three; ./run.sh .5 for a quick look
```

`house.py` has the mansion, the people, the three moments and who can see what; `caper.py` draws them; `kit.py` and `draw.py` are the tools.
