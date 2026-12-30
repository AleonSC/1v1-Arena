# Sword duel mockup

A playable sketch of precise sword fighting. Open `index.html` in a browser. The game made from it is Flesh Wound (`Assets/Scripts/Scenarios/FleshWound`), with these rules in C#. The game's physics have moved on since (falling bodies, dropped and stuck swords, stabs, the shield arm): `Sim/` there is what counts.

- `sim.js`: the rules, with no drawing. The numbers to tune are in `Rules`, the anatomy is in `Kinds`, the bots are in `Levels`.
- `index.html`: the picture, sound and controls. Bodies are drawn exactly where the rules test them.
- `test.js`: `node test.js` checks the rules.

How a hit works: the edge or point meets the body with some speed, and that energy is spent going through skin, flesh and bone.
Whatever it touches on the way in stops working. There are no hit points and there is no attack button.

- **Shield**: held up on the other arm, it stops whatever crosses it. It costs breath, slows your feet and weakens your sword arm.
- **Stuck blades**: flesh grips a deep blade, and bitten bone grips it hard. A steady pull won't do: only a flick of the mouse is strong enough.
  Straight back pulls it out. Across the blade turns the sword into a lever on the limb.
- **Joints**: limbs have weight and muscle, so forces move them. Each joint has a natural range (`Bends`). A knee or an elbow forced past its end breaks,
  and only then does it bend the wrong way. Fallen bodies follow the same limits.
