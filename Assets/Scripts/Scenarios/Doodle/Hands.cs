using System.Collections.Generic;
using Doodle.Sim;
using UnityEngine;

namespace Doodle
{
    /// <summary>
    /// What one player's hands want: to run and rub, or to draw. The pencil goes where the mouse points, or where keys and stick push it.
    /// Two at one machine share the mouse: it belongs to whoever has the pencil.
    /// </summary>
    public sealed class Hands
    {
        const float Push = 620f; // how fast keys move the pencil

        Vector2 move, at, mouse;
        bool act, pointed;
        static readonly List<PointerEvent> unused = new List<PointerEvent>();

        /// <summary>They belong to somebody at this machine.</summary>
        public bool Own;
        /// <summary>They draw with the mouse.</summary>
        public bool Points => pointed;

        public void Reset() { move = Vector2.zero; act = pointed = false; }

        /// <summary>Once every picture. toSheet: from the middle of the screen in screen heights to a place on the sheet.</summary>
        public void Read(Game g, int me, System.Func<Vector2, Vector2> toSheet, float dt)
        {
            var f = Controls.Fps(me);
            bool draws = g.Drawer == me, key = Controls.ActionHeld(me) || f.JumpHeld || f.Jump;
            move = Vector2.ClampMagnitude(f.Move, 1f);
            if (!draws) at = new Vector2(700f, 200f); // where the pencil lies when it's their turn to draw
            var p = Vector2.zero;
            bool have = (draws || Controls.SoloMachine) && Controls.LocalPointer(out p, unused);
            bool click = have && Controls.LocalPointerHeld();
            act = key || click;
            if (!draws) { pointed = false; if (have) mouse = p; return; }
            if (have && ((p - mouse).magnitude > 0.002f || click)) { pointed = true; mouse = p; }
            if (move.sqrMagnitude > 0.02f)
            {
                pointed = false;
                at += new Vector2(move.x, -move.y) * (Push * dt);
            }
            else if (pointed && have) at = toSheet(mouse);
            at = new Vector2(Mathf.Clamp(at.x, 0f, Sheet.W), Mathf.Clamp(at.y, 0f, Sheet.H));
        }

        // What the joiner sends: which round it is for, where they push, where the pencil should be, and whether they hold the button.
        public const int Size = 6;

        public void Write(float[] d, int round) { d[0] = round; d[1] = move.x; d[2] = move.y; d[3] = at.x; d[4] = at.y; d[5] = act ? 1f : 0f; }

        /// <summary>The host's side of that.</summary>
        public void Hear(float[] d)
        {
            for (int i = 1; i < Size; i++) if (float.IsNaN(d[i]) || float.IsInfinity(d[i])) return;
            move = Vector2.ClampMagnitude(new Vector2(d[1], d[2]), 1f);
            at = new Vector2(Mathf.Clamp(d[3], 0f, Sheet.W), Mathf.Clamp(d[4], 0f, Sheet.H));
            act = d[5] != 0f;
        }

        public Stick Now => new Stick { Move = move, At = at, Act = act };
    }
}
