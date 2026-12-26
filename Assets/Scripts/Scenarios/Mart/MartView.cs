using Mart.Sim;
using UnityEngine;

namespace Mart
{
    /// <summary>
    /// Everything on screen but the HUD, drawn from a MartState: the shop, two shoppers with their carts, a camera behind each,
    /// and signs over what each of them still needs, which the other one can't see.
    /// </summary>
    public sealed class MartView
    {
        /// <summary>A player's camera. It hangs behind them, and swings after them when they turn.</summary>
        sealed class Eye { public Camera Cam; public PostFx Post; public float Yaw, Fast, End, Near; public bool Set; }

        const int Fallen = 5; // most of their own things on the floor a player is shown
        static readonly Color Cream = new Color(1f, 0.97f, 0.9f), Sparkle = new Color(1f, 0.86f, 0.42f);

        readonly Transform root;
        readonly Eye[] eyes = new Eye[2];
        readonly MartCart[] carts = new MartCart[2];
        readonly MartTower[] towers = new MartTower[2];
        readonly Transform[] loose = new Transform[Rules.MostLoose];
        readonly int[] looseIs = new int[Rules.MostLoose];
        readonly Quaternion[] tumble = new Quaternion[Rules.MostLoose];
        readonly MartLook.Mark[,] wanted = new MartLook.Mark[2, Rules.Items], fallen = new MartLook.Mark[2, Fallen], rings = new MartLook.Mark[2, Fallen], pay = new MartLook.Mark[2, 3];
        readonly float[,] seen = new float[2, Rules.Items];
        readonly Vector4[] shadows = new Vector4[16];
        readonly float[] puff = new float[2], ready = new float[2];
        readonly MartHud hud = new MartHud();
        readonly MartAudio sound;
        Transform stock;
        int stocked = -1, heard = -1;

        public MartView(Transform root)
        {
            this.root = root;
            Den.DenLook.Prepare();
            MartLook.Light();
            // Only for sparks and dust: everything else has the light in its shaders.
            Make.Atmosphere(new Color(0.8f, 0.8f, 0.78f), new Color(0.72f, 0.7f, 0.66f), new Color(0.6f, 0.58f, 0.55f), Color.black, 0f);
            MartLook.Add("Shop", root, true);
            for (int i = 0; i < 2; i++) towers[i] = new MartTower(root, i);
            for (int p = 0; p < 2; p++)
            {
                carts[p] = new MartCart(root, p);
                for (int i = 0; i < Rules.Items; i++) wanted[p, i] = new MartLook.Mark("Wanted", root, p, 1) { Colour = Make.PlayerColors[p] };
                for (int i = 0; i < Fallen; i++)
                {
                    fallen[p, i] = new MartLook.Mark("Fallen", root, p, 1) { Colour = UI.Danger };
                    rings[p, i] = new MartLook.Mark("Ring", root, p, 2) { Colour = UI.Danger };
                    rings[p, i].At.localRotation = Quaternion.Euler(90f, 0f, 0f);
                }
                for (int i = 0; i < 3; i++)
                {
                    pay[p, i] = new MartLook.Mark("Pay here", root, p, 0) { Shown = true };
                    pay[p, i].At.localPosition = new Vector3(Shop.Lanes[i], 0.012f, (Shop.PayFrom + Shop.PayTo) / 2f);
                    pay[p, i].At.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    pay[p, i].At.localScale = new Vector3(Shop.LaneHalf * 2f, Shop.PayTo - Shop.PayFrom, 1f);
                }

                var cam = Make.Cam(root, "Camera " + (p + 1), new Color(0.62f, 0.74f, 0.86f));
                cam.nearClipPlane = 0.12f;
                cam.farClipPlane = 120f;
                cam.cullingMask &= ~(1 << Make.PrivateLayer(1 - p));
                cam.gameObject.AddComponent<PlayerView>().Player = p;
                var post = cam.GetComponent<PostFx>();
                post.Set(0.32f, 0.9f, 0.2f, 1.08f, 0.12f);
                eyes[p] = new Eye { Cam = cam, Post = post };
            }
            sound = new MartAudio(root.gameObject);
        }

        public void Close() => MartLook.Leave();

        // ---------------------------------------------------------------- every frame

        public void Update(MartState s, float dt)
        {
            if (s.Shop == null) return;
            if (stocked != s.Seed) Stock(s.Shop);
            float moving = s.Pace > 0f ? dt : 0f;
            for (int p = 0; p < 2; p++) carts[p].Update(s, moving);
            Floor(s, moving);
            for (int i = 0; i < 2; i++)
            {
                float knock = towers[i].Update(s, moving, out Vector3 where);
                if (knock > 0f) sound.Tin(where, knock);
            }
            Shade(s);
            for (int p = 0; p < 2; p++) { Follow(s, p, dt); Marks(s, p, dt); Dust(s, p, moving); }

            while (heard < s.MomentCount)
            {
                if (heard < 0) { heard = s.Time < 1f ? 0 : s.MomentCount; continue; }
                heard = Mathf.Max(heard, s.MomentCount - MartSim.Kept);
                var m = s.Moments[heard++ % MartSim.Kept];
                React(s, m);
                hud.React(s, m);
                sound.React(s, m);
            }
            hud.Tick(s, moving);
            sound.Update(s, dt);
        }

        public void DrawHud(MartState s) { if (s.Shop != null) hud.Draw(s); }

        /// <summary>Fills the shelves, and writes on the signs what's where this time.</summary>
        void Stock(Shop shop)
        {
            stocked = shop.Seed;
            if (stock != null) Object.Destroy(stock.gameObject);
            stock = new GameObject("Stock").transform;
            stock.SetParent(root, false);
            foreach (var b in shop.Bays)
            {
                var bay = MartLook.Product(b.Product, stock, "Bays");
                bay.localPosition = new Vector3(b.At.x, 0f, b.At.y);
                bay.localRotation = Quaternion.Euler(0f, b.Yaw, 0f);
            }
            var signs = new MartLook.Sheets();
            for (int half = 0; half < 2; half++)
                for (int a = 1; a <= Shop.Aisles.Length; a++)
                {
                    shop.Sign(a, half, out int first, out int second);
                    for (int side = -1; side <= 1; side += 2) // to be read from the street, and from the back
                    {
                        Vector3 right = new Vector3(-side, 0f, 0f), at = new Vector3(Shop.Aisles[a - 1], 3.76f, (half == 0 ? Shop.FrontFrom : Shop.BackFrom) - 0.2f + side * 0.034f);
                        signs.Add(at - right * 0.76f, right, 0.34f, 0.68f, MartLook.Digit(a));
                        if (second < 0) signs.Add(at + right * 0.20f, right, 1.46f, 0.365f, MartLook.Strip(first));
                        else
                        {
                            signs.Add(at + right * 0.20f + Vector3.up * 0.185f, right, 1.40f, 0.35f, MartLook.Strip(first));
                            signs.Add(at + right * 0.20f - Vector3.up * 0.185f, right, 1.40f, 0.35f, MartLook.Strip(second));
                        }
                    }
                }
            signs.Build("Signs", stock, "Sign");
        }

        /// <summary>Whatever has fallen out of a cart.</summary>
        void Floor(MartState s, float dt)
        {
            for (int i = 0; i < loose.Length; i++)
            {
                var it = s.Floor[i];
                if (loose[i] == null || looseIs[i] != it.Product)
                {
                    if (loose[i] != null) Object.Destroy(loose[i].gameObject);
                    loose[i] = null;
                    looseIs[i] = it.Product;
                    if (it.Product < 0) continue;
                    loose[i] = MartLook.Product(it.Product, root);
                    tumble[i] = Quaternion.identity;
                }
                if (it.Product < 0) continue;
                // It turns over in the air, and lands on its feet.
                bool flies = it.At.y > Rules.Ball + 0.03f;
                if (flies) tumble[i] = Quaternion.AngleAxis(420f * dt, new Vector3(it.Vel.z, 0.3f, -it.Vel.x)) * tumble[i];
                else tumble[i] = Quaternion.Slerp(tumble[i], Quaternion.identity, 1f - Mathf.Exp(-13f * dt));
                loose[i].localRotation = tumble[i] * Quaternion.Euler(0f, it.Turn, 0f);
                loose[i].localPosition = it.At + tumble[i] * (Vector3.down * Rules.Ball);
            }
        }

        void Shade(MartState s)
        {
            int n = 0;
            for (int p = 0; p < 2; p++)
            {
                var c = s.Shoppers[p];
                Vector2 b = c.Body;
                shadows[n++] = new Vector4(b.x, b.y, 0.30f, 0.55f);
                for (int i = 0; i < 3; i++) { Vector2 at = c.Cart + c.Forward * (0.28f * (i - 1)); shadows[n++] = new Vector4(at.x, at.y, 0.27f, 0.36f); }
            }
            for (int i = 0; i < 2; i++) shadows[n++] = new Vector4(Shop.Towers[i].x, Shop.Towers[i].y, 0.46f, towers[i].Standing ? 0.6f : 0f);
            foreach (var it in s.Floor) if (it.Product >= 0 && n < shadows.Length) shadows[n++] = new Vector4(it.At.x, it.At.z, 0.15f, 0.5f * Mathf.Clamp01(1f - it.At.y));
            while (n < shadows.Length) shadows[n++] = Vector4.zero;
            MartLook.Shine(shadows);
        }

        // ---------------------------------------------------------------- the cameras

        static float Ease(float now, float to, float speed, float dt) => Mathf.Lerp(now, to, 1f - Mathf.Exp(-speed * dt));

        void Follow(MartState s, int p, float dt)
        {
            var e = eyes[p];
            var c = s.Shoppers[p];
            var part = GameManager.ViewportFor(p);
            bool narrow = part.HasValue && part.Value.width < 0.9f;
            if (!e.Set) { e.Set = true; e.Yaw = c.Yaw; e.Near = 9f; }
            e.Fast = Ease(e.Fast, c.Riding ? 1f : 0f, 3f, dt);
            e.Yaw += Mathf.DeltaAngle(e.Yaw, c.Yaw) * (1f - Mathf.Exp(-(c.Silly > 0f ? 2.5f : 6.5f) * dt));
            e.End = Mathf.MoveTowards(e.End, s.Outcome == p + 1 ? 1f : 0f, dt * 0.7f); // round to the winner's face
            float end = Mathf.SmoothStep(0f, 1f, e.End), yaw = e.Yaw + 164f * end;
            Vector3 way = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            Vector2 body = c.Body;
            float want = Mathf.Lerp((narrow ? 2.95f : 2.75f) + 0.35f * e.Fast, 2.5f, end), most = want;
            // Not through the outer walls; and quicker up to them than away from them again.
            const float gap = 0.22f;
            if (way.x > 1e-3f) most = Mathf.Min(most, (body.x + Shop.Wide - gap) / way.x); else if (way.x < -1e-3f) most = Mathf.Min(most, (body.x - Shop.Wide + gap) / way.x);
            if (way.z > 1e-3f) most = Mathf.Min(most, (body.y - gap) / way.z); else if (way.z < -1e-3f) most = Mathf.Min(most, (body.y - Shop.Deep + gap) / way.z);
            e.Near = Mathf.Min(most, Ease(e.Near, most, 4f, dt));
            float close = Mathf.Clamp01(1f - e.Near / want); // against a wall it looks down more
            Vector3 side = Quaternion.Euler(0f, yaw, 0f) * Vector3.left * (1f - end) * (1f - 0.6f * close); // over a shoulder, or their head hides the cart. The list is on the left
            var from = new Vector3(body.x, Mathf.Lerp(2.95f + 0.05f * close, 1.65f, end), body.y) - way * e.Near + side * 0.62f;
            var at = new Vector3(body.x, 0.95f, body.y) + way * Mathf.Lerp(2.1f - 1.2f * close, -0.1f, end) + side * 0.18f;
            var t = e.Cam.transform;
            t.position = from;
            t.rotation = Quaternion.LookRotation(at - from);
            e.Cam.fieldOfView = Mathf.Lerp((narrow ? 66f : 60f) + 9f * e.Fast, 48f, end);
            e.Post.Rush = 0.42f * e.Fast * (1f - end);
            sound.Ear(p, from, yaw);
        }

        // ---------------------------------------------------------------- what only one of them sees

        static float Top(Fixture f) => f == Fixture.Shelf ? 2.02f : f == Fixture.Stand ? 1.62f : f == Fixture.Chest ? 1.45f : 2.36f;

        void Marks(MartState s, int p, float dt)
        {
            var c = s.Shoppers[p];
            var cam = eyes[p].Cam.transform;
            bool over = s.Outcome != 0;
            var mine = Make.PlayerColors[p];
            for (int i = 0; i < Rules.Items; i++)
            {
                var mark = wanted[p, i];
                var bay = s.Shop.BayOf(c.List[i]);
                bool near = c.Near == i && c.NearLoose < 0, want = !over && !c.Has[i] && c.Hand != i;
                Vector3 at = new Vector3(bay.At.x + bay.Out.x * 0.12f, Top(bay.Fixture), bay.At.y + bay.Out.y * 0.12f);
                float far = (at - cam.position).magnitude;
                seen[p, i] = Mathf.MoveTowards(seen[p, i], want ? Mathf.Clamp01((10f - far) / 2.5f) : 0f, dt * 5f);
                mark.Shown = seen[p, i] > 0.01f;
                if (seen[p, i] <= 0.01f) continue;
                mark.Product = c.List[i];
                mark.Colour = UI.Alpha(near ? Color.Lerp(mine, Color.white, 0.5f * UI.Pulse(9f)) : mine, seen[p, i]);
                mark.At.position = at + Vector3.up * (near ? 0.05f * Mathf.Abs(Mathf.Sin(s.Time * 6f)) : 0.02f * Mathf.Sin(s.Time * 2.4f + i));
                mark.At.rotation = cam.rotation;
                mark.At.localScale = Vector3.one * (near ? 0.56f : 0.46f);
            }

            int n = 0;
            foreach (var it in s.Floor)
            {
                if (over || it.Product < 0 || n == Fallen || it.At.y > 0.6f) continue;
                int line = System.Array.IndexOf(c.List, it.Product);
                if (line < 0 || c.Has[line]) continue;
                var ground = new Vector3(it.At.x, 0.014f, it.At.z);
                rings[p, n].Shown = fallen[p, n].Shown = true;
                rings[p, n].At.position = ground;
                rings[p, n].At.localScale = Vector3.one * (0.62f + 0.10f * UI.Pulse(7f));
                fallen[p, n].Product = it.Product;
                fallen[p, n].At.position = ground + Vector3.up * (0.75f + 0.05f * Mathf.Sin(s.Time * 5f));
                fallen[p, n].At.rotation = cam.rotation;
                fallen[p, n].At.localScale = Vector3.one * 0.38f;
                n++;
            }
            for (; n < Fallen; n++) rings[p, n].Shown = fallen[p, n].Shown = false;

            ready[p] = Mathf.MoveTowards(ready[p], c.Full && !over ? 1f : 0f, dt * 3f);
            for (int i = 0; i < 3; i++)
            {
                bool here = c.Lane == i;
                pay[p, i].Colour = UI.Alpha(here && c.Full ? Color.Lerp(mine, Color.white, 0.4f) : mine, 0.9f);
                pay[p, i].How = new Vector4(s.Time, ready[p] * (here ? 1f : 0.75f + 0.25f * UI.Pulse(5f)), Shop.LaneHalf * 2f, Shop.PayTo - Shop.PayFrom);
            }
        }

        // ---------------------------------------------------------------- sparks and dust

        static Vector3 Up(Vector2 p, float y) => new Vector3(p.x, y, p.y);

        /// <summary>From under the wheels, while they ride.</summary>
        void Dust(MartState s, int p, float dt)
        {
            var c = s.Shoppers[p];
            puff[p] -= dt;
            float slip = Mathf.Abs(Vector2.Dot(c.Vel, c.Right));
            if (dt <= 0f || puff[p] > 0f || !(c.Riding && c.Speed > 4f || slip > 1.6f)) return;
            puff[p] = 0.05f;
            float side = Random.value < 0.5f ? -1f : 1f;
            Fx.Smoke(root, Up(c.Cart - c.Forward * 0.35f + c.Right * (0.2f * side), 0.05f), new Color(0.95f, 0.94f, 0.9f, 0.22f), 0.08f, 0.38f, 0.45f, Up(c.Vel * 0.25f, 0.35f));
        }

        void React(MartState s, Moment m)
        {
            int p = Mathf.Clamp(m.Who, 0, 1);
            switch (m.Kind)
            {
                case Happening.Take: Fx.Sparks(root, m.At, Cream, 5, 1.2f, 0.035f, 0.3f, 3f); break;
                case Happening.In: carts[p].Jolt(0.32f); Fx.Sparks(root, m.At, Color.Lerp(Make.PlayerColors[p], Color.white, 0.4f), 8, 1.7f, 0.04f, 0.35f, 5f); break;
                case Happening.Spill: Fx.Sparks(root, m.At, Sparkle, 4, 2f, 0.04f, 0.3f); break;
                case Happening.Bump: carts[p].Jolt(0.15f * Mathf.Min(3f, m.Much)); Fx.Shake(eyes[p].Cam, 0.05f * Mathf.Min(3f, m.Much)); break;
                case Happening.Crash: Hit(p, m, 0.35f); break;
                case Happening.Ram: Hit(p, m, 0.45f); Hit(1 - p, m, 0.25f); break;
                case Happening.Topple: Fx.Shake(eyes[p].Cam, 0.22f); break;
                case Happening.Ride:
                    carts[p].Jolt(0.5f);
                    for (int i = 0; i < 6; i++) Fx.Smoke(root, m.At + Random.insideUnitSphere * 0.2f, new Color(0.95f, 0.94f, 0.9f, 0.3f), 0.1f, 0.5f, 0.5f, Random.insideUnitSphere * 0.7f + Vector3.up * 0.4f);
                    break;
                case Happening.Beep: Fx.Sparks(root, m.At, new Color(1f, 0.25f, 0.2f), 5, 1.4f, 0.035f, 0.22f, 0f); break;
                case Happening.Paid:
                    for (int i = 0; i < 80; i++) // confetti
                        Fx.Mote(root, m.At + new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0.2f, 0.8f), Random.Range(-0.4f, 0.4f)), i % 3 == 0 ? Make.PlayerColors[p] : Color.HSVToRGB(Random.value, 0.75f, 1f),
                            new Vector3(0.05f, 0.008f, 0.035f), new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(1.5f, 4.2f), Random.Range(-1.6f, 1.6f)), Random.Range(1.2f, 2.4f), Random.Range(200f, 700f));
                    break;
            }
        }

        void Hit(int p, Moment m, float much)
        {
            float hard = Mathf.Clamp01(m.Much / Rules.Ride);
            carts[p].Jolt(1.1f * hard);
            Fx.Shake(eyes[p].Cam, much * hard);
            Fx.Sparks(root, m.At, Sparkle, 14, 3.4f, 0.05f, 0.4f);
        }
    }
}
