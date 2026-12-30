# Wormhole shipping

Pay $2.00 more on the order form and the envelope doesn't go in the mail: at the front door the slot tears open into a wormhole, takes it, and spits the parcel straight back out.

| | |
|---|---|
| ![](pictures/slot.jpg) | ![](pictures/in.jpg) |
| ![](pictures/room.jpg) | ![](pictures/out.jpg) |

- **Paying:** the order form's "Postage: Paid by Mom" becomes a choice: regular mail (free, takes as many rounds as it does now) or the wormhole. One price for the whole order. The sealed envelope can still be opened again, and all the money comes back out.
- **At the door:** the slot already glows while you hold a wormhole envelope. Blue and violet as it takes, sea blue and amber as it gives. About five seconds from the slot to the parcel in your arms, then you unpack it as always.
- **Its light:** the mouth is a lamp as large as it looks. Its swirl travels over the walls, floor and ceiling, whoever stands in front of it throws a soft shadow, and the beams hang in the air. It fades with the wormhole.

`index.html` is the order form and the film. Serve the folder to see it (`npx http-server`).

- `film.py` draws the film with the game's own room, player and shaders (`Art/Den/ingame.py`), and makes its sound. `Worm.cginc` is the light, written to go into `Den.cginc`.
- `poses/` has the player's moves: `Stance.Worm.cs` is part of `Den/Sim/Stance.cs`, so the game could use it as it is. `./run.sh` makes all of it again.

What the game would need: the choice and its price in `Den/Sim/Shop.cs` (saved with the order) and on the form in `GameManager.DenShop.cs`, a `Doing` of its own after `Mailing` in `Guest.cs` that friends online see too, `Worm.cginc` with a camera at the door for its shadows, only while it's open, and the mouth, glow and sparks in `DenShop.cs`.
