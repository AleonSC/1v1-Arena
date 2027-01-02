using System.Collections.Generic;
using Rainbow.Sim;
using UnityEngine;

namespace Rainbow
{
    /// <summary>
    /// Somebody carrying a sack: moves the parts of Carrier.fbx (Art/RainbowsEnd/folk.py has the same joints) so that hands stay
    /// on the sack wherever it swings, and feet do what the rules say they do. Everything is in the course's own space.
    /// </summary>
    public sealed class RainWalker
    {
        const float Hips = 0.46f, Knee = 0.20f, Ankle = 0.19f, Elbow = 0.30f, Wrist = 0.27f, Sole = 0.075f;
        static readonly Vector3 Hip = new Vector3(0.12f, -0.02f, 0f), Neck = new Vector3(0f, 0.50f, 0.01f), Shoulder = new Vector3(0.235f, 0.41f, 0f);

        readonly Transform root, pelvis, spine, neck;
        readonly Transform[] shoulder = new Transform[2], elbow = new Transform[2], wrist = new Transform[2], hip = new Transform[2], knee = new Transform[2], ankle = new Transform[2];
        readonly Transform[] cords = new Transform[2];

        float lean, tilt, low, slide, fly, pump, look, nod, lunging, stagger;
        Vector3 pace;
        bool started;

        /// <summary>Carried on by a fall, below where the rules left them: the sack goes along.</summary>
        public Vector3 Drop { get; private set; }
        public Vector3 HeadAt => neck.position;

        public RainWalker(Transform parent, int player)
        {
            root = Joint("Carrier", parent, Vector3.zero);
            pelvis = Joint("Pelvis", root, Vector3.up * Hips);
            spine = Joint("Spine", pelvis, Vector3.zero);
            neck = Joint("Neck", spine, Neck);
            var parts = new Dictionary<string, Transform> { ["Trunk"] = spine, ["Head"] = neck };
            for (int i = 0; i < 2; i++)
            {
                string side = i == 0 ? "L" : "R";
                float x = i == 0 ? -1f : 1f;
                parts["Arm" + side] = shoulder[i] = Joint("Shoulder" + side, spine, new Vector3(Shoulder.x * x, Shoulder.y, Shoulder.z));
                parts["Fore" + side] = elbow[i] = Joint("Elbow" + side, shoulder[i], Vector3.down * Elbow);
                parts["Hand" + side] = wrist[i] = Joint("Wrist" + side, elbow[i], Vector3.down * Wrist);
                parts["Thigh" + side] = hip[i] = Joint("Hip" + side, pelvis, new Vector3(Hip.x * x, Hip.y, Hip.z));
                parts["Shin" + side] = knee[i] = Joint("Knee" + side, hip[i], Vector3.down * Knee);
                parts["Foot" + side] = ankle[i] = Joint("Ankle" + side, knee[i], Vector3.down * Ankle);
                cords[i] = RainLook.Put("Cord", parent);
            }
            string own = " carrier" + player;
            var model = RainLook.Put("Carrier", parent, own);
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
                if (parts.TryGetValue(r.name.Substring(0, r.name.LastIndexOf('_')), out var joint)) RainLook.Hang(r, model, joint);
            Object.Destroy(model.gameObject);
            var color = Make.PlayerColors[player];
            var coat = RainLook.Get("Coat", own);
            coat.SetColor("_Tint", color);
            coat.SetColor("_Glow", UI.Alpha(color, 0.16f)); // easier to pick out from far away
        }

        static Transform Joint(string name, Transform parent, Vector3 at)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            return t;
        }

        /// <summary>Turns a limb that hangs straight down so that it goes along `way`, with its front to `front`.</summary>
        static Quaternion Along(Vector3 way, Vector3 front)
        {
            Vector3 up = -way.normalized;
            front -= up * Vector3.Dot(front, up);
            return front.sqrMagnitude < 1e-6f ? Quaternion.FromToRotation(Vector3.up, up) : Quaternion.LookRotation(front, up);
        }

        /// <summary>Bends an arm or a leg so that it ends at `to`, or as near as it reaches. pole: where the joint in the middle goes.</summary>
        static void Reach(Transform upper, Transform lower, Transform end, Vector3 to, Vector3 pole, float a, float b, bool arm)
        {
            Vector3 from = upper.position, d = to - from;
            float far = d.magnitude, stretch = Mathf.Clamp(far / (a + b - 0.004f), 1f, 1.16f);
            Vector3 way = far > 1e-4f ? d / far : Vector3.down;
            a *= stretch; b *= stretch;
            far = Mathf.Clamp(far, Mathf.Abs(a - b) + 0.02f, a + b - 0.002f);
            Vector3 side = pole - way * Vector3.Dot(pole, way);
            side = side.sqrMagnitude > 1e-6f ? side.normalized : Vector3.Cross(way, Vector3.right).normalized;
            float cos = Mathf.Clamp((a * a + far * far - b * b) / (2f * a * far), -1f, 1f), sin = Mathf.Sqrt(1f - cos * cos);
            Vector3 mid = way * (a * cos) + side * (a * sin), front = arm ? -side : side;
            upper.rotation = Along(mid, front);
            lower.localPosition = Vector3.down * a;
            lower.rotation = Along(way * far - mid, front);
            end.localPosition = Vector3.down * b;
        }

        static float Ease(float now, float to, float speed, float dt) => Mathf.Lerp(now, to, 1f - Mathf.Exp(-speed * dt));

        /// <summary>lane: where this course is. rival: where the other one is, seen from here.</summary>
        public void Update(Carrier c, float time, Vector3 lane, Vector3 rival, float dt)
        {
            if (!started) { dt = 10f; started = true; }
            var turn = Quaternion.Euler(0f, c.Face, 0f);
            Vector3 ahead = turn * Vector3.forward, right = turn * Vector3.right, flat = new Vector3(c.Vel.x, 0f, c.Vel.z);
            float speed = c.Doing == Doing.Ground && !c.Sliding ? flat.magnitude : 0f;
            bool air = c.Doing == Doing.Air, climb = c.Doing == Doing.Climb, lost = c.Doing == Doing.Lost, pour = c.Doing == Doing.Pour;

            Drop = lost ? Vector3.down * (15f * c.DoingFor + 4f * c.DoingFor * c.DoingFor) : Vector3.zero;
            root.localPosition = c.At + Drop;
            root.localRotation = turn;

            // ---- how the body stands
            Vector3 push = dt > 0f && dt < 1f ? (flat - pace) / dt : Vector3.zero;
            pace = flat;
            float along = Vector3.Dot(flat, ahead);
            slide = Ease(slide, c.Sliding && c.Doing == Doing.Ground ? 1f : 0f, 9f, dt);
            fly = Ease(fly, air ? 1f : 0f, 12f, dt);
            pump = Ease(pump, Mathf.Clamp01(speed / Rules.Run), 12f, dt);
            lunging = Ease(lunging, climb && c.Vel.y > 3f ? 1f : 0f, 16f, dt);
            stagger = Ease(stagger, c.Stunned > 0f ? 1f : 0f, 10f, dt);
            float to = 3f * pump * Mathf.Sign(along) + 6f * pump * (1f - c.Hug) + Mathf.Clamp(Vector3.Dot(push, ahead) * 0.7f, -14f, 12f) * (1f - fly);
            to = Mathf.Lerp(to, c.Braking ? -24f : -13f, slide);
            to = Mathf.Lerp(to, 6f + c.Vel.y * 0.8f, fly);
            if (pour) to = 24f * Mathf.SmoothStep(0f, 1f, c.Pouring * 2f);
            if (climb) to = 4f;
            if (c.Doing == Doing.Mantle) to = 34f * Mathf.Sin(Mathf.Clamp01(c.DoingFor / 0.5f) * Mathf.PI);
            lean = Ease(lean, to, 10f, dt);
            tilt = Ease(tilt, Mathf.Clamp(-Vector3.Dot(push, right) * 0.7f, -12f, 12f) - 5f * slide * Mathf.Clamp(c.Vel.x, -3f, 3f) * 0.6f, 8f, dt);
            low = Ease(low, 0.05f * c.Hug + 0.13f * slide + (c.Braking ? 0.05f * slide : 0f), 12f, dt);

            float step = c.Stride * Mathf.PI * 2f, shake = stagger * Mathf.Sin(time * 34f);
            float bob = pump * (0.028f * Mathf.Cos(step * 2f) - 0.02f) + (pour ? 0.05f : 0f);
            float breath = Mathf.Sin(time * 2.2f) * 0.006f * (1f - pump);
            pelvis.localPosition = new Vector3(shake * 0.03f, Hips - low + bob + breath, -0.06f * slide);
            pelvis.localRotation = lost ? Quaternion.Euler(-c.DoingFor * 160f, 0f, 20f * Mathf.Sin(time * 9f)) : Quaternion.Euler(lean * 0.25f, 5f * pump * Mathf.Sin(step), 2.5f * pump * Mathf.Cos(step));
            spine.localRotation = Quaternion.Euler(lean * 0.75f, -9f * pump * Mathf.Sin(step), tilt + shake * 7f - 2.5f * pump * Mathf.Cos(step));

            // ---- where they look
            float to_ = Mathf.DeltaAngle(c.Face, c.Glance ? Mathf.Atan2(rival.x, rival.z) * Mathf.Rad2Deg : c.Yaw);
            look = Ease(look, climb || pour ? to_ * 0.3f : Mathf.Clamp(to_, -72f, 72f), 9f, dt);
            nod = Ease(nod, climb ? -22f : pour ? 26f : c.Sliding ? 6f : c.Pitch * 0.4f, 8f, dt);
            neck.localRotation = Quaternion.Euler(nod - lean * 0.75f, look + shake * 14f, -tilt * 0.7f);

            // ---- hands: under the sack, on its string, on the wall
            Vector3 bag = c.SackAt + Drop + lane, up = c.SackUp, level = c.At + Drop + lane;
            Vector3 out_ = right - up * Vector3.Dot(right, up);
            out_ = out_.sqrMagnitude > 1e-4f ? out_.normalized : right;
            float wall = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(c.Climbing * 1.5f)) * (climb || c.Doing == Doing.Mantle ? 1f : c.Climbing);
            float hold = Mathf.SmoothStep(0f, 1f, c.Hug);
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -1f : 1f;
                Vector3 side = out_ * x;
                Vector3 at = bag + side * Mathf.Lerp(0.225f, 0.29f, hold) - up * Mathf.Lerp(0.05f, 0.10f, hold);
                Vector3 fingers = Vector3.Lerp(up * 0.85f + side * 0.45f, up * 0.3f - side, hold), palm = -side + up * 0.4f, pole = right * x + ahead * 0.25f - Vector3.up * 0.2f;
                if (wall > 0f)
                {
                    float hand = Mathf.Sin(step + (i == 0 ? 0f : Mathf.PI));
                    Vector3 grip = level + right * (x * 0.24f) + Vector3.up * Mathf.Lerp(1.02f + 0.21f * hand, 1.36f, lunging) + ahead * (0.31f - 0.05f * Mathf.Max(0f, Mathf.Cos(step + (i == 0 ? 0f : Mathf.PI))));
                    if (c.Doing == Doing.Mantle) grip = level + right * (x * 0.27f) + Vector3.up * Mathf.Lerp(0.95f, 0.18f, c.DoingFor / 0.5f) + ahead * 0.34f;
                    at = Vector3.Lerp(at, grip, wall);
                    fingers = Vector3.Lerp(fingers, Vector3.up + ahead * 0.3f, wall);
                    palm = Vector3.Lerp(palm, ahead, wall);
                    pole = Vector3.Lerp(pole, right * (x * 0.9f) - Vector3.up * 0.7f - ahead * 0.3f, wall);
                }
                if (lost) { float a = time * 13f + i * 2f; at = shoulder[i].position + (right * x + Vector3.up * (0.9f + 0.5f * Mathf.Sin(a)) + ahead * 0.5f * Mathf.Cos(a)) * 0.42f; }
                Reach(shoulder[i], elbow[i], wrist[i], at, pole, Elbow, Wrist, true);
                wrist[i].rotation = Along(fingers, palm);

                // The string: round the neck of the sack and down to the fists, or over the shoulders while climbing.
                float tight = Mathf.Max(hold, wall);
                bool shown = tight > 0.03f && !pour && !lost;
                if (cords[i].gameObject.activeSelf != shown) cords[i].gameObject.SetActive(shown);
                if (!shown) continue;
                Vector3 top = bag + up * (0.452f * c.Tall) + side * Mathf.Lerp(0.262f, 0.135f, 1f - c.Open);
                Vector3 bottom = Vector3.Lerp(wrist[i].position + wrist[i].rotation * new Vector3(0f, -0.06f, 0.02f), shoulder[i].position + ahead * 0.07f + right * (-x * 0.08f) + Vector3.up * 0.055f, wall);
                Vector3 line = top - bottom;
                cords[i].position = bottom;
                cords[i].rotation = Quaternion.FromToRotation(Vector3.up, line.normalized);
                cords[i].localScale = new Vector3(1f, line.magnitude, 1f);
            }

            // ---- feet
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -1f : 1f, a = step + (i == 0 ? 0f : Mathf.PI);
                // Running: the foot goes back on the ground and forward through the air.
                float reach = Mathf.Lerp(0.0f, 0.30f, pump), fore = Mathf.Cos(a) * reach, lift = Mathf.Max(0f, -Mathf.Sin(a)) * 0.19f * pump, toes = Mathf.Max(0f, -Mathf.Sin(a + 0.9f)) * 46f * pump - 14f * pump * Mathf.Max(0f, Mathf.Cos(a));
                var foot = new Vector3(x * Mathf.Lerp(0.125f, 0.095f, pump), Sole + lift, fore);
                Vector3 pole = Vector3.forward + Vector3.right * (x * 0.18f);
                foot = Vector3.Lerp(foot, new Vector3(x * 0.15f, Sole, (i == 0 ? 0.30f : 0.05f) + (c.Braking ? 0.06f : 0f)), slide);
                // In the air: one knee up, then both reaching for the ground.
                float rise = Mathf.Clamp01(c.Vel.y / 5f + 0.35f);
                var hang = i == 0 ? new Vector3(-0.12f, Mathf.Lerp(0.10f, 0.27f, rise), Mathf.Lerp(0.15f, 0.21f, rise)) : new Vector3(0.12f, Mathf.Lerp(0.05f, 0.12f, rise), Mathf.Lerp(-0.02f, -0.24f, rise));
                foot = Vector3.Lerp(foot, hang, fly);
                toes = Mathf.Lerp(toes, i == 0 ? 12f : 48f * rise + 10f, fly);
                if (slide > 0f) toes = Mathf.Lerp(toes, -12f, slide);
                if (climb || c.Doing == Doing.Mantle)
                {
                    float up_ = Mathf.Sin(a + Mathf.PI) * 0.12f;
                    foot = new Vector3(x * 0.15f, Mathf.Lerp(0.17f + up_, 0.02f, lunging), 0.15f);
                    if (c.Doing == Doing.Mantle) foot = new Vector3(x * 0.14f, i == 0 ? 0.24f : 0.1f, i == 0 ? 0.2f : -0.12f);
                    toes = 6f;
                    pole = Vector3.forward * 0.6f + Vector3.right * (x * 0.9f);
                }
                if (pour) toes = 24f; // on tiptoe
                Vector3 to3 = root.TransformPoint(foot);
                if (lost) to3 = hip[i].position + pelvis.rotation * new Vector3(x * 0.1f, -0.3f, 0.12f * Mathf.Sin(time * 15f + i * 3f));
                Reach(hip[i], knee[i], ankle[i], to3, turn * pole, Knee, Ankle, false);
                ankle[i].rotation = (lost ? knee[i].rotation : turn) * Quaternion.Euler(toes, x * 7f, 0f);
            }
        }
    }
}
