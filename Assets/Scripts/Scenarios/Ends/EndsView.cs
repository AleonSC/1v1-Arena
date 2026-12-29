using Ends.Sim;
using UnityEngine;

namespace Ends
{
    /// <summary>
    /// Everything you see of the game, on every machine: the station and what floats about in it, straps, lights and cables, the two
    /// astronauts, and Mission Control's round at the end. It only looks at the game and never changes it.
    /// </summary>
    public sealed class EndsView : Foresight.IPicture<Cleanup>
    {
        /// <summary>Something that moves by steps, and is shown in between two of them.</summary>
        struct Mover
        {
            Vector3 was, now;
            Quaternion wasTurn, nowTurn;
            bool there;
            Foresight.Slip slip;
            Foresight.Spin spin;
            public void Tick(Vector3 to, Quaternion turn)
            {
                // It has only just come, or it is somewhere else all of a sudden
                if (!there || (to - now).sqrMagnitude > 1f) { was = to; wasTurn = turn; } else { was = now; wasTurn = nowTurn; }
                now = to; nowTurn = turn; there = true;
            }
            /// <summary>Instead of that, for whoever isn't the host: their game goes back and forth between two pictures.</summary>
            public void Follow(Vector3 from, Quaternion fromTurn, Vector3 to, Quaternion turn) { was = from; wasTurn = fromTurn; now = to; nowTurn = turn; there = true; }
            public Vector3 At(float t) => Vector3.LerpUnclamped(was, now, t) + slip.By;
            public Quaternion Turn(float t) => spin.By * Quaternion.Slerp(wasTurn, nowTurn, t);

            // See Foresight.IPicture
            public void Mark(Vector3 from, Quaternion fromTurn, Vector3 to, Quaternion turn, float t) { slip.Mark(Vector3.LerpUnclamped(from, to, t)); spin.Mark(Quaternion.Slerp(fromTurn, turn, t)); }
            public void Settle(Vector3 from, Quaternion fromTurn, Vector3 to, Quaternion turn, float t) { slip.Settle(Vector3.LerpUnclamped(from, to, t), 3f); spin.Settle(Quaternion.Slerp(fromTurn, turn, t)); }
            public void Fade(float left) { slip.Fade(left); spin.Fade(left); }
        }

        const int Things = Station.Things, Slots = Station.Slots, Most = Rules.Straps;
        static readonly string[] Straps = { "StrapItem_Strap", "StrapPlug_Strap", "StrapBag_Strap" }, Frames = { "FrameItem_Lit", "FramePlug_Lit", "FrameBag_Lit" };
        static readonly Color Off = new Color(0.50f, 0.56f, 0.62f);

        readonly Transform root;
        readonly EndsEye[] eyes = new EndsEye[2];
        readonly EndsTour tour;
        readonly EndsAudio audio;
        readonly EndsCrew[] crew = new EndsCrew[2];
        readonly EndsCable[] cables = new EndsCable[Station.Plugs];
        readonly Transform[] things = new Transform[Things], places = new Transform[Slots];
        readonly Renderer[] signs = new Renderer[Slots], frames = new Renderer[Slots];
        readonly Renderer[,] straps = new Renderer[Slots, Most];
        readonly EndsLook.Stamp[] stamps = new EndsLook.Stamp[Slots];
        readonly Material sky, dust;
        readonly Mover[] movers = new Mover[Things], heads = new Mover[2];
        readonly Vector3[] thingAt = new Vector3[Things];
        readonly float[] yawWas = new float[2], pitchWas = new float[2], yawNow = new float[2], pitchNow = new float[2], flash = new float[Slots];
        readonly Vector2[] turned = new Vector2[2], faced = new Vector2[2]; // how far they still look elsewhere than the host says, and where that was
        Vector3 blown;
        float clock, lamps = 1f, shake, idle;
        int seed = int.MinValue, latest; // the last step that the cables know of

        /// <summary>Counts up from when each of these last happened to, or was done by, each player: for the HUD.</summary>
        public readonly float[] SinceAlarm = Old(), SinceDazed = Old(), SinceDeny = Old(), SinceTight = Old(), SinceStolen = Old();
        /// <summary>Which slot the alarm was about, or was lost.</summary>
        public readonly int[] AlarmAt = new int[2], StolenAt = new int[2];
        public float SinceBurn = 99f;
        /// <summary>How many of theirs came loose in the last burn.</summary>
        public readonly int[] Lost = new int[2];
        readonly int[] had = new int[2];
        readonly float[][] counts;
        static float[] Old() => new[] { 99f, 99f };

        public Camera Eye(int player) => eyes[player].Camera;
        public Camera Tour => tour.Camera;
        public float Shake => shake;
        public Vector3 ThingAt(int k) => thingAt[k];
        public Vector3 HeadAt(int who) => crew[who].Middle;

        public EndsView(Transform parent)
        {
            root = new GameObject("Loose Ends").transform;
            root.SetParent(parent, false);
            counts = new[] { SinceAlarm, SinceDazed, SinceDeny, SinceTight, SinceStolen };
            EndsLook.Light();
            EndsLook.Station(root);
            sky = EndsLook.Sky(root);
            dust = EndsLook.Dust(root, 700);
            for (int s = 0; s < Slots; s++)
            {
                var slot = Station.All[s];
                int kind = (int)slot.Kind;
                var place = places[s] = new GameObject("Slot " + s).transform;
                place.SetParent(root, false);
                place.SetPositionAndRotation(slot.Pos, Cleanup.Set(s));
                signs[s] = slot.Kind == Kind.Item ? EndsLook.Sign(place, 0.30f, 0.147f) : slot.Kind == Kind.Plug ? EndsLook.Sign(place, 0.27f, 0.1324f) : EndsLook.Sign(place, 0.34f, 0.1667f);
                signs[s].transform.localPosition = slot.Kind == Kind.Item ? new Vector3(0f, 0.3285f, 0.016f) : slot.Kind == Kind.Plug ? new Vector3(0f, 0.232f, 0.021f) : new Vector3(0f, 0.505f, 0.077f);
                frames[s] = EndsLook.Part(Frames[kind], place);
                for (int k = 0; k < Most; k++)
                {
                    var on = new GameObject("Strap " + (k + 1)).transform;
                    on.SetParent(place, false);
                    // One over the label and one under it; the third stands upright beside it. Clamps go one before the other
                    if (slot.Kind == Kind.Item) { on.localPosition = k == 2 ? new Vector3(-0.118f, 0f, 0f) : new Vector3(0f, k == 0 ? -0.075f : 0.075f, 0f); if (k == 2) on.localRotation = Quaternion.Euler(0f, 0f, 90f); }
                    else if (slot.Kind == Kind.Plug) on.localPosition = new Vector3(0f, 0f, -0.012f + 0.024f * k);
                    else { on.localPosition = k == 2 ? new Vector3(-0.255f, 0f, 0f) : new Vector3(0f, k == 0 ? -0.165f : 0.165f, 0f); if (k == 2) { on.localRotation = Quaternion.Euler(0f, 0f, 90f); on.localScale = new Vector3(0.88f, 1f, 1f); } }
                    straps[s, k] = EndsLook.Part(Straps[kind], on);
                    if (straps[s, k] != null) straps[s, k].enabled = false;
                }
                stamps[s] = new EndsLook.Stamp(root);
            }
            for (int k = 0; k < cables.Length; k++) cables[k] = new EndsCable(root, k);
            for (int i = 0; i < 2; i++) { crew[i] = new EndsCrew(root, i); eyes[i] = new EndsEye(root, i); }
            tour = new EndsTour(root);
            audio = new EndsAudio(root.gameObject);
        }

        public void Destroy() { foreach (var c in cables) c.Destroy(); EndsLook.Leave(); }

        /// <summary>A new game, or the first the joiner hears of it.</summary>
        public void Reset(Cleanup c)
        {
            if (seed != c.Seed) Deal(c);
            foreach (var since in counts) since[0] = since[1] = 99f;
            SinceBurn = 99f;
            for (int i = 0; i < 2; i++) { crew[i].Jump(); eyes[i].Jump(); heads[i] = default; turned[i] = Vector2.zero; Lost[i] = 0; }
            for (int k = 0; k < Things; k++) movers[k] = default;
            foreach (var cable in cables) cable.Jump();
            foreach (var stamp in stamps) stamp.Show(false);
            tour.Jump();
            Tick(c); Tick(c); // both of the last two steps are this one
        }

        /// <summary>The labels are another way round every time.</summary>
        void Deal(Cleanup c)
        {
            seed = c.Seed;
            for (int s = 0; s < Slots; s++) EndsLook.Write(signs[s], c.Signs[s]);
            for (int k = 0; k < Things; k++)
            {
                if (things[k] != null) Object.Destroy(things[k].gameObject);
                string shape = c.T[k].Shape.ToString();
                things[k] = new GameObject(Labels.Word[c.T[k].Label] + " " + shape).transform;
                things[k].SetParent(root, false);
                EndsLook.Part(shape + "_Kit", things[k]);
                var label = EndsLook.Part(shape + "_Label", things[k]);
                if (label != null) EndsLook.Write(label, c.T[k].Label);
            }
        }

        /// <summary>After every step of the game.</summary>
        public void Tick(Cleanup c)
        {
            for (int i = 0; i < 2; i++)
            {
                heads[i].Tick(c.C[i].Pos, Quaternion.identity);
                yawWas[i] = yawNow[i]; pitchWas[i] = pitchNow[i];
                yawNow[i] = c.C[i].Yaw; pitchNow[i] = c.C[i].Pitch;
            }
            for (int k = 0; k < Things; k++) movers[k].Tick(c.T[k].Pos, c.T[k].Rot);
            Swing(c);
        }

        /// <summary>The cables, one step on.</summary>
        void Swing(Cleanup c)
        {
            Vector3 pull = c.Burning && !c.Over ? c.Falls(c.Next) * Rules.Thrust : Vector3.zero;
            for (int k = 0; k < cables.Length; k++) cables[k].Tick(c.T[Station.FirstPlug + k].Pos, c.T[Station.FirstPlug + k].Rot, pull);
            latest = c.Tick;
        }

        /// <summary>Instead of that, for whoever isn't the host. dt: how long since the last picture.</summary>
        public void Follow(Cleanup a, Cleanup b, float dt)
        {
            for (int i = 0; i < 2; i++)
            {
                heads[i].Follow(a.C[i].Pos, Quaternion.identity, b.C[i].Pos, Quaternion.identity);
                yawWas[i] = a.C[i].Yaw; pitchWas[i] = a.C[i].Pitch;
                yawNow[i] = b.C[i].Yaw; pitchNow[i] = b.C[i].Pitch;
            }
            for (int k = 0; k < Things; k++) movers[k].Follow(a.T[k].Pos, a.T[k].Rot, b.T[k].Pos, b.T[k].Rot);
            // The cables only ever swing on: once for each new step, however often it is played, and before it starts by the clock
            int steps = Mathf.Min(b.Tick - latest, 6);
            if (b.Tick == 0 && (idle += dt) >= Rules.Frame) { idle %= Rules.Frame; steps = 1; }
            for (; steps > 0; steps--) Swing(b);
        }

        // See Foresight.IPicture
        static Vector2 Facing(Cleanup a, Cleanup b, int i, float t) => new Vector2(Mathf.LerpAngle(a.C[i].Yaw, b.C[i].Yaw, t), Mathf.Lerp(a.C[i].Pitch, b.C[i].Pitch, t));
        void Foresight.IPicture<Cleanup>.Mark(Cleanup a, Cleanup b, float t)
        {
            for (int i = 0; i < 2; i++) { heads[i].Mark(a.C[i].Pos, Quaternion.identity, b.C[i].Pos, Quaternion.identity, t); faced[i] = Facing(a, b, i, t) + turned[i]; }
            for (int k = 0; k < Things; k++) movers[k].Mark(a.T[k].Pos, a.T[k].Rot, b.T[k].Pos, b.T[k].Rot, t);
        }
        void Foresight.IPicture<Cleanup>.Settle(Cleanup a, Cleanup b, float t)
        {
            for (int i = 0; i < 2; i++)
            {
                heads[i].Settle(a.C[i].Pos, Quaternion.identity, b.C[i].Pos, Quaternion.identity, t);
                var off = faced[i] - Facing(a, b, i, t);
                turned[i] = new Vector2(Mathf.DeltaAngle(0f, off.x), off.y);
            }
            for (int k = 0; k < Things; k++) movers[k].Settle(a.T[k].Pos, a.T[k].Rot, b.T[k].Pos, b.T[k].Rot, t);
        }
        void Foresight.IPicture<Cleanup>.Fade(float left)
        {
            for (int i = 0; i < 2; i++) { heads[i].Fade(left); turned[i] *= left; }
            for (int k = 0; k < Things; k++) movers[k].Fade(left);
        }

        /// <summary>Something that happened just now.</summary>
        public void Happen(Cleanup c, Sim.Event e)
        {
            switch (e.Kind)
            {
                case Ev.Dazed: SinceDazed[e.Who] = 0f; eyes[e.Who].Bump(new Vector3(Random.value - 0.5f, Random.value - 0.5f, Random.value - 0.5f)); break;
                case Ev.Deny: SinceDeny[e.Who] = 0f; if (e.N >= 0 && e.N < Slots) flash[e.N] = 1f; break;
                case Ev.Alarm: SinceAlarm[e.Who] = 0f; AlarmAt[e.Who] = Mathf.Clamp(e.N, 0, Slots - 1); break;
                case Ev.Undone: // whoever did it before has just lost it
                {
                    int at = c.T[Mathf.Clamp(e.N, 0, Things - 1)].On;
                    if (at >= 0 && SinceAlarm[1 - e.Who] < 60f && AlarmAt[1 - e.Who] == at) { SinceStolen[1 - e.Who] = 0f; StolenAt[1 - e.Who] = at; }
                    break;
                }
                case Ev.Tight: SinceTight[e.Who] = 0f; break;
                case Ev.Throw: crew[e.Who].Threw(); break;
                case Ev.Shove: crew[e.Who].Shoved(); if (e.N == 1) eyes[1 - e.Who].Bump(Vector3.back * 0.5f); break;
                case Ev.Warn: for (int i = 0; i < 2; i++) had[i] = 0; break;
                case Ev.Burn: SinceBurn = 0f; for (int i = 0; i < 2; i++) Lost[i] = Mathf.Max(0, had[i] - c.Tight(i)); break;
                case Ev.Verdict: if (e.N >= 0) Fx.Shake(tour.Camera, 0.12f); break;
            }
            audio.Happen(c, this, e);
        }

        // ---------------------------------------------------------------- one picture

        /// <summary>t: how far from the last step to the next this picture is.</summary>
        public void Draw(Cleanup c, Grip[] hands, float t, bool started, float dt)
        {
            if (seed != c.Seed) Reset(c);
            clock += dt;
            foreach (var since in counts) { since[0] += dt; since[1] += dt; }
            SinceBurn += dt;
            for (int s = 0; s < Slots; s++) flash[s] = Mathf.MoveTowards(flash[s], 0f, dt * 2.5f);
            if (c.Warning > 0f && c.Warning < 0.3f) for (int i = 0; i < 2; i++) had[i] = c.Jobs(i);

            Light(c, dt);
            float swung = Mathf.Clamp01(t + c.Tick - latest); // the cables may be a step further on
            for (int k = 0; k < Things; k++)
            {
                Quaternion turn = movers[k].Turn(t);
                things[k].SetPositionAndRotation(thingAt[k] = movers[k].At(t), turn);
                bool seen = c.T[k].On >= 0 || !tour.Blocked(thingAt[k], Rules.Bulk[(int)c.T[k].Kind]);
                if (things[k].gameObject.activeSelf != seen) things[k].gameObject.SetActive(seen);
                if (k >= Station.FirstPlug && k < Station.FirstBag) cables[k - Station.FirstPlug].Draw(swung, thingAt[k], turn);
            }
            bool verdict = c.Over && c.Since >= c.Report.Verdict;
            for (int i = 0; i < 2; i++)
            {
                // Whoever sits at this machine sees their own eyes move at once
                bool own = hands[i].Own && !c.Over;
                float yaw = own ? hands[i].Yaw : Mathf.LerpAngle(yawWas[i], yawNow[i], t) + turned[i].x, pitch = own ? hands[i].Pitch : Mathf.Lerp(pitchWas[i], pitchNow[i], t) + turned[i].y;
                Vector3 at = heads[i].At(t);
                int k = c.C[i].Hand;
                if (verdict)
                {
                    int winner = c.Report.Winner;
                    bool won = winner == i || winner < 0 && i == 0;
                    Vector3 spot = EndsTour.Spot(won) + new Vector3(0f, 0.05f * Mathf.Sin(clock * 1.1f + i * 2f), 0f);
                    // The winner faces the camera. The other one hangs there any way round
                    Quaternion turn = won || winner < 0 ? Quaternion.Euler(0f, 192f + 9f * Mathf.Sin(clock * 0.8f), 5f * Mathf.Sin(clock)) : Quaternion.Euler(10f, 165f + 8f * Mathf.Sin(clock * 0.5f), 158f + 6f * Mathf.Sin(clock * 0.7f));
                    crew[i].Pose(spot, turn, winner < 0 ? 0f : won ? 1f : -1f, clock);
                }
                else crew[i].Draw(c, at, yaw, pitch, k >= 0 ? thingAt[k] : at, clock, dt, !tour.Blocked(crew[i].Middle, 0.6f));
                eyes[i].Draw(c.C[i], at, yaw, pitch, clock, shake, started, dt);
            }
            for (int s = 0; s < Slots; s++) Slot(c, s);
            tour.Draw(c, c.Since, clock, dt);
            if (c.Over) Stamps(c);
            audio.Draw(c, this, eyes, started, dt);
        }

        /// <summary>Lamps, the alarm, the Earth going by, and where the air takes the dust.</summary>
        void Light(Cleanup c, float dt)
        {
            bool burning = c.Burning && !c.Over;
            float warn = c.Over ? 0f : c.Warning, beat = 0f;
            if (warn > 0f) beat = Mathf.Pow(0.5f - 0.5f * Mathf.Cos(c.Time * 2f * Mathf.PI * (warn < 2f ? 2f : 1f)), 1.5f);
            else if (burning) beat = 0.75f + 0.25f * Mathf.Sin(clock * 21f);
            lamps = Mathf.MoveTowards(lamps, warn > 0f ? 0.55f : burning ? 0.38f : 1f, dt * 1.8f);
            shake = Mathf.MoveTowards(shake, burning ? 1f : 0f, dt * (burning ? 5f : 1.6f));
            EndsLook.Shine(lamps * (burning ? 0.9f + 0.1f * Mathf.PerlinNoise(clock * 14f, 0f) : 1f), beat);
            Vector3 wind = c.Next >= 0 ? c.Falls(c.Next) * (shake * 5f) : Vector3.zero;
            blown += wind * dt;
            blown = new Vector3(blown.x % 500f, blown.y % 500f, blown.z % 500f);
            dust.SetVector("_How", new Vector4(blown.x, blown.y, blown.z, clock));
            dust.SetVector("_Run", new Vector4(wind.x * 0.012f, wind.y * 0.012f, wind.z * 0.012f, 0.55f + 0.45f * shake));
            sky.SetFloat("_Orbit", c.Time);
        }

        /// <summary>A slot: whose it is, and what holds it.</summary>
        void Slot(Cleanup c, int s)
        {
            int k = c.In[s], at = -1;
            for (int i = 0; i < 2; i++) if (c.C[i].Busy && c.C[i].At == s) at = i;
            int count = 0;
            float whole = 0f; // how many straps there are, the last one maybe only in part
            Color colour = Off;
            if (k >= 0)
            {
                ref var t = ref c.T[k];
                int whose = t.Owner >= 0 ? t.Owner : 0;
                if (t.Owner >= 0) colour = Make.PlayerColors[whose];
                if (t.Strapped) whole = Mathf.Max(1, t.Straps);
                if (at >= 0)
                {
                    float done = Mathf.Clamp01(c.C[at].Done / c.Needs(c.C[at]));
                    if (c.C[at].Work == Work.Undo) whole *= 1f - done;
                    else { whole = Mathf.Min(Most, at != t.Owner ? t.Straps + 1 : Mathf.Max(1, t.Straps)) * done; colour = at != t.Owner ? Color.Lerp(colour, Make.PlayerColors[at], done) : colour; }
                }
                count = Mathf.CeilToInt(whole - 0.001f);
            }
            Color strap = k >= 0 && at >= 0 && c.C[at].Work == Work.Strap ? Make.PlayerColors[at] : colour;
            for (int n = 0; n < Most; n++)
            {
                var r = straps[s, n];
                if (r == null) continue;
                bool on = n < count;
                if (r.enabled != on) r.enabled = on;
                if (on) EndsLook.Paint(r, strap, 1f, Mathf.Clamp01(whole - n) >= 0.999f ? 1f : Mathf.Clamp01(whole - n));
            }
            if (frames[s] == null) return;
            float bright = k < 0 ? 0.16f : 0.95f;
            if (k >= 0 && at >= 0 && c.C[at].Work == Work.Undo && c.T[k].Owner != at) bright = 0.4f + 1.4f * Mathf.Round(Mathf.Repeat(clock * 3f, 1f)); // somebody is at it who shouldn't be
            if (flash[s] > 0f) { colour = Color.Lerp(colour, UI.Danger, flash[s]); bright = Mathf.Max(bright, 1.4f * flash[s]); }
            EndsLook.Paint(frames[s], colour, bright);
        }

        void Stamps(Cleanup c)
        {
            var report = c.Report;
            int shown = report.Shown(c.Since);
            for (int i = 0; i < report.All.Count; i++)
            {
                var f = report.All[i];
                var stamp = stamps[f.Slot];
                if (i >= shown) { stamp.Show(false); continue; }
                float t = c.Since - report.When(i), down = Mathf.Clamp01(t / 0.10f);
                var slot = Station.All[f.Slot];
                float size = slot.Kind == Kind.Bag ? 0.44f : slot.Kind == Kind.Plug ? 0.20f : 0.30f;
                stamp.At.SetPositionAndRotation(slot.Pos + slot.Out * ((slot.Kind == Kind.Bag ? 0.30f : slot.Kind == Kind.Plug ? 0.12f : 0.27f) + 0.35f * (1f - down)) - slot.Up * (slot.Kind == Kind.Plug ? 0.10f : 0f),
                    Cleanup.Set(f.Slot) * Quaternion.Euler(0f, 0f, (f.Thing * 37 % 25) - 12f));
                stamp.At.localScale = Vector3.one * (size * (1f + 0.9f * (1f - down)));
                stamp.Show(true, f.Right, down);
            }
        }
    }
}
