using Den;
using Den.Sim;
using UnityEngine;

/// <summary>
/// The kitchen, next to the nook: a fridge with what you've ordered in it. You open it, pick something, and eat it, and from then
/// on everybody in the room can see what you had (Den/DenTreats.cs). It does something for you in your next match: see
/// Den/Sim/Kitchen.cs for the menu and the rules, and here for how they get into a match. One snack a match.
/// </summary>
public partial class GameManager
{
    int cook;             // who stands at the fridge
    Food picking = Food.Pizza; // what they're about to take
    float pickHold;
    string fridgeSays;    // why not, for a moment
    Rect kitchenButton;   // on the screen, or empty

    /// <summary>What the two in this match had before it. The host's counts.</summary>
    readonly Perks perks = new Perks();
    bool others; // there's another game to swap this one for: only the host knows

    Fridge FridgeOf(int p) => profiles[Slot(p)].Fridge;

    // ------------------------------------------------------------------ the fridge

    /// <summary>Off to the fridge, wherever they are.</summary>
    void ToFridge(Guest g)
    {
        clickFor = 0f;
        g.Set(Doing.Free);
        g.Go(Use.Fridge);
    }

    void OpenFridge(int p)
    {
        if (party.AtFridge(party.Guests[p])) { Sfx.PlayLocal(Sound.Bump, 0.4f); return; }
        cook = p;
        var fridge = FridgeOf(p);
        if (fridge.Of(picking) == 0) foreach (var d in Kitchen.Menu) if (fridge.Of(d.Food) > 0) { picking = d.Food; break; }
        refused = -9f;
        Show(Over.Fridge);
        Sfx.PlayLocal(Sound.Shove, 0.35f, 1.7f);
    }

    /// <summary>Two on every shelf, so left and right, up and down.</summary>
    void FridgeKeys(float dt)
    {
        if (!Mine(cook) || !party.Guests[cook].Here || homeward[cook]) { Show(Over.None); return; } // they've gone home
        int who = Devices(cook);
        int x = (Controls.LocalHeld(who, Controls.Right) ? 1 : 0) - (Controls.LocalHeld(who, Controls.Left) ? 1 : 0), y = (Controls.LocalHeld(who, Controls.Down) ? 1 : 0) - (Controls.LocalHeld(who, Controls.Up) ? 1 : 0);
        bool pressed = Controls.LocalPressed(who, Controls.Right) || Controls.LocalPressed(who, Controls.Left) || Controls.LocalPressed(who, Controls.Up) || Controls.LocalPressed(who, Controls.Down);
        int now = (int)picking - 1;
        if (pressed && y > 0 && now / 2 == 2 || Controls.SwapPressed()) { ShutFridge(); return; }
        if (pressed) { pickHold = 0.35f; Reach(now, x, y); }
        else if ((x != 0 || y != 0) && (pickHold -= dt) <= 0f) { pickHold = 0.18f; Reach(now, x, y); }
        if (Controls.LocalPressed(who, Controls.Action)) { TakeFood(); return; }

        if (!Controls.LocalPointer(out var pos, clicks)) return;
        var pixel = new Vector2(pos.x * Screen.height + Screen.width * 0.5f, (pos.y + 0.5f) * Screen.height);
        if (MenuButton.Contains(new Vector2(pixel.x, Screen.height - pixel.y) / UI.Scale)) return;
        bool moved = (pos - mouseWas).sqrMagnitude > 1e-7f, down = false;
        mouseWas = pos;
        foreach (var e in clicks) down |= e.Down;
        var under = moved || down ? den.Dish(pixel) : Food.None;
        if (under == Food.None) return;
        PickFood(under);
        if (down) TakeFood();
    }

    void Reach(int now, int x, int y) => PickFood((Food)(1 + Mathf.Clamp(now / 2 + y, 0, 2) * 2 + Mathf.Clamp(now % 2 + x, 0, 1)));

    void PickFood(Food food)
    {
        if (food == picking) return;
        picking = food;
        refused = -9f;
        Sfx.PlayLocal(Sound.Click, 0.35f, 1.3f);
    }

    void ShutFridge()
    {
        Show(Over.None);
        Sfx.PlayLocal(Sound.Land, 0.6f, 0.8f);
    }

    /// <summary>One snack a match: whoever has had something plays first.</summary>
    void TakeFood()
    {
        var fridge = FridgeOf(cook);
        var g = party.Guests[cook];
        fridgeSays = fridge.Eaten != Food.None ? $"You've already had {Kitchen.Of(fridge.Eaten).Name.ToLower()}: play a match first"
            : fridge.Of(picking) == 0 ? "None left" : party.AtFridge(g) ? "Somebody else is eating in here" : null;
        if (fridgeSays != null) { refused = Time.unscaledTime; Sfx.PlayLocal(Sound.Bump, 0.5f); return; }
        fridge.Eat(picking);
        profiles[Slot(cook)].SaveFridge();
        Show(Over.None);
        g.Eat(picking);
        Sfx.PlayLocal(Sound.Pickup, 0.35f, 0.9f);
    }

    /// <summary>What the kitchen needs to know to show it.</summary>
    void ShowKitchen()
    {
        den.Kitchen.Browsed = over == Over.Fridge;
        den.Kitchen.Chosen = over == Over.Fridge ? picking : Food.None;
        int whose = over == Over.Fridge ? cook : Me;
        for (int p = 0; p < Party.Most; p++) if (Mine(p) && party.Guests[p].Now == Doing.Snacking) whose = p;
        den.Kitchen.Stock = FridgeOf(whose);
    }

    /// <summary>What they're about to eat, under the shelves.</summary>
    void DrawFridge(float w, float h)
    {
        var fridge = FridgeOf(cook);
        var dish = Kitchen.Of(picking);
        Pixel.Title(new Rect(34, 28, 700, 50), "THE FRIDGE", 45, TextAnchor.MiddleLeft);
        if (Pixel.Button(MenuButton, "BACK")) { ShutFridge(); return; }
        Pixel.Edge(MenuButton);
        bool no = Time.unscaledTime - refused < 3f;
        int left = fridge.Of(picking);
        var r = new Rect(w / 2f - 520f, h - 250f, 1040f, 142f);
        Pixel.Window(r);
        Pixel.Snack(new Rect(r.x + 26f, r.y + 23f, 96f, 96f), picking, left > 0 ? 1f : 0.35f);
        Pixel.Title(new Rect(r.x + 146f, r.y + 14f, r.width - 330f, 54f), dish.Name.ToUpper(), 49, TextAnchor.MiddleLeft);
        UI.Pixels(new Rect(r.xMax - 200f, r.y + 14f, 174f, 54f), left > 0 ? "x " + left : "None left", 37, left > 0 ? Pixel.Gold : Pixel.Rose, TextAnchor.MiddleRight);
        string say = no ? fridgeSays : dish.Does;
        UI.Pixels(new Rect(r.x + 146f, r.y + 80f, r.width - 170f, 44f), say, UI.MeasurePixels(say, 34) > r.width - 176f ? 28 : 34, no ? Pixel.Rose : Color.white, TextAnchor.MiddleLeft);
        if (den.Find(Floor.OnShelf(picking) + new Vector3(0f, 0.15f, 0f), out var top)) Pixel.Arrow(top / UI.Scale - new Vector2(0f, Pixel.Tick(0.6f) ? 0f : 6f), 26f, 2, Pixel.Gold);
        bool padded = Controls.WalksOnPad(Devices(cook)), second = Devices(cook) == 1;
        string how = padded ? "Stick to choose, A to eat it, Y to leave" : second ? "Arrows to choose, Enter to eat it, down again to leave" : "WASD to choose, Space to eat it, or click  ·  Esc to leave";
        Pixel.Say(new Rect(34, h - 60, w - 68, 40), $"{UI.Colored("One snack a match, and everybody can see what you had", Pixel.Gold)}  ·  {how}", 34, Color.white, TextAnchor.MiddleLeft);
    }

    // ------------------------------------------------------------------ what you hear

    /// <summary>The door, the microwave and the chewing, whoever it is. Passed: see Heard.</summary>
    void HeardEating(int p, Guest g, System.Func<Doing, float, bool> Passed)
    {
        if (g.Now == Doing.Snacking && g.Snack != Food.None)
        {
            bool At(float when) => Passed(Doing.Snacking, when);
            if (At(0.12f) && !(Mine(p) && p == cook)) Sfx.PlayLocal(Sound.Shove, 0.35f, 1.7f); // ours has been open for a while
            if (At(Kitchen.GrabAt)) Sfx.PlayLocal(Sound.Empty, 0.5f, 0.8f);
            if (At(Kitchen.ShutAt - 0.03f)) Sfx.PlayLocal(Sound.Land, 0.6f, 0.8f);
            if (Kitchen.Hot(g.Snack))
            {
                if (At(Kitchen.NextAt - 0.12f) || At(Kitchen.DingAt + 0.14f)) Sfx.PlayLocal(Sound.Bolt, 0.25f, 1.6f);
                if (At(Kitchen.HumAt - 0.03f) || At(Kitchen.DoneAt - 0.03f)) Sfx.PlayLocal(Sound.Land, 0.4f, 1.5f);
                if (At(Kitchen.HumAt)) Sfx.PlayLocal(Sound.MicroHum, 0.4f);
                if (At(Kitchen.DingAt)) Sfx.PlayLocal(Sound.Ding, 0.6f, 1.5f);
            }
            for (int bite = 0; bite < Kitchen.Bites; bite++) if (At(Kitchen.BiteAt(g.Snack, bite))) Sfx.PlayLocal(g.Snack == Food.Soda ? Sound.Gulp : Sound.Munch, 0.5f, g.Snack == Food.Mac ? 0.75f : 1f + 0.05f * bite);
            if (At(Kitchen.EatenAt(g.Snack)))
            {
                switch (g.Snack)
                {
                    case Food.Pizza: Sfx.PlayLocal(Sound.Brace, 0.6f, 1.2f); break;
                    case Food.Wings: Sfx.PlayLocal(Sound.Ignite, 0.6f, 1.2f); break;
                    case Food.Cookie: Sfx.PlayLocal(Sound.Heal, 0.5f, 1.3f); break;
                    case Food.Soda: Sfx.PlayLocal(Sound.Burp, 0.6f); break;
                    case Food.Mac: Sfx.PlayLocal(Sound.Coins, 0.5f); break;
                    case Food.Garlic: Sfx.PlayLocal(Sound.Spray, 0.35f, 0.7f); break;
                }
                var dish = Kitchen.Of(g.Snack);
                if (Mine(p)) Toast(dish.Name, dish.Short, Tint(p));
            }
        }
        else if (g.Fed == Food.Soda && g.Now != Doing.Entering && Mathf.Repeat(Time.unscaledTime + p * 5f, 11f) < Time.unscaledDeltaTime) Sfx.PlayLocal(Sound.Burp, 0.16f, 1.15f);
    }

    // ------------------------------------------------------------------ in a match

    /// <summary>What they've had shows for as long as it's in their fridge's books, also after a night at home.</summary>
    void Digest(int p, Guest g) { if (g.Here && g.Now != Doing.Snacking) g.Fed = FridgeOf(p).Eaten; }

    /// <summary>A match has begun, and it's been eaten for that.</summary>
    void Spend(int p)
    {
        party.Guests[p].Fed = Food.None;
        if (!Mine(p) || FridgeOf(p).Eaten == Food.None) return;
        FridgeOf(p).Eaten = Food.None;
        profiles[Slot(p)].SaveFridge();
    }

    /// <summary>The first match on it, on the machine that runs it. There's nothing left of it for a rematch.</summary>
    void ServePerks()
    {
        Food Had(int side) => side == 1 && Bot.Active ? Food.None : party.Guests[Make.Seats[side]].Fed;
        perks.Begin(Had(0), Had(1));
        for (int side = 0; side < 2; side++) if (side == 0 || !Bot.Active) Spend(Make.Seats[side]); // whoever watches a bot play keeps theirs
    }

    /// <summary>Somebody always leaves something: an empty fridge gets a leftover after a match.</summary>
    void Leftover(int p)
    {
        var fridge = FridgeOf(p);
        if (fridge.Count > 0) return;
        var dish = Kitchen.Menu[Random.Range(0, Kitchen.Menu.Length)];
        fridge.Put(dish.Food);
        profiles[Slot(p)].SaveFridge();
        Toast(dish.Name, "Leftovers in the fridge", Tint(p));
    }

    bool MaySwap(int side) => phase == Phase.Briefing && !Wild && others && perks.MaySwap(side);

    /// <summary>The fortune cookie said so: another game instead of this one, which goes back under the others.</summary>
    void SwapGame(int side)
    {
        if (phaseTimer > 0f || !MaySwap(side) || !perks.Swap(side)) return;
        var old = current.GetType();
        DestroyCurrent();
        lastType = DrawScenario();
        if (!deck.Contains(old)) deck.Add(old);
        Sfx.Play(Sound.Heal, 0.8f, 1.3f);
        Stage(lastType);
    }

    /// <summary>Next to the score, except during a game: what both had, and before a round what it still does. A cookie is used here.</summary>
    void DrawSnacks(float w)
    {
        if (Wild) return;
        int me = NetSession.Watching ? 2 : LocalPlayer; // 2: neither
        float half = Mathf.Min(RoundsToWin, 5) * 30f + 160f; // the score's
        for (int p = 0; p < 2; p++)
        {
            var dish = Kitchen.Of(perks.Ate[p]);
            if (dish == null) continue;
            bool on = perks.On(p), did = phase == Phase.Result && perks.Did == dish.Food && perks.By == p, swap = MaySwap(p) && (me < 0 || p == me) && !Paused;
            string what = swap ? $"Press {(me < 0 && p == 1 ? "Down" : "S")} to swap this game" : on ? dish.Short : did ? "That was it" : perks.Off(p) ? "Off: the other one had garlic" : "Used up";
            float text = Mathf.Max(UI.MeasurePixels(dish.Name, 28), UI.MeasurePixels(what, 28)), wide = 64f + text + 22f;
            bool room = phase == Phase.Briefing && wide < w / 2f - half - 30f; // around a game its own things may be there
            if (!room) wide = 64f;
            var r = new Rect(p == 0 ? w / 2f - half - 12f - wide : w / 2f + half + 12f, 18f, wide, 64f);
            Pixel.Box(r);
            if (swap)
            {
                if (UI.Hit(r, out bool hot))
                {
                    if (IsClient) NetSession.Press(Controls.Down); // the host keeps track
                    else { SwapGame(p); return; }
                }
                if (hot || Pixel.Tick(0.8f)) Pixel.Ring(r, 0f, Pixel.Line, Pixel.Gold);
            }
            else if (did && Pixel.Tick(0.4f)) Pixel.Ring(r, 0f, Pixel.Line, Pixel.Gold);
            Pixel.Snack(new Rect(r.x + 8f, r.y + 8f, 48f, 48f), dish.Food, on || did ? 1f : 0.35f);
            if (!room) continue;
            UI.Pixels(new Rect(r.x + 66f, r.y + 5f, text + 10f, 28f), dish.Name, 28, on || did ? Pixel.TeamInk[p] : Pixel.Mist, TextAnchor.MiddleLeft);
            UI.Pixels(new Rect(r.x + 66f, r.y + 32f, text + 10f, 26f), what, 28, swap ? Pixel.Gold : on || did ? Color.white : Pixel.Mist, TextAnchor.MiddleLeft);
        }
    }
}
