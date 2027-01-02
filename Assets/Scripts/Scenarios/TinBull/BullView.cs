using Bull.Sim;
using UnityEngine;

namespace Bull
{
    /// <summary>Everything there is to see of Tin Bull: the stage, the bull, the two, and whoever looks on, the moon included.</summary>
    public sealed class BullView : Foresight.IPicture<Match>
    {
        sealed class Bit { public Prop Prop; public Vector3 At, Vel; public Quaternion Turn; public Vector3 Spin; public float Left, Lasts, Size; }
        struct Guest { public Prop Prop; public Vector3 At; public int Kind; public float Luck; }

        public static readonly Color Red = new Color(0.79f, 0.20f, 0.14f), Blue = new Color(0.13f, 0.47f, 0.72f);

        public readonly BullEye Eye;
        public readonly BullBeast Beast;
        readonly BullRider[] riders = new BullRider[2];
        readonly Prop face, moon, rays;
        readonly Prop[] stars = new Prop[starAt.Length];
        readonly Guest[] crowd = new Guest[32];
        readonly Bit[] straw = new Bit[70], puffs = new Bit[34];
        int nextStraw, nextPuff;
        float clock, heat, fright, joy, steam;
        Phase was; int wasRider = -1; bool landed;
        Vector3 from; float fromTurn;

        static readonly Vector3 middle = new Vector3(0f, 0f, 1f), last = new Vector3(2.7f, 0f, 1.4f), waits = new Vector3(-5.05f, 1.31f, 3.7f), hay = new Vector3(4.62f, 1.92f, 1.75f), sits = new Vector3(4.95f, 0.86f, -0.75f);
        static readonly Vector3[] starAt = { new Vector3(-7.4f, 8.3f, 0.30f), new Vector3(-4.9f, 8.9f, 0.20f), new Vector3(-1.5f, 8.6f, 0.26f), new Vector3(1.9f, 7.6f, 0.20f), new Vector3(7.8f, 8.2f, 0.32f), new Vector3(-9.2f, 6.6f, 0.22f), new Vector3(9.6f, 6.7f, 0.20f), new Vector3(4.6f, 6.2f, 0.22f) };
        /// <summary>How long they are in the air, and when the shutter closes on them.</summary>
        const float Flight = 0.95f, Closes = 0.55f;

        public BullView(Transform parent)
        {
            var sun = Make.Sun(parent, Color.white, 1f, Quaternion.LookRotation(BullEye.Lamp).eulerAngles);
            sun.shadowStrength = 1f; sun.shadowBias = 0.03f; sun.shadowNormalBias = 0.3f;
            Eye = new BullEye(parent);
            new Prop(parent, "Stage");
            for (int i = 0; i < stars.Length; i++) stars[i] = new Prop(parent, "Star", false);
            moon = new Prop(parent, "Moon"); rays = new Prop(parent, "Rays", false); face = new Prop(parent, "Moon smile", false);
            var dice = new System.Random(4);
            float Any(float a, float b) => a + (float)dice.NextDouble() * (b - a);
            for (int i = 0; i < crowd.Length; i++)
            {
                bool behind = i < 17; int n = behind ? 17 : 15, k = behind ? i : i - 17;
                crowd[i] = new Guest { Kind = dice.Next(6), Luck = Any(0f, 1f), At = new Vector3(-10.5f + 21f * (k + Any(0.2f, 0.8f)) / n, Any(1.52f, 1.80f), behind ? 7.6f : 6.7f) };
                crowd[i].Prop = new Prop(parent, "Folk " + crowd[i].Kind);
            }
            void Bale(float x, float z, float turn, float y = 0f) => new Prop(parent, "Bale").Put(new Vector3(x, y, z), Quaternion.Euler(0f, turn, 0f));
            Bale(4.35f, 1.5f, -9f); Bale(5.45f, 2.5f, 17f); Bale(4.75f, 2.0f, -3f, 0.7f); Bale(-3.7f, 4.4f, -17f); Bale(4.95f, -0.75f, 14f);
            Beast = new BullBeast(parent);
            for (int p = 0; p < 2; p++) riders[p] = new BullRider(parent, p == 0 ? Red : Blue);
            for (int i = 0; i < straw.Length; i++) straw[i] = new Bit { Prop = new Prop(parent, "Straw", false) { Shown = false } };
            for (int i = 0; i < puffs.Length; i++) puffs[i] = new Bit { Prop = new Prop(parent, "Puff", false) { Shown = false } };
        }

        public void Destroy() => Eye.Free();

        // ---------------------------------------------------------------- what the game says

        /// <summary>Another game, or the same one from somewhere else.</summary>
        public void Reset(Match g)
        {
            was = g.Phase; wasRider = -1; heat = fright = joy = 0f;
            Beast.Reset();
            foreach (var b in straw) { b.Left = 0f; b.Prop.Shown = false; }
            foreach (var b in puffs) { b.Left = 0f; b.Prop.Shown = false; }
        }

        // Nothing here is anywhere but where the clocks put it, so there is nothing to slide
        void Foresight.IPicture<Match>.Mark(Match a, Match b, float t) { }
        void Foresight.IPicture<Match>.Settle(Match a, Match b, float t) { }
        void Foresight.IPicture<Match>.Fade(float left) { }

        public void Happen(Match g, Sim.Event e)
        {
            switch (e.Kind)
            {
                case Ev.Go: Beast.Jolt(0.35f); Eye.Shake(0.25f); break;
                case Ev.Call: if ((e.N & 7) == (int)Kind.Spin) Beast.Spin(); break;
                case Ev.Perfect: joy = Mathf.Max(joy, 0.8f); break;
                case Ev.Miss: Beast.Jolt(1f); Eye.Shake(0.75f); fright = 1f; Straw(Seat, 9, 2.6f); break;
                case Ev.Slip: Beast.Jolt(0.4f); Eye.Shake(0.25f); break;
                case Ev.Pace: Beast.Jolt(0.7f); Eye.Shake(0.5f); fright = 0.8f; for (int i = 0; i < 5; i++) Dust(); break;
                case Ev.Lead: joy = 1f; break;
                case Ev.Thrown: Eye.Shake(1f); Beast.Jolt(1f); fright = 1f; Straw(Seat, 16, 3.4f); break;
                case Ev.Tamed: joy = 1.6f; break;
                case Ev.Home: joy = 2f; break;
            }
        }

        Vector3 Seat => Beast.Body.TransformPoint(new Vector3(-0.1f, 0.9f, 0f));

        void Straw(Vector3 at, int many, float fast)
        {
            for (int i = 0; i < many; i++)
            {
                var b = straw[nextStraw = (nextStraw + 1) % straw.Length];
                float a = Random.value * Mathf.PI * 2f, v = fast * Random.Range(0.3f, 1f);
                b.At = at + new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(-0.2f, 0.2f), Random.Range(-0.4f, 0.4f));
                b.Vel = new Vector3(Mathf.Cos(a) * v, fast * Random.Range(0.6f, 1.5f), Mathf.Sin(a) * v * 0.6f);
                b.Turn = Random.rotation; b.Spin = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * 540f;
                b.Size = Random.Range(0.18f, 0.34f); b.Left = b.Lasts = 2.4f; b.Prop.Shown = true;
            }
        }
        void Puff(Vector3 at, Vector3 vel, float size, float lasts)
        {
            var b = puffs[nextPuff = (nextPuff + 1) % puffs.Length];
            b.At = at; b.Vel = vel; b.Size = size; b.Left = b.Lasts = lasts; b.Turn = Random.rotation; b.Prop.Shown = true;
        }
        void Dust() { float side = Random.value < 0.5f ? -1f : 1f; Puff(new Vector3(side * Random.Range(2.0f, 2.7f), 0.12f, Random.Range(-0.4f, 0.6f)) + At, new Vector3(side * Random.Range(0.5f, 1.3f), 0.25f, -0.1f), Random.Range(0.26f, 0.44f), Random.Range(0.8f, 1.3f)); }
        Vector3 At;

        // ---------------------------------------------------------------- one picture

        /// <summary>t: how far from the last step to the next this picture is.</summary>
        public void Draw(Match g, float t, float dt)
        {
            clock += dt;
            float phase = Mathf.Max(0f, g.PhaseT + (Mathf.Clamp01(t) - 1f) * Rules.Frame);
            bool over = g.Over, rides = g.Phase == Phase.Ride, down = g.Phase == Phase.Down;
            int up = g.Rider; // who is on the bull, or was
            At = over ? last : middle;
            if (g.Phase != was || up != wasRider)
            {
                if (down && !g.Tamed && was != Phase.Down) { from = riders[up].Middle; fromTurn = Beast.Yaw; landed = false; riders[up].Lose(new Vector3(2.4f, 4.2f, -0.6f), 1.5f); }
                if (g.Phase == Phase.Mount || over) { Beast.Reset(); foreach (var r in riders) { r.On(); r.Jump(); } }
                was = g.Phase; wasRider = up;
            }

            // The bull
            float how = rides ? 1f + g.Pace : down ? g.Tamed ? 0f : Mathf.Max(0f, 3.2f - phase * 1.6f) : over ? 1f : 0f;
            float pull = rides && g.Call.On && g.Call.Kind == Kind.Lean ? g.Call.Needle : 0f;
            if (rides && g.Call.On && g.Call.Kind == Kind.Mash) Beast.Jolt(0.35f);
            Beast.Hue = up == 0 && !over || over && g.Winner == 0 ? Red : Blue;
            Beast.Buck(At, how, g.Phase == Phase.Mount && phase > 0.5f && phase < 2.4f, down && g.Tamed, pull, clock, dt);

            heat = Mathf.MoveTowards(heat, rides ? 0.15f + g.Pace * 0.28f : over ? 0.7f : 0.1f, dt * 0.8f);
            fright = Mathf.MoveTowards(fright, 0f, dt * 1.1f); joy = Mathf.MoveTowards(joy, 0f, dt * 0.8f);
            for (int p = 0; p < 2; p++) Player(g, p, phase, dt);
            Weather(g, rides, dt);
            Watch(g, down, dt);

            // The shutter
            float open = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(phase / 0.6f)), shut = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Rules.Down - phase) / Closes));
            Eye.Iris = down ? shut : g.Phase == Phase.Mount || over ? open : 1f;
            Eye.IrisAt = Eye.Spot(down && !g.Tamed ? hay + Vector3.up * 0.3f : over ? At + Vector3.up * 3f : Seat);
            Eye.Back = over ? 1f : 0f;
            Eye.Show(clock, rides && g.Pace == 3 ? 1f : 0f, dt);
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        /// <summary>From a place beside the bull's body to one beside whoever sits on it.</summary>
        static Vector3 Sat(float x, float y, float z) => new Vector3((x + 0.12f) / 1.5f, (y - 0.9f) / 1.5f, z / 1.5f);
        static readonly Vector3 seat = new Vector3(-0.12f, 0.9f, 0f);

        void Player(Match g, int p, float phase, float dt)
        {
            var r = riders[p];
            float wave = Mathf.Sin(clock * 2.1f + p * 2f), fast = Mathf.Sin(clock * 17f + p);
            if (g.Over)
            {
                bool won = g.Winner == p, drew = g.Winner < 0;
                if (won)
                {
                    float w = Mathf.Sin(clock * 6f);
                    r.Show(Beast.Body, seat, Quaternion.identity, 1.5f, new BullRider.Pose { RHand = V(0.15f, 1.0f + 0.05f * w, -0.5f), LHand = V(0.1f, 1.02f - 0.05f * w, 0.5f), RFoot = Sat(0.18f, -0.22f, -0.8f), LFoot = Sat(0.18f, -0.22f, 0.8f), Knee = V(1f, 0.55f, 0.8f), Lean = -3f + 3f * w, Look = 28f, Open = true }, 14f, dt);
                    return;
                }
                // On a bale, their face in their hands
                var at = drew && p == 0 ? new Vector3(-3.7f, 0.86f, 4.1f) : sits;
                var glum = new BullRider.Pose { RHand = V(0.30f, 0.40f, -0.12f), LHand = V(0.30f, 0.40f, 0.14f), RFoot = V(0.42f, -0.52f, -0.16f), LFoot = V(0.45f, -0.52f, 0.18f), Knee = V(1f, 0.6f, 0.1f), Lean = 26f + 2f * wave, Nod = 10f + 4f * wave };
                r.Show(null, at, Quaternion.Euler(0f, 126f, 0f), 1.3f, glum, 10f, dt);
                return;
            }
            if (p != g.Rider) { Wait(g, r, wave, dt); return; }
            if (g.Phase == Phase.Down && !g.Tamed) { Fly(r, phase, dt); return; }

            // In the saddle. They lean against wherever it goes
            float pitch = Beast.Pitch, back = Mathf.Clamp(pitch / 26f, 0f, 1.2f), fore = Mathf.Clamp(-pitch / 28f, 0f, 1.2f), weak = g.Phase == Phase.Ride ? Mathf.Clamp01((0.45f - g.Grip) / 0.45f) : 0f;
            var pose = new BullRider.Pose
            {
                Hip = V(-0.02f * back, 0.03f * back + 0.05f * fore + 0.35f * Beast.Lift, -0.10f * weak * Mathf.Sin(clock * 3f)),
                RHand = Sat(0.29f, 1.06f, -0.05f),
                LHand = V(0.12f, 0.62f, 0.62f) + V(-0.72f, 0.33f, -0.12f) * back + V(-0.60f, 0.13f, 0.08f) * fore + V(0.04f * wave, 0.05f * wave, 0f),
                RFoot = Sat(0.18f + 0.32f * back - 0.33f * fore, -0.22f + 0.17f * back + 0.10f * fore, -0.8f), LFoot = Sat(0.18f + 0.32f * back - 0.18f * fore, -0.22f + 0.17f * back + 0.17f * fore, 0.8f),
                Knee = V(1f, 0.55f, 0.8f),
                Lean = -2f - 33f * back + 27f * fore, Side = -Beast.Roll * 0.8f - 20f * weak * Mathf.Sin(clock * 3f), Look = 18f + 6f * wave,
                Hat = Mathf.Clamp01(fore * 0.7f + Beast.Lift * 3f), Open = g.Phase == Phase.Ride && (g.Pace >= 2 || weak > 0f || fright > 0.2f),
            };
            if (weak > 0.35f) pose.LHand = Vector3.Lerp(pose.LHand, V(0.05f, 0.98f, 0.18f), (weak - 0.35f) * 2f); // hold on to that hat
            if (g.Phase == Phase.Mount)
            {
                // A last look at the audience, a hand to the hat
                float tip = Mathf.Clamp01(1f - Mathf.Abs(phase - 1.45f) / 0.55f);
                pose.LHand = Vector3.Lerp(V(0.22f, 0.12f, 0.24f), V(0.16f, 0.90f, 0.20f), tip); pose.Look = Mathf.Lerp(10f, 48f, Mathf.Clamp01(1f - Mathf.Abs(phase - 1.4f) / 0.9f)); pose.Hat = tip * 0.5f;
            }
            if (g.Tamed)
            {
                float w = Mathf.Sin(clock * 7f);
                pose.RHand = V(0.15f, 1.0f + 0.06f * w, -0.5f); pose.LHand = V(0.1f, 1.02f - 0.06f * w, 0.5f); pose.Look = 34f; pose.Open = true;
            }
            r.Show(Beast.Body, seat, Quaternion.identity, 1.5f, pose, 22f, dt);
        }

        /// <summary>Head over heels, and head first into the hay.</summary>
        void Fly(BullRider r, float phase, float dt)
        {
            float k = Mathf.Clamp01(phase / Flight), lies = Mathf.Max(0f, phase - Flight), w = Mathf.Sin(clock * 15f), v = Mathf.Cos(clock * 13f);
            var at = Vector3.Lerp(from, hay, k) + Vector3.up * (4f * k * (1f - k) * 1.7f - (lies > 0f ? 0.10f * Mathf.Exp(-lies * 6f) * Mathf.Cos(lies * 22f) : 0f));
            var turn = Quaternion.AngleAxis(Mathf.Lerp(fromTurn % 360f, 24f, k), Vector3.up) * Quaternion.AngleAxis(-Mathf.Lerp(Beast.Pitch, 540f + 8f, k) - 3f * w * Mathf.Exp(-lies), Vector3.forward);
            var pose = new BullRider.Pose { RHand = V(0.5f, 0.75f, -0.45f), LHand = V(0.3f, 0.85f, 0.6f), RFoot = V(0.35f + 0.1f * w, -0.62f, -0.55f), LFoot = V(-0.3f - 0.1f * w, -0.72f, 0.45f), Knee = V(1f, 0.3f, 0.6f), Lean = 6f, Open = true };
            if (lies > 0f) { pose.RFoot = V(0.22f + 0.28f * w, -0.70f, -0.26f); pose.LFoot = V(0.10f - 0.28f * w, -0.72f + 0.08f * v, 0.26f); pose.RHand = V(0.42f, 0.42f, -0.5f); pose.LHand = V(0.34f, 0.45f, 0.5f); }
            r.Show(null, at, turn, Mathf.Lerp(1.5f, 1.4f, k), pose, 18f, dt);
            if (k >= 1f && !landed) { landed = true; Eye.Shake(0.6f); Straw(hay + V(-0.1f, -0.5f, -0.4f), 34, 3.2f); for (int i = 0; i < 4; i++) Puff(hay + V(Random.Range(-0.7f, 0.7f), -0.7f, -0.6f), V(Random.Range(-0.8f, 0.8f), 0.7f, -0.2f), 0.3f, 1f); }
        }

        /// <summary>By the fence, until it is their turn. They are not very calm about it.</summary>
        void Wait(Match g, BullRider r, float wave, float dt)
        {
            bool rides = g.Phase == Phase.Ride, thrown = g.Phase == Phase.Down && !g.Tamed;
            float hop = 0f;
            var pose = new BullRider.Pose { RFoot = V(0.02f, -0.82f, -0.17f), LFoot = V(0.10f, -0.82f, 0.18f), Knee = V(1f, 0f, 0.1f), Lean = 2f + wave, RHand = V(0.22f, -0.02f, -0.32f), LHand = V(0.22f, -0.02f, 0.32f), Look = 6f * wave };
            float w = Mathf.Sin(clock * 9f);
            if (thrown) { hop = 0.16f * Mathf.Abs(w); pose.RHand = V(0.1f, 0.98f, -0.42f); pose.LHand = V(0.1f, 0.98f, 0.42f); pose.Open = true; pose.Look = 10f; }
            else if (rides && g.Pace == 3) { pose.RHand = V(0.15f, 0.76f, -0.16f); pose.LHand = V(0.15f, 0.76f, 0.16f); pose.Lean = 6f; pose.Open = true; pose.Side = 4f * w; } // they can't look
            else if (rides && (g.Pace > 0 || fright > 0.1f)) { pose.RHand = V(0.35f, 0.76f + 0.05f * w, -0.40f); pose.LHand = V(0.30f, 0.62f - 0.05f * w, 0.45f); pose.Open = fright > 0.1f || g.Pace == 2; pose.Lean = -4f; }
            r.Show(null, waits + Vector3.up * hop, Quaternion.Euler(0f, 24f, 0f), 1.4f, pose, 12f, dt);
        }

        // ---------------------------------------------------------------- what flies about, and who looks on

        void Weather(Match g, bool rides, float dt)
        {
            if (Beast.Lands && (rides || g.Phase == Phase.Down) && g.Pace > 0) { Dust(); Dust(); if (g.Pace > 1) { Dust(); Straw(At + V(0f, 1.0f, -0.6f), 3 + g.Pace, 2.2f); } }
            if (rides && g.Pace == 3 && (steam -= dt) <= 0f)
            {
                steam = 0.12f;
                var ahead = Beast.Body.TransformDirection(Vector3.right);
                Puff(Beast.Nose, ahead * 1.5f + V(Random.Range(-0.2f, 0.2f), 0.5f + Random.Range(-0.2f, 0.3f), -0.4f), Random.Range(0.20f, 0.32f), 0.75f);
            }
            foreach (var b in straw)
            {
                if (b.Left <= 0f) continue;
                b.Left -= dt; b.Vel.y -= 7f * dt; b.Vel *= Mathf.Exp(-0.7f * dt);
                b.At += b.Vel * dt;
                if (b.At.y < 0.06f) { b.At.y = 0.06f; b.Vel = Vector3.zero; } else b.Turn = Quaternion.Euler(b.Spin * dt) * b.Turn;
                if (b.Left <= 0f) b.Prop.Shown = false; else b.Prop.Put(b.At, b.Turn, V(0.32f, b.Size, 0.32f) * Mathf.Clamp01(b.Left * 3f));
            }
            foreach (var b in puffs)
            {
                if (b.Left <= 0f) continue;
                b.Left -= dt; b.Vel *= Mathf.Exp(-1.8f * dt); b.At += b.Vel * dt;
                float k = 1f - b.Left / b.Lasts;
                if (b.Left <= 0f) b.Prop.Shown = false; else b.Prop.Put(b.At, b.Turn, b.Size * Mathf.Sin(Mathf.PI * Mathf.Pow(k, 0.55f)));
            }
        }

        void Watch(Match g, bool down, float dt)
        {
            // The moon has an opinion
            string mood = down && !g.Tamed ? "Moon wince" : fright > 0.15f || g.Phase == Phase.Ride && g.Pace >= 2 ? "Moon gasp" : "Moon smile";
            var up = g.Over ? new Vector3(-7.6f, 7.9f, 14f) : new Vector3(-4.9f, 6.35f, 14f);
            var turn = Quaternion.AngleAxis(4f * Mathf.Sin(clock * 0.8f) + 6f * fright * Mathf.Sin(clock * 21f), Vector3.forward) * Quaternion.AngleAxis(-9f, Vector3.up);
            float big = 1.35f * (1f + 0.02f * Mathf.Sin(clock * 1.7f) + 0.05f * fright);
            moon.Put(up, turn, big); face.Model = mood; face.Put(up, turn, big);
            rays.Put(up, turn * Quaternion.AngleAxis(clock * 9f, Vector3.forward), big * (1f + 0.03f * heat * Mathf.Sin(clock * 12f)));
            for (int i = 0; i < stars.Length; i++) stars[i].Put(new Vector3(starAt[i].x, starAt[i].y, 15.5f), Quaternion.AngleAxis(14f * Mathf.Sin(clock * (0.7f + 0.1f * i) + i), Vector3.forward), starAt[i].z * (1f + 0.08f * Mathf.Sin(clock * 3f + i * 2f)));

            float loud = Mathf.Clamp01(heat + joy + 0.4f * fright);
            for (int i = 0; i < crowd.Length; i++)
            {
                ref var c = ref crowd[i];
                bool wild = Mathf.Repeat(c.Luck + 0.13f * Mathf.Floor(clock * 0.8f + c.Luck * 5f), 1f) < loud;
                c.Prop.Model = "Folk " + c.Kind + (wild ? " wild" : "");
                float beat = clock * (5f + 3f * c.Luck) + i;
                c.Prop.Put(c.At + Vector3.up * ((wild ? 0.20f : 0.03f) * Mathf.Abs(Mathf.Sin(beat)) + (wild ? 0.06f : 0f)), Quaternion.AngleAxis((wild ? 6f : 1.5f) * Mathf.Sin(beat * 0.7f), Vector3.forward), 1f);
            }
        }
    }
}
