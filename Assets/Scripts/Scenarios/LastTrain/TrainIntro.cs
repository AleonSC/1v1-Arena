using UnityEngine;

namespace Train
{
    /// <summary>
    /// The intro, shot by shot: when everything happens, where the camera is, and what the train, the tumbleweed and the eyes do. Only
    /// sums in here: TrainView.Intro.cs puts it on screen, TrainIntroSound.cs is what it sounds like. The track stands still in the
    /// first two shots and the train comes to it; from then on the train stands still and the desert goes by, as in the game.
    /// </summary>
    public static class TrainIntro
    {
        // ---------------------------------------------------------------- when, in seconds. The sound goes by these too.

        public const float
            Track = 5.2f,                                       // the first cut: from the station to the track
            Hop = Track + 2.35f, Sit = Track + 2.75f, Gust = Track + 4.75f, // the tumbleweed meets a rail, sits down between the two, and is blown on
            Called = Track + 3.7f,                              // the train's whistle, far away
            Pass = Track + 6.5f, Tail = Pass + Long / TrainLine.Speed,  // the engine gets to the camera, and the last carriage has gone by
            Red = Tail - 0.10f, Blue = Red + 3.0f, Above = Blue + 2.8f, // the shots. Before Blue the picture whips over
            Beat = 4286f * 4f / 32000f,                         // of the game's music, which starts here with the last shot
            Set = Above + 5f * Beat, Words = Set - 0.95f,       // the words are there; they began to roll in
            Last = Above + 8f * Beat, End = Last + 2.3f;        // the last chord
        const float Front = 43.4f, Long = 72.6f;                // the engine's nose, and all of the train with the two carriages it has more here

        /// <summary>The two carriages more: which kind, and where.</summary>
        public static readonly (int Kind, float At)[] More = { (1, -11.9f), (2, -23.2f) };
        /// <summary>How far they have ridden while the track stands still, at the station and further on: what stands beside it depends on this.</summary>
        public const float Stopped = 28f, Stood = 151f;
        /// <summary>Seconds each picture takes: what moves is smeared by as far as it gets in that.</summary>
        public const float Shutter = 0.55f / 30f;
        /// <summary>The whip begins this long before its cut, and is over as long after it.</summary>
        const float Whip = 0.135f;
        const float FadeIn = 0.5f, FadeOut = 0.5f;

        /// <summary>When a letter of LAST (0) or TRAIN (1) comes to a stop; n counts from the one that's first.</summary>
        public static float Stops(int word, int n) => Words + 0.30f + n * (Set - Words - 0.30f) / (word == 0 ? 3f : 4f);

        /// <summary>How black it is.</summary>
        public static float Dark(float t) => 1f - Mathf.Min(Mathf.Clamp01(t / FadeIn), Mathf.Clamp01((End - t) / FadeOut));

        static float Smooth(float t) => TrainLine.Smooth(t);
        static float Part(float a, float b, float t) => TrainLine.Part(a, b, t);
        static float Mix(float a, float b, float t) => a + (b - a) * t;

        /// <summary>A camera. Low: where the sun goes down.</summary>
        public struct Shot { public Vector3 Eye, Look, Low; public float Fov; }

        // ---------------------------------------------------------------- 1: the station, and who's on its notice board

        /// <summary>The middle of the notice board: NOTICE in station.py, in the game's axes. It looks at the track.</summary>
        static readonly Vector3 board = new Vector3(-5.055f, TrainLine.Rail + 2.15f, 0f);
        /// <summary>How wide and tall a bill on it is, and how far from the board's middle.</summary>
        const float BillWide = 0.86f, BillTall = BillWide * 1040f / 800f, BillOff = 0.465f;

        /// <summary>Where a bill hangs: its middle, along the track (x) and up (y), and how wide and tall it is. x of the board itself: Board.</summary>
        public static Vector4 Bill(int who) => new Vector4(board.z + (who == 0 ? -BillOff : BillOff), board.y, BillWide, BillTall);
        public static float Board => board.x;

        /// <summary>How far the wind has the lower edge of a bill off the board, in metres.</summary>
        public static float Flap(int who, float t)
        {
            float s = t + who * 0.31f, gust = 0.25f + 0.75f * Smooth(Part(Track - 1.5f, Track - 0.9f, t)) + 0.5f * Smooth(Part(0f, 0.5f, t)) * (1f - Smooth(Part(1.2f, 2f, t)));
            return 0.085f * gust * (0.45f + 0.35f * Mathf.Sin(s * 5.1f) + 0.20f * Mathf.Sin(s * 13.7f + who));
        }

        /// <summary>Across the track, over the platform and up to the two bills.</summary>
        public static Shot Arrive(float t)
        {
            float k = Smooth(Part(0.4f, 3.3f, t)), on = Mathf.Max(0f, t - 3.0f);
            var look = Vector3.Lerp(new Vector3(-4.9f, TrainLine.Rail + 2.25f, -0.6f), board, Smooth(Part(0.4f, 2.7f, t)));
            var eye = Vector3.Lerp(new Vector3(3.4f, TrainLine.Rail + 1.35f, 8.2f), board + new Vector3(2.62f - 0.05f * on, 0f, 0.10f - 0.05f * on), k) + TrainEye.Rattle(t, 0.006f);
            return new Shot { Eye = eye, Look = look + TrainEye.Rattle(t + 3f, 0.004f), Fov = Mix(46f, 31f, k), Low = new Vector3(-0.50f, 0.055f, -1f).normalized };
        }

        // ---------------------------------------------------------------- 2: beside the track

        /// <summary>Where the train is: how far along it still has to come or has gone, and how far below the horizon it is.</summary>
        public static Vector3 Train(float t) => t >= Red ? Vector3.zero : new Vector3(0f, -7f * (1f - Risen(t)), Gone(t) - Front);
        /// <summary>It comes up over the horizon once the tumbleweed sits there.</summary>
        public static float Risen(float t) => Smooth(Part(Called - 0.45f, Called + 0.65f, t));
        /// <summary>How far its front is past the camera.</summary>
        public static float Gone(float t) => (t - Pass) * TrainLine.Speed;
        /// <summary>Its end, on the side of the camera.</summary>
        public static Vector3 Back(float t) => new Vector3(1.35f, TrainLine.Rail + 1.5f, Gone(t) - Long + 0.9f);
        /// <summary>Some of it is beside the camera.</summary>
        public static bool Passing(float t) => t > Pass - 0.1f && Gone(t) < Long + 2f;

        /// <summary>How high the ground is beside and between the rails: see Track() in desert.py.</summary>
        public static float Floor(float x)
        {
            x = Mathf.Abs(x);
            return TrainLine.Rail + (x < 1.3f ? -0.13f : x < 1.75f ? Mix(-0.17f, -0.22f, Part(1.3f, 1.75f, x)) : x < 2.5f ? Mix(-0.22f, -0.50f, Part(1.75f, 2.5f, x)) : Mix(-0.50f, -0.66f, Part(2.5f, 3.1f, x)));
        }

        public const float WeedSize = 1.15f;

        /// <summary>The tumbleweed: in from the left, over one rail, a rest, and on over the other.</summary>
        public static void Weed(float t, out Vector3 at, out Quaternion turn)
        {
            const float r = 0.36f * WeedSize, from = 4.9f, rail = 0.98f, rest = 0.16f, left = 0.06f;
            float x, hop, spin;
            if (t < Hop) { float k = Part(Track + 0.2f, Hop, t); x = Mix(from, rail, k); spin = (from - x) / r; hop = 0.26f * Mathf.Abs(Mathf.Sin(k * Mathf.PI * 2.5f)) * (1.1f - k); }
            else if (t < Sit) { float k = Part(Hop, Sit, t); x = Mix(rail, rest, k); spin = (from - rail) / r + k * 2f; hop = 0.34f * 4f * k * (1f - k); }
            else if (t < Gust)
            {
                float s = t - Sit;
                x = rest - (rest - left) * (1f - Mathf.Exp(-3f * s) * Mathf.Cos(7f * s)); spin = (from - rail) / r + 2f + (rest - x) / r;
                float fear = Part(Called + 0.2f, Gust, t); x += 0.012f * fear * Mathf.Sin(t * 61f); hop = 0.018f * fear * Mathf.Abs(Mathf.Sin(t * 47f)); // it has heard the train as well
            }
            else { float s = t - Gust; x = left - 0.9f * s - 3.4f * s * s; spin = (from - rail) / r + 2f + (rest - left) / r + (left - x) / r * 1.3f; hop = 0.62f * Mathf.Abs(Mathf.Sin(Mathf.Min(s * 3.4f, 40f))) + 0.1f * s; }
            at = new Vector3(x, Floor(x) + r + hop, -4.9f + 0.18f * (from - x));
            turn = Quaternion.Euler(0f, 0f, spin * Mathf.Rad2Deg) * Quaternion.Euler(20f, 35f, 0f);
        }

        /// <summary>It kicks up dust.</summary>
        public static bool Dusty(float t, float x) => t < Hop && t > Track + 0.3f || t > Gust && x > -7f;

        /// <summary>The camera lies in the stones. The engine turns its head as it goes by.</summary>
        public static Shot Beside(float t)
        {
            float shake = 0.004f * Part(Called + 1f, Pass - 0.6f, t) + 0.030f * Smooth(Part(Pass - 0.6f, Pass, t)), turned = Smooth(Part(Pass - 0.28f, Pass + 0.42f, t));
            float a = Mix(27f - 2.5f * Part(Track, Pass, t), 90f, turned) * Mathf.Deg2Rad, up = Mix(-0.055f, 0.40f, turned);
            var eye = new Vector3(2.55f, TrainLine.Rail + Mix(0.40f, 0.12f, turned), 0f) + TrainEye.Rattle(t * 3.1f, shake);
            return new Shot { Eye = eye, Look = eye + new Vector3(-Mathf.Sin(a), up, -Mathf.Cos(a)) + TrainEye.Rattle(t * 3.7f + 5f, shake * 0.8f), Fov = Mix(44f, 60f, turned), Low = new Vector3(-0.13f, 0.055f, -1f).normalized };
        }

        // ---------------------------------------------------------------- 3 and 4: eyes, and nothing else. They look, then narrow

        /// <summary>What a pair of eyes does. Aside: 1 as far to their right as it goes. Tight and Shut: 0 to 1.</summary>
        public struct Eyes { public float Aside, Tight, Shut, Zoom; }

        public static Eyes Stare(int who, float t)
        {
            float s = t - (who == 0 ? Red : Blue), all = who == 0 ? Blue - Red : Above - Blue, tight = Smooth(Part(all * 0.36f, all * 0.62f, s));
            return new Eyes
            {
                Aside = who == 0 ? 0.8f * Smooth(Part(0.35f, 0.5f, s)) * (1f - Smooth(Part(0.85f, 0.98f, s))) : 0f,
                Shut = who == 1 ? Smooth(Part(0.42f, 0.50f, s)) * (1f - Smooth(Part(0.54f, 0.64f, s))) : 0f,
                Tight = tight,
                Zoom = Mix(1f, 0.80f, Smooth(s / all)) - 0.05f * tight,
            };
        }

        /// <summary>hat and turned: where their hat is, which their eyes go by.</summary>
        public static Shot Close(int who, float t, float zoom, Vector3 hat, Quaternion turned)
        {
            Vector3 up = turned * Vector3.up, front = turned * Vector3.forward, right = turned * Vector3.right, at = hat + up * 0.021f + front * 0.09f;
            var eye = at + front * 1.10f + right * (who == 0 ? 0.10f : -0.10f) - up * 0.03f + TrainEye.Rattle(t, 0.0012f);
            return new Shot { Eye = eye, Look = at + TrainEye.Rattle(t + 3f, 0.0008f) + up * 0.004f, Fov = 6.0f * zoom, Low = (at - eye).normalized };
        }

        /// <summary>A light in each eye. side: -1 or 1.</summary>
        public static Vector3 Glint(in Eyes e, float side, Vector3 hat, Quaternion turned) =>
            hat + turned * new Vector3(side * 0.0364f + 0.0060f * e.Aside + 0.0024f, 0.0204f - 0.0038f * e.Tight, 0.1060f);

        /// <summary>Lit from the side, whoever it is.</summary>
        public static Vector3 Lit(int who, Quaternion turned) => (turned * new Vector3(who == 0 ? 0.62f : -0.62f, 0.50f, 0.55f)).normalized;

        // ---------------------------------------------------------------- 5: from above

        /// <summary>Where the two stand.</summary>
        public static Stand Stand(int who) => new Stand { At = new Vector3(who == 0 ? 0.10f : -0.10f, 0f, who == 0 ? -2.15f : 2.15f), Face = who == 0 ? 0f : 180f };

        /// <summary>Both of them, from the side and up until the camera looks straight down. The train is across the middle of the picture then, with room for a word on each side.</summary>
        public static Shot FromAbove(float t)
        {
            float k = Smooth(Part(Above - 0.5f, Set - 0.1f, t)), on = t - Set;
            float high = Mix(42f, 84f, k) * Mathf.Deg2Rad, off = Mix(6.6f, 12.4f, k) + (on > 0f ? on * 0.10f : 0f);
            var look = new Vector3(Mix(0f, 0.10f, k), Mix(0.7f, 0f, k), 0f);
            float jolt = on > 0f ? 0.05f * Mathf.Exp(-on * 7f) : 0f;
            var eye = look + new Vector3(Mathf.Cos(high), Mathf.Sin(high), 0f) * off + TrainEye.Rattle(t, 0.006f) + TrainEye.Rattle(t * 4f, jolt);
            return new Shot { Eye = eye, Look = look + TrainEye.Rattle(t * 4f + 2f, jolt), Fov = 40f, Low = new Vector3(-1f, 0f, 0f) };
        }

        // ---------------------------------------------------------------- what's done to the picture once it's printed: see TrainCut

        /// <summary>From one pair of eyes to the other, as quick as a whip. gone: how much of a picture's width it has moved on, below 0 while it still has to. smear: how much of it goes by in one picture.</summary>
        public static bool Whips(float t, out float gone, out float smear)
        {
            float At(float s) => Smooth((s - Blue + Whip) / (2f * Whip));
            gone = At(t) - (t < Blue ? 0f : 1f);
            smear = At(t + 0.020f) - At(t - 0.020f);
            return Mathf.Abs(t - Blue) < Whip;
        }

        // title.py from here
        /// <summary>Every letter on Title.png: its left and top edge and how wide it is there, and where its left edge belongs, from the middle of the picture and in heights of one.</summary>
        public static readonly Vector4[] Letters = { new Vector4(0f, 0f, 406f, -0.6066f), new Vector4(414f, 0f, 574f, -0.3517f), new Vector4(996f, 0f, 474f, 0.0152f), new Vector4(1478f, 0f, 436f, 0.3152f), new Vector4(0f, 460f, 355f, -0.6066f), new Vector4(363f, 460f, 441f, -0.3996f), new Vector4(812f, 460f, 463f, -0.1352f), new Vector4(1283f, 460f, 267f, 0.1440f), new Vector4(1558f, 460f, 470f, 0.2922f) };
        /// <summary>How large Title.png is, how tall a letter is on it with its shadow and the room round it, how much of that room is on each side, and how high the screen is that it was made for.</summary>
        public const float SheetWide = 2036f, SheetHigh = 912f, LetterTall = 452f, LetterRoom = 30f, MadeFor = 1496f;
        // to here

        /// <summary>How far to the side of where it belongs a letter still is, in widths of the picture. They roll in one at a time like carriages, LAST from the left and TRAIN from the right.</summary>
        public static float Off(int word, int n, float t)
        {
            float came = Stops(word, n), early = Mathf.Max(0f, came - t), late = Mathf.Max(0f, t - came);
            return (word == 0 ? -1f : 1f) * (early * 1.55f - 0.010f * Mathf.Exp(-late * 9f) * Mathf.Sin(late * 34f));
        }
    }
}
