using System;
using System.Collections.Generic;
using Hushed.Sim;
using UnityEngine;

namespace Hushed
{
    /// <summary>
    /// The cutscene before a round: feet going by, each of the two uncovered by a passing train, their face, the pistol at their side,
    /// then out over the crowd to the title. Who is where, what they do, and where the camera and the trains are at any moment. No
    /// scene objects: HushFilmView puts it on screen, HushFilmSound is what it sounds like, and Tools/HushIntro films it without
    /// Unity. Its cuts are on beats of the game's music.
    /// </summary>
    public sealed class HushFilm
    {
        public const float Beat = 5217f * 4f / 32000f; // 92 to the minute
        /// <summary>The beat each shot starts on, and the last one.</summary>
        public const float RedIn = 6f, RedFace = 12f, RedWaist = 16f, BlueIn = 19f, BlueFace = 24f, BlueWaist = 28f, Over = 31f, Zoom1 = 34f, Zoom2 = 35.5f, Zoom3 = 37f, Title = 38f, Last = 43.5f;
        public const float Seconds = Last * Beat;
        public const int Places = 4;

        /// <summary>Somebody in it.</summary>
        public sealed class Actor
        {
            public string Model;
            /// <summary>Coat, legs, hair, skin and the extra, as six hex digits each. Of the two, the last is their scarf.</summary>
            public string[] Colours;
            /// <summary>1 or 2 for one of the two, or 0.</summary>
            public int Player;
            /// <summary>Near enough to stay sharp where the rest is soft.</summary>
            public bool Near;
            public HushPose Pose;
            public Mood Mood;
            public Vector3 At;
            public float Yaw;
            public bool Armed => back > -90f;

            internal Vector3 From, Vel;
            internal float Own;
            internal HushPose.Habit Habit;
            internal Func<float, float> Look;
            /// <summary>Degrees the pistol hand is drawn back behind the leg, by the place's time. Below -90: no pistol.</summary>
            internal Func<float, float> Gun;
            internal Vector3[] Round; // whom they walk round
            float back = -180f;
            Vector3 was; Vector2 going; bool placed;

            internal void Step(float t, float dt)
            {
                At = From + Vel * t;
                if (Round != null)
                    foreach (var p in Round)
                    {
                        float aside = At.x - p.x, along = At.z - p.z;
                        if (Mathf.Abs(aside) < 0.75f) At.x += (aside < 0f ? -1f : 1f) * Mathf.Max(0f, 0.68f - Mathf.Abs(aside)) * Mathf.Exp(-along * along / 0.5f);
                    }
                var step = Geo.Flat(At - was);
                if (!placed) step = Vector2.zero;
                placed = true; was = At;
                if (dt > 1e-5f) going = Vector2.Lerp(going, step / dt, 1f - Mathf.Exp(-14f * dt));
                float speed = going.magnitude;
                var way = speed > 0.12f ? new Vector2(Vector2.Dot(going, Geo.RightOf(Yaw)), Vector2.Dot(going, Geo.Heading(Yaw))) / speed : Vector2.zero;
                float look = Look != null ? Look(t) : Mathf.Sin(t * 0.6f + Own * 17f) * 11f;
                Pose.Person(new HushPose.Doing { Way = way, Speed = speed, Far = step.magnitude, Look = look, Time = t, Own = Own, Mood = Mood, Habit = Habit }, dt);
                back = Gun?.Invoke(t) ?? -180f;
                if (back < -90f) return;
                // The whole right arm swings from the shoulder, a little in against the coat.
                var swing = Bend.Euler(back, 0f, -3f); var shoulder = Pose.Joint[HushPose.ArmR];
                for (int i = HushPose.ArmR; i <= HushPose.HandR; i++) { Pose.Joint[i] = shoulder + swing * (Pose.Joint[i] - shoulder); Pose.Turn[i] = swing * Pose.Turn[i]; }
            }
        }

        /// <summary>One moment of it.</summary>
        public sealed class Frame
        {
            public string Shot;
            /// <summary>Seconds into the shot.</summary>
            public float T;
            public int Place;
            /// <summary>Whose scarf stands out: 1 or 2. Both: the two of them.</summary>
            public int Whose;
            public bool Both;
            public Vector3 Eye, To, Up;
            public float Fov, Near;
            /// <summary>Nothing of the station above this height is drawn (0: all of it), but for the lamps if Lamps. Closer: that much less haze.</summary>
            public float Cut, Closer;
            public bool Lamps;
            /// <summary>That much less of the rim light on people, and of the shine on the floor and on glass, 0 to 1.</summary>
            public float Calm, Matte;
            /// <summary>A light of its own on whoever is filmed. Black: none.</summary>
            public Vector3 KeyAt, Key;
            /// <summary>Sharp up to Sharp metres away and soft further off, smeared over Soft of the picture's height. Soft 0: all sharp.</summary>
            public float Sharp, Soft;
            /// <summary>Up to two trains: their side (-1, 1, or 0 for none) and where their middle is along the platform.</summary>
            public Vector2 TrainA, TrainB;
            public float TrainSpeed;
        }

        sealed class Shot
        {
            public string Name;
            public float From, Till; // beats
            public int Place;
            public Action<Frame, List<Actor>> Set;
        }

        readonly Func<string, Vector3[]> rest;
        readonly Frame frame = new Frame();
        readonly bool[] warm = new bool[Places];
        /// <summary>Everybody, by the place they are filmed in.</summary>
        public readonly List<Actor>[] People;

        /// <param name="rest">Where the joints of a model are as it was made: see HushPose.Rest.</param>
        public HushFilm(Func<string, Vector3[]> rest)
        {
            this.rest = rest;
            People = new[] { Feet(), Red(), Blue(), Above() };
        }

        /// <summary>The first picture of a shot, as filmed at 30 a second.</summary>
        static float Opens(float beat) => Mathf.Ceil(beat * Beat * 30f - 1e-3f) / 30f;

        static float Starts(int place)
        {
            foreach (var s in Shots) if (s.Place == place) return Opens(s.From);
            return 0f;
        }

        /// <summary>A place's people have been standing and walking for a moment when it is first seen.</summary>
        public void Warm(int place)
        {
            if (warm[place]) return;
            warm[place] = true;
            for (float t = -2f; t < -1e-4f; t += 1f / 30f)
                foreach (var a in People[place]) a.Step(t, 1f / 30f);
        }

        /// <summary>The moment `seconds` into the film, its people moved on by dt. The same Frame is handed out every time.</summary>
        public Frame At(float seconds, float dt)
        {
            int n = 0;
            while (n < Shots.Length - 1 && seconds / Beat >= Shots[n].Till) n++;
            var shot = Shots[n];
            Warm(shot.Place);
            var people = People[shot.Place];
            float time = Mathf.Max(0f, seconds - Starts(shot.Place));
            foreach (var a in people) a.Step(time, dt);

            var f = frame;
            f.Shot = shot.Name; f.Place = shot.Place; f.T = Mathf.Max(0f, seconds - Opens(shot.From));
            f.Whose = shot.Place == 2 ? 2 : 1;
            f.Both = f.Lamps = false;
            f.Up = Vector3.up;
            f.Near = f.Cut = f.Closer = f.Calm = f.Matte = f.Sharp = f.Soft = f.TrainSpeed = 0f;
            f.KeyAt = f.Key = Vector3.zero;
            f.TrainA = f.TrainB = Vector2.zero;
            shot.Set(f, people);
            return f;
        }

        // ---------------------------------------------------------------- people

        static readonly string[] Kinds = { "Overcoat", "Lady", "Puffer", "Hoodie", "Trench", "Beret", "Suit", "Denim" };
        static readonly string[] Coats = { "4a4f5c", "8a3a44", "3f6a4e", "8a8f98", "b59b6c", "4a5a78", "2f3646", "5878a0", "6b5a48", "7d6a58", "2c3a4c", "5a6a58", "56584e", "8a6a50", "5c5448", "3c3f48" };
        static readonly string[] Legs = { "2b2d33", "39425a", "3a3530", "26262c", "4a4438" }, Hairs = { "3b2417", "1c1512", "5a4030", "8a8580", "c98a4a", "2a2220" }, Skins = { "e8b894", "8a5a3c", "d9a47e", "f0c4a4", "6a4430", "c98a64" }, Extras = { "8a5a3a", "c9a23a", "4a4038", "5a3a28", "6a7a5a", "d8d8d8" };

        static float Ease(float a, float b, float v) => Bend.Ease(a, b, v);
        static float Lerp(float a, float b, float k) => a + (b - a) * k;

        Actor Person(int i, Vector3 from, Vector3 vel, float? yaw = null, Mood mood = Mood.Calm)
        {
            string kind = Kinds[(i * 5 + i / 8) % Kinds.Length];
            return new Actor
            {
                Model = kind, Pose = new HushPose(rest(kind)), From = from, Vel = vel, Yaw = yaw ?? Mathf.Atan2(vel.x, vel.z) * Mathf.Rad2Deg, Own = i * 0.618f % 1f, Mood = mood,
                Habit = mood == Mood.Calm && i % 5 == 0 ? HushPose.Habit.Pockets : i % 11 == 3 ? HushPose.Habit.Strap : i % 17 == 5 ? HushPose.Habit.Case : HushPose.Habit.None,
                Colours = new[] { Coats[(i * 7 + 3) % Coats.Length], Legs[i * 3 % Legs.Length], Hairs[i * 5 % Hairs.Length], Skins[i * 7 % Skins.Length], Extras[i % Extras.Length] },
            };
        }

        /// <param name="cut">When, by the place's time, the picture goes to their waist. The pistol is there from just before, and they draw it back out of sight.</param>
        Actor Player(int who, Vector3 at, float yaw, Func<float, float> look, float cut = -1f) => new Actor
        {
            Model = who == 0 ? "Agent" : "Shadow", Pose = new HushPose(rest(who == 0 ? "Agent" : "Shadow")), From = at, Yaw = yaw, Look = look, Player = who + 1, Near = true, Own = 0.3f + who * 0.4f,
            Gun = t => cut < 0f || t < cut - 0.5f ? -180f : Lerp(-9f, 4f, Ease(cut + 0.8f, cut + 1.6f, t)),
            Colours = who == 0 ? new[] { "24252b", "191a1f", "17110e", "e0ae8a", "e6453c" } : new[] { "24252b", "191a1f", "2a1610", "e8bc9c", "3c82f0" },
        };

        /// <summary>Degrees of the head at given times, gently from each to the next.</summary>
        static Func<float, float> Keys(params (float t, float a)[] k) => t =>
        {
            if (t <= k[0].t) return k[0].a;
            for (int i = 1; i < k.Length; i++) if (t < k[i].t) return Lerp(k[i - 1].a, k[i].a, Ease(k[i - 1].t, k[i].t, t));
            return k[k.Length - 1].a;
        };

        /// <summary>People walking up and down the platform in lanes, so that nobody walks through anybody.</summary>
        void Lanes(List<Actor> to, System.Random luck, ref int i, float[] lanes, float from, float till, float gap, float seconds)
        {
            for (int l = 0; l < lanes.Length; l++)
            {
                float way = l % 2 == 0 ? 1f : -1f, speed = 0.95f + 0.4f * (float)luck.NextDouble();
                for (float z = from + (float)luck.NextDouble() * gap; z < till; z += gap * (0.7f + 0.8f * (float)luck.NextDouble()))
                    to.Add(Person(i++, new Vector3(lanes[l] + 0.24f * (float)(luck.NextDouble() - 0.5), 0f, z - way * speed * seconds * 0.5f), new Vector3(0f, 0f, way * speed)));
            }
        }

        // ---------------------------------------------------------------- the four places it is filmed

        const float RedZ = 2.6f, BlueZ = -2.6f;

        List<Actor> Feet()
        {
            var all = new List<Actor>(); var luck = new System.Random(3); int i = 0;
            Lanes(all, luck, ref i, new[] { 2.45f, 3.05f, 4.3f, 4.95f, 5.65f }, -5f, 10f, 1.25f, 4f);
            Lanes(all, luck, ref i, new[] { -2.45f, -4.3f, -5.4f }, -8f, 12f, 2f, 4f);
            foreach (var a in all) a.Near = a.From.x > 0f && a.From.x < 3.6f;
            // Two who pass right under the camera.
            all.Add(Person(i++, new Vector3(2.0f, 0f, 3.9f - 1.3f * 0.7f), new Vector3(0f, 0f, 1.3f)));
            all.Add(Person(i++, new Vector3(2.05f, 0f, 1.3f + 1.2f * 2.9f), new Vector3(0f, 0f, -1.2f)));
            for (int k = all.Count - 2; k < all.Count; k++) all[k].Near = true;
            return all;
        }

        List<Actor> Red()
        {
            var all = new List<Actor>(); var luck = new System.Random(8); int i = 7;
            all.Add(Player(0, new Vector3(5.45f, 0f, RedZ), 90f, Keys((0f, 0f), (2.75f, 0f), (3.2f, 36f), (3.95f, 36f), (4.35f, -48f), (5.05f, -48f), (5.55f, 44f), (6.15f, 44f), (6.55f, 6f)), (RedWaist - RedIn) * Beat));
            Lanes(all, luck, ref i, new[] { 4.25f, 2.45f, 1.75f, -1.75f, -2.45f, -4.6f }, -11f, 16f, 1.5f, 8.6f);
            all.Add(Person(i++, new Vector3(5.1f, 0f, RedZ - 2.3f), Vector3.zero, 70f, Mood.Phone));
            all.Add(Person(i++, new Vector3(5.0f, 0f, RedZ + 2.2f), Vector3.zero, 100f));
            return all;
        }

        List<Actor> Blue()
        {
            var all = new List<Actor>(); var luck = new System.Random(21); int i = 40;
            all.Add(Player(1, new Vector3(-5.45f, 0f, BlueZ), -90f, Keys((0f, 0f), (2.4f, 0f), (2.85f, -40f), (3.25f, -40f), (3.7f, 46f), (4.35f, 46f), (4.9f, -44f), (5.45f, -44f), (5.85f, -8f)), (BlueWaist - BlueIn) * Beat));
            Lanes(all, luck, ref i, new[] { -4.25f, -2.45f, -1.75f, 1.75f, 2.45f, 4.6f }, -16f, 11f, 1.5f, 8f);
            all.Add(Person(i++, new Vector3(-5.1f, 0f, BlueZ + 2.4f), Vector3.zero, -75f));
            all.Add(Person(i++, new Vector3(-5.0f, 0f, BlueZ - 2.1f), Vector3.zero, -105f, Mood.Phone));
            return all;
        }

        List<Actor> Above()
        {
            var all = new List<Actor>(); var luck = new System.Random(13); int i = 3;
            Vector3 red = new Vector3(4.55f, 0f, 1.6f), blue = new Vector3(-4.55f, 0f, -2.2f);
            all.Add(Player(0, red, 90f, t => Mathf.Sin(t * 2.1f) * 50f));
            all.Add(Player(1, blue, -90f, t => Mathf.Sin(t * 1.9f + 2f) * 50f));
            Lanes(all, luck, ref i, new[] { -5.65f, -4.9f, -4.2f, -2.45f, -1.75f, 1.75f, 2.45f, 4.2f, 4.9f, 5.65f }, -19.5f, 19.5f, 1.25f, 9f);
            foreach (var a in all) if (a.Player == 0) a.Round = new[] { red, blue };
            // Waiting in the middle, between the news-stand, the machines and the ends.
            foreach (var (z0, z1) in new[] { (2.0f, 7.4f), (-7.4f, -2.0f), (15.6f, 20.5f), (-20.5f, -15.6f) })
                for (int k = 0; k < 14; k++)
                    all.Add(Person(i++, new Vector3((k % 2 == 0 ? -0.55f : 0.55f) + (float)(luck.NextDouble() - 0.5) * 0.7f, 0f, Lerp(z0, z1, (k + 0.5f + (float)(luck.NextDouble() - 0.5) * 1.1f) / 14f)), Vector3.zero, (float)luck.NextDouble() * 360f, k % 3 == 0 ? Mood.Phone : Mood.Calm));
            return all;
        }

        // ---------------------------------------------------------------- the shots

        static void Camera(Frame f, Vector3 eye, Vector3 to, float fov) { f.Eye = eye; f.To = to; f.Fov = fov; }

        /// <summary>Straight down, the platform lying across the picture.</summary>
        static void Down(Frame f, float x, float z, float high)
        {
            Camera(f, new Vector3(x, high, z), new Vector3(x, 0f, z), 40f);
            f.Up = Vector3.right; f.Cut = 2.6f; f.Closer = Mathf.Max(0f, high - 5f); f.Both = true;
        }

        static void Trains(Frame f, int side, float z, float speed)
        {
            if (Mathf.Abs(z) >= 62f) return;
            if (f.TrainA.x == 0f) { f.TrainA = new Vector2(side, z); f.TrainSpeed = speed; }
            else f.TrainB = new Vector2(side, z);
        }

        /// <summary>Where a train is whose nose is just coming to z0 at `start` (before the shot: it opens on the train): it moves towards -z.</summary>
        static float Passing(float z0, float t, float start, float speed) => z0 + 26f - speed * (t - start);

        /// <summary>From across the track, long lens, past the passing train.</summary>
        static void Across(Frame f, float side, float z, float closing)
        {
            Camera(f, new Vector3(side * 13.2f, 1.5f, z + side * 0.15f), new Vector3(side * 5.45f, 1.06f, z + side * 0.15f), Lerp(23.5f, 20.5f, Ease(0f, closing, f.T)));
            f.Near = 3.3f; f.Matte = 0.85f;
        }

        static void Face(Frame f, Actor a, float side)
        {
            var head = a.From + new Vector3(0f, 1.66f * a.Pose.Size, 0f);
            Camera(f, head + new Vector3(side * Lerp(1.3f, 1.05f, Ease(0f, 2.6f, f.T)), 0.02f, side * 0.30f), head + new Vector3(0f, -0.06f, 0f), 24.5f);
            f.Sharp = (f.Eye - head).magnitude + 0.45f; f.Soft = 0.011f;
        }

        /// <summary>From their right side, down at the hip, pushing in.</summary>
        static void Waist(Frame f, Actor a)
        {
            Vector2 ahead2 = Geo.Heading(a.Yaw), right2 = Geo.RightOf(a.Yaw);
            Vector3 ahead = new Vector3(ahead2.x, 0f, ahead2.y), right = new Vector3(right2.x, 0f, right2.y);
            float angle = 74f * Mathf.Deg2Rad, far = Lerp(1.6f, 1.25f, Ease(0f, 2f, f.T));
            var hip = a.From + right * 0.22f + Vector3.up * (0.73f * a.Pose.Size);
            Camera(f, hip + (ahead * Mathf.Cos(angle) + right * Mathf.Sin(angle)) * far + Vector3.up * 0.22f, hip, 30f);
            f.Matte = 0.6f;
            f.Sharp = (f.Eye - hip).magnitude + 0.45f; f.Soft = 0.011f;
        }

        /// <summary>Cool light from the track side on a face, as if train windows were still going by behind the camera.</summary>
        static void Windows(Frame f, float x, float z)
        {
            float k = 0.55f + 0.45f * Mathf.Clamp01(Mathf.Sin(f.T * 19f) * 2.2f) * (f.T < 1.1f ? 1f : 0.25f);
            f.KeyAt = new Vector3(x, 2.05f, z); f.Key = new Vector3(0.50f, 0.60f, 0.80f) * k;
        }

        static readonly Shot[] Shots =
        {
            new Shot { Name = "feet", From = 0f, Till = RedIn, Place = 0, Set = (f, a) =>
            {
                Camera(f, new Vector3(0.85f, 0.13f, 2.0f + f.T * 0.09f), new Vector3(4.0f, 0.33f, 2.8f + f.T * 0.09f), 25f);
                f.Calm = 0.75f; f.Matte = 0.6f; f.Sharp = 3.2f; f.Soft = 0.005f;
            } },
            new Shot { Name = "red", From = RedIn, Till = RedFace, Place = 1, Set = (f, a) => { Across(f, 1f, RedZ, 4f); Trains(f, 1, Passing(RedZ, f.T, -0.2f, 20f), 20f); } },
            new Shot { Name = "redface", From = RedFace, Till = RedWaist, Place = 1, Set = (f, a) => { Face(f, a[0], 1f); Windows(f, 6.6f, RedZ + 1.2f); } },
            new Shot { Name = "redwaist", From = RedWaist, Till = BlueIn, Place = 1, Set = (f, a) => { Waist(f, a[0]); f.KeyAt = new Vector3(6.15f, 1.6f, 1.55f); f.Key = new Vector3(0.6f, 0.68f, 0.85f); } },
            new Shot { Name = "blue", From = BlueIn, Till = BlueFace, Place = 2, Set = (f, a) => { Across(f, -1f, BlueZ, 3.3f); Trains(f, -1, Passing(BlueZ, f.T, -0.2f, 22f), 22f); } },
            new Shot { Name = "blueface", From = BlueFace, Till = BlueWaist, Place = 2, Set = (f, a) => { Face(f, a[0], -1f); Windows(f, -6.6f, BlueZ - 1.2f); } },
            new Shot { Name = "bluewaist", From = BlueWaist, Till = Over, Place = 2, Set = (f, a) => { Waist(f, a[0]); f.KeyAt = new Vector3(-6.15f, 1.6f, -1.55f); f.Key = new Vector3(0.6f, 0.68f, 0.85f); } },
            new Shot { Name = "over", From = Over, Till = Zoom1, Place = 3, Set = (f, a) => Down(f, 3.75f, 1.6f, 7.6f + f.T * 0.25f) },
            new Shot { Name = "zoom1", From = Zoom1, Till = Zoom2, Place = 3, Set = (f, a) => Down(f, 2.2f, 0.8f, 11.5f + f.T * 0.6f) },
            new Shot { Name = "zoom2", From = Zoom2, Till = Zoom3, Place = 3, Set = (f, a) => Down(f, 0.8f, 0.2f, 17.5f + f.T * 1.1f) },
            new Shot { Name = "zoom3", From = Zoom3, Till = Title, Place = 3, Set = (f, a) => { Down(f, 0f, 0f, 26f + f.T * 2.4f); Trains(f, 1, 40f - 24f * f.T, 24f); Trains(f, -1, -44f + 24f * f.T, 24f); } },
            new Shot { Name = "title", From = Title, Till = Last, Place = 3, Set = (f, a) => { Down(f, 0f, 0f, 35f + 8f * Ease(-1f, 3.6f, f.T)); f.Lamps = true; Trains(f, 1, 30f - 19f * f.T, 19f); Trains(f, -1, -34f + 19f * f.T, 19f); } },
        };
    }
}
