# Last Two Standing: a gritty soldier duel

A mockup for a new game: the last two soldiers of a battle hunt each other through one ruined street, fast on their feet and short on ammunition.

Open `index.html` in a browser to play it against a bot or to watch two bots, or see `pictures/`. It also takes a gamepad or a phone's touch screen. It isn't a game in Unity yet, and there is no second player.

| | Keys |
|---|---|
| Move, sprint | WASD, Shift |
| Slide or crouch, dive | C, V |
| Jump, vault, climb a wall | Space (keep holding to climb) |
| Fire, aim, reload, punch | Left click, right click, R, F |
| Primary, sidearm, fists | 1, 2, 3 |
| The two gadgets | Q, E |

Rules it plays by, all open to change:

- **Ammunition** is all you carry: assault rifle 48, SMG 60 or sniper rifle 8, and pistol 20, shotgun 8 or crossbow 5 (bolts can be picked up again). After that it's fists.
- **Two gadgets of six**: flashbang, smoke, frag grenade, grappling hook, decoy clone, arm shield. The shield stops 130 damage from the front, and only the sidearm can be used with it.
- **Suppression**: a bullet that passes close shakes your aim, blurs and darkens the edges of your view and dulls the sound. It wears off in cover. A sniper's bullet does it most, the bot's aim suffers too.
- **A flare** at 80 seconds shows both of you where the other is, so nobody can hide a round out.
- Best of three.

Files:

- `sim.js` has the rules (guns, gadgets and suppression at the top), `map.js` the street, `bot.js` the bot, `soldier.js` the poses, `sound.js` the sounds, `view.js` draws, `main.js` has the keys, camera and menus.
- `node check.js` lets bots fight 18 matches with different kits and checks that they end and that nobody gets stuck or leaves the map.
- `node shot.js` takes the pictures again (see the top of the file).
- `make_models.py <Model-Storage> <folder>` and then `make_textures.py <Model-Storage> <folder>` make `art_data.js`: guns, wrecks, rubble and textures from the Model-Storage repo, and both soldiers, dressed on its Survivor.
- `three.min.js` is three.js r160 (MIT licence). `fonts/` has Saira Condensed and Saira Stencil One (SIL Open Font License).
