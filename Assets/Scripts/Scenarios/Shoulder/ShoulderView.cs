using System.Collections.Generic;
using Foresight;
using Shoulder.Sim;
using UnityEngine;

namespace Shoulder
{
    /// <summary>
    /// What there is to see: the truck, the two of them on it, the freeway that comes towards it and all that flies and burns. It is one
    /// of two films, golden evening or neon in the rain; who plays doesn't choose. Whoever drives sees it with their own eyes, whoever
    /// climbs over their shoulder, and once the truck stands both do. The truck stays at the world's middle; its road moves.
    /// </summary>
    public sealed class ShoulderView : IPicture<Match>
    {
        struct Was { public Place Place; public Vector3 At; public Vector2 Lean; public float Z, S, Yaw, Pitch; }

        static readonly int nowId = Shader.PropertyToID("_ShNow"), lookId = Shader.PropertyToID("_ShLook"), lampsId = Shader.PropertyToID("_ShLamps"), glowsId = Shader.PropertyToID("_ShGlows"), fall = Shader.PropertyToID("_Fall");
        public static readonly Vector3 SunWay = new Vector3(0.3993f, 0.1908f, 0.8968f);

        readonly Transform rig;
        readonly Material world, people, sky, rain;
        readonly Mesh dome, drops;
        readonly ShoulderStreet street;
        readonly ShoulderTruck truck;
        readonly ShoulderPuffs puffs;
        readonly ShoulderMirrors mirrors;
        readonly ShoulderPose[] poses = new ShoulderPose[2];
        readonly Fighter[] now = { new Fighter { Who = 0 }, new Fighter { Who = 1 } };
        readonly Was[] was = new Was[2];
        readonly Slip[] slip = new Slip[3];
        readonly Vector4[] lamps = new Vector4[4], glows = new Vector4[4];
        readonly float[] burn = new float[4];
        readonly Vector3[] lampAt = new Vector3[4];
        readonly Color[] lampOf = new Color[4];
        readonly PlayerView whose;
        readonly int driver;

        float clock, wasDist, wasX, wasSpeed, dist, side, speed, shake, bump, bumpSpeed, lean, nod, over, gasPuff, open = 60f, sunSeen, flash, hurt, ended, brake, exhaust;
        Vector3 eyeAt, eyeTo;
        bool snap = true, piled;

        public readonly Camera Camera;
        public readonly ShoulderFilm Film;
        /// <summary>It is the one in the rain.</summary>
        public readonly bool Rain;
        /// <summary>Whose eyes these are.</summary>
        public int Me { get; private set; }
        public ShoulderMirrors Mirrors => mirrors;
        public Transform Rig => rig;
        /// <summary>The camera is where the player's eyes are, and not somewhere that shows the end.</summary>
        public bool Playing { get; private set; }
        /// <summary>For the sounds: where wrecks have just blown up, and what burns.</summary>
        public List<Vector3> Booms => street.Booms;
        public List<Vector3> Fires => street.Fires;
        public float Speed => speed;
        /// <summary>Looks from here to there instead, for the menu's picture (Tools/ShoulderPress).</summary>
        public (Vector3 From, Vector3 To, float Open, float Roll)? Eye;

        public ShoulderView(Transform parent, bool rainy, int drives)
        {
            Rain = rainy; driver = drives;
            Camera = Make.Cam(parent, "Truck camera", Color.black);
            Camera.nearClipPlane = 0.045f; Camera.farClipPlane = 1200f;
            Camera.GetComponent<PostFx>().enabled = false; // its shaders put light on film by themselves
            Film = Camera.gameObject.AddComponent<ShoulderFilm>();
            whose = Camera.gameObject.AddComponent<PlayerView>();
            var sun = Make.Sun(parent, new Color(1f, 0.8f, 0.6f), 1f, Quaternion.LookRotation(-SunWay).eulerAngles);
            sun.shadowStrength = 1f;
            Shader.SetGlobalTexture("_ShNoise", ShoulderLook.Noise());
            Shader.SetGlobalVector(lookId, new Vector4(Rain ? 1f : 0f, 1f, 0f, 0f));
            world = ShoulderLook.Paint("ShoulderWorld"); people = ShoulderLook.Paint("ShoulderWorld"); people.SetFloat("_Fill", 1f); sky = ShoulderLook.Paint("ShoulderSky");
            puffs = new ShoulderPuffs(parent);
            street = new ShoulderStreet(parent, world, puffs, Rain);
            rig = new GameObject("Rig").transform;
            rig.SetParent(parent, false);
            truck = new ShoulderTruck(rig, world);
            for (int i = 0; i < 2; i++) poses[i] = new ShoulderPose(rig, people, i == driver);
            mirrors = new ShoulderMirrors(parent, truck.Mirrors[0], truck.Mirrors[1]);
            ShoulderLook.Put(parent, "Sky", dome = Dome(), sky, false);
            if (!Rain) return;
            rain = ShoulderLook.Paint("ShoulderRain");
            ShoulderLook.Put(parent, "Rain", drops = Drops(2600), rain, false);
        }

        public void Destroy()
        {
            street.Destroy(); truck.Destroy(); puffs.Destroy(); mirrors.Destroy();
            foreach (var p in poses) p.Destroy();
            Object.Destroy(world); Object.Destroy(people); Object.Destroy(sky); Object.Destroy(dome);
            if (rain != null) { Object.Destroy(rain); Object.Destroy(drops); }
        }

        public void Reset(Match g)
        {
            street.Reset(); truck.Reset(); puffs.Clear();
            for (int i = 0; i < 2; i++) { poses[i].Reset(); slip[i] = default; }
            slip[2] = default;
            for (int i = 0; i < 4; i++) burn[i] = 0f;
            shake = bump = bumpSpeed = lean = nod = flash = hurt = ended = brake = 0f;
            snap = true; piled = false;
            Before(g);
        }

        static Mesh Dome()
        {
            var m = new Mesh { name = "Sky", hideFlags = HideFlags.DontSave };
            var at = new List<Vector3>(); var t = new List<int>();
            const int round = 24, high = 12;
            for (int v = 0; v <= high; v++) for (int u = 0; u <= round; u++) { float a = u * Mathf.PI * 2f / round, b = (v / (float)high - 0.5f) * Mathf.PI; at.Add(new Vector3(Mathf.Cos(b) * Mathf.Sin(a), Mathf.Sin(b), Mathf.Cos(b) * Mathf.Cos(a))); }
            for (int v = 0; v < high; v++) for (int u = 0; u < round; u++) { int i = v * (round + 1) + u; t.AddRange(new[] { i, i + 1, i + round + 1, i + 1, i + round + 2, i + round + 1 }); }
            m.SetVertices(at); m.SetTriangles(t, 0); m.bounds = new Bounds(Vector3.zero, Vector3.one * 4000f);
            return m;
        }

        static Mesh Drops(int many)
        {
            var m = new Mesh { name = "Rain", hideFlags = HideFlags.DontSave };
            var random = new System.Random(4);
            var at = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i < many; i++)
            {
                var p = new Vector3((float)random.NextDouble(), (float)random.NextDouble(), (float)random.NextDouble());
                for (int k = 0; k < 4; k++) { at.Add(p); uv.Add(new Vector2(k == 1 || k == 2 ? 1f : 0f, k > 1 ? 1f : 0f)); }
                t.AddRange(new[] { i * 4, i * 4 + 1, i * 4 + 2, i * 4, i * 4 + 2, i * 4 + 3 });
            }
            m.SetVertices(at); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.bounds = new Bounds(Vector3.zero, Vector3.one * 4000f);
            return m;
        }

        // ---------------------------------------------------------------- between two steps

        /// <summary>How it was a step ago.</summary>
        public void Before(Match g)
        {
            for (int i = 0; i < 2; i++) { var p = g.P[i]; was[i] = new Was { Place = p.Place, At = p.At, Lean = p.Lean, Z = p.Z, S = p.S, Yaw = p.Yaw, Pitch = p.Pitch }; }
            wasDist = g.Dist; wasX = g.X; wasSpeed = g.Speed;
        }

        static Vector3 Spot(Fighter p) => p.Place == Place.Foot ? p.At + new Vector3(0f, 50f, 0f) : p.Place == Place.Truck ? new Vector3(p.S, p.Lean.y, p.Z) : new Vector3(p.Lean.x, p.Lean.y - 50f, 0f);
        static Vector3 Ride(Match g) => new Vector3(g.X, 0f, g.Dist);
        void IPicture<Match>.Mark(Match a, Match b, float t) { for (int i = 0; i < 2; i++) slip[i].Mark(Vector3.Lerp(Spot(a.P[i]), Spot(b.P[i]), t)); slip[2].Mark(Vector3.Lerp(Ride(a), Ride(b), t)); }
        void IPicture<Match>.Settle(Match a, Match b, float t) { for (int i = 0; i < 2; i++) slip[i].Settle(Vector3.Lerp(Spot(a.P[i]), Spot(b.P[i]), t), 4f); slip[2].Settle(Vector3.Lerp(Ride(a), Ride(b), t), 9f); }
        void IPicture<Match>.Fade(float left) { for (int i = 0; i < 3; i++) slip[i].Fade(left); }

        /// <summary>Somebody as they are in this picture, between two steps.</summary>
        void Between(Match g, int i, float t)
        {
            var p = g.P[i]; var q = now[i]; var w = was[i]; var by = slip[i].By;
            q.Drives = p.Drives; q.Place = p.Place; q.Hp = p.Hp; q.Slot = p.Slot; q.Cool = p.Cool; q.Loading = p.Loading; q.Wind = p.Wind; q.Stun = p.Stun; q.Raised = p.Raised; q.Shield = p.Shield; q.Healing = p.Healing;
            q.Roll = p.Roll; q.RollWay = p.RollWay; q.Crouched = p.Crouched; q.Leaving = p.Leaving; q.Pace = p.Pace; q.Speed = p.Speed; q.Held = p.Held; q.Bandages = p.Bandages; q.Gas = p.Gas; q.Charges = p.Charges;
            q.Yaw = Mathf.LerpAngle(w.Yaw, p.Yaw, t); q.Pitch = Mathf.Lerp(w.Pitch, p.Pitch, t);
            if (w.Place != p.Place) { q.Z = p.Z; q.S = p.S; q.At = p.At; q.Lean = p.Lean; }
            else { q.Z = Mathf.Lerp(w.Z, p.Z, t); q.S = Mathf.Lerp(w.S, p.S, t); q.At = Vector3.Lerp(w.At, p.At, t); q.Lean = Vector2.Lerp(w.Lean, p.Lean, t); }
            if (p.Place == Place.Foot) q.At += by; else if (p.Place == Place.Truck) { q.S += by.x; q.Lean.y = Mathf.Clamp(q.Lean.y + by.y, -1f, 0f); q.Z += by.z; } else q.Lean += new Vector2(by.x, by.y);
        }

        // ---------------------------------------------------------------- what happens

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        void Lamp(int i, Vector3 at, Color c, float strong) { lampAt[i] = at; lampOf[i] = c; burn[i] = Mathf.Max(burn[i], strong); }
        static readonly Color shot = new Color(1f, 0.62f, 0.26f), fire = new Color(1f, 0.46f, 0.13f);

        /// <summary>Whether somebody's own eyes are in the cab.</summary>
        bool Inside(Match g) => Playing && g.P[Me].Place == Place.Seat;

        public void Happen(Match g, in Shoulder.Sim.Event e, ShoulderHands hands)
        {
            bool mine = e.Who == Me;
            var pose = poses[e.Who]; var who = g.P[e.Who];
            switch (e.Kind)
            {
                case Ev.Shot: Shot(g, e, hands); break;
                case Ev.Swing: pose.Swing((Arm)e.N, g.P[e.Who].Fist); break;
                case Ev.Land: if (mine || g.P[1 - e.Who].Who == Me) { shake = Mathf.Min(1.4f, shake + 0.45f); bumpSpeed += 1.5f; } break;
                case Ev.Hurt:
                    var way = (e.To - e.At).normalized;
                    pose.Hurt(way);
                    puffs.Blood(e.To, way, Mathf.Clamp(Mathf.RoundToInt(e.F * 1.1f), 5, 26));
                    if (mine) { shake = Mathf.Min(1.5f, shake + 0.25f + e.F * 0.02f); hurt = Mathf.Min(1f, hurt + 0.2f + e.F * 0.02f); }
                    break;
                case Ev.Block: puffs.Sparks(e.At + (g.P[1 - e.Who].Chest - e.At).normalized * 0.4f, g.P[1 - e.Who].Chest - e.At, 26, 6f, 0.9f); Lamp(3, e.At, shot, 1.4f); pose.Hurt(e.At - g.P[1 - e.Who].Chest); if (mine) shake += 0.3f; break;
                case Ev.Counter: puffs.Sparks(e.At, Vector3.up, 20, 5f, 1f); shake += 0.25f; break;
                case Ev.Broke: puffs.Shards(e.At, Vector3.up, 0.2f); break;
                case Ev.Glass:
                    if (e.F > 0.5f) break;
                    truck.Smash(e.N);
                    puffs.Shards(e.At, e.N == Truck.Left ? Vector3.left : e.N == Truck.Right ? Vector3.right : e.N == Truck.Shield ? Vector3.forward : Vector3.up, e.N == Truck.Shield ? 0.9f : 0.5f);
                    break;
                case Ev.Crash:
                    street.Strike(g, e.N, e.F);
                    float hard = Loud(g, e.N);
                    puffs.Sparks(e.At + Vector3.forward * 0.3f, V(e.F, 0.6f, 0.5f), Mathf.RoundToInt(70 * hard), 11f, 0.9f);
                    for (int i = 0; i < 5 * hard; i++) puffs.Smoke(e.At + Random.insideUnitSphere * 0.5f, V(e.F, 1f, 0f), 0.42f, 0.4f, 0.9f, 0.4f, 1.9f, -g.Speed * 0.6f);
                    shake = Mathf.Min(2f, shake + 1.3f * hard); bumpSpeed -= 5f * hard; Lamp(3, e.At, shot, 2.4f * hard);
                    break;
                case Ev.Scrape:
                    for (int i = 0; i < 3; i++) puffs.Sparks(e.At + V(0.05f * e.N, -0.4f + i * 0.4f, i * 2.4f - 2f), V(-e.N * 0.3f, 0.3f, -1f), 14, 11f, 0.35f);
                    Lamp(3, e.At, shot, 1.2f); shake = Mathf.Min(1.2f, shake + 0.2f);
                    break;
                case Ev.Swept: shake += 0.7f; puffs.Sparks(e.At + Vector3.up * 0.3f, Vector3.back, 20, 6f); break;
                case Ev.Gas: pose.Throw(); gasPuff = 0f; break;
                case Ev.Charge: pose.Throw(); break;
                case Ev.Boom:
                    puffs.Explosion(e.At + Vector3.up * 0.2f, 0.75f, -g.Speed * 0.6f); puffs.Shards(e.At, Vector3.up, 0.5f);
                    truck.Smash(Truck.Hatch); Lamp(1, e.At + Vector3.up * 0.6f, fire, 26f); shake = Mathf.Min(2.6f, shake + 1.9f); flash = Mathf.Max(flash, Inside(g) ? 0.55f : 0.2f);
                    break;
                case Ev.Off: if (who.Drives) truck.Exit(e.At.x); for (int i = 0; i < 5; i++) puffs.Smoke(V(e.At.x, 0.1f, e.At.z), Random.insideUnitSphere, 0.4f, 0.25f, 0.8f, 0.2f, 0.9f); break;
                case Ev.Roll: for (int i = 0; i < 4; i++) puffs.Smoke(V(e.At.x, 0.1f, e.At.z), Random.insideUnitSphere, 0.4f, 0.25f, 0.7f, 0.2f, 0.9f); break;
                case Ev.Flat: flash = Mathf.Max(flash, 0.12f); break;
                case Ev.End: if ((End)Mathf.RoundToInt(e.F) == End.Emp) { flash = 1f; shake = 2.6f; } break;
            }
        }

        /// <summary>How heavy it was, what they drove into: 0 to 1.</summary>
        public static float Loud(Match g, int id)
        {
            int row = id >> 3;
            if (row >= 0 && row < Road.Rows) foreach (var b in g.Road.In(row)) if (b.Id == id) return b.Kind == Shoulder.Sim.Thing.Car ? 1f : b.Kind == Shoulder.Sim.Thing.Works ? 0.7f : 0.3f;
            return 0.6f;
        }

        void Shot(Match g, in Shoulder.Sim.Event e, ShoulderHands hands)
        {
            var arm = (Arm)(e.N & 7); bool metal = (e.N & 8) != 0, quiet = arm == Arm.Silenced, mine = e.Who == Me;
            var gun = Rules.Guns[(int)arm];
            poses[e.Who].Shot();
            Vector3 way = (e.To - e.At).normalized, from = poses[e.Who].Muzzle;
            if ((from - e.At).sqrMagnitude > 9f || from == Vector3.zero) from = e.At + way * 0.5f;
            if (mine) { hands?.Kick(gun.Kick); shake = Mathf.Min(1.2f, shake + gun.Kick * 0.09f); }
            puffs.Flash(from, way, arm == Arm.Shotgun ? 0.55f : quiet ? 0.12f : 0.32f, quiet);
            Lamp(0, from + way * 0.15f, shot, arm == Arm.Shotgun ? 7f : quiet ? 0.8f : 4f);
            if (arm == Arm.Shotgun) for (int i = 0; i < 7; i++) puffs.Tracer(from, e.To + Random.insideUnitSphere * ((e.To - e.At).magnitude * 0.06f)); else puffs.Tracer(from, e.To);
            // Through a window that holds it leaves a star
            for (int w = 0; w < 3; w++)
            {
                if (g.Open[w]) continue;
                float t = w == Truck.Shield ? (1.63f - e.At.z) / (Mathf.Abs(way.z) < 0.01f ? 0.01f : way.z) : ((w == Truck.Left ? -1.085f : 1.085f) - e.At.x) / (Mathf.Abs(way.x) < 0.01f ? 0.01f : way.x);
                var p = e.At + way * t;
                if (t < 0f || t > (e.To - e.At).magnitude + 0.3f || p.y < 2.16f || p.y > 3.0f || (w == Truck.Shield ? Mathf.Abs(p.x) > 1.02f : p.z < -0.02f || p.z > 1.45f)) continue;
                if (w == Truck.Shield) p.z = 1.83f + (p.y - 2.14f) / 0.91f * -0.4f;
                truck.Star(p, Random.Range(0.16f, 0.34f));
            }
            if (!metal) return;
            puffs.Sparks(e.To, -way + Vector3.up * 0.3f, 18, 6f, 0.8f); puffs.Smoke(e.To, -way, 0.5f, 0.3f, 0.5f, 0.05f, 0.35f, -g.Speed * 0.4f);
            Lamp(3, e.To - way * 0.1f, shot, 0.8f);
        }

        // ---------------------------------------------------------------- a picture

        /// <param name="hands">Of whoever plays here, or null for somebody who only watches.</param>
        /// <param name="blend">How far from the last step to this one.</param>
        /// <param name="ready">It is about to begin, or has.</param>
        public void Draw(Match g, ShoulderHands hands, float blend, bool ready, float dt)
        {
            Me = whose.Player = GameManager.LocalPlayer;
            clock += dt;
            float before = speed;
            var by = slip[2].By;
            dist = Mathf.Lerp(wasDist, g.Dist, blend) + by.z; side = Mathf.Lerp(wasX, g.X, blend) + by.x; speed = Mathf.Lerp(wasSpeed, g.Speed, blend);
            puffs.Speed = speed;
            for (int i = 0; i < 2; i++) Between(g, i, blend);
            if (hands != null && !g.P[Me].Dead) { now[Me].Yaw = hands.Yaw; now[Me].Pitch = hands.Pitch; }
            Playing = ready && g.Phase != Phase.Over && !Eye.HasValue;
            ended = g.Phase == Phase.Over ? ended + dt : 0f;
            if (g.Phase == Phase.Over && g.Why == End.Emp && !piled) { piled = true; street.Pileup(g.X); }

            // ---- how the truck rocks
            float k = 1f - Mathf.Exp(-5f * dt), hard = dt > 0f ? Mathf.Clamp((speed - before) / dt, -14f, 6f) : 0f;
            over = g.Moving || g.Phase == Phase.Over ? g.Over_ : 0f;
            lean = Mathf.Lerp(lean, over * 0.33f, k); nod = Mathf.Lerp(nod, -hard * 0.05f, k); brake = Mathf.Lerp(brake, hard < -1f ? 1f : 0f, k);
            for (float left = Mathf.Min(dt, 0.1f); left > 0f; left -= 0.016f) { float s = Mathf.Min(left, 0.016f); bumpSpeed += (-bump * 160f - bumpSpeed * 11f) * s; bump += bumpSpeed * s; }
            float rough = Mathf.Clamp01(speed / Rules.Top);
            rig.localPosition = V(0f, (Noise(clock * 1.9f, 2f) * 0.006f) * rough, 0f);
            rig.localRotation = Quaternion.Euler(nod + bump * 0.6f + Noise(clock * 1.3f, 5f) * 0.07f * rough, 0f, lean + Noise(clock * 1.1f, 8f) * 0.10f * rough);

            // ---- the numbers all shaders look at
            Shader.SetGlobalVector(nowId, new Vector4(clock % 1000f, Mathf.Repeat(dist, 576f), -side, rough));
            bool alive = g.Battery > 0f && g.Why != End.Emp;
            Shader.SetGlobalVector(lookId, new Vector4(Rain ? 1f : 0f, alive ? 1f : 0f, brake, dist));

            truck.Draw(g, speed, dist, over, now[driver], Inside(g) && driver == Me ? Armed(now[driver]) : Armed(now[driver]), dt, clock);
            street.Draw(g, dist, side, dt);
            foreach (var b in street.Booms) { float near = Mathf.Clamp01(1.4f - b.magnitude / 60f); shake = Mathf.Min(2.4f, shake + near); if (b.magnitude < 45f) Lamp(1, b + Vector3.up * 2f, fire, 60f * near + 10f); }
            Weather(g, dt);

            for (int i = 0; i < 2; i++) poses[i].Draw(now[i], g, Playing && i == Me && now[i].Place == Place.Seat && !g.P[i].Dead, true, now[i].Yaw, now[i].Pitch, truck.Steer, dt, clock);

            // ---- the camera
            shake = Mathf.Max(0f, shake - dt * (1.6f + shake * 3f)); flash = Mathf.Max(0f, flash - dt * (0.5f + flash * 2.2f)); hurt = Mathf.Max(0f, hurt - dt * 0.9f);
            Vector3 place; Quaternion turn;
            if (!ready) Overlook(out place, out turn);
            else if (g.Phase == Phase.Over) Ending(g, dt, out place, out turn);
            else Own(g, dt, out place, out turn);
            if (Eye is (Vector3 from, Vector3 to, float wide, float roll)) { place = from; turn = Quaternion.LookRotation(to - from) * Quaternion.Euler(0f, 0f, roll); open = wide; }
            else { float loose = shake * shake * 0.9f + (Inside(g) ? rough * 0.10f : rough * 0.05f); turn *= Quaternion.Euler(Noise(clock * 3.1f, 9f) * loose, Noise(clock * 3.3f, 3f) * loose, Noise(clock * 2.7f, 7f) * loose * 0.8f); }
            Camera.fieldOfView = open;
            Camera.transform.SetPositionAndRotation(place, turn);
            Lights(dt);
            puffs.Move(dt); puffs.Draw(Camera.transform);

            // ---- the film
            var on = Camera.WorldToViewportPoint(place + SunWay * 500f);
            float seen = !Rain && on.z > 0f && on.x > -0.1f && on.x < 1.1f && on.y > -0.1f && on.y < 1.1f && Clear(place) ? 1f : 0f;
            sunSeen = Mathf.Lerp(sunSeen, seen, 1f - Mathf.Exp(-16f * Mathf.Max(dt, 0.001f)));
            if (snap) sunSeen = seen;
            Film.Sun = new Vector3(on.x, on.y, sunSeen * 0.8f);
            float hp = g.P[Me].Hp / Rules.Health;
            Film.Hurt = Playing && hands != null ? Mathf.Clamp01(hurt + Mathf.Clamp01(0.35f - hp) * (1.1f + 0.4f * Mathf.Sin(clock * 5f))) : 0f;
            Film.Flash = flash * flash; Film.Bars = Rain ? 0f : 52f / 1080f;
            snap = false;
            truck.Looks = Playing && now[Me].Place == Place.Seat;
            if (Playing && now[Me].Place == Place.Seat) mirrors.Look(rig, now[Me].Eye);
        }

        static bool Armed(Fighter p) => p.Held.Fire || p.Held.Guard || Mathf.Abs(Mathf.DeltaAngle(0f, p.Yaw)) > 30f || p.Loading > 0f || p.Cool > 0f;

        /// <summary>Unrest, about -1 to 1. s: another one.</summary>
        static float Noise(float t, float s) => Mathf.Sin(t * 7.3f + s) * 0.5f + Mathf.Sin(t * 13.7f + s * 2.1f) * 0.3f + Mathf.Sin(t * 23.9f + s * 3.7f) * 0.2f;

        /// <summary>Nothing of the truck stands between here and the sun.</summary>
        static bool Clear(Vector3 from)
        {
            var way = SunWay.normalized;
            bool inside = Mathf.Abs(from.x) < Truck.CabHalf && from.y > 1.2f && from.y < 3.2f && from.z > Truck.CabBack && from.z < 1.7f;
            if (inside) { float t = (1.62f - from.z) / way.z; var p = from + way * t; return p.x < 1.0f && p.y > 2.2f && p.y < 3.0f; }
            return !(Truck.Box(Truck.CabLow, Truck.CabTop, from, way, out float a, out _) && a > 0f) && !(Truck.Box(V(-Truck.Half, Truck.Deep, Truck.Back), V(Truck.Half, Truck.High, Truck.Trailer), from, way, out a, out _) && a > 0f);
        }

        // ---------------------------------------------------------------- the camera

        /// <summary>With their own eyes at the wheel, over their shoulder anywhere else.</summary>
        void Own(Match g, float dt, out Vector3 place, out Quaternion turn)
        {
            var p = now[Me];
            float K(float r) => snap ? 1f : 1f - Mathf.Exp(-r * dt);
            var at = p.Camera(out _);
            float roll = 0f, want = p.Place == Place.Seat ? 60f : 58f;
            if (p.Held.Guard && Rules.Shoots(p.Arm) && !p.Drives || p.Place == Place.Foot && p.Held.Guard && !p.Drives) want -= 10f;
            if (p.Place == Place.Seat) { at += V(0.02f, 0.05f, -0.06f); roll = -p.Lean.x * 9f; }
            else if (p.Place == Place.Truck) want += Mathf.Clamp01(speed / Rules.Top) * 5f;
            else at.y = Mathf.Max(0.3f, at.y);
            open = Mathf.Lerp(open, want, K(10f));
            eyeAt = p.Place == Place.Seat ? at : Vector3.Lerp(eyeAt, at, K(30f));
            place = rig.TransformPoint(eyeAt);
            turn = rig.rotation * Quaternion.Euler(-p.Pitch, p.Yaw, roll);
        }

        /// <summary>The whole truck on its road, before anything begins.</summary>
        void Overlook(out Vector3 place, out Quaternion turn)
        {
            float t = clock * 0.07f;
            place = V(-5.4f + Mathf.Sin(t) * 0.8f, 2.3f + Mathf.Sin(t * 0.7f) * 0.4f, 9.6f); open = 44f;
            turn = Quaternion.LookRotation(V(-0.4f, 2.5f, -2.5f) - place) * Quaternion.Euler(0f, 0f, 3f);
            snap = true;
        }

        /// <summary>How it ended: from outside, round whoever it ended for.</summary>
        void Ending(Match g, float dt, out Vector3 place, out Quaternion turn)
        {
            Vector3 to, from;
            float a = ended * 0.16f;
            if (g.Why == End.Emp) { to = V(0f, 2.4f, 2f); from = V(-6.6f + a, 4.6f + a, 14f); }
            else
            {
                int who = g.Why == End.Driver ? driver : g.Why == End.Assassin ? 1 - driver : Mathf.Max(0, 1 - g.Winner);
                var p = now[who];
                p.Body(out _, out var chest, out _);
                to = p.Place == Place.Foot ? p.At + Vector3.up * 0.6f : chest;
                float s = p.Place == Place.Truck && !p.OnRoof ? Mathf.Sign(p.S) : p.Place == Place.Foot ? Mathf.Sign(p.At.x + 0.01f) * (Mathf.Abs(p.At.x) > 4.2f ? -1f : 1f) : -1f;
                float along = p.Place == Place.Foot && now[1 - who].Place == Place.Foot && p.At.z < now[1 - who].At.z ? -2.6f : 2.6f; // with the other one behind
                from = p.Place == Place.Seat ? V(-3.4f, 3.0f + a, 3.4f - a) : to + V(s * (3.2f - a), 1.5f + a, along);
                if (p.Place == Place.Foot) from.y = Mathf.Max(2.6f, from.y); // above whatever is parked there
                from.x = Mathf.Clamp(from.x + g.X, -7f, 7f) - g.X; // on this side of the barriers
                if (p.Place == Place.Foot && Mathf.Abs(from.x) < 2.2f && from.z < 6f && from.z > -15f) from.x = Mathf.Sign(p.At.x + 0.01f) * 2.4f; // and not inside the truck
            }
            if (ended < 0.05f || (eyeAt - from).sqrMagnitude > 400f) { eyeAt = from; eyeTo = to; }
            float k = 1f - Mathf.Exp(-3f * dt);
            eyeAt = Vector3.Lerp(eyeAt, from, k); eyeTo = Vector3.Lerp(eyeTo, to, k);
            open = 46f;
            place = eyeAt; turn = Quaternion.LookRotation(eyeTo - eyeAt) * Quaternion.Euler(0f, 0f, 2.5f);
        }

        // ---------------------------------------------------------------- weather, smoke and lamps

        void Weather(Match g, float dt)
        {
            if (rain != null) rain.SetVector(fall, V(0.6f, -9.5f, -speed));
            if (dt <= 0f) return;
            if (g.Gas > 0f)
            {
                gasPuff += dt * 26f;
                while (gasPuff > 1f) { gasPuff -= 1f; puffs.Gas(V(Random.Range(-0.8f, 0.8f), Random.Range(1.5f, 2.9f), Random.Range(-0.4f, 1.2f)), Random.insideUnitSphere * 0.4f + Vector3.up * 0.2f, Random.Range(0.8f, 1.5f)); }
            }
            if (g.Fuse > 0f && Random.value < dt * 30f) puffs.Sparks(V(0.12f, 3.42f, 0.24f), Vector3.up, 2, 2f);
            if (speed > 2f)
            {
                exhaust += dt * 14f;
                while (exhaust > 1f)
                {
                    exhaust -= 1f;
                    float s = Random.value < 0.5f ? -1f : 1f;
                    puffs.Smoke(V(s * 1.02f, 4.55f, -1.05f), V(0f, 1.2f, -3f), 0.10f, 0.13f, 0.7f, 0.12f, 0.8f, -speed * 0.8f);
                    // What the wheels throw up: water, or dust
                    puffs.Smoke(V(s * Random.Range(0.8f, 1.2f), 0.25f, Random.value < 0.5f ? -4f : -13.4f), V(s * 0.8f, 1.1f, -4f), Rain ? 0.09f : 0.5f, Rain ? 0.28f : 0.08f, 0.9f, 0.35f, 2.2f, -speed * 0.75f);
                }
            }
            if (g.Phase == Phase.Stopping && Random.value < dt * 40f) puffs.Smoke(V(Random.value < 0.5f ? -1f : 1f, 0.15f, Random.value < 0.5f ? -3f : -12.5f), V(0f, 0.8f, -2f), 0.62f, 0.38f, 1.4f, 0.4f, 2.6f, -speed);
        }

        void Lights(float dt)
        {
            float near = 1e9f; var at = Vector3.zero;
            foreach (var f in street.Fires) { float d = (f - Camera.transform.position).sqrMagnitude; if (d < near) { near = d; at = f; } }
            burn[0] *= Mathf.Exp(-34f * dt); burn[1] *= Mathf.Exp(-6f * dt); burn[3] *= Mathf.Exp(-22f * dt);
            if (near < 3600f) { burn[2] = 9f + Mathf.Sin(clock * 17f) * 1.6f + Mathf.Sin(clock * 29f) * 1.2f; lampAt[2] = at; lampOf[2] = fire; } else burn[2] = 0f;
            for (int i = 0; i < 4; i++)
            {
                float on = burn[i] < 0.01f ? 0f : burn[i];
                lamps[i] = new Vector4(lampAt[i].x, lampAt[i].y, lampAt[i].z, 1f / (i == 1 || i == 2 ? 30f : 9f));
                glows[i] = new Vector4(lampOf[i].r, lampOf[i].g * lampOf[i].g, lampOf[i].b * lampOf[i].b, 0f) * (on * 2f);
            }
            Shader.SetGlobalVectorArray(lampsId, lamps); Shader.SetGlobalVectorArray(glowsId, glows);
        }
    }
}
