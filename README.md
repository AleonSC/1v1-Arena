# 1v1 Arena

2-player Unity game, over LAN, online or against a bot, with room for four friends in an online lobby. Each round is a different mini-game ("scenario") in any
perspective or theme. The round winner gets a point, then the game switches to a new scenario.
First to 10 wins, or 15, 20 or 25 if you want more of it. Now and then a wildcard turns up in between: *The Handoff*.

## Run it
1. Unity Hub → **Add project from disk** → select this folder (Unity 6.7 LTS, 6000.7.1f1).
2. Open any scene (the empty default is fine) and press **Play**. The game boots itself — no setup. Scripts that change while you play, after a git pull for instance, wait until you press Stop.

## The living room
There is no main menu: you come home through the front door into a 90s living room, and up to three friends come in after you, online.
- **Walk** with W A S D or the arrows (or a gamepad), **use** things with Space / Enter, or just click on them. What you're at, and what you point at, has a **golden outline**. Only you see yours.
- **Look around:** Q and E, a drag with the right mouse button or the right stick turn the room. Walking goes by what you see, and all the other rooms are turned the same way, so nothing changes when you walk in. Sitting down puts the view back the way it was.
- **First person:** **V**, the button at the top or a press on the right stick shows the room through your own eyes, and the same again takes you back out. Look with the mouse (or Q and E, or the right stick) and click (or press Space) to use what's within reach: only that has an outline and a label, wherever you look. The game remembers which one you like.
- **Sprint:** hold left Shift (gamepad: press the left stick) to walk quicker. Not while you crouch or have the camera in your hand.
- **Crouch:** hold C or left Ctrl (gamepad: B). You can creep about like that, and in first person your eyes go down too.
- **The neighbourhood:** outside there's a real street, with houses, trees and lamps. Cars drive by, turn at the corner and stop at the stop sign, and people walk past: some with a dog or a kid, some jogging. Friends online see the same ones. You see it through the front door, the garage, the bedroom's windows and over the backyard's fence, but you can't walk out there.
- **Emotes:** hold **T** (gamepad: X) for a wheel, point at one with the mouse or push the way you'd walk, and let go or click: *Wave, Clap, Dance, Flex, Bow, Laugh, Facepalm* or *Shrug*. A tap does the last one again. You dance until you walk off, and all of them work crouched too.
- **Sit down** on the couch in front of the TV, the floor, a bean bag or a bar stool. You pull out a controller and plug it in, and once everybody's plugged in the TV shows the match setup. Until then each TV replays a random game in low resolution: the last ten seconds of the latest round of it that was played on your machine. A game you haven't played yet only turns up if a round of it came with the game (in Unity, **Tools → 1v1 Arena → Ship My TV Highlights** puts yours in, with the shots for the list of games). Before your very first round, the TVs show the menu's pixel pictures. While others play at a TV, it shows the game they're in.
- **Pick games:** they're one long list. Scroll with the mouse wheel, the bar next to it, or up and down; left goes back to the top and right to START, or READY. Point at a game and a window opens on the right with **four shots of it**, from the latest round of it on your machine. If you've never played it, they're the ones that came with the game, or else its menu picture. To make those: in Unity, **Tools → 1v1 Arena → Film Every Game** plays 15 seconds of every game that has no shots yet, against the bot, and puts them into `Resources/Den/Tv/Clips/`. It looks better if you play along. Leave the match to stop; next time it goes on from there.
- **Search:** click the box above the list, or go up to it from *All games*, past *Favorites*, and press Space, and type. It looks at the names, and from three letters on also at the line below the shots ("gun" finds Pop 'Em). Enter goes to what it found, the X clears it. The top row then picks everything that was found. With a gamepad: A opens the box, up and down change the letter, right adds one, left takes it away, and A is done. It only offers letters that a name can go on with.
- **Sort:** the button next to it goes from *Oldest* to *Newest*, *A to Z*, *Picked* (what you've ticked on top) and *Most wins* (rounds won on this machine). It's remembered. The order only changes when you press it or search, never while you tick.
- **Favorites:** click the heart on a game, or press F (X on a gamepad) while you're on it, and the same again takes it off. The *Favorites* button above the list shows only those. They're remembered on this machine.
- **Genre:** the button next to it goes through the genres, the arrow on its left goes back. Search, *Favorites* and genre work together, and the top row picks everything that's left. Each time the menu comes on it begins with all games.
- **Complexity:** the bars on a game's picture. One is *Simple*, two *Busy*, three *Packed*: how much there is to do and to watch, not how hard it is to win.
- Each player ticks the games they want. A red 1 and a blue 2 on every game show who picked it. *Same as 1 / 2* takes over the other's list. Set **First to** to 10, 15, 20 or 25. **Handoff** below it turns the wildcard off or back on; online both are up to the first player. Next to it is what the winner gets paid: more games ticked and a longer match, more money.
- **READY:** the match starts once **both of you** have pressed it, and you can only do that when you've picked the same games. The button shows who is ready. Press it again to take it back. If the games, *First to* or *Handoff* change, nobody is ready any more. Against the bot it says START, and one press is enough.
- **What's this game?** Click the **!** next to its name, or press **Q** (gamepad: Y) while you're on it. It shows the goal, the rules and the controls. The same button, Space or Esc closes it.
- **The game nook**, for those who wait: a clubhouse in the wall behind you, a step up, with a brick wall and a neon sign. Press **GAME NOOK** at the bottom of the screen or turn the room and walk in. Take **Connect Four, Reversi, Chess & Checkers**, the **deck of cards** or the **Wobbly Tower** off the shelf and sit down at the table: it starts once somebody sits across from you. There's a **bench** for whoever would rather watch. Chess & Checkers asks which: **Chess, Speed Chess, Checkers** or **Speed Checkers**. So does the deck: **Pairs, Blackjack, Poker, War, Go Fish** or **Crazy Eights**.
  - W A S D (or the arrows, or a stick) choose a place, Space (Enter, A) does it, or click. In chess and checkers the first press picks a piece up and the second puts it down. **Q** (Y) takes another game off the shelf. Hold down or press Esc to get up.
  - **Speed Chess** (2 minutes) and **Speed Checkers** (90 seconds) have no turns: both move whenever they like, one piece at a time. A move takes a moment to travel and only takes what's still there when it lands, so you can dodge. In Speed Chess there's no check: take the king. In Speed Checkers jumps aren't forced: take every man. When time's up, the bigger army wins.
  - **Wobbly Tower:** pull a block out of the tower and put it on top; whoever brings it down loses. Choose one (it says whether it's loose, snug, tight, or carries everything), **hold** Space (Enter, A, or the mouse button) to pull, and let go when it wobbles: once it's calm, pull on. Then the block swings over the top: press when it's in the middle, because one that sticks out shakes the tower. If you get it all the way up to 26 levels, nobody loses.
  - Whoever loses begins the next one. Nobody there? **W** (up) calls a bot over, as good as the difficulty you've set.
- **The hallway**, next to the nook: on the right as you walk down it is your own room, bare until you furnish it, with your clothes in its **closet**. Press **MY ROOM** or walk in. On the left the bathroom door is ajar, but you can only look in, and your parents' door at the end stays shut.
- **Your own room** starts out empty. Everything for it comes from the catalogue's last pages: beds, desks, shelves, rugs, lamps, posters, instruments, a telescope and more. What comes out of the parcel finds itself a place.
  - **Arrange it:** press **Q** (Y, standing still) in there, or the **ARRANGE** button. Pick something with A and D or click on it, move it, **Q** turns it, Space or a click puts it down, and **V** (right stick) stows it in the basement for later. Small things go on top of furniture, signs and posters on the walls.
  - **Expansions** push out the walls: one makes the room wider, one longer. There's also a **window nook**, a **reading nook** and a **round window** to put into the wall, and **Closet on Wheels** lets you move the closet.
  - **Use what's in it:** lamps switch on and off, and dim, like those in the rest of the house, the stereo, guitar and drums make noise, and there's a telescope, a hoop and a teddy.
  - **Slot cars:** four track sets. Hold Space (Enter, A, RT, the mouse button) for speed and let go before the curves, or you fly off. Race a friend online, or the bot.
  - **Virtual pets:** the *Pocket Pet* and the *Space Egg* hatch, get hungry, bored and dirty, sleep at night and grow up, also while you're away. How well you look after them decides what they become. They never die, but they do get offended.
  - Online, visitors see it as you've furnished it and can race and make noise, but not move anything.
- **The basement**, under the garage: the door is in the kitchen's near wall, next to where everybody's height is marked, and the stairs go down to the right. Press **BASEMENT** or walk down. Whatever you've bought for your room and aren't using stands there in boxes, on the shelves and in piles around them. Online, visitors see what the host has.
- **The kitchen**, behind the bar on the left: press **KITCHEN** over its doorway or walk in, and open the fridge. Pick a snack and eat it. It helps you in your **next match**, whatever games come up, and until then everybody in the room can see what you had:

  | Snack | In your next match | In the room |
  |---|---|---|
  | **Pizza Slice** | the first round you lose doesn't count | slices circle round you |
  | **Hot Wings** | the next win is worth 2 points, yours or theirs | a red head, steam out of your ears, fire when you breathe |
  | **Fortune Cookie** | before a round, swap the game for another one, once (**S**, or click) | sparks, and your fortune over your head |
  | **Grape Soda** | draws go to you | bubbles |
  | **Mac & Cheese** | when they need just one more and you're behind, your next win is worth 2 | a golden glow and flying macaroni |
  | **Garlic Bread** | whatever the other one ate does nothing | a green cloud and flies, and whoever comes near holds their nose |

  - One snack a match. A rematch from the winner's screen has none: go back to the room for that. In *The Handoff* they do nothing.
  - There are leftovers in the fridge to begin with. For more, order from the **last pages of the catalogue** ($1.25 to $2.75, there after your next match). Fetch the parcel at the front door and it all goes in the fridge.
- **The yard** is behind the sliding glass door on the right. Click it, or press the use button next to it, to open or close it: it stays that way, for everybody, and while it's closed nobody walks through it. If you click on something on the other side, you open it on your way. You walk out onto the patio with its grill and picnic table, and a lawn with a fence all round. It's part of the house like any other room: nothing is loaded on the way, and you see who's out there through the glass, and from out there who's inside.
- **The treehouse** hangs in the yard's oak: a cabin with a stove, a bench and a porch, and nothing below it but lawn. Walk up the stairs round the trunk, or click on the cabin and you go there by yourself. Its roof comes off while you're in it.
- **The garage** is through the door in the kitchen's left wall: the band's room, with drums, amps, a loveseat, a bean bag, and a **table** with more than one game on it: **pool**, **air hockey** and **foosball**, each on a side of its own. Walk up to it and use it to play. Tap `F` (`X` on a controller) to flip it over, or hold it to keep it turning and let go on the game you want. Each game stays as you left it. With a friend at the table you both have to want it, and it waits until the balls lie still.
  - It's **eight-ball**. Whoever sinks the first ball after the break has solids or stripes, then sinks the rest of those, and the eight last. The eight too early, or on a foul, loses the game. After a foul (the cue ball goes in, or the wrong ball or none is hit first) the other one puts the cue ball where they like.
  - The mouse turns the cue, and the lines show where the balls go. **Hold** left click (or Space) to draw it back and **let go** to shoot: the longer, the harder. Right click calls it off. **Hold right click and move** for spin, **Shift** aims finer, A D and W S do the same without a mouse, **V** looks from above, Esc steps away.
  - On a gamepad the left stick aims, the right one tilts, hold A (or RT) and let go to shoot, LT with the left stick is spin, press the right stick to look from above, B steps away.
  - **Foosball** is first to 5, and your goal is always on the left. A man goes wherever the mouse is, on every one of your rods (or W S, or the left stick, slide them). **Hold** left click (Space, A or RT) to draw back and **let go** to kick: a tap is a pass, longer is a shot. **Hold right click** (Shift, LT) to keep the ball under a foot and take it along, for four seconds at most. Your men in front of the ball lift their feet by themselves. **V** (press the right stick) looks from above.
  - Alone it's practice. **Q** (Y) calls a bot over, who plays as well as the difficulty in the settings. Online whoever steps up to the table plays, and everybody else in the garage watches.
- **The attic** is over the garage. Pull the cord that hangs from the ceiling there and the stairs unfold. To fold them up again press **Q** (Y) at either end of them, or use them from the side. Up there are places for nine **trophies**, for matches won **online**: after 1, 5, 10, 25, 50, 75, 100, 150 and 250 of them. Matches against bots don't count.
  - What you haven't won yet is under a dust sheet. Once you have, the hatch glows, and the sheet comes off when you get up there. The last one is you, in gold, wearing whatever you wear.
  - Use a trophy to pick it up, then another place to put it there: the two change places. Friends who visit see yours, where you put them.
- **The instant camera** is on the little ledge by the TV, next to the **photo album**. Take it and you see through its finder: look around as in first person, walk slowly, and take the picture with Space (Enter, A) or a click. **V** (gamepad: Y) turns it round for a **selfie**, at arm's length, with room for a friend next to you. Esc (B) puts it back. There's one camera, so whoever has it has it.
  - Pictures develop in front of your eyes and go into the **album**: 120 fit. Use the album to leaf through it. Take a closer look at one to write on it, throw it out or put it on the fridge.
  - Up to six favourites hang on the **fridge**. Move the picture to where you want it, **Q** (Y) picks one of six magnets, and Space or a click sticks it on. Press **Q** at the fridge to look at them, move them or take them off.
  - Online, whoever is in a picture gets it in their own album too. No picture is ever sent: every machine takes it again for itself. So the album and the fridge's door are each player's own. The files are in the folder `Polaroids`, with [the rest of what's saved](#saves-and-updates).
- **The arcade cabinet**, from Pixel Clicker's studio intro, is for sale in the catalogue: *Vector Sector Cabinet*, $99.95, on two pages of its own. It goes into your own room, wherever you put it. It has a small demo of **Vector Sector** on it: one wave, as the DPS Soldier with the Burst SMG. Walk up to it, use it, and press Space to start.
  - W A S D move, the mouse aims and fires, right click or E is the Mag Dump. No mouse? Hold Space (Enter, A) and the gun aims by itself. On a gamepad it's both sticks, RT and LT. Esc (B) steps away.
  - One plays at a time and everybody who visits sees it, online too. It remembers the best score.
- **Wardrobe** (the closet in your room): hats, twelve masks that replace your whole head (after the hats), faces, hair, clothes, necklaces and medals, watches and bracelets, things for your back and controllers, some with absurdly long cords. About half has to be won: rounds, matches, streaks, a certain game, or by trusting each other in *The Handoff*. Trophies turn up on the shelf over the couch. *Owned only* (Q, Y on a gamepad, or click) skips whatever you haven't got yet.
- **Shop by mail:** a catalogue lies on the small table in the kitchen, next to a shoebox with your **life savings** ($21.35 of game money to start with). Tick what you want (wide-leg jeans are $20), seal the cash in the envelope and take it to the slot in the front door. Clothes and snacks take 1 match to come, things for your room 2 or 3. Then there's a parcel on the doorstep: open the door, and unpack it. Clothes go straight on, snacks go in the fridge.
  - **Wormhole shipping** doesn't wait for a match. On the order form, below the last row of the pages, *Regular mail* is paid by Mom and takes as long as ever; the *Wormhole* costs **$2.00** for the whole order, and it's here right away. The slot in the front door glows for as long as you hold the envelope. Put it in and the slot tears open, swallows it, and about five seconds later all you've ordered comes flying out in one parcel. Everybody in the room sees it, online too.
  - **Money** is a kid's money, so it adds up slowly. Every round you win pays 10 cents. Finish a match with at least one round won and you get your **allowance**: $2 for *First to* 10. Whoever wins the match gets a prize on top, from 50 cents with one game ticked to $2 with all of them. Longer matches pay more allowance and prize, up to two and a half times as much for *First to* 25. A match you leave early pays only its rounds, and nothing moves in the mail.
  - In the catalogue W A S D (or the arrows, or a stick) go from thing to thing and turn the pages, Space (Enter, A) ticks one, or click. Changed your mind? Opening the catalogue with a sealed envelope takes the money back out. Online, the others see your finger go to whatever you look at, and your hand turn the pages.
- **VS entrance** (the last row in the wardrobe): how you come on when a match opens. *Classic* is a different taunt every time; or pick *Superhero, Moonwalk, Kickflip, Power Up, Ninja* or *Rock Star*. It plays next to the list while you choose, everybody has all of them, and online the others see yours.
- **Grudges:** whoever sold somebody out last in *The Handoff* walks around with a snake next to their name.
- **Lamps:** each has its own switch: a **left click** turns it on or off at once, from wherever you are in the room (in first person: within reach), as bright as it was set (or Space, or A, at the switch). A **right click** (LT) opens a bar with steps of 10% for how bright, up to 60% for lamps and 100% for the lights of whole rooms: click one, or use the wheel or left and right, and right click again when you're done. The floor lamp and the one on the long table are switched right at the lamp. The game nook, the kitchen, the hallway, the bedroom and the garage each have a switch on the wall by the way in.
- **Boombox** (on the bookshelf): opens an album with every tape there is. The first time you win a round of a game, even against the bot, you get its soundtrack; wins from before count too. Tapes you're still missing are dark, with the game they come from. Space (Enter, A) or a click plays one, and the same again turns it off. Two mixtapes are there from the start, and a few games have no music to win. Online everybody hears what's on.
- Also: the phone calls friends online.

### Rearrange the lobby (dev only)
In Unity's editor or a development build, while nobody is there over the network: press **F2** in the living room, or the **F2 DEV** button. Players never see it.
- **Fly** with W A S D, Q and E (Shift: faster), look with the right mouse button.
- **Click** something to choose it, click again for what's behind it, and **drag** it anywhere: across the floor, onto a table or the bar, posters along the walls. The **wheel** turns it, with Shift it goes up and down, with Ctrl it changes size, with Alt it leans. The arrows nudge it.
- **PAINT**, the last tab in the list on the left, colours the wallpaper, the trim (skirting, rails, mouldings, door and window frames, the nook's beams) and the wood boards below the wallpaper: pick a swatch or use the sliders. The trim goes through the whole house, bedroom included; the garage keeps its own wood.
- **C** copies, **Del** removes, **Z** and **Y** undo and redo, **G** switches snapping (5 cm, 15 degrees).
- **Add** from the list on the left: *LOBBY* is what's in the room already, *SHOP* everything from the catalogue for the bedroom, *YOURS* your own models. Those go into `Assets/Resources/LobbyProps/` (its `README.md` says how).
- Seats go along with what they belong to, and people walk round whatever stands there (or through it: that's a button). The two couches, the bean bag, the long table, the bookshelf and the floor lamp can be moved but not removed. If nobody gets to something any more, it says so in red.
- **F2**, **Esc** or **DONE** saves. In the editor that's `Assets/Resources/Den/Lobby.txt`: commit it and it's everybody's lobby. Until you do, a copy in your saves brings it back in a new download of the project. A development build keeps its own, for playing offline on that machine. **RESET ALL** puts everything back.
- What's built in stays: walls, fireplace, bar, TVs, kitchen and nook table. The lamps' light on the room is baked, so it stays where the lamps stood.

### Three or four of you
This needs everybody at a machine of their own (see *Play over LAN* and *Play online* below).
- **Two TVs, two matches at once.** The big one is for the first two who sit down at it. A really small one with its own console stands on the left end of the bar: whoever takes the two red stools plays on it. From the two yellow ones you watch.
- **Watch:** sit down where both controllers are taken, and you see the match they play. **Space** (A) switches between the two players' views, **Esc** gets you up again.
- **Or play a board or card game** in the nook with whoever else is waiting. The score on each TV is on your screen too, and it tells you when one is free.
- Everybody has a number and a colour in the room. In a match it's always red against blue.
- If somebody's line drops, their match waits, and joining again brings them straight back into it.

## Play solo vs a bot
Sit down, choose **VS BOT** on the TV and pick Easy, Medium or Hard. The bot comes over from next door.
You are Player 1; the bot is Player 2 (blue).

## Play over LAN
Everybody on the same network (Wi-Fi or cable), each at their own PC, no accounts or extra software:
1. **Host:** pick up the phone next to the couch (or **ONLINE** on the TV, or **MENU → PLAY ONLINE**), then **Invite friends to your room**.
2. **Friends (up to three):** pick up your own phone. The host's room is listed under **Open rooms on your network**, by the name of their PC. Click it, and you walk in.

Room not on the list?
- Allow the game (or Unity Editor) through the **host's** firewall, on the kind of network you're on (Windows: *Private* or *Public*). Port **7777**, TCP and UDP.
- On a Mac, allow it to find devices on the local network when asked.
- Guest Wi-Fi often keeps devices apart: use the normal one.
- Or type the address marked *(LAN)* on the host's phone and press **Join**.

## Play online over Steam
For friends who are somewhere else. No addresses, no router settings. Everybody needs Steam running, a copy of the game, and to be **Steam friends** with the host.
1. **Everybody:** start Steam, then the game.
2. **Host:** pick up the phone, **Invite friends to your room**, then **Invite Steam friends** and pick who.
3. **Friends (up to three):** accept in Steam's chat **with the game already open**, and you walk in. Or pick up your phone: a friend's open room is on the list there, invited or not.

- For now this runs on Valve's free test app (ID 480), so Steam says you're playing **Spacewar**. If you accept an invitation while the game is closed, Steam starts the real Spacewar instead.
- Your Steam status says which mini-game you're playing. On the test app friends only see it in your game info (right-click you, **View Game Info**).
- "In the game" next to a friend's name can also mean that they're in somebody else's test with the same ID.
- Steam connects the two machines directly where it can, which shows them each other's IP address like any direct line, and goes over Valve's relays where it can't.
- **To release the game** it needs an app ID of its own: change `App` in `Assets/Scripts/Core/Net/SteamLine.cs`, and the number in `steam_appid.txt` (Steamworks.NET writes that file into the project folder).
- **The icon** for Steam is in `Art/Icon/steam`, and builds have it by themselves. Steam only shows it in place of Spacewar's once the game has an app ID of its own. Until then: add the built game to your library with **Add a Non-Steam Game**, and pick `icon.png` under **Properties**.
- The Steam library is [Steamworks.NET](https://github.com/rlabrecque/Steamworks.NET) 2025.165.0 (MIT), in `Packages/com.rlabrecque.steamworks.net`.

## Play online over Tailscale
For friends who are somewhere else, without Steam.
1. Install [Tailscale](https://tailscale.com/download) on both PCs and sign in to the same tailnet
   (or share the host machine with your friend's tailnet).
2. Both players run the game (a build from **File → Build Profiles**, or the editor).
3. **Host:** pick up the phone, then **Invite friends to your room**. It lists your Tailscale IP (`100.x.y.z`).
4. **Friends (up to three):** pick up your own phone, type that IP (or the host's MagicDNS name) and **Join**. You walk in through the host's front door, in your own outfit.

### Once you're all in the room (LAN, Steam or Tailscale)
- Two of you sit down at the same TV, agree on the games and both press READY. The lower number plays red.
  Online, each player can use **either** key set. Either player can pause; it goes on once both are back.
- Both players need the **same version** of the game. The two check when they connect, and say so if it differs.
- LAN and Tailscale use TCP port **7777** on the host. If it can't connect, allow the game (or Unity Editor) through the
  host's firewall — Windows usually asks the first time you host.
- The red player's machine runs the match; the blue player's and the spectators' stream the picture (~30 updates/sec). Everything goes through the host's machine, so the best connection should host.
  Expect the joiner to feel the ping: next to nothing over LAN, typically 5–40 ms over a direct Tailscale connection.
- Square Up is the exception: the host sends only the buttons pressed, and the joiner's machine plays the same fight out at 60 fps. In Saber Duel, Wizard Duel, Skysunder, Heist, The Curse, Crash Test, Apex Rush, Castle Siege, Masquerade, Rainbow's End, Tightrope, Broadside, Thin Ice, Ace High, Dumpster Dive, Dead Air, Blockfall, The Monologue, Last Train, Ripcord, Cube Rage, Golden Parachute, Drop Quiz, Taken, Small Town, Hush, Moonshadow, Flesh Wound, Redline, You're Welcome, Updraft, Buzz Off, Stopgap, Floor War, The Floor Is Lava, Getaway, Claim Jumpers, Express Lane, Probable Cause, Loose Ends, Ricochet, Small Gods, Eye Spy, Say Cheese, Sold Separately, Pushover, Again, Post Haste, Pop 'Em, Kick the Can, Mixed Signals, Big Air, Draw the Line, Spare Parts, Rabbit Hole, Robbers and Robbers, Laser Tag, Run It Back, Wish You Were Here, Moon Race, Splash Page, Pointed Out, Tin Bull, Shotgun, Loose Ball, Short Circuit, Hang Time, Quiet Please, You Watch It, Guest of Horror, Small Wheels, Last Two Standing, Hard Shoulder, Floor Model, Dress Code, Double Time, Half Light, Big Crunch, No Picnic, Split the Party, The Handoff and Sumo Ring the joiner's machine draws the game itself too, from the state the host sends.
- The joiner sees the same screen as the host, except in Apex Rush, Zombie Survival, Sniper Showdown, Spray Rush, Archery Duel, Until Sunrise, Heist, The Curse, Air Hockey, Castle Siege, Wizard Duel, Skysunder, Crash Test, Rainbow's End, Tightrope, Broadside, Thin Ice, Ace High, Dumpster Dive, Dead Air, Blockfall, The Monologue, Last Train, Cube Rage, Golden Parachute, Taken, Small Town, Hush, Moonshadow, Redline, You're Welcome, Updraft, Buzz Off, Stopgap, Floor War, The Floor Is Lava, Getaway, Claim Jumpers, Express Lane, Probable Cause, Loose Ends (until the inspection), Ricochet, Small Gods (until a rocket leaves), Eye Spy, Say Cheese, Sold Separately, Pushover, Again (until somebody gets away), Post Haste, Mixed Signals, Big Air, Spare Parts, Rabbit Hole, Robbers and Robbers, Laser Tag, Run It Back, Moon Race, Pointed Out, Shotgun, Loose Ball, Wish You Were Here (the same beach, but only your own hints), Short Circuit (the same track, but your own remote), Hang Time, Quiet Please, You Watch It, Guest of Horror, Small Wheels, Last Two Standing, Hard Shoulder, Floor Model, Dress Code, Double Time, Half Light, Big Crunch (the same view, but your own aim and powers), No Picnic (the same lawns, but your own cursor and cards), Split the Party (the same table, but your own cursor and turns) and Pop 'Em (in hard mode, after the balloons), where each player gets their own full-screen view (mouse look is predicted locally).
- In Air Hockey and Thin Ice the joiner's machine plays a little ahead of the host, so their own mallet or skates answer at once. Goals, broken ice and the finish count when the host says so.
- In Ripcord the joiner's pull and shouts count at the moment they make them on their own screen, so ping doesn't spoil the timing. In Redline the joiner's whole car runs on their own machine, for the same reason.
- In Apex Rush, Getaway, Express Lane, Sold Separately, Ricochet, Ace High, Buzz Off, Claim Jumpers, Loose Ends, Mixed Signals, Small Gods, Again, Spare Parts, Rabbit Hole, Robbers and Robbers, Laser Tag, Run It Back, The Monologue, Golden Parachute, Skysunder, Wish You Were Here, Moon Race, Splash Page, Pointed Out, Tin Bull, Shotgun, Loose Ball, Short Circuit, Hang Time, Quiet Please, You Watch It, Guest of Horror, Small Wheels, Last Two Standing, Hard Shoulder, Double Time, Floor Model, Dress Code, Half Light and Big Crunch the joiner's machine runs the whole game a little ahead of the host's, so what they drive or fly, or their player, answers at once, and the host moves it with exactly what they pressed. Rams, hits on the other player, what the other one does and who wins count when the host says so.
- In Golden Parachute a roll that was in time on the joiner's own screen counts, even if it reaches the host a moment late.
- In Cube Rage the joiner's pieces move at once; the host is told after.
- In Updraft the joiner's plane leaves at the moment they let go on their own screen, and their gusts count from when they blew them.
- In Drop Quiz a buzz counts from when it was pressed on the joiner's own screen, so ping doesn't decide who was first.
- In Crash Test the joiner's jab goes for what was on their own screen when they clicked, so ping doesn't make it miss.
- In Post Haste you punch, block, dodge and fake at once, and what lands is up to the host.
- In Pushover the joiner's own chute moves at once; coins, rams and gates come from the host.
- In Pop 'Em the joiner's own player aims, moves and fires at once; what was hit, the host decides.
- In Kick the Can the joiner's own player runs and kicks at once; which kicks count, the host decides.
- In Big Air the joiner's own bike answers at once; points, falls and collisions count when the host says so.
- In Draw the Line the joiner's own runner and pencil move at once; what becomes of a line, falls and finished sheets count when the host says so.
- In The Handoff the host's pick only goes out once the cases are open.
- If Player 2 drops mid-match, or nothing is heard from them for a few seconds, the host pauses until they're back.

## Controls (the same 5 buttons in most scenarios)
| | Move | Action |
|---|---|---|
| Keyboard | W A S D or the arrows | Space or Enter |
| Gamepad | Left stick or d-pad | A |

Esc (or Start on a gamepad) pauses and shows the game's goal, rules and controls again: resume, keys, settings or leave the match, back to the living room.
**KEYS** (when paused in a game): click a key, then press the one you want instead, on the keyboard or the mouse. It counts for that game and that profile only: every game remembers its own set for each profile. A key that already did something else in that game swaps places. The controls picture and the hints on the screen follow. **RESET** puts them back. Gamepads, Esc and looking around with the mouse can't be moved.
**Settings** (under **MENU** in the living room, on the TV and when paused): master, effects and music volume, mute everything, mouse speed, glow on/off.
**Every match opens with a face-off:** both players come on the way they picked in the wardrobe, stride up to each other in what they wear in the living room, and end up nose to nose under a big VS. Action skips it (online, both have to).
**Between rounds** a window explains the next game and shows its controls on a picture, with lines from the keys to labels that say what they do. There is a tab for the keyboard and mouse and one for the controller: it turns to whichever you press something on, and you can pick one with a click, Tab, or LB and RB. It waits until both players press Action or click their button; vs the bot, just you.
Menus also work with W A S D / arrows + Space / Enter, or a gamepad (stick or d-pad + A).
**Hints on the screen** name the keys or the gamepad buttons, whichever you used last. They switch as soon as you touch the other one.

**Hard mode** (Saber Duel and Pop 'Em so far): the window shows a skull. Each player lights their half with Up (W / up arrow / stick up) or a click. It's only on if both do; the bot always agrees. It is asked again before every game.

**Best of three** (Square Up, Saber Duel, Wizard Duel, Post Haste, Crash Test, Sumo Ring, Tightrope, Spare Parts, Splash Page, Hang Time, Last Two Standing and Dress Code): whoever wins two rounds first has the game, and the point. The dots on either side of the clock show how many each has won.
- Every round starts from nothing: full health, first positions, a new clock. In Square Up you keep your fighter, and hard mode stays as you agreed on it.
- A draw is fought again. After five rounds it's over, and whoever has won more has it.

**Sumo Ring (one shared camera):** two wrestlers on a clay ring in a lake at night, printed like a Japanese woodblock. Tap Action while moving to dash. Hold it to plant your feet for up to 2.5 seconds: you can't move, only turn slowly. Afterwards planting takes 3 seconds to come back. Grab the rice ball to turn giant.
- A dash into the front of a planted player starts a grapple. From the side or behind it hits in full.
- In a grapple you both pick a move, up to three times: push (hold toward them) beats brace (let go), brace beats yank (tap Action), yank beats push. The screen shows which key does what, and after each pick what you both did.
- The clock and the ring stand still meanwhile. The first grapple of a round leaves you the most time to choose.
- The winner shoves the other away, less hard when it was close. If it's even, whoever planted wins.

**Zombie Survival (first-person):** mouse look, W A S D move/strafe, Space jump, Click (or F) shoot, R reload. It opens with a 43-second intro: the two of you run from a horde into the dead end you then fight in. The ready button skips it (online it takes both).
Headshots do triple damage, glowing barrels explode, some zombies drop medkits.
Gamepad: sticks, RT shoot, A jump, X reload.

**Sniper Showdown (first-person):** same keys as Zombie Survival, plus Right-click (or E) scope, C (or Left Ctrl) crouch, and R to pull the window shade in front of you down or up.
Gamepad: LT scope, B crouch, X window shade.
A lowered shade hides you, but only for 10 seconds, then it goes back up by itself. Bullets go through it, and one that does sends it up at once.
You each get 10 bullets. A head shot kills, crouching steadies the scope, and your scope glints when it points at your rival.
In the elevator, jump rides up and crouch rides down. Robots are decoys. For the last 40 seconds both positions are marked and the shades stay up.

**Spray Rush (first-person):** same move, look and jump keys as Zombie Survival. Click (or hold) sprays the outlined block your colour. Gold outline = your rival's, spray it to steal it. Four paint bombs lie about under thin beams of light: run into one to pick it up (two at most, and there's a new one after 15 seconds), and throw it with right-click or E (gamepad: LT) to paint everything around where it bursts. It's midnight and paint glows: whoever paints a roof lights it up in their colour. Fall off and the net below throws you back up, high enough for any roof but the tower's top, so jump off on purpose to paint walls or get across. Each match picks one of five maps, never the same one twice in a row: the rooftops, a train yard (ride the trains, or be knocked off the track), docks (cranes carry containers across), a funfair (ride the big wheels) and a factory (vents blow you up high, belts carry you along). You can paint what moves too. It opens with a 33-second intro; the ready button skips it (online it takes both).
- Jump at a ledge to climb it. Hold jump to go higher.
- Jump along a wall to run on it, jump again to kick off. Yellow pads launch you.
- Falling into the clouds only costs a second. The rooftops are different every round.

**Archery Duel (first-person):** same keys as Sniper Showdown, with a bow. Hold shoot to draw, let go to loose, Right-click (or E) lowers the bow and keeps the arrow.
Gamepad: RT draw, LT lower.
Arrows take time to arrive and drop on the way: at full draw, the gold dot marks where the arrow will land.
You each start with 12 arrows, and can pick up any that land in your castle (up to 15). A head shot kills, a body shot takes 40 and a leg shot 25 at full draw.
The gate goes up and down by itself. Squires in steel helmets are decoys. For the last 40 seconds both positions are marked.

**Until Sunrise (first-person):** one of you is the monster, the other must last two minutes until sunrise. Roles swap every round. Same movement keys as Zombie Survival.
- **Survivor:** walk over a trap to pick it up (carry 3), hold Click to set it. C (or Left Ctrl) sneaks, R toggles the flashlight. Gamepad: B sneak, X flashlight.
- **Monster:** Click claws, Space pounces over traps. Three hits kill. You see fresh footprints, but not from a sneaking survivor.
- Bear traps hold the monster, then leave it limping. Tar slows it for as long as it stands in it. The monster can smash bear traps it spots, and can't pounce while slowed.
- The survivor sees set traps glowing; the monster has to look for them.
- Before each round there's a half-minute horror film: lightning over the graveyard, the chase, the bear trap, the leap out of the chapel, the name. Space (A on a gamepad) skips it; online it takes both of you.
- It's shown as an old black and white horror film through a projector. **Film flicker** in the settings turns the flicker, jitter and dirt down, in Tin Bull too.

**Heist (first-person):** one of you robs a museum at night, the other guards it. Roles swap every time.

| | Thief | Guard | Gamepad |
|---|---|---|---|
| Click (or F) | Hold: cut a case open, force an exit | Grab close up, else fire a dart | RT |
| Space | Slide | Lunge | A |
| R | Smoke (2) | Drop the grilles of this room | X |
| Right-click (or E) | Cut the power (once) | Hold: security cameras | LT |
| C (or Left Ctrl) | Sneak: silent, and under the lasers | | B |

- **Thief:** steal $4M (the Star is worth $2M), and the lockdown starts. You then have 45 seconds to force one of the two green exits.
- **Guard:** the first two catches only cost you a flashbang and the thief a piece of loot. The third one sticks. Loot on the floor is yours if you walk over it.
- Cameras, lasers, cut glass and running feet all give the thief away. No power means no cameras, lasers or grilles for seven seconds.

**The Curse (first-person):** something walks towards whoever is cursed. It never stops, and only they can see it. Don't let it catch you, and don't be the cursed one at midnight (2 minutes).
W A S D move, Mouse look, Click lunge, Space slam a door, Q pulse, E (or right click) freeze it or sprint. Gamepad: RT lunge, A slam, Y pulse, LT freeze or sprint. M: music on/off.
- **Pulse** (both, every 15 seconds): a wave runs through the house. For 4 seconds you see your rival in blue and it in red, through walls. Your rival sees the wave, and hears where it came from.
- **Freeze it** (cursed, every 16 seconds): a flash that stops it for 2.5 seconds, from up to 8 metres away.
- **Sprint** (not cursed, every 14 seconds): faster than your rival for 1.8 seconds.
- **Cursed:** touch your rival to pass it on. They can't give it back for 4 seconds. You run faster. The blue arrow on your camera shows where they are, the red one where it is.
- **The televisions and night-lights** go dim when it comes near, whoever it's after. Lightning shows it to both of you.
- **Doors:** slam one behind you. Your rival has to break through; it just opens them.
- It stands still for the first 5 seconds and starts slow. The longer you keep the curse, the faster it walks.

**Wizard Duel (over the shoulder):** mouse look, W A S D move. Every spell has its own cooldown.

| Spell | Keyboard, mouse | Gamepad | What it does |
|---|---|---|---|
| Spark | Click (hold) | RT | Small and quick, always ready |
| Fireball | Right-click | LT | Flies slower, explodes and burns |
| Freeze | E | RB | Locks your rival in ice; the next hit shatters it for extra damage |
| Barrier | Q | LB | Stops spells from ahead. Raised just in time, it sends them back |
| Lightning | R | X | Slow to cast, hits at once |
| Levitation | F | Y | A circle on the floor where you aim: whoever steps in hangs in the air, can't dodge, and drops |
| Vortex | C | B | Drags your rival in, swallows spells, then bursts |
| Blink | Space | A | A short jump through space, also out of a vortex |

- Your own circle lifts you too. A fireball into your own vortex sets it off early.
- Frozen? Hammer any spell to break out. Both cast lightning at once? The wands lock: hammer spark to win.

**Crash Test (first-person):** a knife fight in a crash-test lab, among the dummies. Two minutes a round.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Jab where you point | Click (or F) | RT |
| Heavy stab | Hold Click | Hold RT |
| Feint | Right-click while the arm is drawn back | LT while the arm is drawn back |
| Shield up, and aim it | Hold Right-click (or E) | Hold LT |
| Crouch | Hold C (or Left Ctrl) | Hold B |
| Sprint: slightly faster, for a moment | Hold Left Shift | Hold A or press the left stick |

- The ring is where the knife goes. It turns red and names the body part when it's in reach, counting how you both move. Shins are only in reach when you crouch.
- A jab follows what you clicked: only a shield, a knife or getting out of reach stops it. A click just before your hand is back still counts.
- Every jab costs breath, and so does having one blocked. Short of breath you stab slower and weaker, until you've rested.
- **Parry:** stab at a knife that's on its way. Your rival's knife and shield fly aside, long enough for a sure stab back. Two knives aimed at each other clash.
- **Block** with the shield, which costs a little breath, and throws their arm wide.
- **Heavy stab:** hold the button and the ring fills up. It hurts more and takes far more breath from a blocker, but any stab spoils it. A **feint** calls a stab off and gives back half its breath.
- **Arms** get slower and less steady with every hit. Four and the arm is out: the knife goes to the other hand, without a shield. Lose both and you lose.
- **Legs:** a stab makes them stumble, with no knife or shield for a moment. After that they stand firm for a while. Three and the leg is out: no more sprinting, and with both gone you kneel.
- **The sled:** every 15 seconds an alarm goes, the gates sink, and a test car shoots across the middle, there and back in turn. It takes 40 of your 100. Lure your rival onto the rails, or trip them there.

**Tightrope (third-person):** you each start at one end of a rope over a gorge, with a long stick in both hands. Tip the other one off.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Walk | W S | Left stick |
| Lean | A D | Left stick |
| Swing at the side on your left | Click (or Z) | LT |
| Swing at the side on your right | Right-click (or C) | RT |
| Block left | Hold Q | Hold LB |
| Block right | Hold E | Hold RB |

- **Balance:** leaning left? Press right, and the other way round. The bow at the bottom shows how far you lean and which key brings you back.
- **Hits** tip your rival away from the stick and send them back a little. Hit them the way they already lean.
- **Block** the side their stick comes from: it stops the swing, rocks them, and you can hit back first. The other side stays open.
- Holding a block slowly tips you to that side, and you walk at half speed. A swing takes it down.
- **Clash:** swing at the same side of the rope as they do and the sticks stop each other. Nobody gets pushed.
- Every step and swing rocks you a little. It adds up in a fight, and leaning far you can't walk.
- After 40 seconds the wind gets up. At 90 seconds, whoever came further along the rope wins.

**Broadside (first-person):** two wooden ships, and you're alone on yours. You steer, shoot or bail, only ever one at a time. Three minutes.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Walk the deck | W A S D | Left stick |
| Switch between the wheel and the guns | Right click (or E) | LT |
| Let go of the wheel or a gun, or take hold of the one next to you | Space | A |
| At the wheel: rudder, sail | A D, W S | Left stick |
| Shoot | Click (or F) | RT |
| Load faster | Spam Click (or F) | Spam RT |
| Bail: scoop, let go to throw | Hold Click (or F) | Hold RT |

- **Switching:** your sailor runs there by themselves, in about a second, to the side your rival is on and the gun that is loaded furthest. Press again to turn back, or let go to stop. From the deck it takes you back to what you held last.
- **Wheel:** rudder and sail stay how you leave them. Set a course, then switch to the guns.
- **Flags:** each ship is on a black flag beside the score. The sea on it rises as the ship fills, and stars mark its holes. At the bottom you see your speed, which guns are loaded, your rudder (the skull) and your sail.
- **Guns:** two on each side. Reloading takes about four seconds, and only happens while you stand there. Spam the shoot button to do it in about two. Once the gun is loaded, clicks do nothing for a moment, so you don't waste the shot. Shots drop: put the mark with their distance on the hull.
- **Holes** never close. The lower they are, the faster they leak. A full ship is slow, turns badly and sinks.
- **Bucket:** let go of the wheel or the gun, and stand in the water in the middle of the ship. It keeps up with about three holes, but nobody is steering or shooting meanwhile.
- Hitting rocks or each other at speed also makes holes. A shot through the sail slows a ship down, and one close by knocks its sailor over.
- For the last 40 seconds a squall floods both ships. Time-out: whoever has less water wins.

**Moonshadow (third person):** two ninja in a dark village, drawn like a PlayStation game. First to win two rounds. Before each round you pick a weapon, an ability and two tools; your rival can't see which.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Move, look | W A S D, mouse | Sticks |
| Light, heavy attack | Click, Right click | RB, RT |
| Block, parry | Q | LT |
| Ability | E | LB |
| Tools: pick one, use it | 1, 2 or the wheel, then F | X, Y use theirs at once |
| Lantern, door | X (or middle click) | Right stick press |
| Jump (again in the air), climb | Space | A |
| Dash, dodge | Left Shift | Left stick press |
| Sneak (tap or hold), slide, drop | C (or Left Ctrl) | B |

- **Five villages:** one either side of a stream, one on posts in a lake, one across a gorge, a temple in the snow, and a town on the night of its festival. Every match is in one of them at random, never the same twice in a row. You never start in sight of each other.
- **Creep, then fight:** both of you move at less than half speed until one *notices* the other: a click (light attack) right on their body, from any distance, with nothing in between. That starts combat for both, at full speed. If neither sees the other for eight seconds, you've lost each other and creep again.
- **Sneak attack:** strike before combat has started. From behind or above it kills at once (the prompt shows), from anywhere else it does nearly half their health and floors them. A block stops it. Closer than four metres a click is a blow; if it misses, they're noticed.
- A kunai or the hook starts combat too. A dart doesn't.
- **Combo:** each light hit that lands makes your next heavy faster and harder, up to three.
- **Block** breaks after three seconds, sooner under blows. Block just as a blow lands and you parry: they're stunned.
- **Stunned?** Spam either attack button: four clicks and you're out of it, also in the middle of a combo. For two and a half seconds after that nothing stuns you, though it still hurts; you shimmer, so your rival can tell.
- **Dodge:** tap dash while you block. You roll the way you're moving (or back), and nothing hits you for a quarter of a second. It costs about a third of your breath.
- **Clash:** two light or two heavy blows that meet stop each other, and throw you both back. A heavy goes right through a light.
- **Feint:** block early in your own heavy to call it off. Once the weapon glints, it's coming.
- **Weapons:** the katana cuts fast and its heavy is a long stab. The bo reaches furthest and its heavy spins all the way round. The sai are quickest and shortest; their heavy catches a blade that comes at them, then stabs with both.
- **Abilities:** blink (hold for a ghost where you'll end up, let go to be there), smoke bomb (blinds your rival, not you), shadow (nothing can touch you, but your shadow can be seen).
- **Tools:** kunai, caltrops, firecrackers, grappling hook (up onto a roof, or it pulls your rival to you), blowpipe (slows), double (a straw you; whoever hits it is stunned).
- **Parkour:** jump once more in the air, any way you like. Hold jump at a wall to run up it, or along it when you come at a slant. Jump again to kick off. You vault low things, hang from edges, and walk lines, poles and beams. Sneak while dashing to slide, and as you land from high up to roll.
- **Lanterns** throw your shadow on the paper walls. Put them out, or light them behind your rival. Paper can be cut and jumped through.
- **Sneak:** tap it to stay down until you tap again, dash or leave the ground; or hold it for just as long as you need.
- Running can be heard, sneaking can't. White arcs show where a sound came from.
- A round lasts 3 minutes. For the last 45 seconds you see each other through walls. Time-out: most health.

**Flesh Wound (from the side):** a sword fight without an attack button or hit points. Two falls win it.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Point the sword | Mouse | Right stick |
| Step | A D | Left stick |
| Hand high, low | W S | Left stick |
| Shield up (hold) | Right click | LT |
| Lunge (or spring back) | Click | RT |

- **Cut** by swinging through them, **stab** by pushing the point at them. Speed makes it go deep; a blade laid on somebody does nothing.
- Whatever the steel reaches stops working: tendons weaken the arm, muscles the legs, arteries bleed. Lose the sword arm and the sword changes hands, without the shield.
- **Block** with blade or shield. Only what really meets them is stopped, so hold them where the blow comes.
- **Stuck:** a deep blade, or one in bone, won't come out by pulling. Flick the mouse (or stick) hard, over and over.
- A knee or elbow forced the wrong way hard enough breaks.

**Stopgap (first-person):** you both have to go, and the only outhouse is across a canyon. Three rocks stand in it, with gaps too wide to jump. Bridge them with whatever junk lies around. First to shut the door wins.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Move | W A S D | Left stick |
| Small steps (hold) | C | B |
| Look | Mouse | Right stick |
| Pick up, put down | Click (or F) | RT |
| Throw (hold), or shove with empty hands | Right-click (or E) | LT |
| Turn what you hold | R | X |
| Tape what you look at to what you hold | Q | Y |
| Jump | Space | A |

- **To lay a bridge:** hold something long near the edge and look at the next rock. Green shows where it will lie: let go and it slides into place and stays there. Red means too short.
- **Too short?** Look at something else close by and tape it on. Two or three things in a row make a bridge, and it holds. The widest gap (never the first) needs that, or a telephone pole. You have four strips, and every plane brings one more.
- **Planks and ladders** wear out, but only after 5 to 20 crossings, and never with tape on them. Logs, poles and street lamps don't wear, but are heavy.
- **Tape with empty hands** fixes something to what it touches. Taking it up pulls that tape off first.
- **Odd junk:** run and jump off a mattress or a tyre to fly over a gap without a bridge. Taped together, sofas and bathtubs carry you as well as a plank does. Heavy things slow you down.
- **Rude:** throw a sofa at your rival, shove them, or carry their bridge off.
- **Falling in** costs a few seconds. What you built stays. A plane drops more junk, the same for both, every 15 seconds.

**Redline (behind your car):** a drag race in a comic, driven to a song. No steering: tap the gas on the beat and shift when the beat drops. First to two runs wins. Every run is faster, and in another place with its own song: a desert town at sundown (rock), downtown at midnight (synthwave), a beach at noon (surf), a frozen lake under northern lights (drum and bass) and a mountain pass in blossom (eurobeat).

| | Keyboard | Gamepad |
|---|---|---|
| Gas (tap) | Space | RT or A |
| Shift up, down | W S | Left stick |

- **Notes** come in from the right. Tap the gas when a disc fills the ring. Every hit gives the engine power, every miss and every extra tap takes some.
- **Shift** when an arrow gets there: up into 1st, down into 2nd, up into 3rd, and so on. That is just when the needle is in the green. Perfect pulls harder for a moment. Early grinds the gears, and without a shift you're out of revs and lose speed until you do.
- **The start:** tap with the three yellow lights, then push up on green. Before green, your engine is dead for two beats.
- **M** turns the music off. The beats tick instead.

**You're Welcome (third person):** you're both cats. Catch things in the garden and lay them at your owner's feet. The cat that has given her the most after 2½ minutes wins.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Move, look | W A S D, mouse | Sticks |
| Pounce | Hold Click, let go | RT |
| Swat | Right click | LT |
| Jump (hold for higher) | Space | A |
| Sneak (hold) | C | B |
| Meow | R | X |

- **Worth:** mouse 1, butterfly 2, sparrow 2, goldfish 2, rat 3. They only count once she has them.
- **Sneak up:** prey hears you run and sees you come. Go slowly, from behind, or through the long grass. The ring shows where a pounce would land; it turns gold when it would catch something.
- **Thieves:** swat or pounce on the other cat and they drop what they carry. It's anyone's until it gets away.
- **Rats bite,** unless you get them from behind. **Water** makes you slow: swat fish out from the edge.
- **Meow** and your owner comes to you. After a gift you have the zoomies for a moment.
- For the last 30 seconds every mouse comes out. Level at the end? The next gift wins.

**Floor War (from above):** two boxes of plastic soldiers fight for the floor at night. You point, they do the fighting. Each match is in a bedroom or in the sandbox, at random.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Aim | Mouse | Left stick |
| Pick a squad, send it | Click | A |
| Last, next squad | Q E | LB, RB |
| Special | F | X |
| Freeze, unfreeze | Right click | B |
| Move the view | To the edge | Right stick |

- **Win:** three spots with a flag are worth points. Hold two of the three; all three pay double. First to 75, or whoever still has soldiers.
- **Rifles** do everything, and one of them finds mines. Special: grenades. **Bazookas** break blocks and thin sand walls. Special: a barrage. **Crawlers** are slow and hidden until they shoot. Special: a mine.
- **"MOM'S COMING!"** Freeze. Any squad that still moves goes into the toy box for a while.
- **The dog** is in both places: don't move near it.
- **The bedroom:** a toy train goes round. Stay off the rails when it whistles. While it waits, send a squad to a wagon and it rides along.
- **The sandbox:** a castle with two gates and four thin walls. When the sprinkler starts, get out of its way or behind a wall: whoever stays in the water is washed away.
- **Reserves:** a squad fills up again near your shoebox, for as long as there are soldiers in it.

Alone on your machine, 1 2 3 pick a squad too (twice to look at it), W A S D move the view and the wheel zooms.

**The Floor Is Lava (third person):** a race through the house, from your bed to the couch, without touching the floor. First on the couch wins.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Move, look | W A S D, mouse | Sticks |
| Jump (hold for higher), let go | Space | A |
| Throw a cushion, shove | Click | RT |

- **Lava** costs two seconds: you go back to where you last stood. Whoever is far behind runs a little faster.
- **Jump against a ledge** and you climb it. Jump at a lamp, the toy plane or the ceiling fan to hang on; jump again to let go.
- **Cushions:** walk over one to pick it up. Thrown on lava it floats for nine seconds. Thrown at your rival it knocks them over. Without one you shove.
- Beds bounce, banisters slide, the toy train takes you along. What floats sinks slowly under you.
- **Watch out** for geysers (the lava bubbles first) and hotplates (they glow first).

**Getaway (behind your car):** a police chase through a rainy city at night. One of you is the cop, the other the robber. You swap every time.

| | Keyboard | Gamepad |
|---|---|---|
| Steer, gas, brake | W A S D | Left stick, RT, LT |
| Drift | Space | RB or B |
| Nitro | Left Shift | A or LB |
| Ability 1, 2, 3 | Q E F | Right stick to the right, X, Y |

| | Robber: grab 4 bags, then get out | Cop: stop them |
|---|---|---|
| **1** | **Oil:** spins out whoever drives through it | **Spikes:** thrown ahead of them, they pop their tyres |
| **2** | **Smoke:** the cop can't see where you went | **Roadblock:** shuts the street they're heading down |
| **3** | **Disguise:** you're one of the city's taxis, until you bump into something or use nitro | **Helicopter:** its searchlight finds and follows them |

- **Robber:** stop in the gold rings to load a bag. With four of them the bridge, the tunnel and the highway open: drive out of any one. Arrows on the street show the way.
- **Cop:** ram their car until it's wrecked, or box them in and stay beside them for 2.5 seconds. After 3 minutes the city is sealed off and you win as well.
- **Out of sight** the cop only knows where the robber was last seen, and somebody rings in now and then.
- **Nitro** comes back by itself, faster from drifting and near misses.

**Claim Jumpers (third person):** two astronauts, one asteroid belt. First to fill their ship's silo with 50 ore wins.

| | Look | Fly | Cutter (hold) | Draw ore in (hold) | Boost (hold) | Throw a charge | Fling your ore away |
|---|---|---|---|---|---|---|---|
| Keyboard, mouse | Mouse | W A S D | Click or F | Right click or E | Space | R | Q |
| Gamepad | Right stick | Left stick | Right trigger | Left trigger | A | X | Y |

- **Mine:** hold the cutter on anything that glitters. Iron is worth 1, gold 3, crystal 5. It hooks onto your line, up to six pieces.
- **Haul:** fly into the glowing mouth of your own ship. The more you tow, the worse you turn and stop.
- **Cut their line** with the cutter, and what they were towing is anybody's. Held on their suit, it knocks them out for a moment.
- **Rob their silo:** burn the striped hatch at the back of their ship, and 9 ore pours out. They hear an alarm.
- **Charges** (two, one back every 15 seconds): stuck to rock it waits for your rival, stuck to their back or ship it goes off by itself. In the mouth of their ship it jams the intake. On loose ore it goes off once they have hauled it home.
- **Crystals** blow up when shot, or when they hit something hard. So don't take corners too fast with them.
- With a minute left, a nugget worth 10 comes down in the middle.

**Express Lane (third person):** a supermarket, two carts, two shopping lists. Put all ten things on yours in your cart and get them scanned at a register before your rival does.

| | Keyboard | Gamepad |
|---|---|---|
| Push, back up, turn | W A S D | Left stick, RT, LT |
| Take | E or Space | X |
| Ride the cart (hold) | Left Shift | A |

- **The list** is new every round, and so is what stands where. The number behind each thing is its aisle; BACK is the wall at the back. Your rival needs ten other things.
- **Taking:** drive up to the shelf. A sign over it shows what you need there, once you're in the aisle.
- **The register:** any of the three lanes does. Everything has to be in the cart, and you have to stay until the last beep. Leave, or lose something, and it starts again.
- **Riding** is fast but hard to steer, and takes your breath. Only pushing gives it back.
- **Crashing:** ride into your rival or a shelf at speed and things fly out. Pick up your own again before they're swept away.
- Towers of tins fall over, and slow down whoever does it.
- Time-out after 3 minutes: most things in the cart wins.

**Probable Cause (first person):** pulled over at night, on a bridge, with contraband all over the car. One of you is the driver, the other the officer. You swap every time.

| Driver | Keyboard, mouse | Gamepad |
|---|---|---|
| Look | Mouse | Right stick |
| Take, hide, throw (hold) | Click | RT |
| Answer; stall | A W D; S | Left stick |
| Hold it down in your lap (hold) | C | B |
| Ready; "Look over there!" (twice) | Space | A |

| Officer | Keyboard, mouse | Gamepad |
|---|---|---|
| Look | Mouse | Right stick |
| Walk; answer the radio | W A S D | Left stick |
| Ask, use, open (hold) | Click | RT |
| Ready; slam the roof | Space | A |
| Ask again, harder | R | X |
| Bend down | C | B |

1. **Before the stop (45 seconds):** eight pieces lie about in the open. The driver stuffs them into 16 hiding spots, two or three to a spot, and learns their story. The officer brings a dog, a crowbar or a headset.
2. **The stop (2½ minutes):** the officer asks five questions and runs the papers. The driver answers, stalls, and gets every piece back out and over the railing while the officer can't look. The far window opens with the first question.

- **The driver wins** once all eight are in the river, or when time runs out. **The officer wins** by seeing it, by finding a piece, or with five answers and the papers: then they keep the car.
- **Distractions** have signs a moment before: headlights far down the bridge, static, a gust of wind, a click from the cruiser. Cars and trucks blind the officer; a call, a lost hat and a stuck siren keep them busy.
- **Slamming the roof** takes 3 seconds off an answer and makes the driver drop what they're holding. **Asking again** mixes up the answers and ends the stalling. Both need time to recharge.
- **A wrong answer, or none,** gets the officer a look: open one thing, two with the crowbar. The dog says which part of the car smells. The headset makes calls shorter and switches the siren off from anywhere. Full suspicion gets them a look too.
- **As a look begins** there's a moment to get rid of what you're holding. After that, press on the heartbeat: whoever loses their nerve flinches, and the officer sees how close they are.
- **Being seen** with a piece fills the officer's eye, and full means caught. In your lap it hardly shows. Their torch lights what they can see. Noises make them suspicious, splashes a little, and it cools while they see nothing. Nobody hears what's thrown during "Look over there!"

**Loose Ends (first person):** you're both cleaning up a space station, without any weight. Do more jobs *right* than your rival. Nobody says whether you did, until Mission Control inspects.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Look | Mouse | Right stick |
| Float where you look | W A S D | Left stick |
| Take, put back, plug in | Click or F | RT |
| Strap down, undo straps (hold) | Click or F | RT |
| Push off a wall; hold on (hold) | Space | A |
| Throw; shove with empty hands | Right click or E | LT |

- **Three kinds of jobs:** food and tools go in their labelled places in the galley and the lab, cargo bags in their bays, loose cables in their ports.
- **Read twice.** SOAP isn't SOUP, and 8B isn't B8. Everything fits everywhere, and the wrong place looks just as done.
- **A job is in the color of whoever did it last.** Do your rival's work over, and it counts for you.
- **Straps** keep a job where it is. Your rival can undo them, but it takes long and you're warned. Every time a job changes hands it gets one more strap.
- **The engines** fire after 45, 90 and 135 seconds, six seconds after the warning. Whatever isn't strapped down flies to one end of the station. So do you, unless you hold on.
- **Throwing** something shoves you backwards, and hitting your rival with it knocks them off their work.
- **After 3 minutes** Mission Control goes through every job: right is +1, wrong is -1. A tie goes to whoever has fewer wrong, then to whoever has more strapped down.

**Ricochet (over the shoulder):** dodgeball in a glass box, in suits of light. Every hit puts out a part of the suit: five, and they fall to pieces. Balls bounce off every wall, the floor and the ceiling.

| | Move | Aim | Throw (hold for more power) | Dodge and catch |
|---|---|---|---|---|
| Keyboard, mouse | W A S D | Mouse | Click or F | Space, right click or E |
| Gamepad | Left stick | Right stick | Right trigger | A or left trigger |

- **Dodge standing still** (hold): your feet lock, and your body bends whichever way you push. Backwards goes right down, limbo style, and forwards is a jump. It lasts as long as your balance does.
- **Dodge on the move:** sideways is a dive, forwards a slide, backwards a flip.
- **Catch:** press dodge just before the ball reaches you. It costs *them* a light, and for a moment you throw it back at full power. Too early, and your hands need a moment.
- **Bank shots:** the dashed line shows where your throw goes, off the walls as well. A wound-up ball takes more of them.
- **White balls** are harmless: run up to one to take it. Keep one too long and it goes to the other side.
- With a ball in your hand, a well-timed press knocks theirs back.
- **35 seconds left:** more balls, and all of them faster. **Level at the end:** one light each, next hit wins.
- Without a mouse the aim stays on your rival; looking around moves it off them.

**Small Gods (first person):** you sit across a table from each other, in a hallway that goes on for too long. Each of you has a tiny planet full of tiny people. Get yours to launch a rocket before theirs do.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Look | Mouse | Right stick |
| Turn your planet | W A S D | Left stick |
| Sun (hold); on theirs: a meteor | Click or F | RT |
| Rain (hold); on theirs: an ice age (hold) | Right click or E | LT |
| A good idea (hold); on theirs: a bad one (hold) | Space | A |

- **Keep it green.** Dry land needs rain, wet land needs sun, and every spot drifts its own way. People spread over green land by themselves, and the more of them there are, the faster they get from huts to houses, chimneys and a rocket.
- **Faith** comes from your people too. It pays for a meteor (14), an ice age (24), a good idea (30) and a bad one (32). Sun and rain are free.
- **Meteors** are lumps of sugar, off your teaspoon. Look at one that's coming for you and click to catch it: throwing it back is free, and it's faster each time.
- **An ice age** freezes their land. The sun melts it fast, waiting takes long. **A bad idea** ("everyone is a king") keeps them busy and spreads.
- **Lift-off** takes 7 seconds, and both of you can see it coming. One hit on the rocket stops it.
- **After 4 minutes** whoever's people have got further wins.
- The lights go out now and then. The goose is nothing to worry about.

**Say Cheese (hidden object):** thousands of people in a convention centre, and one list of five cosplayers. You both look for the same ones from the balcony, and whoever photographs one first gets it. First to three wins.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Aim the phone | Mouse | Right stick |
| Zoom | Wheel or W S | Left stick |
| Take a photo | Click or F | RT |

- **Two in one:** everybody on the list wears two costumes at once, like a Pumpkin Astronaut. The hall is full of people with just one half of it.
- **Zoom in:** they have to be big enough. The corners in the picture turn yellow when somebody is.
- **The crowd moves:** hundreds walk along the aisles, the others turn and shift about. Those on the list never walk, and nobody walks in front of them.
- **Wrong person:** you can't take a photo for a moment.
- **The loudspeakers:** when nobody has found anybody for a while, they say where one of them was seen, and a spotlight closes in.
- **After 3 minutes** whoever has more wins. Level: the next photo does.

**Eye Spy (an island to turn round):** a tiny island full of things, printed like an old picture book, and one list of nine. You both look for the same things, and each belongs to whoever picks it first. First to five wins.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Turn the island, tilt it | W A S D | Left stick |
| Move the magnifying glass | Mouse | Right stick |
| Pick what's under it | Click or F | RT |
| Look closely (hold) | Right click or E | LT |

- Pushing the glass against the edge of your view turns the island too.
- **Things hide** behind houses, under trees, on roofs and in the water. Every round has other things in other places.
- **The wrong thing** puts a blot on your view, and you can't pick for a second and a half. Empty paper costs nothing.
- **Nobody finds anything** for 24 seconds: a ring shows both of you where one of them is, and closes in.
- **After 3 minutes** whoever has found the most wins. If you're level, the next find does.

**Sold Separately (over the shoulder):** a toy commercial from 1994. Two kids, one backyard, one foam blaster. Ten darts, then it goes over to the other one, five turns each. Whoever has hit more has won.

It opens with a 23-second intro: both walk onto their mats, whoever shoots first loads and takes aim, and the other one warms up with a backflip and stretches. The ready button skips it (online it takes both).

| | Move and lean | Aim | Shoot (one dart a click) | Dodge | Lean (hold) | Duck |
|---|---|---|---|---|---|---|
| Keyboard, mouse | W A S D | Mouse | Click or F | Space | Right click or E | C |
| Gamepad | Left stick | Right stick | Right trigger | A | Left trigger | B |

- **Shooting:** click over and over to rapid-fire. Every dart kicks, so a long burst goes wide. A turn lasts 30 seconds at most, and what's left in the drum by then is lost.
- **Watch the blaster:** its barrel, a glint and the mark on or beside you show where it points. The mark goes red just before a dart leaves.
- **Lean** (hold): your feet lock and your body leans whichever way you push, for as long as you like. Forwards is a jump.
- **Dodge:** sideways is a dive, forwards a slide, backwards a flip, and without a direction a jump. It works out of a lean, too, and a tap just before the last one is over counts for the next. You can't dive towards an edge of the mat that is too close.
- **Duck** (hold) under what's coming. It works while you lean or walk, too.
- **Slide:** press Duck while you run left or right. You go along the grass that way, much lower than a duck, so whoever aims at your chest shoots over you. Keep holding it and you come out of it crouching. Right at the edge of the mat it's only a duck.
- **Toys:** one at a time stands on a pole near your rival, and stays all turn until you shoot it. That costs a dart and gives you a power-up. Then the next one comes up. Both of you get the same ones each round:
  - **Triple Shot:** three darts a click, for three clicks.
  - **Extra Ammo:** four more darts and four more seconds.
  - **Double Points:** your next hit counts twice.
  - **Sprinkler:** your rival slips on a wet mat for four seconds.
  - **Trash Can Lid:** you keep it, and it blocks the next hit on you.
- **Level at the end:** one more turn each with three darts and no toys, up to three times.
- Without a mouse the aim stays near your rival; looking around moves it off them.

**Pushover (from your end of the machine):** a coin pusher for two. Each of you has a pile of coins in front of you, and a golden monkey sits in the middle. Shove it off their edge before they shove it off yours.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Aim | Mouse or A D | Left stick |
| Shoot coins (hold) | Click or F | RT |
| Ram | Space | A |
| Gate | Right click | LT |
| Magnet | E | RB |
| Tilt | Q | LB |
| Big coin | R | X |

- **Every coin is real:** whatever you shoot in shoves what lies there. What falls off your own edge lands in your tray, to be shot again.
- **Coins to shoot:** you begin with 80. Below 25 you're given four a second. When the table is full, shooting makes coins at your own edge slide back into your tray.
- **Ram:** shoves the whole lane in front of your chute, statue and all. Feed the lane with coins first.
- **Gate:** comes up behind the statue for two seconds and stops a ram dead. A big coin smashes it.
- **Tilt:** for a moment everything slides their way. **Magnet:** holds your half where it is, and pulls big coins over.
- **Big coin:** costs ten from your tray. It hits hard, and is worth ten to whoever's tray it ends up in.
- When there is an answer to what they're doing, its button lights up.
- **60 seconds left:** the table is waxed. Everything slides further and recharges faster. **After 2.5 minutes** whoever's half the statue stands on loses.

**Again (third person):** your ship is stuck in the same 25 seconds. Every time they start over, your echoes do everything you did, and you do something else. First into the escape pod wins.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Run | W A S D | Left stick |
| Look | Mouse | Right stick |
| Hold on (hold); anywhere else: wait | E, right click or Space | LT or A |
| Shove | Click or F | RT |

- **Four things are in the way,** and somebody has to hold each of them: a lever for the door, a plate for the bridge, a shutter to lift and a wheel for the hatch. There's one of each on either side, and it doesn't matter whose you use.
- **The line at the top always says what to do next,** and a number marks the place.
- **Hold it in one loop, walk through in the next.** Your echo is there on time, every time, and nothing can stop it. The wheel takes four seconds, or less with more of you on it.
- **Use their echoes:** a door that one of them holds is open for you too. So hold yours no longer than you need.
- **Shove them** and they're down for a second and a half.
- **Leave an ambush:** every shove of yours comes back at the same moment in every loop, and hits them if they stand there. Before that the floor turns red. But whoever guards a door doesn't get any further.
- **The older, the paler:** first a finished drawing, then flat colors, then a blank sheet, then a few pencil lines.
- **Fires, a loose tank and no gravity** come at the same moment in every loop.
- **If you both only wait,** time flies.
- **After loop 9** whoever got further wins.

**Post Haste (over the shoulder):** two old masters on wooden posts in a lake, in ink on paper. They stand face to face, and nobody can take a step. Knock the other one into the water. Every round opens with a short film instead of a 3-2-1: into both pairs of eyes, once around the two, and on the last drum it cuts to the fight.

| | Left / right punch | Hook, then a punch | Kick, then a punch | Block | Dodge (hold) and hop | Fake out (hold) | Test jab (hold), then a punch |
|---|---|---|---|---|---|---|---|
| Keyboard | Left / right arrow | Up arrow | Down arrow | W A S D | Space + W A S D | Left Shift | Space + Left Shift |
| Gamepad | X / B | Y | A | Right stick | Left stick | Right trigger | Left trigger |

On a gamepad you can block and dodge at the same time. On keys the same four do both, so let go of Space to block.

- **The flash:** the arm or leg that is about to hit lights up, with a ting. Gold is a jab, a kick or a knee. Green means a duck gets under it: a hook has a swirl round the fist, a superman punch and a clinch have a star. Purple is an uppercut, so lean.
- **Dodge:** you stay out of the way as long as you push, and can sway from side to side. A quick flick works too. Don't stay there: hooks and kicks catch a lean, and a kick hurts more when you duck. Down and to a side is still a duck. You can punch out of it.
- **Jabs** are quick and go straight: lean to a side, or duck.
- **Jab combo:** when a jab lands, the next two come faster, as long as each one lands. Take turns with your hands for the quickest one. The third leaves you open for a moment, so it's their turn. Hit by the first? Block at once and you catch the second.
- **Hooks** swing all the way round. Leaning doesn't help, only ducking does.
- **Uppercut:** punch while you duck. It comes up through a high block, and hurts more if they are ducking too. Lean to a side, or block down.
- **Superman punch:** punch on the way up in a hop. You sail over a kick and hit back hard. Leaning doesn't help, but if they duck you're wide open.
- **Clinch:** both punches at once. No block stops it: you have them by the neck, and your knee comes up. Jab first or duck, and you get nothing. Held? Both punches at once break you free, if you're quick about it.
- **Leg catch:** block a kick downwards and punch right away with the hand on the side it came from: right punch if it came in on your right. You have their leg, and for nearly a second they can't do a thing. The other hand only jabs.
- **Shin kicks** come in low: hop over them (dodge up), or lift the foot they go for. Whoever is ducking gets it in the face. A kick that hits nothing spins you half around, wide open: long enough for a jab or a hook.
- **Lift a foot:** dodge up and to a side (Space + W + A, or W + D). Your body goes that way and the other foot stays up as long as you push: up and left lifts the right one. Go away from the side the kick comes from; the other way is no help. Roll from side to side to change feet. You can punch out of it, but punches still get you.
- **Block:** just push, there's nothing to hold. Towards where it comes from (left, right, or down for kicks and uppercuts) almost nothing gets through, the wrong way half of it does. Down and to a side counts as down. Up covers you against all the others, but a fifth gets through. You can't punch while you block.
- **Counter:** hit right after a dodge or an aimed block and it hurts half as much again.
- **Fake out:** landing a blow, dodging one and blocking one fill the gold bar under your health. Once it's full, hold fake out while a blow of yours is on its way and press another attack: that one comes instead, a little quicker than usual. The hook or the kick button is enough then, and it comes from your other side. That empties the bar.
- **Test jab:** it flashes and starts like a real jab, but you take it back. It's free, so see what they do.
- **Punching at nothing** leaves you open for longer than a blow that lands.
- **After 90 seconds** whoever has more left wins. If you're level, the next blow does.

**Pop 'Em (one shared booth; hard mode: over the shoulder):** the "pop balloons with darts" stall at a carnival, in an old black-and-white cartoon. During the countdown you both take aim with darts, then toss them aside and draw guns. A minute to outscore your rival.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Aim | Mouse | Right stick |
| Shoot | Click or F | RT |
| Reload (six shots) | R | X |
| Shove your rival | Right click or E | LT |
| Hard mode: move | W A S D | Left stick |
| Hard mode: jump | Space | A |

- **Points:** a balloon is 10, one in your own color 30, its ghost another 10, and the booth man's hat 50. In the last 15 seconds everything counts double. If you're level, the next points win.
- **Hard mode** is the whole carnival. Everybody panics, and you're on foot. Only bullets score, you can't shoot your rival, and whoever gets to a stop first shoots first:

| Stop | What to shoot | How you get there |
|---|---|---|
| Balloons | The same as above, but shorter | |
| Cups | Stacks of them. Shoot low | Over the counter and through the crowd. Jump off people's heads |
| Water guns | A clown fills up with every hit in its open mouth, and whoever bursts it gets 50 | Roof to roof. Hold jump to bounce higher. You keep your speed, and a roof you nearly miss pulls you in |
| Ski ball | The holes: 10 to 50, before the lids close | It's flooded. Red surfs a broken sign, Blue rides a rubber duck |
| The hoop | Straight down through the net, at a target that won't stand still | Up the wall of teddy bears |
| The hammer | The pad at the bottom. Whoever hits it first gets 100, and it's over | Jump |

- Most points after the hammer wins. If you're level, whoever hit the hammer does.

**Kick the Can (one shared camera):** claymation: a street, two kids and one tin can, all made of clay and moved by hand twelve times a second. Kick the can more often than your rival in 90 seconds. The cameraman films it all from down at the can's height, and runs after it.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Run | W A S D | Left stick |
| Kick (hold for a boot) | Space, F or click | A or RT |
| String | R | X |
| Bump the cameraman | Q | Y |
| Thumb on the lens | E or right click | LT |
| Rewind | C | B |

- **Up is away from the lens.** When the camera swings round, so do your controls.
- **The small picture** under your kicks is what the camera in your own hand sees: straight ahead, and its middle is where a kick goes. Bump and thumb don't touch it.
- **Kicks:** each one that connects counts 1. A tap is quick and keeps the can close. A boot sends it flying, and the camera after it; if it hits your rival, they're on the ground for a second.
- **Sabotage**, each of which takes a while to come back:
  - **String:** yanks the can over to you.
  - **Bump:** the picture tilts for 3 seconds, and the controls with it. For both of you.
  - **Thumb:** covers the side of the picture your rival is on.
  - **Rewind:** the can flies back to where it was 3 seconds ago.
- Level when time runs out: the next kick wins.

**Mixed Signals (your own conveyor belt, face to face):** all kinds of things come down a long belt. Drop each into the slot for its kind, and throw out what's broken. Nobody says what was wrong until the slots are opened.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Move your hand | Mouse or W A S D | Left stick (or right) |
| Pick up (hold), let go | Click or F | RT |
| Turn over, unwrap | Right click | LT |
| Throw onto their belt | Space | A |
| Sabotage | E or Q | RB or LB |

- **Five slots and the trash:** each match picks five kinds out of eight, such as TOYS, TOOLS or FOOD. Every 37 seconds two labels trade places, after a warning. What counts is the label when the thing goes in.
- **Trash:** peels and bones are easy. Others look fine from above, with a hole or mold underneath. They wobble a little now and then: turn them over. Some good things wobble too.
- **Not sure?** Let it ride off the end. That costs nothing.
- **Throw over** whatever you hold, every 4 seconds. If your rival sorts trash you threw, they lose a point and you get one. They can throw it back.
- **Sabotage:** 5 right in a row (nobody tells you which) earn a trick, up to 2 at a time. *Swap labels* trades two of their labels, *Gift wrap* wraps their next five things, *Reverse* runs their belt backward for 4 seconds.
- **After 2½ minutes** the slots are opened one by one: right is +1, wrong is -1. A tie goes to whoever has more right.

**Big Air (behind your bike):** two BMX bikes in a park with a wall all the way round it, and two minutes to outscore your rival. All of it is a doodle from the back of the class: ballpoint and highlighter on lined paper.

| | Keyboard | Gamepad |
|---|---|---|
| Steer · in the air: spin | A D | Left stick |
| Sprint · in the air: frontflip | W | Left stick up |
| Brake · in the air: backflip | S | Left stick down |
| Pedal harder (hold) | Left Shift | RT |
| Bunny hop | E | RB |
| Crouch, let go to jump | Space | A |
| Barspin | F | X |
| Tailwhip | G | Y |
| Superman (hold) | H | B |

- **It pedals by itself.** Ride at anything: walls, box, spine, volcano and rolls all send you up. Crouch on the way up and let go at the top for more height.
- **Pedal harder** gets you up to speed quicker and is faster than a sprint, so you fly higher and win more collisions. But you turn wider.
- **Bunny hop:** one press and you're up, without crouching: onto a rail, or for a quick barspin on the flat. On a ramp it waits for the top, and adds less than a well-timed crouch.
- **Landing:** let go and spins and flips come to rest by themselves. The bar at the bottom is how long you're still in the air. A flip, tailwhip, barspin or superman that isn't finished by then is a fall, and the combo is gone. Landing a little crooked is sloppy: half the points.
- **One press, one trick.** Press again during one and the next follows straight after it, if there's still time. A press on the way up the ramp counts too.
- **Combos:** different tricks multiply, up to x8. It goes on as long as you take off again before the green line runs out. Then it's yours.
- **The same trick** again is worth less each time, as long as it's among your last eight.
- **Rails** you grind by jumping onto them, there's no balancing. Jump again to hop off. The rainbow over the box is worth twice as much.
- **Gold spot:** every 18 seconds another part of the park lights up. Tricks off it count double.
- **Ramming:** ride into your rival and whoever is clearly faster stays up, and gets half of the other's open combo. The number over their head is what there is to take. Equally fast: you just bounce off.
- **When time's up,** whatever you're in the middle of still counts. If you're level, the next points win.

**Draw the Line (one sheet of paper, both of you look at it):** one of you runs across it, the other has the pencil and draws things in the way. After a minute you swap, on the same sheets.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Run | W A S D | Left stick |
| Eraser (hold) | Space | A |
| Move the pencil | Mouse or W A S D | Left stick |
| Draw (hold) | Click or Space | A |

- **Runner:** get to the folded corner and there's a new sheet. Most sheets wins, and how far you got on the last one counts too.
- **Line:** a wall. The longer it is, the thicker it gets and the longer it takes to rub out. **Loop:** a hole, and whoever falls in is back at the start. **Scribble:** a tangle that slows you down. All of it smudges away after a while.
- **Eraser:** rubs out whatever is in pencil, bit by bit. It wears down while it does, and comes back when you let go. What's printed on the sheet stays.
- **Snap:** touch the pencil while it draws. The lead breaks, the line is gone, and it takes a moment to sharpen.
- **Pencil:** what you draw counts once you lift it off the paper. Every stroke costs some lead to begin with, and more the longer it gets, so a few good lines beat a lot of little ones.

**Spare Parts (robot combat):** build a robot, then drive it by remote from outside a steel box until one of the two is scrap. Best of three; you get 90 seconds to build, and 40 to change it between rounds.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Drive; pick and change parts | W A S D | Left stick (parts: D-pad) |
| Weapon | Click or F | RT |
| Spin the other way / get back up | Right click or E | LT |
| Slide sideways (hold; mecanum, legs, hover) | Left Shift | A |
| Ready | Space | A |
| Save favorite; in the fight: camera | Q | Y |
| Load favorite | R | X |

- **Parts:** 5 bodies, 8 drives (wheels, magnets, tracks, mecanum, legs, hover), 10 weapons in 3 sizes, 5 metals, a thickness for every plate, and an extra. 110 kg in all, or 138 on legs. With a mouse you can click them.
- **Favorite:** saves the robot on your table, for good. Load it in any later match. There is one slot.
- **Big hits:** each takes about 5 to 20% of the rival's bar, throws or stops them, and breaks something off. The number shows where it landed.
- **How to land one:** anything that spins has to be wound up past the mark on its gauge; the faster, the harder. Then it needs 2 seconds. A hammer swings, a flipper throws, a ram takes a run, and jaws, saw and flames hold on for 2 seconds.
- **Damage:** a hit bends, tears or goes through the plate right where it lands. What is behind that spot takes the rest: battery, brain, motors. Wheels, weapons and whole plates come off.
- **You lose** when the frame, the battery or the brain is gone, when you can't move for 10 seconds, or in the pit.
- **Arrow:** the green one on the floor in front of your robot shows which way it faces.
- **The box:** floor saws come up every 13 seconds, and the pit in the middle opens for the last 50.

**Rabbit Hole (survival):** Alice and the White Rabbit fall down a hole that never ends, faster and faster, past things that turn, slide and change shape. Whoever still has a heart when the other has none wins.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Fly | W A S D or mouse | Left or right stick |

- **In the way:** clock hands, keyholes, doors, fans, rows of playing cards and a heart that grows and shrinks. There's always a way through.
- **Hearts:** you have 3. Hitting something costs one, and nothing can hurt you for a moment after.
- **Holes:** whoever crashes through something leaves a hole in it. The other can follow through it.
- **Bumping:** fly into your rival to knock them off course.

**Robbers and Robbers (stealth):** you both picked the same mansion on the same night. Whoever has more loot in their car when the owner comes home, after 4 minutes, wins.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Move | W A S D | Left stick |
| Run (loud) | Left Shift | LT |
| Take, crack the vault, pick a pocket (hold) | Space | A |
| Shove | E | X |
| Point | Mouse | Right stick |
| Throw (hold to aim, let go) | Click or F | RT |
| Ring the phone / turn on the lights in the other one's room | 1 / 2 | LB / RB |
| Tip off the guards | 3 | Y |

- **The car:** yours is on your side of the house. Only what's in it counts. The sack holds 7, and slows you down as it fills. Paintings, the harp and the big clock take both arms.
- **What you see:** only what your burglar could see. The rest is violet, with the guards' torches and the noise they make.
- **Guards:** three walk, one sleeps in the hall. Tiptoeing is silent. Caught, you drop everything and get thrown out; anybody can pick it up.
- **Tricks:** 3 things to throw (one more every 24 seconds), 2 phone calls, 2 light switches, and 1 tip-off that sends the guards to where the other one is. All but the throw go off in whatever room the other one is in. If they're outside, or you ring them in the vault, which has no phone, the game says so and you keep the trick.
- **Shoving:** they drop their best piece. Next to a suit of armour, everybody hears it. From behind, you can pick their pocket instead.
- **The vault:** its dial is in the hall, and cracking it is slow. Red beams guard the gold and the diamond, the most valuable thing here. It glitters through walls, so everybody knows who has it.

**Laser Tag (shooter):** inside an arcade game from 1983, all glowing lines. Whoever has more points after 2 minutes wins; if it's level, the next point does.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Move | W A S D | Left stick |
| Look | Mouse | Right stick |
| Shoot | Click or F | RT |
| Jump | Space | A |
| Duck (hold) | C | B |

- **Tag:** one hit is a point. Whoever is hit is out for 3 seconds: they can run, but not shoot or be hit, and nobody can hit them for a moment after.
- **Towers:** each of you has one. Hit your rival's 5 times from inside the dashed ring around it for 3 points. It's back after 20 seconds.
- **Power:** 10 shots. They come back slowly by themselves, and fast in the ring at your own tower.
- **Small map:** shows your rival when they shoot, run close by or can be seen from where you are. Ducking is silent.

**Run It Back (parkour):** a schoolyard in 1996 and one camcorder, in big pixels. You take turns: one records a run over whatever stands in the yard, and the other has to copy it. Whoever can't gets a letter, and whoever spells V-H-S loses.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Run | W A S D | Left stick |
| Look | Mouse | Right stick |
| Jump (hold at a wall: run along it or climb up) | Space | A |
| Slide | C | B |
| Flip (in the air) | Click or F | RT |
| Stop the tape (when you record) | R | X |
| Skip a move (when you copy) | Q | Y |

- **Moves:** something low is vaulted by itself when you jump at it. On a wall, jump again to kick off it, or flip. Back or sideways while you flip makes it a back or side flip. Slide just before a hard landing, and you roll.
- **Recording:** 14 seconds, and three moves or more. Fall over, and the tape is ruined and your turn is gone.
- **Copying:** the same moves, at the same places, at about the same time. Every move is graded; with less than 60% you get a letter.
- **Tapes wear out:** at first you run after a ghost. Later it fades, and all you have are the stickers on the spots. In the end not even those.
- **Filming:** whoever isn't running holds the camcorder. Keep them in the picture: only moves you filmed get a sticker on a worn tape.

**Wish You Were Here (party):** a beach where taking the water is forbidden, and you both take it. Whoever has more in their tank after 2½ minutes wins; a tank that is full to the brim wins at once.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Move | W A S D | Left stick |
| Sprint (spills) | Left Shift | LT |
| Take, put down, or swap a container; fill and pour (hold); wake the pelican | Space | A |
| Paddle | E, click or F | X or RT |
| Puncture (3 times) | Q | Y |

- **Containers:** eleven of them lie about, somewhere else every time, from a teapot (5 litres) to a bathtub (38). The more one holds, the slower you are.
- **Spilling:** walking hardly spills anything, sprinting does. A watering can, a cool box and a teapot spill least.
- **The lifeguard:** a pelican watches a strip of the sea, which is lit up. Take water there for more than a moment and all you carry is gone. Now and then it nods off. Go right up to it then and wake it: for 4 seconds it looks for your rival.
- **The paddle:** knocks half of the water out of what your rival carries. Your hands are full with a wheelbarrow or a bathtub.
- **Holes:** each of you can puncture three containers, lying about or in your rival's hands. They leak for the rest of the game, so sprint home with them.

**Shotgun (race):** Mom is paying, and there is one front seat. You both fill a bag in the store, and when "Mom's checked out" you run for the car, across a parking lot in the worst storm in years. First into the front passenger seat wins the round; best of three.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Move | W A S D | Left stick |
| Take (in the store), jump (outside) | Space | A |
| Shove | E, click or F | X or RT |
| Use what is in the bag | 1, 2, 3, 4 | LB, Y, B, RB |

- **The store:** 18 seconds, and four things fit in a bag. Take with a full bag swaps one. A shove makes them drop something. What lies where changes every round, but both have it equally far.
- **What there is:** a melon to throw, milk to spill, an energy drink, an umbrella that takes one hit, bread that brings the geese, balloons to float on, the spare key that locks them out, and a TV aerial that brings lightning down on them.
- **The lot:** cars back out, carts and people are in the way, and there are things to jump over. Where the ground glows, lightning strikes or a car comes down.
- **The seat:** getting in takes a moment. A shove, and they start again.

**Hang Time (fighting game):** a chase over a city in the rain, on film, in 1933. The Magpie (red) and The Gumshoe (blue) swing up an avenue that never ends, and kick and yank each other off their lines. Whoever falls into the street loses the round; best of three.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Swing (hold) | Space | A |
| Steer | A D | Left stick |
| Drop faster (hold) | S | Left stick down |
| Kick | Click or F | X or RT |
| Yank | Right click or E | Y or LT |
| Dodge | Left Shift | B or RB |

- **Swinging:** hold on, and let go on the way up: that throws you higher. Steer to pick the side your next line goes to.
- **Lines:** hold for about three and a half seconds, and half as long at the end of a round. Yours flickers before it snaps.
- **Kick:** flies at your rival if they are close. It cuts their line, and throws you up.
- **Yank:** reaches further, pulls them down and you up, but takes longer to be ready again.
- **Hits:** stun, and every one stuns for a little longer. For a second after it nothing can touch you.
- **Dodge:** at the last moment it slows time, makes all of your moves ready and leaves them hanging in the air.

**Quiet Please (horror):** a library after closing time, in which everything is made of print and only what makes a sound can be seen. Find the four books in your color, then stamp them at the front desk before your rival does. The librarian can't see either of you. She can hear you. At midnight, after three minutes, the most books win, and then whoever was caught less often.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Move, look | W A S D, mouse | Left stick, right stick |
| Sneak (on, off) | C | B, or push the stick only a little |
| Run | Left Shift | RB |
| Hold your breath (hold) | Space | LB or LT |
| Take a book, stamp (hold) | E | A or X |
| Throw (hold, let go) | Click or F | RT |
| Pick what to throw | 1 2 3 or the wheel | D-pad or Y |

- **Sound:** every sound runs over the floor in rings of its word, as far as she can hear it. Steps are louder the faster you go. Sneaking makes none, but you still breathe.
- **Breath:** lasts six seconds. Hold it too long and you gasp, which is much louder.
- **The librarian:** goes for the loudest thing she hears, and lunges when it's close. If she gets you, your last book goes back on a shelf and you start again at the front door.
- **Books:** whisper "here" when you're near, and only you can hear yours.
- **Throwing:** the longer you hold it, the further it goes. She goes where it lands. A bell rings at once, an alarm clock after two seconds, a stapler clacks, and a paper plane is quiet but flies furthest. Three fit in your pockets, and more lie around.
- **Boards:** the ones that say "creak" creak. Sneak over them, and only half as loud.

**You Watch It (horror):** the two of you are padlocked into a tailor's workshop, one at each end, and between you stands a dummy that only moves while nobody's looking at it. Pick the five pins of your lock to get out. That takes looking down, and then you can't see where it is. Best of three, 45 seconds a round: that's how long the bulb lasts.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Look down and pick (hold), look up (let go) | Space, click or F | A, X or RT |
| Look around | Mouse | Right stick |

- **The dummy:** goes for whoever looked down first. It takes a step every quarter of a second while neither of you sees it, and stands still as soon as one of you does. If it reaches you, you've lost.
- **Stare it down:** if it's after you, look it in the face without a break and it turns on your rival: three seconds from the far end of the room, less than one when it's right in front of you. So it pays to let it come close. Glancing up only stops it.
- **Listen:** with your head down nothing tells you whom it's after but its steps, which get louder and clearer.
- **Pins:** take 3.6 seconds each. Look up, and one that's half done drops back. Open ones stay open.
- **The bulb:** goes off for a moment now and then, more and more often, and nobody sees anything then. When it dies, whoever the dummy is after loses.

**Guest of Horror (survival horror):** dinner at a mansion, as the horror games of 1996 had it: every room is a picture from a locked camera, with 240 lines and people of a few hundred corners. One of you is the guest, who has to find three keys and get out by the front door before midnight (four and a half minutes). The other one is the house, which looks into any room it likes and spends dread on monsters and traps. Then you swap. Getting out beats staying, then more keys, then the quicker one.

| The guest | Keyboard, mouse | Gamepad |
|---|---|---|
| Walk, turn | W S, A D | Left stick |
| Run, turn around | Left Shift, Q | X, B |
| Aim (hold), fire | F or right click, Space or click | LT or RB, A or RT |
| Open, take, pull free | E or Space | A |
| Tonic, map | H, M | Y, View |
| Direct controls instead of tank controls | T | Press the right stick |

| The house | Keyboard, mouse | Gamepad |
|---|---|---|
| Point | Mouse | Left stick |
| Go to a room | Click it on the plan, or a door | A |
| Go where the bell rings | Space | X |
| Another angle | Q E or the wheel | D-pad |
| Pick a card, put it back | 1 to 8 or click, right click | LB RB, B |
| Place it | Click | A or RT |

| Card | Dread | Back after | |
|---|---|---|---|
| Butler | 2 | 7 s | Slow, grabs |
| Hound | 3 | 12 s | Fast and frail, lunges |
| Cook | 7 | 45 s | Follows the guest through doors. There's only one |
| Snare | 2 | 9 s | Holds them in place |
| Gift | 2 | 15 s | A present that bites |
| Lock | 2 | 13 s | Bolts a door for 12 s |
| Lights out | 3 | 24 s | 16 s in that room |
| New angle | 1 | 9 s | They see your shot for 7 s |

- **Dread:** ten at most, and it comes back slowly, but faster with every key the guest finds.
- **Out of sight:** the house can't place anything where the guest's camera looks. The red hatching on the floor shows where that is. Behind the camera is fine.
- **Green candles:** the house is in the room. What it is doing there, they don't say.
- **Presents:** three hold keys, and some rounds or tonics. Those with teeth twitch now and then. A shot opens one from a safe distance.
- **The clock:** strikes eight seconds after the guest comes in or finds the key it spoke of, and says which room the next one is in. It stays on their screen and on the map (M). Which present it is they have to find out, and the house knows what they were told.
- **Doors:** take a second and a half, and ring a bell for the house.
- **The sewing room:** nothing gets in while its candle burns, and it burns for 30 seconds in all.

**Small Wheels (sports game):** two hands on fingerboards race over the furniture of a bedroom, from the top of the bookcase down to the rug, and do tricks on the way. Only somebody who gets there can win; if both do, the most points win.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Push, brake, in the air lean | W S | Left stick up, down |
| Steer, in the air lean | A D | Left stick |
| Flick a trick | Hold click, drag down, then flick | Right stick down, then flick |
| Ollie | Space, or flick up | A, or flick up |
| Kickflip | J, or flick up left | Flick up left |
| Heelflip | H, or flick up right | Flick up right |
| Shove-it | K, or flick sideways | Flick sideways |
| Rotate | Q E | LB RB |
| Grab (hold) | Right click or L | RT |
| Manual (hold) | Left Shift | B |
| Back to the checkpoint | R | Y |

- **Tricks:** the way you flick is the trick, how quick is how high. Kickflip and shove-it together are a tre flip. Rotating goes in half turns, at most a 360 a jump.
- **The floor:** touch it and you are back at the last thing you reached, without your open combo.
- **Combos:** different tricks multiply. It's yours once you have ridden on for a moment; a manual keeps it open.
- **Same again:** everything pays for two jumps, and the same trick is worth less every time.
- **Paint:** a combo you have landed paints its spots in your colour. Tricks off your rival's paint count double, and take it.
- **First home:** every second you didn't need is worth points, and your rival has 30 seconds left.
- **Ram them:** ride into your rival, faster than they are, and half of their open combo is yours.

**Last Two Standing (shooter):** a shootout over the shoulder in a street that is mostly rubble. Whoever is taken down loses the round; best of three. Every hit also slows you down.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Move, look | W A S D, mouse | Left stick, right stick |
| Fire, aim (hold) | Click, right click | RT, LT |
| Sprint | Left Shift | L3 |
| Jump, climb | Space | A |
| Crouch, slide (while sprinting) | C | B |
| Dive | V | R3 |
| Reload | R | X |
| Punch | F | D-pad up |
| Gadgets | Q, E | LB, RB |
| Weapons | 1, 2, 3 | Y |

- **Intro:** 18 seconds before the first round. Space, a click or A skips it, and you don't have to wait for your rival's.
- **Kit:** before each round, pick a main gun, a sidearm and two gadgets. 45 seconds in the first round, 20 after that. The 3-2-1 comes once you both have yours.
- **Wounds:** the less health you have left, the slower you are, down to 62% of your speed.
- **Medkit:** a gadget, twice a round. 3 seconds of bandaging give 50 health. You walk slowly meanwhile, and a hit stops it.
- **The other gadgets:** flashbang, smoke, frag grenade, grappling hook, a decoy that runs and shoots blanks, and an arm shield.
- **Flare:** after 80 seconds you both see where the other one is. After 150, whoever has more health wins.

**Hard Shoulder (action):** the driver takes a truck with an EMP out of the city, the assassin climbs along it to the cab. Who is who swaps every time. Which film it is, a summer evening or neon in the rain, is left to chance.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Steer, climb, walk | W A S D | Left stick |
| Look | Mouse | Right stick |
| Fire, hit | Click | RT |
| Clipboard (driver), aim (assassin) (hold) | Right click | LT |
| Dodge (hold) and push; on foot: roll | Space | A |
| Bandage (hold) | Q | LB |
| Gas, shaped charge (assassin) | E, F | RB, d-pad up |
| Lie flat on the roof, crouch, jump off | C | B |
| Run on foot | Left Shift | L3 |
| Reload, punch | R, V | X, R3 |
| Weapons | 1, 2, 3 or the wheel | Y |

- **The truck** drives by itself. Whatever it hits slows it down for a while. Below 30 mph for 3 seconds, the EMP goes off and the assassin wins.
- **The wind:** the faster the truck, the slower the assassin climbs. Low signs sweep whoever stands on the roof.
- **The mirrors** show both sides, but not the roof. The assassin can get at the driver through both side windows, the windshield and the hatch in the roof.
- **The driver** sits, and has a shotgun, a pistol, a bat and a steel clipboard. Raise it just as a blow lands to counter.
- **Bandages:** two each. The driver can't steer meanwhile, and the assassin has to be on the roof.
- **After 60 seconds** the EMP is dead and the truck stops. Both get off when they like, and finish it on the road with what they have left. After 75 more seconds, whoever has more health wins.

**Double Time (rhythm shooter):** you run through a shooting range in the rain, on rails, to the beat of "Sector 7 Loop". Shoot the drones on the beat. First to the finish wins.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Shoot, fire, load | Space, click or F | A, X or RT |
| Pull your sights | Arrows or W A S D | D-pad or left stick |

- **When:** a ring closes on the next drone. Shoot when it meets the band. The strip at the bottom says the same.
- **Speed:** perfect shots make you faster, and the song with you. Your speed has five bars.
- **Zaps:** a drone you miss crackles, and zaps you as you come past. That costs a bar and leaves its charge behind. With no bar left the next zap stuns you: the music dies, and you are counted back in.
- **Board:** at the end of a leg, pull your sights the way the arrow points, on the beat, and fire. The closer to the middle, the faster you start the next leg.
- **Reload:** energy cells line up with the drum. Press on the beat; a perfect one loads two.

**Half Light (racing game):** two light cycles in a white half pipe under a blue sky, up to 1,000 mph. Now and then the pipe closes to a tunnel, and you can ride over the roof. First over the line wins. You are always the blue one, on both machines.

| | Keyboard | Gamepad |
|---|---|---|
| Steer | A D | Left stick |
| Brake (hold) | S | LT |
| Dash | Space | A |

- **Speed:** comes by itself. It stops at 960 mph: arrows, a slipstream, or being far behind take you to 1,000.
- **Arrows:** give you 32 mph.
- **Yellow gates:** they block a part of the pipe, and some turn. A crash costs four tenths of your speed.
- **Walls of light:** beside your rival's you get faster. Touch it, and you lose a tenth of your speed. Where it fades out at its end, it does nothing.
- **Dash:** half a second of up to 220 mph more, every five seconds, and straight through the light. Steer into your rival with it, and they fly aside, lose speed and can hardly steer for a moment: best just before a gate.
- **Tunnels:** ride all the way round. Where the roof ends, you slide back down, and that costs speed.

**Big Crunch (sports game):** two gods sit cross-legged above a galaxy each and move it by hand. 36,000 planets circle the black holes, and every one of them can be thrown. Make your rival's black hole eat so much that it swallows the universe. You are always the fire god on the host's machine and the ice god on the joiner's.

| | Keyboard and mouse | Gamepad |
|---|---|---|
| Move your galaxy | W A S D | Left stick |
| Aim | Mouse | Right stick (without it: at your rival) |
| Throw planets (hold, let go) | Left click or Space | RT or A |
| Halo, Swift Hands, White Hole | Q, E, R | X, Y, B |
| Famine, Dead Weight, Quake | F, C, V | LB, LT, RB |

- **Black hole:** grows with every planet it eats, most of all with thrown ones, and shrinks a little by itself during the first 70 seconds. The ring around it shows how full it is: at 100% it swallows everything, and you lose. Bigger is also slower.
- **Throwing:** the dots show where your planets will fly, pull of the black holes included. White dots: they'd go into your rival's. Afterwards it says what the throw did, and how many planets your rival got out of it.
- **Planets:** what you throw comes out of your own galaxy. With fewer than 300 you are a rogue black hole, and lose.
- **More planets:** brush past a small galaxy. Throws that miss your black hole but pass through your galaxy partly stay with you. Your rival's galaxy and yours push each other away.
- **Small galaxies:** touch their black hole with yours, and you swallow it: 7% heavier.
- **For you:** Halo throws back what flies in (3.5 seconds). Swift Hands winds up twice as fast and throws harder (6 seconds). White Hole makes your black hole 16% lighter and spits planets out.
- **Against them:** Famine makes their black hole eat faster (5 seconds). Dead Weight leaves them hardly able to move (4 seconds). Quake shakes one in eight of their planets loose.

**Moon Race (party):** two children's moon, made of cardboard boxes, tape and a bedsheet. Land, fill your bucket and get back up to your hoop. Most points after 3 minutes, or once both are home.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Steer the lander, walk | W A S D | Left stick |
| Look | Mouse | Right stick |
| Burn (hold); on foot: hop | Space | A |
| Soft burn (hold) | Left Shift | LT |
| Dig, plant the flag, store samples, climb in (hold) | E | X |
| Drop the last sample | Q | B |

- **Landing:** up to 100 points for a soft touch, one for every hundredth of the tank that's left, and 50, 30 or 10 within the rings of your colour. Come down too fast or too slanted and it falls to bits: no points for softness, 5 seconds of taping, and some fuel is gone.
- **Samples:** five kinds, and the bag holds 20 kg. Heavier ones are worth more, take longer to dig up, slow you down and need more fuel on the way home. The first dial says how much your tank can lift.
- **Storing:** hold E at your lander to empty your bag into it, then go and get more. What's stored is safe from your rival. With an empty bag, E climbs in and takes off.
- **Fuel cans:** two on the moon, 6 kg each. Every one you bring to your lander adds 25% of a full tank, which lifts about 10 kg more. Whoever gets there first has it.
- **The flag:** the first one on the hill in the middle gets 30 points.
- **Bumping:** hop into your rival and they fall over and drop the last thing they dug up.
- **Take-off:** what fuel you landed with is what you go home with, and there's always a small reserve. Fly through your hoop. The first one home gets 40 points, and the other one has 45 seconds left at most. Samples that aren't home don't count.

**Loose Ball (party):** a football match between giants, in the rain, and the two of you take turns at being the ball. Three turns each of 20 seconds. Whoever is kicked least wins; if it's the same, whoever stayed untouched longest.

| | Keyboard | Gamepad |
|---|---|---|
| Roll | W A S D | Left stick |
| Dash | Space | A |

- **Orange lines:** where the next kick goes. It turns bright when they no longer aim: that's when to be somewhere else. Whoever misses lies on his back for a second.
- **Late in a turn** more of them come after you, faster, and they swing back for less time.
- **A kick** sends you flying, and for a moment you can't do a thing. Nobody kicks you again until just after.

**Splash Page (fighting game):** a fight in a manga, ink on paper, with colour only in what hurts. Rai (red) against Gozu (blue), who are equally strong. Two knockouts win it.

| | Keyboard | Gamepad |
|---|---|---|
| Move, jump | A D, W | Left stick |
| Guard (hold) | S | LT |
| Hail: a flurry (hold for more) | J or F | X |
| Crescent: a big kick | K or G | Y or RB |
| Riser: throws them into the air | L or H | B |
| Vanish: appears behind them | I or T | A |
| Splash: everything you have | Q | LB |
| Dash (away from them: hop back) | Space or Left Shift | RT |
| Recover (thrown into the air) | Any move, or Space | Any move, or RT |

- **Combos:** a move that touches them can go straight on into another one. Each works once per combo, and every further blow does a little less.
- **Guard:** holds off everything, but wears down. Once it breaks you stand there dizzy. Raised at the last moment it costs nothing and throws them off.
- **In the air:** Hail or Crescent is a dive kick. Vanish and Splash work there too.
- **Recovery:** thrown into the air, any button catches you: you turn over once and can act again. Hold a direction to choose where you come down. It works a moment after the blow (RECOVER shows over you), so whoever threw you has just enough time for one more.
- **Meter:** three bars, filled by blows given and taken. Vanish takes one and goes round a guard, Splash takes all three.

**Dress Code (fighting game):** kung fu between two chrome mannequins in robes of light, on a glass floor in a digital place. Every hand and foot draws one line of light behind it. Getting out of the way is what it's about. Before the fight each picks a robe, which only changes how they look and stand.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Move | W A S D | Left stick |
| Light | Click or J | X |
| Heavy (hold: charged) | Right click or K | Y |
| Parry (just in time), guard (hold) | Space | LB |
| Duck, weave, hop | Space (hold) + S, A or D, W | LB (hold) + left stick |
| Dash, run (hold) | Left Shift | RT or A |
| Focus (hold), then light or heavy | F | LT |
| Take down | X | B |

- **Dodge:** duck or weave under high and middle blows, hop over low ones. Nothing at that height touches you, and you can hit back. The later you do it, the more structure and focus it's worth.
- **Structure:** the thin bar under your health. Blocking and getting hit fill it. When it's full it breaks, and you can be taken down whatever your health is.
- **Twice:** after the first fall you get up again. You hit harder, but have less health. The second one loses the round.
- **Focus:** time nearly stops, and you pick a blow that nobody gets away from. Dodging and parrying fill it.
- **Strings:** four lights in a row, or a heavy in between them. S then W and a click is a palm strike, with the right button a sweep. A click while running is a flying kick.

**Floor Model (hide and seek):** a furniture store at night, all of it laid out of pieces of wood. One of you is an armchair, a dining chair, a floor lamp, a potted plant or a grandfather clock, and wants to walk out. The other is the night guard, in first person, with a flashlight. The roles swap every time.

| Furniture (from behind) | Keyboard, mouse | Gamepad |
|---|---|---|
| Walk | W A S D | Left stick |
| Look | Mouse | Right stick |
| Run, which is heard | Left Shift (hold) | A (hold) |
| Throw a cushion | Click or F | RT |

| Guard (first person) | Keyboard, mouse | Gamepad |
|---|---|---|
| Walk | W A S D | Left stick |
| Look | Mouse | Right stick |
| Run | Left Shift (hold) | A (hold) |
| Check a piece | Click or F | RT |
| Flashlight on or off | Right click or E | LT |

- **Start:** the lamps stay on for 8 seconds, so the guard can look at where everything stands. Then it's 2 minutes of night.
- **Exits:** there are two doors. Stand at one and it opens slowly, which creaks. It stays as far open as it is when you have to go.
- **Checks:** the guard checks a piece within about 4 metres. Three wrong ones and they're fired. While they put a ticket on a wrong one, their light is out.
- **Cushions:** a cushion makes a noise where it lands. The furniture has three.
- **Batteries:** the flashlight lasts 40 seconds and charges at the two green lamps on the walls, dark while it does.

**Pointed Out (hide and seek):** a convention hall with 3150 visitors, in pixels, and one of them is a player. For the seeker it's an ordinary find-the-person picture. For the hider the seeker's cursor is a mouse pointer as high as a house, and its shadow falls towards them. The roles swap every time.

| Hider | Keyboard, mouse | Gamepad |
|---|---|---|
| Walk | W A S D | Left stick |
| Look | Mouse | Right stick |
| Run | Left Shift | A |
| Copy the look of somebody next to you | Right click or E | LT |
| Wear it | Q | Y |

| Seeker | Keyboard, mouse | Gamepad |
|---|---|---|
| Move the view | W A S D, or the pointer past the edge | Left stick |
| Pointer | Mouse | Right stick |
| Point somebody out | Click or F | RT |
| Look closely (hold) | Right click or E | LT |

- **The hider** wins with 10 of the 15 golden tickets: stand by one for a second. Every one taken shows the seeker a ring that it was in.
- **The seeker** wins by clicking on the hider, or when the 3 minutes are up. The card shows what the hider really looks like; a few visitors look nearly the same.
- **A copied look** lasts 8 seconds, then takes 20 to come back. Your own sleeves show whose it is.
- **A wrong click** turns the pointer into an hourglass for 4 seconds.
- **The crowd** is so scared of the pointer that it pretends it isn't there: people stroll off, look the other way, and come back once it is gone or an hourglass. The hider had better go along: whoever stays put stands out. Not for certain, as a few visitors don't dare to move.
- **Running** stands out, as nobody else does. People only get a little nudge from the hider.

**Short Circuit (party):** two remote control cars on a small track, and you both see all of it. First to finish six laps wins. Each match is somewhere else: a road rug in a child's room, the backyard, or a chalk line on the sidewalk.

| | Keyboard | Gamepad |
|---|---|---|
| Steer, pick a car | A, D | Left stick |
| Gas | W | RT |
| Brake, reverse | S | LT |
| Drift (hold), ready | Space | B or RB (A is ready too) |
| Boost (hold) | Left Shift | A or LB |

- **Three cars:** you pick one before every race, on the workbench. The buggy lands every jump without losing speed, the monster truck shoves hardest and doesn't mind mud and bumps, and the rally car is the fastest. You can both take the same one.
- **Steering:** left and right are the car's own. When it comes towards you, they are the other way round on the screen, as with a real one.
- **Boost:** batteries on the track fill it. So does drifting, and flying over a ramp. The little screen on your remote shows how much you have.
- **Off the track** it's slower. Too far off, and somebody puts your car back.
- **In the way:** a cat walks across the rug. The backyard has a puddle of mud, bumps, tires, and a ball that rolls where you push it. The sidewalk's track crosses itself, so mind who comes from the side.

**Tin Bull (party):** a mechanical bull in a silent film. You take turns on it, three rides each, and it keeps telling you what to do. Whoever stays on for the most seconds in all wins.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Tap, hold or mash, whichever it shows | E, Space, F, Left Shift | X, A, RT, LT |
| Follow the arrows | W A S D or the arrow keys | Left stick or d-pad |
| Lean | A / D | Left stick |
| Go round | The mouse | Right stick |

- **Tap:** when the gold ring closes on the white one. **Hold:** press, and let go on the red. **Mash:** as fast as you can. **Lean:** keep the needle on the gold. **Row:** the arrows, from left to right. **Go round:** the way the arrow goes. **Crossed out:** don't touch that key.
- **Grip:** a missed call costs a quarter of it or more, a perfect one gives a little back. No grip left, and you fly.
- **It gets worse:** Trot, Buck after 5 seconds, Wild after 10, Fury after 15. Every call gets faster, and later you have to hold one key and do something else as well.

**Split the Party (from above):** a dungeon crawl in turns, with painted miniatures on a table. You each pick three of five heroes, and both parties go through the same four rooms. Whoever carries the most loot out wins. It's a long one: 10 to 15 minutes against a person.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Walk, hit, open, help up | Click | A |
| Pick an action | 1 to 6, or click it | LB / RB |
| Never mind | Right click | B |
| End the turn, or hurry the others (hold) | Space | Y |
| Move, turn and zoom the view | W A S D, Q / E, wheel | Right stick, LT / RT |

- **A turn:** walk as far as the line on the floor, one action (green) and one bonus action (orange), in any order. 45 seconds, and no clock against the bot.
- **The die** decides everything. Point at somebody to see your chance, and why. High ground helps, and so does it when they're asleep, stuck or on the floor.
- **Loot** picks itself up when you walk over it, and only counts once the room is over. Whoever falls drops half of what they carry, and is back in the next room. Friends can help them up sooner.
- **Walk away** from somebody and they get a swing at you. Slip Away, Jump and Misty Step don't have that problem.
- **Shove** people down holes and off ledges. Barrels go off when they burn.
- **The rooms:** goblins in a cellar, a hole in the floor, six chests of which two bite, and a dragon that's asleep. Everything you take in there makes it more likely to wake up.

| | Action | Special | Bonus |
|---|---|---|---|
| Hilda, fighter | Greatsword | Big Swing, at everyone around her | Second Wind |
| Pim, rogue | Daggers | Pickpocket: half of what a rival carries | Slip Away |
| Quill, wizard | Fire Bolt | Fireball | Misty Step |
| Odile, cleric | Mace | Command: a rival drops everything | Healing Word |
| Fenn, ranger | Longbow | Snare Shot: they can't walk next turn | Fetch!: the ferret gets it |

**No Picnic (from above):** a tower defense. You each guard a picnic, with an anthill in the middle. Build a maze on your lawn that keeps bugs off your blanket, and spend the same sugar on bugs that go for the other one's. Most lunch after four minutes wins, or right away if the other blanket is empty.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Build, slap a bug, put food back | Click (drag to build a row) | A |
| Pick what to build | 1 to 6, or click it | LB / RB |
| Send bugs | Q W E R T Y, or click them | D-pad left / right to pick, up or RT to send |
| Make a tower stronger, take it away | F, X | X, Y |
| Let go | Right click | B |

- **Lunch:** twelve things each. A bug takes one and has to carry it all the way back to the hill. Squash it before that and it drops it. If it gets there, the food lands on the other blanket.
- **The maze:** the white thread shows which way they'll go. There always has to be one, so you can't wall yourself in. Grasshoppers jump over it, and wasps fly.
- **Towers:** juice boxes are only in the way. Ketchup is quick, salt slows and hurts snails, soda goes off in a crowd, the swatter is for wasps, and the magnifying glass gets hotter the longer it stays on one bug, but not in the cloud's shadow. Each gets stronger twice.
- **Sending pays:** every bug you send raises what you get every eight seconds, for good. The raccoon (after 1:40) pays nothing, but takes three things and knocks over what it passes.
- **For the last 75 seconds** a lot more of them come, to both.

**The Handoff (wildcard):** not one of the games on the TV, but there's a switch for it at the bottom left. It turns up by itself between two rounds. You meet on a foggy bridge to swap briefcases, and yours is full of gold or empty.

| What you hand over | Points |
|---|---|
| Both full | +1 each, and it counts towards clothes you can't get any other way |
| One empty | +1 for whoever sold out, -1 for the other (never below 0) |
| Both empty | Nothing |

| | Keyboard | Gamepad |
|---|---|---|
| Full, empty | A, D | Left stick |
| Promise, doubt | W, S | Left stick |
| Ready | Space | A |

- You have 20 seconds to talk, promise and lie. Both ready? Then it's over in three.
- Nobody sees what you pick, only that you did. You can change it until time runs out. Pick nothing, and your case is full.
- It never comes at match point, or when it could win the match, and there are at least three normal rounds between two of them.
- The bot remembers what you did last time.

**Air Hockey:** first to 7 goals, or most after 2½ minutes. Level? Golden goal, and the goals keep growing.
The mouse moves your mallet and Click uses a power-up (W A S D + Space work too).
- **Power-ups:** shoot the puck over a coin. It goes to whoever hit the puck last: fireball, ghost puck, shield, giant mallet, freeze or three pucks.
- **The table** joins in every few seconds: bumpers, portals, a black hole, a windmill, sliding goals or wide goals. The scoreboard warns you first.
- Keep the puck on your side for seven seconds and the table blows it over to your rival.

**Castle Siege (side on):** build a castle, then bring down the other king. You start with a small keep, some gold and 40 seconds of truce.

| | Build, aim, fire | Cancel | Next tab | Tool on it | Next weapon |
|---|---|---|---|---|---|
| Keyboard, mouse | Mouse | Right-click | Q, E | 1 to 4 | F |
| Gamepad | Left stick + A | B | LB, RB | D-pad left, right | X |

The tools are on four tabs: Build, Weapons, Workshop, Troops. Looking at another tab leaves the tool or weapon in your hand. W A S D and the wheel move the view, Space switches between your castle and the whole field.
- **Walls:** drag from the ground or from a wall, in any of eight directions. Everything has weight. Floors need walls or braces under them, or they sag, glow red and break. The preview turns red if it won't hold.
- **Timber** is cheap and bends, but burns. **Stone** is strong and fireproof, but heavy. Drag stone over timber to replace it.
- **Weapons** go on a floor, and reload after each shot. Hold one and drag to aim, let go to fire. The dots show the way; the wind pushes boulders and fire pots most.
  Catapult: lobs over walls. Ballista: straight, goes through timber. Cannon: smashes stone. Fire pots: burn timber and the ground. Archers and boiling oil work by themselves, against troops.
- **Troops** march on the nearest wall. Swordsmen hack at it, a sapper blows himself up at the foundations, a ram breaks stone.
- **Also:** mints make gold, masons repair what's near them, and you can repair (half price) or tear down (pays back half) anything.
- Hit the king, or knock his castle out from under him. For the last 90 seconds gold comes in twice as fast and weapons reload quicker.

**Apex Rush:** three laps, first of you two over the line wins. The other six cars are traffic.
Each race is on one of five tracks at random, never the same one twice in a row: Neon City (dusk), Breakwater (a harbour in a midnight storm), Switchback (a mountain pass at sunrise), Red Mesa (a desert strip on a hot afternoon) or High Orbit (space, first light).
Before the countdown the track is built in front of you, the cars come out of portals and drive to their places. Space (A on a gamepad) skips it; online that takes both of you.
W A S D drive, Space drift, Left Shift boost, E power-up, Q (or the mouse wheel) next power-up, F phase. Gamepad: stick, RT / LT pedals, LB or B drift, A or RB boost, X power-up, right stick left / right to scroll through them, Y phase. M: music on/off.
- **Power-ups:** drive through a box. You can store three, and scroll to the one you want to use. With all three full, a box tops up your boost instead. Whoever is behind gets more turbos, rockets and wormholes, whoever is ahead more shields and mines.
  Wormhole: a portal opens in front of you, you shoot down a tunnel at 1200 km/h, and come out of another just ahead of your rival, or of the next car if your rival is behind.
  Turbo: two seconds flat out. Shield: seven seconds, stops one hit and wins every shove. Rocket: chases your rival, or the next car. Mine: dropped behind you. Pulse: kills the engine of everyone near, and sets off rockets and mines.
- **Phase glitch:** glitch out of existence for a second and a half. Rockets, mines, pulses and cars go straight through you, but so do the boxes, and walls still count. You always have it; it takes 15 seconds to recharge.
- **Side lanes:** follow the signs where the road splits. Every track has three: a tunnel, a high road with a jump half way, and one that squeezes through (in the city the Underpass, the Skyway and the Alley). All of them are narrow, about as quick as the main road, and have more boxes.
- Nothing triggers a spin. Every push acts on the car as it happens, and its tyres hold, slide or let go depending on how hard and where. A brush is a wiggle, a lean on the tail is a slide, a ram sends it round. Whoever does the ramming keeps their nose straight.
- Sliding? Steer the way the car is travelling and wait for the tyres to bite.
- Drifting: steer and hold drift to throw the tail out. The car keeps its angle and follows the bend; steer into it for a tighter line, away from it for a wider one. The longer the drift, the bigger the slingshot when you let go: blue, gold, then pink. A wall or a hard shove costs you the charge.
- Drifting and slipstreaming fill the boost bar. After a spin, brake also reverses.

**Crown Climb:** A/D move, Space (or W) jump, Click (or F) for a big bubble wave that yanks your rival toward you if it touches them (2s cooldown).
Hold jump to go higher, jump off walls (each wall once per airtime), stomp on your rival's head, use the springs.
- Lava rises the whole time and speeds up if someone gets far ahead. Touch it and you're out.
- Meadow, then the Works (pop-up spikes, swinging maces), then open sky: no walls, gusts of wind, and lightning that hits where the leader was standing.
- Which ledges are trapped changes every round.

**Square Up (fighting game):** pick a fighter (left / right, any attack to lock in), then knock your rival out. Two knockouts win it.

| | Move, jump, crouch | Light, heavy, special, throw | Dash | Weave |
|---|---|---|---|---|
| Keyboard | W A S D | F, G, H, T | Left Shift or Space | Q |
| Gamepad | Stick or d-pad | X, Y, B, A | Right trigger | Left trigger |

**Saber Duel (3D, one shared camera):** Player 1 is red, Player 2 is blue.

| | Move | Slash | Heavy | Low sweep | The Force | Guard (hold) | Dodge |
|---|---|---|---|---|---|---|---|
| Keyboard | W A S D | F | G | T | Hold H + direction | Q | Left Shift or Space |
| Gamepad | Left stick or d-pad | X | Y | A | Right stick | Left trigger | B |

- Tap slash up to three times for a string of cuts. From further off, slash lunges and heavy leaps.
- **Guard height:** while guarding, hold up for a high guard or down for a low one; let go for mid. You can still walk toward and away from your rival.

| Guard | Slashes, lunges, saber throw | Heavies | Low sweep |
|---|---|---|---|
| High | Stops them, but wears down 1.5x as fast | Stops them at half the wear | Trips you |
| Mid | Stops them | Stops them | Trips you |
| Low | Stops them, but wears down 1.5x as fast | Come down over it | Stops it |

- The low sweep cuts the legs from under your rival. Guard low, dodge it, leap over it or parry it. It also works after two slashes.
- **The Force:** on a gamepad just flick the right stick, even while guarding. On the keys, hold the Force button, then press a direction. Toward your rival pushes them away, away from them pulls them in for a slash, up throws them into the air (catch them with a heavy as they fall) and down slams them into the floor. It costs half the purple bar, wears down a guard, and takes a leap out of the air.
- **Saber throw:** hold guard, then press the Force button (right trigger on a gamepad). The blade spins out across most of the ring and flies back to your hand. It costs half the purple bar. Block it, parry it, dodge it or leap over it. Until the blade is back you can't guard or strike, so a miss leaves you open. Two blades thrown at once knock each other away. On the keys, the Force button always throws while you hold guard, so let go of guard to push, pull, lift or slam.
- **Saber Storm:** hits you deal and take fill the gold bar at the bottom. When it's full, press slash and heavy together. If the dash lands, a cutscene plays out eight hits, ending with your rival driven into the floor. Straight after a slash that landed it can't be avoided. Otherwise dodge it, parry it, or hold a guard that is more than half full.
- Raise your guard just before a blow lands to parry it, at any height. Heavies wear a guard down until it breaks.
- When two heavies meet, or two cuts clash twice in a row, the blades lock: hammer slash to win.
- Whoever loses health flares up, their blade gutters, and the number over their head adds up over a string of hits. Your edge of the screen goes red when it's you (all of it when you have the screen to yourself). A blocked hit does none of this.
- **Hard mode:** under 60% health, a cut that catches you attacking or staggered takes a limb off (the next goes under 30%). First slash: left arm. Later slashes and heavies: right arm. Low sweep: a leg.
  - Left arm: no Force or saber throw, and your guard wears down faster. Right arm: slower, weaker swings. A leg: you crawl, and can't dodge, lunge or leap. Both arms: you lose.
  - A stump bleeds for six seconds, which can't kill you. A slash that finishes you takes your head.

**Skysunder (3D arena fighter):** Player 1 is Kiln, a walking furnace. Player 2 is Tarn, a knight of ice and deep water. Both fly, and always face each other. Every fight is on one of six stages out in the void, picked at random:

| Stage | |
|---|---|
| Event Horizon | A black hole drags whoever is sent towards it even further |
| Shattered Moon | Plates to hide behind, or to send somebody through |
| Star-Eater | Inside a ribcage; every rib can be snapped |
| Chained Star | Near the star your ki fills by itself. Touch it and you burn |
| Prism Reef | Beams and ki blasts bounce off the crystals |
| World Gate | Fly into the gate and you come out behind your rival |

The controls are those of *Dragon Ball: Sparking! Zero*, in its Standard layout:

| | Gamepad | Keyboard, mouse |
|---|---|---|
| Move | Left stick | W A S D |
| Up / down | LB / LT | Space / Left Ctrl (or C) |
| Melee (hold: Smash) | X | Left click (or G) |
| Ki Blast (hold: heavy) | Y | Right click (or H) |
| Perception (hold) | B | Q |
| Guard (hold) | RB | E |
| Dash | A | F |
| Charge (hold) | RT | Left Shift |
| Dragon Dash | RT + A | Shift + F |
| Beam (hold: bigger) | RT + X or Y | Shift + click, or 3 / 4 |
| Finale | RT + B | Shift + Q, or 5 |
| Transform | D-pad up | Z |
| Vanishing Assault | A + X | V |
| Revenge Counter | Press right stick | R |
| Look round | Right stick | |
| Hide the hints | Press left stick | |

- **Hold Charge** and a list shows every big move, the button for it and what it costs. What you haven't got enough for is dark.
- **Combos:** tap Melee up to five times. Ki Blast in the middle of it sends them flying (that's a Rush Chain), and so does holding Melee for a Smash. Hold ahead, back or a side to choose where they fly: ahead is up, back is down.
- **Follow-ups:** while they fly, Ki Blast appears in their way and hits again (Vanishing Attack), Perception slams them down (Lightning Attack), and Dash flies after them (Dragon Homing).
- **Guard at the last moment** and you're behind them, whatever they swing. Bolts go back where they came from. It also slips away from someone who appears in your way. A fully wound-up Smash breaks a guard that was up already.
- **Perception** turns blows, bolts and beams aside, and drains your energy. Raised at the last moment, a blow costs nothing. A full Smash or a finale goes through it.
- **Being hit?** Revenge Counter throws them back for half your energy. Or push ahead and press Melee just as the next blow lands (Super Counter): free, but you get one try.
- **Dash:** a quick step at your rival. Aside, back, up or down it can't be hit. **Dragon Dash** flies on by itself until it gets there; steer to go round, or press Dash to stop. **Vanishing Assault** puts you behind them from up to 16 m away.
- **Five forms each:** fighting fills the gold bar, and Charge fills it faster. When it's full, Transform goes up a form, all the way to **White Heat** (shrugs off light blows, and its fists burn) or **The Deep** (turns a blast away every few seconds).
- **The fire round a fighter** grows with its ki bar: thin and glassy when it's low, a blaze when it's full. So you can see what your rival has left.
- **Or your finale:** it needs a full gold bar too, and empties it. Eruption follows your rival and goes off under them; Maelstrom drags them in.
- **Flying ahead** takes you straight to your rival, however high up they are.
- **Gamepad:** the further you push the stick, the faster you fly.
- **Beams** that meet head on lock: hammer Melee, Ki Blast or Perception to push yours through.
- Smash someone into a stone: a small one breaks and hurts them, a big one stops them. Fly round the whole void, but there's an edge to it. M turns the music off.

**Masquerade (seen from above):** a masked ball with thirty guests. Two of them are you and your rival, and nobody is marked, not even you.
- **Find yourself:** move a little and see which guest does the same. Then stroll, linger and bow like the others do.
- **Errands:** tap Action in the three golden circles. A chime follows one to three seconds later, so your rival looks for whoever was just there. After a chime, your next errand doesn't count for 14 seconds.
- **Pistol:** hold Action. Drawing takes a second, everybody sees it and the crowd runs. A direction picks who to aim at; let go to shoot whoever is circled, or before it's ready to put it away. Shoot anybody but your rival and you lose.
- Guests go home as midnight nears, so there are fewer and fewer to hide behind. The clock on the wall shows how long is left.

**Rainbow's End (third person):** carry a sack of gold over floating islands to the pot at the end of the rainbow. Your rival does the same next to you, too far away to touch.

| | Move | Look | Jump, lunge | Hold tight | Watch your rival |
|---|---|---|---|---|---|
| Keyboard, mouse | W A S D | Mouse | Space | Click (hold) | Right-click (hold) |
| Gamepad | Left stick | Right stick | A | RT | LT |

- **The gold is loose.** The sack swings as you move, and coins fly out when you start, stop, turn or land too hard. Walk over fallen coins to pick them up.
- **Holding tight** closes the sack: for landings, hammers and gusts of wind. You go slower and can't jump.
- **Climb** by walking into ivy or the beanstalk. Jump lunges over bare rock. Mind the acorns.
- **Flags** give 10 coins each, the first time you pass. **Falling** costs 6 and takes you back to the last one.
- **At the pot:** the first one there gets 10 extra coins, and the other has 20 seconds left. Most gold in the pot wins.

**Thin Ice (behind your skater):** a race over 940 metres of ice. You skate by clicking. Every race is on one of four maps, never the same twice in a row: the Old Canal at dusk, a fjord under the Northern Lights, an Icebound Harbour in the sun, or the Winter Palace at dawn.
| | Left foot | Right foot | Steer |
|---|---|---|---|
| Keyboard, mouse | Left click or F | Right click or G | A D |
| Gamepad | LT | RT | Left stick |

- **Rhythm:** a light glides from one circle to the other. Click that side while the light is inside. The better your timing, the harder you push.
- **Streak:** every perfect push in a row, up to eight, makes them all stronger.
- **Burst:** with all eight, push both feet at once to spend them on a short sprint: to pass, to escape or to save for the end. Afterwards you catch your breath before a new streak begins.
- **Off the beat:** a push too soon or too late is weak, so clicking faster only slows you down. The same foot twice makes you stumble.
- **Bends:** the beat gets quicker as you speed up, and quicker still in a bend. Miss it and you drift wide.
- **Slipstream:** there's less wind right behind your rival. You can also shove them aside.
- **Thin ice:** red lanterns mark it. Steer round, or it breaks under you and costs you almost half your speed. The snow along the banks slows you too.

**Dumpster Dive (first-person):** you're both thrown into a pit full of rubbish. Five bananas are buried in it. Dig one out, carry it to the incinerator and press the button. First to burn three wins.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Move, run | W A S D, hold Left Shift | Left stick, hold A |
| Look | Mouse | Right stick |
| Grab, and keep hold | Hold Right-click (or E) | Hold LT |
| Throw: hold to aim, let go | Click (or F) | RT |
| Punch, press the button | Click (or F) | RT |
| Jump | Space | A |

- **Digging:** pull things off the heaps and throw them behind you. Flies buzz over every buried banana: look and listen.
- **Throwing:** dots show the way it will go, and turn red when it would hit. Heavy things don't fly as far, but knock people over.
- **Holding on:** up close, right-click grabs your rival and slows them down. Punch their arms and they drop things, their legs and they stumble.
- **If you're held:** grab back and punch, or keep your banana, keep moving and punch the arm that holds you. A few of those and they lose their grip.
- **Incinerator:** a banana in the tray counts for whoever presses, so guard yours. The peel comes back out, and is slippery.
- In the last minute every banana is marked. Time-out: whoever has burnt more wins.

**Hush (over the shoulder):** a packed station, a silenced pistol under your coat, and your rival somewhere in the crowd. Hit them three times, knife them from behind, or get them noticed. If you're both still standing when the last train comes, you both board it: a packed carriage, small hidden cuts, and nobody looks up until the next stop.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Move | W A S D | Left stick |
| Look | Mouse | Right stick |
| Shoot / quiet kill / cut | Click (or F) | RT |
| Steady the pistol / block | Hold Right-click (or E) | Hold LT |
| Hurry / slip aside | Left Shift or Space | A |
| Press on a wound | Hold R | Hold X |

- **Finding them:** nothing points at your rival, except for a moment after they shoot, run or are hit. Look for the scarf.
- **Aiming:** stand still, steady the pistol and wait for the ring to close: the shot goes where the dot is. Moving or from the hip, it strays.
- **Shots:** only people right beside you notice. One makes them curious (**?**): they look around more, and further. Two make them suspicious. After the third they fetch a guard (**!**) and show them where it was. Leave the area, and nobody finds you; stay, and the guard does. People forget a shot after 13 seconds.
- **Quiet kill:** stroll up right behind your rival while nobody close by is looking, and click. They hear the blade, and live if they turn round or run at once.
- **Attention:** running, aiming or bleeding where people can see it fills your bar. Full, and the guards have you. It empties while you blend in.
- **Trains:** while one roars through (about 3 seconds), nobody notices a shot. The boards count down to it.
- **The crowd:** good cover, but hitting one of them fills almost half your bar.
- **Turning heads:** shoot a lamp or a window near your rival, and everybody around looks at them.
- **Wounds:** a hit leaves a trail of blood until you stand still and press on it for 2 seconds, which also mends some of it. After each hit your coat's lining stops further shots for a moment.
- **Knives:** your wounds come with you on to the train, though nobody gets on with less than a quarter of their health. Tap for small cuts, up to three in a row. Blocking stops them but costs breath: out of breath, a block gives way and you're open. Block at the last moment to turn the knife aside, or slip out of reach. The lights go out in tunnels.
- Time-out: whoever has more health at the next stop wins.

**Ace High (3D dogfight):** Player 1 flies the red plane, Player 2 the blue one. Shoot your rival down three times.

| | Fly (up is up) | Guns | Rocket | Boost (hold) | Brake (hold) | Barrel roll | Flares |
|---|---|---|---|---|---|---|---|
| Keyboard, mouse | Mouse or W A S D | Click or F | Right click or E | Space | C | R | Q |
| Gamepad | Left stick | Right trigger | Left trigger | A | B | X | Y |

- **Guns:** aim at the small ring ahead of your rival, where they will be when the bullets get there. Hold too long and the guns jam.
- **Rockets:** keep your rival in front of you until the lock closes, then fire. You carry two, and get one back every 11 seconds.
- **Barrel roll** when it says ROLL to shake a rocket off. Bullets bounce off a rolling plane too.
- **Flares** blow up every rocket locked on to you, however far away, and any more in the next second and a half. They take 25 seconds to come back, so keep them for when you can't roll.
- **Brake** to turn tighter and get behind them, **boost** to get away. Both use the same energy.
- **Clouds** hide you: nothing can lock on to you inside one. **Balloons** carry repairs, rockets or red-hot guns: fly through one or shoot it.

**Dead Air (first-person):** one of you is loose on a spaceship; the other watches a dot on an old monitor and kills them with the ship. Roles swap every time.

| | Intruder | Operator | Gamepad |
|---|---|---|---|
| Mouse | Look (W A S D to run) | Move the cursor | Sticks |
| Click (or F) | Hold: crank a hatch, force a door or vent, patch up at a locker | Throw what's under the cursor | RT |
| Space | Hold: lock your boots to the deck | | A |
| R | Drop a beacon (2): the dot shows that, not you | Sweep now | X |
| Right-click (or E) | | Lights out in the room under the cursor | LT |
| C (or Left Ctrl) | Crawl, through vents too | | B |

- **The dot** is only where the intruder was at the last sweep. There is one every 3 seconds.
- **Intruder:** the operator sits in one of six control rooms. Cranking a hatch takes 6 seconds; in a wrong one the terminal says how far away the right one is. You have 3 minutes.
- **Operator:** four rooms have airlocks, which pull everyone out, and out of the next room if its door is open. The others have steam. Shut a door on them, or shut them in where the air is gone.
- **Power:** everything costs some, and every shut door keeps costing. At zero they all fly open and your screen goes dark.

**Blockfall (first-person parkour):** you're both at the bottom of a shaft that fills up with giant blocks. They come faster every 12 seconds. Last one not under one wins.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Move | W A S D | Left stick |
| Look | Mouse | Right stick |
| Jump, climb, kick off a wall | Space | A |
| Dash | C (or Q) | B (or Y) |
| Shove, kick a block | Click (or F) | RT |
| Aim your piece, let go to drop it | Hold Right-click (or E) | Hold LT |

- **Where they land:** an outline shows it, and a square closes in as the block gets near. The map shows the whole pit.
- **Climbing:** jump at an edge one block up and hold on. For more, kick off the wall and grab from there. Along a wall you can run.
- **Shove** your rival under a block, or off a ledge.
- **Rows:** eight in a row flash, then vanish, and all that was on them comes down.
- **No hiding:** a roof over your head gives way after 3½ seconds. Walled in? Kick a block three times and it breaks.
- **Gold block:** gives you one piece to drop wherever you aim. Your rival is told, so watch for theirs.

**The Monologue (action movie):** one of you is the hero, the other the villain. You swap every time the game comes up.

| Hero | Run | Jump, slide | Punch, or say something cool |
|---|---|---|---|
| Keyboard | A, D | W, S | Space |
| Gamepad | Left stick | Left stick up, down | A |

| Villain | Give the speech (hold) | Pick a trap | Spring it (laser: high, low) |
|---|---|---|---|
| Keyboard | Space | A, D | W, S |
| Gamepad | A | Left stick | Left stick up, down |

- **Hero:** up five floors to the big red button. Jump trapdoors, sharks and low beams, slide under high beams, stay out from under the press.
- **Villain:** the laser only charges while you talk. No hands free for traps then, and you see nothing but your own face. Let go to look at the cameras; you pick up where you left off.
- **Henchmen** can't hit anybody who keeps moving. Punch them.
- **The last word:** right after you escape a trap, say something cool. In the air it waits until he lands. It costs the villain his place in the speech.

**Last Train (gunfight on a train roof, in turns):** You both pick three moves in secret, then all of them play out at the same time. Three hits win. It opens with a 22-second intro: a tumbleweed, the train, two pairs of eyes and LAST TRAIN. The ready button skips it (online it takes both).

| | Shoot | Duck and load | Step in and kick | Switch side |
|---|---|---|---|---|
| Keyboard | Space | S | W | A or D |
| Gamepad | A | Left stick down | Left stick up | Left stick sideways |

- **Shoot beats kick, kick beats duck, duck beats shoot.**
- **One bullet:** ducking loads the gun again. You both see who is loaded.
- **Switching** dodges a shot and a kick, but only once a turn.
- **A kick** takes you a step closer, and only hits from close by.
- **Tunnel:** the marked move is in a low tunnel. Duck or kick, or it hits you.
- Every three turns the last carriage is let go, and you both run on to the next. After two minutes, more hearts win. Level? Both guns are loaded every turn, and the next hit wins.

The arrows and Enter work too, and so do J K L I to attack.
- **Block:** hold away. Add down for lows; stand for jumps and overheads. The fist or foot about to hit glows: white, block either way; green, crouch; orange, stand; purple, can't be blocked.
- **Combo:** light, heavy, special, pressing each as the last one connects. Uppercut (away + heavy) launches: hold up as it hits to jump after them.
- **Dash:** with a direction (none = away), or double tap. The start can't be hit. It also cuts an attack short. Double tap and hold to sprint.
- **Parry:** tap toward your rival just before a hit lands. **Weave:** hold it, then down to duck or up to hop over lows and throws.
- **Teleport:** tap weave alone just before a hit to reappear behind them. Costs one of the counters under your health bar.
- **Escape a throw:** press throw. **Get up fast:** press any attack as you land. **Double jump:** up again in the air.
- **Clash:** equal hits cancel out. Press again within about a second: special beats heavy, heavy beats light.

**Ripcord (drawn like an anime, the camera cuts in on what counts):** two spinning blades in a smooth bowl, in a canyon by day or on top of a volcano at night; which one is by chance. You build yours, pull the cord, and then stand at the edge and shout at it.
1. **Build:** take a beast, a ring, a tip and a cord. Each is a small edge. You both get the same rings, tips and cords to choose from. Left/right and Action, or the mouse.
2. **Pull:** press Action (or click) while the needle is in the gold. You get one try. Every swing is faster, but up to the fourth a clean pull is worth more.
3. **Shout:** your blade does it for about two seconds, then you need about four to catch your breath (the bar under the keys). Their shout stands next to them: answer it.
4. **Win:** spin is health. Hits cost some, and so does leaning on the floor. Whoever stops spinning or goes over an open edge (the striped parts; on the volcano, lava is below) has lost.
5. **Use the bank:** the floor rises towards the edge. Blades ride round on it, and an attack that starts from high up comes down faster.

| Shout | Key / stick | Beats | Loses to |
|---|---|---|---|
| Attack! | W / up | Flee | Counterattack |
| Counterattack! | D / right | Attack | Defend |
| Defend! | A / left | Counterattack, beast powers | Flee |
| Flee! (gets some spin back) | S / down | Defend | Attack |

At half its spin a blade wakes its beast. From then on Action calls its power by name, once every eight to ten seconds:

| Beast | Power |
|---|---|
| Phoenix | Gust: blows the rival away |
| Wyvern | Dive: throws your blade at them |
| Tortoise | Shell: hits barely count, and bounce back |
| Spirit Stag | Second wind: gives some spin back |
| Mammoth | Quake: shakes spin out of them |
| Octopus | Whirlpool: drags them in and drinks their spin |

**Cube Rage (first person, in a classroom):** you both sit down to solve a cube, and both slam it on the table instead. Twenty pieces each. First to rebuild theirs wins.

| | Move hand | Take / place | Spin the piece | Turn the cube | Thump / hold on |
|---|---|---|---|---|---|
| Keyboard, mouse | Mouse | Click, or drag | Right click, Q, E | W A S D, or drag beside the cube | Space |
| Gamepad | Left stick | A | LB, RB | Right stick | Y |

- **Where a piece goes:** the six middles never come off. Those with the colours of the piece in your hand light up: it goes where they meet, with its colours matching.
- **Right** snaps in for good. **Wrong** stays loose; click it to take it out again.
- **Thump the table** when it's charged: wrong pieces, the one in their hand and the last one they fitted all jump out.
- **Hold on:** their fist goes up first, for three quarters of a second. Press the same button before it lands and you lose nothing. Their meter turns red once they can thump. Press too early, with no thump of your own ready, and you can't hold on for a second.

The arrows turn the cube too.

**Golden Parachute (behind you):** you both jump out of a plane, with one parachute between you. Have it on your back when it opens.

| | Steer | Dive (let go: brake) | Lunge / roll away / tug |
|---|---|---|---|
| Keyboard, mouse | W A S D | Hold Space | Click or F |
| Gamepad | Left stick | Hold A | RT |

- **Catch it:** it was thrown out first, so dive after it.
- **Buckles:** four, and each takes a few seconds. The fourth opens the parachute and wins. At 420 m it opens by itself, for whoever has it.
- **Lunge** at whoever has it and you both have hold of it: hammer the button. Every buckle helps to hold on.
- **Roll** away from a lunge when you have it on.
- **No shoving** in the first 3 seconds out of the plane.
- **Geese, cows and falling pianos** cost you a buckle or the parachute. Balloons and blimps bounce you back up.

**Drop Quiz (shared screen):** a quiz show. You each stand on a trapdoor held by four bolts, over a tank of slime.

| | Buzz, then dare | Answer (the one on that side) | Turn the dial |
|---|---|---|---|
| Keyboard | Space | W A S D | A D, faster W S |
| Gamepad | A | Left stick | Left stick |

- **First to buzz answers.** Right: your rival loses a bolt. Wrong, or too slow: you do.
- **Dare them:** press the button again and your rival has to answer instead. Three times a match. If they know it, you lose the bolt.
- **Nobody buzzes?** Then you both answer in secret, and everyone who's wrong loses a bolt.
- **Numbers:** you both turn a dial, and the nearest wins. Exactly right also gives you a bolt back.
**Updraft (balcony, then behind your own plane):** two players at the top of a skyscraper, one sheet of paper each. Fold a plane, throw it, and nudge it along with gusts of wind.
1. **Fold (60 seconds):** six settings. Every change is flown at once in still air, and the chart says what's wrong with it. The plane in your hands turns to show the part you're changing, which lights up. Up/down to choose, left/right to change, Action when done. Or the mouse. A drawing of the plane shows which part each setting is about; of your rival you only see whether they're done.
2. **Throw:** aim, hold Action (or click) to wind up, let go. Hold too long and your hand shakes. The dots show how it will set off; gusts can still change that.
3. **Fly:** you can't steer it, only blow at it. Press a direction for one gust that way: to the side it leans over and turns a bit, down it drops, up it climbs a little. Or click, and it blows from the plane towards the mouse. You have three gusts, and one comes back every 3 seconds. The line along the bottom shows how far both planes are, and where the marked roofs come. Action shows your rival's plane.

| Setting | More of it |
|---|---|
| Paper | Heavier: faster, better against the wind, sinks sooner. Tissue stays up longest |
| Wings | From a dart (fast, straight) to a glider (far, but needs the right weight) |
| Nose | Steadier. Too much and it dives |
| Flaps | Nose up. Too much and it stalls, or loops |
| Tilt | Rights itself when it tips over |
| Fins | Keeps to its course, a little slower |

- **Score:** 1 point a metre, 5 a second. Marked roofs give 150, 200 or 250, double inside the ring; any other roof 25. Loops 40, rolls 25, close shaves 20, and 2 for each metre climbed on rising air.
- **Wind:** it squeezes between towers, climbs up fronts and tumbles behind them. Birds circle over dark roofs, where warm air rises. The forecast and the flags show which way it blows.

**Taken (third person in the air, then first person):** one of you flies a UFO over a farm at night; the other is the farmer. When the battery is empty the alien has to land and search on foot. Roles swap every time. It's drawn like an old sci-fi comic.

| | Alien, flying | Alien, on foot | Farmer | Gamepad |
|---|---|---|---|---|
| W A S D, mouse | Fly, look | Run, look | Run, look | Sticks |
| Click (or F) | Hold: beam | Grab; hold: search a hideout; from afar: stun ray | Hold: hide, use, hot-wire. Hammer it when caught | RT |
| Right-click (or E) | Heat view | Heat pulse | Hold: torch | LT |
| Space | Land | Leap | Hold: sprint (or Left Shift) | A |
| R | | | Shotgun, once found (2 shells) | X |
| C (or Left Ctrl) | | | Crouch: no noise | B |

- **From the air:** the beam tears off roofs and takes haystacks, crates and cows. A cow charges the battery. Hold it on the farmer and a tracker sticks, which gives them away five times later on.
- **On foot:** a heat pulse shows the farmer through walls, but not in a hideout until they've warmed it up. Drag them to your ship to win. You have until morning (3 minutes).
- **Farmer:** hideouts, radio, tractor and TV (switch one on to draw it away), a torch to dazzle it, a shotgun somewhere on the farm. Or hot-wire its ship and fly off: that wins too, but it can hear you.

**Small Town (first person):** a model town on a table. One of you is the size of an ant and needs 10 of its 15 gems; the other is the giant standing over it, and burns them with the laser on their head, like an ant under a magnifying glass. Roles swap every time.

| | Tiny one | Giant | Gamepad |
|---|---|---|---|
| W A S D, mouse | Run, look | Walk round the table; up and down: lean out over the town, or back; look | Sticks |
| Click (or F) | Get on the train; elsewhere: send off a wind-up decoy (2) | Hold: fire the laser | RT |
| Right-click (or E) | | Hold: lift the roof you look at with a floating hand | LT |
| Space | Dive; hop out of a crack | Hold up the magnifying glass, or put it down | A |
| C (or Left Ctrl) | Hold: sneak, crawl under cars | | B |

- **Tiny one:** stand by a gem for a second to work it loose. The eye on your screen shows how close you are to being spotted: running in the open fills it fast, sneaking slowly. The laser can't get into the cracks in the table, houses have mouse holes, cars and trees shield you until they've burnt down, and next to a figure you pass for one if you hold still.
- **Giant:** look for whatever moves. Whenever a gem is taken, a ring on the table shows you roughly where for 5 seconds. You can hold one roof up at a time, but can't walk while you do. The laser burns whoever stays in it for most of a second, but overheats after 4. Up on your toes (hold up) you see over the houses. The magnifying glass shows things 2.6 times larger and makes the laser hotter, for 7 seconds; then it needs a rest. When the 3 minutes are up you win.

**Buzz Off (3D drone race):** two four-centimetre drones, two laps, first home wins. Every match is on another map: a house on Christmas night, a garden in summer, an arcade after closing time, or dad's garage.

| | Fly (up is up) | Boost (hold) | Brake, turn tighter (hold) | Goggles |
|---|---|---|---|---|
| Keyboard, mouse | Mouse or W A S D | Space or click | C | R |
| Gamepad | Left stick | A or right trigger | B | X |

- **Let go** and the drone follows the lights by itself. Steer to cut corners, reach hoops and dodge things.
- **Boost** runs on charge. **Hoops** give the most; flying fast right along something without touching it charges too.
- **Behind them:** stay close on their tail and their charge comes over to you.
- **Scraping** costs speed. Hitting something head-on costs about two seconds.
- The train, the pendulum, the clockwork, the toast, the fan, a dripping coffee machine and the cat are all in the way. They keep the same time for both of you.
- Time-out (3½ minutes): whoever got further.

## Scenarios
| Scenario | Perspective | Win condition |
|---|---|---|
| Zombie Survival | First person | Last alive — endless, ever-growing horde |
| Sniper Showdown | First person | Rival dies or runs out of bullets (time-out: most health, then most bullets) |
| Spray Rush | First person | Most blocks in your colour after 1 minute |
| Archery Duel | First person | Rival dies or runs out of arrows (time-out: most health, then most arrows) |
| Until Sunrise | First person | Monster: kill the survivor. Survivor: last until sunrise (2 minutes) |
| Heist | First person | Thief: steal $4M and get out. Guard: catch them, or hold out until the police come (3 minutes) |
| The Curse | First person | It catches your rival, or they're the cursed one at midnight (2 minutes) |
| Crash Test | First person | Put your rival down, or take out both their arms, best of three (2 minutes a round; time-out: least hurt) |
| Tightrope | Third person | Rival falls off the rope, best of three (90 seconds a round; time-out: furthest along the rope) |
| Air Hockey | From your end | First to 7 goals (time-out: more goals, then golden goal) |
| Castle Siege | 2.5D, side on | Kill the other king (5 minutes; time-out: healthiest king, then the biggest castle) |
| Apex Rush | Chase camera | First over the line after 3 laps (time-out: furthest ahead) |
| Crown Climb | 2D platformer up a tall tower, chased by lava | Hold the crown for about a second, or rival falls in the lava (time-out: highest) |
| Sumo Ring | Top-down 3D | Knock rival off, best of three (40 seconds a round; time-out: closest to center) |
| Square Up | 2D, side on | Knock out, best of three (99 seconds a round; time-out: most health) |
| Saber Duel | 3D, side on, in the dark | Knock out, best of three (90 seconds a round; time-out: most health) |
| Wizard Duel | Over the shoulder, in a candlelit hall | Knock out, best of three (2 minutes a round; time-out: most health) |
| Skysunder | Behind your fighter, in the air | Knock out (3 minutes; time-out: most health) |
| Masquerade | Top-down 3D | Run three errands, or shoot your rival (90 seconds; time-out: most errands) |
| Rainbow's End | Third person | Most gold in the pot (3 minutes; time-out: whoever got further) |
| Broadside | First person | Sink the other ship while you keep yours afloat (3 minutes; time-out: less water) |
| Thin Ice | Behind your skater | First over the line (2½ minutes; time-out: furthest ahead) |
| Ace High | Behind your plane | First to three shoot-downs (3 minutes; time-out: most shoot-downs, then most health) |
| Dumpster Dive | First person | First to burn three bananas (4 minutes; time-out: most bananas) |
| Dead Air | First person | Intruder: find the control room the operator is in. Operator: kill them with the ship, or hold out (3 minutes) |
| Blockfall | First person | Last one standing (no time limit) |
| The Monologue | The hero from the side, the villain in close-up | Hero: hit the big red button. Villain: finish the speech (2 minutes; time-out: hero) |
| Last Train | Over the shoulder while you pick, from the side while it plays out | Three hits (2 minutes; time-out: most hearts, then the next hit) |
| Ripcord | Anime camera | Out-spin the other blade, or knock it off the edge (100 seconds; time-out: most spin) |
| Cube Rage | First person | Rebuild your smashed cube first (3½ minutes; time-out: most pieces in place) |
| Golden Parachute | Behind you | Wear the only parachute when it opens (at 420 m at the latest) |
| Drop Quiz | One screen for both | Your rival's four bolts come out first, and down they go (no time limit) |
| Taken | Third person, then first person | Alien: drag the farmer to your ship. Farmer: last until morning, or steal the ship (3 minutes) |
| Small Town | First person, one of you tiny | Tiny one: find 10 gems. Giant: burn them (3 minutes; time-out: giant) |
| Hush | Over the shoulder | Put your rival down, loudly or quietly, or get them noticed (100 seconds, the second half with knives; time-out: most health) |
| Moonshadow | Third person | Kill the other ninja, first to two rounds (3 minutes each; time-out: most health) |
| Flesh Wound | From the side | Put your rival down with a sword, twice (90 seconds a bout; time-out: least blood lost) |
| Redline | Behind your car | First over the line, twice |
| You're Welcome | Third person | Give your owner the most (2½ minutes; level: the next gift) |
| Updraft | Balcony, then behind your own plane | Fold and throw the better paper plane, and nudge it with gusts: distance, air time, landing and tricks (60 seconds to fold) |
| Buzz Off | Behind your drone, or through its goggles | First to fly two laps (3½ minutes; time-out: furthest ahead) |
| Stopgap | First person | First across the canyon and into the outhouse (3 minutes; time-out: whoever got farther) |
| Floor War | From above | Hold two of three spots for 75 points, or leave them no soldiers (4 minutes; time-out: most points) |
| The Floor Is Lava | Third person | First on the couch (3 minutes; time-out: whoever got further) |
| Getaway | Behind your car | Robber: grab 4 bags and get out of the city. Cop: wreck or arrest them first (3 minutes) |
| Claim Jumpers | Third person | First to 50 ore in the silo (3 minutes; time-out: most ore, then most on the line) |
| Express Lane | Third person | Get everything on your list, then through a register (3 minutes; time-out: most things in the cart) |
| Probable Cause | First person | Driver: get 8 pieces of contraband off a bridge unseen. Officer: catch them at it, or finish your questions (about 3 minutes) |
| Loose Ends | First person | Most jobs done right when Mission Control inspects, minus the wrong ones (3 minutes) |
| Ricochet | Over the shoulder | Hit your rival five times, or catch what they throw (90 seconds; time-out: most lights, level: next hit) |
| Small Gods | First person | First to launch a rocket off your planet (4 minutes; time-out: whoever's people got further) |
| Eye Spy | A tiny island each player turns round | First to spot 5 of the 9 things on the shared list, or most after 3 minutes |
| Say Cheese | From a balcony, and through your phone | First to photograph 3 of the 5 cosplayers on the shared list, or most after 3 minutes |
| Sold Separately | Over the shoulder | Most hits after five turns each, ten darts a turn (about 2 minutes; level: up to three short turns more) |
| Pushover | From your end of the machine | Shove the statue off their edge (2.5 minutes; time-out: whoever's half it stands on loses) |
| Again | Third person | First into the escape pod (9 loops of 25 seconds; time-out: whoever got further) |
| Post Haste | Over the shoulder | Knock your rival off their posts, best of three (90 seconds a round; time-out: most health, level: next blow) |
| Pop 'Em | One shared booth (hard mode: over the shoulder) | Most points after a minute (hard mode: after six stops; level: next points) |
| Kick the Can | One shared camera, and a small picture from your own | Most kicks after 90 seconds (level: next kick) |
| Mixed Signals | Your own conveyor belt, over the shoulder | Most things sorted right when the slots are opened, minus the wrong ones (2½ minutes) |
| Big Air | Behind your bike | Most points for tricks after 2 minutes (level: next points) |
| Draw the Line | One shared sheet of paper | Most sheets crossed in your own 60 seconds, then you swap |
| Spare Parts | Chase camera or from the driver's booth | Wreck their robot, best of three (2.5 minutes a round; time-out: robot in better shape) |
| Rabbit Hole | Behind your own fall, down the hole | Last one with a heart left (no time limit) |
| Robbers and Robbers | A mansion without a roof, from above | More loot in your car when the owner comes home (4 minutes) |
| Laser Tag | First person | Most points after 2 minutes (level: next point) |
| Run It Back | Over the shoulder; when they run, through the camcorder | First to spell V-H-S loses |
| Wish You Were Here | The whole beach, like a poster | More water in your tank after 2½ minutes, or a full tank |
| Shotgun | The store from above, then over your shoulder | First into the front passenger seat, best of three (time-out: nearer to the car) |
| Moon Race | Over your lander, then over your shoulder | More points after 3 minutes, or once both are home |
| Splash Page | 2D, side on, drawn like a manga | Knock out, best of three (75 seconds a round; time-out: most health) |
| Pointed Out | Hider: first person; seeker: the hall from above | Hider: 10 golden tickets; seeker: click on them, or time runs out (3 minutes) |
| Tin Bull | From the side, like a silent film | Most seconds on the bull after 3 rides each |
| Loose Ball | Low behind the ball, giants above | Fewer kicks after 3 turns each of 20 seconds |
| Short Circuit | The whole track from above | First to finish six laps |
| Hang Time | Behind whoever you play, over the avenue | Stay out of the street, best of three (90 seconds a round; time-out: fewest hits taken) |
| Quiet Please | Behind whoever you play, over the shelves | First to stamp their four books (3 minutes; time-out: most books) |
| You Watch It | Through your own eyes, at a padlock | Out first, or the last one it hasn't got, best of three (45 seconds a round; time-out: whoever it's after loses) |
| Guest of Horror | From locked cameras, one or more in each room | Get further as the guest than your rival does, one visit each (270 seconds a visit) |
| Small Wheels | Low behind your board, in a bedroom | More points of those who get to the rug (2 minutes, 30 seconds once somebody is home) |
| Last Two Standing | Over the shoulder | Last one up, best of three (150 seconds a round; time-out: most health) |
| Double Time | Through your own eyes, down a street in the rain | Be first at the finish, after three legs, three boards and three reloads (time-out after 120 seconds: whoever is further ahead) |
| Dress Code | 3D, from behind you | Take the rival down twice, best of three (2 minutes a round; time-out: most health) |
| Floor Model | Guard: first person; furniture: from behind | Furniture: get out of a door, or the guard checks three wrong pieces; guard: check the right one, or the night ends (2 minutes) |
| Hard Shoulder | Driver: first person; assassin: from behind; on the road both from behind | Driver: get the EMP out of the city and survive; assassin: kill them first, or let the truck get too slow (60 seconds, then up to 75 on foot; time-out: most health) |
| Half Light | Behind your bike | Be the first over the line (2 minutes; time-out: whoever is ahead) |
| Big Crunch | Above both galaxies | Their black hole gets too big, or they run out of planets (3 minutes; time-out: the smaller black hole wins) |
| Split the Party | A table from above | More loot carried out of four rooms |
| No Picnic | From above | Most lunch left after 4 minutes, or all of it |
| The Handoff (wildcard) | From the side | Nobody has to lose: see above |

## Saves and updates
Your room, clothes, money, wins, pets, keys, settings and pictures survive every update, also if you download the game into another folder. There's a copy of them in `ThatDidntCount` in your user's local app data (on Windows `%LOCALAPPDATA%`), and the way they were before each of the last 20 times you played is in `Before` in there. The editor and a built game each have their own.
- When a piece of furniture has changed its size and doesn't fit where it was, it goes to the nearest place where it does. If there's none, it's in the basement.
- Changing the game: what's saved goes by name (furniture, what's bought, games by their class) or by number (clothes, so new ones go at the end of their list). Don't rename or remove those. `Core/Den/Tests/UpdateTests.cs` fails if furniture or clothes do.
- Something new to save for a player also goes in the list in `Core/Den/Keeper.cs`.

## Add a scenario
1. Give it a folder of its own in `Assets/Scripts/Scenarios/`, named after its title (`KickTheCan/`), and create a class in there that inherits `Scenario`.
2. Build the world in `BuildWorld()`, parenting everything under `transform` (auto-cleaned after the round).
   Make objects with `Make.Prim` and materials with `Make.Lit`. `GameObject.CreatePrimitive` on its own is pink in builds: Unity leaves out its material.
3. Gate player input on `IsPlaying`. Use `Controls.Horizontal/Vertical/ActionPressed(playerIndex)`, or `Controls.Pointer(playerIndex, ...)`
   for the mouse (offer keys as well), `Controls.Drive(playerIndex)` for analog steering and pedals, or `Controls.LocalHand()` for a cursor that also works with keys and a gamepad. `Controls.LocalStaff()` is Tightrope's, `Controls.LocalThief()` Robbers and Robbers' and Wish You Were Here's, `Controls.LocalMoon()` Moon Race's, `Controls.LocalBall()` Loose Ball's, `Controls.LocalShopper()` Shotgun's, `Controls.LocalPhone()` Say Cheese's, `Controls.LocalCrunch()` Big Crunch's, `Controls.LocalQuiet()` Quiet Please's, `Controls.LocalWatch()` You Watch It's, `Controls.LocalPicnic()` No Picnic's, `Controls.LocalManor()` Guest of Horror's, `Controls.LocalNinja()` Moonshadow's, `Controls.LocalSword()` Flesh Wound's, `Controls.Gears(playerIndex)` Redline's pedal and lever, `Controls.LocalBike()` Big Air's, `Controls.LocalRodeo()` Tin Bull's.
4. Call `DeclareWinner(0 | 1 | -1)`; override `DecideOnTimeout()` for time-outs. For best of three, override `WinsNeeded` with 2: the game then makes a new scenario for each round and keeps count. If players choose something at the start, take it over from the last round in `Follow(last)`, as `SquareUp.cs` does.
5. Add the type to `ScenarioTypes` in `GameManager.cs`. (A wildcard, which turns up between two rounds, goes in `wildcard` there. It can override `Points` and `Verdict`.)
6. Explain it in `Briefing`: how to win, the rules and the controls, for the window between rounds and the pause menu. For a hard mode, fill in `HardMode` and `HardRules` there (the skull then appears by itself) and check `Hard` once the round starts. The keys in `Controls` there are also the ones players can move, so list all of them. If it takes several presses in a row to do something, list those in `Moves`: they go under the picture.
   For something to see between that window and the 3-2-1, override `IntroSeconds` and draw it by `IntroAt`, as `ApexRush.cs` does. It can be skipped by itself. A game where players choose something first, and which counts down by itself after that, overrides `StartsAtOnce`, as `LastTwoStanding.cs` does.
7. HUD: return its numbers from `HudData()` and draw them in `DrawHud(data)` (so the online client sees it too). A hint that names a key goes through `Controls.Say("[Space]", "[A]")` (the key, the gamepad's button), so that it's right for whoever has moved theirs or has a gamepad in their hands.
8. Bot: override `BotThink(player)` (or `BotFps(player)` for first-person) and return the buttons the bot holds this frame
   (`Bot.Dir`, `Bot.Bit`, `Bot.Tap`; scale with `Bot.Skill`/`Bot.BySkill`). Without it the bot stands still.
9. Picture, for the menu and the window between rounds: build a small scene in `Core/MenuArt/Scenes.*.cs`, then add its tagline and movement in `GameArt.cs`. Without it the tile shows a plain red-vs-blue picture. Then run `python3 Art/Den/tv.py covers`, which makes the pixel version for the TV's menu and the window between rounds; until then they show the smooth one.
10. Genre and complexity, for the menu: add a line to `Core/Den/Sim/GameFacts.cs`, which says how the points are counted. A test fails without it.
11. Music: if it has any, add a line to `List` in `Core/Den/Soundtracks.cs`, so that a first win gets it for the boombox.

Online works automatically: the host mirrors every primitive mesh (lit, or unlit via `Make.Glow`), sprite
(`Make.Square/Circle/Triangle`), sculpted model (`Model` or `ArtModel`), voxel world (`VoxelView`), camera, and directional/point/spot light under the scenario, plus fog/ambient and
sounds played through `Sfx.Play`. New models: add a `Shape` in `Core/Model.cs` and build it with `ModelBuilder`. For anything else custom, extend
`Core/Net/Mirror.cs` to recognise it.

Whenever what is sent changes (a new number in `HudData()`, another order), or the rules of Square Up, which both machines play out, add one to `Format` in `Core/Net/NetSession.cs`: that's how two versions of the game know not to play each other. A new game needs nothing, the list of games counts by itself.

Some games draw themselves on both machines instead, from the numbers in `HudData()`, which the joiner gets in `Mirrored(data)`. `ApexRush.cs`, `Heist.cs`, `TheCurse.cs`, `CastleSiege.cs`, `CrashTest.cs`, `RainbowsEnd.cs`, `Tightrope.cs`, `DeadAir.cs`, `Blockfall.cs`, `Taken.cs`, `SmallTown.cs`, `Moonshadow.cs`, `FleshWound.cs`, `Redline.cs`, `Stopgap.cs`, `FloorWar.cs`, `TheFloorIsLava.cs`, `Getaway.cs`, `ClaimJumpers.cs`, `ExpressLane.cs`, `ProbableCause.cs`, `LooseEnds.cs`, `Ricochet.cs`, `SmallGods.cs`, `EyeSpy.cs`, `SayCheese.cs`, `SoldSeparately.cs`, `Pushover.cs`, `Again.cs`, `PostHaste.cs`, `PopEm.cs`, `MixedSignals.cs`, `BigAir.cs`, `DrawTheLine.cs`, `SpareParts.cs`, `RabbitHole.cs`, `RobbersAndRobbers.cs`, `LaserTag.cs`, `RunItBack.cs`, `MoonRace.cs`, `SplashPage.cs`, `LooseBall.cs`, `HangTime.cs`, `QuietPlease.cs`, `YouWatchIt.cs`, `GuestOfHorror.cs`, `SmallWheels.cs`, `LastTwoStanding.cs`, `HardShoulder.cs`, `FloorModel.cs`, `DressCode.cs`, `DoubleTime.cs`, `HalfLight.cs`, `NoPicnic.cs`, `SplitTheParty.cs`, `Handoff.cs` and `SumoRing.cs`
send where everything is, and override `BuiltByJoiner` so the joiner runs `BuildWorld()` too and the Mirror stays out of it. `SquareUp.cs` sends only the buttons. `SaberDuel.cs` and `WizardDuel.cs` send the state of the fight, and the joiner plays on from it until the next one.
`AirHockey.cs` sends the whole game, which the joiner runs ahead; its own moves go back through `JoinerData()` / `JoinerSent(data)`, as they do in `Tightrope.cs`, `CubeRage.cs`, `DropQuiz.cs`, `Moonshadow.cs` and `FleshWound.cs`. See `AirHockey/Sim/Online.cs`. `Updraft.cs` sends the whole game too, and the joiner plays on from it. `ThinIce.cs` does the same, and judges every push by the moment the joiner made it: `ThinIce/Sim/Online.cs`. In `Redline.cs` each machine drives its own car and tells the other how it went: `Redline/Sim/Online.cs`. `ApexRush.cs`, `Getaway.cs`, `ExpressLane.cs`, `SoldSeparately.cs`, `Ricochet.cs`, `AceHigh.cs`, `BuzzOff.cs`, `ClaimJumpers.cs`, `LooseEnds.cs`, `MixedSignals.cs`, `SmallGods.cs`, `Ripcord.cs`, `Again.cs`, `SpareParts.cs`, `RabbitHole.cs`, `RobbersAndRobbers.cs`, `LaserTag.cs`, `RunItBack.cs`, `GoldenParachute.cs`, `Skysunder.cs`, `WishYouWereHere.cs`, `MoonRace.cs`, `LooseBall.cs`, `SplashPage.cs`, `TinBull.cs`, `ShortCircuit.cs`, `HangTime.cs`, `QuietPlease.cs`, `YouWatchIt.cs`, `GuestOfHorror.cs`, `SmallWheels.cs`, `LastTwoStanding.cs`, `HardShoulder.cs`, `DoubleTime.cs`, `FloorModel.cs`, `DressCode.cs`, `HalfLight.cs` and `BigCrunch.cs` send the whole game; the joiner's runs so far ahead that what they press reaches the host in time for the very step they pressed it in. What they share, and what another game would need for it, is in `Core/Net/Sim/Foresight.cs` and `Follow.cs`; the rest is in each one's `Sim/Online.cs`. A new game does best to start from `Ricochet.cs`. `PopEm.cs`, `KickTheCan.cs` and `DrawTheLine.cs` send the whole game with what has just happened, and the joiner plays up to five frames ahead of it. `PostHaste.cs` does too, but the joiner's own master is ahead by exactly what the host hasn't heard of yet: `PostHaste/Sim/Hands.cs`. In `BigAir.cs` the whole game is. `Pushover.cs` has too many coins for that: it sends a third of them each time, those that move first, and the joiner sees it all a moment later (`Pushover/Sim/Scene.cs`). `SplitTheParty.cs` sends what has happened, one thing after the other, until the joiner has it; both machines then show it at their own pace: `SplitTheParty/Sim/Online.cs`.
**Spectators** get what Player 2's machine gets, and run the same code: `NetSession.Watching` is true there, and they send nothing. So a joiner that plays ahead or shows its own choices at once mustn't do that while watching (see `AirHockey/Sim/Online.cs`, `Moonshadow.cs`), and `Make.PlayerName(p)` gives the right names.

In Castle Siege the joiner's machine also works out what a click means, and sends the host orders like "build this" (`NetSession.Send`, `NetSession.RemoteOrders`). Those of Floor War, Split the Party and No Picnic go the same way.

Markers only one player should see go on `Make.PrivateLayer(playerIndex)`.

## Tests
Most games keep their rules in a `Sim/` folder that works without a scene, with tests next to it in `Tests/`.
- **In Unity:** Window → General → Test Runner → EditMode → Run All.
- **Without Unity**, in about half a minute: `dotnet test Tools/Tests` ([.NET 8 SDK](https://dotnet.microsoft.com/download)). `Unity.cs` there stands in for the few things the rules use from Unity. This also tests the online connection, Saber Duel and the grapple in Sumo Ring.
- **On GitHub** they run by themselves whenever a script changes (`.github/workflows/tests.yml`). They don't compile the rest of the game: only Unity does.

## Structure
- `Core/GameManager.cs` — round loop, scoring, scenario rotation, HUD
- `Core/GameManager.Den.cs` — the living room: who's in it, joining and leaving, and what's unlocked. `GameManager.Lobby.cs` keeps it the same for everybody online: who's where, who plays whom, who watches. `GameManager.DenHud.cs` draws its prompts, wardrobe and phone, `GameManager.DenTv.cs` the match setup on the TV (`GameManager.DenFind.cs` its search, sort and filters, `Den/Sim/GameFacts.cs` every game's genre and complexity, `GameManager.DenReady.cs` who is ready) and what's on before that (`Core/Highlights.cs` films it, and `GameManager.Tour.cs` goes through all the games for that), `GameManager.DenShop.cs` the catalogue, the mail, the parcels and what a match pays, `GameManager.DenTable.cs` is how you pick a game in the nook and play it, `GameManager.DenCards.cs` the buttons and words for the card games, `GameManager.DenTower.cs` those for the Wobbly Tower, `GameManager.DenArcade.cs` the same for the arcade cabinet, `GameManager.DenAttic.cs` the hatch and the trophies, `GameManager.DenKitchen.cs` the fridge, and what a snack does on screen in a match, `GameManager.DenPolaroid.cs` the instant camera, the album and the pictures on the fridge, `GameManager.DenTapes.cs` the album with the boombox's tapes, `GameManager.DenDev.cs` the dev mode that rearranges the lobby
- `Core/GameManager.Intro.cs` — what a game may show before its countdown, and skipping it (Apex Rush, Spray Rush and Zombie Survival are some that do)
- `Core/GameManager.FaceOff.cs` — the VS screen that opens a match. `Core/Den/Sim/FaceOff.cs` has its timing and camera (move the numbers at the top to make it longer or shorter), `Stance.FaceOff.cs` the poses, `Core/Den/DenStage.cs` + `Resources/Den/DenStage.shader` the stage, `Core/Den/FaceOffHud.cs` the names and the VS. The entrances to pick from: `Entrances.cs` (when, where, the camera and the light), `Stance.Entrance.cs` (the poses) and `Resources/Den/DenActs.cginc` (what's around them)
- `Core/GameManager.DenDim.cs` — the lamps: on and off, and the bar that dims them. Their settings are in `Core/Den/Sim/Dimmer.cs`, those of the bedroom's own in `BedLamps.cs`
- `Core/Den/Sim/` — the room without Unity: floor plan and walking (`Floor.cs`, `Guest.cs`), where you look in first person (`Gaze.cs`), what has been moved in the lobby (`Decor.cs`: the props, the saved layout, and where a dragged one ends up; `Floor.Arrange` takes seats and paths along), the emotes (`Emotes.cs`, their poses and crouching in `Stance.Emote.cs`, keys and wheel in `Core/GameManager.DenEmote.cs`), what keeps arms from snapping (`Aim.Swing` in `Stance.cs` takes them from one pose to another, `Stance.Steady.cs` holds back elbows and wrists that would flip), where the whole room and the ones next to it are seen from, so that nothing shows where a wall is missing and up is the same way in all of them (`Lookout.cs`), who's here, the front door and the controllers (`Party.cs`), the games in the nook (`GameTable.cs`: the table and its bot, `TableGame.cs`: what every game has to be able to do and how a bot looks ahead, `Four.cs`, `Flip.cs`: Reversi, `Pieces.cs`: what chess and checkers share, `Chess.cs`, `Draughts.cs`: checkers, `Fast.cs`: either of them without turns, with its rules in `BoardRules.cs` and its bot in `BoardBot.cs`, `Pairs.cs`, `Cards.cs`: what every card game shares, `Blackjack.cs`, `Poker.cs`, `War.cs`, `Fish.cs`, `Eights.cs`, the Wobbly Tower in `Tower.cs`: the rules, `Tower.Sway.cs`: how it wobbles when somebody pulls, `Tower.Shape.cs`: where every block is then, and `Tumble.cs`: how they fall, `TableHand.cs`: the hand with the piece in it), the arcade (`VectorSector.cs`: the game, `VectorPicture.cs`: what it looks like, in triangles), the kitchen (`Kitchen.cs`: the menu, how long a meal takes, and what a snack does to the score), the attic (`Ladder.cs`: the stairs, `Trophies.cs`: which there are and where they stand, climbing in `Stance.Climb.cs`), the instant camera (`Snap.cs`: where it looks, what's in the picture, and what film does to the colours; `Album.cs`: the pictures, and which hang on the fridge), poses (`Stance.cs`, eating in `Stance.Eat.cs`, with the camera in `Stance.Snap.cs`), everything to wear and how it's won or what it costs (`Locker.cs`), how much room each mask takes up (`Mask.cs`) and how hands keep out of it (`Stance.Mask.cs`), what's on which page of the catalogue, the savings and the mail (`Shop.cs`), who picked which games (`Ballot.cs`, in sets of up to 128: `GameSet.cs`), and which of them the list shows, in what order (`GameList.cs`). Tested in `Core/Den/Tests/`
- `Core/Den/` + `Resources/Den/` — the room on screen: `DenRoom.cs`, `DenKid.cs` (characters and cords), `DenSkin.cs` (what makes them bend; `Den/Sim/Rig.cs` says where), `DenGames.cs` (the nook's shelf and what's on its table), `DenFour.cs`, `DenBoards.cs`, `DenPieces.cs` (chess and checkers), `DenCards.cs` and `DenTower.cs` (the pieces of each game), `DenArcade.cs` (what's on the arcade's glass, its bulbs and its stick), `DenYard.cs` (the yard, the treehouse's roof and walls, and the sliding door; `Den/Sim/Treehouse.cs` says where the treehouse is, how you get up there and where it's seen from), `DenAttic.cs` (the attic over it, the hatch and the trophies), `DenGarage.cs` (the garage, the table that flips over in it, and what's on that: `Den/Sim/Axle.cs` turns it, and lists the games it holds; pool's rules are `Den/Sim/Pool.cs`, who plays and what goes over the line `PoolTable.cs`, the keys and what's written over it `GameManager.DenPool.cs`; the same for air hockey: `TableHockey.cs`, `HockeyTable.cs` and `GameManager.DenFlip.cs`, and for foosball: `TableFoosball.cs`, `FoosballTable.cs` and `GameManager.DenFoosball.cs`), `DenKitchen.cs` (the doors and the food), `DenTreats.cs` (what's in the air round somebody who has had a snack), `DenPolaroid.cs` (the camera, its ledge, and the pictures on the fridge), `DenShop.cs` (the catalogue, the shoebox, the envelope and the parcels), `DenWormhole.cs` (the wormhole in the front door and its light; `Den/Sim/Wormhole.cs` says what happens when), `DenDecor.cs` (the lobby's props, wherever they've been put), `DenOutline.cs` (the golden line round what you can use; which models it goes round is in `DenRoom.Outline`), `DenLook.cs` (materials), `DenTune.cs` (the boombox), `Soundtracks.cs` (its tapes: which game's music is on each; how the album turns and who has what is `Den/Sim/TapeBook.cs`), `Profile.cs` (what each player owns and wears), `Keeper.cs` (the copy of it that survives updates; `Den/Sim/Keepsake.cs` is what's in the file)
- `Art/Den/` — its models, pictures and baked light, made in Blender by script. [How to change them](Art/Den/README.md)
- `Art/*/source/` — shapes, pages and fonts from a game's first mockup that the scripts next to it still build from. Not to be deleted
- `Core/GameManager.Menu.cs` — settings, and the backdrop between rounds
- `Core/GameManager.Bouts.cs` — what happens between the rounds of a game that is best of three, and the dots by the clock. `Core/Bouts.cs` keeps count. How long the pause between two rounds is: `IntervalSeconds`
- `Core/GameManager.Pause.cs` — pausing (against the bot or online) and the pause menu, which explains the game again
- `Core/GameManager.Keys.cs` — KEYS in the pause menu: moving the keys of one game, for one player. What may go where, and how it's saved, is in `Core/Den/Sim/Keymap.cs`; `Core/Den/Profile.cs` keeps it with the rest of the player
- `Core/GameArt.cs` — the menu's animated picture and tagline for each game
- `Core/MenuArt/` — what those pictures are made of: `Scenes.*.cs` builds a clay scene per game, `Clay.cs` and `Scene.cs` are the shapes, `Render.cs` draws them on the processor,
  and `Gallery.cs` has that done in the background when the game starts (blurry for a moment, then sharp)
- `Core/Scenario.cs` — base class for all scenarios
- `Core/Controls.cs` — 2-player input (new Input System or legacy)
- `Core/Net/NetSession.cs` — host/join over TCP (four at most, the host in the middle), remote input, snapshot send/receive, watching
- `Core/Net/Mirror.cs` — replicates the scenario's visuals to the joiner
- `Core/Net/Sim/` — for games whose joiner plays ahead of the host: `Foresight.cs` (both sides of it), `Follow.cs` (what most games need besides: what a player presses in one number, the latest things that happened, and getting back into place without a jump), `Tape.cs` (a whole game in an array of numbers, and dice that fall the same on both machines). Tested in `Core/Net/Tests/`, where `Line.cs` is a slow connection to try such a game on, and `OnlineTests.cs` has what has to be true of every one of them
- `Core/Net/Link.cs` — framed TCP connection with background threads
- `Core/Net/Nearby.cs` — finds open rooms on the local network (UDP broadcast)
- `Core/PostFx.cs` + `Resources/ArenaPost.shader` — bloom, colour grade, vignette, film grain, colour fringes and light shafts on every camera, plus soft shade in corners where a scenario asks for it
- `Core/Looks.cs` — materials beyond plain lit and glowing (soft light, smoke, mist, beams, stone, hide), each with its shader in `Resources/`; the Mirror sends which one a thing has
- `Core/Sculpt.cs` — builds meshes from tubes, spikes, blobs and plates, for shapes the primitives can't do
- `Core/Fx.cs` — pooled particles, explosions, tracers, shockwaves, camera shake, hit-stop (built from primitives, so they replicate online)
- `Core/Sfx.cs` — procedurally synthesized sound effects (no audio files)
- `Core/ModelBuilder.cs` + `Core/Model.cs` — detailed models built from code (one shared mesh per shape, sent online as just its number)
- `Resources/Grit.shader`, `Haze.shader`, `CitySky.shader` — their weathered surfaces, soft smoke/light/fire, and Zombie Survival's sky
- `Core/Art/` + `Resources/Arena*.shader` — the look of both duels: `Sculptor.cs` builds meshes, `Skins.cs` paints their materials, `ArtModel.cs` shows one (sent online as a number),
  `Backdrop.cs` sets sun, sky and haze, and `SniperArt.cs`, `ArcheryArt.cs`, `FigureArt*.cs` (people, dressed on the body shapes of `Form.cs`) and `EffectArt.cs` hold the models. They're only looks: colliders are in the scenarios (`Make.Solid`), so keep the two in step
- `Core/Voxels.cs` — block grid (raycast, collision, who painted what), its mesh, and the small 3D textures that tell Spray Rush's shaders what is painted
- `Core/Pixel.cs` — the look of a 16-bit cartridge, which every menu, window and score has: its colours, windows, buttons and titles. What a game draws during a round is up to that game
- `Core/UI.cs` — rounded panels, outlined text, slanted slabs and bars for the games' HUDs, plus keyboard/gamepad focus
- Every game has all its files in one folder of `Scenarios/`, named after its title, and its folders in `Resources/`, `Editor/` and `Art/` have the same name. Only its namespace and its shaders' names are often shorter. What several of them share is in `Core/`, `Scenarios/Duel/` and `Scenarios/SquareUp/`.
- `Scenarios/CrownClimb/` — Crown Climb: `CrownClimb.cs` is the game, `CrownHazards.cs` its spikes, maces and lava
- `Scenarios/ZombieSurvival/` — Zombie Survival's street, zombies, survivors and effects (rules and players are in `ZombieSurvival.cs`)
  The intro, in `Film/`: `ZombieFilm.cs` is shot by shot who does what and where the camera is, `ZombieFilmSound.cs` what it sounds like, `FilmStreet.cs` the street outside, `FilmSurvivor.cs` and `FilmDead.cs` how the players and the zombies move, `FilmTitle.cs` the letters, `FilmPainter.cs` how it's drawn, `ZombieFilmView.cs` how it gets on screen; its shaders are `Resources/ZombieSurvival/Film*.shader`.
- `Scenarios/SprayRush/` — Spray Rush: `SprayMap.cs` (what a map is, and the random rooftops), `SpraySites.cs` (the other four maps), `SprayMover.cs` (their trains, containers and gondolas), `SprayRunner.cs` (parkour movement), `SprayNet.cs` (the net below that throws you back up), `SprayPlayer.cs` (view, spray can, what the rival looks like), `SprayNav.cs` + `SprayBot.cs` (bot), `SprayBombs.cs` (paint bombs: where they lie, how they fly and what they paint) + `SprayBombView.cs` (what they look like),
  `SprayGlow.cs` (the light that paint throws), `SprayNight.cs` (each map's colours, sky and distance) + `Resources/SprayRush/` (their shaders; `Town.shader` draws the blocks and the paint, `Net.shader` the net). `Mockups/SprayRush/` has the pictures it was made after
  The intro, in `Film/`: `SprayFilm.cs` is shot by shot who does what and where the camera is, `SprayFilmSound.cs` what it sounds like, `FilmLetters.cs` how the words are written, `FilmStage.cs` its town, paint and mist, `FilmBody.cs` and `FilmShapes.cs` the players and cans, `SprayFilmView.cs` how it gets on screen; its shaders are `Resources/SprayRush/Film*.shader`
- `Scenarios/SniperShowdown/` — Sniper Showdown: `SniperShowdown.cs` is the game, `SniperTower.cs` the tower, its lift and its glass
- `Scenarios/ArcheryDuel/` — Archery Duel: `ArcheryDuel.cs` is the game, `ArcheryArena.cs` and `ArcheryFort.cs` what they fight in
- `Scenarios/Duel/` — shared by Sniper Showdown and Archery Duel: `WalkGraph.cs` (where bots can walk), `WalkingDecoy.cs` (the wandering decoys), `Figure.cs` (the jointed people)
- `Scenarios/ApexRush/` — Apex Rush. `Sim/` is the race itself (no scene objects, 120 steps a second): `Car.cs` (tyres, contact), `Drift.cs`, `Race.cs`
  (rules, collisions), `Items.cs` and `Wormholes.cs` (power-ups), `Driver.cs` (AI), `Layout.cs` (the five tracks), `Track.cs` and `Fork.cs` (side lanes), `Online.cs` (the race on the joiner's machine). `RaceView.cs` draws a `RaceState`,
  which comes from the simulation or, for spectators, from the network. `Procedural/` generates models, textures, sounds and music, and `Procedural/Worlds/` what stands around each track; the light is in
  `Resources/Apex*.shader`. `SoundBank.cs` makes the sounds in the background, `RaceAudio.cs` mixes them. Tested in `Tests/`.
  The intro: `Sim/Intro.cs` has its times and where every car is, `IntroView.cs` its cameras and portals, `Resources/ApexEmerge.cginc` what a road or a house looks like that is only partly there, `Procedural/IntroMap.cs` when it is whose turn, `Procedural/IntroSound.cs` the noise of it.
- `Tools/ApexPress/` — draws any moment of a race on any track without Unity, with the game's own models and shaders: `node press.js 1 1280 720 0 5 20` is Breakwater after 5 and 20 seconds. The top of `press.js` says what it needs
- `Tools/SprayPress/` — Spray Rush without Unity: `dotnet run -c Release -- check` rides everything that moves, throws paint bombs, lets people run about and bots play on all five maps, and `node press.js Yard 1280 720 30 12.5,11.6,3,2,-4` makes a picture with the game's own shaders after two bots have painted for 30 seconds
- `Tools/SprayIntro/` — its intro as a film with sound, without Unity, from the game's own code: `./film.sh intro.mp4`. `Mockups/SprayRushIntro/` has its shots
- `Tools/ZombieIntro/` — its intro as a film with sound, without Unity, from the game's own code and shaders: `./film.sh intro.mp4`. `Mockups/ZombieSurvivalIntro/` has its shots
- `Tools/ApexIntro/` — its intro as a film with sound, without Unity, from the game's own code: `./film.sh 0 intro.mp4`. The first number is the track
- `Mockups/Trailer/` — a three-minute trailer sorted by kind of game, made without Unity, and the script that cuts it
- `Mockups/ApexRush/` — the pictures the four newer tracks were picked from, and moments of the intro
- `Scenarios/SquareUp/` — Square Up, brought over from the [Fighting-Game](https://github.com/AleonSC/Fighting-Game) repository: `Moves.cs` (every pose and move), `Sim.cs` (rules, no Unity code), `Cpu.cs` (bot), `View.cs`, `Motion.cs` and `Shapes.cs` (drawing), `Stage.cs` (camera, health bars)
- `Scenarios/SaberDuel/` — Saber Duel: `SaberMoves.cs` (every attack in numbers), `SaberSim.cs` (rules, no scene objects), `SaberBot.cs`, `SaberPose.cs` (how each move looks), `Duelist.cs` (feet, arms, blade),
  `SaberRig.cs` (moves the Blender models), `SaberCloth.cs` (robes), `SaberLight.cs` + `Resources/SaberLit.*` (the blades light everything; bodies cast shadows), `SaberGlow.cs` (blades, streaks, sparks), `SaberView.cs` (camera, effects, hum),
  `SaberGore.cs` + `Resources/SaberGore|SaberPool|SaberStain|SaberDrops.shader` (hard mode: severed limbs, stumps, blood; `Amount` sets how much). Its rules are the constants from `FirstLimb` on in `SaberSim.cs`
- `Art/Blender/` — the models of Saber Duel, outside `Assets` so Unity leaves the `.blend` files alone. To change one by hand, edit `saber_dark.blend`, `saber_light.blend` or `saber_ring.blend`, then run
  `blender -b Art/Blender/saber_dark.blend -P Art/Blender/export.py`, which writes the FBX in `Assets/Resources/SaberDuel/`. Keep the bone names. `build.py` makes all three from scratch and overwrites the `.blend` files.
- `Scenarios/WizardDuel/` — Wizard Duel: `Spells.cs` (cooldowns, damage and every other number, and the hall's walls), `WizardSim.cs` (rules, no scene objects, 60 steps a second), `WizardBot.cs`, `CasterPose.cs` and `Caster.cs` (how a wizard moves),
  `SpellLight.cs` + `Resources/WizardLit.*` (spells light up the hall), `SpellGlow.cs` + `Resources/WizardGlow.shader` (bolts, fire, sparks, magic circles), `Resources/WizardMagic.shader` (barrier, ice, vortex), `Resources/WizardSign.cginc` (the signs and a circle for each spell), `WizardView.cs` (cameras, effects, sound), `WizardHud.cs` (spell bar). Robes and bones come from `Scenarios/SaberDuel/`
- `Art/WizardDuel/` — its models, made in Blender: `ember.blend`, `frost.blend` (the wizards), `props.blend` (barrier, ice, spell pictures), `hall.blend`. To change one by hand, edit it, then run
  `blender -b Art/WizardDuel/ember.blend -P Art/WizardDuel/export.py`, which writes the FBX in `Assets/Resources/WizardDuel/`. `build.py` makes them from scratch, and says at the top how to bake the hall's light again. `hud.py` paints the gold frames, stones and crosshair.
- `Tools/WizardFrames/` — pictures of Wizard Duel without Unity: runs the game's own C# and shaders and draws them in a browser. `python3 models.py` once, then `sh go.sh 1280 720 fire_charge ward:22-86/16` (a scene, or a film of one). They land in `Art/WizardDuel/work/`; the scenes are in `Frames.cs`
- `Tools/SunderFrames/` — the same for Skysunder: `sh go.sh 1600 900 beam erupt:0-22/7`, into `Art/Skysunder/work/`. `WHO=1` looks through Tarn's eyes, `STAGE=0` to `5` picks the stage, `PART=half` gives them half of the screen
- `Scenarios/UntilSunrise/` — Until Sunrise. `UntilSunrise.cs` is the night hunt, with `Graveyard.cs` (map, sunrise, bot navigation), `NightActors.cs` (survivor, monster), `NightTrap.cs`, `NightModels.cs` (every sculpted model; sent online as a number), `NightBodies.cs` (the ones that are alive: monster, survivor, hands), `NightFlesh.cs` (limbs, balls and boxes that melt into one skin) and `NightScenery.cs` (everything you see of the graveyard; grown from a seed, so only the seed is sent)
  `NightFilm.cs` + `Resources/NightFilm.*` turn the picture into an old film and print the words on it, and `NightHud.cs` says what they are: leader, title card, hearts, traps, the sign over a trap you can pick up, "The End". Old film hardly sees red, so everything there is in greys and every light is white
  The film before a round: `UntilSunriseFilm.cs` is the cutscene itself (when each shot begins, the camera, what the two do), `UntilSunriseFilmView.cs` puts it on screen with doubles of the two, on each machine for itself, and `UntilSunriseFilmSound.cs` makes its sound
- `Tools/NightFrames/` — plays Until Sunrise up to a few moments and draws them, with its own code and shaders, for a look at it without Unity (`--models`: the monster and the survivor in plain light). `Mockups/UntilSunrise/` is where the look comes from
- `Tools/NightIntro/` — the film before a round as a video with sound, without Unity, from the game's own code: `./film.sh intro.mp4`. `Mockups/UntilSunriseIntro/` has its shots
- `Scenarios/Heist/` — Heist. `Sim/` is the game itself (no scene objects, 60 steps a second): `Museum.cs` (floor plan, walls, finding the way), `HeistSim.cs` (rules), `Rules.cs` (every number to tune), `Brains.cs` (both bots).
  `HeistState.cs` is one moment of it, from the simulation or the network; `HeistView.cs`, `HeistPeople.cs`, `HeistHud.cs` (what's on the alarm panel and the signs), `HeistPanel.cs` (its steel, windows, digits, buttons), `HeistSounds.cs` and `HeistAudio.cs` turn that into picture and sound. Tested in `Tests/`.
- `Tools/HeistFrames/` — draws its HUD at every kind of moment, with the game's own code and without Unity: `python3 Tools/HeistFrames/frames.py`. `Mockups/HeistHud/` is where the look comes from
- `Scenarios/CastleSiege/` — Castle Siege. `Sim/` is the game itself (no scene objects, 60 steps a second): `Truss.cs` (what holds and what breaks), `Castle.cs`, `Battle*.cs` (rules, shots, troops), `Plot.cs` (what may be built, and whether it will hold), `Field.cs` (the four battlefields), `Rules.cs` (every number to tune), `Commander.cs` (bot).
  `SiegeState.cs` is one moment of it, from the simulation or the network; `SiegeView.cs`, `SiegeCamera.cs`, `SiegeEngines.cs`, `SiegeFx.cs`, `SiegeGhosts.cs` and `SiegeHud.cs` draw it, and `SiegeHand.cs` turns a cursor into orders. The models are in `Core/Art/SiegeArt*.cs`, the kings' portraits in `Resources/CastleSiege/`. Tested in `Tests/`.
- `Tools/SiegeFrames/` — draws its HUD at a few moments of a battle, with the game's own code and without Unity: `python3 Tools/SiegeFrames/frames.py`. `dotnet run --project Tools/SiegeFrames -- test` goes through what its keys and tabs do. The layouts it was picked from are in `Mockups/CastleSiege/`.
- `Art/Heist/` + `Resources/Heist/` — Heist's models, textures and baked light, made in Blender by script. [How to change them](Art/Heist/README.md)
- `Scenarios/TheCurse/` — The Curse. `Sim/` is the game itself (no scene objects, 60 steps a second): `House.cs` (floor plan, furniture, finding the way), `CurseSim.cs` (rules), `Rules.cs` (every number to tune), `Brain.cs` (bot).
  `CurseState.cs` is one moment of it, from the simulation or the network; `CurseView.cs`, `CurseHud.cs` and `CurseAudio.cs` turn that into picture and sound. Everything is made from code when the game starts: `Rooms.cs` builds the house, `Figure.cs`, `Visitor.cs` and `Rig.cs`
  what walks, the players and their hands, `Shade.cs` the baked shadows, `CurseSounds.cs` the sounds. `Mood.cs` + `Resources/CurseLit.*` are the light, and `CurseTape.cs` + `Resources/CurseTape.*` turn it into an old home video. Tested in `Tests/`.
- `Tools/CurseFrames/` — draws The Curse at a few moments, with its own code and shaders, for a look at it without Unity. `Mockups/Curse/` is where the look comes from
- `Scenarios/CrashTest/` — Crash Test. `Sim/` is the fight itself (no scene objects, 60 steps a second): `CrashSim.cs` (rules), `Fighter.cs` (every bone of a fighter; the knife is tested against those, and the picture is made from them), `Rules.cs` (every number to tune), `Lab.cs` (floor, dummies and the sled, which only depends on the time), `Brain.cs` (bot).
  `CrashState.cs` is one moment of it, from the simulation or the network; `CrashView.cs`, `CrashPeople.cs`, `CrashLook.cs`, `CrashHud.cs`, `CrashSounds.cs` and `CrashAudio.cs` turn that into picture and sound. Tested in `Tests/`.
- `Art/CrashTest/` + `Resources/CrashTest/` — its lab, fighters and dummies, made in Blender by script. [How to change them](Art/CrashTest/README.md)
- `Scenarios/Tightrope/` — Tightrope. `Sim/` is the game itself (no scene objects, 60 steps a second): `WireSim.cs` (walking, balance, swings, blocks, clashes, wind), `Walker.cs`, `Rules.cs` (every number to tune), `Brain.cs` (bot).
  `WireState.cs` is one moment of it, from the simulation or the network; `WireView.cs`, `WirePose.cs` (where every bone goes), `WirePerson.cs`, `WireRibbon.cs`, `WireTrail.cs`, `WireRope.cs`, `WireEye.cs` (camera), `WireLook.cs` (models, materials), `WireHud.cs`, `WireSounds.cs` and `WireAudio.cs` turn that into picture and sound. Tested in `Tests/`.
- `Art/Tightrope/` + `Resources/Tightrope/` — its gorge, rope, walkers and sticks, made in Blender by script, and their shaders. [How to change them](Art/Tightrope/README.md)
- `Scenarios/AirHockey/` — Air Hockey. `Sim/` is the game itself (no scene objects, 120 steps a second): `Rink.cs` (puck, mallets, power-ups, twists), `Rules.cs` (every number to tune), `Brain.cs` (bot), `Online.cs` (host, and the joiner that runs ahead), `Tape.cs` (the game as numbers).
  `AirHockey.cs` ties it to the match; `HockeyView.cs`, `HockeyFx.cs`, `HockeyBoard.cs`, `HockeyHud.cs`, `HockeySounds.cs` and `HockeyAudio.cs` turn it into picture and sound. Tested in `Tests/`.
- `Art/AirHockey/` + `Resources/AirHockey/` — its arcade, table and pieces, made in Blender by script. [How to change them](Art/AirHockey/README.md)
- `Scenarios/Skysunder/` — Skysunder. `Sim/` is the fight itself (no scene objects, 60 steps a second): `Duel.cs` (moving, the chase), `Duel.Blows.cs` (fists, bolts, beams, forms, finales), `Fighter.cs`, `Stages.cs` (the six stages: where every stone is, their colours and special rules), `Carve.cs` (cuts the stones, for the eye and to run into), `Rules.cs` (every number to tune), `Brain.cs` (bot), `Online.cs` (the joiner's fight, ahead of the host's).
  `Skysunder.cs` ties it to the match; `SunderView.cs` (events, sounds), `SunderView.Storm.cs` (what energy looks like: the aura that grows with the ki bar, blows, beams, finales), `SunderStorm.cs` (the ink and light it is drawn with), `SunderStage.cs` (the stones, and how they break), `SunderGlow.cs` (smoke, dust, ribbons), `SunderFighter.cs` and `SunderPose.cs` (the figures and how each move looks), `SunderSpring.cs` (what makes figures and cameras move smoothly), `SunderLook.cs` (paints of every form, light), `SunderCamera.cs`, `SunderHud.cs` and `SunderMusic.cs` turn it into picture and sound. Tested in `Tests/`.
- `Art/Skysunder/` + `Resources/Skysunder/` — its fighters, made in Blender by script, and all its shaders. [How to change them](Art/Skysunder/README.md)
- `Scenarios/Masquerade/` — Masquerade. `Sim/` is the game itself (no scene objects, 60 steps a second): `BallSim.cs` (rules), `Mingler.cs` (how a guest moves; this is the disguise), `Ballroom.cs` (floor and errands), `Rules.cs` (every number to tune), `Brain.cs` (bot; it only goes by what can be seen and heard).
  `BallState.cs` is one moment of it, from the simulation or the network, and leaves out who the players are; `BallView.cs` (camera, marks, effects), `BallGuest.cs` (how a guest moves), `BallLook.cs` (models, materials) and `BallHud.cs` draw it. Tested in `Tests/`.
- `Art/Masquerade/` + `Resources/Masquerade/` — its ballroom, guests and baked light, made in Blender by script, and their shaders. [How to change them](Art/Masquerade/README.md)
- `Scenarios/RainbowsEnd/` — Rainbow's End. `Sim/` is the game itself (no scene objects, 60 steps a second): `RainbowSim.cs` (rules), `Course.cs` (every island and obstacle), `Runner.cs` (running, climbing, sliding), `Sack.cs` (the sack and every coin in it), `Rules.cs` (every number to tune), `Brain.cs` (bot).
  `RainState.cs` is one moment of it, from the simulation or the network; `RainView.cs` (cameras, effects, sounds), `RainLane.cs` (a course and what moves on it), `RainWalker.cs` (a carrier), `RainLook.cs` (models, materials) and `RainHud.cs` draw it. Tested in `Tests/`.
- `Art/RainbowsEnd/` + `Resources/RainbowsEnd/` — its islands, carriers and gold, made in Blender by script, and their shaders. [How to change them](Art/RainbowsEnd/README.md)
- `Scenarios/Broadside/` — Broadside. `Sim/` is the game itself (no scene objects, 60 steps a second): `ShipSim.cs` (rules), `Ship.cs` (a ship and its sailor), `Hull.cs` (its shape, where you can walk), `Sea.cs` (waves, rocks), `Rules.cs` (every number to tune), `Brain.cs` (bot; walks and aims by the same rules).
  `ShipState.cs` is one moment of it, from the simulation or the network. `ShipView.cs` (camera), `ShipBody.cs` (a ship), `ShipCrew.cs` (sailors and hands), `ShipAir.cs` (sea and weather), `ShipFx.cs`, `ShipLook.cs` (models, materials), `ShipHud.cs` (what's written over it), `ShipPens.cs` (its torn flags, letters and keys) and `ShipAudio.cs` turn that into picture and sound. Tested in `Tests/`.
- `Art/Broadside/` + `Resources/Broadside/` — its ships, sailors and rocks, made in Blender by script, and their shaders. [How to change them](Art/Broadside/README.md)
- `Tools/ShipFrames/` — draws its HUD at a few moments, with the game's own code and without Unity: `node Tools/ShipFrames/frames.js`. `Mockups/BroadsideHud/` is where the look comes from
- `Scenarios/ThinIce/` — Thin Ice. `Sim/` is the race itself (no scene objects, 120 steps a second): `Race.cs` (pushing, sprinting, gliding, bumping, breaking through), `Course.cs` (the maps: how each one bends, and where the ice is thin), `Rules.cs` (every number to tune), `Brain.cs` (bot), `Online.cs` (host, and the joiner that runs ahead).
  `ThinIce.cs` ties it to the match; `SkateView.cs` (the map, cameras, holes), `SkateMood.cs` (each map's light, air and snow), `SkaterPose.cs` (every bone of the stride), `SkaterModel.cs`, `SkateScarf.cs`, `SkateFolk.cs` (onlookers), `SkateFx.cs`, `SkateLook.cs` (materials), `SkateHud.cs`, `SkateSounds.cs` and `SkateAudio.cs` turn it into picture and sound. Tested in `Tests/`.
- `Art/ThinIce/` + `Resources/ThinIce/` — its four maps, skaters and baked light, made in Blender by script, and their shaders. What each map has of its own is in a folder of that name. [How to change them, or add a map](Art/ThinIce/README.md)
- `Tools/SkatePress/` — lets two bots race and makes pictures of any moment on any map without Unity: `node press.js fjord 1280 720 0 @300 burst+0.4 --hud`. The top of `press.js` says what it needs
- `Scenarios/AceHigh/` — Ace High. `Sim/` is the dogfight itself (no scene objects, 60 steps a second): `Battle.cs` (guns, rockets, supplies, shoot-downs), `Plane.cs` (flying), `World.cs` (cliffs, clouds, airship), `Rules.cs` (every number to tune), `Brain.cs` (bot), `Online.cs` (the game on the joiner's machine).
  `AceHigh.cs` ties it to the match and `Yoke.cs` turns mouse, keys and sticks into flying; `AcesView.cs` (world, effects), `AcesPlane.cs`, `AcesClouds.cs`, `AcesGlow.cs` (tracers, fire, smoke), `AcesLook.cs` (models, materials, light), `AcesCamera.cs`, `AcesHud.cs`, `AcesAudio.cs` (engines, wind) and `AcesMusic.cs` turn it into picture and sound. Tested in `Tests/`.
- `Art/AceHigh/` + `Resources/AceHigh/` — its planes, islands, clouds and menu picture, made in Blender by script, and their shaders. [How to change them](Art/AceHigh/README.md)
- `Scenarios/DumpsterDive/` — Dumpster Dive. `Sim/` is the game itself (no scene objects, 60 steps a second): `DumpSim.cs` (grabbing, throwing, punching, holding on, the incinerator), `Diver.cs` (a player), `Heap.cs` (over a thousand loose pieces of rubbish), `Junk.cs` (what there is, and how heavy), `Pit.cs` (walls, ground, heaps), `Rules.cs` (every number to tune), `Brain.cs` and `Trails.cs` (bot).
  `DumpState.cs` is one moment of it, from the simulation or the network, and says what has to be sent. `DumpView.cs` (cameras, what happens), `DumpAir.cs` (pit, light, incinerator), `DumpLook.cs` (models, drawing the rubbish), `DumpBody.cs` and `DumpPose.cs` (divers), `DumpFx.cs` (dust, flies, aim line), `DumpHud.cs`, `DumpAudio.cs` and `DumpSounds.cs` turn that into picture and sound. Tested in `Tests/`.
- `Art/DumpsterDive/` + `Resources/DumpsterDive/` — its pit, rubbish, divers and incinerator, made in Blender by script, and their shaders. [How to change them](Art/DumpsterDive/README.md)
- `Scenarios/DeadAir/` — Dead Air. `Sim/` is the game itself (no scene objects, 60 steps a second): `Ship.cs` (deck plan, doors, finding the way), `ShipSim.cs` (rules, air and wind), `Rules.cs` (every number to tune), `Brains.cs` (both bots).
  `DeadAirState.cs` is one moment of it, from the simulation or the network; `CrtPicture.cs` draws the monitor dot by dot; `DeadAirView.cs`, `DeadAirPeople.cs`, `DeadAirHud.cs`, `DeadAirSounds.cs` and `DeadAirAudio.cs` turn that into picture and sound. Tested in `Tests/`.
- `Art/DeadAir/` + `Resources/DeadAir/` — its ship, crew, monitor and baked light, made in Blender by script, and their shaders. [How to change them](Art/DeadAir/README.md)
- `Scenarios/Blockfall/` — Blockfall. `Sim/` is the game itself (no scene objects, 60 steps a second): `FallSim.cs` (what falls, rows, shoving, the gold block), `Pit.cs` (what lies there), `Runner.cs` (running, climbing, being hit), `Rules.cs` (every number to tune, the seven pieces), `Brain.cs` (the bot).
  `FallState.cs` is one moment of it, from the simulation or the network. `FallScene.cs` (what there is to draw), `FallPose.cs` (bodies, hands, eyes), `FallFx.cs` and `FallReact.cs` (dust, sparks), `FallLook.cs` (models, drawing), `FallView.cs` (cameras), `FallHud.cs`, `FallSounds.cs` and `FallAudio.cs` turn that into picture and sound. Tested in `Tests/`.
- `Art/Blockfall/` + `Resources/Blockfall/` — its shaft, blocks and runners, made in Blender by script, and their shaders. [How to change them](Art/Blockfall/README.md)
- `Scenarios/TheMonologue/` — The Monologue. `Sim/` is the game itself (no scene objects, 60 steps a second): `LairSim.cs` (rules), `Plan.cs` (the five floors and their traps), `Speech.cs` (every speech and one-liner), `Rules.cs` (every number to tune), `Brain.cs` (bot, plays either side), `Online.cs` (the joiner's game, ahead of the host's).
  `Monologue.cs` ties it to the match and swaps the roles. `LairState.cs` is one moment of it; `LairView.cs` (effects), `LairEye.cs` (every camera shot), `LairPerson.cs` (the cast), `LairTraps.cs`, `LairLook.cs` (models, materials), `LairHud.cs`, `LairSounds.cs` and `LairAudio.cs` turn it into picture and sound. Tested in `Tests/`.
- `Art/TheMonologue/` + `Resources/TheMonologue/` — its volcano, cast, traps and baked light, made in Blender by script, and their shaders. [How to change them](Art/TheMonologue/README.md)
- `Scenarios/LastTrain/` — Last Train. `Sim/` is the game itself (no scene objects, 60 steps a second): `Board.cs` (which move beats which, who is hit), `TrainSim.cs` (turns, clock, carriages), `Rules.cs` (every number to tune), `Brain.cs` (bot).
  `LastTrain.cs` ties it to the match and `TrainState.cs` is what the joiner is sent (never the host's picks before both are done); `TrainView.cs` (train, effects), `TrainLand.cs` (desert), `TrainLine.cs` (where everyone stands), `TrainPose.cs` (every bone), `TrainPerson.cs`, `TrainCoat.cs`, `TrainEye.cs` (cameras), `TrainLook.cs` and `TrainInk.cs` (materials and their colours), `TrainReel.cs` (prints the picture as a show bill), `TrainBits.cs` (smoke, chips, flashes), `TrainHud.cs` and `TrainBills.cs` (the paper on the screen), `TrainSounds.cs` and `TrainAudio.cs` turn it into picture and sound. Tested in `Tests/`.
  The intro: `TrainIntro.cs` is shot by shot who does what and where the camera is, `TrainIntroSound.cs` what it sounds like, `TrainView.Intro.cs` and `TrainAudio.Intro.cs` how it gets on screen and into your ears, `TrainCut.cs` and `TrainCut.shader` the smear, the wipe, the whip and the title.
- `Art/LastTrain/` + `Resources/LastTrain/` — its train, gunmen and desert, made in Blender by script, the shaders that print them, and its cards, posters and menu picture. `Tools/TrainPress/` plays a match for `press.py` there, which draws it without Unity. [How to change them](Art/LastTrain/README.md)
- `Tools/TrainIntro/` — its intro as a film with sound, without Unity, from the game's own code and shaders: `./film.sh intro.mp4`. `Mockups/LastTrainIntro/` has its shots
- `Scenarios/Ripcord/` — Ripcord. `Sim/` is the game itself (no scene objects, 120 steps a second): `Rules.cs` (every card and number to tune), `Arena.cs` (choosing, pulling, who wins), `Arena.Shout.cs` (shouts, and which beats which), `Arena.Fight.cs` (physics and beasts), `Ground.cs` (both places: the bowl, its bank, open edges), `Shots.cs` (where the camera goes), `Brain.cs` (the bot), `Online.cs` (the joiner).
  `RipView.cs` (camera, what happens), `RipBlade.cs`, `RipBeast.cs`, `RipKid.cs` (the players on their ledges; `Core/Den/Sim/Stance.Blader.cs` has their poses), `RipCut.cs` (whoever is cut in), `RipPuffs.cs` (dust, clouds), `RipGlow.cs` (sparks, light), `RipAir.cs` (sky), `RipLook.cs` (materials and colours), `RipPage.cs` (turns the picture into a drawing), `RipHud.cs`, `RipSounds.cs` and `RipAudio.cs` turn that into picture and sound. Tested in `Tests/`.
- `Art/Ripcord/` + `Resources/Ripcord/` — its blades, launcher, beasts and both places, made in Blender by script, the words that slam across the picture, and its shaders. `Tools/RipPress/` plays a match for `press.py` there, which draws it without Unity. [How to change them](Art/Ripcord/README.md)
- `Scenarios/CubeRage/` — Cube Rage. `Sim/` is the game itself (no scene objects): `Table.cs` (both sides, orders, thumps, how pieces fly), `Puzzle.cs` (which piece goes where, and how it can be turned), `Pointer.cs` (the cursor: what it is on, and what a click does), `Body.cs` (hands, heads and eyes), `Rules.cs` (every number to tune), `Brain.cs` (bot), `Online.cs` (what is sent, and the joiner's own copy).
  `CubeView.cs` (what happens), `CubeDesk.cs` (one player's side, their cube and camera), `CubeLook.cs` (models, materials), `CubeHud.cs` (what is written over it) with `CubeInk.cs` (its stickers, plates and keys), `CubeSounds.cs` and `CubeAudio.cs` turn that into picture and sound. The players are the kids of the living room, in their own clothes: `Core/Den/Sim/Stance.Cube.cs` has their poses. Tested in `Tests/`.
- `Art/CubeRage/` + `Resources/CubeRage/` — its classroom (from the Model-Storage repository), baked daylight, cubes and menu picture, made in Blender by script, and their shaders. [How to change them](Art/CubeRage/README.md)
- `Tools/CubePoses/` — writes the players' poses down for those pictures
- `Tools/CubeFrames/` — Cube Rage's HUD at a few moments, without Unity: `python3 frames.py`
- `Scenarios/GoldenParachute/` — Golden Parachute. `Sim/` is the game itself (no scene objects): `ChuteSim.cs` (falling, lunging, tugging, buckles), `Rules.cs` (every number to tune), `Brain.cs` (bot), `Online.cs` (the game on the joiner's machine).
  `ChuteView.cs` (what happens), `ChuteAir.cs` (sky, clouds, wind), `ChuteProps.cs` (what floats about), `ChuteLook.cs` (models, materials), `ChuteHud.cs`, `ChuteSounds.cs` and `ChuteAudio.cs` turn that into picture and sound. The divers are the kids of the living room: `Core/Den/Sim/Stance.Fall.cs` has their poses. Tested in `Tests/`.
- `Art/GoldenParachute/` + `Resources/GoldenParachute/` — its models, land and menu picture, made in Blender by script, and their shaders. [How to change them](Art/GoldenParachute/README.md)
- `Scenarios/DropQuiz/` — Drop Quiz. `Sim/` is the game itself (no scene objects): `QuizSim.cs` (buzzing, daring, bolts), `Question.cs` (reads the list and picks the next one), `Maker.cs` (sums, series and other questions made on the spot), `Rules.cs` (every number to tune), `Brain.cs` (bot), `Online.cs` (what is sent, and the joiner's own copy).
  `QuizView.cs` (what happens, and the camera), `QuizLook.cs` (models, materials), `QuizHud.cs`, `QuizSounds.cs` and `QuizAudio.cs` turn that into picture and sound. The players are the kids of the living room: `Core/Den/Sim/Stance.Quiz.cs` has their poses. Tested in `Tests/`.
- `Resources/DropQuiz/Questions.txt` — the questions. The top of the file says how to add one; a test reads them all
- `Art/DropQuiz/` + `Resources/DropQuiz/` — its studio with baked light, trapdoors, host and menu picture, made in Blender by script, and their shaders. [How to change them](Art/DropQuiz/README.md)
- `Tools/DropPoses/` — writes the players' poses down for both games' menu pictures
- `Scenarios/Taken/` — Taken. `Sim/` is the game itself (no scene objects, 60 steps a second): `Farm.cs` (houses, roofs, hideouts, fields, finding the way), `TakenSim.cs` (rules), `Rules.cs` (every number to tune), `Brains.cs` (both bots).
  `TakenState.cs` is one moment of it, from the simulation or the network; `TakenView.cs` (cameras, what happens), `TakenNight.cs` (moon, lamps, beam, torch), `TakenFields.cs` (corn, grass), `TakenLook.cs` (models), `TakenFx.cs` (smoke, sparks, bangs), `TakenPage.cs` (prints the picture as a comic: ink lines and dots), `TakenBody.cs`, `TakenPose.cs` and `TakenEye.cs` (alien, farmer, their eyes), `TakenHud.cs`, `TakenAudio.cs` and `TakenSounds.cs` turn that into picture and sound. Tested in `Tests/`.
- `Art/Taken/` + `Resources/Taken/` — its farm, ship, alien, farmer, cows and menu picture, made in Blender by script, and their shaders. [How to change them](Art/Taken/README.md)
- `Tools/TakenPress/` — plays Taken without Unity, for `Art/Taken/press.py`, which draws any moment of it with the game's own shaders.
- `Mockups/Taken/` — four looks for Taken as an 80s sci-fi comic, as pictures. The first, `1-newsstand`, is the one in the game.
- `Mockups/TakenCast/` — three better farmers and three better aliens for Taken, as pictures. The first of each is in the game.
- `Scenarios/SmallTown/` — Small Town. `Sim/` is the game itself (no scene objects, 60 steps a second): `Town.cs` (houses, cracks, cars, where gems can lie, what hides you), `Layout.cs` (writes that out for Blender), `Paths.cs` (finding the way), `TownSim.cs` (rules), `Rules.cs` (every number to tune), `Brains.cs` (both bots).
  `SmallTown.cs` ties it to the match and swaps the roles. `TownState.cs` is one moment of it, from the simulation or the network; `TownView.cs` (town, cameras, what happens), `TownPeople.cs` (the tiny one and the giant), `TownGear.cs` (the laser, its beam, and what's to be seen in the magnifying glass), `TownLook.cs` (models, materials), `TownHud.cs`, `TownSounds.cs` and `TownAudio.cs` turn that into picture and sound. Tested in `Tests/`.
- `Art/SmallTown/` + `Resources/SmallTown/` — its town, things, laser and magnifying glass, room and menu picture, made in Blender by script, and their shaders. [How to change them](Art/SmallTown/README.md)
- `Scenarios/Hush/` — Hush. `Sim/` is the game itself (no scene objects, 60 steps a second): `HushSim.cs` (the platform: pistols, attention, trains), `HushSim.Quiet.cs` (the knife from behind), `HushSim.Train.cs` (the knife fight), `Crowd.cs` (eighty people with somewhere to go, and what they see), `Crowd.Tell.cs` (what they make of shots, and who fetches a guard), `Station.cs` (the floor plan), `Rules.cs` (every number to tune), `Brain.cs` (bot).
  `HushState.cs` is one moment of it, from the simulation or the network, and says what has to be sent. `HushView.cs` (what happens), `HushEye.cs` (cameras), `HushStage.cs` (station, trains, light), `HushPeople.cs`, `HushRiders.cs` (who does what on the train) and `HushPose.cs` (everybody), `HushLook.cs` (models, materials), `HushFx.cs` (smoke, sparks, blood), `HushHud.cs`, `HushAudio.cs` and `HushSounds.cs` turn that into picture and sound. Tested in `Tests/`.
- `Art/Hush/` + `Resources/Hush/` — its station, train, people and baked light, made in Blender by script, partly from the Model-Storage repository, and their shaders. [How to change them](Art/Hush/README.md)
- `Scenarios/Moonshadow/` — Moonshadow. `Sim/` is the game itself (no scene objects, 60 steps a second): `MoonSim.cs` (rounds, being seen and heard), `Ninja.cs`, `Moves.cs` (parkour), `Fight.cs`, `Tools.cs` (abilities and what is thrown), `Village.cs` (what villages are built from) and `VillageStream.cs`, `VillageLake.cs`, `VillageGorge.cs`, `VillageTemple.cs`, `VillageTown.cs` (every house, lantern and prop), `World.cs` (what can be stood on, seen and cut through), `Nav.cs` and `Brain.cs` (bot; it only goes by what it can see and hear), `Rules.cs` (every number to tune).
  `MoonState.cs` is one moment of it, from the simulation or the network. `MoonView.cs` (cameras, effects), `MoonVillage.cs`, `MoonPlace.cs` (each village's models, water and snow), `MoonLight.cs` (lanterns, and the shadows they throw), `MoonNinja.cs`, `MoonPose.cs` and `MoonBody.cs` (how a ninja moves, down to the bones), `MoonLook.cs` (models, materials), `MoonScreen.cs` (216 lines and few colours), `MoonHud.cs`, `Armoury.cs` (the cards before a round), `MoonInk.cs` (what both are drawn with: brush strokes, moons, the blade, plates and keys), `MoonSounds.cs` and `MoonAudio.cs` turn that into picture and sound. Tested in `Tests/`.
- `Art/Moonshadow/` + `Resources/Moonshadow/` — its villages, ninja, weapons, icons and menu picture, made in Blender by script, and their shaders. [How to change them](Art/Moonshadow/README.md)
- `Tools/MoonPoses/` — writes its ninja's moves down, to look at them without Unity
- `Tools/MoonFrames/` — draws its HUD and the cards before a round at a few moments, with the game's own code and without Unity: `python3 Tools/MoonFrames/frames.py`
- `Scenarios/FleshWound/` — Flesh Wound. `Sim/` is the game itself (no scene objects, 600 steps a second): `Match.cs` (bouts, clock), `Duel.cs` (steel against steel, shields and bodies), `Fighter.cs` (limbs, joints, wounds), `Brain.cs` (bot; it plays through the same inputs as a person), `Geo.cs`, `Rules.cs` (every number to tune, and where everything in a body is).
  `FleshState.cs` is one moment of it, from the simulation or the network. `FleshView.cs` (camera, labels), `FleshArt.cs` (the picture, drawn exactly where the rules test), `Pen.cs` (smooth flat shapes in one mesh), `FleshHud.cs` and `FleshSounds.cs` turn that into picture and sound. Tested in `Tests/`.
- `Art/FleshWound/source/` — the same rules in a browser page, to try ideas quickly. `Art/FleshWound/menu.js` has it draw the menu picture.
- `Scenarios/Redline/` — Redline. `Sim/` is the race itself (no scene objects, 120 steps a second): `Tour.cs` (which place and song each run gets), `Chart.cs` (the notes, which the song is made from too), `Car.cs` (what a tap and a shift do), `Meet.cs` (start lights, runs, time slips), `Rules.cs` (every number to tune), `Brain.cs` (bot; it works the same pedal and lever), `Online.cs`.
  `Redline.cs` ties it to the match; `StripView.cs` (strip, start lights, cameras), `StripRacer.cs` (a car), `StripFolk.cs` (onlookers), `StripFx.cs` (smoke, fire, confetti), `StripLook.cs` (models, materials), `StripPage.cs` (ink lines and printed dots over all of it), `StripHud.cs` and `StripPrint.cs` (notes, rev counter, big words, time slip), `StripSongs.cs` (writes the songs), `StripMusic.cs` (records them in the background), `StripSounds.cs` and `StripAudio.cs` turn it into picture and sound. Tested in `Tests/`.
- `Art/Redline/` + `Resources/Redline/` — its cars, strip, crowd and baked light, made in Blender by script, partly from the Model-Storage repository, the shaders that draw them as a comic, and the menu picture. [How to change them](Art/Redline/README.md)
- `Scenarios/YoureWelcome/` — You're Welcome. `Sim/` is the game itself (no scene objects, 60 steps a second): `GiftSim.cs` (cats, clock), `Wild.cs` (mice, butterflies, sparrows, fish, the rat), `People.cs` (the owner), `Garden.cs` (where everything stands), `Bodies.cs`, `Paths.cs` (finding the way), `Rules.cs` (every number to tune), `Brain.cs` (bot; it plays through the same buttons as a person), `Layout.cs` (the garden's plan for Blender).
  `YoureWelcome.cs` ties it to the match and `CatsState.cs` is what the joiner is sent; `CatsView.cs` (cameras, what happens), `CatsCat.cs`, `CatsOwner.cs` and `CatsWild.cs` (how everybody moves), `CatsBones.cs`, `CatsGrass.cs` (the lawn), `CatsLight.cs`, `CatsMarks.cs` (ring, hearts, feathers), `CatsLook.cs` (models, materials), `CatsHud.cs`, `CatsSounds.cs` and `CatsAudio.cs` turn it into picture and sound. Tested in `Tests/`.
- `Art/YoureWelcome/` + `Resources/YoureWelcome/` — its garden, cats, owner, prey and menu picture, made in Blender by script, partly from the Model-Storage repository, and their shaders. [How to change them](Art/YoureWelcome/README.md)
- `Scenarios/Updraft/` — Updraft. `Sim/` is the game itself (no scene objects, 240 steps a second): `Design.cs` (the six settings), `Craft.cs` (the folded sheet: weight, balance, every part of its wings), `Flight.cs` and `Flier.cs` (the air on each part, bumps, landing, tricks), `Wind.cs` (the wind around the houses, gusts, warm air), `Breath.cs` (the gusts players blow), `City.cs` (the houses), `Trial.cs` (the test glide and its advice), `Game.cs` (folding, throwing, the score), `Brain.cs` (bot; it folds and tests as a person does), `Online.cs` (the joiner), `Tape.cs` (what is sent), `Rules.cs` (every number to tune).
  `FoldView.cs` (cameras, what happens), `FoldPlane.cs` (a design as a mesh), `FoldCity.cs` (town, harbour, birds), `FoldBalcony.cs`, `FoldAir.cs` (wind, trails, dust), `FoldLook.cs` (materials, light), `FoldHud.cs` (what's written over it), `FoldPens.cs` (its letters, lines and signs), `FoldSketch.cs` (the drawing of the plane), `FoldSounds.cs` and `FoldAudio.cs` turn that into picture and sound. Tested in `Tests/`.
- `Tools/FoldFrames/` — draws its HUD at a few moments of a round, with the game's own code and without Unity: `python3 Tools/FoldFrames/frames.py`
- `Art/Updraft/` + `Resources/Updraft/` — what stands on its balcony and roofs, and its menu picture, made in Blender by script from the Model-Storage repository, and its shaders. [How to change them](Art/Updraft/README.md)
- `Scenarios/BuzzOff/` — Buzz Off. `Sim/` is the race itself (no scene objects, 120 steps a second): `Race.cs` (flying, charge, crashes), `Map.cs` (what a map is, and the list of them), `House.cs`, `Garden.cs`, `Arcade.cs`, `Garage.cs` (each one's course, hoops and what moves), `Things.cs` (the house's train, pendulum, toast, fan, cat), `Solid.cs` (what a drone can hit: the drawn map itself), `Rules.cs` (every number to tune), `Brain.cs` (bot), `Online.cs` (the game on the joiner's machine).
  `BuzzOff.cs` ties it to the match and `Hands.cs` turns mouse, keys and sticks into flying; `BuzzView.cs` (the map, what moves in it), `BuzzSetting.cs` (each map's light, words and sounds), `BuzzCamera.cs`, `BuzzDrone.cs`, `BuzzFx.cs` (flames, dust, sparks, guide lights), `BuzzLook.cs` (models, materials), `BuzzHud.cs`, `BuzzSounds.cs`, `BuzzTunes.cs` and `BuzzAudio.cs` turn it into picture and sound. Tested in `Tests/`.
- `Art/BuzzOff/` + `Resources/BuzzOff/` — its maps, drones, baked light and menu picture, made in Blender by script, partly from the Model-Storage repository, and their shaders. [How to change them](Art/BuzzOff/README.md)
- `Scenarios/Stopgap/` — Stopgap. `Sim/` is the game itself (no scene objects, 60 steps a second) with a small physics engine of its own, so that it can be tested without Unity: `World.cs` (bodies, contacts, friction), `Hull.cs` (shapes and where they touch), `Joints.cs` (hands and tape), `Hauler.cs` (a player), `GapSim.cs` (picking up, throwing, bridges that snap, the plane), `Laying.cs` (taping things into one, where a bridge would lie, and sliding it there), `Canyon.cs` (rims, rocks, the outhouse), `Junk.cs` (what there is, how heavy, what it is shaped like), `Rules.cs` (every number to tune), `Brain.cs` (bot; it plays through the same inputs as a person).
  `GapState.cs` is one moment of it, from the simulation or the network. `GapView.cs` (cameras), `GapLand.cs` (cliffs and rocks, different every round), `GapAir.cs` (sun, plane, vulture), `GapPose.cs` and `GapBody.cs` (how a tourist moves), `GapLook.cs` (models, materials, tape), `GapFx.cs` (dust, splinters, the lines that show where things land), `GapHud.cs`, `GapSounds.cs` and `GapAudio.cs` turn that into picture and sound. Tested in `Tests/`.
- `Art/Stopgap/` + `Resources/Stopgap/` — its junk, tourists, outhouse, plane and menu picture, made in Blender by script, partly from the Model-Storage repository, and their shaders. [How to change them](Art/Stopgap/README.md)
- `Scenarios/FloorWar/` — Floor War. `Sim/` is the war itself (no scene objects, 60 steps a second): `Map.cs` (the three places and what stands where), `Rails.cs` (the railway), `Field.cs` (the floor and ways round what stands on it), `Men.cs` (soldiers, squads), `War.cs` (orders, spots, reserves), `War.Fight.cs` (shots, rockets, grenades, mines), `War.House.cs` (Mom, dog, vacuum cleaner, lamp), `War.Yard.cs` (train, sprinkler), `Rules.cs` (every number to tune), `General.cs` (bot; it gives the same orders as you).
  `FloorWar.cs` ties it to the match; `ToyState.cs` is one moment of the war, from the simulation or the network. `ToyView.cs`, `ToyMen.cs` (soldiers), `ToyPlace.cs` (the room or the garden, and its light), `ToyHouse.cs` (the household), `ToyYard.cs` (train, sprinkler), `ToyBits.cs` (smoke, fire, crumbs), `ToyCamera.cs`, `ToyHand.cs` (cursor to orders), `ToyLook.cs` (models, materials, marks on the floor), `ToyHud.cs`, `ToySounds.cs` and `ToyAudio.cs` turn it into picture and sound. Tested in `Tests/`.
- `Art/FloorWar/` + `Resources/FloorWar/` — its soldiers, toys, Mom, dog, bedroom, sandbox and menu picture, made in Blender by script, and their shaders. The living room is the menu's own. [How to change them](Art/FloorWar/README.md)
- `Tools/ToyPoses/` — writes a battle down for those pictures
- `Scenarios/TheFloorIsLava/` — The Floor Is Lava. `Sim/` is the game itself (no scene objects, 60 steps a second): `LavaSim.cs` (the race, shoving, cushions, burning), `Kid.cs` (running, climbing, hanging, sliding), `House.cs` (rooms, furniture, everything that moves), `Solid.cs` (what can be bumped into and stood on), `Rules.cs` (every number to tune), `Brain.cs` (the bot), `Layout.cs` (the plan, for Blender).
  `TheFloorIsLava.cs` ties it to the match. `LavaState.cs` is one moment of it, from the simulation or the network. `LavaView.cs` (what moves, cameras, effects, sounds), `LavaKid.cs` (the living room's characters: how they run and hang is in `Core/Den/Sim/Stance.Run.cs`), `LavaLook.cs` (models, materials, which rooms are drawn) and `LavaHud.cs` turn that into picture and sound. Tested in `Tests/`.
- `Art/TheFloorIsLava/` + `Resources/TheFloorIsLava/` — its house, furniture, baked light and menu picture, made in Blender by script, partly from the Model-Storage repository, and their shaders. [How to change them](Art/TheFloorIsLava/README.md)
- `Scenarios/Getaway/` — Getaway. `Sim/` is the chase itself (no scene objects, 60 steps a second): `City.cs` (every street, wall, ramp and way out), `Car.cs` (how a car drives), `ChaseSim.cs` (rules, abilities), `Traffic.cs`, `Routes.cs` (the way from anywhere to anywhere), `Rules.cs` (every number to tune), `Brains.cs` (both bots), `Online.cs` (the chase on the joiner's machine).
  `GetawayState.cs` is one moment of it, from the simulation or the network. `GetawayView.cs` (what happens), `GetawayEye.cs` (camera), `GetawayCity.cs`, `GetawayNight.cs` (headlights, siren, searchlight, wet streets), `GetawayRig.cs` (a car), `GetawayGuide.cs` (arrows on the street), `GetawayBits.cs` (smoke, sparks, rain, skid marks), `GetawayLook.cs` (models), `GetawayHud.cs`, `GetawaySounds.cs` and `GetawayAudio.cs` turn it into picture and sound. Tested in `Tests/`.
- `Art/Getaway/` + `Resources/Getaway/` — its city, cars, light and pictures, made in Blender by script, partly from the Model-Storage repository, and their shaders. [How to change them](Art/Getaway/README.md)
- `Scenarios/ClaimJumpers/` — Claim Jumpers. `Sim/` is the game itself (no scene objects, 60 steps a second): `Dig.cs` (flying, towing, silos), `Dig.Tools.cs` (cutter, charges, blasts), `Field.cs` (asteroids and veins), `Miner.cs` (a player), `Rules.cs` (every number to tune), `Brain.cs` (bot), `Online.cs` (the game on the joiner's machine).
  `ClaimJumpers.cs` ties it to the match and `Grip.cs` turns mouse, keys and sticks into flying; `ClaimView.cs` (ships, ore, lines), `ClaimView.Effects.cs` (beams, blasts, jets), `ClaimMiner.cs` (an astronaut's every bone), `ClaimRocks.cs`, `ClaimGlow.cs`, `ClaimLook.cs` (models, materials, light), `ClaimCamera.cs`, `ClaimHud.cs`, `ClaimAudio.cs` and `ClaimMusic.cs` turn it into picture and sound. Tested in `Tests/`.
- `Art/ClaimJumpers/` + `Resources/ClaimJumpers/` — its astronauts, ships, ore, planet and menu picture, made in Blender by script, largely from the Model-Storage and Space Game repositories, and their shaders. [How to change them](Art/ClaimJumpers/README.md)
- `Scenarios/ExpressLane/` — Express Lane. `Sim/` is the game itself (no scene objects, 60 steps a second): `MartSim.cs` (carts, crashes, what falls out, the registers), `Shopper.cs` (one of the two), `Shop.cs` (the floor plan, what stands where, finding the way), `Goods.cs` (the 48 things for sale), `Rules.cs` (every number to tune), `Brain.cs` (bot), `Online.cs` (the game on the joiner's machine).
  `ExpressLane.cs` ties it to the match and `MartState.cs` is one moment of it, from the simulation or the network. `MartView.cs` (cameras, shelves, what happens), `MartCart.cs` (a cart and whoever pushes it: the same people as in the living room, see `Core/Den/Sim/Stance.Shopping.cs`), `MartTower.cs` (tins), `MartLook.cs` (models, materials, signs), `MartHud.cs`, `MartSounds.cs` and `MartAudio.cs` turn that into picture and sound. Tested in `Tests/`.
- `Art/ExpressLane/` + `Resources/ExpressLane/` — its shop, goods, baked light and menu picture, made in Blender by script, partly from the Model-Storage repository, and their shaders. [How to change them](Art/ExpressLane/README.md)
- `Scenarios/ProbableCause/` — Probable Cause. `Sim/` is the traffic stop itself (no scene objects, 60 steps a second): `StopSim.cs` (hands, eyes, questions, trouble, looks), `Car.cs` (the 16 hiding spots, where it all lies at first, and what can't be seen through), `Rules.cs` (every number to tune, and everything that's said), `Brains.cs` (both bots), `Layout.cs` (the car's plan for Blender). It's printed like a cop show's poster: `Cause.cginc` and `CauseSolid.shader` have the inks, `CauseNight.cs` has the lights. Nobody has arms: `DriverHand` and `OfficerHand` in `CausePose.cs` say where each hand floats.
  `ProbableCause.cs` ties it to the match and `CauseState.cs` is one moment of it, from the simulation or the network. `CauseView.cs` (what happens), `CauseEye.cs` (cameras), `CauseWagon.cs` (the car, its lids and what swings in it), `CauseBody.cs` and `CausePose.cs` (the two people), `CauseRoom.cs` (what of the car they have to stay out of), `CauseMirrors.cs`, `CauseNight.cs` (torch, headlights, strobes), `CauseRoad.cs` (the bridge, the river, and who drives by), `CauseLook.cs` (models), `CauseHud.cs` (what's written over it, for each of the two), `CausePrint.cs` (the slabs, keys and lights that's made of), `CauseSounds.cs` and `CauseAudio.cs` turn it into picture and sound. Tested in `Tests/`.
- `Art/ProbableCause/` + `Resources/ProbableCause/` — its car, bridge, people and menu picture, made in Blender by script, partly from the Model-Storage repository, and their shaders. [How to change them](Art/ProbableCause/README.md)
- `Tools/CauseFrames/` — draws any moment of Probable Cause, from both seats, with the game's own shaders and without Unity
- `Tools/CauseHudFrames/` — draws its HUD at every kind of moment, with the game's own code and without Unity: `python3 Tools/CauseHudFrames/frames.py`
- `Scenarios/LooseEnds/` — Loose Ends. `Sim/` is the game itself (no scene objects, 60 steps a second): `Cleanup.cs` (jobs, straps, engines), `Crew.cs` (a player, floating), `Station.cs` (the rooms, and where everything goes), `Labels.cs` (the words, and who gets which), `Report.cs` (the inspection), `Rules.cs` (every number to tune), `Brain.cs` (bot), `Online.cs` (the game on the joiner's machine).
  `LooseEnds.cs` ties it to the match and `Grip.cs` turns mouse, keys and sticks into floating. `EndsView.cs` (what happens), `EndsCrew.cs` (the players: the same people as in the living room, see `Core/Den/Sim/Stance.Floating.cs`), `EndsCable.cs`, `EndsEye.cs` (their cameras, and the inspector's), `EndsLook.cs` (models, materials, light), `EndsHud.cs`, `EndsSounds.cs` and `EndsAudio.cs` turn it into picture and sound. Tested in `Tests/`.
- `Art/LooseEnds/` + `Resources/LooseEnds/` — its station, things, labels, Earth, baked light and menu picture, made in Blender by script, partly from the Model-Storage repository, and their shaders. [How to change them](Art/LooseEnds/README.md)
- `Scenarios/Ricochet/` — Ricochet. `Sim/` is the game itself (no scene objects, 60 steps a second): `Game.cs` (throwing, catching, hits, overtime), `Runner.cs` (a player, a ball), `Court.cs` (walls, and where a ball goes), `Stance.cs` (how they stand, run, bend, dive and flip: it's also what a ball hits), `Rules.cs` (every number to tune), `Brain.cs` (bot), `Online.cs` (the game on the joiner's machine).
  `Ricochet.cs` ties it to the match and `Hands.cs` turns mouse, keys and sticks into aim. `NeonView.cs` (court, balls, the line), `NeonView.Effects.cs` (sparks, waves), `NeonBody.cs` (a player: suit, echoes, falling to pieces), `NeonGlow.cs` (light), `NeonLook.cs` (colours, materials, meshes), `NeonCamera.cs`, `NeonHud.cs`, `NeonSounds.cs`, `NeonMusic.cs` and `NeonAudio.cs` turn it into picture and sound. Tested in `Tests/`.
- `Art/Ricochet/` + `Resources/Ricochet/` — its suit and menu picture, made by script, and their shaders. [How to change them](Art/Ricochet/README.md)
- `Tools/NeonPoses/` — writes the players' poses down for that picture
- `Scenarios/SmallGods/` — Small Gods. `Sim/` is the game itself (no scene objects, 60 steps a second): `Creation.cs` (weather, people, miracles, meteors, rockets), `God.cs` (a player and their planet), `Globe.cs` (its 20 lots and 12 seas, and where everything is at the table), `Rules.cs` (every number to tune), `Words.cs` (planets and bad ideas), `Brain.cs` (bot), `Online.cs` (the game on the joiner's machine).
  `SmallGods.cs` ties it to the match and `Hands.cs` turns mouse, keys and sticks into gestures. `GodsView.cs` (what happens, and what the tiny people say about it), `GodsWorld.cs` (a planet and all who live on it), `GodsBody.cs` (the two at the table), `GodsAir.cs` (rain, breath, steam, meteors), `GodsEye.cs` (cameras, and the last three shots), `GodsFilm.cs` (big pixels, few colours, worn tape), `GodsLook.cs` (models, materials, light), `GodsHud.cs`, `GodsSounds.cs` and `GodsAudio.cs` turn it into picture and sound. Tested in `Tests/`.
- `Art/SmallGods/` + `Resources/SmallGods/` — its hallway, gods, goose, blocky textures and menu picture, made in Blender and Python by script, and their shaders. [How to change them](Art/SmallGods/README.md)
- `Scenarios/SayCheese/` — Say Cheese. `Sim/` is the game itself (no scene objects): `Rules.cs` (all numbers), `Venue.cs` (reads the hall), `Shoot.cs` (who stands where, the list, who photographed whom), `Gaze.cs` (where a player looks, and who is in the picture), `Walks.cs` (where people walk), `Life.cs` (how the crowd moves), `Crowd.cs` (who is in sight, and how finely they're drawn), `Brain.cs` (bot). Tested in `Tests/`.
  `SayCheese.cs` ties it to the match. `CosplayView.cs` (the hall, the crowd and the phone's camera), `CosplayLook.cs` (meshes and pictures), `CosplayHud.cs`, `CosplaySounds.cs` and `CosplayAudio.cs` turn it into picture and sound
- `Art/SayCheese/` + `Resources/SayCheese/` — its hall, people, signs, shaders and pictures. [How to change them](Art/SayCheese/README.md)
- `Tools/ConPress/` — plays it up to a moment without Unity; `node Art/SayCheese/see.mjs moment` makes a picture of that
- `Scenarios/EyeSpy/` — Eye Spy. `Sim/` is the game itself (no scene objects): `Hunt.cs` (what lies where, the list, who found what), `Isle.cs` (reads the island), `Lens.cs` (a player's view and glass), `Finger.cs` (what is under it), `Sun.cs` (shadows), `Rules.cs` (every number to tune), `Brain.cs` (bot).
  `EyeSpy.cs` ties it to the match. `SpyView.cs` (draws the island and prints it), `SpyLook.cs` (inks, pictures, meshes), `SpyHud.cs`, `SpySounds.cs` and `SpyAudio.cs` turn it into picture and sound. Tested in `Tests/`.
- `Art/EyeSpy/` + `Resources/EyeSpy/` — its island, what's hidden on it and its menu picture, put together by script from the Model-Storage repository, and the shaders that print it. [How to change them](Art/EyeSpy/README.md)
- `Scenarios/SoldSeparately/` — Sold Separately. `Sim/` is the game itself (no scene objects, 60 steps a second): `Game.cs` (turns, darts, hits, tiebreakers), `Runner.cs` (a player, with or without the blaster), `Body.cs` (what of them a dart can hit), `Rules.cs` (every number to tune), `Brain.cs` (bot), `Online.cs` (the game on the joiner's machine).
  `SoldSeparately.cs` ties it to the match and `Hands.cs` turns mouse, keys and sticks into aim. `FoamView.cs` (yard, blaster, darts), `FoamView.Effects.cs` (smoke, hits, the mark), `FoamView.Toys.cs` (the toys to shoot, the lid, the wet mat), `FoamKid.cs` (the players: the kids of the living room, see `Core/Den/Sim/Stance.Yard.cs`), `FoamInk.cs` (what is drawn into the air), `FoamLook.cs` (colours, materials, grass, videotape), `FoamCamera.cs`, `FoamHud.cs`, `FoamSounds.cs`, `FoamMusic.cs` and `FoamAudio.cs` turn it into picture and sound. Tested in `Tests/`.
  The intro: `FoamFilm.cs` is shot by shot who does what and where the camera is, `FoamFilmSound.cs` what it sounds like, `FoamView.Film.cs` how it gets on screen; its soft backgrounds are Hush's (`Resources/Hush/HushBlur.shader`).
- `Art/SoldSeparately/` + `Resources/SoldSeparately/` — its yard, blaster, darts and menu picture, made in Blender by script, and their shaders. [How to change them](Art/SoldSeparately/README.md)
- `Tools/FoamPoses/` — writes the players' poses down for that picture
- `Tools/FoamIntro/` — its intro as a film with sound, without Unity, from the game's own code: `./film.sh intro.mp4`. `Mockups/SoldSeparatelyIntro/` has its shots
- `Scenarios/Pushover/` — Pushover. `Sim/` is the game itself (no scene objects, 60 steps a second): `Pile.cs` (the physics: 400 coins and a statue), `Game.cs` (chutes, rams, gates, magnets, tilting, trays), `Rules.cs` (every number to tune), `Brain.cs` (bot), `Scene.cs` (one moment of it to draw, and how that gets to the joiner).
  `Pushover.cs` ties it to the match, `PushRun.cs` plays the game on a thread of its own and `PushHands.cs` turns mouse, keys and sticks into moves. `PushView.cs` (what happens), `PushFx.cs` (sparks, dust, stars), `PushLook.cs` (materials, models, light), `PushCamera.cs`, `PushHud.cs`, `PushSounds.cs`, `PushMusic.cs` and `PushAudio.cs` turn it into picture and sound. Tested in `Tests/`.
- `Art/Pushover/` + `Resources/Pushover/` — its machine, statue, coin, paintings and menu picture, made by script, and their shaders. [How to change them](Art/Pushover/README.md)
- `Tools/PushFrames/` — plays a match and writes down where every coin is, to draw it without Unity
- `Scenarios/Again/` — Again. `Sim/` is the game itself (no scene objects, 60 steps a second): `Voyage.cs` (the loops, who holds what, who gets in whose way), `Self.cs` (somebody, and the notes of what they did), `Deck.cs` (where everything is on the ship), `Rules.cs` (every number to tune), `Brain.cs` (bot), `Online.cs` (the game on the joiner's machine), `Guide.cs` (what to do next).
  `Again.cs` ties it to the match and `Hands.cs` turns mouse, keys and sticks into what a player wants. `LoopsView.cs` (what happens, and the film that runs backwards), `LoopsShip.cs` (doors, bridges, wheels), `LoopsBody.cs` (somebody, at any age), `Poses.cs` and `Figure.cs` (how they stand and bend), `LoopsAir.cs` (fire, dust, glows), `LoopsEye.cs` (cameras), `LoopsFilm.cs` (turns the picture into a painting), `LoopsLook.cs` (models and materials), `LoopsHud.cs`, `LoopsSounds.cs` and `LoopsAudio.cs` turn it into picture and sound. Tested in `Tests/`.
- `Art/Again/` + `Resources/Again/` — its ship, suit, lines of ink, signs and baked light, made in Blender and Python by script, and their shaders. [How to change them](Art/Again/README.md)
- `Scenarios/PostHaste/` — Post Haste. `Sim/` is the game itself (no scene objects, 60 steps a second): `Game.cs` (blows, blocks, dodges), `Fighter.cs` (one of the two), `Stance.cs` (every pose, worked out: there are no animations), `Hands.cs` (what somebody pressed, and its way to the host), `Rules.cs` (every number to tune), `Brain.cs` (bot).
  `PostHaste.cs` ties it to the match. `PostsView.cs` (the steps of the painting), `PostsFilm.cs` (the camera of the film before every round), `PostsBody.cs` (cloth, belts and beards), `PostsMarks.cs` (brush strokes, blots), `PostsShapes.cs` (models), `PostsNoise.cs` (the paper's grain), `PostsEye.cs` (camera and light), `PostsLook.cs` (colours, materials), `PostsHud.cs`, `PostsSounds.cs`, `PostsMusic.cs` and `PostsAudio.cs` turn it into picture and sound. Tested in `Tests/`.
- `Art/PostHaste/` + `Resources/PostHaste/` — its two masters and its menu picture, made by script, and the shaders that paint it. [How to change them](Art/PostHaste/README.md)
- `Tools/PostsFrames/` — plays a fight up to any moment, for a look at it without Unity
- `Scenarios/SumoRing/` — how Sumo Ring looks. The rules are in `SumoRing.cs` (Unity's physics push two balls about) and `SumoGrapple.cs`. `Sim/` has no scene objects: `SumoState.cs` (all there is to see at one moment, sent to the joiner as it is) and `SumoFigure.cs` (every pose, worked out: there are no animations).
  `SumoView.cs` (the steps of the print), `SumoScene.cs` (boats, lanterns, moonlight), `SumoMarks.cs` (dust, foam, petals, clashes), `SumoEye.cs` (camera), `SumoShapes.cs` and `SumoLook.cs` (models, materials) and `SumoHud.cs` turn it into a picture. Tested in `Tests/`.
- `Art/SumoRing/` + `Resources/SumoRing/` — its wrestlers, its ring, what's in the lake and its menu picture, made by script, and the shaders that print it. [How to change them](Art/SumoRing/README.md)
- `Tools/SumoFrames/` — little scenes of a bout, for a look at it without Unity
- `Scenarios/PopEm/` — Pop 'Em. `Sim/` is the game itself (no scene objects, 60 steps a second): `Game.cs` (stops, balloons, clocks, who won), `Game.Shots.cs` (what a bullet hits), `Game.Moves.cs` (running, bouncing, surfing, climbing, shoving), `Track.cs` (where everything is), `Parts.cs`, `Rules.cs` (every number to tune), `Brain.cs` (bot).
  `PopEm.cs` ties it to the match and `Hands.cs` turns mouse, keys and sticks into aim. `FairShow.cs` (what there is to see), `FairFolk.cs` (the two of them, the crowd, the booth man), `FairPose.cs` (how they move), `FairLook.cs` (where the eye is), `FairStage.cs` (shapes and materials), `FairEye.cs` (cameras, ink and film), `FairHud.cs`, `FairSounds.cs`, `FairMusic.cs` and `FairAudio.cs` turn it into picture and sound. Tested in `Tests/`.
- `Art/PopEm/` + `Resources/PopEm/` — its carnival, its people and its menu picture, made by script, and the shaders that ink them. [How to change them](Art/PopEm/README.md)
- `Scenarios/KickTheCan/` — Kick the Can. `Sim/` is the game itself (no scene objects, 60 steps a second): `Game.cs` (kicks, sabotage, the can, the cameraman), `Street.cs` (what's in the way), `Parts.cs`, `Rules.cs` (every number to tune), `Brain.cs` (bot). `Tests/` checks the rules.
  `KickTheCan.cs` ties it to the match and `Hands.cs` reads the buttons. `TinShow.cs` (what there is to see), `TinPose.cs` (how they move), `TinLens.cs` (the fisheye), `TinHud.cs` and `TinSigns.cs` (the scoreboard), `TinStage.cs` (shapes and materials), `TinEye.cs` (cameras), `TinSounds.cs` and `TinAudio.cs`
- `Art/KickTheCan/` + `Resources/KickTheCan/` — its street, its kids, its scoreboard and its menu picture, all out of clay and made by script, and their shaders. [How to change them](Art/KickTheCan/README.md)
- `Tools/FairPress/` — plays it with two bots and writes down what's drawn, to look at it without Unity
- `Scenarios/MixedSignals/` — Mixed Signals. `Sim/` is the game itself (no scene objects, 60 steps a second): `Sorting.cs` (belts, hands, tricks), `Things.cs` (what comes along, what it fits, and the words on the labels), `Rules.cs` (every number to tune), `Report.cs` (what has come out of the slots so far), `Stage.cs` (where every model stands), `Worker.cs` (how a body reaches for things), `People.cs` (who they are), `Brain.cs` (bot), `Online.cs` (the game on the joiner's machine).
  `MixedSignals.cs` ties it to the match and `BeltHands.cs` turns mouse, keys and sticks into a hand. `BeltView.cs`, `BeltEye.cs` (the cameras), `BeltLook.cs` (models, materials), `BeltHud.cs`, `BeltSounds.cs` and `BeltAudio.cs` turn it into picture and sound. Tested in `Tests/`.
- `Art/MixedSignals/` + `Resources/MixedSignals/` — its factory, things, labels and menu picture, made by script, and their shaders. The workers are Microsoft Rocketbox avatars from Model-Storage's Tokyo Walk ([MIT licence](Assets/Resources/MixedSignals/People-LICENSE.txt)). [How to change them](Art/MixedSignals/README.md)
- `Scenarios/BigAir/` — Big Air. `Sim/` is the game itself (no scene objects, 60 steps a second): `Park.cs` (how high the ground is everywhere, and the rails), `Game.cs` (riding, flying, landing, falling, collisions), `Game.Points.cs`, `Rider.cs`, `Rules.cs` (every number to tune), `Hands.cs`, `Brain.cs` (bot).
  `BigAir.cs` ties it to the match. `BmxView.cs`, `BmxPark.cs` (ramps, crowd, town), `BmxBike.cs` (bikes and riders, and how they move), `BmxBits.cs` (stars, dust, the dashed line behind a jump), `BmxCamera.cs`, `BmxLook.cs` (pens and highlighters), `BmxStage.cs` (what there is to see, its shadows, and the page it's drawn on), `BmxHud.cs`, `BmxSounds.cs` and `BmxAudio.cs` turn it into picture and sound. All models are made from code; `Resources/BigAir/` has the menu picture and the two shaders: `BmxInk.shader` finds out what is where, `BmxPage.shader` draws the doodle from that. Tested in `Tests/`.
- `Scenarios/DrawTheLine/` — Draw the Line. `Sim/` is the game itself (no scene objects, 60 steps a second): `Game.cs` (running, drawing, rubbing out, turns, and its way to the other machine), `Sheets.cs` (what's printed, and what a stroke turns into), `Route.cs` (the way to the corner), `Rules.cs` (every number to tune), `Brain.cs` (bot).
  `DrawTheLine.cs` ties it to the match and `Hands.cs` turns mouse, keys and sticks into what a player wants. `DoodleArt.cs` (what there is to see), `Ink.cs` (lines and shapes, all of it triangles), `DoodleView.cs` (puts them on the screen), `DoodleHud.cs`, `DoodleSounds.cs` and `DoodleAudio.cs` turn it into picture and sound. Tested in `Tests/`.
- `Art/DrawTheLine/press.py`, `Tools/DoodlePress/` — plays it with two bots and makes pictures of that without Unity, and the menu's picture in `Resources/DrawTheLine/`
- `Scenarios/SpareParts/` — Spare Parts. `Sim/` is the game itself (no scene objects, 60 steps a second, 4 of physics in each): `Rules.cs` (all numbers), `Build.cs` (what can be built, what it weighs and how that is spread), `Robot.cs`, `Box.cs` (rounds, building, saws, pit), `Box.Physics.cs` (hulls, wheels, contacts), `Box.Weapons.cs`, `Box.Damage.cs` (plates in 64 squares, and what is behind them), `Brain.cs` (bot), `Litter.cs` (what has come off), `Online.cs`. Tested in `Tests/`.
  `SpareParts.cs` ties it to the match and loads favorites (`Core/Den/Profile.cs` keeps them). `ScrapView.cs` (cameras, what happens), `ScrapRobot.cs` (robots, dents and holes), `ScrapPlace.cs` (hall and workshop), `ScrapShop.cs` (makes the meshes), `ScrapFx.cs` (sparks, smoke, fire), `ScrapHud.cs`, `ScrapSounds.cs` and `ScrapAudio.cs` turn it into picture and sound. The drivers are the kids of the living room: `Core/Den/Sim/Stance.Booth.cs`
- `Art/SpareParts/` + `Resources/SpareParts/` — its props and crowd, from the Model-Storage repository, its shaders and the menu's picture. [How to change them](Art/SpareParts/README.md)
- `Tools/ScrapPress/` — lets two bots fight and makes pictures of any moment without Unity: the top of `press.js` says how
- `Scenarios/RabbitHole/` — Rabbit Hole. `Sim/` is the game itself (no scene objects, 120 steps a second): `Rules.cs` (all numbers), `Wall.cs` (everything that can be in the way, its shape and how it moves), `Tumble.cs` (falling, steering, hits, bumps), `Brain.cs` (bot), `Online.cs`.
  `RabbitHole.cs` ties it to the match and `Hands.cs` turns mouse, keys and sticks into where somebody flies. `RabbitView.cs` (camera, hole, what is in the way), `RabbitPerson.cs` (the two of them), `RabbitThings.cs` (what floats about), `RabbitSculptor.cs` (makes the meshes), `RabbitLook.cs`, `RabbitHud.cs`, `RabbitType.cs`, `RabbitSounds.cs` and `RabbitAudio.cs` turn it into picture and sound. Tested in `Tests/`.
- `Resources/RabbitHole/` — its shaders, and the menu's picture, which `Art/RabbitHole/menu.py` makes. `Rabbit.cginc` has the shapes of `Wall.cs` once more: after changing one, change the other and run `node Tools/RabbitPress/shapes.js`, which compares them
- `Tools/RabbitPress/` — lets two bots fall and makes pictures of any moment without Unity: the top of `press.js` says how
- `Scenarios/RobbersAndRobbers/` — Robbers and Robbers. `Sim/` is the game itself (no scene objects, 60 steps a second): `Rules.cs` (all numbers), `House.cs` (rooms, walls, furniture, loot, phones, the guards' rounds), `Paths.cs` (how to get from one room to another), `Thief.cs` (what the two and the guards are up to), `Game.cs`, `Brain.cs` (bot), `Online.cs`. Tested in `Tests/`.
  `RobbersAndRobbers.cs` ties it to the match. `RobbersView.cs` (what there is to see, and who sees it), `RobbersEye.cs` (cameras, how far everybody sees), `RobbersBody.cs` (how they move), `RobbersMarks.cs` (rings, beams, the way a throw goes), `RobbersLook.cs` (models), `RobbersHud.cs` and `RobbersPaper.cs` (cut paper and lettering), `RobbersSounds.cs`, `RobbersMusic.cs` and `RobbersAudio.cs` turn it into picture and sound
- `Art/RobbersAndRobbers/` + `Resources/RobbersAndRobbers/` — its house, people, loot, shaders and menu picture. [How to change them](Art/RobbersAndRobbers/README.md)
- `Tools/RobbersPress/` — lets two bots rob the house and makes pictures of any moment without Unity: the top of `press.js` says how
- `Scenarios/LaserTag/` — Laser Tag. `Sim/` is the game itself (no scene objects, 60 steps a second): `Rules.cs` (all numbers), `Field.cs` (what stands there, and what beams and feet run into), `Match.cs` (walking, shooting, towers, power), `Brain.cs` (bot), `Online.cs`. Tested in `Tests/`.
  `LaserTag.cs` ties it to the match and `Hands.cs` turns mouse, keys and sticks into where somebody looks. `LaserPen.cs` draws glowing lines, `LaserLetters.cs` writes with them, `LaserPerson.cs` (the players and the phaser), `LaserView.cs` (everything there is to see), `LaserHud.cs`, `LaserTube.cs` (the glow of the monitor), `LaserSounds.cs` and `LaserAudio.cs` turn it into picture and sound
- `Resources/LaserTag/` — its shaders, and the menu's pictures, which `Art/LaserTag/menu.py` makes. There are no models: everything is drawn by script
- `Tools/LaserPress/` — lets two bots play and makes pictures of any moment without Unity: the top of `press.js` says how
- `Scenarios/RunItBack/` — Run It Back. `Sim/` is the game itself (no scene objects, 60 steps a second): `Rules.cs` (all numbers), `Yard.cs` (what stands in the schoolyard), `Runner.cs` (how they run, and which move that was), `Reel.cs` (a recorded run), `Match.cs` (turns, grades, letters), `Brain.cs` (bot, and the runs it knows), `Online.cs`. Tested in `Tests/`.
  `RunItBack.cs` ties it to the match and `Hands.cs` turns mouse, keys and sticks into a run. `TapesView.cs` (what happens, cameras, the ghost), `Kid.cs`, `KidLook.cs` and `KidPose.cs` (the two, and how they move), `Camcorder.cs`, `Trail.cs` (the tape on the ground), `Bits.cs` (dust, sparks), `YardLook.cs` (the schoolyard), `Shape.cs` (for building models), `TapesLook.cs` (materials, light), `TapesDeck.cs` (makes the picture coarse, and wears it out), `TapesOsd.cs` and `Pix.cs` (lettering, dot by dot), `TapesSounds.cs` and `TapesAudio.cs` turn it into picture and sound
- `Resources/RunItBack/` — its shaders, and the menu's pictures, which `Art/RunItBack/menu.py` makes. There are no models: everything is built by script
- `Tools/TapesPress/` — lets two bots play and makes pictures of any moment without Unity: the top of `press.js` says how
- `Scenarios/WishYouWereHere/` — Wish You Were Here. `Sim/` is the game itself (no scene objects, 60 steps a second): `Rules.cs` (all numbers), `Shore.cs` (the water's edge, the tanks, the containers and what stands in the way), `Swimmer.cs` (one of the two), `Pelican.cs` (where it looks), `Game.cs`, `Brain.cs` (bot), `Online.cs`. Tested in `Tests/`.
  `WishYouWereHere.cs` ties it to the match. `BeachView.cs` (what there is to see), `BeachEye.cs` (the camera and the light), `BeachBody.cs` (how they move and hold things), `BeachLook.cs` (models), `BeachHud.cs` and `BeachPaper.cs` (cards and lettering), `BeachSounds.cs`, `BeachMusic.cs` and `BeachAudio.cs` turn it into picture and sound
- `Art/WishYouWereHere/` + `Resources/WishYouWereHere/` — its beach, people, containers, shaders and menu picture. [How to change them](Art/WishYouWereHere/README.md)
- `Tools/BeachPress/` — lets two bots play and makes pictures of any moment without Unity: the top of `press.js` says how
- `Scenarios/Shotgun/` — Shotgun. `Sim/` is the game itself (no scene objects, 60 steps a second): `Rules.cs` (all numbers), `Goods.cs` (what is on the shelves), `Place.cs` (the store, the lot and all that moves there), `Runner.cs` (one of the two), `Game.cs`, `Brain.cs` (bot), `Online.cs`. `Tests/` has its tests.
  `Shotgun.cs` ties it to the match. `DibsView.cs` (what there is to see), `DibsEye.cs` (the camera), `DibsBody.cs` (how they move), `DibsLook.cs` (models), `DibsHud.cs` and `DibsPaper.cs` (HUD and lettering), `DibsSounds.cs`, `DibsMusic.cs`, `DibsAudio.cs`. The models come from `Art/Shotgun`, the light from `Resources/Shotgun/DibsStorm.cginc`.
- `Scenarios/HangTime/` — Hang Time. `Sim/` is the game itself (no scene objects, 120 steps a second): `Rules.cs` (all numbers), `Avenue.cs` (the buildings, and where a line can hold), `Chase.cs` (flying, lines, moves, who falls), `Brain.cs` (bot), `Online.cs`. Tested in `Tests/`.
  `HangTime.cs` ties it to the match. `HangView.cs` (what there is to see, and the camera), `HangCity.cs` (builds the avenue), `HangPerson.cs` and `HangPose.cs` (how the two move), `HangCloth.cs` (cape, coat and scarf), `HangThread.cs` (lines), `HangLook.cs` (models), `HangFilm.cs` (rain, grain and scratches), `HangHud.cs`, `HangType.cs`, `HangHands.cs`, `HangSounds.cs` and `HangAudio.cs` turn it into picture and sound
- `Art/HangTime/` + `Resources/HangTime/` — its models (`pack.py` packs those of the mockup), shaders and the menu's picture (`menu.py`)
- `Tools/HangPress/` — lets two bots chase each other and makes pictures of any moment without Unity: the top of `press.js` says how
- `Scenarios/QuietPlease/` — Quiet Please. `Sim/` is the game itself (no scene objects, 60 steps a second): `Rules.cs` (all numbers), `Hall.cs` (where everything stands, and the way through it), `Match.cs` (walking, breath, books, throwing, what she hears and does), `Brain.cs` (bot), `Online.cs`. Tested in `Tests/`.
  `QuietPlease.cs` ties it to the match. `QuietView.cs` (what there is to see, rings of words, light and the camera), `QuietBody.cs` (how people move, and the rods that throw their shadows), `QuietLook.cs` (models and materials), `QuietFilm.cs` (glow), `QuietHud.cs`, `QuietType.cs`, `Hands.cs`, `QuietSounds.cs` and `QuietAudio.cs` turn it into picture and sound
- `Art/QuietPlease/` + `Resources/QuietPlease/` — its models, sheets of print and words (`pack.py` packs them from the mockup), shaders (all the light is in `Quiet.cginc`) and the menu's picture (`menu.py`)
- `Tools/QuietPress/` — lets two bots play and makes pictures of any moment without Unity: the top of `press.js` says how
- `Scenarios/YouWatchIt/` — You Watch It. `Sim/` is the game itself (no scene objects, 60 steps a second): `Rules.cs` (all numbers), `Match.cs` (heads, pins, the dummy, the bulb), `Brain.cs` (bot), `Online.cs`. Tested in `Tests/`.
  `YouWatchIt.cs` ties it to the match. Everything you see is a picture that was taken beforehand, since nothing ever moves while you look: `WatchView.cs` says which ones, and when it may take its new place, `WatchFilm.cs` puts them together, and `WatchBoxes.cs` (written by `Art/YouWatchIt/pack.py`) knows where they go. `WatchHud.cs`, `WatchType.cs`, `Hands.cs`, `WatchSounds.cs` and `WatchAudio.cs` do the rest
- `Art/YouWatchIt/` + `Resources/YouWatchIt/` — the workshop and everybody in it, built in Blender (`source/`), and the pictures of it: `render.py` takes them, once as player 1 sees it and once as player 2 does, `pack.py` puts the look on them, `hud.js` draws what lies on the screen and `menu.py` takes the menu's pictures
- `Tools/WatchPress/` — lets two bots play and makes pictures of any moment without Unity: the top of `press.js` says how
- `Scenarios/GuestOfHorror/` — Guest of Horror. `Sim/` is the game itself (no scene objects, 60 steps a second): `Rules.cs` (all numbers, and the cards), `House.cs` (rooms, doors, furniture, cameras, and the way through it), `Match.cs` (the guest, the house, its staff and its traps, who wins), `Brain.cs` (bot, for both sides), `Online.cs`. Tested in `Tests/`.
  `GuestOfHorror.cs` ties it to the match. `ManorEye.cs` (a film for each side, with the room as a picture behind it), `ManorView.cs` (who and what is in it), `ManorCast.cs` (how they move), `ManorLook.cs` (models, lamps, colours), `ManorHud.cs`, `Hands.cs`, `ManorSounds.cs` and `ManorAudio.cs` turn it into picture and sound
- `Art/GuestOfHorror/` + `Resources/GuestOfHorror/` — its rooms and its cast (`pack.js` bakes them from the mockup: four kinds of light and how far away everything is, for each camera), shaders and the menu's pictures (`menu.py`). Run `pack.js` after moving furniture, a lamp or a camera, and move it in `House.cs` and `ManorLook.cs` too
- `Tools/ManorPress/` — lets two bots play and makes pictures of any moment without Unity: the top of `press.js` says how
- `Scenarios/SmallWheels/` — Small Wheels. `Sim/` is the game itself (no scene objects, 60 steps a second): `Rules.cs` (all numbers), `Park.cs` (the course: what there is to ride on, the rails, the way), `Rider.cs` (rolling, jumps, tricks), `Game.cs` (points, paint, who bumps into whom, who wins), `Flick.cs` (tricks from a stick), `Brain.cs` (bot), `Online.cs`. Tested in `Tests/`.
  `SmallWheels.cs` ties it to the match. `WheelsView.cs` (what there is to see), `WheelsRoom.cs` (the course and the room), `WheelsHand.cs` (how a hand rides), `WheelsPaint.cs` (what gets sprayed), `WheelsEye.cs` (the camera), `WheelsLook.cs` (models and colours), `WheelsHud.cs`, `WheelsType.cs`, `WheelsHands.cs` (keys, mouse and sticks), `WheelsSounds.cs` and `WheelsAudio.cs` turn it into picture and sound
- `Art/SmallWheels/` + `Resources/SmallWheels/` — its room, hands, pictures and shaders. `bake.js` makes all but the shaders and the menu's picture from the browser version in `Art/SmallWheels/source/`, where it began: change it there, and in `Park.cs` if it is something to ride on
- `Tools/WheelsPress/` — lets two bots race and makes pictures of any moment without Unity: the top of `press.js` says how
- `Scenarios/LastTwoStanding/` — Last Two Standing. `Sim/` is the game itself (no scene objects, 60 steps a second): `Rules.cs` (all numbers, guns and gadgets), `Street.cs` (what stands in the street), `Soldier.cs` (one of the two), `Duel.cs` (a round), `Moves.cs` (walking, climbing, sliding), `Arms.cs` (shooting and gadgets), `Brain.cs` and `Paths.cs` (bot, and how it finds its way), `Online.cs`. Tested in `Tests/`.
  `LastTwoStanding.cs` ties it to the match and `Hands.cs` turns mouse, keys and sticks into where somebody looks. `StandingView.cs` (what there is to see, and the camera), `StandingFilm.cs` (the intro, shot by shot), `StandingStreet.cs` (the street), `StandingPose.cs` (how the two move), `StandingPuffs.cs` (smoke, sparks and tracers), `StandingLook.cs` (models), `StandingHud.cs`, `StandingType.cs`, `StandingNoise.cs`, `StandingSounds.cs` and `StandingAudio.cs` turn it into picture and sound
- `Art/LastTwoStanding/` + `Resources/LastTwoStanding/` — its models, textures, shaders, icons and menu pictures. [How to change them](Art/LastTwoStanding/README.md)
- `Tools/StandingPress/` — lets two bots fight and makes pictures of any moment without Unity: the top of `press.js` says how. `Mockups/LastTwoStandingIntro/` is where its intro began
- `Scenarios/HardShoulder/` — Hard Shoulder. `Sim/` is the game itself (no scene objects, 60 steps a second): `Rules.cs` (all numbers), `Truck.cs` (its shape, what can be climbed and shot through), `Road.cs` (what is in the way, from one number), `Match.cs` (the drive, the EMP, who wins), `Moves.cs` (leaning, climbing, walking), `Arms.cs` (guns, blows, gadgets), `Brain.cs` (bot, for both roles), `Online.cs`. Tested in `Tests/`.
  `HardShoulder.cs` ties it to the match and `ShoulderHands.cs` turns mouse, keys and sticks into where somebody looks. `ShoulderView.cs` (what there is to see, and the camera), `ShoulderStreet.cs` (the freeway, the city, wrecks), `ShoulderTruck.cs`, `ShoulderMirrors.cs`, `ShoulderPose.cs` (how the two move), `ShoulderPuffs.cs` (fire, smoke, sparks), `ShoulderFilm.cs`, `ShoulderLook.cs` (models), `ShoulderHud.cs`, `ShoulderType.cs`, `ShoulderSounds.cs` and `ShoulderAudio.cs` turn it into picture and sound. `Match.Rain` says which of the two films it is.
- `Art/HardShoulder/` + `Resources/HardShoulder/` — its models, neon signs, shaders, icons and menu pictures. [How to change them](Art/HardShoulder/README.md)
- `Tools/ShoulderPress/` — lets two bots play and makes pictures of any moment without Unity: the top of `press.js` says how
- `Scenarios/DoubleTime/` — Double Time. `Sim/` is the game itself (no scene objects, 120 steps a second): `Rules.cs` (all numbers), `Song.cs` (where the targets stand in the song), `Course.cs` (the street, gates and gaps), `Match.cs` (running, shooting, zaps, the board, loading), `Reel.cs` (plays a recording as fast as somebody runs, without changing its pitch), `Brain.cs` (bot), `Online.cs`. Tested in `Tests/`.
  `DoubleTime.cs` ties it to the match. `SectorView.cs` (what there is to see, the camera, and the rings that say when), `SectorStreet.cs` (builds the street), `SectorModels.cs` (gun, drum, cells and drones), `SectorRunner.cs` (the rival), `SectorFx.cs` (rain, sparks and arcs), `SectorShape.cs` and `SectorLook.cs` (meshes and colours), `SectorHud.cs`, `SectorType.cs`, `SectorHands.cs`, `SectorSounds.cs` and `SectorAudio.cs` turn it into picture and sound
- `Art/DoubleTime/` + `Resources/DoubleTime/` — its song, signs, shaders and the menu's picture (`Art/DoubleTime/README.md`)
- `Tools/SectorPress/` — lets two bots play and makes pictures of any moment without Unity: the top of `press.js` says how
- `Scenarios/FloorModel/` — Floor Model. `Sim/` is the game itself (no scene objects, 60 steps a second): `Rules.cs` (all numbers), `Store.cs` (what stands where, from one number), `Match.cs`, `Maze.cs` and `Brain.cs` (bot, for both roles), `Online.cs`. Tested in `Tests/`
  `FloorModel.cs` ties it to the match and `Hands.cs` turns mouse, keys and sticks into what either of them does. `ShowView.cs` (the store, both cameras, the light), `ShowPeople.cs` (furniture with legs, and the guard), `ShowLook.cs` (reads the models), `ShowWoods.cs` (which wood everything is made of, by night, in the light and with the lamps on), `ShowShade.cs` (what the flashlight falls on), `ShowFilm.cs`, `ShowHud.cs`, `ShowType.cs`, `ShowSounds.cs` and `ShowAudio.cs` turn it into picture and sound
- `Art/FloorModel/` + `Resources/FloorModel/` — its models and grain (`pack.py` packs those of the mockup), shaders and the menu's pictures (`menu.py`)
- `Tools/ShowPress/` — lets two bots play and makes pictures of any moment, from either side, without Unity: the top of `press.js` says how
- `Scenarios/HalfLight/` — Half Light. `Sim/` is the game itself (no scene objects, 60 steps a second): `Rules.cs` (all numbers), `Track.cs` (the pipe, its tunnels, gates and arrows, all worked out from a list of turns), `Rider.cs` (one of the two, and the light behind them), `Race.cs`, `Brain.cs` (bot), `Online.cs`. Tested in `Tests/`.
  `HalfLight.cs` ties it to the match. `HalfView.cs` (what there is to see), `HalfEye.cs` (the camera, and the film it draws on), `HalfRoad.cs` (builds the pipe as you go), `HalfBike.cs`, `HalfLook.cs` (colours), `HalfHud.cs`, `HalfSounds.cs` and `HalfAudio.cs` turn it into picture and sound
- `Art/HalfLight/` + `Resources/HalfLight/` — the menu's picture (`menu.py`), its shaders and its clouds
- `Tools/HalfPress/` — makes pictures of any moment without Unity: the top of `press.js` says how. `match.js` compares the game's road and sky with its browser version's (`Art/HalfLight/source/`), dot by dot: run it after changing how they look. The bikes and their light are the game's own. `clouds.js` works out the clouds
- `Scenarios/BigCrunch/` — Big Crunch. `Sim/` is the game itself (no scene objects, 60 steps a second): `Rules.cs` (all numbers), `Galaxy.cs`, `Heavens.cs` (the seven galaxies, powers, who loses: this is what goes over the line), `Swarm.cs` (the 36,000 planets, worked out in eight parts at once; each machine has its own, and the joiner's are kept to the host's numbers), `Brain.cs` (bot), `Online.cs`. Tested in `Tests/`.
  `BigCrunch.cs` ties it to the match. `CrunchView.cs` (what there is to see), `CrunchEye.cs` (the camera, and the film it draws on), `CrunchShapes.cs` (grows the gods), `CrunchGod.cs` (how they move, and their sashes), `CrunchLook.cs` (colours), `CrunchHud.cs`, `CrunchSounds.cs` and `CrunchAudio.cs` turn it into picture and sound
- `Art/BigCrunch/` + `Resources/BigCrunch/` — the menu's picture (`menu.py`) and its shaders
- `Tools/CrunchPress/` — lets two bots play and makes pictures of any moment without Unity: the top of `press.js` says how
- `Scenarios/SplitTheParty/` — Split the Party. `Sim/` is the game itself (no scene objects, no clock: it goes from one order to the next): `Rules.cs` (all numbers, heroes, monsters, actions), `Room.cs` (the four rooms, drawn in letters), `Floor.cs` (ways and what's in sight), `Game.cs` (a turn), `Things.cs` (who and what there is, and what can happen), `State.cs` (a game as numbers), `Match.cs` (picking heroes, the clock), `Brain.cs` (monsters and bot), `Online.cs`. Tested in `Tests/`.
  `SplitTheParty.cs` ties it to the match and `SplitHand.cs` turns mouse, keys and sticks into orders. `SplitView.cs` (what there is to see, and the camera), `SplitPlay.cs` (tells what happened, one thing after the other), `SplitReel.cs` (what makes it wait), `SplitBoard.cs` (the room), `SplitFigure.cs`, `SplitMarks.cs` (rings, flames, sparks), `SplitPick.cs` (the five heroes), `SplitLook.cs` (models and colours), `SplitHud.cs`, `SplitSounds.cs` and `SplitAudio.cs` turn it into picture and sound
- `Art/SplitTheParty/` + `Resources/SplitTheParty/` — its miniatures, faces, shaders and menu picture. [How to change them](Art/SplitTheParty/README.md)
- `Tools/SplitPress/` — plays it with a mouse that isn't there, makes pictures of any moment and tries the online play, without Unity: the top of `press.js` says how
- `Scenarios/NoPicnic/` — No Picnic. `Sim/` is the game itself (no scene objects, 30 steps a second): `Rules.cs` (all numbers), `Game.cs` (lawns, bugs, towers, lunch, and the way through a maze), `Brain.cs` (bot), `Online.cs`. Tested in `Tests/`.
  `NoPicnic.cs` ties it to the match and `PicnicHand.cs` turns mouse, keys and sticks into orders. `PicnicView.cs` and `PicnicView.World.cs` (what there is to see), `PicnicLook.cs` (models and colours), `PicnicFilm.cs` (watercolor and pencil), `PicnicHud.cs`, `PicnicType.cs`, `PicnicSounds.cs` and `PicnicAudio.cs` turn it into picture and sound
- `Art/NoPicnic/` + `Resources/NoPicnic/` — its models and cards (`bake.js` takes them from `Mockups/NoPicnic/models.js`), the menu's picture (`menu.py`) and its shaders
- `Tools/PicnicPress/` — lets two bots play, makes pictures of any moment and tries the online play, without Unity: the top of `press.js` says how
- `Scenarios/MoonRace/` — Moon Race. `Sim/` is the game itself (no scene objects, 60 steps a second): `Rules.cs` (all numbers), `Luna.cs` (the ground, the landing places and what there is to dig up), `Racer.cs` (one of the two, and their lander), `Game.cs`, `Brain.cs` (bot), `Online.cs`. Tested in `Tests/`.
  `MoonRace.cs` ties it to the match. `LunarView.cs` (what there is to see), `LunarEye.cs` (the camera), `LunarBody.cs` (how the children move), `LunarLook.cs` (models, and the ground), `LunarHud.cs` and `LunarPaper.cs` (tape, paper plates and felt pen), `LunarSounds.cs`, `LunarMusic.cs` and `LunarAudio.cs` turn it into picture and sound
- `Art/MoonRace/` + `Resources/MoonRace/` — its landers, children, room, shaders and menu picture. [How to change them](Art/MoonRace/README.md)
- `Tools/LunarPress/` — lets two bots play and makes pictures of any moment without Unity: the top of `press.js` says how
- `Scenarios/DressCode/` — Dress Code. `Sim/` is the game itself (no scene objects, 60 steps a second): `Rules.cs` (all numbers, and every blow), `Game.cs` (who hits, dodges, breaks and falls), `Brain.cs` (bot), `Online.cs`. Tested in `Tests/`.
  `DressCode.cs` ties it to the match. `Reflexes.cs` reads the buttons. `DressView.cs` (the camera, and what a blow leaves behind), `DressMan.cs` with `DressMotion.cs` (from move to move, steps, and where a blow goes), `DressPoses.cs`, `DressSkeleton.cs` and `DressCloth.cs` (the two of them, and how the robes swing), `DressTrails.cs` (the lines of light), `DressWorld.cs` (the place), `DressLook.cs` (shapes and colours), `DressFilm.cs` (glow), `DressHud.cs`, `DressSounds.cs`, `DressMusic.cs` and `DressAudio.cs` turn it into picture and sound
- `Art/DressCode/` + `Resources/DressCode/` — its mannequins, robes, poses, shaders and menu pictures. [How to change them](Art/DressCode/README.md)
- `Tools/DressPress/` — lets two bots fight and makes pictures of any moment, pose or move without Unity, and measures how smooth every move is: the top of `press.js` says how
- `Scenarios/SplashPage/` — Splash Page. `Sim/` is the game itself (no scene objects, 60 steps a second): `Rules.cs` (all numbers), `Game.cs` (moves, guard, who is hit), `Brain.cs` (bot), `Online.cs`. Tested in `Tests/`.
  `SplashPage.cs` ties it to the match. `Sheet.cs` draws flat shapes with dots and ink lines into one mesh, `Poses.cs` has the key drawings, `Figure.cs` (the two of them), `Marks.cs` (smears, bursts, lettering), `Place.cs` (what is behind them), `Page.cs` (which drawing when, what a move leaves behind, the camera), `PageHud.cs` (bars, moves, the panels before a Splash), `Look.cs` (colours), `Board.cs` (all of it on the screen), `SplashSounds.cs`, `SplashMusic.cs` and `SplashAudio.cs` turn it into picture and sound
- `Art/SplashPage/` + `Resources/SplashPage/` — its shader, its letters (`letters.py`, after adding one to a sound) and the menu's pictures (`menu.py`). There are no models: everything is drawn by script
- `Tools/SplashFrames/` — lets two bots fight and makes pictures of any moment or move without Unity: the top of `Frames.cs` says how
- `Scenarios/PointedOut/` — Pointed Out. `Sim/` is the game itself (no scene objects, 60 steps a second): `Rules.cs` (all numbers), `Look.cs` (the 55 colours, and what a visitor can look like), `Hall.cs` (what stands where), `Crowd.cs` (everybody, from one number), `Match.cs`, `Brain.cs` (bot, for both roles), `Online.cs`. Tested in `Tests/`.
  `PointedOut.cs` ties it to the match and `Hands.cs` turns mouse, keys and sticks into what either of them does. `Folk.cs` (the 24 kinds of visitors), `HallShape.cs` (the hall, the pointer, the hourglass), `Clay.cs` (for building meshes), `PointView.cs` (who is where on the screen, and the pointer over it), `PointEye.cs` (draws it: no objects, every kind of visitor in one go), `PointLens.cs` (the two cameras), `PointInks.cs`, `PointHud.cs`, `PointSounds.cs` and `PointAudio.cs` turn it into picture and sound
- `Resources/PointedOut/` — its shader, and the menu's pictures, which `Art/PointedOut/menu.py` makes. There are no models: everything is built by script
- `Tools/PointPress/` — lets two bots play and makes pictures of any moment, from either side, without Unity: the top of `press.js` says how
- `Scenarios/TinBull/` — Tin Bull. `Sim/` is the game itself (no scene objects, 60 steps a second): `Rules.cs` (all numbers), `Call.cs` (everything the bull can ask, and what a player has in their hands), `Match.cs` (whose turn it is, grip, seconds), `Brain.cs` (bot), `Online.cs`. Tested in `Tests/`.
  `TinBull.cs` ties it to the match. `BullView.cs` (what there is to see), `BullBeast.cs` (how it bucks), `BullRider.cs` (the two cowboys), `BullEye.cs` (the camera and the film), `BullLook.cs` (models), `BullHud.cs` and `BullPaper.cs` (dials, calls and lettering), `BullSounds.cs`, `BullMusic.cs` and `BullAudio.cs` turn it into picture and sound
- `Art/TinBull/` + `Resources/TinBull/` — its bull, people, stage, shaders and menu picture. [How to change them](Art/TinBull/README.md)
- `Tools/BullPress/` — lets two bots play and makes pictures of any moment without Unity: the top of `press.js` says how
- `Scenarios/LooseBall/` — Loose Ball. `Sim/` is the game itself (no scene objects, 60 steps a second): `Rules.cs` (all numbers), `Man.cs` (one of the ten, and what a player presses), `Game.cs` (turns, the ball, who comes after it, kicks), `Brain.cs` (bot), `Online.cs`. Tested in `Tests/`.
  `LooseBall.cs` ties it to the match. `GiantsView.cs` (what there is to see), `GiantsEye.cs` (the camera and the light), `GiantsBody.cs` (how the men move), `GiantsBall.cs` (the ball and its face), `GiantsSign.cs` (the big sign), `GiantsLook.cs` (models and materials), `GiantsHud.cs` and `GiantsPaint.cs` (plates and lettering), `GiantsSounds.cs`, `GiantsMusic.cs` and `GiantsAudio.cs` turn it into picture and sound
- `Art/LooseBall/` + `Resources/LooseBall/` — its giants, stadium, shaders and menu picture. [How to change them](Art/LooseBall/README.md)
- `Tools/GiantsPress/` — lets two bots play and makes pictures of any moment without Unity: the top of `press.js` says how
- `Scenarios/ShortCircuit/` — Short Circuit. `Sim/` is the race itself (no scene objects, 60 steps a second): `Rules.cs` (all numbers, and what the three cars can do), `Track.cs` (the three tracks and what stands on them), `Car.cs` (a car, and the cat), `Game.cs`, `Brain.cs` (bot), `Online.cs`. Tested in `Tests/`.
  `ShortCircuit.cs` ties it to the match. `RcView.cs` (what there is to see), `RcEye.cs` (the camera, which never moves), `RcCar.cs` (springs and wheels), `RcMarks.cs` (tracks and dust), `RcLook.cs` (the places' light, models), `RcHud.cs` and `RcPaper.cs` (cards and lettering), `RcSounds.cs`, `RcMusic.cs` and `RcAudio.cs` turn it into picture and sound
- `Art/ShortCircuit/` + `Resources/ShortCircuit/` — its places, cars, shaders and menu picture. [How to change them](Art/ShortCircuit/README.md)
- `Tools/RcPress/` — lets two bots race and makes pictures of any moment without Unity: the top of `press.js` says how
- `Scenarios/TheHandoff/` — The Handoff. `Sim/` is the game itself (no scene objects): `Rules.cs` (points, times, how often it comes, what they can say), `Deal.cs` (what both of them do), `Brain.cs` (bot, and what it remembers), `Scene.cs` (who stands where, the cases, the camera), `Online.cs`.
  `Handoff.cs` ties it to the match; `BridgeView.cs` (what happens), `BridgeLook.cs` (models, materials, fog), `BridgeHud.cs`, `BridgeSounds.cs` and `BridgeAudio.cs` turn it into picture and sound. The players are the kids of the living room, in their own clothes: `Core/Den/Sim/Stance.Bridge.cs` has their poses. Tested in `Tests/`.
- `Art/TheHandoff/` + `Resources/TheHandoff/` — its bridge, briefcase, moth and pictures, made in Blender by script, and their shaders. [How to change them](Art/TheHandoff/README.md)
- `Tools/HandoffPoses/` — writes the players' poses down for those pictures
- `Tools/CardPress/` — makes a web page of every game's window between rounds, with the game's own code and without Unity, to look at and comment on
- `Core/Make.cs` — helpers to build worlds from primitives (swap in real art later)

## Tune the spin-outs
All in `Scenarios/ApexRush/Sim/Car.cs`, near the top:
- `TyreGrip`, `Downforce` — more = cars are harder to push around
- `Unsettle` — how much grip a shove costs the end of the car it hits; `Settle` — how quickly it comes back
- `SlideGrip` — grip left once a tyre is sliding; lower = slides are harder to catch
- `Inertia` — higher = cars turn round more slowly
- `RamTwist` — how much running into the back of a car turns *you*; 0 = not at all, 1 = as much as them
- `Caster`, `SwingAssist` — how much the car helps you catch a slide

## Tune the drifting
All in `Scenarios/ApexRush/Sim/Drift.cs`, near the top:
- `ChargeAt` — seconds of drifting each slingshot takes; `SlingTime`, `SlingKick` — how strong each one is
- `DriftAngle`, `AngleByHand` — how far the tail hangs out, and how much steering changes it
- `MoveIn`, `MoveOut` — how fast steering moves the car across the road
- `DriftDrag` — speed a drift costs; `DriftGrip` — lower = running wide sooner

## Tune the power-ups and side lanes
All in `Scenarios/ApexRush/Sim/`:
- `Items.cs` — how many you can store (`Slots`; the display is laid out for three), how long each one lasts (top of `Items`), where the boxes are (`Layout`), the odds (`Draw`), what a hit costs (`Blast`, `Pulse`)
- `Wormholes.cs` — how long the tunnel takes (`InsideTime`), how far ahead of the car in front it comes out (`Ahead`), and how fast (`LeaveSpeed`)
- `Layout.cs` — the tracks: their road, jumps, boost pads and hour, and the side lanes: where each leaves and rejoins, how far it swings out, how high it climbs, its jump

## Tune the grapple in Sumo Ring
At the top of `Scenarios/SumoRing/SumoGrapple.cs`:
- `Learn`, `FirstBeat`, `NextBeat` — seconds to choose: at the start of a round's first grapple, at the start of the others, and for each pick after that
- `Reveal` — how long both see what they did
- `Gain`, `PlantLead`, `GiantLead` — what a won pick is worth, and the head starts

## Tune how Sumo Ring looks
All in `Scenarios/SumoRing/`:
- `SumoEye.cs` — `first`, `last`: where the camera is while the ring is large and once it's small; `Happen()`: how much it shakes
- `SumoMarks.cs` — `Players`: the red and the blue; `Happen()`: what flies about when
- `SumoScene.cs` — `places`: the boats and drifting lanterns
- `Sim/SumoFigure.cs` — one method per pose; `Large`: how big they look (the balls they stand for stay as they are)

## Tune the siege
All in `Scenarios/CastleSiege/Sim/Rules.cs`:
- `Truce`, `Length`, `Rush` — how long you build in peace, how long it lasts, and when it speeds up
- `StartGold`, `Income`, `MintIncome` — more = bigger castles
- `Timber`, `Stone` — price, weight, health, and how much pulling, pushing and bending each one takes before it breaks
- `specs`, `shots`, `troops` — price, health, reload time and damage of everything else
- `KingHealth`, `KingFall` — how much he takes, and what a fall costs him

## Tune Skysunder
All in `Scenarios/Skysunder/Sim/Rules.cs`. Times are in frames, 60 a second:
- `Health`, `Natures` — how much they take, and what sets the two apart (`Hurts`, `Speed`, bolts)
- `FormHurts`, `FormSpeed` — how much stronger and faster each form is
- `FlyPush`, `FlyStop` — how soon they get going, and how soon they stop; less = more of a glide
- `Early` — how long a button pressed too early still counts
- `SurgeRegen`, `SurgeGather`, `SurgeDealt`, `SurgeTaken` — how fast the gold bar fills; more = forms come sooner
- `Tap`, `TapOn` — how soon Melee has to be let go of for a light blow, at first and in the middle of a combo; held for longer it's a Smash
- `Steep`, `Steepest` — how far above or below their rival a fighter (and the camera) stops turning to them
- `ParryWindow`, `CounterFrom`, `SuperWindow` — how exact a guard at the last moment, a slip away or a Super Counter has to be
- `SenseDrain`, `SenseBlow`, `SenseBeam`, `RevengeCost` — what Perception and a Revenge Counter cost
- `EruptDamage`, `SwirlDamage`, `SwirlBurst`, `ClashDamage` — finales and beam locks
- `ClashReady`, `ClashTime`, `ClashPush` — locked beams: when hammering starts to count, how long it can last, and what a press is worth
- `HolePull`, `StarKi`, `StarBurn`, `GateBehind`, `BounceCost` — what is special about some stages
- `StoneDamage`, `GroundDamage` — through a stone, or against one that holds

A stage is one function in `Stages.cs`; to add one, write another, raise `Count` and give it a line in `Of`.

## Tune Masquerade
In `Scenarios/Masquerade/Sim/Rules.cs`:
- `Guests`, `StayToTheEnd`, `FirstLeaves` — how big the crowd is, how small it gets, and when it starts to shrink
- `LieLow` — seconds between errands; less = rushing pays off more
- `ChimeSoon`, `ChimeLate` — how long after an errand the chime comes; later = harder to tell who it was
- `DrawTime`, `Range` — how much warning a pistol gives, and how far it reaches

In `Mingler.cs`, `Wander` sets where guests go and how long they stay, `Steer` how they walk. In `Brain.cs`, the `By(easy, hard)` pairs set how much the bot notices and how sure it wants to be.

## Tune Rainbow's End
In `Scenarios/RainbowsEnd/Sim/Rules.cs`:
- `Upright`, `Damping` — how firmly the sack is held; less = it swings more and spills more
- `Accel`, `Brake`, `TurnBack` — how hard you start, stop and turn; more = more spilled
- `Coins`, `FlagCoins`, `FallToll`, `FirstBonus`, `LastCall` — how much gold there is, what a flag gives, what a fall costs, and what being first is worth
- `LogSide`, `LogGrip` — how well you keep your feet on the rolling log
- `Run`, `Hugging` — speed, and speed while holding tight
- `Apart` — how far the two courses are apart

`Course.cs` lays out the course; after changing it, see [Art/RainbowsEnd](Art/RainbowsEnd/README.md).

## Tune Tightrope
All in `Scenarios/Tightrope/Sim/Rules.cs`:
- `Push`, `LatePush`, `Shove` — how hard a hit tips you at first and near the end, and how far back it sends you
- `SwingSway`, `MissSway`, `StepSway` — how much your own swings, misses and steps rock you
- `Gravity`, `Effort`, `FallAt` — how fast you tip over, how hard your keys pull you back, and how far is too far
- `Contact`, `SwingTime`, `Reach` — how long a swing takes to land, how long until the next one, and how far it gets
- `ClashFrom`, `ClashReach` — how easy it is to stop a swing with one of your own
- `GuardUp`, `GuardLean`, `GuardWalk`, `GuardLeaks` — how long a block takes to get up, how hard it tips you while you hold it, how fast you walk with it, and how much of a hit gets through
- `Gale`, `GaleFrom` — how strong the wind gets, and after how many seconds it starts

## Tune Broadside
In `Scenarios/Broadside/Sim/Rules.cs`:
- `Leak`, `Bucket`, `DipTime` — how fast a hole floods a ship, and how much a sailor can throw out
- `ReloadTime`, `ShotSpeed`, `Gravity` — how often you can shoot, and how far shots drop
- `Heave`, `HeaveRate`, `HeaveRest` — how much each click speeds up loading, the most that clicking can add, and how long clicks don't shoot after it
- `Run` — how fast a sailor switches between the wheel and the guns
- `TopSpeed`, `TurnRate`, `FloodDrag` — how a ship sails, and how much water slows it
- `SquallAt`, `SquallLeak`, `SquallSlop` — when the squall comes and how hard

## Tune Thin Ice
All in `Scenarios/ThinIce/Sim/Rules.cs`:
- `SlowBeat`, `FastBeat`, `BendBeat` — seconds between pushes standing still and at full speed, and how much quicker in a bend
- `Perfect`, `Good` — how far off the beat a push may be; more = easier. The circles on screen grow along
- `Drive`, `Wind` — how hard a push drives, and what holds a skater back at speed
- `FlowWorth`, `MostFlow` — how much a streak adds
- `BurstDrive`, `BurstTime`, `Breath` — how hard and how long a sprint drives, and how long after it a new streak has to wait. `Together` is how far apart the two pushes may be
- `Shelter`, `ChaseEach`, `ChaseMost` — how much easier it is behind; 0 = every skater for themselves
- `CrackKeeps`, `CrackTime` — what breaking through costs

Where the ice is thin is in `Course.cs`. In `Brain.cs`, the `By(easy, hard)` pairs set how well the bot keeps time.

## Tune Ace High
All in `Scenarios/AceHigh/Sim/Rules.cs`:
- `Goal`, `Seconds`, `Health` — how long a match and a plane last
- `Cruise`, `Boosted`, `Braked`, `Pitch`, `Yaw`, `BrakeTurn` — how fast planes fly and turn
- `Magnet`, `MagnetPull`, `GunDamage`, `HeatUp` — how much bullets help you aim, what they do, and how soon the guns jam
- `RocketDamage`, `RocketTurn`, `LockTime`, `RocketEvery` — how dangerous rockets are, and how many you get
- `RollTime`, `RollEvery` — how long a barrel roll protects you, and how often
- `FlareEvery`, `FlareFor` — how long flares take to come back, and how long they burn
- `SupplyEvery`, `Repair`, `HotFor` — balloons

In `Brain.cs`, the bot's skill sets how well it aims, how soon it rolls and how often it fires.

## Tune Dumpster Dive
All in `Scenarios/DumpsterDive/Sim/Rules.cs`:
- `Bananas`, `ToWin`, `Seconds`, `Hints` — how many there are, how many win, how long a match lasts and when every banana is marked
- `Walk`, `Run`, `LoadSlow`, `WeightSlow` — how fast divers are, and how much rubbish round the legs or in the hands slows them
- `ThrowSpeed`, `ThrowWeight`, `ChargeTime` — how far things fly, and how long aiming takes
- `HitPer`, `HitMost`, `BalanceBack`, `FloorTime` — how easily people fall over, and how long they stay down
- `PunchArm`, `PunchLeg`, `HoldArm` — how many punches it takes to make somebody drop something or stumble
- `HeldSlow`, `GripPunched`, `GripFights`, `GripTires` — how much being held slows you, and what makes a grip give way

How heavy each thing is stands in `Junk.cs`. In `Brain.cs`, the `By(easy, hard)` pairs set how well the bot plays.

## Tune Dead Air
All in `Scenarios/DeadAir/Sim/Rules.cs`:
- `SweepSeconds` — how old the dot gets: longer helps the intruder
- `HatchTime`, `DoorTime`, `VentTime` — how long cranking and forcing take
- `PowerGain`, `ShutDrain` and the `...Cost`s — what the operator can afford
- `KlaxonTime`, `BlowTime`, `Pull`, `GripTime` — how much warning an airlock gives, how hard it pulls, how long the boots hold
- `SteamHurt`, `CrushHurt`, `ChokeHurt`, `Health` — how deadly the ship is

The rooms, doors and airlocks are in `Ship.cs`. After changing them the ship has to be made again: see `Art/DeadAir/README.md`.

## Tune Blockfall
All in `Scenarios/Blockfall/Sim/Rules.cs`:
- `LevelTime`, `Quickest`, `Beat` — how often it gets faster, and how fast the blocks fall at each level
- `Every`, `EveryLess`, `EveryLeast` — how many pieces come
- `Hunters`, `Builders`, `Commit` — how many go for the players, how many fill rows, and how early they make up their minds
- `Run`, `Jump`, `Reach`, `KickUp`, `DashSpeed`, `DashEvery` — how people move
- `ShoveOut`, `ShoveUp`, `ShoveReach`, `ShoveEvery` — how hard and how often people shove
- `Nudge` — how much of somebody a block has to catch to flatten them
- `Hide`, `Kicks`, `GoldEvery` — how long a roof holds, how many kicks break a block, how often a gold block turns up

In `Brain.cs`, the `By(easy, hard)` pairs set how well the bot plays.

## Tune The Monologue
All in `Scenarios/TheMonologue/Sim/Rules.cs`:
- `Seconds` — how long until help arrives
- `Pace`, `Leap`, `SlideTime`, `TubeTime` — how fast the hero runs, jumps, slides and gets up a floor
- `GetUp`, `Flat`, `Hot`, `Thrown`, `Safe` — what each mistake costs, and how long nothing can hurt him after
- `Shove` — how hard a henchman's rifle butt throws him back
- `Warn`, `Strike`, `Rest` — how long each trap warns, lasts and takes to be ready again
- `Chance`, `CoolRest`, `Fluster` — how long you have for a one-liner, how often you get one, and how long it throws the villain
- `Roll`, `RollMost` — how much quicker the speech goes when he doesn't stop

What they say is in `Speech.cs`: the longer a sentence, the longer it takes. Which traps are where is in `Plan.cs`; the lair has holes to match, so change `PLAN` in `Art/TheMonologue/base.py` too and rebuild it ([how](Art/TheMonologue/README.md)).

## Tune Last Train
All in `Scenarios/LastTrain/Sim/Rules.cs`:
- `Hearts`, `Seconds` — how long a match lasts
- `PlanTime`, `FirstPlanTime` — how long you have to pick
- `Beat`, `ShotAt`, `KickAt`, `TunnelAt` — how slowly it plays out, and when in a move each thing happens
- `TurnsEach`, `Carriages` — how soon a carriage is let go, and how many there are
- `Room`, `Knock` — how far apart you start, and how far a kick sends you

Every colour is in `TrainInk.cs`; those of the bills are at the top of `TrainBills.cs`. When everything in the intro happens is at the top of `TrainIntro.cs`.

In `Brain.cs`, the bot's skill sets how often it picks at random and how often it reads you.

## Tune Ripcord
All in `Scenarios/Ripcord/Sim/Rules.cs`:
- `Spec.Of` — what each ring, tip and cord does
- `Swings`, `Tight`, `Gold` — how fast the needle is, how much waiting pays, how wide the gold is
- `LeastSpin`, `PowerSpin` — what a pull is worth: a bigger `PowerSpin` makes timing matter more and luck less
- `Fade`, `Scrape`, `Hurt` — how long a fight lasts
- `Told`, `Breath` — how long a blade does as it's told, and from one shout to the next; the lines under them — what each shout is worth
- `WakeAt` — when beasts wake; `Every` and the lines under it — how often their power can be called, and how strong it is
- `Drive`, `Rush`, `DropSpeed` — how fast blades go round, how fast they attack, and how much more from the top of the bank

How wide the arena is, how steep its bank and where its edge is open: `Sim/Ground.cs`, then `python3 export.py Canyon Volcano` in `Art/Ripcord`. The order of the cards is the order of the pictures in `Cards.png`: after adding one, see `Art/Ripcord/README.md`.

## Tune Cube Rage
All in `Scenarios/CubeRage/Sim/Rules.cs`:
- `Seconds` — the time limit
- `Lift`, `Impact`, `Free` — when the cubes are up, when they hit the table, and when you can start
- `FirstCharge`, `Charge` — seconds until the first thump, and until each one after it
- `WindUp` — how long a fist is up: the time to hold on. Online, `Grace` is how much longer the host waits at the most to hear whether the joiner did
- `TooEarly` — how long somebody who pressed too early can't hold on
- `Recover`, `Shaken` — how long hands are of no use after a thump
- `Near`, `Far`, `Narrow`, `Wide`, `Apart` — where pieces land

How well the bot plays is in `Brain.cs`. Colours are in `CubeLook.cs` and `Art/CubeRage/base.py`.

## Tune Golden Parachute
All in `Scenarios/GoldenParachute/Sim/Rules.cs`:
- `Top`, `Line`, `TooLow` — how high they jump, and where the parachute opens by itself
- `HeadStart` — how far below them the parachute is at first
- `Slow`, `Fast`, `SlowLaden`, `FastLaden`, `Glide` — how fast they fall and steer, without it and with it on
- `Catching`, `CatchingMost` — how much quicker whoever is behind falls
- `LungeSpeed`, `LungeEvery`, `RollTime`, `RollEvery` — lunging, and rolling away from it
- `FirstLunge`, `RollSoon` — how long nobody can lunge after the jump, or roll after winning the parachute (they're still clicking)
- `RollLate` — online: how late the joiner's roll may reach the host and still count
- `Fasten` — seconds for each buckle
- `TugTime`, `TugReady`, `Pull`, `Surprise`, `PerBuckle` — the tug of war: how long, how much of that is for getting ready, what a press is worth, and where it starts
- `LayerEvery`, `Spread` — how much there is in the way

How well the bot plays is in `Brain.cs`. Colours are in `ChuteLook.cs`, `ChuteAir.cs` and `Art/GoldenParachute/models.py`.

## Tune Drop Quiz
More questions go in `Resources/DropQuiz/Questions.txt`. The rest is in `Scenarios/DropQuiz/Sim/Rules.cs`:
- `Bolts`, `Dares` — how many each of you has
- `Letters`, `EachAnswer` — how fast a question is read out
- `Nobody`, `Answer`, `Dared`, `Everyone`, `Dial` — seconds for each part
- `Numbers`, `Truths`, `Quick` — how often each sort of question comes up, out of 100
- `FirstStep`, `Slowly`, `Sweep` — how the dial turns

How much the bot knows is in `Brain.cs`. Colours are in `QuizLook.cs` and `Art/DropQuiz/base.py`.

## Tune Taken
All in `Scenarios/Taken/Sim/Rules.cs`:
- `FlyDrain`, `BeamDrain`, `HeatDrain`, `CowGain` — how long the alien stays in the air
- `RoofTime`, `HideoutTime`, `TagTime`, `TrackerTimes` — how fast the beam works, and what a tracker is worth
- `WarmTime`, `WarmShows` — how long a hideout hides
- `AlienSpeed`, `SprintSpeed`, `SprintTime`, `DragSpeed` — who outruns whom
- `RayWait`, `PulseWait`, `LeapWait` — how often the alien can use what it has
- `LooseFirst`, `LooseMore` — how hard it is to break loose; `WireTime` — how long stealing the ship takes

The buildings, hideouts and fences are in `Farm.cs`. After changing them the farm has to be made again: see `Art/Taken/README.md`. In `Brains.cs`, the `By(easy, hard)` pairs set how well the bots play.

## Tune Small Town
All in `Scenarios/SmallTown/Sim/Rules.cs`:
- `Gems`, `Needed`, `Indoors`, `GemTime` — how many there are, how many win, and how long one takes to work loose
- `RunSpeed`, `SneakSpeed`, `CrackSpeed`, `DiveWait` — how quick the tiny one is
- `NoticeRun`, `NoticeSneak`, `NoticeStill`, `SpottedHold` — seconds in the open before they're spotted, and how long the giant then sees where they are
- `HintWide`, `HintTime` — how rough an idea the giant gets of where a gem was taken, and for how long
- `BurnTime`, `CoolTime` — how long the laser takes, and how long they take to cool off; `WarmTime`, `SpotSpeed` — how much warning it gives; `LaserTime`, `ChargeTime` — how long it lasts
- `GlassTime`, `GlassWait`, `Zoom`, `GlassBurn` — how long the magnifying glass can be used, how often, and what it does
- `EyeLow`, `EyeHigh`, `EyeOut`, `RiseTime` — how far the giant can lean up and out over the town
- `LiftTime` — how fast a roof comes off; `WalkSpeed` — how fast the giant gets round the table

Houses, cracks and what stands about are in `Town.cs`. After changing them the town has to be made again: see `Art/SmallTown/README.md`. In `Brains.cs`, the `By(easy, hard)` pairs set how well the bots play.

## Tune Hush
All in `Scenarios/Hush/Sim/Rules.cs`:
- `StationSeconds`, `TrainSeconds` — how long the platform and the knife fight last
- `People`, `Police` — how packed it is, and how many of them count for more
- `ReadyStill` to `MostStray` — how far shots stray, from standing and steady to running
- `Bullet`, `Lining`, `PressTime`, `Mend` — what a hit costs, how long the next one doesn't count, and what pressing on a wound does
- `ShotNear` to `Found` — how close people notice a shot, how many are enough, how long they remember, and how far one has to get from the guard they fetch
- `SeenHurry` to `BumpCost`, `Forget` — what else people notice, and how fast they forget it
- `SneakReach` to `SneakAfterRun` — the quiet kill
- `AtLeast` — the least health anybody gets on the train with
- `FirstTrain`, `TrainEvery`, `LoudFrom`, `LoudTo` — when trains come, and how long they hide the noise
- `CutHurt`, `CutTime`, `Flurry`, `ParryWindow`, `StaggerTime` and the costs in breath (`CutCost`, `BlockCost`, `SlipCost`) — the knife fight

Who rides in the carriage, and how much room is left between them, is `Carriage` in `Station.cs`. What they do there is in `HushRiders.cs`. `Tools/HushFrames` draws the train or the platform without Unity: see the top of its `Frames.cs`.

In `Brain.cs`, the `By(easy, hard)` pairs set how well the bot plays.

## Tune Moonshadow
All in `Scenarios/Moonshadow/Sim/Rules.cs`:
- `katana`, `bo`, `sai`, `heavies` — how fast each blow comes, how far it reaches, what it does, and how long it stuns
- `GuardFor`, `Parry`, `ParryStun` — how long a block lasts, how exact a parry has to be, and what it's worth
- `Shakes`, `Firm`, `MostHeld` — how many clicks end a stun, how long nothing stuns you after that, and the longest anybody is ever held
- `DodgeSafe`, `DodgeSpeed`, `DodgeCost` — how long nothing hits a dodge, how far it goes, and what it costs
- `ClashEarly`, `ClashStun`, `Feint` — how easily blows meet, what that does to both, and until when a heavy can be called off
- `FlowFor`, `FlowWind`, `HeavyPerFlow` — how long a combo stays alive, and what it adds to a heavy
- `Run`, `Dash`, `Breath`, `Jump`, `JumpAgain`, `RunUp`, `WallRunFor` — how fast and how far ninja get about
- `Creep`, `CreepSneak` — how slow everybody is until somebody has been noticed
- `SneakTap` — seconds: let go of sneak sooner and they stay down
- `Wide`, `WideFar`, `Point`, `Lose` — how exactly to click on somebody to notice them, from how close it's a blow instead, and when they've lost each other again
- `Ambush`, `KillReach`, `KillAngle`, `DropFrom` — what a sneak attack does, and when it kills
- `Recharge`, `Carried`, `Refill` — how often abilities are ready, how many tools you carry, and how soon they come back
- `PickTime`, `Reveal` — seconds to choose, and how long before the end both are shown through walls

How dark the night is: `MoonShineColor`, `MoonNight` and the two lines at the end of `MoonFalling` in `Resources/Moonshadow/Moon.cginc`.

Houses, lanterns and props are in `VillageLake.cs` and so on. After moving any, see [Art/Moonshadow](Art/Moonshadow/README.md). Which village comes up is picked in `Moonshadow.cs` (`Anywhere`).

## Tune Flesh Wound
All in `Scenarios/FleshWound/Sim/Rules.cs`:
- `Pace` — how fast the fight runs next to real time
- `Falls`, `MostBouts`, `Seconds` — how long a match lasts
- `Blade`, `Weight`, `Swing`, `Push`, `Twist` — the sword, and how strongly arms swing it
- `Cut...`, `Thrust...` — how hard skin, flesh and bone are to get through
- `Walk`, `Back`, `LungeSpeed`, `LungeTime`, `LungeWait` — footwork
- `Breath`, `BreathBack`, `LungeCost` — how soon somebody tires
- `Grip...`, `Flick...` — how hard a stuck blade is held, and what a flick of the mouse does
- `Shield...` — how big it is, what it costs to hold up
- `Knee`, `Elbow` — what it takes to break them
- `Part.All` — every bone, organ, tendon and artery: where it is, how big, and what losing it does
- `Bones.Bends` — how far each joint goes

In `Brain.cs`, `Level.All` sets how well the easy, medium and hard bots play. Hands on a mouse: `PerDegree` in `FleshWound.cs`.

## Tune Redline
What there is to play is written out in `Scenarios/Redline/Sim/Chart.cs`, bar by bar: `S` is a shift, `x` a tap. `tempos` is how fast each run is. The song follows by itself.

The rest is in `Scenarios/Redline/Sim/Rules.cs`:
- `ToWin`, `MostRuns`, `Length` — how many runs win a match, how many there can be, and how long the strip is (`StripLook.cs` and `Strip.cginc` have to know as well)
- `Perfect`, `Good`, `ShiftPerfect`, `ShiftGood` — how close to the beat counts
- `Tap...`, `Gear...`, `GrooveAtStart` — what a hit or a miss does to the engine's power
- `Flat`, `Pull`, `Braking` — how much that power matters, how hard each gear pulls, and what being out of revs costs
- `Boost`, `BoostTime` — what a perfect shift is worth
- `Penalty` — what a red light costs

In `Brain.cs`, every `By(easy, hard)` is something that makes a bot worse or better. What stands along the strip is in `Art/Redline/world.py`.

## Tune You're Welcome
All in `Scenarios/YoureWelcome/Sim/Rules.cs`:
- `Seconds`, `RushAt`, `RushMice`, `OvertimeSeconds` — how long it lasts, and the rush at the end
- `Worth`, `Many`, `Back` — what everything is worth, how many there are, and how soon another one turns up
- `RunSpeed`, `SneakSpeed`, `Burden`, `ZoomTime`, `WetTime` — how fast a cat is, also with something in its mouth
- `WindTime`, `PounceLow`, `PounceFar`, `Assist`, `Grab` — how far a pounce goes, and how forgiving it is
- `Swat...`, `Tackle...`, `Dazed` — how easy it is to steal, and how long what was dropped lies there
- `Loud...`, `Ears`, `Nerves`, `GrassQuiet` — how easily prey is scared
- `GiveReach`, `CallTime`, `MeowWait`, `ChoreTime` — the owner

The garden is in `Garden.cs`. After moving something in it, see [Art/YoureWelcome](Art/YoureWelcome/README.md). In `Brain.cs`, the `By(easy, hard)` pairs set how well the bot plays.

## Tune Updraft
All in `Scenarios/Updraft/Sim/Rules.cs`:
- `FoldSeconds`, `ThrowSeconds`, `FlySeconds` — how long each part lasts
- `PerMetre`, `PerSecond`, `RoofPoints`, `Marked`, `Ring`, `Loop`, `Roll`, `Shave`, `PerClimb` — what counts, and how much
- `Calm`, `Breeze`, `RoughLee`, `RoughOpen` — how hard it blows, and how rough it is behind houses and in the open
- `WarmRise`, `WarmWide` — the warm air over dark roofs
- `WindUp`, `Steady`, `Shaky`, `Softest`, `Hardest` — throwing
- `Gusts`, `GustRefill`, `GustSeconds`, `GustGap` — how many gusts a player has, how soon they come back, and how long one blows
- `GustSide`, `GustLift`, `GustSink`, `GustLean` — how hard they blow to the side, up and down, and how far a plane turns
- `Big`, `Pace` — how much larger and faster than real paper everything is

What each step of a setting means is in `Design.cs`. In `Brain.cs`, the skill sets how well the bot folds, aims and blows.

Only for the eye, not for how it flies: `FlapMore`, `TiltMore`, `FinMore` in `FoldPlane.cs` (how much stronger a setting is drawn than it is), and in `FoldView.cs` `Larger` (the size of the planes) and `Shows` (how one is held for each setting).

## Tune Buzz Off
All in `Scenarios/BuzzOff/Sim/Rules.cs`:
- `Laps`, `TimeLimit` — how long a race lasts
- `Cruise`, `Boosted`, `Braked`, `SpeedUp`, `Dive` — how fast drones are
- `Swing`, `SwingWide`, `Lift`, `BrakeTurn`, `BoostTurn` — how far the stick turns a drone away from the course, where it's tight and where there's room
- `Follow`, `Yaw`, `Pitch`, `Answer`, `Grip` — how quickly it gets there, and how much it slides
- `Home`, `Edge` — how hard it comes back to the line while you let go, and when it's about to get lost
- `BoostUse`, `HoopCharge`, `ShaveCharge`, `ShaveNear` — what boost costs, and what earns it back
- `TowSteal`, `TowSpeed`, `ChaseMost` — how much it helps to be behind
- `CrashAt`, `ScrapeCosts`, `TumbleTime`, `HoldTime`, `SetBack` — what counts as a crash, and what it costs

How often the train, the toast and the cat come is in `Things.cs`; what moves on the other maps is in `Garden.cs`, `Arcade.cs` and `Garage.cs`. Each map's way round and hoops are in its own file: after moving any, see [Art/BuzzOff](Art/BuzzOff/README.md). `Tools/BuzzPress` draws the race without Unity: see the top of `press.js`.

## Tune Stopgap
All in `Scenarios/Stopgap/Sim/Rules.cs`, unless it says otherwise:
- `Seconds` — how long a round takes
- `Walk`, `Run`, `JumpSpeed` — how they get about. A running jump must stay shorter than the narrowest gap (`Gaps` in `Canyon.cs`)
- `HalfPace`, `Grip`, `Wrist` — what weight does to whoever carries it, and how strong their arms are
- `Lap`, `FromEdge`, `AimOff`, `LayTime` — how much of a bridge has to lie on each side, from how far away and how far off it can be laid, and how fast it slides into place
- `ThrowPush`, `ThrowMost`, `ShoveFoe` — throwing and shoving
- `ReelFrom`, `ReelMost`, `DropFrom` — what it takes to stagger somebody, and to make them drop things
- `Tape`, `TapeMost`, `MostTaped` — strips at the start and at most, and how many things make one bridge. How much a strip holds: `Weld` in `Joints.cs`
- `FirstDrop`, `DropEvery` — the plane
- In `Junk.cs`: weight, grip, shape, how often it turns up (`Often`), how long a plank or ladder lasts under your feet (`Life`), how far it bounces you (`Spring`), and which way up it goes in a bridge (`Roll`, `Deck`)
- In `Canyon.cs`: how wide the gaps are (`Gaps`), and what lies about at the start (`Strewn`)

In `Brain.cs`, every `By(easy, hard)` makes a bot worse or better.

## Tune Floor War
All in `Scenarios/FloorWar/Sim/Rules.cs`; metres are the living room's:
- `Seconds`, `ToWin` — how long a war lasts, and how many points win it
- `TakeTime`, `TakeMore` — how long it takes to take a spot, and what more soldiers there are worth
- `Reserve`, `RefillEvery`, `RefillNear`, `Regroup` — the shoebox
- `Speed`, `Range`, `Reload`, `RifleHit`, `Rocket...`, `Ambush` — the three squads, in the order rifles, bazookas, crawlers
- `BehindCover`, `Lying`, `Running`, `OnTheRun` — how much harder it is to hit someone, or to hit while running
- `Recharge`, `Grenade...`, `Barrage...`, `Mine...` — the specials
- `Mom...`, `Beam`, `BeamSpeed`, `Grace`, `InBox` — how much warning she gives, how long she looks, and how long the toy box keeps a squad
- `Dog...`, `Vacuum...`, `Lamp...`, `MeltTime` — the rest of the household
- `Train...` — how long the train waits, warns and how fast it goes
- `Water...`, `WashTime` — the sprinkler, and how long a soldier stands it

When who comes in is in `War.House.cs`, when the train goes and the sprinkler starts in `War.Yard.cs`, and what stands where in `Map.cs`. `played` in there says which places a match can be in: the living room, with the vacuum cleaner and the lamp, is still built but left out. In `General.cs`, every `BySkill(easy, hard)` makes a bot worse or better.

## Tune The Floor Is Lava
All in `Scenarios/TheFloorIsLava/Sim/Rules.cs`:
- `Run`, `Jump`, `Gravity`, `AirAccel` — how fast and how far kids get; the longest gaps are made for these, so the tests check that the course can still be finished
- `Coyote`, `JumpBuffer`, `Reach` — how forgiving jumps and ledges are
- `BurnTime`, `Ghost` — what the lava costs, and how long nothing can hurt you afterwards
- `CatchUp`, `Behind` — how much faster whoever is far behind runs
- `SinkTime`, `CushionLasts` — how long things that float carry you
- `Geyser...`, `Burner...` — how often geysers and hotplates go off
- `Shove...`, `Throw`, `Cushion...` — what hands do to a rival

The rooms and furniture are in `House.cs`. After moving any, the house has to be made again: see [Art/TheFloorIsLava](Art/TheFloorIsLava/README.md). In `Brain.cs`, the `By(easy, hard)` pairs set how well the bot plays.

## Tune Getaway
All in `Scenarios/Getaway/Sim/Rules.cs`:
- `Seconds`, `Bags`, `HeadStart` — how long the cop has to stop them, how many bags the robber needs, and how much later the cop starts
- `LoadTime`, `LoadReach`, `LoadSlow` — how long and how slowly to stop in a ring
- `BustTime`, `BustReach`, `BustSpeed` — the arrest
- `RamHurt`, `WallHurt`, `TrafficHurt`, `HurtMost` — damage
- `CopRest`, `RobberRest`, `CopStart`, `RobberStart` — how long each ability takes to come back, and how long until the first
- `Spike…`, `Flat…`, `Block…`, `Heli…`, `Oil…`, `Smoke…`, `Disguise…` — what each ability does
- `SeeFar`, `LoseTime`, `TipEvery` — how far the cop sees, and how often somebody rings in
- `Traffic` — how many other cars there are

How the cars drive is at the top of `Car.cs`. In `Brains.cs`, every `Mathf.Lerp(easy, hard, Skill)` makes a bot worse or better. The streets are in `City.cs`; after changing them the city has to be made again: see `Art/Getaway/README.md`.

## Tune Claim Jumpers
All in `Scenarios/ClaimJumpers/Sim/Rules.cs`:
- `Goal`, `Seconds`, `RushAt` — how much ore wins, how long a match lasts, and when the big nugget comes
- `Worth`, `Mass`, `Hard`, `Stock`, `Regrow` — what each ore is worth and weighs, how long it takes to cut out, and how much a vein holds
- `Push`, `BoostPush`, `Drag`, `BoostUse`, `FuelBack` — how you fly
- `Most`, `TowDrag`, `Snag`, `Pull`, `PullReach` — the line, and how loose ore gets onto it
- `LineTime`, `SuitTime`, `HatchTime` — how long the cutter needs on a line, a suit and a silo
- `DazedFor`, `SafeFor` — how long somebody is knocked out, and safe afterwards
- `Charges`, `ChargeEvery`, `Fuse`, `Blast`, `JamFor`, `JamLoss` — charges, and what they do to a ship
- `Spill`, `HatchEvery` — how much a burnt silo loses, and how often it can be robbed

Where the asteroids are and how they turn is in `Field.cs`. In `Brain.cs`, the bot's skill sets how well it aims and how much mischief it gets up to.

## Tune Express Lane
All in `Scenarios/ExpressLane/Sim/Rules.cs`:
- `Seconds`, `Items` — how long a round lasts, and how long the lists are (12 at most: one from each department)
- `Reach`, `Toss` — how near a shelf you have to be, and how long each thing takes
- `Scan` — seconds a beep at the register
- `Push`, `Turn`, `Grip` — the cart; `Ride`, `RideTurn`, `RideGrip` — with you on it
- `Tiring`, `Resting`, `Breath` — how long you can ride, and how soon again
- `Ram`, `Shelf`, `RamMore`, `MostSpilled` — how hard a crash has to be, and what it costs
- `Silly`, `Safe` — how long it knocks you out, and how long nothing more falls out
- `SweptAfter` — how long things stay on the floor

In `Brain.cs`, the `By(easy, hard)` pairs set how well the bot shops. Goods and departments are in `Goods.cs` and `Art/ExpressLane/goods.py`, in the same order.

## Tune Probable Cause
All in `Scenarios/ProbableCause/Sim/Rules.cs`:
- `HideSeconds`, `StopSeconds`, `LookSeconds` — how long each part lasts
- `Pieces` — how much there is; each needs a place in `Car.Loose`
- `Holds` in `Car.Spots` — how many go into a hiding spot; each needs a place in `CauseWagon.others`
- `TakeTime`, `OutAgain`, `ThrowTime` — how fast the driver's hands are
- `Seen…`, `SureTime`, `SureFades`, `Cone`, `SightRange`, `GlimpseWorth` — how plain a piece is to see, how long until the officer is sure and how fast they forget, how wide they see (the torch follows), and what a glimpse is worth
- `Questions`, `AnswerTime`, `StallTime`, `PapersAfter`, `PapersTime` — the talk
- `SlapWait`, `SlapShaves`, `PressWait`, `LookTheres`, `LookAwayTime` — both players' tricks
- `NoiseWorth`, `HonkWorth`, `SplashWorth`, `SuspicionCools` — what makes the officer suspicious, and how fast that passes
- `FirstTrouble`, `TroubleLeast`, `TroubleMost`, `Warning`, `CarBlinds`, `TruckBlinds`, `CallLength` — how often something comes up, how early there are signs of it, and how long it takes
- `LooksWith`, `SearchEasy`, `SearchHard`, `Askew`, `Decoys` — a look after a lie
- `BeatSlow`, `BeatFast`, `BeatWindow`, `NerveHit`, `NerveMiss` — the driver's heart

Questions, answers and excuses are at the bottom of the same file. How long each spot takes, how loud it is and how much fits is in `Car.cs`; if you move one, the car has to be made again: see `Art/ProbableCause/README.md`. In `Brains.cs`, the `By(easy, hard)` pairs set how good the bots are; `Slow` is how much slower than a computer the driver's hands are.

**To change how a hand moves,** find what it's doing in `DriverHand` or `OfficerHand` in `CausePose.cs`. Each line returns a `Want`: where the hand goes, which way the fingers and the back of the hand point, one of the `Grasp` shapes, and how fast it gets there. To see it without Unity, use `Tools/CauseFrames` (see the top of its `Frames.cs`).

**The colours** are the inks at the top of `Cause.cginc`; the HUD has the same ones at the top of `CausePrint.cs`.

## Tune Loose Ends
All in `Scenarios/LooseEnds/Sim/Rules.cs`:
- `Seconds`, `Burns` — how long a round lasts, and when the engines fire
- `Warn`, `BurnFor`, `Thrust` — how long the warning is, how long they burn, and how hard
- `Strap`, `Undo`, `Straps` — seconds a strap, for an item, a plug and a bag; to undo your rival's; and the most a job can have
- `Alarm` — how soon you hear that somebody is at your straps
- `Pull`, `Fast`, `Kick`, `Air` — floating about
- `Reach`, `Quick` — how near you have to be, and how short a click takes a thing out again instead of strapping it down
- `Throw`, `Recoil`, `Lag` — for an item, a plug and a bag: how hard it's thrown and how hard it shoves you back; and how much a bag slows you down
- `Shove`, `Hurts`, `Dazes`, `Peace` — getting in each other's way
- `Room`, `All`, `Last` — how long the inspection takes

The words are in `Labels.cs` and `Art/LooseEnds/labels.py`, in the same order: each two in a row are easily mixed up. How often the bot misreads one goes by its skill, in `Brain.cs`.

## Tune Ricochet
All in `Scenarios/Ricochet/Sim/Rules.cs`:
- `Lights`, `Seconds`, `Overtime` — how many hits it takes, how long a round lasts, and how long the next-hit-wins part does
- `RushLeft`, `RushSpeed`, `Balls`, `MostBalls` — when it speeds up, by how much, and how many balls there are before and after
- `Slow`, `Fast`, `Fastest`, `WindUp` — how fast a throw is, and how long until it's at full power
- `Bounces`, `MoreBounces`, `Livelier` — how many walls a ball takes, and how much faster each makes it
- `Keep`, `Lie` — how long you can keep a ball from your rival
- `Balance`, `LeanSpring` — how long you can bend, and how quickly
- `DiveFar`, `SlideFar`, `FlipFar`, `HopHigh` (and the `…For`) — how far the moving dodges go, and how long they take
- `Catch`, `Reach`, `Rest` — the moment for a catch, how near the ball has to be, and the wait after a miss
- `Hot` — how long a caught ball flies at full power
- `DownFor`, `SafeFor` — how long a hit puts you down, and how long you're safe afterwards
- `Help`, `HelpNear` — how much a near miss is bent towards your rival

In `Brain.cs`, the bot's skill sets how well it aims, how soon it sees a ball coming and how often it dares to catch.

## Tune Small Gods
All in `Scenarios/SmallGods/Sim/Rules.cs`:
- `Seconds`, `Finale` — how long a round lasts, and what you see after it
- `Green`, `Harsh`, `Drift`, `Sun`, `Rain`, `Wide` — the weather: what people like, how fast land goes off by itself, and how fast and how far round you change it
- `Room`, `Birth`, `Death`, `Pioneers`, `Again` — people
- `Toil`, `Ages` — how fast they get to a rocket, and when their houses change
- `Pray`, `Alone`, `Start` — faith
- `MeteorCosts`, `IceCosts`, `BadCosts`, `GoodCosts`, `Breath`, `Whisper`, `Rest` — miracles, and how long you hold one
- `Flight`, `Return`, `Catch` — meteors, and how well you have to aim to catch one
- `Smash`, `Loss`, `Topple`, `Ice`, `Bad`, `Immune`, `Good` — what miracles do
- `Count`, `Aborted`, `Despair` — the rocket

The bad ideas and the planets' names are in `Words.cs`; what the tiny people say is at the bottom of `GodsView.cs`. How big the pixels are and how worn the tape is: `GodsFilm.cs`.

## Tune Say Cheese
All in `Scenarios/SayCheese/Sim/Rules.cs`:
- `List`, `ToWin` — how many are on the shared list, and how many win
- `Seconds`, `Extra` — how long a round is, and how long the next photo decides when it's level
- `Wait`, `Shutter` — how long before you can take another photo, after a wrong one and after any other
- `Quiet`, `SpotFrom`, `SpotTo`, `Closing` — when the loudspeakers help, and how fast the spotlight closes in
- `Nearest`, `Furthest`, `Apart` — where those on the list stand
- `Decoys` — how many others wear two costumes in one as well. More make it harder
- `Behind` — how close people walk behind each other. How fast is `Speeds` in `Walks.cs`, and how much the others turn is `Turn` in `Life.cs`
- `Aside`, `Down`, `Up`, `Tall` — how far you can look from the balcony
- `PhoneTall`, `ZoomFrom`, `ZoomTo` — how much the phone shows, and its zoom
- `Big`, `Slack` — how big somebody has to be in the picture, and how near its middle

How long the bot takes is in `Brain.cs`. The costumes are in `Art/SayCheese/folk.py`, and the hall in `Art/SayCheese/hall.py`.

## Tune Eye Spy
All in `Scenarios/EyeSpy/Sim/Rules.cs`:
- `List`, `ToWin` — how many things to share, and how many win. The list has room for nine
- `Around` — how many things lie on the island. More hide each other better
- `Seconds`, `Extra` — how long a round lasts, and how long the next find can take when you're level
- `Wait` — how long a wrong pick costs you
- `Quiet`, `RingFrom`, `RingTo`, `Closing` — when the ring comes to help, and how it closes in
- `FewestSides`, `MostSides`, `Apart` — how well hidden the things on the list are, and how far from each other
- `Spin`, `Tip`, `Near`, `Slack` — turning, tilting, looking closely, and how far beside a thing still counts

How long the bot takes is in `Brain.cs`. What there is to find is in `Art/EyeSpy/things.py`, and the island in `Art/EyeSpy/island.py`.

## Tune Sold Separately
All in `Scenarios/SoldSeparately/Sim/Rules.cs`:
- `Turns`, `Darts`, `TurnFor` — turns each, darts in a turn, and how long a turn lasts at most
- `TieTurns`, `TieDarts` — how many short turns there are when it's level, and with how many darts
- `HandFor`, `TossAt`, `TossFor`, `LoadAt`, `LoadEach` — the break between two turns, while the blaster flies over and is loaded
- `Speed`, `Gap` — how fast a dart is, and how fast you can click
- `Squeeze`, `Quick`, `Rest` — how long before a dart leaves the mark goes red: for the first one, and within a burst
- `KickUp`, `KickAside`, `KickBack`, `Swing` — how far a burst goes wide, and how fast the blaster follows the mouse
- `Run`, `Waddle`, `DownFor`, `UpFor` — how fast they walk, walk ducking, get down and get up again
- `LeanSpring` — how quickly you lean, and come up again
- `DiveFar`, `SlideFar`, `FlipFar` (and the `…For`) — how far the moving dodges go, and how long they take
- `SkidFor`, `SkidFar` — the slide to one side: how long it takes, and how far it goes
- `DiveRoom`, `SkidRoom` — how much room to the edge of the mat a dive and that slide need
- `Again`, `Early` — the pause between two of them, and how early a tap for the next one counts
- `SlowEvery`, `Close` — how often time slows down for a near miss, and how near that is
- `Sting`, `FlungFor`, `CaughtFor` — how long a hit shows, and how long the arms go on after a throw and a catch
- `ToyAfter`, `ToyAgain`, `ToySpots`, `ToySize` — when the toys come up, where, and how easy they are to hit
- `FanShots`, `FanWide`, `MoreDarts`, `MoreTime`, `DoubleHit`, `WetFor`, `WetPush`, `WetRun`, `MostLids` — what the power-ups do

In `Brain.cs`, the bot's skill sets how well it aims, how often it goes for a toy, how soon it sees a dart coming and how often it leans the wrong way.

## Tune Pushover
All in `Scenarios/Pushover/Sim/Rules.cs`:
- `Seconds`, `RushLeft`, `RushCharge`, `RushRough` — how long a round lasts, when the table is waxed, and what that does
- `OnTable`, `InTray`, `Poor`, `Alms` — how many coins there are, and when you're given some
- `CoinRub`, `TableRub`, `Bounce`, `Gravity` — how coins slide. More rub keeps a push from going far
- `StatueMass`, `StatueRub`, `StatueDrag` — how hard the statue is to move, and to keep moving
- `ShotEvery`, `ShotSpeed` — your stream of coins
- `Ram…` — how wide, far and fast it goes. `RamGentle` and `RamShove` are what it does to the statue itself, `RamLoad` how much a pile slows it down
- `GateStay`, `MagnetPull`, `MagnetStay`, `TiltPull`, `TiltStay`, `BigMass`, `BigSpeed`, `BigCost` — the other tools
- `Charge` — how long each takes to be ready again

If you change the size of the table, the ram, the gate or the statue, the models have to be made again: see `Art/Pushover/README.md`. In `Brain.cs`, the `By(easy, hard)` pairs set how good the bot is.

## Tune Again
All in `Scenarios/Again/Sim/Rules.cs`:
- `Loop`, `Loops`, `Rewind`, `Finale` — how long a loop is and how many there are, how long the film runs back, and what you see after the end. The bars of the music are as long as a loop: see `LoopsMusic` in `LoopsSounds.cs`
- `Speed`, `Accel`, `Adrift` — running, and moving without gravity
- `Lunge`, `LungeSpeed`, `ShoveWait`, `Reach`, `Broad`, `Down`, `Safe`, `Knock` — shoving
- `Warns`, `Early` — how long before an ambush the floor shows it, and how long nobody can be hit after the start of a loop
- `Falls` — how long it takes to climb out of the hole
- `DoorOpens` and the ones after it — how fast everything opens and shuts again. `Crank` — how long one of you turns the wheel
- `FireEvery`, `FireFor`, `FireWarns`, `Weightless`, `TankLong` — the ship's own troubles
- `Hurry`, `WaitFirst` — how fast time flies while you both wait
- `LongEnough`, `WorthIt` in `Guide.cs` — how long the line at the top has you hold something, and how long it has you wait for somebody else to

Where everything is on the ship is in `Deck.cs`; `Art/Again/plan.py` reads it from there, so build the ship again after a change. How the bot plans its loops is in `Brain.cs`.

## Tune Post Haste
All in `Scenarios/PostHaste/Sim/Rules.cs`; where there are eight numbers, they are for jab, hook, kick, uppercut, superman punch, grab, knee and leg catch:
- `Health`, `Seconds`, `Overtime` — how much they can take, and how long it goes on
- `Lands`, `Next`, `Free`, `Whiff` — how long a blow takes to land, and until the next one can come: sooner with the other hand, later if it hit nothing
- `Hurts`, `Stuns`, `Stops` — what a blow does, how long it stuns, and how long the picture holds its breath
- `Quick`, `Chain`, `Winded` — the jab combo: how much quicker the second and third jab are, how long you have to throw them after one has landed, and how much longer the third leaves you open
- `Deep`, `Aloft` — how far down a punch is an uppercut, and how late in a hop it can still be a superman punch
- `Both`, `Break`, `Struggle`, `Shoved` — the clinch: how close together the two punches have to be, how long you have to break free, how close together they have to be for that, and how long both of you stagger after it
- `CatchFor`, `Reels` — the leg catch: how long you have for it, and how long they are off balance
- `Combo`, `Early` — how long the hook and kick buttons wait for a punch, and how early a button can be pressed
- `Flash` — how long the limb that is about to hit lights up
- `Landed`, `Dodged`, `Parry`, `Covered` — what fills the fake out bar: a blow that lands, a dodge, an aimed block, and one with both arms up
- `Commit`, `Rush` — how late a blow can still be swapped for another, and how much quicker that one is
- `Pull` — how long a test jab looks real
- `Block`, `Aimed`, `Wrong` — how much comes through a block: both arms up, aimed, and aimed the wrong way
- `Slip`, `Under`, `Over` — how far to a side, down or up is far enough
- `Lift`, `Lower`, `Lifted` — one foot: how long it takes up and down again, and how far up is far enough. `Straight`, `Rising` — which way the stick has to go for it
- `Counter`, `Edge` — how much more a counter hurts, and how long there is for it
- `DodgeFor`, `Again` — how long the shortest flick lasts, and how long until the next dodge
- `Flick` — how far the stick has to go for a dodge

In `Brain.cs`, the bot's skill sets how soon it sees a blow, how often it finds the right answer to it, and how it strings blows together.

The film before every round is in `Scenarios/PostHaste/PostsFilm.cs`: `Leave`, `There`, `Around`, `Cut` and `Long` say when it leaves red's eyes, reaches blue's, starts to circle, cuts to the game and lets them go. They count in beats of the music. What is heard with it is `Rise` in `PostsSounds.cs`, and goes along when they change.

## Tune Pop 'Em
All in `Scenarios/PopEm/Sim/Rules.cs`:
- `Seconds`, `Hurry`, `Overtime`, `HardSeconds` — how long a round lasts, when everything counts double, how long a tie can go on, and the most hard mode can take
- `Shots`, `Between`, `Reload` — the guns
- `Plain`, `Own`, `Ghost`, `Hat`, `Stray`, `Cup`, `Clown`, `Burst`, `Holes`, `Bull`, `Bonus`, `Full` — what everything is worth, and how many hits a clown takes
- `Balloons`, `Round`, `Swell` — how many there are, how big, and how fast a new one is blown up
- `Reach`, `ShoveRest`, `BoothRest`, `Knock`, `Kick` — shoving
- `Run`, `Leap`, `HeadUp`, `HeadOn` — on foot, and off people's heads
- `Bounce`, `Bound`, `Fly`, `Sink`, `Swerve`, `Pull`, `Near` — on the roofs: how high, how fast, how long the canvas gives, how tightly they turn, and how much a near miss is helped
- `Float`, `Steer`, `Hop`, `Wash`, `Boost` — on the water
- `Climb`, `Along`, `Lunge` — on the bears

How long each stop lasts is at the top of `Track.cs`, with where everything is. How much a stick or keys are helped to aim is in `Hands.cs`, and how well the bot shoots in `Brain.cs`.

## Tune Kick the Can
All in `Scenarios/KickTheCan/Sim/Rules.cs`:
- `Seconds`, `Overtime` — how long a round lasts, and how long a tie can go on
- `Run`, `Charging` — how fast they run, and while holding a kick
- `Full`, `Boot`, `Swing`, `Rest`, `Whiff` — how long a boot takes, how much of that is enough, and the pause after a kick or a miss
- `Reach`, `Side`, `High` — how far a foot reaches
- `Poke`, `Hard`, `PokeUp`, `HardUp`, `Floors`, `Down`, `Safe` — how hard kicks are, and what it takes to floor somebody
- `Wait`, `First` — seconds between sabotages (string, bump, thumb, rewind), and before the first
- `Tilt`, `Tilted`, `Thumb`, `Back` — how bad they are
- `Near`, `Far`, `Chase`, `Swing_`, `Low`, `Wide` — the cameraman. A higher `Swing_` turns the picture faster

The small pictures: where they are and how large in `Inset()` in `Scenarios/KickTheCan/TinLens.cs`, how they look about in `Aim()` in `TinShow.cs`.

The clay: how lumpy it is in `Lumps()` in `Resources/KickTheCan/Tin.cginc`. How often it's moved: `Shots` in `TinShow.cs` and `TinHud.cs`, and the 12 in `Touched()` in `Tin.cginc`.

## Tune Mixed Signals
All in `Scenarios/MixedSignals/Sim/Rules.cs`:
- `Seconds`, `Slow` and `Fast` (belt speed at the start and the end, in metres a second), `Apart` and `Tight` (between two things).
- `SignEvery`, `SignWarns`: how often two labels trade places, and how long before you hear of it.
- `Plain`, `Sly`, `Decoys`: how much is obvious trash, trash that looks fine, and good things that wobble.
- `Row`, `Holds`, `ThrowEvery`, `Wraps`, `ReverseFor`: the sabotage.

A new thing or word goes in `Things.cs`; its model in `Art/MixedSignals/things.py`, its plate in `Art/MixedSignals/words.py`. How good the bot is: `Brain.cs`.

## Tune Big Air
All in `Scenarios/BigAir/Sim/Rules.cs`:
- `Seconds`, `Grace` — how long a round is, and how long a last trick may take after it
- `Cruise`, `Sprint`, `Climb`, `Turn` — riding. `Hard`, `HardPush` — pedalling harder
- `Gravity`, `Hop`, `Pop`, `Lift` — how high it goes. `Bunny` — how much of a full jump a bunny hop is
- `Spin`, `Flip`, `Barspin`, `Tailwhip`, `Reach` — how quick tricks are
- `EarlyPop`, `Waits` — what's left of a jump or a trick that was pressed too early
- `FlipSlack`, `SpinSlack`, `Sloppy`, `TrickSlack` — how forgiving a landing is
- `HalfTurn` to `AirSecond` — what everything is worth. `Link` — how long until a combo is yours, `Stale` — how quickly a trick gets old
- `Hot`, `HotLasts` — the gold spot
- `Faster`, `Taken` — ramming

Ramps and rails are at the top of `Park.cs`: change them there and the park is drawn like that too. How well the bot rides is in `Brain.cs`.

## Tune Draw the Line
All in `Scenarios/DrawTheLine/Sim/Rules.cs`:
- `Turn` — how long each of you runs
- `Speed`, `Fall`, `Mud` — running, falling into a hole, a tangle
- `RubReach`, `RubSlow`, `RubWear`, `RubBack` — how strong the eraser is, and how quickly it wears down and comes back
- `RubFaint`, `RubBold` — seconds to rub through a short and a long line (`Faint` and `Bold` say how long those are). `RubHole`, `RubMud` — the same for a hole and a tangle
- `Lead`, `LeadTouch`, `LeadBack`, `Longest`, `PenSpeed` — how much can be drawn. A higher `LeadTouch` makes lots of little lines worse
- `SnapReach`, `Sharpen` — when the lead snaps, and for how long
- `WallDry`, `HoleDry` — how long until something counts. `WallLife`, `HoleLife`, `MudLife` — until it's gone

The sheets are at the top of `Sheets.cs`. How good the bot is, running and drawing, is in `Brain.cs`.

## Tune Spare Parts
All in `Scenarios/SpareParts/Sim/Rules.cs`:
- `BuildSeconds`, `RebuildSeconds`, `FightSeconds`, `CountSeconds` — times
- `Shapes`, `Drives`, `Weapons`, `Metals`, `Extras` — every part: weight, speed, grip, power, health
- `MostMass`, `MostWalker`, `PlateStep` — how heavy a robot may be, and how much a step of armour weighs
- `Blow…` — the big hits: what each kind takes of the frame (0.1 is 10%). Lower `Blow`: longer fights
- `BlowAt`, `BlowWait`, `WindUp` — how far a spinning weapon has to be wound up for one, seconds until the next, and how fast it winds up
- `SwingWait`, `FlipWait`, `RamWait`, `JawsEvery`, `SawBites`, `FlameBites` — seconds between big hits of the others
- `PartHealth`, `FrameHealth`, `Shock`, `ToFrame`, `Bolts` — how much a robot takes from everything else
- `SawEvery`, `SawEnergy`, `PitLeft` — floor saws and pit

The ready-made robots are `Presets` in `Build.cs`. After a change, run the test `AllAgainstAll`: it lets all of them fight each other and lists who wins.

## Tune Rabbit Hole
All in `Scenarios/RabbitHole/Sim/Rules.cs`:
- `Hearts`, `Safe` — how many mistakes, and seconds of peace after each
- `StartSpeed`, `DeepSpeed`, `DeepAt` — how fast they fall, and how soon it gets there
- `Gap`, `DeepGap` — seconds from one thing in the way to the next
- `EndlessFrom`, `EndlessSpeed`, `EndlessGap` — from how deep on it gets impossible in the end
- `Speed`, `Answer` — how fast they fly sideways, and how quickly they answer
- `Bounce`, `Apart` — bumping into each other
- `Hole` — how big a hole somebody leaves

How the things in the way move, and how wide their gaps are, is in `Of` in `Wall.cs`. How good the bot is, is in `Brain.cs`.

## Tune Robbers and Robbers
All in `Scenarios/RobbersAndRobbers/Sim/Rules.cs`:
- `Seconds`, `HurryLeft` — how long the night is
- `Tiptoe`, `Run`, `RunLoud`, `Sack`, `Heavy` — how fast and how loud you are, and what the sack does to that
- `Throws`, `Phones`, `Lights`, `Tips`, `Refill` — how many tricks there are. `ThrowLoud`, `RingLoud`, `LitLoud`: how far away guards notice
- `Stroll`, `Hasten`, `Chase`, `Torch`, `SureNear`, `SureFar`, `Lose`, `Bored` — the guards. Easier: a slower `Chase`, or a larger `SureNear`
- `ShoveAgain`, `Stumble`, `Safe`, `PocketFor` — what you can do to each other
- `CrackFor`, `BeamOn`, `BeamRound` — the vault

What everything is worth is in `Pieces` in `House.cs`. How good the bot is is in `Brain.cs`; `ItIsFairAndWorthPlaying` in `Tests/` lets it play itself.

## Tune Laser Tag
All in `Scenarios/LaserTag/Sim/Rules.cs`:
- `Seconds`, `Overtime` — how long it takes
- `Tag`, `Out`, `Safe` — what a hit is worth, and seconds out and safe after one
- `Hits`, `Prize`, `Down`, `Reach` — the towers: how many hits, what that's worth, seconds until it's back, and from how close
- `Shots`, `Wait`, `Trickle`, `Refill`, `Ring` — power: how many shots, seconds between two, how fast they come back, and how close to your tower that is fast
- `Run`, `Creep`, `Jump`, `Gravity` — how they move
- `Heard` — how close somebody who runs shows on the small map

What stands where is in `Field.cs`: it's the same from both ends. How good the bot is, is in `Brain.cs`.

## Tune Run It Back
All in `Scenarios/RunItBack/Sim/Rules.cs`:
- `Tape`, `Fewest` — how long a tape is, and how many moves have to be on it
- `Pass`, `Points`, `Moves` — how well it has to be copied, what each grade is worth, and how much of it goes by the moves (the rest is how close they stay)
- `NearPerfect` to `TimeGood` — how close, in metres and seconds, counts as what
- `Word`, `Tapes` — what they spell, and after how many tapes it ends anyway
- `Run`, `Jump`, `Gravity`, `WallTime`, `UpSpeed`, `Slide`, `FlipTime`, `HardFall` and the rest — how they move
- `Away`, `Wide`, `InX`, `InY` — the camcorder, and how far in the middle somebody has to be to count as filmed
- `Miss`, `Trouble` — how often the bot misses a move on a new, a worn and a wrecked tape, and which moves are harder for it

What stands where is in `Yard.cs`. The runs the bot knows are at the top of `Brain.cs`; if you move something, `Tests/` says which of them no longer work. How coarse the picture is, is `High` in `TapesDeck.cs`.

## Tune Wish You Were Here
All in `Scenarios/WishYouWereHere/Sim/Rules.cs`:
- `Seconds`, `HurryLeft`, `Tank` — how long the sun is up, and how many litres win at once
- `Walk`, `Run`, `Heavy`, `Wade` — how fast they are, and what a full container and the sea do to that
- `SpillWalk`, `SpillRun` — what part of the water they spill a second
- `Knock`, `KnockOwn`, `SwingReach`, `SwingAgain`, `Safe` — the paddle
- `Pokes`, `Leak` — how many containers each can puncture, and what part of the water runs out a second
- `WakeNear`, `WokeFor`, `WokeSpeed` — waking the pelican: from how near, and how long and how fast it then follows the other one
- `GazeHalf`, `GazeSpeed`, `Sure`, `Doze…`, `ToldFor` — the pelican. Easier: a larger `Sure`, or a smaller `GazeHalf`

What every container holds, how fast it fills, how slow it makes you and how much it spills is in `Vessels` in `Shore.cs`. How good the bot is, is in `Brain.cs`; the tests let it play itself.

## Tune Shotgun
All in `Scenarios/Shotgun/Sim/Rules.cs`:
- `Shop`, `HurryLeft`, `Sprint` — how long Mom takes to pay, when she says so, and how long the run may take at most
- `Push`, `Brake`, `Air`, `Round` — how quickly they get going, stop, steer in the air and look round; `Early` — how much too early a button may be pressed and still count
- `InShop`, `Run` — how fast they are; `Board` — how long it takes to get in
- What every item does has its numbers there, too: how long a drink, an umbrella or the balloons last, how wide the milk is, how long the doors stay locked
- `BoltWarn`, `BoltWide`, `WreckWarn`, `WreckWide` — lightning and the falling car

What lies on the shelves, where cars back out and what is in the way is in `Place.cs`. How good the bot is, is in `Brain.cs`; the tests let it play itself.

How bright the storm is: `Storm`, `Cold` and `Film` in `Resources/Shotgun/DibsStorm.cginc`. Explosions: `Boom` in `DibsView.cs`.

## Tune Hang Time
All in `Scenarios/HangTime/Sim/Rules.cs`:
- `Seconds` — how long a round can take
- `Gravity`, `Run`, `Steer`, `Dive` — how they fly
- `Leap`, `LeapLow` — how much further up letting go throws them, and how much more close to the street
- `Line`, `LineTires` — how long a line holds, and how soon that gets less
- `KickReach`, `KickWait`, `KickSpeed`, `YankReach`, `YankWait`, `DodgeWait`, `DodgeFor` — the moves
- `Late`, `Slow`, `SlowFor` — how late a dodge has to be to slow time, and by how much
- `KickStun`, `YankStun`, `Worse`, `Safe` — how long a hit stuns, how much more every time, and the peace after it

How high the houses are is in `Avenue.cs`, how good the bot is in `Brain.cs`.

## Tune Quiet Please
All in `Scenarios/QuietPlease/Sim/Rules.cs`:
- `Seconds`, `Books` — how long it is to midnight, and how many books each has to find
- `Sneak`, `Walk`, `Run` — how fast they are
- `Tap`, `Stomp`, `Creak`, `Breath`, `Pant`, `Gasp`, `Slip`, `Stamp` — from how far off she hears each of them
- `Lungs`, `Rest`, `Gasping` — how long a breath can be held, how soon it's back, and the price of holding it too long
- `rackets` — what can be thrown: how loud, how often, how far
- `HerWalk`, `HerSeek`, `HerLunge`, `HerFaster` — how fast she is, and how much faster by midnight; `Lunge`, `LungeAt`, `Reach` — when she lunges, and how far she reaches
- `Out`, `Away` — how long a shush takes, and how far off the book ends up

Where the shelves stand is in `Hall.cs`, how good the bot is in `Brain.cs`. How dark it is: `_QuietSky` and `Set(...)` in `QuietView.cs`.

## Tune You Watch It
All in `Scenarios/YouWatchIt/Sim/Rules.cs`:
- `Pins`, `Pin` — how many pins a lock has, and how long one takes
- `Far`, `Start`, `Step` — how many steps it is from one of you to the other, where the dummy starts, and how fast it goes. Other than 20 steps needs new pictures
- `Stare` — how long it has to be stared down for, by how far off it is. If it were the same everywhere, looking up at once would always win
- `Head`, `Turn`, `Still` — how long it takes to look up or down, and how soon the dummy sets off
- `Bulb`, `First`, `Dark` — how long the bulb lasts, when it first blinks, and for how long

How good the bot is is in `Brain.cs`.

## Tune Guest of Horror
All in `Scenarios/GuestOfHorror/Sim/Rules.cs`:
- `Seconds` — how long it is to midnight
- `Hp`, `Walk`, `Run`, `Ammo`, `Boxes`, `Tonics` — how hardy the guest is, and what there is to find
- `Search`, `Door`, `Shot`, `Exit`, `Disarm`, `Drink` — how long things take
- `Chime` — how long until the clock says where the next key is
- `Snare`, `SnareHurts`, `GiftHurts`, `Candle` — what the traps do, and how long the sewing room is safe
- `Dread`, `Most`, `Every`, `PerKey` — how much dread there is, and how fast it comes back
- `Deck` — what each card costs, and when it is back
- `Breeds` — how much the butler, the hound and the cook can take, how fast they are and how hard they hit

How good the bot is is in `Brain.cs`. How dark it gets: `Room(...)` in `ManorView.cs`.

## Tune Small Wheels
All in `Scenarios/SmallWheels/Sim/Rules.cs`:
- `Seconds`, `After`, `SecondLeft` — how long a race can take, how long once somebody is home, and what a second is worth
- `Sprint`, `Push`, `Coast`, `Turn` — how it rolls
- `Hop`, `Pop`, `Gravity`, `Drift`, `Reaching` — jumps, and how far leaning shifts them
- `Spin`, `First`, `Next`, `MostHalves` — rotating
- `Kick`, `Shove`, `Slack`, `Mix` — how long the tricks take, and how forgiving they are
- `Uses`, `Link`, `Stale`, `Steal`, `MostTimes`, and all that end in `Pays` or `Second` — points
- `Lost`, `Down`, `Safe` — falls

The course is in `Park.cs`, how a flick is read in `Flick.cs`, how good the bot is in `Brain.cs`.

## Tune Last Two Standing
All in `Scenarios/LastTwoStanding/Sim/Rules.cs`:
- `Slowest` — how fast somebody still is with hardly any health left. 1: wounds don't slow anybody
- `HealFor`, `Heal`, `Healing` — the medkit: how long it takes, what it gives back, and how fast one walks meanwhile. How many there are is in `Gadgets`
- `Hp`, `Flare`, `Seconds`, `KitFirst`, `KitNext`, `Count` — a round
- `Film` — how long the intro is. 0: none. The shots are at the top of `StandingFilm.cs`; the last one takes whatever time is left
- `Sprint`, `Run`, `Aiming`, `Shielded`, `Crouched`, `Climb`, `Gravity` — how they move
- `Guns` — damage, rate, range, kick and ammunition of each
- `Lob`, `FragReach`, `FragFor`, `Smoke`, `HookReach`, `ShieldHp`, `DecoyFor` — the other gadgets

What stands in the street is in `Street.cs`, how good the bot is in `Brain.cs`; the tests let it play itself. How bright it is: the top of `Resources/LastTwoStanding/Standing.cginc`.

## Tune Hard Shoulder
All in `Scenarios/HardShoulder/Sim/Rules.cs`:
- `Battery`, `Stopping`, `Stand` — how long the drive is, how long the truck takes to stop, and how long the fight on foot may take
- `Top`, `Limit`, `Fuse`, `Pull` — the truck's speed, when the EMP goes off, and how soon the truck is fast again. Easier for the driver: more `Pull`, a lower `Limit`
- `Climb`, `Roof`, `Round`, `Wind` — how fast the assassin climbs, and how much of that is left at full speed
- `Bandages`, `Patch`, `PatchFor`, `ShieldHp`, `Counter` — bandages and the clipboard
- `Gas…`, `Charge…`, `Sign…` — gadgets and low signs
- `Walk`, `Run`, `Nimble`, `Roll…` — on foot
- `Guns`, `Blows` — damage, rate, reach and ammunition of each

What is in the way is in `Road.cs`, how good the bot is in `Brain.cs`; the tests let it play itself. How bright it is: the top of `Resources/HardShoulder/Shoulder.cginc`.

## Tune Double Time
All in `Scenarios/DoubleTime/Sim/Rules.cs`:
- `Seconds`, `Bpm` — how long there is, and how fast each leg is
- `Perfect`, `Good`, `Hit`, `Reach` — how many seconds off the beat a shot can be. Easier: larger ones
- `Pace`, `Slow`, `Fast`, `Tiers`, `Gain` — how fast they run, and what each shot does to it
- `Range`, `Arc`, `Stun`, `Again` — how far away a drone is shot, how close it zaps, how long a stun lasts, and how fast they go on after it
- `Pull`, `Off`, `Wild`, `Start` — the board, and what it is worth
- `Shells` — how much the drum holds

Where the targets stand is in `Chart` in `Song.cs`: they are on hits in the recording, so another song needs another chart. How good the bot is, is in `Brain.cs`.

## Tune Half Light
All in `Scenarios/HalfLight/Sim/Rules.cs`:
- `Pull`, `Pull2`, `Pull3`, `Cruise`, `Top` — how fast they get faster, and where that ends
- `Pad`, `Crash`, `Touch`, `Draft` — what arrows, gates and walls of light do to the speed
- `Behind`, `Far`, `Catch` — how much whoever is behind is helped
- `Turn`, `TurnFast`, `Falls` — steering, and how hard the open pipe pulls to the bottom
- `DashPush`, `DashGain`, `DashLong`, `DashWait` — how much faster a dash is, what of it stays, how long it lasts, and how long until the next
- `DashSide`, `Knock`, `KnockCosts`, `KnockLasts` — how hard a dash goes to the side, and what it does to whoever it hits
- `Solid` — how much of the light counts. The same number is in `HalfPipe.cginc`, where the light begins to fade

The track is in `Track.cs`: `R` (how wide the pipe is; also in `HalfPipe.cginc`), `turns`, `Tunnels`. Its tests say it is the same as the mockup's, so change both. How good the bot is: `Brain.cs`.

## Tune Big Crunch
All in `Scenarios/BigCrunch/Sim/Rules.cs`:
- `Feeds`, `Hot`, `HitWide` — how much a planet adds to a black hole, how much more if it was thrown, and how close it has to come
- `Leak`, `LeakMore`, `LeakUntil` — how a black hole shrinks by itself, and until when. Longer matches: more of these
- `Takes`, `TakesMore`, `TakesPart`, `Wind`, `Throw` — how many planets a throw takes, how fast it winds up, how fast they fly
- `Brake`, `Catch` — how many of the planets that miss the hole stay in the galaxy they fly through
- `W`, `H`, `Wide`, `Apart` — how big the arena and the galaxies are, and how hard two gods' galaxies push each other away
- `Fewest` — with how few planets you have lost
- `Lasts`, `Waits` — how long each power lasts, and how long until the next
- `Each`, `Stray`, `Strays` — how many planets there are where at the start. More than 36,000 in all: raise `Planets` too

How good the bot is: `Brain.cs`.

## Tune Split the Party
Nearly all in `Scenarios/SplitTheParty/Sim/Rules.cs`:
- `Turn`, `Pick`, `Sheet` — seconds for a turn, for picking heroes, and for the list at the end
- `Breed` — every hero and monster: health, how hard they are to hit (`Ac`), what they add to the die, how far they walk, and what a monster is worth (`Purse`)
- `Deed` — every action: how far, how much, how often in a room, and what it says on the button
- `Doze`, `Dozier`, `Noise` — how lightly the dragon sleeps
- `Shove`, `Boom`, `High`, `Help`, `Rest` — pushing, barrels, high ground, and how much health comes back

How many rounds a room has, what is in it and what its chests are worth is in `Room.cs`; the rooms there are drawn in letters. How quickly everything is told is in `SplitPlay.cs`. How good the bot is, is in `Brain.cs`; the tests let it play itself.

## Tune No Picnic

Everything is in `Scenarios/NoPicnic/Sim/Rules.cs`: how long it lasts, sugar, lunch, every tower (`guns`) and every bug (`breeds`). What comes by itself, and when, is in `Come()` in `Game.cs`; what the bot builds, in which order, at the top of `Brain.cs`. Colours of the lawn are in `PicnicLawn.shader`, those of everything else in `PicnicLook.cs`, and how strong pencil, paper and outlines are in `PicnicFilm.shader`. After changing a model in `Mockups/NoPicnic/models.js`, run `node Art/NoPicnic/bake.js`.

## Tune Moon Race
All in `Scenarios/MoonRace/Sim/Rules.cs`:
- `Seconds`, `LastCall` — how long there is, and how long once somebody is home
- `Soft`, `RingPoints`, `RingRadius`, `Flag`, `First` — points
- `Gravity`, `Push`, `Gentle`, `Burn`, `BurnGentle`, `Lean` — how the lander flies. Easier: less `Gravity`, or more `Push`
- `FallSoft`, `FallHard`, `FallWreck` (and the same for `Slide` and `Tilt`) — what is a soft landing, a hard one and a crash
- `Bag`, `Heavy`, `Dig`, `DigKilo`, `Stow` — how much they can carry, and what each kilo costs
- `LiftPush`, `LiftBurn`, `Kilo`, `Reserve`, `Can`, `HoopHigh`, `HoopWide` — the way home (`Can`: what a fuel can adds)

What every sample is worth and weighs is in `Stuffs` in `Luna.cs`. How good the bot is, is in `Brain.cs`; the tests let it play itself.
## Tune Loose Ball
All in `Scenarios/LooseBall/Sim/Rules.cs`:
- `Turn`, `Turns` — how long a turn is, and how many there are for both together
- `Speed`, `Grip`, `Dash`, `DashFor`, `DashEvery` — how the ball rolls and dashes
- `Punt`, `Stun`, `Grace` — a kick, and how long nobody kicks again
- `Chase`, `Chasers`, `AtOnce` (and `…Late`) — how fast they are, how many come after you, and how many kick at once
- `Wind`, `Locked`, `Lead`, `Lunge` — how long they swing back, when they stop aiming, and how far they jump. Easier: a longer `Wind`, or a shorter `Lunge`

How good the bot is, is in `Brain.cs`; the tests let it play itself.

## Tune Floor Model
All in `Scenarios/FloorModel/Sim/Rules.cs`:
- `Opening`, `Night` — how long the lamps stay on, and how long the night is
- `Creep`, `Run`, `Rise`, `Turn` — how the furniture moves. How heavy each piece is, is `Weight` in `Store.cs`
- `Push` — seconds at a door until it's open. The best place to make it easier for either of them
- `Cushions`, `Throw`, `Flight`, `ThrowWait` — the cushions
- `Walk`, `Hurry` — how fast the guard is
- `Beam`, `Reach`, `Battery`, `Charge`, `Plug` — the flashlight: half its angle, how far it shines, how long it lasts, how long it takes to charge, and from how near
- `Check`, `Mistakes`, `Dropped` — from how near the guard checks, how many wrong checks get them fired, and how long their light is out after one

What the rooms are and what stands in them is in `Store.cs`. How good the bot is, is in `Brain.cs`; the tests let it play itself.

## Tune Pointed Out
All in `Scenarios/PointedOut/Sim/Rules.cs`:
- `Seconds`, `Tickets`, `Needed` — how long it takes, how many tickets there are, and how many win
- `TicketTime`, `TicketReach` — how long and how near the hider has to stand for one
- `HintTime`, `HintWide` — the ring that shows the seeker where a ticket went. Harder for the seeker: a wider one
- `WearTime`, `WearWait`, `CopyReach` — how long a copied look lasts, how long it takes to come back, and from how near it's copied
- `Hourglass` — seconds a wrong click costs
- `Visitors`, `Lookalikes`, `Apart` — the crowd, and how many look nearly like the hider
- `Shy`, `Leave`, `Startle` — how far the crowd keeps from the pointer, how fast it walks off, and how long until it does
- `Nudge`, `NudgeRun` — how near the hider comes to people before those are nudged aside
- `Rooted` — how many in a hundred stay where they are. Harder for the hider: fewer
- `Walk`, `Run` — how fast the hider is

What stands where is in `Hall.cs`. How good the bot is, is in `Brain.cs`; the tests let it play itself.

## Tune Dress Code
All in `Scenarios/DressCode/Sim/Rules.cs`, in seconds and metres:
- `Seconds`, `Health`, `SecondHealth`, `Falls` — how long a round takes
- `blows` — every move: how high it comes, when it lands, what it takes from health and structure, from how far
- `AvoidFor`, `DodgeSafe` — how long a duck, weave or hop, and a dash, keep you safe. Easier: longer
- `LastMoment`, `Parry` — how late a dodge has to be to be worth more, and how early a parry can be
- `Strain`, `Focus`, `FocusFor`, `TakeHeals` — how much structure there is, how much focus, how long it lasts, and the health a take down gives back
- `FocusPace`, `SlowPace` — how slow time gets
- `Walk`, `Run`, `Wide`, `Deep` — how fast they move, and how big the stage is

How good the bot is, is in `Brain.cs`; the tests let it play itself.

## Tune Splash Page
All in `Scenarios/SplashPage/Sim/Rules.cs`, in steps of 1/60 s and in a page's units (a fighter is 390 tall):
- `Seconds`, `Health` — how long a round takes
- `HailFirst`, `CrescentAt`, `RiserAt`, `VanishAt`, `SplashAt`, `DropAt` — how soon each move hits. `...Reach`: from how far, `...Hurts`: how much it takes
- `Weaker`, `Weakest` — how much less every further blow of a combo does
- `Guard`, `GuardBack`, `BrokenFor`, `Sharp` — how much a guard holds, how fast it mends, how long you are dizzy, and how late it has to go up to cost nothing
- `Gain`, `GainHurt`, `VanishCost`, `SplashCost` — the meter
- `AfterRiser`, `AfterSlam`, `AfterBlow` — how long after a blow you can catch yourself in the air. `RecoverFor`, `RecoverSafe`, `RecoverUp`, `RecoverAlong`: how that goes
- `Walk`, `JumpUp`, `DashBy`, `BackBy`, `BackSafe` — how they move

How good the bot is, is in `Brain.cs`.

## Tune Tin Bull
All in `Scenarios/TinBull/Sim/Rules.cs`:
- `Tries`, `Mount`, `Down`, `Longest` — rides each, the time between them, and when the bull gives up
- `Paces`, `Hardest` — when it bucks, goes wild and is furious, and when it can't get any harder
- `Miss`, `Perfect`, `Slip`, `TiredFrom`, `Tired` — what costs grip, and what gives it back
- `First`, `GapEasy`, `GapHard`, `Deaf` — the time between two calls
- `Tap…`, `Hold…`, `Mash…`, `Lean…`, `Row…`, `Spin…`, `Dont…`, `Also…` — every kind of call. Where there are two numbers, the first is for the start of a ride and the second for the end

Which calls come when is in `Ask` in `Match.cs`; both players get the same kinds in the same try. How good the bot is, is in `Brain.cs`; the tests say how long rides last.

## Tune Short Circuit
All in `Scenarios/ShortCircuit/Sim/Rules.cs`:
- `Laps`, `PickFor`, `CountFor`, `RaceFor` — how long a race is, and how long you can look at the cars
- `Kits` — the three cars: `Top` speed, how hard they `Pull`, `Turn` and `Hold` the road, `Mass`, and what grass (`Rough`), `Mud`, `Bumps` and landing (`Lands`) leave of their speed. The first three numbers are only the bars on the cards
- `Boost…`, `Battery…` — how long a full boost lasts, how much faster it is, and what fills it
- `Drift…` — how much sharper a drift turns, and how much less it holds
- `Cat…`, `DizzyFor`, `SafeFor`, `Ball…` — what gets in the way
- `Far`, `FetchFor` — how far off the track you can go, and how long it takes to be put back

Where the tracks run is in `Track.cs`, and a second time in `Art/ShortCircuit/sets.py`: the places are pictures, so [take them again](Art/ShortCircuit/README.md) after moving anything. How good the bot is, is in `Brain.cs`; the tests let it race itself.

## Tune The Handoff
To try it at once: **Tools → 1v1 Arena → Next Round Is The Handoff** in Unity. Then all in `Scenarios/TheHandoff/Sim/Rules.cs`:
- `Chance`, `Apart` — how often it turns up, and how many normal rounds lie between two. A `Chance` of 0 turns it off
- `Gain` — what everything is worth
- `TalkTime`, `LastCall` — how long you can talk, and what's left once both are ready
- `SayEvery`, `SayTime`, `Promises`, `Doubts` — what they can say, and how often

What the bot thinks of you is in `Brain.cs`. What trust unlocks is in `Core/Den/Sim/Locker.cs`: everything with `Need.Trust`.
