using System.Collections.Generic;
using Racing.Procedural;
using Racing.Sim;
using UnityEngine;

namespace Racing
{
    /// <summary>
    /// What is to be seen before the countdown (see Intro): tells the shaders how much of the circuit is there yet, puts the cars and
    /// their portals where they are, and holds the camera until the game's own takes over behind the player's car.
    /// </summary>
    public sealed class IntroView
    {
        const string Keyword = "APEX_INTRO"; // see ApexEmerge.cginc
        static readonly int LaidId = Shader.PropertyToID("_ApexLaid"), GrownId = Shader.PropertyToID("_ApexGrown"), DawnId = Shader.PropertyToID("_ApexDawn");
        static readonly int PowerId = Shader.PropertyToID("_Power"), BurstId = Shader.PropertyToID("_Burst");

        sealed class Gate
        {
            public Renderer renderer;
            public Material light;
            public float debt;
        }

        readonly Track track;
        readonly CarView[] views;
        readonly Effects effects;
        readonly Gate[] gates = new Gate[Race.CarCount];
        readonly float lowest;
        Texture2D way, reach;
        float aspect;
        (Vector3 at, Vector3 to, float fov)[] shots; // of the circuit while it is being built

        /// <summary>What is happening, or null when nothing is.</summary>
        public Intro Now { get; private set; }
        /// <summary>Whatever only belongs there once there is a world: item boxes, rain.</summary>
        public bool Bare => Now != null && Intro.Sky(Now.Time) < 0.8f;

        public IntroView(Track track, CarView[] views, Effects effects, Transform parent)
        {
            this.track = track;
            this.views = views;
            this.effects = effects;
            Leave(); // the race before may have been left in the middle of it
            Mesh disc = Look.Upload("Gate", ItemMesh.Portal());
            for (int i = 0; i < gates.Length; i++)
            {
                var light = new Material(Resources.Load<Shader>("ApexGate"));
                Color neon = Look.Styles[i].neon.linear;
                light.SetVector("_Color", new Vector4(neon.r * 1.5f, neon.g * 1.5f, neon.b * 1.5f, 1));
                light.SetFloat("_Seed", i);
                gates[i] = new Gate { light = light, renderer = Look.Spawn("Gate", disc, parent, light, false) };
                gates[i].renderer.enabled = false;
            }

            lowest = float.MaxValue;
            foreach (var f in track.Frames) lowest = Mathf.Min(lowest, f.pos.y);
            lowest -= 3f;
            var map = new IntroMap(track);
            way = Numbers(map.Way, IntroMap.Near, TextureFormat.RGFloat);
            reach = Numbers(map.Reach, IntroMap.Far, TextureFormat.RFloat);
            Shader.SetGlobalTexture("_ApexWay", way);
            Shader.SetGlobalTexture("_ApexReach", reach);
            Shader.SetGlobalVector("_ApexWayBox", map.WayBox);
            Shader.SetGlobalVector("_ApexReachBox", map.ReachBox);
            Shader.SetGlobalVector("_ApexWaySize", new Vector4(IntroMap.Near, IntroMap.Far));
            Vector3 origin = track.At(Intro.Origin).pos;
            Shader.SetGlobalVector("_ApexOrigin", new Vector4(origin.x, origin.y, origin.z));
            Theme theme = Theme.Of(track);
            Shader.SetGlobalVector("_ApexHue", Hue(theme.left));
            Shader.SetGlobalVector("_ApexHue2", Hue(theme.right));
        }

        static Vector4 Hue(Color c) => new Vector4(c.r, c.g, c.b) * 1.25f;

        static Texture2D Numbers(float[] all, int wide, TextureFormat format)
        {
            var t = new Texture2D(wide, wide, format, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            t.SetPixelData(all, 0);
            t.Apply(false, true);
            return t;
        }

        /// <summary>
        /// Plays on until `at`, and puts the cars of this moment there instead of on the grid. Returns how much time that is for
        /// everything else that moves, as some of it is in slow motion.
        /// </summary>
        public float Step(RaceState state, float at, int me)
        {
            if (Now == null || at < Now.Time - 1f || me != Now.Me)
            {
                var grid = new CarPose[Race.CarCount];
                for (int i = 0; i < grid.Length; i++) grid[i] = state.cars[i].pose;
                Now = new Intro(track, grid, me);
                Shader.EnableKeyword(Keyword);
            }
            bool late = at - Now.Time > 0.5f; // this machine comes in halfway through
            float dt = Now.Step(at), t = Now.Time, length = track.Length;
            if (late)
            {
                Now.Heard.RemoveAll(e => e.what != Intro.Cue.Cut);
                dt = Mathf.Min(dt, 0.05f);
            }
            Shader.SetGlobalVector(LaidId, new Vector4(Intro.Laid(t, length), Intro.LaidBefore(t, length), lowest, Intro.Air(t)));
            Shader.SetGlobalVector(GrownId, new Vector4(Intro.Grown(t, length), Intro.GrownBefore(t, length), Intro.Spark(t), t));
            Shader.SetGlobalVector(DawnId, new Vector4(Intro.Sky(t), t * 260f - 40f, Intro.Ring(t)));

            foreach (var e in Now.Heard) if (e.what == Intro.Cue.Cut) views[e.car].Reset();
            foreach (var a in Now.Cars)
            {
                views[a.car].Show(a.there);
                ref CarState c = ref state.cars[a.car];
                bool gas = a.there && !a.stopped;
                c = new CarState
                {
                    pose = new CarPose { progress = a.there ? a.s : a.fromS, x = a.there ? a.x : a.fromX, y = a.there ? a.y : -500f, yaw = a.yaw, pitch = a.pitch, wheel = Mathf.Clamp(a.yaw * 0.8f, -0.3f, 0.3f) },
                    along = a.there ? a.speed : 0, lift = a.lift, airborne = a.there && a.y > 0.01f, throttle = gas && a.speed > 50f ? 1 : 0, rearSlide = a.rear, frontSlide = a.front,
                    boosting = gas && a.rear == 0 && a.age < (a.car < Race.Players ? 1.6f : 0.6f), // flames, as it bursts out
                };
                Frame f = track.At(a.fromS);
                Vector3 way = f.forward;
                Color neon = Look.Styles[a.car].neon;
                views[a.car].Cut(new Vector4(way.x, way.y, way.z, -Vector3.Dot(way, f.Point(a.fromX, a.fromY))), neon * 1.25f, a.there ? Mathf.Exp(-a.age * 6f) : 0);
            }
            return dt;
        }

        /// <summary>The portals, and dust where someone lands. After Effects.Begin.</summary>
        public void Draw(float dt)
        {
            float t = Now.Time;
            foreach (var e in Now.Heard) if (e.what == Intro.Cue.Land) effects.Landing(views[e.car], e.loud * 1.18f);
            foreach (var a in Now.Cars)
            {
                Gate gate = gates[a.car];
                float open = Intro.Open(a, t);
                gate.renderer.enabled = open > 0;
                if (open <= 0) continue;
                Frame f = track.At(a.fromS);
                Vector3 at = f.Point(a.fromX, a.fromY + 0.7f);
                Quaternion facing = Quaternion.LookRotation(f.forward, f.up);
                // A line first, then it springs open.
                float more = (open - 0.35f) / 0.65f, wide = Mathf.Min(1, open * 2.4f), high = more < 0 ? 0.02f : Mathf.Max(0.02f, 1 - (1 - more) * (1 - more) * (1 - more) * Mathf.Cos((open - 0.35f) * 9f));
                float burst = Intro.Bursting(a, t);
                gate.renderer.transform.SetPositionAndRotation(at, facing);
                gate.renderer.transform.localScale = new Vector3(wide, high, 1) * (Intro.GateSize * (1 + 0.12f * burst));
                gate.light.SetFloat(PowerId, open);
                gate.light.SetFloat(BurstId, burst);
                effects.Portal(at, facing, Intro.GateSize * high, Look.Styles[a.car].neon * (0.7f + 2f * burst), Vector3.zero, -1, ref gate.debt, dt * (0.25f + burst));
            }
        }

        /// <summary>Everything is as the race finds it. Returns whether it was cut short, so that things have jumped.</summary>
        public bool End()
        {
            if (Now == null) return false;
            bool early = Now.Time < Intro.Whole - 0.5f;
            Now = null;
            Shader.DisableKeyword(Keyword);
            foreach (var gate in gates) gate.renderer.enabled = false;
            foreach (var view in views)
            {
                view.Show(true);
                view.Whole();
                if (early) view.Reset();
            }
            return early;
        }

        /// <summary>After the last race.</summary>
        public static void Leave() => Shader.DisableKeyword(Keyword);

        // ---------------------------------------------------------------- the camera

        Vector3 P(float s, float x, float y) => track.At(s).Point(x, y);

        /// <summary>Holds a player's camera, less and less once their car is nearly there.</summary>
        public void Film(ChaseCamera chase)
        {
            float t = Now.Time, own = Intro.Ease(Intro.Part(t, Intro.Both + 0.5f, Intro.Behind));
            if (own < 1)
            {
                if (shots == null || Mathf.Abs(aspect - chase.Camera.aspect) > 0.01f) Survey(chase.Camera.aspect);
                Aim(t, out Vector3 at, out Vector3 to, out float fov, out float roll, out float shake);
                chase.Borrow(at, Quaternion.LookRotation(to - at, Vector3.up) * Quaternion.Euler(Mathf.Sin(t * 71f) * shake, Mathf.Sin(t * 83f) * shake, roll), fov, 1 - own);
            }
            chase.Shine(Intro.Sky(t));
        }

        void Survey(float picture)
        {
            aspect = picture;
            // The first slabs from close by, then more and more of the road until it is all of it.
            shots = new[] { (P(Intro.Origin - 7, -3.5f, 3.6f), P(Intro.Origin + 26, 0.3f, 0), 62f), All(0.11f, 0.4f, 26, 0.82f), All(0.50f, 0.5f, 30, 0.84f), All(1, 1, 36, 0.88f) };
        }

        /// <summary>From where that much of the road just fits in the picture.</summary>
        /// <param name="turn">0 looks the way the road sets off, 1 across the middle of the circuit.</param>
        /// <param name="full">How much of the picture's width or height it takes up.</param>
        (Vector3 at, Vector3 to, float fov) All(float part, float turn, float down, float full)
        {
            const float Fov = 50;
            var road = new List<Vector3>();
            Vector3 low = track.Frames[0].pos, high = low;
            foreach (var f in track.Frames) { low = Vector3.Min(low, f.pos); high = Vector3.Max(high, f.pos); }
            for (float u = 0; u < part * track.Length; u += 20) road.Add(track.At(track.Wrap(Intro.Origin + u)).pos);
            Vector3 along = track.At(Intro.Origin).forward, inwards = (low + high) * 0.5f - track.At(Intro.Origin).pos;
            float a = Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg, c = Mathf.Atan2(inwards.x, inwards.z) * Mathf.Rad2Deg;
            var facing = Quaternion.Euler(down, a + Mathf.DeltaAngle(a, c) * turn, 0);
            Vector3 right = facing * Vector3.right, up = facing * Vector3.up, ahead = facing * Vector3.forward;
            // What each side of the picture may just touch: how far off the middle a place is, less what the picture has widened to by there.
            float tall = Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad) * full, wide = tall * aspect, r = float.MinValue, l = r, t = r, b = r;
            foreach (var p in road)
            {
                float x = Vector3.Dot(p, right), y = Vector3.Dot(p, up), z = Vector3.Dot(p, ahead);
                r = Mathf.Max(r, x - wide * z); l = Mathf.Max(l, -x - wide * z);
                t = Mathf.Max(t, y - tall * z); b = Mathf.Max(b, -y - tall * z);
            }
            Vector3 at = right * ((r - l) * 0.5f) + up * ((t - b) * 0.5f) + ahead * Mathf.Min(-(r + l) / (2 * wide), -(t + b) / (2 * tall));
            return (at, at + ahead * 100, Fov);
        }

        void Aim(float t, out Vector3 at, out Vector3 to, out float fov, out float roll, out float shake)
        {
            const float Beat = Intro.Beat;
            roll = shake = 0;
            if (t < Intro.Low)
            {
                int n = 0;
                foreach (float cut in Intro.Wider) if (t >= cut) n++;
                (at, to, fov) = shots[n];
                return;
            }
            float Thud(Intro.Arrival a, float much) => a.landedAt > 0 && t >= a.landedAt ? much * Mathf.Exp(-(t - a.landedAt) * 8f) : 0;
            Vector3 Middle(Intro.Arrival a) => a.there ? P(a.s, a.x, a.y + 0.6f) : P(a.fromS, a.fromX, a.fromY + 0.7f);
            if (t < Intro.Cuts)
            {
                // Close to the road, and slowly across it, until one comes over.
                Intro.Arrival c = Now.Cars[2];
                float x = Now.Across(t);
                at = P(-151, x, 0.72f);
                to = Vector3.Lerp(P(-138, x * 0.93f, -1.55f), P(-110, x * 0.6f, 0.6f), c.there ? Intro.Ease(c.age / 0.8f) : 0);
                fov = 60;
                shake = Thud(c, 1.1f) + (c.there ? 0.7f * Mathf.Exp(-Mathf.Abs(c.age - 0.5f) * 9f) : 0);
                return;
            }
            if (t < Intro.Grid)
            {
                int n = Mathf.Min(4, (int)((t - Intro.Cuts) / Intro.Each));
                Intro.Arrival c = Now.Cars[3 + n];
                float k = (t - Intro.Cuts) / Intro.Each - n;
                Vector3 it = Middle(c), way = track.At(c.there ? c.s : c.fromS).forward;
                shake = Thud(c, 1f);
                switch (n)
                {
                    case 0: at = P(-118, 6.2f, 1.1f); to = it; fov = Mathf.Lerp(40, 58, k); roll = -6; return; // from below, as it comes over
                    case 1: at = P(-104, 3.2f, 0.8f); to = it; fov = 46; roll = 4; return;                     // from the side, coming down
                    case 2: // through the portal behind it
                        at = c.there ? P(c.s - 9.5f + 1.5f * k, c.x - 2.6f, c.y + 2.6f) : P(c.fromS - 11.8f, c.fromX - 2.6f, c.fromY + 2.6f);
                        to = it + way * 7f; fov = 64; roll = -4; return;
                    case 3: at = P(-46, 1.5f, 0.8f); to = it; fov = Mathf.Lerp(9, 22, k * k); return;          // far away, straight at us
                    default: at = P(-101, 4.6f, 0.45f); to = it + way * 1.5f; fov = 60; roll = -5; return;     // where it comes down
                }
            }
            if (t < Intro.Red)
            {
                // From the front of the grid, as the traffic pulls up at it.
                float k = Intro.Part(t, Intro.Grid, Intro.Red);
                at = P(1.5f - 1.4f * k, 1.2f - 1.6f * k, 2.7f + 0.5f * k);
                to = P(-22, 0.1f, 0.2f);
                fov = 43;
                return;
            }
            if (t < Intro.Both)
            {
                int who = t < Intro.Blue ? 0 : 1;
                float k = (t - (who == 0 ? Intro.Red : Intro.Blue)) / (4 * Beat), side = who == 0 ? 1 : -1;
                Intro.Arrival c = Now.Cars[who];
                Vector3 it = Middle(c);
                if (k < 1)
                {
                    // Under the portal, looking up into it, as the nose comes through.
                    at = who == 0 ? P(-121 - 2f * k, c.fromX + 4.2f - 1.2f * k, 8.2f - 0.8f * k) : P(-122 - 2.5f * k, c.fromX - 4.6f + 1.4f * k, 13.6f - 1.6f * k);
                    to = Vector3.Lerp(P(c.fromS, c.fromX, c.fromY + 0.7f), it, 0.8f);
                    fov = Mathf.Lerp(24, 34, k);
                    roll = side * Mathf.Lerp(9, 3, k);
                    return;
                }
                // Coming down beside us.
                k -= 1;
                at = who == 0 ? P(c.s + 6.5f - 6.5f * k, c.x + 4.4f - 0.6f * k, 0.55f + 0.5f * k) : P(c.s + 8.5f - 3f * k, c.x - 2.6f - 1.6f * k, 0.45f + 0.3f * k);
                to = it + Vector3.up * -0.15f;
                fov = Mathf.Lerp(50, 58, k);
                roll = -side * 4 * (1 - k);
                shake = Thud(c, 1.8f);
                return;
            }
            {
                // Round the player's own car, from its outer side, as it slides into its place.
                Intro.Arrival me = Now.Cars[Now.Me];
                float k = Intro.Ease(Intro.Part(t, Intro.Both, Intro.Behind)), outer = me.toX < 0 ? -1 : 1;
                float turn = Mathf.Lerp(0.62f, Mathf.PI * 0.98f, k), away = Mathf.Lerp(7.2f, 6.6f, k), s = Mathf.Lerp(me.toS, me.s, 0.6f);
                at = P(s + Mathf.Cos(turn) * away, me.x + outer * Mathf.Sin(turn) * away * 0.72f, Mathf.Lerp(0.8f, 2.1f, k));
                to = P(s + 0.4f + 3f * k, me.x - outer * 0.9f * (1 - k), 0.7f);
                fov = Mathf.Lerp(52, 60, k);
            }
        }
    }
}
