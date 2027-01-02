using UnityEngine;

namespace Bull
{
    /// <summary>
    /// The bull and what it stands on, put together from the pieces of Art/TinBull/pack.py. Its body turns about a ball on top of a spring.
    /// Everything about how it moves is in Buck: a clock that goes round once a jump, and how wild that is.
    /// x is ahead, y up, and what is nearer to the audience has the smaller z.
    /// </summary>
    public sealed class BullBeast
    {
        struct Leg { public Vector2 Hip, Knee, Foot; public Leg(float a, float b, float c, float d, float e, float f) { Hip = new Vector2(a, b); Knee = new Vector2(c, d); Foot = new Vector2(e, f); } }
        // Front and back, as they trot, kick out behind, and stand up on the hind ones
        static readonly Leg[] trot = { new Leg(0.72f, -0.25f, 1.05f, -0.85f, 0.72f, -1.20f), new Leg(-0.95f, -0.15f, -0.85f, -0.85f, -1.25f, -1.20f) };
        static readonly Leg[] kick = { new Leg(0.72f, -0.25f, 0.95f, -0.90f, 0.55f, -1.15f), new Leg(-1.00f, -0.05f, -1.75f, -0.12f, -2.45f, 0.12f) };
        static readonly Leg[] rear = { new Leg(0.75f, -0.15f, 1.40f, -0.45f, 1.20f, -1.00f), new Leg(-0.95f, -0.15f, -0.70f, -0.90f, -1.15f, -1.30f) };
        const float High = 1.82f, Above = 0.95f;

        /// <summary>The middle of its body: whoever rides hangs on this.</summary>
        public Transform Body => body.At;
        /// <summary>Nose down, and over to the side of the audience, in degrees. How far it has turned.</summary>
        public float Pitch { get; private set; }
        public float Roll { get; private set; }
        public float Yaw { get; private set; }
        /// <summary>How hard it is thrown up now: a hat feels that.</summary>
        public float Lift { get; private set; }
        /// <summary>It has come down from a jump, in this picture.</summary>
        public bool Lands { get; private set; }

        readonly Transform root, hub;
        readonly Prop stand, body, neck, head, eyes, tail, key, spring, pivot;
        readonly Prop[] gears = new Prop[3];
        readonly Prop[,] upper = new Prop[2, 2], knee = new Prop[2, 2], lower = new Prop[2, 2], hoof = new Prop[2, 2];
        float phase, jolt, wild, wind, spun, turning, sag, nod, rise;

        public BullBeast(Transform parent)
        {
            root = new GameObject("Bull").transform;
            root.SetParent(parent, false);
            stand = new Prop(root, "Stand"); spring = new Prop(root, "Spring"); pivot = new Prop(root, "Pivot");
            for (int i = 0; i < 3; i++) gears[i] = new Prop(root, "Gear " + i);
            hub = new GameObject("Hub").transform;
            hub.SetParent(root, false);
            body = new Prop(hub, "Bull");
            body.Put(new Vector3(0f, Above, 0f), Quaternion.identity);
            neck = new Prop(Body, "Neck"); head = new Prop(Body, "Head"); eyes = new Prop(head.At, "Eyes"); tail = new Prop(Body, "Tail"); key = new Prop(Body, "Key");
            for (int f = 0; f < 2; f++)
                for (int s = 0; s < 2; s++) { upper[f, s] = new Prop(Body, f == 0 ? "Leg front" : "Leg back"); knee[f, s] = new Prop(Body, "Knee"); lower[f, s] = new Prop(Body, "Shank"); hoof[f, s] = new Prop(Body, "Hoof"); }
        }

        public void Reset() { phase = jolt = wild = spun = turning = sag = nod = 0f; }
        /// <summary>One jump that is harder than the others.</summary>
        public void Jolt(float much) => jolt = Mathf.Max(jolt, much);
        /// <summary>Once round.</summary>
        public void Spin() { if (turning <= 0f) turning = 360f; }
        public Vector3 Nose => Body.TransformPoint(new Vector3(2.85f, 0.05f, -0.1f));
        public Vector3 Middle => Body.position;

        public Color Hue { set { body.Hue = value; stand.Hue = value; } }

        /// <summary>
        /// how: 0 it stands, 1 it trots, 2 it bucks, 3 it is wild, 4 it is furious, and anything between. winds: its key is being turned.
        /// limp: it has given up. pull: somebody leans, and it does too, -1 to 1.
        /// </summary>
        public void Buck(Vector3 at, float how, bool winds, bool limp, float pull, float clock, float dt)
        {
            wild = Mathf.MoveTowards(wild, how, dt * (how > wild ? 2.5f : 1.6f));
            jolt = Mathf.MoveTowards(jolt, 0f, dt * 1.7f);
            float go = Mathf.Clamp01(wild), hard = Mathf.Clamp01((wild - 1f) / 3f), was = Mathf.Sin(phase);
            phase += dt * Mathf.PI * 2f * (Mathf.Lerp(1.25f, 1.75f, hard) + 0.5f * jolt) * go;
            float swing = Mathf.Sin(phase);
            Lands = was > 0f && swing <= 0f && go > 0.5f;

            float far = Mathf.Lerp(4f, 27f, Mathf.Clamp01((wild - 1f) * 1.1f)) + 5f * hard + 16f * jolt;
            float pitch = far * go * (swing + 0.22f * Mathf.Sin(phase * 2f + 0.6f)) - 2f, roll = go * hard * (15f * Mathf.Sin(phase * 0.5f + 0.7f) + 6f * Mathf.Sin(phase * 1.5f)) + pull * 17f;
            float up = go * (0.05f + 0.20f * Mathf.Clamp01(wild - 1f) + 0.18f * jolt) * Mathf.Abs(Mathf.Cos(phase));
            float side = 24f + go * (4f + 13f * hard) * Mathf.Sin(phase * 0.31f + 1f);
            if (turning > 0f) { float by = Mathf.Min(turning, dt * (150f + 260f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(1f - turning / 360f)))); turning -= by; spun += by; }
            sag = Mathf.MoveTowards(sag, limp ? 1f : 0f, dt * 1.5f);
            Lift = up * Mathf.Max(0f, -Mathf.Sin(phase * 2f));
            float k = 1f - Mathf.Exp(-26f * dt);
            Pitch = Mathf.Lerp(Pitch, pitch + 9f * sag, k); Roll = Mathf.Lerp(Roll, roll, k); Yaw = side + spun; rise = Mathf.Lerp(rise, up - 0.16f * sag, k);

            root.localPosition = at;
            float high = High + rise;
            hub.localPosition = new Vector3(0f, high, 0f);
            hub.localRotation = Quaternion.AngleAxis(Yaw, Vector3.up) * Quaternion.AngleAxis(-Pitch, Vector3.forward) * Quaternion.AngleAxis(Roll, Vector3.right);
            pivot.Put(new Vector3(0f, high, 0f), Quaternion.identity);
            spring.Put(new Vector3(0f, 0.92f, 0f), Quaternion.identity, new Vector3(1f, 0.80f + rise, 1f));

            // Everything goes by clockwork
            wind += dt * (winds ? -300f : 40f + 110f * wild);
            key.Put(new Vector3(-0.84f, 0.12f, -0.62f), Quaternion.AngleAxis(wind, Vector3.forward));
            float turn = wind * 0.32f;
            gears[0].Put(new Vector3(-0.50f, 0.42f, -1.98f), Quaternion.AngleAxis(turn, Vector3.forward));
            gears[1].Put(new Vector3(0.22f, 0.52f, -2.0f), Quaternion.AngleAxis(-turn * 1.2f + 8f, Vector3.forward));
            gears[2].Put(new Vector3(0.80f, 0.40f, -1.96f), Quaternion.AngleAxis(turn * 1.5f, Vector3.forward));

            // Its legs go with the jump
            float back = Mathf.Clamp01(Pitch / 24f) * (1f - sag), upright = Mathf.Clamp01(-Pitch / 27f);
            for (int f = 0; f < 2; f++)
                for (int s = 0; s < 2; s++)
                {
                    float near = s == 0 ? 0f : 1f, z = s == 0 ? -1f : 1f, step = Mathf.Sin(phase + (f + s) * Mathf.PI) * go * Mathf.Lerp(0.16f, 0.26f, hard);
                    Vector2 Mix(Vector2 a, Vector2 b, Vector2 c) => a + (b - a) * back + (c - a) * upright;
                    Vector2 hip = Mix(trot[f].Hip, kick[f].Hip, rear[f].Hip), bend = Mix(trot[f].Knee, kick[f].Knee, rear[f].Knee) + new Vector2(0.18f * near + step * 0.5f, 0.10f * near), foot = Mix(trot[f].Foot, kick[f].Foot, rear[f].Foot) + new Vector2(0.25f * near + step, 0.14f * near + 0.10f * Mathf.Abs(step));
                    Vector3 h = new Vector3(hip.x, hip.y, z * 0.46f), kn = new Vector3(bend.x, bend.y, z * 0.50f), fo = new Vector3(foot.x, foot.y, z * 0.50f);
                    upper[f, s].Reach(h, kn, Vector3.right, 1f, 1f); lower[f, s].Reach(kn, fo, Vector3.right, 1f, 1f);
                    knee[f, s].Put(kn, Quaternion.identity);
                    hoof[f, s].Put(fo, Prop.Along(kn - fo, Vector3.right));
                }

            nod = Mathf.Lerp(nod, 3f + Pitch * 0.55f + 10f * hard + 6f * swing * go + 26f * sag, 1f - Mathf.Exp(-12f * dt));
            Vector3 at0 = new Vector3(1.12f, 0.18f, 0f), at1 = new Vector3(1.74f, 0.52f - 0.10f * sag, 0f) + new Vector3(0.05f, 0.06f, 0f) * (swing * go);
            neck.Reach(at0, at1, Vector3.right, 1f, 1f);
            head.Put(at1 + new Vector3(0.21f, 0.10f, 0f), Quaternion.AngleAxis(-nod, Vector3.forward) * Quaternion.AngleAxis(6f * Mathf.Sin(clock * 0.9f) * (1f - hard), Vector3.up) * Quaternion.AngleAxis(9f * hard * Mathf.Sin(phase * 0.5f), Vector3.right), 1.12f);
            eyes.Model = wild > 3.4f && !limp ? "Eyes lit" : "Eyes";
            eyes.Glow = 0.5f + 0.5f * Mathf.Sin(clock * 23f);
            tail.Put(new Vector3(-1.45f, 0.18f, 0f), Quaternion.AngleAxis(-Pitch * 0.5f + 10f * Mathf.Sin(phase + 1f) * go - 24f * sag, Vector3.forward) * Quaternion.AngleAxis(22f * Mathf.Sin(phase * 0.5f + clock) * (0.3f + go), Vector3.up), new Vector3(1f, 1f + 0.45f * hard + 0.12f * swing * go, 1f));
        }
    }
}
