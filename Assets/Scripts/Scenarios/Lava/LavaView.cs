using System.Collections.Generic;
using Den;
using FloorIsLava.Sim;
using UnityEngine;

namespace FloorIsLava
{
    /// <summary>
    /// Everything on screen but the HUD, drawn from a LavaState: the house, what moves in it, both kids, and a camera behind
    /// each. The models are from Blender (see LavaLook).
    /// </summary>
    public sealed class LavaView
    {
        /// <summary>A player's camera. It hangs behind them, and stays inside the room.</summary>
        sealed class Eye { public Camera Cam; public PostFx Post; public Vector3 Focus; public float Far = 3f, Fast, Steep; public bool Set; }

        static readonly Color Hot = new Color(1f, 0.42f, 0.06f), Gold = new Color(1f, 0.82f, 0.35f), Ash = new Color(0.12f, 0.10f, 0.10f, 0.5f);
        static readonly Color[] Toys = { Make.Hex("#e0452f"), Make.Hex("#2f7fd0"), Make.Hex("#f2b32c"), Make.Hex("#3fa85a"), Make.Hex("#8a52c0"), Make.Hex("#ee7f2e") };

        public readonly House Plan = new House(); // for where things are; nothing here is ever stepped
        readonly Transform root;
        readonly LavaRooms rooms;
        readonly LavaKid[] kids = new LavaKid[2];
        readonly Eye[] eyes = new Eye[2];
        readonly List<Transform> cars = new List<Transform>(), floats = new List<Transform>(), lamps = new List<Transform>();
        readonly List<int> lampGrip = new List<int>();
        readonly Transform fan, vacuum, roller, shelf;
        readonly Transform[] cushions, spouts;
        readonly List<Solid> inTheWay = new List<Solid>(); // of the camera
        readonly Vector4[] balls = new Vector4[DenLook.Balls], feet = new Vector4[2], teams = new Vector4[2], geysers = new Vector4[2], things = new Vector4[16];
        readonly float[] steps = new float[2], fleck = new float[2], air = new float[2];
        readonly bool[] stoveHot = new bool[2];
        readonly LavaHud hud;
        int heard = -1;
        float simmer;

        public Camera Camera(int player) => eyes[player].Cam;
        public Vector3 HeadOf(int player) => kids[player].Head;

        public LavaView(Transform root)
        {
            this.root = root;
            LavaLook.Prepare();
            // Only for sparks and smoke: everything else has the light in its shaders.
            Make.Atmosphere(new Color(0.42f, 0.38f, 0.42f), new Color(0.62f, 0.38f, 0.24f), new Color(0.9f, 0.42f, 0.16f), Color.black, 0f);
            rooms = new LavaRooms(root);
            LavaLook.Add("Lava", root);

            Transform chair = null, ceiling = null, robot = null, books = null;
            foreach (var t in Plan.Things)
            {
                if (!t.Moves) continue;
                var model = LavaLook.Add(t.Model, root);
                var at = model.Root;
                at.localPosition = t.At; at.localRotation = Quaternion.Euler(0f, t.Turn, 0f); at.localScale = Vector3.one * t.Size;
                switch (t.Name)
                {
                    case "Train":
                        foreach (var (_, _, r) in model.All) model.Paint(r, Toys[cars.Count % House.Cars == 1 ? 3 : 1], Toys[2]);
                        cars.Add(at);
                        break;
                    case "Fan": ceiling = at; break;
                    case "Vacuum": robot = at; break;
                    case "Roller": chair = at; break;
                    case "Shelf": books = at; break;
                    default:
                        int grip = Plan.Grips.FindIndex(g => g.Name == t.Name);
                        if (grip < 0) { floats.Add(at); break; }
                        at.localPosition = Plan.Grips[grip].Anchor; // it hangs from there
                        lamps.Add(at); lampGrip.Add(grip);
                        break;
                }
            }
            fan = ceiling; vacuum = robot; roller = chair; shelf = books;

            cushions = new Transform[Plan.CushionHomes.Count];
            for (int i = 0; i < cushions.Length; i++)
            {
                var model = LavaLook.Add("Cushion", root);
                foreach (var (_, _, r) in model.All) model.Paint(r, Toys[i % Toys.Length], Toys[(i + 2) % Toys.Length]);
                cushions[i] = model.Root;
            }
            spouts = new Transform[Plan.Geysers.Count];
            for (int i = 0; i < spouts.Length; i++)
            {
                spouts[i] = LavaLook.Add("Spout", root).Root;
                spouts[i].localPosition = Plan.Geysers[i].At;
            }
            foreach (var s in Plan.Solids) if (s.Way == Way.Wall || s.Way == Way.Still && s.Half.y > 0.85f) inTheWay.Add(s);

            for (int p = 0; p < 2; p++)
            {
                kids[p] = new LavaKid(root, p);
                Color c = Make.PlayerColors[p].linear;
                teams[p] = new Vector4(c.r, c.g, c.b, 1f);
                var cam = Make.Cam(root, "Camera " + (p + 1), Color.black);
                cam.nearClipPlane = 0.08f;
                cam.farClipPlane = 80f;
                cam.gameObject.AddComponent<PlayerView>().Player = p;
                var post = cam.GetComponent<PostFx>();
                post.Set(0.5f, 0.85f, 0.32f, 1.08f, 0.16f);
                post.Occlusion = 0.35f;
                eyes[p] = new Eye { Cam = cam, Post = post };
            }
            hud = new LavaHud(Plan);
        }

        // ---------------------------------------------------------------- every frame

        /// <summary>newest: online, the joiner's own last update, for turning without delay (see LavaStream). Otherwise null.</summary>
        public void Update(LavaState s, float dt, LavaState newest = null)
        {
            if (newest != null && NetSession.Instance != null && s.Outcome == 0)
            {
                // The joiner's own turning, at once: the host's last word and what the mouse did since.
                var since = NetSession.Instance.LookOffset;
                s.Kids[1].Yaw = newest.Kids[1].Yaw + since.x;
                s.Kids[1].Pitch = Mathf.Clamp(newest.Kids[1].Pitch + since.y, -35f, 40f);
            }
            float moving = s.Pace > 0f ? dt : 0f;
            for (int p = 0; p < 2; p++)
            {
                kids[p].Update(s.Kids[p], s, Plan, moving);
                kids[p].Balls(balls, p * DenKid.BallCount);
            }
            DenLook.Shade(balls, 2 * DenKid.BallCount);
            Furniture(s);
            Shine(s, moving);

            while (heard < s.MomentCount)
            {
                if (heard < 0) { heard = s.Time < 1f ? 0 : s.MomentCount; continue; }
                heard = Mathf.Max(heard, s.MomentCount - LavaSim.Kept);
                var m = s.Moments[heard++ % LavaSim.Kept];
                React(s, m);
                hud.React(m);
            }
            rooms.Begin();
            for (int p = 0; p < 2; p++)
            {
                Follow(s, p, dt);
                Little(s, p, moving);
                if (GameManager.ViewportFor(p).HasValue) rooms.Look(eyes[p].Cam);
            }
            rooms.End();
            hud.Tick(s, moving);
        }

        public void DrawHud(LavaState s) => hud.Draw(s, this);

        // ---------------------------------------------------------------- what moves

        void Furniture(LavaState s)
        {
            float t = s.Time;
            for (int i = 0; i < cars.Count; i++)
            {
                Vector3 at = House.OnTrack(House.CarAlong(i, t), out float turn);
                cars[i].localPosition = at + Vector3.up * (0.08f + 0.006f * Mathf.Sin(t * 21f + i * 2f));
                cars[i].localRotation = Quaternion.Euler(0f, turn, 0.8f * Mathf.Sin(t * 13f + i));
            }
            int n = 0;
            void Standing(Vector3 at, float wide) { if (n < things.Length) things[n++] = new Vector4(at.x, at.y, at.z, wide); }
            for (int i = 0; i < floats.Count; i++)
            {
                var f = Plan.Floats[i];
                floats[i].localPosition = new Vector3(f.Home.x, s.Afloat[i] - f.Half.y, f.Home.z);
                floats[i].localRotation = Quaternion.Euler(2.2f * Mathf.Sin(t * 1.3f + i * 2f), f.Turn, 2.2f * Mathf.Sin(t * 1.1f + i));
                float lava = f.Home.y + f.Half.y - f.Rest;
                Standing(new Vector3(f.Home.x, lava, f.Home.z), s.Afloat[i] + f.Half.y > lava - 0.02f ? f.Half.x * 1.05f : 0f);
            }
            for (int i = 0; i < lamps.Count; i++)
            {
                Vector2 lean = s.Lean[lampGrip[i]];
                Vector3 down = new Vector3(lean.x, -Mathf.Sqrt(Mathf.Max(0.05f, 1f - lean.sqrMagnitude)), lean.y);
                lamps[i].localRotation = Quaternion.FromToRotation(Vector3.down, down) * Quaternion.Euler(0f, lamps[i].name == "Plane" ? 25f + 14f * Mathf.Sin(t * 0.4f) : 0f, 0f);
            }
            if (fan != null) fan.localRotation = Quaternion.Euler(0f, -t * House.FanSpeed * Mathf.Rad2Deg, 0f);
            if (vacuum != null)
            {
                float x = House.VacuumAt(t, out float speed), most = Mathf.PI / House.VacuumEvery * (House.VacuumFrom - House.VacuumTo);
                vacuum.localPosition = new Vector3(x, 0f, Plan.Vacuum.At.z);
                vacuum.localRotation = Quaternion.Euler(0f, 90f * Mathf.Clamp(speed / most * 1.3f, -1f, 1f), 0f);
                Standing(vacuum.localPosition, 0.56f);
            }
            if (roller != null)
            {
                roller.localPosition = new Vector3(s.Roller, 0f, Plan.Roller.At.z);
                roller.localRotation = Quaternion.Euler(0f, s.Roller * 95f, 0f);
                Standing(roller.localPosition, 0.36f);
            }
            if (shelf != null)
            {
                // Over its bottom edge.
                var b = Plan.Shelf;
                Quaternion stands = Quaternion.Euler(0f, b.Turn, 0f), leans = Quaternion.AngleAxis(s.Toppled * Mathf.Rad2Deg, stands * Vector3.right) * stands;
                Vector3 edge = b.Home - Vector3.up * b.Half.y + stands * Vector3.forward * b.Half.z;
                shelf.localPosition = edge - leans * Vector3.forward * b.Half.z;
                shelf.localRotation = leans;
            }
            for (int i = 0; i < cushions.Length; i++)
            {
                var c = s.Pillows[i];
                var at = cushions[i];
                bool on = c.Is != Cushion.Is.Gone;
                if (at.gameObject.activeSelf != on) at.gameObject.SetActive(on);
                if (!on) continue;
                switch (c.Is)
                {
                    case Cushion.Is.Held:
                        if (c.By < 0) break;
                        at.localPosition = kids[c.By].ArmAt; at.localRotation = kids[c.By].ArmTurn;
                        break;
                    case Cushion.Is.Flying:
                        Quaternion spin = Quaternion.Euler(20f, c.Turn, c.For * 220f);
                        at.localPosition = c.At - spin * Vector3.up * (LavaSim.CushionThick / 2f); at.localRotation = spin;
                        break;
                    case Cushion.Is.Afloat:
                        float burnt = Mathf.InverseLerp(Rules.CushionLasts - 2.5f, Rules.CushionLasts, c.For);
                        at.localPosition = c.At - Vector3.up * (LavaSim.CushionThick + 0.05f * burnt); at.localRotation = Quaternion.Euler(2f * Mathf.Sin(t * 1.6f + i), c.Turn, 2f * Mathf.Sin(t * 1.3f + i));
                        Standing(at.localPosition + Vector3.up * 0.05f, 0.35f);
                        if (s.Pace > 0f && Random.value < burnt * 0.5f) Fx.Ember(root, c.At + new Vector3(Random.Range(-0.3f, 0.3f), 0f, Random.Range(-0.3f, 0.3f)), Hot, 0.2f, 0.5f, Vector3.up * 1.2f, -1f);
                        break;
                    default: at.localPosition = c.At; at.localRotation = Quaternion.Euler(0f, c.Turn, 0f); break;
                }
            }
            for (; n < things.Length; n++) things[n] = Vector4.zero;
        }

        /// <summary>Lava, stoves and geysers.</summary>
        void Shine(LavaState s, float dt)
        {
            float t = s.Time, clock = Time.time;
            float Flicker(float seed) => 0.92f + 0.16f * Mathf.PerlinNoise(clock * 1.7f, seed);
            var glows = new Vector3(Mathf.SmoothStep(0f, 1f, (t - 0.5f) / 2.6f) * Flicker(0.3f), Flicker(4.1f), Flicker(8.7f));
            for (int p = 0; p < 2; p++)
            {
                var r = s.Kids[p];
                bool up = r.Doing != Doing.Ground && r.Doing != Doing.Mantle && r.Doing != Doing.Safe;
                air[p] = Mathf.MoveTowards(air[p], up ? 1f : 0f, dt * 9f);
                feet[p] = new Vector4(r.At.x, r.At.y, r.At.z, air[p]);
            }
            for (int i = 0; i < spouts.Length; i++)
            {
                var g = Plan.Geysers[i];
                float state = g.State(t), high = state < 1f ? 0f : Mathf.SmoothStep(0f, 1f, (state - 1f) / 0.18f) * Mathf.SmoothStep(0f, 1f, (2f - state) / 0.25f);
                geysers[i] = new Vector4(g.At.x, g.At.y, g.At.z, state);
                bool on = high > 0.02f;
                if (spouts[i].gameObject.activeSelf != on) spouts[i].gameObject.SetActive(on);
                if (on) spouts[i].localScale = new Vector3(0.8f + 0.3f * high, high, 0.8f + 0.3f * high);
                if (on && dt > 0f && Random.value < dt * 60f)
                    Fx.Ember(root, g.At + Vector3.up * (Rules.GeyserHigh * high), Color.Lerp(Hot, Gold, Random.value), Random.Range(0.12f, 0.34f), 0.8f, new Vector3(Random.Range(-1.8f, 1.8f), Random.Range(0.5f, 2.6f), Random.Range(-1.8f, 1.8f)), 9f);
            }
            for (int i = 0; i < stoveHot.Length; i++)
            {
                float heat = House.Burning(i, t);
                rooms.Stove(i, heat, Flicker(12f + i));
                bool hot = heat >= 2f;
                if (hot && !stoveHot[i] && dt > 0f) Near(s, Plan.Burners[i].At, Sound.Ignite, 0.35f, 1.3f);
                stoveHot[i] = hot;
                if (hot && dt > 0f && Random.value < dt * 14f)
                    Fx.Ember(root, Plan.Burners[i].At + new Vector3(Random.Range(-0.24f, 0.24f), Plan.Burners[i].Half.y + 0.02f, Random.Range(-0.24f, 0.24f)), Hot, 0.12f, 0.45f, Vector3.up * 0.9f, -1.5f);
            }
            LavaLook.Now(t, glows, feet, teams, geysers, things);
        }

        // ---------------------------------------------------------------- the cameras

        static float Ease(float now, float to, float speed, float dt) => Mathf.Lerp(now, to, 1f - Mathf.Exp(-speed * dt));

        /// <summary>How far one can go from here that way before there's a wall.</summary>
        float Clear(Vector3 from, Vector3 way, float most)
        {
            const float body = 0.2f;
            float d = 0f;
            for (int i = 0; i < 32 && d < most; i++)
            {
                float room = most;
                Vector3 p = from + way * d;
                foreach (var s in inTheWay)
                {
                    // Quick no for what's far off.
                    if (Mathf.Abs(p.x - s.At.x) - s.Half.x - s.Half.z > room || Mathf.Abs(p.z - s.At.z) - s.Half.x - s.Half.z > room || Mathf.Abs(p.y - s.At.y) - s.Half.y > room) continue;
                    room = Mathf.Min(room, s.Distance(p, out _) - body);
                }
                if (room < 0.01f) break;
                d += Mathf.Max(room, 0.03f);
            }
            return Mathf.Min(d, most);
        }

        void Follow(LavaState s, int p, float dt)
        {
            var e = eyes[p];
            var r = s.Kids[p];
            var part = GameManager.ViewportFor(p);
            bool narrow = part.HasValue && part.Value.width < 0.9f;
            Vector3 at = r.At + Vector3.up * (r.Doing == Doing.Hang ? 1.0f : 1.1f);
            if (!e.Set || (at - e.Focus).sqrMagnitude > 36f) { e.Focus = at; e.Set = true; }
            // Along with them at once; up and down only gently, so a jump looks like one.
            e.Focus.x = Ease(e.Focus.x, at.x, 18f, dt);
            e.Focus.z = Ease(e.Focus.z, at.z, 18f, dt);
            float lag = Mathf.Clamp(Ease(e.Focus.y, at.y, r.Doing == Doing.Air && r.Vel.y > 0f ? 3f : 7f, dt) - at.y, -1.1f, 1.2f);
            e.Focus.y = at.y + lag;
            float flat = new Vector2(r.Vel.x, r.Vel.z).magnitude;
            e.Fast = Ease(e.Fast, r.Doing == Doing.Rail ? 1f : Mathf.Clamp01((flat - 5.8f) / 4f), 4f, dt);

            bool safe = r.Doing == Doing.Safe;
            float down = safe ? 4f : Mathf.Clamp(19f - r.Pitch * 0.9f, -12f, 62f), far = (safe ? 2.7f : narrow ? 5.1f : 4.7f) + 0.8f * e.Fast;
            Vector3 focus = new Vector3(at.x, e.Focus.y, at.z); // whoever is next to a wall has it between them and a camera that lags behind
            // With a wall right behind them it goes up it, and looks down on them.
            float best = -1f, steep = 0f;
            for (int i = 0; i < 4 && !safe; i++)
            {
                float more = i * 13f, room = Clear(focus, Quaternion.Euler(Mathf.Min(down + more, 70f), r.Yaw, 0f) * Vector3.back, far) - i * 0.3f;
                if (room > best + 0.05f) { best = room; steep = more; }
            }
            e.Steep = Ease(e.Steep, steep, 5f, dt);
            Vector3 back = Quaternion.Euler(Mathf.Min(down + e.Steep, 70f), r.Yaw, 0f) * Vector3.back;
            float clear = Clear(focus, back, far);
            e.Far = clear < e.Far ? clear : Ease(e.Far, clear, 3.5f, dt);
            Vector3 from = focus + back * e.Far;
            Vector3 ahead = Quaternion.Euler(0f, r.Yaw, 0f) * Vector3.forward, to = e.Focus + Vector3.up * 0.3f + ahead * 0.8f;
            var t = e.Cam.transform;
            t.position = from;
            t.rotation = Quaternion.LookRotation(to - from);
            e.Cam.fieldOfView = (narrow ? 66f : 58f) + 9f * e.Fast;
            e.Post.Rush = 0.5f * e.Fast;
        }

        // ---------------------------------------------------------------- small things

        void Little(LavaState s, int p, float dt)
        {
            if (dt <= 0f) return;
            var r = s.Kids[p];
            float flat = new Vector2(r.Vel.x, r.Vel.z).magnitude;
            if (r.Doing == Doing.Ground && flat > 1f && !r.Rolls && Mathf.Floor(r.Stride * 2f) != Mathf.Floor(steps[p] * 2f)) Say(s, p, Sound.Land, 0.05f, 1.5f + 0.1f * (Mathf.Floor(r.Stride * 2f) % 2f));
            steps[p] = r.Stride;
            if (r.Doing == Doing.Rail || r.Rolls && Mathf.Abs(r.Vel.x) > 1.5f) Fx.Sparks(root, r.At, Gold, 1, 2.2f, 0.09f, 0.3f);

            // Flecks of fire that rise from the lava round them.
            if (!GameManager.ViewportFor(p).HasValue || (fleck[p] -= dt) > 0f) return;
            fleck[p] = 0.05f;
            Vector2 round = Random.insideUnitCircle * 7f;
            Vector3 at = r.At + new Vector3(round.x, 0.4f, round.y) + Quaternion.Euler(0f, r.Yaw, 0f) * Vector3.forward * 3f;
            at.y = House.LavaAt(at);
            if (s.Time < House.MeltsAt(at)) return;
            foreach (var room in House.Rooms)
            {
                if (!room.Holds(at + Vector3.up * 0.3f)) continue;
                Fx.Ember(root, at, Color.Lerp(Hot, Gold, Random.value * 0.6f), Random.Range(0.03f, 0.085f), 2.2f, new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.5f, 1.3f), Random.Range(-0.3f, 0.3f)), -0.35f);
                break;
            }
            if (p == Mathf.Max(0, GameManager.LocalPlayer) && (simmer -= 0.05f) <= 0f) // it blubbers
            {
                simmer = Random.Range(0.35f, 1.1f);
                Sfx.PlayLocal(Sound.Splash, Random.Range(0.03f, 0.07f), Random.Range(0.32f, 0.5f));
            }
        }

        /// <summary>A sound that one of them makes. Both machines draw the race, so each makes its own.</summary>
        static void Say(LavaState s, int who, Sound sound, float volume, float pitch = 1f) => Near(s, s.Kids[who].At, sound, volume, pitch);

        /// <summary>A sound somewhere in the house: quieter from further off.</summary>
        static void Near(LavaState s, Vector3 at, Sound sound, float volume, float pitch = 1f)
        {
            int me = GameManager.LocalPlayer;
            float far = me >= 0 ? (s.Kids[me].At - at).magnitude : Mathf.Min((s.Kids[0].At - at).magnitude, (s.Kids[1].At - at).magnitude);
            volume *= Mathf.Clamp(1.1f - far / 16f, 0.06f, 1f);
            if (volume > 0.01f) Sfx.PlayLocal(sound, volume, pitch);
        }

        void Puff(Vector3 at, int many, float size, float speed, Color c)
        {
            for (int i = 0; i < many; i++)
            {
                float a = (i + Random.value) / many * Mathf.PI * 2f;
                Fx.Smoke(root, at + Vector3.up * 0.05f, c, size * 0.4f, size, 0.5f, new Vector3(Mathf.Cos(a), 0.35f, Mathf.Sin(a)) * speed, 3f);
            }
        }

        /// <summary>A splash of lava.</summary>
        void Spatter(Vector3 at, int many, float speed)
        {
            for (int i = 0; i < many; i++)
            {
                Vector2 d = Random.insideUnitCircle;
                Fx.Ember(root, at, Color.Lerp(Hot, Gold, Random.value), Random.Range(0.10f, 0.32f), 0.75f, new Vector3(d.x * speed * 0.6f, Random.Range(0.4f, 1f) * speed, d.y * speed * 0.6f), 11f);
            }
        }

        void Feathers(Vector3 at)
        {
            for (int i = 0; i < 12; i++) Fx.Mote(root, at, new Color(0.97f, 0.95f, 0.9f), new Vector3(0.09f, 0.012f, 0.03f), Random.insideUnitSphere * 1.6f + Vector3.up * 0.7f, Random.Range(0.8f, 1.5f), 240f);
        }

        void React(LavaState s, Moment m)
        {
            Vector3 at = m.At;
            var cam = eyes[m.Who].Cam;
            var dust = new Color(0.85f, 0.78f, 0.7f, 0.4f);
            switch (m.Kind)
            {
                case Happening.Jump: Say(s, m.Who, Sound.Jump, 0.3f); break;
                case Happening.Land: Say(s, m.Who, Sound.Land, Mathf.Clamp(m.Much * 0.045f, 0.1f, 0.6f)); if (m.Much > 5f) Puff(at, 6, 0.45f, 1.3f, dust); break;
                case Happening.Flop: Say(s, m.Who, Sound.Land, Mathf.Clamp(m.Much * 0.05f, 0.12f, 0.6f), 0.7f); Puff(at, 7, 0.5f, 1.2f, dust); break;
                case Happening.Bounce: Say(s, m.Who, Sound.Spring, 0.55f); Puff(at, 6, 0.5f, 1.8f, dust); break;
                case Happening.Bump: Say(s, m.Who, Sound.Bump, Mathf.Clamp(m.Much * 0.06f, 0.1f, 0.5f)); break;
                case Happening.Mantle: Say(s, m.Who, Sound.Jump, 0.22f, 0.8f); break;
                case Happening.Grab: Say(s, m.Who, Sound.Creak, 0.35f, 1.5f); break;
                case Happening.LetGo: Say(s, m.Who, Sound.Dash, 0.35f, 1.25f); break;
                case Happening.Rail: Say(s, m.Who, Sound.Dash, 0.5f, 0.75f); break;
                case Happening.Launch: Say(s, m.Who, Sound.Dash, 0.5f, 1.2f); break;
                case Happening.Burn:
                    Say(s, m.Who, Sound.Sizzle, 0.9f);
                    Say(s, m.Who, Sound.Ignite, 0.7f, 1.1f);
                    Say(s, m.Who, Sound.Hurt, 0.55f, 1.25f);
                    Spatter(at, m.Much >= 1f ? 26 : 12, 5f);
                    Puff(at + Vector3.up * 0.2f, 7, 0.8f, 1.6f, Ash);
                    Fx.Shake(cam, 0.35f);
                    break;
                case Happening.Back: Say(s, m.Who, Sound.Land, 0.35f); Puff(at, 7, 0.5f, 1.4f, dust); break;
                case Happening.Toast:
                    Say(s, m.Who, Sound.Spring, 0.6f, 1.25f);
                    Say(s, m.Who, Sound.Ding, 0.5f, 1.4f);
                    for (int i = 0; i < 2; i++) Fx.Mote(root, at + Vector3.up * 0.2f, new Color(0.72f, 0.45f, 0.18f), new Vector3(0.2f, 0.2f, 0.035f), new Vector3(i - 0.5f, 5f, 0.4f), 0.9f, 360f);
                    break;
                case Happening.Key: Near(s, at, Sound.Ding, 0.4f, 0.5f * Mathf.Pow(2f, Scale(m.Much) / 12f)); break;
                case Happening.Tips: Near(s, at, Sound.Creak, 0.9f, 0.7f); break;
                case Happening.Crash:
                    Near(s, at, Sound.Collapse, 0.9f, 1.15f);
                    for (int i = 0; i < 5; i++) Puff(at + new Vector3(-1.3f + 0.65f * i, -0.2f, 0f), 5, 0.9f, 1.7f, dust);
                    Spatter(at + Vector3.down * 0.2f, 24, 4.5f);
                    for (int p = 0; p < 2; p++) if ((s.Kids[p].At - at).sqrMagnitude < 64f) Fx.Shake(eyes[p].Cam, 0.4f);
                    break;
                case Happening.Safe:
                    Sfx.PlayLocal(Sound.Cheer, 0.8f);
                    Say(s, m.Who, Sound.Spring, 0.5f, 0.8f);
                    for (int i = 0; i < 46; i++) Fx.Mote(root, at + Vector3.up * 1.4f, Toys[i % Toys.Length], new Vector3(0.07f, 0.012f, 0.05f), new Vector3(Random.Range(-2.4f, 3.4f), Random.Range(1f, 4.6f), Random.Range(-2.6f, 2.6f)), Random.Range(1.4f, 2.4f), 400f);
                    break;
                case Happening.Shove: Say(s, m.Who, Sound.Shove, 0.7f); break;
                case Happening.Miss: Say(s, m.Who, Sound.Dash, 0.3f, 1.5f); break;
                case Happening.Throw: Say(s, m.Who, Sound.Dash, 0.45f, 1.1f); break;
                case Happening.Hit: Say(s, m.Who, Sound.Shove, 0.75f, 0.75f); Feathers(at); Fx.Shake(cam, 0.2f); break;
                case Happening.Pick: Say(s, m.Who, Sound.Pickup, 0.4f); break;
                case Happening.Splash: Near(s, at, Sound.Splash, 0.4f, 0.7f); Near(s, at, Sound.Sizzle, 0.35f, 1.2f); Spatter(at, 9, 3f); break;
                case Happening.Burnt: Near(s, at, Sound.Ignite, 0.4f, 1.3f); Puff(at, 5, 0.6f, 0.8f, Ash); break;
                case Happening.Stomp: Say(s, m.Who, Sound.Stomp, 0.6f, 1.2f); Puff(at, 5, 0.4f, 1.2f, dust); break;
                case Happening.Spout: Near(s, at, Sound.Splash, 0.7f, 0.55f); Near(s, at, Sound.Sizzle, 0.45f, 0.8f); Spatter(at, 16, 7f); break;
                case Happening.Out: Say(s, m.Who, Sound.Beep, 0.7f, 0.7f); break;
            }
        }

        /// <summary>Which note a piano key gives: white ones only, so that whoever runs over it sounds all right.</summary>
        static float Scale(float key)
        {
            int k = (int)key;
            return k / 7 * 12 + (k % 7) * 2 - (k % 7 > 2 ? 1 : 0);
        }
    }
}
