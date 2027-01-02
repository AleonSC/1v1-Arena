using UnityEngine;

namespace Fair.Sim
{
    public sealed partial class Game
    {
        public const int Most = 22, Souls = 6;
        /// <summary>
        /// What there is to hit at this stop. Balloons: 1 is whole and grows for a moment, 2 has popped. Cups: 1 stands, 2 has fallen. Clowns: 1
        /// is well, N is how often it was hit, 2 has burst. Holes: 1 is shut, 2 is open, 3 has just been hit. The target under the hoop: 1
        /// lies face up, 2 has been turned over. The pad: 1.
        /// </summary>
        public readonly Target[] Main = new Target[Most];
        public readonly Target[] Strays = new Target[Track.Strays];
        public readonly Ghost[] Ghosts = new Ghost[Souls];
        /// <summary>The man whose stall it is. 1: he's down, 2: he has a look, 3: without his hat. N: how often he has looked.</summary>
        public Target Peek;
        /// <summary>How many times the cups have been stacked.</summary>
        public int Wave { get; private set; }
        int seen;
        float hidden;

        public Vector3 HatAt => Track.Hat(Peek.N) + Vector3.up * (0.45f * (Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Peek.T / 0.18f)) - 1f));

        void SetUp()
        {
            for (int i = 0; i < Most; i++) Main[i] = default;
            for (int i = 0; i < Strays.Length; i++) Strays[i] = new Target { State = Hard && At > 0 && At < 5 ? 1 : 0, Who = -1 };
            for (int i = 0; i < Souls; i++) Ghosts[i].On = false;
            Peek = new Target { State = At == 0 ? 1 : 0, Who = -1 };
            hidden = 4f;
            Wave = 0;
            switch (Stop)
            {
                case Stop.Balloons:
                    for (int i = 0; i < Rules.Balloons; i++) Main[i] = new Target { State = 1, Who = -1, T = 9f, N = (int)(Roll() * 4f) };
                    for (int k = 0; k < 6; k++) Paint(k % 2);
                    break;
                case Stop.Cups: Stack(); break;
                case Stop.Clowns: for (int i = 0; i < 5; i++) Main[i] = new Target { State = 1, Who = -1 }; break;
                case Stop.Holes: for (int i = 0; i < Track.Lanes * Track.Each; i++) Main[i] = new Target { State = 1, Who = -1, T = -Roll() * 1.5f, N = 1 }; break;
                default: Main[0] = new Target { State = 1, Who = -1 }; break;
            }
        }

        void Stack() { Wave++; for (int i = 0; i < Most; i++) Main[i] = new Target { State = 1, Who = -1 }; }

        /// <summary>One of those without a colour gets this one.</summary>
        void Paint(int who)
        {
            int start = (int)(Roll() * Rules.Balloons);
            for (int k = 0; k < Rules.Balloons; k++) { int i = (start + k) % Rules.Balloons; if (Main[i].State == 1 && Main[i].Who < 0) { Main[i].Who = who; return; } }
        }

        // ---------------------------------------------------------------- cups

        /// <summary>Three stacks: 3, 4 and 3 at the bottom. Which stack, row and place a cup has.</summary>
        public static void Cup(int i, out int stack, out int row, out int place, out int wide)
        {
            stack = i < 6 ? 0 : i < 16 ? 1 : 2;
            wide = stack == 1 ? 4 : 3;
            place = i - (stack == 0 ? 0 : stack == 1 ? 6 : 16);
            for (row = 0; place >= wide - row; row++) place -= wide - row;
        }
        public static Vector3 CupAt(int i)
        {
            Cup(i, out int stack, out int row, out int place, out int wide);
            return new Vector3((stack - 1) * 1.5f + (place - (wide - row - 1) * 0.5f) * 0.30f, 1.33f + row * 0.32f, 45.0f);
        }

        int Tumble(int first)
        {
            Cup(first, out int stack, out _, out _, out int wide);
            int from = stack == 0 ? 0 : stack == 1 ? 6 : 16, fell = 1;
            Main[first].State = 2; Main[first].T = 0f;
            // Whatever has nothing to stand on any more comes down as well
            for (int row = 1, below = from; row < wide; below += wide - row + 1, row++)
                for (int k = 0; k < wide - row; k++)
                {
                    int i = below + wide - row + 1 + k;
                    if (Main[i].State != 1 || Main[below + k].State == 1 && Main[below + k + 1].State == 1) continue;
                    Main[i].State = 2; Main[i].T = -0.05f * row; fell++;
                }
            return fell;
        }

        // ---------------------------------------------------------------- what they do by themselves

        /// <summary>How big a balloon is, 0 to 1.</summary>
        public float Blown(int i) { ref var t = ref Main[i]; return t.State != 1 ? 0f : t.T >= Rules.Swell ? 1f : Mathf.Clamp01(t.T / Rules.Swell); }

        /// <summary>Where a balloon is. Towards the end the rows won't keep still.</summary>
        public Vector3 BalloonAt(int i)
        {
            if (Sudden) return new Vector3(1.25f * Mathf.Sin(Time * 1.9f), 2.0f + 0.42f * Mathf.Sin(Time * 2.9f + 1f), Track.Board - 0.1f);
            var at = Track.Balloon(i);
            if (Hard) return at;
            float gone = Rules.Seconds - Left, slide = Mathf.Clamp01((gone - 20f) / 3f) * 0.16f + Mathf.Clamp01((gone - 45f) / 1.5f) * 0.12f;
            at.x += slide * Mathf.Sin(gone * (gone > 45f ? 2.3f : 1.5f) - (gone > 45f ? 36f : 0f)) * (Track.Row(i) == 1 ? -1f : 1f);
            return at;
        }

        /// <summary>Where one of the main targets is now, and how big. False: it can't be hit.</summary>
        public bool Spot(int i, out Vector3 at, out float size)
        {
            at = Vector3.zero; size = 0f;
            ref var t = ref Main[i];
            switch (Stop)
            {
                case Stop.Balloons: at = BalloonAt(i); size = Rules.Round * Mathf.Max(0.35f, Blown(i)) * 1.08f; return t.State == 1 && t.T > 0.15f;
                case Stop.Cups: at = CupAt(i); size = 0.155f; return t.State == 1;
                case Stop.Clowns: at = Track.Clown(i); size = 0.24f; return t.State == 1;
                case Stop.Holes: at = Track.Hole(i); size = Track.HoleSize(i); return t.State > 0;
                case Stop.Hoop: at = Track.Bullseye(Since); size = Track.Circles[2]; return t.State == 1;
                default: at = Track.Pad; size = 0.5f; return t.State == 1;
            }
        }

        /// <summary>Worth a shot at this moment.</summary>
        public bool Open(int i)
        {
            if (Stop == Stop.Clowns) return Main[i].State == 1 && Track.Mouth(i, Since) > 0.35f;
            if (Stop == Stop.Holes) return Main[i].State == 2;
            return Main[i].State == 1;
        }

        bool Empty()
        {
            if (Stop == Stop.Holes || Stop == Stop.Hoop) return false;
            for (int i = 0; i < Most; i++) if (Main[i].State == 1) return false;
            return Stop != Stop.Cups || Wave > 1;
        }

        void Targets(float dt)
        {
            for (int i = 0; i < Most; i++) if (Main[i].State != 0) Main[i].T += dt;
            for (int i = 0; i < Strays.Length; i++) if (Strays[i].State != 0) Strays[i].T += dt;
            for (int i = 0; i < Souls; i++) if (Ghosts[i].On && (Ghosts[i].T += dt) > Ghost.Lasts) Ghosts[i].On = false;
            Peek.T += dt;
            if (!Judge || Over) return;
            switch (Stop)
            {
                case Stop.Balloons:
                    if (!Hard && !Sudden) Refill();
                    if (Peek.State == 1 && Peek.T > hidden && !Sudden) { Peek.State = 2; Peek.T = 0f; Peek.N = (Peek.N + 1 + (int)(Roll() * 2f)) % 3; }
                    else if (Peek.State == 2 && Peek.T > 1.35f || Peek.State == 3 && Peek.T > 1.4f) { hidden = Peek.State == 3 ? 8f : 3.5f + 4f * Roll(); Peek.State = 1; Peek.T = 0f; Peek.Who = -1; }
                    break;
                case Stop.Cups:
                    if (Wave > 1) break;
                    int up = 0; float last = 9f;
                    for (int i = 0; i < Most; i++) { if (Main[i].State == 1) up++; else last = Mathf.Min(last, Main[i].T); }
                    // Somebody stacks them once more, with shaking hands: not before the other one is there, unless that takes ages
                    if (up == 0 && last > (There[0] && There[1] ? 0.9f : 4f)) { Stack(); Tell(Ev.Wave, 0, CupAt(8)); }
                    break;
                case Stop.Hoop: if (Main[0].State == 2 && Main[0].T > Track.Flip) { Main[0].State = 1; Main[0].T = 0f; } break;
                case Stop.Holes:
                    for (int i = 0; i < Track.Lanes * Track.Each; i++)
                    {
                        ref var t = ref Main[i];
                        // N: how long until it changes, in tenths of a second
                        if (t.T < t.N * 0.1f) continue;
                        bool opens = t.State == 1;
                        t.State = opens ? 2 : 1; t.T = 0f; t.Who = -1;
                        t.N = (int)(10f * (opens ? 2.6f - 0.35f * (i % Track.Each) + 0.6f * Roll() : 1.5f + 0.6f * (i % Track.Each) + 2.6f * Roll()));
                    }
                    break;
            }
        }

        /// <summary>New ones are blown up where others have gone.</summary>
        void Refill()
        {
            for (int i = 0; i < Rules.Balloons; i++)
            {
                if (Main[i].State != 2 || Main[i].T < 1.6f + 1.8f * Track.Any(i + seen, 41)) continue;
                int whole = 0, red = 0, blue = 0;
                for (int k = 0; k < Rules.Balloons; k++) if (Main[k].State == 1) { whole++; if (Main[k].Who == 0) red++; else if (Main[k].Who == 1) blue++; }
                seen++;
                Main[i] = new Target { State = 1, Who = -1, N = (int)(Roll() * 4f) };
                // As many of the one colour as of the other, sooner or later
                if (red + blue < 6 && Roll() < 0.5f) Main[i].Who = red < blue ? 0 : red > blue ? 1 : Roll() < 0.5f ? 0 : 1;
            }
        }

        // ---------------------------------------------------------------- shooting

        /// <summary>Where the picture of this one is taken from: that's where shots are lined up as well.</summary>
        public Vector3 Eye(Toon p)
        {
            if (p.Act == Act.Booth) return Track.BoothEye;
            if (p.Act == Act.Perch) return Track.HoopEye(p.Who);
            var turn = Quaternion.Euler(0f, p.Yaw, 0f);
            float up = p.Act == Act.Climb ? 1.25f : p.Act == Act.Ride ? 1.75f : 1.45f;
            // Over the right shoulder. At the hammer it's blue's left one, so that neither has further to turn
            float side = Stop == Stop.Hammer && p.Who == 1 ? -0.62f : 0.62f;
            var at = p.Pos + Vector3.up * (up + p.Lag) + turn * Vector3.right * side - Quaternion.Euler(-p.Pitch * 0.8f, p.Yaw, 0f) * Vector3.forward * p.Back;
            at.y = Mathf.Max(at.y, p.Pos.z > Track.StageFrom && p.Pos.z < Track.StageTo && At <= 2 ? Track.Stage + 0.4f : 0.4f);
            return at;
        }

        public static Vector3 Way(Toon p, float yaw, float pitch)
        {
            if (p.Act == Act.Perch) return new Vector3(Mathf.Tan(yaw * Mathf.Deg2Rad), -1f, Mathf.Tan(pitch * Mathf.Deg2Rad)).normalized;
            float y = yaw * Mathf.Deg2Rad, up = pitch * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(y) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Cos(y) * Mathf.Cos(up));
        }
        public static Vector3 Way(Toon p) => Way(p, p.Yaw + p.Kick.x, p.Pitch + p.Kick.y);

        /// <summary>Which way they'd have to look to see that spot in the middle.</summary>
        public void Angles(Toon p, Vector3 at, out float yaw, out float pitch)
        {
            // The eye moves as they turn, so this takes a few goes
            var q = new Toon(p.Who) { Pos = p.Pos, Act = p.Act, Back = p.Back, Yaw = p.Yaw, Pitch = p.Pitch };
            for (int i = 0; i < 3; i++)
            {
                var d = at - Eye(q);
                if (p.Act == Act.Perch) { q.Yaw = Mathf.Atan2(d.x, -d.y) * Mathf.Rad2Deg; q.Pitch = Mathf.Atan2(d.z, -d.y) * Mathf.Rad2Deg; }
                else { q.Yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; q.Pitch = Mathf.Atan2(d.y, Mathf.Sqrt(d.x * d.x + d.z * d.z)) * Mathf.Rad2Deg; }
            }
            yaw = q.Yaw; pitch = q.Pitch;
        }

        /// <summary>Can this one shoot at anything now?</summary>
        public bool Armed(Toon p) => p.Steady && !(p.Act == Act.Foot && p.Pos.z < -5f);
        /// <summary>The targets of this stop are within reach of them.</summary>
        public bool Faces(Toon p) => There[p.Who];

        void Gun(Toon p, Stick s, float dt)
        {
            p.Cool = Mathf.Max(0f, p.Cool - dt);
            if (p.Loading > 0f && (p.Loading -= dt) <= 0f) { p.Loading = 0f; p.Ammo = Rules.Shots; Tell(Ev.Loaded, p.Who, p.Pos); }
            if (Over || Struck > 0f) return;
            bool pressed = s.Fire && !p.Held.Fire;
            if (p.Loaded && (s.Reload && !p.Held.Reload && p.Ammo < Rules.Shots || p.Ammo <= 0)) { p.Loading = Rules.Reload; Tell(Ev.Reload, p.Who, p.Pos); return; }
            if (!s.Fire || p.Cool > 0f || !Armed(p)) return;
            if (!p.Loaded) { if (pressed) Tell(Ev.Click, p.Who, p.Pos); return; }
            p.Ammo--; p.Fired++;
            p.Cool = pressed ? Rules.Between : Rules.Between * 1.25f;
            Shoot(p);
        }

        void Shoot(Toon p)
        {
            Vector3 eye = Eye(p), way = Way(p);
            float near = p.Act == Act.Booth || p.Act == Act.Perch ? 0.1f : p.Back * 0.8f, best = Rules.Range;
            int kind = 0, what = -1; // 1: main, 2: stray, 3: ghost, 4: hat, 5: the hammer
            void Try(Vector3 at, float size, int k, int i) { if (Meets(eye, way, at, size, out float far) && far > near && far < best) { best = far; kind = k; what = i; } }
            if (Faces(p) && Stop != Stop.Hoop && Stop != Stop.Hammer) for (int i = 0; i < Most; i++) if (Spot(i, out var at, out float size)) Try(at, size, 1, i);
            for (int i = 0; i < Strays.Length; i++) if (Strays[i].State == 1) Try(Track.Stray(At, i, Since), Track.StraySize(At), 2, i);
            for (int i = 0; i < Souls; i++) if (Ghosts[i].On && Ghosts[i].T > Ghost.Safe) Try(Ghosts[i].At, Ghost.Radius, 3, i);
            if (Peek.State == 2) Try(HatAt + Vector3.up * 0.13f, 0.27f, 4, 0);
            if (Stop == Stop.Hammer && Faces(p)) Try(Track.Pad, Track.PadSize, 5, 0);
            if (p.Act == Act.Perch) { Through(p, eye, way); return; }
            var end = eye + way * best;
            if (kind == 0) end = Miss(p, eye, way);
            Tell(Ev.Shot, p.Who, end, kind > 0 ? 1 : 0);
            if (!Judge || kind == 0) return;
            if (kind == 1) Hit(p, what, end);
            else if (kind == 2)
            {
                Strays[what].State = 2; Strays[what].T = 0f; Strays[what].Who = p.Who;
                Count(p, Rules.Stray, Ev.Stray, Track.Stray(At, what, Since), what);
            }
            else if (kind == 3) { Ghosts[what].On = false; Count(p, Rules.Ghost, Ev.Ghost, Ghosts[what].At, what); }
            else if (kind == 5) Ring(p);
            else { Peek.State = 3; Peek.T = 0f; Peek.Who = p.Who; Count(p, Rules.Hat, Ev.Hat, HatAt + Vector3.up * 0.2f, 0); }
        }

        void Count(Toon p, int points, Ev kind, Vector3 at, int what)
        {
            if (Hurry) points *= 2;
            p.Hits++;
            Give(p, points);
            Tell(kind, p.Who, at, points, what);
        }

        void Hit(Toon p, int i, Vector3 end)
        {
            ref var t = ref Main[i];
            Spot(i, out var at, out _);
            switch (Stop)
            {
                case Stop.Balloons:
                    int worth = t.Who == p.Who ? Rules.Own : Rules.Plain;
                    t.State = 2; t.T = 0f; t.Who = p.Who;
                    Count(p, worth, Ev.Pop, at, i);
                    if (Sudden) { Finish(p.Who); return; }
                    for (int k = 0; k < Souls; k++) if (!Ghosts[k].On) { Ghosts[k] = new Ghost { On = true, From = at }; break; }
                    break;
                case Stop.Cups:
                    int fell = Tumble(i);
                    Count(p, fell * Rules.Cup, Ev.Cup, at, i);
                    break;
                case Stop.Clowns:
                    if (!Open(i)) { Tell(Ev.Clunk, p.Who, end, 0, i); return; }
                    t.N++; t.T = 0f; t.Who = p.Who;
                    if (t.N < Rules.Full) Count(p, Rules.Clown, Ev.Clown, at, i);
                    else { t.State = 2; Count(p, Rules.Burst, Ev.Burst, at + Vector3.up * 0.7f, i); }
                    break;
                case Stop.Holes:
                    if (t.State != 2) { Tell(Ev.Clunk, p.Who, end, 0, i); return; }
                    t.State = 3; t.T = 0f; t.Who = p.Who; t.N = 7;
                    Count(p, Rules.Holes[i % Track.Each], Ev.Hole, at, i);
                    break;
            }
        }

        /// <summary>From above, and only what goes through the ring counts.</summary>
        void Through(Toon p, Vector3 eye, Vector3 way)
        {
            var ring = eye + way * ((eye.y - Track.Ring.y) / -way.y);
            float off = new Vector2(ring.x - Track.Ring.x, ring.z - Track.Ring.z).magnitude;
            if (off > Track.RingSize - 0.03f && off < Track.RingSize + 0.12f) { Tell(Ev.Shot, p.Who, ring, 0); Tell(Ev.Clunk, p.Who, ring); return; }
            var ground = eye + way * ((eye.y - 0.05f) / -way.y);
            bool in_ = off < Track.RingSize;
            float miss = (ground - Track.Bullseye(Since)).magnitude;
            int circle = !in_ || Main[0].State != 1 ? 9 : miss < Track.Circles[0] ? 0 : miss < Track.Circles[1] ? 1 : miss < Track.Circles[2] ? 2 : 9;
            Tell(Ev.Shot, p.Who, ground, circle < 9 ? 1 : 0, in_ ? 1 : 0);
            if (circle < 9 && Judge) { Main[0].State = 2; Main[0].T = 0f; Main[0].Who = p.Who; Count(p, Rules.Bull[circle], Ev.Swish, ground, circle); }
        }

        /// <summary>The hammer's pad. Only the first one to hit it gets the bonus; should they both in the very same step, both do.</summary>
        void Ring(Toon p)
        {
            if (Struck < 0f) { Struck = 0f; First = p.Who; Tell(Ev.Ding, p.Who, Track.Pad); }
            else First = -1;
            p.Rang = true;
            Count(p, Rules.Bonus, Ev.Pad, Track.Pad, 0);
        }

        static bool Meets(Vector3 eye, Vector3 way, Vector3 at, float size, out float far)
        {
            var d = at - eye;
            far = Vector3.Dot(d, way);
            float off = d.sqrMagnitude - far * far;
            if (far <= 0f || off > size * size) return false;
            far -= Mathf.Sqrt(size * size - off);
            return true;
        }

        /// <summary>What a shot that hits nothing ends in.</summary>
        Vector3 Miss(Toon p, Vector3 eye, Vector3 way)
        {
            float far = Rules.Range;
            void Plane(float z, float high, float wide) { float t = way.z > 0.01f ? (z - eye.z) / way.z : -1f; if (t <= 0.5f || t >= far) return; var q = eye + way * t; if (Mathf.Abs(q.x) < wide && q.y > 0f && q.y < high) far = t; }
            if (At == 0) Plane(Track.Wall, 2.9f, 1.9f);
            if (At == 1) Plane(45.55f, 3f, 2.6f);
            if (At == 2) Plane(Track.Clowns + 0.3f, 6.5f, 3.4f);
            if (At == 3) Plane(Track.Machines + 0.8f, 4.4f, 3.4f);
            if (At <= 4) Plane(Track.Shelf, Track.ShelfHigh, 3.2f);
            Plane(226.7f, 6f, 1.2f);
            if (way.y < -0.001f) { float t = -eye.y / way.y; if (t > 0.5f && t < far) far = t; }
            return eye + way * far;
        }
    }
}
