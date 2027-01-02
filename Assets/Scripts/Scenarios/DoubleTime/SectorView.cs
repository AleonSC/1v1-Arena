using System.Collections.Generic;
using Foresight;
using Sector.Sim;
using UnityEngine;

namespace Sector
{
    /// <summary>Everything there is to see of Double Time, through the eyes of whoever plays here.</summary>
    public sealed class SectorView : IPicture<Match>
    {
        /// <summary>How far in front of the board one stops, and how much further ahead whatever belongs to the rival is: they run where one can see them.</summary>
        public const float Stop = 5.4f, Theirs = 3f, Leads = 4.6f;
        /// <summary>Half as wide as the board is, how high its middle hangs, and how wide a picture 720 high would have to be seen at.</summary>
        const float Board = 1.86f, Middle = 1.72f, Wide = 58.7f, Eye = 1.62f;
        const int Drones = 26, Sparks = 170, Drops = 150;
        static readonly float[] sides = { -1.9f, 1.5f, -0.9f, 2.1f, -2.2f, 0.9f, -1.4f, 1.9f };

        struct Spark { public Vector3 At, Speed; public float Age, Life, Size, Turn; public Color Paint; }
        struct Flash { public Vector3 At, From; public float Age, Size; public Color Paint; public int Who; }

        public readonly Camera Camera;
        readonly PostFx fx;
        readonly int eyes;
        readonly SectorStreet street;
        readonly SectorRunner rival;
        readonly SectorFx lights;
        readonly SectorThing[] drones = new SectorThing[Drones * 2], cells = new SectorThing[10];
        readonly SectorThing gun, drum, legs;
        readonly Transform sky, koi;
        readonly Transform[] rings = new Transform[3], boards = new Transform[4];
        readonly Renderer[] ringParts = new Renderer[3], boardParts = new Renderer[4], boardWet = new Renderer[4];
        readonly List<Material> paints = new List<Material>();
        readonly List<Mesh> made = new List<Mesh>();
        readonly Material road;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Slip[] slip = new Slip[2];
        readonly float[] was = new float[2], wasBeat = new float[2], shot = { 9f, 9f }, gone = new float[4], spentFor = { 9f, 9f };
        readonly int[] spent = { -1, -1 };
        readonly Spark[] sparks = new Spark[Sparks];
        readonly Flash[] flashes = new Flash[14];
        readonly float[] fell = new float[4], into = new float[6];
        int nextSpark, nextFlash, nextFell;
        float now, zapped = 9f, stunned = 9f, kick, roll, spin, load, drumUp, lit, low;
        Vector2 aim, sights;
        Vector3 zapFrom, zapEye, muzzle;
        bool cut = true;

        /// <summary>Metres from the start, for both, as they are shown.</summary>
        public readonly float[] At = new float[2];
        /// <summary>Whose eyes these are.</summary>
        public int Eyes => eyes;
        /// <summary>Seconds since the last zap, and since they were stunned.</summary>
        public float Zapped => zapped;
        public float Stunned => stunned;
        /// <summary>How close the next one is that is about to zap them, 0 to 1.</summary>
        public float Threat { get; private set; }
        public Vector3 Drum => drum.At.position;

        /// <param name="who">Who plays here, or -1 for somebody who only watches: they see it as Player 1 does.</param>
        public SectorView(Transform world, Match g, int who)
        {
            eyes = Mathf.Max(0, who);
            Camera = Make.Cam(world, "Camera", SectorLook.Ink);
            Camera.nearClipPlane = 0.07f; Camera.farClipPlane = 900f; Camera.fieldOfView = Wide;
            fx = Camera.GetComponent<PostFx>();
            fx.Set(0.55f, 0.82f, 0.42f, 1.12f, 0.22f);
            fx.Grain = 0.2f; fx.Fringe = 0.12f;
            var sun = Make.Sun(world, Color.white, 0.2f, new Vector3(50f, 20f, 0f)); sun.shadowStrength = 0f;

            var signs = Resources.Load<Texture2D>("DoubleTime/Signs"); var fish = Resources.Load<Texture2D>("DoubleTime/Koi");
            Material Paint(string shader, float upside = 0f, int queue = -1)
            {
                var m = SectorLook.Paint(shader);
                m.SetFloat("_Flip", upside);
                if (shader == "SectorSolid") { m.SetTexture("_Signs", signs); m.SetVector("_Tint", new Vector4(1f, 1f, 1f, 0f)); m.SetFloat("_Floor", 0f); }
                if (shader == "SectorGlow") { m.SetTexture("_Koi", fish); m.SetFloat("_Much", 1f); m.SetFloat("_Gone", 0f); m.SetFloat("_Floor", 0f); }
                if (queue >= 0) m.renderQueue = queue;
                paints.Add(m);
                return m;
            }
            Material Line(Color c, float thick) { var m = Paint("SectorInk"); m.SetVector("_Line", new Vector4(c.r, c.g, c.b, thick)); return m; }
            Material solid = Paint("SectorSolid"), wet = Paint("SectorSolid", 1f), glow = Paint("SectorGlow"), glowWet = Paint("SectorGlow", 1f, 2700), ink = Line(SectorLook.Ink, 0.0042f), halo = Line(SectorLook.Pink, 0.0052f), thin = Line(SectorLook.Ink, 0.0032f), ring = Paint("SectorRing");
            road = Paint("SectorRoad");
            road.SetVector("_Mine", SectorLook.Of(true)); road.SetVector("_Theirs", SectorLook.Of(false));

            sky = SectorThing.Part(world, "Sky", Keep(Cube()), Paint("SectorSky")).transform; sky.localScale = Vector3.one * 400f;
            street = new SectorStreet(world, g.Course, solid, wet, road);
            rival = new SectorRunner(world, solid, halo, wet, false);
            Mesh a = Keep(SectorModels.Drone(SectorLook.Pink)), b = Keep(SectorModels.Drone(SectorLook.Violet));
            for (int i = 0; i < drones.Length; i++) { drones[i] = new SectorThing(world, "Drone", i % 3 == 0 ? b : a, solid, ink, wet); drones[i].Shown = false; }

            var flat = Keep(Square(0f)); var disc = Keep(Square(4f)); var swims = Keep(Fish());
            for (int i = 0; i < 4; i++)
            {
                var r = SectorThing.Part(world, "Board", disc, glow); boardParts[i] = r; boards[i] = r.transform;
                boardWet[i] = SectorThing.Part(world, "Board wet", disc, glowWet);
                float size = i < 2 ? 1f : 0.82f, z = g.Course.From[i % 2 + 1] + Stop + (i < 2 ? 0f : Theirs);
                boards[i].localScale = boardWet[i].transform.localScale = Vector3.one * (Board * 1.2f * size);
                boards[i].localPosition = boardWet[i].transform.localPosition = OnRoad(g, i < 2 ? 0f : SectorStreet.Rival, Middle * size, z);
            }
            koi = SectorThing.Part(world, "Koi", swims, glow).transform;
            lights = new SectorFx(world, glow);

            var hold = Camera.transform;
            gun = new SectorThing(hold, "Gun", Keep(SectorModels.Gun(SectorLook.Of(true))), solid, thin);
            legs = new SectorThing(hold, "Legs", Keep(Legs()), solid, thin); legs.Shown = false;
            drum = new SectorThing(hold, "Drum", Keep(SectorModels.Drum(SectorLook.Of(true))), solid, thin);
            drum.At.localScale = Vector3.one * Round; drum.Shown = false;
            var cell = Keep(SectorModels.Cell());
            for (int i = 0; i < cells.Length; i++) { cells[i] = new SectorThing(drum.At, "Cell", cell, solid, thin); cells[i].Shown = false; }
            for (int i = 0; i < 3; i++) { var r = SectorThing.Part(world, "When", flat, ring); ringParts[i] = r; rings[i] = r.transform; }
            Reset(g);
        }

        public void Destroy()
        {
            street.Destroy(); rival.Destroy(); lights.Destroy();
            foreach (var m in made) Object.Destroy(m);
            foreach (var m in paints) Object.Destroy(m);
        }

        Mesh Keep(Mesh m) { made.Add(m); return m; }

        static Mesh Cube()
        {
            var s = new SectorShape();
            s.Box(Vector3.zero, Vector3.one * 2f, SectorShape.Paint(Color.white));
            return s.Make("Sky");
        }

        static Mesh Square(float kind)
        {
            var s = new SectorShape();
            s.Quad(new Vector3(-1f, -1f, 0f), new Vector3(-1f, 1f, 0f), new Vector3(1f, 1f, 0f), new Vector3(1f, -1f, 0f), SectorShape.Paint(Color.white, 1f), new Vector4(-1f, -1f, kind, 0f), new Vector4(1f, 1f, kind, 0f));
            return s.Make("Square");
        }

        static Mesh Fish()
        {
            var s = new SectorShape();
            s.Quad(new Vector3(-2f, -1f, 0f), new Vector3(-2f, 1f, 0f), new Vector3(2f, 1f, 0f), new Vector3(2f, -1f, 0f), SectorShape.Paint(Color.white, 1f), new Vector4(-1f, -1f, 5f, 0f), new Vector4(1f, 1f, 5f, 0f));
            return s.Make("Koi");
        }

        /// <summary>Your own, in a slide.</summary>
        static Mesh Legs()
        {
            var s = new SectorShape();
            Color32 cloth = SectorShape.Paint(SectorLook.Cloth), boot = SectorShape.Paint(SectorLook.Dark), light = SectorShape.Paint(SectorLook.Cyan, 1f);
            foreach (int e in new[] { -1, 1 })
            {
                Vector3 hip = new Vector3(e * 0.12f - 0.05f, -0.75f, 0.15f), knee = new Vector3(e * 0.16f - 0.06f, -0.42f - e * 0.05f, 0.62f), foot = new Vector3(e * 0.13f - 0.08f, -0.5f - e * 0.03f, 1.12f - e * 0.1f);
                s.Tube(cloth, 12, true, (hip, 0.11f), (knee, 0.085f), (foot, 0.062f));
                s.Tube(boot, 12, true, (foot + new Vector3(0f, 0f, 0.02f), 0.078f), (foot + new Vector3(0f, 0.05f, 0.1f), 0.075f), (foot + new Vector3(0f, 0.2f, 0.13f), 0.056f));
                s.Tube(light, 10, true, (foot - new Vector3(0f, 0f, 0.05f), 0.071f), (foot - new Vector3(0f, 0f, 0.03f), 0.073f));
            }
            return s.Make("Legs");
        }

        // ---------------------------------------------------------------- flow

        public void Reset(Match g)
        {
            Before(g);
            for (int i = 0; i < 2; i++) { slip[i].Fade(0f); shot[i] = spentFor[i] = 9f; spent[i] = -1; }
            for (int i = 0; i < Sparks; i++) sparks[i].Life = 0f;
            for (int i = 0; i < flashes.Length; i++) flashes[i].Age = 9f;
            for (int i = 0; i < 4; i++) { gone[i] = Finished(g, i) ? 1f : 0f; fell[i] = 9f; }
            for (int i = 0; i < 6; i++) into[i] = 9f;
            zapped = stunned = 9f; kick = load = drumUp = 0f; cut = true;
        }

        /// <summary>The next step is about to be taken: this is where they come from.</summary>
        public void Before(Match g) { for (int i = 0; i < 2; i++) { was[i] = g.P[i].At; wasBeat[i] = g.P[i].Beat; } }

        static Vector3 Way(float at) => new Vector3(0f, 0f, at);
        void IPicture<Match>.Mark(Match a, Match b, float t) { for (int i = 0; i < 2; i++) slip[i].Mark(Way(Mathf.Lerp(a.P[i].At, b.P[i].At, t))); }
        void IPicture<Match>.Settle(Match a, Match b, float t) { for (int i = 0; i < 2; i++) { slip[i].Settle(Way(Mathf.Lerp(a.P[i].At, b.P[i].At, t)), 12f); was[i] = a.P[i].At; wasBeat[i] = a.P[i].Beat; } }
        void IPicture<Match>.Fade(float left) { slip[0].Fade(left); slip[1].Fade(left); }

        bool Finished(Match g, int board) { ref var r = ref g.P[board < 2 ? eyes : 1 - eyes]; int leg = board % 2; return r.Leg > leg || r.Phase == Phase.Done || r.Leg == leg && r.Phase != Phase.Run && r.Phase != Phase.Aim; }

        static Vector3 OnRoad(Match g, float x, float y, float at) => new Vector3(Course.Look(g.Course.Across, at) + x, Course.Look(g.Course.High, at) + y, at);

        /// <summary>Where a target hovers.</summary>
        Vector3 Spot(Match g, int who, int leg, int note)
        {
            var m = g.Course.Marks[leg][Mathf.Min(note, g.Course.Marks[leg].Length - 1)];
            float x = sides[((m.Sixteenth >> 1) * 3 + (m.Sixteenth & 1)) & 7], at = g.Course.Place(leg, m.Beat) + Rules.Range;
            return who == eyes ? OnRoad(g, x * 0.92f, m.High, at) : OnRoad(g, SectorStreet.Rival + x * 0.5f, m.High * 0.92f, at + Theirs);
        }

        /// <summary>The one to shoot next.</summary>
        public Vector3 Target(Match g) { int n = g.P[eyes].First; while (g.P[eyes].Is(n)) n++; return Spot(g, eyes, Mathf.Min(g.P[eyes].Leg, Rules.Legs - 1), n); }

        void Burst(Vector3 at, int many, float speed, float size, float ahead, float life = 0.8f)
        {
            for (int i = 0; i < many; i++)
            {
                var v = Random.onUnitSphere * (speed * Random.Range(0.35f, 1.5f)); v.y += 1.6f; v.z += ahead;
                int k = Random.Range(0, 4);
                sparks[nextSpark++ % Sparks] = new Spark { At = at, Speed = v, Life = life * Random.Range(0.55f, 1.3f), Size = size * Random.Range(0.5f, 1.6f), Turn = Random.Range(0f, 6f), Paint = k == 0 ? SectorLook.Pink : k == 1 ? SectorLook.Cyan : k == 2 ? SectorLook.White : SectorLook.Amber };
            }
        }

        public void Happen(Match g, in Moment m)
        {
            bool me = m.Who == eyes;
            switch (m.Kind)
            {
                case Ev.Shot:
                    var at = Spot(g, m.Who, m.Leg, m.Note);
                    Burst(at, me ? 12 + m.Quality * 6 : 9, 4.6f, me ? 0.085f : 0.06f, me ? 3f : 5f);
                    flashes[nextFlash++ % flashes.Length] = new Flash { At = at, Size = m.Quality == 3 ? 1.25f : 0.8f, Paint = m.Quality == 3 ? SectorLook.Amber : me ? SectorLook.Cyan : SectorLook.Pink, Who = m.Who };
                    shot[m.Who] = 0f; if (me) { kick = 1f; aimed = at; }
                    break;
                case Ev.Dry: shot[m.Who] = 0f; if (me) { kick = 0.8f; aimed = Vector3.zero; } break;
                case Ev.Zap: case Ev.Stun:
                    spent[m.Who] = m.Note; spentFor[m.Who] = 0f;
                    if (me) { zapped = 0f; if (m.Kind == Ev.Stun) stunned = 0f; zapFrom = Spot(g, m.Who, m.Leg, m.Note); Burst(muzzle, m.Kind == Ev.Stun ? 26 : 12, 2.6f, 0.03f, g.P[eyes].Going, 0.5f); }
                    else Burst(rival.Chest, m.Kind == Ev.Stun ? 18 : 8, 2.5f, 0.05f, g.P[m.Who].Going, 0.5f);
                    break;
                case Ev.Fire:
                    shot[m.Who] = 0f; if (me) kick = 1.4f;
                    int b = (me ? 0 : 2) + Mathf.Min(m.Leg, 1);
                    Burst(Hole(g, b, m.Who), m.Much >= 9 ? 34 : 14, 3.8f, 0.07f, -1.5f);
                    flashes[nextFlash++ % flashes.Length] = new Flash { At = Hole(g, b, m.Who), Size = m.Much >= 9 ? 2f : 1f, Paint = m.Much >= 9 ? SectorLook.Amber : SectorLook.White, Who = m.Who };
                    break;
                case Ev.Load:
                    if (!me) break;
                    if (m.Quality == 0) fell[nextFell++ % fell.Length] = 0f;
                    else { into[Mathf.Clamp(m.Much - 1, 0, 5)] = m.Quality == 3 && m.Much > 1 ? -0.1f : 0f; if (m.Quality == 3 && m.Much > 1) into[m.Much - 2] = 0f; }
                    break;
                case Ev.Shut: if (me) kick = 1f; break;
                case Ev.Win: Burst(m.Who == eyes ? OnRoad(g, 0f, 2.4f, At[eyes] + 5f) : rival.Chest, 60, 6f, 0.1f, 6f, 1.6f); break;
            }
        }
        Vector3 aimed;

        Vector3 Hole(Match g, int board, int who)
        {
            float size = board < 2 ? 1f : 0.82f;
            Vector2 p = g.P[who].Hole; if (p.magnitude > 12f) p = p.normalized * 12f;
            return boards[board].localPosition + new Vector3(p.x, p.y, 0f) * (Board * size / 10f) + new Vector3(0f, 0f, -0.05f);
        }

        // ---------------------------------------------------------------- one picture

        /// <param name="blend">How far it is from the step before to the latest, 0 to 1.</param>
        public void Draw(Match g, float blend, bool open, float dt)
        {
            now += dt;
            for (int i = 0; i < 2; i++) At[i] = Mathf.Lerp(was[i], g.P[i].At, blend) + slip[i].By.z;
            ref var me = ref g.P[eyes]; ref var foe = ref g.P[1 - eyes];
            float beat = me.Beat < wasBeat[eyes] ? me.Beat : Mathf.Lerp(wasBeat[eyes], me.Beat, blend), late = (me.Beat - beat) * Match.Spb(me); // what is drawn is this much older than the rules
            for (int i = 0; i < 2; i++) { shot[i] += dt; spentFor[i] += dt; }
            for (int i = 0; i < 4; i++) { fell[i] += dt; if (Finished(g, i)) gone[i] = Mathf.Min(1f, gone[i] + dt * 1.8f); else gone[i] = 0f; }
            for (int i = 0; i < 6; i++) into[i] += dt;
            zapped += dt; stunned += dt;
            kick = Mathf.Max(0f, kick - kick * 13f * dt);
            Ease(ref load, me.Phase == Phase.Load || me.Phase == Phase.Shut ? 1f : 0f, 11f, dt);
            Ease(ref lit, me.Down ? 0f : 1f, 9f, dt);

            float song = Song.Beat(me.Phase, me.Leg, beat), pulse = Mathf.Exp(-Mathf.Repeat(song, 1f) * 4.2f) * lit;
            Shader.SetGlobalVector(shared, new Vector4(now % 3600f, song, pulse, lit));
            road.SetFloat("_At", At[eyes]);

            See(g, me, dt);
            var hold = Camera.transform;
            sky.localPosition = hold.localPosition;
            float drift = Mathf.Repeat(now * 0.016f + 0.35f, 1f);
            koi.localPosition = hold.localPosition + new Vector3(-62f + drift * 124f, 21f + Mathf.Sin(now * 0.5f) * 1.6f, 66f); koi.localScale = Vector3.one * 9f;

            lights.Begin(hold.localPosition, hold.localRotation);
            Boards(g);
            Threat = 0f;
            Swarm(g, me, eyes, 0, beat);
            Swarm(g, foe, 1 - eyes, Drones, foe.Beat);
            float left = g.Course.Length - At[1 - eyes], ahead = At[1 - eyes] + Mathf.Lerp(0.6f, Leads, Smooth(left / 30f)); // side by side at the finish, where it counts
            g.Course.Hop(ahead, out float up, out float down); // they jump where one sees the gap
            rival.Draw(foe, OnRoad(g, SectorStreet.Rival, 0f, ahead), Course.Look(g.Course.Heading, ahead), up, down, g.Over && g.Winner == 1 - eyes, shot[1 - eyes], Song.Beat(foe.Phase, foe.Leg, foe.Beat), now, dt);
            if (foe.Down || foe.Charge > 0 && Hash(now * 9f) > 0.55f) for (int i = 0; i < (foe.Down ? 5 : 1); i++) Crackle(rival.Chest - new Vector3(0f, 0.2f, 0f), 0.62f, foe.Down ? 0.016f : 0.01f, i, 0.9f);

            Hands(g, me, beat, dt);
            Chambers(g, me, beat, dt);
            When(g, me, beat, late, open);
            Light(g, me, dt);
            Rain(g, me);
            lights.End();
            cut = false;

            fx.Rush = Mathf.Clamp01((me.Going - 8.8f) / 3f) * 0.55f * lit;
            fx.Fringe = 0.12f + 1.4f * Mathf.Exp(-zapped * 7f) + (me.Down ? 0.8f : 0f);
            fx.Saturation = Mathf.Lerp(0.5f, 1.12f, lit);
            fx.Bloom = 0.55f + 0.9f * Mathf.Exp(-stunned * 6f);
        }
        static readonly int shared = Shader.PropertyToID("_SectorNow");

        static void Ease(ref float v, float to, float speed, float dt) => v += (to - v) * (1f - Mathf.Exp(-speed * dt));
        static float Hash(float x) => Mathf.Repeat(Mathf.Sin(Mathf.Floor(x) * 12.9898f) * 43758.547f, 1f);
        static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        /// <summary>The camera is their head.</summary>
        void See(Match g, in Runner me, float dt)
        {
            float at = At[eyes], s = Mathf.Clamp01(me.Going / 11f), a = me.Steps * 2f * Mathf.PI;
            g.Course.Hop(at, out float up, out float down);
            low = down;
            float gate = 99f; foreach (float f in g.Course.From) if (f >= at - 0.01f) gate = Mathf.Min(gate, f - at); // everybody stands in the middle in front of a board
            float x = Mathf.Sin(a) * 0.06f * s + 0.75f * Mathf.Sin(at * 0.105f) * Mathf.Clamp01((Mathf.Min(gate, at - g.Course.From[me.Leg]) - 2f) / 14f);
            float y = Eye + Mathf.Abs(Mathf.Sin(a)) * 0.08f * s + up * 0.95f - down * 0.95f;
            float slope = Course.Look(g.Course.High, at + 1f) - Course.Look(g.Course.High, at - 0.5f);
            float pitch = 3.75f - slope * 24f - Mathf.Sin(a * 2f) * 0.25f * s - up * 3f + down * 1.5f, tilt = -Mathf.Sin(a) * 0.75f * s - down * 6f, turn = Mathf.Atan(Course.Look(g.Course.Heading, at)) * Mathf.Rad2Deg;
            tilt -= (Course.Look(g.Course.Heading, at + 4f) - Course.Look(g.Course.Heading, at)) * 28f * s;
            if (zapped < 0.6f) // a jolt, away from where it came from
            {
                float d = Mathf.Exp(-zapped * 6f), way = zapFrom.x > zapEye.x ? 1f : -1f;
                tilt += way * d * 7f * Mathf.Cos(zapped * 26f); turn -= way * d * 4f; pitch += Mathf.Sin(zapped * 60f) * d * 3.4f; x -= way * d * 0.1f; y -= Mathf.Sin(Mathf.Clamp01(zapped / 0.5f) * Mathf.PI) * 0.14f;
            }
            if (me.Stunned) // down on their knees, shaking
            {
                float u = me.StunFor / Rules.Stun, d = u < 0.18f ? Smooth(u / 0.18f) : 1f - Smooth((u - 0.72f) / 0.5f), shiver = Mathf.Clamp01(1.05f - u);
                y -= d * 0.72f; tilt += d * 13f + Mathf.Sin(now * 83f) * 1.7f * shiver; pitch += d * 11f + Mathf.Sin(now * 71f) * 1.3f * shiver; x += Mathf.Sin(now * 97f) * 0.02f * shiver;
            }
            pitch -= kick * 0.5f;
            var t = Camera.transform;
            t.localPosition = zapEye = OnRoad(g, x, y, at);
            t.localRotation = Quaternion.Euler(pitch, turn, 0f) * Quaternion.Euler(0f, 0f, tilt);
            Camera.fieldOfView = Wide + Mathf.Clamp01((me.Going - 8f) / 4f) * 5f + (Camera.aspect < 1f ? 14f : 0f);
        }

        // ---------------------------------------------------------------- targets

        void Boards(Match g)
        {
            for (int i = 0; i < 4; i++)
            {
                int who = i < 2 ? eyes : 1 - eyes; ref var r = ref g.P[who];
                bool there = gone[i] < 1f && Mathf.Abs(boards[i].localPosition.z - At[eyes]) < 170f;
                boardParts[i].enabled = boardWet[i].enabled = there;
                if (!there) continue;
                block.SetFloat("_Gone", gone[i]); block.SetFloat("_Much", 1f); block.SetFloat("_Flip", 0f); block.SetFloat("_Floor", 0f);
                boardParts[i].SetPropertyBlock(block);
                block.SetFloat("_Flip", 1f); block.SetFloat("_Much", 0.7f); block.SetFloat("_Floor", Course.Look(g.Course.High, boards[i].localPosition.z));
                boardWet[i].SetPropertyBlock(block);
                if (r.Leg != i % 2 || r.Phase != Phase.Aim || !r.Fired) continue;
                var p = Hole(g, i, who); // the hole glows
                float hot = Mathf.Exp(-shot[who] * 2f);
                lights.Spot(p, 0.42f, who == eyes ? SectorLook.Cyan : SectorLook.Pink, 0.4f + 0.6f * hot); lights.Hoop(p, 0.1f, 0.3f, SectorLook.White, 1f); lights.Spot(p, 0.1f, SectorLook.White, 1f);
                for (int k = 0; k < 7; k++) { float a = k * 0.9f + 0.4f, l = 0.12f + Hash(k * 7f + 3f) * 0.2f; lights.Line(p + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.08f, p + new Vector3(Mathf.Cos(a + 0.16f), Mathf.Sin(a + 0.16f), 0f) * l, 0.006f, SectorLook.White, 0.9f, 0.4f); }
            }
        }

        /// <summary>The drones along a lane: the ones still to come, and the ones that got away and are waiting.</summary>
        void Swarm(Match g, in Runner r, int who, int first, float beat)
        {
            int leg = r.Leg, used = 0;
            bool mine = who == eyes, next = r.Phase != Phase.Run;
            if (next) leg++; // the ones of the next leg can be seen already
            var marks = leg < Rules.Legs && r.Phase != Phase.Done ? g.Course.Marks[leg] : null;
            for (int n = next || marks == null ? 0 : Mathf.Max(0, r.First - 8); marks != null && n < marks.Length && used < Drones; n++)
            {
                bool done = !next && r.Is(n), angry = false, dark = !next && spent[who] == n && spentFor[who] < 0.7f && r.Phase == Phase.Run;
                if (done && !next) for (int a = r.Angry; a != 0; a >>= 6) angry |= (a & 63) - 1 == n;
                if (done && !angry && !dark) continue;
                var p = Spot(g, who, leg, n);
                float far = p.z - At[eyes];
                if (far > 92f) break;
                if (far < -1.5f) continue;
                int k = first + (n * 7 + leg) % Drones; // always the same one, so that nothing flickers
                var d = drones[k];
                used++; taken[k] = true;
                float hover = Mathf.Sin(now * 2.6f + n * 1.7f) * 0.035f, size = (mine ? 1f : 0.84f) * (1f + 0.05f * Mathf.Exp(-Mathf.Repeat(beat, 1f) * 4f)), ground = Course.Look(g.Course.High, p.z);
                var turn = Quaternion.Euler(-4f, (p.x - Course.Look(g.Course.Across, p.z) - (mine ? 0f : SectorStreet.Rival)) * 9f + Mathf.Sin(now * 1.3f + n) * 4f, Mathf.Sin(now * 1.9f + n * 2.3f) * 5f);
                Color light = new Color(1f, 1f, 1f, 0f), aura = (k % 3 == 0 ? SectorLook.Violet : SectorLook.Pink);
                if (angry)
                {
                    float close = Mathf.Clamp01(1f - (far - Rules.Arc) / 6f), flick = Hash(now * 24f + n) > 0.35f ? 1f : 0.4f;
                    if (mine) Threat = Mathf.Max(Threat, 0.25f + 0.75f * close);
                    light = Color.Lerp(SectorLook.Cyan, SectorLook.White, close); light.a = 0.9f * flick; aura = SectorLook.Cyan;
                    p += Random.insideUnitSphere * (0.012f + 0.03f * close); size *= 1f + 0.14f * close;
                    for (int q = 0; q < 2 + (int)(close * 3f); q++) Crackle(p, 0.55f * size + close * 0.25f, 0.011f, n * 5 + q, 0.95f);
                    if (mine && close > 0.25f) lights.Arc(p, Vector3.Lerp(p, muzzle, 0.35f + 0.5f * close), 0.22f, 0.011f, SectorLook.Cyan, close * flick, (int)(now * 26f) + n);
                }
                else if (dark) // it flings itself out of the way
                { light = SectorLook.Ink; light.a = 0.92f; float u = spentFor[who]; p.y -= u * u * 2.2f; p.x += (p.x < Course.Look(g.Course.Across, p.z) + (mine ? 0f : SectorStreet.Rival) ? -1f : 1f) * u * 4.2f; turn = Quaternion.Euler(0f, 0f, u * 60f) * turn; aura.a = 0f; }
                d.At.localPosition = p + new Vector3(0f, hover, 0f); d.At.localRotation = turn; d.At.localScale = Vector3.one * size;
                d.Shown = true; d.Set(ground, light);
                if (dark) continue;
                float mist = Mathf.Exp(-far / 70f);
                lights.Spot(p + new Vector3(0f, hover, 0.3f), (angry ? 1.15f : 0.92f) * size, aura, (0.34f + 0.2f * lit * Mathf.Exp(-Mathf.Repeat(beat, 1f) * 4f)) * mist);
                Vector3 foot = new Vector3(p.x, ground + 0.02f, p.z);
                lights.Hoop(foot + new Vector3(0f, 0.02f, 0f), 0.2f, 0.12f, aura, 0f); // nothing, but keeps the number of them even
                lights.Line(p - new Vector3(0f, 0.3f, 0f), foot, 0.26f, aura, 0.09f * mist, 0.35f);
            }
            for (int i = first; i < first + Drones; i++) { if (!taken[i]) drones[i].Shown = false; taken[i] = false; }
        }
        readonly bool[] taken = new bool[Drones * 2];

        /// <summary>Short arcs all over something.</summary>
        void Crackle(Vector3 p, float r, float wide, int seed, float alpha)
        {
            int k = (int)(now * 21f) * 31 + seed * 7;
            Vector3 Out(int q) => new Vector3(Hash(k + q * 3f + 0.5f) - 0.5f, Hash(k + q * 5f + 11.5f) - 0.5f, Hash(k + q * 7f + 23.5f) * 0.6f - 0.5f).normalized * r;
            lights.Arc(p + Out(1), p + Out(2), r * 0.3f, wide, SectorLook.Cyan, alpha, k, 6);
        }

        // ---------------------------------------------------------------- in one's hands

        /// <summary>How large Round of the drum is, and where it is held up.</summary>
        const float Round = 0.3f;
        static readonly Vector3 held = new Vector3(-0.045f, 0.015f, 1.12f);

        void Hands(Match g, in Runner me, float beat, float dt)
        {
            float s = Mathf.Clamp01(me.Going / 12f), a = me.Steps * 2f * Mathf.PI;
            var eye = Camera.transform;
            Vector3 to = Vector3.zero; bool some = false;
            if (shot[eyes] < 0.12f && me.Phase == Phase.Run && aimed.sqrMagnitude > 0f) { to = aimed; some = true; }
            else if (me.Phase == Phase.Aim) { int b = Mathf.Min(me.Leg, 1); to = me.Fired ? Hole(g, b, eyes) : boards[b].localPosition + new Vector3(sights.x, sights.y, 0f) * (Board / 10f); some = true; }
            else if (me.Phase == Phase.Run) for (int n = me.First; g.Find(me, n, out var note); n++) { if (me.Is(n)) continue; if (Match.Until(me, note) < 1.2f) { to = Spot(g, eyes, me.Leg, n); some = true; } break; }
            var way = Vector2.zero;
            if (some) { var p = Quaternion.Inverse(eye.localRotation) * (to - eye.localPosition); if (p.z > 0.4f) way = new Vector2(p.x / p.z, p.y / p.z); }
            Vector3 at = new Vector3(Camera.aspect < 1.2f ? 0.155f : 0.235f, -0.25f, 0.56f);
            var want = new Vector2(Mathf.Atan(Mathf.Clamp(way.x, -0.9f, 0.9f) - at.x * 0.16f), Mathf.Atan(Mathf.Clamp(way.y, -0.6f, 0.6f) + 0.035f));
            aim = cut ? want : Vector2.Lerp(aim, want, 1f - Mathf.Exp(-17f * dt));
            float x = at.x + load * 0.16f + Mathf.Sin(a) * 0.014f * s, y = at.y - Mathf.Abs(Mathf.Cos(a)) * 0.016f * s + Mathf.Sin(now * 2.2f) * 0.003f - load * 0.95f, z = at.z - kick * 0.1f;
            float yaw = aim.x - load * 0.5f, pitch = aim.y + kick * 0.17f + load * 0.25f, turn = -0.16f + load * 0.5f + Mathf.Sin(a) * 0.02f * s;
            float d = Mathf.Exp(-zapped * 5f); y += d * 0.05f * Mathf.Sin(zapped * 40f); yaw += d * 0.2f * Mathf.Sin(zapped * 31f); turn += d * 0.35f;
            if (me.Stunned) { float u = me.StunFor / Rules.Stun, down = u < 0.18f ? Smooth(u / 0.18f) : 1f - Smooth((u - 0.75f) / 0.45f); y += down * 0.05f; yaw -= down * 0.7f; pitch -= down * 0.28f; turn += down * 0.75f + Mathf.Sin(now * 90f) * 0.03f * down; x -= down * 0.05f; }
            if (me.Phase == Phase.Run && me.Leg == 0 && beat < 0f && !me.Stunned) y -= (1f - Smooth((beat + 4f) / 2f)) * 0.4f;
            y -= low * 0.03f;
            gun.At.localPosition = new Vector3(x, y, z);
            gun.At.localRotation = Quaternion.Euler(-pitch * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg, 0f) * Quaternion.Euler(0f, 0f, turn * Mathf.Rad2Deg);
            var hot = SectorLook.White; hot.a = Mathf.Clamp01(Mathf.Exp(-shot[eyes] * 8f) * 0.9f);
            if (me.Down) { hot = SectorLook.Ink; hot.a = Hash(now * 19f) > 0.7f ? 0.1f : 0.85f; }
            gun.Set(0f, hot);
            muzzle = gun.At.TransformPoint(SectorModels.Muzzle);
            legs.Shown = low > 0.04f;
            legs.At.localPosition = new Vector3(0f, (1f - low) * -0.55f, (1f - low) * -0.3f); legs.At.localRotation = Quaternion.Euler(0f, 0f, 3f);

            // What the zaps have left in it crawls over the gun: more with every one
            Vector3 On(float q, float r) => gun.At.TransformPoint(new Vector3(Mathf.Sin(q * 40f) * 0.07f, 0.02f + r * 0.07f, Mathf.Lerp(-0.2f, 0.95f, Mathf.Repeat(q, 1f))));
            int arcs = me.Down ? 7 : zapped < 0.45f ? 5 : me.Charge;
            for (int i = 0; i < arcs; i++)
            {
                int k = (int)(now * 23f) + i * 17;
                if (!me.Down && zapped > 0.45f && Hash(k * 1.7f + 0.3f) < 0.45f) continue;
                float q = Hash(k + 0.5f); lights.Arc(On(q, Hash(k + 7.5f)), On(q + 0.12f + Hash(k + 3.5f) * 0.25f, Hash(k + 9.5f)), 0.045f, 0.0028f, SectorLook.Cyan, 0.95f, k, 7);
            }
        }

        /// <summary>Loading, without a hand on it: the cells circle the drum, line up with the chamber and snap in on the beat.</summary>
        void Chambers(Match g, in Runner me, float beat, float dt)
        {
            bool on = me.Phase == Phase.Load || me.Phase == Phase.Shut;
            Ease(ref drumUp, on ? me.Phase == Phase.Shut && me.Beat > me.Shut - 0.55f ? 0f : 1f : 0f, on ? 9f : 16f, dt);
            drum.Shown = drumUp > 0.01f;
            if (drumUp <= 0.01f) { spin = 0f; return; }
            drum.At.localPosition = held + new Vector3(0f, (1f - drumUp) * -1f, 0f);
            drum.At.localRotation = Quaternion.Euler(13f, 21f, 0f);
            // It turns so that the next empty chamber is on top. Once all are in it whirls
            if (me.Phase == Phase.Shut) spin += dt * 900f; else Ease(ref spin, me.Shells * 60f, 18f, dt);
            float close = me.Phase == Phase.Shut ? kick : 0f, reach = Camera.aspect < 1.2f ? 0.8f : 1f;
            drum.At.localScale = Vector3.one * (Round * reach * (1f + 0.1f * close));
            var turn = Quaternion.Euler(0f, 0f, spin);
            var flash = SectorLook.White; flash.a = close; drum.Set(0f, flash);
            Vector3 World(Vector3 p) => drum.At.TransformPoint(p);
            // The drum's own mesh doesn't turn with the cells unless it is told to
            drum.At.localRotation = drum.At.localRotation * turn;
            Vector3 Still(Vector3 p) => Quaternion.Inverse(turn) * p; // a place that doesn't turn with it
            int used = 0;
            void Cell(Vector3 p, Quaternion way, float size, bool dead = false)
            {
                if (used >= cells.Length) return;
                var c = cells[used++];
                c.Shown = true; c.At.localPosition = p; c.At.localRotation = way; c.At.localScale = Vector3.one * (0.235f * size);
                var l = SectorLook.Ink; l.a = dead ? Hash(now * 18f) > 0.6f ? 0.2f : 0.9f : 0f; c.Set(0f, l);
                if (!dead) lights.Spot(World(p) - Camera.transform.forward * 0.03f, 0.13f * size * reach, SectorLook.Amber, 0.42f + 0.2f * kick);
            }
            const float seated = 0.23f, front = -1.05f;
            for (int i = 0; i < me.Shells; i++)
            {
                float u = Mathf.Clamp01(into[i] / 0.09f), a = (90f - i * 60f) * Mathf.Deg2Rad;
                Cell(new Vector3(Mathf.Cos(a) * 0.6f, Mathf.Sin(a) * 0.6f, Mathf.Lerp(into[i] < 0f ? front : -0.35f, seated, u)), Quaternion.identity, 1f);
                float f = into[i] / 0.3f;
                if (f > 0f && f < 1f)
                {
                    var p = World(new Vector3(Mathf.Cos(a) * 0.6f, Mathf.Sin(a) * 0.6f, -0.1f));
                    lights.Hoop(p, Round * (0.3f + Smooth(f) * 0.5f), 0.16f * (1f - f) + 0.02f, SectorLook.Amber, 1f - f); lights.Spot(p, Round * 0.75f * (1f - f * 0.5f), SectorLook.White, 0.9f * (1f - f));
                    for (int k = 0; k < 9; k++) { float q = k * 0.7f; var o = Camera.transform.right * Mathf.Cos(q) + Camera.transform.up * Mathf.Sin(q); lights.Line(p + o * Round * (0.3f + f * 0.45f), p + o * Round * (0.36f + f * 0.65f), 0.0035f, k % 2 == 0 ? SectorLook.White : SectorLook.Amber, 1f - f); }
                }
            }
            // The ones that wait their turn, on a circle round it
            for (int i = 0; i < 40; i++) { float a = i * Mathf.PI / 20f + now * 0.25f; if (i % 2 == 0) lights.Line(World(Still(new Vector3(Mathf.Cos(a), Mathf.Sin(a), -0.1f) * 1.42f)), World(Still(new Vector3(Mathf.Cos(a + 0.09f), Mathf.Sin(a + 0.09f), -0.1f) * 1.42f)), 0.0016f, SectorLook.Cyan, 0.5f * drumUp); }
            if (me.Phase == Phase.Load)
            {
                int waiting = 0;
                for (int n = me.First; n < me.First + 12 && g.Find(me, n, out var note) && waiting < 5; n++)
                {
                    if (me.Is(n)) continue;
                    float left = note.Beat - beat; if (left > 4.2f) break;
                    const float into0 = 0.5f;
                    float u = Mathf.Clamp01(1f - left / into0), go = Smooth(u / 0.55f), push = Mathf.Clamp01((u - 0.55f) / 0.45f); push *= push;
                    float a = Mathf.PI / 2f + 0.5f + Mathf.Max(0f, left - into0) * 0.62f, wave = Mathf.Sin(now * 3.1f + n * 1.7f) * 0.05f;
                    var orbit = new Vector3(Mathf.Cos(a) * 1.42f, Mathf.Sin(a) * 1.42f + wave, -0.14f); var line = new Vector3(0f, 0.6f, Mathf.Lerp(front, -0.35f, push));
                    var p = Vector3.Lerp(orbit, line, go); var way = Quaternion.Slerp(Quaternion.Euler(70f + n * 40f + now * 40f, 50f + now * 31f, n * 70f), Quaternion.identity, go);
                    float size = Mathf.Clamp01((4.2f - left) * 2f) * Mathf.Lerp(0.82f, 1f, go);
                    if (size > 0.02f) Cell(Still(p), Quaternion.Inverse(turn) * way, size);
                    if (go > 0.05f) lights.Beam(World(Still(p + new Vector3(0f, 0f, 0.3f))), World(Still(new Vector3(0f, 0.6f, 0f))), 0.006f, SectorLook.Amber, 0.5f * go);
                    waiting++;
                }
            }
            for (int i = 0; i < fell.Length; i++) // dropped: it goes dark and tumbles away
            {
                float v = fell[i]; if (v > 0.8f) continue;
                Cell(Still(new Vector3(-v * 1.1f, 0.6f + Mathf.Sin(v * 2.6f) * 0.5f - v * v * 4.2f, front - v * 0.3f)), Quaternion.Inverse(turn) * Quaternion.Euler(v * 420f, v * 260f, v * 500f), 1f, true);
            }
            for (int i = used; i < cells.Length; i++) cells[i].Shown = false;
            chamber = World(Still(new Vector3(0f, 0.6f, -0.08f)));
        }
        Vector3 chamber;

        // ---------------------------------------------------------------- when to press

        /// <summary>
        /// Right where it has to happen, so that nobody has to look anywhere else: at the next three targets, at the sights, at the chamber.
        /// </summary>
        void When(Match g, in Runner me, float beat, float late, bool open)
        {
            int used = 0;
            float spb = Match.Spb(me);
            if (!me.Down && !g.Over && me.Phase != Phase.Shut)
                for (int n = me.First; used < 3 && n < me.First + 24 && g.Find(me, n, out var note); n++)
                {
                    if (me.Is(n)) continue;
                    float left = note.Beat - beat; // beats, as everything is shown
                    if (left > 2.6f) break;
                    if (note.Kind == Kind.Shot) { var p = Spot(g, eyes, me.Leg, n); Ring(used, p, Mathf.Max(50f, 0.62f / Pixel(p)), left, spb, used); used++; }
                    else if (note.Kind == Kind.Load) { Ring(0, chamber, Round * 0.31f / Pixel(chamber) + 9f, left * 1.15f, spb, 0); used = 1; break; }
                    else { Aims(g, me, note, left, spb); used = 1; break; }
                }
            if (used == 0 && me.Phase == Phase.Aim && !me.Fired) { Aims(g, me, default, 9f, spb); used = 1; }
            for (int i = used; i < 3; i++) ringParts[i].enabled = false;
            var want = me.Phase == Phase.Aim ? me.Sights : Vector2.zero;
            sights = cut || me.Phase != Phase.Aim ? want : Vector2.Lerp(sights, want, 1f - Mathf.Exp(-21f * Time.deltaTime));
        }

        void Aims(Match g, in Runner me, in Note note, float left, float spb)
        {
            float far = sights.magnitude; var s = sights + new Vector2(Mathf.Sin(now * 2.7f), Mathf.Cos(now * 3.3f)) * (far * 0.03f);
            var p = boards[Mathf.Min(me.Leg, 1)].localPosition + new Vector3(s.x, s.y, 0f) * (Board / 10f) + new Vector3(0f, 0f, -0.08f);
            Ring(0, p, left < 3f ? 62f : 0f, left, spb, 0, true, note.Kind == Kind.Aim ? note.Way + 1 : 0);
        }

        /// <summary>How many metres one pixel is there, in a picture 720 high.</summary>
        float Pixel(Vector3 p) { var t = Camera.transform; return Mathf.Max(0.1f, Vector3.Dot(p - t.position, t.forward)) * Mathf.Tan(Camera.fieldOfView * 0.5f * Mathf.Deg2Rad) / 360f; }

        /// <param name="left">Beats until then.</param>
        /// <param name="k">0 is the next one. The ones after it are thinner.</param>
        void Ring(int i, Vector3 p, float r, float left, float spb, int k, bool hair = false, int way = 0)
        {
            float u = Mathf.Clamp01(left / 1.6f), wide = k == 0 ? 1f : k == 1 ? 0.62f : 0.5f, half = Mathf.Max(170f, r * 2.75f + 34f);
            bool hit = k == 0 && Mathf.Abs(left * spb) < Rules.Perfect * 1.35f;
            ringParts[i].enabled = true;
            rings[i].localPosition = p; rings[i].localRotation = Camera.transform.localRotation; rings[i].localScale = Vector3.one * (half * Pixel(p));
            block.Clear();
            block.SetVector(size0, new Vector4(half, r, left > 0f && u < 1f ? r * (1f + u * 1.75f) : 0f, wide));
            block.SetVector(how, new Vector4(hair ? 1f : (k == 0 ? 1f : k == 1 ? 0.6f : 0.35f) * Mathf.Clamp01((2.6f - left) * 2.5f), hit ? 1f : 0f, hair ? 1f : 0f, way));
            block.SetVector(hot, SectorLook.Amber);
            ringParts[i].SetPropertyBlock(block);
            block.Clear();
        }
        static readonly int size0 = Shader.PropertyToID("_Size"), how = Shader.PropertyToID("_How"), hot = Shader.PropertyToID("_Hot");

        // ---------------------------------------------------------------- lights

        void Light(Match g, in Runner me, float dt)
        {
            var eye = Camera.transform;
            for (int i = 0; i < Sparks; i++)
            {
                ref var s = ref sparks[i];
                if ((s.Age += dt) >= s.Life) continue;
                s.Speed.y -= 9f * dt; s.Speed *= Mathf.Max(0.1f, 1f - 1.2f * dt); s.At += s.Speed * dt;
                float u = s.Age / s.Life; if (Vector3.Dot(s.At - eye.localPosition, eye.forward) < 1.1f) continue;
                lights.Splinter(s.At, s.Speed, s.Size * (1f - u * 0.6f), s.Turn + s.Age * 9f, s.Paint, u > 0.6f ? (1f - u) / 0.4f : 1f);
            }
            for (int i = 0; i < flashes.Length; i++)
            {
                ref var f = ref flashes[i];
                f.Age += dt; float u = f.Age / 0.32f; if (u >= 1f) continue;
                lights.Hoop(f.At, f.Size * (0.4f + Smooth(u)), 0.2f * (1f - u) + 0.02f, f.Paint, 1f - u); lights.Spot(f.At, f.Size * 1.7f * (1f - u * 0.4f), f.Paint, 0.85f * (1f - u)); if (u < 0.4f) lights.Spot(f.At, f.Size, SectorLook.White, 1f - u * 2.5f);
                if (f.Age < 0.11f) lights.Beam(f.Who == eyes ? muzzle : rival.Chest + new Vector3(0f, 0.1f, 0.8f), f.At, f.Who == eyes ? 0.02f : 0.028f, f.Who == eyes ? SectorLook.Cyan : SectorLook.Pink, 1f - f.Age / 0.11f);
            }
            if (shot[eyes] < 0.075f && !me.Down)
            {
                float a = 1f - shot[eyes] / 0.09f; lights.Spot(muzzle, 0.36f, SectorLook.Cyan, a); lights.Spot(muzzle, 0.16f, SectorLook.White, a);
                for (int k = 0; k < 8; k++) { float q = k * Mathf.PI / 4f + Hash(now * 40f) * 3f, l = k % 2 == 0 ? 0.26f : 0.14f; var o = eye.right * Mathf.Cos(q) + eye.up * Mathf.Sin(q); lights.Line(muzzle, muzzle + o * l, 0.012f, k % 2 == 0 ? SectorLook.White : SectorLook.Pink, a, 1f); }
            }
            if (zapped < 0.24f) // the drone, to the gun
            {
                var from = zapFrom; if (from.z < eye.localPosition.z + 0.6f) from = eye.position + eye.forward * 0.6f + eye.right * (from.x > eye.localPosition.x ? 0.75f : -0.75f);
                float a = 1f - zapped / 0.26f; int k = (int)(now * 30f);
                for (int i = 0; i < 3; i++) lights.Arc(from, gun.At.TransformPoint(new Vector3(0f, 0.03f, 0.25f + i * 0.3f)), 0.16f, i == 0 ? 0.012f : 0.006f, SectorLook.Cyan, a, k + i * 13, 11);
                lights.Spot(from, 0.6f, SectorLook.Cyan, a);
            }
        }

        void Rain(Match g, in Runner me)
        {
            var eye = Camera.transform.localPosition; var size = new Vector3(17f, 10f, 24f);
            float floor = Course.Look(g.Course.High, eye.z);
            Vector3 fall = new Vector3(0.7f, -12f, -1.2f), seen = (fall - new Vector3(0f, 0f, me.Going)) * 0.021f;
            for (int i = 0; i < Drops; i++)
            {
                var p = new Vector3(Hash(i + 0.5f) * size.x, Hash(i + 400.5f) * size.y, Hash(i + 900.5f) * size.z) + fall * (now * (0.85f + Hash(i + 1400.5f) * 0.3f)) - eye;
                p = new Vector3(Mathf.Repeat(p.x, size.x) - size.x * 0.5f, Mathf.Repeat(p.y, size.y) - size.y * 0.42f, Mathf.Repeat(p.z, size.z) + 0.9f) + eye;
                if (p.y < floor) continue;
                lights.Line(p, p - seen, 0.0035f + (p.z - eye.z) * 0.00035f, rain, 0.32f);
            }
        }
        static readonly Color rain = new Color(0.66f, 0.86f, 1f);

        /// <summary>Where on the screen, from 0 to 1 and from the bottom up. z below 0: behind the camera.</summary>
        public Vector3 Seen(Vector3 at) => Camera.WorldToViewportPoint(at);
    }
}
