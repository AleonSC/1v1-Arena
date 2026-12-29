using Toys.Sim;
using UnityEngine;

namespace Toys
{
    /// <summary>
    /// One player's hand over the floor: turns a cursor into orders. Click a squad to pick it, click anywhere else to send it there.
    /// It only looks at a ToyState, so it works the same for the online joiner.
    /// </summary>
    public sealed class ToyHand
    {
        public readonly int Side;
        readonly int who;         // for Controls.LocalHand
        readonly bool alone;      // this machine's only human
        readonly System.Func<Order, Answer> send;
        readonly ToyCamera camera;

        /// <summary>From the middle of the screen, in screen heights; the same on the virtual screen of UI; and on the floor.</summary>
        public Vector2 Cursor { get; private set; }
        public Vector2 OnScreen { get; private set; }
        public Vector2 OnFloor { get; private set; }
        /// <summary>The squad that does what it's told, the one under the cursor, and the one whose card is (or -1).</summary>
        public int Picked { get; private set; }
        public int Over { get; private set; } = -1;
        public int OverCard { get; private set; } = -1;
        public bool Playing { get; private set; }
        /// <summary>Whether the special is ready, and whether it would reach the cursor.</summary>
        public bool CanSpecial { get; private set; }
        public bool InReach { get; private set; }
        /// <summary>The cursor is on a wagon of the train that waits: whoever is sent there gets on it.</summary>
        public bool Rides { get; private set; }
        /// <summary>Whether to draw a cursor for it: the mouse has its own.</summary>
        public bool NeedsCursor => !usesMouse;

        /// <summary>What went wrong last.</summary>
        public string Said { get; private set; } = "";
        public float SaidAt { get; private set; } = -9f;

        /// <summary>For the sound: what it did this frame.</summary>
        public bool Chose { get; private set; }
        public bool Sent { get; private set; }
        public bool Refused { get; private set; }

        bool held, usesMouse, dragging;
        Vector2 mouse, draggedFrom;
        float pickedAt = -9f;

        public ToyHand(int side, int who, ToyCamera camera, System.Func<Order, Answer> send)
        {
            Side = side; this.who = who; this.camera = camera; this.send = send;
            alone = who < 0;
            Cursor = alone ? Vector2.zero : new Vector2((side == 0 ? -0.25f : 0.25f) * UI.W / UI.H, 0f);
        }

        /// <summary>This player's part of the screen, on the virtual screen of UI.</summary>
        public Rect Part
        {
            get
            {
                var part = GameManager.ViewportFor(Side) ?? new Rect(0f, 0f, 1f, 1f);
                return new Rect(part.x * UI.W, 0f, part.width * UI.W, UI.H);
            }
        }

        public void Update(ToyState s, float dt, bool playing)
        {
            Playing = playing;
            Chose = Sent = Refused = false;
            var input = Controls.LocalHand(who);
            if (input.HasMouse && (input.Mouse - mouse).sqrMagnitude > 0f) { usesMouse = true; mouse = input.Mouse; if (!dragging) Cursor = mouse; }
            if (input.Nudge.sqrMagnitude > 0.01f) { usesMouse = false; Cursor += input.Nudge * (0.75f * dt); }
            var part = Part;
            float wide = UI.W / UI.H / 2f, left = part.x / UI.H - wide + 0.012f, right = part.xMax / UI.H - wide - 0.012f;
            Cursor = new Vector2(Mathf.Clamp(Cursor.x, left, right), Mathf.Clamp(Cursor.y, -0.49f, 0.49f));
            OnScreen = new Vector2((Cursor.x + wide) * UI.H, (0.5f - Cursor.y) * UI.H);

            // ---- the view: keys, a stick, the middle button, or the cursor against the edge
            Vector2 pan = input.Pan, off = Vector2.zero;
            float edge = alone ? 0.012f : 0.05f;
            if (!dragging && !(alone && !Application.isFocused))
            {
                if (Cursor.x < left + edge) off.x = -1f; else if (Cursor.x > right - edge) off.x = 1f;
                if (Cursor.y < -0.49f + edge) off.y = -1f; else if (Cursor.y > 0.49f - edge) off.y = 1f;
            }
            if (pan.sqrMagnitude < 0.01f) pan = off;
            camera.Pan(Vector2.ClampMagnitude(pan, 1f), dt);
            camera.Zoom(input.Zoom * 0.14f);
            if (input.Grab && input.HasMouse)
            {
                if (dragging) camera.Pan((draggedFrom - input.Mouse) * (0.95f / Mathf.Max(0.001f, dt)), dt);
                dragging = true;
                draggedFrom = input.Mouse;
            }
            else dragging = false;
            var pixel = new Vector2(OnScreen.x, UI.H - OnScreen.y) * UI.Scale;
            OnFloor = camera.OnFloor(pixel);
            // The floor of a wagon is where it looks to be, not where the mat behind it is.
            var up = camera.OnFloor(pixel, ToyYard.Deck);
            if (War.OnWagon(s.TrainAt, s.TrainWait, up)) OnFloor = up;
            Rides = War.OnWagon(s.TrainAt, s.TrainWait, OnFloor);

            bool pressed = input.Hold && !held;
            held = input.Hold;
            var unit = s.Of(Side, Picked);
            bool there = s.Middle(Side, Picked, out var middle) && unit.Hand < 0f;
            CanSpecial = there && unit.Wait <= 0f && !s.Frozen[Side];
            InReach = (OnFloor - middle).magnitude < (Picked == (int)Kind.Rifles ? Rules.GrenadeRange : Rules.BarrageRange);
            OverCard = ToyHud.CardAt(part, OnScreen);
            Over = OverCard >= 0 ? -1 : Under(s);
            if (!playing) { Over = -1; return; }

            if (input.Digit >= 1 && input.Digit <= Rules.Squads) Pick(s, input.Digit - 1);
            if (input.Step != 0) Pick(s, (Picked + input.Step + Rules.Squads) % Rules.Squads);
            if (input.Cancel || input.View) Give(Order.Freeze(!s.Frozen[Side]));
            if (input.Weapon) Special(s);
            if (!pressed) return;
            if (OverCard >= 0) Pick(s, OverCard);
            else if (Over >= 0) Pick(s, Over);
            else if (!there) Say(unit.Tidied ? "In the toy box" : unit.Hand >= 0f ? "Mom has them" : "On their way back");
            else if (s.Frozen[Side] && Give(Order.Go(Picked, OnFloor)) == Answer.Done) Say("They'll go once you unfreeze");
            else if (!s.Frozen[Side]) Give(Order.Go(Picked, OnFloor));
        }

        /// <summary>One of the player's other squads, if a soldier of it is right under the cursor.</summary>
        int Under(ToyState s)
        {
            int best = -1;
            float closest = 0.05f;
            for (int q = 0; q < Rules.Squads; q++)
                for (int n = 0; n < Rules.Men; n++)
                {
                    var m = s.Man(Side, q, n);
                    if (!m.Here) continue;
                    // He's taller than he is wide: his chest counts as much as his feet.
                    float d = Mathf.Min((m.At - OnFloor).magnitude, (m.At + new Vector2(0f, 0.04f) - OnFloor).magnitude);
                    if (d < closest) { closest = d; best = q; }
                }
            return best == Picked ? -1 : best;
        }

        /// <summary>Twice within a moment: also has a look at them.</summary>
        void Pick(ToyState s, int squad)
        {
            if (squad == Picked && Time.unscaledTime - pickedAt < 0.45f && s.Middle(Side, squad, out var at)) camera.Go(at);
            if (squad != Picked) Chose = true;
            Picked = squad;
            pickedAt = Time.unscaledTime;
        }

        void Special(ToyState s)
        {
            var unit = s.Of(Side, Picked);
            if (s.Frozen[Side]) { Say("You're frozen"); return; }
            if (s.Alive(Side, Picked) == 0 || unit.Hand >= 0f) { Say("Nobody's there"); return; }
            if (unit.Wait > 0f) { Say($"Ready in {Mathf.CeilToInt(unit.Wait)}"); return; }
            if (Picked != (int)Kind.Crawlers && !InReach) { Say("Too far"); return; }
            if (Picked == (int)Kind.Crawlers)
            {
                int laid = 0;
                foreach (var m in s.Laid) if (m.Here && m.Side == Side) laid++;
                if (laid >= Rules.MostMines) { Say($"No more than {Rules.MostMines} mines"); return; }
            }
            Give(Order.Special(Picked, OnFloor));
        }

        Answer Give(Order o)
        {
            var a = send(o);
            if (a == Answer.Done) { if (o.What != Verb.Freeze) Sent = true; }
            else Say(a == Answer.TooFar ? "Too far" : a == Answer.NotReady ? "Not ready" : a == Answer.TooMany ? "No more mines" : a == Answer.Nobody ? "Nobody's there" : "Not now");
            return a;
        }

        void Say(string what) { Said = what; SaidAt = Time.unscaledTime; Refused = true; }
    }
}
