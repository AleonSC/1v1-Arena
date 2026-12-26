using System.Collections.Generic;
using Tiny.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tiny
{
    /// <summary>Tells the view whose camera is about to draw, and when it's done.</summary>
    public sealed class TownLens : MonoBehaviour
    {
        public System.Action Before, After;
        void OnPreCull() => Before?.Invoke();
        void OnPostRender() => After?.Invoke();
    }

    /// <summary>Clears up what was made by hand once the round's scene goes.</summary>
    public sealed class TownEnd : MonoBehaviour
    {
        public System.Action Then;
        void OnDestroy() => Then?.Invoke();
    }

    /// <summary>Where a player looks from.</summary>
    public sealed class TownEye { public Vector3 At; public Quaternion Turn = Quaternion.identity; public float Fov = 60f, Shake; }

    /// <summary>
    /// Everything on screen but the HUD, drawn from a TownState: the town and what stands about in it, roofs, the train, gems, and the
    /// two of them (TownPeople). The light is a Unity sun and the numbers handed to Town.cginc.
    /// </summary>
    public sealed class TownView
    {
        static readonly int eyeId = Shader.PropertyToID("_TownEye"), handId = Shader.PropertyToID("_TownHand"), wayId = Shader.PropertyToID("_TownHandWay"), openId = Shader.PropertyToID("_TownOpen"), stateId = Shader.PropertyToID("_TownState"),
            stageId = Shader.PropertyToID("_DenStage"), keyId = Shader.PropertyToID("_DenKey"), leftId = Shader.PropertyToID("_DenLeft"), rightId = Shader.PropertyToID("_DenRight");
        static readonly Vector3 sunAt = new Vector3(0.36f, 0.78f, 0.51f);
        static readonly Color dust = new Color(0.86f, 0.80f, 0.68f, 0.32f), steam = new Color(0.96f, 0.97f, 1f, 0.42f), crumbs = new Color(0.55f, 0.72f, 0.32f);
        // What cars and clothes come in: the same as in things.py.
        static readonly string[] cars = { "#d8443a", "#3b76c4", "#f1c33c", "#5fa35a", "#e88a3c", "#f3ead8" }, clothes = { "#d8443a", "#3b76c4", "#f1c33c", "#5fa35a", "#e88a3c", "#8a5fb0", "#4fa7ad", "#f3ead8" };
        static readonly string[] stones = { "#ff3b5c", "#2fd06a", "#38a3ff", "#ffb02e", "#c25bff", "#27e0d0" };

        sealed class Stuff { public Transform Joint; public MeshRenderer Look; public Color One, Two; public float Flat = -1f, High, Bounce; public bool Lamp; }

        /// <summary>How long all is dark for whoever has been squashed: until the hand is out of the way.</summary>
        public const float Dark = 0.6f;

        readonly Transform root;
        readonly int big;
        readonly Color[] colors = Make.PlayerColors;
        readonly Camera[] cams = new Camera[2];
        readonly PostFx[] posts = new PostFx[2];
        readonly TownEye[] eyes = { new TownEye(), new TownEye() };
        readonly TownPeople people;
        readonly TownAudio audio;
        readonly TownHud hud;
        readonly Transform[] roofs = new Transform[Town.Houses.Length], houses = new Transform[Town.Houses.Length];
        readonly MeshRenderer[] tops = new MeshRenderer[Town.Houses.Length];
        readonly float[] rattled = new float[Town.Houses.Length];
        readonly Stuff[] stuff = new Stuff[Town.Things.Length];
        readonly Transform[] wagons = new Transform[Rules.Wagons], gems = new Transform[Rules.Gems];
        readonly Transform decoy, key;
        readonly MeshRenderer aim, under, hint, ripple;
        readonly List<Mesh> made = new List<Mesh>();

        TownState now = new TownState();
        int heard = -1;
        float over, puff, quake, tipped, wound, bob, flash, step;
        Vector2 aimed;
        float side = float.NaN; // the last shot: how far round the tiny one, away from straight across from the giant
        bool above;

        int Small => 1 - big;
        static bool Linear => QualitySettings.activeColorSpace == ColorSpace.Linear;
        static Vector3 V(Vector2 p, float high = 0f) => new Vector3(p.x, high, p.y);
        static float Smooth(float from, float to, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));

        /// <summary>Always the same for the same thing: which of its models it is, which colour.</summary>
        static int Any(int i, int salt, int of) { uint h = (uint)(i * 73856093 ^ salt * 19349663); h ^= h >> 13; h *= 1274126177u; h ^= h >> 16; return (int)(h % (uint)of); }

        public TownView(Transform root, int big)
        {
            this.root = root;
            this.big = big;
            Make.Atmosphere(new Color(0.62f, 0.64f, 0.68f), new Color(0.52f, 0.48f, 0.44f), new Color(0.36f, 0.30f, 0.24f), Color.black, 0f); // for dust and smoke
            var sun = Make.Sun(root, new Color(1f, 0.945f, 0.84f), 1.2f, Quaternion.LookRotation(-sunAt).eulerAngles);
            sun.name = "Daylight";
            sun.shadowStrength = 0.94f; sun.shadowBias = 0.05f; sun.shadowNormalBias = 0.4f;

            foreach (string part in new[] { "TableTop", "Walls" }) Still("Room", part, -1, false);
            foreach (string part in new[] { "Ground", "Rails", "Rim", "Hill", "Fountain" }) Still("Town", part, part == "Hill" ? Town.Hill : -1, part != "Ground");
            for (int i = 0; i < Town.Houses.Length; i++)
            {
                var h = Town.Houses[i];
                if (h.Fixed) continue;
                houses[i] = TownLook.Joint(h.Name, root);
                TownLook.Paint(TownLook.Part("Town", h.Name, houses[i]), Color.white, Color.white, i);
                TownLook.Paint(TownLook.Part("Town", h.Name + "In", houses[i]), Color.white, Color.white, i);
                Still("Town", h.Name + "Floor", i, false);
                roofs[i] = TownLook.Joint(h.Name + "'s roof", root, V(h.Mid, h.Tall));
                tops[i] = TownLook.Part("Town", h.Name + "Roof", roofs[i]);
                tops[i].shadowCastingMode = ShadowCastingMode.TwoSided;
                TownLook.Paint(tops[i], Color.white, Color.white, i);
            }
            for (int i = 0; i < stuff.Length; i++) stuff[i] = Put(i);
            Grass();

            string[] parts = { "Loco", "Wagon", "Wagon", "Wagon" };
            for (int i = 0; i < wagons.Length; i++)
            {
                wagons[i] = TownLook.Joint(i == 0 ? "Engine" : "Wagon " + i, root);
                TownLook.Paint(TownLook.Part("Props", parts[i], wagons[i]), Make.Hex(i == 0 ? "#b8342c" : cars[(i * 2 + 1) % cars.Length]), Make.Hex("#f1c33c"));
                if (i == 1 || i == 3) TownLook.Paint(TownLook.Part("Props", i == 1 ? "Hay" : "Logs", wagons[i]), Color.white, Color.white);
            }
            for (int i = 0; i < gems.Length; i++)
            {
                gems[i] = TownLook.Joint("Gem " + i, root);
                var stone = Make.Hex(stones[i % stones.Length]);
                TownLook.Paint(TownLook.Part("Props", "Gem", gems[i]), stone, stone);
                Looks.Glow(gems[i], Vector3.zero, 1.7f, new Color(stone.r, stone.g, stone.b, 0.30f), "Shine");
            }
            decoy = TownLook.Joint("Decoy", root);
            TownLook.Paint(TownLook.Part("Props", "Decoy", decoy), colors[Small], Make.Hex("#f3ead8"));
            key = TownLook.Joint("Key", decoy, TownLook.Pivot("Props", "Key"));
            TownLook.Paint(TownLook.Part("Props", "Key", key), Make.Hex("#d9b04a"), Color.white);

            people = new TownPeople(root, big);
            aim = TownLook.Flat("Aim", root);
            under = TownLook.Flat("Under the roof", root);
            hint = TownLook.Flat("Somewhere here", root);
            ripple = TownLook.Flat("Somewhere here, ripple", root);

            // Neither sees their own body, and only the giant sees where their hand would come down and roughly where a gem has gone.
            TownLook.Layer(people.Big.Root, Make.PrivateLayer(Small));
            TownLook.Layer(people.Small.Root, Make.PrivateLayer(big));
            aim.gameObject.layer = under.gameObject.layer = hint.gameObject.layer = ripple.gameObject.layer = Make.PrivateLayer(big);

            for (int i = 0; i < 2; i++)
            {
                int player = i;
                var cam = cams[i] = Make.Cam(root, i == big ? "Giant's eyes" : "Tiny one's eyes", new Color(0.36f, 0.33f, 0.30f));
                cam.nearClipPlane = i == big ? 1f : 0.05f;
                cam.farClipPlane = 900f;
                cam.cullingMask = ~(1 << Make.PrivateLayer(1 - i));
                cam.gameObject.AddComponent<PlayerView>().Player = i;
                var lens = cam.gameObject.AddComponent<TownLens>();
                lens.Before = () => Seen(player);
                lens.After = Unseen;
                var post = posts[i] = cam.GetComponent<PostFx>();
                post.Set(Linear ? 0.42f : 0.34f, 1f, i == big ? 0.34f : 0.26f, 1.12f, 0.10f);
                post.Occlusion = 0.4f;
            }
            audio = new TownAudio(root.gameObject);
            hud = new TownHud(OnScreen);
            root.gameObject.AddComponent<TownEnd>().Then = () => { people.Drop(); foreach (var m in made) Object.Destroy(m); Unseen(); };
        }

        void Still(string file, string part, int house, bool casts)
        {
            var r = TownLook.Part(file, part, root);
            if (!casts) r.shadowCastingMode = ShadowCastingMode.Off;
            TownLook.Paint(r, Color.white, Color.white, house);
        }

        Stuff Put(int i)
        {
            var t = Town.Things[i];
            string part = t.What == Kind.Oak ? "Oak" + Any(i, 1, 3) : t.What == Kind.Bush ? "Bush" + i % 2 : t.What == Kind.Figure ? "Figure" + i % 4 : t.What.ToString();
            var s = new Stuff { Joint = TownLook.Joint(part, root, V(t.At)), High = Town.Of(t.What).High, Lamp = t.What == Kind.Lamp };
            s.Joint.localRotation = Quaternion.Euler(0f, t.Turn, 0f);
            s.One = Make.Hex(t.What == Kind.Car || t.What == Kind.Van ? cars[Any(i, 2, cars.Length)] : clothes[Any(i, 3, clothes.Length)]);
            s.Two = Make.Hex(clothes[(Any(i, 3, clothes.Length) + 1 + Any(i, 4, clothes.Length - 1)) % clothes.Length]);
            s.Look = TownLook.Part("Props", part, s.Joint);
            TownLook.Paint(s.Look, s.One, s.Two, t.In);
            return s;
        }

        /// <summary>Tufts of grass all over the lawns, put together to a few meshes.</summary>
        void Grass()
        {
            var tufts = new[] { TownLook.File("Props")["Tuft0"], TownLook.File("Props")["Tuft1"], TownLook.File("Props")["Tuft2"] };
            var luck = new System.Random(11);
            float Any01() => (float)luck.NextDouble();
            const int across = 4, along = 2;
            var chunks = new List<CombineInstance>[across * along];
            for (int i = 0; i < chunks.Length; i++) chunks[i] = new List<CombineInstance>();
            for (float x = -Town.East + 1f; x < Town.East - 0.8f; x += 0.92f)
                for (float y = -Town.North + 1f; y < Town.North - 0.8f; y += 0.92f)
                {
                    var p = new Vector2(x + (Any01() - 0.5f) * 0.9f, y + (Any01() - 0.5f) * 0.9f);
                    int which = Any01() < 0.12f ? 2 : Any01() < 0.45f ? 1 : 0;
                    float size = 0.75f + 0.7f * Any01(), turn = 360f * Any01();
                    if (!Town.Grassy(p)) continue;
                    var one = tufts[which];
                    int c = Mathf.Clamp((int)((p.x + Town.East) / (2f * Town.East) * across), 0, across - 1) + across * (p.y > 0f ? 1 : 0);
                    chunks[c].Add(new CombineInstance { mesh = one.Mesh, transform = Matrix4x4.TRS(V(p), Quaternion.Euler(0f, turn, 0f), Vector3.one * size) * Matrix4x4.TRS(Vector3.zero, one.Rest, one.Scale) });
                }
            foreach (var c in chunks)
            {
                if (c.Count == 0) continue;
                var m = new Mesh { name = "Grass", indexFormat = IndexFormat.UInt32 };
                m.CombineMeshes(c.ToArray(), true, true);
                made.Add(m);
                var go = TownLook.Joint("Grass", root).gameObject;
                go.AddComponent<MeshFilter>().sharedMesh = m;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = TownLook.Get("TownSolid");
                r.shadowCastingMode = ShadowCastingMode.Off;
                TownLook.Quiet(r);
            }
        }

        /// <summary>Where on a player's part of the screen a spot is, from 0 to 1, y down. False if it's behind them.</summary>
        bool OnScreen(int player, Vector3 at, out Vector2 where)
        {
            var q = cams[player].WorldToViewportPoint(at);
            where = new Vector2(q.x, 1f - q.y);
            return q.z > 0f;
        }

        // ---------------------------------------------------------------- every frame

        /// <summary>newest: online, for the joiner, the last that came in; they turn their own head from that.</summary>
        public void Update(TownState s, float dt, TownState newest = null)
        {
            now = s;
            float going = dt * Mathf.Min(1f, s.Pace <= 0f ? 0f : s.Pace);
            if (s.Outcome != 0) over += going;

            if (heard < 0 || s.MomentCount < heard) heard = s.MomentCount;
            for (int n = Mathf.Max(heard, s.MomentCount - TownSim.Kept); n < s.MomentCount; n++)
            {
                var m = s.Moments[n % TownSim.Kept];
                React(s, m);
                audio.React(s, m);
                hud.React(s, m);
            }
            heard = s.MomentCount;

            quake = Mathf.MoveTowards(quake, 0f, going * 1.6f);
            flash = Mathf.MoveTowards(flash, 0f, going * 5f);
            Roofs(s, going);
            people.Update(s, over, going);
            Things(s, going);
            Roll(s, going);
            Gems(s, going);
            Look(s, going, newest);
            Marks(s);
            audio.Update(s, eyes, over, dt);
        }

        public void DrawHud(TownState s) => hud.Draw(s, over);

        void Roofs(TownState s, float dt)
        {
            var g = s.Giant;
            people.Holding = false;
            for (int i = 0; i < roofs.Length; i++)
            {
                if (roofs[i] == null) continue;
                var h = Town.Houses[i];
                float lift = g.Roof == i ? g.Lift : 0f;
                rattled[i] = Mathf.MoveTowards(rattled[i], 0f, dt * 2.5f);
                float k = rattled[i] * rattled[i], jolt = k * Mathf.Sin(s.Time * 60f);
                houses[i].localScale = new Vector3(1f, 1f - 0.03f * k * Mathf.Abs(Mathf.Sin(s.Time * 38f)), 1f);
                var home = V(h.Mid, h.Tall + 0.10f * Mathf.Abs(jolt));
                if (lift <= 0f) { roofs[i].SetPositionAndRotation(home, Quaternion.Euler(1.2f * jolt, 0f, 1.6f * jolt)); if (tops[i].shadowCastingMode == ShadowCastingMode.Off) tops[i].shadowCastingMode = ShadowCastingMode.TwoSided; continue; }

                // Up, and then out of the way, to the giant's left.
                Vector2 stand = g.Stand, ahead = (h.Mid - stand).normalized, left = new Vector2(-ahead.y, ahead.x);
                float up = Smooth(0f, 0.6f, lift), away = Smooth(0.25f, 1f, lift), shake = Mathf.Sin(s.Time * 2.3f);
                var to = V(Vector2.Lerp(h.Mid, stand, 0.42f) + left * 15f, 14f + 0.3f * shake);
                var at = Vector3.Lerp(home + Vector3.up * 7f * up, to, away);
                roofs[i].SetPositionAndRotation(at, Quaternion.AngleAxis(20f * away + shake * away, V(ahead)));
                var mode = lift > 0.3f ? ShadowCastingMode.Off : ShadowCastingMode.TwoSided;
                if (tops[i].shadowCastingMode != mode) tops[i].shadowCastingMode = mode;
                people.Holding = true;
                people.Held = roofs[i].TransformPoint(new Vector3(0f, h.Ridge - h.Tall, 0f));
            }
        }

        void Things(TownState s, float dt)
        {
            for (int i = 0; i < stuff.Length; i++)
            {
                var o = stuff[i];
                // What went flat together with the tiny one would lie on top of them.
                bool clear = s.Outcome == 1 && s.Broken[i] && (Town.Things[i].At - s.Runner.At).magnitude < Town.Things[i].Half.magnitude + 1.2f;
                if (o.Look.enabled == clear) o.Look.enabled = !clear;
                if (!s.Broken[i])
                {
                    if (o.Flat >= 0f) { o.Flat = -1f; TownLook.Paint(o.Look, o.One, o.Two, Town.Things[i].In); }
                    float hop = quake > 0f ? 0.5f * quake * Mathf.Abs(Mathf.Sin(s.Time * 13f + i * 1.7f)) : 0f;
                    if (hop > 0f || o.Bounce > 0f) o.Joint.localPosition = V(Town.Things[i].At, hop);
                    o.Bounce = hop;
                    continue;
                }
                if (o.Flat > 0.9f) continue;
                if (o.Flat < 0f) { o.Flat = 0f; TownLook.Paint(o.Look, o.One, o.Two, Town.Things[i].In, o.Lamp ? 0f : 0.2f, 0f, 1f); }
                // Pressed flat: down at once, and then it settles.
                o.Flat = Mathf.Min(1f, o.Flat + dt * 1.6f);
                float k = Mathf.Clamp01(o.Flat * 11f), thin = Mathf.Min(0.16f / o.High, 0.12f), wobble = 0.10f * Mathf.Exp(-o.Flat * 7f) * Mathf.Abs(Mathf.Sin(o.Flat * 26f));
                o.Joint.localPosition = V(Town.Things[i].At, 0.01f + 0.002f * (i % 7));
                o.Joint.localScale = new Vector3(1f + 0.16f * k, Mathf.Lerp(1f, thin + wobble, k), 1f + 0.16f * k);
            }
        }

        void Roll(TownState s, float dt)
        {
            var t = s.Train;
            // Off the rails they lie on their sides; just before the end somebody sets them up again.
            tipped = Mathf.MoveTowards(tipped, t.Off > 0.5f ? 1f : 0f, dt * (t.Off > 0.5f ? 5f : 2.4f));
            float tip = tipped * tipped * (3f - 2f * tipped);
            for (int i = 0; i < wagons.Length; i++)
            {
                t.Wagon(i, out var at, out float yaw);
                float side = i % 2 == 0 ? 1f : -1f, rock = t.Speed > 0.5f ? 1.1f * Mathf.Sin(s.Time * 9f + i * 1.4f) : 0f;
                var off = TownSim.Heading(yaw + 90f) * (side * 0.7f * tip);
                wagons[i].SetPositionAndRotation(V(at + off, 0.55f * tip + 0.10f * quake * Mathf.Abs(Mathf.Sin(s.Time * 15f + i))), Quaternion.Euler(0f, yaw + 14f * side * tip, (rock - 78f * side) * (tip > 0f ? tip : 0f) + rock * (1f - tip)));
            }
            puff -= dt * (t.Speed > 0.5f ? 1f : 0.35f);
            if (puff > 0f || t.Off > 0f || s.Pace <= 0f) return;
            puff = 0.16f;
            t.Wagon(0, out var front, out float ahead);
            if (Town.HouseAt(front) >= 0) return;
            Fx.Smoke(root, V(front + TownSim.Heading(ahead) * 1.6f, 3.2f), steam, 0.5f, 2.2f, 1.5f, new Vector3(Random.Range(-0.3f, 0.3f), 2.2f, Random.Range(-0.3f, 0.3f)));
        }

        void Gems(TownState s, float dt)
        {
            for (int i = 0; i < gems.Length; i++)
            {
                bool there = !s.Got[i];
                if (gems[i].gameObject.activeSelf != there) gems[i].gameObject.SetActive(there);
                if (!there) continue;
                bool dug = s.Runner.Digging == i;
                float shake = dug ? 0.05f + 0.07f * s.Runner.Dug : 0f;
                gems[i].SetPositionAndRotation(s.GemAt(i) + new Vector3(Mathf.Sin(s.Time * 41f), 0f, Mathf.Sin(s.Time * 37f)) * shake + Vector3.up * (0.06f * Mathf.Sin(s.Time * 2.1f + i) + (dug ? 0.35f * s.Runner.Dug : 0f)), Quaternion.Euler(0f, s.Time * (dug ? 260f : 48f) + i * 40f, 8f));
            }
            bool on = s.Decoy.Left > 0f;
            if (decoy.gameObject.activeSelf != on) decoy.gameObject.SetActive(on);
            if (!on) return;
            wound += dt;
            decoy.SetPositionAndRotation(V(s.Decoy.At, 0.04f * Mathf.Abs(Mathf.Sin(wound * 17f))), Quaternion.Euler(0f, s.Decoy.Yaw, 7f * Mathf.Sin(wound * 17f)));
            key.localRotation = Quaternion.Euler(0f, 0f, wound * 420f);
        }

        // ---------------------------------------------------------------- eyes

        static Vector2 Mine(int player, TownState newest) => newest != null && player == 1 && NetSession.Instance != null ? NetSession.Instance.LookOffset : Vector2.zero;

        void Look(TownState s, float dt, TownState newest)
        {
            var from = newest ?? s;
            var r = s.Runner;
            var g = s.Giant;
            aimed = g.Aim;
            if (s.Outcome == 0)
            {
                var small = eyes[Small];
                var turned = Mine(Small, newest);
                float speed = r.Riding >= 0 ? 0f : r.Going.magnitude, high = r.Height;
                step += speed * dt;
                bob = Mathf.Lerp(bob, r.Down > 0f || r.Dive > 0f ? 0f : Mathf.Clamp01(speed / Rules.RunSpeed), 1f - Mathf.Exp(-10f * dt));
                var at = V(r.At, high + 0.035f * bob * Mathf.Sin(step * 5.2f));
                if (r.Riding >= 0) at = people.SmallAt + Vector3.up * (high - 0.02f);
                else if (r.Diving) at.y += 0.35f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(1f - (r.Dive - Rules.DiveLie) / Rules.DiveTime));
                small.At = at;
                small.Turn = Quaternion.Euler(Mathf.Clamp(from.Runner.Pitch + turned.y, -70f, 60f), from.Runner.Yaw + turned.x, (r.Down > 0f ? 16f * Mathf.Clamp01(r.Down * 5f) : 0f) + 0.7f * bob * Mathf.Sin(step * 2.6f));
                small.Fov = Mathf.Lerp(small.Fov, 72f + (r.Diving ? 9f : 0f), 1f - Mathf.Exp(-9f * dt));

                turned = Mine(big, newest);
                if (turned != Vector2.zero) aimed = from.Giant.Looked(new Vector2(turned.x, -turned.y));
                var huge = eyes[big];
                huge.At = g.Eye + new Vector3(0f, 0.5f * Mathf.Abs(g.Pace) / Rules.WalkSpeed * Mathf.Sin(s.Time * 13f), 0f);
                huge.Turn = Quaternion.LookRotation(V(aimed) - g.Eye, Vector3.up);
                huge.Fov = Mathf.Lerp(huge.Fov, Mathf.Lerp(56f, 47f, g.Lift), 1f - Mathf.Exp(-7f * dt));
            }
            else for (int i = 0; i < 2; i++) End(s, i, dt);

            for (int i = 0; i < 2; i++)
            {
                var e = eyes[i];
                e.Shake = Mathf.MoveTowards(e.Shake, 0f, dt * 1.9f);
                float k = e.Shake * e.Shake * (i == big && s.Outcome == 0 ? 0.35f : 1f), t = s.Time;
                var shaken = Quaternion.Euler(3.2f * k * Mathf.Sin(t * 53f), 3.2f * k * Mathf.Sin(t * 47f + 1f), 4.5f * k * Mathf.Sin(t * 41f + 2f));
                cams[i].transform.SetPositionAndRotation(e.At, e.Turn * shaken);
                cams[i].fieldOfView = Mathf.Clamp(e.Fov, 20f, 100f);
                bool tiny = i == Small, on = s.Outcome == 0;
                posts[i].Rush = tiny && on && r.Diving ? 0.35f : 0f;
                posts[i].Vignette = tiny ? 0.26f + 0.22f * (on ? Mathf.Max(r.Low * 0.6f, r.Sunk) : 0f) : 0.34f;
                posts[i].Fringe = tiny && on && r.Down > 0f ? 0.7f : 0f;
            }
        }

        /// <summary>Where the last shot is best taken from: with the giant in it if there's a way, and otherwise from above, clear of the walls.</summary>
        void Place(TownState s, Vector3 star, Vector2 out_)
        {
            side = 0f; above = false;
            for (int high = 0; high < 2; high++)
                for (int i = 0; i < 18; i++)
                {
                    float a = (i + 1) / 2 * 20f * (i % 2 == 0 ? 1f : -1f);
                    Vector2 way = TownSim.Heading(TownSim.Bearing(out_) + a), at = new Vector2(star.x, star.z) + way * 2.3f;
                    Vector3 eye = V(at, high == 0 ? 0.55f : 2.7f), head = star + Vector3.up * 0.7f;
                    if (!Town.Free(at, 0.6f, false, s.Broken) || !Town.Sees(eye, head, -1, s.Broken)) continue;
                    if (high == 0 && (Mathf.Abs(a) > 50f || !Town.Sees(s.Giant.Eye, eye, -1, s.Broken) || !Town.Sees(s.Giant.Eye, head, -1, s.Broken))) continue;
                    side = a; above = high == 1;
                    return;
                }
        }

        /// <summary>Round the tiny one, whatever has become of them, with the giant behind.</summary>
        void End(TownState s, int player, float dt)
        {
            var e = eyes[player];
            Vector3 star = people.SmallAt;
            Vector2 at = new Vector2(star.x, star.z), out_ = at - s.Giant.Stand;
            out_ = out_.sqrMagnitude > 1f ? out_.normalized : -s.Giant.Stand.normalized;
            int house = Town.HouseAt(at);
            Vector3 to, look;
            if (s.Outcome == 1)
            {
                float a = 40f + over * 22f;
                var way = TownSim.Heading(TownSim.Bearing(out_) + a);
                to = star + V(way * 2.0f, 2.1f);
                look = star + Vector3.up * 0.1f;
                if (player == big && over < 1.7f) { to = Vector3.Lerp(s.Giant.Eye, to, Smooth(0.7f, 1.7f, over)); }
                if (player == Small && over < Dark) { to = star + new Vector3(0f, 0.12f, 0f); look = to + Vector3.up + V(out_) * -0.2f; }
            }
            else
            {
                bool roof = house >= 0 && !Town.Houses[house].Fixed;
                if (float.IsNaN(side)) { if (roof) side = 0f; else Place(s, star, out_); }
                var way = TownSim.Heading(TownSim.Bearing(out_) + side + (side == 0f && !above ? 16f : 7f) * Mathf.Sin(over * 0.6f));
                to = star + V(way * (roof ? 2.6f : 2.3f), roof ? 1.5f : above ? 2.7f : 0.55f);
                look = star + Vector3.up * (roof ? 1.2f : above ? 0.5f : 1.5f);
                if (roof && tops[house].enabled) { tops[house].enabled = false; }
            }
            var turn = Quaternion.LookRotation(look - to, Vector3.up);
            bool cut = over < dt * 1.5f && player == Small || player == Small && s.Outcome == 1 && over >= Dark && over - dt < Dark;
            float k = cut ? 1f : 1f - Mathf.Exp(-(player == Small ? 14f : 9f) * dt);
            e.At = Vector3.Lerp(e.At, to, k);
            e.Turn = Quaternion.Slerp(e.Turn, turn, k);
            e.Fov = Mathf.Lerp(e.Fov, 58f, k);
            if (over <= 0.05f) return;
            cams[player].nearClipPlane = 0.08f;
            if (player == Small || (e.At - s.Giant.Eye).magnitude > 32f) cams[player].cullingMask = ~0; // the giant has to get out of their own head first
        }

        /// <summary>Where the hand would come down, the house whose roof they could lift, and roughly where the last gem went.</summary>
        void Marks(TownState s)
        {
            var g = s.Giant;
            hint.enabled = ripple.enabled = s.Outcome == 0 && s.Hint.Left > 0f;
            if (hint.enabled)
            {
                // A ring, with ripples going out from its edge: nothing points at the middle, since that isn't where they are.
                float shown = Mathf.Clamp01(s.Hint.Left / 1.2f) * Mathf.Clamp01((Rules.HintTime - s.Hint.Left) * 4f), out_ = Mathf.Repeat((Rules.HintTime - s.Hint.Left) / 1.1f, 1f);
                hint.transform.position = ripple.transform.position = V(s.Hint.At, 0.09f);
                float wide = Rules.HintWide, wider = wide + 2.2f * out_;
                TownLook.Mark(hint, new Color(1f, 0.80f, 0.28f, 0.95f * shown), Vector2.one * wide, wide, 0.7f);
                TownLook.Mark(ripple, new Color(1f, 0.80f, 0.28f, 0.6f * shown * (1f - out_)), Vector2.one * wider, wider, 0.7f);
            }
            bool on = s.Outcome == 0 && g.Doing == Strike.None && g.Hurt <= 0f;
            aim.enabled = on;
            var own = colors[big];
            if (on)
            {
                var over_ = g.InReach(aimed);
                bool flat = s.Fits;
                aim.transform.SetPositionAndRotation(V(over_, 0.07f), Quaternion.LookRotation(V(over_ - g.Stand)));
                TownLook.Mark(aim, new Color(1f, 1f, 1f, 0.85f), flat ? new Vector2(Rules.PalmWide, Rules.PalmLong) : Vector2.one * Rules.FingerWide, flat ? 1.5f : Rules.FingerWide, 0.55f);
            }
            under.enabled = s.Outcome == 0 && s.Liftable >= 0;
            if (!under.enabled) return;
            var h = Town.Houses[s.Liftable];
            under.transform.SetPositionAndRotation(V(h.Mid, h.Ridge + 0.5f), Quaternion.identity);
            TownLook.Mark(under, Color.Lerp(own, Color.white, 0.35f), (h.High - h.Low) / 2f + Vector2.one * 0.7f, 0.5f, 0.35f);
        }

        /// <summary>Just before a camera draws: what's different for each.</summary>
        void Seen(int player)
        {
            var s = now;
            bool tiny = player == Small && s.Outcome == 0;
            float late = Mathf.Clamp01(1f - s.Clock / Rules.Seconds);
            Shader.SetGlobalVector(eyeId, new Vector4(tiny ? 1f : 0f, tiny ? 0.0042f : 0.0007f, s.Time, 0f));
            float high = Mathf.Max(0f, people.HandAt.y), dark = s.Outcome > 1 ? 0f : Mathf.Lerp(0.85f, 0.22f, Mathf.Clamp01(high / 15f));
            var way = people.HandWay;
            Shader.SetGlobalVector(handId, new Vector4(people.HandAt.x, people.HandAt.z, dark, 0.35f + 0.30f * high));
            Shader.SetGlobalVector(wayId, new Vector4(way.x, way.y, people.HandHalf.x, people.HandHalf.y));
            int open = s.Giant.Roof;
            bool shown = s.Outcome != 0 && open < 0;
            if (shown) open = Town.HouseAt(new Vector2(people.SmallAt.x, people.SmallAt.z));
            Shader.SetGlobalVector(openId, open >= 0 ? new Vector4(Town.Houses[open].Low.x, Town.Houses[open].Low.y, Town.Houses[open].High.x, Town.Houses[open].High.y) : new Vector4(999f, 999f, 999f, 999f));
            Shader.SetGlobalVector(stateId, new Vector4(shown ? 1f : Smooth(0.1f, 0.7f, s.Giant.Lift), late * 0.75f, flash * 0.5f, 0f));

            // The kids' own shader has a light for the stage, and this is another one. Whoever sees the tiny one sees them in the light that's there.
            var p = new Vector2(people.SmallAt.x, people.SmallAt.z);
            float lit = player == big || s.Outcome != 0 ? (s.Indoors(p) && s.Outcome == 0 ? 0.6f : 1f) * (1f - 0.4f * s.Runner.Sunk) : 0.95f;
            Shader.SetGlobalVector(stageId, new Vector4(1f, 0f, 0f, 1f));
            Shader.SetGlobalVector(keyId, new Vector4(1.0f, 0.93f, 0.82f, 0f) * lit);
            Shader.SetGlobalVector(leftId, new Vector4(0.50f, 0.56f, 0.64f, 0f) * lit);
            Shader.SetGlobalVector(rightId, new Vector4(0.62f, 0.55f, 0.46f, 0f) * lit);
        }

        /// <summary>The living room has its own light back.</summary>
        static void Unseen() => Shader.SetGlobalVector(stageId, Vector4.zero);

        // ---------------------------------------------------------------- things that happen

        /// <summary>The nearer, the worse.</summary>
        void Shake(Vector2 at, float amount, float reach)
        {
            float far = (now.Runner.At - at).magnitude;
            eyes[Small].Shake = Mathf.Max(eyes[Small].Shake, amount * Mathf.Clamp01(1.15f - far / reach));
            eyes[big].Shake = Mathf.Max(eyes[big].Shake, amount * 0.35f);
        }

        void Bits(Vector2 at, float high, Color c, int count, float size, float speed)
        {
            for (int i = 0; i < count; i++)
            {
                var way = Random.insideUnitSphere;
                Fx.Mote(root, V(at, high) + way * 0.5f, Make.Vary(c, 0.2f), Vector3.one * (size * Random.Range(0.5f, 1.2f)), new Vector3(way.x, Mathf.Abs(way.y) + 0.6f, way.z) * speed, Random.Range(0.6f, 1.2f), 400f);
            }
        }

        void Puffs(Vector2 at, float wide, int count, float size)
        {
            for (int i = 0; i < count; i++)
            {
                var way = TownSim.Heading(360f * i / count + Random.Range(-12f, 12f));
                Fx.Smoke(root, V(at + way * wide, 0.25f), dust, size * 0.45f, size * 1.5f, Random.Range(0.7f, 1.2f), V(way * Random.Range(2.5f, 5f), 0.6f), 2.6f);
            }
        }

        void React(TownState s, Moment m)
        {
            int n = Mathf.RoundToInt(m.What);
            switch (m.Kind)
            {
                case Happening.Step: if (m.What >= 1f && Random.value < 0.5f) Fx.Smoke(root, V(m.At, 0.06f), dust, 0.07f, 0.25f, 0.45f, Vector3.up * 0.3f); break;
                case Happening.Dive: case Happening.Climb: case Happening.Drop: case Happening.Off: Puffs(m.At, 0.15f, 5, 0.32f); break;
                case Happening.Knocked: case Happening.Bumped: Puffs(m.At, 0.2f, 6, 0.4f); eyes[Small].Shake = Mathf.Max(eyes[Small].Shake, 0.8f); break;
                case Happening.Gem:
                    flash = 0.6f;
                    for (int i = 0; i < 14; i++) Fx.Ember(root, V(m.At, 0.7f), Color.Lerp(Make.Hex(stones[(n + i) % stones.Length]), Color.white, 0.3f), Random.Range(0.05f, 0.11f), Random.Range(0.4f, 0.8f), Random.onUnitSphere * 2.2f + Vector3.up * 1.5f, 5f);
                    break;
                case Happening.Slap: Puffs(m.At, 2.8f, 14, 1.5f); Shake(m.At, 1f, 16f); break;
                case Happening.Poke: Puffs(m.At, 0.8f, 7, 0.9f); Shake(m.At, 0.7f, 10f); break;
                case Happening.Thump:
                    quake = 1f;
                    Puffs(m.At, 2.2f, 18, 1.8f);
                    Fx.Shockwave(root, V(m.At, 0.2f), new Color(1f, 1f, 1f, 0.35f), 1.5f, 26f, 0.7f);
                    Shake(m.At, 1.15f, 60f);
                    break;
                case Happening.Knock:
                {
                    int h = Town.HouseAt(m.At);
                    if (h >= 0) { rattled[h] = 1f; Puffs(m.At, 1.5f, 8, 1f); Bits(m.At, Town.Houses[h].Ridge, dust, 6, 0.18f, 2.5f); }
                    Shake(m.At, 0.85f, 9f);
                    break;
                }
                case Happening.Broke:
                    if (n >= 0 && n < stuff.Length)
                    {
                        var k = Town.Things[n].What;
                        bool green = k == Kind.Oak || k == Kind.Pine || k == Kind.Bush;
                        Bits(m.At, 0.8f, green ? crumbs : stuff[n].One, green ? 16 : 10, green ? 0.20f : 0.16f, 5f);
                        if (k == Kind.Lamp) Fx.Sparks(root, V(m.At, 2f), new Color(1f, 0.85f, 0.4f), 14, 5f, 0.06f);
                    }
                    break;
                case Happening.RoofUp: case Happening.RoofDown:
                    if (n < 0 || n >= Town.Houses.Length) break;
                    if (m.Kind == Happening.RoofDown) rattled[n] = 0.8f;
                    var b = Town.Houses[n];
                    for (int i = 0; i < 10; i++) { float a = i * 0.628f; Fx.Smoke(root, V(b.Mid, b.Tall) + new Vector3(Mathf.Sin(a) * (b.High.x - b.Low.x), 0f, Mathf.Cos(a) * (b.High.y - b.Low.y)) * 0.5f, dust, 0.5f, 1.3f, 0.8f, new Vector3(Mathf.Sin(a), 0.4f, Mathf.Cos(a)) * 1.6f, 2f); }
                    Shake(b.Mid, 0.5f, 8f);
                    break;
                case Happening.Derailed:
                    Fx.Sparks(root, V(m.At, 0.6f), new Color(1f, 0.8f, 0.4f), 26, 7f, 0.09f);
                    Puffs(m.At, 1.2f, 10, 1.2f);
                    break;
                case Happening.Whistle:
                    for (int i = 0; i < 6; i++) Fx.Smoke(root, V(m.At, 3.2f), steam, 0.3f, 1.4f, 0.9f, new Vector3(Random.Range(-1f, 1f), 3.5f, Random.Range(-1f, 1f)));
                    break;
                case Happening.Walked: eyes[Small].Shake = Mathf.Max(eyes[Small].Shake, 0.28f); break;
                case Happening.Squashed:
                    Fx.Shockwave(root, V(m.At, 0.15f), Color.Lerp(colors[Small], Color.white, 0.4f), 0.5f, 5f, 0.45f);
                    Bits(m.At, 0.3f, colors[Small], 26, 0.13f, 4.5f);
                    eyes[0].Shake = eyes[1].Shake = 1.2f;
                    break;
                case Happening.Enough:
                    for (int i = 0; i < 40; i++) Fx.Mote(root, V(m.At, 1.2f) + Random.insideUnitSphere * 0.5f, Make.Hex(stones[i % stones.Length]), Vector3.one * Random.Range(0.04f, 0.09f), Random.insideUnitSphere * 2.5f + Vector3.up * 4f, 1.8f, 300f);
                    break;
            }
        }
    }
}
