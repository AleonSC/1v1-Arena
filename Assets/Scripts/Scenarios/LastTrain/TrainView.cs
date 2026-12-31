using Train.Sim;
using UnityEngine;

namespace Train
{
    /// <summary>
    /// Everything on screen but the HUD, drawn from a TrainState and printed like a show bill (see TrainReel): the train, the desert
    /// and both gunslingers are models from Blender (see TrainLook), smoke, splinters and dust are added here. While they plan, each
    /// has a camera of their own; what happens then is shown to both by one beside the train.
    /// </summary>
    public sealed partial class TrainView
    {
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
        readonly TrainReel[] own = new TrainReel[2];
        readonly TrainReel both;
        readonly TrainBits bits = new TrainBits();
        readonly TrainAudio audio;
        readonly TrainHud hud;
        int heard, ridge, ridgeTurn = -1;
        float ride, clock, loose = -1f, puffs, motes, slides, dark;
        Vector4 flare;
        bool filming, started;

        public TrainView(Transform root)
        {
            this.root = root;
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
                own[i] = new TrainReel(root, Make.PlayerName(i) + "'s camera", 0);
            }
            both = new TrainReel(root, "Camera beside the train", 1);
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

        public void Free() { extras?.Cut.Drop(); audio.LeaveIntro(); both.Free(); foreach (var o in own) o.Free(); }

        // ---------------------------------------------------------------- every frame

        public void Update(TrainState s, float dt)
        {
            if (Introducing(dt)) { heard = s.MomentCount; return; }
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
            bits.Update(dt);
            bits.Draw(root);
            Shoot(s, dt);
            audio.Update(s, dark, dt);
        }

        /// <summary>Everything that goes by, and everything that rolls.</summary>
        void Pass(TrainState s, float behind, float dt)
        {
            Land(ride);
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
            Roll(ride);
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

            Shapes();
            flare.w = Mathf.Max(0f, flare.w - dt * 7f);
            TrainLook.Set(clock, ride, filming, under, flare, shapes);
        }

        /// <summary>The desert, once they have ridden that far.</summary>
        void Land(float ridden)
        {
            float slip = TrainLand.Slip(ridden);
            for (int i = 0; i < grounds.Length; i++) grounds[i].localPosition = new Vector3(0f, TrainLine.Rail, TrainLand.GroundFrom + i * TrainLand.Tile + slip);
            for (int i = 0; i < tracks.Length; i++) tracks[i].localPosition = new Vector3(0f, TrainLine.Rail, TrainLand.TrackFrom + i * TrainLand.Tile + slip);
            for (int i = 0; i < near.Length; i++)
            {
                near[i].localPosition = TrainLand.Where(TrainLand.Near[i], ridden, out float size);
                near[i].localScale = Vector3.one * Mathf.Max(0.001f, size);
            }
            for (int i = 0; i < far.Length; i++) far[i].localPosition = TrainLand.WhereFar(TrainLand.Far[i], ridden);
        }

        void Roll(float ridden)
        {
            foreach (var w in wheels) w.What.localRotation = Quaternion.Euler(TrainLand.Rolled(ridden, w.Radius), 0f, 0f);
            for (int i = 0; i < 2; i++) rods[i].localPosition = TrainLand.Rod(i * 2 - 1, ridden);
        }

        /// <summary>Everything a shadow needs to know about the two of them.</summary>
        void Shapes()
        {
            for (int i = 0; i < 2; i++)
            {
                int n = i * 12;
                var p = poses[i];
                void Stick(Bone a, Bone b, bool whole, float thick) { shapes[n++] = Four(p.From[(int)a], thick); shapes[n++] = Four(whole ? p.To[(int)b] : p.From[(int)b], 0f); }
                Stick(Bone.Hips, Bone.Neck, false, 0.17f); Stick(Bone.Head, Bone.Head, true, 0.15f);
                Stick(Bone.LegL, Bone.LegL, true, 0.10f); Stick(Bone.ShinL, Bone.FootL, true, 0.08f);
                Stick(Bone.LegR, Bone.LegR, true, 0.10f); Stick(Bone.ShinR, Bone.FootR, true, 0.08f);
            }
        }

        static Vector4 Four(Vector3 v, float w) => new Vector4(v.x, v.y, v.z, w);

        /// <summary>Smoke from the engine, and sand that blows past.</summary>
        void Trail(TrainState s, float dt)
        {
            if (dt <= 0f) return;
            var stack = new Vector3(0f, 0.15f, TrainLine.EngineAt + 12.03f);
            bool covered = false;
            foreach (var r in ridges) covered |= Mathf.Abs(r.At - ride - stack.z) < TrainLine.TunnelLong * 0.5f + 3f;
            for (puffs += dt * 11f; puffs > 1f; puffs -= 1f)
                if (!covered) bits.Puff(stack + Random.insideUnitSphere * 0.1f, "Smoke", 0.7f, Random.Range(3.6f, 5.2f), 2.6f, new Vector3(Random.Range(-0.7f, 0.2f), Random.Range(3.4f, 4.6f), -13f), 0.25f);
            for (motes += dt * 7f; motes > 1f; motes -= 1f)
                bits.Mote(new Vector3(Random.Range(-7f, 4f), Random.Range(-1.5f, 3.2f), stands[0].At.z + Random.Range(6f, 16f)), "Streak", Random.Range(0.012f, 0.026f), new Vector3(Random.Range(-0.6f, 0.3f), Random.Range(-0.3f, 0.3f), -TrainLine.Speed * 0.85f), 0.9f);
            // Boots that slide along the planks.
            for (int i = 0; i < 2; i++)
            {
                if (!s.Showing || s.HeartsNow(i) <= 0) continue;
                var b = s.Beats[s.Beat(out float t)];
                bool sliding = b.Move(i) == Move.Kick && b.Hurt(i) != Hurt.Shot && t > 0.34f && t < 0.85f || (b.Hurt(i) == Hurt.Kicked || b.Clash) && t > Rules.KickAt + 0.2f && t < 1.15f;
                if (!sliding) continue;
                for (slides += dt * 26f; slides > 1f; slides -= 1f) bits.Puff(stands[i].At + new Vector3(Random.Range(-0.2f, 0.2f), 0.05f, Random.Range(-0.3f, 0.3f)), "Dust", 0.10f, 0.42f, 0.5f, Slipstream * 0.35f + Vector3.up * 0.4f, 2f);
            }
        }

        void Shoot(TrainState s, float dt)
        {
            bool now = s.Stage != Stage.Plan || s.Outcome != 0;
            if (now != filming) { filming = now; film.Cut(); }
            both.Show(now ? new Rect(0f, 0f, 1f, 1f) : (Rect?)null);
            for (int i = 0; i < 2; i++)
            {
                own[i].Show(now ? null : GameManager.ViewportFor(i));
                var e = eyes[i];
                e.Update(stands[i], stands[1 - i], clock, own[i].Wide, dt);
                own[i].Point(e.At, e.Look, e.Fov, e.Low, clock);
            }
            film.Update(s, stands, bodies, clock, both.Wide, dt);
            both.Point(film.At, film.Look, film.Fov, film.Low, clock);
        }

        // ---------------------------------------------------------------- things that happen

        void Shake(float amount) => Fx.Shake(both.World, amount);

        void Puff(Vector3 at, int count, float wide, string kind)
        {
            for (int k = 0; k < count; k++) bits.Puff(at + new Vector3(Random.Range(-0.2f, 0.2f), 0.05f, Random.Range(-0.2f, 0.2f)), kind, 0.10f, wide, 0.6f, Slipstream * 0.35f + Random.insideUnitSphere * 0.6f, 2f);
        }

        void React(TrainState s, Moment m)
        {
            switch (m.Kind)
            {
                case Happening.Shot: Fired(s, m.Who); break;
                case Happening.Met:
                {
                    var at = Vector3.Lerp(poses[0].Muzzle, poses[1].Muzzle, 0.5f);
                    bits.Star(at, film.At, 1.9f, 0.16f);
                    bits.Chips(at, "Fire", 16, 5f, 0.035f, 0.5f, 9f);
                    flare = Four(at, 1.4f);
                    Shake(0.5f);
                    break;
                }
                case Happening.Load: bits.Star(poses[m.Who].GunAt + Vector3.up * 0.06f, film.At, 0.26f, 0.2f); break;
                case Happening.Land: Puff(stands[m.Who].At, 4, 0.42f, "Dust"); if (s.Stage == Stage.Shift) Shake(0.25f); break;
                case Happening.Step: case Happening.Hop: case Happening.Drop: Puff(stands[m.Who].At, 2, 0.32f, "Dust"); break;
                case Happening.Clash:
                {
                    var at = (stands[0].At + stands[1].At) * 0.5f + Vector3.up * 0.45f;
                    Puff(at, 7, 0.6f, "Smoke");
                    bits.Chips(at, "Wood", 10, 3f, 0.045f, 0.5f, 9f);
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
                    bits.Star(at, film.At, 1.5f, 0.3f);
                    bits.Chips(at, "Fire", 24, 6f, 0.05f, 0.8f, 9f);
                    for (int k = 0; k < 6; k++) bits.Puff(at, "Smoke", 0.3f, 1.4f, 0.9f, Slipstream * 0.4f + Random.insideUnitSphere, 1.5f);
                    Shake(0.55f);
                    break;
                }
            }
        }

        void Fired(TrainState s, int who)
        {
            Vector3 from = poses[who].Muzzle, way = poses[who].GunAim;
            var b = s.Beats[s.Beat(out _)];
            Vector3 to = b.Met ? Vector3.Lerp(from, poses[1 - who].Muzzle, 0.5f) : b.Hurt(1 - who) == Hurt.Shot ? bodies[1 - who] + Vector3.up * 0.1f : from + way * 9f;
            bits.Dash(from + way * 0.3f, to, 0.055f, 0.14f);
            bits.Star(from + way * 0.16f, film.At, 0.95f, 0.13f);
            for (int k = 0; k < 3; k++) bits.Puff(from + way * (0.2f + 0.2f * k), "Smoke", 0.12f, 0.62f - 0.12f * k, 0.9f, way * (1.4f + 0.9f * k) + Slipstream * 0.25f + Random.insideUnitSphere * 0.4f, 1.8f);
            flare = Four(from + way * 0.15f, 1f);
            Shake(0.4f);
        }

        void Harm(int who, Hurt how)
        {
            people[who].Hit();
            film.Punch(how == Hurt.Struck ? 0.4f : 1f);
            var at = bodies[who] + Vector3.up * 0.1f;
            if (how == Hurt.Shot) bits.Chips(at, "Blood", 7, 2.2f, 0.035f, 0.45f, 9f);
            else if (how == Hurt.Struck) { bits.Chips(at + Vector3.up * 0.4f, "Wood", 14, 4f, 0.05f, 0.6f, 9f); Puff(at, 5, 0.6f, "Dust"); }
            else Puff(at, 6, 0.5f, "Smoke");
            Shake(how == Hurt.Struck ? 0.9f : 0.65f);
        }

        public void DrawHud(TrainState s) { if (started) hud.Draw(s, filming); }
    }
}
