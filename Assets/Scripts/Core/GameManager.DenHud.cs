using System.Collections.Generic;
using Den;
using Den.Sim;
using UnityEngine;

/// <summary>
/// What's drawn over the living room: who's who, what they can use from where they stand, what they say, the wardrobe, the phone
/// (which is how you play online), the Esc menu, and what's new since the last match. For the games in the nook see GameManager.DenTable.cs, for the kitchen GameManager.DenKitchen.cs, for the camera and the album GameManager.DenPolaroid.cs.
/// </summary>
public partial class GameManager
{
    enum Over { None, Menu, Settings, Phone, Shelf, Fridge, Info, Catalogue, Album, Tapes, Door, Invite, Arrange, Track, Pet, Dev }
    Over over, settingsFrom;

    void Show(Over next)
    {
        if (next == Over.Settings) settingsFrom = over;
        over = next;
        if (next != Over.Phone) menuMessage = "";
        clickFor = 0f;
        UI.StopTyping();
        UI.FocusFirst();
    }

    static Rect MenuButton => new Rect(UI.W - 196f, 26f, 160f, 50f);
    /// <summary>Next to it, or below it where the line about friends needs the room.</summary>
    static Rect ViewButton => UI.W < 1600f ? new Rect(UI.W - 276f, 86f, 240f, 50f) : new Rect(UI.W - 448f, 26f, 240f, 50f);

    void DrawDen(float w, float h)
    {
        if (den == null || !den.Shown) return;
        if (over == Over.Dev) { DrawDev(w, h); DrawToasts(w, h); return; }
        switch (shot)
        {
            case DenRoom.Shot.Tv: DrawTv(); UI.Begin(); break;
            case DenRoom.Shot.Wardrobe: DrawWardrobe(w, h); break;
            case DenRoom.Shot.Table: DrawTable(w, h); break;
            case DenRoom.Shot.Shelf: DrawShelf(w, h); break;
            case DenRoom.Shot.Arcade: DrawArcade(w, h); break;
            case DenRoom.Shot.Pool: DrawPool(w, h); break;
            case DenRoom.Shot.Fridge: DrawFridge(w, h); break;
            case DenRoom.Shot.Parcel: DrawUnpacking(w, h); break;
            case DenRoom.Shot.Door: DrawDoor(w, h); break;
            case DenRoom.Shot.Arrange: DrawArrange(w, h); break;
            case DenRoom.Shot.Track: DrawTrack(w, h); break;
            default: DrawRoom(w, h); break;
        }
        DrawFresh(w, h);
        DrawToasts(w, h);
        if (phase == Phase.Connecting)
        {
            Pixel.Dim(w, h, 0.6f);
            var card = new Rect(w / 2 - 420, h / 2 - 140, 840, 280);
            Pixel.Window(card);
            UI.PixelText(new Rect(card.x + 40, card.y + 30, card.width - 80, 120), (NetSession.Instance != null ? NetSession.Instance.Status : "") + Dots(), 47, Color.white, TextAnchor.MiddleCenter);
            if (Pixel.Button(new Rect(w / 2 - 130, card.yMax - 94, 260, 60), "CANCEL")) ReturnToMenu("");
            return;
        }
        if (over == Over.None || over == Over.Shelf || over == Over.Fridge || over == Over.Door || over == Over.Arrange || over == Over.Track) return;
        Pixel.Dim(w, h, 0.66f);
        switch (over)
        {
            case Over.Menu: DrawRoomMenu(w, h); break;
            case Over.Settings: DrawRoomSettings(w, h); break;
            case Over.Phone: DrawPhone(w, h); break;
            case Over.Invite: DrawInvite(w, h); break;
            case Over.Info: DrawInfo(); break;
            case Over.Catalogue: DrawCatalogue(); break;
            case Over.Album: DrawAlbum(); break;
            case Over.Tapes: DrawTapes(); break;
            case Over.Pet: DrawPet(w, h); break;
        }
    }

    // ------------------------------------------------------------------ the room

    /// <summary>Where a spot in the room is on UI's screen.</summary>
    bool Spot(Vector3 at, out Vector2 p)
    {
        bool seen = den.Find(at, out p);
        p /= UI.Scale;
        return seen;
    }

    static string ActKey => Controls.OnPad ? "A" : "SPACE";

    /// <summary>A key and what it does, centred on x.</summary>
    static void Prompt(float x, float y, string key, string what, int player)
    {
        const int size = 28;
        float cap = Pixel.KeyWidth(key, size), text = UI.MeasurePixels(what, size), all = cap + text + 38f;
        var r = new Rect(x - all / 2f, y, all, 52f);
        Pixel.Box(r);
        Pixel.Key(new Rect(r.x + 11f, r.y + 8f, cap, 37f), key, size, Pixel.Team[player], Color.white);
        UI.Pixels(new Rect(r.x + cap + 23f, r.y, text + 10f, r.height), what, size, Color.white, TextAnchor.MiddleLeft);
    }

    /// <summary>A line in a small window of its own size, below or above a point.</summary>
    static void Note(float x, float y, string text)
    {
        float wide = UI.MeasurePixels(text, 28) + 34f;
        var r = new Rect(x - wide / 2f, y, wide, 46f);
        Pixel.Box(r);
        UI.Pixels(r, text, 28, Color.white);
    }

    static readonly string[] LampNames = { "Floor lamp", "Table lamp", "Nook light", "Kitchen light", "Hall light", "Bedroom light", "Garage light", "Ceiling fan", "Basement light" };

    string Doable(Use what, int seat, int p)
    {
        switch (what)
        {
            case Use.Seat when Floor.Seats[seat].Kind == Rest.Stool: return "Play " + ToyNames[(int)party.Table.Kind];
            case Use.Shelf: return "Pick a game";
            case Use.Fridge: return Mine(p) && FridgeOf(p).Eaten != Food.None ? "Look into the fridge" : "Get something to eat";
            case Use.Seat when Floor.Seats[seat].Kind == Rest.Bar: return Floor.Seats[seat].Plays ? "Sit at the bar: play on the small TV" : "Sit at the bar";
            case Use.Seat: return Floor.Seats[seat].Kind == Rest.Couch ? Floor.Seats[seat].Tv < 0 ? "Sit on the bench" : "Sit on the couch" : Floor.Seats[seat].Kind == Rest.Beanbag ? "Flop into the bean bag" : "Sit on the floor";
            case Use.Wardrobe: return "Get changed";
            case Use.Arcade: return "Play Vector Sector";
            case Use.Pool when party.Axle.Top == Tabletop.Hockey: return PoolTable.At(party, 0) < 0 && PoolTable.At(party, 1) < 0 ? "Play air hockey" : "Join the air hockey";
            case Use.Pool when party.Axle.Top == Tabletop.Foosball: return PoolTable.At(party, 0) < 0 && PoolTable.At(party, 1) < 0 ? "Play foosball" : "Join the foosball";
            case Use.Pool: return party.Pool.Alone || PoolTable.At(party, 0) < 0 && PoolTable.At(party, 1) < 0 ? "Play pool" : "Play the next game of pool";
            case Use.Phone: return "Phone a friend: play online";
            case Use.Boombox: return "Look through the tapes";
            case Use.Lights: return LampNames[seat] + HowToDim;
            case Use.Camera: return "Take a picture";
            case Use.Album: return album.Photos.Count > 0 ? "Look through the album" : "Open the album";
            case Use.Catalogue: return "Shop by mail";
            case Use.Mail: return party.Guests[p].Worm ? "Send it through the wormhole" : "Mail your order";
            case Use.Parcel: return "Get your package";
            case Use.Yard: return party.Yard.Open ? "Close the door" : "Open the door";
            case Use.Cellar: return party.Cellar.Open ? "Close the door" : Floor.Below(party.Guests[p].At) ? "Open the door" : "Open the door to the basement";
            case Use.Attic: return party.Ladder.Open ? "Fold the stairs up" : !visiting && profile.Trophies.Waiting >= 0 ? "Pull the cord: something new is up there" : "Pull the cord";
            case Use.Climb: return Floor.InAttic(party.Guests[p].At) ? "Climb down" : "Climb up to the attic";
            case Use.Trophy: return TrophySays(seat);
            case Use.Door: return p == 0 ? "Leave" : "Go home";
            default: return "";
        }
    }

    /// <summary>Where something is that lies that way, in degrees clockwise from the TV's wall, however the room is turned.</summary>
    string OnScreen(float way)
    {
        float off = Mathf.DeltaAngle(den.Yaw, way);
        return Mathf.Abs(off) < 45f ? "straight ahead" : Mathf.Abs(off) > 135f ? "towards you" : off > 0f ? "on the right" : "on the left";
    }

    /// <summary>Next to the name of whoever did that last in a handoff: nobody forgets.</summary>
    const string SoldOut = "sold out last";

    void DrawRoom(float w, float h)
    {
        Pixel.Title(new Rect(34, 28, 600, 50), "1v1 ARENA", 45, TextAnchor.MiddleLeft);

        bool own = den.Own;
        DrawSeen(h);

        if (LooksRound && party.Guests[Me].Now != Doing.Arcade && party.Guests[Me].Now != Doing.Pool && !Films(Me) && !wheel[Me])
        {
            Vector2 mid = DenRoom.Pane.center / UI.Scale;
            UI.Fill(new Rect(mid.x - 5f, mid.y - 5f, 10f, 10f), UI.Alpha(Pixel.Ink, 0.7f));
            UI.Fill(new Rect(mid.x - 3f, mid.y - 3f, 6f, 6f), Color.white);
        }

        if (dimming >= 0) { } // the bar is there
        else if (pointed != Use.None && over == Over.None && !(pointed == Use.Lights && dimShown[pointedSeat] > 0f) && Spot(Handle(pointed, pointedSeat), out var on))
        {
            if (LooksRound && !Controls.OnPad && (pointed != Use.Trophy || Moves(pointedSeat))) Prompt(on.x, on.y + 28f, "CLICK", Doable(pointed, pointedSeat, Me), Me);
            else Note(on.x, on.y + 28f, Doable(pointed, pointedSeat, Me));
        }

        else if (pointedToy >= 0 && over == Over.None && Bedroom.Where(pointedToy) is var there && there >= 0 && Bedroom.All[there] is var put && Spot(ToyHandle(put), out var toy))
        {
            if (LooksRound && !Controls.OnPad) Prompt(toy.x, toy.y + 28f, "CLICK", ToyDoes(pointedToy), Me);
            else Note(toy.x, toy.y + 28f, ToyDoes(pointedToy));
        }

        arrangeButton = default;
        if (!own && over == Over.None && phase != Phase.Connecting) // or the first button to be focused in a menu would be this one, behind it
        {
            if (Pixel.Button(MenuButton, "MENU")) Show(Over.Menu);
            Pixel.Edge(MenuButton);
            if (DevReady)
            {
                if (Pixel.Button(DevButton, "F2  DEV", 28)) { OpenDev(); return; }
                Pixel.Edge(DevButton);
            }
            if (Pixel.Button(ViewButton, Controls.OnPad ? "FIRST PERSON" : "V  FIRST PERSON", 34)) SwapView();
            Pixel.Edge(ViewButton);
            DrawWayToNook(w, h);
            if (Arranges(Me, party.Guests[Me]))
            {
                arrangeButton = new Rect(UI.W - 276f, 146f, 240f, 50f);
                if (Pixel.Button(arrangeButton, Controls.OnPad ? "Y  ARRANGE" : "Q  ARRANGE", 34)) OpenArrange(Me);
                Pixel.Edge(arrangeButton);
            }
        }
        else nookButton = kitchenButton = closetButton = garageButton = cellarButton = default;

        // What to do next, in one line.
        bool padded = Controls.OnPad;
        string turn = own ? padded ? "Press the right stick to see the room" : "V: see the room  ·  Esc: menu" : den.AtNook ? $"The way out is {OnScreen(0f)}" : den.AtBedroom ? $"The way out is {OnScreen(90f)}" : den.AtAttic ? $"The stairs are {OnScreen(270f)}" : den.AtGarage ? $"The kitchen is {OnScreen(90f)}" : den.AtCellar ? $"The stairs are {OnScreen(180f)}" : den.AtStairs ? $"The kitchen is up {OnScreen(90f)}" : den.AtTree ? "The stairs go round the trunk" : den.AtYard ? $"The house is {OnScreen(270f)}" : padded ? "Right stick turns the room" : "Q and E or right-drag turn the room";
        string walk = padded ? "Stick to walk, A to use" : "WASD + Space, or click";
        var self = party.Guests[Me];
        string next = self.Side >= 0 ? InGame(self) ? HowTo(padded) : "Waiting for somebody to sit down across from you" : self.Lounges ? "From here you watch: to play, step up to the table" : self.Benched ? "From here you watch: to play, take one of the two stools at the table" : LocalLinked ? WhyNot() ?? "Ready" : LooksOn(self) ? party.Playing(self.Tv) >= 0 ? "Tuning in" + Dots() : self.Seat >= 0 && Floor.Seats[self.Seat].Looks ? "From here you watch: to play on the small TV, take one of the two red stools" : "Both controllers are taken: stay to watch, or try the other TV" : Floor.InAttic(self.At) ? TrophyNews() : Floor.InGarage(self.At) ? !visiting && profile.Trophies.Waiting >= 0 ? "Something rattles up in the attic: pull the cord" : "Pool: walk up to the table to play" : Floor.InKitchen(self.At) ? self.Now == Doing.Snacking ? "Enjoy your meal" : self.Fed != Food.None ? $"{Kitchen.Of(self.Fed).Name}: {Kitchen.Of(self.Fed).Short.ToLower()} in your next match" : "Get something out of the fridge: it helps in your next match" : Floor.InBedroom(self.At) ? "This room is yours: your clothes are in the closet" : Treehouse.In(self.At) ? "Your own place, up in the tree" : Floor.InYard(self.At) ? "Up to the cabin: the stairs go round the tree" : Floor.InHall(self.At) ? $"Your room is {(own ? "on the right" : OnScreen(-90f))}" : den.AtNook ? $"Pick a game off the shelf{(own ? "" : $" {OnScreen(180f)}")}, then sit down at the table" : "Sit down to play";
        int films = Filming;
        Pixel.Say(new Rect(34, h - 60, w - 68, 40), films >= 0 ? HowToFilm(party.Guests[films].Lens == Lens.Selfie) : $"{UI.Colored(next, Pixel.Gold)}  ·  {walk}  ·  {turn}", 34, Color.white, TextAnchor.MiddleLeft);
        if (!gestured && over == Over.None && films < 0) Pixel.Say(new Rect(34, h - 104, w - 68, 40), HowToGesture(padded), 34, Pixel.Mist, TextAnchor.MiddleLeft);
        if (Hosting && party.Count < Party.Most)
        {
            var r = new Rect(Mathf.Max(w / 2 - 330, 460), 24, 660, 56); // next to the title if there is little room
            string at = UI.Colored(hostAddresses.Count > 0 ? hostAddresses[0] : "?", Pixel.Gold);
            Pixel.Box(r);
            UI.Pixels(r, party.Count < 2 ? $"Waiting for friends at {at}{Dots()}" : $"{party.Count} of {Party.Most} here  ·  {at}", 34, Color.white);
        }
    }

    /// <summary>What's written over what's in the room, from outside or through your own eyes.</summary>
    void DrawSeen(float h)
    {
        if (Films(Me) && den.Seer == Me) { DrawFinder(Me); return; }
        for (int p = 0; p < Party.Most; p++)
        {
            var g = party.Guests[p];
            if (!g.Here) continue;
            float x, up;
            if (p == den.Seer)
            {
                // It's their own head: what they can do is at the bottom instead.
                x = DenRoom.Pane.center.x / UI.Scale;
                up = h - 110f;
            }
            else
            {
                if (!Spot(den.Kids[p].Face + Vector3.up * (g.Fed == Food.Cookie ? 0.52f : 0.34f), out var head)) continue; // their fortune hangs there
                string tag = rival == Rival.Bot && p == 1 ? "BOT" : p != Me ? "P" + (p + 1) : "YOU";
                float label = UI.MeasurePixels(tag, 28), wide = label + 26f;
                x = head.x; up = head.y - 38f;
                if (g.Sold) wide += 44f + UI.MeasurePixels(SoldOut, 28);
                if (g.Fed != Food.None) wide += 36f;
                var name = new Rect(x - wide / 2f, up, wide, 36f);
                Pixel.Box(name, Pixel.Team[p], Color.white);
                if (g.Fed != Food.None) Pixel.Snack(new Rect(name.xMax - 40f, name.y + 2f, 32f, 32f), g.Fed);
                UI.Pixels(new Rect(name.x + 13f, name.y, label + 10f, name.height), tag, 28, Color.white, TextAnchor.MiddleLeft);
                if (g.Sold)
                {
                    Pixel.Snake(new Rect(name.x + label + 20f, name.y + 4f, 32f, 28f));
                    UI.Pixels(new Rect(name.x + label + 57f, name.y, wide - label - 57f, name.height), SoldOut, 28, Pixel.Pale, TextAnchor.MiddleLeft);
                }
            }
            if (wheel[p]) { DrawWheel(p, x, p == den.Seer ? h * 0.5f : up, h); continue; }
            if (Time.unscaledTime < sayUntil[p] && Time.unscaledTime > sayFrom[p]) { Bubble(new Vector2(x, up - 14f), says[p]); continue; }
            if (p == Me && dimming >= 0 || over != Over.None || !Mine(p) || homeward[p] || InGame(g) || g.Now == Doing.Arcade || g.Now == Doing.Pool) continue;
            bool onPad = Controls.OnPad;
            if (g.Side >= 0 && LooksOn(g) && p == Me && MayCallBot) Prompt(x, up - 120f, onPad ? "UP" : "W", "Call a bot over", p);
            if (g.Side >= 0 && LooksOn(g) && p == Me) Prompt(x, up - (MayCallBot ? 180f : 120f), onPad ? "Y" : "Q", "Another game", p);
            if (g.Linked || LooksOn(g)) Prompt(x, up - 60f, ActKey, "Get up", p);
            else
            {
                var use = g.Near(party, out int seat);
                if (use == Use.Trophy && !Moves(seat)) Note(x, up - 60f, TrophySays(seat));
                else if (use != Use.None) Prompt(x, up - 60f, ActKey, Doable(Really(use, p), seat, p), p);
                else if (ToyNear(p) is var toy && toy >= 0) Prompt(x, up - 60f, ActKey, ToyDoes(toy), p);
                if (Arranges(p, g) && den.Own) Prompt(x, up - 120f, onPad ? "Y" : "Q", "Arrange the room", p);
                if (Pictured(p, g)) Prompt(x, up - 120f, onPad ? "Y" : "Q", "Look at the pictures", p);
                if (Folds(p, g)) Prompt(x, up - 120f, onPad ? "Y" : "Q", "Fold the stairs up", p);
            }
        }

        for (int tv = 0; tv < Floor.Tvs.Length; tv++)
        {
            int host = party.Playing(tv);
            var set = Floor.Tvs[tv];
            if (host >= 0 && party.Guests[host].Against >= 0 && Spot(set.Screen + Vector3.up * (set.Tall * 0.5f + 0.16f), out var over_)) DrawMatchOn(party.Guests[host], host, over_);
        }

        for (int i = 0; i < dimmers.Length; i++) if (dimShown[i] > 0f && i != dimming && LampSpot(i, out var knob)) DrawDim(i, knob, false, Mathf.Min(1f, dimShown[i] * 4f));
        if (dimming >= 0 && over == Over.None && BarSpot(dimming, out var bar)) DrawDim(dimming, bar, true, 1f);
    }

    /// <summary>What's being played on a TV, for whoever isn't in it.</summary>
    void DrawMatchOn(Guest g, int host, Vector2 at)
    {
        string score = $"{UI.Colored("P" + (host + 1), Tint(host))}  {g.Red} : {g.Blue}  {UI.Colored("P" + (g.Against + 1), Tint(g.Against))}";
        string what = (g.Game >= 0 ? GameName(ScenarioTypes[g.Game]) + "  ·  " : "") + "sit down to watch";
        float wide = Mathf.Max(UI.MeasurePixels($"P1  {g.Red} : {g.Blue}  P2", 37), UI.MeasurePixels(what, 28)) + 40f;
        var r = new Rect(at.x - wide / 2f, at.y - 78f, wide, 78f);
        Pixel.Box(r);
        UI.Pixels(new Rect(r.x, r.y + 5f, r.width, 38f), score, 37, Color.white);
        UI.Pixels(new Rect(r.x, r.y + 40f, r.width, 28f), what, 28, Pixel.Mist);
    }

    readonly string[] says = new string[Party.Most];
    readonly float[] sayFrom = new float[Party.Most], sayUntil = new float[Party.Most];
    static readonly string[] Hellos = { "Hey!", "What's up?", "Yo!", "I brought snacks!", "Got next!", "Who's winning?" }, Replies = { "Come on in!", "You made it!", "Grab a controller!", "Finally!", "Ready to lose?" };

    /// <summary>Whoever has just come in says hello, and whoever was there answers.</summary>
    void Greet(int p)
    {
        void Say(int who, string what, float wait)
        {
            says[who] = what;
            sayFrom[who] = Time.unscaledTime + wait;
            sayUntil[who] = Time.unscaledTime + wait + 1.7f;
        }
        int host = -1; // one of those who were there
        for (int q = 0; q < Party.Most && host < 0; q++) if (q != p && party.Guests[q].Here && !ComingIn(party.Guests[q])) host = q;
        bool alone = host < 0;
        Say(p, alone ? "Home sweet home." : Hellos[Random.Range(0, Hellos.Length)], 0.1f);
        if (!alone) Say(host, Replies[Random.Range(0, Replies.Length)], 0.9f);
        Sfx.PlayLocal(Sound.Pickup, 0.3f, p == 0 ? 1f : 1.2f);
        if (shot == DenRoom.Shot.Table || shot == DenRoom.Shot.Arcade || shot == DenRoom.Shot.Pool) Toast($"P{p + 1} has come in", $"\"{says[p]}\"", Tint(p));
    }

    static void Bubble(Vector2 tip, string text)
    {
        float wide = UI.MeasurePixels(text, 37) + 44f;
        var r = new Rect(tip.x - wide / 2f, tip.y - 74f, wide, 58f);
        Pixel.Box(r, Color.white, Color.white);
        for (int i = 0; i < 4; i++) // the tail, a step at a time
        {
            float half = 14f - i * 4f, y = r.yMax - 3f + i * 4f;
            UI.Fill(new Rect(tip.x - half - 3f, y, half * 2f + 6f, i < 3 ? 4f : 6f), Pixel.Ink);
            UI.Fill(new Rect(tip.x - half, y, half * 2f, 4f), Color.white);
        }
        UI.Pixels(r, text, 37, Pixel.Ink);
    }

    // ------------------------------------------------------------------ what's new

    readonly List<(string title, string note, Color color, float left)> toasts = new List<(string, string, Color, float)>();

    void Toast(string title, string note, Color color)
    {
        if (toasts.Count < 12) toasts.Add((title, note, color, 4.5f));
    }

    void DrawToasts(float w, float h)
    {
        for (int i = 0; i < Mathf.Min(3, toasts.Count); i++)
        {
            var t = toasts[i];
            float slide = Mathf.Clamp01((4.5f - t.left) * 5f) * Mathf.Clamp01(t.left * 4f);
            var r = new Rect(w - 470f * slide, 100f + i * 96f, 450f, 84f);
            Pixel.Box(r);
            UI.Fill(new Rect(r.x + 6f, r.y + 6f, 12f, r.height - 12f), t.color);
            UI.Pixels(new Rect(r.x + 32, r.y + 8, r.width - 44, 38), t.title, 37, Color.white, TextAnchor.MiddleLeft);
            UI.Pixels(new Rect(r.x + 32, r.y + 44, r.width - 44, 30), t.note, 28, Pixel.Mist, TextAnchor.MiddleLeft);
            if (Event.current.type == EventType.Repaint) { t.left -= Time.unscaledDeltaTime; toasts[i] = t; }
        }
        if (Event.current.type == EventType.Repaint) toasts.RemoveAll(t => t.left <= 0f);
    }

    // ------------------------------------------------------------------ the wardrobe

    int dresser, wearRow; // the second is a place in Locker.Shown
    Wear Picked => Locker.Shown[wearRow];
    Outfit trying;       // what they've got on while they look: it may have something they haven't won yet
    float wearHeld;
    bool ownedOnly;      // the wardrobe passes over what isn't theirs yet
    Rect closetButton;   // on the screen, or empty

    /// <summary>Off to the closet, wherever they are.</summary>
    void ToCloset(Guest g)
    {
        clickFor = 0f;
        g.Set(Doing.Free);
        g.Go(Use.Wardrobe);
    }

    void OpenWardrobe(int p)
    {
        dresser = p;
        wearRow = 0;
        trying = profile.Outfit;
    }

    void CloseWardrobe(int p)
    {
        profile.SaveOutfit();
        party.Guests[p].Spin = 0f;
        party.Guests[p].Set(Doing.Free);
        Sfx.PlayLocal(Sound.Click);
    }

    void WardrobeKeys(int p)
    {
        if (Controls.LocalPressed(Controls.Action)) { CloseWardrobe(p); return; }
        if (Controls.InfoPressed()) OwnedOnly();
        if (Controls.LocalPressed(Controls.Up)) WearRow(wearRow - 1);
        if (Controls.LocalPressed(Controls.Down)) WearRow(wearRow + 1);
        int way = (Controls.LocalHeld(Controls.Right) ? 1 : 0) - (Controls.LocalHeld(Controls.Left) ? 1 : 0);
        if (Controls.LocalPressed(Controls.Right) || Controls.LocalPressed(Controls.Left)) { wearHeld = 0.4f; Try(way); }
        else if (way != 0 && (wearHeld -= Time.unscaledDeltaTime) <= 0f) { wearHeld = 0.13f; Try(way); }
        party.Guests[p].Spin = Picked == Wear.Back ? 150f : (Picked == Wear.Wrist ? 40f : 0f) + 14f * Mathf.Sin(Time.unscaledTime * 0.8f); // a watch is on their left
    }

    void WearRow(int row)
    {
        wearRow = (row + Outfit.Parts) % Outfit.Parts;
        trying = profile.Outfit; // what isn't theirs goes back on the hook
        Sfx.PlayLocal(Sound.Click, 0.4f, 1.3f);
    }

    void OwnedOnly()
    {
        ownedOnly = !ownedOnly;
        if (ownedOnly) trying = profile.Outfit; // what isn't theirs goes back on the hook
        Sfx.PlayLocal(Sound.Click, 0.6f, ownedOnly ? 1.3f : 0.9f);
    }

    void Try(int way)
    {
        if (way == 0) return;
        var wear = Picked;
        var all = Locker.All(wear);
        var of = profile;
        trying[wear] = Locker.Step(wear, trying[wear], way, of.Record, ownedOnly);
        if (of.Record.Has(all[trying[wear]])) of.Outfit[wear] = trying[wear];
        Sfx.PlayLocal(Sound.Click, 0.6f, 1.1f);
    }

    static string GameByName(string type)
    {
        if (type == Record.Chess) return "Chess, in the nook";
        foreach (var t in ScenarioTypes) if (t.Name == type) return GameName(t);
        return type;
    }

    void DrawWardrobe(float w, float h)
    {
        const float rowHeight = 52f;
        if (Rehearsing) DrawRehearsal(w, h);
        var of = profile;
        var r = new Rect(56, h / 2 - 471, 700, 942);
        Pixel.Window(r);
        Pixel.Badge(new Rect(r.x + 24, r.y + 24, 50, 50), dresser, 24);
        Pixel.Title(new Rect(r.x + 94, r.y + 24, 420, 50), "WARDROBE", 37, TextAnchor.MiddleLeft);
        int has = 0, all = 0;
        for (int i = 0; i < Outfit.Parts; i++) foreach (var item in Locker.All((Wear)i)) { all++; if (of.Record.Has(item)) has++; }
        UI.Pixels(new Rect(r.x + 32, r.y + 24, r.width - 60, 50), $"{UI.Colored(has.ToString(), Pixel.Gold)} of {all}", 37, Pixel.Mist, TextAnchor.MiddleRight);

        for (int i = 0; i < Outfit.Parts; i++)
        {
            var wear = Locker.Shown[i];
            var row = new Rect(r.x + 20, r.y + 96 + i * rowHeight, r.width - 40, rowHeight - 6);
            bool on = i == wearRow;
            if (UI.Hit(new Rect(row.x, row.y, 210, row.height), out _) && !on) WearRow(i);
            if (on) Pixel.Plate(new Rect(row.x, row.y, row.width, row.height - 4), Pixel.Night, false);
            UI.Pixels(new Rect(row.x + 14, row.y, 200, row.height), Locker.Titles[(int)wear], 37, on ? Pixel.Gold : Pixel.Mist, TextAnchor.MiddleLeft);
            var item = Locker.Of(trying, wear);
            bool mine = of.Record.Has(item);
            if (UI.Hit(new Rect(row.x + 215, row.y, 52, row.height), out _)) { if (!on) WearRow(i); Try(-1); }
            if (UI.Hit(new Rect(row.xMax - 56, row.y, 52, row.height), out _)) { if (!on) WearRow(i); Try(1); }
            float nudge = on && Pixel.Tick(0.7f) ? 3f : 0f;
            Pixel.Arrow(new Vector2(row.x + 241 - nudge, row.center.y - 2), 22, 3, on ? Pixel.Gold : Pixel.Mist);
            Pixel.Arrow(new Vector2(row.xMax - 30 + nudge, row.center.y - 2), 22, 1, on ? Pixel.Gold : Pixel.Mist);
            UI.Pixels(new Rect(row.x + 268, row.y, row.width - 326, row.height), item.Name, 37, mine ? Color.white : Pixel.Rose);
        }

        // What it takes to get what they're trying on.
        var foot = new Rect(r.x + 20, r.y + 96 + Outfit.Parts * rowHeight + 2, r.width - 40, 76);
        var chosen = Locker.Of(trying, Picked);
        UI.Fill(foot, UI.Alpha(Pixel.Ink, 0.45f));
        if (Picked == Wear.Entrance) UI.Pixels(foot, Entrances.About(trying.Comes), 34, Pixel.Mist);
        else if (of.Record.Has(chosen))
            UI.Pixels(foot, chosen.Need == Need.Free ? "Everybody has this one" : chosen.Need == Need.Buy ? "Bought: " + Catalogue.Money(chosen.Price) + " in the catalogue" : "Won: " + Locker.Ask(chosen, GameByName), 34, Pixel.Mist);
        else if (chosen.Need == Need.Buy)
        {
            int weeks = of.Savings.Coming(chosen.Name), saved = of.Savings.Cents;
            string how = weeks == 0 ? "It's outside the front door" : weeks > 0 ? $"In the mail: {weeks} more match{(weeks == 1 ? "" : "es")}" : of.Savings.Sealed && of.Savings.Order.Contains(chosen.Name) ? "Ordered: mail the envelope" : "Shop by mail: " + Catalogue.Money(chosen.Price);
            UI.Pixels(new Rect(foot.x, foot.y + 4, foot.width, 40), how, 34, Color.white);
            Pixel.Bar(new Rect(foot.x + 90, foot.y + 46, foot.width - 290, 20), weeks >= 0 ? 1f : Mathf.Clamp01(saved / (float)chosen.Price), Pixel.Green);
            UI.Pixels(new Rect(foot.xMax - 184, foot.y + 41, 170, 30), Catalogue.Money(saved) + " saved", 28, Pixel.Mist, TextAnchor.MiddleLeft);
        }
        else
        {
            int done = Mathf.Min(of.Record.Of(chosen.Need, chosen.Game), chosen.Count);
            UI.Pixels(new Rect(foot.x, foot.y + 4, foot.width, 40), Locker.Ask(chosen, GameByName), 34, Color.white);
            Pixel.Bar(new Rect(foot.x + 90, foot.y + 46, foot.width - 250, 20), done / (float)chosen.Count, Pixel.Gold);
            UI.Pixels(new Rect(foot.xMax - 144, foot.y + 41, 110, 30), $"{done} / {chosen.Count}", 28, Pixel.Mist, TextAnchor.MiddleLeft);
        }
        const float filter = 430f;
        string key = Controls.OnPad ? "Y" : "Q";
        if (Pixel.Button(new Rect(r.x + 20, r.yMax - 74, filter, 50), $"OWNED ONLY: {(ownedOnly ? "ON" : "OFF")} ({key})", 28, on: ownedOnly)) OwnedOnly();
        if (Pixel.Button(new Rect(r.x + 32 + filter, r.yMax - 74, r.width - 52 - filter, 50), "DONE")) CloseWardrobe(dresser);
    }

    // ------------------------------------------------------------------ over it all

    /// <summary>A window in the middle of the screen. Returns what's inside of it, under its title.</summary>
    static Rect Card(float w, float h, float wide, float high, string title)
    {
        var card = new Rect(w / 2 - wide / 2, h / 2 - high / 2, wide, high);
        Pixel.Window(card);
        Pixel.Title(new Rect(card.x, card.y + 38, card.width, 60), title, 46);
        return new Rect(card.x + 50, card.y + 130, card.width - 100, card.height - 160);
    }

    void DrawRoomMenu(float w, float h)
    {
        string send = visiting ? "GO BACK HOME" : Hosting ? "HANG UP" : rival == Rival.Bot ? "SEND THE BOT HOME" : null;
        var r = Card(w, h, 620f, send != null ? 570f : 490f, "LIVING ROOM");
        float y = r.y;
        bool Row(string label, bool danger = false)
        {
            bool hit = Pixel.Button(new Rect(r.x, y, r.width, 62), label, 47, danger);
            y += 80f;
            return hit;
        }
        if (Row("KEEP PLAYING")) Show(Over.None);
        if (Row("PLAY ONLINE")) Show(Over.Phone);
        if (Row("SETTINGS")) Show(Over.Settings);
        if (send != null && Row(send, true))
        {
            Show(Over.None);
            if (Online) ReturnToMenu("");
            else Invite(Rival.None);
        }
        if (Row("QUIT GAME", true)) Quit();
    }

    void DrawRoomSettings(float w, float h)
    {
        var r = Card(w, h, 640f, 754f, "SETTINGS");
        DrawSettings(r);
        if (Pixel.Button(new Rect(r.x, r.yMax - 60, r.width, 60), "BACK")) Show(settingsFrom == Over.Menu ? Over.Menu : Over.None);
    }

    /// <summary>The phone: ask a friend over, or go round to theirs.</summary>
    void DrawPhone(float w, float h)
    {
        var r = Card(w, h, 900f, visiting ? 700f : 880f, "PLAY ONLINE");
        float y = r.y;
        if (visiting) UI.Pixels(new Rect(r.x, y, r.width, 60), $"You're at a friend's place. {party.Count} of {Party.Most} here.", 37, Color.white);
        else if (!Hosting)
        {
            if (Pixel.Button(new Rect(r.x, y, r.width, 76), "INVITE FRIENDS TO YOUR ROOM", 47)) StartHosting();
            // The field comes before the rooms: rooms come and go, and it would lose its cursor.
            var typed = new Rect(r.x, r.y + 450f, r.width, 70f);
            // Enter joins, unless it's the same key press that opened the field.
            var e = Event.current;
            bool join = UI.Typing && e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter);
            UI.Pixels(new Rect(r.x, typed.y - 42f, r.width, 34), "SOMEWHERE ELSE", 34, Pixel.Gold, TextAnchor.MiddleLeft);
            joinAddress = UI.TextField(new Rect(r.x, typed.y, r.width - 188, 70), joinAddress, "Their IP address or PC name");
            join |= Pixel.Button(new Rect(r.xMax - 166, typed.y, 166, 70), "JOIN", 47);
            if (!string.IsNullOrEmpty(menuMessage)) UI.PixelText(new Rect(r.x, typed.yMax + 14f, r.width, 80), menuMessage, 32, Pixel.Rose);
            if (DrawNearby(new Rect(r.x, y + 100f, r.width, 290f))) return;
            if (join && joinAddress.Trim().Length > 0) { Join(joinAddress); return; }
        }
        else if (party.Count == Party.Most) UI.Pixels(new Rect(r.x, y, r.width, 60), "Everybody is here: that's a full house.", 37, Color.white);
        else
        {
            if (party.Count > 1) UI.Pixels(new Rect(r.x, y, r.width, 40), $"{party.Count} of {Party.Most} are here. There's room for more.", 34, Color.white);
            else UI.Pixels(new Rect(r.x, y, r.width, 40), "Up to three friends can come.", 34, Color.white);
            y += 42f;
            if (SteamLine.Up) { if (Pixel.Button(new Rect(r.x, y + 8f, r.width, 76), "INVITE STEAM FRIENDS", 47)) { Show(Over.Invite); return; } }
            else UI.Pixels(new Rect(r.x, y + 8f, r.width, 76), "Start Steam to invite friends from anywhere.", 37, Pixel.Rose);
            y += 100f;
            if (NetSession.Instance.Findable) { UI.Pixels(new Rect(r.x, y, r.width, 40), "On your network: they pick up the phone, and your room is there.", 34, Pixel.Gold); y += 42f; }
            UI.Pixels(new Rect(r.x, y, r.width, 40), $"{(NetSession.Instance.Findable ? "Anywhere else: without Steam, they" : "Without Steam, they")} type one of these (port {NetSession.Port}):", 34, Pixel.Mist);
            y += 52f;
            for (int i = 0; i < Mathf.Min(3, hostAddresses.Count); i++)
            {
                bool ts = hostAddresses[i].Contains("Tailscale");
                var row = new Rect(r.x + 90, y, r.width - 180, 62);
                Pixel.Box(row, ts ? Pixel.Team[1] : Pixel.Night, ts ? Color.white : Pixel.Mist);
                UI.Pixels(row, hostAddresses[i], 40, ts ? Color.white : Pixel.Mist);
                y += 70f;
            }
            if (hostAddresses.Count == 0) UI.Pixels(new Rect(r.x, y, r.width, 60), "No network addresses found. Are you connected?", 37, Pixel.Rose);
        }
        if (Online && Pixel.Button(new Rect(r.x, r.yMax - 136, r.width, 60), visiting ? "GO BACK HOME" : "HANG UP", danger: true)) { Show(Over.None); ReturnToMenu(""); return; }
        if (Pixel.Button(new Rect(r.x, r.yMax - 60, r.width, 60), "BACK")) Show(Over.None);
    }

    List<SteamFriend> askable = new List<SteamFriend>(); // Steam friends who are online
    readonly Dictionary<ulong, float> askedAt = new Dictionary<ulong, float>();
    float askableAt;
    int askPage;

    /// <summary>Which Steam friend to ask over. They get it in Steam's chat.</summary>
    void DrawInvite(float w, float h)
    {
        const int rows = 7;
        const float step = 70f;
        if (!Hosting) { Show(Over.Phone); return; }
        var r = Card(w, h, 900f, 880f, "STEAM FRIENDS");
        if (Event.current.type == EventType.Layout && Time.unscaledTime >= askableAt) // not halfway through a click
        {
            askableAt = Time.unscaledTime + 2f;
            askable = SteamLine.Friends();
        }
        int pages = Mathf.Max(1, (askable.Count + rows - 1) / rows);
        askPage = Mathf.Clamp(askPage, 0, pages - 1);
        UI.Pixels(new Rect(r.x, r.y, r.width, 40), "They need Steam and this game open. Then they accept in Steam's chat.", 34, Pixel.Mist);
        if (askable.Count == 0) UI.Pixels(new Rect(r.x, r.y + 60f, r.width, 60), SteamLine.Up ? "None of your Steam friends are online." : "Steam isn't running.", 37, Pixel.Rose);
        for (int i = 0; i < rows && askPage * rows + i < askable.Count; i++)
        {
            var friend = askable[askPage * rows + i];
            var row = new Rect(r.x, r.y + 54f + i * step, r.width, step - 10f);
            bool sent = askedAt.TryGetValue(friend.Id, out float at) && Time.unscaledTime - at < 10f;
            string label = sent ? $"{friend.Name}  ·  invited" : friend.Playing ? $"{friend.Name}  ·  in the game" : friend.Name;
            if (Pixel.Button(row, label, on: sent) && !sent && SteamLine.Invite(friend.Id)) askedAt[friend.Id] = Time.unscaledTime;
        }
        float foot = r.yMax - 136f;
        if (pages > 1)
        {
            if (Pixel.Button(new Rect(r.x, foot, 200, 60), "PREVIOUS")) askPage = (askPage + pages - 1) % pages;
            UI.Pixels(new Rect(r.x + 200, foot, r.width - 400, 60), $"{askPage + 1} of {pages}", 37, Pixel.Mist);
            if (Pixel.Button(new Rect(r.xMax - 200, foot, 200, 60), "NEXT")) askPage = (askPage + 1) % pages;
        }
        if (Pixel.Button(new Rect(r.x, r.yMax - 60, r.width, 60), "BACK")) Show(Over.Phone);
    }

    /// <summary>The rooms that are open on this network or at a Steam friend's, four at most: a click and you're there. True if that's what they did.</summary>
    bool DrawNearby(Rect r)
    {
        const float step = 62f;
        UI.Pixels(new Rect(r.x, r.y, r.width, 34), "OPEN ROOMS: STEAM FRIENDS AND YOUR NETWORK", 34, Pixel.Gold, TextAnchor.MiddleLeft);
        r.yMin += 42f;
        if (nearby.Count == 0)
        {
            var none = new Rect(r.x, r.y, r.width, step - 10f);
            UI.Fill(none, UI.Alpha(Pixel.Ink, 0.45f));
            UI.Pixels(none, "None yet. Looking" + Dots(), 34, Pixel.Mist);
            if (!SteamLine.Up) UI.Pixels(new Rect(r.x, r.y + step, r.width, step - 10f), "Start Steam to see your friends' rooms.", 34, Pixel.Mist);
        }
        for (int i = 0; i < Mathf.Min(4, nearby.Count); i++)
        {
            var room = nearby[i];
            var row = new Rect(r.x, r.y + i * step, r.width, step - 10f);
            string not = room.Version != NetSession.Version ? "another version of the game" : room.Here >= room.Most ? "full" : null;
            if (not != null)
            {
                UI.Fill(row, UI.Alpha(Pixel.Ink, 0.45f));
                UI.Pixels(row, $"{room.Name}  ·  {not}", 37, Pixel.Mist);
            }
            else if (Pixel.Button(row, $"{room.Name}  ·  {room.Here} of {room.Most} here")) { Join(room); return true; }
        }
        return false;
    }
}
