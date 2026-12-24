using System.Collections.Generic;
using Crash.Sim;
using UnityEngine;
using Pose = Crash.Sim.Pose;

namespace Crash
{
    /// <summary>
    /// One fighter on screen. Every bone goes where the rules say it is (see Pose), so a jab goes in exactly where it
    /// looks like it does. Hands, knife and shield are models of their own.
    /// </summary>
    public sealed class CrashPerson
    {
        const int Hips = 0, Head = 4, ArmL = 5, ForeL = 6, HandL = 7, ArmR = 8, ForeR = 9, HandR = 10, LegL = 11, FootL = 13, LegR = 14, FootR = 16;
        static readonly Color Blood = new Color(0.36f, 0.012f, 0.012f, 1f);

        struct Wound { public int Bone; public Vector3 Spot, Way; public float Age, Size; }

        public readonly CrashModel Body, Knife, Shield;
        public bool Whole { get; private set; } = true;
        readonly CrashModel fistR, fistL, fistShield, limpR, limpL;
        readonly CrashModel[] all;
        readonly Transform[] bones = new Transform[Pose.Bones];
        readonly Vector3[] from = new Vector3[Pose.Bones], pole = new Vector3[Pose.Bones], along = new Vector3[Pose.Bones];
        readonly Quaternion[] rest = new Quaternion[Pose.Bones]; // from the bone's directions to its own turn
        readonly List<Wound> wounds = new List<Wound>();
        readonly Vector4[] spots = new Vector4[CrashModel.MostWounds], ways = new Vector4[CrashModel.MostWounds];
        readonly Color color;
        readonly Dropped knifeFall, shieldFall;
        float flash;
        bool fresh;

        public CrashPerson(int player, Transform parent, Color color)
        {
            this.color = color;
            Body = CrashLook.Add("Tester", parent);
            var found = new Dictionary<string, Transform>();
            foreach (var t in Body.Root.GetComponentsInChildren<Transform>(true)) found[t.name] = t;
            for (int i = 0; i < bones.Length; i++)
                if (!found.TryGetValue(((Bone)i).ToString(), out bones[i])) { Whole = false; Debug.LogError("The tester has no bone called " + (Bone)i); }
            if (Whole) Learn();
            foreach (var r in Body.Renderers) if (r is SkinnedMeshRenderer s) { s.updateWhenOffscreen = true; s.quality = SkinQuality.Bone4; }

            Knife = CrashLook.Add("Knife", parent); Shield = CrashLook.Add("Shield", parent);
            fistR = CrashLook.Add("FistKnifeR", parent); fistL = CrashLook.Add("FistKnifeL", parent); fistShield = CrashLook.Add("FistShield", parent);
            limpR = CrashLook.Add("LimpR", parent); limpL = CrashLook.Add("LimpL", parent);
            all = new[] { Body, Knife, Shield, fistR, fistL, fistShield, limpR, limpL };
            foreach (var m in all) m.Tint(color);
            Body.Owner(player);
            knifeFall = new Dropped(Knife.Root, 0.012f, Quaternion.Euler(0f, 0f, 90f));
            shieldFall = new Dropped(Shield.Root, 0.066f, Quaternion.Euler(-90f, 0f, 0f));
        }

        /// <summary>Where each bone is on the model as it was made, and which way it bends there.</summary>
        void Learn()
        {
            var root = Body.Root;
            for (int i = 0; i < bones.Length; i++) from[i] = root.InverseTransformPoint(bones[i].position);
            for (int i = 0; i < bones.Length; i++)
            {
                // The ends point where people.py's do.
                float s = i == HandL ? -1f : 1f;
                along[i] = (i == Head ? Vector3.up : i == HandL || i == HandR ? new Vector3(s * 0.05f, -0.14f, 0.015f) : i == FootL || i == FootR ? new Vector3(0f, -0.065f, 0.17f) : from[i + 1] - from[i]).normalized;
                bool arm = i >= ArmL && i <= HandR, foot = i == FootL || i == FootR;
                pole[i] = Geo.Square(arm ? Vector3.back : foot ? Vector3.up : Vector3.forward, along[i]);
                rest[i] = Quaternion.Inverse(Quaternion.LookRotation(along[i], pole[i])) * Quaternion.Inverse(root.rotation) * bones[i].rotation;
            }
        }

        // ---------------------------------------------------------------- every frame

        public void Update(Fighter f, Pose p, float dt)
        {
            if (!Whole) return;
            for (int i = 0; i < bones.Length; i++)
            {
                var way = (p.To[i] - p.From[i]).normalized;
                // A cuff turns with its own arm, whatever the hand is holding.
                var bend = i == HandL || i == HandR ? Geo.Square(p.Pole[i - 1], way) : p.Pole[i];
                bones[i].SetPositionAndRotation(Body.Root.TransformPoint(p.From[i]), Body.Root.rotation * Quaternion.LookRotation(way, bend) * rest[i]);
            }

            bool right = f.KnifeHand > 0, armed = f.KnifeArmHurt < 1f && f.Fall <= 0f, shielded = f.HasShield && f.Fall <= 0f;
            Hold(fistR, right && armed, p.Grip, p.Blade, p.BladeUp);
            Hold(fistL, !right && armed, p.Grip, p.Blade, p.BladeUp);
            Hold(fistShield, shielded, p.Boss, p.Face, p.FaceUp);
            Limp(limpR, !(right && armed), p, HandR);
            Limp(limpL, !(!right && armed) && !shielded, p, HandL);
            if (armed) { knifeFall.Caught(); Put(Knife, p.Grip, p.Blade, p.BladeUp); } else knifeFall.Update(dt);
            if (shielded) { shieldFall.Caught(); Put(Shield, p.Boss, p.Face, p.FaceUp); } else shieldFall.Update(dt);

            flash = Mathf.MoveTowards(flash, 0f, dt * 5f);
            if (flash > 0f || fresh) { foreach (var m in all) if (m != Knife && m != Shield) m.Tint(color, flash * 0.16f); fresh = flash > 0f; }
            Bleed(dt);
        }

        static void Put(CrashModel m, Vector3 at, Vector3 way, Vector3 up)
        {
            m.Root.localPosition = at;
            m.Root.localRotation = Quaternion.LookRotation(way, up);
        }
        static void Hold(CrashModel hand, bool on, Vector3 at, Vector3 way, Vector3 up)
        {
            hand.Shown = on;
            if (on) Put(hand, at, way, up);
        }
        static void Limp(CrashModel hand, bool on, Pose p, int bone)
        {
            hand.Shown = on;
            if (!on) return;
            var way = (p.To[bone] - p.From[bone]).normalized;
            Put(hand, p.From[bone] + way * Pose.Palm, way, p.Pole[bone]);
        }

        // ---------------------------------------------------------------- wounds

        /// <summary>A stab: which bone it went into, where on it (see Pose.Local), and which way (out in the room).</summary>
        public void Stab(Pose p, int bone, Vector3 spot, Vector3 way)
        {
            flash = 1f;
            fresh = true;
            if (wounds.Count >= CrashModel.MostWounds) wounds.RemoveAt(0);
            // The way it went, by the bone's own directions.
            var local = p.Local(bone, p.From[bone] + way);
            wounds.Add(new Wound { Bone = bone, Spot = spot, Way = local.normalized, Size = Random.Range(0.034f, 0.05f) });
            bled = 9f;
        }
        float bled; // how long the newest one goes on spreading

        void Bleed(float dt)
        {
            if (wounds.Count == 0 || bled <= 0f) return;
            bled -= dt;
            for (int k = 0; k < wounds.Count; k++) { var w = wounds[k]; w.Age += dt; wounds[k] = w; }
            Send(Body, -1);
            foreach (var h in new[] { fistR, fistL, limpR, limpL }) Send(h, h == fistR || h == limpR ? HandR : HandL);
            Send(fistShield, HandL);
        }

        /// <summary>The wounds as places on a model as it was made: all of them for the body, or those on one hand.</summary>
        void Send(CrashModel m, int hand)
        {
            int n = 0;
            foreach (var w in wounds)
            {
                if (hand >= 0 && w.Bone != hand) continue;
                Vector3 a, b, c, start;
                if (hand < 0) { a = along[w.Bone]; b = pole[w.Bone]; start = from[w.Bone]; }
                else
                {
                    // A hand's model is made round what it holds, pointing along +z.
                    a = Vector3.forward; b = Vector3.up;
                    start = m == fistShield ? new Vector3(0f, 0f, -Pose.ShieldPalm) : m == limpR || m == limpL ? new Vector3(0f, 0f, -Pose.Palm) : new Vector3(0f, -Pose.PalmUp, -Pose.Palm);
                }
                c = Vector3.Cross(a, b);
                var at = start + c * w.Spot.x + a * w.Spot.y + b * w.Spot.z;
                var way = (c * w.Way.x + a * w.Way.y + b * w.Way.z).normalized;
                spots[n] = new Vector4(at.x, at.y, at.z, w.Size * (1f - 0.75f * Mathf.Exp(-w.Age * 0.7f)));
                ways[n++] = way;
            }
            if (n > 0) m.Wounds(spots, ways, n, Blood);
        }

        /// <summary>Lets go of them; whatever isn't held any more falls.</summary>
        public void DropShield(Vector3 push) => shieldFall.Go(push);
        public void DropKnife(Vector3 push) => knifeFall.Go(push);
    }

    /// <summary>Something that was let go of: it falls, bounces once or twice and lies there.</summary>
    public sealed class Dropped
    {
        readonly Transform thing;
        readonly float lies; // how high its middle is when it lies flat
        readonly Quaternion flat;
        Vector3 going, spin;
        Quaternion end;
        bool falling, down;
        int bounces;

        public Dropped(Transform thing, float lies, Quaternion flat) { this.thing = thing; this.lies = lies; this.flat = flat; }

        public void Caught() => falling = down = false;

        public void Go(Vector3 push)
        {
            falling = true; down = false;
            bounces = 0;
            going = push;
            spin = Random.onUnitSphere * 320f;
            end = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * flat;
        }

        public void Update(float dt)
        {
            if (!falling && !down) Go(Vector3.up * 0.4f);
            if (down || dt <= 0f) return;
            going += Vector3.down * 9.8f * dt;
            var at = thing.localPosition + going * dt;
            // Nothing leaves the ring.
            at.x = Mathf.Clamp(at.x, -Lab.Wide + 0.2f, Lab.Wide - 0.2f); at.z = Mathf.Clamp(at.z, -Lab.Deep + 0.2f, Lab.Deep - 0.2f);
            float near = Mathf.Clamp01(1f - (at.y - lies) / 0.35f);
            thing.localRotation = Quaternion.Slerp(Quaternion.Euler(spin * dt) * thing.localRotation, end, bounces > 0 ? 1f - Mathf.Exp(-(6f + 10f * near) * dt) : 0f);
            if (at.y <= lies && going.y < 0f)
            {
                at.y = lies;
                bounces++;
                going = new Vector3(going.x * 0.5f, -going.y * 0.3f, going.z * 0.5f);
                spin *= 0.4f;
                if (bounces > 3 || going.y < 0.35f && Quaternion.Angle(thing.localRotation, end) < 4f) { down = true; thing.localRotation = end; }
            }
            thing.localPosition = at;
        }
    }
}
