# No Picnic: a tower defense for two, in a storybook

A mockup for a new game: each of you guards a picnic. Build a maze of ketchup and juice boxes on your lawn, and spend the same sugar on bugs that go for the other one's lunch. Nothing of it is in Unity yet, and the name is only a working title.

Open `index.html` in a browser to play it against a simple bot, or to watch two of them. Or see `pictures/`:

| | |
|---|---|
| ![](pictures/1-title.jpg) | ![](pictures/2-your-lawn.jpg) |
| ![](pictures/3-it-gets-busy.jpg) | ![](pictures/4-the-raccoon.jpg) |
| ![](pictures/5-close-up.jpg) | ![](pictures/6-over.jpg) |

**Asked for:** a tower defense.

**The look: storybook.** Picked out of six: watercolor and pencil on paper, fading out at the edges. The picnic, the bugs, the towers and the rules were the same in all of them. The others, at one and the same moment:

| Felt, the first one | Clay |
|---|---|
| ![](pictures/look-felt.jpg) | ![](pictures/look-clay.jpg) |
| **Paper** | **Cartoon** |
| ![](pictures/look-paper.jpg) | ![](pictures/look-cartoon.jpg) |
| **Pixel** | **Storybook** |
| ![](pictures/look-pixel.jpg) | ![](pictures/look-story.jpg) |

**The maze stays.** The other way was Bloons: a fixed path, towers anywhere beside it, and bugs in layers. Decided against.

**How it goes:** twelve things to eat each. A bug that gets through takes one and has to carry it all the way back to the anthill. Squash it before that and it drops it. If it makes it, the food lands on the other blanket. Most lunch after four minutes wins, or right away if the other blanket is empty.

| Build | Sugar | |
|---|---|---|
| **Juice Box** | 5 | Only a wall, for the maze |
| **Ketchup** | 20 | Quick squirts at one bug |
| **Salt Shaker** | 30 | Slows everyone around it, and hurts snails |
| **Shaken Soda** | 45 | Goes off in a whole crowd, but not at fliers |
| **Fly Swatter** | 40 | Hits hard, right next to it. Made for wasps |
| **Magnifying Glass** | 65 | Burns hotter the longer it stays on one bug. Useless while the cloud's shadow is on it |

| Send | Sugar | |
|---|---|---|
| **Ants** | 12 | Six of them |
| **Beetle** | 25 | Shrugs off the small stuff |
| **Grasshoppers** | 30 | Jump right over the maze |
| **Wasps** | 42 | Fly straight for the food |
| **Snail** | 60 | Slow. Everyone behind it slides along on its slime |
| **The Raccoon** | 160 | After 1:40. Takes three things, and knocks over what it passes |

**Suggested, all open to change:**
- **Sending pays.** Every bug you send raises what you get every eight seconds, for good. So it's always sugar for your own lawn now, or more of it later. The raccoon pays nothing.
- **You have a hand in it.** Click a bug to slap it, click dropped food to put it back.
- **You can't wall yourself in.** There always has to be a way through, and a white thread shows which.
- **Towers get stronger twice.** Each yellow button on the base is a level.
- **Both get the same wild bugs**, and for the last 75 seconds a lot more of them, so a lead isn't safe.

**To decide:** the name, whether four minutes is right, and how it plays with a controller: a cursor on the lawn would do it, but each of you needs to see prices at the same time.

Bot against bot, both sides win about equally often, and a good bot always beats a clumsy one. No two people have played it yet.

Controls: 1 to 6 picks what to build, then click your lawn on the left, or drag to build a row. Esc or right click puts it away. Click a tower for stronger (F) or take away (X). Q to Y sends bugs, M turns the sound off.

- `rules.js` has the rules and all the numbers (at the top), `bot.js` the rival.
- `look.js` has the storybook look, and the five others: what each changes about the material, the lawn and the light. `index.html?look=clay` still opens one of those.
- `felt.js` is the kit of shapes (and the felt, from the first look), `models.js` makes everything out of them.
- `view.js` draws the match, `main.js` is the page, `sound.js` makes the noises.
- `node check.js` checks the rules and has bots play against each other, `node play.js` clicks through the page like a player, `node shot.js` takes the pictures again. The last two need Playwright.
- `three.min.js` is three.js r160 (MIT licence), the fonts are Chango and Outfit (SIL Open Font License, in `fonts/`).
