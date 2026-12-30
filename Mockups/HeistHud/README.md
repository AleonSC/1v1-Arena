# Heist, a new HUD

Three looks that were made to pick from. **`3-panel` is the one in the game** (`HeistHud.cs`, `HeistPanel.cs`; `Tools/HeistFrames` draws it). There, signs hang below the score instead of from the top of the screen. Each picture shows the same four moments: the thief cutting the glass, the thief in the lockdown, the guard hearing an alarm, and the guard on the cameras.

- **`1-labels`**: the museum's own signs. White labels, "You are here", and a pink "Temporarily removed" card for whatever has been stolen.
- **`2-plan`**: the plan of the job, taped up and scribbled on. The thief has a blueprint, the guard has a sheet of paper and sticky notes.
- **`3-panel`**: the alarm panel from the guard's office, along the bottom of the screen. Alarms light a window and the room on the map.

The same in all three:

- The money is shown as what has been taken and what's still on show, not only as a number.
- Every ability has a picture, its key, how many are left and how long until it's ready.
- The clock belongs to the look, in place of the shared pixel one.
- Nobody learns anything the game doesn't tell them now.

The museum, hands, people and loot are the game's own models (`Art/Heist`).

```
pip install bpy==5.3.1 numpy scipy pillow
for n in cut run hunt screens; do python3 scene.py $n .8 28; done    # the views, some minutes each
python3 loot.py                                                       # the eight things to steal
python3 shoot.py                                                      # puts the looks over them -> pictures/
```

`parts.py` has the floor plan, the icons and what is going on in each moment; `looks.py` is the three looks.
