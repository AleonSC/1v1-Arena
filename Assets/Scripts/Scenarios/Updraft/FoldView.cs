using System.Collections.Generic;
using Den;
using Den.Sim;
using Fold.Sim;
using UnityEngine;

namespace Fold
{
    /// <summary>
    /// Everything on screen but the writing. It only reads the Game and what happened in it. Folding and the scores are seen through
    /// one camera; in between each player has their own, side by side if they share a screen.
    /// </summary>
    public sealed class FoldView
    {
        /// <summary>What the picture remembers of one player.</summary>
        sealed class Side
        {
            public DenKid Kid;
            public FoldPlane Plane;
            public readonly List<Vector3> Path = new List<Vector3>();
            public float Pop = 1f, Busy, Gone = -1f, Mood, Turn = 180f, Hang, Shake, Orbit, Since, Glow, New, Size = Larger;
            public int Row, Was = -1; // the setting they are at, and the last one that was changed
            public Vector3 Held, Way = Vector3.forward, Eye, Look, Shown;
            public Quaternion Pose = Quaternion.identity;
            public float Fov = 58f;
            public bool Placed;
        }

        /// <summary>The players are this much bigger here than in the living room: the size of the balcony's things.</summary>
        const float Tall = 1.4f;
        /// <summary>The planes too, next to what flies in Sim/: how they are made should show.</summary>
        const float Larger = 1.5f;

        public readonly Camera Cam;
        public readonly Camera[] Cams = new Camera[2];
        readonly PostFx[] posts = new PostFx[3];
        readonly Transform root, stage;
        readonly FoldBalcony balcony;
        readonly FoldAir air;
        readonly Side[] sides = new Side[2];
        readonly Camera[] eyes = new Camera[2];
        readonly int viewer;
        readonly Vector3[] ahead = new Vector3[2 * Hints];
        FoldCity city;
        Game game;
        float time, cheer;
        const int Hints = 14;

        /// <summary>Whose plane the only camera follows, if a player has a screen of their own.</summary>
        public int Watched { get; private set; }

        public FoldView(Transform parent, Game game, int viewer)
        {
            this.viewer = viewer;
            Watched = Mathf.Max(0, viewer);
            root = new GameObject("Updraft").transform;
            root.SetParent(parent, false);
            stage = new GameObject("Players").transform;
            stage.SetParent(root, false);
            stage.localPosition = new Vector3(0f, Rules.Floor, 0f);
            stage.localScale = Vector3.one * Tall;
            DenLook.Prepare();
            for (int p = 0; p < 2; p++)
                sides[p] = new Side { Kid = new DenKid(stage, "Player " + (p + 1)), Plane = new FoldPlane(root, "Plane " + (p + 1), Make.PlayerColors[p]), Held = Game.Hand(p) };
            Town(game);
            balcony = new FoldBalcony(root);
            air = new FoldAir(root);

            Cam = New("Camera", 0);
            for (int p = 0; p < 2; p++) Cams[p] = New("Camera " + (p + 1), p + 1);
        }

        Camera New(string name, int i)
        {
            var cam = Make.Cam(root, name, new Color(0.5f, 0.35f, 0.3f));
            cam.nearClipPlane = 0.12f; cam.farClipPlane = 3400f;
            var post = posts[i] = cam.GetComponent<PostFx>();
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            post.Set(linear ? 0.42f : 0.34f, linear ? 0.92f : 0.88f, 0.34f, 1.10f, 0.20f);
            post.Shafts = 0.35f; post.ShaftsFrom = FoldLook.Sun;
            post.Dark = new Color(0.96f, 0.97f, 1.06f); post.Light = new Color(1.03f, 1f, 0.96f);
            return cam;
        }

        void Town(Game g) { city?.Destroy(); game = g; city = new FoldCity(root, g.City); }

        public void Dress(int p, in Outfit o) => sides[p].Kid.Dress(o);

        public void Destroy()
        {
            FoldLook.Leave();
            city.Destroy(); balcony.Destroy(); air.Destroy();
            foreach (var s in sides) s.Plane.Destroy();
        }

        /// <summary>To the other plane and back. Only for someone with a screen of their own, whose plane is on its way.</summary>
        public void Switch() => Watched = 1 - Watched;

        static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);
        /// <summary>The part of the way to go in this frame: the same however many frames there are.</summary>
        static float Toward(float rate, float dt) => 1f - Mathf.Exp(-rate * dt);

        /// <summary>The camera that shows player p's plane, or null.</summary>
        public Camera Eye(int p) => game.Phase != Phase.Air ? Cam : viewer < 0 ? Cams[p] : p == Watched ? Cams[p] : null;

        /// <summary>Where player p's plane is in the picture, measured like Controls.Pointer.</summary>
        public Vector2 Spot(int p)
        {
            var cam = Cams[p];
            var at = cam.WorldToViewportPoint(sides[p].Shown);
            return new Vector2((at.x - 0.5f) * cam.aspect, at.y - 0.5f);
        }

        // ---------------------------------------------------------------- what happens

        public void React(Game g, Moment m)
        {
            Side s = m.Who >= 0 ? sides[m.Who] : null;
            var paper = new Color(0.93f, 0.92f, 0.88f);
            switch (m.Kind)
            {
                case Happening.Changed:
                    s.Pop = 0f; s.Busy = 1f; s.New = 1f; s.Was = (int)m.What;
                    for (int i = 0; i < 5; i++) air.Puff(s.Shown + Random.insideUnitSphere * 0.15f, Random.insideUnitSphere * 0.7f + Vector3.up * 0.4f, Random.Range(0.006f, 0.014f), 0f, Random.Range(0.5f, 1.1f), paper, 0.9f, FoldAir.Dot, 1.2f, 1.5f, true);
                    break;
                case Happening.Done: s.Mood = 0.75f; s.Glow = 1f; break;
                case Happening.Opened:
                    foreach (var o in sides) o.Placed = false;
                    Watched = Mathf.Max(0, viewer);
                    break;
                case Happening.Thrown:
                    s.Gone = 0f; s.Shake = 0.25f + 0.5f * m.What; s.Path.Clear();
                    for (int i = 0; i < 10; i++) air.Puff(m.At + Random.insideUnitSphere * 0.2f, Random.insideUnitSphere * 0.8f, 0.10f, 0.35f, 0.5f, new Color(1f, 0.93f, 0.84f), 0.10f + 0.10f * m.What, FoldAir.Steam, 0f, 3f, true);
                    break;
                case Happening.Blown:
                    // Out of nowhere, past the plane.
                    var way = g.Seats[m.Who].Breath.Last.Way;
                    for (int i = 0; i < 8; i++) air.Puff(s.Shown - way * Random.Range(1f, 2.2f) + Random.insideUnitSphere * 0.5f, way * Random.Range(4f, 8f) + Along(g.Planes[m.Who]), 0.14f, 0.7f, Random.Range(0.4f, 0.8f), new Color(1f, 0.96f, 0.90f), 0.13f, FoldAir.Steam, 0f, 1.2f);
                    break;
                case Happening.Bumped:
                    s.Shake = Mathf.Max(s.Shake, 0.6f);
                    for (int i = 0; i < 14; i++) air.Puff(m.At, Random.insideUnitSphere * 3f, Random.Range(0.02f, 0.05f), 0f, Random.Range(0.6f, 1.6f), i % 3 == 0 ? Make.PlayerColors[m.Who] : paper, 0.95f, FoldAir.Dot, 2f, 1.6f, true);
                    air.Puff(m.At, default, 0.4f, 2.5f, 0.5f, new Color(0.9f, 0.82f, 0.72f), 0.35f, FoldAir.Steam);
                    break;
                case Happening.Landed:
                    var on = g.Planes[m.Who];
                    if (on.Ground == Ground.Water)
                    {
                        for (int i = 0; i < 16; i++) air.Puff(m.At, new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(1.5f, 4f), Random.Range(-1.6f, 1.6f)), Random.Range(0.04f, 0.10f), 0f, 0.9f, new Color(0.85f, 0.88f, 0.92f), 0.8f, FoldAir.Soft, 9f, 0.6f);
                        for (int i = 0; i < 3; i++) air.Puff(m.At + Vector3.up * 0.05f, default, 0.3f + i * 0.5f, 1.8f, 1.8f, new Color(0.95f, 0.85f, 0.75f), 0.5f, FoldAir.Ring);
                    }
                    else for (int i = 0; i < 10; i++) air.Puff(m.At, new Vector3(Random.Range(-1.4f, 1.4f), Random.Range(0.1f, 0.8f), Random.Range(-1.4f, 1.4f)), 0.18f, 0.7f, 0.9f, new Color(0.85f, 0.76f, 0.66f), 0.25f, FoldAir.Steam, 0f, 2f);
                    var score = g.Score(m.Who);
                    if (score.Mark > 0)
                    {
                        for (int i = 0; i < 3; i++) air.Puff(m.At + Vector3.up * 0.1f, default, 0.4f, score.Ring ? 9f - 2f * i : 5f - i, 1.2f, new Color(1f, 0.72f, 0.3f), 1f, FoldAir.Ring);
                        Confetti(m.At + Vector3.up * 1.5f, score.Ring ? 60 : 26, 3f, m.Who);
                    }
                    break;
                case Happening.Loop: case Happening.Roll: case Happening.Shave:
                    for (int i = 0; i < 12; i++) air.Puff(m.At, Random.insideUnitSphere * 2.2f, Random.Range(0.05f, 0.11f), 0f, 0.8f, new Color(1f, 0.80f, 0.36f), 1f, FoldAir.Soft, 0f, 2f, true);
                    break;
                case Happening.Won:
                    sides[m.Who].Mood = 1f; sides[1 - m.Who].Mood = -1f; cheer = 0.001f;
                    Confetti(new Vector3(0f, Rules.Floor + 3.4f, 2.6f), 170, 2.6f, m.Who);
                    break;
            }
        }

        /// <summary>The way a plane goes, on screen: so that what is blown at it stays with it.</summary>
        static Vector3 Along(in Fold.Sim.Plane plane) => plane.Body.Vel * Rules.Pace;

        /// <summary>A player's gust: streaks that shoot past their plane, for as long as it blows.</summary>
        void Gust(int p, Vector3 at, in Puff puff)
        {
            const int Streaks = 11;
            const float Reach = 2.6f, Long = 1.5f;
            float since = puff.Tick == 0 ? -1f : (game.Tick - puff.Tick) * Rules.Dt / Rules.GustSeconds;
            if (since < 0f || since > 1f) return;
            Vector3 way = puff.Way.normalized, side = Vector3.Cross(way, Mathf.Abs(way.y) > 0.8f ? Vector3.forward : Vector3.up).normalized, up = Vector3.Cross(side, way);
            var c = Color.Lerp(Make.PlayerColors[p], Color.white, 0.75f);
            for (int i = 0; i < Streaks; i++)
            {
                // Each a little later than the last, all round the plane.
                float t = (since - 0.45f * i / Streaks) / 0.55f;
                if (t <= 0f || t >= 1f) continue;
                float round = i * 2.4f + puff.Tick, off = 0.25f + 0.75f * Mathf.Repeat(i * 0.618f, 1f), head = Mathf.Lerp(-Reach, Reach, t);
                Vector3 line = at + side * (Mathf.Cos(round) * off) + up * (Mathf.Sin(round) * off * 0.7f), tip = line + way * head, tail = line + way * Mathf.Max(-Reach, head - Long);
                air.Line(tail, tip, way, way, 0.004f, 0.022f, c, 0f, 0.55f * Mathf.Sin(t * Mathf.PI));
            }
        }

        void Confetti(Vector3 at, int count, float wide, int who)
        {
            var c = Make.PlayerColors[who];
            for (int i = 0; i < count; i++)
                air.Puff(at + new Vector3(Random.Range(-wide, wide), Random.Range(-0.4f, 1.6f), Random.Range(-1f, 1f)), new Vector3(Random.Range(-1f, 1f), Random.Range(0.5f, 2.5f), Random.Range(-1f, 1f)), Random.Range(0.018f, 0.04f), 0f, Random.Range(1.8f, 3.6f),
                    i % 3 == 0 ? new Color(1f, 0.82f, 0.35f) : i % 3 == 1 ? c : new Color(0.96f, 0.94f, 0.9f), 1f, FoldAir.Dot, 1.5f, 1.8f, true);
        }

        // ---------------------------------------------------------------- one frame

        public void Update(Game g, float dt)
        {
            if (g.City != game.City) { Town(g); foreach (var s in sides) { s.Path.Clear(); s.Gone = -1f; s.Mood = 0f; s.Placed = false; } cheer = 0f; }
            game = g;
            time += dt;
            if (cheer > 0f) cheer += dt;
            FoldLook.Set(time, g.Wind, g.Phase == Phase.Tally && cheer <= 0f ? 0f : 1f);
            city.Update(time);
            balcony.Update(g.Wind, time, g.WindTime);
            air.Begin();
            for (int p = 0; p < 2; p++) Player(p, dt);
            Cameras(dt);
            Marks();
            Warm(dt);
            int count = 0;
            if (Cam.enabled) eyes[count++] = Cam; else foreach (var c in Cams) if (c.enabled) eyes[count++] = c;
            bool wide = g.Phase == Phase.Tally && cheer <= 0f;
            air.Blow(g.Wind, g.WindTime, eyes, count, g.Phase == Phase.Fold ? 3f : 4f, wide ? 240f : g.Phase == Phase.Fold ? 30f : 60f, wide ? 0.8f : 1f, dt);
            air.Fly(g.Wind, g.WindTime, dt);
            air.End();
        }

        void Player(int p, float dt)
        {
            var s = sides[p];
            ref var seat = ref game.Seats[p];
            ref var plane = ref game.Planes[p];
            bool fold = game.Phase == Phase.Fold, thrown = plane.State != State.Hand, party = cheer > 0f;
            s.Pop = Mathf.MoveTowards(s.Pop, 1f, dt * 4f);
            s.Busy = Mathf.MoveTowards(s.Busy, 0f, dt * 1.4f);
            s.New = Mathf.MoveTowards(s.New, 0f, dt * 1.1f);
            s.Shake = Mathf.MoveTowards(s.Shake, 0f, dt * 1.4f);
            s.Glow = Mathf.MoveTowards(s.Glow, 0f, dt * 1.5f);
            if (!party) s.Mood = Mathf.MoveTowards(s.Mood, 0f, dt * (fold && seat.Done ? 0.45f : 1.2f));
            if (s.Gone >= 0f) s.Gone += dt; else if (thrown) s.Gone = 0f;
            if (fold) s.Gone = -1f;

            // The body.
            var aim = Game.Aim(seat);
            float to = fold || party ? 180f : aim.x * 0.75f;
            s.Turn = Mathf.MoveTowardsAngle(s.Turn, to, dt * 420f);
            var foot = fold || party ? new Vector3(p == 0 ? -1.12f : 1.12f, 0f, 3.35f) : new Vector3(Game.Hand(p).x - 0.30f, 0f, Rules.StandOut);
            var b = new Den.Sim.Balcony { Gone = -1f };
            if (fold) { b.Folds = 1f; b.Busy = s.Busy; b.Mood = s.Mood; b.Eyes = new Vector3(0f, -0.55f, 0.6f); if (seat.Done) b.Eyes = new Vector3(p == 0 ? -0.5f : 0.5f, 0.1f, 1f); }
            else if (party) b.Mood = Mathf.Sign(s.Mood) * Ease(cheer * 3f);
            else
            {
                b.Aims = Ease(game.Phase == Phase.Air ? game.Age / 0.5f : 1f);
                b.Yaw = aim.x; b.Pitch = aim.y; b.Back = seat.Winding ? Game.Power(seat.Held) : 0f;
                if (seat.Winding && seat.Held > Rules.Steady) b.Back += 0.06f * Mathf.Sin(time * 50f) * Mathf.Clamp01(seat.Held - Rules.Steady);
                b.Gone = s.Gone;
                if (thrown) b.Eyes = Quaternion.Inverse(Quaternion.Euler(0f, s.Turn, 0f)) * (plane.Body.At - new Vector3(foot.x, Rules.Floor + 1.4f, foot.z));
            }
            float breeze = game.Wind.Speed / Rules.Breeze;
            s.Kid.Show(foot / Tall, s.Turn, time + p * 1.9f, breeze, b);
            s.Kid.Shown = true;

            // The plane: in both hands, up beside the head, or on its way.
            var craft = game.Crafts[p];
            if (fold)
            {
                // A small part has to shine; if it is the whole plane, its edges are enough.
                bool part = seat.Row == (int)Knob.Nose || seat.Row == (int)Knob.Flaps || seat.Row == (int)Knob.Fins;
                float lit = seat.Done ? 0f : (part ? 0.10f + 0.06f * Mathf.Sin(time * 5f) : 0f) + (part ? 0.5f : 0.2f) * s.New * s.New;
                s.Row = seat.Row;
                s.Held = s.Kid.Hands + new Vector3(p == 0 ? 0.24f : -0.24f, 0.12f, -0.20f); // before the chest, as the camera sees it
                s.Pose = Quaternion.Slerp(s.Pose, Shows(p, seat.Done ? -1 : seat.Row, s.Held), Toward(7f, dt));
                s.Size = Larger * (1f + 0.12f * Mathf.Sin(s.Pop * Mathf.PI) * (1f - s.Pop));
                s.Plane.Root.SetPositionAndRotation(s.Held, s.Pose);
                s.Plane.Pop(s.Size);
                s.Plane.Dress(craft, 0f, 0.85f, 0.10f * s.Glow, seat.Row, lit);
                if (!seat.Done) Outline(p, s);
            }
            else
            {
                s.Plane.Pop(s.Size = Larger);
                if (!thrown)
                {
                    var pose = Quaternion.Euler(-aim.y, aim.x, 0f);
                    s.Pose = Quaternion.Slerp(s.Pose, pose, Toward(16f, dt));
                    s.Held = s.Kid.HandR + s.Pose * new Vector3(0f, 0.05f + craft.Keel * Rules.Big * s.Size * 0.4f, 0.03f);
                    s.Plane.Root.SetPositionAndRotation(s.Held, s.Pose);
                    s.Plane.Dress(craft, 0f, 1f, 0f);
                }
                else
                {
                    // Out of the hand and onto the way that the air really takes it.
                    float k = Ease(s.Gone / 0.18f);
                    s.Plane.Root.SetPositionAndRotation(Vector3.Lerp(s.Held + (plane.Body.At - plane.From), plane.Body.At, k), Quaternion.Slerp(s.Pose, plane.Body.Turn, k));
                    s.Plane.Dress(craft, plane.Body.Bent, -1f, 0.05f);
                }
            }
            s.Shown = s.Plane.Root.position;
            s.Plane.Shown = !party;
            if (thrown && !party) Trail(p, s, plane);
            if (plane.State == State.Fly) { Gust(p, s.Shown, seat.Breath.Last); Gust(p, s.Shown, seat.Breath.Before); }
        }

        /// <summary>
        /// How a plane is held while it is folded: turned to where the setting they are at shows best. row: -1 once it is done.
        /// Wings from above, the nose from the front, the flaps and fins from the side, the tilt from right behind.
        /// </summary>
        Quaternion Shows(int p, int row, Vector3 at)
        {
            // Where the camera is, seen from the plane: how far round from its nose, and how far up.
            var (round, up) = row switch { 0 => (152f, 58f), 1 => (180f, 76f), 2 => (30f, 34f), 3 => (56f, 27f), 4 => (180f, 10f), 5 => (146f, 24f), _ => (156f, 48f) };
            float sway = Mathf.Sin(time * 0.8f + p * 2f), nod = Mathf.Sin(time * 0.57f + p);
            round = ((p == 0 ? round : -round) + (row == 4 ? 7f : 13f) * sway) * Mathf.Deg2Rad; up = (up + (row == 4 ? 3f : 5f) * nod) * Mathf.Deg2Rad;
            var from = new Vector3(Mathf.Sin(round) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Cos(round) * Mathf.Cos(up));
            return Quaternion.LookRotation(Cam.transform.position - at) * Quaternion.Inverse(Quaternion.LookRotation(from));
        }

        /// <summary>Light along the edges of what they are changing, and for a moment where those edges were before.</summary>
        void Outline(int p, Side s)
        {
            var eye = Cam.transform.position;
            Vector3 On(Vector3 v) { v = s.Held + s.Pose * (v * s.Size); return v + (eye - v).normalized * 0.012f; }
            void Along(Vector3[] way, float wide, Color c, float full)
            {
                for (int i = 1; i < way.Length; i++) { Vector3 a = On(way[i - 1]), b = On(way[i]); if ((b - a).sqrMagnitude > 1e-8f) Line(a, b, b - a, b - a, wide, c, full, full); }
            }
            var c = Color.Lerp(new Color(1f, 0.86f, 0.50f), Color.white, 0.4f + 0.6f * s.New);
            var edges = s.Plane.Edges[s.Row];
            float beat = 0.72f + 0.20f * Mathf.Sin(time * 5f);
            for (int i = 0; i < edges.Count; i++)
            {
                if (s.Row == (int)Knob.Tilt && i == edges.Count - 1) Dashes(On(edges[i][0]), On(edges[i][1]), Color.white, 0.75f);
                else Along(edges[i], 0.0045f + 0.004f * s.New, c, beat + 0.25f * s.New);
            }
            if (s.New <= 0f || s.Was != s.Row) return;
            var before = s.Plane.Before[s.Row];
            for (int i = 0; i < before.Count; i++) if (s.Row != (int)Knob.Tilt || i < before.Count - 1) Along(before[i], 0.005f, Make.PlayerColors[p], 0.9f * Mathf.Clamp01(s.New * 1.6f));
        }

        void Dashes(Vector3 a, Vector3 b, Color c, float full)
        {
            const int dashes = 13;
            for (int i = 0; i < dashes; i++) Line(Vector3.Lerp(a, b, (i + 0.2f) / dashes), Vector3.Lerp(a, b, (i + 0.8f) / dashes), b - a, b - a, 0.0035f, c, full, full);
        }

        void Trail(int p, Side s, in Fold.Sim.Plane plane)
        {
            var now = s.Shown;
            if (plane.State == State.Fly && (s.Path.Count == 0 || (now - s.Path[s.Path.Count - 1]).sqrMagnitude > 0.8f)) s.Path.Add(now);
            var c = Color.Lerp(Make.PlayerColors[p], Color.white, 0.18f);
            bool tally = game.Phase == Phase.Tally;
            int count = s.Path.Count, first = tally ? 0 : Mathf.Max(0, count - 170), step = tally ? 1 + count / 900 : 1;
            Vector3 way = Vector3.zero;
            for (int i = first + step; i <= count; i += step)
            {
                Vector3 a = s.Path[i - step], b = i < count ? s.Path[i] : now, next = b - a;
                if (next.sqrMagnitude < 1e-5f) continue;
                if (way == Vector3.zero) way = next;
                // Thin next to the plane, and broad when the whole town is in the picture.
                float k = tally ? 1f : (i - first) / (float)(count - first + 1), full = tally ? 0.95f : 0.62f * k * k * Mathf.Clamp01((count - i) / 4f + 0.15f), wide = tally ? 1.3f : 0.055f;
                Line(a, b, way, next, wide, c, full, full);
                way = next;
            }
            if (tally && cheer <= 0f)
            {
                air.Point(now + Vector3.up * 0.4f, 2.6f, c, 0.95f, FoldAir.Dot); air.Point(now + Vector3.up * 0.4f, 1.5f, Color.white, 1f, FoldAir.Dot);
                air.Point(now + Vector3.up * 0.5f, 5f + 3f * Mathf.Repeat(time * 0.8f, 1f), c, 0.8f * (1f - Mathf.Repeat(time * 0.8f, 1f)), FoldAir.Ring);
            }
        }

        void Line(Vector3 a, Vector3 b, Vector3 wayA, Vector3 wayB, float wide, Color c, float fullA, float fullB) => air.Line(a, b, wayA, wayB, wide, wide, c, fullA, fullB);

        /// <summary>The marked roofs breathe light, so that they are found from up there.</summary>
        void Marks()
        {
            for (int m = 0; m < 3; m++)
            {
                var b = game.City.Blocks[game.City.Marks[m]];
                var at = new Vector3(b.Middle.x, b.Top, b.Middle.y);
                for (int k = 0; k < 3; k++)
                {
                    float t = Mathf.Repeat(time * 0.22f + k / 3f + m * 0.2f, 1f);
                    air.Point(at + Vector3.up * (0.3f + 11f * t), Rules.Ring * (1.05f - 0.25f * t), new Color(1f, 0.62f, 0.22f), 0.55f * (1f - t) * Mathf.Clamp01(t * 6f), FoldAir.Ring);
                }
            }
            // Where the plane goes at first, for whoever is about to throw it.
            if (game.Phase != Phase.Air) return;
            for (int p = 0; p < 2; p++)
            {
                if (game.Thrown(p) || (viewer >= 0 && viewer != p) || game.Age < Rules.ThrowDeaf) continue;
                ref var seat = ref game.Seats[p];
                var aim = Game.Aim(seat);
                var fly = Flier.Throw(Game.Hand(p), aim.x, aim.y, seat.Winding ? Game.Power(seat.Held) : 0.55f);
                for (int i = 0; i < Hints; i++)
                {
                    for (int k = 0; k < 8; k++) Flier.Step(ref fly, game.Crafts[p], null, game.Wind, game.WindTime, Rules.Dt * 3f, false, p, null);
                    float a = 1f - i / (float)Hints;
                    air.Point(fly.Body.At, 0.045f + 0.012f * i * 0.3f, Color.Lerp(Make.PlayerColors[p], Color.white, 0.5f), (seat.Winding ? 0.95f : 0.55f) * a, FoldAir.Dot);
                }
            }
        }

        /// <summary>Warm air comes up from the hot roofs.</summary>
        void Warm(float dt)
        {
            foreach (var b in game.City.Blocks)
                if (b.Hot && Random.value < dt * 2.2f)
                    air.Puff(new Vector3(b.Middle.x + Random.Range(-0.4f, 0.4f) * b.Size.x, b.Top + 0.5f, b.Middle.y + Random.Range(-0.4f, 0.4f) * b.Size.y), Vector3.up, 1.6f, 0.7f, 5f, new Color(1f, 0.80f, 0.60f), 0.13f, FoldAir.Steam, 0f, 1.2f, true);
        }

        // ---------------------------------------------------------------- cameras

        void Cameras(float dt)
        {
            bool own = game.Phase == Phase.Air;
            Cam.enabled = !own;
            for (int p = 0; p < 2; p++) Cams[p].enabled = own && (viewer < 0 || p == Watched);
            if (!own) { if (game.Phase == Phase.Fold || cheer > 0f) Portrait(); else Overview(); return; }
            for (int p = 0; p < 2; p++)
            {
                if (viewer < 0) Cams[p].rect = new Rect(p * 0.5f, 0f, 0.5f, 1f);
                Chase(p, dt);
            }
        }

        /// <summary>Both players on the balcony, the evening behind them.</summary>
        void Portrait()
        {
            var drift = new Vector3(0.10f * Mathf.Sin(time * 0.31f), 0.05f * Mathf.Sin(time * 0.43f), 0f);
            float aspect = Mathf.Max(0.8f, Cam.aspect), wide = Mathf.Clamp(1.7777f / aspect, 1f, 1.9f);
            bool fold = game.Phase == Phase.Fold;
            // The panels cover what is low in the picture, so the players stand high in it.
            var at = new Vector3(0f, Rules.Floor + (fold ? 1.75f : 1.45f), 0.25f) + drift;
            var look = new Vector3(0f, Rules.Floor + (fold ? 0.80f : 1.15f), 3.2f);
            Cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(look - at));
            Cam.fieldOfView = Mathf.Min(95f, 2f * Mathf.Atan(Mathf.Tan((fold ? 46f : 42f) * 0.5f * Mathf.Deg2Rad) * wide) * Mathf.Rad2Deg);
        }

        /// <summary>The whole way both of them went, from the side: out from the balcony on the left, and down to the right.</summary>
        void Overview()
        {
            float swing = Mathf.Lerp(-14f, 12f, Ease(game.Age / 5f)), high = Mathf.Tan(23f * Mathf.Deg2Rad), wide = high * Cam.aspect;
            var back = Quaternion.Euler(0f, swing, 0f) * new Vector3(0.66f, 0.72f, 0.20f).normalized;
            var turn = Quaternion.LookRotation(-back);
            Vector3 right = turn * Vector3.right, up = turn * Vector3.up;
            // Everything both planes passed, on a sheet across the view: where its middle is, and how far away it all fits.
            float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f, near = -1e9f;
            void Take(Vector3 p)
            {
                float x = Vector3.Dot(p, right), y = Vector3.Dot(p, up);
                x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y); near = Mathf.Max(near, Vector3.Dot(p, back));
            }
            foreach (var s in sides) { Take(s.Shown); Take(s.Held); for (int i = 0; i < s.Path.Count; i += 8) Take(s.Path[i]); }
            // The scores are written over the lower part, so the ways belong between Low and High, from the bottom of the picture up.
            const float Low = 0.46f, High = 0.90f, Side = 0.80f;
            float far = Mathf.Max(110f, Mathf.Max((x1 - x0) / (2f * wide * Side), (y1 - y0) / (2f * high * (High - Low)))) * 1.04f + 10f;
            float lift = (Low + High - 1f) * high * far;
            Cam.transform.SetPositionAndRotation(right * ((x0 + x1) * 0.5f) + up * ((y0 + y1) * 0.5f - lift) + back * (near + far), turn);
            Cam.fieldOfView = 46f;
        }

        void Chase(int p, float dt)
        {
            var s = sides[p];
            ref var seat = ref game.Seats[p];
            ref var plane = ref game.Planes[p];
            var cam = Cams[p];
            Vector3 eye, look;
            float fov, quick;
            if (plane.State == State.Hand)
            {
                // Over the shoulder.
                var aim = Game.Aim(seat);
                var turn = Quaternion.Euler(-aim.y * 0.55f, aim.x * 0.9f, 0f);
                float wound = seat.Winding ? Game.Power(seat.Held) : 0f;
                eye = Game.Hand(p) + turn * new Vector3(0.38f, 0.62f, -2.7f - 0.25f * wound);
                eye.y = Mathf.Clamp(eye.y, Rules.Floor + 0.9f, Rules.Floor + 3.4f); eye.z = Mathf.Max(eye.z, 0.45f);
                look = Game.Hand(p) + Quaternion.Euler(-aim.y * 0.8f, aim.x, 0f) * new Vector3(0f, 0f, 14f) + Vector3.down * 1.6f;
                fov = 58f - 7f * wound; quick = 12f;
                s.Way = turn * Vector3.forward; s.Orbit = 0f; s.Since = 0f;
            }
            else if (plane.State == State.Fly)
            {
                s.Since += dt;
                Vector3 at = s.Shown, vel = plane.Body.Vel;
                float speed = vel.magnitude;
                // Behind it, on the way it goes, not the way it points: that would make anyone dizzy.
                if (speed > 1f) { var flat = vel / speed; flat.y = Mathf.Clamp(flat.y, -0.75f, 0.6f); s.Way = Vector3.Slerp(s.Way, flat.normalized, Toward(2.6f, dt)); }
                eye = at - s.Way * (2.05f + 0.035f * speed) + Vector3.up * 0.80f;
                look = at + s.Way * 5f + Vector3.up * 0.1f;
                fov = 60f + Mathf.Clamp(speed * 0.45f, 0f, 14f); quick = Mathf.Lerp(3f, 11f, Ease(s.Since / 0.9f));
            }
            else
            {
                s.Orbit += dt;
                float a = Mathf.Atan2(-s.Way.x, -s.Way.z) + s.Orbit * 0.28f, out_ = Mathf.Lerp(2.4f, 4f, Ease(s.Orbit / 2.5f));
                eye = s.Shown + new Vector3(Mathf.Sin(a) * out_, Mathf.Lerp(1.2f, 2.1f, Ease(s.Orbit / 2.5f)), Mathf.Cos(a) * out_);
                look = s.Shown + Vector3.up * 0.2f;
                fov = 55f; quick = 4f;
            }
            if (plane.State != State.Hand) eye = Free(s.Shown + Vector3.up * 0.35f, eye);
            float k = s.Placed ? Toward(quick, dt) : 1f;
            s.Placed = true;
            // It moves along with the plane at once, and only what is left over is smoothed.
            Vector3 anchor = plane.State == State.Hand ? Game.Hand(p) : s.Shown;
            s.Eye = Vector3.Lerp(s.Eye, eye - anchor, k); s.Look = Vector3.Lerp(s.Look, look - anchor, k); s.Fov = Mathf.Lerp(s.Fov, fov, Toward(5f, dt));
            Vector3 spot = anchor + s.Eye, to = anchor + s.Look;
            if (plane.State != State.Hand) spot = Free(s.Shown + Vector3.up * 0.2f, spot);
            float shake = s.Shake * s.Shake * 0.10f;
            spot += new Vector3(Mathf.Sin(time * 47f) * shake, Mathf.Sin(time * 53f + 1f) * shake, 0f);
            float roll = plane.State == State.Fly ? Mathf.Clamp(-Vector3.Dot(plane.Body.Turn * Vector3.right, Vector3.up) * -9f, -9f, 9f) : 0f;
            s.Hang = Mathf.Lerp(s.Hang, roll, Toward(2f, dt));
            cam.transform.SetPositionAndRotation(spot, Quaternion.LookRotation(to - spot) * Quaternion.Euler(0f, 0f, s.Hang));
            cam.fieldOfView = Mathf.Min(100f, viewer < 0 && cam.aspect < 1f ? s.Fov * 1.12f : s.Fov);
            posts[p + 1].Rush = plane.State == State.Fly ? Mathf.InverseLerp(26f, 48f, plane.Body.Vel.magnitude) * 0.35f : 0f;
        }

        /// <summary>As near to `to` as it gets from here without a wall in between.</summary>
        Vector3 Free(Vector3 from, Vector3 to)
        {
            const int steps = 10;
            Vector3 last = from;
            for (int i = 1; i <= steps; i++)
            {
                var p = Vector3.Lerp(from, to, i / (float)steps);
                if (Blocked(p)) return last;
                last = p;
            }
            return to;
        }

        bool Blocked(Vector3 p)
        {
            if (p.y < (p.z > City.Shore ? -Rules.Water : 0f) + 0.25f) return true;
            if (p.z > -1f && p.z < Rules.Rail + 0.6f && Mathf.Abs(p.x) < Rules.BalconyHalf + 0.6f && p.y < Rules.Floor + 0.3f && p.y > Rules.Floor - 3.2f) return true;
            foreach (int i in game.City.Near(p.x, p.z))
            {
                var b = game.City.Blocks[i];
                if (p.y < b.Max.y + 0.25f && p.y > b.Min.y - 0.2f && b.Over(p.x, p.z, 0.35f)) return true;
            }
            return false;
        }
    }
}
