using System.Collections.Generic;
using Den;
using Den.Sim;
using Quiz.Sim;
using UnityEngine;

namespace Quiz
{
    /// <summary>
    /// Everything on screen: the studio, both players on their trapdoors, the host, and the one camera that films it. It only reads a
    /// QuizState, so it's the same for the host, the joiner, and two players at one screen. Seen from the front: x is to the right and
    /// z goes away, as in Art/Quiz.
    /// </summary>
    public sealed class QuizView
    {
        // The studio, in metres: the same as in Art/Quiz/base.py.
        public const float Stand = 1.45f, Slime = -1.35f;
        static readonly Vector3 Host = new Vector3(0f, 0.14f, 1.05f), Button = new Vector3(0f, 0.64f, -0.34f);
        const float Edge = 0.80f, Near = -2.13f, Wide = 4.3f;

        // The fall: when the trapdoor opens, how long they hang there first, and when they're back up.
        public const float Latch = 0.75f, Hang = 0.72f;
        const float Gravity = 13f, Up = 2.75f;
        public static readonly float Splash = Latch + Hang + Mathf.Sqrt(-2f * Slime / Gravity);

        sealed class Spot
        {
            public DenKid Kid;
            public Transform Podium, DoorL, DoorR, Blob;
            public Renderer Button;
            public readonly List<Renderer> Star = new List<Renderer>();
            public readonly Renderer[] Rings = new Renderer[Rules.Bolts];
            public readonly Transform[] Bolts = new Transform[Rules.Bolts];
            /// <summary>Since a bolt flew off (0: it's in), and how long it still takes to be screwed back in.</summary>
            public readonly float[] Off = new float[Rules.Bolts], Back = new float[Rules.Bolts];
            public readonly bool[] Sunk = new bool[Rules.Bolts];
            public float Hover, Press, Think, Point, Cheer, Sulk, Panic, Star01, Jolt, Pressed = 9f, Pointed = 9f;
            public Vector3 Eyes;
        }

        readonly Transform root, telly, head, armL, armR;
        readonly Spot[] spots = new Spot[2];
        readonly Transform[] beams = new Transform[5];
        readonly Renderer[] glows = new Renderer[5];
        readonly Mesh sheet, cone;
        readonly Material slime, face, crowd;
        readonly Transform audience;
        readonly Camera cam;
        readonly PostFx post;
        readonly QuizEyes light;
        readonly QuizHud hud;
        readonly QuizAudio audio;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Vector3 homeHead, homeTelly;
        int heard = -1;
        bool started, splashed;
        float time, house = 1f, lamps = 1f, run, flash, jump, talk, plipAge = 99f, sinceRight = 9f, sinceWrong = 9f, sincePuzzled = 9f, nextConfetti;
        Vector3 at, looks, plip;
        float lens;
        Vector2 gaze;

        public QuizView(Transform parent)
        {
            root = new GameObject("The show").transform;
            root.SetParent(parent, false);
            Make.Atmosphere(new Color(0.30f, 0.24f, 0.44f), new Color(0.24f, 0.18f, 0.36f), new Color(0.16f, 0.30f, 0.12f), Color.black, 0f);
            DenLook.Prepare();
            QuizLook.Put("Studio", root, null, true);
            crowd = QuizLook.New("crowd", "QuizSolid");
            audience = QuizLook.Put("Crowd", root, (r, _) => r.sharedMaterial = crowd);
            crowd.SetVector("_Look", new Vector4(0.1f, 0f, 0f, 0f));

            // The light itself is on Light.png and in the shaders: this one is there for its shadows.
            var sun = Make.Sun(root, Color.white, 1f, Quaternion.LookRotation(-QuizLook.Key).eulerAngles);
            sun.shadowStrength = 1f;
            sun.shadowBias = 0.02f;
            sun.shadowNormalBias = 0.2f;

            slime = QuizLook.New("slime", "QuizSlime");
            slime.SetVector("_Splash", new Vector4(0f, 0f, 99f, 0f));
            slime.SetVector("_Plip", new Vector4(0f, 0f, 99f, 0f));
            QuizLook.Mesh("Slime", root, sheet = QuizLook.Sheet(-Wide, Near, Wide, Edge + 0.02f, 96, 34), slime).transform.localPosition = new Vector3(0f, Slime, 0f);

            // The host.
            var parts = new Dictionary<string, List<Renderer>>();
            telly = QuizLook.Put("Host", root, (r, part) =>
            {
                if (part == "Screen") part = "Head";
                if (part == "Tips") { r.sharedMaterial = QuizLook.New("bulbs", "QuizBulb"); part = "Body"; }
                if (!parts.TryGetValue(part, out var list)) parts[part] = list = new List<Renderer>();
                list.Add(r);
            });
            telly.localPosition = homeTelly = Host;
            List<Renderer> Those(string part) => parts.TryGetValue(part, out var list) ? list : new List<Renderer>();
            // Its holder is turned half round: x and z the other way.
            head = QuizLook.Pivot("Head", telly, homeHead = new Vector3(0f, 0.95f, 0f), Those("Head"));
            armL = QuizLook.Pivot("Left arm", telly, new Vector3(0.262f, 0.815f, 0f), Those("ArmL"));
            armR = QuizLook.Pivot("Right arm", telly, new Vector3(-0.262f, 0.815f, 0f), Those("ArmR"));
            face = QuizLook.New("face", "QuizFace");

            for (int p = 0; p < 2; p++)
            {
                var s = spots[p] = new Spot();
                List<Renderer> left = new List<Renderer>(), right = new List<Renderer>();
                s.Podium = QuizLook.Put("Podium", root, (r, part) =>
                {
                    if (part == "Team") QuizLook.Tint(r, block, QuizLook.Team[p], 0.75f, 0f);
                    else if (part == "Button") s.Button = r;
                    else if (part == "Star") s.Star.Add(r);
                    else if (part.StartsWith("Ring")) s.Rings[part[4] - '0'] = r;
                    else if (part == "DoorL") left.Add(r);
                    else if (part == "DoorR") right.Add(r);
                });
                s.Podium.localPosition = new Vector3(Side(p) * Stand, 0f, 0f);
                s.DoorL = QuizLook.Pivot("Left half", s.Podium, new Vector3(0.45f, -0.03f, 0f), left);
                s.DoorR = QuizLook.Pivot("Right half", s.Podium, new Vector3(-0.45f, -0.03f, 0f), right);
                for (int k = 0; k < Rules.Bolts; k++) s.Bolts[k] = QuizLook.Put("Bolt", root);
                s.Kid = new DenKid(root, "Player " + (p + 1));
                s.Kid.Dress(GameManager.Dressed(p));
                s.Kid.Root.localRotation = Quaternion.Euler(0f, 180f + Side(p) * 12f, 0f); // to the audience, and a little to each other
                s.Blob = QuizLook.Put("Blob", s.Kid.On(Limb.Head));
                var mask = s.Kid.Stance.Mask; // it lies on top of that
                s.Blob.localPosition = new Vector3(0f, mask == null ? 0.335f : mask.Top - 0.013f, 0.005f);
                s.Blob.localScale = Vector3.one * 1.12f * (mask == null ? 1f : mask.Side / Mask.Wide);
                s.Blob.gameObject.SetActive(false);
                s.Eyes = new Vector3(0f, 1f, 5f);
            }

            cone = QuizLook.Cone(0.045f);
            for (int i = 0; i < beams.Length; i++)
            {
                glows[i] = QuizLook.Mesh("Beam " + i, root, cone, QuizLook.New("beam " + i, "QuizBeam"));
                beams[i] = glows[i].transform;
                beams[i].localPosition = new Vector3((i - 2) * Stand, 3.22f, 0.02f);
            }

            cam = Make.Cam(root, "Camera", new Color(0.02f, 0.012f, 0.045f));
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 40f;
            light = cam.gameObject.AddComponent<QuizEyes>();
            post = cam.GetComponent<PostFx>();
            post.Set(0.55f, 0.95f, 0.34f, 1.10f, 0.14f);
            post.Occlusion = 0.5f;
            audio = new QuizAudio(root.gameObject);
            hud = new QuizHud();
        }

        static float Side(int who) => who == 0 ? -1f : 1f;

        public void Destroy()
        {
            Object.Destroy(sheet);
            Object.Destroy(cone);
            if (root != null) Object.Destroy(root.gameObject);
        }

        public void DrawHud(QuizState s) => hud.Draw(s, time);

        /// <summary>Whether the host is saying something.</summary>
        public static bool Speaks(QuizState s) => s.Phase switch
        {
            Phase.Card => s.Time > 0.25f && s.Time < 1.35f,
            Phase.Ask => s.Clock < QuizSim.Out(s.Q),
            Phase.Dared => s.Time < 0.9f,
            Phase.Everyone => s.Time < 0.8f,
            Phase.Dial => s.Time < 0.8f,
            Phase.Reveal => s.Time > 0.25f && s.Time < 1.5f,
            _ => false,
        };

        /// <summary>How far down whoever fell is, so long after their trapdoor was released.</summary>
        static float Down(float t)
        {
            float s = t - Latch - Hang;
            if (s <= 0f) return 0f;
            float deep = Mathf.Max(-0.5f * Gravity * s * s, -2.75f), risen = Mathf.SmoothStep(0f, 1f, (t - Up) / 0.55f);
            return Mathf.Lerp(deep, Slime - 0.60f + 0.025f * Mathf.Sin(t * 2.6f), risen);
        }

        // ---------------------------------------------------------------- what happened

        void React(QuizState s, Moment m)
        {
            Vector3 On(int who, float x, float y, float z) => new Vector3(Side(who) * Stand + x, y, z);
            switch (m.Kind)
            {
                case Happening.Buzzed:
                    spots[m.Who].Pressed = 0f;
                    flash = 1f;
                    Fx.Shockwave(root, On(m.Who, 0f, 0.66f, -0.34f), UI.Alpha(QuizLook.Team[m.Who], 0.7f), 0.08f, 0.8f, 0.4f);
                    Fx.Shake(cam, 0.05f);
                    break;
                case Happening.Dared:
                    spots[m.Who].Pressed = 0f; spots[m.Who].Pointed = 0f;
                    flash = 1f;
                    Fx.Shake(cam, 0.08f);
                    break;
                case Happening.Picked: spots[m.Who].Pressed = 0.05f; break;
                case Happening.Right:
                    sinceRight = 0f; flash = 1f;
                    Fx.Burst(root, On(m.Who, 0f, 1.35f, -0.1f), QuizLook.Gold, 22, 2.6f, 0.030f, 1.1f, 4f, true, new Vector3(0f, 0.8f, 0f));
                    break;
                case Happening.Wrong: sinceWrong = 0f; spots[m.Who].Jolt = 1f; Fx.Shake(cam, 0.10f); break;
                case Happening.DeadHeat: case Happening.Mercy: sincePuzzled = 0f; break;
                case Happening.Bolt:
                    spots[m.Who].Jolt = 1f;
                    if (m.What >= 0 && m.What < Rules.Bolts) Fx.Burst(root, Home(m.Who, m.What), new Color(1f, 0.75f, 0.35f), 14, 2.2f, 0.016f, 0.5f, 7f, true, new Vector3(0f, 0f, -1f));
                    break;
                case Happening.Bullseye:
                    if (m.What > 0 && m.What <= Rules.Bolts) Fx.Burst(root, Home(m.Who, m.What - 1), QuizLook.Good, 14, 1.4f, 0.018f, 0.8f, 1f, true, new Vector3(0f, 0.3f, -0.6f));
                    break;
            }
        }

        // ---------------------------------------------------------------- every frame

        public void Update(QuizState s, float dt)
        {
            time += dt;
            // What happened before anybody was looking doesn't matter any more.
            if (heard < 0 || s.MomentCount < heard) heard = Mathf.Max(0, s.MomentCount - (s.MomentCount < heard ? 0 : 1));
            for (heard = Mathf.Max(heard, s.MomentCount - QuizSim.Kept); heard < s.MomentCount; heard++)
            {
                var m = s.Moments[heard % QuizSim.Kept];
                React(s, m);
                audio.React(s, m);
            }
            sinceRight += dt; sinceWrong += dt; sincePuzzled += dt; plipAge += dt;

            for (int p = 0; p < 2; p++) { Player(s, p, dt); Bolts(s, p, dt); Podium(s, p, dt); }
            Goo(s);
            Telly(s, dt);
            Lights(s, dt);
            Film(s, dt);
            audio.Update(s, dt);
            started = true;
        }

        /// <summary>Something that glides to where it should be.</summary>
        void To(ref float v, float want, float speed, float dt) => v = started ? Mathf.Lerp(v, want, 1f - Mathf.Exp(-speed * dt)) : want;

        void Player(QuizState s, int p, float dt)
        {
            var o = spots[p];
            o.Pressed += dt; o.Pointed += dt;
            bool turn = s.Turn == p, theirs = s.Turn == 1 - p, over = s.Winner >= 0, lost = over && s.Winner != p, picked = s.Picks[p] != Way.None;
            bool busy = s.Phase == Phase.Answer || s.Phase == Phase.Dared || s.Phase == Phase.Everyone;
            float fall = lost && s.Phase >= Phase.Fall ? s.Phase == Phase.Fall ? s.Time : Rules.Fall : -1f, think = 0f, cheer = 0f, sulk = 0f, panic = 0f, hover = 0f;

            if (s.Phase == Phase.Ask || s.Phase == Phase.Close) hover = s.Q.Sort == Sort.Number ? 0.3f : 1f;
            else if (busy && (turn || s.Turn < 0)) think = picked ? 0.2f : Mathf.Clamp01((s.Time - 0.35f) * 2f);
            else if (s.Phase == Phase.Dial) think = 0.8f;
            else if (s.Phase == Phase.Drums) panic = turn || s.Turn < 0 ? 0.18f : 0f;
            else if (s.Phase == Phase.Reveal)
            {
                bool hurt = s.Turn >= 0 ? s.Verdict[s.Turn] == 1 != turn : s.Verdict[p] == 2;
                if (s.Bolts[p] == 0 && hurt) panic = Mathf.Clamp01(s.Time * 3f); else if (hurt) sulk = 1f; else if (s.Verdict[p] == 1 || s.Turn >= 0) cheer = Mathf.Clamp01(1.6f - s.Time * 0.55f);
            }
            if (over && !lost) { cheer = s.Phase == Phase.Fall && s.Time < Latch + Hang ? 0f : 1f; hover = 0f; }
            if (fall >= 0f) panic = fall < Up ? 1f : 0f;
            if (fall >= Up) sulk = 0.8f;

            To(ref o.Hover, hover, 7f, dt); To(ref o.Think, think, 6f, dt); To(ref o.Cheer, cheer, 9f, dt); To(ref o.Sulk, sulk, 6f, dt); To(ref o.Panic, panic, 14f, dt);
            To(ref o.Point, o.Pointed < 1.5f ? 1f : 0f, 12f, dt);
            To(ref o.Press, o.Pressed < 0.16f ? 1f : 0f, 30f, dt);

            // What they look at: the other one when it matters, or the audience.
            Vector3 rival = new Vector3(-Side(p) * Stand, 1f + (fall < 0f && lost ? 0f : 0f), 0f), front = new Vector3(Side(p) * 0.5f, 0.75f, -5f), want = front;
            bool glance = Mathf.Repeat(time * 0.21f + p * 0.5f, 1f) < 0.16f;
            if (o.Pointed < 1.5f || s.Phase == Phase.Dared && theirs || s.Phase == Phase.Answer && theirs || s.Phase == Phase.Dial && glance || s.Phase == Phase.Ask && glance) want = rival;
            else if (over && !lost) want = s.Time > Latch && s.Time < Up + 0.6f ? new Vector3(rival.x, -1.2f, 0f) : front;
            else if (fall >= 0f) want = fall < Latch + 0.12f ? new Vector3(Side(p) * Stand, 0f, -0.4f) : new Vector3(Side(p) * Stand * 0.8f, 1.1f, -5f); // down there. And then at you
            else if (busy && (turn || s.Turn < 0) && !picked) want = new Vector3(Side(p) * 0.9f, 2.0f, -3f);
            var home = new Vector3(Side(p) * Stand, 0f, 0f);
            float down = fall >= 0f ? Down(fall) : 0f;
            Vector3 stand = home + new Vector3(0f, down, 0f);
            var kid = o.Kid.Root;
            kid.localPosition = stand + new Vector3(0.012f * o.Jolt * Mathf.Sin(time * 55f), 0f, 0f);
            Quaternion inward = Quaternion.Inverse(kid.localRotation);
            Vector3 eyes = inward * (want - stand);
            o.Eyes = started ? Vector3.Lerp(o.Eyes, eyes, 1f - Mathf.Exp(-9f * dt)) : eyes;

            var q = new Quizzer
            {
                T = time * (1f + 0.03f * p) + p * 2.7f, Button = inward * Button, Hover = o.Hover * (1f - o.Panic), Press = o.Press, Think = o.Think, Point = o.Point, Cheer = o.Cheer, Sulk = o.Sulk, Panic = o.Panic,
                Side = Side(p), Eyes = o.Eyes,
                Mouth = o.Panic > 0.4f ? Mouth.Oh : o.Cheer > 0.4f || o.Point > 0.4f ? Mouth.Grin : o.Sulk > 0.4f ? Mouth.Grit : o.Think > 0.5f ? Mouth.Oh : Mouth.Smile,
                Angry = o.Point > 0.4f || o.Sulk > 0.5f && fall < 0f || o.Hover > 0.6f && s.Phase == Phase.Ask,
            };
            o.Kid.Show(q);
            bool goo = fall > Splash + 0.2f;
            if (o.Blob.gameObject.activeSelf != goo) o.Blob.gameObject.SetActive(goo);
        }

        /// <summary>Where a bolt sits.</summary>
        static Vector3 Home(int who, int k) => new Vector3(Side(who) * Stand - 0.375f + 0.25f * k, -0.125f, -0.585f);

        void Bolts(QuizState s, int p, float dt)
        {
            var o = spots[p];
            for (int k = 0; k < Rules.Bolts; k++)
            {
                bool has = k < s.Bolts[p];
                if (!started) { o.Off[k] = has ? 0f : 9f; o.Sunk[k] = !has; }
                else if (has && o.Off[k] > 0f) { o.Off[k] = 0f; o.Back[k] = 0.7f; }
                else if (!has) o.Off[k] += dt;
                o.Back[k] = Mathf.Max(0f, o.Back[k] - dt);
                var b = o.Bolts[k];
                bool shown = o.Off[k] < 3f;
                Vector3 home = Home(p, k), where = home;
                Quaternion turned = Quaternion.Euler(0f, 180f, 0f);
                if (has)
                {
                    float back = o.Back[k] / 0.7f;
                    where += new Vector3(0f, 0f, -0.45f * back * back);
                    turned = Quaternion.Euler(0f, 0f, 900f * back) * turned;
                    o.Sunk[k] = false;
                }
                else if (shown)
                {
                    // It rattles for a moment, and out it flies.
                    float t = o.Off[k], fly = Mathf.Max(0f, t - 0.16f), way = (k - 1.5f) * 0.35f + Side(p) * 0.25f;
                    where += new Vector3(way * fly, 1.9f * fly - 4.6f * fly * fly, -0.05f * Mathf.Min(t / 0.16f, 1f) - 1.35f * fly);
                    turned = Quaternion.Euler(fly * 640f, fly * 210f, 0f) * Quaternion.Euler(0f, 0f, 40f * Mathf.Sin(t * 90f) * (fly > 0f ? 0f : 1f)) * turned;
                    if (where.y < Slime - 0.1f)
                    {
                        shown = false;
                        if (!o.Sunk[k])
                        {
                            o.Sunk[k] = true; plip = where; plipAge = 0f;
                            Fx.Burst(root, new Vector3(where.x, Slime + 0.03f, where.z), QuizLook.Goo * 0.85f, 9, 1.7f, 0.035f, 0.6f, 8f, true);
                            audio.Plip(Side(p));
                        }
                    }
                }
                if (b.gameObject.activeSelf != shown) b.gameObject.SetActive(shown);
                b.localPosition = where; b.localRotation = turned;
            }
        }

        void Podium(QuizState s, int p, float dt)
        {
            var o = spots[p];
            To(ref o.Jolt, 0f, 7f, dt);
            int bolts = s.Bolts[p];
            bool fell = s.Winner >= 0 && s.Winner != p && s.Phase >= Phase.Fall;
            float t = s.Phase == Phase.Fall ? s.Time : 9f;
            // The fewer bolts, the more it hangs. Then it gives way, and swings.
            float hangs = 0.9f * (Rules.Bolts - bolts) + 1.6f * o.Jolt * Mathf.Sin(time * 47f);
            if (fell) hangs = t < Latch ? 4f + 1.6f * Mathf.Sin(time * 61f) * t / Latch : 92f - 92f * Mathf.Exp(-(t - Latch) * 9f) * Mathf.Cos((t - Latch) * 13f) + 5f * Mathf.Exp(-(t - Latch) * 1.6f) * Mathf.Sin((t - Latch) * 9f);
            hangs = Mathf.Clamp(hangs, 0f, 112f);
            o.DoorL.localRotation = Quaternion.Euler(0f, 0f, hangs); o.DoorR.localRotation = Quaternion.Euler(0f, 0f, -hangs);

            Color team = QuizLook.Team[p];
            bool asks = s.Phase == Phase.Ask && s.Q.Sort != Sort.Number, mine = s.Turn == p && s.Phase >= Phase.Answer && s.Phase <= Phase.Reveal || s.Turn < 0 && (s.Phase == Phase.Everyone || s.Phase == Phase.Dial);
            To(ref o.Star01, mine ? 1.35f : asks ? 0.45f + 0.35f * Mathf.Sin(time * 7f) : s.Winner == p ? 1f + 0.4f * Mathf.Sin(time * 12f) : 0.12f, 16f, dt);
            QuizLook.Lamp(o.Button, block, Color.Lerp(team, Color.white, 0.1f), o.Star01 + (o.Pressed < 0.3f ? 0.6f : 0f));
            foreach (var r in o.Star) QuizLook.Lamp(r, block, QuizLook.Gold, Mathf.Clamp01(o.Star01));
            for (int k = 0; k < Rules.Bolts; k++)
            {
                bool has = k < bolts;
                float alarm = 0.5f + 0.5f * Mathf.Sin(time * 9f);
                if (has) QuizLook.Lamp(o.Rings[k], block, bolts == 1 ? QuizLook.Bad : QuizLook.Gold, bolts == 1 ? 0.35f + 0.8f * alarm : 0.8f);
                else QuizLook.Lamp(o.Rings[k], block, QuizLook.Bad, Mathf.Clamp01(1.4f - o.Off[k]) + 0.05f);
            }
        }

        void Goo(QuizState s)
        {
            float t = s.Phase == Phase.Fall ? s.Time - Splash : -1f;
            float x = s.Winner >= 0 ? Side(1 - s.Winner) * Stand : 0f;
            slime.SetVector("_Splash", new Vector4(x, 0f, t >= 0f ? t : 99f, t >= 0f ? 1f : 0f));
            slime.SetVector("_Plip", new Vector4(plip.x, plip.z, plipAge, 1f));
            if (t < 0f || splashed) return;
            splashed = true;
            if (t > 0.5f) return; // it was over before anybody looked
            var where = new Vector3(x, Slime + 0.05f, 0f);
            Fx.Burst(root, where, QuizLook.Goo * 0.85f, 46, 5.4f, 0.075f, 1.3f, 8.5f, true, new Vector3(0f, 1.6f, 0f));
            Fx.Burst(root, where, Make.Hex("#a4e86c"), 26, 3.6f, 0.050f, 1.1f, 8.5f, true, new Vector3(0f, 0.7f, -0.3f));
            Fx.Shake(cam, 0.30f);
            audio.Splash(s.Winner >= 0 ? Side(1 - s.Winner) : 0f);
            hud.Splash();
        }

        void Telly(QuizState s, float dt)
        {
            // It talks as long as there's something to read out: up and down, as you do.
            bool speaks = Speaks(s);
            To(ref talk, speaks ? Mathf.Clamp01(0.15f + 0.85f * Mathf.Abs(Mathf.Sin(time * 13f) * Mathf.Sin(time * 5.3f + 1f)) + 0.1f * Mathf.Sin(time * 31f)) : 0f, 22f, dt);
            int who = s.Phase == Phase.Fall || s.Phase == Phase.Done ? 1 - s.Winner : s.Turn;
            float kind = 0f, open = 1f, frown = 0f, smile = 1.4f, wide = 7f, mouth = talk, snow = 0f;
            Vector2 look = who >= 0 && s.Phase >= Phase.Answer ? new Vector2(Side(who) * 3f, -2f) : Vector2.zero;
            Color ink = QuizLook.Cream;
            if (s.Phase == Phase.Ready) { snow = Mathf.Clamp01(1.6f - s.Total); smile = 2f; }
            if (s.Phase == Phase.Drums) { look = new Vector2(3.4f * Mathf.Sign(Mathf.Sin(time * 5f)), -2f); smile = 0f; wide = 4f; open = 1.15f; }
            if (s.Phase == Phase.Dared && s.Time < 1f) { mouth = 0.9f; wide = 5f; open = 1.2f; smile = 0f; }
            if (sinceWrong < 1.1f && s.Phase == Phase.Reveal) { kind = sinceWrong < 0.8f ? 2f : 0f; ink = QuizLook.Bad; mouth = 0.5f; smile = -1.6f; }
            if (sinceRight < 1.6f && s.Phase == Phase.Reveal && !(sinceWrong < 1.1f)) { kind = 1f; ink = QuizLook.Good; mouth = 0.55f; smile = 1.8f; }
            if (sincePuzzled < 1.4f) { kind = 3f; ink = QuizLook.Teal; }
            if (s.Phase >= Phase.Fall)
            {
                bool after = s.Phase == Phase.Done || s.Time > Splash;
                if (after) { kind = 1f; mouth = 0.45f + 0.45f * Mathf.Abs(Mathf.Sin(time * 9f)); wide = 8.5f; smile = 1.8f; ink = QuizLook.Goo; }
                else { frown = 2.6f; smile = 2.2f; wide = 9f; mouth = 0.12f; ink = QuizLook.Bad; look = new Vector2(Side(who) * 3f, -3f); }
            }
            if (Mathf.Repeat(time * 0.27f, 1f) < 0.035f) open = 0.1f; // even it blinks
            gaze = started ? Vector2.Lerp(gaze, look, 1f - Mathf.Exp(-14f * dt)) : look;
            face.SetVector("_Eyes", new Vector4(open, gaze.x, gaze.y, frown));
            face.SetVector("_Mouth", new Vector4(mouth, wide, smile, 0f));
            face.SetFloat("_Kind", kind);
            face.SetFloat("_Snow", Mathf.Max(snow, (sinceWrong < 0.12f ? 0.7f : 0f)));
            face.SetColor("_Ink", ink);

            float hop = s.Phase >= Phase.Fall && s.Time > Splash ? Mathf.Abs(Mathf.Sin(time * 9f)) * 0.05f : sinceRight < 1.2f ? Mathf.Abs(Mathf.Sin(time * 8f)) * 0.03f : 0f, sway = Mathf.Sin(time * 1.4f);
            telly.localPosition = homeTelly + new Vector3(0f, hop, 0f);
            head.localPosition = homeHead + new Vector3(0f, 0.012f * talk, 0f);
            // Turned half round as it is, plus is to the left.
            head.localRotation = Quaternion.Euler(-gaze.y * 1.6f - 3f * talk, -gaze.x * 5.5f + 3f * sway, 2.5f * Mathf.Sin(time * 1.1f + 1f) + 5f * talk * Mathf.Sin(time * 3.1f));
            float wave = talk * (10f + 12f * Mathf.Sin(time * 4.3f)), raise = s.Phase == Phase.Reveal || s.Phase >= Phase.Fall ? Mathf.Clamp01(s.Time * 4f) : 0f;
            armL.localRotation = Quaternion.Euler(-8f + 3f * sway - (who == 0 ? 55f * raise : wave), who == 0 ? -30f * raise : 0f, 0f);
            armR.localRotation = Quaternion.Euler(-14f - 24f * (speaks ? 1f : 0f) * Mathf.Clamp01(talk * 3f) - 3f * sway - (who == 1 ? 45f * raise : 0f), who == 1 ? 30f * raise : 0f, 0f);
        }

        void Lights(QuizState s, float dt)
        {
            bool drums = s.Phase == Phase.Drums, tense = s.Phase == Phase.Answer || s.Phase == Phase.Dared || s.Phase == Phase.Everyone || s.Phase == Phase.Dial, party = s.Phase >= Phase.Fall && s.Time > Splash;
            bool gone = s.Phase == Phase.Fall && s.Time < Latch;
            To(ref house, drums || gone ? 0.36f : tense ? 0.72f : 1f, drums || gone ? 9f : 7f, dt);
            To(ref lamps, drums || gone ? 0.30f : tense ? 0.65f : 1f, 9f, dt);
            To(ref flash, 0f, 6f, dt);
            float red = sinceWrong < 0.7f && s.Phase == Phase.Reveal ? Mathf.Exp(-sinceWrong * 5f) : 0f;
            light.House = new Color(house * (1f + 0.5f * red), house * (1f - 0.55f * red), house * (1f - 0.55f * red), 1f);
            light.Lamps = lamps + 0.4f * flash;
            run += dt * (party ? 14f : drums ? 24f : s.Phase == Phase.Card ? 10f : tense ? 2.5f : 5f);
            light.Chase = new Vector4(Mathf.Floor(run), 0.14f, Mathf.Clamp01(flash) + (party ? 0.5f + 0.5f * Mathf.Sin(time * 18f) : 0f), 1.5f * Mathf.Lerp(0.5f, 1f, lamps));

            for (int i = 0; i < beams.Length; i++)
            {
                // The three in the middle belong to the players and the host. The outer two wander about.
                int who = i == 1 ? 0 : i == 3 ? 1 : -1;
                Vector3 aim = who >= 0 ? new Vector3(Side(who) * Stand, 0.35f, 0f) : i == 2 ? Host + new Vector3(0f, 0.6f, 0f) : new Vector3((i - 2) * 0.55f + 1.1f * Mathf.Sin(time * 0.6f + i), 0.2f, 2.4f + 0.8f * Mathf.Sin(time * 0.43f + i * 2f));
                Color c = who >= 0 ? new Color(1f, 0.94f, 0.80f) : i == 0 ? QuizLook.Teal : i == 4 ? QuizLook.Pink : new Color(1f, 0.90f, 0.70f);
                float k = 0.10f;
                bool on = who >= 0 && (s.Turn == who || s.Turn < 0);
                if ((drums || tense) && who >= 0) k = on ? 0.26f : 0.02f;
                if (drums && who < 0) { aim = new Vector3(Mathf.Sin(time * 3.7f + i * 2.1f) * 2.2f, 0.2f, Mathf.Cos(time * 3.1f + i) * 1.0f); k = 0.16f; c = QuizLook.Gold; }
                if (s.Phase >= Phase.Fall && s.Winner >= 0)
                {
                    if (!party) { k = who == 1 - s.Winner ? 0.34f : 0.01f; c = who == 1 - s.Winner ? QuizLook.Bad : c; }
                    else { k = 0.20f; aim = who == 1 - s.Winner ? new Vector3(aim.x, Slime, 0f) : who < 0 || i == 2 ? new Vector3(Side(s.Winner) * Stand + 0.5f * Mathf.Sin(time * 2f + i), 0.6f, 0.1f) : aim; if (who == 1 - s.Winner) c = QuizLook.Goo; }
                }
                Vector3 from = beams[i].localPosition, way = aim - from;
                float far = way.magnitude * 1.08f;
                beams[i].localRotation = Quaternion.LookRotation(way);
                beams[i].localScale = new Vector3(1.05f, 1.05f, far);
                block.Clear();
                block.SetColor("_Tint", UI.Alpha(c, k));
                glows[i].SetPropertyBlock(block);
            }

            // The audience: they jump when something happens, and most of all when somebody has gone down.
            To(ref jump, party ? 0.15f : sinceRight < 1.8f ? 0.08f : sinceWrong < 0.8f ? 0.03f : 0.008f, 5f, dt);
            audience.localPosition = new Vector3(0f, s.Phase == Phase.Ready ? 0.34f : 0f, 0f); // heads along the bottom of the first picture, and out of the way of the rest
            crowd.SetVector("_Bob", new Vector4(jump, jump > 0.02f ? 8.5f : 2f, 0.012f, 0f));

            if (!party || s.Winner < 0 || time < nextConfetti || s.Time > 5.2f) return;
            nextConfetti = time + 0.22f;
            for (int i = 0; i < 4; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                Color c = Color.HSVToRGB(Random.value, 0.75f, 1f);
                Fx.Burst(root, new Vector3(Side(s.Winner) * Stand + side * 0.95f, 0.35f, 0.75f), c, 7, 5.2f, 0.050f, 2.4f, 3.2f, true, new Vector3(-side * 0.55f, 2.6f, -0.35f));
            }
        }

        void Film(QuizState s, float dt)
        {
            Vector3 from, to;
            float wide, speed = 3.2f;
            int who = s.Turn;
            switch (s.Phase)
            {
                case Phase.Ready: { float t = Mathf.SmoothStep(0f, 1f, s.Total / 4f); from = Vector3.Lerp(new Vector3(0f, 1.15f, -9.8f), new Vector3(0f, 1.20f, -8.3f), t); to = Vector3.Lerp(new Vector3(0f, 1.05f, 0.5f), new Vector3(0f, 0.95f, 0.5f), t); wide = 33f; break; }
                case Phase.Card: from = new Vector3(0f, 1.35f, -7.0f); to = new Vector3(0f, 0.62f, 0.8f); wide = 27f; break;
                case Phase.Answer: case Phase.Dared when who >= 0: from = new Vector3(Side(who) * 0.55f, 1.20f, -6.9f); to = new Vector3(Side(who) * 0.36f, 0f, 0f); wide = 27f; break;
                case Phase.Drums: from = new Vector3(who >= 0 ? Side(who) * 0.4f : 0f, 1.15f, -6.9f + 0.4f * s.Time); to = new Vector3(who >= 0 ? Side(who) * 0.3f : 0f, 0.02f, 0f); wide = 27f; break;
                case Phase.Fall when s.Winner >= 0:
                {
                    float side = Side(1 - s.Winner), t = s.Time;
                    speed = 6f;
                    if (t < Latch + Hang * 0.75f) { from = new Vector3(side * 1.15f, 0.95f, -4.9f + 0.25f * t); to = new Vector3(side * 1.40f, 0.42f, 0f); wide = 30f; }
                    else if (t < Up + 0.75f) { from = new Vector3(side * 1.05f, 0.20f, -4.6f); to = new Vector3(side * 1.35f, -0.62f, 0f); wide = 34f; speed = 8f; }
                    else { from = new Vector3(0f, 0.75f, -7.2f); to = new Vector3(0f, 0.12f, 0f); wide = 30f; speed = 3.5f; }
                    break;
                }
                case Phase.Fall: case Phase.Done: from = new Vector3(0f, 0.75f, -7.2f); to = new Vector3(0f, 0.12f, 0f); wide = 30f; break;
                default: from = new Vector3(0f, 1.20f, -7.2f); to = new Vector3(0f, -0.03f, 0f); wide = 28f; break; // what they stand on has to show above the question
            }
            from += new Vector3(0.05f * Mathf.Sin(time * 0.43f), 0.03f * Mathf.Sin(time * 0.57f), 0f); // somebody holds it
            float k = started ? 1f - Mathf.Exp(-speed * dt) : 1f;
            at = Vector3.Lerp(at, from, k); looks = Vector3.Lerp(looks, to, k); lens = Mathf.Lerp(lens, wide, k);
            cam.transform.localPosition = at;
            cam.transform.localRotation = Quaternion.LookRotation(looks - at);
            // Both of them have to be in it, however narrow the screen is.
            float aspect = Mathf.Max(0.5f, cam.aspect), tall = Mathf.Tan(lens * 0.5f * Mathf.Deg2Rad) * Mathf.Max(1f, 1.7f / aspect);
            cam.fieldOfView = 2f * Mathf.Atan(tall) * Mathf.Rad2Deg;
        }
    }
}
