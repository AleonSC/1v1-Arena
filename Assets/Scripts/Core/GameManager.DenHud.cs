using System.Collections.Generic;
using Den;
using Den.Sim;
using UnityEngine;

/// <summary>
/// What's drawn over the living room: who's who, what they can use from where they stand, what they say, the wardrobe, the phone
/// (which is how you play online), the Esc menu, and what's new since the last match.
/// </summary>
public partial class GameManager
{
    enum Over { None, Menu, Settings, Phone }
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

    static Rect MenuButton => new Rect(UI.W - 196f, 26f, 170f, 52f);

    void DrawDen(float w, float h)
    {
        if (den == null || !den.Shown) return;
        switch (shot)
        {
            case DenRoom.Shot.Tv: DrawTv(); UI.Begin(); break;
            case DenRoom.Shot.Wardrobe: DrawWardrobe(h); break;
            default: DrawRoom(w, h); break;
        }
        DrawToasts(w, h);
        if (phase == Phase.Connecting)
        {
            UI.Fill(new Rect(0, 0, w, h), new Color(0.02f, 0.02f, 0.05f, 0.6f));
            var card = new Rect(w / 2 - 420, h / 2 - 140, 840, 280);
            UI.Panel(card, UI.Dark);
            UI.Text(new Rect(card.x, card.y + 30, card.width, 120), (NetSession.Instance != null ? NetSession.Instance.Status : "") + Dots(), 34);
            if (UI.Button(new Rect(w / 2 - 120, card.yMax - 90, 240, 60), "CANCEL", UI.Accent, raised: true)) ReturnToMenu("");
            return;
        }
        if (over == Over.None) return;
        UI.Fill(new Rect(0, 0, w, h), new Color(0.02f, 0.02f, 0.05f, 0.66f));
        switch (over)
        {
            case Over.Menu: DrawRoomMenu(w, h); break;
            case Over.Settings: DrawRoomSettings(w, h); break;
            case Over.Phone: DrawPhone(w, h); break;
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

    string KeyName(int p)
    {
        int who = Devices(p);
        if (Controls.WalksOnPad(who)) return "A";
        return who == 1 ? "ENTER" : "SPACE";
    }

    static float KeyCap(float x, float y, string key, Color c)
    {
        float wide = Mathf.Max(38f, UI.Measure(key, 20, true) + 22f);
        UI.Panel(new Rect(x, y, wide, 38f), new Color(0f, 0f, 0f, 0.7f));
        UI.Panel(new Rect(x + 2f, y + 1f, wide - 4f, 32f), c);
        UI.Text(new Rect(x, y, wide, 34f), key, 20, UI.Ink, TextAnchor.MiddleCenter, true, 0);
        return wide;
    }

    /// <summary>A key and what it does, centred on x.</summary>
    static void Prompt(float x, float y, string key, string what, Color c)
    {
        float cap = Mathf.Max(38f, UI.Measure(key, 20, true) + 22f), text = UI.Measure(what, 24, true), all = cap + 10f + text + 28f;
        UI.Panel(new Rect(x - all / 2f, y, all, 50f), UI.Dark);
        KeyCap(x - all / 2f + 7f, y + 7f, key, c);
        UI.Text(new Rect(x - all / 2f + cap + 17f, y, text + 10f, 50f), what, 24, Color.white, TextAnchor.MiddleLeft, true, 0);
    }

    static string Doable(Use what, int seat, int p)
    {
        switch (what)
        {
            case Use.Seat: return Floor.Seats[seat].Kind == Rest.Couch ? "Sit on the couch" : Floor.Seats[seat].Kind == Rest.Beanbag ? "Flop into the bean bag" : "Sit on the floor";
            case Use.Wardrobe: return "Get changed";
            case Use.Phone: return "Phone a friend: play online";
            case Use.Boombox: return "Turn the tape over";
            case Use.Lights: return "Lights: hold to dim";
            case Use.Door: return p == 0 ? "Leave" : "Go home";
            default: return "";
        }
    }

    void DrawRoom(float w, float h)
    {
        string versus = $"{UI.Colored("1", Make.PlayerColors[0])}v{UI.Colored("1", Make.PlayerColors[1])} ARENA";
        UI.Text(new Rect(32, 14, 600, 80), versus, 58, Color.white, TextAnchor.MiddleLeft, true, 4);

        for (int p = 0; p < Party.Most; p++)
        {
            var g = party.Guests[p];
            if (!g.Here || !Spot(den.Kids[p].Face + Vector3.up * 0.34f, out var head)) continue;
            var c = Tint(p);
            string tag = rival == Rival.Bot && p == 1 ? "BOT" : rival == Rival.Friend || p != Me ? "P" + (p + 1) : "YOU";
            float wide = UI.Measure(tag, 20, true) + 22f, up = head.y - 34f;
            UI.Panel(new Rect(head.x - wide / 2f, up, wide, 30f), UI.Alpha(Make.Shade(Make.GuestColors[p], 0.55f), 0.9f));
            UI.Text(new Rect(head.x - wide / 2f, up, wide, 30f), tag, 20, Color.white, TextAnchor.MiddleCenter, true, 0);
            if (Time.unscaledTime < sayUntil[p] && Time.unscaledTime > sayFrom[p]) Bubble(new Vector2(head.x, up - 14f), says[p]);
            else if (over == Over.None && Mine(p) && !homeward[p])
            {
                if (g.Linked || LooksOn(g)) Prompt(head.x, up - 58f, KeyName(p), "Get up", c);
                else
                {
                    var use = g.Near(party, out int seat);
                    if (use != Use.None) Prompt(head.x, up - 58f, KeyName(p), Doable(use, seat, p), c);
                }
            }
        }

        for (int tv = 0; tv < Floor.Tvs.Length; tv++)
        {
            int host = party.Playing(tv);
            var set = Floor.Tvs[tv];
            if (host >= 0 && party.Guests[host].Against >= 0 && Spot(set.Screen + Vector3.up * (set.Tall * 0.5f + 0.16f), out var over_)) DrawMatchOn(party.Guests[host], host, over_);
        }

        if (pointed != Use.None && over == Over.None && !(pointed == Use.Lights && dimShown > 0f) && Spot(Handle(pointed, pointedSeat), out var on))
        {
            string what = Doable(pointed, pointedSeat, Me);
            float wide = UI.Measure(what, 22, true) + 30f;
            UI.Circle(on, 11f + 3f * UI.Pulse(6f), UI.Alpha(Color.white, 0.35f));
            UI.Circle(on, 7f, UI.Accent);
            UI.Panel(new Rect(on.x - wide / 2f, on.y + 18f, wide, 40f), UI.Dark);
            UI.Text(new Rect(on.x - wide / 2f, on.y + 18f, wide, 40f), what, 22, Color.white, TextAnchor.MiddleCenter, true, 0);
        }

        if (dimShown > 0f && Spot(Handle(Use.Lights, -1), out var lit))
        {
            var r = new Rect(lit.x + 34f, lit.y - 31f, 210f, 62f);
            UI.Panel(r, UI.Alpha(UI.Dark, Mathf.Min(0.92f, dimShown * 4f)));
            UI.Text(new Rect(r.x, r.y + 3f, r.width, 32f), dimmer.On ? $"Lights {Mathf.RoundToInt(dimmer.Level * 100f)}%" : "Lights off", 22, Color.white, TextAnchor.MiddleCenter, true, 0);
            UI.Bar(new Rect(r.x + 14f, r.y + 38f, r.width - 28f, 12f), dimmer.Light, UI.Accent);
        }

        if (UI.Button(MenuButton, "MENU", UI.Accent, false, 22)) Show(Over.Menu);

        // What to do next, in one line.
        bool padded = Controls.WalksOnPad(Devices(Me));
        string turn = padded ? "Right stick turns the room" : "Q and E or right-drag turn the room";
        string walk = padded ? "Stick to walk, A to use" : rival == Rival.Friend ? $"{UI.Colored("WASD + Space", Tint(0))}   {UI.Colored("Arrows + Enter", Tint(1))}" : "WASD + Space, or click";
        var self = party.Guests[Me];
        string next = LocalLinked ? WhyNot() ?? "Ready" : LooksOn(self) ? party.Playing(self.Tv) >= 0 ? "Tuning in" + Dots() : "Both controllers are taken: stay to watch, or try the other TV" : "Sit down to play";
        UI.Text(new Rect(32, h - 58, w - 64, 40), $"{next}  ·  {walk}  ·  {turn}", 24, Color.white, TextAnchor.MiddleLeft, true, 2);
        if (rival == Rival.None && firstSeen && over == Over.None) UI.Text(new Rect(32, h - 58, w - 64, 40), $"{UI.Colored("Player 2", Tint(1))}: press {(Controls.Pads > 0 ? "A or Enter" : "Enter")} to come in", 24, UI.Alpha(Color.white, 0.7f + 0.3f * UI.Pulse(3)), TextAnchor.MiddleRight, true, 2);
        if (Hosting && party.Count < Party.Most)
        {
            var r = new Rect(w / 2 - 330, 24, 660, 56);
            string at = UI.Colored(hostAddresses.Count > 0 ? hostAddresses[0] : "?", UI.Accent);
            UI.Panel(r, UI.Dark);
            UI.Text(r, party.Count < 2 ? $"Waiting for friends at {at}{Dots()}" : $"{party.Count} of {Party.Most} here  ·  {at}", 24);
        }
    }

    /// <summary>What's being played on a TV, for whoever isn't in it.</summary>
    void DrawMatchOn(Guest g, int host, Vector2 at)
    {
        string score = $"{UI.Colored("P" + (host + 1), Tint(host))}  {g.Red} : {g.Blue}  {UI.Colored("P" + (g.Against + 1), Tint(g.Against))}";
        string what = (g.Game >= 0 ? GameName(ScenarioTypes[g.Game]) + "  ·  " : "") + "sit down to watch";
        float wide = Mathf.Max(UI.Measure($"P1  {g.Red} : {g.Blue}  P2", 26, true), UI.Measure(what, 18, false)) + 36f;
        var r = new Rect(at.x - wide / 2f, at.y - 66f, wide, 64f);
        UI.Panel(r, UI.Dark);
        UI.Text(new Rect(r.x, r.y + 3f, r.width, 36f), score, 26, Color.white, TextAnchor.MiddleCenter, true, 0);
        UI.Text(new Rect(r.x, r.y + 36f, r.width, 24f), what, 18, UI.Muted, TextAnchor.MiddleCenter, false, 0);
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
    }

    static void Bubble(Vector2 tip, string text)
    {
        float wide = UI.Measure(text, 26, true) + 40f;
        var r = new Rect(tip.x - wide / 2f, tip.y - 66f, wide, 54f);
        UI.Panel(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), UI.Ink);
        UI.Fang(new Rect(tip.x - 13, r.yMax - 3, 26, 21), UI.Ink);
        UI.Panel(r, Color.white);
        UI.Fang(new Rect(tip.x - 9, r.yMax - 5, 18, 16), Color.white);
        UI.Text(r, text, 26, UI.Ink, TextAnchor.MiddleCenter, true, 0);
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
            var r = new Rect(w - 440f * slide, 100f + i * 92f, 420f, 80f);
            UI.Panel(r, UI.Dark);
            UI.Panel(new Rect(r.x, r.y, 10f, r.height), t.color);
            UI.Text(new Rect(r.x + 26, r.y + 6, r.width - 36, 40), t.title, 28, Color.white, TextAnchor.MiddleLeft, true, 0);
            UI.Text(new Rect(r.x + 26, r.y + 44, r.width - 36, 28), t.note, 19, UI.Muted, TextAnchor.MiddleLeft, false, 0);
            if (Event.current.type == EventType.Repaint) { t.left -= Time.unscaledDeltaTime; toasts[i] = t; }
        }
        if (Event.current.type == EventType.Repaint) toasts.RemoveAll(t => t.left <= 0f);
    }

    // ------------------------------------------------------------------ the wardrobe

    int dresser, wearRow;
    Outfit trying;       // what's on in front of the mirror: it may have something they haven't won yet
    float wearHeld;

    void OpenWardrobe(int p)
    {
        dresser = p;
        wearRow = 0;
        trying = profiles[Slot(p)].Outfit;
    }

    void CloseWardrobe(int p)
    {
        profiles[Slot(p)].SaveOutfit();
        party.Guests[p].Spin = 0f;
        party.Guests[p].Set(Doing.Free);
        Sfx.PlayLocal(Sound.Click);
    }

    void WardrobeKeys(int p)
    {
        int who = Devices(p);
        if (Controls.LocalPressed(who, Controls.Action)) { CloseWardrobe(p); return; }
        if (Controls.LocalPressed(who, Controls.Up)) WearRow(wearRow - 1);
        if (Controls.LocalPressed(who, Controls.Down)) WearRow(wearRow + 1);
        int way = (Controls.LocalHeld(who, Controls.Right) ? 1 : 0) - (Controls.LocalHeld(who, Controls.Left) ? 1 : 0);
        if (Controls.LocalPressed(who, Controls.Right) || Controls.LocalPressed(who, Controls.Left)) { wearHeld = 0.4f; Try(way); }
        else if (way != 0 && (wearHeld -= Time.unscaledDeltaTime) <= 0f) { wearHeld = 0.13f; Try(way); }
        party.Guests[p].Spin = (Wear)wearRow == Wear.Back ? 150f : 14f * Mathf.Sin(Time.unscaledTime * 0.8f);
    }

    void WearRow(int row)
    {
        wearRow = (row + Outfit.Parts) % Outfit.Parts;
        trying = profiles[Slot(dresser)].Outfit; // what isn't theirs goes back on the hook
        Sfx.PlayLocal(Sound.Click, 0.4f, 1.3f);
    }

    void Try(int way)
    {
        if (way == 0) return;
        var wear = (Wear)wearRow;
        var all = Locker.All(wear);
        trying[wear] = (trying[wear] + way + all.Length) % all.Length;
        var of = profiles[Slot(dresser)];
        if (of.Record.Has(all[trying[wear]])) of.Outfit[wear] = trying[wear];
        Sfx.PlayLocal(Sound.Click, 0.6f, 1.1f);
    }

    static string GameByName(string type)
    {
        foreach (var t in ScenarioTypes) if (t.Name == type) return GameName(t);
        return type;
    }

    void DrawWardrobe(float h)
    {
        const float rowHeight = 62f;
        var of = profiles[Slot(dresser)];
        var r = new Rect(56, h / 2 - 440, 700, 880);
        UI.Panel(r, UI.Dark);
        UI.Panel(new Rect(r.x, r.y, r.width, 8), Make.GuestColors[dresser]);
        UI.Text(new Rect(r.x + 32, r.y + 22, 400, 60), "WARDROBE", 46, Color.white, TextAnchor.MiddleLeft, true, 0);
        int has = 0, all = 0;
        for (int i = 0; i < Outfit.Parts; i++) foreach (var item in Locker.All((Wear)i)) { all++; if (of.Record.Has(item)) has++; }
        UI.Text(new Rect(r.x + 32, r.y + 22, r.width - 64, 60), $"{UI.Colored(has.ToString(), UI.Accent)} of {all}", 26, UI.Muted, TextAnchor.MiddleRight, true, 0);

        for (int i = 0; i < Outfit.Parts; i++)
        {
            var wear = (Wear)i;
            var row = new Rect(r.x + 20, r.y + 96 + i * rowHeight, r.width - 40, rowHeight - 6);
            bool on = i == wearRow;
            if (UI.Hit(new Rect(row.x, row.y, 210, row.height), out _) && !on) WearRow(i);
            if (on) UI.Panel(row, UI.Alpha(UI.Raised, 0.95f));
            UI.Text(new Rect(row.x + 14, row.y, 200, row.height), Locker.Titles[i], 23, on ? Color.white : UI.Muted, TextAnchor.MiddleLeft, true, 0);
            var item = Locker.Of(trying, wear);
            bool mine = of.Record.Has(item);
            if (UI.Hit(new Rect(row.x + 215, row.y, 52, row.height), out _)) { if (!on) WearRow(i); Try(-1); }
            if (UI.Hit(new Rect(row.xMax - 56, row.y, 52, row.height), out _)) { if (!on) WearRow(i); Try(1); }
            UI.Text(new Rect(row.x + 215, row.y, 52, row.height), "‹", 40, on ? UI.Accent : UI.Muted, TextAnchor.MiddleCenter, true, 0);
            UI.Text(new Rect(row.xMax - 56, row.y, 52, row.height), "›", 40, on ? UI.Accent : UI.Muted, TextAnchor.MiddleCenter, true, 0);
            UI.Text(new Rect(row.x + 268, row.y, row.width - 326, row.height), item.Name, 25, mine ? Color.white : UI.Danger, TextAnchor.MiddleCenter, true, 0);
        }

        // What it takes to get what they're trying on.
        var foot = new Rect(r.x + 20, r.y + 96 + Outfit.Parts * rowHeight + 6, r.width - 40, 84);
        var chosen = Locker.Of(trying, (Wear)wearRow);
        UI.Panel(foot, new Color(0f, 0f, 0f, 0.4f));
        if (of.Record.Has(chosen))
            UI.Text(foot, chosen.Need == Need.Free ? "Everybody has this one" : "Won: " + Locker.Ask(chosen, GameByName), 24, UI.Muted, TextAnchor.MiddleCenter, true, 0);
        else
        {
            int done = Mathf.Min(of.Record.Of(chosen.Need, chosen.Game), chosen.Count);
            UI.Text(new Rect(foot.x, foot.y + 6, foot.width, 40), Locker.Ask(chosen, GameByName), 25, Color.white, TextAnchor.MiddleCenter, true, 0);
            UI.Bar(new Rect(foot.x + 90, foot.y + 50, foot.width - 250, 22), done / (float)chosen.Count, UI.Accent);
            UI.Text(new Rect(foot.xMax - 150, foot.y + 46, 110, 30), $"{done} / {chosen.Count}", 21, UI.Muted, TextAnchor.MiddleLeft, true, 0);
        }
        if (UI.Button(new Rect(r.x + 20, r.yMax - 66, r.width - 40, 50), "DONE", UI.Accent, false, 24, true)) CloseWardrobe(dresser);
    }

    // ------------------------------------------------------------------ over it all

    static Rect Card(float w, float h, float wide, float high, string title)
    {
        var card = new Rect(w / 2 - wide / 2, h / 2 - high / 2, wide, high);
        UI.Panel(card, UI.Dark);
        UI.Panel(new Rect(card.x, card.y, card.width, 8), UI.Accent);
        UI.Text(new Rect(card.x, card.y + 28, card.width, 80), title, 60, Color.white, TextAnchor.MiddleCenter, true, 3);
        return new Rect(card.x + 50, card.y + 130, card.width - 100, card.height - 160);
    }

    void DrawRoomMenu(float w, float h)
    {
        string send = visiting ? "GO BACK HOME" : Hosting ? "HANG UP" : rival == Rival.Friend ? "SEND PLAYER 2 HOME" : rival == Rival.Bot ? "SEND THE BOT HOME" : null;
        var r = Card(w, h, 620f, send != null ? 570f : 490f, "LIVING ROOM");
        float y = r.y;
        bool Row(string label, Color c)
        {
            bool hit = UI.Button(new Rect(r.x, y, r.width, 66), label, c, false, 28, true);
            y += 80f;
            return hit;
        }
        if (Row("KEEP PLAYING", UI.Accent)) Show(Over.None);
        if (Row("PLAY ONLINE", UI.Accent)) Show(Over.Phone);
        if (Row("SETTINGS", UI.Accent)) Show(Over.Settings);
        if (send != null && Row(send, UI.Danger))
        {
            Show(Over.None);
            if (Online) ReturnToMenu("");
            else Invite(Rival.None);
        }
        if (Row("QUIT GAME", UI.Danger)) Quit();
    }

    void DrawRoomSettings(float w, float h)
    {
        var r = Card(w, h, 640f, 700f, "SETTINGS");
        DrawSettings(r);
        if (UI.Button(new Rect(r.x, r.yMax - 60, r.width, 60), "BACK", UI.Accent, false, 24, true)) Show(settingsFrom == Over.Menu ? Over.Menu : Over.None);
    }

    /// <summary>The phone: ask a friend over, or go round to theirs.</summary>
    void DrawPhone(float w, float h)
    {
        var r = Card(w, h, 900f, 660f, "PLAY ONLINE");
        float y = r.y;
        if (visiting) UI.Text(new Rect(r.x, y, r.width, 60), $"You're at a friend's place. {party.Count} of {Party.Most} here.", 28);
        else if (!Hosting)
        {
            if (UI.Button(new Rect(r.x, y, r.width, 76), "INVITE FRIENDS TO YOUR ROOM", UI.Accent, false, 30, true)) StartHosting();
            y += 110f;
            UI.Text(new Rect(r.x, y, r.width, 34), "OR GO ROUND TO THEIRS", 22, UI.Muted, TextAnchor.MiddleLeft, true, 0);
            y += 40f;
            // Enter joins, unless it's the same key press that opened the field.
            var e = Event.current;
            bool join = UI.Typing && e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter);
            joinAddress = UI.TextField(new Rect(r.x, y, r.width - 188, 70), joinAddress, "Their Tailscale IP or PC name");
            join |= UI.Button(new Rect(r.xMax - 176, y, 176, 70), "JOIN", Make.PlayerColors[1], false, 28, true);
            y += 84f;
            if (!string.IsNullOrEmpty(menuMessage)) UI.Text(new Rect(r.x, y, r.width, 80), menuMessage, 22, new Color(1f, 0.62f, 0.56f), TextAnchor.UpperLeft, true, 0);
            if (join && joinAddress.Trim().Length > 0) { Join(joinAddress); return; }
        }
        else if (party.Count == Party.Most) UI.Text(new Rect(r.x, y, r.width, 60), "Everybody is here: that's a full house.", 28);
        else
        {
            string open = party.Count < 2 ? "Up to three friends can join" : $"{party.Count} of {Party.Most} are here. Others can join";
            UI.Text(new Rect(r.x, y, r.width, 40), $"{open} one of these (port {NetSession.Port}):", 25, UI.Muted, TextAnchor.MiddleCenter, false, 0);
            y += 56f;
            for (int i = 0; i < Mathf.Min(3, hostAddresses.Count); i++)
            {
                bool ts = hostAddresses[i].Contains("Tailscale");
                var row = new Rect(r.x + 90, y, r.width - 180, 62);
                UI.Panel(row, ts ? UI.Alpha(Make.Shade(Make.PlayerColors[1], 0.5f), 0.95f) : UI.Mid);
                UI.Text(row, hostAddresses[i], 30, ts ? Color.white : UI.Muted);
                y += 74f;
            }
            if (hostAddresses.Count == 0) UI.Text(new Rect(r.x, y, r.width, 60), "No network addresses found. Is Tailscale running?", 26, new Color(1f, 0.55f, 0.5f));
        }
        if (Online && UI.Button(new Rect(r.x, r.yMax - 136, r.width, 60), visiting ? "GO BACK HOME" : "HANG UP", UI.Danger, false, 24, true)) { Show(Over.None); ReturnToMenu(""); return; }
        if (UI.Button(new Rect(r.x, r.yMax - 60, r.width, 60), "BACK", UI.Accent, false, 24, true)) Show(Over.None);
    }
}
