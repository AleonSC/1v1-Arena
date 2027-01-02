using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Belt.Sim
{
    /// <summary>
    /// One model somewhere. Kind and Run are for the shader: 1 the belt and how far it has run, 2 a plate and which word is on it, 3 what
    /// never moves, 4 the floor.
    /// </summary>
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
    /// Where everything there is to see stands, and how whoever works there holds themselves, worked out from the game alone. BeltView.cs
    /// draws it, and Tools/BeltFrames writes it down for the pictures that Art/MixedSignals makes.
    /// </summary>
    public sealed class Stage
    {
        /// <summary>How long it takes a plate to rattle through to its next word, and how many leaves fall on the way.</summary>
        public const float FlipTakes = 0.64f;
        const int Leaves = 4;
        const int TrashPlate = 8;
        /// <summary>How big things are, from the size they were made in.</summary>
        public const float Small = 0.58f;
        static readonly Quaternion lean = Quaternion.Euler(16f, 0f, 0f), about = Quaternion.Euler(0f, 180f, 0f);

        public readonly List<Piece> All = new List<Piece>();
        /// <summary>Whoever stands there. Null until People has been called.</summary>
        public readonly Worker[] Workers = new Worker[2];
        /// <summary>How high each model is, so that it can be turned over where it lies. Whoever has the models fills this in.</summary>
        public System.Func<string, float> HighOf = _ => 0.25f;

        int now;

        // For whoever isn't the host: things that the host's word has put elsewhere get there in a moment, not at once
        readonly Slip[] slips = new Slip[2 * Side.Most], runs = new Slip[2];
        readonly int[] which = new int[2 * Side.Most];
        static int Name(in Item it) => it.State == Is.None ? -1 : it.Id * 2 + (it.Sent ? 1 : 0);

        /// <summary>See Foresight.IPicture.</summary>
        public void Mark(Sorting g, Stick[] hands, float late)
        {
            for (int p = 0; p < 2; p++)
            {
                runs[p].Mark(new Vector3(g.S[p].Run, 0f, 0f));
                for (int i = 0; i < Side.Most; i++) { int k = p * Side.Most + i; which[k] = Name(g.S[p].Items[i]); slips[k].Mark(Where(g.S[p], i, p, hands[p], late)); }
            }
        }

        public void Settle(Sorting g, Stick[] hands, float late)
        {
            for (int p = 0; p < 2; p++)
            {
                runs[p].Settle(new Vector3(g.S[p].Run, 0f, 0f), 1f);
                for (int i = 0; i < Side.Most; i++) { int k = p * Side.Most + i; slips[k].Settle(Where(g.S[p], i, p, hands[p], late), which[k] == Name(g.S[p].Items[i]) ? 2f : 0f); }
            }
        }

        public void Fade(float left)
        {
            for (int p = 0; p < 2; p++) runs[p].Fade(left);
            for (int k = 0; k < slips.Length; k++) slips[k].Fade(left);
        }

        /// <summary>rest: where their bones are, as they were made.</summary>
        public void People(Vector3[] rest0, Vector3[] rest1) { Workers[0] = new Worker(rest0); Workers[1] = new Worker(rest1); }

        // ---------------------------------------------------------------- the two stations

        /// <summary>From a station to the hall: Player 2's is the same, turned half round.</summary>
        public static Vector3 World(int player, Vector3 at) => player == 0 ? new Vector3(at.x, at.y, at.z - Place.Station) : new Vector3(-at.x, at.y, Place.Station - at.z);
        public static Quaternion Facing(int player) => player == 0 ? Quaternion.identity : about;

        void Add(string model, Vector3 at, Quaternion turn, float size = 1f, int kind = 0, int of = -1, float run = 0f, float glow = 0f) =>
            All.Add(new Piece { Model = model, At = World(now, at), Turn = Facing(now) * turn, Size = Vector3.one * size, Kind = kind, Of = of, Run = run, Glow = glow });

        /// <summary>late: how far it is into the step after the last one, in seconds. hands: where each one's is right now, a step ahead or not.</summary>
        public void Set(Sorting g, Stick[] hands, float late, float dt)
        {
            All.Clear();
            for (now = 0; now < 2; now++)
            {
                Add("hall", new Vector3(0f, 0f, Place.Station), Quaternion.identity, 1f, 3);
                Add("floor", new Vector3(0f, 0f, Place.Station), Quaternion.identity, 1f, 4);
                if (Workers[now] != null) Work(g, now, hands[now], late, dt);
                One(g, now, hands[now], late);
            }
        }

        static float Smooth(float u) { u = Mathf.Clamp01(u); return u * u * (3f - 2f * u); }

        /// <summary>Where a plate's middle is, on its station.</summary>
        public static Vector3 SignAt(int k) => new Vector3(Place.OutX(k), 1.205f, Place.Station - 0.075f);

        void Work(Sorting g, int p, Stick hand, float late, float dt)
        {
            var s = g.S[p]; var w = Workers[p];
            bool holds = s.Holding >= 0, over = g.Over;
            float high = holds ? HighOf(ModelOf(s.Items[s.Holding])) * Small : 0f;
            var d = new Worker.Doing { Holds = holds, Threw = 9f, Turned = 9f, Watches = over, Told = !Report.Told(g) || g.Winner < 0 ? 0 : g.Winner == p ? 1 : -1 };
            d.Palm = new Vector3(hand.X, holds ? Place.Carry + high * 0.80f : 1.12f, Mathf.Min(hand.Z, 0.44f) - 0.015f); // from there it drops by itself
            if (holds) d.Turned = s.Items[s.Holding].Turned + late;
            for (int i = 0; i < Side.Most; i++) if (s.Items[i].State == Is.Over && s.Items[i].T < d.Threw) d.Threw = s.Items[i].T + late;
            w.Set(d, dt);
            // They look at their hand; or at the slot that is being opened; or at the other one, once it is over
            int box = g.Box;
            var at = !over ? new Vector3(hand.X, 1.0f, hand.Z + 0.1f) : box < 0 ? new Vector3(Place.End, 0.9f, 0f) : box < Place.Outs ? new Vector3(Place.OutX(box), 1.0f, 0.3f) : new Vector3(-Workers[1 - p].At[Worker.Head].x, 1.6f, Place.Station * 2f - Place.Stand);
            w.LookAt(at, dt);
        }

        void One(Sorting g, int p, Stick hand, float late)
        {
            var s = g.S[p];
            Add("belt", Vector3.zero, Quaternion.identity, 1f, 1, -1, s.Run + s.Speed * late + runs[p].By.x);
            int box = g.Over ? g.Box : -1;

            // The plates. While something is carried, the one it would go to lights up
            int over = s.Holding >= 0 ? Place.At(hand.X, hand.Z) : -1;
            for (int k = 0; k < Place.Outs; k++)
            {
                var at = SignAt(k);
                Add("sign", at, lean);
                float glow = over == k ? 0.75f : box == k ? 0.5f : 0f;
                if (k == Place.Trash) { Plate("upper", at, 0f, TrashPlate, glow); Plate("lower", at, 0f, TrashPlate, glow); }
                else Flap(at, s.Words[k], s.Flipped[k] + (g.Over ? 1f : late), k + p * 3, glow);
                // A slot is shut once it has been counted
                float shut = box > k ? box == k + 1 ? Smooth(g.InBox * 3f) : 1f : 0f;
                if (shut > 0f) Add("lid", new Vector3(Place.OutX(k), Place.Rim + 0.014f + 0.10f * Mathf.Sin(shut * Mathf.PI), Place.SlotZ + 0.13f * (1f - shut)), Quaternion.Euler(-80f * (1f - shut), 0f, 0f));
            }

            for (int i = 0; i < Side.Most; i++) if (s.Items[i].State != Is.None) Thing(s, i, p, hand, late);
            if (box >= 0 && box < Place.Outs) Returned(s, box, g.InBox + late);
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
            int Word(int k) => k >= Leaves ? word : (word + (Leaves - k) * 3 + which) % Things.Words;
            int from = Word(n), to = Word(n + 1);
            Plate("upper", at, 0f, to, glow);
            Plate("lower", at, 0f, from, glow);
            float fall = u * u * 180f;
            if (fall < 90f) Plate("upper", at, -fall, from, glow, 0.005f);
            else Plate("lower", at, 180f - fall, to, glow, 0.005f);
        }

        // ---------------------------------------------------------------- things

        static string ModelOf(Item it) => it.Wrapped ? "wrapped" : Things.All[it.Kind].Model;

        /// <summary>Where something is, or its lowest point if it is about to be turned over there.</summary>
        Vector3 Where(Side s, int i, int p, Stick hand, float late)
        {
            ref var it = ref s.Items[i];
            var at = new Vector3(it.X, it.Y, it.Z);
            float t = it.T + late;
            switch (it.State)
            {
                case Is.Belt: at.x += s.Speed * late; break;
                case Is.Held:
                    // It hangs from the hand, wherever that has got to
                    float high = HighOf(ModelOf(it)) * Small;
                    var palm = Workers[p] != null ? Workers[p].Palm : new Vector3(hand.X, Place.Carry + high * 0.80f, hand.Z);
                    at = Vector3.Lerp(new Vector3(it.FromX, it.FromY, it.FromZ), palm - new Vector3(0f, high * 0.80f, -0.015f), Smooth(t * 9f));
                    break;
                case Is.Over:
                    // Over the plates
                    float u = Mathf.Clamp01(t / Rules.ThrowTakes);
                    at = Vector3.Lerp(new Vector3(it.FromX, it.FromY, it.FromZ), new Vector3(-Sorting.LandsAt, Place.Top, Place.Station * 2f), u);
                    at.y += 0.75f * 4f * u * (1f - u);
                    break;
            }
            return at;
        }

        void Thing(Side s, int i, int p, Stick hand, float late)
        {
            var it = s.Items[i];
            if (it.State == Is.Belt && it.X < Place.Mouth - 0.7f) return; // still inside, or back in there
            string model = ModelOf(it);
            float high = HighOf(model) * Small, size = 1f;
            var at = Where(s, i, p, hand, late) + slips[p * Side.Most + i].By;
            var turn = Quaternion.Euler(0f, (it.Id * 47 % 50) - 25f, 0f);
            float t = it.T + late;
            switch (it.State)
            {
                case Is.Fall: turn = Quaternion.Euler(t * 260f, 0f, t * 170f) * turn; size = 1f - 0.35f * Smooth(t * 1.7f); break;
                case Is.Over:
                    // Head over heels
                    float u = Mathf.Clamp01(t / Rules.ThrowTakes);
                    turn = Quaternion.Euler(360f * u, 0f, 360f * u) * turn;
                    break;
            }
            if (it.Shaky && !it.Wrapped && it.State == Is.Belt)
            {
                // Now and then it wobbles, as if something was wrong with it
                float beat = Mathf.Repeat(s.Run * 3.4f + it.Id * 0.37f, 1f);
                turn = Quaternion.Euler(0f, 0f, Mathf.Sin(beat * 38f) * 11f * Mathf.Exp(-beat * 5.5f)) * turn;
            }
            // Turned over where it is, round its own middle
            float over = Smooth((it.Turned + late) / Rules.TurnTakes), roll = it.Wrapped ? 0f : 180f * (it.Back ? over : 1f - over);
            if (roll > 0.01f)
            {
                var r = Quaternion.Euler(0f, 0f, roll);
                at += Vector3.up * (high * 0.5f + (it.State == Is.Held ? 0f : 0.12f * Mathf.Sin(over * Mathf.PI))) - r * new Vector3(0f, high * 0.5f, 0f);
                turn = r * turn;
            }
            Add(model, at, turn, size * Small);
        }

        /// <summary>What was wrong in a slot jumps back out onto the belt, one after the other, with the bad side up.</summary>
        void Returned(Side s, int box, float t)
        {
            int many = Mathf.Min(s.Bad[box], Side.Shows);
            float from = Place.OutX(box), first = Mathf.Clamp(from - (many - 1) * 0.5f * 0.36f, -1.75f, 1.9f - (many - 1) * 0.36f);
            for (int k = 0; k < many; k++)
            {
                float u = Smooth((t - 0.35f - k * 0.13f) / 0.7f), gone = Smooth((t - Rules.BoxTakes + 0.3f) * 4f);
                if (u <= 0f || gone >= 1f) continue;
                int kind = s.Wrong[box * Side.Shows + k];
                string model = Things.All[kind].Model;
                float high = HighOf(model) * Small;
                var at = Vector3.Lerp(new Vector3(from, 0.55f, Place.SlotZ), new Vector3(first + k * 0.36f, Place.Top, 0f), u);
                at.y += 0.42f * Mathf.Sin(u * Mathf.PI);
                var turn = Quaternion.Euler(0f, 14f * Mathf.Sin(t * 3f + k), 0f);
                if (Things.All[kind].LooksLike >= 0) { turn = Quaternion.Euler(0f, 0f, 180f) * turn; at.y += high; }
                Add(model, at, turn, (1f - gone) * Small);
            }
        }
    }
}
