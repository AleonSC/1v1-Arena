using System.Collections.Generic;
using Chute.Sim;
using UnityEngine;

namespace Chute
{
    /// <summary>The geese, the pianos and the rest: one model for each Thing, and used again when that's gone.</summary>
    public sealed class ChuteProps
    {
        sealed class Prop
        {
            public Transform Root;
            public readonly List<(Transform t, float side)> Wings = new List<(Transform, float)>();
            public readonly List<Renderer> Skins = new List<Renderer>();
            public Kind Kind;
            public float Wobble = 9f, Hit;
            public int Seen;
        }

        readonly Transform root;
        readonly Dictionary<int, Prop> shown = new Dictionary<int, Prop>();
        readonly Stack<Prop>[] spare = new Stack<Prop>[(int)Kind.Count];
        readonly List<int> gone = new List<int>();
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        int frame;

        public ChuteProps(Transform parent)
        {
            root = new GameObject("In the way").transform;
            root.SetParent(parent, false);
            for (int i = 0; i < spare.Length; i++) spare[i] = new Stack<Prop>();
            // One of each now, so that nothing has to be loaded on the way down.
            for (int i = 0; i < spare.Length; i++) Rest(Make((Kind)i));
        }

        Prop Make(Kind kind)
        {
            var p = new Prop { Kind = kind };
            p.Root = ChuteLook.Put(kind.ToString(), root, (r, part) =>
            {
                p.Skins.Add(r);
                if (part == "WingL" || part == "WingR") p.Wings.Add((r.transform, part == "WingL" ? -1f : 1f));
            }, !Rules.Soft(kind));
            for (int i = 0; i < p.Wings.Count; i++)
            {
                // Wings turn at the shoulder.
                var joint = new GameObject("Wing").transform;
                joint.SetParent(p.Root, false);
                joint.localPosition = new Vector3(p.Wings[i].side * 0.10f, 0.05f, 0f);
                p.Wings[i].t.SetParent(joint, true);
                p.Wings[i] = (joint, p.Wings[i].side);
            }
            return p;
        }

        void Rest(Prop p) { p.Root.gameObject.SetActive(false); spare[(int)p.Kind].Push(p); }

        /// <summary>Somebody met one of these there.</summary>
        public void Met(int kind, Vector3 at, bool bounced)
        {
            Prop best = null;
            float near = 400f;
            foreach (var p in shown.Values)
            {
                float d = (p.Root.localPosition - at).sqrMagnitude;
                if ((int)p.Kind == kind && d < near) { near = d; best = p; }
            }
            if (best == null) return;
            if (bounced) best.Wobble = 0f; else best.Hit = 1f;
        }

        public void Update(ChuteState s, float time, float dt)
        {
            frame++;
            bool there = s.Phase == Phase.Fall || s.Phase == Phase.Open;
            for (int i = 0; there && i < s.Things.Count; i++)
            {
                var t = s.Things[i];
                int key = t.Id * 16 + (int)t.Kind;
                if (!shown.TryGetValue(key, out var p))
                {
                    p = spare[(int)t.Kind].Count > 0 ? spare[(int)t.Kind].Pop() : Make(t.Kind);
                    p.Root.gameObject.SetActive(true);
                    p.Wobble = 9f; p.Hit = 0f;
                    shown[key] = p;
                }
                p.Seen = frame;
                Pose(p, t, time + t.Id * 1.37f, dt);
            }
            gone.Clear();
            foreach (var one in shown) if (one.Value.Seen != frame) gone.Add(one.Key);
            foreach (int key in gone) { Rest(shown[key]); shown.Remove(key); }
        }

        void Pose(Prop p, Thing t, float time, float dt)
        {
            p.Root.localPosition = t.At;
            var turn = Quaternion.Euler(0f, t.Turn, 0f);
            float size = 1f;
            p.Hit = Mathf.MoveTowards(p.Hit, 0f, dt * 1.4f);
            switch (t.Kind)
            {
                case Kind.Goose:
                    // Slow on the way down, quick on the way up; the body goes the other way.
                    float beat = Mathf.Sin(time * 9f), flap = 38f * beat - 6f + 40f * p.Hit * Mathf.Sin(time * 47f);
                    foreach (var (wing, side) in p.Wings) wing.localRotation = Quaternion.Euler(0f, 0f, side * flap);
                    p.Root.localPosition = t.At - Vector3.up * (0.09f * beat);
                    turn *= Quaternion.Euler(-3f + 260f * p.Hit * (1f - p.Hit), 0f, 6f * Mathf.Sin(time * 0.9f));
                    size = 1.7f;
                    break;
                case Kind.Balloon: case Kind.Blimp:
                    turn *= Quaternion.Euler(1.5f * Mathf.Sin(time * 0.6f), 0f, 1.5f * Mathf.Sin(time * 0.5f + 1f));
                    break;
                default:
                    // Round and round, each in its own way. A cow has the dignity to do it slowly.
                    float fast = t.Kind == Kind.Cow ? 34f : 62f;
                    var axis = new Vector3(Mathf.Sin(t.Id * 2.1f), 0.5f * Mathf.Sin(t.Id * 1.3f), Mathf.Cos(t.Id * 2.1f)).normalized;
                    turn *= Quaternion.AngleAxis(time * fast + 200f * (1f - p.Hit) * Mathf.Min(1f, p.Hit * 50f), axis);
                    break;
            }
            p.Root.localRotation = turn;
            // Somebody's own weight in it: it gives, and comes back.
            p.Wobble += dt;
            float give = Mathf.Exp(-p.Wobble * 4.5f) * Mathf.Cos(p.Wobble * 17f) * 0.16f;
            p.Root.localScale = new Vector3(size * (1f + give * 0.6f), size * (1f - give), size * (1f + give * 0.6f));
            foreach (var r in p.Skins) ChuteLook.Shine(r, block, new Color(1f, 0.95f, 0.85f, 0f) * (p.Hit * 0.5f));
        }
    }
}
