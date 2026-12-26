using System.Collections.Generic;
using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// A controller's cord: from the hands to its plug, which is held, thrown to the console, or in it. It hangs behind the plug while
    /// that flies, and sinks to the floor after it, where it lies in an idle curve, or onto the bar. In the room's own metres.
    /// </summary>
    public sealed class Cord
    {
        public const float Thick = 0.0042f;
        const int Plain = 44, PerLoop = 6;
        const float Near = 0.16f, Mid = -0.20f, Far = 0.10f;

        /// <summary>The middle of it, from the controller to the plug.</summary>
        public Vector3[] Line { get; private set; }
        public Vector3 Plug { get; private set; }
        /// <summary>Which way its metal end points.</summary>
        public Vector3 Way { get; private set; } = Vector3.forward;

        /// <summary>The legs of whoever sits on the floor with it: hip, knee, ankle and toes, the left ones first. It lies over them, not through them.</summary>
        public readonly Vector3[] Legs = new Vector3[8];
        /// <summary>Whether their legs lie on the floor at all.</summary>
        public bool OverLegs;

        static readonly float[] round = { 0.094f, 0.084f, 0.068f, 0.060f }; // how thick a leg is at each of those

        int loops = -1;
        bool shown, laid;
        float near = Near, mid = Mid, late = Far; // how far the slack swings to one side, then to the other, and back again
        float gone, slack, back; // how far the plug has got, how far all the rest has sunk, and whether it's being pulled in again
        readonly List<Vector3> knots = new List<Vector3>();

        /// <summary>For how many loops there has to be room. True if it's a new one.</summary>
        public bool Reel(int loops)
        {
            if (this.loops == loops) return false;
            this.loops = loops;
            Line = new Vector3[Plain + (loops > 0 ? (loops * PerLoop + 1) * 4 : 0) + 1];
            return true;
        }

        /// <summary>It's out of sight: next time it begins anew.</summary>
        public void Stow() => shown = laid = false;

        /// <summary>It belongs to somebody at the bar, and stays up there.</summary>
        bool high;
        float Ground(float x, float z) => high ? Floor.BarTop : Floor.Ground(x, z);

        /// <summary>What a cord at (x, z) comes to lie on: the floor, or a leg, which it slants up to and down from.</summary>
        float Under(float x, float z)
        {
            float top = Ground(x, z);
            if (!OverLegs) return top + Thick;
            for (int i = 0; i < Legs.Length; i++)
            {
                int joint = i & 3;
                Vector3 a = Legs[i];
                top = Mathf.Max(top, Over(a, round[joint], x, z));
                if (joint == 3) continue;
                Vector3 to = Legs[i + 1] - a;
                float u = Mathf.Clamp01(((x - a.x) * to.x + (z - a.z) * to.z) / Mathf.Max(to.x * to.x + to.z * to.z, 1e-4f));
                top = Mathf.Max(top, Over(a + to * u, Mathf.Lerp(round[joint], round[joint + 1], u), x, z));
            }
            return top + Thick;
        }

        /// <summary>A round thing, and down from it like the side of a tent.</summary>
        static float Over(Vector3 on, float thick, float x, float z)
        {
            const float steep = 1.7f; // how much it drops for every metre
            float off = new Vector2(x - on.x, z - on.z).magnitude, lean = Mathf.Sqrt(1f + steep * steep);
            return on.y + (off < thick * steep / lean ? Mathf.Sqrt(thick * thick - off * off) : thick * lean - off * steep);
        }

        /// <summary>The plug's way through the air. k: how much of it is behind it.</summary>
        static Vector3 Fly(Vector3 home, Vector3 port, Vector3 face, float k, out Vector3 way)
        {
            Vector3 over = port - home, flat = new Vector3(over.x, 0f, over.z);
            float far = flat.magnitude;
            Vector3 a = home + (flat / Mathf.Max(far, 0.01f) + Vector3.up * 0.55f) * (0.36f * far), b = port + face * Mathf.Min(0.36f, 0.34f * far) + Vector3.up * 0.02f;
            float i = 1f - k;
            way = (3f * i * i * (a - home) + 6f * i * k * (b - a) + 3f * k * k * (port - b)).normalized;
            return i * i * i * home + 3f * i * i * k * a + 3f * i * k * k * b + k * k * k * port;
        }

        /// <summary>
        /// One frame. from, way: where it comes out of the controller, and which way. home, aims: where the plug is while it isn't on its way,
        /// and which way that points. port, face: where it goes in, and which way that looks. plug, sunk: see Guest.Plug and Guest.Slack.
        /// side: which way the slack lies, 1 or -1. seat: where the rest of a very long one goes.
        /// </summary>
        public void Step(float dt, Vector3 from, Vector3 way, Vector3 home, Vector3 aims, Vector3 port, Vector3 face, float plug, float sunk, float side, int seat)
        {
            high = seat >= 0 && Floor.Seats[seat].Kind == Rest.Bar;
            back = Mathf.MoveTowards(back, shown && plug < gone ? 1f : 0f, dt / 0.12f);
            gone = shown ? Mathf.MoveTowards(gone, plug, dt / 0.3f) : plug;
            slack = shown ? Mathf.MoveTowards(slack, sunk, dt / 0.4f) : sunk;

            // Off with a flick, and a little slower where it goes in. Back it comes gently at both ends.
            float u = gone, k = Mathf.Lerp(u * (1.1f + u * (0.4f - 0.5f * u)), Q.Ease(u), back);
            Vector3 end = Fly(home, port, face, k, out Vector3 heads);
            Plug = end;
            heads = Vector3.Lerp(aims, heads, Mathf.Clamp01(u * 5f)).normalized;
            Way = shown ? Vector3.Lerp(Way, heads, 1f - Mathf.Exp(-dt * (high ? 15f : 24f))).normalized : heads; // up there it hasn't far to go, and turns more gently
            shown = true;

            if (!laid && plug > 0f) { laid = true; Choose(from, way, port, face, side, seat); }
            Lay(from, way, end, Way, k, slack, side, seat);
        }

        /// <summary>Where the slack will lie: as it always does, unless there's a foot in the way, or a can. Then round that.</summary>
        void Choose(Vector3 from, Vector3 way, Vector3 port, Vector3 face, float side, int seat)
        {
            near = Near; mid = Mid; late = Far;
            if (!OverLegs || loops > 0) return;
            float best = float.MaxValue, a = near, b = mid, c = late;
            for (int n = 0; n < 7 * 7 * 3; n++)
            {
                near = (n % 7 - 3) * 0.1f; mid = (n / 7 % 7 - 3) * 0.1f; late = (n / 49 - 1) * 0.1f;
                float cost = Lay(from, way, port, -face, 1f, 1f, side, seat) + 0.12f * (Mathf.Abs(near - Near) + Mathf.Abs(mid - Mid) + Mathf.Abs(late - Far));
                if (cost >= best) continue;
                foreach (var q in Line)
                    if (q.y < 0.1f) foreach (var thing in Floor.Litter) if (thing.Off(new Vector2(q.x, q.z)) < 0.02f) cost += 0.1f;
                if (cost < best) { best = cost; a = near; b = mid; c = late; }
            }
            near = a; mid = b; late = c;
        }

        /// <summary>The whole line, from the controller to a plug at end that points along aims. Returns how much of it has to be lifted over legs, in metres, all added up.</summary>
        float Lay(Vector3 from, Vector3 way, Vector3 end, Vector3 aims, float k, float sunk, float side, int seat)
        {
            Vector3 level = new Vector3(way.x, 0f, way.z).normalized, across = new Vector3(level.z, 0f, -level.x) * side;
            float roomy = Mathf.Clamp01(new Vector2(end.x - from.x, end.z - from.z).magnitude / 0.8f); // right in front of the console there's no room for much of a curve
            Vector3 b = from + way * (0.10f * k + 0.02f) + Vector3.down * 0.02f, last = end - aims * Mathf.Lerp(0.035f, Mathf.Lerp(0.05f, 0.12f, roomy), k);
            float far = (last - b).magnitude, sag = Mathf.Lerp(0.09f, 0.10f + 0.07f * far, k);

            knots.Clear();
            knots.Add(from - way * 0.1f); knots.Add(from); knots.Add(b);
            Vector3 Hangs(float at) => Vector3.Lerp(b, last, at) + Vector3.down * (4f * at * (1f - at) * sag);
            Vector3 Sinks(Vector3 hangs, Vector3 lies, float t) // it falls faster and faster, and the floor stops it
            {
                float e = Q.Ease(t);
                return new Vector3(Mathf.Lerp(hangs.x, lies.x, e), Mathf.Lerp(hangs.y, lies.y, t * t), Mathf.Lerp(hangs.z, lies.z, e));
            }
            Vector3 Lies(float at, float out_) { Vector3 p = Vector3.Lerp(from, end, at) + across * (out_ * roomy); p.y = Ground(p.x, p.z) + Thick; return p; }

            if (loops > 0 && seat >= 0 && seat < Floor.Slack.Length)
            {
                // Round and round on the floor, never quite the same way. One loop after the other slips out of their hands.
                Vector2 pile = Floor.Slack[seat];
                float small = high ? 0.42f : 1f; // there's a lot less room on the bar
                int most = loops * PerLoop;
                for (int i = 0; i <= most; i++)
                {
                    float loop = i / (float)PerLoop, turn = side * i * 2f * Mathf.PI / PerLoop + seat, wobble = Mathf.PerlinNoise(loop * 1.7f + seat, 3.1f), wide = (0.13f + 0.09f * wobble) * small;
                    Vector3 round = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn) * 0.85f), drift = new Vector3(Mathf.PerlinNoise(loop * 0.9f, 7.7f + seat) - 0.5f, 0f, Mathf.PerlinNoise(8.3f + seat, loop * 0.9f) - 0.5f) * (0.16f * small);
                    Vector3 lies = new Vector3(pile.x, Ground(pile.x, pile.y) + Thick + 0.0045f * loop * (0.7f + 0.6f * wobble), pile.y) + drift + round * wide;
                    knots.Add(Sinks(b + Vector3.down * (0.05f + 0.0015f * loop) + round * 0.045f, lies, Mathf.Clamp01(sunk * 1.6f - 0.6f * i / most)));
                }
            }
            else { knots.Add(Sinks(Hangs(0.25f), Lies(0.25f, near), sunk)); knots.Add(Sinks(Hangs(0.5f), Lies(0.42f, mid), sunk)); }
            knots.Add(Sinks(Hangs(0.75f), Lies(0.75f, late), sunk)); knots.Add(last); knots.Add(end); knots.Add(end + (end - last));

            float lifted = 0f;
            int spans = knots.Count - 3, rings = Line.Length - 1;
            for (int i = 0; i <= rings; i++)
            {
                float at = i / (float)rings * spans;
                int n = Mathf.Min((int)at, spans - 1);
                float t = at - n;
                Vector3 p0 = knots[n], p1 = knots[n + 1], p2 = knots[n + 2], p3 = knots[n + 3];
                Vector3 p = 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (3f * p1 - p0 - 3f * p2 + p3) * t * t * t);
                float under = Under(p.x, p.z);
                if (p.y < under) { lifted += under - Mathf.Max(p.y, Ground(p.x, p.z) + Thick); p.y = under; }
                Line[i] = p;
            }
            return lifted;
        }
    }
}
