using Gods.Sim;
using UnityEngine;

namespace Gods
{
    /// <summary>
    /// Everything you see of the game, on every machine: the hallway and what goes on in it, the two gods, their planets, and the
    /// end. It only looks at the game and never changes it.
    /// </summary>
    public sealed class GodsView : Foresight.IPicture<Creation>
    {
        const float Odd = 26f; // seconds from one time the lights fail to the next

        readonly Transform root;
        readonly GodsEye[] eyes = new GodsEye[2];
        readonly GodsTour tour;
        readonly GodsBody[] bodies = new GodsBody[2];
        readonly GodsWorld[] worlds = new GodsWorld[2];
        readonly GodsAir air;
        readonly GodsAudio audio;
        readonly Transform goose;
        readonly Renderer bird, watcher;
        readonly Mesh pane;
        readonly Brush ships = new Brush("Gods rockets", false, new Bounds(new Vector3(0f, 1.5f, 0f), Vector3.one * 60f));
        readonly Quaternion[] was = new Quaternion[2], now = new Quaternion[2];
        readonly float[] yawWas = new float[2], pitchWas = new float[2], yawNow = new float[2], pitchNow = new float[2], puffs = new float[2];
        readonly Vector3[] rocket = new Vector3[2];
        readonly Foresight.Spin[] twist = new Foresight.Spin[2];
        readonly Foresight.Slip[] glance = new Foresight.Slip[2]; // x: yaw, y: pitch
        int lead;
        float clock, dip, gust, late;
        int seed = int.MinValue;

        /// <summary>Counts up from when each of these last happened to each player: for the HUD.</summary>
        public readonly float[] SinceHit = Old(), SinceDeny = Old(), SinceAge = Old(), SinceSaid = Old(), SinceCaught = Old();
        /// <summary>What they hear from their people, and what they couldn't do.</summary>
        public readonly string[] Said = { "", "" };
        public readonly int[] Denied = new int[2];
        readonly float[][] counts;
        static float[] Old() => new[] { 99f, 99f };

        public Camera Eye(int who) => eyes[who].Camera;
        public Camera Tour => tour.Camera;
        public float Slow(int who) => eyes[who].Slow;
        public float Dip => dip;
        public GodsBody Body(int who) => bodies[who];
        public Vector3 RocketAt(int who) => rocket[who];
        /// <summary>How a planet is turned in this very picture.</summary>
        public Quaternion Turn(int planet) { return turned[planet]; }
        readonly Quaternion[] turned = { Quaternion.identity, Quaternion.identity };

        public GodsView(Transform parent)
        {
            root = new GameObject("Small Gods").transform;
            root.SetParent(parent, false);
            counts = new[] { SinceHit, SinceDeny, SinceAge, SinceSaid, SinceCaught };
            GodsLook.Room(root);
            goose = new GameObject("Goose").transform;
            goose.SetParent(root, false);
            bird = GodsLook.Part("Goose_Things", goose);
            // Whoever looks in. The window is at the end that god 0 sees
            const float x0 = -1.98f, x1 = -1.08f, y0 = 0.72f, y1 = 2.32f, z = 11.99f;
            pane = new Mesh
            {
                name = "Gods window", hideFlags = HideFlags.DontSave,
                vertices = new[] { new Vector3(x0, y0, z), new Vector3(x0, y1, z), new Vector3(x1, y1, z), new Vector3(x1, y0, z) },
                normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back },
                uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0f) },
                colors32 = new[] { White, White, White, White }, triangles = new[] { 0, 1, 2, 0, 2, 3 },
                bounds = new Bounds(new Vector3(-1.5f, 1.5f, 12f), Vector3.one * 40f),
            };
            watcher = GodsLook.Body("Somebody", root, pane, "Gods", "Eye");
            GodsLook.Body("Rockets", root, ships.Mesh, "Gods", "World");
            for (int p = 0; p < 2; p++) { worlds[p] = new GodsWorld(root, p); bodies[p] = new GodsBody(root, p); eyes[p] = new GodsEye(root, p); }
            air = new GodsAir(root);
            tour = new GodsTour(root);
            audio = new GodsAudio(root.gameObject);
        }

        static readonly Color32 White = new Color32(255, 255, 255, 255);

        public void Destroy() { foreach (var w in worlds) w.Free(); air.Free(); ships.Free(); if (pane != null) Object.Destroy(pane); }

        /// <summary>A new game, or the first the joiner hears of it.</summary>
        public void Reset(Creation c)
        {
            seed = c.Seed;
            foreach (var since in counts) since[0] = since[1] = 99f;
            for (int p = 0; p < 2; p++) { bodies[p].Jump(); eyes[p].Jump(); worlds[p].Jump(); }
            air.Jump(); tour.Jump();
            Tick(c); Tick(c); // both of the last two steps are this one
        }

        /// <summary>After every step of the game.</summary>
        public void Tick(Creation c)
        {
            for (int p = 0; p < 2; p++)
            {
                var g = c.G[p];
                was[p] = now[p]; now[p] = g.Turn;
                yawWas[p] = yawNow[p]; yawNow[p] = g.Yaw;
                pitchWas[p] = pitchNow[p]; pitchNow[p] = g.Pitch;
            }
        }

        /// <summary>Instead of that, for whoever isn't the host: their game goes back and forth between two pictures. lead: by how many steps it is ahead of the host's last word.</summary>
        public void Follow(Creation before, Creation c, int lead)
        {
            this.lead = lead;
            for (int p = 0; p < 2; p++)
            {
                God a = before.G[p], b = c.G[p];
                was[p] = a.Turn; now[p] = b.Turn;
                yawWas[p] = a.Yaw; yawNow[p] = b.Yaw;
                pitchWas[p] = a.Pitch; pitchNow[p] = b.Pitch;
            }
        }

        // See Foresight.IPicture
        static Quaternion Turned(Creation a, Creation b, int p, float t) => Quaternion.Slerp(a.G[p].Turn, b.G[p].Turn, t);
        static Vector3 Looks(Creation a, Creation b, int p, float t) => Vector3.Lerp(new Vector3(a.G[p].Yaw, a.G[p].Pitch, 0f), new Vector3(b.G[p].Yaw, b.G[p].Pitch, 0f), t);
        void Foresight.IPicture<Creation>.Mark(Creation a, Creation b, float t)
        {
            for (int p = 0; p < 2; p++) { twist[p].Mark(Turned(a, b, p, t)); glance[p].Mark(Looks(a, b, p, t)); }
        }
        void Foresight.IPicture<Creation>.Settle(Creation a, Creation b, float t)
        {
            for (int p = 0; p < 2; p++) { twist[p].Settle(Turned(a, b, p, t)); glance[p].Settle(Looks(a, b, p, t), 360f); }
        }
        void Foresight.IPicture<Creation>.Fade(float left)
        {
            for (int p = 0; p < 2; p++) { twist[p].Fade(left); glance[p].Fade(left); }
        }

        // ---------------------------------------------------------------- things that happen

        /// <summary>What their people say of it. Not every time.</summary>
        void Say(int who, string[] lines, float chance = 1f)
        {
            if (SinceSaid[who] < 3.5f && chance < 1f || Random.value > chance) return;
            Said[who] = lines[Random.Range(0, lines.Length)];
            SinceSaid[who] = 0f;
        }

        public void Happen(Creation c, Sim.Event e)
        {
            int who = Mathf.Clamp(e.Who, 0, 1), other = 1 - who;
            Vector3 Up(int planet) => (e.At - Table.Planet(planet)).normalized;
            switch (e.Kind)
            {
                case Ev.Throw: bodies[who].Threw(); break;
                case Ev.Caught: bodies[who].Caught(e.At); air.Catch(e.At); SinceCaught[who] = 0f; Say(who, Lines.Caught); break;
                case Ev.Hit:
                    air.Boom(e.At, Up(other), e.Power);
                    worlds[other].Scare(e.N, 3f);
                    if (e.N >= 0 && e.N < Globe.Lots) foreach (int n in Globe.Near[e.N]) worlds[other].Scare(n, 2.5f);
                    bodies[other].Struck(); eyes[other].Shake(1f); SinceHit[other] = 0f; gust = 0.25f;
                    Say(other, Lines.Hit);
                    break;
                case Ev.Splash: air.Splash(e.At, Up(other)); Say(other, Lines.Splash, 0.7f); break;
                case Ev.Ice: air.Shards(e.At, Up(other)); bodies[other].Struck(); Say(other, Lines.Ice); break;
                case Ev.Bad: air.Idea(e.At, Up(other), GodsAir.Folly); bodies[other].Startled(); Said[other] = "\"" + Words.Ideas[Mathf.Clamp(c.G[other].Lots[Mathf.Clamp(e.N, 0, Globe.Lots - 1)].Which, 0, Words.Ideas.Length - 1)] + "!\""; SinceSaid[other] = 0f; break;
                case Ev.Good: air.Idea(e.At, Up(who), GodsAir.Gold); worlds[who].Cheer(1.6f); Say(who, Lines.Good); break;
                case Ev.Spread: air.Idea(e.At, Up(who), GodsAir.Folly); break;
                case Ev.Shards: air.Shards(e.At, Up(who)); break;
                case Ev.Settle: air.Glow(e.At + Up(who) * 0.02f, Vector3.zero, 0.05f, 0.4f, GodsAir.Gold); Say(who, Lines.Settle, 0.35f); break;
                case Ev.Gone: air.Soul(e.At, Up(who)); Say(who, Lines.Gone, 0.6f); break;
                case Ev.Again: Say(who, Lines.Again); break;
                case Ev.Age: air.Party(Table.Planet(who) + Vector3.up * 0.22f, Vector3.up); worlds[who].Cheer(2.5f); SinceAge[who] = 0f; Say(who, Lines.Age[Mathf.Clamp(e.N, 0, 3)]); break;
                case Ev.Pad: air.Party(e.At, Up(who)); break;
                case Ev.Topple: Say(who, Lines.Topple); break;
                case Ev.Ready: air.Party(e.At, Up(who)); bodies[other].Startled(); Say(who, Lines.Ready); Say(other, Lines.Theirs); break;
                case Ev.Abort: Say(who, Lines.Topple); Say(other, Lines.Stopped); break;
                case Ev.Deny: SinceDeny[who] = 0f; Denied[who] = e.N; break;
            }
            audio.Happen(c, this, e);
        }

        // ---------------------------------------------------------------- the hallway

        /// <summary>Where the goose stands. It only ever moves in the dark.</summary>
        static readonly Vector3[] roost = // x, z, and which way it looks
        {
            new Vector3(-0.95f, 9.4f, 180f), new Vector3(-1.10f, -7.4f, 0f), new Vector3(-0.95f, 6.0f, 180f), new Vector3(-1.15f, -5.0f, 0f), new Vector3(-0.90f, 3.6f, 178f),
            new Vector3(-1.00f, -2.7f, 6f), new Vector3(-0.88f, 1.9f, 160f), new Vector3(-0.80f, -1.3f, 40f), new Vector3(-0.74f, 0.0f, 90f), new Vector3(-0.74f, 0.0f, 90f),
        };

        /// <summary>The same for everybody who plays, for it goes by the game's own clock.</summary>
        void Hall(Creation c, bool started, float dt)
        {
            float t = started ? c.Time : 0f, into = t % Odd, end = c.Over ? c.Since : 0f;
            bool failing = started && t > Odd && into < 0.75f;
            float want = failing ? into > 0.22f && into < 0.45f ? 0.05f : 0.35f + 0.65f * Mathf.PerlinNoise(clock * 23f, 0.3f) : 1f;
            gust = Mathf.Max(0f, gust - dt);
            if (gust > 0f) want = Mathf.Min(want, 0.45f + 0.5f * Mathf.PerlinNoise(clock * 27f, 7.1f));
            if (c.Over && !c.Launched && end > 1.6f) want *= 0.55f;
            dip = Mathf.Lerp(dip, want, 1f - Mathf.Exp(-dt * 40f));
            float hum = 0.97f + 0.03f * Mathf.PerlinNoise(clock * 9f, 2f), longer = c.Over && end >= GodsTour.Third ? 0f : 0.75f * t / Rules.Seconds + (c.Over && end >= GodsTour.Second ? 0.9f * (end - GodsTour.Second) : 0f) + 0.035f * Mathf.Sin(clock * 0.45f);
            GodsLook.Shine(dip * hum, 0.8f + 0.2f * dip, 0.35f + 0.65f * dip * hum, Mathf.Max(0f, longer), c.Over && end >= GodsTour.Third ? 0f : 0.9f * Mathf.Sin(clock * 0.13f) * Mathf.Clamp01(t / 60f), clock);

            int stage = Mathf.Clamp(Mathf.FloorToInt((t - 0.33f) / Odd), 0, roost.Length - 1);
            var r = roost[stage];
            goose.localPosition = new Vector3(r.x, 0f, r.y);
            goose.localRotation = Quaternion.Euler(0f, r.z, 0f);
            GodsLook.Paint(bird, 0.03f, 1f, true);
            // Somebody looks in: now and then in the dark, and at the very end
            bool looks = failing && (int)(t / Odd) % 3 == 0 && into > 0.15f && into < 0.62f, last = c.Over && end >= GodsTour.Third;
            GodsLook.Show(watcher, looks || last);
            bool shut = last && (end < GodsTour.Third + 0.75f || end > GodsTour.Third + 1.45f && end < GodsTour.Third + 1.58f);
            if (looks || last) GodsLook.Paint(watcher, 0.75f + 0.1f * Mathf.Sin(clock * 3f), 0.3f, true, shut ? 0.5f : 0f);
        }

        /// <summary>Where a rocket is that left this long ago: up, and then down the hallway and out of the door at the end.</summary>
        Vector3 Flown(Creation c, int who, float t, float longer)
        {
            Vector3 way = turned[who] * Globe.At[Mathf.Max(0, c.G[who].Pad)], a = Table.Planet(who) + GodsWorld.Ground(way) + way * GodsWorld.Low, b = a + way * 0.9f + Vector3.up * 0.5f, d = new Vector3(-0.5f, 2.1f, -3f), e = new Vector3(-1.45f, 1.45f, -11.2f - 8.4f * longer);
            float k = Mathf.Clamp01(Mathf.Pow(Mathf.Max(0f, t - 0.35f) / 4.3f, 2f)), u = 1f - k;
            return a * (u * u * u) + b * (3f * u * u * k) + d * (3f * u * k * k) + e * (k * k * k);
        }

        // ---------------------------------------------------------------- one picture

        /// <summary>t: how far from the last step to the next this picture is.</summary>
        public void Draw(Creation c, Hands[] hands, float t, bool started, float dt)
        {
            if (seed != c.Seed) Reset(c);
            clock += dt;
            foreach (var since in counts) { since[0] += dt; since[1] += dt; }
            Hall(c, started, dt);

            for (int p = 0; p < 2; p++) turned[p] = twist[p].By * Quaternion.Slerp(was[p], now[p], t);
            late = Mathf.Lerp(late, lead * Rules.Frame, 1f - Mathf.Exp(-dt * 3f)); // with every word it goes up and down a little
            bool gone = c.Over && c.Launched;
            float longer = 0.75f * c.Time / Rules.Seconds + Mathf.Max(0f, c.Since - GodsTour.Second) * 0.9f;
            ships.Clear();
            Vector3? stare = null;
            for (int p = 0; p < 2; p++)
            {
                rocket[p] = Table.Planet(p);
                if (!gone || c.G[p].Count >= 0f || c.G[p].Pad < 0) continue;
                Vector3 at = Flown(c, p, c.Since, longer), then = Flown(c, p, c.Since + 0.05f, longer), way = turned[p] * Globe.At[c.G[p].Pad];
                Vector3 up = (then - at).sqrMagnitude > 1e-6f ? Vector3.Slerp(way, (then - at).normalized, Mathf.Clamp01((c.Since - 0.6f) * 2f)).normalized : way;
                rocket[p] = at;
                Vector3 z = Vector3.Cross(up, Vector3.right); if (z.sqrMagnitude < 0.01f) z = Vector3.forward;
                GodsWorld.Ship(ships, at, up, z.normalized, 1f, 1f, p);
                air.Flames(at, -up, 1f + 1.4f * Mathf.Clamp01(c.Since - 0.8f), dt);
                if (stare == null || p == c.Winner) stare = at;
            }
            ships.Done();
            if (c.Over && !gone && c.Since > 1.6f) stare = new Vector3(-1.5f, 1.5f, 12f); // what is that?
            for (int p = 0; p < 2; p++)
            {
                var g = c.G[p];
                bool own = hands[p].Own && !c.Over; // whoever sits at this machine sees their own eyes move at once
                float yaw = own ? hands[p].Yaw : Mathf.Lerp(yawWas[p], yawNow[p], t) + glance[p].By.x, pitch = own ? hands[p].Pitch : Mathf.Lerp(pitchWas[p], pitchNow[p], t) + glance[p].By.y;
                float mood = !c.Over || c.Winner < 0 || c.Since < 0.5f ? 0f : c.Winner == p ? 1f : -1f;
                bodies[p].Draw(c, yaw, pitch, stare, mood, clock, dt);
                if (started && !c.Over) Works(c, g, p, dt);
                worlds[p].Draw(c, turned[p], dt);
                eyes[p].Draw(c, yaw, pitch, clock, started, 0f, dt);
            }
            air.Draw(c, t, late, dt);
            tour.Draw(c, rocket[Mathf.Max(0, c.Winner)], clock, dt);
            audio.Draw(c, this, started, dt);
        }

        /// <summary>What comes of what a god is doing, and of what their people are.</summary>
        void Works(Creation c, God g, int p, float dt)
        {
            Vector3 on = g.On.At;
            if (g.Act == Act.Rain && g.On.Planet == p) air.Rain(bodies[p].Held, on, (on - Table.Planet(p)).normalized, dt);
            if (g.On.Planet == 1 - p && g.Act == Act.Ice) air.Blow(bodies[p].Mouth, on, dt);
            if (g.On.Planet == 1 - p && g.Act == Act.Bad) air.Whisper(bodies[p].Mouth, on, GodsAir.Folly, dt);
            if (g.On.Planet == p && g.Act == Act.Good) air.Whisper(bodies[p].Mouth, on, GodsAir.Gold, dt);
            if (g.Count > 0f && g.Pad >= 0)
            {
                Vector3 up = turned[p] * Globe.At[g.Pad];
                air.Steam(Table.Planet(p) + GodsWorld.Ground(up) + up * 0.008f, up, 1f - g.Count / Rules.Count, dt);
            }
            if (g.Age < 2) return;
            puffs[p] -= dt;
            if (puffs[p] > 0f) return;
            puffs[p] = 0.12f;
            int i = Random.Range(0, Globe.Lots);
            if (g.Lots[i].Folk < 1f || g.Lots[i].Frozen || g.Lots[i].Silly) return;
            Vector3 there = turned[p] * Globe.At[i];
            air.Chimney(Table.Planet(p) + there * (Table.Radius * 1.24f), there);
        }
    }

    /// <summary>What the tiny people say about it all.</summary>
    static class Lines
    {
        public static readonly string[]
            Caught = { "\"It caught it. IT CAUGHT IT.\"", "\"Did you see the hand?\"" },
            Hit = { "\"What did we do?\"", "\"That was the school.\"", "\"It is angry about the soup.\"", "\"Not again.\"" },
            Splash = { "\"The sea stood up.\"", "\"Everybody is wet.\"" },
            Ice = { "\"Somebody left the sky open.\"", "\"My tea has stopped.\"" },
            Good = { "\"I have had a thought!\"", "\"Wheels. ROUND ones.\"", "\"It speaks. It is very loud.\"" },
            Settle = { "\"Nobody lives here. Now we do.\"", "\"It has a view of the hand.\"" },
            Gone = { "\"Where did they go?\"", "\"There were three of us.\"" },
            Again = { "\"Hello? Is it still on?\"" },
            Topple = { "\"The big pipe fell over.\"", "\"We will build it again. Taller.\"" },
            Ready = { "\"Everybody in. Do not look back.\"" },
            Theirs = { "\"They are leaving. Stop them.\"" },
            Stopped = { "\"Good throw.\"" };
        public static readonly string[][] Age =
        {
            new[] { "" }, new[] { "\"We have invented the door.\"" }, new[] { "\"We have invented Monday.\"" }, new[] { "\"We are building something. Do not ask.\"" },
        };
    }
}
