using Push.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Push
{
    /// <summary>
    /// Draws a Scene: the machine, everything that moves on it, and the coins, all of them in two or three goes. It doesn't know
    /// whether that came from the game itself or over the line.
    /// </summary>
    public sealed class PushView
    {
        const int Batch = 500;
        /// <summary>How far the machine is tipped when somebody tilts it, in degrees.</summary>
        const float Tip = 2.6f;

        readonly Transform root;
        readonly Transform statue;
        readonly Transform[] rams = new Transform[2], gates = new Transform[2], chutes = new Transform[2];
        readonly PushCamera[] eyes = new PushCamera[2];
        readonly PushFx fx = new PushFx();
        readonly PushAudio audio;
        readonly Mesh air;

        // The coins
        static readonly Color[] Metals = { new Color(1f, 0.76f, 0.36f), new Color(1f, 0.70f, 0.28f), new Color(0.98f, 0.80f, 0.46f), new Color(0.95f, 0.62f, 0.34f), new Color(0.90f, 0.88f, 0.84f) };
        static readonly int coin = Shader.PropertyToID("_Coin");
        readonly Mesh coinMesh;
        readonly Matrix4x4[] places = new Matrix4x4[Batch];
        readonly Vector4[] looks = new Vector4[Batch];
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Vector4[] metal = new Vector4[Scene.Most];
        readonly float[] open = new float[Scene.Most];
        readonly Scene.Is[] was = new Scene.Is[Scene.Most];
        const int GridX = 38, GridZ = 80;
        const float Cell = 0.22f;
        readonly float[] top = new float[GridX * GridZ];

        readonly float[] recoil = new float[2], pull = new float[2], aim = new float[2];
        readonly bool[] ramming = new bool[2];
        float time, beat, crumbs, glow;

        // For what is written on the screen: since when, in seconds
        public readonly float[] SinceBlocked = new float[2], SinceSmashed = new float[2], SinceClang = new float[2], SinceEmpty = new float[2], SinceNotYet = new float[2], SinceCaught = new float[2], SinceFlat = new float[2];
        public readonly int[] Refused = new int[2], Haul = new int[2], Used = new int[2];
        public float SinceRush, SinceEdge;
        public int EdgeOf;

        public Camera Eye(int p) => eyes[p].Camera;

        public PushView(Transform parent)
        {
            root = new GameObject("Machine").transform;
            root.SetParent(parent, false);
            PushLook.SetPictures();
            Thing("Machine", PushLook.Solid(0), false);
            Thing("Rail", PushLook.Solid(0), false);
            Thing("Ends", PushLook.Solid(2), false);
            Thing("Signs", PushLook.Solid(2, "Sign"), false);
            Thing("Panels", PushLook.Solid(0, "Panels"), false);
            Thing("Flat", PushLook.Solid(1, "Table"), false);
            statue = Thing("Statue", PushLook.Solid(4), true);
            for (int p = 0; p < 2; p++)
            {
                rams[p] = Thing("Ram", PushLook.Solid(3, null, p), true);
                gates[p] = Thing("Gate", PushLook.Solid(0, null, p), true);
                chutes[p] = Thing("Chute", PushLook.Solid(0, null, p), true);
                if (p == 1) rams[p].localRotation = gates[p].localRotation = chutes[p].localRotation = Quaternion.Euler(0f, 180f, 0f);
                eyes[p] = new PushCamera(parent, p);
            }

            // The room it stands in: a box that is always round whoever looks
            air = new Mesh { name = "Push air", vertices = new[] { new Vector3(-1f, -1f, -1f), new Vector3(1f, -1f, -1f), new Vector3(1f, 1f, -1f), new Vector3(-1f, 1f, -1f), new Vector3(-1f, -1f, 1f), new Vector3(1f, -1f, 1f), new Vector3(1f, 1f, 1f), new Vector3(-1f, 1f, 1f) }, triangles = new[] { 0, 1, 2, 0, 2, 3, 4, 6, 5, 4, 7, 6, 0, 4, 5, 0, 5, 1, 3, 2, 6, 3, 6, 7, 0, 3, 7, 0, 7, 4, 1, 5, 6, 1, 6, 2 } };
            air.bounds = new Bounds(Vector3.zero, Vector3.one * 400f);

            // The only lamp of Unity's: it does nothing but throw shadows (see Push.cginc for the rest)
            var sun = Make.Sun(parent, Color.white, 1f, Quaternion.LookRotation(new Vector3(-0.30f, -1f, 0.12f)).eulerAngles);
            sun.shadowStrength = 0.86f; sun.shadowBias = 0.015f; sun.shadowNormalBias = 0.15f;
            RenderSettings.fog = false;

            coinMesh = PushLook.Model("Coin");
            var dice = new System.Random(5);
            for (int i = 0; i < metal.Length; i++)
            {
                double u = dice.NextDouble();
                var c = Metals[u < 0.34 ? 0 : u < 0.60 ? 1 : u < 0.84 ? 2 : u < 0.97 ? 3 : 4] * (0.92f + 0.16f * (float)dice.NextDouble());
                metal[i] = new Vector4(Mathf.Min(1f, c.r), Mathf.Min(1f, c.g), Mathf.Min(1f, c.b), 1f);
            }
            audio = new PushAudio(root.gameObject);
        }

        Transform Thing(string model, Material m, bool shadow)
        {
            var go = new GameObject(model);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = PushLook.Model(model);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = true;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go.transform;
        }

        /// <summary>A round begins. arrived: it has been going on for a while.</summary>
        public void Reset(bool arrived)
        {
            PushLook.Reset();
            fx.Clear();
            for (int i = 0; i < was.Length; i++) { was[i] = Scene.Is.Nothing; open[i] = 1f; }
            for (int p = 0; p < 2; p++)
            {
                SinceBlocked[p] = SinceSmashed[p] = SinceClang[p] = SinceEmpty[p] = SinceNotYet[p] = SinceCaught[p] = SinceFlat[p] = 99f;
                Haul[p] = Used[p] = 0; recoil[p] = pull[p] = 0f; ramming[p] = false;
                eyes[p].Jump(arrived);
            }
            SinceRush = SinceEdge = 99f;
        }

        public void Destroy()
        {
            fx.Destroy();
            if (air != null) Object.Destroy(air);
        }

        static float Any(float a, float b) => Random.Range(a, b);

        // ---------------------------------------------------------------- what happens

        public void Happen(Scene s, Sim.Event e)
        {
            int who = Mathf.Clamp(e.Who, 0, 1), other = 1 - who;
            float way = Game.Way(who);
            var c = PushLook.Of(who);
            var forth = new Vector3(0f, 0f, way);
            bool act = false;
            switch (e.Kind)
            {
                case Ev.Shot:
                    recoil[who] = 1f;
                    Used[who] |= 1;
                    fx.Add(PushFx.Kind.Glow, e.At + forth * 0.5f, forth * 6f, c, 0.45f, 0.4f, 0.12f);
                    break;
                case Ev.Ram:
                    act = true;
                    PushLook.Flash(e.At, c, 1.6f, 5f, 0.4f);
                    break;
                case Ev.Thud:
                    // At the end of its way, or against something that stood in it
                    float reached = Mathf.Abs(-way * Rules.HalfLong - e.At.z);
                    bool stopped = s.Sides[other].GateUp > 0.4f && reached < Rules.RamReach - 0.4f && way * (s.Sides[other].GateZ - e.At.z) < 2.2f;
                    if (stopped)
                    {
                        SinceBlocked[other] = 0f;
                        fx.Sparks(new Vector3(e.At.x, 0.5f, s.Sides[other].GateZ), -forth * 6f, PushLook.Of(other), 26, 5f);
                        PushLook.Flash(e.At + Vector3.up, PushLook.Of(other), 2.4f, 6f, 0.4f);
                    }
                    for (int k = 0; k < 2; k++) eyes[k].Shake(stopped ? 0.55f : k == other ? 0.45f : 0.35f);
                    fx.Dust(e.At - Vector3.right * Rules.RamHalf, e.At + Vector3.right * Rules.RamHalf, Color.white, 14, 2.2f);
                    break;
                case Ev.Clang:
                    SinceClang[who] = 0f;
                    for (int k = 0; k < 2; k++) eyes[k].Shake(0.8f);
                    PushLook.Flash(e.At + Vector3.up * 0.6f, PushLook.Gold, 4f, 7f, 0.45f);
                    fx.Sparks(e.At, forth * 5f, PushLook.Gold, 40, 6f);
                    fx.Ring(e.At + Vector3.up * 0.1f, PushLook.Gold, 0.4f, 6f, 0.4f);
                    break;
                case Ev.Gate:
                    act = true;
                    fx.Dust(e.At - Vector3.right * Rules.HalfWide, e.At + Vector3.right * Rules.HalfWide, Color.white, 18, 1.6f);
                    for (int k = 0; k < 12; k++) fx.Add(PushFx.Kind.Spark, e.At + Vector3.right * Any(-4f, 4f), new Vector3(Any(-1f, 1f), Any(3f, 7f), 0f), c, 0.04f, 0.5f, Any(0.2f, 0.5f), 16f);
                    PushLook.Flash(e.At, c, 1.4f, 6f, 0.35f);
                    break;
                case Ev.Smash:
                    SinceSmashed[who] = 0f;
                    for (int k = 0; k < 2; k++) eyes[k].Shake(0.9f);
                    PushLook.Flash(e.At + Vector3.up, Color.white, 4f, 8f, 0.4f);
                    fx.Sparks(e.At, forth * 9f, PushLook.Of(other), 50, 7f);
                    fx.Dust(e.At - Vector3.right * 2f, e.At + Vector3.right * 2f, Color.white, 16, 3f);
                    break;
                case Ev.Magnet: act = true; PushLook.Flash(e.At, PushLook.Pink, 1.8f, 7f, 0.6f); break;
                case Ev.Tilt: act = true; for (int k = 0; k < 2; k++) eyes[k].Shake(0.5f); break;
                case Ev.Big:
                    act = true;
                    eyes[who].Kick(0.35f);
                    PushLook.Flash(e.At, Color.white, 2f, 6f, 0.4f);
                    fx.Sparks(e.At, forth * 4f, PushLook.Gold, 20, 4f);
                    break;
                case Ev.Flat:
                    for (int k = 0; k < 2; k++) { eyes[k].Shake(0.5f); SinceFlat[k] = 0f; }
                    fx.Ring(e.At + Vector3.up * 0.1f, Color.white, 0.8f, 3.2f, 0.45f);
                    fx.Dust(e.At - Vector3.right, e.At + Vector3.right, Color.white, 12, 3f);
                    break;
                case Ev.Empty: SinceEmpty[who] = 0f; break;
                case Ev.NotYet: SinceNotYet[who] = 0f; Refused[who] = e.N; break;
                case Ev.Rush: SinceRush = 0f; for (int k = 0; k < 2; k++) eyes[k].Shake(0.3f); break;
                case Ev.Edge: SinceEdge = 0f; EdgeOf = who; break;
                case Ev.Won:
                    for (int k = 0; k < 3; k++) PushLook.Flash(new Vector3(k * 3f - 3f, 3f, e.At.z), k == 1 ? PushLook.Gold : c, 2.5f, 12f, 2.4f);
                    for (int k = 0; k < 5; k++) fx.Stars(new Vector3(Any(-3f, 3f), 2.5f, e.At.z * 0.8f + Any(-2f, 2f)), k % 2 == 0 ? PushLook.Gold : c, 26, 5f, 8f);
                    break;
            }
            if (act) Used[who] |= e.Kind == Ev.Ram ? 2 : e.Kind == Ev.Gate ? 4 : e.Kind == Ev.Magnet ? 8 : e.Kind == Ev.Tilt ? 16 : 32;
            audio.Happen(s, e);
        }

        // ---------------------------------------------------------------- every picture

        public void Draw(Scene s, bool started, float dt)
        {
            time += dt;
            for (int p = 0; p < 2; p++)
            {
                SinceBlocked[p] += dt; SinceSmashed[p] += dt; SinceClang[p] += dt; SinceEmpty[p] += dt; SinceNotYet[p] += dt; SinceCaught[p] += dt; SinceFlat[p] += dt;
                if (SinceCaught[p] > 1.1f) Haul[p] = 0;
            }
            SinceRush += dt; SinceEdge += dt;

            // Tipped about where it stands on the floor
            root.localRotation = Quaternion.Euler(s.Lean * Tip, 0f, 0f);
            statue.localPosition = s.At[0] - s.Turn[0] * Vector3.up * Rules.StatueH;
            statue.localRotation = s.Turn[0];
            for (int p = 0; p < 2; p++)
            {
                float way = Game.Way(p);
                var side = s.Sides[p];
                rams[p].localPosition = new Vector3(side.RamX, 0f, -way * (Rules.HalfLong + Rules.Gap) + way * side.Out);
                bool up = side.GateUp > 0.02f;
                if (gates[p].gameObject.activeSelf != up) gates[p].gameObject.SetActive(up);
                if (up) gates[p].localPosition = new Vector3(0f, (side.GateUp - 1f) * Rules.GateHigh, side.GateZ);
                recoil[p] = Mathf.MoveTowards(recoil[p], 0f, dt * 9f);
                chutes[p].localPosition = new Vector3(side.X, 0f, -way * (Rules.HalfLong + 0.2f + 0.16f * recoil[p]));
                pull[p] = Mathf.MoveTowards(pull[p], side.Magnet >= 0f && !s.Over ? 1f : 0f, dt * 4f);
                aim[p] = Mathf.MoveTowards(aim[p], started && !s.Over && GameManager.ViewportFor(p).HasValue ? 1f : 0f, dt * 2f);
                // It leaves sparks on both sides on its way out
                bool goes = side.Out > 0.05f && side.Out < Rules.Gap + Rules.RamReach - 0.1f;
                if (goes && !ramming[p]) eyes[p].Kick(0.3f);
                ramming[p] = goes;
                if (pull[p] > 0.3f && Random.value < dt * 50f)
                {
                    var mid = new Vector3(0f, 0.1f, -way * Rules.HalfLong * 0.5f);
                    var from = mid + new Vector3(Any(-3.8f, 3.8f), Any(1f, 2.6f), Any(-4f, 4f));
                    fx.Add(PushFx.Kind.Spark, from, (new Vector3(from.x, 0f, from.z) - from) * 2.2f, PushLook.Pink, 0.05f, 0.4f, 0.45f);
                }
            }
            glow = Mathf.MoveTowards(glow, s.Rushed && !s.Over ? 1f : 0f, dt);
            beat = audio.Beat;
            float danger = Mathf.Clamp01(Mathf.Abs(s.Statue.z) / Rules.HalfLong * 1.6f - 0.8f);
            PushLook.Set(time, beat, glow, new Vector4(s.Statue.x, s.Statue.y, s.Statue.z, danger), new Vector2(pull[0], pull[1]), new Vector4(s.Sides[0].X, s.Sides[1].X, aim[0], aim[1]), dt);

            Coins(s, dt);
            fx.Tick(dt);
            for (int p = 0; p < 2; p++)
            {
                eyes[p].Draw(s, s.Sides[p].X / Rules.ChuteReach, started, dt);
                if (!GameManager.ViewportFor(p).HasValue) continue;
                fx.Draw(p, eyes[p].Camera);
                Graphics.DrawMesh(air, Matrix4x4.identity, PushLook.Air, 0, eyes[p].Camera, 0, null, ShadowCastingMode.Off, false);
            }
            audio.Draw(s, started, dt);
        }

        static int Square(float x, float z)
        {
            int a = (int)(x / Cell + GridX * 0.5f), b = (int)(z / Cell + GridZ * 0.5f);
            return a < 0 || b < 0 || a >= GridX || b >= GridZ ? -1 : b * GridX + a;
        }

        static readonly Vector2[] Prints = { new Vector2(0f, 0f), new Vector2(0.6f, 0f), new Vector2(-0.6f, 0f), new Vector2(0f, 0.6f), new Vector2(0f, -0.6f) };
        static readonly Vector2[] Asks = { new Vector2(0f, 0f), new Vector2(0.7f, 0f), new Vector2(-0.7f, 0f), new Vector2(0f, 0.7f), new Vector2(0f, -0.7f), new Vector2(0.5f, 0.5f), new Vector2(-0.5f, 0.5f), new Vector2(0.5f, -0.5f), new Vector2(-0.5f, -0.5f) };

        void Coins(Scene s, float dt)
        {
            // How high the pile is everywhere: whatever lies below that gets less light
            System.Array.Clear(top, 0, top.Length);
            for (int i = 1; i < s.Count; i++)
            {
                if (s.What[i] == Scene.Is.Nothing) continue;
                var at = s.At[i]; float r = s.What[i] == Scene.Is.Big ? Rules.BigR : Rules.CoinR;
                foreach (var o in Prints) { int k = Square(at.x + o.x * r, at.z + o.y * r); if (k >= 0 && top[k] < at.y) top[k] = at.y; }
            }
            Matrix4x4 lean = root.localToWorldMatrix;
            bool leans = Mathf.Abs(s.Lean) > 1e-4f;
            float soon = 1f - Mathf.Exp(-dt * 14f);
            int n = 0;
            crumbs -= dt;
            for (int i = 1; i < s.Count; i++)
            {
                var what = s.What[i];
                if (what != was[i])
                {
                    if (what == Scene.Is.Nothing) Gone(s, i, was[i]);
                    was[i] = what;
                    open[i] = 1f;
                }
                if (what == Scene.Is.Nothing) continue;
                bool big = what == Scene.Is.Big;
                float r = big ? Rules.BigR : Rules.CoinR, h = big ? Rules.BigH : Rules.CoinH, hidden = 0f;
                var at = s.At[i];
                foreach (var o in Asks) { int k = Square(at.x + o.x * r, at.z + o.y * r); if (k >= 0) hidden += Mathf.Clamp01((top[k] - at.y - 0.05f) / 0.45f); }
                open[i] = Mathf.Lerp(open[i], 1f - 0.80f * Mathf.Min(1f, hidden / 9f * 1.5f), soon);
                var place = Matrix4x4.TRS(at, s.Turn[i], new Vector3(r, h / 0.94f, r));
                places[n] = leans ? lean * place : place;
                var m = big ? new Vector4(1f, 0.93f, 0.80f, 1f) : metal[i];
                m.w = open[i];
                looks[n++] = m;
                if (n == Batch) { Send(n); n = 0; }
                if (big && s.Speed[i] > 5f && crumbs <= 0f) { crumbs = 0.03f; fx.Add(PushFx.Kind.Star, at + Random.insideUnitSphere * 0.8f, Vector3.up * Any(0.5f, 2f), PushLook.Gold, Any(0.1f, 0.22f), 0.4f, 0.5f, 3f); }
            }
            if (n > 0) Send(n);
        }

        /// <summary>A coin has fallen over an edge: into somebody's tray.</summary>
        void Gone(Scene s, int i, Scene.Is what)
        {
            var at = s.At[i];
            if (Mathf.Abs(at.z) < Rules.HalfLong - 0.5f) return;
            int whose = at.z < 0f ? 0 : 1;
            Haul[whose] += what == Scene.Is.Big ? Rules.BigCost : 1;
            SinceCaught[whose] = 0f;
            at.y = Mathf.Max(at.y, -1.4f);
            fx.Add(PushFx.Kind.Star, at, Vector3.up * 3f, PushLook.Gold, 0.4f, 0.3f, 0.35f);
            audio.Caught(whose, Haul[whose]);
        }

        void Send(int n)
        {
            var m = PushLook.Coin;
            block.Clear();
            if (SystemInfo.supportsInstancing)
            {
                block.SetVectorArray(coin, looks);
                Graphics.DrawMeshInstanced(coinMesh, 0, m, places, n, block, ShadowCastingMode.On, true, 0);
                return;
            }
            for (int k = 0; k < n; k++) { block.SetVector(coin, looks[k]); Graphics.DrawMesh(coinMesh, places[k], m, 0, null, 0, block, ShadowCastingMode.On, true); }
        }
    }
}
