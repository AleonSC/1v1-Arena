using Fair.Sim;
using UnityEngine;

namespace Fair
{
    /// <summary>The two players, the man whose stall it was, and everybody who came for a nice evening.</summary>
    public sealed partial class FairShow
    {
        readonly Vector3[] was = new Vector3[2], muzzle = new Vector3[2];
        readonly float[] body = new float[2], lean = new float[2], armed = new float[2], shot = new float[2], shoved = new float[2], pushed = new float[2], scored = new float[2], landedAt = { -9f, -9f }, splashed = { -9f, -9f };
        readonly float[] hit = new float[Track.People];
        float hatAt = -9f;
        Vector3 hatFrom;
        readonly Vector4[] rig = new Vector4[Pose.Rig];
        // From roof to roof: how far they're squashed or stretched, how often they've been thrown (below 0: not by a tent), whether they turn over this time, and how far the eye was behind
        readonly float[] squeeze = { 1f, 1f }, lag = new float[2];
        readonly int[] thrown = { -1, -1 };
        readonly bool[] over = new bool[2];

        /// <summary>Where this one is right now, between two steps.</summary>
        public Vector3 Spot(int who) => (Vector3.Distance(was[who], Game.P[who].Pos) > 2f ? Game.P[who].Pos : Vector3.Lerp(was[who], Game.P[who].Pos, Blend)) + slide[who];
        /// <summary>The host had them somewhere else, by so much: they slide over there, and don't jump.</summary>
        public void Corrected(int who, Vector3 by) { by += slide[who]; slide[who] = by.sqrMagnitude < 4f ? by : Vector3.zero; }
        readonly Vector3[] slide = new Vector3[2];
        /// <summary>And where they're looked at from.</summary>
        public Vector3 Eye(int who) => Game.Eye(Game.P[who]) + (Game.P[who].Act == Act.Booth || Game.P[who].Act == Act.Perch ? Vector3.zero : Spot(who) - Game.P[who].Pos + Vector3.up * ((1f - Blend) * (lag[who] - Game.P[who].Lag)));

        bool Aiming(Toon p) => p.Steady && p.Act != Act.Climb && (Game.There[p.Who] && !Game.Over || Now - shot[p.Who] < 0.7f);

        void Follow(int i, float dt)
        {
            var p = Game.P[i];
            slide[i] *= Mathf.Exp(-dt * 12f);
            var flat = new Vector2(p.Vel.x, p.Vel.z);
            float to = p.Act == Act.Climb || p.Act == Act.Ride || p.Act == Act.Perch ? 0f : p.Yaw + p.Kick.x;
            if (p.Act == Act.Perch) to = 0f;
            else if (!Aiming(p) && (p.Act == Act.Foot || p.Act == Act.Air || p.Act == Act.Sag) && flat.sqrMagnitude > 1f) to = Mathf.Atan2(flat.x, flat.y) * Mathf.Rad2Deg;
            body[i] = Mathf.LerpAngle(body[i], to, 1f - Mathf.Exp(-dt * 14f));
            float side = p.Act == Act.Ride ? p.Vel.x / Rules.Steer : 0f;
            lean[i] = Mathf.Lerp(lean[i], side, 1f - Mathf.Exp(-dt * 8f));
            armed[i] = Mathf.MoveTowards(armed[i], Aiming(p) || p.Act == Act.Booth || p.Act == Act.Perch ? 1f : 0f, dt * 7f);
            if (p.Act != Act.Air && p.Act != Act.Sag) thrown[i] = -1;
            // Flat in the canvas, and long when it lets go
            float wide = p.Act == Act.Sag ? 1f - 0.30f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(p.T / Rules.Sink)) : p.Act == Act.Air && thrown[i] >= 0 ? 1f + 0.20f * Mathf.Exp(-p.T * 6f) : 1f;
            squeeze[i] = Mathf.Lerp(squeeze[i], wide, 1f - Mathf.Exp(-dt * 34f));
        }

        // ---------------------------------------------------------------- before it starts: darts, and then not

        /// <summary>Seconds into the countdown. They take aim with darts, throw those away, reach into their shirts, and by Ready the guns are up.</summary>
        public float Drill = Ready;
        /// <summary>When the darts leave their hands, when the gun is in there instead, and when it's where they aim. Late: blue is so much later than red.</summary>
        public const float Toss = 1.98f, Drawn = 2.40f, Aimed = 2.72f, Late = 0.12f, Ready = Aimed + Late;
        readonly bool[] tossed = { true, true };
        readonly Matrix4x4[] dartR = new Matrix4x4[2], dartL = new Matrix4x4[2];
        /// <summary>How far those have run who run past the booth. They only walk until they see a gun.</summary>
        float fled;

        /// <summary>From the start of the countdown.</summary>
        public void Rehearse() { Drill = 0f; tossed[0] = tossed[1] = false; }

        /// <summary>Once every picture. started: the round is on, so whatever they were doing, there's a gun in that hand.</summary>
        public void Practise(float dt, bool started)
        {
            Drill = Mathf.Min(Ready, Drill + dt);
            if (started) Drill = Mathf.Max(Drill, Drawn + Late);
            for (int i = 0; i < 2; i++)
            {
                if (tossed[i] || Drill - i * Late < Toss) continue;
                tossed[i] = true;
                float way = i == 0 ? 1f : -1f; // blue is red in a mirror
                Add("Dart", dartR[i].MultiplyPoint3x4(Vector3.zero), new Vector3(1.5f * way, 3.4f, -0.5f), 1.1f, 1.14f, Loose, 9f, 620f, i + 1, 0.94f);
                Add("Dart", dartL[i].MultiplyPoint3x4(Vector3.zero), new Vector3(-2.0f * way, 2.9f, -0.4f), 1.1f, 1.14f, Loose, 9f, -540f, i + 1, 0.94f);
            }
        }

        /// <summary>What the arms do until then. False: they have their guns.</summary>
        bool Darts(int i, float t, ref Pose pose)
        {
            if (t >= Drawn) return false;
            // Two goes at it that come to nothing, and a third one drawn back all the way
            float pull = t < 1.5f ? -Mathf.Cos(t / 0.75f * Mathf.PI * 2f) : Mathf.Lerp(-1f, 1.3f, Ease((t - 1.5f) / 0.3f));
            Pose aim = Pose.Dart(pose, pull), fling = Pose.Fling(pose), dig = Pose.Dig(pose);
            pose = t < 2.14f ? Pose.Lerp(aim, fling, Ease((t - 1.84f) / 0.16f)) : Pose.Lerp(fling, dig, Ease((t - 2.14f) / 0.2f));
            return true;
        }

        // ---------------------------------------------------------------- the two of them

        void Player(int i, int whose)
        {
            var p = Game.P[i];
            var at = Spot(i);
            // Nobody sees much with somebody else's head in the picture
            if (whose >= 0 && whose != i && Game.Struck < 0f && Vector3.Dot(at + Vector3.up - eye.Eye, facing * Vector3.forward) < 1.7f && (at + Vector3.up - eye.Eye).sqrMagnitude < 2.6f * 2.6f) return;
            float size = 1.14f, turn = body[i], squash = 1f, tick = Beat * 2f + i * 0.5f;
            bool mirror = i == 1 && (p.Act == Act.Booth || p.Act == Act.Perch || Game.Struck >= 0f);
            int face = i == 0 ? Face.Plain : Face.Grin;
            var root = Quaternion.identity;
            Pose pose;
            float round = 0f; // how high up the middle is that they turn about
            float speed = new Vector2(p.Vel.x, p.Vel.z).magnitude;
            switch (p.Act)
            {
                case Act.Foot:
                    pose = Pose.Lerp(Pose.Stand(tick), Pose.Run(p.Stride * 1.35f, Mathf.Clamp01(speed / 4.6f)), speed / 1.2f);
                    break;
                case Act.Air:
                    pose = p.Boost > 0f ? Pose.Frog(Now) : thrown[i] >= 0 ? Pose.Soar(Mathf.Clamp(p.Vel.y / 7f, -1f, 1f), Now) : Pose.Leap(Mathf.Clamp(p.Vel.y / 5f, -1f, 1f));
                    face = p.Boost > 0f || thrown[i] >= 0 ? Face.Grin : Face.Plain;
                    if (thrown[i] >= 0 && over[i])
                    {
                        float u = Ease((p.T - 0.12f) / 0.62f);
                        pose = Pose.Lerp(pose, Pose.Tuck(), Mathf.Min(1f, 1.7f * Mathf.Sin(Mathf.PI * u)));
                        root = Quaternion.Euler(360f * u, 0f, 0f); round = 0.72f * size;
                    }
                    break;
                case Act.Sag: pose = Pose.Sag(Mathf.Sin(Mathf.PI * Mathf.Clamp01(p.T / Rules.Sink))); face = Face.Grin; break;
                case Act.Ride: pose = i == 0 ? Pose.Surf(Now, lean[i]) : Pose.Sit(Now, lean[i]); break;
                case Act.Climb: pose = Pose.Climb(p.Stride * 1.5f); at.z -= 0.02f; face = Face.Grit; break;
                case Act.Perch: pose = Pose.Perch(tick); face = Face.Grin; at.z -= 0.42f; break;
                case Act.Drop: pose = Pose.Flail(Now); face = Face.Scream; root = Quaternion.Euler(Mathf.Min(70f, p.T * 60f), 0f, 0f); break;
                case Act.Toss: pose = Pose.Flail(Now); face = Face.Hurt; root = Quaternion.Euler(-80f, 0f, 0f) * Quaternion.Euler(0f, 0f, p.T * 200f); at.y += 0.9f; break;
                default: pose = Pose.Stand(tick); break;
            }
            // Landing squashes them, and off a roof it does so a lot
            float down = Now - landedAt[i];
            if (p.Act == Act.Sag || thrown[i] >= 0) squash = squeeze[i];
            else if (down < 0.35f) squash = 1f - 0.34f * Mathf.Exp(-down * 11f) * Mathf.Cos(down * 24f);
            if (p.Act == Act.Foot && p.Stun > 0f && down < 0.9f && Game.At == 5) { squash = 0.16f; pose = Pose.Flail(0f); pose.Hip = 0.12f; face = Face.Hurt; }
            else if (p.Stun > 0f || Now - shoved[i] < 0.4f)
            {
                float u = Now - Mathf.Max(shoved[i], 0f);
                if (p.Act != Act.Climb && p.Act != Act.Ride) pose = Pose.Lerp(pose, Pose.Flail(Now), 0.75f);
                pose.Side += 22f * Mathf.Sin(u * 14f) * Mathf.Exp(-u * 4f);
                face = Face.Hurt;
            }
            else if (Mathf.Repeat(Now + i * 1.7f, 3.4f) < 0.11f) face = i == 0 ? Face.Blink : Face.Blink;
            else if (Now - scored[i] < 0.5f) face = Face.Grin;
            if (Game.Over && Game.Winner >= 0 && Game.Winner != i) face = Face.Hurt;
            if (Game.Over && Game.Winner == i) { face = Face.Grin; pose = Pose.Lerp(pose, Pose.Scared(pose, Now * 0.6f), 0.9f); }

            var all = Quaternion.Euler(0f, turn, 0f) * root;
            var set = M(at + Vector3.up * round - all * (Vector3.up * round), all, new Vector3(mirror ? -size : size, size, size));
            if (p.Act == Act.Ride)
            {
                var craft = M(at + Vector3.up * 0.05f, Quaternion.Euler(-Mathf.Clamp(p.Vel.y * 5f, -20f, 24f) + 5f * Mathf.Sin(Now * 4f + i) + (p.Stun > 0f ? 10f : 0f), lean[i] * 24f + (p.Stun > 0f ? p.Stun * 640f : 0f), -lean[i] * 14f), one * 1.12f);
                if (i == 0) { s.Draw("Raft", craft * M(new Vector3(0f, 0.12f, 0f), Quaternion.Euler(-8f, 0f, 0f), one)); set = craft * M(new Vector3(0f, 0.20f, -0.05f), -14f); }
                else { s.Draw("Duck", craft * M(Vector3.zero, 0f, 1.12f)); set = craft * M(new Vector3(0f, 0.42f, -0.2f)); }
            }
            float ground = p.Act == Act.Climb || p.Act == Act.Ride ? -1f : Under(at);
            if (ground >= 0f && at.y - ground < 6f) Shade(new Vector3(at.x, ground, at.z), 0.42f / (1f + 0.3f * (at.y - ground)));

            // The arm with the gun goes where they aim
            float drill = Drill - i * Late;
            bool darts = Darts(i, drill, ref pose), gun = !darts && armed[i] > 0.01f && p.Act != Act.Climb;
            if (darts) face = drill < 1.84f ? Face.Grit : Face.Grin;
            var hips = set * M(new Vector3(0f, pose.Hip, 0f), Quaternion.Euler(pose.Lean, 0f, -pose.Side), one);
            if (gun)
            {
                Vector3 eyeAt = Game.Eye(p), way = Sim.Game.Way(p), mark = eyeAt + way * (p.Act == Act.Booth ? 6f : p.Act == Act.Perch ? 15f : 22f);
                if (Game.Struck >= 0f) mark = Track.Pad;
                var shoulder = new Vector3(0.16f, 0.42f, 0f);
                var to = (hips.inverse.MultiplyPoint3x4(mark) - shoulder).normalized;
                float kick = Mathf.Exp(-(Now - shot[i]) * 14f) * (Now - shot[i] < 0.6f ? 1f : 0f), load = p.Loaded ? 0f : Mathf.Sin(Mathf.PI * Mathf.Clamp01(p.Loading / Rules.Reload));
                var hand = shoulder + to * (0.50f - 0.13f * kick) + new Vector3(0f, 0.02f - 0.10f * load, 0f);
                var bent = shoulder + to * 0.24f + new Vector3(0.07f, -0.13f, 0f);
                to = (to + Vector3.up * (0.55f * kick + 1.1f * load)).normalized;
                if (drill < Aimed)
                {
                    // Out it comes, a bit too far up at first
                    float u = (drill - Drawn) / (Aimed - Drawn);
                    var from = Pose.Dig(pose);
                    hand = Vector3.LerpUnclamped(from.HandR, hand, Back(u)); bent = Vector3.Lerp(from.ElbowR, bent, u);
                    to = (Vector3.Lerp(new Vector3(-0.5f, 0.2f, 0.8f), to, Ease(u * 1.6f)) + Vector3.up * (1.1f * Mathf.Sin(Mathf.PI * u))).normalized;
                }
                pose.ElbowR = Vector3.Lerp(pose.ElbowR, bent, armed[i]); pose.HandR = Vector3.Lerp(pose.HandR, hand, armed[i]); pose.FingersR = Vector3.Lerp(pose.FingersR, to, armed[i]);
                // And so do their eyes
                float side = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                if (p.Act != Act.Perch) { pose.Head.y = Mathf.Lerp(pose.Head.y, Mathf.Clamp(side + (p.Act == Act.Booth ? 26f : 0f), -60f, 60f), armed[i] * 0.8f); }
                if (load > 0f) { pose.HandL = Vector3.Lerp(pose.HandL, hand + new Vector3(-0.12f, 0.02f, 0.02f), load); pose.ElbowL = Vector3.Lerp(pose.ElbowL, new Vector3(-0.28f, 0.30f, 0.28f), load); pose.FingersL = Vector3.Lerp(pose.FingersL, new Vector3(1f, 0.3f, 0f), load); }
            }
            float shove = Now - pushed[i];
            if (shove < 0.34f)
            {
                float u = Mathf.Sin(Mathf.PI * Mathf.Clamp01(shove / 0.34f));
                var over = Spot(1 - i) + Vector3.up * 0.9f; var to = (hips.inverse.MultiplyPoint3x4(over) - new Vector3(-0.16f, 0.42f, 0f)).normalized;
                pose.HandL = Vector3.Lerp(pose.HandL, new Vector3(-0.16f, 0.42f, 0f) + to * 0.72f, u); pose.ElbowL = Vector3.Lerp(pose.ElbowL, new Vector3(-0.2f, 0.36f, 0f) + to * 0.34f, u); pose.FingersL = Vector3.Lerp(pose.FingersL, to + Vector3.up * 0.6f, u);
                pose.Side += (to.x > 0f ? 14f : -14f) * u;
            }
            var tip = pose.Fill(rig, !darts, squash);
            muzzle[i] = set.MultiplyPoint3x4(tip);
            s.Toon(i == 0 ? "Red" : "Blue", set, rig, face | (darts ? Face.Hands : Face.Armed) | Face.Hat);
            if (darts)
            {
                // One points at what they aim at, the other wherever that hand does
                hips = set * M(new Vector3(0f, pose.Hip, 0f), Quaternion.Euler(pose.Lean, 0f, -pose.Side), one);
                Vector3 mark = hips.inverse.MultiplyPoint3x4(Game.Eye(p) + Sim.Game.Way(p) * 6f), held = pose.HandR + pose.FingersR.normalized * 0.10f, spare = pose.HandL + pose.FingersL.normalized * 0.09f;
                dartR[i] = hips * M(held, Quaternion.LookRotation(mark - held, Vector3.up), one); dartL[i] = hips * M(spare, Quaternion.Euler(-35f, 25f, 0f), one);
                if (!tossed[i]) { s.Draw("Dart", dartR[i], 0.94f, i + 1); s.Draw("Dart", dartL[i], 0.94f, i + 1, 0f, 5); }
            }
            if (i == 0) s.Draw("Propeller", set * Cap(pose, squash) * M(new Vector3(0f, 0.40f, 0.01f), Now * (p.Act == Act.Drop ? 1900f : 60f + 130f * speed)));
        }

        /// <summary>Where the head is, for what isn't part of the toon itself.</summary>
        static Matrix4x4 Cap(in Pose p, float squash) => M(new Vector3(0f, p.Hip, 0f), Quaternion.Euler(p.Lean, 0f, -p.Side), new Vector3(1f / Mathf.Sqrt(squash), squash, 1f / Mathf.Sqrt(squash))) * M(new Vector3(0f, 0.79f, 0f), Quaternion.Euler(p.Head.x, p.Head.y, -p.Head.z), one);

        float Under(Vector3 at)
        {
            if (Game.At == (int)Stop.Clowns) foreach (var t in Track.Tents) { float roof = Track.Roof(t, at.x, at.z); if (roof > 0f && roof < at.y + 0.3f) return -1f; }
            if (Game.At == (int)Stop.Holes && at.z > Track.WaterFrom && at.z < Track.WaterTo) return -1f;
            return Track.Floor(at.x, at.y, at.z, Game.At);
        }

        // ---------------------------------------------------------------- everybody else

        static readonly float[] cloth = { 0.24f, 0.36f, 0.5f, 0.62f, 0.16f, 0.44f };

        void Folk(int i, Vector3 at, float yaw, in Pose pose, int face, float size = 1f, float squash = 1f, bool shade = false)
        {
            var d = at - eye.Eye;
            float ahead = Vector3.Dot(d, facing * Vector3.forward);
            if (ahead < 2.3f && ahead > -1f && d.sqrMagnitude < 2.8f * 2.8f) return; // right in front of the lens
            if (ahead < -0.6f || d.sqrMagnitude > 70f * 70f || Mathf.Abs(Vector3.Dot(d, facing * Vector3.right)) > ahead * 0.75f * Mathf.Max(1f, eye.Wide) + 1.6f) return;
            pose.Fill(rig, false, squash);
            s.Toon("Folk" + i % 5, M(at, Quaternion.Euler(0f, yaw, 0f), one * (size * (0.92f + 0.16f * Track.Any(i, 81)))), rig, face | Face.Hands | Face.Hat, Grey(cloth[(i * 5 + i / 5) % 6]), 0, 0f, i);
            if (shade) Shade(at, 0.36f);
        }

        static Pose Hug(int i)
        {
            var p = Pose.Climb(0.5f);
            p.HandL = new Vector3(-0.02f, 0.62f, 0.30f); p.FingersL = new Vector3(1f, 0.3f, 0.2f); p.HandR = new Vector3(0.02f, 0.45f, 0.30f); p.FingersR = new Vector3(-1f, 0.3f, 0.2f); p.ElbowL = new Vector3(-0.30f, 0.45f, 0.15f); p.ElbowR = new Vector3(0.30f, 0.45f, 0.15f);
            p.KneeL = new Vector3(-0.2f, 0.35f, 0.2f); p.FootL = new Vector3(-0.1f, 0.12f, 0.30f); p.KneeR = new Vector3(0.2f, 0.35f, 0.2f); p.FootR = new Vector3(0.1f, 0.22f, 0.30f); p.Head = new Vector3(0f, i % 2 == 0 ? 130f : -130f, 0f); p.Side = 0f;
            return p;
        }

        void People(int at, float since)
        {
            if (at == 0)
            {
                Boss(new Vector3(Track.Peeks[Game.Peek.N % 3], Game.HatAt.y - 1.21f, -0.1f), 180f, Pose.Hide(Now), Game.Peek.State == 3 ? Face.Scream : Face.Peek, Now - hatAt > 2f);
                float off = Now - hatAt;
                if (off < 1.6f) s.Draw("Boater", M(hatFrom + new Vector3(0.5f * off, 3.4f * off - 3.6f * off * off, 0.2f * off), Quaternion.Euler(off * 220f, 0f, off * 400f), one));
                // On either side of it they run for their lives, again and again. Until there's a gun it's a nice evening
                bool calm = Drill < Drawn;
                for (int i = 0; i < 9; i++)
                {
                    float way = i % 2 == 0 ? 1f : -1f, x = Mathf.Repeat(i * 5.3f + fled * (3f + i % 3 * 0.5f), 34f) - 17f;
                    Folk(i, new Vector3(x * way, 0f, 6.5f + i % 4 * 1.5f), way * 90f, calm ? Pose.Run(fled * 8f + i * 0.6f, 0f) : Pose.Scared(Pose.Run(fled * 4.4f + i * 0.6f, 1f), Now + i), calm ? Face.Grin : Face.Scream, shade: true);
                }
            }
            if (at == 1)
                for (int i = 0; i < Track.People; i++)
                {
                    var p = Track.Person(i, since, out float yaw);
                    float u = Now - hit[i], squash = u < 0.6f ? 1f - 0.5f * Mathf.Exp(-u * 7f) * Mathf.Cos(u * 18f) : 1f;
                    Folk(i, p, yaw, Pose.Scared(Pose.Run(since * Mathf.Lerp(3.4f, 4.8f, Track.Any(i, 1)) + i * 0.37f, 1f), Now + i), u < 1.2f ? Face.Hurt : Face.Scream, 1f, squash, true);
                }
            if (at == 2 || at == 1 && eye.Eye.z > 24f)
            {
                // Shoulder to shoulder, and getting nowhere
                for (int i = 0; i < 84; i++)
                {
                    float x = (i % 7 - 3f) * 1.55f + 0.5f * (Track.Any(i, 51) - 0.5f) + 0.2f * Mathf.Sin(Now * 2f + i), z = Mathf.Lerp(Track.PackedFrom + 0.4f, Track.PackedTo - 0.9f, (i / 7 + 0.9f * Track.Any(i, 52)) / 12f) + 0.15f * Mathf.Sin(Now * 2.6f + i * 2f);
                    if (z < eye.Eye.z - 1f || z > eye.Eye.z + 24f) continue;
                    bool inside = false;
                    foreach (var t in Track.Tents) if ((x - t.X) * (x - t.X) + (z - t.Z) * (z - t.Z) < (t.R + 0.15f) * (t.R + 0.15f)) { inside = true; break; }
                    if (!inside) Folk(i, new Vector3(x, 0.05f * Mathf.Abs(Mathf.Sin(Now * 7f + i)), z), 180f + 40f * (Track.Any(i, 53) - 0.5f), Pose.Scared(Pose.Run(Now * 3.2f + i * 0.41f, 0.35f), Now + i), Face.Scream);
                }
            }
            if (at == 4)
            {
                // Up there somebody throws everything there is; and from the top they're ants
                bool up = Game.P[0].Act == Act.Perch || Game.P[1].Act == Act.Perch;
                if (!up) { float w = Now * 1.1f; var pose = Pose.Scared(Pose.Stand(Now), Now * 1.4f); pose.Lean = 24f; Boss(new Vector3(2.1f * Mathf.Sin(w), Track.ShelfHigh, 211.7f), 180f, pose, Face.Grit, true); }
                for (int i = 0; i < 16; i++)
                {
                    float a = i * 0.3927f * 1f + Now * (i % 2 == 0 ? 0.30f : -0.24f), r = 4.6f + 1.5f * Track.Any(i, 61);
                    Folk(i, new Vector3(r * Mathf.Cos(a), 0f, Track.Ring.z + 1.2f + r * 0.85f * Mathf.Sin(a)), -a * Mathf.Rad2Deg + (i % 2 == 0 ? 0f : 180f), Pose.Scared(Pose.Run(Now * 4f + i * 0.5f, 1f), Now + i), Face.Scream, shade: true);
                }
            }
            if (at == 5)
            {
                float calm = Game.Struck > Rise ? 0f : 1f;
                for (int i = 0; i < 8; i++)
                {
                    float side = i % 2 == 0 ? -1f : 1f, x = side * (2.3f + i / 2 * 0.85f + (i % 2) * 0.95f), z = 229.4f - i / 2 * 0.35f;
                    var pose = Pose.Scared(Pose.Stand(Now * (calm > 0f ? 1f : 2.2f) + i * 0.3f), Now * (1f + (1f - calm)) + i);
                    Folk(i, new Vector3(x, calm > 0f ? 0f : 0.25f * Mathf.Abs(Mathf.Sin(Now * 7f + i)), z), 180f - side * 14f, pose, calm > 0f ? Face.Scream : Face.Grin, shade: true);
                }
                var give = Pose.Scared(Pose.Stand(Now), Now); float wave = Mathf.Sin(Now * 7f);
                give.ElbowR = new Vector3(0.36f, 0.6f, 0.08f); give.HandR = new Vector3(0.42f + 0.12f * wave, 1.0f, 0.12f); give.FingersR = new Vector3(0.3f * wave, 1f, 0f);
                var where = new Vector3(2.25f, 0f, 228.6f);
                Boss(where, 188f, give, Face.Scream, true);
                s.Draw("Flag", M(where, 188f) * M(new Vector3(0f, give.Hip, 0f), Quaternion.Euler(give.Lean, 0f, -give.Side), one) * M(give.HandR, Quaternion.Euler(0f, 180f, 24f * wave), one * 1.1f));
            }
        }

        void Boss(Vector3 at, float yaw, in Pose pose, int face, bool hat)
        {
            pose.Fill(rig, false);
            s.Toon("Boss", M(at, yaw), rig, face | Face.Hands | (hat ? Face.Hat : 0), Grey(0.5f));
        }
    }
}
