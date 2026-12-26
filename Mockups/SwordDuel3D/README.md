# Sword duel mockup in 3D

The 3D sister of `Mockups/SwordDuel`: the same rules of steel, flesh and joints, seen over the fighter's shoulder. Open `index.html` in a browser (it loads three.js from the web).

- `sim.js`: the rules, with no drawing. Numbers to tune are in `Rules`, the anatomy is in `Kinds`, the bots are in `Levels` and `Attacks`.
- `index.html`: the picture, sound and controls. Bodies are drawn exactly where the rules test them.
- `figure.js`: the fighters' bodies, clothes, sword and shield, skinned over the skeleton the rules move, and the limbs that come off.
- `test.js`: `node test.js` checks the rules, `node test.js shield` only the checks with that word. Strikes in it go through the cursor, like a player's.

How the sword is steered:

- **Hand**: the mouse steers, and the ring on screen stays on the sword hand. The dot is the rules' cursor, below.
- **Point**: goes under that cursor, on a dome as far out as the arm reaches. The blade follows the path the cursor drew, not the shortest way there.
- **Reach** (left click): stretches the arm. The point travels straight at what's under the cursor, so this is how to thrust. In a fast swing (`whip`) the arm goes out by itself.
- **Edge**: the wrist turns the edge towards where the blade is headed, but only so fast (`roll`). A straight swing cuts. A last-moment change of line lands with the flat, which only knocks. The two dashes on the ring show the edge's line.
- **Stuck blade**: with the arm drawn in, flicking the mouse towards you wrenches it out. With the arm out, flicking any way levers the limb.
- **Distance**: the dot turns red when the part it names can be reached from where you stand.
- **Limbs**: a cut that breaks the bone, or goes `sever.deep` deep, from a fast blow with a true edge, takes the limb off (`sever`). The rest of the fight goes on without it.
- **Bots** raise the shield on the side your blade is drawn back to (`wary`, `ward`), and meet a blow on its way with shield or sword (`shields`, `parry`).
- **Crouch** (C): under high swings and near enough to the ground for legs, at half the pace. Bots duck too (`duck`).
- **Body** (`balance`): the trunk is a weight held up by muscle, not nailed in place. Blows, shoves, stuck blades and your own swings tip it, turn the shoulders and snap the head. Past `stagger` the feet chase the body, past `fall` it goes down, lies there (`lie`) and gets up from wherever it ended. Losing a leg or breaking a knee floors you too.
