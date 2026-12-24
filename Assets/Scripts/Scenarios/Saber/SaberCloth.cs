using UnityEngine;

namespace Saber
{
    /// <summary>
    /// Hanging cloth: rows of bones that swing from the belt or the shoulders. They fall, keep their length, keep their
    /// distance to each other, and stay out of the legs. The folds themselves are in the model.
    /// </summary>
    public class Cloth
    {
        readonly int chains, links;
        readonly float shape, drag;
        readonly Bone[,] bones;
        readonly Vector3[,] rest, at, old, before;  // [chain, link]; the last link is where the last bone ends
        readonly Quaternion[,] hangs;
        readonly Vector3[] outward;
        readonly float[,] length, apart;
        readonly bool covers;
        bool fresh = true;

        /// <summary>
        /// name: bones are called name_chain_link. anchor: where the joint it hangs from is when the model stands still.
        /// shape: how much it wants its own shape back, 0..1. covers: legs can't get out from under it.
        /// </summary>
        public Cloth(Rig rig, string name, Vector3 anchor, float shape, float drag, bool covers = false)
        {
            this.shape = shape; this.drag = drag; this.covers = covers;
            while (rig.Has(name + "_" + chains + "_0")) chains++;
            while (rig.Has(name + "_0_" + links)) links++;
            bones = new Bone[chains, links];
            rest = new Vector3[chains, links + 1]; at = new Vector3[chains, links + 1]; old = new Vector3[chains, links + 1]; before = new Vector3[chains, links + 1];
            length = new float[chains, links]; apart = new float[chains, links + 1];
            hangs = new Quaternion[chains, links];
            outward = new Vector3[chains];
            for (int c = 0; c < chains; c++)
            {
                for (int j = 0; j < links; j++) rest[c, j] = rig.Rest(name + "_" + c + "_" + j) - anchor;
                rest[c, links] = rest[c, links - 1] * 2f - rest[c, links - 2];
                outward[c] = new Vector3(rest[c, 1].x, 0f, rest[c, 1].z).normalized;
                for (int j = 0; j < links; j++)
                {
                    length[c, j] = (rest[c, j + 1] - rest[c, j]).magnitude;
                    hangs[c, j] = Figure.Hang(rest[c, j + 1] - rest[c, j], outward[c]);
                    bones[c, j] = rig.Tie(name + "_" + c + "_" + j, hangs[c, j]);
                }
            }
            for (int c = 0; c + 1 < chains; c++)
                for (int j = 0; j <= links; j++) apart[c, j] = (rest[c + 1, j] - rest[c, j]).magnitude;
        }

        public void Reset() => fresh = true;

        /// <summary>60 times a second. anchor, turn: the joint it hangs from. solid: what it can't go through.</summary>
        public void Tick(Vector3 anchor, Quaternion turn, Limb[] solid, int first, int count)
        {
            if (!fresh && (anchor + turn * rest[0, 0] - at[0, 0]).sqrMagnitude > 0.5f) fresh = true;
            for (int c = 0; c < chains; c++)
                for (int j = 0; j <= links; j++)
                {
                    var home = anchor + turn * rest[c, j];
                    if (fresh) { at[c, j] = old[c, j] = before[c, j] = home; continue; }
                    before[c, j] = at[c, j];
                    if (j == 0) { at[c, j] = old[c, j] = home; continue; }
                    var p = at[c, j];
                    var next = p + Vector3.ClampMagnitude((p - old[c, j]) * drag, 0.12f) + Vector3.down * (9.8f / 3600f);
                    old[c, j] = p;
                    at[c, j] = Vector3.Lerp(next, home, shape / j);
                }
            if (fresh) { fresh = false; return; }

            for (int round = 0; round < 4; round++)
            {
                for (int c = 0; c + 1 < chains; c++)
                    for (int j = 1; j <= links; j++)
                    {
                        var d = at[c + 1, j] - at[c, j];
                        float far = d.magnitude, want = Mathf.Clamp(far, apart[c, j] * 0.55f, apart[c, j] * 1.2f);
                        if (far < 1e-4f) continue;
                        d *= (far - want) / far * 0.5f;
                        at[c, j] += d; at[c + 1, j] -= d;
                    }
                // Halfway between two chains there's cloth too.
                for (int c = 0; covers && c + 1 < chains; c++)
                {
                    var way = turn * (outward[c] + outward[c + 1]).normalized;
                    for (int j = 1; j <= links; j++)
                    {
                        Vector3 mid = (at[c, j] + at[c + 1, j]) * 0.5f, off = mid;
                        for (int k = first; k < first + count; k++) off = solid[k].Over(off, way, 0.02f, 0.7f);
                        at[c, j] += off - mid; at[c + 1, j] += off - mid;
                    }
                }
                for (int c = 0; c < chains; c++)
                {
                    var way = turn * outward[c];
                    var last = turn * (rest[c, 1] - rest[c, 0]).normalized;
                    for (int j = 1; j <= links; j++)
                    {
                        var p = at[c, j];
                        // It bends, but doesn't fold...
                        p = Vector3.Lerp(p, at[c, j - 1] + last * length[c, j - 1], 0.12f);
                        // ...and stays on its own side of the body.
                        float side = Vector3.Dot(p - anchor, way), least = Vector3.Dot(rest[c, j], outward[c]) * 0.6f;
                        if (side < least) p += way * (least - side);
                        for (int k = first; k < first + count; k++) p = covers ? solid[k].Over(p, way, 0.02f, 0.7f) : solid[k].Out(p, 0.018f);
                        if (p.y < 0.02f) p.y = 0.02f;
                        last = (p - at[c, j - 1]).normalized;
                        at[c, j] = at[c, j - 1] + last * length[c, j - 1];
                    }
                }
            }
        }

        /// <summary>part: how far on from the last tick but one to the last.</summary>
        public void Draw(Vector3 anchor, Quaternion turn, float part)
        {
            for (int c = 0; c < chains; c++)
            {
                var from = anchor + turn * rest[c, 0];
                for (int j = 0; j < links; j++)
                {
                    var to = Vector3.Lerp(before[c, j + 1], at[c, j + 1], part);
                    var down = turn * (rest[c, j + 1] - rest[c, j]);
                    bones[c, j].Put(from, Quaternion.FromToRotation(down, to - from) * turn * hangs[c, j]); // swings, never twists
                    from = to;
                }
            }
        }

        /// <summary>The middle of its lower edge.</summary>
        public Vector3 Hem(float part)
        {
            var sum = Vector3.zero;
            for (int c = 0; c < chains; c++) sum += Vector3.Lerp(before[c, links], at[c, links], part);
            return sum / chains;
        }
    }
}
