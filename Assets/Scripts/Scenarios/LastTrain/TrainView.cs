using Train.Sim;
using UnityEngine;

namespace Train
{
    /// <summary>
    /// Everything on screen but the HUD, drawn from a TrainState: the train, the desert and both gunslingers are models from Blender
    /// (see TrainLook), smoke, sparks and dust are added here. While they plan, each has a camera of their own; what happens then is
    /// shown to both by one beside the train.
    /// </summary>
    public sealed class TrainView
    {
        static readonly Color Sand = new Color(0.86f, 0.66f, 0.46f, 0.42f), Grain = new Color(0.90f, 0.72f, 0.50f), Splinter = new Color(0.62f, 0.44f, 0.28f), Powder = new Color(0.93f, 0.88f, 0.82f, 0.55f),
            Soot = new Color(0.20f, 0.16f, 0.17f, 0.42f), Fire = new Color(1f, 0.74f, 0.34f), Blood = new Color(0.50f, 0.06f, 0.05f);
        /// <summary>The air over the roof: slower than the train, or nobody could stand there.</summary>
        static readonly Vector3 Wind = new Vector3(0f, 0f, -6.5f), Slipstream = new Vector3(0f, 0.4f, -8f);
        const float Nowhere = 99999f;

        readonly struct Rolling { public readonly Transform What; public readonly float Radius; public Rolling(Transform what, float radius) { What = what; Radius = radius; } }

        /// <summary>A mountain across the track, and the ropes that warn of it.</summary>
        sealed class Ridge { public Transform Rock, Ropes; public float At = -Nowhere; }

        readonly Transform root;
        readonly Transform[] grounds = new Transform[TrainLand.Grounds], tracks = new Transform[TrainLand.Tracks], near = new Transform[TrainLand.Near.Length], far = new Transform[TrainLand.Far.Length],
            cars = new Transform[Rules.Carriages], rods = new Transform[2], weeds = new Transform[3];
        readonly Rolling[] wheels = new Rolling[Rules.Carriages * 4 + 8];
        readonly Transform engine, chain;
        readonly Ridge[] ridges = { new Ridge(), new Ridge() };
        readonly TrainPose[] poses = { new TrainPose(), new TrainPose() };
        readonly TrainPerson[] people = new TrainPerson[2];
        readonly Stand[] stands = new Stand[2];
        readonly Vector3[] bodies = new Vector3[2];
        readonly Vector4[] shapes = new Vector4[24];
        readonly float[] won = { -1f, -1f };
        readonly TrainEye[] eyes = { new TrainEye(0), new TrainEye(1) };
        readonly TrainFilm film = new TrainFilm();
        readonly Camera[] cameras = new Camera[2];
        readonly PlayerView[] views = new PlayerView[2];
        readonly Camera both;
        readonly PostFx lens;
        readonly TrainAudio audio;
        readonly TrainHud hud;
        int heard, ridge, ridgeTurn = -1;
        float ride, clock, loose = -1f, puffs, motes, slides, dark;
        Vector4 flare;
        bool filming, started;

        public TrainView(Transform root)
        {
            this.root = root;
            // For what isn't drawn by Last Train's own shaders: smoke, sparks, dust.
            Make.Atmosphere(new Color(0.62f, 0.52f, 0.62f), new Color(0.66f, 0.50f, 0.42f), new Color(0.42f, 0.28f, 0.20f), Color.black, 0f);
            Make.Sun(root, new Color(1f, 0.80f, 0.56f), 1f, Quaternion.LookRotation(-TrainLook.Sun).eulerAngles).shadows = LightShadows.None;

            TrainLook.Shape("Sky", root, TrainLook.Dome(1900f), TrainLook.Sky());
            TrainLook.Shape("Beyond", root, TrainLook.Sheet(2400f), TrainLook.Solid("Sand", TrainLook.Goes.Land)).transform.localPosition = new Vector3(0f, TrainLine.Rail - 1.6f, 0f);
            for (int i = 0; i < grounds.Length; i++) grounds[i] = TrainLook.Add("Desert", root, TrainLook.Goes.Land);
            for (int i = 0; i < tracks.Length; i++) tracks[i] = TrainLook.Add("Track", root, TrainLook.Goes.Land);
            for (int i = 0; i < near.Length; i++) near[i] = Plant(TrainLand.Near[i]);
            for (int i = 0; i < far.Length; i++) far[i] = Plant(TrainLand.Far[i]);
            for (int i = 0; i < weeds.Length; i++) weeds[i] = TrainLook.Add("Weed", root, TrainLook.Goes.Self);
            foreach (var r in ridges) { r.Rock = TrainLook.Add("Ridge", root, TrainLook.Goes.Land); r.Ropes = TrainLook.Add("Telltale", root, TrainLook.Goes.Land); }

            int w = 0;
            for (int c = 0; c < cars.Length; c++)
            {
                cars[c] = TrainLook.Add(TrainLine.Names[c], root, TrainLook.Goes.Train);
                for (int n = 0; n < 4; n++) wheels[w++] = Wheel("Wheels", cars[c], TrainLand.Axle(c, n), TrainLand.Small, 1f);
            }
            engine = TrainLook.Add("Engine", root, TrainLook.Goes.Train);
            engine.localPosition = new Vector3(0f, 0f, TrainLine.EngineAt);
            foreach (float z in TrainLand.Tender) wheels[w++] = Wheel("Wheels", engine, z, TrainLand.Small, 1f);
            foreach (float z in TrainLand.Leads) wheels[w++] = Wheel("Wheels", engine, z, TrainLand.Lead, TrainLand.Lead / TrainLand.Small);
            foreach (float z in TrainLand.Drivers) wheels[w++] = Wheel("BigWheel", engine, z, TrainLand.Big, 1f);
            for (int i = 0; i < 2; i++) rods[i] = TrainLook.Add("Rod", engine, TrainLook.Goes.Train);
            chain = TrainLook.Add("Coupler", root, TrainLook.Goes.Train);
            chain.gameObject.SetActive(false);

            for (int i = 0; i < 2; i++)
            {
                people[i] = new TrainPerson(i, root);
                cameras[i] = NewCamera(Make.PlayerName(i) + "'s camera");
                (views[i] = cameras[i].gameObject.AddComponent<PlayerView>()).Player = i;
            }
            both = NewCamera("Camera beside the train");
            both.enabled = false;
            both.depth = 1f;
            lens = both.GetComponent<PostFx>();
            audio = new TrainAudio(root.gameObject);
            hud = new TrainHud();
        }

        Transform Plant(in TrainLand.Prop p)
        {
            var t = TrainLook.Add(p.Name, root, TrainLook.Goes.Land);
            t.localRotation = Quaternion.Euler(0f, p.Turn, 0f);
            t.localScale = Vector3.one * p.Size;
            return t;
        }

        static Rolling Wheel(string name, Transform on, float z, float radius, float size)
        {
            var t = TrainLook.Add(name, on, TrainLook.Goes.Self);
            t.localPosition = new Vector3(0f, TrainLine.Rail + radius, z);
            t.localScale = Vector3.one * size;
            return new Rolling(t, radius);
        }

        static bool Linear => QualitySettings.activeColorSpace == ColorSpace.Linear;

        Camera NewCamera(string name)
        {
            var cam = Make.Cam(root, name, new Color(0.80f, 0.55f, 0.48f));
            cam.nearClipPlane = 0.12f;
            cam.farClipPlane = 2300f;
            cam.GetComponent<PostFx>().Set(Linear ? 0.35f : 0.20f, Linear ? 1f : 0.98f, 0.30f, 1.08f, 0.16f);
            return cam;
        }

        // ---------------------------------------------------------------- every frame

        public void Update(TrainState s, float dt)
        {
            // The train goes on, whatever the two do.
            clock += dt;
            ride += dt * TrainLine.Speed;
            float moving = s.Pace > 0f ? dt : 0f;
            if (loose >= 0f) loose += dt;
            float behind = TrainLine.Behind(loose);
            for (int i = 0; i < 2; i++) stands[i] = TrainLine.Stand(s, i, behind);
            for (int i = 0; i < 2; i++)
            {
                bool alone = s.Outcome == i + 1 && s.Over > 0.9f;
                won[i] = alone ? Mathf.Max(0f, won[i]) + dt : -1f;
                poses[i].Build(i, s, stands[i], stands[1 - i], won[i]);
                bodies[i] = poses[i].From[(int)Bone.Chest];
            }
            started = true;

            // Too much at once: this screen has only just come to look, so what it missed stays missed.
            if (s.MomentCount - heard > TrainSim.Kept / 2) { heard = s.MomentCount; if (s.Carriage > 0) loose = 60f; }
            while (heard < s.MomentCount)
            {
                var m = s.Moments[heard++ % TrainSim.Kept];
                React(s, m);
                audio.React(s, m);
                hud.React(s, m);
            }

            for (int i = 0; i < 2; i++) people[i].Update(poses[i], s.HeartsNow(i) >= Rules.Hearts, Wind, dt);
            Pass(s, behind, dt);
            Trail(s, dt);
            Shoot(s, dt);
            audio.Update(s, dark, dt);
        }

        /// <summary>Everything that goes by, and everything that rolls.</summary>
        void Pass(TrainState s, float behind, float dt)
        {
            float slip = TrainLand.Slip(ride);
            for (int i = 0; i < grounds.Length; i++) grounds[i].localPosition = new Vector3(0f, TrainLine.Rail, TrainLand.GroundFrom + i * TrainLand.Tile + slip);
            for (int i = 0; i < tracks.Length; i++) tracks[i].localPosition = new Vector3(0f, TrainLine.Rail, TrainLand.TrackFrom + i * TrainLand.Tile + slip);
            for (int i = 0; i < near.Length; i++)
            {
                near[i].localPosition = TrainLand.Where(TrainLand.Near[i], ride, out float size);
                near[i].localScale = Vector3.one * Mathf.Max(0.001f, size);
            }
            for (int i = 0; i < far.Length; i++) far[i].localPosition = TrainLand.WhereFar(TrainLand.Far[i], ride);
            for (int i = 0; i < weeds.Length; i++)
            {
                // They roll across, on their way to nowhere.
                float t = (clock * 0.11f + i * 0.37f) % 1f, a = clock * 7f + i * 2f;
                weeds[i].localPosition = new Vector3(Mathf.Lerp(26f, -34f, t) + i * 3f, TrainLine.Ground + 0.35f + 0.5f * Mathf.Abs(Mathf.Sin(a * 0.5f)), Mathf.Lerp(70f, -110f, t));
                weeds[i].localRotation = Quaternion.Euler(-a * 40f, 0f, a * 25f);
            }

            for (int c = 0; c < cars.Length; c++)
            {
                bool gone = c < s.Carriage && (c < s.Carriage - 1 || loose < 0f && s.Stage != Stage.Shift || behind < -230f);
                if (cars[c].gameObject.activeSelf == gone) cars[c].gameObject.SetActive(!gone);
                cars[c].localPosition = new Vector3(0f, 0f, TrainLine.Middle[c] + (c == s.Carriage - 1 ? behind : 0f));
            }
            foreach (var w in wheels) w.What.localRotation = Quaternion.Euler(TrainLand.Rolled(ride, w.Radius), 0f, 0f);
            for (int i = 0; i < 2; i++) rods[i].localPosition = TrainLand.Rod(i * 2 - 1, ride);
            bool cut = s.Carriage > 0 && loose > 0f;
            if (chain.gameObject.activeSelf != cut) chain.gameObject.SetActive(cut);
            if (cut)
            {
                chain.localPosition = new Vector3(0f, TrainLine.Rail + 0.85f, TrainLine.Middle[s.Carriage] - TrainLine.Long[s.Carriage] * 0.5f - 0.3f);
                chain.localRotation = Quaternion.Euler(28f + 9f * Mathf.Sin(clock * 6.1f), 0f, 14f * Mathf.Sin(clock * 4.7f));
            }

            // The mountain is where it has to be for the tunnel to come on its move.
            float until = s.UntilTunnel, half = TrainLine.TunnelLong * 0.5f;
            if (until < 500f && until > 0f)
            {
                float at = ride + until * TrainLine.Speed + half + TrainLine.Middle[s.Carriage];
                var now = ridges[ridge];
                if (ridgeTurn != s.Turn) { ridgeTurn = s.Turn; ridge = 1 - ridge; ridges[ridge].At = at; }
                else now.At = Mathf.Abs(at - now.At) < 3f ? at : Mathf.Lerp(now.At, at, 1f - Mathf.Exp(-14f * dt)); // quicker than thought: they both picked early
            }
            else if (until >= 500f && ridges[ridge].At - ride > 30f) ridges[ridge].At = -Nowhere; // nobody will be there to see it
            var under = new Vector2(Nowhere, Nowhere + 1f);
            foreach (var r in ridges)
            {
                float z = r.At - ride;
                bool there = z > -260f && z < 900f;
                if (r.Rock.gameObject.activeSelf != there) { r.Rock.gameObject.SetActive(there); r.Ropes.gameObject.SetActive(there); }
                if (!there) continue;
                r.Rock.localPosition = new Vector3(0f, TrainLine.Rail, z);
                r.Ropes.localPosition = new Vector3(0f, TrainLine.Rail, z - half - 9f);
                if (Mathf.Abs(z) < Mathf.Abs(under.x + half)) under = new Vector2(z - half, z + half);
            }
            dark = Mathf.MoveTowards(dark, under.x < TrainLine.Middle[s.Carriage] && under.y > TrainLine.Middle[s.Carriage] ? 1f : 0f, dt * 9f);

            // Everything a shadow needs to know about the two of them.
            for (int i = 0; i < 2; i++)
            {
                int n = i * 12;
                var p = poses[i];
                void Stick(Bone a, Bone b, bool whole, float thick) { shapes[n++] = Four(p.From[(int)a], thick); shapes[n++] = Four(whole ? p.To[(int)b] : p.From[(int)b], 0f); }
                Stick(Bone.Hips, Bone.Neck, false, 0.135f); Stick(Bone.Head, Bone.Head, true, 0.125f);
                Stick(Bone.LegL, Bone.LegL, true, 0.085f); Stick(Bone.ShinL, Bone.FootL, true, 0.06f);
                Stick(Bone.LegR, Bone.LegR, true, 0.085f); Stick(Bone.ShinR, Bone.FootR, true, 0.06f);
            }
            flare.w = Mathf.Max(0f, flare.w - dt * 7f);
            TrainLook.Set(clock, ride, filming, under, flare, shapes);
        }

        static Vector4 Four(Vector3 v, float w) => new Vector4(v.x, v.y, v.z, w);

        /// <summary>Smoke from the engine, and sand that blows past.</summary>
        void Trail(TrainState s, float dt)
        {
            if (dt <= 0f) return;
            var stack = new Vector3(0f, 0.15f, TrainLine.EngineAt + 12.03f);
            bool covered = false;
            foreach (var r in ridges) covered |= Mathf.Abs(r.At - ride - stack.z) < TrainLine.TunnelLong * 0.5f + 3f;
            for (puffs += dt * 13f; puffs > 1f; puffs -= 1f)
                if (!covered) Fx.Smoke(root, stack + Random.insideUnitSphere * 0.1f, Color.Lerp(Soot, Powder, Random.Range(0.1f, 0.5f)), 0.55f, Random.Range(3.4f, 5f), 2.6f, new Vector3(Random.Range(-0.7f, 0.2f), Random.Range(3.4f, 4.6f), -13f), 0.25f);
            for (motes += dt * 16f; motes > 1f; motes -= 1f)
                Fx.Mote(root, new Vector3(Random.Range(-7f, 4f), Random.Range(-1.5f, 3.2f), stands[0].At.z + Random.Range(6f, 16f)), Grain, new Vector3(0.012f, 0.012f, 0.10f) * Random.Range(0.7f, 1.6f), new Vector3(Random.Range(-0.6f, 0.3f), Random.Range(-0.3f, 0.3f), -TrainLine.Speed * 0.85f), 0.9f, 0f);
            // Boots that slide along the planks.
            for (int i = 0; i < 2; i++)
            {
                if (!s.Showing || s.HeartsNow(i) <= 0) continue;
                var b = s.Beats[s.Beat(out float t)];
                bool sliding = b.Move(i) == Move.Kick && b.Hurt(i) != Hurt.Shot && t > 0.34f && t < 0.85f || (b.Hurt(i) == Hurt.Kicked || b.Clash) && t > Rules.KickAt + 0.2f && t < 1.15f;
                if (!sliding) continue;
                for (slides += dt * 34f; slides > 1f; slides -= 1f) Fx.Smoke(root, stands[i].At + new Vector3(Random.Range(-0.2f, 0.2f), 0.05f, Random.Range(-0.3f, 0.3f)), Sand, 0.10f, 0.55f, 0.5f, Slipstream * 0.35f + Vector3.up * 0.4f, 2f);
            }
        }

        void Shoot(TrainState s, float dt)
        {
            bool now = s.Stage != Stage.Plan || s.Outcome != 0;
            if (now != filming)
            {
                filming = now;
                film.Cut();
                both.enabled = now;
                for (int i = 0; i < 2; i++) { views[i].enabled = !now; cameras[i].enabled = !now && GameManager.ViewportFor(i).HasValue; }
            }
            for (int i = 0; i < 2; i++)
            {
                // Before the first picture a camera doesn't know its shape yet.
                float aspect = GameManager.ViewportFor(i) is Rect r ? r.width * Screen.width / Mathf.Max(1f, r.height * Screen.height) : 1f;
                var e = eyes[i];
                e.Update(stands[i], stands[1 - i], clock, aspect, dt);
                Point(cameras[i], e.At, e.Look, e.Fov);
            }
            film.Update(s, stands, bodies, clock, (float)Screen.width / Mathf.Max(1, Screen.height), dt);
            Point(both, film.At, film.Look, film.Fov);
            lens.Fringe = 0.05f + 0.6f * dark;
        }

        static void Point(Camera cam, Vector3 at, Vector3 look, float fov)
        {
            cam.transform.localPosition = at;
            cam.transform.localRotation = Quaternion.LookRotation(look - at);
            cam.fieldOfView = fov;
        }

        // ---------------------------------------------------------------- things that happen

        void Shake(float amount) => Fx.Shake(both, amount);

        void Puff(Vector3 at, int count, float wide, Color c)
        {
            for (int k = 0; k < count; k++) Fx.Smoke(root, at + new Vector3(Random.Range(-0.2f, 0.2f), 0.05f, Random.Range(-0.2f, 0.2f)), c, 0.12f, wide, 0.6f, Slipstream * 0.35f + Random.insideUnitSphere * 0.6f, 2f);
        }

        void React(TrainState s, Moment m)
        {
            switch (m.Kind)
            {
                case Happening.Shot: Fired(s, m.Who); break;
                case Happening.Met:
                {
                    var at = Vector3.Lerp(poses[0].Muzzle, poses[1].Muzzle, 0.5f);
                    Fx.Sparks(root, at, Fire, 30, 6f, 0.07f, 0.5f);
                    Fx.Shockwave(root, at, new Color(1f, 0.92f, 0.70f, 0.4f), 0.05f, 0.7f, 0.2f);
                    flare = Four(at, 1.4f);
                    Shake(0.5f);
                    break;
                }
                case Happening.Load: Fx.Ember(root, poses[m.Who].GunAt + Vector3.up * 0.06f, Fire, 0.12f, 0.25f, Vector3.zero); break;
                case Happening.Land: Puff(stands[m.Who].At, 4, 0.6f, Sand); if (s.Stage == Stage.Shift) Shake(0.25f); break;
                case Happening.Step: case Happening.Hop: case Happening.Drop: Puff(stands[m.Who].At, 2, 0.45f, Sand); break;
                case Happening.Clash:
                {
                    var at = (stands[0].At + stands[1].At) * 0.5f + Vector3.up * 0.45f;
                    Puff(at, 7, 0.8f, Powder);
                    Fx.Burst(root, at, Splinter, 10, 3f, 0.02f, 0.5f, 9f);
                    Shake(0.7f);
                    break;
                }
                case Happening.Hurt: Harm(m.Who, (Hurt)m.What); break;
                case Happening.Tunnel: Shake(0.45f); break;
                case Happening.Uncouple:
                {
                    loose = 0f;
                    int old = Mathf.Max(0, s.Carriage - 1);
                    var at = new Vector3(0f, TrainLine.Rail + 0.95f, TrainLine.Middle[old] + TrainLine.Long[old] * 0.5f + 0.4f);
                    Fx.Sparks(root, at, Fire, 34, 6f, 0.10f, 0.8f);
                    for (int k = 0; k < 6; k++) Fx.Smoke(root, at, Powder, 0.3f, 1.6f, 0.9f, Slipstream * 0.4f + Random.insideUnitSphere, 1.5f);
                    Shake(0.55f);
                    break;
                }
            }
        }

        void Fired(TrainState s, int who)
        {
            Vector3 from = poses[who].Muzzle, way = poses[who].GunAim;
            var b = s.Beats[s.Beat(out _)];
            Vector3 to = b.Met ? Vector3.Lerp(from, poses[1 - who].Muzzle, 0.5f) : b.Hurt(1 - who) == Hurt.Shot ? bodies[1 - who] + Vector3.up * 0.1f : from + way * 60f;
            Fx.Tracer(root, from, to, new Color(1f, 0.90f, 0.62f), 0.022f, 0.10f);
            Fx.Ember(root, from + way * 0.06f, new Color(1f, 0.86f, 0.5f), 0.55f, 0.07f, Vector3.zero);
            Fx.Sparks(root, from, Fire, 7, 3.4f, 0.04f, 0.25f);
            for (int k = 0; k < 6; k++) Fx.Smoke(root, from + way * 0.08f * k, Powder, 0.08f, 0.55f, 0.8f, way * (2.6f - 0.3f * k) + Slipstream * 0.25f + Random.insideUnitSphere * 0.3f, 1.8f);
            flare = Four(from + way * 0.15f, 1f);
            Shake(0.4f);
        }

        void Harm(int who, Hurt how)
        {
            people[who].Hit();
            film.Punch(how == Hurt.Struck ? 0.4f : 1f);
            var at = bodies[who] + Vector3.up * 0.1f;
            if (how == Hurt.Shot) Fx.Burst(root, at, Blood, 7, 2.2f, 0.022f, 0.45f, 9f);
            else if (how == Hurt.Struck) { Fx.Burst(root, at + Vector3.up * 0.4f, Splinter, 14, 4f, 0.028f, 0.6f, 9f); Puff(at, 5, 0.8f, Sand); }
            else Puff(at, 6, 0.7f, Powder);
            Shake(how == Hurt.Struck ? 0.9f : 0.65f);
        }

        public void DrawHud(TrainState s) { if (started) hud.Draw(s, filming); }
    }
}
