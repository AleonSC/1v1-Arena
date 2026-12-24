using UnityEngine;

namespace Saber
{
    /// <summary>
    /// One duelist to look at. Tick works out how they stand 60 times a second, along with the rules; Draw puts the
    /// model there, in between two ticks, as often as the screen wants it.
    /// </summary>
    public class Duelist
    {
        public const float BladeLength = 1.02f;
        const float Emitter = 0.15f, HandRight = 0.05f, HandLeft = -0.055f, Reach = 0.6f, Leg = 0.868f, Spine = Figure.NeckHeight - Figure.HipHeight;

        /// <summary>One moment. Feet: where the soles are in the world, x and z turned by Toes, heels raised by so many degrees.</summary>
        struct Shot
        {
            public Pose Pose;
            public Vector3 Root, Foot0, Foot1, Look;
            public float Yaw, Toes0, Toes1, Heel0, Heel1, Power;
        }

        /// <summary>The same, worked out: places seen from the body, which has a place of its own.</summary>
        struct Body
        {
            public Vector3 At, Hips, Neck, Shoulder0, Shoulder1, Grip, Way, Ankle0, Ankle1;
            public Quaternion Turn, Trunk;
            public Vector3 World(Vector3 p) => At + Turn * p;
        }

        class Foot { public Vector3 At, From; public float Toes, Turned, T = 1f, Frames = 8f, Heel; public bool Stepping => T < 1f; }

        /// <summary>One lit moment of the blade, for the streak behind it.</summary>
        public struct Edge { public Vector3 Low, High; }

        public readonly int Player;
        /// <summary>The blade as last drawn, from the hilt to its tip, and how much of it is lit (0..1).</summary>
        public Vector3 Low { get; private set; }
        public Vector3 High { get; private set; }
        public float Power { get; private set; }
        /// <summary>The last ticks of the blade, newest first, and how fast its tip goes (m/s).</summary>
        public readonly Edge[] Past = new Edge[14];
        public float Speed { get; private set; }
        public Vector3 PalmAt { get; private set; }
        /// <summary>Switched on or off.</summary>
        public bool Lit;
        /// <summary>Jumped somewhere else, or was only just made: no gliding there.</summary>
        public bool Fresh = true;

        // Joints: where everything should be. The model's bones follow them.
        readonly Transform body, torso, head, hilt;
        readonly Transform[] thighs = new Transform[2], shins = new Transform[2], feet = new Transform[2], uppers = new Transform[2], forearms = new Transform[2], hands = new Transform[2];
        readonly Foot[] foot = { new Foot(), new Foot() };
        Shot before, now;
        Pose from, struck;
        bool crossed, held;
        St st = St.Won;
        int variant = -9, since, lastF, metAt;
        float clock;

        readonly Rig rig;
        readonly Bone hipsBone, spineBone, chestBone, neckBone, faceBone, hiltBone, openBone;
        readonly Bone[] thighBones = new Bone[2], shinBones = new Bone[2], footBones = new Bone[2], upperBones = new Bone[2], foreBones = new Bone[2], gripBones = new Bone[2];
        readonly Cloth skirt, front, back, cape;
        readonly Limb[] limbs = new Limb[BladeLight.Limbs];
        Quaternion hipsTurn, leaning;

        public Transform Torso => torso;
        /// <summary>The leg in front, from the knee down.</summary>
        public Transform Shin => shins[now.Pose.Stance >= 0f ? 1 : 0];
        /// <summary>Where the head is.</summary>
        public Vector3 Eyes { get; private set; }

        public Duelist(Transform parent, int player)
        {
            Player = player;
            body = new GameObject("Duelist " + (player + 1)).transform;
            body.SetParent(parent, false);
            Transform Add(string name)
            {
                var t = new GameObject(name).transform;
                t.SetParent(body, false);
                return t;
            }
            torso = Add("Torso"); head = Add("Head"); hilt = Add("Hilt");

            rig = new Rig(parent, player == 0 ? "Dark" : "Light");
            Bone Upright(string name) => rig.Tie(name, Quaternion.identity);
            Bone Hanging(string name, string end, string way = null) => rig.Tie(name, Figure.Hang(rig.Rest(end) - rig.Rest(way ?? name), Vector3.forward));
            hipsBone = Upright("Hips"); spineBone = Upright("Spine"); chestBone = Upright("Chest"); neckBone = Upright("Head"); faceBone = Upright("Face"); hiltBone = Upright("Hilt");
            for (int s = 0; s < 2; s++)
            {
                string side = s == 0 ? "_L" : "_R";
                thighs[s] = Add("Thigh"); shins[s] = Add("Shin"); feet[s] = Add("Foot"); uppers[s] = Add("Upper arm"); forearms[s] = Add("Forearm"); hands[s] = Add("Hand");
                thighBones[s] = Hanging("Thigh" + side, "Shin" + side); shinBones[s] = Hanging("Shin" + side, "Foot" + side); footBones[s] = Upright("Foot" + side);
                upperBones[s] = Hanging("UpperArm" + side, "Forearm" + side); foreBones[s] = Hanging("Forearm" + side, "Hand" + side);
                gripBones[s] = Hanging("Grip" + side, "Hand" + side, "Forearm" + side);
            }
            openBone = Hanging("Open_L", "Hand_L", "Forearm_L");
            skirt = new Cloth(rig, "Skirt", rig.Rest("Hips"), 0.05f, 0.955f);
            front = new Cloth(rig, "Front", rig.Rest("Hips"), 0.06f, 0.95f);
            if (rig.Has("Back_0_0")) back = new Cloth(rig, "Back", rig.Rest("Hips"), 0.05f, 0.955f);
            if (rig.Has("Cape_0_0")) cape = new Cloth(rig, "Cape", rig.Rest("Chest"), 0.03f, 0.97f);
        }

        // ---------------------------------------------------------------- 60 times a second

        static Vector3 Ground(Vector2 p) => new Vector3(p.x, 0f, p.y);
        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        public void Tick(Sim sim, Duelist rival)
        {
            var f = sim.P[Player];
            var o = sim.P[1 - Player];
            bool frozen = sim.Still(Player);
            before = now;
            now.Root = Ground(f.Pos);
            now.Root -= Room(sim);
            if (f.St == St.Tripped) now.Root += Ground(f.Face) * (0.5f * Ease(f.F / 12f) * (1f - Ease((f.F - 36f) / 14f))); // feet go forwards, head goes back
            now.Yaw = Mathf.Atan2(f.Face.x, f.Face.y) * Mathf.Rad2Deg;
            if (f.St == St.Lofted) // stays over the same spot while turning over, to end up lying as if tripped
            {
                var p = Poses.Lofted.At(60f * f.F / f.Dur);
                now.Root += Ground(f.Face) * (Middle * (1f - Air(Raised(f, p.Tip))) * Mathf.Sin(-p.Tip * Mathf.Deg2Rad) - 0.45f * Ease(f.F / (float)f.Dur));
            }
            if (f.St == St.Caught) // the same, in the air and on the way down
            {
                var p = Poses.Caught(f.F);
                now.Root += Ground(f.Face) * (Middle * (1f - Air(p.Lift)) * Mathf.Sin(-p.Tip * Mathf.Deg2Rad) - 0.45f * Ease((f.F - Sim.CrashAt + 8f) / 8f));
            }
            var look = Ground(o.Pos) + Vector3.up * (o.Floored ? 0.4f : 1.55f + o.High);
            if (sim.Finisher >= 0) look = rival.torso.position + Vector3.up * 0.4f;
            now.Look = Fresh ? look : Vector3.Lerp(now.Look, look, 0.3f);
            now.Power = Mathf.MoveTowards(now.Power, Lit ? 1f : 0f, Lit ? 0.075f : 0.05f);
            if (frozen && (f.St == St.Hurt || f.St == St.Blocked || f.St == St.Shoved || f.St == St.Pulled || f.St == St.Lofted || f.Floored) && f.F == 0 || sim.Stop > 0 && f.St == St.Caught) // shaken by the blow
                now.Root += Ground(sim.Axis) * ((sim.Tick & 2) - 1) * 0.004f * sim.Stop;

            // Into another move: start from however they were standing.
            int kind = f.St == St.Attack || f.St == St.Hurt ? f.Cut : f.St == St.Guard ? Threat(sim, f, o) : f.St == St.Blocked ? f.Cut : -1;
            bool same = f.St == st && kind == variant || f.St == St.Blocked && st == St.Guard && kind == variant;
            if (!same || f.F < lastF && !Loops(f.St))
            {
                from = Fresh ? Target(sim, f, o, kind) : now.Pose;
                since = 0; metAt = 0; crossed = false;
            }
            st = f.St; variant = kind; lastF = f.F;

            if (!frozen) { since++; clock += 1f / 60f; }
            var target = Target(sim, f, o, kind);
            float turned = Mathf.Round((from.Spin - target.Spin) / 360f) * 360f, tipped = Mathf.Round((from.Tip - target.Tip) / 360f) * 360f; // full turns look the same
            var start = from;
            start.Trunk.w -= turned; start.Legs.w -= tipped;
            now.Pose = Pose.Mix(start, target, Ease(since / Fade(f)));
            Meet(sim, f, o, rival);

            Walk(f, frozen);
            if (Fresh)
            {
                before = now;
                skirt.Reset(); front.Reset(); back?.Reset(); cape?.Reset();
            }
            bool still = frozen && held;
            held = frozen;
            if (still) return;
            var b = Solve(now);
            var edge = Blade(b, now.Power);
            for (int i = Past.Length - 1; i > 0; i--) Past[i] = Fresh ? edge : Past[i - 1];
            Past[0] = edge;
            Speed = (Past[0].High - Past[1].High).magnitude * 60f;
            Fresh = false;

            Place(now, b);
            Measure(1f);
            Vector3 hips = torso.position, chest = Chest();
            var turn = body.rotation * hipsTurn;
            skirt.Tick(hips, turn, limbs, 8, 4);
            front.Tick(hips, turn, limbs, 8, 4);
            back?.Tick(hips, turn, limbs, 8, 4);
            cape?.Tick(chest, torso.rotation, limbs, 5, 2);
        }

        const float Middle = 0.95f;
        /// <summary>In the air they turn over round their middle, near the floor round their feet: how much of the first, by how far they are off it.</summary>
        static float Air(float lift) => Ease((lift - 0.2f) / 0.4f);

        /// <summary>How far to raise someone thrown into the air so that their middle goes up and down smoothly.</summary>
        static float Raised(Fighter f, float tip)
        {
            float t = f.F / (float)f.Dur, upright = Mathf.Cos(tip * Mathf.Deg2Rad), middle = Mathf.Lerp(Middle, 0.17f, t) + f.High, low = 0f, high = 4f;
            for (int i = 0; i < 16; i++)
            {
                float lift = (low + high) * 0.5f;
                if (lift + Middle * (Air(lift) * (1f - upright) + upright) < middle) low = lift; else high = lift;
            }
            return low;
        }

        /// <summary>The loser falls over backwards. How far both have to move in, so that it isn't across the kerb.</summary>
        public static Vector3 Room(Sim sim)
        {
            foreach (var f in sim.P)
            {
                if (f.St != St.Down) continue;
                var head = Ground(f.Pos - f.Face * 1.75f);
                return head.normalized * (Mathf.Max(0f, head.magnitude - Sim.Ring) * Ease(f.F / 40f));
            }
            return Vector3.zero;
        }

        static bool Loops(St s) => s == St.Ready || s == St.Guard || s == St.Lock;

        /// <summary>Which cut to hold the guard against, or -1. A sweep is only met by a guard that comes just in time.</summary>
        static int Threat(Sim sim, Fighter f, Fighter o) => o.St == St.Attack && (!o.Sweeping || f.F <= f.Window) && o.F <= o.Move.Startup + o.Move.Active && sim.Gap < 3.4f ? o.Cut : -1;

        /// <summary>Ticks it takes to get into each kind of move.</summary>
        static float Fade(Fighter f)
        {
            switch (f.St)
            {
                case St.Attack: return f.Cut == (int)Cut.Backhand || f.Cut == (int)Cut.Spin ? 4f : 6f;
                case St.Guard: return 6f;
                case St.Blocked: case St.Hurt: case St.Shoved: case St.Pulled: case St.Lofted: case St.Recoil: case St.Tripped: return 3.5f;
                case St.Dodge: case St.Down: case St.Push: case St.Pull: case St.Lift: case St.Slam: case St.Stagger: return 5f;
                case St.Reach: return 7f;
                case St.Lock: return 7f;
                case St.Unleash: return 7f;
                case St.Finish: return 2f;
                case St.Caught: return 3.5f;
                case St.Won: return 20f;
                default: return 13f;
            }
        }

        Pose Target(Sim sim, Fighter f, Fighter o, int kind)
        {
            var along = Quaternion.Euler(0f, -now.Yaw, 0f) * Ground(f.Vel); // how they move, seen from themselves
            Pose p;
            switch (f.St)
            {
                case St.Attack:
                    var track = Poses.Of(f.Cut);
                    if (f.Met != 2) { p = track.At(f.F); break; }
                    // Stopped by the other blade: it bounces back.
                    if (metAt == 0) metAt = f.F;
                    p = Pose.Mix(crossed ? struck : track.At(metAt), Poses.Rebound(f.Cut), 1f - Mathf.Exp(-(f.F - metAt) / 3.5f));
                    var rest = Poses.Ready[0];
                    rest.Trunk.w = Mathf.Round(p.Spin / 360f) * 360f; rest.Legs.w = Mathf.Round(p.Tip / 360f) * 360f;
                    p = Pose.Mix(p, rest, Ease((f.F - metAt - 10f) / Mathf.Max(6f, f.Move.Total - metAt - 10f)));
                    break;
                case St.Guard: p = Poses.Guard(kind); break;
                case St.Blocked:
                    p = Poses.Guard(f.Cut);
                    float kick = Mathf.Exp(-f.F / 4f);
                    p = p.Moved(new Vector3(0f, -0.03f, -0.12f) * kick);
                    p.Blade.w -= 11f * kick; p.Trunk.y -= 0.05f * kick; p.Trunk.x += 0.05f * kick;
                    break;
                case St.Recoil: p = Poses.Recoil.At(f.F * Poses.Recoil.Length / (float)f.Dur); break;
                case St.Hurt: var hurt = Poses.Hurt[Mathf.Min(f.Cut, 2)]; p = hurt.At(f.F * hurt.Length / (float)f.Dur); break;
                case St.Stagger: p = Poses.Stagger.At(f.F * Poses.Stagger.Length / (float)f.Dur); break;
                case St.Dodge:
                    p = Poses.Dodge.At(f.F);
                    p.Trunk.z += along.x * 2.1f; p.Blade.w += along.z * 1.6f;
                    break;
                case St.Reach:
                    p = Poses.Reach;
                    p.Hand += new Vector4(Mathf.Sin(clock * 31f), Mathf.Sin(clock * 37f + 1f), 0f, 0f) * 0.004f; // straining
                    break;
                case St.Push: p = Poses.Push.At(f.F); break;
                case St.Pull: p = Poses.Pull.At(f.F); break;
                case St.Lift: p = Poses.Lift.At(f.F); break;
                case St.Slam: p = Poses.Slam.At(f.F); break;
                case St.Lofted: p = Poses.Lofted.At(60f * f.F / f.Dur); p.Legs.z = Raised(f, p.Tip); break;
                case St.Shoved: p = Poses.Shoved.At(f.F * Poses.Shoved.Length / (float)f.Dur); break;
                case St.Pulled: p = Poses.Pulled.At(f.F * Poses.Pulled.Length / (float)f.Dur); break;
                case St.Tripped: p = Poses.Tripped.At(f.F * Poses.Tripped.Length / (float)f.Dur); break;
                case St.Unleash: p = Poses.Unleash.At(f.F); break;
                case St.Finish: p = Poses.Finish(f.F); break;
                case St.Caught: p = Poses.Caught(f.F); break;
                case St.Lock:
                    p = Poses.Lock;
                    float mine = Player == 0 ? sim.LockV : -sim.LockV, strain = Mathf.Sin(sim.LockT * 1.9f + Player) * 0.006f;
                    p = p.Moved(new Vector3(strain, 0.05f * mine, 0.07f * mine));
                    p.Blade.w += 8f * mine; p.Trunk.x += 0.05f * Mathf.Abs(mine);
                    break;
                case St.Down: p = Poses.Down.At(f.F); break;
                case St.Won: p = Poses.Won.At(f.F); break;
                default:
                    p = Poses.Ready[Player];
                    p.Blade.w += along.z * 1.8f; p.Trunk.z += along.x * 1.6f;
                    break;
            }
            if (f.St == St.Ready || f.St == St.Guard || f.St == St.Reach || f.St == St.Won) // breathing
            {
                float breath = Mathf.Sin(clock * 2.6f + Player * 1.7f);
                p = p.Moved(new Vector3(0.006f * Mathf.Sin(clock * 1.7f + Player), 0.007f * breath, 0f));
                p.Trunk.x -= 0.006f * breath;
                p.Blade += new Vector4(0.03f * Mathf.Sin(clock * 1.3f + Player * 2f), 0.02f * breath, 0f, 0.6f * breath);
            }
            return p;
        }

        /// <summary>Bring the blade to where the other one is, or is about to be.</summary>
        void Meet(Sim sim, Fighter f, Fighter o, Duelist rival)
        {
            if (f.St == St.Lock) { Aim((Ground(f.Pos) + Ground(o.Pos)) * 0.5f + Vector3.up * 1.62f, Ease(since / 7f)); return; }
            if (f.St != St.Guard || variant < 0) return;
            var m = o.Move;
            float w = Ease((o.F - m.Startup + 9f) / 8f);
            if (w <= 0f) return;
            var there = rival.now;
            there.Pose = Poses.Of(o.Cut).At(m.Startup + 1);
            var b = rival.Solve(there);
            Aim(b.World(b.Grip + b.Way * (Emitter + BladeLength * 0.6f)), w);
        }

        /// <summary>Turns the blade so that it passes through a point, if that isn't too far off.</summary>
        void Aim(Vector3 point, float weight)
        {
            var b = Solve(now);
            var way = Quaternion.Inverse(b.Turn) * (point - b.World(b.Grip));
            if (way.magnitude < 0.2f) return;
            way = Vector3.Slerp(b.Way, way.normalized, Mathf.Min(1f, 48f / Mathf.Max(1f, Vector3.Angle(b.Way, way))));
            now.Pose = now.Pose.Aimed(Vector3.Slerp(b.Way, way, weight));
        }

        /// <summary>The blades have just met there. They stay crossed for as long as the picture holds still.</summary>
        public void Cross(Vector3 point)
        {
            Aim(point, 1f);
            before.Pose = from = struck = now.Pose;
            crossed = true;
        }

        // ---------------------------------------------------------------- feet

        /// <summary>Feet stay where they are put until the body has moved on too far, then step after it, one at a time.</summary>
        void Walk(Fighter f, bool frozen)
        {
            var p = now.Pose;
            var turn = Quaternion.Euler(0f, now.Yaw + p.Spin, 0f);
            var speed = Ground(f.Vel);
            bool loose = p.Lift > 0.02f || Mathf.Abs(Mathf.DeltaAngle(p.Tip, 0f)) > 3f || f.St == St.Attack && f.Cut == (int)Cut.Spin && f.F > 2 && f.F < 23 || f.St == St.Finish && f.F > 44 && f.F < 65;
            float lead = p.Stance >= 0f ? 1f : -1f;
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1f : 1f, ahead = side * p.Stance * 0.5f;
                bool rear = ahead * lead < 0f && Mathf.Abs(p.Stance) > 0.15f || Mathf.Abs(p.Stance) <= 0.15f && s == 0;
                var foot = this.foot[s];
                var spot = now.Root + turn * new Vector3(side * 0.135f, 0f, ahead + p.Fore * 0.3f);
                float toes = now.Yaw + p.Spin + side * (rear ? 48f : 7f);
                if (Fresh) { foot.At = spot; foot.Toes = toes; foot.T = 1f; }
                if (frozen) continue;
                if (loose)
                {
                    foot.At = Vector3.Lerp(foot.At, spot, 0.45f);
                    foot.Toes = Mathf.LerpAngle(foot.Toes, toes, 0.5f);
                    foot.T = 1f; foot.Heel = Mathf.Lerp(foot.Heel, 0f, 0.3f);
                    continue;
                }
                var other = this.foot[1 - s];
                if (!foot.Stepping)
                {
                    float off = (foot.At - spot).magnitude + Mathf.Abs(Mathf.DeltaAngle(foot.Toes, toes)) * 0.0035f, need = speed.magnitude > 0.5f ? 0.13f : 0.075f;
                    float offOther = (other.At - (now.Root + turn * new Vector3(-side * 0.135f, 0f, -ahead + p.Fore * 0.3f))).magnitude;
                    if (off > need && (!other.Stepping || other.T > 0.75f) && (off >= offOther || other.Stepping) || off > 0.6f)
                    {
                        foot.T = 0f; foot.From = foot.At; foot.Turned = foot.Toes;
                        foot.Frames = Mathf.Clamp(12f - speed.magnitude * 1.1f, 5f, 12f);
                    }
                }
                if (foot.Stepping)
                {
                    foot.T = Mathf.Min(1f, foot.T + 1f / foot.Frames);
                    var to = spot + speed * ((1f - foot.T) * foot.Frames / 60f + 0.05f);
                    foot.At = Vector3.Lerp(foot.From, to, Ease(foot.T));
                    foot.At.y = Mathf.Sin(foot.T * Mathf.PI) * Mathf.Min(0.1f, 0.03f + 0.12f * (to - foot.From).magnitude);
                    foot.Toes = Mathf.LerpAngle(foot.Turned, toes, Ease(foot.T));
                    foot.Heel = 26f * Mathf.Sin(foot.T * Mathf.PI) * (1f - foot.T);
                }
                else
                {
                    foot.At.y = 0f;
                    foot.Heel = Mathf.Lerp(foot.Heel, rear ? Mathf.Clamp(Mathf.Abs(p.Stance) * 40f - 14f, 0f, 30f) : 0f, 0.3f);
                }
            }
            now.Foot0 = foot[0].At; now.Foot1 = foot[1].At;
            now.Toes0 = foot[0].Toes; now.Toes1 = foot[1].Toes;
            now.Heel0 = foot[0].Heel; now.Heel1 = foot[1].Heel;
        }

        // ---------------------------------------------------------------- working it out

        Body Solve(in Shot s)
        {
            var p = s.Pose;
            var b = new Body();
            var pivot = Vector3.up * Middle * Air(p.Lift);
            b.Turn = Quaternion.Euler(0f, s.Yaw + p.Spin, 0f) * Quaternion.Euler(p.Tip, 0f, 0f);
            b.At = s.Root + Vector3.up * p.Lift + pivot - b.Turn * pivot;
            var back = Quaternion.Inverse(b.Turn);

            var hips = new Vector3(0f, Figure.HipHeight - 0.012f - p.Drop, p.Fore);
            bool flying = p.Lift > 0.02f || Mathf.Abs(Mathf.DeltaAngle(p.Tip, 0f)) > 3f;
            float tuck = p.Tuck, lowered = 0f;
            for (int k = 0; k < 2; k++)
            {
                float side = k == 0 ? -1f : 1f, toes = (k == 0 ? s.Toes0 : s.Toes1) * Mathf.Deg2Rad, heel = (k == 0 ? s.Heel0 : s.Heel1) * Mathf.Deg2Rad;
                Vector3 ankle;
                if (flying)
                {
                    var straight = new Vector3(side * 0.13f, Figure.Ankle, side * p.Stance * 0.5f);
                    ankle = Vector3.Lerp(straight, hips + new Vector3(side * 0.13f, -0.5f, 0.12f + side * 0.12f), tuck);
                }
                else
                {
                    ankle = k == 0 ? s.Foot0 : s.Foot1;
                    ankle += new Vector3(Mathf.Sin(toes), 0f, Mathf.Cos(toes)) * (0.13f * (1f - Mathf.Cos(heel))) + Vector3.up * (Figure.Ankle + 0.13f * Mathf.Sin(heel));
                    ankle = back * (ankle - b.At);
                    // The hips come down until both legs reach the floor.
                    var joint = hips + new Vector3(side * Figure.HipHalf, 0f, 0f);
                    float far = new Vector2(ankle.x - joint.x, ankle.z - joint.z).magnitude;
                    float high = ankle.y + Mathf.Sqrt(Mathf.Max(0.09f, Leg * Leg - far * far));
                    lowered = Mathf.Max(lowered, hips.y - high);
                }
                if (k == 0) b.Ankle0 = ankle; else b.Ankle1 = ankle;
            }
            hips.y -= lowered;
            b.Hips = hips;
            var lean = Quaternion.Euler(p.Lean, 0f, -p.Side);
            b.Trunk = lean * Quaternion.Euler(0f, p.Twist, 0f);
            b.Neck = hips + lean * new Vector3(0f, Spine, 0f);
            b.Shoulder0 = b.Neck + b.Trunk * new Vector3(-Figure.ShoulderHalf, Figure.ShoulderHeight - Figure.NeckHeight, 0f);
            b.Shoulder1 = b.Neck + b.Trunk * new Vector3(Figure.ShoulderHalf, Figure.ShoulderHeight - Figure.NeckHeight, 0f);

            // The hilt stays within reach of whoever holds it.
            b.Way = p.Point;
            b.Grip = p.Grip + Vector3.down * lowered;
            for (int k = 0; k < 4; k++)
            {
                Pull(ref b.Grip, b.Shoulder1, b.Way * HandRight, 1f);
                Pull(ref b.Grip, b.Shoulder0, b.Way * HandLeft, 1f - p.Off);
            }
            return b;
        }

        static void Pull(ref Vector3 grip, Vector3 shoulder, Vector3 hand, float weight)
        {
            var d = grip + hand - shoulder;
            float far = d.magnitude;
            if (far > Reach) grip -= d * ((far - Reach) / far * weight);
        }

        static Edge Blade(in Body b, float power)
        {
            var low = b.Grip + b.Way * Emitter;
            return new Edge { Low = b.World(low), High = b.World(low + b.Way * (BladeLength * power)) };
        }

        // ---------------------------------------------------------------- drawing

        /// <summary>t: how far from the last tick but one to the last one.</summary>
        public void Draw(float t)
        {
            var s = now;
            s.Pose = Pose.Mix(before.Pose, now.Pose, t);
            s.Root = Vector3.Lerp(before.Root, now.Root, t);
            s.Look = Vector3.Lerp(before.Look, now.Look, t);
            s.Yaw = Mathf.LerpAngle(before.Yaw, now.Yaw, t);
            if (Mathf.Abs(before.Pose.Spin - now.Pose.Spin) > 180f) s.Pose.Trunk.w = now.Pose.Spin;
            if (Mathf.Abs(before.Pose.Tip - now.Pose.Tip) > 180f) s.Pose.Legs.w = now.Pose.Tip;
            s.Foot0 = Vector3.Lerp(before.Foot0, now.Foot0, t); s.Foot1 = Vector3.Lerp(before.Foot1, now.Foot1, t);
            s.Toes0 = Mathf.LerpAngle(before.Toes0, now.Toes0, t); s.Toes1 = Mathf.LerpAngle(before.Toes1, now.Toes1, t);
            s.Heel0 = Mathf.Lerp(before.Heel0, now.Heel0, t); s.Heel1 = Mathf.Lerp(before.Heel1, now.Heel1, t);
            s.Power = Mathf.Lerp(before.Power, now.Power, t);

            var b = Solve(s);
            Place(s, b);
            Measure(t);
            BladeLight.Body(Player, limbs);

            var hips = torso.position;
            var turn = body.rotation * hipsTurn;
            var up = body.rotation * leaning * Vector3.up;
            hipsBone.Put(hips, turn);
            spineBone.Put(hips + up * 0.14f, Quaternion.Slerp(turn, torso.rotation, 0.5f));
            chestBone.Put(Chest(), torso.rotation);
            neckBone.Put(head); faceBone.Put(head); hiltBone.Put(hilt);
            for (int k = 0; k < 2; k++)
            {
                thighBones[k].Put(thighs[k]); shinBones[k].Put(shins[k]); footBones[k].Put(feet[k]);
                upperBones[k].Put(uppers[k]); foreBones[k].Put(forearms[k]); gripBones[k].Put(hands[k]);
            }
            openBone.Put(hands[0]);
            bool open = s.Pose.Off > 0.5f;
            rig.Show("Grip_L", !open);
            rig.Show("Open_L", open);
            skirt.Draw(hips, turn, t);
            front.Draw(hips, turn, t);
            back?.Draw(hips, turn, t);
            cape?.Draw(Chest(), torso.rotation, t);

            var edge = Blade(b, s.Power);
            Low = edge.Low; High = edge.High; Power = s.Power;
        }

        Vector3 Chest() => torso.position + body.rotation * leaning * new Vector3(0f, 0.31f, 0f);

        /// <summary>The body as a handful of round limbs, for shadows and for cloth to fall on. In the order BladeLight wants.</summary>
        void Measure(float t)
        {
            Vector3 hips = torso.position, neck = head.position, up = (neck - hips).normalized, crown = head.up, behind = -torso.forward;
            float hood = Player == 0 ? 0.03f : 0f;
            limbs[0] = new Limb(neck + crown * 0.1f, neck + crown * 0.2f, 0.09f + hood, 0.098f + hood);
            limbs[5] = new Limb(hips + up * 0.1f, hips + up * 0.44f, 0.135f, 0.15f);
            limbs[6] = new Limb(hips, Vector3.Lerp(hips, skirt.Hem(t), 0.8f), 0.15f, 0.2f);
            limbs[7] = cape == null ? limbs[6] : new Limb(neck - up * 0.1f + behind * 0.05f, Vector3.Lerp(neck, cape.Hem(t), 0.85f), 0.14f, 0.2f);
            for (int s = 0; s < 2; s++)
            {
                Vector3 elbow = forearms[s].position, wrist = hands[s].position, knee = shins[s].position;
                limbs[1 + s] = new Limb(uppers[s].position, elbow, 0.062f, 0.058f);
                limbs[3 + s] = new Limb(elbow, wrist, 0.058f, 0.06f);
                limbs[8 + s] = new Limb(thighs[s].position, knee, 0.09f, 0.068f);
                limbs[10 + s] = new Limb(knee, feet[s].position, 0.068f, 0.056f);
            }
        }

        /// <summary>Moves the joints to where they belong.</summary>
        void Place(in Shot s, in Body b)
        {
            body.SetPositionAndRotation(b.At, b.Turn);
            torso.localPosition = b.Hips;
            torso.localRotation = b.Trunk;

            // Eyes on the other one, as far as the neck goes.
            var chest = b.Trunk * Vector3.forward;
            var look = Quaternion.Inverse(b.Turn) * (s.Look - b.World(b.Neck + Vector3.up * 0.2f));
            if (st == St.Down) look = chest;
            look = Vector3.Slerp(chest, look.normalized, Mathf.Min(0.92f, 72f / Mathf.Max(1f, Vector3.Angle(chest, look))));
            head.localPosition = b.Neck;
            head.localRotation = Quaternion.LookRotation(look, b.Trunk * Vector3.up);
            Eyes = b.World(b.Neck + Vector3.up * 0.2f);

            var hipTurn = Quaternion.Euler(0f, s.Pose.Twist * 0.3f, 0f);
            leaning = Quaternion.Euler(s.Pose.Lean, 0f, -s.Pose.Side);
            hipsTurn = Quaternion.Slerp(hipTurn, b.Trunk, 0.3f);
            Legs(0, b, hipTurn, b.Ankle0, s.Toes0, s.Heel0, s);
            Legs(1, b, hipTurn, b.Ankle1, s.Toes1, s.Heel1, s);

            // Which way the wrists come off the hilt: towards the elbows.
            var perp = Wrist(b.Shoulder1, new Vector3(0.24f, -0.3f, -0.05f), b, out var right);
            var held = Hold(right, b.Way, perp);
            Arm(1, b.Shoulder1, b.Grip + b.Way * HandRight, held, b.Trunk * new Vector3(0.75f, -0.8f, -0.3f));

            Wrist(b.Shoulder0, new Vector3(-0.24f, -0.3f, -0.05f), b, out var left);
            var spot = b.Grip + b.Way * HandLeft;
            var hold = Hold(left, b.Way, perp);
            float off = s.Pose.Off;
            if (off > 0f)
            {
                spot = Vector3.Lerp(spot, s.Pose.Palm, off);
                // Held out: fingers up, palm away from the body. Hanging or flung aside: along the arm.
                var arm = (s.Pose.Palm - b.Shoulder0).normalized;
                var flat = Quaternion.LookRotation(Vector3.right, Vector3.down);
                var loose = Quaternion.LookRotation(Vector3.ProjectOnPlane(new Vector3(0.5f, 0.8f, 0.4f), arm).normalized, -arm);
                hold = Quaternion.Slerp(hold, Quaternion.Slerp(loose, flat, Ease((arm.z - 0.55f) / 0.3f)), off);
            }
            Arm(0, b.Shoulder0, spot, hold, b.Trunk * new Vector3(-0.75f, -0.8f, -0.3f));
            PalmAt = b.World(spot);

            hilt.localPosition = b.Grip;
            hilt.localRotation = Quaternion.LookRotation(perp, b.Way);
        }

        /// <summary>Square to the hilt, on the side the arm comes from.</summary>
        static Vector3 Wrist(Vector3 shoulder, Vector3 elbow, in Body b, out Vector3 toElbow)
        {
            toElbow = (shoulder + b.Trunk * elbow - b.Grip).normalized;
            var perp = Vector3.ProjectOnPlane(toElbow + b.Trunk * new Vector3(elbow.x, -0.3f, 0f) * 0.4f, b.Way);
            return perp.sqrMagnitude > 1e-6f ? perp.normalized : Vector3.up;
        }

        /// <summary>How a hand sits on the hilt: square across it, but giving in a little to the arm.</summary>
        static Quaternion Hold(Vector3 toElbow, Vector3 way, Vector3 perp)
        {
            float along = Mathf.Clamp(Vector3.Dot(toElbow, way), -0.55f, 0.55f), across = Mathf.Sqrt(1f - along * along);
            perp = Vector3.ProjectOnPlane(toElbow, way).normalized * 0.8f + perp * 0.2f;
            perp = Vector3.ProjectOnPlane(perp, way).normalized;
            return Quaternion.LookRotation(way * across - perp * along, perp * across + way * along);
        }

        void Arm(int s, Vector3 shoulder, Vector3 palm, Quaternion hold, Vector3 elbow)
        {
            float side = s == 0 ? -1f : 1f;
            hands[s].localRotation = hold;
            hands[s].localPosition = palm - hold * new Vector3(FigureArt.Palm.x * side, FigureArt.Palm.y, FigureArt.Palm.z);
            Figure.Bend(uppers[s], forearms[s], shoulder, hands[s].localPosition, elbow, Figure.UpperArmLength, Figure.ForearmLength, -1f);
            var down = hands[s].localPosition - forearms[s].localPosition;
            forearms[s].localRotation = Figure.Hang(down, forearms[s].localRotation * Vector3.forward * 0.6f + hold * Vector3.forward);
        }

        void Legs(int s, in Body b, Quaternion hipTurn, Vector3 ankle, float toes, float heel, in Shot shot)
        {
            float side = s == 0 ? -1f : 1f;
            bool flying = shot.Pose.Lift > 0.02f || Mathf.Abs(Mathf.DeltaAngle(shot.Pose.Tip, 0f)) > 3f;
            var turn = flying ? Quaternion.Euler(18f, side * 8f, 0f) : Quaternion.Inverse(b.Turn) * Quaternion.Euler(heel, toes, 0f);
            var front = turn * Vector3.forward;
            var knee = new Vector3(front.x * 0.8f + side * 0.12f, 0f, Mathf.Max(0.25f, front.z) + 0.35f);
            Figure.Bend(thighs[s], shins[s], b.Hips + hipTurn * new Vector3(side * Figure.HipHalf, 0f, 0f), ankle, knee, Figure.ThighLength, Figure.ShinLength, 1f);
            feet[s].localPosition = ankle;
            feet[s].localRotation = turn;
        }
    }
}
