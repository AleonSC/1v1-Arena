using System.Collections.Generic;
using Buzz.Sim;
using UnityEngine;

namespace Buzz
{
    /// <summary>
    /// The picture, on every machine, from a Race. The house and the light in it were made in Blender (Art/Buzz); this puts everything
    /// that moves where Sim/Things.cs has it, keeps an eye behind each drone, and makes sparks fly.
    /// </summary>
    public sealed class BuzzView : Foresight.IPicture<Race>
    {
        /// <summary>Where the twelve pictures of Shine.png were taken: PLACES in Art/Buzz/light.py, in the order of the course.</summary>
        static readonly (Area area, float into)[] places =
        {
            (Area.Presents, 6f), (Area.Tunnel, 4f), (Area.Couch, 10f), (Area.Clock, 14f), (Area.Heights, 18f), (Area.Mantel, 10f),
            (Area.Dollhouse, 9f), (Area.Wall, 10f), (Area.Cupboard, 7f), (Area.Counter, 16f), (Area.Duct, 14f), (Area.Tree, 16f),
        };
        const float Flying = 1f / 6f;

        static readonly int mood = Shader.PropertyToID("_BuzzMood"), eyeId = Shader.PropertyToID("_BuzzEye"), noseId = Shader.PropertyToID("_BuzzNose"), teamId = Shader.PropertyToID("_BuzzTeam"), ballId = Shader.PropertyToID("_BuzzBall");
        static readonly string[] trains = { "Engine", "Coal", "Gifts", "Bears" }, baubles = { "BaubleRed", "BaubleGold", "BaubleBlue" };

        readonly BuzzDrone[] drones = new BuzzDrone[2];
        readonly BuzzCamera[] eyes = new BuzzCamera[2];
        readonly BuzzLook.Mover[] cars = new BuzzLook.Mover[Things.Cars], toast = new BuzzLook.Mover[2], balls = new BuzzLook.Mover[Things.Baubles], hoops = new BuzzLook.Mover[Course.Hoops];
        readonly BuzzLook.Mover pendulum, wheel, paw, arm, fan;
        readonly float[] hoopU = new float[Course.Hoops], taken = new float[Course.Hoops], placeS = new float[places.Length];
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
        float clockU, toastU, fanU, dripU, pawU, time, flicker = 1f, flickerTo = 1f;
        readonly float[] ballU = new float[Things.Baubles];

        /// <summary>The players' colours, a little deeper: paint, not light.</summary>
        static Color Paint(int p) => Color.Lerp(Make.PlayerColors[p], p == 0 ? new Color(0.90f, 0.08f, 0.05f) : new Color(0.05f, 0.30f, 0.95f), 0.5f);

        public BuzzDrone Drone(int p) => drones[p];
        public BuzzCamera Eye(int p) => eyes[p];

        public BuzzView(Transform root, Solid walls)
        {
            Make.Atmosphere(new Color(0.1f, 0.09f, 0.1f), new Color(0.1f, 0.08f, 0.08f), new Color(0.05f, 0.04f, 0.04f), Color.black, 0f); // only for what Unity lights itself, which is nothing much
            BuzzLook.Prepare();
            house = BuzzLook.House(root);
            var names = new List<string>(house.Keys);
            parts = new List<Renderer>[names.Count];
            for (int i = 0; i < parts.Length; i++) parts[i] = house[names[i]];
            now = new bool[parts.Length];
            for (int i = 0; i < now.Length; i++) now[i] = true;
            seen = new bool[System.Enum.GetValues(typeof(Area)).Length][];
            foreach (var w in BuzzLook.Lines("Seen"))
            {
                if (!System.Enum.TryParse(w[0], out Area area)) continue;
                var row = seen[(int)area] = new bool[parts.Length];
                for (int i = 1; i < w.Length; i++) { int k = names.IndexOf(w[i]); if (k >= 0) row[k] = true; }
            }

            for (int i = 0; i < cars.Length; i++) cars[i] = new BuzzLook.Mover(trains[i], root);
            pendulum = new BuzzLook.Mover("Pendulum", root); wheel = new BuzzLook.Mover("Wheel", root);
            paw = new BuzzLook.Mover("Paw", root); arm = new BuzzLook.Mover("Arm", root);
            for (int i = 0; i < 2; i++) toast[i] = new BuzzLook.Mover("Toast", root);
            fan = new BuzzLook.Mover("Fan", root);
            for (int i = 0; i < balls.Length; i++) { balls[i] = new BuzzLook.Mover(baubles[i], root); ballU[i] = U(Things.BaubleAt(i, 0f), Area.Tree, 45f); }
            for (int i = 0; i < hoops.Length; i++)
            {
                hoops[i] = new BuzzLook.Mover("Hoop", root, new Color(1f, 0.74f, 0.22f));
                hoops[i].At.localPosition = Course.Hoop(i, out var way);
                hoops[i].At.localRotation = Quaternion.LookRotation(way);
                hoops[i].At.localScale = Vector3.one * (Rules.HoopSize + 0.05f);
                hoopU[i] = BuzzLook.Along(Course.HoopS(i));
                taken[i] = 1f;
            }
            pendulum.At.localPosition = Things.PendulumFrom; wheel.At.localPosition = Things.WheelAt; fan.At.localPosition = Things.Fan;
            clockU = BuzzLook.Along(Course.Start(Area.Clock) + 12f); toastU = BuzzLook.Along(Course.Start(Area.Counter) + 3f);
            fanU = U(Things.Fan, Area.Duct, 30f); pawU = BuzzLook.Along(Things.PawS);
            for (int i = 0; i < places.Length; i++) placeS[i] = Course.Start(places[i].area) + places[i].into;

            fx = new BuzzFx(root);
            for (int p = 0; p < 2; p++)
            {
                drones[p] = new BuzzDrone(root, p, Paint(p));
                if (!GameManager.ViewportFor(p).HasValue) continue;
                eyes[p] = new BuzzCamera(root, p, walls);
                int me = p;
                eyes[p].Lens.Before = () => Look(me);
            }
        }

        /// <summary>The place in the light of the air that is nearest to something, somewhere in an area.</summary>
        static float U(Vector3 p, Area area, float reach) => BuzzLook.Along(Course.Near(p, Course.Start(area) + reach / 2f, reach / 2f + 2f));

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
            float s = Mathf.Repeat(eye.S, Course.Length);
            int b = 0;
            while (b < placeS.Length && placeS[b] < s) b++;
            int a = (b + placeS.Length - 1) % placeS.Length; b %= placeS.Length;
            float from = placeS[a], to = placeS[b];
            float t = Mathf.Repeat(s - from, Course.Length) / Mathf.Max(1f, Mathf.Repeat(to - from, Course.Length));
            Shader.SetGlobalVector(eyeId, new Vector4(a, b, Mathf.SmoothStep(0f, 1f, t * 3f - 1f), BuzzLook.Along(s)));

            // A bend further on or back there may show more than where the eye is just now.
            bool[] here = seen[(int)Course.Area(s)], ahead = seen[(int)Course.Area(s + 6f)], behind = seen[(int)Course.Area(s - 3f)];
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
            var area = Course.Area(d.S);
            var eye = eyes[m.Who];
            switch (m.Kind)
            {
                case Happening.Crash: case Happening.Swat: fx.Crash(m.At, d.Vel, Paint(m.Who), area); eye?.Shake(0.22f); break;
                case Happening.Back: eye?.Moved(put[m.Who]); fx.Sparks(m.At, Paint(m.Who), 12, 1.2f); break;
                case Happening.Scrape: fx.Crumbs(m.At, area, Mathf.Clamp01(m.What / 6f)); eye?.Shake(0.012f * Mathf.Min(6f, m.What)); break;
                case Happening.Bump: fx.Sparks((race.D[0].Pos + race.D[1].Pos) / 2f, new Color(1f, 0.9f, 0.6f), 18, 2.2f); eyes[0]?.Shake(0.06f); eyes[1]?.Shake(0.06f); break;
                case Happening.Hoop:
                {
                    int h = Mathf.Clamp((int)m.What, 0, Course.Hoops - 1);
                    taken[h] = 0f;
                    fx.Hooped(Course.Hoop(h, out var way), way, Make.PlayerColors[m.Who]);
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
                noses[p] = new Vector4(nose.x, nose.y, nose.z, (ill ? 0.25f + 0.2f * Mathf.Sin(time * 60f) : 1f) * 1.05f);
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
            Shader.SetGlobalVector(mood, new Vector4(flicker, time, 0f, 1f));
        }

        static readonly float[] lampsAt = { -0.045f, 0.045f };

        /// <summary>Everything Things.cs moves.</summary>
        void Move(Race race, float t, float dt)
        {
            for (int i = 0; i < cars.Length; i++)
            {
                var at = Things.Car(i, t, out var way);
                cars[i].At.localPosition = at;
                cars[i].At.localRotation = Quaternion.LookRotation(way) * Quaternion.Euler(0f, 0f, 0.8f * Mathf.Sin(t * 7f + i));
                cars[i].Light(BuzzLook.Railway(8f + t * Things.TrainSpeed - i * Things.TrainApart));
                shades[2 + i] = new Vector4(at.x, 0.45f, at.z, 0.62f);
                if (i == 0) fx.Puff(at + way * 0.42f + Vector3.up * 1.45f, way * Things.TrainSpeed, dt);
            }

            var swing = Quaternion.Euler(0f, 0f, Things.PendulumAngle(t));
            pendulum.At.localRotation = swing;
            pendulum.Light(clockU);
            wheel.At.localRotation = Quaternion.Euler(0f, 0f, Things.WheelAngle(t));
            wheel.Light(clockU);
            var bob = Things.PendulumFrom + swing * Vector3.down * Things.PendulumLong;
            shades[6] = new Vector4(bob.x, bob.y, bob.z, 0.6f);

            Vector3 hand = Things.Paw(race.Cat), reach = hand - Things.Shoulder;
            var along = reach.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(reach) : Quaternion.identity;
            paw.At.localPosition = hand; paw.At.localRotation = along; paw.Light(pawU);
            arm.At.localPosition = Things.Shoulder; arm.At.localRotation = along; arm.At.localScale = new Vector3(1f, 1f, reach.magnitude); arm.Light(pawU);
            shades[7] = new Vector4(hand.x, hand.y, hand.z, Things.PawBig);

            float up = Things.Toast(t);
            for (int i = 0; i < 2; i++)
            {
                toast[i].At.localPosition = Things.Toaster + new Vector3(0f, up - Things.ToastSize, (i - 0.5f) * Things.ToastApart);
                toast[i].Light(toastU);
            }
            fan.At.localRotation = Quaternion.Euler(Things.FanAngle(t), 0f, 0f);
            fan.Light(fanU);
            for (int i = 0; i < balls.Length; i++)
            {
                Vector3 hook = Things.Hook(i, out _), at = Things.BaubleAt(i, t);
                balls[i].At.localPosition = at;
                balls[i].At.localRotation = Quaternion.FromToRotation(Vector3.up, hook - at) * Quaternion.Euler(0f, 40f * Mathf.Sin(t * 0.7f + i), 0f);
                balls[i].Light(ballU[i]);
            }
            shades[8] = Ball(0, t); shades[9] = Ball(1, t);
            for (int i = 0; i < hoops.Length; i++)
            {
                taken[i] = Mathf.MoveTowards(taken[i], 1f, dt / Rules.HoopAgain);
                float back = taken[i] < 0.12f ? 2.2f : Mathf.Clamp01(taken[i] * 1.4f - 0.4f);
                hoops[i].Light(hoopU[i], back * (0.68f + 0.12f * Mathf.Sin(t * 5f + i)));
            }
            if (Things.Drip(t, out var drop)) fx.Glow(drop, 0.09f, new Color(0.5f, 0.24f, 0.09f), 0.9f);
        }

        static Vector4 Ball(int i, float t) { var p = Things.BaubleAt(i, t); return new Vector4(p.x, p.y, p.z, Things.BaubleBig); }
    }
}
