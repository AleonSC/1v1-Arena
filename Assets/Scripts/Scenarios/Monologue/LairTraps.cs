using Lair.Sim;
using Robbery;
using UnityEngine;

namespace Lair
{
    /// <summary>Everything in the building that is out to get somebody: presses, trapdoors, lasers, lids, doors and one shark.</summary>
    public sealed class LairTraps
    {
        sealed class One
        {
            public Trap Kind;
            public float At, Floor;
            public Transform A, B, PoleA, PoleB;
            public Renderer Beam, HaloA, HaloB;
            public float Height, Open;
        }

        const float Ceiling = Plan.High, Parked = 3.55f, BeamZ = 0.42f;
        readonly Transform root;
        readonly One[] all = new One[Plan.Traps];
        readonly HeistModel shark;
        readonly Transform sharkJaw, sharkTail;
        readonly Transform[] sirens = new Transform[Plan.Floors * 2];
        float swim;

        public Vector3 SharkAt { get; private set; }

        public LairTraps(Transform root)
        {
            this.root = root;
            for (int i = 0; i < all.Length; i++)
            {
                var t = all[i] = new One { Kind = Plan.Kind(i), At = Plan.At(i), Floor = i / Plan.PerFloor * Plan.Pitch, Height = 1f };
                Transform Put(string name, float x, float y, float z, float yaw = 0f)
                {
                    var m = LairLook.Add(name, root, new Vector3(x, t.Floor + y, z), yaw);
                    LairLook.Char(m, 0f, 0.35f);
                    return m.Root;
                }
                switch (t.Kind)
                {
                    case Trap.Press: t.A = Put("Press", t.At, Parked, 0f); t.B = Put("PressRod", t.At, Parked, 0f); break;
                    case Trap.Trapdoor: t.A = Put("Hatch", t.At - Plan.Hatch / 2f, 0f, 0f); t.B = Put("Hatch", t.At + Plan.Hatch / 2f, 0f, 0f, 180f); break;
                    case Trap.Sharks: t.A = Put("SharkLid", t.At, 0f, 0f); t.B = Put("SharkLid", t.At, 0f, 0f, 180f); break;
                    case Trap.Henchmen: t.A = Put("Door", t.At, 0f, Plan.Back + 0.06f); break;
                    case Trap.Laser:
                        t.PoleA = Put("LaserPole", t.At - Plan.Reach, 0f, BeamZ); t.PoleB = Put("LaserPole", t.At + Plan.Reach, 0f, BeamZ);
                        t.A = Put("LaserHead", t.At - Plan.Reach, Ceiling, BeamZ); t.B = Put("LaserHead", t.At + Plan.Reach, Ceiling, BeamZ, 180f);
                        t.Beam = LairLook.Beam(root, new Color(1f, 0.09f, 0.05f));
                        t.HaloA = LairLook.Halo(root, new Color(1f, 0.12f, 0.06f), 0.8f); t.HaloB = LairLook.Halo(root, new Color(1f, 0.12f, 0.06f), 0.8f);
                        break;
                }
            }
            shark = LairLook.Add("Shark", root);
            LairLook.Char(shark, 0f, 0.8f);
            sharkJaw = shark.Joint("Jaw", new Vector3(0f, -0.17f, 0.35f));
            sharkTail = shark.Joint("Tail", new Vector3(0f, 0f, -0.75f));
            for (int i = 0; i < sirens.Length; i++) sirens[i] = LairLook.Add("Siren", root, new Vector3(i % 2 == 0 ? -3.5f : 3.5f, i / 2 * Plan.Pitch + Ceiling, 1.2f)).Root;
        }

        static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
        /// <summary>0 to 1 and a bit of bouncing once there.</summary>
        static float Drop(float t) => t < 1f ? t * t : 1f - 0.06f * Mathf.Abs(Mathf.Sin((t - 1f) * 5f)) * Mathf.Exp(-(t - 1f) * 1.5f);

        public void Update(LairState s, float dt)
        {
            for (int i = 0; i < all.Length; i++)
            {
                var t = all[i];
                var now = s.Traps[i];
                float warn = Rules.Warn(t.Kind), strike = Rules.Strike(t.Kind), since = now.Since;
                bool warns = now.Phase == Phase.Warn, strikes = now.Phase == Phase.Strike;
                switch (t.Kind)
                {
                    case Trap.Press:
                    {
                        const float fall = 0.09f;
                        float y = Parked;
                        if (warns) y = since < warn - fall ? Parked - 0.14f * Smooth(since / 0.12f) + 0.02f * Mathf.Sin(since * 90f) : Mathf.Lerp(Parked - 0.14f, 0.03f, (since - warn + fall) / fall);
                        else if (strikes) y = 0.03f;
                        else if (now.Phase == Phase.Rest) y = Mathf.Lerp(0.03f, Parked, Smooth(since / 1.5f));
                        t.A.localPosition = t.B.localPosition = new Vector3(t.At, t.Floor + y, 0f);
                        t.B.localScale = new Vector3(1f, Mathf.Max(0.05f, Ceiling + 0.1f - y - 0.7f), 1f); // the rods end in the ceiling
                        t.B.localPosition += Vector3.up * 0.7f;
                        break;
                    }
                    case Trap.Trapdoor:
                    {
                        float open = strikes ? since < strike - 0.3f ? Drop(since / 0.13f) : 1f - Smooth((since - strike + 0.3f) / 0.3f) : 0f, shake = warns ? 2.2f * Mathf.Sin(since * 75f) : 0f;
                        t.A.localRotation = Quaternion.Euler(0f, 0f, -86f * open - Mathf.Abs(shake));
                        t.B.localRotation = Quaternion.Euler(0f, 180f, 0f) * Quaternion.Euler(0f, 0f, -86f * open - Mathf.Abs(shake * 0.7f));
                        break;
                    }
                    case Trap.Sharks:
                    {
                        float want = strikes && since < strike - 0.45f ? 1f : warns ? 0.05f + 0.02f * Mathf.Sin(since * 60f) : 0f;
                        t.Open = Mathf.MoveTowards(t.Open, want, dt * (want > t.Open ? 6f : 2.4f));
                        float y = t.Floor - 0.03f * Mathf.Clamp01(t.Open * 20f), x = (Plan.Sharks * 0.5f - 0.1f) * Smooth(t.Open);
                        t.A.localPosition = new Vector3(t.At - x, y, 0f);
                        t.B.localPosition = new Vector3(t.At + x, y, 0f);
                        break;
                    }
                    case Trap.Henchmen:
                        t.Open = Mathf.MoveTowards(t.Open, warns || strikes && since < 1.1f ? 1f : 0f, dt * (warns ? 5f : 2f));
                        t.A.localPosition = new Vector3(t.At, t.Floor + 2.5f * Smooth(t.Open), Plan.Back + 0.06f);
                        break;
                    default: Laser(t, now, warn, strike, dt); break;
                }
            }
            Shark(s, dt);
        }

        void Laser(One t, TrapState now, float warn, float strike, float dt)
        {
            bool on = now.Phase == Phase.Warn || now.Phase == Phase.Strike;
            float want = on ? now.High ? Plan.HighBeam : Plan.LowBeam : Ceiling - 0.25f, from = Ceiling - 0.25f;
            t.Height = on ? Mathf.Lerp(from, want, now.Phase == Phase.Strike ? 1f : Smooth(now.Since / 0.2f)) : Mathf.MoveTowards(t.Height, want, dt * 5f);
            Vector3 a = new Vector3(t.At - Plan.Reach, t.Floor + t.Height, BeamZ), b = new Vector3(t.At + Plan.Reach, a.y, BeamZ);
            t.A.localPosition = a; t.B.localPosition = b;
            t.PoleA.localPosition = a; t.PoleB.localPosition = b;
            t.PoleA.localScale = t.PoleB.localScale = new Vector3(1f, Mathf.Max(0.05f, Ceiling + 0.05f - t.Height), 1f);
            float power = 0f, wide = 0.05f;
            if (now.Phase == Phase.Warn && now.Since > 0.18f) { power = 0.45f + 0.25f * Mathf.Sin(now.Since * 60f); wide = 0.05f + 0.05f * now.Since / warn; } // a thin line first
            else if (now.Phase == Phase.Strike) { power = 1.5f * (1f - Smooth((now.Since - strike + 0.1f) / 0.1f)); wide = 0.34f; }
            LairLook.Shine(t.Beam, power);
            if (power > 0f) LairLook.Stretch(t.Beam, a + Vector3.right * 0.2f, b - Vector3.right * 0.2f, wide);
            float halo = on ? now.Phase == Phase.Strike ? 1f : now.Since / warn * 0.8f : 0f;
            Halo(t.HaloA, a + new Vector3(0.22f, 0f, -0.05f), halo); Halo(t.HaloB, b + new Vector3(-0.22f, 0f, -0.05f), halo);
        }

        static void Halo(Renderer r, Vector3 at, float strength)
        {
            LairLook.Shine(r, strength);
            if (strength <= 0f) return;
            r.transform.localPosition = at;
            r.transform.localScale = Vector3.one * (0.5f + 0.7f * strength);
        }

        void Shark(LairState s, float dt)
        {
            const float round = 0.75f;
            swim += dt;
            var h = s.Hero;
            int tank = 1; // it has only one
            float open = s.Traps[tank].Phase == Phase.Strike ? 1f : 0f;
            float a = swim * round;
            // Round and round, and when the lid opens in circles right under it.
            float wide = Mathf.Lerp(4.6f, 1.5f, all[tank].Open), deep = Mathf.Lerp(-2.3f, -1.28f, all[tank].Open);
            var at = new Vector3(Mathf.Cos(a) * wide, deep + 0.12f * Mathf.Sin(swim * 1.7f), 0.85f + Mathf.Sin(a) * 1.0f);
            var way = new Vector3(-Mathf.Sin(a) * wide, 0f, Mathf.Cos(a) * 1.0f);
            float bite = open * (0.5f + 0.5f * Mathf.Sin(swim * 14f));
            if (h.Doing == Doing.Thrown && h.Since < 1.15f)
            {
                // Out of the water with him on its nose.
                float t = h.Since / 1.15f, up = 4f * t * (1f - t);
                at = new Vector3(h.From - 0.2f * t, -1.9f + 3.3f * up, 0.1f);
                way = new Vector3(-0.35f, Mathf.Cos(t * Mathf.PI) * 1.4f, -0.15f);
                bite = t < 0.4f ? 1f : 0.3f;
            }
            shark.Root.localPosition = at;
            shark.Root.localRotation = Quaternion.LookRotation(way) * Quaternion.Euler(0f, Mathf.Sin(swim * 5f) * 5f, 0f);
            sharkTail.localRotation = Quaternion.Euler(0f, Mathf.Sin(swim * 5f - 1.2f) * 26f, 0f);
            sharkJaw.localRotation = Quaternion.Euler(8f + 26f * bite, 0f, 0f);
            SharkAt = at;
        }

        /// <summary>The lamps in the lasers and sirens, for whoever is looking.</summary>
        public void Face(Quaternion camera)
        {
            foreach (var t in all) if (t.Kind == Trap.Laser) { t.HaloA.transform.rotation = camera; t.HaloB.transform.rotation = camera; }
        }

        // ---------------------------------------------------------------- what one sees of it happening

        public void Struck(Trap kind, float x, int floor)
        {
            var at = root.position + new Vector3(x, floor * Plan.Pitch, 0f);
            switch (kind)
            {
                case Trap.Press:
                    for (int i = 0; i < 14; i++)
                    {
                        float side = i % 2 == 0 ? -1f : 1f;
                        Fx.Smoke(root, at + new Vector3(side * 1.05f, 0.1f, Random.Range(-1f, 1f)), new Color(0.62f, 0.58f, 0.54f, 0.32f), 0.25f, 1.1f, 0.7f, new Vector3(side * Random.Range(1.5f, 3.5f), Random.Range(0.2f, 0.9f), Random.Range(-1f, 0.2f)), 3f);
                    }
                    Fx.Sparks(root, at + new Vector3(-1f, 0.1f, -0.8f), new Color(1f, 0.75f, 0.35f), 7, 5f, 0.07f); Fx.Sparks(root, at + new Vector3(1f, 0.1f, -0.8f), new Color(1f, 0.75f, 0.35f), 7, 5f, 0.07f);
                    break;
                case Trap.Trapdoor:
                    for (int i = 0; i < 6; i++) Fx.Smoke(root, at + new Vector3(Random.Range(-1f, 1f), -0.2f, Random.Range(-1f, 1f)), new Color(0.6f, 0.58f, 0.55f, 0.25f), 0.2f, 0.9f, 0.6f, new Vector3(0f, -1.5f, 0f));
                    break;
                case Trap.Laser: Fx.Flash(root, at + new Vector3(0f, 1f, -0.4f), new Color(1f, 0.12f, 0.06f), 8f, 2.6f, 0.35f); break;
                case Trap.Sharks: Splash(at + Vector3.down * 0.9f, 0.7f); break;
            }
        }

        public void Splash(Vector3 at, float big)
        {
            for (int i = 0; i < 26; i++)
            {
                var v = new Vector3(Random.Range(-1.4f, 1.4f), Random.Range(2.5f, 6.5f), Random.Range(-1.2f, 0.6f)) * big;
                Fx.Ember(root, at + new Vector3(v.x * 0.5f, 0f, v.z * 0.5f), new Color(0.72f, 0.95f, 1f, 0.8f), Random.Range(0.08f, 0.22f) * big, 0.8f, v, 11f);
            }
            for (int i = 0; i < 5; i++) Fx.Smoke(root, at + Random.insideUnitSphere * 0.5f, new Color(0.8f, 0.95f, 1f, 0.28f), 0.3f, 1.5f * big, 0.7f, Vector3.up * Random.Range(1f, 2.6f) * big, 2f);
        }
    }
}
