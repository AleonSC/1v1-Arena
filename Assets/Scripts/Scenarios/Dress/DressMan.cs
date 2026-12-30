using Robed.Sim;
using UnityEngine;
using P = Robed.DressPoses;
using Way = Robed.Sim.Way;

namespace Robed
{
    /// <summary>
    /// One of the two as they are seen: from what the rules say they do to a pose, with feet that stay where they stand, a robe that swings
    /// after them, their picture in the floor, and what they leave behind when they dodge.
    /// </summary>
    public sealed class DressMan
    {
        struct Foot { public Vector3 At, From; public float Turn, Toe, FromTurn, FromToe, T, Long, Lift, Off; public bool Down, Stay, Ground; }
        sealed class Ghost { public MeshRenderer[] Parts; public Material Paint; public float Age = 9f; }

        static readonly int bones = Shader.PropertyToID("_Bones"), hands = Shader.PropertyToID("_Hands"), state = Shader.PropertyToID("_State"), glowId = Shader.PropertyToID("_Glow"), glow2Id = Shader.PropertyToID("_Glow2"), fade = Shader.PropertyToID("_Fade");
        static readonly string[] moves = System.Array.ConvertAll((Move[])System.Enum.GetValues(typeof(Move)), m => m.ToString().ToLowerInvariant());
        const float Turned = Mathf.Rad2Deg;

        readonly Transform root;
        readonly Material[] paints = new Material[6]; // chrome, robe, loose cloth, and the same three in the floor
        readonly MeshRenderer[] parts = new MeshRenderer[6];
        readonly MeshFilter[] shapes = new MeshFilter[6];
        readonly Ghost[] ghosts = new Ghost[4];
        readonly DressCloth[] cloths = new DressCloth[4];
        readonly Foot[] feet = new Foot[2];
        readonly DressSkeleton.Foot[] stand = new DressSkeleton.Foot[2];
        readonly int who;
        float[] pose = new float[P.Many], next = new float[P.Many], from = new float[P.Many];
        float[] key;
        int robe = -1, n = -1, seg;
        bool fresh = true;

        public readonly DressSkeleton Bones = new DressSkeleton();
        public Vector3 At { get; private set; }
        /// <summary>As light, and as on a screen.</summary>
        public Vector3 Glow { get; private set; }
        public Vector3 Glow2 { get; private set; }
        public Color Shine { get; private set; }
        /// <summary>1: all there. 0: nothing yet, or not any more.</summary>
        public float Form = 1f;
        public float Slip, Flash, Worn, Bright = 1.5f;
        public bool Seen { get; private set; } = true;
        public DressLook.Robe Robe => DressLook.Robes[robe];

        public DressMan(Transform parent, int i)
        {
            who = i;
            DressLook.Load();
            root = new GameObject("Mannequin " + (i + 1)).transform;
            root.SetParent(parent, false);
            for (int k = 0; k < 6; k++)
            {
                bool floor = k > 2;
                var m = paints[k] = DressLook.Paint("DressMan");
                m.SetFloat("_Kind", k % 3 == 0 ? 1f : k % 3 == 1 ? 0f : 2f);
                m.SetFloat("_Flip", floor ? -1f : 1f);
                if (floor) m.renderQueue = 2005; // under the glass, before it
                parts[k] = DressLook.Put(root, (k % 3 == 0 ? "Chrome" : k % 3 == 1 ? "Robe" : "Cloth") + (floor ? " in the floor" : ""), k % 3 == 0 ? DressLook.Body : null, m, !floor);
                shapes[k] = parts[k].GetComponent<MeshFilter>();
            }
            for (int g = 0; g < ghosts.Length; g++)
            {
                var m = DressLook.Paint("DressGhost");
                ghosts[g] = new Ghost { Paint = m, Parts = new[] { DressLook.Put(root, "Ghost", DressLook.Body, m), DressLook.Put(root, "Ghost robe", null, m) } };
                foreach (var p in ghosts[g].Parts) p.enabled = false;
            }
        }

        public void Destroy()
        {
            foreach (var m in paints) Object.Destroy(m);
            foreach (var g in ghosts) Object.Destroy(g.Paint);
            foreach (var c in cloths) if (c != null) Object.Destroy(c.Mesh);
        }

        public void Wear(int which, int other)
        {
            var (a, b) = DressLook.Shine(who, which, other);
            Shine = a; Glow = DressLook.Light(a); Glow2 = DressLook.Light(b);
            foreach (var g in ghosts) g.Paint.SetVector(glowId, (Vector4)Glow);
            if (which == robe) return;
            robe = which;
            var cloth = cloths[robe] = cloths[robe] ?? new DressCloth(robe);
            string name = Robe.Key;
            for (int k = 0; k < 6; k++)
            {
                if (k % 3 == 0) continue;
                shapes[k].sharedMesh = k % 3 == 1 ? DressLook.Cut[robe] : cloth.Mesh;
                paints[k].SetTexture("_MainTex", DressLook.Picture(name + (k % 3 == 1 ? "_robe" : "_cloth")));
                paints[k].SetTexture("_Woven", DressLook.Picture(name + (k % 3 == 1 ? "_robe_light" : "_cloth_light")));
            }
            foreach (var g in ghosts) { g.Parts[1].GetComponent<MeshFilter>().sharedMesh = DressLook.Cut[robe]; Hide(g); }
            pose = (float[])P.Rest(name).Clone();
            Fresh();
        }

        static void Hide(Ghost g) { g.Age = 9f; foreach (var p in g.Parts) p.enabled = false; }

        /// <summary>They are somewhere else all at once: nothing swings over from where they were.</summary>
        public void Fresh() { fresh = true; n = -1; Bones.Fresh(); }

        public void LeaveGhost()
        {
            var g = ghosts[0];
            foreach (var other in ghosts) if (other.Age > g.Age) g = other;
            g.Paint.SetVectorArray(bones, Bones.Rows);
            g.Age = 0f;
            foreach (var p in g.Parts) p.enabled = Seen;
        }

        static string Clip(Fighter p, float face)
        {
            switch (p.Act)
            {
                case Act.Attack: return moves[(int)p.Move];
                case Act.Avoid: return p.Way == Way.Duck ? p.Other ? "lean" : "duck" : p.Way == Way.Right ? "weaveL" : p.Way == Way.Left ? "weaveR" : "hop"; // the poses call their right side L
                case Act.Parry: return p.Side > 0 ? "parryR" : "parryL";
                case Act.Dodge:
                    int q = Mathf.RoundToInt(Game.Near(p.Dash - face) / (Mathf.PI / 2f));
                    return q == 0 ? "dashF" : Mathf.Abs(q) == 2 ? "dashB" : q > 0 ? "dashL" : "dashR";
                case Act.Hurt: return p.Pain == Pain.Mid ? "mid" : p.Pain == Pain.Low ? "lowhit" : p.Pain == Pain.Blind ? "blind" : p.Side > 0 ? "highL" : "highR";
                case Act.Take: return "take" + p.Which;
                case Act.Taken: return "taken" + p.Which;
                case Act.Shaken: return "blockstun";
                case Act.Idle: return null;
                default: return acts[(int)p.Act];
            }
        }
        static readonly string[] acts = System.Array.ConvertAll((Act[])System.Enum.GetValues(typeof(Act)), a => a.ToString().ToLowerInvariant());

        static bool Settles(Act a) => a == Act.Attack || a == Act.Avoid || a == Act.Dodge || a == Act.Parry || a == Act.Down || a == Act.Rise || a == Act.Hurt || a == Act.Parried || a == Act.Take;

        /// <param name="t">Seconds since what they do began.</param>
        /// <param name="dt">Seconds in the fight, which can go slower than time. now: real seconds.</param>
        public void Draw(Fighter p, Vector3 at, float face, float t, float dt, float real, float now)
        {
            float size = Robe.Size;
            bool snap = fresh;
            if (p.N != n || snap) { n = p.N; System.Array.Copy(pose, from, P.Many); seg = -1; }
            At = at;
            float speed = Mathf.Sqrt(p.MX * p.MX + p.MZ * p.MZ), sin = Mathf.Sin(face), cos = Mathf.Cos(face), ahead = p.MX * sin + p.MZ * cos, aside = p.MX * cos - p.MZ * sin, e = 0f;
            var rest = P.Rest(Robe.Key);
            string clip = Clip(p, face);
            var keys = clip == null ? null : P.Of(clip);
            int now2 = -1;
            if (keys != null)
            {
                int i = 0;
                while (i < keys.Length - 1 && t > keys[i].At) i++;
                now2 = i;
                float t0 = i > 0 ? keys[i - 1].At : 0f;
                e = P.Ease(keys[i].How, Mathf.Clamp01((t - t0) / Mathf.Max(0.0001f, keys[i].At - t0)));
                key = i == keys.Length - 1 && Settles(p.Act) ? rest : keys[i].Pose;
                if (i == 0) P.Unwind(from, key);
                P.Mix(i > 0 ? keys[i - 1].Pose : from, key, e, next);
            }
            else
            {
                key = rest;
                P.Unwind(from, key);
                P.Mix(from, key, Mathf.SmoothStep(0f, 1f, snap ? 1f : t / 0.2f), next);
                float breath = now * 2.1f + who * 2f, run = Mathf.Clamp01((speed - 2.6f) / 2.4f);
                next[P.Hips + 1] += 0.007f * Mathf.Sin(breath) - 0.008f * speed;
                next[P.HandL + 1] += 0.008f * Mathf.Sin(breath - 0.6f); next[P.HandR + 1] += 0.008f * Mathf.Sin(breath - 0.9f);
                next[P.Chest] += 1.2f * Mathf.Sin(breath) + ahead * 2.2f + run * 14f;
                next[P.Chest + 2] -= aside * 2.4f; next[P.HipTurn + 2] -= aside * 1.2f; next[P.Head] -= ahead;
                if (run > 0f)
                {
                    float w = Mathf.Sin(now * 13f);
                    next[P.HandL + 2] += (w * 0.26f - 0.12f) * run; next[P.HandR + 2] -= (w * 0.26f - 0.05f) * run;
                    next[P.HandL + 1] -= 0.14f * run; next[P.HandR + 1] -= 0.05f * run;
                    next[P.Hips + 1] += Mathf.Abs(Mathf.Cos(now * 13f)) * 0.05f * run;
                }
            }
            (pose, next) = (next, pose);

            Walk(p, keys != null, now2, e, face, speed, snap, dt, size);
            seg = now2;
            Bones.Solve(pose, at, face, size, stand[0], stand[1], snap ? 0f : dt);
            var cloth = cloths[robe];
            if (snap) { cloth.Fresh(); for (int i = 0; i < 30; i++) cloth.Move(Bones, size, 1f / 30f, now); }
            else cloth.Move(Bones, size, dt, now);
            fresh = false;
            Show(real);
        }

        // ---------------------------------------------------------------- feet

        /// <summary>They stay where they stand until the pose, or the walk, needs them elsewhere.</summary>
        void Walk(Fighter p, bool acts, int segment, float e, float face, float speed, bool snap, float dt, float size)
        {
            var q = Quaternion.AngleAxis(face * Turned, Vector3.up);
            bool big = p.Act == Act.Down || p.Act == Act.Taken || p.Act == Act.Dead || p.Act == Act.Rise;
            for (int i = 0; i < 2; i++)
            {
                int k = i == 0 ? P.FootL : P.FootR;
                var goal = acts ? key : pose;
                float high = goal[k + 1], toe = goal[k + 4], yaw = face * Turned + goal[k + 3];
                Vector3 to = q * (new Vector3(goal[k], high, goal[k + 2]) * size) + At;
                ref var f = ref feet[i];
                if (snap) { f.At = to; f.Turn = yaw; f.Toe = toe; f.T = 1f; }
                float Off(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
                if (acts)
                {
                    if (seg != segment)
                    {
                        f.From = f.At; f.FromTurn = f.Turn; f.FromToe = f.Toe;
                        if (Mathf.Abs(goal[k + 3]) <= 180f) f.FromTurn = yaw - Mathf.DeltaAngle(f.FromTurn, yaw);
                        f.Stay = !big && high < 0.12f && f.At.y < 0.125f * size && Off(to, f.At) < 0.09f;
                        f.Ground = high < 0.17f;
                        f.Lift = f.At.y < 0.14f && high < 0.14f && !f.Stay && !big ? 0.05f : 0f;
                    }
                    if (f.Stay && Off(to, f.At) > 0.24f) { f.Stay = false; f.From = f.At; }
                    if (f.Stay) f.At.y = Mathf.Lerp(f.From.y, to.y, e);
                    else { f.At = Vector3.LerpUnclamped(f.From, to, e); f.At.y += Mathf.Sin(Mathf.PI * e) * f.Lift; }
                    f.Turn = Mathf.LerpUnclamped(f.FromTurn, yaw, e); f.Toe = Mathf.LerpUnclamped(f.FromToe, toe, e);
                    f.Down = f.Ground && f.At.y < 0.2f; f.T = 1f;
                }
                else
                {
                    float lead = 0.13f + speed * 0.012f;
                    var next = new Vector3(to.x + p.MX * lead, to.y, to.z + p.MZ * lead);
                    if (f.T >= 1f)
                    {
                        ref var o = ref feet[1 - i];
                        f.Off = Off(next, f.At);
                        if ((f.Off > 0.13f + speed * 0.05f || f.At.y > 0.13f || Mathf.Abs(Mathf.DeltaAngle(f.Turn, yaw)) > 40f) && (o.T >= 1f || o.T > 0.72f && speed > 3f) && f.Off >= (o.T >= 1f ? o.Off * 0.8f : 0f))
                        {
                            f.T = 0f; f.From = f.At; f.FromTurn = f.Turn; f.FromToe = f.Toe;
                            f.Long = Mathf.Lerp(0.24f, 0.15f, Mathf.Clamp01(speed / 5f));
                        }
                        else { f.At.y = Mathf.Lerp(f.At.y, to.y, 1f - Mathf.Exp(-20f * dt)); f.Toe = Mathf.Lerp(f.Toe, toe, 1f - Mathf.Exp(-12f * dt)); }
                    }
                    if (f.T < 1f)
                    {
                        f.T = Mathf.Min(1f, f.T + dt / f.Long);
                        float s = Mathf.SmoothStep(0f, 1f, f.T), up = Mathf.Sin(Mathf.PI * f.T);
                        f.At = Vector3.Lerp(f.From, next, s);
                        f.At.y += up * (0.045f + speed * 0.025f);
                        f.Turn = f.FromTurn + Mathf.DeltaAngle(f.FromTurn, yaw) * s;
                        f.Toe = Mathf.Lerp(f.FromToe, toe, s) + up * speed * 8f;
                    }
                    f.Down = true;
                }
                stand[i] = new DressSkeleton.Foot { At = f.At, Turn = Quaternion.Euler(f.Toe, f.Turn, 0f), Down = f.Down };
            }
        }

        // ---------------------------------------------------------------- on the screen

        public void See(bool on)
        {
            Seen = on;
            foreach (var p in parts) p.enabled = on;
            if (!on) foreach (var g in ghosts) Hide(g);
        }

        void Show(float real)
        {
            var open = new Vector4(pose[P.Grip] > 0.5f ? 1f : 0f, pose[P.Grip + 1] > 0.5f ? 1f : 0f, 0f, 0f);
            var now = new Vector4(Form, Slip, Flash, Worn);
            Vector4 a = Glow, b = Glow2;
            a.w = Bright; b.w = Robe.Pearl;
            foreach (var m in paints) { m.SetVectorArray(bones, Bones.Rows); m.SetVector(hands, open); m.SetVector(state, now); m.SetVector(glowId, a); m.SetVector(glow2Id, b); }
            foreach (var g in ghosts)
            {
                if (g.Age > 1f) continue;
                g.Age += real;
                float left = 1f - g.Age / 0.5f;
                if (left <= 0f) Hide(g); else g.Paint.SetFloat(fade, left * 0.5f);
            }
        }

        /// <summary>Where what they strike with is.</summary>
        public Vector3 Striking(Limb l) => l == Limb.Lead ? Bones.Hands[0] : l == Limb.Rear || l == Limb.Both ? Bones.Hands[1] : l == Limb.Elbow ? Bones.Elbows[0] : l == Limb.LeadFoot ? Bones.Toes[0] : Bones.Toes[1];
    }
}
