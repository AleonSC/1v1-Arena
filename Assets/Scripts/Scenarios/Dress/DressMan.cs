using Robed.Sim;
using UnityEngine;
using P = Robed.DressPoses;

namespace Robed
{
    /// <summary>
    /// One of the two as they are seen: how they move (see DressMotion), a robe that swings after them, their picture in the floor, and what
    /// they leave behind when they dodge.
    /// </summary>
    public sealed class DressMan
    {
        sealed class Ghost { public MeshRenderer[] Parts; public Material Paint; public float Age = 9f; }

        static readonly int bones = Shader.PropertyToID("_Bones"), hands = Shader.PropertyToID("_Hands"), state = Shader.PropertyToID("_State"), glowId = Shader.PropertyToID("_Glow"), glow2Id = Shader.PropertyToID("_Glow2"), fade = Shader.PropertyToID("_Fade");

        readonly Transform root;
        readonly Material[] paints = new Material[6]; // chrome, robe, loose cloth, and the same three in the floor
        readonly MeshRenderer[] parts = new MeshRenderer[6];
        readonly MeshFilter[] shapes = new MeshFilter[6];
        readonly Ghost[] ghosts = new Ghost[4];
        readonly DressCloth[] cloths = new DressCloth[4];
        readonly DressMotion motion;
        readonly int who;
        int robe = -1;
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
            who = i; motion = new DressMotion(i);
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
            motion.Start(name);
            Fresh();
        }

        static void Hide(Ghost g) { g.Age = 9f; foreach (var p in g.Parts) p.enabled = false; }

        /// <summary>They are somewhere else all at once: nothing swings over from where they were.</summary>
        public void Fresh() { fresh = true; Bones.Fresh(); }

        Vector4 Open => new Vector4(motion.Pose[P.Grip], motion.Pose[P.Grip + 1], 0f, 0f);

        public void LeaveGhost()
        {
            var g = ghosts[0];
            foreach (var other in ghosts) if (other.Age > g.Age) g = other;
            g.Paint.SetVectorArray(bones, Bones.Rows); g.Paint.SetVector(hands, Open);
            g.Age = 0f;
            foreach (var p in g.Parts) p.enabled = Seen;
        }

        /// <param name="t">Seconds since what they do began.</param>
        /// <param name="dt">Seconds in the fight, which can go slower than time. now: real seconds.</param>
        public void Draw(Fighter p, Fighter other, DressMan rival, Vector3 at, float face, float t, float dt, float real, float now)
        {
            float size = Robe.Size;
            At = at;
            motion.Move(p, Robe, at, face, t, dt, now, fresh);
            motion.Aim(p, other, Bones, rival.Bones, at, face, t, dt, size);
            Bones.Solve(motion.Pose, at, face, size, motion.Stand, motion.Push, fresh ? 0f : dt);
            var cloth = cloths[robe];
            if (fresh) { cloth.Fresh(); for (int i = 0; i < 30; i++) cloth.Move(Bones, size, 1f / 30f, now); }
            else cloth.Move(Bones, size, dt, now);
            fresh = false;
            Show(real);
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
            var open = Open;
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
