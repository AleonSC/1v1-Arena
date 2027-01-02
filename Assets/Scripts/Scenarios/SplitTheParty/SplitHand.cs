using System.Collections.Generic;
using Split.Sim;
using UnityEngine;

namespace Split
{
    /// <summary>What is written next to the cursor.</summary>
    public sealed class Tip
    {
        public string Title = "", Gold = "";
        /// <summary>The chance, or -1.</summary>
        public int Percent = -1;
        public readonly List<string> Lines = new List<string>(), Bad = new List<string>();
        /// <summary>Over this button, and not next to the cursor.</summary>
        public int Button = -1;
        public Tip Say(string line) { if (!string.IsNullOrEmpty(line)) Lines.Add(line); return this; }
        public Tip But(string line) { if (!string.IsNullOrEmpty(line)) Bad.Add(line); return this; }
    }

    /// <summary>
    /// One player's hand over the table: what the cursor is on, what a click there would do, and the orders that come of it. It only looks at the
    /// game and its picture, so it is the same for the online joiner.
    /// </summary>
    public sealed class SplitHand
    {
        /// <summary>Who plays here, or -1.</summary>
        public readonly int Side;
        readonly SplitView view;
        readonly System.Func<Order, bool> send;

        /// <summary>On the HUD, in its units.</summary>
        public Vector2 Cursor { get; private set; } = new Vector2(960f, 540f);
        /// <summary>The button under it (see SplitHud.Under), and what has been picked from the bar to be aimed.</summary>
        public int Over { get; private set; } = SplitHud.None;
        public Act Mode { get; private set; }
        public Tip Tip { get; private set; }
        /// <summary>It's their turn, and everything that happened so far has been seen.</summary>
        public bool Mine { get; private set; }
        /// <summary>The same, and whatever they do is still being told.</summary>
        public bool Turn { get; private set; }
        public bool Hurries { get; private set; }
        /// <summary>A line for somebody who is new to this, or null.</summary>
        public string Hint { get; private set; }
        /// <summary>The mouse has a cursor of its own.</summary>
        public bool NeedsCursor { get; private set; }
        /// <summary>Pressed this frame, for what comes before and after the dungeon.</summary>
        public bool Clicked { get; private set; }
        public int Digit { get; private set; } = -1;
        public bool Go { get; private set; }

        static int learnt; // 1 has read how to walk, 2 what is left after an action, 3 that is all
        Order? want;
        Field field;
        bool held, dragging, sent;
        int sentAt, fieldAt = -1;
        float waited, fresh;
        Vector2 mouse, drag;

        public SplitHand(int side, SplitView view, System.Func<Order, bool> send) { Side = side; this.view = view; this.send = send; }

        static string Turning => Controls.Say("[Space]", "[Y]").Trim('[', ']');

        public void Update(Match m, bool playing, float dt)
        {
            var input = Controls.LocalHand();
            if (input.HasMouse && (input.Mouse - mouse).sqrMagnitude > 0f) { NeedsCursor = false; mouse = input.Mouse; Cursor = new Vector2((mouse.x + UI.W / UI.H / 2f) * UI.H, (0.5f - mouse.y) * UI.H); }
            if (input.Nudge.sqrMagnitude > 0.01f) { NeedsCursor = true; Cursor += new Vector2(input.Nudge.x, -input.Nudge.y) * (UI.H * 0.75f * dt); }
            Cursor = new Vector2(Mathf.Clamp(Cursor.x, 8f, UI.W - 8f), Mathf.Clamp(Cursor.y, 8f, UI.H - 8f));
            Clicked = playing && input.Hold && !held;
            held = input.Hold;
            Digit = playing ? input.Digit : -1;
            Go = playing && input.View;

            var g = m.Phase == Phase.Play ? m.Game : null;
            var u = g?.Now;
            Turn = playing && u != null && Side >= 0 && u.Side == Side && (view.TurnOf == u.Id || !view.Settled && Turn);
            if (sent && (g == null || g.Log.Count + view.Gaps * 1000 != sentAt || (waited += dt) > 0.7f)) sent = false;
            bool mine = Turn && view.Settled && !sent;
            if (mine && !Mine && fieldAt != g.Turns) { fieldAt = g.Turns; fresh = 0.35f; Mode = Act.None; view.Sound(Snd.Turn, 1f); if (learnt == 0) { learnt = 1; } }
            if (!Turn) fieldAt = -1;
            if (mine && !Mine) field = g.Field(u);
            Mine = mine;
            fresh -= dt;
            Hint = !Turn ? null : learnt == 1 ? Controls.Say("Click the floor to walk, a monster to hit it, a chest to open it. Loot picks itself up.", "A on the floor walks, on a monster hits it, on a chest opens it. Loot picks itself up.")
                : learnt == 2 ? $"Your action is spent. You may still have legs and a bonus action. {Turning} ends the turn." : null;

            Hurries = !Turn && playing && Controls.HandHurries();
            view.Speed = Turn || u == null ? 1f : Hurries ? 5f : u.Side == 2 ? 1.35f : Bot.Active ? 1.2f : 1f;
            if (g != null && playing) Steer(input, dt);
            else dragging = false;

            want = null; Tip = null;
            view.Marks.Hush();
            if (!Turn) { view.Marks.Unreach(); Mode = Act.None; Over = SplitHud.None; return; }
            Over = SplitHud.Under(Cursor);
            if (!Mine) { view.Marks.Unreach(); return; }

            if (input.Cancel && Mode != Act.None) { Mode = Act.None; view.Sound(Snd.Tok, 0.8f); }
            if (Digit >= 1 && Digit <= 6) Choose(g, u, Digit - 1);
            if (NeedsCursor && input.Step != 0) Next(g, u, input.Step);
            if (Go && fresh <= 0f) { End(g); return; }
            if (!Mine) return;
            if (Clicked && Over >= 0) { if (Over == SplitHud.End) End(g); else Choose(g, u, Over); }
            if (!Mine) return;
            view.Marks.Reach(Mode != Act.None && Deed.Of(Mode).Bonus ? null : field, u.Left, u.Side);
            if (Over >= 0) { if (Over < 6 && Mode == Act.None) { var a = SplitHud.Deeds(u)[Over]; Tip = Of(g, u, a); Tip.Button = Over; } return; }
            if (Over != SplitHud.None || dragging) return;
            Look(g, u);
            if (!Clicked) return;
            if (want == null) { view.Sound(Snd.Tok, 0.8f); return; }
            Give(g, want.Value);
        }

        void Give(Game g, Order o)
        {
            o.Turn = g.Turns;
            sentAt = g.Log.Count + view.Gaps * 1000;
            if (!send(o)) { view.Sound(Snd.Tok, 0.8f); return; }
            if (learnt == 1 && (o.What == Verb.Open || o.What == Verb.Help || o.What == Verb.Use && !Deed.Of(o.Act).Bonus)) learnt = 2;
            else if (learnt == 2 && o.What != Verb.Go) learnt = 3;
            sent = true; waited = 0f;
            Mine = false; Mode = Act.None; want = null; Tip = null;
            view.Marks.Hush(); view.Marks.Unreach();
        }

        void End(Game g)
        {
            view.Sound(Snd.Tok, 1f);
            learnt = 3;
            Give(g, new Order { What = Verb.End });
        }

        void Choose(Game g, Unit u, int n)
        {
            var a = SplitHud.Deeds(u)[n];
            if (!g.Can(u, a)) return;
            view.Sound(Snd.Tok, 1f);
            if (Deed.Of(a).At == Aim.Self) Give(g, new Order { What = Verb.Use, Act = a });
            else Mode = Mode == a ? Act.None : a;
        }

        /// <summary>The next thing on the bar that has to be aimed and can be, for a gamepad.</summary>
        void Next(Game g, Unit u, int way)
        {
            var all = SplitHud.Deeds(u);
            int at = System.Array.IndexOf(all, Mode);
            if (at < 0) at = way > 0 ? -1 : all.Length;
            for (at += way; at >= 0 && at < all.Length; at += way) if (g.Can(u, all[at]) && Deed.Of(all[at]).At != Aim.Self) { Mode = all[at]; view.Sound(Snd.Tok, 1f); return; }
            Mode = Act.None;
        }

        void Steer(HandInput input, float dt)
        {
            float turned = view.Yaw * Mathf.Deg2Rad;
            var pan = input.Pan * (9f * view.Zoom * dt);
            if (pan.sqrMagnitude > 0f) view.Middle += new Vector2(pan.x * Mathf.Cos(turned) - pan.y * Mathf.Sin(turned), pan.x * Mathf.Sin(turned) + pan.y * Mathf.Cos(turned));
            if (Mathf.Abs(input.Zoom) > 0.001f)
            {
                float z = Mathf.Clamp(view.Zoom * (1f - Mathf.Clamp(input.Zoom, -1f, 1f) * 0.09f), 0.42f, 1.15f);
                if (input.Zoom > 0f && z < 0.95f) // towards whatever is under the cursor
                {
                    var o = view.At(Cursor.x / UI.W, 1f - Cursor.y / UI.H);
                    if (o.Floor) view.Middle += (new Vector2(SplitBoard.X(o.Spot.X), SplitBoard.Z(o.Spot.Y)) - view.Middle) * (0.25f * Mathf.Min(1f, input.Zoom));
                }
                else if (z > 1f) view.Middle = Vector2.zero;
                view.Zoom = z;
            }
            view.Middle = new Vector2(Mathf.Clamp(view.Middle.x, -9f, 9f), Mathf.Clamp(view.Middle.y, -6f, 6f));
            if (!NeedsCursor)
            {
                float by = Controls.LocalSwing().x;
                dragging = Mathf.Abs(by) > 0.01f;
                view.Yaw = Mathf.Clamp(view.Yaw - by * 0.7f, -63f, 63f);
            }
        }

        // ------------------------------------------------------------ what a click would do

        Tip Of(Game g, Unit u, Act a)
        {
            var d = Deed.Of(a);
            int left = g.Uses(u, a);
            return new Tip { Title = d.Name }.Say(d.Text).Say((d.Bonus ? "Bonus action" : "Action") + (left >= 0 ? $", {left} left in this room" : ""));
        }

        Vector3 On(Spot s, float up) => SplitBoard.At(s.X, s.Y, view.High(s.X, s.Y) + up);

        /// <summary>Whoever gets a swing at them on the way.</summary>
        void Risks(Game g, Unit u, Way p, Tip tip)
        {
            if (p == null) return;
            int n = 0;
            foreach (var t in g.Threats(u, p.Spots))
            {
                view.Marks.Danger(n++, On(t.Foe.At, 0.08f), (float)t.Foe.R + 0.3f);
                tip.But($"{t.Foe.Name} gets a swing at you");
            }
        }

        static string Far(Way p) => p == null ? "No way to get there" : p.Far ? $"Too far, {p.Cost:0} m to walk" : "";
        static string Health(Unit t) => $"{t.Hp} of {t.Max} health" + (t.Asleep ? ", asleep" : "");
        static string Purse(Unit t) => t.Carry > 0 ? $"Carries {t.Carry}" : "";

        void Show(Unit u, Thing t)
        {
            bool friend = t is Unit f && f.Side == u.Side;
            view.Marks.Aim.Set(On(t.At, 0.09f), (float)t.R + 0.22f, SplitLook.Hex(friend ? 0xa6dc7c : 0xff5a3a));
        }
        void Path(Unit u, Way p) { if (p != null) view.Marks.Way(p, u.Left, Color.white); }

        void Hit(Game g, Unit u, Act a, Thing t)
        {
            var d = Deed.Of(a);
            var p = g.Stand(field, d, t);
            bool far = p == null || p.Far;
            var from = p == null || p.Spots.Count == 0 ? u.At : p.End;
            var o = g.Odds(u, a, t, from);
            var who = t as Unit;
            string harm = d.Dice.Any ? $"{d.Dice.Least} to {d.Dice.Most} damage" : "";
            Show(u, t);
            Path(u, p);
            var tip = Tip = new Tip { Title = who != null ? who.Name : "Barrel", Percent = o.Percent, Gold = who != null ? Purse(who) : "" };
            tip.Say(who != null ? Health(who) : "Goes off when hit. 3 m around it.").Say(a != u.Kit[0] || Mode != Act.None ? d.Name + (harm != "" ? ", " + harm : "") : harm);
            foreach (string why in o.Why) tip.Say(why);
            if (d.Sneak.Any && who != null && g.Helped(u, t, o)) tip.Say($"and {d.Sneak.Least} to {d.Sneak.Most} more from behind");
            if (a == Act.Shove && !far && who != null)
            {
                var s = g.Slides(u, from, who);
                view.Marks.Land.Set(On(s.To, 0.1f), 0.42f, SplitLook.Hex(s.Pit ? 0xff3b2a : 0xffe9b0));
                tip.Say(s.Pit ? "Down the hole" : s.Ledge ? "Off the ledge" : "");
            }
            if (a == Act.Pocket && who != null) tip.Say($"Up to {who.Carry / 2} gold");
            tip.But(far ? Far(p) : "");
            Risks(g, u, p, tip);
            if (!far) want = new Order { What = Verb.Use, Act = a, To = t.Id };
        }

        void Look(Game g, Unit u)
        {
            var at = view.At(Cursor.x / UI.W, 1f - Cursor.y / UI.H);
            Thing thing = at.Who != null ? g.Find(at.Who.Id) : at.Barrel != 0 ? g.Any(at.Barrel) : null;
            var who = thing as Unit;
            var chest = at.Chest != 0 ? g.Any(at.Chest) as Chest : null;
            var loot = at.Loot != 0 ? g.Any(at.Loot) as Loot : null;
            if (Mode != Act.None) { Aimed(g, u, at, thing, loot); return; }

            if (thing != null && (who == null || who.Side != u.Side && who.Up))
            {
                if (u.Act) { Hit(g, u, u.Kit[0], thing); return; }
                Show(u, thing);
                Tip = new Tip { Title = who?.Name ?? "Barrel", Gold = who != null ? Purse(who) : "" }.Say(who != null ? Health(who) : "Goes off when hit. 3 m around it.").But("No action left");
                return;
            }
            if (who != null && who.Side == u.Side && who.Hp <= 0)
            {
                Show(u, who);
                var p = g.Stand(field, 1.8, false, who);
                Path(u, p);
                Tip = new Tip { Title = $"Help {who.Name} up" }.Say($"Action. Back with {Rules.Help} health").But(u.Act ? "" : "No action left").But(Far(p));
                Risks(g, u, p, Tip);
                if (u.Act && p != null && !p.Far) want = new Order { What = Verb.Help, To = who.Id };
                return;
            }
            if (who != null) { Show(u, who); Tip = new Tip { Title = who.Name, Gold = Purse(who) }.Say(who.Hp > 0 ? Health(who) : "Down"); return; }
            if (chest != null && !chest.Open)
            {
                var p = g.Stand(field, 1.8, false, chest);
                var o = g.Lock(u);
                view.Marks.Aim.Set(On(chest.At, 0.09f), 0.85f, SplitLook.Hex(0xffd36b));
                Path(u, p);
                Tip = new Tip { Title = "Open the chest", Percent = o.Percent, Gold = $"About {chest.Value} gold" }.Say("Action");
                foreach (string why in o.Why) Tip.Say(why);
                Tip.Say(g.N == 2 ? "If it is one" : "").But(u.Act ? "" : "No action left").But(Far(p));
                Risks(g, u, p, Tip);
                if (u.Act && p != null && !p.Far) want = new Order { What = Verb.Open, To = chest.Id };
                return;
            }

            if (loot == null && !at.Floor) return;
            if (u.Held != 0) { Tip = new Tip { Title = "Stuck" }.But("Free again at the end of this turn"); return; }
            var to = loot != null ? loot.At : at.Spot;
            var way = g.Walk(field, to.X, to.Y);
            if (way == null) { if (loot != null) Tip = new Tip { Title = Names.Of(loot.Is.Name), Gold = loot.Value + " gold" }.But("No way to walk there. Try a jump"); return; }
            if (way.Cost < 0.3) return;
            Path(u, way);
            view.Marks.Land.Set(On(way.End, 0.09f), 0.42f, way.Far ? SplitLook.Hex(0xff3b2a) : Color.white);
            string metres = $"{way.Cost:0.0} m";
            Tip = new Tip { Title = loot != null ? Names.Of(loot.Is.Name) : metres, Gold = loot != null ? loot.Value + " gold" : "" }.Say(loot != null ? metres : "");
            Tip.But(way.Far ? u.Left > 0.5 ? "Further than you get this turn" : "No legs left" : "");
            if (loot != null) foreach (var t in g.Units) if (t.Asleep) { Tip.But($"The dragon wakes on {g.Doze} or less"); break; }
            Risks(g, u, way, Tip);
            if (u.Left > 0.5) want = new Order { What = Verb.Go, At = to };
        }

        /// <summary>Something has been picked from the bar.</summary>
        void Aimed(Game g, Unit u, SplitView.Under at, Thing thing, Loot loot)
        {
            var d = Deed.Of(Mode);
            var who = thing as Unit;
            view.Marks.Range.Set(On(u.At, 0.05f), (float)d.Range);
            if (d.At == Aim.Point)
            {
                var q = thing != null && Mode == Act.Fireball ? thing.At : loot != null ? loot.At : at.Spot;
                if (!at.Floor && thing == null && loot == null) { Tip = Of(g, u, Mode); return; }
                bool ok = g.Lands(u, Mode, q.X, q.Y);
                if (d.Area > 0)
                {
                    view.Marks.Area.Set(On(q, 0.1f), (float)d.Area, SplitLook.Hex(ok ? 0xff8a2a : 0x777777));
                    var hit = new List<string>(); bool own = false; int n = 0;
                    foreach (var t in g.Units) if (t.Up && g.Catches(u, d, q, t)) { hit.Add(t.Name); own |= t.Side == u.Side; view.Marks.Danger(n++, On(t.At, 0.09f), (float)t.R + 0.25f); }
                    Tip = new Tip { Title = d.Name }.Say($"{d.Dice.Least} to {d.Dice.Most} damage, half if they dodge").Say(hit.Count > 0 ? "Hits " + string.Join(", ", hit) : "").But(ok ? "" : "Too far, or something’s in the way").But(own ? "That includes yours" : "");
                }
                else
                {
                    view.Marks.Land.Set(On(q, 0.1f), 0.45f, SplitLook.Hex(ok ? 0xa6dc7c : 0xff3b2a));
                    Tip = ok ? new Tip { Title = d.Name } : Of(g, u, Mode).But("Not there");
                }
                if (ok) want = new Order { What = Verb.Use, Act = Mode, At = q };
                return;
            }
            var all = g.Targets(u, Mode);
            var to = d.At == Aim.Loot ? loot : thing;
            if (to != null && all.Contains(to))
            {
                if (d.At != Aim.Friend && d.At != Aim.Loot) { Hit(g, u, Mode, to); return; }
                bool ok = g.Reaches(u.At, d.Range, to);
                if (who != null) Show(u, who); else view.Marks.Land.Set(On(to.At, 0.1f), 0.5f, SplitLook.Hex(0xffd36b));
                Tip = who != null ? new Tip { Title = who.Name }.Say(who.Hp > 0 ? Health(who) : "Down").Say(d.Text) : new Tip { Title = Names.Of(loot.Is.Name), Gold = loot.Value + " gold" };
                Tip.But(ok ? "" : "Too far");
                if (ok) want = new Order { What = Verb.Use, Act = Mode, To = to.Id };
                return;
            }
            int k = 0;
            foreach (var t in all) if (t is Unit f && k < 6) view.Marks.Danger(k++, On(f.At, 0.08f), (float)f.R + 0.2f);
            Tip = Of(g, u, Mode).But(all.Count > 0 ? "" : d.At == Aim.Loot ? "Nothing lies around" : "Nobody to use it on");
        }
    }
}
