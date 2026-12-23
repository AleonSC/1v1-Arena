using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Spots people can stand on, joined by straight walkable lines. Bots and decoys find their way with it.
/// Positions are at feet height, in the local space of the building they belong to.
/// </summary>
public class WalkGraph
{
    public class Node
    {
        public Vector3 Pos;
        public int Floor;
        /// <summary>Inside an elevator shaft: only step here when the car is waiting.</summary>
        public bool Lift;
        public readonly List<Node> Links = new List<Node>();
    }

    public readonly List<Node> Nodes = new List<Node>();

    public Node Add(Vector3 pos, int floor)
    {
        var n = new Node { Pos = pos, Floor = floor };
        Nodes.Add(n);
        return n;
    }

    public static void Link(Node a, Node b) { a.Links.Add(b); b.Links.Add(a); }

    /// <summary>The node closest to a local position (feet height). Height counts extra, so other floors never win.</summary>
    public Node Nearest(Vector3 local)
    {
        Node best = null; float bestD = float.MaxValue;
        foreach (var n in Nodes)
        {
            var d = n.Pos - local; d.y *= 2f;
            if (d.sqrMagnitude < bestD) { bestD = d.sqrMagnitude; best = n; }
        }
        return best;
    }

    /// <summary>Shortest walk between two nodes, both included.</summary>
    public static List<Node> FindPath(Node from, Node to, bool useLift = false)
    {
        var cost = new Dictionary<Node, float> { { from, 0f } };
        var via = new Dictionary<Node, Node>();
        var open = new List<Node> { from };
        while (open.Count > 0)
        {
            var n = open[0];
            foreach (var o in open) if (cost[o] < cost[n]) n = o;
            if (n == to) break;
            open.Remove(n);
            foreach (var next in n.Links)
            {
                if (next.Lift && !useLift && next != to) continue;
                float c = cost[n] + (n.Lift && next.Lift ? 1f : Vector3.Distance(n.Pos, next.Pos));
                if (cost.TryGetValue(next, out float known) && known <= c) continue;
                cost[next] = c;
                via[next] = n;
                if (!open.Contains(next)) open.Add(next);
            }
        }
        var path = new List<Node> { to };
        while (path[0] != from && via.TryGetValue(path[0], out var prev)) path.Insert(0, prev);
        return path;
    }
}
