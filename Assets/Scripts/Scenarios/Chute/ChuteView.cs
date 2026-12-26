using Chute.Sim;
using Den;
using Den.Sim;
using UnityEngine;
using Doing = Chute.Sim.Doing;

namespace Chute
{
    /// <summary>
    /// Everything on screen, drawn from a ChuteState: the plane, the drop, the parachute that opens, and the field where the other one
    /// ends up. It's the same for the host, the joiner, and two players at one screen.
    /// </summary>
    public sealed class ChuteView
    {
        /// <summary>Seconds in the field before the result comes up.</summary>
        public const float Watch = 3.9f;
        /// <summary>The cut between the sky and the field, on either side of it.</summary>
        public const float Cut = 0.22f;
        const float Down = 2.7f; // when the winner has both feet on the ground
        static readonly Vector3 Home = new Vector3(2.55f, 0f, -1.5f);

        /// <summary>One player's camera, and what it does all the time.</summary>
        sealed class Eye
        {
            public Camera Cam;
            public PostFx Post;
            public ChuteEyes Light;
            public float Pitch = 40f, Far = 4.4f, Wide = 62f, Low = 0.75f, Kick;
            public Vector3 At, Look;
        }

        /// <summary>One player, and the air round them: what flies off them goes along with it.</summary>
        sealed class Body
        {
            public DenKid Kid;
            public Transform Air;
            public float Heading, Grin, Hurt;
            public Quaternion Lies = Quaternion.identity;
        }

        readonly Transform root, plane, field, pack, packAir, canopy;
        readonly Transform[] hay = new Transform[2];
        readonly Eye[] eyes = new Eye[2];
        readonly Body[] bodies = new Body[2];
        readonly Renderer[] buckles = new Renderer[Rules.Buckles];
        readonly System.Collections.Generic.List<Renderer> cloth = new System.Collections.Generic.List<Renderer>(), gold = new System.Collections.Generic.List<Renderer>(), go = new System.Collections.Generic.List<Renderer>(), stop = new System.Collections.Generic.List<Renderer>();
        readonly Renderer ring;
        readonly Mesh ringMesh;
        readonly ChuteAir air;
        readonly ChuteProps props;
        readonly ChuteHud hud;
        readonly ChuteAudio audio;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        int heard = -1;
        float time, packShine;
        bool started, splat;

        public ChuteView(Transform parent)
        {
            root = new GameObject("The drop").transform;
            root.SetParent(parent, false);
            Make.Atmosphere(new Color(0.62f, 0.72f, 0.88f), new Color(0.55f, 0.62f, 0.66f), new Color(0.38f, 0.42f, 0.34f), Color.black, 0f);
            DenLook.Prepare();
            air = new ChuteAir(root);
            var sun = Make.Sun(root, Color.white, 1f, Quaternion.LookRotation(-ChuteLook.Sun).eulerAngles); // the light itself is in the shaders: this one is there for its shadows
            sun.shadowStrength = 1f;
            sun.shadowBias = 0.03f;
            sun.shadowNormalBias = 0.3f;

            plane = ChuteLook.Put("Plane", root, (r, part) => { if (part == "Go") go.Add(r); if (part == "Stop") stop.Add(r); });
            field = new GameObject("Field").transform;
            field.SetParent(root, false);
            ChuteLook.Put("Field", field).localRotation = Quaternion.Euler(0f, 180f, 0f);
            for (int i = 0; i < 2; i++) hay[i] = ChuteLook.Put("Hay", field);
            field.gameObject.SetActive(false);

            pack = ChuteLook.Put("Pack", root, (r, part) =>
            {
                if (part.StartsWith("Buckle")) buckles[part[6] - '0'] = r; else gold.Add(r);
            });
            packAir = new GameObject("Round it").transform;
            packAir.SetParent(root, false);
            ringMesh = Ring();
            var glow = ChuteLook.New("ring", "ChuteMark");
            glow.SetColor("_Tint", new Color(1f, 0.80f, 0.30f, 1f));
            ring = ChuteLook.Mesh("Ring", packAir, ringMesh, glow);
            canopy = ChuteLook.Put("Canopy", root, (r, part) => { if (part == "Canopy") cloth.Add(r); });
            canopy.gameObject.SetActive(false);
            props = new ChuteProps(root);

            for (int p = 0; p < 2; p++)
            {
                var b = bodies[p] = new Body { Kid = new DenKid(root, "Player " + (p + 1)), Air = new GameObject("Air " + (p + 1)).transform, Heading = 180f };
                b.Air.SetParent(root, false);
                var wear = GameManager.Dressed(p);
                wear[Wear.Back] = 0; // there's only one thing to wear there today
                b.Kid.Dress(wear);

                var e = eyes[p] = new Eye { Cam = Make.Cam(root, "Eyes " + (p + 1), ChuteLook.Sky) };
                e.Cam.gameObject.AddComponent<PlayerView>().Player = p;
                e.Light = e.Cam.gameObject.AddComponent<ChuteEyes>();
                e.Cam.nearClipPlane = 0.12f;
                e.Cam.farClipPlane = 2600f;
                e.Post = e.Cam.GetComponent<PostFx>();
                e.Post.Set(0.45f, 0.92f, 0.24f, 1.14f, 0.18f);
                e.Post.Occlusion = 0.35f;
            }
            audio = new ChuteAudio(root.gameObject);
            hud = new ChuteHud(Seen);
        }

        public void Destroy()
        {
            air.Destroy();
            Object.Destroy(ringMesh);
            if (root != null) Object.Destroy(root.gameObject);
        }

        public void DrawHud(ChuteState s) => hud.Draw(s);

        /// <summary>Where on a player's part of the screen a spot is, from 0 to 1, y down. False if it's behind them.</summary>
        bool Seen(int player, Vector3 at, out Vector2 where)
        {
            var q = eyes[player].Cam.WorldToViewportPoint(at);
            where = new Vector2(q.x, 1f - q.y);
            return q.z > 0f;
        }

        /// <summary>A flat ring, brightest in the middle of its band.</summary>
        static Mesh Ring()
        {
            const int around = 48;
            var points = new Vector3[(around + 1) * 3];
            var uv = new Vector2[points.Length];
            var colors = new Color[points.Length];
            var faces = new int[around * 12];
            for (int i = 0; i <= around; i++)
                for (int k = 0; k < 3; k++)
                {
                    float a = i * Mathf.PI * 2f / around;
                    points[i * 3 + k] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (0.90f + 0.10f * k);
                    uv[i * 3 + k] = new Vector2(k - 1f, 0f);
                    colors[i * 3 + k] = Color.white;
                }
            for (int i = 0, f = 0; i < around; i++)
                for (int k = 0; k < 2; k++)
                {
                    int n = i * 3 + k;
                    faces[f++] = n; faces[f++] = n + 1; faces[f++] = n + 3;
                    faces[f++] = n + 1; faces[f++] = n + 4; faces[f++] = n + 3;
                }
            return new Mesh { name = "Ring", vertices = points, uv = uv, colors = colors, triangles = faces };
        }

        // ---------------------------------------------------------------- every frame

        public void Update(ChuteState s, float dt)
        {
            time += dt;
            while (heard < s.MomentCount)
            {
                if (heard < 0) { heard = s.Phase == Phase.Ready ? 0 : s.MomentCount; continue; }
                heard = Mathf.Max(heard, s.MomentCount - ChuteSim.Kept);
                var m = s.Moments[heard++ % ChuteSim.Kept];
                React(s, m);
                audio.React(s, m);
                hud.React(s, m);
            }
            bool landed = s.Phase >= Phase.Land;
            // The plane is gone before they know it.
            float since = s.Phase == Phase.Ready ? 0f : s.Phase == Phase.Fall ? s.PhaseTime : 99f;
            plane.gameObject.SetActive(since < 4f);
            plane.localPosition = new Vector3(0f, Rules.Top + 3f * since * since, 30f * since * since);
            foreach (var r in go) ChuteLook.Lamp(r, block, new Color(0.35f, 1f, 0.42f), since > 0f ? 1f : 0f);
            foreach (var r in stop) ChuteLook.Lamp(r, block, new Color(1f, 0.25f, 0.18f), since > 0f ? 0f : Mathf.Repeat(time, 0.9f) < 0.55f ? 1f : 0.25f);

            if (landed) Land(s, dt); else Fall(s, since, dt);
            Gear(s, since, dt);
            props.Update(s, time, dt);
            bool low = landed || s.Divers[0].At.y < 1500f && s.Phase != Phase.Ready;
            if (field.gameObject.activeSelf != low) field.gameObject.SetActive(low);
            audio.Update(s, dt);
            started = true;
        }

        /// <summary>Where they are when it goes by the rules, and what they do there.</summary>
        void Fall(ChuteState s, float since, float dt)
        {
            splat = false;
            hay[0].localPosition = Vector3.zero;
            hay[1].gameObject.SetActive(false);
            air.Shadow(Vector3.zero, 0f, 1f);
            for (int p = 0; p < 2; p++)
            {
                var d = s.Divers[p]; var other = s.Divers[1 - p]; var b = bodies[p];
                bool has = s.Holder == p;
                b.Hurt = Mathf.MoveTowards(b.Hurt, 0f, dt);
                b.Grin = Mathf.MoveTowards(b.Grin, 0f, dt);
                var f = new Faller { T = time + p * 3.7f, Dive = d.Dive, Lean = d.Lean, Since = d.Since, Whole = d.Since + d.Left, Mouth = Mouth.Smile };
                Vector3 eyes = s.Focus(p) - d.At;
                float want = d.Yaw;
                if (s.Phase == Phase.Ready)
                {
                    f.Now = Faller.Way.Stand;
                    eyes = new Vector3(d.At.x * -0.4f, -2.2f, -3f);
                    f.Mouth = p == 0 ? Mouth.Grin : Mouth.Smile;
                    b.Heading = want = 180f;
                }
                else if (s.Phase == Phase.Open)
                {
                    bool up = s.Winner == p;
                    f.Now = up ? Faller.Way.Hang : Faller.Way.Tumble;
                    f.Whole = up ? 0f : 99f;
                    f.Since = up ? s.PhaseTime : f.Since;
                    f.Mouth = up ? Mouth.Grin : Mouth.Oh;
                    eyes = other.At - d.At;
                }
                else
                {
                    float near = (s.Pack - d.At).magnitude;
                    f.Straight = 1f - Q.Ease(0f, 0.7f, since);
                    f.Reach = has || s.Grabber >= 0 ? 0f : Q.Ease(8f, 2.5f, near);
                    f.Now = d.Now switch { Doing.Lunge => Faller.Way.Lunge, Doing.Roll => Faller.Way.Roll, Doing.Tumble => Faller.Way.Tumble, Doing.Tug => Faller.Way.Tug, _ => Faller.Way.Spread };
                    f.Pull = Mathf.Exp(-s.SincePull[p] * 11f);
                    f.Angry = d.Now == Doing.Lunge || d.Now == Doing.Tug || d.Dive > 0.6f;
                    f.Mouth = d.Now == Doing.Tumble || b.Hurt > 0f || since < 1.6f ? Mouth.Oh : d.Now == Doing.Tug || d.Dive > 0.6f ? Mouth.Grit : d.Now == Doing.Lunge || f.Reach > 0.5f || b.Grin > 0f || has ? Mouth.Grin : Mouth.Smile;
                    if (d.Now == Doing.Tug) want = Mathf.Atan2(other.At.x - d.At.x, other.At.z - d.At.z) * Mathf.Rad2Deg;
                    else if (d.Now == Doing.Lunge) { var way = ChuteSim.Flat(d.Going); if (way.magnitude > 3f) want = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg; }
                }
                b.Heading = started && d.Now != Doing.Tug ? Mathf.LerpAngle(b.Heading, want, 1f - Mathf.Exp(-9f * dt)) : want;
                f.Eyes = Quaternion.Euler(0f, -b.Heading, 0f) * eyes;
                Vector3 at = s.Phase == Phase.Ready ? new Vector3(d.At.x, Rules.Top, d.At.z) : d.At;
                b.Kid.Show(f, at, b.Heading);
                b.Air.localPosition = at;
                Follow(s, p, since, dt);
            }
        }

        // ---------------------------------------------------------------- the cameras

        void Follow(ChuteState s, int p, float since, float dt)
        {
            var e = eyes[p]; var d = s.Divers[p];
            Vector3 at, look;
            float wide = 62f, streaks = 0f, rush = 0f;
            if (s.Phase == Phase.Ready)
            {
                // Inside the plane, over their shoulders and out of the door.
                float sway = Mathf.Sin(time * 1.3f) * 0.02f;
                at = new Vector3(d.At.x * 0.35f + sway, Rules.Top + 1.86f + sway * 0.6f, 4.5f);
                look = new Vector3(d.At.x * 0.25f, Rules.Top + 0.45f, -3.5f);
                e.Pitch = 34f; e.Far = 4.6f;
            }
            else
            {
                Vector3 to = s.Focus(p) - d.At;
                float flat = ChuteSim.Flat(to).magnitude, far = to.magnitude;
                // Down at what they're after, but always far enough down to see what's coming.
                float pitch = Mathf.Lerp(46f, Mathf.Clamp(Mathf.Atan2(-to.y, flat) * Mathf.Rad2Deg, 30f, 66f), Q.Ease(2f, 9f, far));
                if (d.Now == Doing.Tug) pitch = 26f;
                e.Pitch = Mathf.Lerp(e.Pitch, pitch, 1f - Mathf.Exp(-2.6f * dt));
                e.Far = Mathf.Lerp(e.Far, d.Now == Doing.Tug ? 3.7f : 3.8f + 0.5f * d.Dive, 1f - Mathf.Exp(-4f * dt));
                var turn = Quaternion.Euler(e.Pitch, d.Yaw, 0f);
                e.Low = Mathf.Lerp(e.Low, d.Now == Doing.Tug ? -0.25f : 0.75f, 1f - Mathf.Exp(-4f * dt));
                look = d.At + turn * new Vector3(0f, e.Low, 0f);
                at = look - turn * Vector3.forward * e.Far;
                float fast = Mathf.Clamp01((-d.Going.y - 25f) / 45f);
                wide = 62f + 11f * d.Dive * fast;
                streaks = 0.25f + 0.75f * fast * (0.55f + 0.45f * d.Dive);
                rush = 0.22f * d.Dive * fast;
                if (s.Phase == Phase.Open)
                {
                    float k = Q.Ease(0f, 0.55f, s.PhaseTime);
                    Vector3 ahead = ChuteSim.Way(d.Yaw);
                    bool up = s.Winner == p;
                    // The winner under a roof of gold; the other from below, with that roof far above them.
                    Vector3 there = up ? d.At + Quaternion.Euler(0f, 24f, 0f) * ahead * 6.4f + Vector3.down * 0.9f : d.At + ahead * 2.9f + Vector3.down * 1.9f;
                    at = Vector3.Slerp(at - d.At, there - d.At, k) + d.At;
                    look = Vector3.Lerp(look, d.At + Vector3.up * (up ? 1.9f : 0.9f), k);
                    streaks *= up ? 1f - k : 1f;
                    rush *= 1f - k;
                    wide = Mathf.Lerp(wide, 64f, k);
                }
                // Out of the plane with them.
                float left = s.Phase == Phase.Fall ? 1f - Q.Ease(0f, 0.85f, since) : 0f;
                if (left > 0f) { at = Vector3.Lerp(at, new Vector3(d.At.x, d.At.y + 1.3f, d.At.z + 4.4f), left); look = Vector3.Lerp(look, d.At + new Vector3(0f, -0.4f, -2f), left); }
            }
            Aim(e, at, look, wide, dt);
            e.Light.Fall = d.Going.sqrMagnitude > 4f ? -d.Going.normalized : Vector3.up;
            e.Light.Streaks = streaks * 0.5f;
            e.Light.Indoors = s.Phase == Phase.Ready ? 1f : Mathf.Clamp01(1f - since * 2f);
            e.Post.Rush = rush;
            e.Post.Fringe = 0.05f + 0.9f * bodies[p].Hurt;
        }

        void Aim(Eye e, Vector3 at, Vector3 look, float wide, float dt)
        {
            e.Kick = Mathf.Lerp(e.Kick, 0f, 1f - Mathf.Exp(-6f * dt));
            e.Wide = started ? Mathf.Lerp(e.Wide, wide, 1f - Mathf.Exp(-5f * dt)) : wide;
            e.At = at; e.Look = look;
            e.Cam.transform.localPosition = at;
            e.Cam.transform.localRotation = Quaternion.LookRotation(look - at) * Quaternion.Euler(0f, 0f, e.Kick);
            e.Cam.fieldOfView = e.Wide;
        }

        // ---------------------------------------------------------------- the field

        void Land(ChuteState s, float dt)
        {
            float t = s.PhaseTime;
            bool both = s.Winner < 0;
            hay[1].gameObject.SetActive(both);
            for (int p = 0; p < 2; p++)
            {
                var b = bodies[p];
                if (p == s.Winner) { Float(b, t); continue; }
                float x = both ? p == 0 ? -1.75f : 1.75f : -0.9f;
                hay[both ? p : 0].localPosition = new Vector3(x, 0f, 0f);
                // In they go, and there they stay.
                float fall = Mathf.Max(0f, 0.12f - t) / 0.12f, sink = Mathf.Exp(-Mathf.Max(0f, t - 0.12f) * 7f) * Mathf.Cos(Mathf.Max(0f, t - 0.12f) * 26f);
                var at = new Vector3(x, 1.47f - 0.22f * sink + 26f * fall, 0f);
                hay[both ? p : 0].localScale = new Vector3(1f + 0.12f * sink * (1f - fall), 1f - 0.2f * sink * (1f - fall), 1f + 0.12f * sink * (1f - fall));
                b.Kid.Show(new Faller { T = time + p * 1.9f, Now = Faller.Way.Stuck, Mouth = Mouth.Oh }, at, 160f + 40f * p);
                if (t < 0.12f || splat) continue;
                if (p == (both ? 1 : 1 - s.Winner)) splat = true;
                Fx.Burst(root, new Vector3(x, 1.2f, 0f), Make.Hex("#ecc95e"), 46, 7.5f, 0.09f, 1.7f, 9f, false, new Vector3(0f, 0.7f, 0f));
                Fx.Burst(root, new Vector3(x, 0.6f, 0f), Make.Hex("#d9ad45"), 30, 5f, 0.06f, 1.4f, 7f);
                for (int i = 0; i < 2; i++) Fx.Shake(eyes[i].Cam, 0.8f);
            }
            for (int p = 0; p < 2; p++)
            {
                var e = eyes[p];
                // Both see the same, each from their own side. A narrow picture needs a step back.
                float back = Mathf.Max(1f, 1.35f / Mathf.Max(0.3f, e.Cam.aspect)), side = GameManager.ViewportFor(0).HasValue && GameManager.ViewportFor(1).HasValue ? p == 0 ? -1f : 1f : 0.3f;
                float slow = Q.Ease(0f, Watch + 1f, t);
                var look = new Vector3(both ? 0f : 0.75f, 1.35f, 0f);
                Aim(e, look + new Vector3(side * 1.5f + 0.5f * slow, 0.55f - 0.25f * slow, -(6.6f - 0.7f * slow) * back), look, 46f, dt);
                e.Light.Streaks = 0f; e.Light.Indoors = 0f; e.Post.Rush = 0f; e.Post.Fringe = 0.05f;
            }
            air.Shadow(Home, both ? 0f : 0.6f * Q.Ease(0.4f, Down, t), 0.9f);
        }

        /// <summary>Down they float, and then they let everybody know.</summary>
        void Float(Body b, float t)
        {
            float left = Mathf.Max(0f, Down - t);
            Vector3 at = Home + new Vector3(left * 0.75f, left * 2.6f, left * 0.35f);
            if (left > 0f) { b.Kid.Show(new Faller { T = time, Now = Faller.Way.Hang, Since = 3f, Mouth = Mouth.Grin, Eyes = new Vector3(3f, -2f, 2f) }, at + Vector3.up * 0.6f, 200f); return; }
            float joy = Q.Ease(Down + 0.05f, Down + 0.4f, t);
            b.Kid.Root.localPosition = Home;
            b.Kid.Root.localRotation = Quaternion.Euler(0f, 195f, 0f);
            b.Kid.Show(new Quizzer { T = time, Cheer = joy, Button = new Vector3(0f, 0.6f, 0.3f), Eyes = new Vector3(0f, 1f, 5f), Mouth = Mouth.Grin });
        }

        // ---------------------------------------------------------------- the parachute

        void Gear(ChuteState s, float since, float dt)
        {
            packShine = Mathf.MoveTowards(packShine, 0f, dt * 2.2f);
            int who = s.Phase >= Phase.Open ? s.Winner : s.Holder;
            bool worn = who >= 0 && s.Grabber < 0, there = s.Phase < Phase.Land || s.Winner >= 0;
            pack.gameObject.SetActive(there);
            Vector3 at = s.Pack;
            if (worn)
            {
                // On their back: it goes with the chest.
                var chest = bodies[who].Kid.On(Limb.Chest);
                if (pack.parent != chest) pack.SetParent(chest, false);
                pack.localPosition = new Vector3(0f, 0.165f, 0f);
                pack.localRotation = Quaternion.identity;
                pack.localScale = Vector3.one * (1.12f + 0.25f * packShine);
                at = pack.position;
            }
            else
            {
                if (pack.parent != root) pack.SetParent(root, false);
                float left = s.Phase == Phase.Fall ? Q.Ease(0f, 0.75f, since) : 1f;
                if (s.Phase == Phase.Ready) at += new Vector3(0f, -0.06f + 0.012f * Mathf.Abs(Mathf.Sin(time * 11f)), 0f);
                else at = Vector3.Lerp(ChuteSim.PackSpot, at, left) + Vector3.up * (1.2f * Mathf.Sin(left * Mathf.PI));
                pack.localPosition = at;
                pack.localRotation = s.Phase == Phase.Ready ? Quaternion.Euler(-8f, 172f, 0f) : s.Grabber >= 0 ? Quaternion.Euler(20f * Mathf.Sin(time * 23f), s.TugTurn + 90f, 14f * Mathf.Sin(time * 17f)) : Quaternion.Euler(s.PackSpin * 0.7f, s.PackSpin, 20f);
                pack.localScale = Vector3.one * (s.Phase == Phase.Ready ? 1.25f : s.Grabber >= 0 ? 1.15f : 1.7f);
            }
            var shine = ChuteLook.Gold * (0.45f * packShine);
            shine.a = packShine;
            foreach (var r in gold) ChuteLook.Shine(r, block, shine);
            for (int i = 0; i < buckles.Length; i++)
            {
                if (buckles[i] == null) continue;
                bool done = s.Phase >= Phase.Open || worn && i < s.Buckles, next = worn && i == s.Buckles;
                ChuteLook.Lamp(buckles[i], block, done ? new Color(0.35f, 1f, 0.45f) : new Color(1f, 0.55f, 0.2f), done ? 1f : next ? 0.3f + 0.7f * s.Fasten * (0.5f + 0.5f * Mathf.Sin(time * 14f)) : 0f);
            }

            // Whoever has it is to be seen from far.
            packAir.localPosition = at;
            bool ringed = s.Phase == Phase.Fall && since > 0.5f && s.Grabber < 0;
            ring.enabled = ringed;
            if (ringed)
            {
                float size = (worn ? 1.25f : 1.05f) + 0.12f * Mathf.Sin(time * 5f) + 1.3f * packShine;
                ring.transform.localScale = new Vector3(size, 1f, size);
            }

            // And open.
            bool open = s.Winner >= 0 && (s.Phase == Phase.Open && s.PhaseTime > 0.22f || s.Phase > Phase.Open);
            if (canopy.gameObject.activeSelf != open) canopy.gameObject.SetActive(open);
            if (!open) return;
            float t = s.Phase == Phase.Open ? Mathf.Max(0f, s.PhaseTime - 0.22f) : 9f, spring = 1f - Mathf.Exp(-t * 5f) * Mathf.Cos(t * 9f), tall = Mathf.Min(1f, 0.35f + t * 3f);
            Vector3 shoulders = bodies[s.Winner].Kid.On(Limb.Chest).position + Vector3.up * 0.2f;
            float limp = s.Phase >= Phase.Land ? Q.Ease(Down, Down + 1.5f, s.PhaseTime) : 0f;
            // It comes down behind them, and lies there.
            canopy.localPosition = Vector3.Lerp(shoulders, Home + new Vector3(0.9f, -0.75f, 2.6f), limp);
            canopy.localRotation = Quaternion.Euler(4f * Mathf.Sin(time * 1.1f) + 12f * limp, s.Phase >= Phase.Land ? 0f : bodies[s.Winner].Heading, 4f * Mathf.Sin(time * 1.3f));
            canopy.localScale = new Vector3(Mathf.Max(0.12f, spring) * (1f + 0.12f * limp), tall * Mathf.Lerp(1f, 0.26f, limp), Mathf.Max(0.12f, spring) * (1f + 0.12f * limp));
            foreach (var r in cloth) ChuteLook.Shine(r, block, new Color(1f, 0.85f, 0.4f, 0f) * (0.6f * Mathf.Exp(-t * 4f)), 0.02f + 0.10f * Mathf.Exp(-t * 2f));
        }

        // ---------------------------------------------------------------- things that happen

        static readonly Color[] Bits = { Color.white, Color.white, Color.white, Make.Hex("#f4f1ea"), Make.Hex("#8a4a28"), Make.Hex("#dc5069"), Make.Hex("#dff3ff") };

        void React(ChuteState s, Moment m)
        {
            int who = Mathf.Clamp(m.Who, 0, 1);
            var b = bodies[who];
            var up = new Vector3(0f, 2.2f, 0f); // everything loose is left above them
            void Shake(int p, float k) => Fx.Shake(eyes[p].Cam, k);
            void Sparkle(Transform on, Vector3 at, int n, float fast) => Fx.Burst(on, at, new Color(1f, 0.83f, 0.35f), n, fast, 0.055f, 0.9f, -5f, true, up);
            Vector3 mid = bodies[who].Air.position;
            switch (m.Kind)
            {
                case Happening.Caught: packShine = 1f; b.Grin = 2.5f; Sparkle(b.Air, mid, 26, 6f); break;
                case Happening.Lost: bodies[who].Hurt = 1f; Sparkle(b.Air, mid, 10, 5f); break;
                case Happening.Buckled: packShine = 0.8f; b.Grin = 1.2f; Sparkle(b.Air, mid, 12, 4f); break;
                case Happening.Unbuckled: packShine = 0.4f; break;
                case Happening.Lunged: eyes[who].Kick += 1.5f; Fx.Burst(b.Air, mid, new Color(1f, 1f, 1f, 0.5f), 8, 4f, 0.05f, 0.5f, -14f, true, up); break;
                case Happening.Rolled: eyes[who].Kick -= 3f; break;
                case Happening.Whiffed: b.Hurt = 0.5f; Shake(who, 0.15f); break;
                case Happening.Shoved: b.Hurt = 0.8f; Shake(who, 0.45f); Shake(1 - who, 0.2f); Fx.Burst(b.Air, mid, new Color(1f, 0.95f, 0.8f), 12, 5f, 0.07f, 0.5f, -8f, true); break;
                case Happening.Grappled: packShine = 1f; Shake(0, 0.4f); Shake(1, 0.4f); break;
                case Happening.Tugged: Shake(who, 0.06f); if (s.Pack != Vector3.zero) Sparkle(b.Air, s.Pack, 1, 3f); break;
                case Happening.Ripped: case Happening.KickedOff:
                    packShine = 1f; b.Grin = 2.5f; bodies[1 - who].Hurt = 1f;
                    Shake(1 - who, 0.7f); Shake(who, 0.35f);
                    Fx.Burst(bodies[1 - who].Air, bodies[1 - who].Air.position, new Color(1f, 0.95f, 0.8f), 18, 6f, 0.08f, 0.6f, -8f, true);
                    Sparkle(b.Air, mid, 20, 6f);
                    break;
                case Happening.Hit:
                    b.Hurt = 1f;
                    Shake(who, 0.8f);
                    props.Met(m.What, m.At, false);
                    bool goose = m.What == (int)Kind.Goose;
                    Fx.Burst(b.Air, mid, Bits[Mathf.Clamp(m.What, 0, Bits.Length - 1)], goose ? 34 : 22, goose ? 5f : 7f, goose ? 0.10f : 0.13f, goose ? 1.5f : 1.0f, goose ? -7f : -12f, false, up);
                    break;
                case Happening.Bounced: eyes[who].Kick += 4f; Shake(who, 0.35f); props.Met(m.What, m.At, true); break;
                case Happening.Close: Shake(who, 0.18f); eyes[who].Kick -= 2f; break;
                case Happening.Opened: packShine = 1f; b.Grin = 9f; Shake(who, 0.5f); Sparkle(b.Air, mid, 44, 9f); break;
            }
        }
    }
}
