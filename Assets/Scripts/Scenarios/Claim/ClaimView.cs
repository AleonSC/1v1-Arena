using Claim.Sim;
using UnityEngine;

namespace Claim
{
    /// <summary>
    /// Everything you see of the game, on every machine: rocks, ships, miners, ore, lines and beams, and what flies about when
    /// something goes off. It only looks at the game and never changes it. ClaimView.Effects.cs has the light and the dust.
    /// </summary>
    public sealed partial class ClaimView : Foresight.IPicture<Dig>
    {
        /// <summary>Something that moves by steps, and is shown in between two of them.</summary>
        struct Mover
        {
            Vector3 was, now;
            bool there, slides;
            Foresight.Slip slip;
            public void Tick(Vector3 to, bool on)
            {
                // It has only just come, or it is somewhere else all of a sudden
                was = !there || (to - now).sqrMagnitude > 9f ? to : now;
                now = to; there = on;
            }
            /// <summary>Instead of that, for whoever isn't the host: their game goes back and forth between two pictures.</summary>
            public void Follow(Vector3 from, bool before, Vector3 to, bool on) { was = From(from, before, to); now = to; there = on; }
            public Vector3 At(float t) => Vector3.LerpUnclamped(was, now, t) + slip.By;

            // See Foresight.IPicture
            static Vector3 From(Vector3 from, bool before, Vector3 to) => !before || (to - from).sqrMagnitude > 9f ? to : from;
            public void Mark(Vector3 from, bool before, Vector3 to, bool on, float t) { slides = on; slip.Mark(Vector3.LerpUnclamped(From(from, before, to), to, t)); }
            public void Settle(Vector3 from, bool before, Vector3 to, bool on, float t) { if (on && slides) slip.Settle(Vector3.LerpUnclamped(From(from, before, to), to, t), 6f); else slip = default; }
            public void Fade(float left) => slip.Fade(left);
        }

        const int Pieces = Dig.MaxPieces, Charges = Dig.MaxCharges;
        static readonly string[] Kinds = { "Iron", "Gold", "Crystal", "Nugget" };

        readonly Transform root;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly ClaimCamera[] eyes = new ClaimCamera[2];
        readonly ClaimGlow glow;
        readonly ClaimAudio audio;
        readonly Mesh ball;
        ClaimRocks rocks;
        Field field;

        readonly Mover[] miners = new Mover[2], pieces = new Mover[Pieces], charges = new Mover[Charges];
        readonly float[] yawWas = new float[2], pitchWas = new float[2], yawNow = new float[2], pitchNow = new float[2];
        readonly Vector2[] turned = new Vector2[2], faced = new Vector2[2]; // how far they still look elsewhere than the host says, and where that was
        readonly Renderer[,] ore = new Renderer[Pieces, 4];
        readonly Renderer[] bombs = new Renderer[Charges], claws = new Renderer[Rules.Most * 2], hulls = new Renderer[2], lids = new Renderer[2];
        readonly Vector3[] oreAt = new Vector3[Pieces];
        readonly Quaternion[] oreTurn = new Quaternion[Pieces];
        readonly float[] full = new float[2], lid = new float[2];
        float time, timeWas, timeNow, clock;

        public readonly ClaimMiner[] Miners = new ClaimMiner[2];
        /// <summary>Counts up from when each of these last happened to, or was done by, each player: for the HUD.</summary>
        public readonly float[] SinceHurt = Old(), SinceBank = Old(), SinceDazed = Old(), SinceCut = Old(), SinceLost = Old(), SinceHit = Old(), SinceSpill = Old(), SinceRobbed = Old(), SinceEmpty = Old(), SinceBooby = Old(), SinceJam = Old(), SinceMined = Old();
        /// <summary>The worth of what has come in without a pause.</summary>
        public readonly int[] Banked = new int[2], Spilled = new int[2], CutOff = new int[2];
        public float SinceRush = 99f;
        readonly float[][] counts;
        static float[] Old() => new[] { 99f, 99f };

        public Camera Eye(int player) => eyes[player].Camera;
        public Vector3 OreAt(int k) => oreAt[k];

        public ClaimView(Transform parent)
        {
            root = new GameObject("Claim Jumpers").transform;
            root.SetParent(parent, false);
            counts = new[] { SinceHurt, SinceBank, SinceDazed, SinceCut, SinceLost, SinceHit, SinceSpill, SinceRobbed, SinceEmpty, SinceBooby, SinceJam, SinceMined };
            ball = Ball();
            ClaimLook.Hold("Sky", root, ball, ClaimLook.Sky());
            for (int s = 0; s < 2; s++)
            {
                hulls[s] = ClaimLook.Put("Ship", "Body", root, ClaimLook.Hull());
                lids[s] = ClaimLook.Put("Ship", "Lid", hulls[s].transform.parent, ClaimLook.Hull());
                Miners[s] = new ClaimMiner(root, s);
                eyes[s] = new ClaimCamera(root, s);
            }
            for (int k = 0; k < claws.Length; k++) { claws[k] = ClaimLook.Put("Kit", "Claw", root, ClaimLook.Skin()); claws[k].enabled = false; }
            for (int k = 0; k < Charges; k++) { bombs[k] = ClaimLook.Put("Kit", "Charge", root, ClaimLook.Skin()); bombs[k].enabled = false; }
            for (int k = 0; k < Pieces; k++) oreTurn[k] = Random.rotationUniform;
            glow = new ClaimGlow(root);
            audio = new ClaimAudio(eyes[0].Camera.gameObject);
        }

        public void Destroy() { glow.Destroy(); rocks?.Destroy(); if (ball != null) Object.Destroy(ball); }

        /// <summary>For the sky, which only needs to be all the way round.</summary>
        static Mesh Ball()
        {
            const int round = 16, high = 8;
            var at = new Vector3[(round + 1) * (high + 1)];
            var tris = new int[round * high * 6];
            for (int j = 0; j <= high; j++)
                for (int i = 0; i <= round; i++)
                {
                    float a = i * 2f * Mathf.PI / round, e = (j / (float)high - 0.5f) * Mathf.PI;
                    at[j * (round + 1) + i] = new Vector3(Mathf.Sin(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Cos(a) * Mathf.Cos(e));
                }
            for (int j = 0, k = 0; j < high; j++)
                for (int i = 0; i < round; i++)
                {
                    int a = j * (round + 1) + i, b = a + round + 1;
                    tris[k++] = a; tris[k++] = a + 1; tris[k++] = b; tris[k++] = a + 1; tris[k++] = b + 1; tris[k++] = b;
                }
            return new Mesh { name = "Claim sky", hideFlags = HideFlags.DontSave, vertices = at, triangles = tris, bounds = new Bounds(Vector3.zero, Vector3.one * 20000f) };
        }

        /// <summary>A new game, or the first the joiner hears of it.</summary>
        public void Reset(Dig d)
        {
            if (field != d.Field)
            {
                rocks?.Destroy();
                field = d.Field;
                rocks = new ClaimRocks(root, field);
            }
            foreach (var since in counts) since[0] = since[1] = 99f;
            SinceRush = 99f;
            for (int i = 0; i < 2; i++) { Miners[i].Jump(); eyes[i].Jump(); Banked[i] = 0; miners[i] = default; turned[i] = Vector2.zero; full[i] = 0f; }
            for (int k = 0; k < Pieces; k++) pieces[k] = default;
            for (int k = 0; k < Charges; k++) charges[k] = default;
            for (int k = 0; k < bits.Length; k++) bits[k].Life = 0f;
            for (int k = 0; k < waves.Length; k++) waves[k].Life = 0f;
            Tick(d); Tick(d); // both of the last two steps are this one
        }

        /// <summary>After every step of the game.</summary>
        public void Tick(Dig d)
        {
            timeWas = timeNow; timeNow = d.Time;
            for (int i = 0; i < 2; i++)
            {
                miners[i].Tick(d.M[i].Pos, true);
                yawWas[i] = yawNow[i]; pitchWas[i] = pitchNow[i];
                yawNow[i] = d.M[i].Yaw; pitchNow[i] = d.M[i].Pitch;
            }
            for (int k = 0; k < Pieces; k++) pieces[k].Tick(d.Pieces[k].Pos, d.Pieces[k].There);
            for (int k = 0; k < Charges; k++) charges[k].Tick(d.Charges[k].Pos, d.Charges[k].State == Stuck.Flying);
        }

        /// <summary>Instead of that, for whoever isn't the host.</summary>
        public void Follow(Dig a, Dig b)
        {
            timeWas = a.Time; timeNow = b.Time;
            for (int i = 0; i < 2; i++)
            {
                miners[i].Follow(a.M[i].Pos, true, b.M[i].Pos, true);
                yawWas[i] = a.M[i].Yaw; pitchWas[i] = a.M[i].Pitch;
                yawNow[i] = b.M[i].Yaw; pitchNow[i] = b.M[i].Pitch;
            }
            for (int k = 0; k < Pieces; k++) pieces[k].Follow(a.Pieces[k].Pos, a.Pieces[k].There, b.Pieces[k].Pos, b.Pieces[k].There);
            for (int k = 0; k < Charges; k++) charges[k].Follow(a.Charges[k].Pos, Flies(a, k), b.Charges[k].Pos, Flies(b, k));
        }

        static bool Flies(Dig d, int k) => d.Charges[k].State == Stuck.Flying;

        // See Foresight.IPicture
        static Vector2 Facing(Dig a, Dig b, int i, float t) => new Vector2(Mathf.LerpAngle(a.M[i].Yaw, b.M[i].Yaw, t), Mathf.Lerp(a.M[i].Pitch, b.M[i].Pitch, t));
        void Foresight.IPicture<Dig>.Mark(Dig a, Dig b, float t)
        {
            for (int i = 0; i < 2; i++) { miners[i].Mark(a.M[i].Pos, true, b.M[i].Pos, true, t); faced[i] = Facing(a, b, i, t) + turned[i]; }
            for (int k = 0; k < Pieces; k++) pieces[k].Mark(a.Pieces[k].Pos, a.Pieces[k].There, b.Pieces[k].Pos, b.Pieces[k].There, t);
            for (int k = 0; k < Charges; k++) charges[k].Mark(a.Charges[k].Pos, Flies(a, k), b.Charges[k].Pos, Flies(b, k), t);
        }
        void Foresight.IPicture<Dig>.Settle(Dig a, Dig b, float t)
        {
            for (int i = 0; i < 2; i++)
            {
                miners[i].Settle(a.M[i].Pos, true, b.M[i].Pos, true, t);
                var off = faced[i] - Facing(a, b, i, t);
                turned[i] = new Vector2(Mathf.DeltaAngle(0f, off.x), off.y);
            }
            for (int k = 0; k < Pieces; k++) pieces[k].Settle(a.Pieces[k].Pos, a.Pieces[k].There, b.Pieces[k].Pos, b.Pieces[k].There, t);
            for (int k = 0; k < Charges; k++) charges[k].Settle(a.Charges[k].Pos, Flies(a, k), b.Charges[k].Pos, Flies(b, k), t);
        }
        void Foresight.IPicture<Dig>.Fade(float left)
        {
            for (int i = 0; i < 2; i++) { miners[i].Fade(left); turned[i] *= left; }
            for (int k = 0; k < Pieces; k++) pieces[k].Fade(left);
            for (int k = 0; k < Charges; k++) charges[k].Fade(left);
        }

        // ---------------------------------------------------------------- one picture

        /// <summary>t: how far from the last step to the next this picture is.</summary>
        public void Draw(Dig d, Grip[] hands, float t, bool started, float dt)
        {
            if (field != d.Field) Reset(d);
            clock += dt;
            time = Mathf.Lerp(timeWas, timeNow, t);
            ClaimLook.Dark();
            glow.Begin();
            foreach (var since in counts) { since[0] += dt; since[1] += dt; }
            SinceRush += dt;

            for (int i = 0; i < 2; i++)
            {
                // Whoever sits at this machine sees their own eyes move at once
                bool own = hands[i].Own;
                float yaw = own ? hands[i].Yaw : Mathf.LerpAngle(yawWas[i], yawNow[i], t) + turned[i].x, pitch = own ? hands[i].Pitch : Mathf.Lerp(pitchWas[i], pitchNow[i], t) + turned[i].y;
                var at = miners[i].At(t);
                Miners[i].Update(d, at, yaw, pitch, dt);
                eyes[i].Draw(d, at, yaw, pitch, time, started, dt);
            }
            rocks.Draw(d, time, dt);
            Ore(d, t, dt);
            Bombs(d, t);
            for (int i = 0; i < 2; i++) Line(d, i);
            for (int i = 0; i < 2; i++) Beam(d, i, dt);
            Bursts(dt);
            for (int s = 0; s < 2; s++) Home(d, s, dt);
            for (int i = 0; i < 2; i++) Jets(d, i, dt);
            Glimmer(d);
            Motes(d);
            ClaimLook.Set(field, clock);
            glow.End();
            audio.Draw(d, this, eyes, started, dt);
        }

        // ---------------------------------------------------------------- things

        void Ore(Dig d, float t, float dt)
        {
            for (int k = 0; k < Pieces; k++)
            {
                ref var p = ref d.Pieces[k];
                for (int kind = 0; kind < 4; kind++)
                {
                    bool on = p.There && (int)p.Kind == kind;
                    if (on && ore[k, kind] == null) ore[k, kind] = ClaimLook.Put("Ore", Kinds[kind], root, ClaimLook.Skin());
                    if (ore[k, kind] != null && ore[k, kind].enabled != on) ore[k, kind].enabled = on;
                }
                if (!p.There) continue;
                var at = oreAt[k] = pieces[k].At(t);
                float roll = p.On >= 0 ? 24f : 60f / p.Radius;
                oreTurn[k] = Quaternion.AngleAxis(roll * dt, Dig.Unit(new Vector3(p.Vel.z, 6f + k % 5, -p.Vel.x), Vector3.up)) * oreTurn[k];
                // Going in, it gets smaller; about to be gone, it blinks
                float size = 1f, away = 0f;
                if (p.Into >= 0) size = Mathf.Clamp01((at - d.Ships[p.Into].Intake).magnitude / 7f + 0.35f);
                else if (p.Age > Rules.Litter - 5f && p.On < 0 && p.Kind != Sim.Ore.Nugget) away = 0.5f + 0.5f * Mathf.Sin(clock * 14f);
                var r = ore[k, (int)p.Kind];
                var holder = r.transform.parent;
                holder.SetPositionAndRotation(at, oreTurn[k]);
                holder.localScale = Vector3.one * size;
                bool ripe = p.Fuse > 0f;
                ClaimLook.Dress(block, Color.white, away * 0.5f, ripe ? 1f : 0f, thin: true); // what you tow hangs between you and the camera
                r.SetPropertyBlock(block);
                var c = ClaimLook.Ores[(int)p.Kind];
                if (p.Kind == Sim.Ore.Nugget)
                {
                    glow.Dot(at, 6f, c, 0.35f);
                    ClaimLook.Lamp(at + Vector3.up * 2f, c, 0.7f, 13f);
                    if (p.On < 0 && p.Into < 0) // comes in from above with a tail
                        glow.Line(at - p.Vel * 0.9f, at, 1.1f, c, 0.5f * Mathf.Clamp01(p.Vel.magnitude / 8f));
                }
                else if (p.On < 0 && p.Into < 0) glow.Dot(at, 1.5f, c, 0.34f + 0.16f * Mathf.Sin(clock * 5f + k)); // free for the taking
                if (p.Kind == Sim.Ore.Crystal) glow.Dot(at, ripe ? 3.4f : 1.7f, ripe ? Color.white : c, ripe ? 1.4f : 0.28f);
            }
        }

        void Bombs(Dig d, float t)
        {
            for (int k = 0; k < Charges; k++)
            {
                ref var c = ref d.Charges[k];
                bool on = c.State != Stuck.Not;
                if (bombs[k].enabled != on) bombs[k].enabled = on;
                if (!on) continue;
                Vector3 at, up;
                switch (c.State)
                {
                    case Stuck.Rock: var rock = field.Rocks[c.On]; at = rock.Pos + rock.Turn(time) * c.Pos; up = Dig.Unit(rock.Out(at, time), Vector3.up); break;
                    case Stuck.Piece: at = oreAt[c.On] + c.Pos; up = Dig.Unit(c.Pos, Vector3.up); break;
                    case Stuck.Miner: at = Miners[c.On].At + d.M[c.On].Turn * new Vector3(0f, 0.25f, -0.62f); up = d.M[c.On].Turn * Vector3.back; break;
                    case Stuck.Ship: at = d.Spot(k); var s = d.Ships[c.On]; up = Dig.Unit(at - Dig.Nearest(s.Stern, s.Bow, at), Vector3.up); at -= up * 0.2f; break;
                    default: at = charges[k].At(t); up = Quaternion.AngleAxis(clock * 700f, Dig.Unit(c.Vel, Vector3.up)) * Vector3.Cross(Dig.Unit(c.Vel, Vector3.up), new Vector3(0.3f, 0.8f, 0.5f)); break;
                }
                var whose = ClaimLook.Of(c.Who);
                // Slowly while it waits, quicker and quicker once it counts down
                bool ticks = c.State == Stuck.Miner || c.State == Stuck.Ship, armed = c.State == Stuck.Rock && c.Left <= 0f;
                float beat = ticks ? Mathf.Lerp(22f, 6f, c.Left / Rules.Fuse) : c.State == Stuck.Flying ? 20f : armed ? 3.2f : 12f, lit = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(clock * beat + k * 2f), ticks ? 1f : 4f);
                var holder = bombs[k].transform.parent;
                holder.SetPositionAndRotation(at, Quaternion.FromToRotation(Vector3.up, up));
                ClaimLook.Dress(block, whose, 0f, 0f, 0.15f + 1.3f * lit);
                bombs[k].SetPropertyBlock(block);
                var lamp = at + up * 0.42f;
                glow.Dot(lamp, ticks ? 1.9f : 1.0f, ticks ? Color.Lerp(whose, Color.white, 0.3f) : whose, lit * (ticks ? 1.3f : 0.85f));
                if (c.State == Stuck.Flying) glow.Line(at - c.Vel * 0.09f, at, 0.13f, whose, 1.1f);
                if (ticks) ClaimLook.Lamp(lamp, whose, 1.6f * lit, 7f);
                // Only you see how far yours will reach
                if (armed && Watched(c.Who) && !Watched(1 - c.Who)) glow.Dot(at, Rules.ChargeNear, whose, 0.10f + 0.04f * lit, ClaimGlow.Ring, 0f, 0.9f);
            }
        }

        static bool Watched(int player) => GameManager.ViewportFor(player).HasValue;

        /// <summary>The line, and a claw in every piece on it.</summary>
        void Line(Dig d, int i)
        {
            var m = d.M[i];
            var c = ClaimLook.Of(i);
            Vector3 from = Miners[i].Hook, before = Dig.Unit(Miners[i].JetWay * 0.4f - d.M[i].Fwd, Vector3.back);
            float along = 0f;
            int cutAt = d.M[1 - i].Cutting && d.M[1 - i].Target == Aim.Line ? d.M[1 - i].Which : -1;
            for (int k = 0; k < Rules.Most; k++)
            {
                var claw = claws[i * Rules.Most + k];
                bool on = k < m.Count;
                if (claw.enabled != on) claw.enabled = on;
                if (!on) continue;
                int n = m.Line[k];
                var kind = d.Pieces[n].Kind;
                float size = Rules.Size[(int)kind];
                Vector3 to = Dig.Unit(from - oreAt[n], Vector3.up), end = oreAt[n] + to * (size * 0.78f + 0.2f);
                claw.transform.parent.SetPositionAndRotation(oreAt[n] + to * size * 0.42f, Quaternion.FromToRotation(Vector3.up, to));
                claw.transform.parent.localScale = Vector3.one * (kind == Sim.Ore.Nugget ? 2.4f : 1.05f);
                ClaimLook.Dress(block, c, thin: true);
                claw.SetPropertyBlock(block);
                // It hangs through where it isn't taut
                float far = (end - from).magnitude, slack = Mathf.Clamp01(1f - far / (Rules.Gap - 0.4f));
                Vector3 a = from + before * far * 0.35f, b = end + to * far * 0.3f, swing = new Vector3(Mathf.Sin(clock * 1.7f + k), Mathf.Cos(clock * 1.3f + k * 2f), Mathf.Sin(clock * 1.1f + k * 3f)) * slack * 0.5f;
                a += swing; b -= swing;
                const int cuts = 6;
                Vector3 p = from, way = a - from;
                float hot = cutAt == k ? Mathf.Clamp01(d.M[1 - i].LineCut / Rules.LineTime) : 0f;
                for (int q = 1; q <= cuts; q++)
                {
                    float u = q / (float)cuts, v = 1f - u;
                    Vector3 next = v * v * v * from + 3f * v * v * u * a + 3f * v * u * u * b + u * u * u * end, then = 3f * v * v * (a - from) + 6f * v * u * (b - a) + 3f * u * u * (end - b);
                    glow.Line(p, next, way, then, 0.055f, 0.055f, Color.Lerp(c, Color.white, hot), 1f + hot * 2f, ClaimGlow.Rope, 0f, 1f, along);
                    along += (next - p).magnitude;
                    p = next; way = then;
                }
                before = -to; // it goes in at one end of a piece and out at the other
                from = oreAt[n] - to * size * 0.72f;
            }
        }

        /// <summary>A ship: how full its silo is, whether its intake works, whether somebody is at its back door.</summary>
        void Home(Dig d, int s, float dt)
        {
            var ship = d.Ships[s];
            var c = ClaimLook.Of(s);
            full[s] = Mathf.MoveTowards(full[s], ship.Score / (float)Rules.Goal, dt * 0.35f);
            bool alarm = ship.Alarm > 0f, open = ship.HatchIn > 1.5f;
            float blink = alarm ? 0.35f + 1.1f * Mathf.Round(Mathf.Repeat(clock * 3.2f, 1f)) : 1f;
            var holder = hulls[s].transform.parent;
            holder.SetPositionAndRotation(ship.Pos, Quaternion.LookRotation(ship.Ahead, Vector3.up));
            ClaimLook.Dress(block, c, 0f, ship.Hatch, blink, ship.Jam > 0f ? 1f : 0f, full[s]);
            hulls[s].SetPropertyBlock(block);
            lids[s].SetPropertyBlock(block);
            // The lid flies open, and takes its time to shut
            lid[s] = Mathf.MoveTowards(lid[s], open ? 1f : 0f, dt * (open ? 5f : 0.8f));
            var hinge = new Vector3(-2.35f, 0f, -11.5f);
            var turn = Quaternion.AngleAxis(118f * Mathf.SmoothStep(0f, 1f, lid[s]) + (open ? Mathf.Sin(clock * 9f) * 3f * (ship.HatchIn - Rules.HatchEvery + 3f > 0f ? 1f : 0f) : 0f), Vector3.up);
            var flap = lids[s].transform.parent;
            flap.localRotation = turn;
            flap.localPosition = hinge - turn * hinge;

            // Its mouth
            var mouth = ship.Intake;
            if (ship.Jam > 0f)
            {
                if (Random.value < dt * 14f) Throw(ClaimGlow.Puff, mouth + Ball3 * 1.6f - ship.Ahead * 1.5f, ship.Ahead * Any(1.5f, 4f) + Ball3, Any(1f, 2f), 0.8f, 2.8f, new Color(0.3f, 0.29f, 0.28f), 1f, 0.75f, 0.7f);
                if (Random.value < dt * 9f) Sparks(mouth + Ball3 * 1.5f, ship.Ahead * 3f, 3, 7f, ClaimLook.Hot);
                ClaimLook.Lamp(mouth, ClaimLook.Hot, 1.5f * Mathf.Round(Mathf.Repeat(clock * 2.3f, 1f)), 15f);
            }
            else
            {
                var m = d.M[s];
                float near = m.Count > 0 ? Mathf.InverseLerp(45f, 8f, (m.Pos - mouth).magnitude) : 0f, busy = Mathf.Clamp01(1f - SinceBank[s] / 0.5f);
                glow.Flat(mouth - ship.Ahead * 1.2f, ship.Ahead, 3.6f, c, 0.22f + 0.5f * busy, ClaimGlow.Soft);
                for (int k = 0; k < 3; k++)
                {
                    // Rings that run in while its owner comes home
                    float u = Mathf.Repeat(clock * 0.7f + k / 3f, 1f);
                    if (near > 0f) glow.Flat(mouth + ship.Ahead * Mathf.Lerp(7f, -1.5f, u), ship.Ahead, Mathf.Lerp(5.4f, 2.6f, u), c, near * 0.75f * Mathf.Sin(u * Mathf.PI), ClaimGlow.Ring, 0f, 0.7f);
                }
                ClaimLook.Lamp(mouth + ship.Ahead * 2f, c, 0.9f + busy, 17f);
            }
            if (alarm || ship.Hatch > 0.02f)
            {
                ClaimLook.Lamp(ship.HatchAt - ship.Ahead * 2f, ClaimLook.Hot, 0.4f + ship.Hatch, 12f);
                if (Random.value < dt * 20f * ship.Hatch) Sparks(ship.HatchAt + Ball3, -ship.Ahead * 5f, 2, 5f, ClaimLook.Hot);
            }
            if (lid[s] > 0.05f) glow.Flat(ship.HatchAt + ship.Ahead * 0.4f, ship.Ahead, 2.6f, ClaimLook.Gold, 0.5f * lid[s], ClaimGlow.Soft);
            // Lamps on its corners, so that it can be found from afar
            for (int k = 0; k < 2; k++) glow.Dot(ship.Pos + Vector3.up * (k == 0 ? 7.4f : -6.4f) + ship.Ahead * (k == 0 ? 1f : -2f), 1.7f, alarm ? UI.Danger : c, Mathf.Pow(0.5f + 0.5f * Mathf.Sin(clock * (alarm ? 12f : 2.4f) + k * 1.4f + s), 6f), ClaimGlow.Glint);
        }
    }
}
