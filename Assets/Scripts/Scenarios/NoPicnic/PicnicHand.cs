using System;
using Picnic.Sim;
using UnityEngine;

namespace Picnic
{
    /// <summary>
    /// The hand of whoever plays at this machine: turns a mouse, or a cursor that a stick moves, into orders. It only looks at the game,
    /// so it's the same for the online joiner.
    /// </summary>
    public sealed class PicnicHand
    {
        public readonly int Side;
        /// <summary>On the HUD.</summary>
        public Vector2 Cursor { get; private set; }
        /// <summary>Whether a cursor has to be drawn: the mouse has its own.</summary>
        public bool OnStick { get; private set; }
        /// <summary>Which Tool is about to be built, or -1.</summary>
        public int Building { get; private set; } = -1;
        /// <summary>The tower whose buttons are open, or null.</summary>
        public Tower Held { get; private set; }
        /// <summary>With a gamepad: which Pest goes next, or -1.</summary>
        public int Sending { get; private set; } = -1;
        /// <summary>The button the cursor is on: see PicnicHud. -1: none.</summary>
        public int Button { get; private set; } = -1;
        public Ghost Ghost;
        /// <summary>What went wrong last, and for how long that is still shown.</summary>
        public string Said = "";
        public float SaidFor;
        /// <summary>It doesn't work. Somebody should hear that.</summary>
        public bool Refused;

        readonly Func<Order, Answer> give;
        Vector2 mouse;
        bool down;
        int lastBuilt = -1;

        public PicnicHand(int side, Func<Order, Answer> give) { Side = side; this.give = give; Cursor = new Vector2(UI.W * (side == 0 ? 0.35f : 0.65f), UI.H * 0.45f); }

        struct Spot { public int Side, C, R; public Vector2 At; public Bug Bug; public Food Food; public Tower Tower; }

        /// <summary>What lies under the cursor. Of several bugs the nearest, and a raccoon is easier to hit.</summary>
        Spot Under(Game g, PicnicView view)
        {
            var o = new Spot();
            o.At = view.Pick(Cursor, 0.05f, out o.Side);
            o.C = Mathf.FloorToInt(o.At.x); o.R = Mathf.FloorToInt(o.At.y);
            if (o.Side != Side) return o;
            var s = g.Sides[Side];
            float near = 0.75f;
            foreach (var b in s.Bugs)
            {
                float d = (view.Pick(Cursor, b.Flies ? 0.8f : b.Up + 0.2f, out _) - b.At).magnitude - (b.What == Pest.Raccoon ? 0.4f : 0f);
                if (d < near) { near = d; o.Bug = b; }
            }
            near = 0.7f;
            foreach (var f in s.Food) if (f.At == Lies.Ground && (f.Where - o.At).magnitude < near) { near = (f.Where - o.At).magnitude; o.Food = f; }
            if (Rules.Inside(o.C, o.R)) o.Tower = s.On(o.C, o.R);
            return o;
        }

        void No(string why) { Said = why; SaidFor = 1.4f; Refused = true; }

        /// <summary>An order, and what to say if it can't be done.</summary>
        bool Give(Order o)
        {
            switch (give(o))
            {
                case Answer.Done: return true;
                case Answer.NoSugar: No("Not enough sugar"); break;
                case Answer.NoWay: No("Leave them a way through"); break;
                case Answer.Bug: No("There's a bug there"); break;
            }
            return false;
        }

        void Choose(int tool) { Held = null; Building = Building == tool ? -1 : tool; }

        void Send(Game g, int pest)
        {
            if (g.CanSend(Side, (Pest)pest) == Answer.Later) { int from = Rules.Of((Pest)pest).From; No($"The raccoon comes out after {from / 60}:{from % 60:00}"); return; }
            if (g.CanSend(Side, (Pest)pest) == Answer.NoSugar) { No("Not enough sugar"); return; }
            Give(Order.Send((Pest)pest));
        }

        void Build(Game g, in Spot u, bool dragged)
        {
            if (u.Side != Side) { if (!dragged) No("That's their lawn"); return; }
            var can = g.CanBuild(Side, (Tool)Building, u.C, u.R);
            if (can != Answer.Done && (dragged || can == Answer.Taken)) return;
            // The joiner's game doesn't know at once: it's looked at here as well.
            if (can == Answer.NoSugar) { No("Not enough sugar"); return; }
            if (can == Answer.NoWay) { No("Leave them a way through"); return; }
            if (can == Answer.Bug) { No("There's a bug there"); return; }
            if (Give(Order.Build((Tool)Building, u.C, u.R))) lastBuilt = Rules.Cell(u.C, u.R);
        }

        void Stronger(Game g, Tower t)
        {
            if (t == null || Game.Price(t) < 0) return;
            if (g.Sides[Side].Sugar < Game.Price(t)) No("Not enough sugar"); else Give(Order.Stronger(t.Id));
        }

        public void Update(Game g, PicnicView view, PicnicHud hud, float dt, bool playing)
        {
            Refused = false;
            if (SaidFor > 0f) SaidFor -= dt;
            var input = Controls.LocalPicnic();
            if (input.HasMouse && (input.Mouse - mouse).sqrMagnitude > 0f) { OnStick = false; mouse = input.Mouse; Cursor = new Vector2((mouse.x + UI.W / UI.H * 0.5f) * UI.H, (0.5f - mouse.y) * UI.H); }
            if (input.Nudge.sqrMagnitude > 0.01f || input.Step != 0 || input.Cross != 0) OnStick = true;
            Cursor += new Vector2(input.Nudge.x, -input.Nudge.y) * (UI.H * 0.75f * dt);
            Cursor = new Vector2(Mathf.Clamp(Cursor.x, 8f, UI.W - 8f), Mathf.Clamp(Cursor.y, 8f, UI.H - 8f));
            bool pressed = input.Click && !down;
            down = input.Click;

            if (Held != null) Held = g.Sides[Side].Tower(Held.Id); // gone, or a new one after the joiner has read on
            Button = playing ? hud.At(g, view, this, Cursor) : -1;
            Ghost = default;
            if (!playing) { Held = null; Building = -1; return; }

            if (input.Cancel) { Building = -1; Held = null; }
            if (input.Build >= 0) Choose(input.Build);
            if (input.Step != 0) { Held = null; Building = Building < 0 ? input.Step > 0 ? 0 : Rules.Guns - 1 : Building + input.Step; if (Building >= Rules.Guns) Building = -1; }
            if (input.Cross != 0) Sending = Sending < 0 ? input.Cross > 0 ? 0 : Rules.Breeds - 1 : (Sending + input.Cross + Rules.Breeds) % Rules.Breeds;
            if (input.Bug >= 0) Send(g, input.Bug);
            if (input.Send) { if (Sending < 0) Sending = 0; Send(g, Sending); }

            var u = Under(g, view);
            var tower = Held ?? u.Tower;
            if (input.Stronger) Stronger(g, tower);
            if (input.Remove && tower != null && Give(Order.Remove(tower.Id))) Held = null;

            if (pressed && Button >= 0)
            {
                if (Button < PicnicHud.Sends) Choose(Button);
                else if (Button < PicnicHud.Better) Send(g, Button - PicnicHud.Sends);
                else if (Button == PicnicHud.Better) Stronger(g, Held);
                else if (Button == PicnicHud.Away && Held != null && Give(Order.Remove(Held.Id))) Held = null;
            }
            else if (pressed) Press(g, u);
            else if (down && Button < 0 && Building >= 0 && u.Side == Side && Rules.Inside(u.C, u.R) && Rules.Cell(u.C, u.R) != lastBuilt) Build(g, u, true);
            if (!down) lastBuilt = -1;

            if (Held != null) Ghost = new Ghost { On = true, Fits = true, Side = Side, At = Held.At, What = -1, Range = Rules.Of(Held.What).Range > 0f ? Rules.Range(Held.What, Held.Level) : 0f };
            else if (Building >= 0 && Button < 0 && u.Side == Side && Rules.Inside(u.C, u.R))
                Ghost = new Ghost { On = true, Fits = g.CanBuild(Side, (Tool)Building, u.C, u.R) == Answer.Done, Side = Side, At = new Vector2(u.C + 0.5f, u.R + 0.5f), What = Building, Range = Rules.Of((Tool)Building).Range };
        }

        void Press(Game g, in Spot u)
        {
            if (Building >= 0) { Build(g, u, false); return; }
            if (u.Food != null) { Give(Order.PutBack(u.Food.Id)); return; }
            if (u.Bug != null && !(u.Tower != null && (u.Bug.At - u.At).magnitude > 0.5f)) { Held = null; Give(Order.Slap(u.Bug.At)); return; }
            Held = u.Tower;
            if (Held == null && u.Side == Side && u.At.x > -0.3f && u.At.x < Rules.Cols + 2.6f && u.At.y > 0f && u.At.y < Rules.Rows) Give(Order.Slap(u.At));
        }
    }
}
