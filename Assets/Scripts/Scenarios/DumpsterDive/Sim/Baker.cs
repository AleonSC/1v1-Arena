using System.Collections.Generic;
using UnityEngine;

namespace Dump.Sim
{
    /// <summary>Tips out the loose heaps, one thing after another, and waits until they lie still. Slow: it is done beforehand.</summary>
    public static class Baker
    {
        const float Dt = 1f / 60f;

        static Kind Any(ref Dice dice)
        {
            float all = 0f;
            for (int i = 0; i < Junk.Kinds; i++) all += Junk.Of((Kind)i).Often;
            float at = dice.Value * all;
            for (int i = 0; i < Junk.Kinds; i++) if ((at -= Junk.Of((Kind)i).Often) <= 0f && Junk.Of((Kind)i).Often > 0f) return (Kind)i;
            return Kind.BlackBag;
        }

        static Quaternion AnyTurn(ref Dice dice) => Geo.Even(new Quaternion(dice.Range(-1f, 1f), dice.Range(-1f, 1f), dice.Range(-1f, 1f), dice.Range(-1f, 1f)));

        public static Piles Bake(Pit pit, int seed, int ways = Piles.Ways)
        {
            var piles = new Piles();
            for (int h = 0; h < piles.All.Length; h++)
                for (int w = 0; w < Piles.Ways; w++)
                    piles.All[h][w] = w >= ways ? piles.All[h][0] : h < Pit.Drifts.Length ? Hidden(pit, Pit.Drifts[h], seed * 1000 + h * 100 + w * 10) : Strew(pit, seed * 1000 + 900 + w);
            return piles;
        }

        /// <summary>Tips a heap out again until its banana is well covered.</summary>
        static Laid[] Hidden(Pit pit, Drift d, int seed)
        {
            Laid[] best = null;
            float most = -1f;
            for (int n = 0; n < 6; n++)
            {
                var laid = Tip(pit, d, seed + n);
                var heap = new Heap(pit);
                heap.Fill(new List<Laid>(laid));
                var b = laid[0].At;
                float over = 9f;
                foreach (var off in new[] { Vector3.zero, new Vector3(0.12f, 0f, 0f), new Vector3(-0.12f, 0f, 0f), new Vector3(0f, 0f, 0.12f), new Vector3(0f, 0f, -0.12f) }) over = Mathf.Min(over, heap.Top(b + off, 0.02f, 99f) - b.y);
                if (Geo.FlatGap(b, new Vector3(d.X, 0f, d.Z)) > d.Wide * 1.1f || b.y > pit.Ground(b) + 0.55f) over -= 1f;
                if (over > most || best == null) { most = over; best = laid; }
                if (most > 0.32f) break;
            }
            return best;
        }

        static Laid[] Tip(Pit pit, Drift d, int seed)
        {
            var dice = new Dice(seed);
            var laid = new List<Laid>();
            float floor = pit.Ground(d.X, d.Z);
            // The banana goes in early and not quite in the middle, and is covered with things that hide it.
            int hide = 5 + dice.Below(8);
            for (int i = 0; i < d.Many; i++)
            {
                float a = dice.Range(0f, 6.283f), r = Mathf.Sqrt(dice.Value) * d.Wide * Mathf.Lerp(0.9f, 0.4f, i / (float)d.Many);
                Kind kind = i == hide ? Kind.Corn : Any(ref dice);
                if (i > hide && i < hide + 6) kind = dice.Value < 0.5f ? Kind.BlackBag : dice.Value < 0.5f ? Kind.Box : Kind.WhiteBag;
                if (i >= hide && i < hide + 6) { a = 1.1f * seed; r = (i == hide ? 0.45f : 0.45f + dice.Range(-0.35f, 0.35f)) * d.Wide * 0.8f; a += i == hide ? 0f : dice.Range(-0.4f, 0.4f); }
                laid.Add(new Laid { Kind = kind, At = new Vector3(d.X + Mathf.Cos(a) * r, floor + 1.6f + (i % 6) * 0.55f, d.Z + Mathf.Sin(a) * r), Turn = AnyTurn(ref dice) });
            }
            // Six at a time.
            var heap = new Heap(pit);
            var done = new List<Laid>();
            for (int i = 0; i < laid.Count; i += 6)
            {
                int before = done.Count;
                for (int k = i; k < Mathf.Min(laid.Count, i + 6); k++) done.Add(laid[k]);
                heap.Fill(done);
                for (int k = before; k < done.Count; k++) heap.Wake(k);
                Rest(heap, 150, true);
                for (int k = 0; k < done.Count; k++) { var t = heap.Things[k]; done[k] = new Laid { Kind = t.Kind, At = t.At, Turn = t.Turn }; }
            }
            heap.Fill(done);
            for (int k = 0; k < done.Count; k++) heap.Wake(k);
            Rest(heap, 900, false);
            var o = new List<Laid>();
            for (int k = 0; k < done.Count; k++)
            {
                var t = heap.Things[k];
                if (k != hide && (t.At.y < pit.Ground(t.At) - 0.1f || Pit.Inside(t.At.x, t.At.z, out _) < 0f)) continue;
                var l = new Laid { Kind = t.Kind, At = t.At, Turn = t.Turn };
                if (k == hide) o.Insert(0, l); else o.Add(l);
            }
            return o.ToArray();
        }

        static Laid[] Strew(Pit pit, int seed)
        {
            var dice = new Dice(seed);
            var laid = new List<Laid>();
            for (int n = 0; laid.Count < Pit.Strewn && n < 5000; n++)
            {
                float x = dice.Range(-Pit.HalfX, Pit.HalfX), z = dice.Range(-Pit.HalfZ, Pit.HalfZ);
                pit.Ground(x, z, out var up);
                bool free = Pit.Inside(x, z, out _) > 0.6f && up.y > 0.8f && !(Mathf.Abs(x) < 2.6f && z > 11.4f);
                foreach (var d in Pit.Drifts) free &= Mathf.Abs(d.X - x) + Mathf.Abs(d.Z - z) > d.Wide;
                if (!free) continue;
                var kind = Any(ref dice);
                if (laid.Count < 3) kind = Kind.Peel;
                laid.Add(new Laid { Kind = kind, At = new Vector3(x, pit.Ground(x, z) + 0.5f, z), Turn = AnyTurn(ref dice) });
            }
            var heap = new Heap(pit);
            heap.Fill(laid);
            for (int k = 0; k < laid.Count; k++) heap.Wake(k);
            Rest(heap, 900, false);
            for (int k = 0; k < laid.Count; k++) { var t = heap.Things[k]; laid[k] = new Laid { Kind = t.Kind, At = t.At, Turn = t.Turn }; }
            return laid.ToArray();
        }

        static void Rest(Heap heap, int most, bool hurry)
        {
            for (int i = 0; i < most; i++)
            {
                heap.Step(Dt);
                if (heap.AwakeCount == 0 || hurry && i > 60 && heap.AwakeCount < 3) return;
            }
        }
    }
}
