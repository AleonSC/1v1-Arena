using System.Collections.Generic;
using Den.Sim;
using Foam.Sim;
using UnityEngine;

namespace Foam
{
    /// <summary>
    /// The cutscene before the first turn: the two walk onto their mats, the blaster in close up, the face behind it, all of them, then
    /// round the yard to the other one, who flips and stretches, and up to where it began for the title. Who stands where and how, and
    /// where the camera is, at any moment. No scene objects: FoamView.Film.cs puts it on screen, FoamFilmSound is what it sounds like,
    /// and Tools/FoamIntro films it without Unity. Each shot is so many bars of its music.
    ///
    /// It is all worked out with whoever begins at -z. Where that is the other one, everything is turned half round at the end: each is
    /// on their own mat.
    /// </summary>
    public sealed class FoamFilm
    {
        public const float Bar = 16f * 3158f / 32000f; // of FoamMusic's
        public const float Gun = 3f * Bar, Face = 4f * Bar, Full = 5f * Bar, Pan = 6f * Bar, Warm = 7f * Bar, Rise = 11f * Bar, Title = 13f * Bar, Seconds = 14.75f * Bar;

        const float Dt = Rules.Frame, Loads = Gun + 0.16f, Each = 0.13f; // when the first dart goes in, and how long each takes

        public struct Cue { public float At, Loud; public Noise What; }

        /// <summary>One of the two.</summary>
        public sealed class Kid
        {
            public Vector3 Root;
            public float Yaw;
            /// <summary>What they do. FoamKid makes a pose of it, as in the game.</summary>
            public Dodger Does;
            /// <summary>The face is the film's, not the pose's: how far the eyes are open, the mouth and the brows.</summary>
            public bool Faces;
            public float Open;
            public Mouth Mouth;
            public bool Angry;
            /// <summary>The same pose, for the camera to find its way by and for Tools/FoamIntro to draw.</summary>
            public readonly Stance Stance = new Stance { Steadies = true };

            public Quaternion Turn => Q.Euler(0f, Yaw, 0f);

            internal void Take()
            {
                Stance.Take(Does);
                if (Faces) { Stance.Eyes = Open; Stance.Mouth = Mouth; Stance.Angry = Angry; }
            }
        }

        /// <summary>Which of the two begins with the blaster.</summary>
        public readonly int Shooter;
        public readonly Kid[] Kids = new Kid[2];
        readonly Kid holder = new Kid(), other = new Kid(); // whoever has the blaster, and whoever doesn't

        // The camera
        public Vector3 Eye { get; private set; }
        public Vector3 Target { get; private set; }
        public Vector3 Up { get; private set; }
        public float Fov { get; private set; }
        /// <summary>Sharp up to Sharp metres away and soft further off, smeared over Soft of the picture's height. Soft 0: all sharp.</summary>
        public float Sharp { get; private set; }
        public float Soft { get; private set; }
        public string Shot { get; private set; }

        // The blaster: how many darts are in it, how far the drum has gone round in degrees, and how far the slide is back
        public int Darts { get; private set; }
        public float Drum { get; private set; }
        public float Slid { get; private set; }

        /// <summary>Everything to be heard up to the moment it was last at.</summary>
        public readonly List<Cue> Cues = new List<Cue>();

        // What goes on by steps: their walk, and the warm-up, which is the game itself with a script for a player
        Game sim;
        int step;
        float holderStride, otherStride;
        Dodger was, now;
        bool wasDodging;

        public FoamFilm(int shooter)
        {
            Shooter = shooter & 1;
            Kids[Shooter] = holder;
            Kids[1 - Shooter] = other;
            Restart();
        }

        void Restart()
        {
            int seed = 1;
            while (new Game(seed, false).First != 0) seed++;
            sim = new Game(seed, false);
            step = 0;
            holderStride = 0f; otherStride = 0.4f;
            was = now = default;
            wasDodging = false;
            Cues.Clear();
        }

        static float Smooth(float a, float b, float t) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        static float Glide(float u) { u = Mathf.Clamp01(u); return u * u * u * (u * (u * 6f - 15f) + 10f); }
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Vector3 Own(Kid k, Vector3 spot) => Quaternion.Inverse(k.Turn) * (spot - k.Root);

        // ---------------------------------------------------------------- walking in

        const float From = 5.6f, Sets = 0.20f, Stops = 3.95f, Gets = 0.35f, Brakes = 0.7f;
        static float Most => (From - Rules.Mark) / (Stops - Sets - (Gets + Brakes) / 2f);

        /// <summary>Metres a second on the way in: off, along, and to a stop on the mat.</summary>
        static float Pace(float t) => Most * Mathf.Clamp01((t - Sets) / Gets) * Mathf.Clamp01((Stops - t) / Brakes);

        /// <summary>Metres they have come.</summary>
        static float Gone(float t)
        {
            if (t <= Sets) return 0f;
            if (t >= Stops) return From - Rules.Mark;
            if (t < Sets + Gets) return Most * (t - Sets) * (t - Sets) / (2f * Gets);
            float left = Mathf.Min(Brakes, Stops - t);
            return Most * (Gets / 2f + Mathf.Min(t, Stops - Brakes) - Sets - Gets + (Brakes * Brakes - left * left) / (2f * Brakes));
        }

        // ---------------------------------------------------------------- the warm-up

        // A backflip on the spot, and then stretches: the game's own lean, with the stick eased over and held, a bar of the music each
        const float Flips = 0.06f; // seconds into the warm-up

        /// <summary>Where their stick is, w seconds into the warm-up: over to their left, across to their right, round to the back and home.</summary>
        static Vector2 Stretch(float w)
        {
            if (w < 2f * Bar) return new Vector2(-Smooth(Bar, Bar + 0.55f, w), 0f);
            if (w < 3f * Bar) return new Vector2(Mathf.Lerp(-1f, 1f, Smooth(2f * Bar, 2f * Bar + 0.75f, w)), 0f);
            float a = Mathf.Lerp(90f, 180f, Smooth(3f * Bar, 3f * Bar + 0.65f, w)) * Mathf.Deg2Rad; // 90 is their right, 180 straight back
            return new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * (1f - Smooth(4f * Bar - 0.5f, 4f * Bar - 0.12f, w));
        }

        // ---------------------------------------------------------------- one step

        bool Crossed(float t, float at) => t >= at && t - Dt < at;
        void Sound(float at, Noise what, float loud) => Cues.Add(new Cue { At = at, What = what, Loud = loud });

        void Walk(ref float stride, float t, float flow)
        {
            float before = stride;
            stride = Mathf.Repeat(stride + Dt * Runner.Strides(flow), 1f);
            if (flow > 0.2f && (stride < before || before < 0.5f && stride >= 0.5f)) Sound(t, Noise.Grass, 0.55f);
        }

        void StepOn()
        {
            float t = ++step * Dt, flow = Pace(t) / Rules.Run;
            Walk(ref holderStride, t, flow);
            Walk(ref otherStride, t, flow);
            was = now;

            if (t >= Pan)
            {
                var stick = new Stick();
                float w = t - Warm;
                if (w >= Flips && w < Flips + 0.15f) { stick.Move = new Vector2(0f, -1f); stick.Dodge = w < Flips + 0.08f; }
                else if (w >= Bar && w < 4f * Bar - 0.05f) { stick.Lean = true; stick.Move = Stretch(w); }
                sim.Step(new Stick(), stick);
                foreach (var e in sim.Events)
                    if (e.Kind == Ev.Dodge && e.Who == 1)
                    {
                        if ((Dodge)e.N == Dodge.Flip) Sound(t, Noise.Whirl, 0.8f);
                        Sound(t, Noise.Plant, 0.5f);
                    }
                sim.Events.Clear();
                if (wasDodging && !sim.R[1].Dodging) Sound(t, Noise.Plant, 0.7f);
                wasDodging = sim.R[1].Dodging;
                if (Crossed(t, Warm + 2f * Bar) || Crossed(t, Warm + 3f * Bar)) Sound(t, Noise.Plant, 0.35f);
                now = sim.Look(1);
                if (t - Dt < Pan) was = now;
            }

            if (Loaded(t) > Loaded(t - Dt)) Sound(t, Noise.Load, 0.8f);
            if (Crossed(t, Gun + 0.02f)) Sound(t, Noise.Grab, 0.7f);
            if (Crossed(t, Face + 0.45f)) Sound(t, Noise.Whine, 0.12f);
            if (Crossed(t, Full + 0.45f)) Sound(t, Noise.Grab, 0.9f);
            if (Crossed(t, Full + 1.05f)) Sound(t, Noise.Click, 1f);
        }

        static int Loaded(float t) => t < Loads ? 0 : Mathf.Min(Rules.Darts, 1 + (int)((t - Loads) / Each));

        // ---------------------------------------------------------------- the camera

        struct View { public Vector3 Eye, Target, Up; public float Fov; }

        /// <summary>Round something: which way the eye is from it, flat on the ground, how far up (90 is straight down on it) and how far off.</summary>
        static View Orbit(Vector3 target, float hx, float hz, float up, float far, float fov)
        {
            float e = up * Mathf.Deg2Rad;
            var h = V(hx, 0f, hz).normalized;
            return new View { Target = target, Eye = target + h * (Mathf.Cos(e) * far) + Vector3.up * (Mathf.Sin(e) * far), Up = h * -Mathf.Sin(e) + Vector3.up * Mathf.Cos(e), Fov = fov };
        }

        // Round whoever warms up: seconds into it, degrees from their front, how far, how high, how wide. From the side for the flip and
        // the back bend, from the front for the leans to either side
        static readonly float[][] round =
        {
            new[] { 0f, 58f, 3.40f, 0.95f, 42f }, new[] { 0.8f, 68f, 3.30f, 0.95f, 41f }, new[] { Bar + 0.3f, 14f, 2.75f, 0.95f, 40f },
            new[] { 3f * Bar - 0.5f, -12f, 2.75f, 0.95f, 40f }, new[] { 3f * Bar + 0.75f, 66f, 2.80f, 0.55f, 40f }, new[] { Rise - Warm, 74f, 3.30f, 1.35f, 41f },
        };

        static float Spline(float t, int i)
        {
            int k = 0;
            while (k < round.Length - 2 && t > round[k + 1][0]) k++;
            float[] a = round[Mathf.Max(0, k - 1)], b = round[k], c = round[k + 1], d = round[Mathf.Min(round.Length - 1, k + 2)];
            float u = Mathf.Clamp01((t - b[0]) / (c[0] - b[0])), m = (c[i] - a[i]) / (c[0] - a[0]) * (c[0] - b[0]), n = (d[i] - b[i]) / (d[0] - b[0]) * (c[0] - b[0]), u2 = u * u, u3 = u2 * u;
            if (k == 0) m = 0f;
            return (2 * u3 - 3 * u2 + 1) * b[i] + (u3 - 2 * u2 + u) * m + (-2 * u3 + 3 * u2) * c[i] + (u3 - u2) * n;
        }

        static View Round(float t)
        {
            var about = V(0f, 0f, Rules.Mark); // where they stand, all through it
            float a = Spline(t, 1) * Mathf.Deg2Rad, far = Spline(t, 2), high = Spline(t, 3);
            var target = V(about.x, 0.66f, about.z);
            return new View { Target = target, Eye = V(Mathf.Max(-4.3f, about.x - Mathf.Sin(a) * far), high, about.z - Mathf.Cos(a) * far), Up = Vector3.up, Fov = Spline(t, 4) };
        }

        static View FullShot(float k)
        {
            float a = Mathf.Lerp(-64f, -46f, k) * Mathf.Deg2Rad, far = Mathf.Lerp(2.60f, 2.38f, k);
            var target = V(0f, 0.68f, -Rules.Mark + 0.05f);
            return new View { Target = target, Eye = V(Mathf.Sin(a) * far, Mathf.Lerp(0.34f, 0.46f, k), target.z + Mathf.Cos(a) * far), Up = Vector3.up, Fov = 38f };
        }

        View FaceShot(float t)
        {
            float k = (t - Face) / (Full - Face);
            var head = holder.Root + holder.Turn * (holder.Stance.At[(int)Limb.Head] + holder.Stance.Turn[(int)Limb.Head] * V(0f, 0.19f, 0f));
            var way = V(Mathf.Lerp(0.42f, 0.24f, k), -0.04f, 0.92f).normalized;
            return new View { Target = head, Eye = head + way * Mathf.Lerp(1.24f, 1.02f, Glide(k)), Up = Vector3.up, Fov = 27f };
        }

        // ---------------------------------------------------------------- any moment of it

        /// <summary>The moment `seconds` into it. Going on from the last one is cheap; going back begins again.</summary>
        public void At(float seconds)
        {
            float t = Mathf.Clamp(seconds, 0f, Seconds);
            int whole = (int)(t / Dt);
            if (whole < step) Restart();
            while (step < whole) StepOn();
            float over = Mathf.Clamp01(t / Dt - whole); // how far into the next step the picture is

            // ---- where they are and how they stand
            float speed = Pace(t), flow = speed / Rules.Run, along = Mathf.Max(Rules.Mark, From - Gone(t));
            holder.Root = V(0f, 0f, -along); holder.Yaw = 0f;
            other.Root = V(0f, 0f, along); other.Yaw = 180f;

            // Whoever warms up
            var o = t >= Pan ? Still.Between(was, now, over) : new Dodger { Flow = new Vector2(0f, flow), Stride = Mathf.Repeat(otherStride + over * Dt * Runner.Strides(flow), 1f), Reach = Runner.Reach(flow) };
            o.T = t + 1.7f;
            if (o.Now != Dodge.Flip) // at the other one, and up at the sky as they arch back
                o.Eyes = Vector3.Lerp(Own(other, holder.Root + Vector3.up * 0.95f), V(0f, 2.2f, 0.8f), t < Pan ? 0f : Mathf.Clamp01(-o.Lean.y));
            other.Does = o;
            other.Faces = o.Now == Dodge.Plant; // only stretching: no darts about
            if (other.Faces) { other.Mouth = Mouth.Smile; other.Open = 1f; other.Angry = false; }
            other.Take();

            // Whoever has the blaster: in with it, loads it, looks at us, brings it up
            var d = new Dodger { T = t, Holds = 1f, Flow = new Vector2(0f, flow), Stride = Mathf.Repeat(holderStride + over * Dt * Runner.Strides(flow), 1f), Reach = Runner.Reach(flow), Eyes = Own(holder, other.Root + Vector3.up * 0.95f) };
            int loaded = Loaded(t);
            float last = Loads + (loaded - 1) * Each; // when the latest one went in
            if (t >= Gun && t < Face)
            {
                d.Fill = Smooth(Gun, Gun + 0.16f, t) * (1f - Smooth(Face - 0.16f, Face, t));
                d.Load = loaded > 0 ? Mathf.Clamp01(1f - (t - last) / Each) : 0f;
            }
            d.Aiming = t < Pan + 1f ? Smooth(Full + 0.45f, Full + 0.85f, t) * (1f - Smooth(Pan + 0.6f, Pan + 1f, t)) : Smooth(Rise + 1.5f, Rise + 2.1f, t);
            holder.Does = d;
            holder.Faces = t >= Face && t < Full;
            if (holder.Faces)
            {
                holder.Open = Mathf.Lerp(1.05f, 0.48f, Smooth(Face + 0.35f, Face + 0.75f, t));
                holder.Angry = t > Face + 0.45f;
                holder.Mouth = t > Face + 0.95f ? Mouth.Grin : Mouth.Grit;
            }
            holder.Take();
            if (holder.Faces)
            {
                holder.Does.Eyes = Own(holder, FaceShot(t).Eye); // and it's us they look at
                holder.Take();
            }

            Darts = loaded;
            Drum = loaded <= 1 ? 0f : 36f * (loaded - 2) + Mathf.Min(36f, (t - last) * 560f);
            Slid = t >= Full + 1.05f ? Mathf.Max(0f, 1f - (t - Full - 1.05f) * 5f) : 0f;

            // ---- the camera
            View view;
            Sharp = Soft = 0f;
            if (t < Gun)
            {
                Shot = "walk";
                view = Orbit(Vector3.zero, -1f, 0f, 90f, Mathf.Lerp(10.3f, 9.7f, Smooth(0f, Gun, t)), 30f);
            }
            else if (t < Face)
            {
                Shot = "gun";
                float k = (t - Gun) / (Face - Gun), far = Mathf.Lerp(1.22f, 1.02f, Glide(k));
                var middle = holder.Root + holder.Turn * (holder.Stance.Gun + holder.Stance.GunTurn * (V(0f, 0.035f, 0.19f) * Stance.GunSize));
                var way = V(Mathf.Lerp(0.90f, 0.70f, k), Mathf.Lerp(0.52f, 0.60f, k), Mathf.Lerp(0.34f, 0.58f, k)).normalized;
                view = new View { Target = middle + V(0f, -0.075f, 0f), Eye = middle + V(0f, -0.075f, 0f) + way * far, Up = Vector3.up, Fov = 28f };
                Sharp = far + 0.40f; Soft = 0.019f;
            }
            else if (t < Full)
            {
                Shot = "face";
                view = FaceShot(t);
                Sharp = Vector3.Distance(view.Eye, view.Target) + 0.35f; Soft = 0.022f;
            }
            else if (t < Pan)
            {
                Shot = "full";
                view = FullShot((t - Full) / (Pan - Full));
                Sharp = Vector3.Distance(view.Eye, view.Target) + 0.6f; Soft = 0.008f;
            }
            else if (t < Warm)
            {
                // Round the side of the yard, from one to the other
                Shot = "pan";
                float u = Glide((t - Pan) / (Warm - Pan));
                View a = FullShot(1f), b = Round(0f);
                var side = V(Shooter == 0 ? -4.3f : -3.5f, 1.35f, -0.3f); // turned round, the swing set stands out there
                view = new View { Eye = a.Eye * ((1 - u) * (1 - u)) + side * (2 * u * (1 - u)) + b.Eye * (u * u), Target = Vector3.Lerp(a.Target, b.Target, u), Up = Vector3.up, Fov = Mathf.Lerp(a.Fov, b.Fov, u) };
                Sharp = Vector3.Distance(a.Eye, a.Target) + 0.6f; Soft = 0.008f * (1f - Smooth(Pan, Pan + 0.4f, t));
            }
            else if (t < Rise)
            {
                Shot = "warm";
                view = Round(t - Warm);
            }
            else if (t < Title)
            {
                // Up and over, until it is where it began
                Shot = "rise";
                float u = Glide((t - Rise) / (Title - Rise - 0.2f));
                var top = Round(Rise - Warm);
                var off = top.Eye - top.Target;
                float far = off.magnitude, up = Mathf.Asin(off.y / far) * Mathf.Rad2Deg, a = Mathf.Lerp(Mathf.Atan2(-off.x, -off.z) * Mathf.Rad2Deg, 90f, u) * Mathf.Deg2Rad;
                var target = Vector3.Lerp(top.Target, Vector3.zero, Glide((t - Rise) / (Title - Rise - 0.5f)));
                view = Orbit(target, -Mathf.Sin(a), -Mathf.Cos(a), Mathf.Lerp(up, 90f, Mathf.Pow(u, 0.6f)), Mathf.Lerp(far, 9.9f, u * u), Mathf.Lerp(top.Fov, 30f, u));
            }
            else
            {
                Shot = "title";
                float since = t - Title;
                view = Orbit(Vector3.zero, -1f, 0f, 90f, 9.9f - 0.45f * (1f - Mathf.Exp(-since * 9f)) - 0.10f * since, 30f);
            }

            // ---- and all of it half round, if it's the other one who begins
            var turn = Shooter == 0 ? Quaternion.identity : new Quaternion(0f, 1f, 0f, 0f);
            Eye = turn * view.Eye; Target = turn * view.Target; Up = turn * view.Up; Fov = view.Fov;
            foreach (var k in Kids) { k.Root = turn * k.Root; k.Yaw += Shooter * 180f; }
        }
    }
}
