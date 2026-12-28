using System;
using System.Globalization;
using UnityEngine;

namespace Den.Sim
{
    public enum Age { Egg, Baby, Kid, Grown }
    /// <summary>What it beeps for.</summary>
    public enum Want { Nothing, Food, Bath, Fun, Medicine, Dark }

    /// <summary>
    /// A creature in a plastic egg. It hatches, eats, makes a mess, gets bored, sleeps at night and grows up, whether anybody plays or not: it goes by the clock on the wall.
    /// How well it's looked after decides what it grows into. It never dies: whoever neglects it for long finds it ill, dirty and very offended.
    /// </summary>
    public sealed class Pet
    {
        /// <summary>One of the two in the catalogue, by the name of its model.</summary>
        public readonly bool Space;
        /// <summary>From 0 to 1, 1 being as good as it gets.</summary>
        public float Food = 0.6f, Fun = 0.6f, Clean = 1f;
        /// <summary>What lies about on its floor.</summary>
        public int Mess;
        public bool Ill, Dark;
        /// <summary>How well it has been looked after so far, 0 to 1.</summary>
        public float Care = 0.6f;
        /// <summary>When it was bought and when it was last looked at, in seconds since 1970.</summary>
        public double Born, Seen;
        /// <summary>Sweets in the last few hours, and hours until the next mess.</summary>
        float sweets, until = 1.5f;
        public int Wins;

        const float Hour = 3600f;
        public const float HatchTime = 120f, BabyTime = 2f * Hour, KidTime = 40f * Hour;
        public const int MostMess = 4;
        /// <summary>It sleeps from then until then, by the clock where it lives.</summary>
        public const int Bed = 21, Up = 7;

        public Pet(bool space, double now) { Space = space; Born = Seen = now; }

        public float Old => (float)Math.Max(0, Seen - Born);
        public Age Age => Old < HatchTime ? Age.Egg : Old < HatchTime + BabyTime ? Age.Baby : Old < HatchTime + BabyTime + KidTime ? Age.Kid : Age.Grown;
        public int Days => (int)(Old / (24f * Hour));
        /// <summary>It has turned out well, if it's grown. It can still change.</summary>
        public bool Lovely => Care >= 0.5f;
        /// <summary>By the clock where it lives. hour: 0 to 24.</summary>
        public bool Sleeps(float hour) => Age != Age.Egg && (hour >= Bed || hour < Up);

        public string Name => Age == Age.Egg ? "An egg" : Space ? Age == Age.Baby ? "Blip" : Age == Age.Kid ? "Blorp" : Lovely ? "Captain Blorp" : "Grumblorp" : Age == Age.Baby ? "Pip" : Age == Age.Kid ? "Pippin" : Lovely ? "Sir Pippin" : "Grumpin";

        /// <summary>What's most urgent.</summary>
        public Want Wants(float hour)
        {
            if (Age == Age.Egg) return Want.Nothing;
            if (Sleeps(hour)) return Dark ? Want.Nothing : Want.Dark;
            return Ill ? Want.Medicine : Food < 0.25f ? Want.Food : Mess >= 2 || Clean < 0.25f ? Want.Bath : Fun < 0.25f ? Want.Fun : Want.Nothing;
        }

        /// <summary>How it feels, 0 to 1.</summary>
        public float Mood => Ill ? 0.1f : Mathf.Clamp01((Food + Fun + Clean) / 3f - 0.08f * Mess);

        /// <summary>Time goes by up to now, whether anyone was there or not. zone: how many hours the clock on the wall is ahead of the world's.</summary>
        public void Live(double now, float zone)
        {
            if (now < Seen) { Seen = now; if (Born > now) Born = now; return; } // somebody has turned the clock back
            double left = Math.Min(now - Seen, 14 * 24 * Hour);
            Seen = now - left;
            while (left > 0)
            {
                float dt = (float)Math.Min(left, 600);
                left -= dt; Seen += dt;
                if (Age == Age.Egg) continue;
                float h = dt / Hour, hour = (float)(((Seen / Hour + zone) % 24 + 24) % 24);
                bool asleep = Sleeps(hour);
                if (!asleep) Dark = false; // it gets up, and turns on the light itself
                float slow = asleep ? 0.15f : 1f;
                Food = Mathf.Max(0f, Food - h * slow / 9f);
                Fun = Mathf.Max(0f, Fun - h * slow / 7f);
                Clean = Mathf.Max(0f, Clean - h * slow * (0.05f + 0.10f * Mess));
                sweets = Mathf.Max(0f, sweets - h * 0.5f);
                if (!asleep && Food > 0f && (until -= h) <= 0f) { until = 3.5f; Mess = Math.Min(MostMess, Mess + 1); }
                if (Mess >= 2 && Clean <= 0f || sweets > 4f) Ill = true;
                float well = Ill ? 0f : Mood > 0.45f && !(asleep && !Dark && hour > Bed + 1) ? 1f : Mood * 1.2f;
                Care = Mathf.Lerp(Care, well, 1f - Mathf.Exp(-h / 30f));
            }
        }

        // ---- what you can do. Each says what comes of it, and whether anything did.

        public bool Meal(float hour, out string says)
        {
            if (!Awake(hour, out says)) return false;
            if (Ill) { says = "It turns its head away. It's ill."; return false; }
            if (Food > 0.92f) { says = "It's full. It shakes its head."; return false; }
            Food = Mathf.Min(1f, Food + 0.4f); until = Mathf.Min(until, 1.5f);
            says = Space ? "Moon cheese. Its favorite." : "A whole rice ball, gone in three bites.";
            return true;
        }

        public bool Treat(float hour, out string says)
        {
            if (!Awake(hour, out says)) return false;
            if (Ill) { says = "Not even candy. It must be really ill."; return false; }
            Food = Mathf.Min(1f, Food + 0.08f); Fun = Mathf.Min(1f, Fun + 0.12f); sweets += 1f;
            says = sweets > 3f ? "Its tummy rumbles. No more candy!" : "Candy! It does a little dance.";
            if (sweets > 4f) { Ill = true; says = "That was one candy too many. Now it's ill."; }
            return true;
        }

        public bool Wash(out string says)
        {
            says = Age == Age.Egg ? "It's an egg. It's clean." : Mess == 0 && Clean > 0.9f ? "It's clean already." : "Splash! Good as new.";
            if (Age == Age.Egg || Mess == 0 && Clean > 0.9f) return false;
            Mess = 0; Clean = 1f;
            return true;
        }

        public bool Heal(out string says)
        {
            says = Ill ? "Yuck! But it feels better." : "It isn't ill.";
            if (!Ill) return false;
            Ill = false; sweets = 0f; Fun = Mathf.Max(Fun, 0.3f); Food = Mathf.Max(Food, 0.2f); Clean = Mathf.Max(Clean, 0.3f); Mess = Math.Min(Mess, 2);
            return true;
        }

        public bool Switch(float hour, out string says)
        {
            Dark = !Dark;
            says = Dark ? Sleeps(hour) ? "Good night." : "It's the middle of the day!" : Sleeps(hour) ? "Hey! It was asleep." : "Good morning.";
            if (Dark && !Sleeps(hour)) Dark = false;
            return true;
        }

        /// <summary>It can play: it's awake, well and not starving.</summary>
        public bool Ready(float hour, out string says)
        {
            if (!Awake(hour, out says)) return false;
            says = Ill ? "It's too ill to play." : Food < 0.05f ? "It's too hungry to play." : null;
            return says == null;
        }

        /// <summary>A game of Left or Right is over: it was guessed this many times out of five.</summary>
        public void Played(int right)
        {
            Fun = Mathf.Min(1f, Fun + 0.12f + 0.09f * right); Food = Mathf.Max(0f, Food - 0.03f);
            if (right >= 3) Wins++;
        }

        bool Awake(float hour, out string says)
        {
            says = Age == Age.Egg ? "It's still an egg. Give it a minute or two." : Sleeps(hour) ? "Shh. It's asleep." : null;
            return says == null;
        }

        // ---- saved, and told to whoever visits

        static string N(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);
        public string Save() => string.Join("|", "1", N(Born), N(Seen), N(Food), N(Fun), N(Clean), N(Care), N(sweets), N(until), Mess.ToString(CultureInfo.InvariantCulture), Ill ? "1" : "0", Dark ? "1" : "0", Wins.ToString(CultureInfo.InvariantCulture));

        /// <summary>Null if there's none yet, or it can't be read.</summary>
        public static Pet Load(string text, bool space)
        {
            var w = (text ?? "").Split('|');
            if (w.Length != 13 || w[0] != "1") return null;
            var n = new double[13];
            for (int i = 1; i < 13; i++) if (!double.TryParse(w[i], NumberStyles.Float, CultureInfo.InvariantCulture, out n[i]) || double.IsNaN(n[i]) || double.IsInfinity(n[i])) return null;
            float Part(int i) => Mathf.Clamp01((float)n[i]);
            return new Pet(space, n[1])
            {
                Seen = Math.Max(n[1], n[2]), Food = Part(3), Fun = Part(4), Clean = Part(5), Care = Part(6), sweets = Mathf.Clamp((float)n[7], 0f, 9f), until = Mathf.Clamp((float)n[8], 0f, 9f),
                Mess = (int)Math.Max(0, Math.Min(MostMess, n[9])), Ill = n[10] > 0, Dark = n[11] > 0, Wins = (int)Math.Max(0, Math.Min(99999, n[12])),
            };
        }

        // ------------------------------------------------------------------ its screen: 40 dots wide and 28 high, each on or off

        public const int Wide = 40, Tall = 28;

        /// <summary>What it does just now, for the picture.</summary>
        public enum Act { Idle, Eats, Candy, Washes, Heals, Cheers, Sulks, Left, Right }

        /// <summary>Draws it all. t: seconds, for what moves. act, done: what's going on, and how far that has got, 0 to 1.</summary>
        public void Draw(bool[] dots, float t, float hour, Act act = Act.Idle, float done = 0f)
        {
            Array.Clear(dots, 0, dots.Length);
            bool night = Sleeps(hour);
            if (night && Dark)
            {
                for (int i = 0; i < dots.Length; i++) dots[i] = true;
                Stamp(dots, Zs, 24, 5 + (int)(t * 1.2f) % 2, false);
                Stamp(dots, Zs, 30, 2 + (int)(t * 1.2f + 1f) % 2, false);
                return;
            }
            for (int x = 0; x < Wide; x++) dots[(Tall - 1) * Wide + x] = true; // the ground
            var it = Shape;
            int wide = it[0].Length, tall = it.Length, floor = Tall - 1;
            bool tick = (int)(t * 2f) % 2 == 0;
            // It wanders to and fro, a dot at a time.
            float to = act == Act.Idle && !night && !Ill && Age != Age.Egg ? Mathf.Sin(t * 0.37f) * 0.7f + Mathf.Sin(t * 0.83f) * 0.3f : 0f;
            int at = (Wide - wide) / 2 + Mathf.RoundToInt(to * (Wide - wide - 4) * 0.5f), hop = 0;
            if (act == Act.Cheers || act == Act.Candy) hop = Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(t * 9f)) * 4f);
            else if (Age == Age.Egg) at += Old > HatchTime - 25f && tick ? 1 : 0; // any moment now
            else if (act == Act.Idle && !night && tick) hop = 1;
            if (act == Act.Left) at -= 5;
            if (act == Act.Right) at += 5;
            if (act == Act.Eats) Stamp(dots, Meals[Space ? 1 : 0], at - 9, floor - 7, true, Mathf.FloorToInt(done * 4f));
            bool shut = night || act == Act.Washes || Mathf.Repeat(t, 3.7f) < 0.16f, open = act == Act.Eats && tick || act == Act.Cheers || act == Act.Candy;
            for (int y = 0; y < tall; y++)
                for (int x = 0; x < wide; x++)
                {
                    char c = it[y][x];
                    int px = at + x, py = floor - tall - hop + y;
                    if (c == '#') Dot(dots, px, py);
                    else if (c == 'e') { Dot(dots, px, py); if (!shut) Dot(dots, px, py - 1); }
                    else if (c == 'm') { Dot(dots, px, py + (open ? 1 : 0)); if (open) Dot(dots, px, py - 1); }
                    else if (c == 's' && Mood < 0.35f) Dot(dots, px, py); // the corners of its mouth hang
                    else if (c == 'u' && Mood >= 0.35f) Dot(dots, px, py); // or they don't
                }
            for (int i = 0; i < Mess && act != Act.Washes; i++) Stamp(dots, Heap, 1 + i % 2 * 8 + (i > 1 ? 23 : 0), floor - 6, true, tick ? 0 : -1);
            if (Ill) Stamp(dots, Skull, Math.Min(Wide - 8, at + wide + 1), floor - tall - 1, true);
            if (night) Stamp(dots, Zs, at + wide, floor - tall - 3 + (tick ? 1 : 0), true);
            if (act == Act.Washes)
                for (int x = 0; x < Wide; x++) { int y = (int)(done * (Tall + 6)) - 3 + (int)(2f * Mathf.Sin(x * 0.7f + t * 8f)); for (int k = 0; k < 3; k++) Dot(dots, x, y - k * 2); }
            if (act == Act.Heals) Stamp(dots, Cross, Wide / 2 - 3, 1, tick);
        }

        static void Dot(bool[] dots, int x, int y) { if (x >= 0 && y >= 0 && x < Wide && y < Tall) dots[y * Wide + x] = true; }

        /// <summary>less: how many of its columns are gone already, from the right.</summary>
        static void Stamp(bool[] dots, string[] shape, int x0, int y0, bool on, int less = 0)
        {
            for (int y = 0; y < shape.Length; y++)
                for (int x = 0; x < shape[y].Length - Math.Max(0, less) * 2; x++)
                {
                    if (shape[y][x] != '#') continue;
                    int px = x0 + x + (less < 0 && y < 2 ? 1 : 0), py = y0 + y;
                    if (px >= 0 && py >= 0 && px < Wide && py < Tall) dots[py * Wide + px] = on;
                }
        }

        public string[] Shape => Age == Age.Egg ? Eggs[Space ? 1 : 0] : Age == Age.Baby ? Babies[Space ? 1 : 0] : Age == Age.Kid ? Kids[Space ? 1 : 0] : Grown[(Space ? 2 : 0) + (Lovely ? 0 : 1)];

        // '#' is a dot, 'e' an eye, 'm' its mouth, 'u' and 's' the corners of that when it's happy and when it isn't.
        static readonly string[][] Eggs =
        {
            new[] { "....####....", "..##....##..", ".#..##....#.", ".#..##....#.", "#......##..#", "#......##..#", "#..........#", "#.##.......#", "#.##....#..#", ".#.....##.#.", ".#........#.", "..##....##..", "....####...." },
            new[] { "....####....", "..##....##..", ".#...#....#.", ".#..###...#.", "#....#.....#", "#.......#..#", "#..........#", "#..#.......#", "#.###..#...#", ".#.#..###.#.", ".#.....#..#.", "..##....##..", "....####...." },
        };
        static readonly string[][] Babies =
        {
            new[] { "...##...", "..####..", ".#....#.", "#.e..e.#", "#.u..u.#", "#..mm..#", ".#s..s#.", "..####.." },
            new[] { "#......#", ".#.##.#.", "..####..", ".#....#.", "#..ee..#", "#.u..u.#", ".#.mm.#.", "..####.." },
        };
        static readonly string[][] Kids =
        {
            new[] { ".##......##.", "#..#....#..#", "#..######..#", ".#........#.", "#..e....e..#", "#..........#", "#...u..u...#", "#....mm....#", "#...s..s...#", ".#........#.", "..########..", "..##....##.." },
            new[] { "##........##", "##........##", "..#..##..#..", "...######...", "..#......#..", ".#...ee...#.", ".#........#.", "#...u..u...#", "#....mm....#", ".#..s..s..#.", "..########..", ".#.#.##.#.#." },
        };
        static readonly string[][] Grown =
        {
            new[] { "..##......##..", ".#..#....#..#.", ".#..#....#..#.", ".#..######..#.", "..#........#..", ".#..e....e..#.", ".#....##....#.", ".#...u..u...#.", ".#....mm....#.", "..#..s..s..#..", ".############.", "#..#..##..#..#", "#..#......#..#", ".##.######.##.", "...##....##..." },
            new[] { "..#........#..", ".#.#......#.#.", ".#..######..#.", "..#........#..", ".#.##....##.#.", ".#..e....e..#.", ".#...####...#.", ".#..#u..u#..#.", ".#..#.mm.#..#.", "..#..s..s..#..", "...########...", "..#.#.##.#.#..", ".#..######..#.", "...##....##..." },
            new[] { "#............#", ".#..######..#.", "..##......##..", ".#..........#.", "#....####....#", "#...#.ee.#...#", "#....####....#", ".#..u....u..#.", ".#...mmmm...#.", "..#.s....s.#..", "...########...", ".###..##..###.", "...#......#...", "...########...", "..#..#..#..#.." },
            new[] { "..#..#..#..#..", "...########...", "..#........#..", ".#..######..#.", "#...#.ee.#...#", "#...######...#", "#...u....u...#", "#....mmmm....#", ".#..s....s..#.", "..##########..", ".#.#.#..#.#.#.", "#..#..##..#..#", "..#..#..#..#.." },
        };
        static readonly string[][] Meals =
        {
            new[] { "...##...", "..#..#..", ".#....#.", "#......#", "#.####.#", "#.####.#", "########" },
            new[] { ".....##.", "...##..#", ".##....#", "########", "#..#...#", "#....#.#", "########" },
        };
        static readonly string[] Zs = { "####", "..#.", ".#..", "####" }, Heap = { "...#...", "..#....", "...#...", "..###..", ".#####.", "#######" },
            Skull = { ".#####.", "#######", "#..#..#", "#######", ".##.##.", "..#.#.." }, Cross = { "..##..", "..##..", "######", "######", "..##..", "..##.." };
    }
}
