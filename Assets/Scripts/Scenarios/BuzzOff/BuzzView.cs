using System.Collections.Generic;
using Buzz.Sim;
using UnityEngine;

namespace Buzz
{
    /// <summary>
    /// The picture, on every machine, from a Race. The maps and the light in them were made in Blender (Art/BuzzOff); this puts everything
    /// that moves where the race has it, keeps an eye behind each drone, and makes sparks fly.
    /// </summary>
    public sealed class BuzzView : Foresight.IPicture<Race>
    {
        static readonly int mood = Shader.PropertyToID("_BuzzMood"), eyeId = Shader.PropertyToID("_BuzzEye"), noseId = Shader.PropertyToID("_BuzzNose"), teamId = Shader.PropertyToID("_BuzzTeam"), ballId = Shader.PropertyToID("_BuzzBall");

        readonly BuzzDrone[] drones = new BuzzDrone[2];
        readonly BuzzCamera[] eyes = new BuzzCamera[2];
        readonly Map map;
        readonly Course course;
        readonly BuzzSetting setting;
        readonly HouseMoves inside; // the house's own; every other map has what is in Map.Movers
        readonly BuzzLook.Mover[] movers, hoops;
        readonly float[] moverS; // how far along the course each of them is, for the light on it
        readonly BuzzLook.Mover paw, arm;
        readonly float[] hoopU, taken, placeS;
        readonly BuzzFx fx;
        readonly Dictionary<string, List<Renderer>> house;
        readonly List<Renderer>[] parts;
        readonly bool[][] seen; // from each area, which parts
        readonly bool[] now;
        readonly Drone[] before = new Drone[2];
        readonly Vector3[] put = new Vector3[2], shown = new Vector3[2]; // how far it was moved when it was last set back, and where it was in the latest step
        readonly bool[] held = new bool[2];
        int latest; // step that the eyes know of
        readonly Vector4[] noses = new Vector4[2], glows = new Vector4[2], shades = new Vector4[10];
        readonly float pawU;
        float time, flicker = 1f, flickerTo = 1f;

        /// <summary>The players' colours, a little deeper: paint, not light.</summary>
        static Color Paint(int p) => Color.Lerp(Make.PlayerColors[p], p == 0 ? new Color(0.90f, 0.08f, 0.05f) : new Color(0.05f, 0.30f, 0.95f), 0.5f);

        public BuzzDrone Drone(int p) => drones[p];
        public BuzzCamera Eye(int p) => eyes[p];

        public BuzzView(Transform root, Map map, Solid walls, BuzzSetting setting)
        {
            this.map = map; course = map.Course; this.setting = setting;
            Make.Atmosphere(new Color(0.1f, 0.09f, 0.1f), new Color(0.1f, 0.08f, 0.08f), new Color(0.05f, 0.04f, 0.04f), Color.black, 0f); // only for what Unity lights itself, which is nothing much
            BuzzLook.Prepare(map);
            house = BuzzLook.House(root);
            var names = new List<string>(house.Keys);
            parts = new List<Renderer>[names.Count];
            for (int i = 0; i < parts.Length; i++) parts[i] = house[names[i]];
            now = new bool[parts.Length];
            for (int i = 0; i < now.Length; i++) now[i] = true;
            seen = new bool[map.Places.Length][];
            foreach (var w in BuzzLook.Lines("Seen"))
            {
                int area = System.Array.FindIndex(map.Places, q => q.Key == w[0]);
                if (area < 0) continue;
                var row = seen[area] = new bool[parts.Length];
                for (int i = 1; i < w.Length; i++) { int k = names.IndexOf(w[i]); if (k >= 0) row[k] = true; }
            }

            if (map is House) inside = new HouseMoves(root);
            movers = new BuzzLook.Mover[map.Movers.Length]; moverS = new float[movers.Length];
            for (int i = 0; i < movers.Length; i++)
            {
                if (map.Movers[i].Model != null) movers[i] = new BuzzLook.Mover(map.Movers[i].Model, root);
                moverS[i] = Nearest(map.Movers[i].At(0f));
            }
            paw = new BuzzLook.Mover(setting.Paw, root); arm = new BuzzLook.Mover(setting.Arm, root);
            pawU = BuzzLook.Along(map.Reach.S);
            hoops = new BuzzLook.Mover[course.Hoops]; hoopU = new float[hoops.Length]; taken = new float[hoops.Length];
            for (int i = 0; i < hoops.Length; i++)
            {
                hoops[i] = new BuzzLook.Mover("Hoop", root, new Color(1f, 0.74f, 0.22f));
                hoops[i].At.localPosition = course.Hoop(i, out var way);
                hoops[i].At.localRotation = Quaternion.LookRotation(way);
                hoops[i].At.localScale = Vector3.one * (Rules.HoopSize + 0.05f);
                hoopU[i] = BuzzLook.Along(course.HoopS(i));
                taken[i] = 1f;
            }
            // Where the twelve pictures of Shine.png were taken, in the order of the course
            var shot = new List<float>();
            foreach (var w in BuzzLook.Lines("Places")) shot.Add(course.Start(System.Array.FindIndex(map.Places, q => q.Key == w[0])) + BuzzLook.Number(w[1]));
            placeS = shot.ToArray();

            fx = new BuzzFx(root, map, setting);
            for (int p = 0; p < 2; p++)
            {
                drones[p] = new BuzzDrone(root, p, Paint(p));
                if (!GameManager.ViewportFor(p).HasValue) continue;
                eyes[p] = new BuzzCamera(root, p, course, walls, setting.Far);
                int me = p;
                eyes[p].Lens.Before = () => Look(me);
            }
        }

        /// <summary>The place on the course that is nearest to p.</summary>
        float Nearest(Vector3 p)
        {
            float best = float.MaxValue, at = 0f;
            for (float s = 0f; s < course.Length; s += 1f) { float m = (course.At(s) - p).sqrMagnitude; if (m < best) { best = m; at = s; } }
            return at;
        }

        public void Destroy() => fx.Destroy();

        public void Reset(Race race)
        {
            for (int p = 0; p < 2; p++) { before[p] = race.D[p]; shown[p] = race.D[p].Pos; held[p] = race.D[p].State == State.Held; drones[p].Reset(); eyes[p]?.Reset(); }
            latest = race.Tick;
            for (int i = 0; i < taken.Length; i++) taken[i] = 1f;
        }

        /// <summary>For every camera that draws: what is mirrored where it is, what can be seen from there, and never the drone it sits in.</summary>
        void Look(int p)
        {
            var eye = eyes[p];
            float s = Mathf.Repeat(eye.S, course.Length);
            int b = 0;
            while (b < placeS.Length && placeS[b] < s) b++;
            int a = (b + placeS.Length - 1) % placeS.Length; b %= placeS.Length;
            float from = placeS[a], to = placeS[b];
            float t = Mathf.Repeat(s - from, course.Length) / Mathf.Max(1f, Mathf.Repeat(to - from, course.Length));
            Shader.SetGlobalVector(eyeId, new Vector4(a, b, Mathf.SmoothStep(0f, 1f, t * 3f - 1f), BuzzLook.Along(s)));

            // A bend further on or back there may show more than where the eye is just now.
            bool[] here = seen[course.Area(s)], ahead = seen[course.Area(s + 6f)], behind = seen[course.Area(s - 3f)];
            for (int i = 0; i < parts.Length; i++)
            {
                bool on = here == null || here[i] || ahead != null && ahead[i] || behind != null && behind[i];
                if (on == now[i]) continue;
                now[i] = on;
                foreach (var r in parts[i]) r.forceRenderingOff = !on;
            }
            bool inside = eye.Goggles && (drones[p].At - eye.At).sqrMagnitude < 0.05f;
            drones[p].Show(!inside);
            drones[1 - p].Show(true);
        }

        // ---------------------------------------------------------------- the race goes on

        /// <summary>Call before every step of the race.</summary>
        public void Before(Race race) { before[0] = race.D[0]; before[1] = race.D[1]; }

        /// <summary>And after it.</summary>
        public void Step(Race race) { for (int p = 0; p < 2; p++) { eyes[p]?.Step(race.D[p].Pos); put[p] = race.D[p].Pos - before[p].Pos; } }

        /// <summary>Instead of those two, for whoever isn't the host: their race goes back and forth between two pictures.</summary>
        public void Follow(Race was, Race race)
        {
            int steps = race.Tick - latest; // the eyes fly after what was on screen, and only once
            for (int p = 0; p < 2; p++)
            {
                ref var d = ref race.D[p];
                before[p] = was.D[p];
                var at = d.Pos + drones[p].Off;
                if (d.State == State.Held && !held[p]) put[p] = at - shown[p];
                held[p] = d.State == State.Held; shown[p] = at;
                if (steps > 1) eyes[p]?.Step(before[p].Pos + drones[p].Off);
                if (steps > 0) eyes[p]?.Step(at);
            }
            latest = Mathf.Max(latest, race.Tick);
        }

        // See Foresight.IPicture
        void Foresight.IPicture<Race>.Mark(Race a, Race b, float t) { for (int p = 0; p < 2; p++) drones[p].Mark(a.D[p], b.D[p], t); }
        void Foresight.IPicture<Race>.Settle(Race a, Race b, float t) { for (int p = 0; p < 2; p++) drones[p].Settle(a.D[p], b.D[p], t); }
        void Foresight.IPicture<Race>.Fade(float left) { foreach (var o in drones) o.Fade(left); }

        public void Happen(Race race, in Moment m)
        {
            ref var d = ref race.D[m.Who];
            var dust = map.Place(d.S).Dust;
            var eye = eyes[m.Who];
            switch (m.Kind)
            {
                case Happening.Crash: case Happening.Swat: fx.Crash(m.At, d.Vel, Paint(m.Who), dust); eye?.Shake(0.22f); break;
                case Happening.Back: eye?.Moved(put[m.Who]); fx.Sparks(m.At, Paint(m.Who), 12, 1.2f); break;
                case Happening.Scrape: fx.Crumbs(m.At, dust, Mathf.Clamp01(m.What / 6f)); eye?.Shake(0.012f * Mathf.Min(6f, m.What)); break;
                case Happening.Bump: fx.Sparks((race.D[0].Pos + race.D[1].Pos) / 2f, new Color(1f, 0.9f, 0.6f), 18, 2.2f); eyes[0]?.Shake(0.06f); eyes[1]?.Shake(0.06f); break;
                case Happening.Hoop:
                {
                    int h = Mathf.Clamp((int)m.What, 0, course.Hoops - 1);
                    taken[h] = 0f;
                    fx.Hooped(course.Hoop(h, out var way), way, Make.PlayerColors[m.Who]);
                    break;
                }
                case Happening.Drip: fx.Drops(m.At); eye?.Shake(0.05f); break;
                case Happening.Finish: fx.Confetti(d.Pos); break;
                case Happening.Lap: fx.Sparks(m.At, Make.PlayerColors[m.Who], 20, 2f); break;
            }
        }

        /// <summary>stage: 0 while the rules are read, 1 once it is about to begin, 2 once it has. t: how far from the step before to this one.</summary>
        public void Draw(Race race, float t, int stage, float dt)
        {
            time += dt;
            float at = Mathf.Max(0f, race.Tick - 1 + t) * Rules.Dt;
            fx.Begin(dt);
            Move(race, at, dt);

            for (int p = 0; p < 2; p++)
            {
                ref var d = ref race.D[p];
                var o = drones[p];
                o.Draw(before[p], d, t, time, dt);
                o.Ribbons(fx.Flat);
                bool ill = d.State == State.Tumbling || d.Fizz > 0f;
                var nose = o.Turn * Quaternion.Euler(4f, 0f, 0f) * Vector3.forward;
                noses[p] = new Vector4(nose.x, nose.y, nose.z, (ill ? 0.25f + 0.2f * Mathf.Sin(time * 60f) : 1f) * 1.05f * setting.Lamps);
                Color c = Make.PlayerColors[p].linear;
                float glow = 0.25f + 1.1f * o.Power;
                glows[p] = new Vector4(c.r, c.g, c.b, glow);
                shades[p] = new Vector4(o.At.x, o.At.y, o.At.z, 0.15f);
                var eye = eyes[p];
                if (eye == null || !eye.Goggles)
                {
                    // The headlights as seen from ahead, and what the rings throw into the air.
                    foreach (float side in lampsAt) fx.Glow(o.At + o.Held * new Vector3(side, 0.012f, 0.13f), 0.09f, new Color(1f, 0.92f, 0.78f), 0.55f);
                    fx.Glow(o.At - o.Held * Vector3.forward * 0.12f, 0.14f + 0.26f * Mathf.Max(0f, o.Power - 0.5f), Make.PlayerColors[p], 0.25f + 0.7f * Mathf.Max(0f, o.Power - 0.5f));
                }
            }
            Shader.SetGlobalVectorArray(noseId, noses);
            Shader.SetGlobalVectorArray(teamId, glows);
            Shader.SetGlobalVectorArray(ballId, shades);

            for (int p = 0; p < 2; p++) eyes[p]?.Draw(race.D[p], drones[p].At, drones[p].Turn, drones[p].Bank, stage, race.Winner == p, dt);
            fx.Guide(race, stage > 0 && race.Winner < 0);
            fx.End(dt);

            // The fire: never the same for long, never very different.
            if (Mathf.Abs(flicker - flickerTo) < 0.02f) flickerTo = Random.Range(0.80f, 1.18f);
            flicker = Mathf.MoveTowards(flicker, flickerTo, dt * 2.4f);
            Shader.SetGlobalVector(mood, new Vector4(flicker, time, setting.Haze, 1f));
        }

        static readonly float[] lampsAt = { -0.045f, 0.045f };

        /// <summary>Everything that the race moves, and the light on it.</summary>
        void Move(Race race, float t, float dt)
        {
            for (int i = 2; i < shades.Length; i++) shades[i] = new Vector4(0f, -99f, 0f, 0.01f);
            inside?.Move(t, dt, fx, shades);
            int shade = 2;
            for (int i = 0; i < movers.Length; i++)
            {
                var m = map.Movers[i];
                var at = m.At(t);
                var turn = m.TurnAt(t);
                if (movers[i] == null) { Wet(m, at, turn, dt); continue; }
                movers[i].At.localPosition = at; movers[i].At.localRotation = turn;
                moverS[i] = course.Near(at, moverS[i]);
                movers[i].Light(BuzzLook.Along(moverS[i]));
                if (m.Shade > 0f && shade < 7) shades[shade++] = new Vector4(at.x, at.y, at.z, m.Shade);
            }

            var reach = map.Reach;
            Vector3 hand = reach.Paw(race.Cat), far = hand - reach.Shoulder;
            var along = far.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(far) : Quaternion.identity;
            paw.At.localPosition = hand; paw.At.localRotation = along; paw.Light(pawU);
            arm.At.localPosition = reach.Shoulder; arm.At.localRotation = along; arm.At.localScale = new Vector3(1f, 1f, far.magnitude); arm.Light(pawU);
            shades[7] = new Vector4(hand.x, hand.y, hand.z, reach.Big);

            for (int i = 0; i < hoops.Length; i++)
            {
                taken[i] = Mathf.MoveTowards(taken[i], 1f, dt / Rules.HoopAgain);
                float back = taken[i] < 0.12f ? 2.2f : Mathf.Clamp01(taken[i] * 1.4f - 0.4f);
                hoops[i].Light(hoopU[i], back * (0.68f + 0.12f * Mathf.Sin(t * 5f + i)));
            }
        }

        /// <summary>What has no model: drops, and water from a hose.</summary>
        void Wet(Mover m, Vector3 at, Quaternion turn, float dt)
        {
            foreach (var s in m.Solid)
            {
                Vector3 a = at + turn * s.A, b = at + turn * s.B;
                if ((a - b).sqrMagnitude > 0.1f) fx.Spray(a, b, dt);
                else fx.Drop(a, s.Half.x);
            }
        }
    }
}
