# Sold Separately: better arms

A mockup: **not in the game yet.** Open `index.html` to compare every dodge, now and proposed.

![](pictures/arms.jpg)

**Why they bend oddly:** the poses say where a hand goes, and the shoulder and elbow have to follow, whatever that takes. Measured over each dodge:

| | Now | Proposed |
|---|---|---|
| Side slide | shoulder 110° further than it goes | fine |
| Lean | wrist 46° further than it goes | fine |
| Limbo | both shoulders up to 26° too far back | fine |
| Dive | shoulder 18° and wrist 24° too far | fine |
| Dive, slide, flip, duck | elbows locked straight 26 to 50% of the time | never |

**What changes:** the dodges say how the shoulder, elbow and wrist are bent, arms swing round the shoulder from one pose to the next, and a last check keeps wrists and elbows within limits. The model itself stays as it is, and so do arms that hold the blaster.

**To put it in:** `git apply Mockups/Arms/arms.patch`. With it, the tests of Sold Separately and the den (`DenTests`) pass. Darts go by where the arms are: seen from the other side, there's within 2% as much to hit.

- `run.sh` writes the poses again after a change to the game or the patch (`Tools/ArmPoses` measures them; the limits are in `Joints.cs`).
- `mesh.py` takes the player and the mat out of the game's files, `pictures.js` makes the picture.
