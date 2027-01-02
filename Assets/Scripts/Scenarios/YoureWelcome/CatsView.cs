using Cats.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cats
{
    /// <summary>Clears up what was made by hand once the round's scene goes.</summary>
    public sealed class CatsEnd : MonoBehaviour
    {
        public System.Action Then;
        void OnDestroy() => Then?.Invoke();
    }

    /// <summary>
    /// Everything on screen, drawn from a CatsState: the garden and whoever is in it, and the two cameras behind the cats. The light is
    /// CatsLight's, the lawn CatsGrass', bodies are CatsCat's, CatsOwner's and CatsWild's.
    /// </summary>
    public sealed class CatsView
    {
        static readonly Color dust = new Color(0.52f, 0.43f, 0.30f, 0.35f), water = new Color(0.72f, 0.82f, 0.85f, 0.75f), love = new Color(1f, 0.30f, 0.38f), gold = new Color(1f, 0.80f, 0.32f), feather = new Color(0.50f, 0.36f, 0.24f);
        static readonly Color[] fluff = { new Color(0.90f, 0.58f, 0.28f), new Color(0.62f, 0.67f, 0.74f) };

        readonly Transform root, ball;
        readonly Camera[] cams = new Camera[2];
        readonly PostFx[] posts = new PostFx[2];
        readonly CatsCat[] cats = new CatsCat[2];
        readonly CatsOwner owner;
        readonly CatsWild wild;
        readonly CatsLight light;
        readonly CatsGrass grass;
        readonly CatsMarks marks;
        readonly CatsAudio audio;
        readonly CatsHud hud;
        readonly Mesh pond, sky;

        // What each camera has got to: where it looks from, how far behind it is, how wide it sees.
        readonly Vector3[] pivot = new Vector3[2];
        readonly float[] behind = new float[2], fov = { 60f, 60f }, shaken = new float[2];
        bool placed;
        float was = -1f;
        int heard = -1;
        float over, mote, spray, crumb, trail;

        static bool Linear => QualitySettings.activeColorSpace == ColorSpace.Linear;
        static Vector3 V(Vector2 p, float high = 0f) => new Vector3(p.x, high, p.y);

        public CatsView(Transform root)
        {
            this.root = root;
            light = new CatsLight(root);
            foreach (string part in new[] { "Ground", "Stones", "Soil", "Lilies" }) CatsLook.Part("Ground", part, root).shadowCastingMode = part == "Stones" ? ShadowCastingMode.On : ShadowCastingMode.Off;
            foreach (string part in new[] { "House", "Deck", "Fence", "Holes", "Shed" }) CatsLook.Part("House", part, root);
            foreach (string part in new[] { "Greenhouse", "Ivy", "Trees", "Bushes", "Flowers", "Veg" }) CatsLook.Part("Green", part, root);
            CatsLook.Part("Green", "Panes", root, "CatsGlass").shadowCastingMode = ShadowCastingMode.Off;
            CatsLook.Part("Things", "Things", root);
            CatsLook.Paint(CatsLook.Part("Things", "Washing", root), Color.white, 0f, 1f);
            CatsLook.Part("Far", "Far", root).shadowCastingMode = ShadowCastingMode.Off;
            pond = Pond(); sky = Ball();
            CatsLook.Surface("Water", root, pond, CatsLook.Get("CatsWater"));
            ball = CatsLook.Surface("Sky", root, sky, CatsLook.Get("CatsSky")).transform;

            grass = new CatsGrass();
            marks = new CatsMarks();
            for (int i = 0; i < 2; i++) cats[i] = new CatsCat(i, root);
            owner = new CatsOwner(root);
            wild = new CatsWild(root);

            for (int i = 0; i < 2; i++)
            {
                var cam = cams[i] = Make.Cam(root, i == 0 ? "Ginger's view" : "Smoke's view", Color.black);
                cam.nearClipPlane = 0.05f;
                cam.farClipPlane = 220f;
                cam.depthTextureMode |= DepthTextureMode.Depth; // for the light between the trees
                cam.gameObject.AddComponent<PlayerView>().Player = i;
                var post = posts[i] = cam.GetComponent<PostFx>();
                post.Set(Linear ? 0.45f : 0.35f, Linear ? 1.05f : 0.92f, 0.26f, 1.08f, 0.10f);
                post.Occlusion = 0.50f;
            }
            audio = new CatsAudio(root.gameObject);
            hud = new CatsHud(OnScreen);
            root.gameObject.AddComponent<CatsEnd>().Then = () => { grass.Drop(); marks.Drop(); Object.Destroy(pond); Object.Destroy(sky); };
        }

        /// <summary>The cat that came off worst, or -1 if nobody did.</summary>
        public static int Hurt(Moment m) => m.Kind == Happening.Bitten ? m.Who : m.Kind == Happening.Tackle || m.Kind == Happening.SwatHit ? 1 - m.Who : -1;

        /// <summary>Where on a player's part of the screen a spot is, from 0 to 1, y down. False if it's behind them.</summary>
        bool OnScreen(int player, Vector3 at, out Vector2 where)
        {
            var q = cams[player].WorldToViewportPoint(at);
            where = new Vector2(q.x, 1f - q.y);
            return q.z > 0f;
        }

        // ---------------------------------------------------------------- every frame

        /// <summary>newest: online, for the joiner, the last that came in; they turn their own head from that.</summary>
        public void Update(CatsState s, float dt, CatsState newest = null)
        {
            // How far the game has got since the last picture: whatever moves has gone just as far, also in slow motion.
            float going = was < 0f ? 0f : Mathf.Clamp(s.Time - was, 0f, 0.1f);
            was = s.Time;
            if (s.Over) over += going;

            if (heard < 0 || s.MomentCount < heard) heard = s.MomentCount;
            for (int n = Mathf.Max(heard, s.MomentCount - GiftSim.Kept); n < s.MomentCount; n++)
            {
                var m = s.Moments[n % GiftSim.Kept];
                React(s, m);
                audio.React(s, m);
                hud.React(s, m);
                if (Hurt(m) >= 0) cats[Hurt(m)].Puff(); else if (m.Who >= 0) cats[m.Who].React(m);
            }
            heard = s.MomentCount;

            for (int i = 0; i < 2; i++) cats[i].Update(s.Cats[i], s, s.Winner == i || s.Winner < 0, going);
            owner.Update(s, going);
            wild.Update(s, cats, going);
            light.Update(s, going);
            Little(s, going);
            marks.Update(going);
            for (int i = 0; i < 2; i++) Follow(s, i, newest, dt);
            grass.Show();
            for (int i = 0; i < 2; i++)
            {
                var cam = cams[i];
                if (!GameManager.ViewportFor(i).HasValue) continue;
                grass.Draw(cam);
                marks.Draw(cam);
                var c = s.Cats[i];
                if (c.Doing == Doing.Wind && !s.Over) // only for whoever is about to leap
                    marks.Ring(cam, V(c.LandAt, Garden.Ground(c.LandAt, c.High, 0.6f) + 0.07f), c.Aim >= 0 ? gold : Color.white, 0.24f + 0.08f * c.Wind, c.Wind, c.Aim >= 0);
            }
            audio.Update(s, cams, owner, over, dt);
        }

        public void DrawHud(CatsState s) => hud.Draw(s, owner.Above, cats, over);

        /// <summary>Which way a cat's player looks: as it was said last, and as far as they have turned since.</summary>
        public static void Turn(Cat c, Cat said, Vector2 since)
        {
            c.View = Mathf.Repeat(said.View + since.x, 360f);
            c.Pitch = Mathf.Clamp(said.Pitch + since.y, -50f, 32f);
        }

        static Vector2 Mine(int player, CatsState newest) => newest != null && player == 1 && NetSession.Instance != null ? NetSession.Instance.LookOffset : Vector2.zero;

        void Follow(CatsState s, int i, CatsState newest, float dt)
        {
            var c = s.Cats[i];
            var from = (newest ?? s).Cats[i];
            var look = Mine(i, newest);
            float yaw = from.View + look.x, pitch = Mathf.Clamp(from.Pitch + look.y, -50f, 32f), speed = c.Going.magnitude;
            float want = c.Doing == Doing.Wind ? Mathf.Lerp(1.35f, 1.15f, c.Wind) : c.Sneaking ? 1.30f : Mathf.Lerp(1.50f, 1.70f, Mathf.InverseLerp(2f, 6f, speed)), wide = c.Doing == Doing.Wind ? 60f - 7f * c.Wind : 60f + 5f * Mathf.InverseLerp(4f, 6.5f, speed);
            var at = V(c.At, c.High + (c.Sneaking ? 0.36f : 0.44f));
            if (s.Over)
            {
                // Whoever won, and the owner on her way to them, from the side.
                var star = s.Cats[s.Winner >= 0 ? s.Winner : i];
                var her = s.Owner.At - star.At;
                at = V(star.At + Vector2.ClampMagnitude(her, 1.6f) * 0.35f, star.High + 0.40f);
                yaw = Garden.Bearing(her) + (i == 0 ? 56f : -56f) + 3f * over; pitch = 5f; want = 2.1f; wide = 54f;
            }
            float ease = placed ? 1f - Mathf.Exp(-(s.Over ? 3f : 24f) * dt) : 1f, slow = placed ? 1f - Mathf.Exp(-6f * dt) : 1f;
            pivot[i] = new Vector3(Mathf.Lerp(pivot[i].x, at.x, ease), Mathf.Lerp(pivot[i].y, at.y, placed ? 1f - Mathf.Exp(-(s.Over ? 3f : 13f) * dt) : 1f), Mathf.Lerp(pivot[i].z, at.z, ease));
            var turn = Quaternion.Euler(-pitch, yaw, 0f);
            if (s.Over && placed) turn = Quaternion.Slerp(cams[i].transform.rotation, turn, 1f - Mathf.Exp(-3.5f * dt));
            // Nothing between the cat and the camera, and never under the lawn.
            var back = turn * Vector3.back;
            float free = want * Mathf.Clamp01(Garden.Ray(pivot[i], pivot[i] + back * want, 0.07f));
            if (back.y < -0.01f) free = Mathf.Min(free, Mathf.Max(0.35f, (pivot[i].y - 0.13f) / -back.y));
            behind[i] = !placed || free < behind[i] ? free : Mathf.Lerp(behind[i], free, slow);
            fov[i] = Mathf.Lerp(fov[i], wide, slow);
            shaken[i] = Mathf.MoveTowards(shaken[i], 0f, dt * 2.5f);
            float k = shaken[i] * shaken[i] * 2.6f, t = Time.time * 38f;
            var eye = pivot[i] + back * Mathf.Max(0.30f, behind[i]);
            eye.y = Mathf.Max(eye.y, 0.12f);
            cams[i].transform.SetPositionAndRotation(eye, turn * Quaternion.Euler(k * Mathf.Sin(t), k * Mathf.Sin(t * 1.3f + 2f), k * 0.6f * Mathf.Sin(t * 0.8f)));
            cams[i].fieldOfView = fov[i];
            posts[i].Rush = s.Over ? 0f : Mathf.Clamp01(c.Zoom) * 0.22f + (c.Doing == Doing.Leap ? 0.18f : 0f);
            posts[i].Fringe = !s.Over && c.Doing == Doing.Stun ? 0.6f : 0f;
            posts[i].Shafts = 0.35f + 0.25f * s.Late;
            posts[i].ShaftsFrom = light.From;
            if (i == 1) placed = true;
            ball.position = Vector3.zero; // the sky goes round each camera by itself
        }

        // ---------------------------------------------------------------- small things

        void React(CatsState s, Moment m)
        {
            var at = V(m.At, m.High);
            int n = Mathf.RoundToInt(m.What);
            bool wet = Garden.InWater(m.At) && m.High < 0.1f;
            switch (m.Kind)
            {
                case Happening.Pounce: marks.Burst(Mark.Puff, 5, at + Vector3.up * 0.04f, 0.7f, 0.25f, dust, 0.05f, 0.5f, 0f, 3f, 0.12f); break;
                case Happening.Land: if (!wet) marks.Burst(Mark.Puff, 4, at + Vector3.up * 0.03f, 0.8f * m.What, 0.2f, dust, 0.05f, 0.5f, 0f, 3f, 0.12f); break;
                case Happening.Miss: if (!wet) marks.Burst(Mark.Puff, 8, at + Vector3.up * 0.04f, 1.1f, 0.35f, dust, 0.06f, 0.6f, 0f, 3f, 0.16f); shaken[Mathf.Clamp(m.Who, 0, 1)] = 0.35f; break;
                case Happening.Caught: case Happening.Snatched:
                    marks.Burst(Mark.Sparkle, 9, at + Vector3.up * 0.18f, 1.0f, 0.9f, gold, 0.055f, 0.55f, 1.5f, 2f, 0f, 200f);
                    if (n == (int)Kind.Sparrow) marks.Burst(Mark.Feather, 9, at + Vector3.up * 0.25f, 0.9f, 1.0f, feather, 0.030f, 2.4f, 0.8f, 3.2f, 0f, 240f);
                    if (n == (int)Kind.Fish) { marks.Burst(Mark.Drop, 14, at + Vector3.up * 0.1f, 1.0f, 1.8f, water, 0.014f, 0.7f, 6f); light.Ring(m.At, 1f); }
                    break;
                case Happening.TakeOff: marks.Burst(Mark.Feather, 2, at + Vector3.up * 0.1f, 0.4f, 0.5f, feather, 0.024f, 2f, 0.6f, 3f, 0f, 200f); break;
                case Happening.SwatHit: case Happening.Tackle: case Happening.Bitten:
                    marks.Burst(Mark.Petal, m.Kind == Happening.Tackle ? 16 : 9, at + Vector3.up * 0.2f, 1.3f, 1.2f, fluff[Mathf.Max(0, Hurt(m))], 0.018f, 1.3f, 1.6f, 2.6f, 0f, 300f);
                    marks.Burst(Mark.Sparkle, 5, at + Vector3.up * 0.25f, 1.2f, 0.8f, Color.white, 0.07f, 0.35f);
                    if (Hurt(m) >= 0) shaken[Hurt(m)] = 1f;
                    break;
                case Happening.Splash: marks.Burst(Mark.Drop, 3 + Mathf.RoundToInt(7f * m.What), new Vector3(m.At.x, Garden.WaterHigh + 0.02f, m.At.y), 0.5f + m.What, 1.1f + 0.8f * m.What, water, 0.013f, 0.6f, 7f); light.Ring(m.At, 0.4f + 0.6f * m.What); break;
                case Happening.Dive: light.Ring(m.At, 0.5f); break;
                case Happening.Shake: marks.Burst(Mark.Drop, 34, at + Vector3.up * 0.22f, 2.0f, 1.0f, water, 0.011f, 0.6f, 6f); break;
                case Happening.Hid: marks.Burst(Mark.Puff, 3, at + Vector3.up * 0.03f, 0.3f, 0.15f, dust, 0.04f, 0.4f, 0f, 3f, 0.08f); break;
                case Happening.Given:
                    marks.Burst(Mark.Heart, 7, owner.Above + Vector3.down * 0.25f, 0.35f, 0.55f, love, 0.055f, 1.7f, 0f, 0.8f);
                    marks.Burst(Mark.Sparkle, 8, at + Vector3.up * 0.1f, 0.6f, 1.0f, gold, 0.05f, 0.7f, 1f, 2f, 0f, 200f);
                    if (m.Who >= 0 && m.Who < 2) marks.Burst(Mark.Petal, 14, at + Vector3.up * 0.3f, 0.9f, 1.9f, Make.PlayerColors[m.Who], 0.022f, 1.8f, 2.2f, 1.8f, 0f, 400f);
                    break;
            }
        }

        void Little(CatsState s, float dt)
        {
            if (dt <= 0f) return;
            mote -= dt; spray -= dt; crumb -= dt; trail -= dt;
            if (owner.Pours && spray <= 0f)
            {
                spray = 0.02f;
                marks.Add(Mark.Drop, owner.Spout + Random.insideUnitSphere * 0.015f, V(Garden.Heading(s.Owner.Yaw + Random.Range(-14f, 14f)) * Random.Range(0.5f, 0.9f), 0.15f), water, 0.007f, 0.6f, 7f);
            }
            if (owner.Scatters && crumb <= 0f) { crumb = 0.05f; marks.Add(Mark.Petal, owner.Hand, V(Garden.Heading(s.Owner.Yaw + Random.Range(-35f, 35f)) * Random.Range(0.8f, 1.7f), 0.8f), new Color(0.85f, 0.72f, 0.45f), 0.008f, 0.9f, 6f, 0f, 0f, 200f); }
            if (trail <= 0f)
            {
                trail = 0.045f;
                for (int i = 0; i < 2; i++)
                {
                    var c = s.Cats[i];
                    if (c.Zoom > 0f && c.Going.sqrMagnitude > 4f) marks.Add(Mark.Sparkle, V(c.At, c.High + Random.Range(0.08f, 0.3f)), Random.insideUnitSphere * 0.2f, Color.Lerp(Make.PlayerColors[i], Color.white, 0.4f), 0.04f, 0.5f, 0f, 1f, 0f, 200f);
                    if (c.Wet > 0f && c.Wet < Rules.WetTime - 0.1f) marks.Add(Mark.Drop, V(c.At, c.High + 0.12f) + Random.insideUnitSphere * 0.06f, Vector3.zero, water, 0.007f, 0.4f, 7f);
                }
            }
            if (mote > 0f) return;
            // Pollen in the sun, wherever somebody looks, and now and then a petal.
            mote = 0.055f;
            int p = Random.Range(0, 2);
            var eye = cams[p].transform;
            var spot = eye.position + eye.forward * Random.Range(0.8f, 5f) + Random.insideUnitSphere * 1.6f;
            if (spot.y > 0.08f) marks.Add(Mark.Puff, spot, new Vector3(0.10f, Random.Range(-0.02f, 0.05f), 0.03f) + Random.insideUnitSphere * 0.05f, new Color(1f, 0.90f, 0.62f, 0.55f), Random.Range(0.004f, 0.009f), 4f);
            if (Random.value < 0.02f) marks.Add(Mark.Petal, V(Random.value < 0.6f ? Garden.Tree : Garden.Tree2, 2.4f) + Random.insideUnitSphere, new Vector3(0.35f, -0.1f, 0.1f), new Color(0.62f, 0.62f, 0.22f), 0.028f, 7f, 0.35f, 1.1f, 0f, 120f);
        }

        /// <summary>The pond's surface. uv.x: how far from the middle, 0 to 1.</summary>
        static Mesh Pond()
        {
            const int around = 48, rings = 6;
            var at = new Vector3[around * rings + 1]; var uv = new Vector2[at.Length];
            var corners = new int[(around * (rings - 1) * 2 + around) * 3];
            at[0] = V(Garden.Pond, Garden.WaterHigh);
            int c = 0;
            for (int r = 0; r < rings; r++)
                for (int i = 0; i < around; i++)
                {
                    float a = 2f * Mathf.PI * i / around, k = (r + 1f) / rings;
                    int v = 1 + r * around + i, w = 1 + r * around + (i + 1) % around;
                    at[v] = V(Garden.Pond + new Vector2(Mathf.Cos(a) * Garden.PondHalf.x, Mathf.Sin(a) * Garden.PondHalf.y) * (1.06f * k), Garden.WaterHigh); uv[v] = new Vector2(k, 0f);
                    if (r == 0) { corners[c++] = 0; corners[c++] = w; corners[c++] = v; continue; }
                    corners[c++] = v; corners[c++] = v - around; corners[c++] = w; corners[c++] = w; corners[c++] = v - around; corners[c++] = w - around;
                }
            return new Mesh { name = "Pond", vertices = at, uv = uv, triangles = corners, bounds = new Bounds(at[0], new Vector3(5f, 0.2f, 4f)) };
        }

        /// <summary>Seen from inside; it's never out of sight.</summary>
        static Mesh Ball()
        {
            const int around = 32, high = 16;
            var at = new Vector3[(around + 1) * (high + 1)];
            var corners = new int[around * high * 6];
            for (int y = 0, i = 0; y <= high; y++)
                for (int x = 0; x <= around; x++, i++)
                {
                    float a = 2f * Mathf.PI * x / around, b = Mathf.PI * (y / (float)high - 0.5f);
                    at[i] = new Vector3(Mathf.Cos(b) * Mathf.Cos(a), Mathf.Sin(b), Mathf.Cos(b) * Mathf.Sin(a));
                }
            for (int y = 0, c = 0; y < high; y++)
                for (int x = 0; x < around; x++, c += 6)
                {
                    int i = y * (around + 1) + x;
                    corners[c] = i; corners[c + 1] = i + 1; corners[c + 2] = i + around + 1; corners[c + 3] = i + 1; corners[c + 4] = i + around + 2; corners[c + 5] = i + around + 1;
                }
            return new Mesh { name = "Sky", vertices = at, triangles = corners, bounds = new Bounds(Vector3.zero, Vector3.one * 900f) };
        }
    }
}
