using Hang.Sim;
using UnityEngine;

namespace Hang
{
    /// <summary>One of the two as they are seen: which pose what they do asks for, what they wear, and their lines.</summary>
    public sealed class HangPerson
    {
        const float Thick = 0.028f, Loose = 0.55f;
        static readonly int bones = Shader.PropertyToID("_Bones"), how = Shader.PropertyToID("_How"), own = Shader.PropertyToID("_Own");
        static readonly Quaternion ahead = Quaternion.identity;

        public readonly HangFigure Body;
        readonly int who;
        readonly GameObject go;
        readonly Material skin, cloth;
        readonly HangCloth[] wears;
        readonly HangThread line, shot, lost;
        readonly Transform hold;
        readonly Vector4 back;
        /// <summary>They stand for a picture: this pose, turned this far.</summary>
        public HangPose Posed;
        public float PosedTurn;
        public Vector3 PosedUp = Vector3.up;

        Vector3 lostFrom;
        float lostFor = 9f;
        int hand;
        bool fresh = true;

        static Vector3[] Arc(int n, float to, float wide, float deep, float high)
        {
            var v = new Vector3[n];
            for (int i = 0; i < n; i++) { float a = Mathf.Lerp(-to, to, i / (n - 1f)); v[i] = new Vector3(Mathf.Sin(a) * wide, high, -Mathf.Cos(a) * deep); }
            return v;
        }

        public HangPerson(Transform world, int who, Material lines, Mesh knot)
        {
            this.who = who;
            var model = HangLook.Person(who);
            Body = new HangFigure(model.Joints);
            skin = HangLook.Paint("HangPerson"); cloth = HangLook.Paint("HangPerson");
            skin.SetVector(own, HangLook.Own[who]); cloth.SetVector(own, HangLook.Own[who]);
            go = new GameObject(HangLook.Names[who]);
            go.transform.SetParent(world, false);
            go.AddComponent<MeshFilter>().sharedMesh = model.Mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = skin;
            float neck = model.Joints[HangPose.Neck].y;
            if (who == 0) // a cape, lined in red
            {
                back = new Vector4(0f, 0f, 1f, 0f);
                wears = new[] { new HangCloth(world, "Cape", Body, HangPose.Chest, Arc(9, 1.45f, 0.15f, 0.105f, neck - 0.01f), 9, 1.18f, 3.1f, 1.9f, 0.077f, 0, cloth) };
            }
            else // the skirts of a trench coat, and a blue scarf
                wears = new[]
                {
                    new HangCloth(world, "Coat", Body, HangPose.Hips, Arc(13, 2.55f, 0.172f, 0.16f, model.Joints[HangPose.Hips].y - 0.10f), 6, 0.62f, 1.55f, 1.6f, 0.61f, 0, cloth),
                    new HangCloth(world, "Scarf", Body, HangPose.Chest, new[] { new Vector3(-0.1f, neck, -0.085f), new Vector3(0.03f, neck + 0.01f, -0.10f) }, 13, 1.7f, 1.35f, 2.2f, 0.4f, 2, cloth),
                };
            line = new HangThread(world, lines); shot = new HangThread(world, lines); lost = new HangThread(world, lines);
            var k = new GameObject("Hold");
            k.transform.SetParent(world, false);
            k.transform.localScale = Vector3.one * 0.2f;
            k.AddComponent<MeshFilter>().sharedMesh = knot;
            k.AddComponent<MeshRenderer>().sharedMaterial = lines;
            hold = k.transform;
            k.SetActive(false);
        }

        public void Destroy()
        {
            Object.Destroy(skin); Object.Destroy(cloth);
            foreach (var c in wears) c.Destroy();
            line.Destroy(); shot.Destroy(); lost.Destroy();
        }

        public void Reset() { fresh = true; lostFor = 9f; foreach (var c in wears) c.Reset(); }

        /// <summary>A line that nobody holds any more falls off the wall.</summary>
        public void Lost(Vector3 hook) { lostFrom = hook; lostFor = 0f; }

        static float Ease(float t) => t * t * (3f - 2f * t);
        static Quaternion Basis(Vector3 up, Vector3 front)
        {
            var x = Vector3.Cross(up, front).normalized;
            return Quaternion.LookRotation(Vector3.Cross(x, up), up);
        }

        /// <param name="at">Where they are now, and where the rival is.</param>
        /// <param name="dt">As time goes for them: slower while time is slow.</param>
        public void Draw(in Flyer p, Vector3 at, Vector3 rival, float dt, float now)
        {
            Vector3 v = p.Speed, up = Vector3.up, front = new Vector3(v.x * 0.5f, 0f, Mathf.Max(6f, v.z)).normalized;
            float speed = 11f, spin = 0f, roll = 0f, share = p.Shot ? 0.45f : 1f;
            Body.Clear(); Body.Reaching[0] = Body.Reaching[1] = false;
            void Pose(HangPose q, float much, bool other = false) => Body.Mix(other ? q.Other : q, much * share);
            bool looks = p.Doing != Doing.Hurt;

            if (Posed != null) { Body.Mix(Posed, 1f); front = new Vector3(PosedTurn, 0f, 1f).normalized; up = PosedUp; looks = false; }
            else if (p.Doing == Doing.Out) { share = 1f; Pose(HangPose.Hurt, 1f); }
            else if (p.Doing == Doing.Hurt)
            {
                Pose(HangPose.Hurt, 1f);
                spin = Mathf.Min(p.For * 2.6f, 2.3f) * (who == 1 ? 0.8f : -0.8f); speed = 24f;
            }
            else if (p.Doing == Doing.Kick || p.Land > 0f)
            {
                front = p.Land > 0f ? p.Towards : rival - at;
                front.y *= 0.6f;
                front = front.sqrMagnitude > 0.001f ? front.normalized : Vector3.forward;
                bool out_ = p.Land > 0f || p.For > 0.12f;
                up = (Vector3.up + front * (out_ ? -0.75f : 0.15f)).normalized;
                Pose(out_ ? HangPose.Kick : HangPose.Coil, 1f);
                speed = out_ ? 26f : 30f;
            }
            else if (p.Doing == Doing.Dodge)
            {
                roll = -Ease(Mathf.Clamp01(p.For / Rules.DodgeFor)) * Mathf.PI * 2f * (p.Spin == 0f ? 1f : p.Spin); speed = 20f;
                Pose(HangPose.Roll, 1f);
            }
            else if (p.On)
            {
                var to = (p.Hook - at).normalized;
                float along = (at.z - p.Hook.z) / Mathf.Max(1f, p.Long), b = Mathf.Clamp01(-along * 2f - 0.15f), s = Mathf.Clamp01(along * 2.1f - 0.1f);
                up = Vector3.Lerp(up, to, 0.72f).normalized;
                bool right = p.Hook.x <= 0f; // seen from them: x is to their left
                Pose(HangPose.Back, b, right); Pose(HangPose.Swing, s, right); Pose(HangPose.Tuck, Mathf.Max(0f, 1f - b - s), right);
            }
            else if (p.Flip > 0.12f && p.Flip < 0.98f)
            {
                spin = -Ease(1f - (p.Flip - 0.12f) / 0.86f) * Mathf.PI * 2f; speed = 16f;
                Pose(HangPose.Ball, 0.85f); Pose(HangPose.Spread, 0.15f);
            }
            else
            {
                float rise = Mathf.Clamp01(v.y / 9f), drop = Mathf.Clamp01((-v.y - 3f) / 12f), lean = -0.15f * rise + drop + 0.15f;
                bool other = p.Side > 0f;
                Pose(HangPose.Leap, rise, other); Pose(HangPose.Dive, drop, other); Pose(HangPose.Spread, 1f - Mathf.Max(rise, drop), other);
                up = Quaternion.FromToRotation(Vector3.forward, front) * new Vector3(0f, Mathf.Cos(lean), Mathf.Sin(lean));
            }

            if (p.On && Posed == null)
            {
                hand = p.Hook.x > 0f ? 0 : 1;
                Body.Reaching[hand] = true; Body.Reach[hand] = p.Hook - (fresh ? at : Body.Bone(hand == 0 ? HangPose.ArmL : HangPose.ArmR));
            }
            int free = p.On ? 1 - hand : 0;
            if (p.Shot && Posed == null)
            {
                share = 0.55f;
                Pose(HangPose.Pull, 1f);
                Body.Reaching[free] = true; Body.Reach[free] = rival - (fresh ? at : Body.Bone(free == 0 ? HangPose.ArmL : HangPose.ArmR));
            }

            // Hanging, they turn round the line; otherwise they face where they go
            if (p.On) front -= up * Vector3.Dot(front, up);
            var facing = Basis(up, front);
            facingNow = fresh ? facing : Quaternion.Slerp(facingNow, facing, 1f - Mathf.Exp(-9f * dt));
            Body.Go(fresh ? 1f : 1f - Mathf.Exp(-speed * dt));
            Body.Facing = facingNow * Quaternion.AngleAxis(-spin * Mathf.Rad2Deg, Vector3.right) * Quaternion.AngleAxis(roll * Mathf.Rad2Deg, Vector3.forward);
            Body.Place = at;
            var there = rival - at;
            Body.Gaze = looks && spin == 0f && roll == 0f && there.sqrMagnitude < 1600f ? there : Vector3.zero;
            Body.Solve();

            bool shown = p.Doing != Doing.Out;
            go.SetActive(shown);
            float flash = p.Doing == Doing.Hurt && p.For < 0.05f ? 1f : 0f;
            skin.SetVectorArray(bones, Body.Bones);
            skin.SetVector(how, new Vector4(1f, flash, 0f, 0f));
            cloth.SetVector(how, back + new Vector4(0f, flash, 0f, 0f));
            foreach (var c in wears)
            {
                c.Shown = shown;
                if (Posed != null) for (int i = 0; i < 60; i++) c.Update(new Vector3(3f, 0f, 16f), 1f / 60f, now + i / 60f);
                else c.Update(v, Mathf.Min(dt, 0.033f), now);
            }
            Lines(p, rival, free, dt, now);
            fresh = false;
        }
        Quaternion facingNow = ahead;

        void Lines(in Flyer p, Vector3 rival, int free, float dt, float now)
        {
            if (p.On && Posed == null)
            {
                float out_ = Mathf.Clamp01(p.Hung / 0.11f);
                if (p.First) out_ = 1f;
                bool weak = p.Left < 0.28f;
                var from = Body.Palm(hand);
                line.Lay(from, Vector3.Lerp(from, p.Hook, out_), Thick, weak && Mathf.Sin(now * 38f) > 0f ? Color.white : HangLook.Line[who], now, (p.First ? 0f : (1f - Mathf.Clamp01(p.Hung / 0.35f)) * 0.5f) + (weak ? 0.05f : 0f));
                hold.gameObject.SetActive(out_ >= 1f);
                hold.localPosition = p.Hook;
            }
            else { line.Hide(); hold.gameObject.SetActive(false); }

            if (p.Shot)
            {
                float out_ = p.Caught ? 1f : Mathf.Clamp01(p.ShotFor / Rules.YankFlies);
                var from = Body.Palm(free);
                shot.Lay(from, Vector3.Lerp(from, rival + new Vector3(0f, 0.3f, 0f), out_), Thick * 1.15f, HangLook.Line[who], now, p.Caught ? 0f : 0.35f * (1f - out_) + 0.05f);
            }
            else shot.Hide();

            lostFor += dt;
            if (lostFor < Loose)
            {
                float left = 1f - lostFor / Loose;
                lost.Lay(lostFrom, lostFrom + new Vector3(0f, -13f * Mathf.Sqrt(left), -6f * left + lostFor * 6f), Thick * Mathf.Max(left, 0.1f), HangLook.Line[who], now, 0.7f, -0.6f);
            }
            else lost.Hide();
        }
    }
}
