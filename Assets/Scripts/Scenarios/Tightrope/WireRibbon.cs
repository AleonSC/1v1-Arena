using UnityEngine;

namespace Wire
{
    /// <summary>The loose end of something tied: a chain of points that hangs, blows about and keeps clear of the body.</summary>
    public sealed class WireRibbon
    {
        const int Links = 7;
        readonly Vector3[] at = new Vector3[Links + 1], was = new Vector3[Links + 1];
        readonly float wide, link, phase;
        bool placed;
        float time;
        /// <summary>Its two edges, taking turns from the top down, and which way it faces there.</summary>
        public readonly Vector3[] Spots = new Vector3[(Links + 1) * 2], Flat = new Vector3[(Links + 1) * 2];

        WireRibbon(float wide, float length, float phase) { this.wide = wide; link = length / Links; this.phase = phase; }

        /// <summary>What everybody wears: two ends of a sash, and two of a headband.</summary>
        public static WireRibbon[] Set() => new[] { new WireRibbon(0.052f, 0.50f, 0f), new WireRibbon(0.05f, 0.42f, 2.1f), new WireRibbon(0.03f, 0.40f, 4.4f), new WireRibbon(0.03f, 0.33f, 5.9f) };

        public static int[] Triangles()
        {
            var tris = new int[Links * 6];
            for (int i = 0; i < Links; i++)
            {
                int k = i * 2;
                new[] { k, k + 1, k + 2, k + 2, k + 1, k + 3 }.CopyTo(tris, i * 6);
            }
            return tris;
        }

        /// <summary>All of them, tied to where they belong. wind: which way the air goes, and how fast.</summary>
        public static void Update(WireRibbon[] set, WirePose p, Vector3 wind, float dt)
        {
            for (int k = 0; k < 2; k++)
            {
                set[k].Update(p.Spot(Bone.Hips, k == 0 ? -0.028f : 0.028f, 0.105f, -0.158f), p.From[(int)Bone.Hips], 0.235f, wind, dt);
                set[k + 2].Update(p.Spot(Bone.Head, k == 0 ? -0.012f : 0.012f, 0.122f, -0.132f), p.From[(int)Bone.Head] - Vector3.up * 0.1f, 0.125f, wind, dt);
            }
        }

        /// <summary>tied: where it hangs from. body, thick: a ball it can't go into.</summary>
        void Update(Vector3 tied, Vector3 body, float thick, Vector3 wind, float dt)
        {
            if (!placed || (tied - at[0]).sqrMagnitude > 1f) { placed = true; for (int i = 0; i <= Links; i++) at[i] = was[i] = tied + Vector3.down * (link * i); }
            var jump = tied - at[0];
            at[0] = was[0] = tied;
            if (dt <= 0f) for (int i = 1; i <= Links; i++) { at[i] += jump; was[i] += jump; }
            for (float left = Mathf.Min(dt, 0.06f); left > 0.0005f; left -= 0.012f)
            {
                float step = Mathf.Min(left, 0.012f);
                time += step;
                for (int i = 1; i <= Links; i++)
                {
                    var going = (at[i] - was[i]) * 0.965f;
                    float t = time * 5f + phase - i * 0.8f;
                    var push = wind * 2.2f + new Vector3(Mathf.Sin(t), 0.35f * Mathf.Sin(t * 1.7f), Mathf.Cos(t * 0.83f)) * (1.4f + wind.magnitude * 0.8f) + Vector3.down * 9.8f;
                    was[i] = at[i];
                    at[i] += going + push * (step * step);
                }
                for (int round = 0; round < 3; round++)
                    for (int i = 1; i <= Links; i++)
                    {
                        var to = at[i] - at[i - 1];
                        float far = Mathf.Max(to.magnitude, 1e-4f);
                        var fix = to * ((far - link) / far);
                        if (i == 1) at[i] -= fix; else { at[i] -= fix * 0.5f; at[i - 1] += fix * 0.5f; }
                        // A little slack for the skirt of a jacket: wider further down.
                        var off = at[i] - body; off.y = 0f;
                        float near = off.magnitude;
                        if (Mathf.Abs(at[i].y - body.y) < 0.35f && near < thick) at[i] += (near > 1e-3f ? off / near : Vector3.back) * (thick - near);
                    }
                at[0] = tied;
            }
            for (int i = 0; i <= Links; i++)
            {
                var along = (at[Mathf.Min(i + 1, Links)] - at[Mathf.Max(i - 1, 0)]).normalized;
                var away = WirePose.Square(new Vector3(at[i].x - body.x, 0f, at[i].z - body.z), along);
                var side = Vector3.Cross(along, away) * (wide * (i == 0 ? 0.3f : 0.5f) * (i == Links ? 0.75f : 1f));
                Spots[i * 2] = at[i] - side; Spots[i * 2 + 1] = at[i] + side;
                Flat[i * 2] = Flat[i * 2 + 1] = away;
            }
        }
    }
}
