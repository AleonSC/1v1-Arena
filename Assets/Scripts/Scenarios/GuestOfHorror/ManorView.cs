using System.Collections.Generic;
using Foresight;
using Manor.Sim;
using UnityEngine;
using Kind = Manor.ManorLook.Kind;

namespace Manor
{
    /// <summary>What the house is about to place, before it does.</summary>
    public struct Ghost { public bool On, Ok; public Card Card; public Vector2 At; }

    /// <summary>
    /// Everything there is to see in Guest of Horror: rooms that are pictures, and whoever walks about in them. There is one set of people, and it takes
    /// its places anew for every eye, since the two players are hardly ever in the same room.
    /// </summary>
    public sealed class ManorView : IPicture<Match>
    {
        static readonly int lightsAt = Shader.PropertyToID("_ManorAt"), lightsGlow = Shader.PropertyToID("_ManorGlow"), even = Shader.PropertyToID("_ManorEven"), half = Shader.PropertyToID("_ManorHalf");
        /// <summary>Where the door is that one sees on the way from room to room.</summary>
        static readonly Vector3 aside = new Vector3(0f, -60f, 0f);

        struct Puff { public Room Room; public Vector3 At, Way; public float Size, Born; public Vector4 Color; }

        readonly Transform root;
        readonly Material cast;
        readonly Camera shown;
        readonly ManorPicture picture;
        /// <summary>The guest's, or the house's, or both for whoever watches.</summary>
        readonly ManorEye[] eyes;
        readonly int who;
        readonly List<ManorRig>[] rigs = new List<ManorRig>[ManorLook.Kinds.Length];
        readonly int[] used = new int[ManorLook.Kinds.Length];
        readonly List<Puff> puffs = new List<Puff>();
        readonly Vector4[] at = new Vector4[5], glow = new Vector4[5];

        // How it was a step before
        Vector2 wasGuest; float wasA; Room wasRoom; int wasDoor;
        readonly Foe[] was = new Foe[Rules.Foes];
        Slip slip;
        readonly Slip[] slips = new Slip[Rules.Foes];

        Vector3 flash; Room flashRoom; float flashed = -9f, ended = -1f, clock, blend = 1f;

        public ManorEye Eye(int i) => eyes[i];
        public ManorPicture Picture => picture;
        public int Eyes => eyes.Length;

        /// <param name="who">Who plays here, or -1 for somebody who only watches.</param>
        public ManorView(Transform parent, int who)
        {
            this.who = who;
            root = new GameObject("Manor").transform;
            root.SetParent(parent, false);
            cast = ManorLook.Paint("ManorCast");
            cast.SetTexture("_Skin", ManorLook.Skins);
            for (int i = 0; i < rigs.Length; i++) rigs[i] = new List<ManorRig>();
            eyes = who < 0 ? new[] { new ManorEye(root, false), new ManorEye(root, true) } : new[] { new ManorEye(root, false) };
            shown = Make.Cam(root, "Camera", Color.black);
            Object.Destroy(shown.GetComponent<PostFx>()); // this has a look of its own
            shown.allowHDR = shown.allowMSAA = false;
            shown.cullingMask = 0;
            picture = shown.gameObject.AddComponent<ManorPicture>();
            picture.Eyes = eyes;
            if (who >= 0) side = new[] { eyes[0], new ManorEye(root, true) };
        }
        /// <summary>Whoever plays is the guest once and the house once, and has an eye for each.</summary>
        readonly ManorEye[] side;

        public void Destroy()
        {
            foreach (var e in eyes) e.Free();
            if (side != null) side[1].Free();
            if (cast != null) Object.Destroy(cast);
        }

        public void Reset(Match g)
        {
            puffs.Clear(); flashed = ended = -9f;
            foreach (var e in side ?? eyes) { e.Was = -1; e.Since = -9f; }
            slip.Fade(0f);
            for (int i = 0; i < slips.Length; i++) slips[i].Fade(0f);
            Before(g);
        }

        /// <summary>Takes down how everything is, before the next step.</summary>
        public void Before(Match g)
        {
            wasGuest = g.Guest.At; wasA = g.Guest.A; wasRoom = g.Guest.Room; wasDoor = g.Guest.Door;
            for (int i = 0; i < was.Length; i++) was[i] = g.Foes[i];
        }

        // ---------------------------------------------------------------- what happens

        void Burst(Room room, Vector2 p, float y, Vector4 color, int n)
        {
            for (int i = 0; i < n && puffs.Count < 60; i++)
                puffs.Add(new Puff { Room = room, At = ManorLook.Place(p, y), Way = new Vector3(Random.Range(-0.55f, 0.55f), Random.Range(0.3f, 1.2f), Random.Range(-0.55f, 0.55f)), Size = Random.Range(0.05f, 0.14f), Born = clock, Color = color });
        }

        static readonly Vector4 blood = new Vector4(0.34f, 0.03f, 0.02f, 0f), dust = new Vector4(0.3f, 0.28f, 0.25f, 0f), iron = new Vector4(0.3f, 0.3f, 0.32f, 0f), paper = new Vector4(0.05f, 0.22f, 0.14f, 0f);

        public void Happen(Match g, in Sim.Event e)
        {
            switch (e.Kind)
            {
                case Ev.Begin: Reset(g); break;
                case Ev.Shot: flash = ManorLook.Place(e.At, 1.4f); flashRoom = e.Room; flashed = clock; break;
                case Ev.Hit: Burst(e.Room, e.At, 1.1f, blood, 9); break;
                case Ev.Fall: Burst(e.Room, e.At, 0.2f, dust, 12); break;
                case Ev.Pop: Burst(e.Room, e.At, 0.2f, paper, 9); break;
                case Ev.Bite: Burst(e.Room, e.At, 0.5f, blood, 8); break;
                case Ev.Snap: Burst(e.Room, e.At, 0.15f, iron, 6); break;
                case Ev.End: ended = clock; break;
            }
        }

        // ---------------------------------------------------------------- where everybody is

        Vector2 Guest(Match g) => Guest(wasGuest, wasRoom, wasDoor, g.Guest, blend);
        static Vector2 Guest(Vector2 from, Room room, int door, Guest to, float t) => room == to.Room && door == to.Door && (from - to.At).sqrMagnitude < 1f ? Vector2.Lerp(from, to.At, t) : to.At;
        static Vector2 Foe(in Foe a, in Foe b, float t) => a.Id == b.Id && a.Room == b.Room && a.Here ? Vector2.Lerp(a.At, b.At, t) : b.At;
        static Vector3 Flat(Vector2 p) => new Vector3(p.x, 0f, p.y);
        static Vector2 By(in Slip s) => new Vector2(s.By.x, s.By.z);

        // See Foresight.IPicture
        void IPicture<Match>.Mark(Match a, Match b, float t)
        {
            slip.Mark(Flat(Guest(a.Guest.At, a.Guest.Room, a.Guest.Door, b.Guest, t)));
            for (int i = 0; i < slips.Length; i++) slips[i].Mark(Flat(Foe(a.Foes[i], b.Foes[i], t)));
        }
        void IPicture<Match>.Settle(Match a, Match b, float t)
        {
            slip.Settle(Flat(Guest(a.Guest.At, a.Guest.Room, a.Guest.Door, b.Guest, t)), 1.5f);
            for (int i = 0; i < slips.Length; i++) slips[i].Settle(Flat(Foe(a.Foes[i], b.Foes[i], t)), 1.5f);
        }
        void IPicture<Match>.Fade(float left) { slip.Fade(left); for (int i = 0; i < slips.Length; i++) slips[i].Fade(left); }

        // ---------------------------------------------------------------- the picture

        ManorRig Take(Kind k)
        {
            var all = rigs[(int)k];
            if (used[(int)k] == all.Count) all.Add(new ManorRig(root, k, cast));
            var r = all[used[(int)k]++];
            r.Show(true);
            return r;
        }

        void Shadow(Vector2 p, float size, float there = 1f) { var r = Take(Kind.Blob); r.Put(ManorLook.Place(p, 0.035f), Quaternion.identity, new Vector3(size, 1f, size)); r.Tint(0f, 0f, 0f, 0.5f * there); }

        /// <param name="blend">How far it is from the last step to this one.</param>
        /// <param name="dt">Seconds since the last picture: 0 while the game is stopped.</param>
        public void Draw(Match g, float blend, float dt, Ghost ghost = default)
        {
            clock += dt; this.blend = blend;
            picture.Clock = clock;
            puffs.RemoveAll(p => clock - p.Born > 0.5f);
            if (side != null) eyes[0] = side[g.IsGuest == who ? 0 : 1];
            foreach (var e in eyes) Draw(g, e, ghost);
        }

        void Draw(Match g, ManorEye eye, Ghost ghost)
        {
            for (int i = 0; i < used.Length; i++) used[i] = 0;
            foreach (var e in side ?? eyes) if (e != eye) e.Hide();
            Guest guest = g.Guest; var host = g.Host;
            eye.Bright = 1f;
            eye.Static = eye.House && host.Hop > 0f ? Mathf.Min(1f, host.Hop / 0.25f) : 0f;
            bool lost = g.Phase != Phase.Visit && g.Scores[g.Visit].How != How.Out && g.Scores[g.Visit].How != How.Settled;
            eye.Red = eye.House ? 0f : lost ? Mathf.Clamp((clock - ended) * 0.7f, 0f, 0.9f) : Mathf.Max(0f, guest.Hurt - 0.9f) * 1.2f;
            if (!eye.House && guest.Away) Doorway(eye, 1f - guest.Gone / Rules.Door); else Room(g, eye, ghost);
            Shader.SetGlobalVectorArray(lightsAt, at); Shader.SetGlobalVectorArray(lightsGlow, glow);
            Shader.SetGlobalVector(half, new Vector4(ManorLook.Wide * 0.5f, ManorLook.High * 0.5f, 0f, 0f));
            for (int k = 0; k < rigs.Length; k++) for (int i = used[k]; i < rigs[k].Count; i++) rigs[k][i].Show(false);
            eye.Shoot();
        }

        void Room(Match g, ManorEye eye, Ghost ghost)
        {
            var guest = g.Guest;
            var r = eye.House ? g.Host.Room : guest.Room;
            int cam = eye.House ? g.Host.Cam : guest.Cam;
            bool dark = !g.Lit(r), here = guest.Room == r && !guest.Away, seen = !eye.House && g.Watched;
            var p = Guest(g) + By(slip);
            float a = wasRoom == guest.Room ? wasA + House.Off(wasA, guest.A) * blend : guest.A;
            var ahead = House.Way(a);

            // The flames go at nine pictures a second
            float beat = Mathf.Floor(clock * 9f), fire = 0.88f + 0.12f * Mathf.Sin(beat * 2.1f) * Mathf.Sin(beat * 0.9f), shot = flashRoom == r ? Mathf.Max(0f, 1f - (clock - flashed) / 0.09f) : 0f;
            bool lighter = dark && here;
            eye.Look(r, cam, dark ? new Vector4(0.16f, 0f, 0f, 1.3f) : new Vector4(1.15f, 1f, fire, 0.8f), seen, 1f + shot * 0.7f, lighter ? (Vector4)ManorLook.Place(p + ahead * 0.4f, 1.3f) + new Vector4(0f, 0f, 0f, 1f) : Vector4.zero);
            if (eye.Was != (int)r * 4 + cam) { if (eye.Was >> 2 != (int)r) eye.Since = clock; eye.Was = (int)r * 4 + cam; }
            if (!eye.House) eye.Bright = Mathf.Min(1f, 0.05f + (clock - eye.Since) / 0.35f);

            // ---- the light on whoever moves
            for (int i = 0; i < 3; i++)
            {
                var l = ManorLook.Lamps[(int)r][i];
                float k = dark ? 0f : l.Fire ? 0.88f + 0.12f * Mathf.Sin(beat * 2.1f + i * 1.7f) * Mathf.Sin(beat * 0.9f + i) : 1f;
                at[i] = Far(l.At, 14f);
                glow[i] = seen && l.Fire ? new Vector4(0.084f, 1f, 0.254f, 0f) * (l.Glow.x * k) : new Vector4(l.Glow.x, l.Glow.y, l.Glow.z, 0f) * k;
            }
            var moon = ManorLook.Moons[(int)r];
            at[3] = Far(lighter ? ManorLook.Place(p + ahead * 0.5f, 1.25f) : moon ?? Vector3.zero, 9f);
            glow[3] = lighter ? new Vector4(1.6f, 1f, 0.5f, 0f) : moon != null ? new Vector4(0.4f, 0.6f, 0.88f, 0f) : Vector4.zero;
            at[4] = Far(flash, 12f); glow[4] = new Vector4(5f, 3.6f, 1.6f, 0f) * shot;
            float dim = dark ? 0.04f : 0.15f;
            Shader.SetGlobalVector(even, new Vector4(dim, dim, dim * 1.3f, 0f));

            // ---- who is here
            if (here)
            {
                var rig = Take(Kind.Guest);
                rig.Put(p, a);
                bool dead = guest.Act == Act.Dead;
                rig.Pose(new Stance { Step = guest.Stride, Speed = guest.Speed, Time = clock, Aim = guest.Aim, Kick = Mathf.Max(0f, guest.Wait - 0.35f) * 3f, Since = clock - ended, Low = guest.Hp < 35f ? 1f : 0f, Held = guest.Held > 0f, Act = guest.Act });
                rig.Has("gun", guest.Act == Act.None || guest.Act == Act.Dead || guest.Act == Act.Hurt); rig.Has("light", dark);
                if (guest.Hurt > 0f && !dead && (int)(clock * 12f) % 2 == 1) rig.Tint(1.5f, 0.8f, 0.8f); else rig.Tint(1.15f, 1.15f, 1.15f);
                Shadow(p, dead ? 1.5f : 0.8f);
            }
            for (int i = 0; i < g.Foes.Length; i++)
            {
                ref var f = ref g.Foes[i];
                if (!f.Here || f.Room != r || f.Mood == Mood.Through) continue;
                var b = f.Breed;
                float up = f.Mood == Mood.Rise ? 1f - Mathf.Clamp01(f.Left / b.Rise) : 1f, fa = was[i].Id == f.Id ? was[i].A + House.Off(was[i].A, f.A) * blend : f.A;
                var fp = Foe(was[i], f, blend) + By(slips[i]);
                bool hound = f.Kind == Card.Hound, dead = f.Mood == Mood.Dead;
                var rig = Take(f.Kind == Card.Butler ? Kind.Butler : hound ? Kind.Hound : Kind.Cook);
                rig.Put(fp, fa, -(1f - up) * (hound ? 1f : 2.1f));
                rig.Pose(new Stance { Step = f.Stride, Speed = f.Speed, Time = clock + f.Id, Mood = f.Mood, Windup = f.Mood == Mood.Windup ? 1f - f.Left / b.Windup : 0f, Hurt = f.Hurt > 0f, Since = dead ? 2.2f - f.Left : 0f });
                float there = dead ? Mathf.Min(1f, f.Left / 0.8f) : 1f;
                if (f.Hurt > 0.2f) rig.Tint(2f, 1f, 0.8f, there); else rig.Tint(1.25f, 1.25f, 1.25f, there);
                Shadow(fp, (f.Kind == Card.Butler ? 0.85f : 1.25f) * (0.4f + up * 0.6f), there);
            }

            // ---- and what
            foreach (var t in g.Traps)
            {
                if (t.Id == 0 || t.Room != r) continue;
                var rig = Take(t.Gift ? Kind.Gift : Kind.Snare);
                rig.Put(t.At, t.Id);
                if (t.Gift)
                {
                    // It can't keep quite still
                    float w = (clock + t.Id * 1.3f) % 3.6f, lid = w < 0.45f ? Mathf.Abs(Mathf.Sin(w * 28f)) * 0.3f : 0f;
                    rig.Set("lid", -lid); rig.Has("teeth", lid > 0.02f);
                    Glint(eye, t.At, t.Id);
                }
                float bright = eye.House ? 1.4f : t.Gift ? 1.1f : 0.62f;
                rig.Tint(bright, bright, bright);
            }
            for (int i = 0; i < g.Loot.Length; i++)
            {
                var s = House.Spots[i];
                if (g.Loot[i] == Loot.Gone || s.Room != r) continue;
                var rig = Take(Kind.Gift);
                rig.Put(s.At, i + 1);
                rig.Set("lid", guest.Act == Act.Search && !guest.Gift && guest.On == i ? -1.1f * Mathf.Min(1f, (Rules.Search - guest.Acting) * 2f) : 0f); rig.Has("teeth", false);
                rig.Tint(1.1f, 1.1f, 1.1f);
                Glint(eye, s.At, i + 1);
            }
            foreach (var d in House.DoorsOf[(int)r]) if (g.Locks[d.Id] > 0f) Bolt(d, r).Tint(1.6f, 1.6f, 1.6f);
            foreach (var puff in puffs)
            {
                if (puff.Room != r) continue;
                float k = (clock - puff.Born) / 0.5f;
                var rig = Take(Kind.Blob);
                rig.Put(puff.At + puff.Way * k - new Vector3(0f, 1.6f * k * k, 0f), Quaternion.LookRotation(eye.Camera.transform.up, eye.Camera.transform.forward), Vector3.one * (puff.Size * (1f - k * 0.6f)));
                rig.Tint(0f, 0f, 0f, 1f, puff.Color);
            }
            if (!eye.House) return;

            // ---- where the house can't place anything, and what it is about to
            if (here && g.Phase == Phase.Visit)
            {
                var q = House.Of(r);
                var rig = Take(Kind.Floor);
                rig.Put(ManorLook.Place(q.At + q.Size * 0.5f, 0.03f), Quaternion.identity, new Vector3(q.Size.x, 1f, q.Size.y));
                rig.Tint(0f, 0f, 0f, 1f, new Vector4(0.55f, 0.05f, 0.03f, 0f), ManorLook.Hatch(r, guest.Cam));
            }
            if (!ghost.On) return;
            {
                ManorRig rig;
                if (ghost.Card == Card.Lock)
                {
                    var d = g.DoorNear(r, ghost.At);
                    if (d == null) return;
                    rig = Bolt(d, r);
                }
                else
                {
                    rig = Take((Kind)((int)Kind.Butler + (int)ghost.Card));
                    var c = House.Shots[(int)r][cam].At;
                    rig.Put(ghost.At, House.Angle(new Vector2(c.x, c.z) - ghost.At));
                    rig.Pose(new Stance { Time = clock, Mood = Mood.Walk });
                    if (ghost.Card == Card.Gift) rig.Has("teeth", false);
                }
                float q = 0.5f + 0.2f * Mathf.Sin(clock * 8f);
                if (ghost.Ok) rig.Tint(0.8f, 1.1f, 0.8f, 0.75f, new Vector4(0f, q * 0.09f, 0.02f, 0f)); else rig.Tint(0.5f, 0.2f, 0.2f, 0.5f, new Vector4(q * 0.25f, 0f, 0f, 0f));
            }
        }

        static Vector4 Far(Vector3 p, float reach) => new Vector4(p.x, p.y, p.z, reach);

        ManorRig Bolt(Door d, Room r)
        {
            var rig = Take(Kind.Chain);
            House.At(d, r, out float a);
            rig.Put(d.At, a);
            return rig;
        }

        /// <summary>A star, now and then: something lies there.</summary>
        void Glint(ManorEye eye, Vector2 p, int id)
        {
            float w = (clock + id * 0.77f) % 1.8f;
            if (w >= 0.5f) return;
            var c = eye.Camera.transform;
            var spot = ManorLook.Place(p + new Vector2(0.06f, 0f), 0.42f);
            var rig = Take(Kind.Star);
            rig.Put(spot, c.localRotation * Quaternion.AngleAxis(w * 86f, Vector3.forward), Vector3.one * (0.042f * Mathf.Sin(w * 2f * Mathf.PI) * (spot - c.localPosition).magnitude * Mathf.Tan(eye.Camera.fieldOfView * 0.5f * Mathf.Deg2Rad)));
            rig.Tint(0f, 0f, 0f, 1f, new Vector4(4f, 3.8f, 3f, 0f));
        }

        static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        /// <summary>A door that opens by itself, slowly, as if something had to be loaded.</summary>
        void Doorway(ManorEye eye, float k)
        {
            var rig = Take(Kind.Door);
            rig.Put(aside, Quaternion.identity, Vector3.one);
            rig.Set("hinge", 0f, Ease((k - 0.28f) / 0.6f) * 1.75f); rig.Set("knob", 0f, 0f, Ease(k / 0.25f) * 1.2f);
            rig.Tint(1f, 1f, 1f);
            eye.From(aside + new Vector3(0.06f - Ease(k) * 0.05f, 1.3f, -(2.9f - Ease((k - 0.1f) / 0.9f) * 2.75f)), aside + new Vector3(0f, 1.18f, 3f), 50f, false);
            eye.Bright = Mathf.Clamp01(Mathf.Min(k * 12f, (1f - k) * 7f));
            eye.Was = -1;
            for (int i = 0; i < 5; i++) { at[i] = new Vector4(0f, 0f, 0f, 1f); glow[i] = Vector4.zero; }
            at[0] = Far(aside + new Vector3(0.5f, 2.5f, -1.9f), 9f); glow[0] = ManorLook.Real(0xffb878) * 5f;
            Shader.SetGlobalVector(even, new Vector4(0.055f, 0.062f, 0.1f, 0f));
        }
    }
}
