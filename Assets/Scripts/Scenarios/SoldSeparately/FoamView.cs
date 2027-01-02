using System.Collections.Generic;
using Den;
using Den.Sim;
using Foam.Sim;
using UnityEngine;

namespace Foam
{
    /// <summary>
    /// Everything you see of the game, on every machine: the yard, the two of them, the blaster and its darts, and where it points.
    /// It only looks at the game and never changes it. FoamView.Effects.cs has what happens when something does, FoamView.Toys.cs the toys to shoot.
    /// </summary>
    public sealed partial class FoamView
    {
        const int Darts = Game.MostDarts;

        readonly Transform root;
        readonly FoamCamera[] eyes = new FoamCamera[2];
        readonly FoamInk ink;
        readonly FoamInk[] own = new FoamInk[2], through = new FoamInk[2]; // what only one of them may see; the second kind through everything
        readonly FoamAudio audio;
        readonly Mesh[] meshes;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        // The blaster
        readonly Transform gun, drum, slide, trigger;
        readonly Renderer[][] loaded = new Renderer[Rules.Darts][];
        Vector3 gunWas, gunNow;
        Quaternion gunTurnWas = Quaternion.identity, gunTurnNow = Quaternion.identity;
        float drumTurn, slid;

        readonly Transform[] darts = new Transform[Darts];
        readonly Vector3[] dartWas = new Vector3[Darts], dartNow = new Vector3[Darts], dartFrom = new Vector3[Darts];
        readonly bool[] dartOn = new bool[Darts];
        readonly float[] dartAge = new float[Darts];

        readonly Transform[] swings = new Transform[2];
        readonly Transform duck;
        readonly Vector2[] late = new Vector2[2];
        readonly float[] slow = new float[2], shown = new float[2], dust = new float[2];
        readonly bool[] down = new bool[2];
        float clock;

        public readonly FoamKid[] Kids = new FoamKid[2];
        /// <summary>Counts up from when each of these last happened to, or was done by, each player: for the HUD.</summary>
        public readonly float[] SinceHurt = Old(), SinceHit = Old(), SinceShot = Old(), SinceClose = Old(), SinceClick = Old(), SinceDone = Old(), SinceSlow = Old(), SincePrize = Old(), SinceBlock = Old(), SinceDouble = Old();
        readonly float[][] counts;
        /// <summary>What was hit last, and how many points the turn that has just ended brought.</summary>
        public Limb Struck;
        public int Scored;
        public float SinceGo = 99f, SinceTie = 99f, SinceOver = 99f;
        /// <summary>Where each one's next dart would go past the other.</summary>
        public readonly Vector3[] Mark = new Vector3[2];
        static float[] Old() => new[] { 99f, 99f };

        public Camera Eye(int player) => eyes[player].Camera;
        public FoamCamera[] Eyes => eyes;
        public float Slow => Mathf.Max(slow[0], slow[1]);

        public FoamView(Transform parent)
        {
            root = new GameObject("Sold Separately").transform;
            root.SetParent(parent, false);
            counts = new[] { SinceHurt, SinceHit, SinceShot, SinceClose, SinceClick, SinceDone, SinceSlow, SincePrize, SinceBlock, SinceDouble };
            Make.Atmosphere(new Color(0.42f, 0.58f, 0.86f), new Color(0.48f, 0.52f, 0.44f), new Color(0.20f, 0.30f, 0.12f), Color.black, 0f);
            DenLook.Prepare();
            meshes = new[] { FoamLook.Sky(), FoamLook.Ground(), FoamLook.Blades(90000) };
            FoamLook.Mesh("Sky", root, meshes[0], FoamLook.New("sky", "FoamSky")).receiveShadows = false;
            FoamLook.Mesh("Lawn", root, meshes[1], FoamLook.New("lawn", "FoamLawn"));
            FoamLook.Mesh("Grass", root, meshes[2], FoamLook.New("grass", "FoamGrass"));

            // Its colour is in the shaders: it's there for the shadows
            var sun = Make.Sun(root, Color.white, 1f, Quaternion.LookRotation(-FoamLook.Sun).eulerAngles);
            sun.shadowStrength = 1f;
            sun.shadowBias = 0.02f;
            sun.shadowNormalBias = 0.25f;

            var parts = new Dictionary<string, List<Renderer>>();
            void Sort(Renderer r, string part) { if (!parts.TryGetValue(part, out var list)) parts[part] = list = new List<Renderer>(); list.Add(r); }
            List<Renderer> Those(string part) => parts.TryGetValue(part, out var list) ? list : new List<Renderer>();
            var yard = FoamLook.Put("Yard", root, Sort);
            for (int i = 0; i < 2; i++) swings[i] = FoamLook.Pivot("Swing " + i, yard, FoamLook.Swing(i), Those("Swing" + i));
            duck = FoamLook.Pivot("Duck", yard, FoamLook.Duck, Those("Duck"));
            for (int i = 0; i < 2; i++)
            {
                var mat = FoamLook.Put("Mat", root, (r, part) => { if (part == "Team") FoamLook.Tint(r, block, FoamLook.Of(i)); });
                mat.localPosition = new Vector3(0f, 0f, i == 0 ? -Rules.Mark : Rules.Mark);
                Kids[i] = new FoamKid(root, i);
                eyes[i] = new FoamCamera(root, i);
                own[i] = new FoamInk(root, 40, Make.PrivateLayer(i));
                through[i] = new FoamInk(root, 20, Make.PrivateLayer(i), true);
            }

            parts.Clear();
            gun = FoamLook.Put("Blaster", root, Sort);
            gun.localScale = Vector3.one * Stance.GunSize;
            var round = new List<Renderer>(Those("Drum"));
            for (int k = 0; k < loaded.Length; k++) { var d = Those("Dart" + k); loaded[k] = d.ToArray(); round.AddRange(d); }
            // Everything still lies as it was modelled, but the blaster is larger than that
            drum = Loose("Drum", FoamLook.Drum, round);
            slide = Loose("Slide", Vector3.zero, Those("Slide"));
            trigger = Loose("Trigger", FoamLook.Trigger, Those("Trigger"));

            for (int k = 0; k < Darts; k++) { darts[k] = FoamLook.Put("Dart", root); darts[k].gameObject.SetActive(false); }
            PutToys();
            ink = new FoamInk(root, 1500);
            audio = new FoamAudio(eyes[0].Camera.gameObject);
        }

        Transform Loose(string name, Vector3 at, List<Renderer> parts) => FoamLook.Pivot(name, gun, at, parts);

        public void Destroy()
        {
            ink.Destroy();
            if (soften != null) Object.Destroy(soften);
            for (int i = 0; i < 2; i++) { own[i].Destroy(); through[i].Destroy(); }
            foreach (var m in meshes) if (m != null) Object.Destroy(m);
        }

        /// <summary>A new game, or the first the joiner hears of it. arrived: it is already going on.</summary>
        public void Reset(Game g, bool arrived)
        {
            foreach (var since in counts) since[0] = since[1] = 99f;
            SinceGo = SinceTie = SinceOver = 99f;
            Scored = 0;
            clock = 0f;
            for (int i = 0; i < 2; i++) { Kids[i].Reset(g); eyes[i].Jump(arrived, g.Shooter == i); slow[i] = shown[i] = 0f; late[i] = Vector2.zero; dust[i] = 0f; down[i] = false; }
            for (int k = 0; k < Darts; k++) { dartWas[k] = dartNow[k] = g.Darts[k].Pos; dartOn[k] = false; }
            g.Blaster(out gunNow, out gunTurnNow);
            gunWas = gunNow; gunTurnWas = gunTurnNow;
            drumTurn = slid = 0f;
            Tidy();
            ClearToys();
        }

        /// <summary>After every step of the game.</summary>
        public void Tick(Game g)
        {
            for (int i = 0; i < 2; i++) Kids[i].Tick(g);
            for (int k = 0; k < Darts; k++)
            {
                ref var d = ref g.Darts[k];
                dartWas[k] = dartNow[k]; dartNow[k] = d.Pos;
                if (d.On && !dartOn[k]) dartWas[k] = dartFrom[k] = d.Pos - d.Vel * d.Age; // it has only just come out
                dartOn[k] = d.On;
            }
            gunWas = gunNow; gunTurnWas = gunTurnNow;
            g.Blaster(out gunNow, out gunTurnNow);
        }

        /// <summary>Instead of that, for the joiner: their game goes back and forth between two pictures.</summary>
        public void Follow(FoamFollower f)
        {
            var g = f.Sim;
            for (int i = 0; i < 2; i++) Kids[i].Follow(f.Before.Looks[i], f.Before.Roots[i], g.Look(i), g.R[i].Root, f.Slips[i]);
            for (int k = 0; k < Darts; k++)
            {
                ref var d = ref g.Darts[k];
                dartWas[k] = dartNow[k] = d.On ? f.Dart(k) : d.Pos;
                if (d.On && (!dartOn[k] || d.Age < dartAge[k] - 0.1f)) dartFrom[k] = d.Pos - d.Vel * d.Age;
                dartOn[k] = d.On; dartAge[k] = d.Age;
            }
            f.Blaster(out gunNow, out gunTurnNow);
            gunWas = gunNow; gunTurnWas = gunTurnNow;
        }

        /// <summary>For whoever watches: the host's word on where the two are differed by this much from what was shown.</summary>
        public void Corrected(Game g, Vector3 a, Vector3 b)
        {
            Kids[0].Nudge(a); Kids[1].Nudge(b);
            var held = g.Shooter == 0 ? a : b;
            gunWas -= held; gunNow -= held;
        }

        // ---------------------------------------------------------------- one picture

        /// <summary>t: how far from the last step to the next this picture is.</summary>
        public void Draw(Game g, Hands[] hands, float t, bool started, float dt)
        {
            float real = Mathf.Min(0.1f, Time.unscaledDeltaTime);
            clock += dt;
            FoamLook.Set(clock, 1f);
            ink.Begin();
            foreach (var since in counts) { since[0] += real; since[1] += real; }
            SinceGo += real; SinceTie += real; SinceOver += real;

            for (int i = 0; i < 2; i++) { slow[i] = Mathf.MoveTowards(slow[i], 0f, real * 2.2f); Kids[i].Draw(g, t, dt); }
            Thuds(g, dt);
            Blaster(g, t, dt);
            Flying(g, t);
            Lying(dt);
            Toy(g, dt);
            Lids(g, dt);
            Wet(g, dt);
            Yard();
            for (int i = 0; i < 2; i++)
            {
                bool mine = hands[i].Own && g.Shooter == i;
                var r = g.R[i];
                eyes[i].Draw(g, Kids, mine ? hands[i].Yaw : r.Yaw, mine ? hands[i].Pitch : r.Pitch, slow[i] > 0f ? 1f : 0f, started, dt);
                own[i].Begin(); through[i].Begin();
            }
            Pointing(g, started, dt);
            for (int i = 0; i < 2; i++) { own[i].End(); through[i].End(); }
            Bits(dt);
            ink.End();
            audio.Draw(g, this, started, dt);
        }

        void Blaster(Game g, float t, float dt)
        {
            var who = g.R[g.Shooter];
            Vector3 at = Vector3.LerpUnclamped(gunWas, gunNow, t);
            if ((gunNow - gunWas).sqrMagnitude > 0.25f) at = gunNow;
            gun.SetPositionAndRotation(at + Kids[g.Shooter].Slide, Quaternion.SlerpUnclamped(gunTurnWas, gunTurnNow, t));

            // What is still in it. While it's being loaded the newest is on top; then it goes on by one with every shot
            bool loading = g.Phase == Phase.Hand;
            int shot = loading ? 0 : Mathf.Max(0, g.PerTurn - g.Drum); // more than it holds are in a pocket
            for (int k = 0; k < loaded.Length; k++)
            {
                bool there = loading ? k < g.Drum : k >= shot && k < g.PerTurn;
                foreach (var r in loaded[k]) if (r.enabled != there) r.enabled = there;
            }
            float want = 36f * (loading ? Mathf.Max(0, g.Drum - 1) : Mathf.Min(shot, 9));
            drumTurn = Mathf.MoveTowards(drumTurn, want, dt * (want < drumTurn ? 1100f : 560f));
            drum.localRotation = Quaternion.Euler(0f, 0f, drumTurn);
            slid = Mathf.MoveTowards(slid, 0f, dt * 7f);
            slide.localPosition = new Vector3(0f, 0f, -0.034f * slid);
            float pull = who.Trigger > 0f ? 1f - who.Trigger / Rules.Squeeze : Mathf.Clamp01(1f - who.SinceShot / 0.12f);
            trigger.localRotation = Quaternion.Euler(-16f * Mathf.Clamp01(pull), 0f, 0f);
        }

        void Flying(Game g, float t)
        {
            var c = g.Twice ? FoamLook.Pink : FoamLook.Of(g.Shooter); // the next hit counts double
            for (int k = 0; k < Darts; k++)
            {
                bool on = g.Darts[k].On;
                if (darts[k].gameObject.activeSelf != on) darts[k].gameObject.SetActive(on);
                if (!on) continue;
                Vector3 at = Vector3.LerpUnclamped(dartWas[k], dartNow[k], t), way = g.Darts[k].Vel;
                if (way.sqrMagnitude < 0.01f) way = g.R[g.Shooter].Turn * Vector3.forward;
                way.Normalize();
                darts[k].SetPositionAndRotation(at, Quaternion.LookRotation(way) * Quaternion.Euler(0f, 0f, g.Darts[k].Age * 900f));
                // As in the commercial: every one of them pulls a ribbon behind it
                float far = Mathf.Min((at - dartFrom[k]).magnitude, 1.7f);
                if (far > 0.1f)
                {
                    Vector3 tail = at - way * 0.05f, end = at - way * far;
                    ink.Line(end, tail, 0.004f, 0.030f, c, 0.85f, FoamInk.Streak, 0f, 0f, 1f);
                    ink.Line(end, tail, 0.002f, 0.011f, FoamLook.Yellow, 1f, FoamInk.Streak, 0f, 0f, 1f);
                }
            }
        }

        /// <summary>What goes on by itself.</summary>
        void Yard()
        {
            for (int i = 0; i < 2; i++) swings[i].localRotation = Quaternion.Euler(0f, 0f, 6.5f * Mathf.Sin(clock * (1.9f + 0.17f * i) + i * 2f) * (0.7f + 0.3f * Mathf.Sin(clock * 0.23f + i)));
            duck.localPosition = FoamLook.Duck + new Vector3(0.10f * Mathf.Sin(clock * 0.31f), 0.012f * Mathf.Sin(clock * 2.1f), 0.09f * Mathf.Sin(clock * 0.23f + 1f));
            duck.localRotation = Quaternion.Euler(4f * Mathf.Sin(clock * 1.9f), 25f * Mathf.Sin(clock * 0.19f), 4f * Mathf.Sin(clock * 2.3f + 1f));

            // The sprinkler: two jets that go round, each drop on its own way since it left
            const int drops = 34;
            const float lasts = 0.95f;
            for (int jet = 0; jet < 2; jet++)
                for (int k = 0; k < drops; k++)
                {
                    float age = Mathf.Repeat(clock + k * lasts / drops, lasts), left = clock - age, turn = left * 2.6f + jet * Mathf.PI, odd = Mathf.Repeat(k * 0.618f + jet * 0.37f, 1f);
                    var go = new Vector3(Mathf.Cos(turn) * (1.0f + 0.5f * odd), 2.5f + 0.8f * odd, Mathf.Sin(turn) * (1.0f + 0.5f * odd));
                    Vector3 p = FoamLook.Sprinkler + go * (age + 0.03f) + Vector3.down * (3.1f * age * age), v = go + Vector3.down * (6.2f * age);
                    if (p.y < FoamLook.Lawn) continue;
                    ink.Line(p - v * 0.022f, p, 0.002f, 0.006f, Color.white, 0.55f, FoamInk.Streak, 0f, 0.2f, 1f);
                }
        }

        // ---------------------------------------------------------------- where it points

        /// <summary>
        /// The crosshair of whoever has the blaster is on the HUD. The other one can see where it points, too, a moment late: a line of
        /// dashes out of the muzzle, and a mark on their own body, which goes red as the finger closes.
        /// </summary>
        void Pointing(Game g, bool started, float dt)
        {
            int who = g.Shooter, other = 1 - who;
            var r = g.R[who];
            bool aiming = started && !g.Over && (g.Phase == Phase.Fire && g.Drum > 0 || g.Phase == Phase.Hand && g.Wait < 0.35f);
            late[who] = Vector2.Lerp(late[who], new Vector2(r.Yaw + r.Shake.x * 0.5f, r.Pitch + r.Shake.y * 0.5f), 1f - Mathf.Exp(-dt * 11f));
            for (int i = 0; i < 2; i++) shown[i] = Mathf.MoveTowards(shown[i], i == other && aiming ? 1f : 0f, dt * 5f);

            Mark[who] = Past(g, who, r.Yaw + r.Shake.x, r.Pitch + r.Shake.y, out _);
            if (shown[other] <= 0.01f) return;
            Vector3 spot = Past(g, who, late[who].x, late[who].y, out var from), line = spot - from;
            float squeeze = r.Trigger > 0f ? Mathf.Clamp01(1f - r.Trigger / Rules.Squeeze) : Mathf.Clamp01(1f - r.SinceShot / 0.2f), bead = r.Bead, much = shown[other];
            var c = Color.Lerp(Color.Lerp(FoamLook.Yellow, FoamLook.Orange, bead), FoamLook.Danger, squeeze);
            own[other].Line(from, spot, 0.004f, 0.012f, c, much * (0.35f + 0.25f * bead + 0.35f * squeeze), FoamInk.Path, 0f, 0.4f, 1f);
            through[other].Dot(spot, Mathf.Lerp(0.150f, 0.095f, Mathf.Max(bead * 0.6f, squeeze)), c, much * (0.50f + 0.25f * bead + 0.25f * squeeze), FoamInk.Mark);
            // The end of the barrel catches the light when it's right on them
            own[other].Dot(from + line.normalized * 0.02f, 0.06f + 0.16f * bead + 0.16f * squeeze, Color.Lerp(Color.white, c, 0.4f), much * Mathf.Max(bead * 0.7f, squeeze), FoamInk.Glint);
        }

        /// <summary>Where a dart shot that way would be when it is as far as the other one.</summary>
        static Vector3 Past(Game g, int who, float yaw, float pitch, out Vector3 from)
        {
            from = g.Muzzle(who, yaw, pitch);
            Vector3 way = g.Way(who, yaw, pitch);
            float far = Mathf.Abs(g.R[1 - who].Pos.y - from.z) / Mathf.Max(0.2f, Mathf.Abs(way.z));
            Vector3 to = from + way * far;
            if (to.y < 0.03f && way.y < -0.001f) to = from + way * ((from.y - 0.03f) / -way.y); // it's in the grass before that
            return to;
        }
    }
}
