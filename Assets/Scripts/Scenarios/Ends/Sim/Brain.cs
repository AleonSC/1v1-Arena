using UnityEngine;

namespace Ends.Sim
{
    /// <summary>
    /// The computer's astronaut. It only turns its head and pushes the buttons a person has. It reads the labels like a person too:
    /// now and then it takes one for another that looks nearly the same, and never finds out.
    /// </summary>
    public sealed class Brain
    {
        enum Goal { None, Fetch, Put, Secure, Steal, Guard }

        readonly System.Random luck;
        readonly float turn, wobble, patience, blind, malice, careful, slow, quick, wits;
        readonly float[] sulk = new float[Station.Things]; // things it gave up on for now
        Goal goal;
        int thing = -1, slot = -1, seen = -1;
        float yaw, pitch, think, off0, off1, offTo0, offTo1, offIn, stuck, press, wait, tap, brace;
        bool started, tight, ready;

        /// <summary>skill: 0 = easy, 1 = hard.</summary>
        public Brain(float skill, int seed)
        {
            luck = new System.Random(seed);
            float By(float easy, float hard) => easy + (hard - easy) * skill;
            turn = By(120f, 300f);      // degrees a second it turns its head
            wobble = By(2.6f, 0.6f);    // degrees it aims wide by
            patience = By(1.5f, 0.25f); // seconds it takes to decide what to do next
            blind = By(0.24f, 0.03f);   // how often it misreads a label
            malice = By(0.35f, 1f);     // how gladly it goes for what the rival did
            careful = By(0.35f, 0.85f); // how often it straps down what it did
            slow = By(0.62f, 1f);       // how fast it dares to fly
            quick = By(0.45f, 0.1f);    // seconds until it clicks
            wits = By(0.55f, 1f);       // how often it holds on in time
        }

        float Any(float from, float to) => from + (to - from) * (float)luck.NextDouble();
        bool Yes(float p) => luck.NextDouble() < p;

        static float Way(Vector3 a, Vector3 b)
        {
            Room ra = Station.In(a), rb = Station.In(b);
            if (ra == rb) return (a - b).magnitude;
            Vector3 da = Station.Door(ra), db = Station.Door(rb);
            return (ra == Room.Node ? (a - db).magnitude : rb == Room.Node ? (a - da).magnitude + (da - b).magnitude : (a - da).magnitude + (da - db).magnitude) + (rb == Room.Node || ra == Room.Node ? ra == Room.Node ? (db - b).magnitude : 0f : (db - b).magnitude);
        }

        /// <summary>Where a label is written, or -1.</summary>
        static int Sign(Cleanup g, int label, Kind kind, int thing)
        {
            for (int s = 0; s < Station.Slots; s++) if (g.Signs[s] == label && Station.All[s].Kind == kind) return s;
            return -1;
        }

        /// <summary>Where it would put this thing. If it reads carefully, that's where it belongs.</summary>
        int Home(Cleanup g, int k, bool misread)
        {
            var t = g.T[k];
            if (!misread) return Sign(g, t.Label, t.Kind, k);
            if (t.Kind != Kind.Plug) return Sign(g, Labels.Twin(t.Label), t.Kind, k);
            int first = Station.FirstPort + (k - Station.FirstPlug) / 3 * 4;
            for (int n = 0, s = first + luck.Next(4); n < 4; n++, s = first + (s - first + 1) % 4)
                if (g.Signs[s] != t.Label && Open(g, s)) return s;
            return Sign(g, t.Label, t.Kind, k);
        }

        static bool Open(Cleanup g, int s) => g.In[s] < 0 || !g.T[g.In[s]].Strapped;

        void Choose(Cleanup g, int i)
        {
            var me = g.C[i];
            Goal was = goal; int wasThing = thing, wasSlot = slot;
            goal = Goal.None; thing = slot = -1;
            if (me.Hand >= 0)
            {
                if (seen != me.Hand) { seen = me.Hand; ready = Yes(blind); }
                slot = Home(g, me.Hand, ready);
                if (slot < 0 || !Open(g, slot)) { slot = -1; goal = Goal.None; tap = 0f; ready = false; press = -1f; return; }
                goal = Goal.Put;
                return;
            }
            float best = 0f, burn = g.Next >= 0 ? Rules.Burns[g.Next] - g.Time : 99f;
            void Offer(Goal what, int k, int s, float worth, float cost)
            {
                if (cost > g.Left - 0.5f) return;
                if (k >= 0 && sulk[k] > 0f) return;
                float now = worth / (cost + 1f) * Any(0.8f, 1.2f) * (what == was && k == wasThing && s == wasSlot ? 1.5f : 1f);
                if (now <= best) return;
                best = now; goal = what; thing = k; slot = s;
            }
            const float speed = 2.4f;
            for (int k = 0; k < g.T.Length; k++)
            {
                var t = g.T[k];
                int kind = (int)t.Kind;
                if (t.Free)
                {
                    int home = Sign(g, t.Label, t.Kind, k);
                    if (home < 0 || !Open(g, home)) continue;
                    float cost = (Way(me.Pos, t.Pos) + Way(t.Pos, Station.All[home].Pos) * (t.Kind == Kind.Bag ? 1.5f : 1f)) / speed + 1.2f;
                    Offer(Goal.Fetch, k, home, (g.C[1 - i].Look.Thing == k ? 0.5f : 1f) * (burn < cost ? 0.4f : 1f), cost);
                }
                else if (t.On >= 0)
                {
                    float far = Way(me.Pos, t.Pos) / speed;
                    bool mine = t.Owner == i, right = g.Right(t.On);
                    if (g.C[1 - i].Busy && g.C[1 - i].At == t.On)
                    {
                        if (mine && t.Strapped && g.C[1 - i].Done > Rules.Alarm && far < g.Needs(g.C[1 - i]) - g.C[1 - i].Done + 2f) Offer(Goal.Guard, k, t.On, 2f * malice, far + 0.5f);
                        continue;
                    }
                    if (mine) { if (!t.Strapped) Offer(Goal.Secure, k, t.On, (g.Next >= 0 ? 0.9f : 0.5f) * careful, far + Rules.Strap[kind]); }
                    else if (right) Offer(Goal.Steal, k, t.On, 2f * malice, far + Rules.Strap[kind] + (t.Strapped ? Rules.Undo[kind] * t.Straps + 3f : 0f));
                }
            }
        }

        public Stick Think(Cleanup g, int i)
        {
            const float dt = Rules.Frame;
            var me = g.C[i];
            var o = g.C[1 - i];
            if (!started) { started = true; yaw = me.Yaw; pitch = me.Pitch; think = Any(0.3f, 0.9f); }
            var s = new Stick { Yaw = yaw, Pitch = pitch };
            if (g.Over || !me.Awake) { think = Mathf.Max(think, 0.25f); press = 0f; return s; }
            for (int k = 0; k < sulk.Length; k++) sulk[k] = Mathf.Max(0f, sulk[k] - dt);
            if ((offIn -= dt) <= 0f) { offIn = Any(0.25f, 0.7f); offTo0 = Any(-1f, 1f) * wobble; offTo1 = Any(-1f, 1f) * wobble; }
            off0 += (offTo0 - off0) * 4f * dt; off1 += (offTo1 - off1) * 4f * dt;

            // The engines: hold on, if it thinks of it
            float warn = g.Warning;
            if (warn > 0f && brace == 0f) brace = Yes(wits) ? Any(0.4f, 2.2f) : -1f;
            if (warn <= 0f && !g.Burning) brace = 0f;
            bool hang = brace > 0f && (g.Burning || warn < brace);

            if (me.Busy) return Working(g, i, s);

            think -= dt; stuck += dt;
            bool stale = goal == Goal.None || me.Hand >= 0 != (goal == Goal.Put) || goal == Goal.Fetch && !g.T[thing].Free
                || goal == Goal.Secure && (g.T[thing].On != slot || g.T[thing].Owner != i || g.T[thing].Strapped) || goal == Goal.Steal && (g.T[thing].On != slot || g.T[thing].Owner == i)
                || goal == Goal.Guard && !(o.Busy && o.At == slot) || goal == Goal.Put && !Open(g, slot);
            if (stale && think > patience) think = patience * Any(0.5f, 1.2f);
            if (think <= 0f)
            {
                Goal was = goal; int k0 = thing, s0 = slot;
                Choose(g, i);
                think = stale ? 0.4f : Any(1.2f, 2f);
                if (goal != was || thing != k0 || slot != s0) { stuck = 0f; wait = quick * Any(0.7f, 1.5f); tight = Yes(careful); }
                stale = goal == Goal.None;
            }
            if (stuck > 11f && goal != Goal.None) { if (thing >= 0) sulk[thing] = 8f; if (me.Hand >= 0) { sulk[me.Hand] = 8f; s.Throw = (me.Before & 4) == 0; } goal = Goal.None; stuck = 0f; return s; }

            Vector3 at = goal == Goal.None || stale ? Station.Middle(Station.In(me.Pos)) : goal == Goal.Fetch ? g.T[thing].Pos + g.T[thing].Vel * 0.15f : goal == Goal.Guard ? o.Pos : Station.All[slot].Pos;
            Vector3 next = Station.Next(me.Pos, at), to = next - me.Pos;
            bool here = next == at;
            float far = to.magnitude;
            Turn(ref s, to, here ? 1f : 0.6f);

            var fwd = Crew.Facing(yaw, pitch) * Vector3.forward;
            float near = goal == Goal.Guard ? 0.8f : goal == Goal.Fetch ? 0.7f : 1.05f, facing = Vector3.Angle(fwd, to);
            Vector3 wish = to.normalized * (here ? Mathf.Clamp((far - near) * 2.2f, -0.6f, 1f) : 1f) * slow;
            var right = me.Turn * Vector3.right;
            s.Move = facing < 80f || far < 0.5f ? Vector2.ClampMagnitude(new Vector2(Vector3.Dot(wish, right), Vector3.Dot(wish, fwd)), 1f) : Vector2.zero;
            if (stale && far < 0.6f) s.Move = Vector2.zero;

            if (hang) { s.Hold = true; return s; }
            // A push off the wall, for a long way
            tap -= dt;
            if (tap > 0f) s.Hold = tap > 0.02f;
            else if (tap < -1.4f && facing < 9f && me.KickIn <= 0f && !stale && (here ? far : Way(me.Pos, at)) > 3.2f && (me.Hand < 0 || g.T[me.Hand].Kind != Kind.Bag) && Yes(slow * 0.1f)) tap = 0.1f;

            // Hands
            bool on = goal == Goal.Fetch ? me.Look.Thing == thing : goal != Goal.Guard && me.Look.Slot >= 0 && me.Look.Slot == slot;
            if (goal == Goal.Guard || goal == Goal.Steal && o.Busy)
            {
                Vector3 there = o.Pos + Vector3.down * 0.15f - me.Pos;
                if (there.magnitude < Rules.ShoveReach * 0.95f && Vector3.Angle(there, fwd) < 25f && me.ShoveIn <= 0f && me.Hand < 0) s.Throw = (me.Before & 4) == 0;
            }
            if (!on || stale) { press = 0f; return s; }
            if ((wait -= dt) > 0f) return s;
            press += dt;
            s.Use = goal == Goal.Fetch || goal == Goal.Put ? press < 0.1f || press > 0.5f && press < 0.6f : true;
            if (press > 0.6f) press = 0f;
            if (goal == Goal.Put && (me.Before & 1) != 0 && press < 0.05f) s.Use = false;
            return s;
        }

        /// <summary>Hands on a strap: go on, or let it be.</summary>
        Stick Working(Cleanup g, int i, Stick s)
        {
            var me = g.C[i];
            stuck = 0f; think = Mathf.Min(think, 0.1f); goal = goal == Goal.Put ? Goal.None : goal;
            Turn(ref s, Station.All[me.At].Pos - me.Pos, 0.5f);
            float burn = g.Next >= 0 ? Rules.Burns[g.Next] - g.Time : 99f;
            bool strap = !me.Fresh || tight || burn < 14f || g.Burning;
            s.Use = strap;
            if (!strap) goal = Goal.None;
            return s;
        }

        void Turn(ref Stick s, Vector3 to, float share)
        {
            if (to.sqrMagnitude < 0.0025f) return;
            float wantYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg + off0, wantPitch = Mathf.Atan2(to.y, Mathf.Sqrt(to.x * to.x + to.z * to.z)) * Mathf.Rad2Deg + off1;
            float step = turn * Rules.Frame, dy = Mathf.DeltaAngle(yaw, wantYaw), dp = wantPitch - pitch;
            // Fast at first, then slower: that's how a mouse is moved
            yaw = Mathf.Repeat(yaw + Mathf.Clamp(dy * 0.16f, -step, step) + 180f, 360f) - 180f;
            pitch = Mathf.Clamp(pitch + Mathf.Clamp(dp * 0.16f, -step, step), -Rules.Steepest, Rules.Steepest);
            s.Yaw = yaw; s.Pitch = pitch;
        }
    }
}
