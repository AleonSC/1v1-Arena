using System.Collections.Generic;
using UnityEngine;

/// <summary>A label that hovers next to a picture, with lines to the things it's about.</summary>
public sealed class Callout
{
    /// <summary>What it says. Before and After are said quietly: "hold", Guard.</summary>
    public readonly List<(string Before, string Name, string After)> Lines = new List<(string, string, string)>();
    /// <summary>The keys it's about, by their names on the board.</summary>
    public string[] Keys;
    public bool Pad;
    public Color Color;

    public Vector2 Size;
    /// <summary>The ways its lines could leave the picture. One is picked by Callouts.Place.</summary>
    public readonly List<Route> Routes = new List<Route>();

    // Where it ended up.
    public Rect Box;
    public Route Way;
    /// <summary>0 is right next to the picture.</summary>
    public int Row;
    public float Left;
    /// <summary>How far from the picture.</summary>
    public float Away;
}

/// <summary>A way out of the picture: up or down, with a line for each of the keys, or for just one of them.</summary>
public sealed class Route
{
    public bool Up;
    public float Cost;
    /// <summary>The corners of each line, from the key to the edge of the picture. It goes straight on from there.</summary>
    public readonly List<Vector2[]> Lines = new List<Vector2[]>();

    /// <summary>How much this one is in the way of others, once that has been worked out.</summary>
    public readonly Dictionary<Route, float> Clashes = new Dictionary<Route, float>();

    public float Exit(int line) => Lines[line][Lines[line].Length - 1].x;
}

/// <summary>Finds places for labels above and below a picture, so that no line runs into another one or through a label.</summary>
public static class Callouts
{
    public const int Rows = 5;
    const int Slots = 7, Beam = 30;
    const float Between = 8f, Inset = 9f;
    /// <summary>What a line costs that has to bend: straight is better, but not if it runs into something.</summary>
    public const float Bend = 30f;
    const float InTheWay = 100f, OnTop = 1000f; // lines, and labels
    static readonly float[] RowCost = { 0f, 1.2f, 5f, 14f, 30f }; // the picture has to shrink for them

    /// <summary>One place for one label.</summary>
    sealed class Spot
    {
        public Route Way;
        public int Row;
        public float Left, Right, Cost;
    }

    /// <summary>A choice for one label, and the choices for the ones before it.</summary>
    sealed class Step
    {
        public Step Before;
        public Spot Spot;
        public float Cost;
    }

    /// <summary>
    /// Gives every label a row and a place in it, between `from` and `to`. They go in from left to right, keeping the best few
    /// arrangements so far. Then whatever is still in each other's way is moved, two at a time.
    /// </summary>
    public static void Place(List<Callout> labels, float from, float to)
    {
        if (labels.Count == 0) return;
        labels.Sort((a, b) => a.Routes[0].Exit(0).CompareTo(b.Routes[0].Exit(0)));
        var spots = labels.ConvertAll(label => Spots(label, from, to));

        var best = new List<Step> { new Step() };
        var next = new List<Step>();
        foreach (var choices in spots)
        {
            next.Clear();
            float limit = float.MaxValue; // the last one that would still be kept
            foreach (var spot in choices)
                foreach (var step in best)
                {
                    float cost = step.Cost + spot.Cost;
                    if (cost >= limit) break; // and so are the rest, they only get worse
                    for (var other = step; other.Spot != null && cost < limit; other = other.Before) cost += Clash(other.Spot, spot);
                    if (cost >= limit) continue;
                    int place = next.Count; // they stay in order
                    while (place > 0 && next[place - 1].Cost > cost) place--;
                    if (next.Count == Beam) next.RemoveAt(Beam - 1);
                    next.Insert(place, new Step { Before = step, Spot = spot, Cost = cost });
                    if (next.Count == Beam) limit = next[Beam - 1].Cost;
                }
            (best, next) = (next, best);
        }
        var chosen = new Spot[labels.Count];
        var last = best[0];
        for (int i = labels.Count - 1; i >= 0; i--, last = last.Before) chosen[i] = last.Spot;

        for (int pass = 0; pass < 4 && Repair(spots, chosen); pass++) { }
        // Something is still in the way, or a line bends that has a straight way out.
        bool bent = false;
        for (int i = 0; i < labels.Count; i++) bent |= chosen[i].Way.Cost > spots[i][0].Way.Cost + Bend * 0.5f;
        if (bent || Total(chosen) >= InTheWay * 0.5f) Shuffle(spots, chosen);
        for (int i = 0; i < labels.Count; i++)
        {
            labels[i].Way = chosen[i].Way;
            labels[i].Row = chosen[i].Row;
            labels[i].Left = chosen[i].Left;
            labels[i].Size.x = chosen[i].Right - chosen[i].Left;
        }
    }

    static List<Spot> Spots(Callout label, float from, float to)
    {
        var spots = new List<Spot>();
        foreach (var way in label.Routes)
        {
            float low = float.MaxValue, high = float.MinValue, was = float.NaN;
            for (int i = 0; i < way.Lines.Count; i++) { low = Mathf.Min(low, way.Exit(i)); high = Mathf.Max(high, way.Exit(i)); }
            float wide = Mathf.Max(label.Size.x, high - low + Inset * 2f);
            for (int slot = 0; slot < Slots; slot++)
            {
                // From ending just past its lines to starting just before them, but always over them.
                float t = slot / (Slots - 1f), left = Mathf.Clamp(Mathf.Lerp(high + Inset - wide, low - Inset, t), from, to - wide);
                if (left == was) continue;
                was = left;
                for (int row = 0; row < Rows; row++) spots.Add(new Spot { Way = way, Row = row, Left = left, Right = left + wide, Cost = way.Cost + RowCost[row] + Mathf.Abs(t - 0.5f) });
            }
        }
        spots.Sort((a, b) => a.Cost.CompareTo(b.Cost));
        return spots;
    }

    /// <summary>Finds better places for every two that are in each other's way. False if there was nothing to do, or nothing helped.</summary>
    static bool Repair(List<List<Spot>> spots, Spot[] chosen)
    {
        bool better = false;
        for (int a = 0; a < chosen.Length; a++)
            for (int b = a + 1; b < chosen.Length; b++)
            {
                if (Clash(chosen[a], chosen[b]) == 0f) continue;
                float[] costA = Alone(spots[a], chosen, a, b), costB = Alone(spots[b], chosen, a, b);
                Spot bestA = chosen[a], bestB = chosen[b];
                float least = costA[spots[a].IndexOf(bestA)] + costB[spots[b].IndexOf(bestB)] + Clash(bestA, bestB) - 0.01f;
                for (int i = 0; i < costA.Length; i++)
                {
                    if (costA[i] >= least) continue;
                    for (int k = 0; k < costB.Length; k++)
                    {
                        float cost = costA[i] + costB[k];
                        if (cost >= least) continue;
                        cost += Clash(spots[a][i], spots[b][k]);
                        if (cost >= least) continue;
                        least = cost;
                        chosen[a] = spots[a][i];
                        chosen[b] = spots[b][k];
                        better = true;
                    }
                }
            }
        return better;
    }

    static float Total(Spot[] chosen)
    {
        float cost = 0f;
        for (int a = 0; a < chosen.Length; a++)
        {
            cost += chosen[a].Cost;
            for (int b = 0; b < a; b++) cost += Clash(chosen[a], chosen[b]);
        }
        return cost;
    }

    /// <summary>
    /// For a crowded picture: moves labels about at random, less and less wildly, and keeps the best it comes across. It always
    /// goes the same way for the same labels.
    /// </summary>
    static void Shuffle(List<List<Spot>> spots, Spot[] chosen)
    {
        var random = new System.Random(1);
        var now = (Spot[])chosen.Clone();
        float cost = Total(now), least = cost;
        const int moves = 30000;
        for (int i = 0; i < moves; i++)
        {
            float heat = 40f * Mathf.Pow(0.01f, i / (float)moves);
            int a = random.Next(now.Length);
            Spot from = now[a], to = spots[a][random.Next(spots[a].Count)];
            float change = to.Cost - from.Cost, allowed = -heat * Mathf.Log((float)random.NextDouble() + 1e-6f);
            for (int k = 0; k < now.Length; k++) if (k != a) change += Clash(now[k], to) - Clash(now[k], from);
            if (change > allowed) continue;
            now[a] = to;
            cost += change;
            if (cost >= least - 0.01f) continue;
            least = cost;
            now.CopyTo(chosen, 0);
        }
    }

    /// <summary>What each spot costs among all the labels but a and b.</summary>
    static float[] Alone(List<Spot> spots, Spot[] chosen, int a, int b)
    {
        var costs = new float[spots.Count];
        for (int i = 0; i < costs.Length; i++)
        {
            costs[i] = spots[i].Cost;
            for (int k = 0; k < chosen.Length; k++) if (k != a && k != b) costs[i] += Clash(chosen[k], spots[i]);
        }
        return costs;
    }

    static float Clash(Spot a, Spot b)
    {
        float cost = Clash(a.Way, b.Way);
        if (a.Way.Up != b.Way.Up) return cost;
        if (a.Row == b.Row) return a.Left < b.Right + Between && b.Left < a.Right + Between ? cost + OnTop : cost;
        // The lines of the one that's further out pass the other.
        Spot near = a.Row < b.Row ? a : b, far = a.Row < b.Row ? b : a;
        for (int i = 0; i < far.Way.Lines.Count; i++)
        {
            float x = far.Way.Exit(i);
            if (x > near.Left - 5f && x < near.Right + 5f) cost += InTheWay;
        }
        return cost;
    }

    static float Clash(Route a, Route b)
    {
        if (a.Clashes.TryGetValue(b, out float known)) return known;
        float cost = 0f;
        foreach (var one in a.Lines)
            foreach (var two in b.Lines)
            {
                if (a.Up == b.Up && Mathf.Abs(one[one.Length - 1].x - two[two.Length - 1].x) < 7f) cost += InTheWay;
                for (int i = 1; i < one.Length; i++)
                    for (int k = 1; k < two.Length; k++) if (Touch(one[i - 1], one[i], two[k - 1], two[k])) cost += InTheWay * 0.5f;
            }
        return a.Clashes[b] = cost;
    }

    /// <summary>Two straight pieces, each across or down.</summary>
    static bool Touch(Vector2 a, Vector2 b, Vector2 c, Vector2 d) =>
        Mathf.Min(a.x, b.x) - 3f < Mathf.Max(c.x, d.x) && Mathf.Min(c.x, d.x) - 3f < Mathf.Max(a.x, b.x) &&
        Mathf.Min(a.y, b.y) - 3f < Mathf.Max(c.y, d.y) && Mathf.Min(c.y, d.y) - 3f < Mathf.Max(a.y, b.y);

    /// <summary>
    /// Heights for labels in a column, from top to bottom: each as near as possible to where it wants to be, 5 apart and between
    /// `top` and `bottom`. wanted: the middle of each. Returns the middles.
    /// </summary>
    public static float[] Stack(float[] wanted, float[] heights, float top, float bottom)
    {
        const float apart = 5f;
        int n = wanted.Length;
        float[] down = new float[n], up = new float[n];
        float edge = top;
        for (int i = 0; i < n; i++) { down[i] = Mathf.Max(wanted[i], edge + heights[i] / 2f); edge = down[i] + heights[i] / 2f + apart; }
        edge = bottom;
        for (int i = n - 1; i >= 0; i--) { up[i] = Mathf.Min(wanted[i], edge - heights[i] / 2f); edge = up[i] - heights[i] / 2f - apart; }
        for (int i = 0; i < n; i++) down[i] = (down[i] + up[i]) / 2f; // both keep them apart, so halfway does too
        edge = top;
        for (int i = 0; i < n; i++) { down[i] = Mathf.Max(down[i], edge + heights[i] / 2f); edge = down[i] + heights[i] / 2f + apart; }
        return down;
    }
}
