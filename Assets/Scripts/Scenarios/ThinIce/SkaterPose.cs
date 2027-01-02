using Skate.Sim;
using UnityEngine;

namespace Skate
{
    /// <summary>
    /// How a skater holds themselves, worked out anew for every picture from where they are in their stride: one leg pushes out to the
    /// side while the other glides under the body, then it comes round behind and is set down for its own turn. All in the skater's
    /// own directions: +z the way they go, +x to their right, the ice at 0.
    /// </summary>
    public sealed class SkaterPose
    {
        /// <summary>The numbers a pose is made of. Two of them can be mixed.</summary>
        struct Stance
        {
            public Vector3 Hip, Pelvis, Chest, Head;       // where the hips are; and leaning forward, turning right, tipping left, in degrees
            public Vector3 FootL, FootR, SoleL, SoleR;     // the middle of each blade; and toes down, toes right, tipping left
            public Vector3 ArmL, ArmR;                     // forward, out to the side, and how far the elbow bends

            public static Stance Mix(in Stance a, in Stance b, float t) => new Stance
            {
                Hip = Vector3.Lerp(a.Hip, b.Hip, t), Pelvis = Vector3.Lerp(a.Pelvis, b.Pelvis, t), Chest = Vector3.Lerp(a.Chest, b.Chest, t), Head = Vector3.Lerp(a.Head, b.Head, t),
                FootL = Vector3.Lerp(a.FootL, b.FootL, t), FootR = Vector3.Lerp(a.FootR, b.FootR, t), SoleL = Vector3.Lerp(a.SoleL, b.SoleL, t), SoleR = Vector3.Lerp(a.SoleR, b.SoleR, t),
                ArmL = Vector3.Lerp(a.ArmL, b.ArmL, t), ArmR = Vector3.Lerp(a.ArmR, b.ArmR, t),
            };
        }

        /// <summary>Where every bone begins, and how far it has turned from how the model was made.</summary>
        public readonly Vector3[] At = new Vector3[SkaterModel.Bones];
        public readonly Quaternion[] Turn = new Quaternion[SkaterModel.Bones];
        /// <summary>Left and right: where the blade is, which way it points (on the ice), and whether it cuts.</summary>
        public readonly Vector3[] Blade = new Vector3[2];
        public readonly Vector3[] Way = new Vector3[2];
        public readonly bool[] Down = new bool[2];
        /// <summary>How far to the side the body has swung.</summary>
        public float Sway => now.Hip.x;

        readonly Vector3[] from;
        Stance now, was;
        float mix = 1f, mixOver = 0.12f, time, stride, wobbled, lean, low, cheer;
        int pushes = -1, foot = 1, wobbles;
        bool wobbling;

        public SkaterPose(Vector3[] from) { this.from = from; }

        // ---------------------------------------------------------------- the stride

        /// <summary>A path through some points in space, each with its time: smooth, without overshooting much.</summary>
        static Vector3 Path((float t, Vector3 p)[] keys, float t)
        {
            if (t <= keys[0].t) return keys[0].p;
            for (int i = 1; i < keys.Length; i++)
            {
                if (t > keys[i].t) continue;
                float span = keys[i].t - keys[i - 1].t, k = (t - keys[i - 1].t) / span;
                Vector3 a = keys[i - 1].p, b = keys[i].p;
                Vector3 inA = i > 1 ? (b - keys[i - 2].p) / (keys[i].t - keys[i - 2].t) * span : b - a;
                Vector3 inB = i + 1 < keys.Length ? (keys[i + 1].p - a) / (keys[i + 1].t - keys[i - 1].t) * span : Vector3.zero;
                float k2 = k * k, k3 = k2 * k;
                return a * (2f * k3 - 3f * k2 + 1f) + inA * (k3 - 2f * k2 + k) + b * (3f * k2 - 2f * k3) + inB * (k3 - k2);
            }
            return keys[keys.Length - 1].p;
        }

        // The foot that pushes, from under the body out to the side, round behind, and back. x is outwards.
        static readonly (float, Vector3)[] push =
        {
            (0f, new Vector3(0.13f, 0f, 0.02f)), (0.16f, new Vector3(0.36f, 0f, -0.05f)), (0.34f, new Vector3(0.66f, 0f, -0.24f)), (0.50f, new Vector3(0.60f, 0.13f, -0.52f)),
            (0.68f, new Vector3(0.30f, 0.20f, -0.60f)), (0.86f, new Vector3(0.13f, 0.12f, -0.30f)), (1f, new Vector3(0.11f, 0.02f, 0.02f)),
        };
        // The same: toes down, toes out, and tipping in.
        static readonly (float, Vector3)[] pushSole =
        {
            (0f, new Vector3(0f, 6f, 0f)), (0.16f, new Vector3(0f, 24f, 14f)), (0.34f, new Vector3(4f, 34f, 34f)), (0.50f, new Vector3(34f, 26f, 26f)),
            (0.68f, new Vector3(48f, 8f, 8f)), (0.86f, new Vector3(18f, 0f, 0f)), (1f, new Vector3(-4f, 0f, 0f)),
        };

        static Vector3 Side(Vector3 v, float side) => new Vector3(v.x * side, v.y, v.z);
        static Vector3 Sole(Vector3 v, float side) => new Vector3(v.x, v.y * side, v.z * side);

        /// <summary>The stride. g: how far through the glide, 0 when the foot pushed and 1 when the other is due.</summary>
        Stance Stride(float g, int pushed, float low, float bend, float speed)
        {
            float out_ = pushed == 0 ? -1f : 1f; // the side of the foot that pushed
            float t = Mathf.Min(g, 1f), rest = Mathf.SmoothStep(0f, 1f, (g - 1.15f) / 1.0f); // nobody pushes: they come up and just glide
            var p = Path(push, t); var q = Path(pushSole, t);
            // Standing nearly still the steps are short.
            float big = Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(speed / 6f)), swing = 0.17f * big;
            float over = -Mathf.Cos(Mathf.PI * Mathf.SmoothStep(0f, 1f, t)); // -1 over the foot that pushed, 1 over the other
            var s = new Stance();
            s.Hip = new Vector3(-out_ * over * swing, Mathf.Lerp(0.90f, 0.70f, low) + 0.035f * Mathf.Sin(Mathf.PI * t) - 0.02f, Mathf.Lerp(-0.02f, -0.13f, low));

            // The foot that glides: under the body, drifting out a little under its own weight.
            var glide = new Vector3(-out_ * (swing * Mathf.Lerp(-0.25f, 1.05f, Mathf.SmoothStep(0f, 1f, t)) + 0.05f), 0f, Mathf.Lerp(0.10f, 0.03f, t));
            var glideSole = new Vector3(0f, -out_ * Mathf.Lerp(-2f, 7f, t), out_ * Mathf.Lerp(5f, -7f, t));
            // In a bend feet cross over: the outer one comes down in front of the other, the inner one pushes away beneath the body.
            float inner = bend * out_ > 0f ? Mathf.Abs(bend) : 0f, outer = bend * out_ < 0f ? Mathf.Abs(bend) : 0f;
            var step = new Vector3(p.x * big, p.y, p.z);
            step.x = Mathf.Lerp(step.x, -step.x * 0.75f + 0.12f * (1f - t), inner);
            step.z = Mathf.Lerp(step.z, step.z * 0.9f - 0.12f * Mathf.Sin(Mathf.PI * t), inner);
            step.x += outer * -0.30f * Mathf.SmoothStep(0f, 1f, (t - 0.55f) / 0.45f);
            step.z += outer * 0.14f * Mathf.SmoothStep(0f, 1f, (t - 0.6f) / 0.4f);
            step.y += outer * 0.05f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((t - 0.5f) / 0.5f));
            q.z = Mathf.Lerp(q.z, -q.z * 0.7f, inner); q.y = Mathf.Lerp(q.y, q.y * 0.3f, inner);
            var stepAt = Side(step, out_) + new Vector3(s.Hip.x * 0.55f, 0f, 0f);
            var stepSole = Sole(q, out_);

            // Leaning right forward at speed, the shoulders turning against the hips.
            float fore = Mathf.Lerp(16f, 46f, low), arm = Mathf.Sin(Mathf.PI * (t + 0.15f));
            s.Pelvis = new Vector3(fore * 0.62f, out_ * -4f * over, out_ * (3f + 7f * Mathf.Sin(Mathf.PI * t)) * big);
            s.Chest = new Vector3(fore * 0.44f, out_ * 11f * arm * big, out_ * -5f * Mathf.Sin(Mathf.PI * t));
            s.Head = new Vector3(-fore * 0.86f, -s.Chest.y * 0.8f - s.Pelvis.y, 0f);
            // The arm on the side of the pushing leg comes forward and across, the other one goes back and up.
            float reach = Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(speed / 9f));
            Vector3 Arm(float f) => new Vector3(Mathf.Lerp(-62f, 42f, f * 0.5f + 0.5f) * reach + fore * 0.35f, Mathf.Lerp(26f, 4f, f * 0.5f + 0.5f), Mathf.Lerp(16f, 70f, f * 0.5f + 0.5f));
            var near = Arm(arm); var far = Arm(-arm);
            if (pushed == 0) { s.FootL = stepAt; s.SoleL = stepSole; s.FootR = glide; s.SoleR = glideSole; s.ArmL = near; s.ArmR = far; }
            else { s.FootR = stepAt; s.SoleR = stepSole; s.FootL = glide; s.SoleL = glideSole; s.ArmR = near; s.ArmL = far; }
            return rest > 0f ? Stance.Mix(s, Gliding(low * 0.5f), rest) : s;
        }

        /// <summary>On both feet, going along.</summary>
        Stance Gliding(float low)
        {
            float sway = Mathf.Sin(time * 1.3f), breath = Mathf.Sin(time * 2.4f);
            return new Stance
            {
                Hip = new Vector3(0.015f * sway, Mathf.Lerp(0.96f, 0.80f, low) + 0.004f * breath, Mathf.Lerp(0f, -0.06f, low)), Pelvis = new Vector3(Mathf.Lerp(6f, 20f, low), 0f, 0f),
                Chest = new Vector3(Mathf.Lerp(5f, 14f, low) + breath, 0f, 0f), Head = new Vector3(Mathf.Lerp(-8f, -28f, low), 5f * Mathf.Sin(time * 0.5f), 0f),
                FootL = new Vector3(-0.13f, 0f, 0.07f), FootR = new Vector3(0.13f, 0f, -0.05f), SoleL = new Vector3(0f, -4f, 0f), SoleR = new Vector3(0f, 5f, 0f),
                ArmL = new Vector3(14f + 3f * sway, 17f, 34f), ArmR = new Vector3(10f - 3f * sway, 17f, 36f),
            };
        }

        /// <summary>At the start: one foot across behind, ready to go.</summary>
        Stance Ready(float set)
        {
            float breath = Mathf.Sin(time * 2.6f);
            return new Stance
            {
                Hip = new Vector3(0.02f, Mathf.Lerp(0.95f, 0.80f, set) + 0.005f * breath, Mathf.Lerp(0f, 0.02f, set)), Pelvis = new Vector3(Mathf.Lerp(5f, 30f, set), 6f, 0f),
                Chest = new Vector3(Mathf.Lerp(4f, 16f, set) + breath, -8f, 0f), Head = new Vector3(Mathf.Lerp(-6f, -36f, set), 0f, 0f),
                FootL = new Vector3(-0.13f, 0f, 0.24f), FootR = new Vector3(0.17f, 0f, -0.24f), SoleL = new Vector3(0f, -6f, 0f), SoleR = new Vector3(0f, 52f, -4f),
                ArmL = new Vector3(Mathf.Lerp(8f, -34f, set), 18f, Mathf.Lerp(26f, 40f, set)), ArmR = new Vector3(Mathf.Lerp(8f, 48f, set), 14f, Mathf.Lerp(26f, 72f, set)),
            };
        }

        /// <summary>All arms: the wrong foot, or a leg through the ice. k: 1 when it happens, 0 when it's over.</summary>
        Stance Stumble(float k, int side, bool deep)
        {
            float a = Mathf.Sin(time * 21f), b = Mathf.Cos(time * 17f), out_ = side == 0 ? -1f : 1f, dip = deep ? Mathf.Sin(Mathf.PI * Mathf.Clamp01((1f - k) * 1.5f)) : 0f;
            return new Stance
            {
                Hip = new Vector3(0.10f * out_ * k, 0.76f - 0.17f * dip, -0.05f), Pelvis = new Vector3(18f + 34f * dip - 12f * k, 10f * b * k, -out_ * 14f * k),
                Chest = new Vector3(6f + 16f * dip, 20f * a * k, out_ * 18f * k), Head = new Vector3(-14f - 20f * dip, -14f * a * k, 0f),
                FootL = new Vector3(-0.27f, side == 0 ? 0.16f * k - 0.20f * dip : 0f, 0.20f * a * k + (side == 0 ? 0.16f : -0.08f)), FootR = new Vector3(0.27f, side == 1 ? 0.16f * k - 0.20f * dip : 0f, -0.20f * a * k + (side == 1 ? 0.16f : -0.08f)),
                SoleL = new Vector3(-10f * k, -14f, 0f), SoleR = new Vector3(-10f * k, 14f, 0f),
                ArmL = new Vector3(50f * a * k + 20f, Mathf.Lerp(30f, 92f + 18f * b, k), 24f), ArmR = new Vector3(-50f * a * k + 20f, Mathf.Lerp(30f, 92f - 18f * b, k), 24f),
            };
        }

        /// <summary>Over the line first: up go the arms.</summary>
        Stance Won(float t)
        {
            float bounce = Mathf.Abs(Mathf.Sin(time * 4.2f)) * Mathf.Clamp01(t * 2f), wave = Mathf.Sin(time * 8.4f);
            return new Stance
            {
                Hip = new Vector3(0f, 0.93f + 0.03f * bounce, 0f), Pelvis = new Vector3(-3f, 0f, 0f), Chest = new Vector3(-9f, 7f * Mathf.Sin(time * 2.1f), 0f), Head = new Vector3(-9f, 0f, 5f * Mathf.Sin(time * 2.1f)),
                FootL = new Vector3(-0.15f, 0f, 0.08f), FootR = new Vector3(0.15f, 0f, -0.06f), SoleL = new Vector3(0f, -6f, 0f), SoleR = new Vector3(0f, 7f, 0f),
                ArmL = new Vector3(138f + 6f * wave, 30f, 24f + 14f * bounce), ArmR = new Vector3(138f - 6f * wave, 30f, 24f + 14f * bounce),
            };
        }

        /// <summary>Second: hands on their knees.</summary>
        Stance Lost()
        {
            float breath = Mathf.Sin(time * 4f);
            return new Stance
            {
                Hip = new Vector3(0f, 0.85f + 0.008f * breath, -0.12f), Pelvis = new Vector3(44f, 0f, 0f), Chest = new Vector3(24f + 3f * breath, 0f, 0f), Head = new Vector3(-6f - 2f * breath, 0f, 0f),
                FootL = new Vector3(-0.17f, 0f, 0.05f), FootR = new Vector3(0.17f, 0f, 0.0f), SoleL = new Vector3(0f, -7f, 0f), SoleR = new Vector3(0f, 7f, 0f),
                ArmL = new Vector3(56f, 8f, 26f), ArmR = new Vector3(56f, 8f, 26f),
            };
        }

        // ---------------------------------------------------------------- every frame

        /// <summary>set: how close to the start signal, 0 to 1, or above 1 once the race is on. place: 0 won, 1 lost, -1 not decided.</summary>
        public void Update(in Skater s, float set, int place, float dt)
        {
            time += dt;
            bool wobble = s.Wobble > 0f;
            if (s.Pushes != pushes && s.Foot >= 0) { if (pushes >= 0) Turnover(0.11f); pushes = s.Pushes; foot = s.Foot; }
            else if (s.Pushes != pushes) pushes = s.Pushes;
            if (wobble && !wobbling) { Turnover(0.07f); wobbles++; }
            if (!wobble && wobbling) Turnover(0.16f);
            wobbling = wobble;
            float to = Mathf.Clamp01((s.V - 2f) / 8f), bend = s.Done ? 0f : Mathf.Clamp(SkateLook.Course.Bend(s.S) * 44f, -1f, 1f) * Mathf.Clamp01((s.V - 5f) / 4f);
            low = Mathf.Lerp(low, s.Done ? 0f : to, 1f - Mathf.Exp(-3f * dt));
            lean = Mathf.Lerp(lean, Mathf.Clamp(SkateLook.Course.Bend(s.S) * s.V * s.V / 9.8f * 0.62f + s.Side * 0.045f, -0.55f, 0.55f), 1f - Mathf.Exp(-6f * dt));
            stride = Mathf.Lerp(stride, bend, 1f - Mathf.Exp(-5f * dt));

            Stance next;
            if (wobble) next = Stumble(s.Wobble / Mathf.Max(0.01f, s.WobbleOf), wobbles & 1, s.WobbleOf > 0.5f);
            else if (set <= 1f) next = Ready(Mathf.SmoothStep(0f, 1f, set));
            else if (s.Pushes == 0) next = Ready(1f);
            else if (s.Foot < 0) next = Gliding(low);
            else next = Stride(s.Glide, foot, low, stride, s.V);
            // Once it's decided.
            cheer = s.Done && place >= 0 ? cheer + dt : 0f;
            if (cheer > 0f) next = Stance.Mix(next, place == 0 ? Won(cheer) : Lost(), Mathf.SmoothStep(0f, 1f, (cheer - (place == 0 ? 0.05f : 0.7f)) / 0.6f));

            if (mix < 1f) { mix = Mathf.Min(1f, mix + dt / mixOver); next = Stance.Mix(was, next, Mathf.SmoothStep(0f, 1f, mix)); }
            now = next;
            // Into the bend, from the blades up.
            next.Hip.x += Mathf.Tan(lean) * next.Hip.y * 0.8f;
            next.Pelvis.z -= lean * Mathf.Rad2Deg * 0.9f;
            next.Head.z += lean * Mathf.Rad2Deg * 0.65f;
            next.SoleL.z -= lean * Mathf.Rad2Deg * 0.8f; next.SoleR.z -= lean * Mathf.Rad2Deg * 0.8f;
            Build(next);
        }

        void Turnover(float seconds) { was = now; mix = 0f; mixOver = seconds; }

        // ---------------------------------------------------------------- bones

        static Quaternion Euler(Vector3 v) => Quaternion.Euler(v.x, v.y, v.z);

        void Build(in Stance s)
        {
            Quaternion hips = Euler(s.Pelvis), chest = hips * Euler(s.Chest), spine = Quaternion.Slerp(hips, chest, 0.5f), head = chest * Euler(s.Head), neck = Quaternion.Slerp(chest, head, 0.5f);
            At[(int)Bone.Hips] = s.Hip; Turn[(int)Bone.Hips] = hips;
            Child(Bone.Spine, Bone.Hips, spine); Child(Bone.Chest, Bone.Spine, chest); Child(Bone.Neck, Bone.Chest, neck); Child(Bone.Head, Bone.Neck, head);
            Arm(Bone.ArmL, -1f, s.ArmL, chest); Arm(Bone.ArmR, 1f, s.ArmR, chest);
            Leg(0, Bone.LegL, s.FootL, s.SoleL, hips); Leg(1, Bone.LegR, s.FootR, s.SoleR, hips);
        }

        void Child(Bone bone, Bone parent, Quaternion turn)
        {
            At[(int)bone] = At[(int)parent] + Turn[(int)parent] * (from[(int)bone] - from[(int)parent]);
            Turn[(int)bone] = turn;
        }

        /// <summary>Turns a bone that pointed one way, with its knee or elbow another, to these.</summary>
        static Quaternion Between(Vector3 a, Vector3 bendA, Vector3 b, Vector3 bendB) => Quaternion.LookRotation(b, bendB) * Quaternion.Inverse(Quaternion.LookRotation(a, bendA));

        void Arm(Bone upper, float side, Vector3 how, Quaternion chest)
        {
            int u = (int)upper, f = u + 1, h = u + 2;
            At[u] = At[(int)Bone.Chest] + chest * (from[u] - from[(int)Bone.Chest]);
            // Swinging is told from straight down, whichever way the body leans, but the shoulders take it round with them.
            Quaternion frame = Quaternion.Euler(0f, chest.eulerAngles.y, 0f);
            Quaternion swing = frame * Quaternion.Euler(-how.x, 0f, 0f) * Quaternion.Euler(0f, 0f, side * how.y);
            Vector3 down = swing * Vector3.down, axis = swing * Vector3.right;
            Vector3 fore = Quaternion.AngleAxis(-how.z, axis) * down, back = Quaternion.AngleAxis(90f, axis) * down;
            fore = (fore + swing * Vector3.left * (side * 0.55f * Mathf.Clamp01(how.z / 70f))).normalized; // a bent arm goes across the chest
            Vector3 a = (from[f] - from[u]).normalized, b = (from[h] - from[f]).normalized;
            Turn[u] = Between(a, Vector3.back, down, back);
            At[f] = At[u] + down * (from[f] - from[u]).magnitude;
            Turn[f] = Between(b, Vector3.back, fore, back);
            At[h] = At[f] + fore * (from[h] - from[f]).magnitude;
            Turn[h] = Turn[f];
        }

        void Leg(int i, Bone upper, Vector3 blade, Vector3 sole, Quaternion hips)
        {
            int u = (int)upper, k = u + 1, f = u + 2;
            Quaternion foot = Euler(sole);
            Vector3 rest = from[f], under = new Vector3(rest.x, 0f, rest.z + 0.055f); // the middle of the blade, below the boot
            Vector3 ankle = blade + foot * (rest - under);
            At[u] = At[(int)Bone.Hips] + hips * (from[u] - from[(int)Bone.Hips]);
            float a = (from[k] - from[u]).magnitude, b = (from[f] - from[k]).magnitude;
            Vector3 to = ankle - At[u];
            float d = to.magnitude, most = (a + b) * 0.995f;
            if (d > most) { to *= most / d; ankle = At[u] + to; d = most; }
            Vector3 way = to / d, knee = Vector3.ProjectOnPlane(foot * Vector3.forward * 0.6f + hips * Vector3.forward + Vector3.up * 0.25f, way).normalized;
            float along = (a * a - b * b + d * d) / (2f * d), aside = Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
            At[k] = At[u] + way * along + knee * aside;
            At[f] = ankle;
            Turn[u] = Between((from[k] - from[u]).normalized, Vector3.forward, (At[k] - At[u]).normalized, knee);
            Turn[k] = Between((from[f] - from[k]).normalized, Vector3.forward, (ankle - At[k]).normalized, knee);
            Turn[f] = foot;
            Blade[i] = ankle + foot * (under - rest);
            Way[i] = Vector3.ProjectOnPlane(foot * Vector3.forward, Vector3.up).normalized;
            Down[i] = Blade[i].y < 0.02f;
        }
    }
}
