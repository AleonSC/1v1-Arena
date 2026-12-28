using System.Collections.Generic;
using UnityEngine;

namespace Belt.Sim
{
    /// <summary>One model somewhere. Kind and Run are for the shader: 1 a belt and how far it has run, 2 a plate and which word is on it.</summary>
    public struct Piece
    {
        public string Model;
        public Vector3 At, Size;
        public Quaternion Turn;
        public int Kind;
        /// <summary>Whose colour it takes, or -1.</summary>
        public int Of;
        public float Run, Glow;
    }

    /// <summary>
    /// Where everything there is to see stands, worked out from the game alone. BeltView.cs draws it, and Tools/BeltFrames writes it down
    /// for the pictures that Art/Belt makes.
    /// </summary>
    public sealed class Stage
    {
        /// <summary>How long it takes a sign to rattle through to its next word, and how many plates fall on the way.</summary>
        public const float FlipTakes = 0.64f;
        const int Leaves = 4;
        const int TrashPlate = 12;
        static readonly Quaternion lean = Quaternion.Euler(24f, 0f, 0f);

        public readonly List<Piece> All = new List<Piece>();
        /// <summary>How high each model is, so that it can be turned over where it lies. Whoever has the models fills this in.</summary>
        public System.Func<string, float> HighOf = _ => 0.25f;

        void Add(string model, Vector3 at, Quaternion turn, float size = 1f, int kind = 0, int of = -1, float run = 0f, float glow = 0f) =>
            All.Add(new Piece { Model = model, At = at, Turn = turn, Size = Vector3.one * size, Kind = kind, Of = of, Run = run, Glow = glow });

        /// <summary>late: how far it is into the step after the last one, in seconds. hands: where each one's is right now, a step ahead or not.</summary>
        public void Set(Sorting g, Stick[] hands, float late)
        {
            All.Clear();
            Add("hall", Vector3.zero, Quaternion.identity);
            for (int p = 0; p < 2; p++) One(g, p, hands[p], late);
        }

        static float Smooth(float u) { u = Mathf.Clamp01(u); return u * u * (3f - 2f * u); }

        /// <summary>Where a sign's middle is, seen from the middle of its station.</summary>
        public static Vector3 SignAt(int k) => new Vector3(k < 2 ? -1.45f : 1.45f, 0.62f, Place.OutZ(k) + 0.64f);

        void One(Sorting g, int p, Stick hand, float late)
        {
            var s = g.S[p];
            var mid = new Vector3(Place.Middle(p), 0f, 0f);
            Add("station", mid, Quaternion.identity, 1f, 0, p);
            Add("belt", mid, Quaternion.identity, 1f, 1, -1, s.Run + s.Speed * late);
            int box = g.Over ? g.Box : -1;
            Add("sides", mid, Quaternion.identity, 1f, 1, -1, box < 0 ? (g.Time + late) * 0.75f : 0f);

            // The signs. While something is carried, the one it would go to lights up
            int over = s.Holding >= 0 ? Place.At(hand.X, hand.Z) : -1;
            for (int k = 0; k < Place.Outs; k++)
            {
                var at = mid + SignAt(k);
                Add("sign", at, lean);
                float glow = over == k ? 0.55f : box == k ? 0.35f : 0f;
                if (k == Place.Trash) { Plate("upper", at, 0f, TrashPlate, glow); Plate("lower", at, 0f, TrashPlate, glow); }
                else Flap(at, s.Words[k], s.Flipped[k] + (g.Over ? 1f : late), k + p * 3, glow);
            }

            for (int i = 0; i < Side.Most; i++) if (s.Items[i].State != Is.None) Thing(s, i, p, mid, hand, late);
            if (box >= 0 && box < Place.Outs) Returned(s, box, g.InBox + late, mid);
            // The trash is shut while the other boxes are looked at
            if (g.Over)
            {
                float shut = box == Place.Trash ? 1f - Smooth(g.InBox * 4f) : box > Place.Trash ? Smooth(g.InBox * 3f) : Smooth(g.After * 2.5f);
                if (shut > 0f) Add("lid", mid + new Vector3(Place.SideX + 0.95f * (1f - shut), 0.075f + 0.14f * Mathf.Sin(shut * Mathf.PI), Place.NearZ), Quaternion.Euler(0f, 0f, -28f * Mathf.Sin(shut * Mathf.PI)));
            }
            if (g.Over) return;
            bool holds = s.Holding >= 0;
            float low = holds ? 0.42f + HighOf(ModelOf(s.Items[s.Holding])) * 0.75f : 0.55f;
            Add(holds ? "grip" : "open", mid + new Vector3(hand.X, low, hand.Z - (holds ? 0.02f : 0.12f)), Quaternion.Euler(14f, hand.X * 7f, -hand.X * 5f), 1f, 0, p);
        }

        void Plate(string half, Vector3 at, float angle, int word, float glow, float nearer = 0f) =>
            Add(half, at + lean * new Vector3(0f, 0f, -nearer), lean * Quaternion.Euler(angle, 0f, 0f), 1f, 2, -1, word, glow);

        /// <summary>A split flap: the upper half falls over the lower one and shows the next word on its back, a few times in a row.</summary>
        void Flap(Vector3 at, int word, float since, int which, float glow)
        {
            float u = since / FlipTakes * Leaves;
            if (u >= Leaves) { Plate("upper", at, 0f, word, glow); Plate("lower", at, 0f, word, glow); return; }
            int n = (int)u;
            u -= n;
            // Some other words go by first
            int Word(int k) => k >= Leaves ? word : (word + (Leaves - k) * 5 + which) % Things.Words;
            int from = Word(n), to = Word(n + 1);
            Plate("upper", at, 0f, to, glow);
            Plate("lower", at, 0f, from, glow);
            float fall = u * u * 180f;
            if (fall < 90f) Plate("upper", at, -fall, from, glow, 0.012f);
            else Plate("lower", at, 180f - fall, to, glow, 0.012f);
        }

        static string ModelOf(Item it) => it.Wrapped ? "wrapped" : Things.All[it.Kind].Model;

        void Thing(Side s, int i, int p, Vector3 mid, Stick hand, float late)
        {
            var it = s.Items[i];
            string model = ModelOf(it);
            float high = HighOf(model), size = 1f;
            var at = new Vector3(it.X, it.Y, it.Z);
            var turn = Quaternion.Euler(0f, (it.Id * 47 % 50) - 25f, 0f);
            float t = it.T + late;
            switch (it.State)
            {
                case Is.Belt: at.z -= s.Speed * late; break;
                case Is.Held:
                    // It hangs from the hand
                    at.x = Mathf.Lerp(at.x, hand.X, Smooth(t * 8f)); at.z = Mathf.Lerp(at.z, hand.Z, Smooth(t * 8f));
                    break;
                case Is.Drop: at.y += 0.12f * Mathf.Sin(Mathf.Clamp01(t / Rules.DropTakes) * Mathf.PI); break;
                case Is.Fall: turn = Quaternion.Euler(t * 260f, 0f, t * 170f) * turn; size = 1f - 0.5f * Smooth(t * 1.7f); break;
                case Is.Over:
                    // Over the rail, head over heels
                    float u = Mathf.Clamp01(t / Rules.ThrowTakes), way = p == 0 ? 1f : -1f;
                    at = Vector3.Lerp(new Vector3(it.FromX, it.FromY, it.FromZ), new Vector3(way * Place.Station * 2f, Place.Top, Sorting.LandsAt), u);
                    at.y += 1.7f * 4f * u * (1f - u);
                    turn = Quaternion.Euler(360f * u, 0f, -way * 360f * u) * turn;
                    break;
            }
            if (it.Shaky && !it.Wrapped && it.State == Is.Belt)
            {
                // Now and then it wobbles, as if something was wrong with it
                float beat = Mathf.Repeat(s.Run * 2.4f + it.Id * 0.37f, 1f);
                turn = Quaternion.Euler(0f, 0f, Mathf.Sin(beat * 38f) * 11f * Mathf.Exp(-beat * 5.5f)) * turn;
            }
            // Turned over where it is, round its own middle
            float over = Smooth((it.Turned + late) / Rules.TurnTakes), roll = it.Wrapped ? 0f : 180f * (it.Back ? over : 1f - over);
            if (roll > 0.01f)
            {
                var r = Quaternion.Euler(0f, 0f, roll);
                at += Vector3.up * (high * 0.5f + 0.22f * Mathf.Sin(over * Mathf.PI)) - r * new Vector3(0f, high * 0.5f, 0f);
                turn = r * turn;
            }
            Add(model, mid + at, turn, size);
        }

        /// <summary>What was wrong in a box comes back the way it went in, one after the other, with the bad side up.</summary>
        void Returned(Side s, int box, float t, Vector3 mid)
        {
            int many = Mathf.Min(s.Bad[box], Side.Shows);
            float side = Place.OutX(box) < 0f ? -1f : 1f, z = Place.OutZ(box);
            for (int k = 0; k < many; k++)
            {
                float u = Smooth((t - 0.35f - k * 0.13f) / 0.8f), gone = Smooth((t - Rules.BoxTakes + 0.3f) * 4f);
                if (u <= 0f || gone >= 1f) continue;
                int kind = s.Wrong[box * Side.Shows + k];
                string model = Things.All[kind].Model;
                float high = HighOf(model), end = side * (-0.55f + k * 0.52f);
                bool back = Things.All[kind].LooksLike >= 0;
                Vector3 at;
                if (box == Place.Trash) at = new Vector3(Mathf.Lerp(side * Place.SideX, end, u), Mathf.Lerp(-0.6f, 0.06f, u) + 1.5f * Mathf.Sin(u * Mathf.PI), z);
                else at = new Vector3(Mathf.Lerp(side * 2.9f, end, u), 0.06f + 0.05f * Mathf.Abs(Mathf.Sin(u * 14f)) * (1f - u), z);
                var turn = Quaternion.Euler(0f, 14f * Mathf.Sin(t * 3f + k), 0f);
                if (back) { turn = Quaternion.Euler(0f, 0f, 180f) * turn; at.y += high; }
                Add(model, mid + at, turn, 1f - gone);
            }
        }
    }
}
