using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gap.Sim
{
    /// <summary>
    /// Bridges: taping things into one long one, and laying it over a gap. Whoever holds something long enough near an edge and
    /// looks at the next rock is shown where it would lie, and that is where it goes when they let go.
    /// </summary>
    public sealed partial class GapSim
    {
        // ---------------------------------------------------------------- what is taped together

        /// <summary>Something and everything that is taped to it. The first is the thing itself.</summary>
        public List<Body> Gang(Body b, List<Body> into = null)
        {
            into = into ?? new List<Body>();
            into.Clear();
            into.Add(b);
            for (int i = 0; i < into.Count; i++)
                foreach (var j in World.Joints)
                {
                    if (!(j is Weld)) continue;
                    var o = j.A == into[i] ? j.B : j.B == into[i] ? j.A : null;
                    if (o != null && !o.Still && !into.Contains(o)) into.Add(o);
                }
            return into;
        }
        /// <summary>Taped to the rock.</summary>
        bool Fast(Body b)
        {
            foreach (var j in World.Joints) if (j is Weld && (j.A == b && j.B.Still || j.B == b && j.A.Still)) return true;
            return false;
        }

        /// <summary>Takes off the tape that keeps something on the rock.</summary>
        bool Peel(Body b)
        {
            bool any = false;
            for (int i = World.Joints.Count - 1; i >= 0; i--)
                if (World.Joints[i] is Weld w && (w.A == b && w.B.Still || w.B == b && w.A.Still)) { World.Joints.RemoveAt(i); any = true; }
            if (any) b.Wake();
            return any;
        }

        /// <summary>From where to where a gang reaches along `way`, counted from the middle of `from`. last: the one at the far end.</summary>
        static void Reach(List<Body> gang, Body from, Vector3 way, out float near, out float far, out Body first, out Body last)
        {
            near = float.MaxValue; far = float.MinValue;
            first = last = from;
            foreach (var b in gang)
            {
                Vector3 half = Junk.Of(b.Tag).Half, w = Geo.Back(b.Face) * way;
                float mid = Vector3.Dot(b.At - from.At, way), r = Mathf.Abs(w.x) * half.x + Mathf.Abs(w.y) * half.y + Mathf.Abs(w.z) * half.z;
                if (mid - r < near) { near = mid - r; first = b; }
                if (mid + r > far) { far = mid + r; last = b; }
            }
        }

        /// <summary>The two ends of something with all that is taped to it, and how long that is.</summary>
        public float Ends(Body b, out Vector3 a, out Vector3 z)
        {
            var way = b.Face * Vector3.forward;
            float half = Junk.Of(b.Tag).Half.z, near = -half, far = half;
            if (World.Taped(b)) Reach(Gang(b, scratch), b, way, out near, out far, out _, out _);
            a = b.At + way * near;
            z = b.At + way * far;
            return far - near;
        }
        readonly List<Body> scratch = new List<Body>();

        /// <summary>Counts again what somebody has in their hands.</summary>
        void Count(Hauler h)
        {
            if (h.Held == null) { h.Crew.Clear(); h.Heft = h.Long = 0f; return; }
            Gang(h.Held, h.Crew);
            h.Heft = 0f;
            h.Thick = 0f;
            foreach (var b in h.Crew) { h.Heft += b.Mass; if (b != h.Held) h.Thick = Mathf.Max(h.Thick, Junk.Of(b.Tag).Half.y * 2f); }
            Reach(h.Crew, h.Held, h.Held.Face * new Vector3(0f, 0f, h.End), out float near, out float far, out _, out _);
            h.Long = far - near;
        }

        // ---------------------------------------------------------------- tape

        /// <summary>What somebody with full hands would tape to the far end: what they look at, or else what lies nearest to it.</summary>
        public Body TapeTo(int who)
        {
            var h = Haulers[who];
            if (h.Held == null || !h.Free || h.Crew.Count >= Rules.MostTaped) return null;
            var way = h.Held.Face * new Vector3(0f, 0f, h.End);
            Reach(h.Crew, h.Held, way, out _, out float far, out _, out _);
            Vector3 tip = h.Held.At + way * far, eye = h.Eye, look = h.Look;
            Body best = null;
            float least = float.MaxValue;
            foreach (var t in Things)
            {
                if (t == null || t.Chute) continue;
                var b = t.Body;
                if (h.Crew.Contains(b) || h.Under == b || !Loose(b)) continue;
                // How far it is from the far end and from the eyes, and how far they look past it.
                float half = Junk.Of(t.Kind).Half.z;
                Vector3 along = b.Face * Vector3.forward, on = b.At + along * Mathf.Clamp(Vector3.Dot(eye + look * 2.4f - b.At, along), -half, half), to = on - eye;
                float off = to.magnitude, end = (b.At + along * Mathf.Clamp(Vector3.Dot(tip - b.At, along), -half, half) - tip).magnitude;
                if (off > Rules.Reach + 0.7f && end > Rules.TapeReach) continue;
                float aside = 1f - Vector3.Dot(to, look) / Mathf.Max(0.01f, off);
                if (aside > 0.3f) continue; // about 45 degrees
                float cost = aside * 12f + Mathf.Min(off, end) * 0.5f;
                if (cost < least) { least = cost; best = b; }
            }
            return best == null || h.Crew.Count + Gang(best, scratch).Count > Rules.MostTaped ? null : best;
        }
        /// <summary>Nobody holds it, stands on it or has just let go of it, it isn't taped to the rock and it isn't a bridge.</summary>
        bool Loose(Body b)
        {
            foreach (var h in Haulers) if (h.Crew.Contains(b) || h.Under == b) return false;
            foreach (var g in Gang(b, scratch)) if (World.Pegged(g)) return false;
            return !Laying(b) && !Fast(b);
        }

        /// <summary>Tapes `b`, and what is taped to that already, to the far end of what somebody holds, in one straight line.</summary>
        void Lengthen(Hauler h, Body b)
        {
            if (h.Hold != Hold.Ahead) { h.Hold = Hold.Ahead; Take(h); Carry(h, 0f); }
            var ahead = h.Held.Face * new Vector3(0f, 0f, h.End);
            Reach(h.Crew, h.Held, ahead, out _, out _, out _, out var last);
            // How the line runs and which way is up, as the last thing on it sees that.
            var line = Geo.Back(last.Face) * h.Held.Face * Geo.Back(h.Hands.Facing) * h.Frame;
            Junk one = Junk.Of(last.Tag), two = Junk.Of(b.Tag);
            // The end of the new one that is nearer comes first; with things on it already, the end that is free.
            var gang = Gang(b, scratch);
            int end = Vector3.Dot(b.Face * Vector3.forward, ahead) >= 0f ? 1 : -1;
            if (gang.Count > 1)
            {
                Reach(gang, b, b.Face * Vector3.forward, out _, out _, out var first, out var other);
                b = end > 0 ? first : other;
                two = Junk.Of(b.Tag);
                var rest = Vector3.zero;
                foreach (var g in gang) rest += g.At - b.At;
                end = Vector3.Dot(b.Face * Vector3.forward, rest) >= 0f ? 1 : -1;
            }
            var turned = Lies(two, end);
            // One step down from the thicker one, so that the whole of it doesn't lie too steep.
            float down = Mathf.Clamp((one.Half.y - two.Half.y) * 2f, -0.3f, 0.3f);
            Vector3 seam = new Vector3(0f, one.Deck - down, one.Half.z), its = Geo.Back(turned) * new Vector3(0f, two.Deck, -two.Half.z);
            b.Wake();
            World.Joints.Insert(0, new Weld(last, b, line * seam, its, line * turned, line * Vector3.up));
            var t = Of(b);
            t.From = Array.IndexOf(Haulers, h);
            t.Since = 0f;
            Count(h);
        }
        /// <summary>How a thing lies in a bridge that runs along z: with its good side up, and `end` of it first or last.</summary>
        static Quaternion Lies(Junk j, int end)
        {
            var q = j.Roll == 0f ? Quaternion.identity : Geo.Turn(Vector3.forward, j.Roll);
            return end < 0 ? Geo.Turn(Vector3.up, 180f) * q : q;
        }

        // ---------------------------------------------------------------- where it would lie

        static readonly float[] beside = { 0f, 0.35f, -0.35f, 0.7f, -0.7f };

        /// <summary>What comes of it if they let go now.</summary>
        Plan Look(Hauler h)
        {
            var plan = new Plan();
            if (h.Held == null || h.Hold != Hold.Ahead || h.Winding || !h.Grounded || h.Long < 0.8f) return plan;
            int from = Canyon.On(h.At);
            var look = Geo.Ahead(h.Yaw);
            if (from < -1 || Mathf.Abs(look.z) < 0.5f) return plan;
            int way = look.z > 0f ? 1 : -1, to = from + way;
            if (to < -1 || to > Canyon.Pillars) return plan;
            float a = Canyon.Edge(from, way), b = Canyon.Edge(to, -way);
            if (Mathf.Abs(a - h.At.z) > Rules.FromEdge) return plan;

            // From in front of their feet to where they look, but never past the side of a rock.
            float slope = look.x / look.z, xa = h.At.x + slope * (a - h.At.z), xb = xa + slope * (b - a);
            int side = xb < 0f ? -1 : 1;
            if (Canyon.Rock(from)) side = h.At.x < 0f ? -1 : 1;
            float na = Canyon.Beside(from, side, way, xa), nb = Canyon.Beside(to, side, -way, xb);
            if (Mathf.Abs(nb - xb) > Rules.AimOff || Mathf.Abs(na - xa) > Rules.AimOff) return plan;
            if (!Canyon.Rock(from)) na = Mathf.Clamp(na, nb - 1.2f, nb + 1.2f);

            float best = float.MaxValue;
            foreach (float s in beside)
            {
                float x = Canyon.Beside(from, side, way, na + s), z = Canyon.Beside(to, side, -way, nb + s);
                float blocked = Fit(h, new Vector3(x, Canyon.Top(from), a), new Vector3(z, Canyon.Top(to), b), out var p);
                if (p.How != Laid.Safe) { if (s == 0f) return p; continue; }
                if (blocked < best - 0.05f) { best = blocked; plan = p; }
                if (blocked <= 0.02f) break;
            }
            return plan;
        }

        /// <summary>Lays it from edge to edge. Returns by how much something else is in the way: it goes on top of that.</summary>
        float Fit(Hauler h, Vector3 a, Vector3 b, out Plan plan)
        {
            plan = new Plan { How = Laid.Short, Near = a, Far = b };
            var flat = Geo.Flat(b - a);
            float gap = flat.magnitude, spare = h.Long - gap;
            var way = flat / gap;
            if (spare < Rules.Lap * 2f) return 0f;
            plan.How = Laid.Safe;
            float beyond = Mathf.Min(spare * 0.5f, Rules.LapMost), before = spare - beyond;

            // As the bridge sees itself: z along it from its near end, y up.
            var line = Geo.Back(h.Hands.Facing) * h.Frame; // seen from the thing in their hands
            Vector3 ahead = h.Held.Face * new Vector3(0f, 0f, h.End);
            Reach(h.Crew, h.Held, ahead, out float near, out _, out _, out _);
            var see = Geo.Back(line);
            float under = 0f, over = 0f;
            bool one = false, two = false;
            foreach (var body in h.Crew)
            {
                var rest = Geo.Back(h.Held.Face) * body.Face;
                var mid = Geo.Back(h.Held.Face) * (body.At - h.Held.At);
                foreach (var shape in body.Shapes)
                {
                    float low = float.MaxValue, start = float.MaxValue, stop = float.MinValue;
                    foreach (var p in shape.Hull.Points)
                    {
                        var q = see * (mid + rest * p);
                        low = Mathf.Min(low, q.y); start = Mathf.Min(start, q.z - near); stop = Mathf.Max(stop, q.z - near);
                    }
                    if (start < before) { under = one ? Mathf.Min(under, low) : low; one = true; }
                    if (stop > before + gap) { over = two ? Mathf.Min(over, low) : low; two = true; }
                }
            }
            // The lowest line that clears both sides: each side bears it either at its edge or at its end.
            float ya = a.y - under + 0.008f, yb = b.y - over + 0.008f, rise = 0f, foot = 0f, least = float.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                float sa = (i & 1) == 0 ? before : 0f, sb = (i & 2) == 0 ? before + gap : h.Long, k = (yb - ya) / (sb - sa), y0 = ya - k * sa;
                if (y0 < ya - 1e-3f || y0 + k * before < ya - 1e-3f || y0 + k * (before + gap) < yb - 1e-3f || y0 + k * h.Long < yb - 1e-3f) continue;
                float middle = y0 + k * h.Long * 0.5f;
                if (middle < least) { least = middle; rise = k; foot = y0; }
            }
            if (least == float.MaxValue) foot = Mathf.Max(ya, yb);

            // Whatever else lies there.
            var start0 = a - way * before;
            float blocked = 0f;
            for (float s = 0.1f; s < h.Long; s += 0.3f)
                for (int k = -1; k <= 1; k += 2)
                {
                    var spot = start0 + way * s + Vector3.Cross(Vector3.up, way) * (k * 0.12f);
                    float y = foot + rise * s + (s < before + gap * 0.5f ? under : over);
                    spot.y = y + 1.2f;
                    var met = World.Cast(spot, Vector3.down, 1.2f, o => o.Still || o.Player != 0 || h.Crew.Contains(o), out float far, out _);
                    if (met != null) blocked = Mathf.Max(blocked, 1.2f - far);
                }
            foot += blocked;

            var face = Geo.Facing(Geo.YawOf(way), Mathf.Atan(rise) * Mathf.Rad2Deg);
            start0.y = foot;
            plan.Near = new Vector3(start0.x, a.y + blocked, start0.z);
            var end0 = a + way * (gap + beyond);
            plan.Far = new Vector3(end0.x, b.y + blocked, end0.z);
            plan.Face = face * see;
            plan.At = start0 + face * new Vector3(0f, 0f, -near);
            return blocked;
        }

        // ---------------------------------------------------------------- and there it goes

        sealed class Slide
        {
            public Body[] All;
            public Vector3[] From, To;
            public Quaternion[] Turn, Face;
            public float Done, Time;
            public Plan Plan;
        }
        readonly List<Slide> slides = new List<Slide>();
        bool Laying(Body b) { foreach (var s in slides) if (Array.IndexOf(s.All, b) >= 0) return true; return false; }

        void Lay(int who)
        {
            var h = Haulers[who];
            var plan = h.Plan;
            var held = h.Held;
            var all = h.Crew.ToArray();
            var foe = Foe(who);
            if (foe.Held != null && h.Crew.Contains(foe.Held)) LetGo(1 - who);
            var s = new Slide { Plan = plan, All = all, From = new Vector3[all.Length], To = new Vector3[all.Length], Turn = new Quaternion[all.Length], Face = new Quaternion[all.Length] };
            for (int i = 0; i < all.Length; i++)
            {
                var b = all[i];
                var back = Geo.Back(held.Face);
                s.From[i] = b.At;
                s.Turn[i] = b.Face;
                s.To[i] = plan.At + plan.Face * (back * (b.At - held.At));
                s.Face[i] = Geo.Even(plan.Face * back * b.Face);
            }
            s.Time = Rules.LayTime + Rules.LayMore * (plan.At - held.At).magnitude;
            LetGo(who);
            slides.Add(s);
        }

        void Slides(float dt)
        {
            for (int n = slides.Count - 1; n >= 0; n--)
            {
                var s = slides[n];
                s.Done += dt / s.Time;
                float k = Mathf.Clamp01(s.Done);
                k = k * k * (3f - 2f * k);
                bool there = s.Done >= 1f;
                for (int i = 0; i < s.All.Length; i++)
                {
                    var b = s.All[i];
                    if (!b.Here) continue;
                    b.Going = b.Spin = Vector3.zero;
                    b.At = Vector3.Lerp(s.From[i], s.To[i], k) + Vector3.up * (0.25f * Mathf.Sin(k * Mathf.PI));
                    b.Face = there ? s.Face[i] : Geo.Mix(s.Turn[i], s.Face[i], k);
                    b.Place();
                    if (there) { b.Wake(); b.SpinDrag = 6f; } // a log that is laid doesn't roll away
                    else b.Asleep = true; // nothing moves it but this
                }
                if (!there) continue;
                slides.RemoveAt(n);
                var first = s.All[0];
                if (first.Here)
                {
                    // Both ends stay where they are.
                    Gang(first, scratch);
                    var along = s.Plan.Far - s.Plan.Near;
                    Reach(scratch, first, Geo.Flat(along).normalized, out _, out _, out var a, out var b);
                    World.Joints.Add(new Peg(a, s.Plan.Near));
                    World.Joints.Add(new Peg(b, s.Plan.Far));
                }
                Tell(Happening.Landed, Mathf.Max(0, Of(first)?.From ?? 0), first.Tag, s.To[0], Vector3.down * 1.6f);
            }
        }
    }
}
