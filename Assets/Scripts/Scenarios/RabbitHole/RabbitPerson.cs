using UnityEngine;

namespace Rabbit
{
    /// <summary>The White Rabbit, who is red, or Alice, who is blue: how they are made, how they hold themselves on the way down, and the ribbon that flies behind them.</summary>
    public sealed class RabbitPerson
    {
        sealed class Limb { public Transform Upper, Lower, Thigh, Shin; public float Side; }

        const float Size = 1.12f, Wide = 0.15f, Long = 4.2f;
        const int Links = 26;

        public readonly Transform Root;
        readonly int who;
        readonly Material paint, silk;
        readonly Transform head;
        readonly Limb[] limbs = new Limb[2];
        readonly Transform[] ears = new Transform[2];
        readonly System.Collections.Generic.List<Mesh> made = new System.Collections.Generic.List<Mesh>();
        readonly GameObject scarf;
        readonly Mesh ribbon;
        readonly Vector3[] points = new Vector3[Links * 2], normals = new Vector3[Links * 2];
        Vector2 leaning;
        float clock, spin, gone;

        static Vector3 V(float x, float y, float z = 0f) => new Vector3(x, y, z);
        const float Pi = Mathf.PI;
        static readonly int glow = Shader.PropertyToID("_Glow");

        public RabbitPerson(Transform parent, int who)
        {
            this.who = who;
            paint = RabbitLook.Paint("RabbitPaint"); silk = RabbitLook.Paint("RabbitPaint");
            Root = new GameObject(who == 0 ? "White Rabbit" : "Alice").transform;
            Root.SetParent(parent, false);
            Root.localScale = Vector3.one * Size;
            var s = new Sculptor(made);
            if (who == 0) Rabbit(s, out head); else Alice(s, out head);

            scarf = new GameObject("Ribbon");
            scarf.transform.SetParent(parent, false);
            ribbon = new Mesh { name = "Ribbon", hideFlags = HideFlags.DontSave };
            ribbon.MarkDynamic();
            var own = who == 0 ? new Color(0.80f, 0.04f, 0.05f) : new Color(0.10f, 0.32f, 0.85f);
            var colors = new Color32[Links * 2]; var uv = new Vector4[Links * 2]; var triangles = new int[(Links - 1) * 6];
            for (int i = 0; i < colors.Length; i++) { colors[i] = new Color(Mathf.Sqrt(own.r), Mathf.Sqrt(own.g), Mathf.Sqrt(own.b), 0f); uv[i] = new Vector4(0f, 0f, -1f, 0.12f); }
            for (int i = 0; i < Links - 1; i++) { int k = i * 6, v = i * 2; triangles[k] = v; triangles[k + 1] = triangles[k + 3] = v + 1; triangles[k + 2] = triangles[k + 5] = v + 2; triangles[k + 4] = v + 3; }
            ribbon.SetVertices(points); ribbon.SetNormals(normals); ribbon.SetColors(colors); ribbon.SetUVs(0, uv);
            ribbon.SetTriangles(triangles, 0);
            ribbon.bounds = new Bounds(Vector3.zero, Vector3.one * 60f);
            Sculptor.Show(scarf, ribbon, silk);
            clock = who * 3.7f;
        }

        public void Destroy() { Object.Destroy(paint); Object.Destroy(silk); Object.Destroy(ribbon); foreach (var m in made) Object.Destroy(m); }

        public void Reset() { leaning = Vector2.zero; spin = gone = 0f; }

        // ---------------------------------------------------------------- how they are made

        /// <summary>Joints: shoulder, elbow, hip and knee. Both arms and legs grow upwards from there, and are turned round later.</summary>
        void Join(int i, Transform body, Vector2 shoulder, Vector2 hip, System.Func<Vector3, Transform> upper, System.Func<Transform, Transform> lower, System.Func<Vector3, Transform> thigh, System.Func<Transform, Transform> shin)
        {
            float side = i == 0 ? -1f : 1f;
            var a = upper(V(side * shoulder.x, shoulder.y)); var t = thigh(V(side * hip.x, hip.y));
            limbs[i] = new Limb { Side = side, Upper = a, Lower = lower(a), Thigh = t, Shin = shin(t) };
        }

        void Alice(Sculptor s, out Transform head)
        {
            Cloth dress = new Cloth(0.09f, 0.30f, 0.78f), white = new Cloth(0.93f, 0.90f, 0.84f), skin = new Cloth(0.95f, 0.62f, 0.45f), hair = new Cloth(0.92f, 0.58f, 0.13f), black = new Cloth(0.012f, 0.012f, 0.016f),
                sock = new Cloth(0.92f, 0.90f, 0.85f).With(1, 5f, 0.05f, 0.10f, 0.30f), blush = new Cloth(0.92f, 0.36f, 0.30f);
            black.Shine = 0.5f;
            Vector2 P(float x, float y) => new Vector2(x, y);
            s.Roll(dress, 0.29f, 0.34f, V(0f, 0.08f), null, V(1.1f, 1f, 0.85f));
            s.Lathe(dress, Vector3.zero, null, null, 40, P(0.27f, -0.2f), P(0.42f, -0.34f), P(0.70f, -0.62f), P(0.92f, -0.98f), P(0.95f, -1.04f), P(0.90f, -1.02f));
            s.Lathe(white, Vector3.zero, null, null, 40, P(0.3f, -0.3f), P(0.62f, -0.66f), P(0.86f, -1.06f), P(0.90f, -1.15f), P(0.84f, -1.12f));
            s.Ball(white, 0.3f, V(0f, 0.10f, -0.12f), V(0.85f, 1.15f, 0.6f)); // the apron
            s.Lathe(white, V(0f, 0f, -0.03f), null, V(0.62f, 1f, 1.02f), 30, P(0.315f, -0.2f), P(0.465f, -0.33f), P(0.745f, -0.62f), P(0.885f, -0.86f));
            s.Ring(white, 0.31f, 0.055f, V(0f, -0.2f), V(Pi / 2f, 0f, 0f), V(1.06f, 0.86f, 1f));
            for (int k = -1; k <= 1; k += 2) // and its bow
            {
                s.Ball(white, 0.24f, V(k * 0.27f, -0.16f, 0.40f), V(1.25f, 0.75f, 0.4f), V(0f, 0f, k * 0.5f));
                s.Roll(white, 0.085f, 0.62f, V(k * 0.17f, -0.58f, 0.62f), V(-0.55f, 0f, k * 0.22f), V(1f, 1f, 0.4f));
            }
            s.Ball(white, 0.1f, V(0f, -0.17f, 0.43f));
            s.Ring(white, 0.17f, 0.06f, V(0f, 0.47f), V(Pi / 2f, 0f, 0f));
            var body = s.Done(Root, "Body", Vector3.zero, paint);

            s.Ball(skin, 0.47f, V(0f, 0f, -0.05f), V(1f, 0.98f, 0.96f), null, 30);
            s.Ball(hair, 0.52f, V(0f, 0.07f, 0.07f), V(1.02f, 1f, 0.98f), null, 30);
            for (int a = 0; a < 9; a++) { float f = (a - 4) / 4f; s.Roll(hair, 0.15f - 0.02f * Mathf.Abs(f), 0.62f, V(f * 0.40f, -0.22f + 0.05f * Mathf.Abs(f), 0.36f - 0.16f * f * f), V(-0.75f + a % 2 * 0.22f, 0f, f * 0.42f), V(1f, 1.1f, 0.9f)); }
            for (int k = -1; k <= 1; k += 2) s.Roll(hair, 0.09f, 0.22f, V(k * 0.40f, -0.05f, -0.22f), V(0f, 0f, k * 0.12f));
            for (int a = -2; a <= 2; a++) s.Ball(hair, 0.13f, V(a * 0.15f, 0.33f - Mathf.Abs(a) * 0.035f, -0.35f), V(0.9f, 1.15f, 0.7f), V(0f, 0f, a * -0.3f));
            s.Ring(black, 0.55f, 0.045f, V(0f, 0.06f, 0.02f), null, null, 0.5f);
            for (int k = -1; k <= 1; k += 2)
            {
                s.Ball(black, 0.17f, V(k * 0.17f, 0.66f, 0.03f), V(1.15f, 0.7f, 0.5f), V(0f, 0f, k * 0.45f));
                s.Ball(white.Bared(), 0.085f, V(k * 0.17f, 0f, -0.455f), V(0.9f, 1.25f, 0.45f));
                s.Ball(new Cloth(0.04f, 0.16f, 0.45f).Bared(), 0.055f, V(k * 0.165f, -0.01f, -0.495f), V(0.95f, 1.3f, 0.4f));
                s.Ball(blush.Bared(), 0.075f, V(k * 0.29f, -0.13f, -0.392f), V(1f, 0.6f, 0.2f), V(0f, k * 0.62f, 0f));
            }
            s.Ball(blush.Bared(), 0.035f, V(0f, -0.08f, -0.53f));
            s.Ball(new Cloth(0.55f, 0.06f, 0.07f).Bared(), 0.045f, V(0f, -0.2f, -0.478f), V(1.3f, 0.6f, 0.4f));
            head = s.Done(body, "Head", V(0f, 0.93f, -0.02f), paint);

            for (int i = 0; i < 2; i++)
                Join(i, body, V(0.33f, 0.28f), V(0.17f, -0.62f), at =>
                {
                    s.Ball(dress, 0.21f, V(0f, 0.08f)); s.Ring(white, 0.14f, 0.05f, V(0f, 0.24f), V(Pi / 2f, 0f, 0f)); s.Roll(skin, 0.095f, 0.3f, V(0f, 0.28f));
                    return s.Done(body, "Arm", at, paint);
                }, a =>
                {
                    s.Roll(skin, 0.085f, 0.34f, V(0f, 0.2f)); s.Ball(skin, 0.12f, V(0f, 0.48f), V(1f, 1.1f, 0.75f));
                    return s.Done(a, "Hand", V(0f, 0.42f), paint);
                }, at => { s.Roll(sock, 0.125f, 0.5f, V(0f, 0.32f)); return s.Done(body, "Leg", at, paint); }, t =>
                {
                    s.Roll(sock, 0.11f, 0.42f, V(0f, 0.28f)); s.Ball(black, 0.17f, V(0f, 0.62f, -0.08f), V(0.85f, 0.75f, 1.45f)); s.Ring(black, 0.115f, 0.03f, V(0f, 0.50f), V(Pi / 2f, 0f, 0f));
                    return s.Done(t, "Foot", V(0f, 0.62f), paint);
                });
        }

        void Rabbit(Sculptor s, out Transform head)
        {
            Cloth fur = new Cloth(0.88f, 0.85f, 0.80f), coat = new Cloth(0.72f, 0.03f, 0.045f), pink = new Cloth(0.90f, 0.42f, 0.40f), gold = new Cloth(0.95f, 0.60f, 0.14f), check = new Cloth(0.92f, 0.74f, 0.30f).With(2, 4.5f, 0.35f, 0.14f, 0.03f),
                black = new Cloth(0.012f, 0.012f, 0.016f), white = new Cloth(0.9f, 0.9f, 0.88f);
            gold.Shine = 0.6f; black.Shine = 0.5f;
            s.Roll(coat, 0.40f, 0.42f, V(0f, -0.05f), null, V(1.08f, 1f, 0.9f));
            s.Ball(check, 0.36f, V(0f, -0.10f, -0.14f), V(0.82f, 1.35f, 0.86f));
            s.Ball(fur, 0.40f, V(0f, -0.52f), V(1f, 0.7f, 0.86f)); s.Ball(fur, 0.21f, V(0f, -0.66f, 0.40f));
            for (int k = -1; k <= 1; k += 2)
            {
                s.Roll(coat, 0.17f, 0.70f, V(k * 0.20f, -0.78f, 0.42f), V(-0.42f, 0f, k * 0.13f), V(1f, 1f, 0.32f)); // tails
                s.Ball(gold, 0.05f, V(k * 0.15f, -0.33f, 0.40f));
                s.Roll(coat, 0.075f, 0.4f, V(k * 0.20f, 0.16f, -0.33f), V(0f, 0f, -k * 0.35f), V(1f, 1f, 0.6f));
                s.Ball(white, 0.13f, V(k * 0.13f, 0.40f, -0.33f), V(1.25f, 0.75f, 0.5f), V(0f, 0f, k * 0.4f));
            }
            for (int a = 0; a < 3; a++) s.Ball(gold, 0.04f, V(0f, 0.02f - 0.2f * a, -0.46f));
            s.Ring(white, 0.24f, 0.085f, V(0f, 0.45f), V(Pi / 2f, 0f, 0f));
            var body = s.Done(Root, "Body", Vector3.zero, paint);

            s.Ball(fur, 0.46f, Vector3.zero, null, null, 30);
            s.Ball(fur, 0.24f, V(0f, -0.13f, -0.34f), V(1.15f, 0.8f, 0.85f));
            for (int k = -1; k <= 1; k += 2)
            {
                s.Ball(fur, 0.15f, V(k * 0.13f, -0.14f, -0.46f), V(1f, 0.8f, 0.8f)); s.Ball(fur, 0.18f, V(k * 0.33f, -0.12f, -0.22f));
                s.Ball(black, 0.075f, V(k * 0.20f, 0.09f, -0.42f), V(0.9f, 1.3f, 0.5f)); s.Ball(white.Lit(1f).Bared(), 0.022f, V(k * 0.19f, 0.14f, -0.46f));
            }
            s.Ball(pink, 0.055f, V(0f, -0.05f, -0.585f), V(1.3f, 0.8f, 0.7f));
            s.Box(white, 0.11f, 0.12f, 0.04f, V(0f, -0.27f, -0.50f));
            s.Ring(gold, 0.12f, 0.018f, V(-0.20f, 0.09f, -0.455f));
            head = s.Done(body, "Head", V(0f, 0.92f, -0.02f), paint);
            for (int i = 0; i < 2; i++)
            {
                s.Roll(fur, 0.135f, 0.80f, V(0f, 0.48f), null, V(1f, 1f, 0.55f)); s.Roll(pink, 0.08f, 0.66f, V(0f, 0.48f, -0.05f), null, V(1f, 1f, 0.35f));
                ears[i] = s.Done(head, "Ear", V((i * 2 - 1) * 0.17f, 0.36f, 0.06f), paint);
            }

            for (int i = 0; i < 2; i++)
                Join(i, body, V(0.42f, 0.24f), V(0.24f, -0.62f), at => { s.Roll(coat, 0.16f, 0.36f, V(0f, 0.2f)); return s.Done(body, "Arm", at, paint); }, a =>
                {
                    s.Roll(coat, 0.15f, 0.24f, V(0f, 0.17f)); s.Ring(white, 0.145f, 0.05f, V(0f, 0.36f), V(Pi / 2f, 0f, 0f)); s.Ball(fur, 0.16f, V(0f, 0.5f));
                    if (i == 1) // late already
                    {
                        const float y = 0.74f;
                        s.Rod(gold, 0.25f, 0.25f, 0.09f, V(0f, y), V(Pi / 2f, 0f, 0f)); s.Rod(white, 0.2f, 0.2f, 0.1f, V(0f, y), V(Pi / 2f, 0f, 0f));
                        for (int z = -1; z <= 1; z += 2) { s.Box(black, 0.025f, 0.14f, 0.012f, V(0f, y + 0.06f, z * 0.056f)); s.Box(black, 0.11f, 0.025f, 0.012f, V(0.05f, y, z * 0.056f)); }
                        s.Ring(gold, 0.05f, 0.02f, V(0f, y - 0.29f), null, null, 1f, 14);
                    }
                    return s.Done(a, "Hand", V(0f, 0.46f), paint);
                }, at => { s.Roll(fur, 0.20f, 0.36f, V(0f, 0.24f)); return s.Done(body, "Leg", at, paint); }, t =>
                {
                    s.Roll(fur, 0.13f, 0.30f, V(0f, 0.22f)); s.Roll(fur, 0.14f, 0.46f, V(0f, 0.5f, -0.16f), V(Pi / 2f, 0f, 0f), V(1f, 1f, 0.75f));
                    return s.Done(t, "Foot", V(0f, 0.52f), paint);
                });
        }

        // ---------------------------------------------------------------- how they fall

        /// <param name="out_">No hearts left: tumbling, and left behind.</param>
        public void Pose(Vector2 at, Vector2 speed, float safe, bool out_, float dt)
        {
            float S(float v) => Mathf.Sin(v);
            float t = clock += dt, flail = out_ ? 2.4f : safe > 0f ? 1.8f : 1f;
            leaning += (speed - leaning) * (1f - Mathf.Exp(-7.7f * dt));
            gone = out_ ? gone + dt : 0f;
            spin = out_ ? spin + dt * 7f : safe > 0f ? spin + dt * 9f * Mathf.Max(0f, safe - 0.7f) : spin * Mathf.Exp(-dt * 6f);
            if (safe <= 0f && !out_) spin = Mathf.Repeat(spin + Pi, 2f * Pi) - Pi; // the short way back
            float lx = leaning.x, ly = leaning.y;

            bool there = gone < 1f;
            if (Root.gameObject.activeSelf != there) { Root.gameObject.SetActive(there); scarf.SetActive(there); }
            if (!there) return;
            Root.localPosition = V(at.x, at.y + 0.06f * S(t * 3f), -gone * 9f);
            Root.localRotation = Sculptor.Turn(ly * 0.032f + 0.12f * S(t * 1.7f) + (out_ ? spin * 0.6f : 0f), lx * 0.04f + (out_ ? spin * 0.3f : 0f), -lx * 0.035f + 0.07f * S(t * 2.1f) + spin * 1.1f);
            head.localRotation = Sculptor.Turn(-0.32f + 0.05f * S(t * 4f) - ly * 0.01f, -lx * 0.02f, -lx * 0.02f);
            foreach (var j in limbs)
            {
                float q = j.Side, w = S(t * 9f + q) * 0.13f * flail, v = S(t * 11f + q * 2f) * 0.16f * flail;
                j.Upper.localRotation = Sculptor.Turn(0.45f + w, 0f, -q * (1.28f + v * 0.6f - ly * 0.012f));
                j.Lower.localRotation = Sculptor.Turn(0.30f + v, 0f, q * (1.15f + w));
                j.Thigh.localRotation = Sculptor.Turn(-0.32f + w * 0.8f, 0f, Pi + q * (0.42f + v * 0.4f));
                j.Shin.localRotation = Sculptor.Turn(-0.95f - v * 0.7f, 0f, -q * 0.12f);
            }
            if (ears[0] != null) for (int i = 0; i < 2; i++) { float side = i * 2 - 1; ears[i].localRotation = Sculptor.Turn(0.75f + 0.14f * S(t * 7f + side), 0f, -side * (0.16f + 0.05f * S(t * 5f))); }
            paint.SetFloat(glow, safe > 0f && !out_ && (int)(safe * 9f) % 2 == 1 ? 0.7f : 0f);

            // The ribbon: a wave that runs up it, and lags behind
            var from = Root.localPosition;
            for (int j = 0; j < Links; j++)
            {
                float f = j / (Links - 1f), far = f * Long, wide = Wide * (1f - 0.25f * f), a = S(t * 5f - f * 4f) * 0.9f;
                var p = V(from.x - lx * 0.05f * far * f + S(t * 8f - f * 7f) * 0.34f * f + 0.1f * f * (who == 0 ? 1f : -1f), from.y + 0.55f - ly * 0.05f * far * f + (S(t * 6.3f - f * 6f + 1f) * 0.26f + 0.75f) * f, from.z - 0.42f - far);
                var across = V(Mathf.Cos(a), S(a)) * wide;
                points[j * 2] = p - across; points[j * 2 + 1] = p + across;
                normals[j * 2] = normals[j * 2 + 1] = V(-S(a), Mathf.Cos(a), -0.5f).normalized;
            }
            ribbon.SetVertices(points); ribbon.SetNormals(normals);
        }
    }
}
