using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Robed
{
    /// <summary>
    /// Every pose of the two, from Resources/DressCode/Poses.bytes: plain text, which says at its top what each word means. A pose is a row of
    /// numbers here; the constants below say where in it is what.
    /// </summary>
    public static class DressPoses
    {
        public const int Hips = 0, HipTurn = 3, Chest = 6, Head = 9, HandL = 12, HandR = 15, ElbowL = 18, ElbowR = 21, FootL = 24, FootR = 29, KneeL = 34, KneeR = 37, Grip = 40, WristL = 42, WristR = 44, Many = 46;
        static readonly string[] words = { "h", "hr", "c", "d", "L", "R", "le", "re", "lf", "rf", "lk", "rk", "g", "lw", "rw" };
        static readonly int[] starts = { Hips, HipTurn, Chest, Head, HandL, HandR, ElbowL, ElbowR, FootL, FootR, KneeL, KneeR, Grip, WristL, WristR, Many };

        /// <summary>One key of a move: when it is reached, and how.</summary>
        public sealed class Key { public float At; public char How; public float[] Pose; }

        static readonly Dictionary<string, Key[]> moves = new Dictionary<string, Key[]>();
        static readonly Dictionary<string, float[]> rests = new Dictionary<string, float[]>();

        public static Key[] Of(string move) { Load(); return moves.TryGetValue(move, out var k) ? k : null; }
        /// <summary>How somebody in that robe stands.</summary>
        public static float[] Rest(string robe) { Load(); return rests[robe]; }

        static float[] Read(string[] from, int at, float[] rest)
        {
            var p = rest == null ? new float[Many] : (float[])rest.Clone();
            while (at < from.Length)
            {
                int w = Array.IndexOf(words, from[at++]);
                for (int i = starts[w]; i < starts[w + 1]; i++) p[i] = float.Parse(from[at++], CultureInfo.InvariantCulture);
            }
            return p;
        }

        static void Load()
        {
            if (moves.Count > 0) return;
            float[] guard = null;
            string name = null;
            var keys = new List<Key>();
            void Done() { if (name != null) moves[name] = keys.ToArray(); keys.Clear(); }
            foreach (string line in Encoding.UTF8.GetString(Resources.Load<TextAsset>("DressCode/Poses").bytes).Split('\n'))
            {
                if (line.Length == 0 || line[0] == '#') continue;
                var parts = line.Split(new[] { ' ', '\r' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0) continue;
                if (parts[0] == "guard") guard = Read(parts, 1, null);
                else if (parts[0] == "rest") rests[parts[1]] = Read(parts, 2, guard);
                else if (parts[0] == "move") { Done(); name = parts[1]; }
                else keys.Add(new Key { At = float.Parse(parts[0], CultureInfo.InvariantCulture), How = parts[1][0], Pose = Read(parts, 2, guard) });
            }
            Done();
        }

        static readonly int[] turns = { HipTurn + 1, Chest + 1, Head + 1, FootL + 3, FootR + 3 };
        /// <summary>Full turns are taken out of a pose, so that nobody spins back to get into the next one. too: another pose that goes with it.</summary>
        public static void Unwind(float[] p, float[] to, float[] too = null)
        {
            foreach (int i in turns) { float by = Mathf.Round((to[i] - p[i]) / 360f) * 360f; p[i] += by; if (too != null) too[i] += Mathf.Round((p[i] - too[i]) / 360f) * 360f; }
        }

        /// <summary>Hands as the chest has them before it, feet as the hips do, instead of as the fighter does. FromBody undoes it.</summary>
        public static void ToBody(float[] p)
        {
            foreach (int i in placed) { p[i] -= p[Hips]; p[i + 2] -= p[Hips + 2]; }
            Round(p, -1f);
        }
        public static void FromBody(float[] p)
        {
            Round(p, 1f);
            foreach (int i in placed) { p[i] += p[Hips]; p[i + 2] += p[Hips + 2]; }
        }
        static readonly int[] placed = { HandL, HandR, FootL, FootR }, upper = { HandL, HandR, ElbowL, ElbowR }, lower = { FootL, FootR, KneeL, KneeR };
        static void Round(float[] p, float way)
        {
            foreach (var (list, by) in new[] { (upper, p[Chest + 1]), (lower, p[HipTurn + 1]) })
            {
                float s = Mathf.Sin(by * Mathf.Deg2Rad) * way, c = Mathf.Cos(by * Mathf.Deg2Rad);
                foreach (int i in list) { float x = p[i], z = p[i + 2]; p[i] = x * c + z * s; p[i + 2] = z * c - x * s; }
            }
        }
    }
}
