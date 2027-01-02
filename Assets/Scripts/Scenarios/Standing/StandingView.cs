using System.Collections.Generic;
using Foresight;
using Standing.Sim;
using UnityEngine;

namespace Standing
{
    using Street = Standing.Sim.Street; // another game has one too

    /// <summary>
    /// What there is to see: the ruined street, the two in it, their clones, and all that flies, burns and smokes. The camera looks over
    /// their right shoulder, or through their scope. While kits are chosen it shows whoever chooses, with what they have picked.
    /// </summary>
    public sealed class StandingView : IPicture<Duel>
    {
        struct Was { public Vector3 At; public float Yaw, Pitch; }

        sealed class Clone { public StandingPose Pose; public Vector3 At; public bool Used; }

        static readonly int Now = Shader.PropertyToID("_StandingNow");
        const float Turn = Mathf.Rad2Deg;
        const int Fires = 3; // the first lamp of a fire
        static readonly Color Muzzle = new Color(1f, 0.434f, 0.117f), Blast = new Color(1f, 0.352f, 0.08f), Fire = new Color(1f, 0.195f, 0.023f);

        readonly Transform root;
        readonly StandingStreet street;
        readonly StandingPuffs puffs;
        readonly Mesh bolt, box;
        readonly Material clouds;
        readonly Transform sky;
        readonly StandingPose[] poses = new StandingPose[2];
        readonly List<Clone> clones = new List<Clone>();
        readonly Dictionary<string, List<Transform>> props = new Dictionary<string, List<Transform>>();
        readonly Dictionary<string, int> used = new Dictionary<string, int>();
        readonly List<Vector3> fires = new List<Vector3>();
        readonly float[] burns;
        readonly Vector4[] lamps = new Vector4[6], glows = new Vector4[6];
        readonly float[] flash = new float[2];
        readonly Was[] was = new Was[2];
        readonly Slip[] slip = new Slip[2];
        readonly Vector3[] at = new Vector3[2];
        readonly float[] lift = new float[2], height = new float[2];
        readonly bool[] stood = new bool[2];
        readonly int[] steps = new int[2];
        readonly List<Vector3> arc = new List<Vector3>();
        readonly List<(Vector3, Vector3)> ropes = new List<(Vector3, Vector3)>();
        readonly Soldier doll = new Soldier();
        readonly PlayerView whose;

        float clock, ash, boom, shake, punch, punchSpeed, high, side, back, open, roll, scoped, yaw, pitch;
        bool snap = true;

        internal Transform Root => root;
        public readonly Camera Camera;
        /// <summary>Whose eyes these are.</summary>
        public int Me { get; private set; }
        /// <summary>Looks through a scope: then the HUD draws the tube.</summary>
        public bool Scoped { get; private set; }
        /// <summary>Which way the camera looks, in degrees.</summary>
        public float Yaw => yaw;
        /// <summary>One of them has put a foot down, for the sounds.</summary>
        public readonly bool[] Stepped = new bool[2];
        /// <summary>What was last picked in the kit: 0 to 5 a gun, from 6 on a gadget.</summary>
        public int Shows;
        /// <summary>The intro, while it plays: then that says who is to be seen, and from where.</summary>
        internal StandingFilm Film;
        /// <summary>Looks from here to there instead, for the menu's picture (Tools/StandingPress).</summary>
        public (Vector3 From, Vector3 To, float Open)? Eye;

        public StandingView(Transform parent)
        {
            root = parent;
            Camera = Make.Cam(parent, "Street camera", new Color(0.54f, 0.5f, 0.45f));
            Camera.nearClipPlane = 0.06f; Camera.farClipPlane = 260f;
            var post = Camera.GetComponent<PostFx>(); // its shaders put light on film by themselves: this only adds glow, shade where things meet, and rays from the sun
            post.Set(0.45f, 0.78f, 0f, 1.06f, 0.16f);
            post.Occlusion = 0.65f; post.Grain = 0.35f; post.Shafts = 0.16f; post.ShaftsFrom = new Vector3(-0.62f, 0.3f, 0.52f);
            post.Dark = new Color(0.9f, 0.98f, 1.08f); post.Light = new Color(1.03f, 1f, 0.95f);
            whose = Camera.gameObject.AddComponent<PlayerView>();
            Make.Sun(parent, new Color(1f, 0.8f, 0.6f), 1f, Quaternion.LookRotation(new Vector3(31f, -24f, -26f)).eulerAngles);
            var smoke = StandingLook.Paint("StandingSmoke");
            street = new StandingStreet(parent, smoke);
            puffs = new StandingPuffs(parent, smoke);
            for (int i = 0; i < 2; i++) poses[i] = new StandingPose(parent, i);
            foreach (var l in Street.Looks) if (l.Kind == "fire") fires.Add(l.Spot);
            burns = new float[fires.Count];
            bolt = Stick();
            sky = StandingLook.Put(parent, "Sky", box = Box(), clouds = StandingLook.Paint("StandingSky"), false).transform;
        }

        public void Destroy()
        {
            street.Destroy(); puffs.Destroy(); Object.Destroy(bolt); Object.Destroy(box); Object.Destroy(clouds);
            foreach (var p in poses) p.Destroy();
            foreach (var c in clones) c.Pose.Destroy();
        }

        /// <param name="clean">Nothing smokes any more, and the walls are whole again.</param>
        public void Reset(Duel g, bool clean = true)
        {
            if (clean) puffs.Clear();
            for (int i = 0; i < 2; i++) { poses[i].Reset(); flash[i] = 0f; Stand(g, i); }
            boom = shake = punch = punchSpeed = scoped = 0f;
            snap = true;
            Before(g);
        }

        /// <summary>They are somewhere else all of a sudden.</summary>
        void Stand(Duel g, int i) { slip[i] = default; lift[i] = 0f; height[i] = g.P[i].At.y; stood[i] = false; steps[i] = Mathf.FloorToInt(g.P[i].Walked + 0.5f); }

        /// <summary>The intro goes on with another shot.</summary>
        internal void Cut(Duel g) { for (int i = 0; i < 2; i++) { poses[i].Cut(g.P[i].Aim, g.P[i].Fast); Stand(g, i); } }

        // ---------------------------------------------------------------- between two steps

        /// <summary>How it was a step ago.</summary>
        public void Before(Duel g) { for (int i = 0; i < 2; i++) was[i] = new Was { At = g.P[i].At, Yaw = g.P[i].Yaw, Pitch = g.P[i].Pitch }; }

        void IPicture<Duel>.Mark(Duel a, Duel b, float t) { for (int i = 0; i < 2; i++) slip[i].Mark(Vector3.Lerp(a.P[i].At, b.P[i].At, t)); }
        void IPicture<Duel>.Settle(Duel a, Duel b, float t) { for (int i = 0; i < 2; i++) slip[i].Settle(Vector3.Lerp(a.P[i].At, b.P[i].At, t), 4f); }
        void IPicture<Duel>.Fade(float left) { for (int i = 0; i < 2; i++) slip[i].Fade(left); }

        // ---------------------------------------------------------------- what happens

        static float Any => Random.value - 0.5f;
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public void Happen(Duel g, in Standing.Sim.Event e, Hands hands)
        {
            bool mine = e.Who == Me;
            switch (e.Kind)
            {
                case Ev.Count: Reset(g); break;
                case Ev.Shot: Shot(g, e, hands); break;
                case Ev.Crack: if (mine) shake = Mathf.Min(1.2f, shake + 0.22f * e.F + (e.N == (int)GunId.Sniper ? 0.5f : 0f)); break;
                case Ev.Hurt:
                    poses[e.Who].Hurt = 1f;
                    Blood(e.To, (e.To - e.At).normalized, (e.N & 4) != 0 ? 14 : 7);
                    if (mine) shake = Mathf.Min(1.4f, shake + 0.5f);
                    break;
                case Ev.Down: shake += 0.4f; break;
                case Ev.Thunk: if (e.N == 0) Dust(e.At, e.To, 1); break;
                case Ev.Flash: boom = 900f; lamps[2] = e.At + Vector3.up * 0.4f; break;
                case Ev.Frag: Explode(e.At); shake = Mathf.Min(2.4f, shake + Mathf.Max(0f, 2.4f - (g.P[Me].At - e.At).magnitude * 0.12f)); break;
                case Ev.Throw: poses[e.Who].Threw = 0.34f; break;
                case Ev.Hook: Dust(e.To, (e.At - e.To).normalized, 2); break;
                case Ev.Climb: case Ev.Vault: for (int i = 0; i < 3; i++) Skid(e.At + V(Any * 0.4f, e.Kind == Ev.Climb ? 0.1f : 0.6f, Any * 0.4f)); break;
                case Ev.Pop: Burst(e.At); break;
                case Ev.Broke: Burst(e.At - Vector3.up); break;
                case Ev.Block: Dust(e.At, Vector3.up * 0.4f, 1); if (mine) shake += 0.2f; break;
                case Ev.Punch: if (mine) shake += 0.35f; break;
                case Ev.Land:
                    if (mine) punchSpeed -= e.F > 9f ? 0.5f : 0.22f;
                    if (e.F > 9f) for (int i = 0; i < 4; i++) Skid(e.At);
                    break;
            }
        }

        void Shot(Duel g, in Standing.Sim.Event e, Hands hands)
        {
            Duel.Shot(e.N, out var id, out bool blank, out bool hit, out int shot);
            var gun = Rules.Guns[(int)id];
            bool mine = e.Who == Me && !blank;
            Vector3 way = (e.To - e.At).normalized, from = e.At + way * 0.7f;
            if (blank) { foreach (var c in clones) if (c.Used && (c.At - e.At).sqrMagnitude < 9f) { c.Pose.Fired = 0.9f; from = c.Pose.Muzzle; } }
            else { poses[e.Who].Fired = 0.9f; if ((poses[e.Who].Muzzle - g.P[e.Who].Eye).sqrMagnitude < 4f && !(mine && Scoped)) from = poses[e.Who].Muzzle; }
            if (mine)
            {
                hands?.Kick(gun.Kick);
                punchSpeed += gun.Kick * (Scoped ? 5f : 9f); shake = Mathf.Min(1f, shake + gun.Kick * 5f);
            }
            if (id == GunId.Crossbow) return; // the bolt flies by itself
            Blaze(e.Who, from, mine ? 13f : 17f, !(mine && Scoped));
            for (int i = 0; i < gun.Pellets; i++)
            {
                var d = gun.Pellets > 1 ? Duel.Stray(way, e.F, e.Who, shot, i) : way;
                float far = Street.Ray(e.At, d, gun.Pellets > 1 ? 80f : (e.To - e.At).magnitude + 0.15f, out var n, out var what);
                bool body = hit && gun.Pellets == 1;
                var to = body ? e.To : e.At + d * far;
                puffs.Tracer(from, to);
                if (body || what == null) continue;
                if (!blank) puffs.Hole(to, n, Random.Range(0.1f, 0.15f));
                Dust(to, n, id == GunId.Sniper ? 2 : 1);
            }
        }

        /// <summary>What comes out of a barrel.</summary>
        void Blaze(int who, Vector3 from, float bright, bool seen)
        {
            lamps[who] = from; flash[who] = bright;
            if (!seen) return;
            var star = StandingPuffs.New(from, Vector3.zero, V(1.5f, 0.62f, 0.15f), 0.055f, 0.34f, 0.62f, 1f); star.Kind = StandingPuffs.Star;
            puffs.Glow(star);
            puffs.Glow(StandingPuffs.New(from, Vector3.zero, V(2.2f, 1.4f, 0.6f), 0.05f, 0.1f, 0.2f, 0.9f)); puffs.Glow(StandingPuffs.New(from, Vector3.zero, V(0.4f, 0.14f, 0.03f), 0.08f, 0.6f, 1.1f, 0.5f));
            for (int i = 0; i < 3; i++) { var q = StandingPuffs.New(from, V(Any * 5f, Any * 4f + 1f, Any * 5f), V(3f, 1.4f, 0.4f), Random.Range(0.1f, 0.22f), 0.03f, 0.015f, 1f); q.Fall = 9f; puffs.Glow(q); }
            puffs.Smoke(StandingPuffs.New(from, V(Any, 0.5f, Any), V(0.33f, 0.31f, 0.29f), 0.7f, 0.12f, 0.9f, 0.2f));
        }

        // ---- what happens in the intro

        internal void FilmShot(int who, Vector3 to, Vector3 n)
        {
            var from = poses[who].Muzzle;
            poses[who].Fired = 0.9f;
            Blaze(who, from, who == Me ? 13f : 17f, true);
            puffs.Tracer(from, to, 0.11f);
            puffs.Hole(to, n, 0.12f);
            Dust(to, n, 2);
        }

        /// <summary>Earth that is thrown up where a bullet struck right in front of the camera.</summary>
        internal void FilmDust(Vector3 p, Vector3 n)
        {
            Dust(p, n, 1);
            for (int i = 0; i < 35; i++)
            {
                float v = 1f + Random.value * 4f;
                var q = StandingPuffs.New(p + V(Any * 0.3f, Any * 0.2f, Any * 0.2f), n * v + V(Any * 2.6f, Any, Any * 2.2f), i % 2 > 0 ? V(0.17f, 0.135f, 0.1f) : V(0.27f, 0.22f, 0.165f), Random.Range(0.5f, 1.6f), 0.08f, Random.Range(0.35f, 1.05f), 0.55f);
                q.Drag = 3.4f; q.Fall = 1.5f; q.Spin = Any;
                puffs.Smoke(q);
            }
        }

        /// <summary>Not a grenade but something much larger.</summary>
        internal void FilmShell(Vector3 p)
        {
            for (int k = 0; k < 3; k++) Explode(p + V(Any, k * 1.6f, Any), k == 0);
            for (int i = 0; i < 26; i++)
            {
                var q = StandingPuffs.New(V(p.x + Any * 1.5f, 0.5f, p.z + Any * 1.5f), V(Any * 3f, 5f + Random.value * 11f, Any * 3f), i % 2 > 0 ? V(0.1f, 0.085f, 0.07f) : V(0.24f, 0.2f, 0.155f), Random.Range(2.5f, 4.5f), 1f, 4.5f, 0.8f);
                q.Drag = 1.6f; q.Spin = Any;
                puffs.Smoke(q);
            }
        }

        /// <summary>The sun in somebody's scope.</summary>
        internal void FilmGlint(int who)
        {
            foreach (var (size, k, tall) in new[] { (0.62f, 1.2f, 1f), (0.16f, 5f, 1f), (2.6f, 1.6f, 0.035f) })
            {
                var q = StandingPuffs.New(poses[who].Sight, Vector3.zero, V(2.4f, 2f, 1.5f) * k, 0.45f, size * 0.5f, size, 0.8f);
                q.Fade = 0.1f; q.Turn = 0f; q.Tall = tall; q.Drag = 0f;
                puffs.Glow(q);
            }
        }

        /// <summary>Ash is falling already where the camera is all of a sudden.</summary>
        internal void FilmAsh(Vector3 c)
        {
            for (int i = 0; i < 70; i++)
            {
                var q = StandingPuffs.New(c + V(Any * 16f, Any * 7f, Any * 16f), V(0.5f + Any * 0.4f, -0.45f, -0.2f + Any * 0.4f), V(0.2f, 0.19f, 0.18f), 3.6f, 0.035f, 0.03f, 0.8f);
                q.Age = Random.value * 3f; q.Fade = 0.5f; q.Drag = 0f;
                puffs.Smoke(q);
            }
        }

        void Dust(Vector3 p, Vector3 n, int k)
        {
            var c = n.y > 0.5f ? V(0.26f, 0.21f, 0.16f) : V(0.4f, 0.36f, 0.31f);
            for (int i = 0; i < 3 * k; i++)
            {
                var q = StandingPuffs.New(p + n * 0.06f, V(n.x * 1.6f + Any, n.y * 1.8f + Random.value, n.z * 1.6f + Any), c, Random.Range(0.4f, 0.9f), 0.08f, 0.5f + Random.value * 0.5f * k, 0.6f);
                q.Drag = 3f;
                puffs.Smoke(q);
            }
            for (int i = 0; i < 4; i++)
            {
                var q = StandingPuffs.New(p, V(n.x * 3f + Any * 5f, n.y * 3f + Random.value * 3f, n.z * 3f + Any * 5f), V(2.4f, 1.3f, 0.5f), Random.Range(0.12f, 0.28f), 0.045f, 0.02f, 1f);
                q.Fall = 12f;
                puffs.Glow(q);
            }
        }

        void Blood(Vector3 p, Vector3 d, int many)
        {
            for (int i = 0; i < many; i++)
            {
                var q = StandingPuffs.New(p, V(d.x * 2f + Any * 2f, Random.value * 1.4f, d.z * 2f + Any * 2f), V(0.2f, 0.018f, 0.012f), Random.Range(0.3f, 0.6f), 0.05f, 0.28f, 0.75f);
                q.Fall = 3f; q.Drag = 2f;
                puffs.Smoke(q);
            }
        }

        void Explode(Vector3 p, bool burns = true)
        {
            boom = 200f; lamps[2] = p + Vector3.up * 1.4f;
            puffs.Glow(StandingPuffs.New(p + Vector3.up * 0.6f, Vector3.zero, V(0.7f, 0.3f, 0.08f), 0.16f, 3f, 7f, 0.6f)); // one flash
            for (int i = 0; i < 15; i++) // the ball of fire, which turns to soot
            {
                var q = StandingPuffs.New(p + V(Any * 1.1f, 0.4f + Random.value * 0.7f, Any * 1.1f), V(Any * 8f, 1.5f + Random.value * 5f, Any * 8f), V(Random.Range(0.85f, 1.25f), 0f, 0f), Random.Range(0.45f, 0.95f), 1f, 3.4f, 1f);
                q.Drag = 4f; q.Spin = Any * 2f; q.Power = 0.6f; q.Kind = StandingPuffs.Fire;
                puffs.Smoke(q);
            }
            for (int i = 0; i < 46; i++) { var q = StandingPuffs.New(p + V(0f, 0.2f, 0f), V(Any * 24f, 3f + Random.value * 12f, Any * 24f), V(3.4f, 1.4f, 0.35f), Random.Range(0.4f, 1.3f), 0.08f, 0.025f, 1f); q.Fall = 16f; q.Drag = 1.1f; puffs.Glow(q); }
            for (int i = 0; i < 16; i++) // dust that runs along the ground
            {
                float a = i * Mathf.PI / 8f + Any * 0.3f;
                var q = StandingPuffs.New(p + V(0f, 0.25f, 0f), V(Mathf.Cos(a) * 11f, 0.5f + Random.value * 0.6f, Mathf.Sin(a) * 11f), V(0.3f, 0.25f, 0.19f), Random.Range(0.9f, 1.7f), 0.6f, 2.4f, 0.5f);
                q.Drag = 3.6f; q.Spin = Any;
                puffs.Smoke(q);
            }
            for (int i = 0; i < 18; i++) // stones
            {
                var q = StandingPuffs.New(p + V(0f, 0.3f, 0f), V(Any * 13f, 5f + Random.value * 8f, Any * 13f), V(0.05f, 0.042f, 0.035f), Random.Range(0.8f, 1.4f), 0.12f, 0.1f, 1f);
                q.Fall = 18f; q.Drag = 0.2f; q.Power = 0.1f;
                puffs.Smoke(q);
            }
            for (int i = 0; i < 20; i++)
            {
                var q = StandingPuffs.New(p + V(Any, 0.4f, Any), V(Any * 8f, 1.5f + Random.value * 4.5f, Any * 8f), i % 3 > 0 ? V(0.09f, 0.08f, 0.07f) : V(0.27f, 0.22f, 0.17f), Random.Range(1.4f, 3.6f), 0.8f, 3.6f + Random.value * 2f, 0.75f);
                q.Drag = 2.4f; q.Spin = Any; q.Fade = 0.18f;
                puffs.Smoke(q);
            }
            if (burns) puffs.Hole(V(p.x, Mathf.Max(0f, p.y - 0.16f), p.z), Vector3.up, 3.6f, true);
        }

        void Burst(Vector3 p)
        {
            for (int i = 0; i < 14; i++) { var q = StandingPuffs.New(p + V(Any * 0.5f, Random.value * 1.7f, Any * 0.5f), V(Any * 2.4f, Random.value, Any * 2.4f), V(0.5f, 0.46f, 0.41f), Random.Range(0.6f, 1.2f), 0.3f, 1.3f, 0.7f); q.Drag = 3f; puffs.Smoke(q); }
        }

        void Skid(Vector3 p) { var q = StandingPuffs.New(p + V(0f, 0.1f, 0f), V(Any * 1.2f, 0.5f, Any * 1.2f), V(0.24f, 0.2f, 0.155f), 0.7f, 0.2f, 1.1f, 0.5f); q.Drag = 2f; puffs.Smoke(q); }

        // ---------------------------------------------------------------- a picture

        /// <param name="hands">Of whoever sits here, or null for somebody who only watches.</param>
        /// <param name="blend">How far from the last step to this one.</param>
        /// <param name="ready">It is about to begin, or has.</param>
        public void Draw(Duel g, Hands hands, float blend, bool ready, float dt)
        {
            Me = whose.Player = GameManager.LocalPlayer;
            clock += dt;
            bool choosing = g.Phase == Phase.Kit;
            for (int i = 0; i < 2; i++) Place(i, g.P[i], blend, dt);

            int hide = -1;
            if (Film != null) Film.Look(Camera);
            else if (choosing && ready && hands != null) { Showcase(hands, dt); hide = 1 - Me; }
            else if (choosing || !ready) Overlook();
            else hide = Shoot(g, hands, blend, dt);
            if (Eye is (Vector3 from, Vector3 to, float wide)) { Camera.fieldOfView = wide; Camera.transform.position = from; Camera.transform.rotation = Quaternion.LookRotation(to - from); }

            sky.position = Camera.transform.position;

            for (int i = 0; i < 2; i++)
            {
                var p = g.P[i];
                if (choosing && ready && hands != null && i == Me) poses[i].Draw(doll, doll.At, doll.Yaw, 0f, dt, clock);
                else if (hands != null && i == Me && !p.Dead && !choosing) poses[i].Draw(p, at[i], hands.Yaw, hands.Pitch, dt, clock);
                else poses[i].Draw(p, at[i], Mathf.LerpAngle(was[i].Yaw, p.Yaw, blend), Mathf.Lerp(was[i].Pitch, p.Pitch, blend), dt, clock);
                poses[i].Show(Film != null ? Film.Seen[i] : i != hide);
            }
            Film?.Happen();
            Clones(g, blend, dt);
            Things(g, blend);
            Aim(g, hands);
            Smoke(g, dt);
            Burn(dt);
            Light(dt);
            puffs.Draw(Camera.transform, dt, arc.Count > 1 ? arc : null, ropes);
        }

        /// <summary>Where their feet are now. A step up is taken softly.</summary>
        void Place(int i, Soldier p, float blend, float dt)
        {
            at[i] = Vector3.Lerp(was[i].At, p.At, blend) + slip[i].By;
            float d = at[i].y - height[i];
            if (p.Ground && stood[i] && p.Act == Act.None && Mathf.Abs(d) < 0.6f) lift[i] += d;
            height[i] = at[i].y; stood[i] = p.Ground;
            lift[i] = Mathf.Clamp(lift[i] * Mathf.Exp(-15f * dt), -0.6f, 0.6f);
            at[i].y -= lift[i];

            int n = Mathf.FloorToInt(p.Walked + 0.5f);
            Stepped[i] = n != steps[i] && p.Ground && p.Act == Act.None && !p.Dead && p.Flat.sqrMagnitude > 1f;
            steps[i] = n;
            if (Stepped[i] && p.Fast) Skid(at[i]);
            if ((p.Act == Act.Slide || p.Act == Act.Prone && p.Flat.sqrMagnitude > 1f) && Random.value < dt * 34f) Skid(at[i]);
        }

        // ---------------------------------------------------------------- the camera

        /// <summary>The whole street from above, before anything begins.</summary>
        void Overlook()
        {
            float t = clock * 0.05f;
            var from = V(2.6f + Mathf.Sin(t) * 2.2f, 8.2f, -27.2f + Mathf.Sin(t * 0.7f) * 1.5f);
            Camera.fieldOfView = 40f;
            Camera.transform.position = from;
            Camera.transform.rotation = Quaternion.LookRotation(V(-3f, 2.6f, 0f) - from);
            Scoped = false; snap = true;
        }

        /// <summary>Whoever chooses, beside the list, with what they have picked last in their hands.</summary>
        void Showcase(Hands hands, float dt)
        {
            Scoped = false; snap = true;
            var kit = hands.Kit;
            int gadget = Shows - 6, pouch = gadget == kit.A ? 0 : gadget == kit.B ? 1 : -1;
            if (gadget >= 0 && pouch < 0) gadget = -1;
            doll.Who = Me; doll.Kit = kit; doll.At = V(-1.6f, 0f, -15.5f); doll.Yaw = 28.6f;
            doll.Shield = gadget == (int)GadgetId.Shield;
            doll.Slot = doll.Shield || Shows >= 3 && Shows < 6 ? 1 : 0;
            for (int i = 0; i < 2; i++) doll.Pouch[i] = new Pouch { Kind = i == 0 ? kit.A : kit.B, Left = 1, Hp = 1f };
            doll.Healing = gadget == (int)GadgetId.Medkit ? pouch + 1 : 0;
            doll.Holding = gadget >= 0 && gadget <= (int)GadgetId.Hook ? pouch + 1 : 0;

            const float far = 3.5f, wide = 38f;
            float a = 0.05f + Mathf.Sin(clock * 0.16f) * 0.16f;
            var from = V(doll.At.x - Mathf.Sin(a) * far, 1.35f, doll.At.z + Mathf.Cos(a) * far);
            float broad = 1080f * Camera.aspect, share = Mathf.Clamp01(StandingHud.Broad(broad) / broad);
            Camera.fieldOfView = wide;
            Camera.transform.position = from;
            Camera.transform.rotation = Quaternion.AngleAxis(-Mathf.Atan(share * Mathf.Tan(wide * Mathf.Deg2Rad / 2f) * Camera.aspect) * Turn, Vector3.up) * Quaternion.LookRotation(V(doll.At.x, 1.02f, doll.At.z) - from);
        }

        static float Room(Vector3 o, Vector3 d, float l) => Mathf.Clamp(Street.Ray(o, d, l + 0.24f) - 0.24f, 0f, l);

        /// <summary>Over their shoulder, or through their scope. Returns who is not to be seen.</summary>
        int Shoot(Duel g, Hands hands, float blend, float dt)
        {
            var p = g.P[Me];
            float K(float r) => snap ? 1f : 1f - Mathf.Exp(-r * dt);
            float py = Mathf.LerpAngle(was[Me].Yaw, p.Yaw, blend), pp = Mathf.Lerp(was[Me].Pitch, p.Pitch, blend);
            if (p.Dead) // they look at who it was
            {
                var to = at[1 - Me] - at[Me];
                if (to.sqrMagnitude > 0.1f) yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(to.x, to.z) * Turn, K(2.2f));
                pitch = Mathf.Lerp(pitch, -7f, K(2f));
            }
            else if (hands != null) { yaw = hands.Yaw; pitch = hands.Pitch; }
            else { yaw = Mathf.LerpAngle(yaw, py, K(6f)); pitch = Mathf.Lerp(pitch, pp * 0.7f - 4.6f, K(5f)); }

            shake = Mathf.Max(0f, shake - dt * (2f + shake * 3f));
            for (float left = Mathf.Min(dt, 0.1f); left > 0f; left -= 0.016f) { float s = Mathf.Min(left, 0.016f); punchSpeed += (-punch * 190f - punchSpeed * 22f) * s; punch += punchSpeed * s; }

            bool aim = p.Aim && p.Slot < 2 && !p.Dead;
            scoped = aim && p.Gun.Scope && hands != null ? scoped + dt : 0f;
            Scoped = scoped > 0.17f;
            Vector3 d = Soldier.Look(yaw, pitch), right = V(Mathf.Cos(yaw / Turn), 0f, -Mathf.Sin(yaw / Turn));
            high = Mathf.Lerp(high, p.Dead ? 0.7f : 0.35f + 0.7f * p.Tall, K(p.Dead ? 11f : 24f));
            var o = at[Me] + Vector3.up * high;
            float want = aim ? 54f : 72f + Mathf.Clamp(p.Flat.magnitude - 6f, 0f, 7f) * 1.5f;
            var place = o;
            if (Scoped)
            {
                place = at[Me] + (p.Eye - p.At) + d * 0.15f;
                open = 14f;
            }
            else
            {
                float s = p.Dead ? 0f : Room(o, right, 0.55f);
                side = Mathf.Lerp(side, s, K(s < side ? 30f : 8f));
                var e = o + right * side + Vector3.up * 0.1f;
                float l = p.Dead ? 4.4f : aim ? 1.55f : 2.75f;
                if (p.Act == Act.Slide || p.Act == Act.Dive) l += 0.25f;
                float free = Room(e, -d, l);
                for (int q = -1; q < 2; q += 2) free = Mathf.Min(free, Room(e + right * (0.2f * q), -d, l) + 0.05f);
                back = Mathf.Min(Mathf.Lerp(back, free, K(free < back ? 28f : 7f)), free + 0.35f);
                place = e - d * back;
                place.y = Mathf.Max(0.22f, place.y);
                open = open < 40f ? 60f : Mathf.Lerp(open, want, K(12f));
            }
            roll = Mathf.Lerp(roll, p.Act == Act.Slide ? 0.05f : -Vector3.Dot(p.Speed, right) * 0.0022f, K(8f));
            snap = false;

            float loose = shake * shake * 0.02f * (Scoped ? 0.25f : 1f);
            Camera.fieldOfView = open;
            Camera.transform.position = place;
            Camera.transform.rotation = Quaternion.Euler(-pitch - (punch * 0.03f + Hands.Noise(clock * 3.1f, 9f) * loose) * Turn, yaw + Hands.Noise(clock * 3.3f, 3f) * loose * Turn, (roll + Hands.Noise(clock * 2.7f, 7f) * loose * 0.8f) * Turn);
            return Scoped || !p.Dead && back < 0.75f ? Me : -1;
        }

        // ---------------------------------------------------------------- what else there is

        void Clones(Duel g, float blend, float dt)
        {
            foreach (var c in clones) c.Used = false;
            for (int i = 0; i < 2; i++)
            {
                int n = 0;
                foreach (var d in g.Decoys)
                {
                    if (d.Who != i) continue;
                    var c = Get(i, n++);
                    var where = d.At - d.Speed * (Rules.Frame * (1f - blend));
                    if (!c.Pose.Seen || (where - c.At).sqrMagnitude > 2f) c.Pose.Reset();
                    c.Used = true; c.At = where;
                    c.Pose.Draw(d, where, d.Yaw, d.Pitch, dt, clock);
                }
            }
            foreach (var c in clones) c.Pose.Show(c.Used);
        }

        Clone Get(int who, int n)
        {
            foreach (var c in clones) if (c.Pose.Who == who && n-- == 0) return c;
            var made = new Clone { Pose = new StandingPose(root, who) };
            clones.Add(made);
            return made;
        }

        Transform Prop(string name)
        {
            if (!props.TryGetValue(name, out var all)) props[name] = all = new List<Transform>();
            used.TryGetValue(name, out int n);
            used[name] = n + 1;
            if (n == all.Count) all.Add(name == "bolt" ? StandingLook.Put(root, name, bolt, StandingLook.Material(4, false)).transform : StandingLook.Thing(name, root));
            all[n].gameObject.SetActive(true);
            return all[n];
        }

        void Things(Duel g, float blend)
        {
            used.Clear();
            float ago = Rules.Frame * (1f - blend);
            foreach (var l in g.Lobs)
            {
                var t = Prop(StandingPose.Gadgets[l.Kind] ?? "frag");
                t.position = l.At - l.Speed * ago;
                t.rotation = Quaternion.Euler(l.Age * 9f * Turn, l.Age * 4f * Turn, 0f);
            }
            foreach (var b in g.Bolts)
            {
                var t = Prop("bolt");
                t.position = b.Stuck ? b.At : b.At - b.Speed * ago;
                if (b.Speed.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(b.Speed);
            }
            ropes.Clear();
            for (int i = 0; i < 2; i++)
            {
                var p = g.P[i];
                if (p.Act != Act.Hook || p.Dead) continue;
                Vector3 a = poses[i].Hand, b = Vector3.Lerp(a, p.To, p.ActFor / 0.12f + 0.01f);
                ropes.Add((a, b));
                var t = Prop("hook");
                t.position = b;
                t.rotation = Quaternion.LookRotation(p.To - a);
            }
            foreach (var p in props) { used.TryGetValue(p.Key, out int n); for (int i = n; i < p.Value.Count; i++) p.Value[i].gameObject.SetActive(false); }
        }

        /// <summary>Where the grenade in their hand would go.</summary>
        void Aim(Duel g, Hands hands)
        {
            arc.Clear();
            var p = g.P[Me];
            if (hands == null || p.Holding == 0 || p.Dead || g.Phase != Phase.Live) return;
            var l = Duel.Thrown(p, p.Pouch[p.Holding - 1].Kind);
            l.At += at[Me] - p.At;
            for (int i = 0; i < 150; i++)
            {
                float hit = Duel.Fly(ref l, Rules.Frame);
                if (i % 4 == 3) arc.Add(l.At);
                if (hit > 1f) break;
            }
            arc.Add(l.At);
        }

        void Smoke(Duel g, float dt)
        {
            foreach (var s in g.Smokes)
            {
                float many = dt * (s.Age < 1f ? 46f : 16f);
                for (int n = (int)many + (Random.value < many % 1f ? 1 : 0); n > 0; n--)
                {
                    float a = Random.value * 6.28f, r = Mathf.Sqrt(Random.value) * 2.5f * Mathf.Min(1f, s.Age * 1.6f + 0.1f), x = Mathf.Cos(a), z = Mathf.Sin(a);
                    var q = StandingPuffs.New(V(s.At.x + x * r, s.At.y + 0.3f + Random.value * 2.5f * Mathf.Min(1f, s.Age + 0.3f), s.At.z + z * r), V(x * 0.25f, 0.16f, z * 0.25f), V(0.5f, 0.48f, 0.45f), Mathf.Clamp(Rules.Smoke + 0.8f - s.Age, 0.5f, 2.6f), 1.4f, 3f, 0.95f);
                    q.Fade = 0.35f; q.Drag = 0.6f; q.Spin = Any * 0.5f; q.Power = 0.7f;
                    puffs.Smoke(q);
                }
            }
        }

        /// <summary>The fires in the street, and ash everywhere.</summary>
        void Burn(float dt)
        {
            for (int i = 0; i < fires.Count; i++)
            {
                if ((burns[i] -= dt) > 0f) continue;
                burns[i] = 0.075f;
                var f = fires[i];
                var q = StandingPuffs.New(f + V(Any * 0.75f, 0.1f, Any * 0.75f), V(0.25f, 1.3f + Random.value * 0.9f, 0f), V(Random.Range(0.9f, 1.25f), 0f, 0f), Random.Range(0.5f, 0.9f), 0.75f, 0.3f, 0.8f);
                q.Tall = 1.7f; q.Drag = 0.4f; q.Turn = Any * 0.5f; q.Fade = 0.1f; q.Power = 0.8f; q.Kind = StandingPuffs.Fire;
                puffs.Smoke(q);
                if (Random.value < 0.32f)
                {
                    q = StandingPuffs.New(f + V(Any * 0.4f, 0.9f, Any * 0.4f), V(Random.Range(0.5f, 0.9f), Random.Range(1.5f, 2.1f), -0.15f), V(0.065f, 0.058f, 0.052f), 4.6f, 0.5f, 3.6f, 0.5f);
                    q.Fade = 0.4f; q.Drag = 0.12f; q.Spin = Any * 0.6f;
                    puffs.Smoke(q);
                }
                if (Random.value < 0.13f)
                {
                    q = StandingPuffs.New(f + Vector3.up * 0.6f, V(Any * 1.6f + 0.5f, Random.Range(2f, 3.5f), Any * 1.6f), V(2.6f, 1f, 0.25f), 1.6f, 0.045f, 0.02f, 1f);
                    q.Drag = 0.3f;
                    puffs.Glow(q);
                }
            }
            var c = Camera.transform.position;
            for (ash += Mathf.Min(dt, 0.2f); ash > 0.045f; ash -= 0.045f)
            {
                var q = StandingPuffs.New(c + V(Any * 18f, 2f + Any * 5f, Any * 18f), V(0.5f + Any * 0.4f, -0.45f, -0.2f + Any * 0.4f), V(0.2f, 0.19f, 0.18f), 3.6f, 0.035f, 0.03f, 0.8f);
                q.Fade = 0.5f; q.Drag = 0f;
                puffs.Smoke(q);
            }
        }

        void Light(float dt)
        {
            void Lamp(int i, Vector3 where, float far, Color c, float much) { lamps[i] = new Vector4(where.x, where.y, where.z, 1f / far); glows[i] = c * much; }
            for (int i = 0; i < 2; i++) { flash[i] *= Mathf.Exp(-32f * dt); Lamp(i, lamps[i], 16f, Muzzle, flash[i]); }
            boom *= Mathf.Exp(-9f * dt);
            Lamp(2, lamps[2], 34f, Blast, boom);
            for (int i = 0; i < 2; i++)
                if (i * 2 < fires.Count) Lamp(Fires + i, fires[i * 2] + Vector3.up, 13f, Fire, 13f + 3f * Mathf.Sin(clock * 17f + fires[i * 2].x) + 2f * Mathf.Sin(clock * 31f));
            Shader.SetGlobalVector(Now, new Vector4(clock, Film != null ? Film.Bright - 1f : 0f, 0f, 0f));
            Shader.SetGlobalVectorArray("_StandingLamps", lamps);
            Shader.SetGlobalVectorArray("_StandingGlows", glows);
        }

        /// <summary>What the sky is painted on. It goes along with the camera.</summary>
        static Mesh Box()
        {
            const float far = 100f;
            var at = new Vector3[8];
            for (int i = 0; i < 8; i++) at[i] = V(i % 2 < 1 ? -far : far, i / 2 % 2 < 1 ? -far : far, i < 4 ? -far : far);
            var m = new Mesh { name = "Sky", hideFlags = HideFlags.DontSave };
            m.SetVertices(at); m.SetTriangles(new[] { 0, 1, 3, 0, 3, 2, 4, 5, 7, 4, 7, 6, 0, 1, 5, 0, 5, 4, 2, 3, 7, 2, 7, 6, 0, 2, 6, 0, 6, 4, 1, 3, 7, 1, 7, 5 }, 0); m.RecalculateBounds();
            return m;
        }

        /// <summary>A bolt for the crossbow: half a metre long, its tip forward.</summary>
        static Mesh Stick()
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color32>(); var uv = new List<Vector4>(); var t = new List<int>();
            for (int k = 0; k < 4; k++)
            {
                float a = k * Mathf.PI / 2f, b = a + Mathf.PI / 2f;
                Vector3 p = V(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.014f, q = V(Mathf.Cos(b), Mathf.Sin(b), 0f) * 0.014f, along = Vector3.forward * 0.25f;
                int i = v.Count;
                v.Add(p - along); v.Add(q - along); v.Add(q + along); v.Add(p + along);
                for (int j = 0; j < 4; j++) { n.Add((p + q).normalized); c.Add(j < 2 ? new Color32(200, 190, 170, 255) : new Color32(138, 106, 58, 255)); uv.Add(new Vector4(j % 3 > 0 ? 0.1f : 0f, j > 1 ? 0.5f : 0f, 0f, 0f)); }
                t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
            }
            var m = new Mesh { name = "Bolt", hideFlags = HideFlags.DontSave };
            m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }
    }
}
