using System.Collections.Generic;
using Siege.Sim;
using UnityEngine;

namespace Siege
{
    public enum Act { Wall, Mend, Raze, Machine, Troop }

    /// <summary>One button of the bar at the bottom. They are on four tabs.</summary>
    public sealed class Tool
    {
        public string Name, What;
        public Act Act;
        /// <summary>Which Stuff, Kind or Troop.</summary>
        public int Which;
        public int Price;

        static Tool Wall(Stuff s, string name, string what) => new Tool { Act = Act.Wall, Which = (int)s, Name = name, What = what, Price = Plot.Price(s, false) };
        static Tool Machine(Kind k, string name, string what) => new Tool { Act = Act.Machine, Which = (int)k, Name = name, What = what, Price = Rules.Of(k).Price };
        static Tool Troop(Troop t, string name, string what) => new Tool { Act = Act.Troop, Which = (int)t, Name = name, What = what, Price = Rules.Of(t).Price };

        /// <summary>In the order of the pictures in Scenes.SiegeTools().</summary>
        public static readonly Tool[] All =
        {
            Wall(Stuff.Timber, "Timber", "Light and cheap. Bends a long way, but burns"),
            Wall(Stuff.Stone, "Stone", "Strong and fireproof, but heavy: hold it up. Drag over timber to replace it"),
            new Tool { Act = Act.Mend, Name = "Repair", What = "Click what's damaged. Half price" },
            new Tool { Act = Act.Raze, Name = "Tear down", What = "Click what has to go. Pays back half" },
            Machine(Kind.Archers, "Archers", "Shoot at troops by themselves"),
            Machine(Kind.Ballista, "Ballista", "Fires straight. Goes through timber and picks off weapons"),
            Machine(Kind.Catapult, "Catapult", "Lobs boulders over the walls"),
            Machine(Kind.Cannon, "Cannon", "Smashes stone. Heavy, so it needs a good floor"),
            Machine(Kind.FirePot, "Fire pots", "Sets timber and the ground alight"),
            Machine(Kind.Oil, "Boiling oil", "Pours itself over troops below. Put it at the front"),
            Machine(Kind.Mint, "Mint", "More gold every second"),
            Machine(Kind.Masons, "Masons", "Repair everything near them for free"),
            Troop(Sim.Troop.Swords, "Swordsmen", "Three of them, for the nearest wall"),
            Troop(Sim.Troop.Sapper, "Sapper", "Runs at the foundations and blows himself up"),
            Troop(Sim.Troop.Ram, "Ram", "Slow, and arrows hardly hurt it. Breaks stone"),
        };

        /// <summary>What's on each tab, from left to right: 1 to 4 pick them.</summary>
        public static readonly (string Name, int[] Tools)[] Tabs =
        {
            ("Build", new[] { 0, 1, 2, 3 }),
            ("Weapons", new[] { 5, 6, 7, 8 }),
            ("Workshop", new[] { 4, 9, 10, 11 }),
            ("Troops", new[] { 12, 13, 14 }),
        };

        /// <summary>The tab a tool is on.</summary>
        public static int TabOf(int tool) => System.Array.FindIndex(Tabs, t => System.Array.IndexOf(t.Tools, tool) >= 0);
    }

    /// <summary>
    /// One player's hand on the battlefield: turns a cursor into building, aiming and sending troops. It checks a plan
    /// against a Plot before ordering it, so it works the same for the online joiner.
    /// </summary>
    public sealed class SiegeHand
    {
        const float Reach = 1.5f, WeaponReach = 1.35f;

        public readonly int Side;
        readonly System.Func<Order, Trouble> send;

        /// <summary>From the middle of the screen, in screen heights.</summary>
        public Vector2 Cursor;
        /// <summary>The same place on the virtual screen of UI, and on the battlefield.</summary>
        public Vector2 OnScreen { get; private set; }
        public Vector2 OnField { get; private set; }
        public int Picked { get; private set; }
        public Tool Tool => Tool.All[Picked];
        /// <summary>The tab that's open. The tool in hand may be on another.</summary>
        public int Tab { get; private set; }
        /// <summary>The button, or the tab, under the cursor, or -1. OnBar: it's somewhere on the bar, so not on the battlefield.</summary>
        public int Over { get; private set; } = -1;
        public int OverTab { get; private set; } = -1;
        public bool OnBar { get; private set; }

        // ---- building
        public readonly List<Piece> Plan = new List<Piece>();
        public bool Dragging { get; private set; }
        public Vector2Int From { get; private set; }
        public Vector2Int To { get; private set; }
        /// <summary>What it costs, and what is wrong with it.</summary>
        public int Price { get; private set; }
        public Trouble Trouble { get; private set; }
        /// <summary>The cell a weapon would go to. Hovering: there is one under the cursor.</summary>
        public Vector2Int Cell { get; private set; }
        public bool Hovering { get; private set; }
        /// <summary>The weapon under the cursor, or 0.</summary>
        public int Near { get; private set; }
        /// <summary>What would be repaired or torn down: from one end to the other. A machine has both in its middle.</summary>
        public Vector2 TargetA { get; private set; }
        public Vector2 TargetB { get; private set; }
        /// <summary>How much strain the plan would put on the worst wall: above 1, something breaks. -1: still working it out.</summary>
        public float Strain => engineer.Done ? engineer.Worst : -1f;
        readonly Engineer engineer = new Engineer();
        readonly Plot plot = new Plot();
        long studied = -1;

        // ---- aiming
        /// <summary>The weapon in hand, or 0.</summary>
        public int Weapon { get; private set; }
        public float Angle { get; private set; }
        public readonly List<Vector2> Path = new List<Vector2>();
        /// <summary>Where the last shot of the weapon in hand went.</summary>
        public List<Vector2> LastPath => lastPaths.TryGetValue(Weapon, out var p) ? p : null;
        readonly Dictionary<int, List<Vector2>> lastPaths = new Dictionary<int, List<Vector2>>();
        bool pulling; // the button that picked the weapon up is still down
        Vector2 pulledFrom;

        // ---- what it has to say
        public string Said { get; private set; }
        public float SaidAt { get; private set; } = -9f;

        bool held, usesMouse;
        Vector2 mouse, grabbed;
        float again;
        SiegeState state;

        public SiegeHand(int side, System.Func<Order, Trouble> send)
        {
            Side = side; this.send = send;
        }

        /// <summary>Whether to draw a cursor for it: the mouse has its own.</summary>
        public bool NeedsCursor => !usesMouse;
        public int Gold => (int)state.Gold[Side];

        public void Update(SiegeState now, SiegeView view, float dt, bool playing)
        {
            state = now;
            var input = Controls.LocalHand(true);
            if (input.HasMouse && (input.Mouse - mouse).sqrMagnitude > 0f) { usesMouse = true; mouse = Cursor = input.Mouse; }
            if (input.Nudge.sqrMagnitude > 0.01f) { usesMouse = false; Cursor += input.Nudge * (0.8f * dt); }
            float wide = UI.W / UI.H / 2f;
            Cursor = new Vector2(Mathf.Clamp(Cursor.x, -wide, wide), Mathf.Clamp(Cursor.y, -0.5f, 0.5f));
            OnScreen = new Vector2((Cursor.x + wide) * UI.H, (0.5f - Cursor.y) * UI.H);
            OnField = view.Camera.ToField(Cursor);
            Look(input, view, dt);
            Over = SiegeHud.ToolAt(Tab, OnScreen);
            OverTab = SiegeHud.TabAt(OnScreen);
            OnBar = SiegeHud.OnBar(OnScreen);

            bool pressed = input.Hold && !held, released = !input.Hold && held;
            held = input.Hold;
            state.Fill(plot, Side);
            if (!playing) { Drop(); view.StopPointing(); return; }

            if (input.Step != 0) Open((Tab + input.Step + Tool.Tabs.Length) % Tool.Tabs.Length);
            var tools = Tool.Tabs[Tab].Tools;
            if (input.Digit > 0 && input.Digit <= tools.Length) Pick(tools[input.Digit - 1]);
            if (input.Cross != 0) Along(input.Cross);
            if (input.Weapon) NextWeapon();
            if (input.Cancel) Cancel();

            if (Weapon != 0) Aim(view, pressed, released);
            else if (pressed && OnBar) Press();
            else Build(pressed, released, dt);
        }

        // ---------------------------------------------------------------- the view

        void Look(HandInput input, SiegeView view, float dt)
        {
            var cam = view.Camera;
            if (input.Pan.sqrMagnitude > 0.01f) cam.Pan(input.Pan * (cam.Wide * 0.8f * dt));
            if (input.Zoom != 0f) { cam.Zoom(input.Zoom, OnField); }
            if (input.View) { if (cam.SeesAll) cam.Home(Side); else cam.All(); }
            if (input.Grab) { if (grabbed != Vector2.zero) cam.Pan((grabbed - Cursor) * (cam.Wide / (UI.W / UI.H))); grabbed = Cursor; }
            else grabbed = Vector2.zero;
        }

        // ---------------------------------------------------------------- tools

        /// <summary>Only shows what's on it: the tool or the weapon in hand stays there.</summary>
        void Open(int tab)
        {
            if (tab == Tab) return;
            Tab = tab;
            Over = SiegeHud.ToolAt(Tab, OnScreen);
            Sfx.PlayLocal(Sound.Click, 0.3f, 1.15f);
        }

        /// <summary>A click on the bar.</summary>
        void Press()
        {
            if (OverTab >= 0) Open(OverTab);
            else if (Over >= 0) Pick(Over);
        }

        /// <summary>The next tool on this tab, or the one before. Troops are only picked: they go when the button is pressed.</summary>
        void Along(int way)
        {
            var tools = Tool.Tabs[Tab].Tools;
            int at = Weapon != 0 ? -1 : System.Array.IndexOf(tools, Picked);
            Pick(tools[at < 0 ? way > 0 ? 0 : tools.Length - 1 : (at + way + tools.Length) % tools.Length], false);
        }

        void Pick(int tool, bool recruit = true)
        {
            if (tool < 0 || tool >= Tool.All.Length) return;
            var t = Tool.All[tool];
            if (t.Act == Act.Troop && recruit) { Recruit(t); return; }
            Drop();
            if (Picked != tool) Sfx.PlayLocal(Sound.Click, 0.4f);
            Picked = tool;
            Tab = Tool.TabOf(tool);
        }

        void Recruit(Tool t)
        {
            var trouble = CanRecruit(state, Side, (Troop)t.Which);
            if (trouble == Trouble.None) trouble = send(Order.Recruit((Troop)t.Which));
            if (trouble != Trouble.None) Refuse(trouble);
        }

        public static Trouble CanRecruit(SiegeState s, int side, Troop t)
        {
            if (!s.AtWar) return Trouble.Truce;
            if (s.Gold[side] < Rules.Of(t).Price) return Trouble.NoGold;
            if (s.Wait[side * 3 + (int)t] > 0f) return Trouble.NotReady;
            int mine = 0;
            foreach (var m in s.Men) if (m.Side == side) mine++;
            return mine + Rules.Of(t).Count > Rules.MaxTroops / 2 ? Trouble.Crowded : Trouble.None;
        }

        void Drop()
        {
            Dragging = pulling = false;
            Weapon = 0;
            Plan.Clear(); Path.Clear();
            Forget();
        }

        void Cancel()
        {
            if (Dragging || Weapon != 0) Drop();
            else if (Picked > 1) Pick(0);
        }

        void Say(string what) { Said = what; SaidAt = Time.unscaledTime; }

        void Refuse(Trouble t)
        {
            Say(Why(t));
            Sfx.PlayLocal(Sound.Empty, 0.5f, 0.8f);
        }

        public static string Why(Trouble t)
        {
            switch (t)
            {
                case Trouble.NoGold: return "Not enough gold";
                case Trouble.NoFooting: return "Start from the ground or a wall";
                case Trouble.Outside: return "Outside your land";
                case Trouble.Taken: return "Something stands there";
                case Trouble.Braced: return "In the way of a brace";
                case Trouble.NoFloor: return "Needs a floor";
                case Trouble.TooMany: return "That's the most you can have";
                case Trouble.Truce: return "Wait for the horn";
                case Trouble.NotReady: return "Not ready yet";
                case Trouble.Crowded: return "Enough troops out there";
                default: return "Nothing to do here";
            }
        }

        // ---------------------------------------------------------------- building

        /// <summary>The joint under the cursor: a real one if it's near, even if the castle sags.</summary>
        Vector2Int Joint(Vector2 at)
        {
            var best = new Vector2Int(Mathf.Clamp(Mathf.RoundToInt(Field.Column(Side, at.x)), 0, Field.Columns), Mathf.Clamp(Mathf.RoundToInt(at.y / Field.Cell), 0, Field.Rows));
            float near = Reach * 0.8f;
            foreach (var w in state.Walls)
            {
                if (w.Side != Side || !w.Held) continue;
                float a = (w.A - at).magnitude, b = (w.B - at).magnitude;
                if (a < near) { near = a; best = new Vector2Int(w.C0, w.R0); }
                if (b < near) { near = b; best = new Vector2Int(w.C1, w.R1); }
            }
            return best;
        }

        /// <summary>Where a joint is, or would be.</summary>
        public Vector2 Spot(int c, int r)
        {
            foreach (var w in state.Walls)
            {
                if (w.Side != Side || !w.Held) continue;
                if (w.C0 == c && w.R0 == r) return w.A;
                if (w.C1 == c && w.R1 == r) return w.B;
            }
            return Field.Spot(Side, c, r);
        }

        bool OnLand(Vector2 at) { float c = Field.Column(Side, at.x); return c > -0.8f && c < Field.Columns + 0.8f && at.y > -2f && at.y < Field.Rows * Field.Cell + 2f; }

        void Build(bool pressed, bool released, float dt)
        {
            Hovering = false;
            Near = 0;
            Path.Clear();
            var tool = Tool;
            if (!Dragging)
            {
                Plan.Clear(); Price = 0; Trouble = Trouble.None;
                if (OnBar || !OnLand(OnField)) { Forget(); if (pressed && !OnBar && tool.Act == Act.Troop) Recruit(tool); return; }
                // A weapon can be picked up whatever tool is in hand.
                if (tool.Act != Act.Mend && tool.Act != Act.Raze && WeaponAt(OnField, out var weapon))
                {
                    Near = weapon.Id;
                    Forget();
                    if (pressed) Take(weapon.Id, true);
                    return;
                }
            }
            switch (tool.Act)
            {
                case Act.Wall:
                    To = Joint(OnField);
                    if (!Dragging) { From = To; Hovering = true; Forget(); if (pressed) Dragging = true; return; }
                    Trouble = plot.Plan(From.x, From.y, To.x, To.y, (Stuff)tool.Which, Plan, out int price);
                    Price = price;
                    if (From == To) Trouble = Trouble.None;
                    if (Plan.Count > 0 && (Trouble == Trouble.None || Trouble == Trouble.NoGold)) Study((Stuff)tool.Which, null);
                    else Forget();
                    if (!released) return;
                    if (From != To)
                    {
                        if (Trouble == Trouble.None && Plan.Count > 0) Give(Order.Build(From.x, From.y, To.x, To.y, (Stuff)tool.Which));
                        else Refuse(Trouble == Trouble.None ? Trouble.Nothing : Trouble);
                    }
                    Dragging = false;
                    Plan.Clear();
                    break;

                case Act.Machine:
                    var kind = (Kind)tool.Which;
                    Cell = CellAt(OnField, out bool there);
                    Hovering = there;
                    if (!there) { Forget(); if (pressed) Refuse(Trouble.NoFloor); return; }
                    Trouble = plot.Check(kind, Cell.x, Cell.y);
                    Price = tool.Price;
                    if (Trouble == Trouble.None || Trouble == Trouble.NoGold) Study(Stuff.Timber, kind); else Forget();
                    if (!pressed) return;
                    if (Trouble == Trouble.None) Give(Order.Place(kind, Cell.x, Cell.y)); else Refuse(Trouble);
                    break;

                case Act.Mend:
                    Hovering = Target(OnField, true, out int cost);
                    Price = cost;
                    again -= dt;
                    if (!held || again > 0f && !pressed) return;
                    if (Hovering && cost <= Gold) { again = 0.22f; send(Order.Mend(OnField)); }
                    else if (pressed) Refuse(Hovering ? Trouble.NoGold : Trouble.Nothing);
                    break;

                case Act.Raze:
                    Hovering = Target(OnField, false, out int back);
                    Price = -back;
                    if (!pressed) return;
                    var trouble = send(Order.Raze(OnField));
                    if (trouble != Trouble.None) Refuse(trouble);
                    break;

                default:
                    if (pressed) Recruit(tool);
                    break;
            }
        }

        void Give(Order o)
        {
            var trouble = send(o);
            if (trouble != Trouble.None) Refuse(trouble);
            Forget();
        }

        /// <summary>The cell whose floor is right under the cursor.</summary>
        Vector2Int CellAt(Vector2 at, out bool there)
        {
            int c = Mathf.Clamp(Mathf.FloorToInt(Field.Column(Side, at.x)), 0, Field.Columns - 1), top = Mathf.Clamp(Mathf.FloorToInt((at.y + 0.9f) / Field.Cell), 0, Field.Rows);
            // Pointing at the air above a floor will do, as long as nothing is in between.
            for (int r = top; r >= Mathf.Max(0, top - 1); r--) if (plot.Floor(c, r)) { there = true; return new Vector2Int(c, r); }
            there = false;
            return new Vector2Int(c, top);
        }

        /// <summary>What a repair, or tearing down, would pick at this spot, and what that costs or pays: see Castle.</summary>
        bool Target(Vector2 at, bool mend, out int price)
        {
            price = 0;
            bool found = false;
            float near = Castle.Reach;
            foreach (var e in state.Engines)
            {
                float d = (e.Middle - at).magnitude;
                if (e.Side != Side || d >= near) continue;
                near = d;
                found = e.Kind != Kind.King && !e.Falling && (!mend || e.Built >= 1f && e.Health < 0.995f);
                TargetA = TargetB = e.Middle;
                price = mend ? Castle.MendCost(Rules.Of(e.Kind).Price, 1f - e.Health) : (int)(Rules.Of(e.Kind).Price * Rules.Refund * e.Health);
            }
            if (found) return true;
            near = Castle.Reach;
            foreach (var w in state.Walls)
            {
                if (w.Side != Side || !w.Held || mend && (w.Built < 1f || w.Health >= 0.995f && w.Fire <= 0f)) continue;
                float d = Battle.Distance(at, w.A, w.B), worth = Plot.Price(w.Stuff, !w.Level && !w.Upright);
                if (d >= near) continue;
                near = d; found = true;
                TargetA = w.A; TargetB = w.B;
                price = mend ? Castle.MendCost(worth, 1f - w.Health) : (int)(worth * Rules.Refund * w.Health);
            }
            return found;
        }

        // ---------------------------------------------------------------- will it hold?

        void Forget() { if (studied == -1) return; studied = -1; engineer.Forget(); }

        /// <summary>Works on the answer a little every frame, and starts over when the plan or the castle changes.</summary>
        void Study(Stuff stuff, Kind? machine)
        {
            long plan = machine.HasValue ? 7L + (int)machine.Value * 31L + Cell.x * 1009L + Cell.y * 50021L : 3L + (int)stuff * 5L + From.x * 101L + From.y * 1511L + To.x * 23003L + To.y * 350003L;
            long castle = 0;
            foreach (var w in state.Walls) if (w.Side == Side && w.Held) castle += w.Id * 7919L + (int)(w.Health * 5f);
            foreach (var e in state.Engines) if (e.Side == Side && !e.Falling) castle += e.Id * 104729L;
            long both = (plan * 1000003L ^ castle) & long.MaxValue;
            if (both != studied)
            {
                studied = both;
                engineer.Begin(plot, machine.HasValue ? null : Plan, stuff, machine, Cell.x, Cell.y);
            }
            if (!engineer.Done) engineer.Work(36);
        }

        // ---------------------------------------------------------------- aiming

        bool WeaponAt(Vector2 at, out SiegeState.Engine found)
        {
            found = default;
            float near = WeaponReach;
            foreach (var e in state.Engines)
            {
                if (e.Side != Side || e.Falling || !Rules.Of(e.Kind).Aimed) continue;
                float d = (e.Middle - at).magnitude;
                if (d < near) { near = d; found = e; }
            }
            return near < WeaponReach;
        }

        void Take(int id, bool pull)
        {
            Drop();
            Weapon = id;
            pulling = pull;
            pulledFrom = OnField;
            Sfx.PlayLocal(Sound.Click, 0.4f, 0.8f);
        }

        /// <summary>The next one that can fire. If none can, the next one.</summary>
        void NextWeapon()
        {
            int best = 0;
            float rank = float.MaxValue;
            foreach (var e in state.Engines)
            {
                if (e.Side != Side || e.Falling || !Rules.Of(e.Kind).Aimed) continue;
                float r = (e.Ready ? 0f : 1e8f * (1f + e.Reload)) + (e.Id > Weapon ? e.Id : e.Id + 1e7f);
                if (e.Id == Weapon) r += 1e9f;
                if (r < rank) { rank = r; best = e.Id; }
            }
            if (best != 0) Take(best, false); else Refuse(Trouble.Nothing);
        }

        void Aim(SiegeView view, bool pressed, bool released)
        {
            Hovering = false;
            Near = 0;
            Plan.Clear();
            if (!state.Find(Weapon, out var e) || e.Falling) { Drop(); return; }
            var spec = Rules.Of(e.Kind);
            int way = Field.Way(Side);
            var pivot = e.At + (e.Kind == Kind.Cannon ? new Vector2(0f, 1f) : e.Kind == Kind.Ballista ? new Vector2(0f, 1.3f) : new Vector2(0.2f * way, 2.5f));
            var d = OnField - pivot;
            if (d.magnitude > 0.8f && !(pulling && (OnField - pulledFrom).magnitude < 0.6f))
            {
                float angle = Mathf.Atan2(d.y, d.x * way) * Mathf.Rad2Deg;
                if (angle < -90f) angle += 360f; // behind the weapon counts as up
                Angle = Mathf.Clamp(angle, spec.Low, spec.High);
            }
            else if (pulling) Angle = Mathf.Clamp(e.Aim, spec.Low, spec.High);
            view.Point(Weapon, Angle);
            Trace(e, spec, Path);

            if (pressed)
            {
                if (OnBar) { Press(); return; }
                if (WeaponAt(OnField, out var other)) { if (other.Id == Weapon) Drop(); else Take(other.Id, true); return; }
                Fire(e);
            }
            else if (released && pulling)
            {
                pulling = false;
                if ((OnField - pulledFrom).magnitude < 1.4f) return; // a click: stays in hand, and the next click fires
                Fire(e);
                Drop();
            }
        }

        void Fire(in SiegeState.Engine e)
        {
            var trouble = !state.AtWar ? Trouble.Truce : !e.Ready ? Trouble.NotReady : Trouble.None;
            if (trouble == Trouble.None) trouble = send(Order.Shoot(e.Id, Angle));
            if (trouble == Trouble.None) lastPaths[e.Id] = new List<Vector2>(Path);
            else if (trouble == Trouble.NotReady) { Say(e.Built < 1f ? "Still building it" : "Reloading"); Sfx.PlayLocal(Sound.Empty, 0.4f, 0.8f); }
            else Refuse(trouble);
        }

        /// <summary>Where the shot would go in this wind, down to the ground.</summary>
        void Trace(in SiegeState.Engine e, Spec spec, List<Vector2> into)
        {
            into.Clear();
            var at = Battle.Muzzle(e.Kind, Side, e.At, Angle);
            var speed = Battle.Launch(Side, Angle, spec.Speed);
            const float step = 1f / 30f;
            for (int i = 0; i < 300; i++)
            {
                if (i % 2 == 0) into.Add(at);
                speed += Battle.Pull(spec.Shot, state.Wind) * step;
                at += speed * step;
                if (Mathf.Abs(at.x) > Field.Edge + 5f || at.y < Field.Ground(state.Map, at.x)) break;
            }
            into.Add(at);
        }
    }
}
