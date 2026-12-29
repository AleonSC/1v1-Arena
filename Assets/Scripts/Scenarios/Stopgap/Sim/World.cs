using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gap.Sim
{
    /// <summary>Two hulls that touch, or nearly. Out: from A into B.</summary>
    public sealed class Contact
    {
        public Body A, B;
        public int ShapeA, ShapeB;
        public int Count;
        public Vector3 Normal;
        /// <summary>How hard they were pressed together over the last step, in kilos times metres a second, and how fast they came together before it.</summary>
        public float Pressed, Speed;
        /// <summary>The first step they touched.</summary>
        public bool Fresh;

        internal long Key;
        internal int Last;
        internal bool Stale, Live;
        internal Vector3 U, V;
        internal float Rough, Bounce;
        internal Spring Spring;
        internal readonly Spot[] Spots = { new Spot(), new Spot(), new Spot(), new Spot() };

        internal sealed class Spot
        {
            public Vector3 Ra, Rb, OwnA, OwnB, At;
            public float Gap, Push, SlideU, SlideV, Top, HeftN, HeftU, HeftV, Came;
        }

        public Vector3 At
        {
            get
            {
                var sum = Vector3.zero;
                for (int i = 0; i < Count; i++) sum += Spots[i].At;
                return sum / Mathf.Max(1, Count);
            }
        }
        public Body Other(Body b) => b == A ? B : A;
        /// <summary>How much of Speed was one's own doing.</summary>
        public float Came(Body b) => b == A ? cameA : cameB;
        internal float cameA, cameB;
    }

    /// <summary>Something that holds two bodies together, or one up.</summary>
    public abstract class Joint
    {
        /// <summary>B may be empty: then it is only about A.</summary>
        public Body A, B;
        internal abstract void Ready(float h);
        internal abstract void Warm();
        internal abstract void Solve(bool lean, float h);
        /// <summary>After the step. False: it is broken, and goes.</summary>
        internal virtual bool Done(float h) => true;
    }

    /// <summary>
    /// A small world of solid things for one game: hulls that stack, slide, roll, lean, bounce and fall asleep, and joints
    /// between them. After Erin Catto's Box2D ("soft step": many small steps, each solved once), in three dimensions. It is part
    /// of the rules and not of Unity's physics so that the tests can play whole matches, and so that a bridge behaves the same
    /// on every machine.
    /// </summary>
    public sealed class World
    {
        public const int Steps = 8;
        /// <summary>How near things may come before the solver minds them, and how deep they may rest in each other.</summary>
        const float Margin = 0.02f, Slop = 0.004f;
        const float ContactHertz = 30f, ContactCalm = 10f, PushOut = 3f, BounceFrom = 1.1f;
        const float SleepGoing = 0.045f, SleepSpin = 0.06f, SleepAfter = 0.6f;
        const float MostGoing = 45f, MostSpin = 30f;

        public readonly Vector3 Gravity;
        public readonly List<Body> Bodies = new List<Body>();
        public readonly List<Contact> Contacts = new List<Contact>();
        public readonly List<Joint> Joints = new List<Joint>();
        /// <summary>Whether two bodies may touch at all.</summary>
        public Func<Body, Body, bool> MayTouch = (a, b) => true;
        /// <summary>Joints that came apart in the last step.</summary>
        public readonly List<Joint> Broken = new List<Joint>();

        readonly Dictionary<long, Contact> byKey = new Dictionary<long, Contact>();
        readonly Stack<Contact> spare = new Stack<Contact>();
        readonly Feeler feeler = new Feeler();
        int[] parent = new int[64];
        int turns;

        public World(float gravity) => Gravity = new Vector3(0f, -gravity, 0f);

        public Body Add(Body b)
        {
            int slot = 0;
            while (slot < Bodies.Count && Bodies[slot].Here) slot++;
            if (slot == Bodies.Count) Bodies.Add(b); else Bodies[slot] = b;
            b.Slot = slot;
            b.Turn = ++turns;
            b.Here = true;
            b.Wake();
            b.Place();
            return b;
        }
        public Body Rock(params Hull[] hulls)
        {
            var b = new Body { Shapes = new Shape[hulls.Length], Rough = 0.8f, Tag = -1 };
            for (int i = 0; i < hulls.Length; i++) b.Shapes[i] = new Shape(hulls[i]);
            return Add(b);
        }

        public void Remove(Body b)
        {
            if (!b.Here) return;
            b.Here = false;
            for (int i = Contacts.Count - 1; i >= 0; i--)
            {
                var c = Contacts[i];
                if (c.A != b && c.B != b) continue;
                c.Other(b).Wake();
                Drop(i);
            }
            for (int i = Joints.Count - 1; i >= 0; i--)
                if (Joints[i].A == b || Joints[i].B == b) { Joints[i].A.Wake(); Joints[i].B?.Wake(); Joints.RemoveAt(i); }
        }

        void Drop(int i)
        {
            var c = Contacts[i];
            byKey.Remove(c.Key);
            Contacts[i] = Contacts[Contacts.Count - 1];
            Contacts.RemoveAt(Contacts.Count - 1);
            c.A = c.B = null;
            c.Count = 0;
            spare.Push(c);
        }

        public bool Joined(Body a, Body b)
        {
            foreach (var j in Joints) if (j is Weld && (j.A == a && j.B == b || j.A == b && j.B == a)) return true;
            return false;
        }

        public bool Taped(Body b)
        {
            foreach (var j in Joints) if (j is Weld && (j.A == b || j.B == b)) return true;
            return false;
        }
        /// <summary>Lies where it has been laid.</summary>
        public bool Pegged(Body b)
        {
            foreach (var j in Joints) if (j is Peg && j.A == b) return true;
            return false;
        }
        /// <summary>Is being swung into line.</summary>
        public bool Joining(Body b)
        {
            foreach (var j in Joints) if (j is Weld w && !w.Tight && (j.A == b || j.B == b)) return true;
            return false;
        }

        /// <summary>What a ray meets first. `skip`: things it goes through.</summary>
        public Body Cast(Vector3 from, Vector3 way, float far, Func<Body, bool> skip, out float at, out Vector3 normal)
        {
            Body met = null;
            at = far;
            normal = Vector3.up;
            var to = from + way * far;
            Vector3 low = Vector3.Min(from, to), high = Vector3.Max(from, to);
            foreach (var b in Bodies)
            {
                if (!b.Here || Apart(low, high, b.Low, b.High, 0f) || skip != null && skip(b)) continue;
                foreach (var s in b.Shapes)
                    if (!Apart(low, high, s.Low, s.High, 0f) && s.Cast(from, way, at, out float t, out var n) && t < at) { at = t; normal = n; met = b; }
            }
            return met;
        }

        static bool Apart(Vector3 lowA, Vector3 highA, Vector3 lowB, Vector3 highB, float by)
            => lowA.x > highB.x + by || lowB.x > highA.x + by || lowA.y > highB.y + by || lowB.y > highA.y + by || lowA.z > highB.z + by || lowB.z > highA.z + by;

        // ----------------------------------------------------------------- one step

        public void Step(float dt)
        {
            Broken.Clear();
            Collide(dt);

            float h = dt / Steps;
            foreach (var b in Bodies)
            {
                if (!b.Here) continue;
                b.Was = b.At;
                b.FaceWas = b.Face;
                b.Moved = Vector3.zero;
                b.Swung = Quaternion.identity;
            }
            Spring soft = new Spring(ContactHertz, ContactCalm, h), hard = new Spring(ContactHertz * 2f, ContactCalm, h);
            foreach (var c in Contacts) { c.Live = c.Count > 0 && (Moves(c.A) || Moves(c.B)); if (c.Live) Ready(c, c.A.Still || c.B.Still ? hard : soft); }
            foreach (var j in Joints) if (Live(j)) j.Ready(h);

            for (int s = 0; s < Steps; s++)
            {
                foreach (var b in Bodies)
                {
                    if (!b.Here || !Moves(b)) continue;
                    b.Going = (b.Going + Gravity * h) * (1f / (1f + h * b.Drag));
                    b.Spin *= 1f / (1f + h * b.SpinDrag);
                }
                foreach (var j in Joints) if (Live(j)) j.Warm();
                foreach (var c in Contacts) if (c.Live) Warm(c);

                foreach (var j in Joints) if (Live(j)) j.Solve(true, h);
                foreach (var c in Contacts) if (c.Live) Solve(c, true, h);

                foreach (var b in Bodies) if (b.Here && Moves(b)) Move(b, h);

                foreach (var j in Joints) if (Live(j)) j.Solve(false, h);
                foreach (var c in Contacts) if (c.Live) Solve(c, false, h);
            }

            foreach (var c in Contacts)
            {
                if (!c.Live) continue;
                if (c.Bounce > 0f) Rebound(c);
                c.Pressed = 0f;
                for (int i = 0; i < c.Count; i++) c.Pressed += c.Spots[i].Top;
            }
            for (int i = Joints.Count - 1; i >= 0; i--)
                if (Live(Joints[i]) && !Joints[i].Done(h)) { Broken.Add(Joints[i]); Joints[i].A.Wake(); Joints[i].B?.Wake(); Joints.RemoveAt(i); }

            foreach (var b in Bodies) if (b.Here && Moves(b)) b.Place();
            Doze(dt);
        }

        static bool Moves(Body b) => !b.Still && !b.Asleep;
        static bool Live(Joint j) => Moves(j.A) || j.B != null && Moves(j.B);

        static void Move(Body b, float h)
        {
            b.Going = Geo.Limit(b.Going, MostGoing);
            b.Spin = Geo.Limit(b.Spin, MostSpin);
            b.At += b.Going * h;
            b.Moved = b.At - b.Was;
            if (b.Nimble.x == 0f && b.Nimble.y == 0f) return; // a person stays upright
            Quaternion q = b.Face;
            Vector3 w = b.Spin * (0.5f * h);
            b.Face = Geo.Even(new Quaternion(
                q.x + w.x * q.w + w.y * q.z - w.z * q.y,
                q.y + w.y * q.w + w.z * q.x - w.x * q.z,
                q.z + w.z * q.w + w.x * q.y - w.y * q.x,
                q.w - w.x * q.x - w.y * q.y - w.z * q.z));
            b.Swung = b.Face * Geo.Back(b.FaceWas);
            b.Ease = Give.Turned(b.Nimble, b.Face);
        }

        // ----------------------------------------------------------------- who touches whom

        void Collide(float dt)
        {
            foreach (var c in Contacts) c.Stale = true;
            for (int i = 0; i < Bodies.Count; i++)
            {
                var a = Bodies[i];
                if (!a.Here) continue;
                for (int k = i + 1; k < Bodies.Count; k++)
                {
                    var b = Bodies[k];
                    if (!b.Here || a.Still && b.Still) continue;
                    bool awake = Moves(a) || Moves(b);
                    // Fast things look farther ahead, or they would be through a plank before they noticed it.
                    float margin = Margin + (awake ? Mathf.Min(0.45f, (a.Going - b.Going).magnitude * dt) : 0f);
                    if (Apart(a.Low, a.High, b.Low, b.High, margin) || !MayTouch(a, b)) continue;
                    for (int s = 0; s < a.Shapes.Length; s++) for (int t = 0; t < b.Shapes.Length; t++)
                        if (!Apart(a.Shapes[s].Low, a.Shapes[s].High, b.Shapes[t].Low, b.Shapes[t].High, margin)) Feel(a, b, s, t, margin, awake);
                }
            }
            for (int i = Contacts.Count - 1; i >= 0; i--) if (Contacts[i].Stale) Drop(i);
        }

        void Feel(Body a, Body b, int s, int t, float margin, bool awake)
        {
            long key = (((long)a.Slot * Body.MostShapes + s) << 32) | (uint)(b.Slot * Body.MostShapes + t);
            if (!byKey.TryGetValue(key, out var c))
            {
                if (!awake) return;
                c = spare.Count > 0 ? spare.Pop() : new Contact();
                c.A = a; c.B = b; c.ShapeA = s; c.ShapeB = t; c.Key = key; c.Last = 0; c.Count = 0; c.Pressed = 0f;
                Contacts.Add(c);
                byKey.Add(key, c);
            }
            c.Stale = false;
            if (!awake) return;

            bool touched = c.Count > 0;
            if (!feeler.Touch(a.Shapes[s], b.Shapes[t], margin, ref c.Last, out var spots)) { c.Count = 0; c.Pressed = 0f; return; }
            if (a.Asleep && !a.Still) a.Wake();
            if (b.Asleep && !b.Still) b.Wake();
            c.Fresh = !touched;

            // The new spots go on with the pushes of the old ones they are nearest to.
            Span<Vector4> old = stackalloc Vector4[Spots.Most];
            Span<Vector3> oldA = stackalloc Vector3[Spots.Most], oldB = stackalloc Vector3[Spots.Most];
            int had = c.Count;
            for (int i = 0; i < had; i++) { var o = c.Spots[i]; old[i] = new Vector4(o.Push, o.SlideU, o.SlideV, 1f); oldA[i] = o.OwnA; oldB[i] = o.OwnB; }
            Vector3 oldU = c.U, oldV = c.V;

            c.Normal = spots.Normal;
            c.U = Mathf.Abs(c.Normal.x) < 0.6f ? Vector3.Cross(c.Normal, Vector3.right).normalized : Vector3.Cross(c.Normal, Vector3.up).normalized;
            c.V = Vector3.Cross(c.Normal, c.U);
            c.Count = spots.Count;
            c.Rough = Mathf.Sqrt(a.Rough * b.Rough);
            c.Bounce = Mathf.Max(a.Bounce, b.Bounce);
            c.Speed = 0f;
            for (int i = 0; i < spots.Count; i++)
            {
                var o = c.Spots[i];
                var at = spots[i];
                o.At = at;
                o.Ra = at - a.At;
                o.Rb = at - b.At;
                o.OwnA = a.Own(at);
                o.OwnB = b.Own(at);
                o.Gap = spots.Gaps[i];
                o.Push = o.SlideU = o.SlideV = 0f;
                int best = -1;
                float near = 0.06f * 0.06f;
                for (int k = 0; k < had; k++)
                {
                    if (old[k].w == 0f) continue;
                    float d = Mathf.Min((oldA[k] - o.OwnA).sqrMagnitude, (oldB[k] - o.OwnB).sqrMagnitude);
                    if (d < near) { near = d; best = k; }
                }
                if (best >= 0)
                {
                    var slid = oldU * old[best].y + oldV * old[best].z;
                    o.Push = old[best].x;
                    o.SlideU = Vector3.Dot(slid, c.U);
                    o.SlideV = Vector3.Dot(slid, c.V);
                    old[best].w = 0f;
                }
                float fromA = Vector3.Dot(c.Normal, a.GoingAt(at)), fromB = -Vector3.Dot(c.Normal, b.GoingAt(at));
                c.Speed = Mathf.Max(c.Speed, fromA + fromB);
                c.cameA = i == 0 ? fromA : Mathf.Max(c.cameA, fromA);
                c.cameB = i == 0 ? fromB : Mathf.Max(c.cameB, fromB);
            }
        }

        // ----------------------------------------------------------------- pushing apart

        static float Heft(Body a, Body b, Vector3 ra, Vector3 rb, Vector3 n)
        {
            Vector3 x = Vector3.Cross(ra, n), y = Vector3.Cross(rb, n);
            float k = a.Light + b.Light + Vector3.Dot(x, a.Ease * x) + Vector3.Dot(y, b.Ease * y);
            return k > 0f ? 1f / k : 0f;
        }

        static void Ready(Contact c, Spring spring)
        {
            c.Spring = spring;
            for (int i = 0; i < c.Count; i++)
            {
                var o = c.Spots[i];
                o.HeftN = Heft(c.A, c.B, o.Ra, o.Rb, c.Normal);
                o.HeftU = Heft(c.A, c.B, o.Ra, o.Rb, c.U);
                o.HeftV = Heft(c.A, c.B, o.Ra, o.Rb, c.V);
                o.Top = 0f;
                o.Came = Vector3.Dot(c.Normal, c.B.Going + Vector3.Cross(c.B.Spin, o.Rb) - c.A.Going - Vector3.Cross(c.A.Spin, o.Ra));
            }
        }

        static void Warm(Contact c)
        {
            for (int i = 0; i < c.Count; i++)
            {
                var o = c.Spots[i];
                var p = c.Normal * o.Push + c.U * o.SlideU + c.V * o.SlideV;
                c.A.Pull(p, o.Ra);
                c.B.Push(p, o.Rb);
            }
        }

        static void Solve(Contact c, bool lean, float h)
        {
            Body a = c.A, b = c.B;
            for (int i = 0; i < c.Count; i++)
            {
                var o = c.Spots[i];
                float gap = o.Gap + Vector3.Dot(c.Normal, b.Drift(o.Rb) - a.Drift(o.Ra)), bias = 0f, hold = 1f, leak = 0f;
                if (gap > 0f) bias = gap / h; // not there yet: only slow down enough to arrive
                else if (lean) { bias = Mathf.Max(c.Spring.Rate * Mathf.Min(0f, gap + Slop), -PushOut); hold = c.Spring.Hold; leak = c.Spring.Leak; }
                float speed = Vector3.Dot(c.Normal, b.Going + Vector3.Cross(b.Spin, o.Rb) - a.Going - Vector3.Cross(a.Spin, o.Ra));
                float push = Mathf.Max(0f, o.Push - o.HeftN * hold * (speed + bias) - leak * o.Push), more = push - o.Push;
                o.Push = push;
                if (push > o.Top) o.Top = push;
                a.Pull(c.Normal * more, o.Ra);
                b.Push(c.Normal * more, o.Rb);
            }
            for (int i = 0; i < c.Count; i++)
            {
                var o = c.Spots[i];
                var slip = b.Going + Vector3.Cross(b.Spin, o.Rb) - a.Going - Vector3.Cross(a.Spin, o.Ra);
                float u = o.SlideU - o.HeftU * Vector3.Dot(slip, c.U), v = o.SlideV - o.HeftV * Vector3.Dot(slip, c.V), most = c.Rough * o.Push, m = u * u + v * v;
                if (m > most * most) { m = most / Mathf.Sqrt(m); u *= m; v *= m; }
                var p = c.U * (u - o.SlideU) + c.V * (v - o.SlideV);
                o.SlideU = u;
                o.SlideV = v;
                a.Pull(p, o.Ra);
                b.Push(p, o.Rb);
            }
        }

        static void Rebound(Contact c)
        {
            for (int i = 0; i < c.Count; i++)
            {
                var o = c.Spots[i];
                if (o.Came > -BounceFrom || o.Top == 0f) continue;
                float speed = Vector3.Dot(c.Normal, c.B.Going + Vector3.Cross(c.B.Spin, o.Rb) - c.A.Going - Vector3.Cross(c.A.Spin, o.Ra));
                float push = Mathf.Max(0f, o.Push - o.HeftN * (speed + c.Bounce * o.Came)), more = push - o.Push;
                o.Push = push;
                c.A.Pull(c.Normal * more, o.Ra);
                c.B.Push(c.Normal * more, o.Rb);
            }
        }

        // ----------------------------------------------------------------- lying still

        int Root(int i) { while (parent[i] != i) i = parent[i] = parent[parent[i]]; return i; }
        void Tie(Body a, Body b) { if (!a.Still && !b.Still && a.Player == 0 && b.Player == 0) parent[Root(a.Slot)] = Root(b.Slot); }

        /// <summary>Things that lean on each other fall asleep together, or not at all. Nobody pays for a heap that lies still.</summary>
        void Doze(float dt)
        {
            if (parent.Length < Bodies.Count) parent = new int[Bodies.Count * 2];
            for (int i = 0; i < Bodies.Count; i++) parent[i] = i;
            foreach (var c in Contacts) if (c.Count > 0) Tie(c.A, c.B);
            foreach (var j in Joints) if (j.B != null) Tie(j.A, j.B);

            foreach (var b in Bodies)
            {
                if (!b.Here || b.Still || b.Asleep) continue;
                bool slow = b.Player == 0 && b.Going.sqrMagnitude < SleepGoing * SleepGoing && b.Spin.sqrMagnitude < SleepSpin * SleepSpin;
                b.Rest = slow ? b.Rest + dt : 0f;
            }
            // The liveliest of a heap keeps all of it awake.
            for (int i = 0; i < Bodies.Count; i++) if (Bodies[i].Here) Bodies[i].Island = 1;
            for (int i = 0; i < Bodies.Count; i++) { var b = Bodies[i]; if (b.Here && Moves(b) && b.Rest < SleepAfter) Bodies[Root(i)].Island = 0; }
            for (int i = 0; i < Bodies.Count; i++)
            {
                var b = Bodies[i];
                if (!b.Here || b.Still || b.Player != 0) continue;
                bool all = Bodies[Root(i)].Island == 1;
                if (all && !b.Asleep) { b.Asleep = true; b.Going = b.Spin = Vector3.zero; }
                else if (!all && b.Asleep) b.Wake();
            }
        }
    }
}
