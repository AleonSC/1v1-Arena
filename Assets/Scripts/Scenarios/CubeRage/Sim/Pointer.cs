using System;
using Den.Sim;
using UnityEngine;

namespace Cubes.Sim
{
    /// <summary>What somebody does with the mouse, the keys or a gamepad this frame.</summary>
    public struct Touch
    {
        /// <summary>Where the mouse is, from the middle of their own picture and in its heights, if they have one.</summary>
        public bool HasMouse;
        public Vector2 Mouse;
        /// <summary>Moves the cursor without a mouse. Length ≤ 1.</summary>
        public Vector2 Nudge;
        public bool Press, Release, Hold;
        /// <summary>1 or -1: spin the piece, and turn the cube to the right or up.</summary>
        public int Spin, TurnX, TurnY;
        public bool Act;
    }

    /// <summary>What their picture shows, in their own frame: see Body.</summary>
    public struct Sight
    {
        public Body.Gaze Gaze;
        /// <summary>Width over height.</summary>
        public float Aspect;
        public Vector3 Cube;
        public Quaternion Turn;

        /// <summary>Where a spot is in the picture, from its middle and in its heights, and how large a metre is there.</summary>
        public Vector2 Seen(Vector3 at, out float size)
        {
            Vector3 v = Q.Axis(-Gaze.Down, 1f, 0f, 0f) * (at - Gaze.At);
            size = v.z > 0.05f ? 0.5f / (v.z * Mathf.Tan(Gaze.Wide * 0.5f * Mathf.Deg2Rad)) : 0f;
            return new Vector2(v.x, v.y) * size;
        }

        /// <summary>Where the cursor is on a level this high over the table, no further than their arms are long.</summary>
        public Vector3 Level(Vector2 cursor, float up)
        {
            float wide = 2f * Mathf.Tan(Gaze.Wide * 0.5f * Mathf.Deg2Rad);
            Vector3 way = Q.Axis(Gaze.Down, 1f, 0f, 0f) * new Vector3(cursor.x * wide, cursor.y * wide, 1f);
            float far = way.y < -0.05f ? Mathf.Min(2f, (Rules.High + up - Gaze.At.y) / way.y) : 2f;
            var at = Gaze.At + way * far;
            return new Vector3(Mathf.Clamp(at.x, -0.46f, 0.46f), Rules.High + up, Mathf.Clamp(at.z, 0.14f, 0.62f));
        }

        /// <summary>One side of a slot: the middle of where its sticker is, and which way that looks.</summary>
        public Vector3 Sticker(int slot, int face, out Vector3 way)
        {
            Vector3 w = Puzzle.Way(face);
            way = Turn * w;
            return Cube + Turn * ((Puzzle.Cells[slot] + w * 0.5f) * Rules.Unit);
        }

        /// <summary>Where a hand waits outside a slot.</summary>
        public Vector3 Before(int slot, float far) => Cube + Turn * (Puzzle.Cells[slot] * Rules.Unit + Puzzle.Cells[slot].normalized * far);
    }

    /// <summary>
    /// The cursor of somebody who plays here, whatever it is on, and the orders that come of it. Click a piece and click where it goes,
    /// or drag it there.
    /// </summary>
    public sealed class Pointer
    {
        public readonly int Who;
        /// <summary>From the middle of their own picture, in its heights. And whether it's the mouse that moves it.</summary>
        public Vector2 Cursor = new Vector2(0.16f, -0.12f);
        public bool Mouse { get; private set; }
        /// <summary>What it is on: a piece on the table, a slot of the cube. Or -1.</summary>
        public int OnPiece = -1, OnSlot = -1;
        /// <summary>What they just did that isn't an order, for the sounds.</summary>
        public bool Turned, Spun, Refused;

        const float Drag = 0.085f; // that far across the picture turns the cube once
        bool pressing, took, turning;
        Vector2 pressedAt, lastMouse, near;
        float pressedFor, pushed;

        public Pointer(int who) => Who = who;

        public void Update(Table table, in Sight sight, in Touch touch, Func<Order, bool> give, float dt)
        {
            Turned = Spun = Refused = false;
            var side = table.Sides[Who];
            var hand = side.Hand;
            Point(table, sight, side);
            Move(sight, touch, dt);
            Point(table, sight, side);
            if (table.Phase != Phase.Build || table.Clock < Rules.Free) { pressing = turning = false; return; }

            // The cube, and the piece.
            int x = touch.TurnX, y = touch.TurnY;
            if (turning && touch.Hold)
            {
                var way = Cursor - pressedAt;
                if (Mathf.Abs(way.x) > Drag && Mathf.Abs(way.x) > Mathf.Abs(way.y)) { x = way.x > 0f ? 1 : -1; pressedAt = Cursor; }
                else if (Mathf.Abs(way.y) > Drag) { y = way.y > 0f ? 1 : -1; pressedAt = Cursor; }
            }
            if (x != 0) { hand.View = Puzzle.Pushed(hand.View, x > 0 ? Puzzle.Push.Right : Puzzle.Push.Left); Turned = true; }
            else if (y != 0) { hand.View = Puzzle.Pushed(hand.View, y > 0 ? Puzzle.Push.Up : Puzzle.Push.Down); Turned = true; }
            if (touch.Spin != 0 && side.Held >= 0)
            {
                int kinds = Puzzle.Kinds(side.Held);
                hand.Twist = (hand.Twist + touch.Spin + kinds) % kinds;
                Spun = true;
            }
            Reach(sight, side, ref hand);
            table.Steer(Who, hand);

            if (touch.Act && !give(new Order { Verb = Verb.Act })) Refused = true;
            if (!table.Able(Who)) { pressing = turning = false; return; }

            pressedFor += dt;
            if (touch.Press)
            {
                pressing = true; took = turning = false; pressedAt = Cursor; pressedFor = 0f;
                if (side.Held >= 0) Place(sight, side, give, false);
                else if (OnPiece >= 0) took = give(new Order { Verb = Verb.Take, What = OnPiece });
                else if (OnSlot >= 0) took = give(new Order { Verb = Verb.Pull, What = OnSlot });
                else turning = true;
            }
            else if (pressing && (touch.Release || !touch.Hold))
            {
                pressing = turning = false;
                // Let go somewhere else: they dragged it there.
                if (took && side.Held >= 0 && (Cursor - pressedAt).magnitude > 0.045f && pressedFor > 0.16f) Place(sight, side, give, true);
            }
        }

        // ---------------------------------------------------------------- the cursor

        void Move(in Sight sight, in Touch touch, float dt)
        {
            float wide = Mathf.Max(0.3f, sight.Aspect) * 0.5f - 0.01f;
            bool on = OnPiece >= 0 || OnSlot >= 0;
            if (touch.HasMouse && (touch.Mouse - lastMouse).sqrMagnitude > 1e-7f) { Cursor = lastMouse = touch.Mouse; Mouse = true; }
            if (touch.Nudge.sqrMagnitude > 0.0004f)
            {
                Mouse = false;
                pushed = Mathf.Min(1f, pushed + dt * 3.5f); // a short press is a small step
                Cursor += touch.Nudge * (dt * Mathf.Lerp(0.45f, 1.15f, pushed) * (on ? 0.6f : 1f));
            }
            else
            {
                pushed = 0f;
                // Without a mouse it settles on what it is next to.
                if (!Mouse && on) Cursor = Vector2.Lerp(Cursor, near, 1f - Mathf.Exp(-9f * dt));
            }
            Cursor = new Vector2(Mathf.Clamp(Cursor.x, -wide, wide), Mathf.Clamp(Cursor.y, -0.49f, 0.49f));
        }

        /// <summary>What the cursor is on. With a piece in the hand, that's first of all the slots it could go into.</summary>
        void Point(Table table, in Sight sight, Side side)
        {
            OnPiece = OnSlot = -1;
            if (!table.Able(Who)) return;
            bool full = side.Held >= 0;
            float best = 1f;
            for (int slot = 0; slot < Puzzle.Pieces; slot++)
            {
                int there = side.In(slot);
                if (full ? !Puzzle.Alike(side.Held, slot) || there >= 0 && side.IsRight(there) : there < 0 || side.IsRight(there)) continue;
                foreach (int face in Puzzle.On[slot])
                {
                    Vector3 at = sight.Sticker(slot, face, out Vector3 way);
                    if (Vector3.Dot(way, (sight.Gaze.At - at).normalized) < 0.12f) continue; // looks away from them
                    var spot = sight.Seen(at, out float size);
                    float far = (spot - Cursor).magnitude / Mathf.Max(0.001f, size * Rules.Unit * (full ? 0.95f : 0.62f));
                    if (far < best) { best = far; near = spot; OnSlot = slot; }
                }
            }
            if (OnSlot >= 0) return;
            for (int n = 0; n < Puzzle.Pieces; n++)
            {
                if (side.Pieces[n].Where != Where.Loose || !side.Pieces[n].Landed(table.Clock)) continue;
                var spot = sight.Seen(Lies(table, side, n), out float size);
                float far = (spot - Cursor).magnitude / Mathf.Max(0.001f, size * Rules.Unit * (Mouse ? 0.85f : 1.1f));
                if (far < best) { best = far; near = spot; OnPiece = n; }
            }
        }

        /// <summary>Where a piece on the table is, in its player's frame.</summary>
        public static Vector3 Lies(Table table, Side side, int n) => Table.Path(side.Pieces[n], table.Clock, out _) + new Vector3(0f, Rules.High, 0f);

        // ---------------------------------------------------------------- the hand

        void Reach(in Sight sight, Side side, ref Hand hand)
        {
            Vector3 at = OnSlot >= 0 ? sight.Before(OnSlot, side.Held >= 0 ? 0.052f : 0.03f) : sight.Level(Cursor, side.Held >= 0 ? 0.075f : 0.06f);
            // Around the cube, not through it.
            if (OnSlot < 0 && (at - sight.Cube).magnitude < 0.15f) at = sight.Cube + new Vector3(at.x >= sight.Cube.x ? 0.13f : -0.13f, 0.02f, -0.08f);
            hand.At = new Vector2(at.x, at.z);
            hand.High = at.y - Rules.High;
        }

        void Place(in Sight sight, Side side, Func<Order, bool> give, bool dragged)
        {
            int twist = side.Hand.Twist;
            if (OnSlot >= 0) { give(new Order { Verb = Verb.Fit, What = OnSlot, Twist = twist }); return; }
            var spot = sight.Seen(sight.Cube, out float size);
            if ((spot - Cursor).magnitude < size * Rules.Unit * 2.1f) { Refused = !dragged; return; } // that would only drop it
            int next = dragged ? -1 : OnPiece;
            var at = sight.Level(Cursor, 0.02f);
            if (!give(new Order { Verb = Verb.Put, Twist = twist, At = new Vector2(at.x, at.z) })) return;
            if (next >= 0) give(new Order { Verb = Verb.Take, What = next }); // this one for that one
        }
    }
}
