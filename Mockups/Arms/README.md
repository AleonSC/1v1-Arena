# Sold Separately: better arms

**In the game.** Open `index.html` to compare every dodge, before and now.

![](pictures/arms.jpg)

**Why they bent oddly:** the poses said where a hand goes, and the shoulder and elbow had to follow, whatever that took. Measured over each dodge:

| | Before | Now |
|---|---|---|
| Side slide | shoulder 110° further than it goes | fine |
| Lean | wrist 46° further than it goes | fine |
| Limbo | both shoulders up to 26° too far back | fine |
| Dive | shoulder 18° and wrist 24° too far | fine |
| Dive, slide, flip, duck | elbows locked straight 26 to 50% of the time | never |

**What changed:** the dodges say how the shoulder, elbow and wrist are bent, arms swing round the shoulder from one pose to the next, and a last check keeps wrists and elbows within limits (`Stance.Arms.cs`, `Stance.Yard.cs`). The model itself is as it was, and so are arms that hold the blaster. Darts go by where the arms are: seen from the other side, there's within 2% as much to hit.

- `run.sh` writes the right side again after a change to the game (`Tools/ArmPoses` measures the arms; the limits are in `Joints.cs`).
- `mesh.py` takes the player and the mat out of the game's files, `pictures.js` makes the picture.
