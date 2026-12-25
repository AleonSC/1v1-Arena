using Masked.Sim;
using UnityEngine;

namespace Masked
{
    /// <summary>
    /// Somebody at the ball. Which of the five costumes they wear and how they move depends on nothing but their number and what
    /// the BallState says, so the picture can never give a player away.
    /// </summary>
    public sealed class BallGuest
    {
        /// <summary>Six guests in each. None of them is anywhere near red or blue. The models are in Art/Masquerade/guests.py.</summary>
        public static readonly string[] Looks = { "Bauta", "Medico", "Colombina", "Arlecchino", "Cigna" };

        // Where the parts turn: JOINTS in guests.py, in Unity's axes. Change both.
        static readonly Vector3 Waist = new Vector3(0f, 0.94f, 0f), Neck = new Vector3(0f, 1.36f, 0f), Collar = new Vector3(0f, 1.33f, -0.07f),
            Shoulder = new Vector3(0.19f, 1.27f, 0f), Hip = new Vector3(0.09f, 0.9f, 0f);

        readonly Transform root, skirt, upper, head, cape, armL, armR, aim, legL, legR;
        readonly int number;
        float stride, fall, pace, trail, swing, swingSpeed;

        /// <summary>As drawn: a little behind the game, but smooth.</summary>
        public Vector2 At;
        public float Yaw;
        public bool Shown { get; private set; } = true;
        public float Fallen => fall;

        public BallGuest(Transform parent, int i)
        {
            number = i;
            root = Joint("Guest", parent, Vector3.zero, Vector3.zero);
            upper = Joint("Upper", root, Waist, Vector3.zero);
            skirt = Joint("Skirt", root, Waist, Vector3.zero);
            legL = Joint("LegL", root, Mirrored(Hip), Vector3.zero); legR = Joint("LegR", root, Hip, Vector3.zero);
            head = Joint("Head", upper, Neck, Waist); cape = Joint("Cape", upper, Collar, Waist);
            armL = Joint("ArmL", upper, Mirrored(Shoulder), Waist); armR = Joint("ArmR", upper, Shoulder, Waist); aim = Joint("Aim", upper, Shoulder, Waist);
            Transform holder = null;
            holder = BallLook.Put(Looks[i % Looks.Length], root);
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true))
            {
                var joint = Of(r.name.Substring(0, r.name.LastIndexOf('_')));
                // The joints hang on each other but none of them has turned yet: only where each one is matters.
                BallLook.Hang(r, holder, joint);
                r.transform.localPosition -= root.InverseTransformPoint(joint.position);
            }
            Object.Destroy(holder.gameObject);
            aim.gameObject.SetActive(false);
        }

        static Vector3 Mirrored(Vector3 v) => new Vector3(-v.x, v.y, v.z);

        static Transform Joint(string name, Transform on, Vector3 at, Vector3 from)
        {
            var t = new GameObject(name).transform;
            t.SetParent(on, false);
            t.localPosition = at - from;
            return t;
        }

        Transform Of(string part)
        {
            switch (part)
            {
                case "Skirt": return skirt;
                case "LegL": return legL;
                case "LegR": return legR;
                case "Head": return head;
                case "Cape": return cape;
                case "ArmL": return armL;
                case "ArmR": return armR;
                case "Aim": return aim;
                default: return upper;
            }
        }

        static float Noise(float t) => Mathf.Sin(t) * 0.6f + Mathf.Sin(t * 2.17f + 1.3f) * 0.4f;

        public void Pose(BallState.Figure g, float dt, bool jump, float time)
        {
            if (Shown == g.Gone) { Shown = !g.Gone; root.gameObject.SetActive(Shown); }
            if (g.Gone) return;
            // Glide: the game moves in steps, and for the joiner in thirty updates a second.
            float k = jump ? 1f : 1f - Mathf.Exp(-28f * dt);
            var before = At;
            float faced = Yaw;
            At = Vector2.Lerp(At, g.At, k);
            Yaw = Mathf.LerpAngle(Yaw, g.Yaw, k);
            float moved = jump ? 0f : (At - before).magnitude, speed = dt > 0f ? moved / dt / Rules.Walk : 0f;
            stride += moved * 5.2f;
            pace = jump ? 0f : Mathf.Lerp(pace, Mathf.Min(speed, 1.7f), 1f - Mathf.Exp(-14f * dt));
            fall = jump ? 0f : Mathf.MoveTowards(fall, g.Down ? 1f : 0f, dt * 2.6f);
            float walk = Mathf.Min(1f, pace), run = Mathf.Clamp01((pace - 1f) / 0.7f), down = fall * fall;
            float step = Mathf.Sin(stride), own = number * 7.3f;
            float bow = g.Act > 0f ? Mathf.Sin(Mathf.PI * g.Act / Rules.ActTime) : 0f;

            // Cloth follows a moment later, and swings past.
            trail = jump ? 0f : Mathf.Lerp(trail, pace * 15f, 1f - Mathf.Exp(-5f * dt));
            float turned = jump || dt <= 0f ? 0f : Mathf.Clamp(Mathf.DeltaAngle(faced, Yaw) / dt, -500f, 500f);
            float left = Mathf.Min(dt, 0.1f);
            if (jump) swing = swingSpeed = 0f;
            for (; left > 0f; left -= 0.02f) // a spring: in small steps, or it bursts when the game stutters
            {
                float h = Mathf.Min(left, 0.02f);
                swingSpeed += (-turned * 0.045f - swing) * 90f * h - swingSpeed * 9f * h;
                swing += swingSpeed * h;
            }

            root.localPosition = new Vector3(At.x, (Mathf.Abs(step) * 0.05f * walk - 0.05f * bow) * (1f - down) + 0.2f * down, At.y);
            root.localRotation = Quaternion.Euler(0f, Yaw, 0f) * Quaternion.Euler(-86f * down, 0f, 0f);

            float breath = Mathf.Sin(time * 1.7f + own) * 0.8f;
            upper.localRotation = Quaternion.Euler(46f * bow + 3f * walk + 7f * run + breath * (1f - walk), step * 5f * walk, Mathf.Cos(stride) * 2.5f * walk);
            head.localRotation = Quaternion.Euler(8f * bow - 5f * run + 3f * Noise(time * 0.5f + own), 20f * Noise(time * 0.4f + own * 1.7f) * (1f - walk) * (1f - bow) * (g.Gun > 0f ? 0f : 1f), 0f);
            skirt.localRotation = Quaternion.Euler(trail * 0.35f + 4f * bow, swing * 0.5f, step * 3.2f * walk + swing * 0.12f);
            cape.localRotation = Quaternion.Euler(trail * (1f + 0.15f * Mathf.Sin(stride * 2f)) - 14f * bow, 0f, swing * 0.5f + step * 2f * walk);

            float reach = (25f + 11f * run) * walk;
            legL.localRotation = Quaternion.Euler(-step * reach + 14f * bow, 0f, 0f);
            legR.localRotation = Quaternion.Euler(step * reach - 6f * bow, 0f, 0f);
            float arms = (20f + 16f * run) * walk;
            armL.localRotation = Quaternion.Euler(step * arms + 48f * bow, 0f, -20f * bow - 62f * down);
            armR.localRotation = Quaternion.Euler(-step * arms - 62f * bow, -46f * bow, 58f * down);

            bool armed = g.Gun > 0f;
            if (aim.gameObject.activeSelf != armed) { aim.gameObject.SetActive(armed); armR.gameObject.SetActive(!armed); }
            if (armed) aim.localRotation = Quaternion.Euler(Mathf.Lerp(82f, 0f, Mathf.SmoothStep(0f, 1f, g.Gun / Rules.DrawTime)) - 3f * walk, 0f, 0f);
        }
    }
}
