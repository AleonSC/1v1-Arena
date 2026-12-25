using UnityEngine;
using Wire.Sim;

namespace Wire
{
    /// <summary>The blur behind the end of a swinging stick: where it has been in the last few pictures.</summary>
    public sealed class WireTrail
    {
        const int Long = 9;
        readonly Vector3[] tips = new Vector3[Long], mids = new Vector3[Long];
        public readonly Vector3[] Spots = new Vector3[Long * 2];
        public readonly Color[] Colors = new Color[Long * 2];
        public float Strength { get; private set; }

        public static int[] Triangles()
        {
            var tris = new int[(Long - 1) * 6];
            for (int i = 0; i < Long - 1; i++) { int k = i * 2; new[] { k, k + 1, k + 2, k + 2, k + 1, k + 3 }.CopyTo(tris, i * 6); }
            return tris;
        }

        public void Update(Walker w, WirePose p, float dt)
        {
            bool cuts = w.Up && w.Side != 0 && w.Swing > 0.23f && (w.Blow == Blow.Coming || w.Since < 0.12f);
            Strength = Mathf.MoveTowards(Strength, cuts ? 1f : 0f, dt * (cuts ? 14f : 7f));
            Vector3 tip = p.StickAt + p.StickWay * (w.Side * WirePose.StickHalf), mid = p.StickAt + p.StickWay * (w.Side * WirePose.StickHalf * 0.45f);
            if (Strength <= 0f) { for (int i = 0; i < Long; i++) { tips[i] = tip; mids[i] = mid; } return; }
            if (dt > 0f)
            {
                for (int i = Long - 1; i > 0; i--) { tips[i] = tips[i - 1]; mids[i] = mids[i - 1]; }
                tips[0] = tip; mids[0] = mid;
            }
            for (int i = 0; i < Long; i++)
            {
                Spots[i * 2] = mids[i]; Spots[i * 2 + 1] = tips[i];
                Colors[i * 2] = new Color(1f, 1f, 1f, 0f); Colors[i * 2 + 1] = new Color(1f, 1f, 1f, (1f - (float)i / (Long - 1)) * Strength * 0.55f);
            }
        }
    }
}
