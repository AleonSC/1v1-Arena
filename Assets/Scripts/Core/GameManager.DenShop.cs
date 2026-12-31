using System.Collections.Generic;
using Den;
using Den.Sim;
using UnityEngine;

/// <summary>
/// The mail-order catalogue in the living room: turning its pages, filling in the order, the money that goes with it, and what
/// happens at the front door. The rules are in Den/Sim/Shop.cs, and what lies about in the room is in Den/DenShop.cs.
/// </summary>
public partial class GameManager
{
    const float FlipTime = 0.32f, SealTime = 1.5f;
    int reader;                              // whose catalogue it is
    int spread, place;                       // the pages it's open at, and what they point at: 0 to 5, or something on the order form
    const int Envelope = Catalogue.PerSpread, ByMail = Envelope + 1, ByWorm = Envelope + 2; // from the top down it's the two ways to send it, and then the envelope
    float flipped = 9f, sealedFor = -1f, shopSaid = -9f, shopHold;
    int flipFrom;
    string shopSays = "";
    Vector2 shopMouse;
    readonly int[] rung = new int[Party.Most]; // how many parcels they've been told about
    readonly int[] made = new int[2];        // what each side has made in this match so far, in cents

    Savings Wallet(int p) => profile.Savings;

    // ------------------------------------------------------------------ the front door

    /// <summary>What the front door is good for just now: with an order in their hand it's the mail slot, and with a parcel outside it's that.</summary>
    Use Really(Use what, int p)
    {
        if (what != Use.Door || !Mine(p)) return what;
        var s = Wallet(p);
        return s.Sealed ? Use.Mail : s.Waiting > 0 ? Use.Parcel : what;
    }

    /// <summary>Every frame in the room, for a guest who's played here.</summary>
    void StepMail(int p, Guest g)
    {
        var s = Wallet(p);
        if (s.Armful.Count > 0 && g.Now != Doing.Wormhole && g.Now != Doing.Unboxing) s.Drop(); // called away: it's all at the door now
        g.Letter = s.Sealed;
        g.Parcels = s.Waiting;
        g.Worm = s.Sealed ? s.Worm : s.Armful.Count > 0;
        g.Point(spread, over == Over.Catalogue && reader == p ? Mathf.Min(place, Envelope) : 0); // so that the others see them leaf through it
        if (!InDen || !g.Here || ComingIn(g)) return;
        if (g.Now == Doing.Reading && g.Clock > Guest.LeanTime - 0.15f && over == Over.None) OpenCatalogue(p);
        if (g.Parcels < rung[p]) rung[p] = g.Parcels;
        if (g.Parcels <= rung[p] || g.Now == Doing.Dressing) return;
        // Ding, dong.
        bool one = g.Parcels - rung[p] == 1;
        rung[p] = g.Parcels;
        Sfx.PlayLocal(Sound.Ding, 0.7f, 1.05f);
        bellFor = 0.45f;
        Toast(one ? "Package for you!" : "Packages for you!", "At the front door", Tint(p));
    }

    float bellFor;
    void Bell(float dt)
    {
        if (bellFor > 0f && (bellFor -= dt) <= 0f) Sfx.PlayLocal(Sound.Ding, 0.7f, 0.84f);
    }

    /// <summary>What there is to hear of the mail, whoever it is, and for our own guests what comes of it.</summary>
    void MailHeard(int p, System.Func<Doing, float, bool> passed)
    {
        if (passed(Doing.Mailing, 0.55f)) Sfx.PlayLocal(Sound.Creak, 0.4f, 1.9f);
        if (passed(Doing.Mailing, Guest.MailedAt))
        {
            Sfx.PlayLocal(Sound.Mallet, 0.4f, 1.5f);
            if (Mine(p) && Wallet(p).Sealed)
            {
                var s = Wallet(p);
                int weeks = 0;
                foreach (string n in s.Order) weeks = Mathf.Max(weeks, Catalogue.Of(n).Weeks);
                s.Mail();
                profile.SaveSavings();
                Toast("It's in the mail!", $"Allow {Matches(weeks)} for delivery", Tint(p));
            }
        }
        WormHeard(p, passed);
        if (passed(Doing.Fetching, Guest.LiftedAt)) Sfx.PlayLocal(Sound.Pickup, 0.4f, 0.8f);
        if (passed(Doing.Unboxing, 0.45f)) Sfx.PlayLocal(Sound.Land, 0.4f, 0.7f);
        if (passed(Doing.Unboxing, 0.65f)) Sfx.PlayLocal(Sound.Snap, 0.6f, 0.9f);
        if (passed(Doing.Unboxing, 1.15f)) Sfx.PlayLocal(Sound.Crumble, 0.35f, 1.6f);
        if (passed(Doing.Unboxing, Guest.OpenedAt))
        {
            Sfx.PlayLocal(Sound.Cheer, 0.45f, 1.15f);
            if (Mine(p)) OpenParcel(p);
        }
    }

    /// <summary>The same for the wormhole: it takes the envelope, and gives the parcel.</summary>
    void WormHeard(int p, System.Func<Doing, float, bool> passed)
    {
        if (passed(Doing.Wormhole, 0.55f)) Sfx.PlayLocal(Sound.Creak, 0.4f, 1.9f);
        if (passed(Doing.Wormhole, Wormhole.Opens)) Sfx.PlayLocal(Sound.WormOpen, 0.75f);
        if (passed(Doing.Wormhole, Wormhole.LetGo))
        {
            Sfx.PlayLocal(Sound.WormTake, 0.8f);
            if (Mine(p) && Wallet(p).Mail()) profile.SaveSavings();
        }
        if (passed(Doing.Wormhole, Wormhole.Arrives - 0.5f)) Sfx.PlayLocal(Sound.WormGive, 0.9f);
        if (passed(Doing.Wormhole, Wormhole.Caught))
        {
            Sfx.PlayLocal(Sound.Land, 0.6f, 0.6f);
            if (Mine(p)) Toast("Package for you!", "That was quick", Tint(p));
        }
        if (passed(Doing.Wormhole, Wormhole.Shut)) Sfx.PlayLocal(Sound.WormShut, 0.8f);
    }

    /// <summary>All of an order is in the wormhole's one parcel: clothes go straight on, and the rest where it belongs.</summary>
    void OpenArmful(int p)
    {
        var of = profile;
        var all = of.Savings.Unpack(of.Record);
        foreach (string name in all)
        {
            var food = Catalogue.Snack(name);
            if (food != Food.None) { of.Fridge.Put(food); groceries.Add(food); continue; }
            moved = MoveIn(name) ?? moved;
            if (Catalogue.Find(name, out Wear kind, out int number)) of.Outfit[kind] = number;
        }
        if (all.Count == 1) unpacked = all[0];
        else if (groceries.Count == all.Count) unpacked = "Midnight snacks";
        else
        {
            unpacked = "The whole order";
            moved = string.Join(", ", all.GetRange(0, Mathf.Min(all.Count, 4))) + (all.Count > 4 ? $" and {all.Count - 4} more" : "");
        }
        of.SaveOutfit();
        of.SaveFridge();
        of.SaveSavings();
        Sfx.PlayLocal(Sound.Win, 0.5f, 1.25f);
        Unlocked(p, of);
    }

    /// <summary>It's theirs, and it's on them before anyone has seen them change. Food goes in the fridge, all that has come at once.</summary>
    void OpenParcel(int p)
    {
        var of = profile;
        groceries.Clear();
        moved = null;
        if (of.Savings.Armful.Count > 0) { OpenArmful(p); return; }
        if (Catalogue.Snack(of.Savings.Next ?? "") != Food.None)
        {
            groceries.AddRange(of.Savings.Groceries());
            foreach (var food in groceries) of.Fridge.Put(food);
            unpacked = groceries.Count == 1 ? Kitchen.Of(groceries[0]).Name : "Midnight snacks";
            of.SaveSavings();
            of.SaveFridge();
            Sfx.PlayLocal(Sound.Win, 0.5f, 1.25f);
            return;
        }
        unpacked = of.Savings.Open(of.Record);
        if (unpacked == null) return;
        moved = MoveIn(unpacked);
        if (Catalogue.Find(unpacked, out Wear kind, out int number)) { of.Outfit[kind] = number; of.SaveOutfit(); }
        Sfx.PlayLocal(Sound.Win, 0.5f, 1.25f);
        of.SaveSavings();
        Unlocked(p, of);
    }
    string unpacked, moved; // and where it is now, if it's for the bedroom
    readonly List<Food> groceries = new List<Food>(); // what was in the last parcel, if that was food

    /// <summary>What it says under whoever has a parcel open.</summary>
    void DrawUnpacking(float w, float h)
    {
        var g = party.Guests[dresser];
        if (g.Clock < Guest.OpenedAt || unpacked == null) return;
        string name = unpacked.ToUpper() + "!";
        Pixel.Title(new Rect(0f, h - 210f, w, 100f), name, Pixel.Fitting(name, w - 200f, 74));
        for (int i = 0; i < groceries.Count; i++) Pixel.Snack(new Rect(w / 2f - groceries.Count * 60f + i * 120f + 12f, h - 316f, 96f, 96f), groceries[i]);
        Pixel.Say(new Rect(0f, h - 106f, w, 40f), groceries.Count > 0 && moved == null ? "Off to the fridge with it. Only slightly older than it looked in the picture" : moved ?? "Only slightly bigger than it looked in the picture", 34, Color.white);
    }

    // ------------------------------------------------------------------ money

    /// <summary>A round is over. Winning it pays a little.</summary>
    void Paid(int side, Profile of)
    {
        if (gains[side] <= 0) return;
        Pay(side, of, Savings.Round * gains[side]);
        of.SaveSavings();
    }

    void Pay(int side, Profile of, int cents)
    {
        of.Savings.Earn(cents);
        made[side] += cents;
    }

    int Prize => Savings.Prize(gamesOn, ScenarioTypes.Length, RoundsToWin);
    int Allowance => Savings.Allowance(RoundsToWin);

    /// <summary>The match is over, and a week goes by in the mail. Whoever won a round of it gets their allowance, and the winner the prize on top.</summary>
    void PaidOut(int side, bool won, Profile of)
    {
        of.Savings.Week();
        bool earned = made[side] > 0;
        if (earned) Pay(side, of, Allowance);
        if (won) Pay(side, of, Prize);
        of.SaveSavings();
        int p = Make.Seats[side];
        Sfx.PlayLocal(Sound.Coins, 0.6f, won ? 1f : 0.85f);
        Toast($"+{Catalogue.Money(made[side])}  ·  {Catalogue.Money(of.Savings.Cents)} saved", won ? $"{Catalogue.Money(Allowance)} allowance + {Catalogue.Money(Prize)} prize + rounds" : earned ? $"{Catalogue.Money(Allowance)} allowance + rounds" : "Win a round to get your allowance", Tint(p));
    }

    // ------------------------------------------------------------------ the pages

    void OpenCatalogue(int p)
    {
        reader = p;
        place = 0; flipped = 9f; sealedFor = -1f; shopSaid = -9f;
        Show(Over.Catalogue);
        Sfx.PlayLocal(Sound.Click, 0.5f, 0.8f);
        var s = Wallet(p);
        if (!s.Sealed) return;
        s.Unseal();
        profile.SaveSavings();
        ShopSay("You open the envelope again. The money's all there.");
    }

    void CloseCatalogue()
    {
        Show(Over.None);
        if (Mine(reader)) { profile.SaveSavings(); party.Guests[reader].StandUp(); }
        Sfx.PlayLocal(Sound.Click, 0.5f, 0.7f);
    }

    void ShopSay(string what) { shopSays = what; shopSaid = Time.unscaledTime; }

    void CatalogueKeys(float dt)
    {
        var g = party.Guests[reader];
        if (!Mine(reader) || !g.Here || homeward[reader] || g.Now != Doing.Reading) { Show(Over.None); return; } // they've gone home, or into a match
        flipped += dt;
        if (sealedFor >= 0f)
        {
            float was = sealedFor;
            sealedFor += dt;
            if (was < 0.55f && sealedFor >= 0.55f) Sfx.PlayLocal(Sound.Coins, 0.7f, 1f);
            if (was < 1.0f && sealedFor >= 1.0f) Sfx.PlayLocal(Sound.Snap, 0.5f, 1.2f);
            if (sealedFor < SealTime) return;
            CloseCatalogue();
            if (Wallet(reader).Worm) Toast("Now send it off", "The slot in the front door has begun to glow", Tint(reader));
            else Toast("Now mail it", "Take it to the slot in the front door", Tint(reader));
            return;
        }
        if (Controls.LocalAway()) { CloseCatalogue(); return; }
        if (Controls.LocalPressed(Controls.Action)) { if (place == Envelope) SealIt(); else if (place > Envelope) ShipIt(place == ByWorm); else TickIt(place); return; }
        int x = (Controls.LocalHeld(Controls.Right) ? 1 : 0) - (Controls.LocalHeld(Controls.Left) ? 1 : 0), y = (Controls.LocalHeld(Controls.Down) ? 1 : 0) - (Controls.LocalHeld(Controls.Up) ? 1 : 0);
        if (Controls.LocalPressed(Controls.Left) || Controls.LocalPressed(Controls.Right) || Controls.LocalPressed(Controls.Up) || Controls.LocalPressed(Controls.Down)) { shopHold = 0.4f; PointTo(x, y); }
        else if (x == 0 && y == 0) shopHold = 0.4f;
        else if ((shopHold -= dt) <= 0f) { shopHold = 0.2f; PointTo(x, y); }
    }

    /// <summary>The next thing over. Past the edge of a page it's the next pages, and below the last row it's the order form.</summary>
    void PointTo(int x, int y)
    {
        if (place >= Envelope)
        {
            if (y > 0 && place != Envelope) place = place == ByMail ? ByWorm : Envelope;
            else if (y < 0) place = place == Envelope ? ByWorm : place == ByWorm ? ByMail : Catalogue.PerSpread - 1;
            else if (x != 0) TurnPage(x);
            else return;
            if (place < Envelope && Catalogue.Single(spread)) place = 0;
        }
        else if (Catalogue.Single(spread))
        {
            if (y > 0) place = ByMail;
            else if (x != 0) { if (!TurnPage(x)) return; place = x > 0 ? 0 : Catalogue.Rows; }
            else return;
        }
        else
        {
            int page = place / Catalogue.Rows + x, row = place % Catalogue.Rows + y;
            if (row >= Catalogue.Rows) place = ByMail;
            else if (page < 0 || page >= Catalogue.Pages) { if (!TurnPage(x)) return; place = Catalogue.Single(spread) ? 0 : (x > 0 ? 0 : Catalogue.Rows) + Mathf.Max(0, row); }
            else place = page * Catalogue.Rows + Mathf.Max(0, row);
        }
        Sfx.PlayLocal(Sound.Click, 0.3f, 1.3f);
    }

    bool TurnPage(int way)
    {
        int to = spread + (way > 0 ? 1 : -1);
        if (to < 0 || to >= Catalogue.Spreads.Length || flipped < FlipTime * 0.7f) return false;
        flipFrom = spread;
        spread = to;
        flipped = 0f;
        if (Catalogue.Single(spread) && place < Envelope) place = 0;
        Sfx.PlayLocal(Sound.Empty, 0.5f, way > 0 ? 1.7f : 1.5f);
        return true;
    }

    void TickIt(int at)
    {
        var s = Wallet(reader);
        string name = Catalogue.Name(spread * Catalogue.PerSpread + at);
        if (name == null) return;
        var item = Catalogue.Of(name);
        bool off = s.Order.Contains(name);
        if (!off && Snacks(name) >= Fridge.Most) { ShopSay("The fridge is full of those."); Sfx.PlayLocal(Sound.Bump, 0.5f); return; }
        if (s.Tick(name, profile.Record))
        {
            ShopSay(off ? "Crossed out. Who needs it anyway." : $"On the order! {Catalogue.Money(s.Left)} left.");
            Sfx.PlayLocal(Sound.Bolt, 0.35f, off ? 1.1f : 1.6f);
            return;
        }
        int weeks = s.Coming(name);
        ShopSay(profile.Record.Has(item) ? $"You have it already. It's in the {(Furniture.Find(name) is var piece && piece < 0 ? "wardrobe" : (Storeroom.Of(profile.Nest, Owns) >> piece & 1) != 0 ? "basement" : "bedroom")}." : weeks == 0 ? "It's outside the front door!" : weeks > 0 ? "It's in the mail." : $"You're {Catalogue.Money(s.Short(name))} short{(s.Worm && item.Price <= s.Left ? " with the wormhole" : "")}.");
        Sfx.PlayLocal(Sound.Bump, 0.5f);
    }

    static string Matches(int weeks) => weeks == 1 ? "1 match" : weeks + " matches";

    /// <summary>How many of it are in the reader's fridge.</summary>
    int Snacks(string name) => profile.Fridge.Of(Catalogue.Snack(name));

    /// <summary>How it's to be sent.</summary>
    void ShipIt(bool worm)
    {
        var s = Wallet(reader);
        if (s.Worm == worm) { ShopSay(worm ? "It goes through the wormhole." : "It goes by regular mail."); Sfx.PlayLocal(Sound.Click, 0.4f, 1.1f); return; }
        if (!s.Ship(worm)) { ShopSay($"You're {Catalogue.Money(Savings.Fare - s.Left)} short for the wormhole."); Sfx.PlayLocal(Sound.Bump, 0.5f); return; }
        ShopSay(worm ? "Through the wormhole! It'll be here right away." : "Regular mail it is. Patience is free.");
        Sfx.PlayLocal(Sound.Bolt, 0.35f, worm ? 1.8f : 1.3f);
    }

    void SealIt()
    {
        var s = Wallet(reader);
        if (s.Order.Count == 0) { ShopSay("Pick something first."); Sfx.PlayLocal(Sound.Bump, 0.5f); return; }
        if (!s.Seal()) return;
        profile.SaveSavings();
        sealedFor = 0f;
        Sfx.PlayLocal(Sound.Empty, 0.6f, 1.2f);
    }

    // ---- what it looks like

    static Texture2D shopSheet, snackSheet, blingSheet;
    static readonly Color Newsprint = Pixel.Hue(0xf6efde), Newsink = Pixel.Hue(0x2a2320), Faded = Pixel.Hue(0x7b7060), Marker = Pixel.Hue(0xd02a22), Header = Pixel.Hue(0x24508c);

    /// <summary>Part of Shop.png, in its pixels from the top left. base.py has the same places.</summary>
    static void Print(Rect r, float x, float y, float wide, float high, float alpha = 1f)
    {
        if (shopSheet == null) shopSheet = Resources.Load<Texture2D>("Den/Shop");
        if (shopSheet == null) return;
        var old = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, alpha * old.a);
        GUI.DrawTextureWithTexCoords(r, shopSheet, new Rect((x + 1.5f) / 2048f, 1f - (y + high - 1.5f) / 2048f, (wide - 3f) / 2048f, (high - 3f) / 2048f));
        GUI.color = old;
    }

    /// <summary>How many photos there was room for in Shop.png. Those of what's to wear after that are in Bling.png.</summary>
    const int Printed = 24;

    /// <summary>The photo of something in the catalogue: 340 pixels, six in a row, or three for food and jewellery, which have sheets of their own.</summary>
    static void Photo(Rect r, int number, Food food, float alpha)
    {
        if (food != Food.None) OneOfSix(r, ref snackSheet, "Den/Snacks", (int)food - 1, 1f);
        else if (number >= Catalogue.Homely) FurniturePhoto(r, number - Catalogue.Homely, alpha);
        else if (number >= Printed) OneOfSix(r, ref blingSheet, "Den/Bling", number - Printed, alpha);
        else Print(r, number % 6 * 340f, number / 6 * 340f, 340f, 340f, alpha);
    }

    static void OneOfSix(Rect r, ref Texture2D sheet, string file, int i, float alpha)
    {
        if (sheet == null) sheet = Resources.Load<Texture2D>(file);
        if (sheet == null) return;
        var old = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, alpha * old.a);
        GUI.DrawTextureWithTexCoords(r, sheet, new Rect((i % 3 * 340f + 1.5f) / 1020f, 1f - (i / 3 * 340f + 338.5f) / 680f, 337f / 1020f, 337f / 680f));
        GUI.color = old;
    }

    static void PrintTurned(Rect r, float turn, float x, float y, float wide, float high)
    {
        var was = GUI.matrix;
        Vector3 mid = r.center;
        GUI.matrix = was * Matrix4x4.TRS(mid, Quaternion.Euler(0f, 0f, turn), Vector3.one) * Matrix4x4.Translate(-mid);
        Print(r, x, y, wide, high);
        GUI.matrix = was;
    }

    /// <summary>A bill or a coin, by its place in Catalogue.Kinds.</summary>
    static void Money(Vector2 mid, float wide, int kind, float turn)
    {
        if (kind < Catalogue.Bills) PrintTurned(new Rect(mid.x - wide / 2f, mid.y - wide * 0.213f, wide, wide * 0.426f), turn, 512f * kind, 1360f, 512f, 218f);
        else PrintTurned(new Rect(mid.x - wide / 2f, mid.y - wide / 2f, wide, wide), turn, 128f * (kind - Catalogue.Bills), 1578f, 128f, 128f);
    }

    /// <summary>That much money, laid out: the bills fanned over each other, the coins in a row underneath.</summary>
    static void Cash(Rect r, int cents)
    {
        var n = Catalogue.Cash(cents);
        int bills = 0, coins = 0;
        for (int i = 0; i < n.Length; i++) if (i < Catalogue.Bills) bills += n[i]; else coins += n[i];
        float wide = 176f, step = bills > 1 ? Mathf.Min(60f, (r.width - wide) / (bills - 1)) : 0f, x = r.center.x - step * (bills - 1) / 2f;
        for (int i = 0, k = 0; i < Catalogue.Bills; i++)
            for (int j = 0; j < n[i]; j++, k++) Money(new Vector2(x + step * k, r.y + 46f + 7f * Mathf.Sin(k * 2.4f)), wide, i, 5f * Mathf.Sin(k * 1.7f + 0.4f));
        float size = 46f, gap = coins > 1 ? Mathf.Min(50f, (r.width - size) / (coins - 1)) : 0f, left = r.center.x - gap * (coins - 1) / 2f;
        for (int i = Catalogue.Bills, k = 0; i < n.Length; i++)
            for (int j = 0; j < n[i]; j++, k++) Money(new Vector2(left + gap * k, r.y + (bills > 0 ? 124f : 70f) + 3f * Mathf.Sin(k * 1.9f)), i == 4 ? size : i == 5 ? size * 0.76f : i == 6 ? size * 0.88f : size * 0.8f, i, 25f * Mathf.Sin(k * 2.9f));
    }

    /// <summary>A line of heavy type that gets smaller until it fits.</summary>
    static void Headline(Rect r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleLeft) => UI.Title(r, text, Mathf.Min(size, Mathf.FloorToInt(size * r.width / Mathf.Max(1f, UI.MeasureTitle(text, size)))), c, align);

    void DrawCatalogue()
    {
        const float page = 580f, high = 890f, form = 420f;
        var screen = UI.Fit(2f * page + form + 110f);
        float w = screen.x, h = screen.y, x = w / 2f - page - form / 2f - 15f, y = Mathf.Max(10f, h / 2f - high / 2f - 8f);
        Rect left = new Rect(x, y, page, high), right = new Rect(left.xMax, y, page, high), order = new Rect(right.xMax + 30f, y, form, high);

        // The mouse points too, but only when it moves: the keys have a say as well.
        var mouse = Event.current.mousePosition;
        bool moved = Event.current.type == EventType.Repaint && (mouse - shopMouse).sqrMagnitude > 1f;
        if (Event.current.type == EventType.Repaint) shopMouse = mouse;
        bool still = flipped >= FlipTime && sealedFor < 0f;

        UI.Fill(new Rect(left.x - 9f, y + 10f, page * 2f + 18f, high - 4f), Pixel.Hue(0xb8322a)); // the cover sticks out
        for (int i = 3; i >= 1; i--) UI.Fill(new Rect(left.x - i * 2f, y + i * 2f, page * 2f + i * 4f, high), i % 2 == 0 ? Pixel.Hue(0xd9cfb8) : Pixel.Hue(0xe9e1cd));
        float t = Mathf.Clamp01(flipped / FlipTime);
        bool on = spread > flipFrom;
        if (t >= 1f)
        {
            DrawPage(left, spread, 0, still, moved, mouse);
            DrawPage(right, spread, 1, still, moved, mouse);
        }
        else
        {
            // The pages under the one that turns, and then that one, standing up off the fold.
            DrawPage(left, on ? flipFrom : spread, 0, false, false, mouse);
            DrawPage(right, on ? spread : flipFrom, 1, false, false, mouse);
            bool past = t > 0.5f, onRight = on != past;
            float narrow = Mathf.Abs(Mathf.Cos(t * Mathf.PI));
            var was = GUI.matrix;
            var fold = new Vector3(right.x, 0f, 0f);
            GUI.matrix = was * Matrix4x4.TRS(fold, Quaternion.identity, new Vector3(Mathf.Max(0.01f, narrow), 1f, 1f)) * Matrix4x4.Translate(-fold);
            DrawPage(onRight ? right : left, past ? spread : flipFrom, onRight ? 1 : 0, false, false, mouse);
            UI.Fill(onRight ? right : left, new Color(0f, 0f, 0f, 0.22f * (1f - narrow)));
            GUI.matrix = was;
        }
        for (int i = 0; i < 10; i++) { UI.Fill(new Rect(right.x - 40f + i * 4f, y, 4f, high), new Color(0.2f, 0.12f, 0f, 0.022f * i)); UI.Fill(new Rect(right.x + 36f - i * 4f, y, 4f, high), new Color(0.2f, 0.12f, 0f, 0.022f * i)); }

        // Which way there's more to see.
        for (int side = 0; side < 2 && sealedFor < 0f; side++)
        {
            if (side == 0 ? spread == 0 : spread == Catalogue.Spreads.Length - 1) continue;
            var corner = side == 0 ? new Rect(left.x + 14f, left.yMax - 56f, 120f, 44f) : new Rect(right.xMax - 134f, right.yMax - 56f, 120f, 44f);
            if (UI.Hit(corner, out bool hot)) { TurnPage(side == 0 ? -1 : 1); if (place >= Envelope) place = 0; }
            Color c = hot || Pixel.Tick(1.2f) ? Marker : Faded;
            Pixel.Arrow(side == 0 ? new Vector2(corner.x + 14f, corner.center.y) : new Vector2(corner.xMax - 14f, corner.center.y), 20f, side == 0 ? 3 : 1, c);
            UI.Title(side == 0 ? new Rect(corner.x + 34f, corner.y, 90f, corner.height) : new Rect(corner.x - 10f, corner.y, 98f, corner.height), side == 0 ? "BACK" : "MORE", 22, c, side == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
        }

        DrawOrder(order, still, moved, mouse);

        bool padded = Controls.OnPad;
        string act = place == Envelope ? "seal it" : place > Envelope ? "send it that way" : "order it", keys = padded ? $"A: {act}  ·  B: close it" : ActKey + $": {act}  ·  Esc: close it";
        bool saying = Time.unscaledTime - shopSaid < 3.2f;
        Pixel.Say(new Rect(0f, order.yMax + 14f, w, 44f), saying ? UI.Colored(shopSays, Pixel.Gold) : keys, 37, Color.white);
        UI.Fit(1f);
        if (sealedFor < 0f && Pixel.Button(MenuButton, "CLOSE IT")) CloseCatalogue();
    }

    void DrawPage(Rect r, int of, int side, bool live, bool moved, Vector2 mouse)
    {
        UI.Fill(r, Newsprint);
        var top = new Rect(r.x + 24f, r.y + 20f, r.width - 48f, 66f);
        if (side == 0)
        {
            UI.Fill(top, of % 2 == 0 ? Marker : Header);
            Headline(new Rect(top.x + 16f, top.y, top.width - 32f, top.height), Catalogue.Spreads[of].Title, 38, Newsprint, TextAnchor.MiddleCenter);
        }
        else
        {
            Headline(new Rect(top.x, top.y, top.width * 0.56f, top.height), "MAIL-O-RAMA", 38, Marker);
            UI.Note(new Rect(top.x, top.y - 13f, top.width, top.height), "FALL 1996", 22, Newsink, TextAnchor.MiddleRight);
            UI.Note(new Rect(top.x, top.y + 13f, top.width, top.height), "Everything you need. Allegedly.", 17, Faded, TextAnchor.MiddleRight);
            UI.Fill(new Rect(top.x, top.yMax, top.width, 4f), Marker);
        }
        if (Catalogue.Single(of)) { DrawSingle(r, of, side, live, moved, mouse); return; }
        var s = Wallet(reader);
        var record = profile.Record;
        for (int row = 0; row < Catalogue.Rows; row++)
        {
            int at = side * Catalogue.Rows + row, number = of * Catalogue.PerSpread + at;
            string name = Catalogue.Name(number);
            if (name == null) continue;
            var item = Catalogue.Of(name);
            var slot = new Rect(r.x + 14f, r.y + 100f + row * 246f, r.width - 28f, 240f);
            if (live && moved && slot.Contains(mouse)) place = at;
            if (live && UI.Hit(slot, out _)) { place = at; TickIt(at); }
            bool on = live && place == at, has = record.Has(item), ordered = s.Order.Contains(name);
            int weeks = s.Coming(name);
            if (on) UI.Panel(slot, Pixel.Hue(0xffe27a));

            var photo = new Rect(slot.x + 10f, slot.y + 10f, 220f, 220f);
            UI.Fill(Pixel.Grow(photo, 3f), Newsink);
            Photo(photo, number, Catalogue.Snack(name), has ? 0.55f : 1f);
            if (has) PrintTurned(new Rect(photo.x + 25f, photo.y + 25f, 170f, 170f), -16f, 250f, 1706f, 256f, 256f);
            else if (weeks >= 0)
            {
                var band = new Rect(photo.x, photo.yMax - 56f, photo.width, 40f);
                UI.Fill(band, weeks == 0 ? Pixel.Green : Header);
                Headline(new Rect(band.x + 8f, band.y, band.width - 16f, band.height), weeks == 0 ? "AT YOUR DOOR" : "IN THE MAIL", 22, Newsprint, TextAnchor.MiddleCenter);
            }

            var words = new Rect(photo.xMax + 20f, slot.y + 8f, slot.xMax - photo.xMax - 32f, slot.height - 16f);
            Headline(new Rect(words.x, words.y, words.width, 40f), name, 27, Newsink);
            UI.NoteText(new Rect(words.x, words.y + 44f, words.width, 92f), item.Blurb, 20, Newsink);
            var price = new Rect(words.x, words.yMax - 90f, words.width, 50f);
            Headline(price, Catalogue.Money(item.Price), 42, has || weeks >= 0 ? Faded : Marker);
            UI.Note(new Rect(words.x, words.yMax - 28f, words.width, 26f), has ? Furniture.Find(name) >= 0 ? "In your bedroom" : "In your wardrobe" : weeks == 0 ? "Go and get it!" : weeks > 0 ? weeks == 1 ? "1 more match" : $"{weeks} more matches" : $"Allow {Matches(item.Weeks)} for delivery" + (Snacks(name) > 0 ? $", {Snacks(name)} in the fridge" : ""), 18, Faded);
            if (ordered) PrintTurned(new Rect(price.x - 34f, price.y - 21f, Mathf.Min(words.width + 40f, UI.MeasureTitle(Catalogue.Money(item.Price), 42) + 68f), 90f), -2f, 1664f, 1818f, 384f, 230f);
        }
    }

    /// <summary>Two pages about one thing: what it looks like on the left, and all about it on the right. Anywhere on them is on it.</summary>
    void DrawSingle(Rect r, int of, int side, bool live, bool moved, Vector2 mouse)
    {
        string name = Catalogue.Name(of * Catalogue.PerSpread);
        var item = Catalogue.Of(name);
        var s = Wallet(reader);
        bool has = profile.Record.Has(item), ordered = s.Order.Contains(name), on = live && place == 0;
        int weeks = s.Coming(name);
        var all = new Rect(r.x + 24f, r.y + 100f, r.width - 48f, r.height - 100f - 68f);
        if (live && moved && all.Contains(mouse)) place = 0;
        if (live && UI.Hit(all, out _)) { place = 0; TickIt(0); }
        if (side == 0)
        {
            float high = all.height, wide = high * 1064f / 1480f;
            var photo = new Rect(all.center.x - wide / 2f, all.y, wide, high);
            UI.Fill(Pixel.Grow(photo, on ? 9f : 3f), on ? Pixel.Hue(0xffe27a) : Newsink);
            ArcadeAd(photo, new Rect(0f, 0f, 1f, 1f), has ? 0.55f : 1f);
            if (has) PrintTurned(new Rect(photo.center.x - 140f, photo.center.y - 140f, 280f, 280f), -16f, 250f, 1706f, 256f, 256f);
            return;
        }
        if (on) UI.Panel(all, Pixel.Hue(0xffe27a));
        var words = new Rect(all.x + 28f, all.y + 30f, all.width - 56f, all.height - 60f);
        Headline(new Rect(words.x, words.y, words.width, 60f), name, 44, Newsink);
        UI.NoteText(new Rect(words.x, words.y + 84f, words.width, 220f), item.Blurb, 28, Newsink);
        var price = new Rect(words.x, words.y + 350f, words.width, 100f);
        Headline(price, Catalogue.Money(item.Price), 84, has || weeks >= 0 ? Faded : Marker);
        UI.Note(new Rect(words.x, price.yMax + 10f, words.width, 40f), has ? "In your bedroom" : weeks == 0 ? "Go and get it!" : weeks > 0 ? weeks == 1 ? "1 more match" : $"{weeks} more matches" : $"Allow {Matches(item.Weeks)} for delivery", 28, Newsink);
        if (ordered) PrintTurned(new Rect(price.x - 34f, price.y - 10f, Mathf.Min(words.width + 40f, UI.MeasureTitle(Catalogue.Money(item.Price), 84) + 68f), 120f), -2f, 1664f, 1818f, 384f, 230f);
        if (has || weeks < 0) return;
        var band = new Rect(words.x, words.yMax - 60f, words.width, 60f);
        UI.Fill(band, weeks == 0 ? Pixel.Green : Header);
        Headline(new Rect(band.x + 8f, band.y, band.width - 16f, band.height), weeks == 0 ? "AT YOUR DOOR" : "IN THE MAIL", 34, Newsprint, TextAnchor.MiddleCenter);
    }

    void DrawOrder(Rect r, bool live, bool moved, Vector2 mouse)
    {
        var s = Wallet(reader);
        const float lineHigh = 38f, boxHigh = 268f;
        var paper = new Rect(r.x, r.y, r.width, r.height - boxHigh - 24f);
        UI.Fill(new Rect(paper.x + 6f, paper.y + 8f, paper.width, paper.height), new Color(0f, 0f, 0f, 0.35f));
        UI.Fill(paper, Pixel.Hue(0xfdf9ea));
        var inside = new Rect(paper.x + 24f, paper.y + 18f, paper.width - 48f, paper.height - 36f);
        Headline(new Rect(inside.x, inside.y, inside.width, 44f), "ORDER FORM", 36, Header);
        UI.Note(new Rect(inside.x, inside.y + 44f, inside.width, 28f), $"Name:  Player {reader + 1}", 21, Newsink);
        UI.Fill(new Rect(inside.x + 58f, inside.y + 70f, inside.width - 58f, 2f), Faded);
        const int lines = 5;
        float y = inside.y + 86f;
        for (int i = 0; i < lines; i++, y += lineHigh)
        {
            UI.Fill(new Rect(inside.x, y + lineHigh - 3f, inside.width, 2f), Pixel.Hue(0xc7d3e2));
            if (i >= s.Order.Count) continue;
            bool rest = i == lines - 1 && s.Order.Count > lines;
            int cents = 0;
            if (rest) for (int k = i; k < s.Order.Count; k++) cents += Catalogue.Of(s.Order[k]).Price;
            else cents = Catalogue.Of(s.Order[i]).Price;
            UI.Note(new Rect(inside.x + 4f, y, inside.width - 90f, lineHigh), rest ? $"and {s.Order.Count - i} more" : s.Order[i], 22, Pixel.Hue(0x1e2266));
            UI.Note(new Rect(inside.x, y, inside.width - 4f, lineHigh), Catalogue.Money(cents), 22, Pixel.Hue(0x1e2266), TextAnchor.MiddleRight);
        }
        UI.Note(new Rect(inside.x + 4f, y + 4f, inside.width, 26f), "Shipping", 21, Newsink);
        int weeks = 1;
        foreach (string n in s.Order) weeks = Mathf.Max(weeks, Catalogue.Of(n).Weeks);
        DrawWay(new Rect(inside.x, y + 32f, inside.width, 50f), false, $"Allow {Matches(weeks)}", s, live, moved, mouse);
        DrawWay(new Rect(inside.x, y + 88f, inside.width, 58f), true, "Here right away", s, live, moved, mouse);
        y += 152f;
        Headline(new Rect(inside.x, y, 150f, 46f), "TOTAL", 32, Newsink);
        Headline(new Rect(inside.x + 150f, y, inside.width - 150f, 46f), Catalogue.Money(s.Total), 36, Marker, TextAnchor.MiddleRight);

        var button = new Rect(inside.x, inside.yMax - 70f, inside.width, 70f);
        bool any = s.Order.Count > 0;
        if (live && moved && button.Contains(mouse)) place = Envelope;
        if (live && UI.Hit(button, out _)) { place = Envelope; SealIt(); }
        bool on = live && place == Envelope;
        UI.Panel(Pixel.Grow(button, on ? 5f : 0f), on ? Pixel.Hue(0xffe27a) : any ? Marker : Pixel.Hue(0xcfc6b2));
        Headline(new Rect(button.x + 14f, button.y, button.width - 28f, button.height), any ? "SEAL THE ENVELOPE" : "NOTHING ORDERED YET", 26, on ? Newsink : any ? Newsprint : Faded, TextAnchor.MiddleCenter);

        // The shoebox.
        var box = new Rect(r.x, r.yMax - boxHigh, r.width, boxHigh);
        UI.Panel(box, Pixel.Hue(0x2f6f9f));
        UI.Panel(new Rect(box.x + 10f, box.y + 66f, box.width - 20f, box.height - 76f), Pixel.Hue(0xcdbb98));
        Print(new Rect(box.x + 14f, box.y + 8f, 142f, 53f), 1152f, 1578f, 512f, 192f);
        Headline(new Rect(box.x + 170f, box.y + 8f, box.width - 188f, 53f), Catalogue.Money(s.Left), 36, Color.white, TextAnchor.MiddleRight);
        if (sealedFor < 0f) Cash(new Rect(box.x + 24f, box.y + 82f, box.width - 48f, 176f), s.Left);
        else Cash(new Rect(box.x + 24f, box.y + 82f, box.width - 48f, 176f), s.Cents);
        if (any && sealedFor < 0f) UI.Note(new Rect(box.x + 20f, box.yMax - 38f, box.width - 40f, 26f), "left after this order", 17, Newsink, TextAnchor.MiddleRight);
        if (sealedFor >= 0f) DrawSealing(paper, s);
    }

    static Texture2D wormPicture;

    /// <summary>One of the two ways to send it, with a box to tick.</summary>
    void DrawWay(Rect r, bool worm, string when, Savings s, bool live, bool moved, Vector2 mouse)
    {
        int at = worm ? ByWorm : ByMail;
        if (live && moved && r.Contains(mouse)) place = at;
        if (live && UI.Hit(r, out _)) { place = at; ShipIt(worm); }
        if (live && place == at) UI.Panel(Pixel.Grow(r, 5f), Pixel.Hue(worm ? 0xe0a400u : 0xffe27au));
        UI.Fill(r, worm ? Pixel.Hue(0x181040) : Pixel.Hue(0xece4cf));
        if (worm)
        {
            if (wormPicture == null) wormPicture = Resources.Load<Texture2D>("Den/Wormhole");
            // The middle of its picture, as high as there's room for.
            float wide = 120f, share = r.height / wide * 360f / 320f;
            if (wormPicture != null) GUI.DrawTextureWithTexCoords(new Rect(r.xMax - wide, r.y, wide, r.height), wormPicture, new Rect(0f, 0.5f - share / 2f, 1f, share));
        }
        Color ink = worm ? Color.white : Newsink;
        var box = new Rect(r.x + 12f, r.center.y - 12f, 24f, 24f);
        UI.Fill(box, ink); UI.Fill(Pixel.Grow(box, -2f), worm ? Pixel.Hue(0x0b0724) : Color.white);
        if (s.Worm == worm) UI.Fill(Pixel.Grow(box, -6f), worm ? Pixel.Hue(0xffe27a) : Marker);
        UI.Note(new Rect(box.xMax + 12f, r.y + 3f, 200f, 26f), worm ? "Wormhole" : "Regular mail", 21, ink);
        UI.Note(new Rect(box.xMax + 12f, r.yMax - 25f, 200f, 20f), when, 16, worm ? Pixel.Hue(0xd9d2ff) : Faded);
        var price = new Rect(r.x, r.y, r.width - 12f, r.height);
        if (!worm) { UI.Note(price, "Paid by Mom", 18, ink, TextAnchor.MiddleRight); return; }
        UI.Title(new Rect(price.x + 2f, price.y + 2f, price.width, price.height), Catalogue.Money(Savings.Fare), 26, Pixel.Hue(0x0b0724), TextAnchor.MiddleRight);
        UI.Title(price, Catalogue.Money(Savings.Fare), 26, Color.white, TextAnchor.MiddleRight);
    }

    /// <summary>The form and the money go into the envelope, and it's shut.</summary>
    void DrawSealing(Rect r, Savings s)
    {
        float t = sealedFor, rise = Q.Ease(0f, 0.3f, t), into = Q.Ease(0.35f, 0.9f, t), shut = Q.Ease(0.95f, 1.1f, t), off = Q.Ease(SealTime - 0.22f, SealTime, t);
        float wide = 470f, high = wide * 256f / 448f;
        var at = new Vector2(r.center.x - 40f, Mathf.Lerp(r.yMax + 330f, r.y + 420f, rise) - off * 900f);
        var letter = new Rect(at.x - wide / 2f, at.y - high / 2f, wide, high);
        UI.Panel(Pixel.Grow(letter, 6f), Pixel.Hue(0xd9ccab)); // its back
        var n = Catalogue.Cash(s.Total);
        for (int i = 0, k = 0; i < n.Length && into < 1f; i++)
            for (int j = 0; j < n[i] && k < 14; j++, k++) Money(new Vector2(at.x + (k % 5 - 2) * 62f, Mathf.Lerp(letter.y - 130f - 16f * (k / 5), at.y, into)), i < Catalogue.Bills ? 210f : 54f, i, 8f * Mathf.Sin(k * 2.1f));
        Print(letter, 1152f, 1770f, 448f, 256f);
        if (shut > 0f && shut < 1f) UI.Fill(letter, new Color(1f, 1f, 1f, 0.5f * (1f - shut)));
    }
}
