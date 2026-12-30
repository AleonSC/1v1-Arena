# The living room, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/Den/`; Unity reads the files as set in `Assets/Editor/Den/DenImport.cs`. They share Heist's tools (`../Heist/kit.py`, `bake.py`).

```
pip install bpy==5.3.1 numpy scipy pillow xatlas
```

| Changed | Run | Takes |
|---|---|---|
| The characters, controller, doors, clothes, trophies, the rack and discs of Connect Four, the nook's other games and their boxes, the kitchen's doors and food, the catalogue, shoebox and parcel, the instant camera, or the arcade's moving stick (`kid.py`, `hair.py`, `wear.py`, `masks.py`, `hats.py`, `trinkets.py`, `four.py`, `games.py`, `hall.py`, `kitchen.py`, `shop.py`, `polaroid.py`, `cabinet.py`) | `python3 export.py Kid Wear` (no names = all) | seconds |
| A mask (`masks.py`, with the patterns in `grain.py`) | `python3 maskbake.py Horse` (no names = all twelve; `--rough` for a quick try), then `python3 export.py Wear` | a minute each |
| A picture or pattern (`textures.py`) | `python3 textures.py Rug Posters` | seconds |
| The pictures in the catalogue, the money or the stamp (`shop.py`) | `python3 shop.py photos`, then `python3 shop.py sheet` and `python3 shop.py bling`; for the food `python3 shop.py snacks` | photos: minutes, the others: seconds |
| The menu on the TV: its sunset, or a game's pixel picture (`tv.py`) | `python3 tv.py sky`, `python3 tv.py covers` (needs the .NET SDK, not Blender) | seconds |
| What you see through the window and the front door (`outside.py`) | `python3 outside.py` (a quick try into `work/`: `python3 outside.py 4 24`) | 20 minutes on 4 cores |
| The yard behind the sliding door (`yard.py`) | `python3 yard.py build`, `yard.py light 128` and `yard.py air` | 15 minutes on 4 cores |
| The garage behind the kitchen (`garage.py`), or the pool table in it (`pooltable.py`) | `python3 garage.py build`, `garage.py lamp 160` and `garage.py night 160` (side by side), then `garage.py pack` and `garage.py air`. The balls and cues: `python3 pooltable.py` | 15 minutes on 4 cores; seconds |
| The arcade's pages in the catalogue | `python3 wares.py arcade` | a minute |
| Furniture, toys and what fills the holes in the bedroom's walls (`furniture.py`, `toys.py`, `bedroom.py`) | `python3 export.py Furniture Toys Bedroom`, then their photos: `python3 furniture.py sheet` | seconds; photos: minutes |
| The room, its lamps or what stands in it (`room.py`, `lounge.py`: fireplace, loveseat and tables, `nook.py`, `hall.py`, `kitchen.py`, `props.py`) | the steps below | 40 minutes on 4 cores |
| What the lobby's editor can move (`movable()` in `room.py`), if it's in the room already | `python3 decor.py`, then `python3 decor.py light` | a minute |
| The poses (`Den/Sim/Stance*.cs`) | nothing here, but see that no arm goes through anybody: [below](#the-characters) | seconds |
| The floor plan or seats (`Den/Sim/Floor.cs`), or a character's measures (`Stance.cs`, `Rig.cs`) | in Unity: **Tools → 1v1 Arena → Write Den Layout For Blender**, or `dotnet run -- layout` in `Tools/KidPoses`; then the steps, and `python3 export.py Kid Wear` | |

```
python3 light.py build
python3 light.py lamps     # these three can run side by side
python3 light.py night
python3 light.py extra
python3 light.py lamps1    # and these two: how much of the lamps' light is whose
python3 light.py lamps2
python3 light.py around    # what mirrors show
python3 light.py pack
python3 light.py air       # the light on whoever walks about
```

- `work/` (not in git) keeps `den.blend`, to open in Blender. Set `DEN_WORK` to put it elsewhere.
- Every mesh is named `Part_Material`, and the game finds parts by that. `base.py` and `DenLook.cs` hold the same table of materials.
- **Outside** is one picture, `Outside.png`: the street in front and the town round it, modelled in `outside.py`. It surrounds the room, and `Den.cginc` (`Yonder`) looks up in it which way you look, so it moves like something far away. Through somebody's own eyes it does another sum (`Ahead`): the picture stands on a stage round the house, so that it's right from anywhere in the room, up close to the glass too. Its alpha is how much stays still: neighbours' TVs, stars and fireflies flicker where it's low.
  - The opening behind the porch is `Sky()` in `room.py`. After a change to only that, `python3 light.py sky` puts it into `Room.fbx` and the light can stay as it is.
  - `python3 look.py door open` or `python3 look.py window` shows it from the room.
- **The yard** (`yard.py`) is a model of its own with its own light: `Yard`, `YardPlants` (what leaves have to be seen through) and `YardLight.png`. It's always there, right next to the living room. `DenDoor.cginc` (`Walled`) sees to it that from either side nothing shows of the other but through the door: the camera looks in from where walls are missing. The door itself is `Slider` in `room.py`, a model of its own that `Den/DenYard.cs` opens for whoever comes close. Its measures are `Yard*` in `Floor.cs`. `yard.py air` writes `DenYard.cginc`, the light on whoever walks about out there. `python3 yard.py look`, `patio` and `back` show it, and `python3 ingame.py window` how the two look from each other.
- **The garage** (`garage.py`) is done the same way: `Garage` with its own light, `GarageLamp.png` (what its switch turns off) and `GarageNight.png` (the rest: the evening outside, the sign and the amps), and `DenGarage.cginc` for whoever walks about in there. Its door and its measures are `Garage*` in `Floor.cs`, the hole in the kitchen's wall is in `kitchen.py`. Part `Near` is the wall that the camera looks in through, and `Lamp` hangs over the table: `Den/DenGarage.cs` takes it away for the look from above. The table's own measures are in `pooltable.py` and in `Den/Sim/Pool.cs`, and have to be the same. `python3 ingame.py garage` shows the room, `ingame.py pool` how they hold their cues.
- **Every lamp has its own switch.** `Lamps.png` is the light of all of them, and `Lamps1.png` and `Lamps2.png` say how much of it is whose: `Baked` in `Den.cginc` adds up what's on. `lights()` in `nook.py`, `hall.py` and `kitchen.py`, and `lamps()` in `room.py`, say which lamp each light belongs to, and `Floor.Switches` where it's switched. How dark it looks with a lamp off goes by the room (`Here` in `Den.cginc`). A bulb or a shade knows its switch by its vertices' alpha: 0.2 the floor lamp, 0.35 the one on the long table, 0.25 the lamp of the room it's in, 0 always on. `python3 ingame.py lamps` shows each by itself (the garage's: `ingame.py garage`).
- **The golden outline** goes round whole models where it can. The phone, the boombox, the table lamp, the light switches, the bar and nook stools and the nook's bench are baked into larger parts, so `DenRoom.Outline` cuts them out by a box: after moving one of those here, change its box there.
- **The trim** (door and window frames, skirting, rails and mouldings) is all `TIMBER` in `base.py`. The bedroom's walls are built by the game, so `Shell.cs` has that colour too.
- **The fire** (part `Fire` of the room) is baked with the lights that are always on, and `Den.cginc` makes it flicker on whatever it lights up (`_DenHearth`).
- **The wall behind the camera** (`near()` in `room.py`, parts named `Near_*`) is only shown once the room has been turned: `DenRoom.cs` hides it while the camera stands outside, and `Den/Sim/Lookout.cs` keeps what's next to it out of the picture. The bedroom's has its near wall missing too, and `Lookout.cs` does the same there. To arrange it the camera stands further back than that, so while it's outside the bedroom's other walls, floor and ceiling go on past the missing one (`Past` in `Shell.cs`). The kitchen's near wall belongs to it too.
- **The game nook** (`nook.py`) is behind that wall, and shown with it. Only its floor, the table, the stools and the bench (part `Nook`) can always be seen. Its floor is a step up (`NookUp` in `Floor.cs`), and so is everything on it; no switch turns its sign off (`neon()`). `python3 look.py nook`, `look.py nookfront` and `look.py games` are what the game shows of it.
- **The hallway** (`hall.py`) is behind it too, with the bathroom, the bedroom and its closet. The hallway and the bathroom are `Near_*`. The bedroom is `Bed_*` and the carpets are `Hall_*`: those also show from outside, when whoever plays here is in there. The closet's door is a model of its own, `ClosetDoor`. Where every wall and door is comes from `Floor.cs` (`Hall*`, `Bed*`, `Bath*`, `Closet*`). `python3 look.py hallway`, `look.py hallfront`, `look.py bathroom`, `look.py doorway`, `look.py bedroom` and `look.py closet` show them. The bedroom is bare on purpose, and its walls and carpet are one plain colour, to be furnished later.
- **The bedroom** isn't baked: its walls can move and anything can stand anywhere. `Den/Sim/Shell.cs` builds walls, floor and ceiling, `DenNest.cs` places the models, and `Den.cginc` (`Corners`, `Behind`, `Glows`) works out the shade and the lamps' light as it goes. The room that `hall.py` still makes there (`Bed_*`) only stands in for it while the rest is baked.
- **Another piece of furniture** needs its line in `Furniture.All` (`Den/Sim/Furniture.cs`: size, price, what it does) and a place in `Catalogue.Spreads`, then `dotnet run -- layout` in `Tools/KidPoses`, a function of the same name in `furniture.py` made to that size, and its photo. If it gives light, add it to `Lamp` in `DenNest.cs`. Another track is a `Course` in `Den/Sim/SlotCars.cs`; `toys.py` builds it from `tracks.json`.
- **The kitchen** (`kitchen.py`) is behind the left wall: a pass-through with the bar in it, and a doorway next to that. Its counter is built, and its doors and shelves are placed, in numbers of their own: `Floor.ByCounter` and `room()` in `kitchen.py` turn them into the room's. How long the worktop is follows from `Floor.CounterEnd` and `Floor.FridgeX`. The holes in the wall are `Floor.Hatch*` and `Floor.Way*`: `light.py air` passes them on to `DenAir.cginc`, so that nobody is lit through the wall. What moves is a model of its own: `Kitchen` (the doors, the microwave's plate, and each snack whole and with one and two bites out of it: `Pizza0` to `Pizza2`) and `Treats` (what floats round whoever ate one). The light inside the fridge is baked. What falls out of it and out of the microwave while they're open is worked out in `Den.cginc` (`Boxes`). The small table at its near end (`Table()`, `Floor.TableX` and so on) is part of the room; the catalogue and the shoebox on it are `Shop`, and the game puts them there. `python3 look.py kitchen`, `look.py stove`, `look.py table`, `look.py fridge`, `look.py bar` and `look.py tiny` show it, and `look.py room` the whole room as the game does.
- **Another snack** needs a name at the end of `Food`, its line in `Kitchen.Menu` and what it does in `Perks` (`Den/Sim/Kitchen.cs`), a place in the fridge (`Floor.OnShelf`), three models in `kitchen.py`, what floats round them (`DenTreats.cs`), its picture in `Pixel.cs`, and its photo for the catalogue: `python3 shop.py snacks`. The catalogue's last pages have the whole menu, which is six to a spread.
- **The instant camera** (`polaroid.py`) is a model of its own, `Polaroid`, with its ledge, the album, a print and the six magnets (parts `Magnet0` to `Magnet5`; how many there are is in `Album.Magnets`). None of it is baked, so it can go anywhere: `Floor.Ledge` says where. `python3 look.py shown` shows all of it, and `python3 people.py film` how it's held. How large a print is comes from `Album.cs`. The drawing and the flyer on the fridge (`FridgeDoor` in `kitchen.py`) hang low, to leave room for the pictures.
- **The arcade** (`cabinet.py`) is GALACTIC ARCADE from Pixel Clicker's studio intro, by the numbers of its `PixelStudioIntro.cs`. The game lights its bulbs and START (parts `ArcadeBulb0` to `ArcadeBulb2` and `ArcadeStart` of `Furniture`: it's a piece for the bedroom, from the catalogue), moves the red stick (`Stick`) and draws what's on the glass (`DenArcade.cs`). `python3 look.py play` is what you see while you play.
- **The games:** Connect Four's rack and discs are in `four.py`, the boxes on the shelf, the boards, men, chessmen, discs, cards, racks, chips and the Wobbly Tower's block in `games.py`, the cards' faces in `textures.py`. How big a square, a disc, a card or a block is comes from `Floor.cs`, by way of `layout.json`.
- **What can be moved** in the lobby's editor (F2, see the main README) is listed in `movable()` in `room.py`: a name, what it's called, its model and where it stands. It's all baked as one room. After that `decor.py` cuts each of them out as a part by its name (`Couch_Plaid`), so a lobby that nobody has touched looks exactly as it was baked. `Props.txt` tells the game what there is and how large.
  - Two kinds of parts are only shown once something has been moved: `CouchRest_*`, what nobody could see of it before, and `Under_*` (`UnderNear_*`), what it hid of the room.
  - `Bare.png` is how light it would be behind each of them without it, worked out from the light round it (`decor.py light`). `Den.cginc` (`Baked`) takes the old shadow away with that and puts a soft one where the thing is now. A moved lamp takes its glow along, but the light it threw on the room is baked: for that, move it in `Floor.cs` or `movable()` and bake again.
- **What lies about on the floor** (`litter()` in `props.py`): where it goes is `Litter` in `Floor.cs`. A test sees to it that nothing lies across the rug's edge, and that no foot and no cord of whoever sits there goes through it.
- **Another game** needs its rules (`Den/Sim/TableGame.cs`) and a name in `Toy`, its pieces (`DenBoards.cs`), a box and a place on the shelf (or a place in a box that's there already: `ToyBox`), and its line in `ToyNames` and `ToyRules` (`GameManager.DenTable.cs`).
- **Another card game** needs less: a `CardGame` (`Den/Sim/Cards.cs`) that says where every card lies, a name at the end of `Toy`, its line in `ToyNames` and `ToyRules`, and its words in `GameManager.DenCards.cs`. The cards, chips and racks are there already (`DenCards.cs`).
- **Angry faces:** `Scowl` (brows and lids) and `Grit` (teeth) in `kid.py` are only shown in the face-off before a match. Anything new on the head is measured by the game, so noses still meet: `DenKid.cs`, `Measure`.
- **A new thing to wear:** model it in `wear.py` under a name of its own, export, then add a line to `Den/Sim/Locker.cs` that says what it's called and how it's won.
- **Something new to buy:** the same, but its line in `Locker.cs` gets a price. Give it a place in `Catalogue.Spreads` (`Den/Sim/Shop.cs`), run `dotnet run` in `Tools/KidPoses`, then `shop.py photos` and `shop.py sheet`: `Shop.png` has the first 24 photos in the order of the catalogue. What's to wear after that is in `Bling.png` (`shop.py bling`), which has room for six.
- **Dyes:** hair knows how far a strand is from its roots: that's in its alpha, 0.5 to 1 (`TIPS` in `hair.py`). A dye with a second colour in `Locker.cs`, as *Frosted Tips* has, only takes at the tips, and the second colour is that of the roots, brows and mustache.
- **Hats:** those that go over the hair are in `wear.py`, and in `COVER` (`people.py`) and `Covers` (`DenKid.cs`): hair that stands up lies down under them. What sits on the hair (ears, crown, headphones, party hat, halo) is in `hats.py`, which measures the hair and makes it to fit, once more for every style that stands up (`CatEarsAfro`). After changing a hairstyle (`hair.py`): `python3 export.py Kid Wear`, and `shop.py` for the photos in the catalogue. After adding one: a line in `Locker.cs`; what it becomes under a hat, in `UNDER` (`people.py`) and `Under` (`DenKid.cs`); and in `hats.py` either a place in `FLAT` or a line in `FIT`.
- **Masks** (`masks.py`) are hats whose model starts with `Mask`, and they stand in for the whole head: with one on, nothing else on the head is drawn (`parts()` in `people.py`, `Dress` in `DenKid.cs`). They have a picture of their own, `Masks.png`, with its bumps in `MasksBumps.png` (material `Masks`): `maskbake.py` paints it with the shadows that a mask throws on itself, since the game doesn't work those out for whatever moves, and keeps the finished shapes in `masks.npz`, which `wear.py` reads. A new one needs a square on it: `ROOM`, of which there are 16. `python3 ingame.py masks` shows them with the game's own shaders; go by that, since Blender's pictures flatter. `Den/Sim/Mask.cs` has the rough shape of each, so that hands go round it (`Stance.Mask.cs`). Another one needs its function in `masks.py`, its shape there and its line at the end of `Hat` in `Locker.cs`. Then: `dotnet run` in `Tools/KidPoses`, and `python3 maskcheck.py`, which looks for anything that still goes through. [Pictures of all of them](../../Mockups/Masks)
- **Necklaces and watches** (`trinkets.py`) bend like clothes. A necklace is made three times, to lie on a tee, a hoodie and a jacket (`NeckClockTee`), and what goes on a wrist twice, for a bare one and over a cuff (`WristSpyL`, `WristSpyCuffL`); what's on both wrists has an `R` too, and is in `BOTH` (`people.py`). `Dress` in `DenKid.cs` and `parts()` in `people.py` pick the one that fits. Another one needs its function in `trinkets.py`, a place in `NECKS` or `WRISTS` there, and its line at the end of `Neck` or `Wrist` in `Locker.cs`. Then: `dotnet run` in `Tools/KidPoses`, and `python3 trinketcheck.py`, which says what goes through it in any pose, and whether a face of it looks inwards, where Unity wouldn't show it.
- `python3 look.py room` or `python3 look.py Tv` draws a quick preview into `work/`.

## The characters

Every game that has the living room's characters in it uses these. Skin, clothes and what hangs over a shoulder are each one smooth mesh that bends.

- **Shapes** (`kid.py`, `wear.py`): a function says how far a spot is from the surface, and `soft.py` makes a mesh of that. A sleeve is the arm, only thicker, so it can't lie inside it.
- **Bending:** `weights()` in `soft.py` says what moves a spot. It only asks where the spot is, never what it belongs to, so skin and clothes bend alike and don't go through each other. The weights travel in two spare UV layers; `Den/DenSkin.cs` reads them and `Den/Sim/Rig.cs` places the bones. `bend.py` is the same in Python, for every picture made here.
- **Poses** come from `Den/Sim/Stance*.cs`. After changing one:

```
cd ../../Tools/KidPoses && dotnet run && cd -    # writes them all down, out of every game
python3 clips.py                                 # which limbs go through the body, the head, each other or the floor
python3 maskcheck.py                             # and which go through a mask
python3 trinketcheck.py                          # or a necklace, or a watch (names = only those)
python3 people.py line poses eating read         # pictures, into work/
```

- Something new that bends gets its mesh from `skinned()`. Anything else is made with its joint at 0, and moves with one limb as it is.

## From AleonSC/Model-Storage

`stored.py` brings these in and dresses them in the room's materials. What it read is kept in `stored.npz`, so the repository is only needed (`MODEL_STORAGE=<folder>`) to add more.

- **Room:** sofa, bean bag, floor lamp, side table with lamp, boombox, lava lamp, record player, guitar, telephone, toy robot, teddy bear, books, the soda next to the popcorn, pizza, potted plant, baseball bat
- **To wear:** top and chef's hats, viking and space helmets, mustache, guitar, teddy bear

Everything else is made by the scripts here. The posters, tapes and brands are the arena's own.
