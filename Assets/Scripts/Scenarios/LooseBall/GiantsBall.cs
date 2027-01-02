using UnityEngine;

namespace Giants
{
    /// <summary>The ball: it rolls, but its face stays on top of that, looks where it wants to go, and at whoever is about to kick it.</summary>
    public sealed class GiantsBall
    {
        const float R = Sim.Rules.Ball;
        readonly Transform stretch, face;
        readonly Prop ball, mouth;
        readonly Prop[] eyes = new Prop[2], pupils = new Prop[2], brows = new Prop[2];
        Quaternion roll = Quaternion.Euler(20f, 30f, 0f);
        Vector3 at, look = new Vector3(0f, 0.2f, -1f);
        Vector2 gaze;
        float squash, fear, blink = 2f, turn;
        bool fresh = true;
        public Vector3 At => at;

        public GiantsBall(Transform parent)
        {
            stretch = new GameObject("Ball").transform; stretch.SetParent(parent, false);
            ball = new Prop(stretch, "Ball");
            face = new GameObject("Face").transform; face.SetParent(parent, false);
            for (int i = 0; i < 2; i++) { eyes[i] = new Prop(face, "Eye"); pupils[i] = new Prop(face, "Pupil", false); brows[i] = new Prop(face, "Brow", false); }
            mouth = new Prop(face, "Mouth", false);
        }

        public void Jump() => fresh = true;
        public void Squash(float much) => squash = much;

        /// <summary>want: which way they push. threat: where the nearest man is who swings at it, seen from the ball, or nothing.</summary>
        public void Draw(Vector3 where, Vector2 speed, Vector2 want, Vector3 threat, bool dashes, bool kicked, bool shown, Color hue, float dirt, float dt)
        {
            if (fresh) { at = where; fresh = false; }
            var by = where - at; at = where; by.y = 0f;
            if (by.magnitude < 6f) roll = Quaternion.AngleAxis(by.magnitude / R * Mathf.Rad2Deg, Vector3.Cross(Vector3.up, by)) * roll;
            roll = roll.normalized;
            squash = Mathf.MoveTowards(squash, 0f, dt * 3.2f);
            // Longer the way it goes, flat where it was hit
            float fast = speed.magnitude, longer = 1f + (dashes ? 0.24f : Mathf.Clamp01(fast / 60f) * 0.16f) - 0.34f * squash * Mathf.Cos(squash * 9f);
            var along = fast > 0.5f ? Quaternion.LookRotation(new Vector3(speed.x, 0f, speed.y)) : stretch.localRotation;
            float other = 1f / Mathf.Sqrt(Mathf.Max(0.3f, longer));
            stretch.localPosition = at; stretch.localRotation = along; stretch.localScale = new Vector3(other, other, longer) * R;
            ball.At.localRotation = Quaternion.Inverse(along) * roll;
            ball.Own(hue, dirt);

            // The face: towards us, so that it can be read, but turned to where it goes
            float k = 1f - Mathf.Exp(-9f * dt);
            turn = Mathf.Lerp(turn, want.x, k);
            var to = new Vector3(turn * 0.45f, 0.34f + 0.10f * want.y, -1f).normalized;
            look = Vector3.Slerp(look, to, k);
            face.localPosition = at; face.localRotation = Quaternion.LookRotation(look, Vector3.up); face.localScale = Vector3.one * R;
            bool scared = threat != Vector3.zero;
            fear = Mathf.Lerp(fear, scared || kicked ? 1f : 0f, 1f - Mathf.Exp(-14f * dt));
            var seen = Quaternion.Inverse(face.localRotation) * (scared ? threat.normalized : new Vector3(want.x, 0.2f, want.y));
            gaze = Vector2.Lerp(gaze, Vector2.ClampMagnitude(new Vector2(seen.x, seen.y), 1f), 1f - Mathf.Exp(-16f * dt));
            blink -= dt; if (blink < -0.13f) blink = Random.Range(1.4f, 3.8f);
            float shut = kicked ? 0.16f : blink < 0f && !scared ? 0.12f : 1f, big = 0.33f + 0.055f * fear;
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                var spot = new Vector3(s * 0.335f, 0.22f, 0.86f);
                eyes[i].Put(spot, Quaternion.identity, new Vector3(big * 0.92f, big * 1.12f * shut, big * 0.62f));
                float small = Mathf.Lerp(0.165f, 0.115f, fear);
float gx = gaze.x * 0.58f, gy = gaze.y * 0.58f * shut; // on the eye, not in it
                pupils[i].Put(spot + new Vector3(gx * big * 0.92f, gy * big * 1.12f, big * 0.62f * Mathf.Sqrt(Mathf.Max(0.2f, 1f - gx * gx - gy * gy)) - 0.005f), Quaternion.Euler(-gy * 40f, gx * 40f, 0f), new Vector3(small, small * Mathf.Max(0.3f, shut), 0.05f));
                brows[i].Put(spot + new Vector3(-s * 0.01f, big * 1.12f + 0.08f + 0.06f * fear, -0.09f), Quaternion.Euler(0f, 0f, s * Mathf.Lerp(-12f, 20f, fear)), new Vector3(0.25f, 0.105f, 0.10f));
                eyes[i].Shown = pupils[i].Shown = brows[i].Shown = shown;
            }
            float open = Mathf.Lerp(0.05f, 0.17f, fear) * (kicked ? 1.5f : 1f);
            mouth.Put(new Vector3(0.03f * gaze.x, -0.33f, 0.925f), Quaternion.identity, new Vector3(Mathf.Lerp(0.17f, 0.13f, fear) * (kicked ? 1.35f : 1f), open, 0.05f));
            mouth.Shown = ball.Shown = shown;
        }
    }
}
