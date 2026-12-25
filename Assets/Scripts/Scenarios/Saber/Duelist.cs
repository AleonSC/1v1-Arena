using UnityEngine;

namespace Saber
{
    /// <summary>
    /// One duelist to look at. Tick works out how they stand 60 times a second, along with the rules, Meet brings the blades of
    /// both together, and Settle lets everything that hangs follow. Draw puts the model there, in between two ticks, as often
    /// as the screen wants it.
    /// </summary>
    public class Duelist
    {
        public const float BladeLength = 1.02f;
        const float Emitter = 0.15f, HandRight = 0.05f, HandLeft = -0.055f, Reach = 0.6f, Leg = 0.868f, Spine = Figure.NeckHeight - Figure.HipHeight;

        /// <summary>One moment. Feet: where the soles are in the world, x and z turned by Toes, heels raised by so many degrees. Sink: how far
        /// the hips come down so that both legs reach the floor.</summary>
        struct Shot
        {
            public Pose Pose;
            public Vector3 Root, Foot0, Foot1, Look;
            public float Yaw, Toes0, Toes1, Heel0, Heel1, Power, Sink;
            /// <summary>The blade when it is thrown: where its middle is, how far it has turned over (degrees from upright, forwards), and how much it is out of the hand (0..1).</summary>
            public Vector3 Fly;
            public float Whirl, Gone;
            /// <summary>Hard mode (all 0..1): how far down on the stump of a leg they are, and how much of either arm hangs by itself instead of holding on.</summary>
            public float Knee, Limp0, Limp1;
        }

        /// <summary>The same, worked out: places seen from the body, which has a place of its own.</summary>
        struct Body
        {
            public Vector3 At, Hips, Neck, Shoulder0, Shoulder1, Grip, Way, Ankle0, Ankle1;
            public Quaternion Turn, Trunk;
            /// <summary>What Sink would have to be.</summary>
            public float Short;
            public Vector3 World(Vector3 p) => At + Turn * p;
        }

        class Foot { public Vector3 At, From, Go; public float Toes, Turned, T = 1f, Frames = 8f, Heel; public bool Stepping => T < 1f; }

        /// <summary>One lit moment of the blade, for the streak behind it. Fast: how bright that is, from the speed it had (0..1).</summary>
        public struct Edge { public Vector3 Low, High; public float Fast; }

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

        /// <summary>Hard mode: what is missing, as far as anyone can see (see Part).</summary>
        public int Lost { get; private set; }
        bool NoLeft => (Lost & Part.LeftArm) != 0;
        bool NoRight => (Lost & Part.RightArm) != 0;
        bool Without(int leg) => (Lost & (Part.LeftLeg << leg)) != 0;
        /// <summary>How much they still reel from losing an arm (0..1).</summary>
        float shock;
        /// <summary>Something came off since the last tick. And that was before anyone was looking.</summary>
        bool maimed, longAgo;

        // Joints: where everything should be. The model's bones follow them.
        readonly Transform body, torso, head, hilt;
        readonly Transform[] thighs = new Transform[2], shins = new Transform[2], feet = new Transform[2], uppers = new Transform[2], forearms = new Transform[2], hands = new Transform[2];
        readonly Foot[] foot = { new Foot(), new Foot() };
        Shot before, now;
        St st = St.Won;
        int variant = -9, since, lastF, metAt;
        /// <summary>How high they hold their guard, see Fighter.Level. 0 when there is none.</summary>
        int level;
        /// <summary>Ticks since they parried something, or -1.</summary>
        int beat = -1;
        float clock, lead = 1f;
        bool held, still;

        // Into another move they take along what the last one left them with: how far they were from the new one, and how fast
        // they were going. Both run out over the first few ticks. So nothing ever starts from a standstill, or stops dead.
        Pose goal, apart, going;
        Vector3 apartBlade, goingBlade;

        /// <summary>The body doesn't change speed as suddenly as the rules do, and rocks on a little when it stops.</summary>
        Vector3 at, pace, ruled, bob;
        Vector2 sway, swaying;
        /// <summary>How much this one's blade is held up by the other's guard, 0..1.</summary>
        float bind;

        /// <summary>The thrown blade: the way it went, how fast it turns over (degrees a tick), how far it was knocked aside when it hit something, how high it was
        /// thrown up by that, and how much whoever blocked it still leans into it.</summary>
        Vector3 along = Vector3.forward, slip;
        float spin, tossed, press;
        bool flew;
        /// <summary>Its middle, from the hand that holds it.</summary>
        const float Centre = 0.45f, SpinRate = 24f;

        readonly Rig rig;
        public Rig Model => rig;
        readonly MaterialPropertyBlock paint = new MaterialPropertyBlock();
        bool flaring;
        readonly Bone hipsBone, spineBone, chestBone, neckBone, faceBone, hiltBone, openBone;
        readonly Bone[] thighBones = new Bone[2], shinBones = new Bone[2], footBones = new Bone[2], upperBones = new Bone[2], foreBones = new Bone[2], gripBones = new Bone[2];
        readonly Cloth skirt, front, back, cape;
        readonly Limb[] limbs = new Limb[BladeLight.Limbs];
        Quaternion hipsTurn, leaning;

        public Transform Torso => torso;
        /// <summary>The leg in front, from the knee down.</summary>
        public Transform Shin => shins[now.Pose.Stance >= 0f ? 1 : 0];
        public Transform[] Shins => shins;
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

            var model = Rig.Load(parent, player == 0 ? "Dark" : "Light");
            rig = new Rig(parent, model);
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
            Pose rate = now.Pose - before.Pose;
            var rateBlade = Swing(before.Pose.Point, now.Pose.Point);
            before = now;
            Follow(Ground(f.Pos), frozen);
            now.Root = at - Room(sim);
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
            if (!frozen) shock = Mathf.MoveTowards(shock, 0f, 1f / 55f);
            now.Power = Mathf.MoveTowards(now.Power, Lit ? 1f : 0f, Lit ? 0.075f : 0.05f);
            if (frozen && (f.St == St.Hurt || f.St == St.Blocked || f.St == St.Shoved || f.St == St.Pulled || f.St == St.Lofted || f.Floored) && f.F == 0 || sim.Stop > 0 && f.St == St.Caught) // shaken by the blow
                now.Root += Ground(sim.Axis) * ((sim.Tick & 2) - 1) * (f.St == St.Blocked ? 0.004f : 0.006f) * sim.Stop;

            // Parried: the one who did it stays in their guard, so it only shows on the other.
            if (f.St == St.Guard && f.F <= f.Window && o.St == St.Stagger && o.F == 0 && sim.Stop > 0) beat = 0;
            else if (beat >= 0 && !frozen && ++beat > BeatTime || f.St != St.Guard && f.St != St.Ready) beat = -1;

            // Into another move, from however they were standing.
            int kind = f.St == St.Attack || f.St == St.Hurt ? f.Cut : f.St == St.Guard ? Threat(sim, f, o) : f.St == St.Blocked && !o.Forcing ? f.Cut : -1;
            int height = f.St == St.Guard || f.St == St.Blocked ? f.Level : 0;
            if (f.St == St.Blocked && st == St.Blocked && f.F > 0) { kind = variant; height = level; }
            bool same = (f.St == st || f.St == St.Blocked && st == St.Guard) && kind == variant && height == level;
            bool another = !same || f.F < lastF && !Loops(f.St);
            if (another) metAt = 0;
            another |= maimed;
            maimed = false;
            if (another)
            {
                since = 0;
                if (Mathf.Abs(now.Pose.Stance) > 0.15f) lead = Mathf.Sign(now.Pose.Stance);
            }
            st = f.St; variant = kind; level = height; lastF = f.F;
            goal = Maim(Target(sim, f, o, kind), f, frozen);
            if (another) Carry(rate, rateBlade);

            if (!frozen) { since++; clock += 1f / 60f; }
            float t = Mathf.Min(1f, since / Fade(f)), gap = 1f - Ease(t), run = Fade(f) * t * (1f - t) * (1f - t);
            now.Pose = goal + apart * gap + going * run;
            now.Pose.Legs.z = Mathf.Max(0f, now.Pose.Lift);
            var turn = apartBlade * gap + goingBlade * run;
            now.Pose = now.Pose.Aimed(Quaternion.AngleAxis(turn.magnitude, turn) * goal.Point);

            Walk(f, frozen);
            if (!frozen) now.Sink = Fresh ? Solve(now).Short : Mathf.Clamp(Mathf.Lerp(now.Sink, Solve(now).Short, 0.4f), now.Sink - 0.025f, now.Sink + 0.035f); // the legs give a little until it catches up
            still = frozen && held;
            held = frozen;
        }

        /// <summary>What is left of the last move goes into the next one.</summary>
        void Carry(in Pose rate, Vector3 rateBlade)
        {
            if (Fresh) { apart = going = default; apartBlade = goingBlade = Vector3.zero; return; }
            apart = now.Pose - goal;
            apart.Trunk.w -= Mathf.Round(apart.Trunk.w / 360f) * 360f; // full turns look the same
            apart.Legs.w -= Mathf.Round(apart.Legs.w / 360f) * 360f;
            apartBlade = Swing(goal.Point, now.Pose.Point);
            Vector4 Most(Vector4 v, float x, float y, float z, float w) => new Vector4(Mathf.Clamp(v.x, -x, x), Mathf.Clamp(v.y, -y, y), Mathf.Clamp(v.z, -z, z), Mathf.Clamp(v.w, -w, w));
            going = new Pose
            {
                Hilt = Most(rate.Hilt, 0.06f, 0.06f, 0.06f, 5f), Blade = Most(rate.Blade, 0f, 0f, 0f, 3f), Hand = Most(rate.Hand, 0.06f, 0.06f, 0.06f, 0.1f),
                Trunk = Most(rate.Trunk, 0.02f, 0.02f, 1.5f, 4f), Legs = Most(rate.Legs, 0.03f, 0.03f, 0f, 3f),
            };
            goingBlade = Vector3.ClampMagnitude(rateBlade, 15f);
        }

        /// <summary>From here on as if they had stood like this all along: after the blades have been put together.</summary>
        void Rest()
        {
            Carry(default, Vector3.zero);
            since = 0;
        }

        /// <summary>The turn from one direction to another: round which way, as long as it has degrees.</summary>
        static Vector3 Swing(Vector3 a, Vector3 b)
        {
            var round = Vector3.Cross(a, b);
            return round.sqrMagnitude > 1e-10f ? round.normalized * Vector3.Angle(a, b) : Vector3.zero;
        }

        /// <summary>Moves the body after where the rules have it.</summary>
        void Follow(Vector3 to, bool frozen)
        {
            if (Fresh || (to - ruled).sqrMagnitude > 0.25f) { at = ruled = to; pace = bob = Vector3.zero; sway = swaying = Vector2.zero; return; }
            if (frozen) { pace *= 0.8f; return; } // whatever stopped them took the speed out of it
            const float quick = 0.3f;
            pace += (to - ruled - pace) * (2f * quick) + (to - at) * (quick * quick);
            at += pace;
            ruled = to;
            var along = Quaternion.Euler(0f, -now.Yaw, 0f) * pace * 60f;
            swaying += (new Vector2(along.x, along.z) - sway) * 0.075f - swaying * 0.3f;
            sway += swaying;
        }

        /// <summary>Everything that follows from how they stand. After Meet.</summary>
        void Settle()
        {
            if (Fresh)
            {
                before = now;
                skirt.Reset(); front.Reset(); back?.Reset(); cape?.Reset();
            }
            if (still) return;
            var b = Solve(now);
            var edge = Blade(now, b);
            Speed = Fresh ? 0f : (edge.High - Past[0].High).magnitude * 60f;
            edge.Fast = Mathf.Clamp01((Speed - 5f) / 12f);
            for (int i = Past.Length - 1; i > 0; i--) Past[i] = Fresh ? edge : Past[i - 1];
            Past[0] = edge;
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

        /// <summary>Which cut to hold the guard against, or -1. One that gets past it is only met by a guard that comes just in time.</summary>
        static int Threat(Sim sim, Fighter f, Fighter o) => o.St == St.Toss && o.Aloft != 2 && o.F > 7 && o.F < Sim.TossAt + Sim.TossTime ? (int)Cut.Throw : o.St == St.Attack && (Sim.Covers(f.Level, o.Cut) || f.F <= f.Window) && o.F <= o.Move.Startup + o.Move.Active && sim.Gap < 3.4f ? o.Cut : -1;

        const int BeatTime = 32;
        /// <summary>Once blades have met they press on each other this long, then come apart.</summary>
        const float Press = 2f;

        /// <summary>A push that comes and goes: 0, 1 at the first tick in, and out again.</summary>
        static float Jolt(float t) => t <= 0f ? 0f : t * Mathf.Exp(1f - t);

        /// <summary>Ticks it takes to get into each kind of move.</summary>
        static float Fade(Fighter f)
        {
            switch (f.St)
            {
                case St.Attack: return f.Cut == (int)Cut.Backhand || f.Cut == (int)Cut.Spin ? 6f : 8f;
                case St.Guard: return 9f;
                case St.Recoil: return 7f;
                case St.Blocked: case St.Hurt: case St.Shoved: case St.Pulled: case St.Lofted: case St.Tripped: return 4.5f;
                case St.Dodge: case St.Down: case St.Push: case St.Pull: case St.Lift: case St.Slam: case St.Stagger: return 6f;
                case St.Reach: case St.Toss: return 7f;
                case St.Lock: return 7f;
                case St.Unleash: return 7f;
                case St.Finish: return 2f;
                case St.Caught: return 3.5f;
                case St.Won: return 20f;
                default: return 16f;
            }
        }

        Pose Target(Sim sim, Fighter f, Fighter o, int kind)
        {
            Pose p;
            switch (f.St)
            {
                case St.Attack:
                    var track = Poses.Of(f.Cut);
                    if (f.Met != 2) { p = track.Whip(f.F - 0.2f * f.Slow); break; } // with the wrong hand, every fifth frame is skipped
                    // Stopped by the other blade: leans on it, and is thrown back.
                    if (metAt == 0) metAt = f.F;
                    float off = Mathf.Max(0f, f.F - metAt - 1f) / 2.6f;
                    p = Pose.Mix(Poses.Struck(f.Cut), Poses.Rebound(f.Cut), 1f - (1f + off) * Mathf.Exp(-off));
                    var rest = Poses.Ready[0];
                    rest.Trunk.w = Mathf.Round(p.Spin / 360f) * 360f; rest.Legs.w = Mathf.Round(p.Tip / 360f) * 360f;
                    p = Pose.Mix(p, rest, Ease((f.F - metAt - 10f) / Mathf.Max(6f, f.Move.Total - metAt - 10f)));
                    break;
                case St.Guard: p = Braced(kind); break;
                case St.Blocked:
                    // The blow goes through the arms into the knees, and they shove back.
                    p = Braced(kind);
                    float hard = kind < 0 ? 1.3f : Move.All[kind].Heavy ? 1.6f : kind == (int)Cut.Spin || kind == (int)Cut.Lunge ? 1.25f : 1f;
                    float give = Jolt(f.F / 3.5f) * hard, back = Jolt((f.F - 6f) / 4f) * hard;
                    p = p.Moved(new Vector3(0f, 0.02f * back - 0.04f * give, 0.06f * back - 0.11f * give));
                    p.Blade.w += 5f * back - 9f * give; p.Trunk.y += 0.03f * back - 0.06f * give; p.Trunk.x += 0.055f * give;
                    break;
                case St.Recoil: p = Poses.Recoil.At(f.F * Poses.Recoil.Length / (float)f.Dur); break;
                case St.Hurt:
                    var hurt = Poses.Hurt[Mathf.Min(f.Cut, 2)];
                    p = hurt.At(f.F * hurt.Length / (float)f.Dur);
                    float reel = Jolt(f.F / 4f); // knocked back at first
                    p.Blade.w -= 7f * reel; p.Trunk.y -= 0.04f * reel; p.Trunk.x += 0.03f * reel; p.Hilt.w += (f.Cut == (int)Cut.Backhand ? -8f : 8f) * reel;
                    break;
                case St.Stagger: p = Poses.Stagger.At(f.F * Poses.Stagger.Length / (float)f.Dur); break;
                case St.Dodge:
                    p = Poses.Dodge.At(f.F);
                    p.Trunk.z += sway.x * 2.3f; p.Blade.w += sway.y * 1.8f;
                    break;
                case St.Reach:
                    p = Poses.Reach;
                    p.Hand += new Vector4(Mathf.Sin(clock * 31f), Mathf.Sin(clock * 37f + 1f), 0f, 0f) * 0.004f; // straining
                    break;
                case St.Toss:
                    p = Poses.Toss.At(f.F);
                    if (f.Aloft == 2) p = Pose.Mix(p, Poses.Catching, Ease(1f - ((f.Blade - f.Pos).magnitude - 0.6f) / 2f));
                    else if (f.F > Sim.TossAt && f.Aloft == 0) p = Pose.Mix(Poses.Catching, Poses.Regripped, f.Dur == 0 ? 0f : Ease(1f - (f.Dur - f.F) / (float)Sim.CatchTime));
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
                    p.Blade.w += sway.y * 2f; p.Trunk.z += sway.x * 1.8f;
                    break;
            }
            if (beat >= 0) // the other blade beaten aside
            {
                var after = Poses.Beat(f.Cut).At(beat);
                after.Legs.x *= lead;
                p = Pose.Mix(after, p, Ease((beat - 18f) / (BeatTime - 18f)));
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

        /// <summary>Something was cut off. shown: right now, so they reel from it.</summary>
        public void Lose(int lost, bool shown)
        {
            if (lost == Lost) return;
            if (!shown) shock = 0f;
            else if ((lost & ~Lost & Part.Arms) != 0) shock = 1f;
            Lost = lost;
            maimed = true;
            longAgo = !shown;
        }

        /// <summary>
        /// The same with what they have left. A stump hangs by itself (see Place), one hand does the work of two, and without
        /// a shin they are down on that knee.
        /// </summary>
        Pose Maim(Pose p, Fighter f, bool frozen)
        {
            float down = 0f, step = Fresh || longAgo ? 1f : frozen ? 0f : 0.1f;
            longAgo = false;
            if ((Lost & Part.Legs) != 0 && f.St != St.Finish && f.St != St.Caught && f.St != St.Unleash)
                down = f.St == St.Down ? 1f - f.F / 14f : f.St == St.Tripped ? (f.F - f.Dur * 0.62f) / (f.Dur * 0.3f) : 1f;
            now.Knee = Mathf.MoveTowards(now.Knee, Mathf.Clamp01(down), step);
            now.Limp0 = Mathf.MoveTowards(now.Limp0, NoLeft ? 1f : 0f, step * 1.5f);
            now.Limp1 = Mathf.MoveTowards(now.Limp1, NoRight ? 1f : 0f, step * 1.5f);
            if (Lost == 0) return p;
            if (NoLeft || NoRight)
            {
                // The Force comes out of the hand that is left, saber and all.
                bool gesture = NoRight ? f.St == St.Reach || f.St == St.Push || f.St == St.Pull || f.St == St.Lift || f.St == St.Slam || f.St == St.Finish : f.St == St.Finish;
                if (gesture)
                {
                    float off = p.Off, side = NoRight ? 1f : -1f;
                    p.Hilt = new Vector4(Mathf.Lerp(p.Hilt.x, p.Hand.x * side, off), Mathf.Lerp(p.Hilt.y, p.Hand.y, off), Mathf.Lerp(p.Hilt.z, p.Hand.z, off), p.Hilt.w);
                }
                else if (NoRight) { p.Hilt.x -= 0.17f; p.Hilt.z += 0.03f; if (level < 0) p.Hilt.y -= 0.08f; } // or the point would go into the floor
                p.Hand.w = NoRight ? 0f : 1f;
            }
            if (now.Knee > 0f)
            {
                float on = Ease(now.Knee), low = (level < 0 ? 0.5f - p.Drop : 0.43f - Mathf.Min(p.Drop, 0.12f)) * on; // a low guard is down there already
                p.Trunk.x += low; p.Hilt.y -= low; p.Hand.y -= low;
                p.Legs.x = Mathf.Lerp(p.Legs.x, Without(1) ? -0.62f : 0.62f, on);
            }
            p.Trunk.z += shock * (NoRight ? 9f : -9f); p.Blade.w += shock * 12f;
            p.Trunk.x += shock * 0.05f; p.Hilt.y -= shock * 0.05f;
            return p;
        }

        /// <summary>A guard, with whichever foot in front already is, leaning along as they move.</summary>
        Pose Braced(int against)
        {
            var p = Poses.Guard(against, level);
            p.Legs.x *= lead;
            p.Blade.w += sway.y * 1.2f; p.Trunk.z += sway.x * 1.4f;
            return p;
        }

        /// <summary>Puts the blades together where they meet, or are about to. After both have had their Tick.</summary>
        public static void Meet(Sim sim, Duelist[] d)
        {
            Fighter a = sim.P[0], b = sim.P[1];
            if (sim.Locked || a.St == St.Recoil && b.St == St.Recoil && a.F == 0 && !a.Forcing && sim.SinceClash == 0)
            {
                // Both of them cutting: halfway, above their hands.
                bool first = a.F == 0 && sim.Stop > 0;
                var x = (Flat(d[0].now.Root) + Flat(d[1].now.Root)) * 0.5f + Vector3.up * 1.64f;
                foreach (var one in d)
                {
                    if (first) one.Lean(Poses.Struck(sim.P[one.Player].Cut), 1f);
                    one.Aim(x, 1f);
                    if (first) one.Rest();
                    one.bind = 0f;
                }
            }
            else
            {
                d[0].Strike(sim, d[1]);
                d[1].Strike(sim, d[0]);
            }
            d[0].Soar(sim, d[1]);
            d[1].Soar(sim, d[0]);
            foreach (var one in d) one.Settle();
        }

        static Vector3 Flat(Vector3 p) => new Vector3(p.x, 0f, p.z);

        /// <summary>A cut at a guard. It slows down against it, and the blades cross out in front of the other one.</summary>
        void Strike(Sim sim, Duelist rival)
        {
            Fighter f = sim.P[Player], o = sim.P[1 - Player];
            var m = f.Move;
            int cut = f.Cut;
            float want = 0f;
            bool now_ = false, over = false;
            if (f.Aloft != 0) { bind = 0f; return; } // see Soar
            if (f.St == St.Attack && f.Met == 0)
            {
                // Will they be ready for it? Held at the wrong height, a guard only stops it if it is just in time.
                int left = m.Startup + 1 - f.F;
                bool ready = o.Guarding && (Sim.Covers(o.Level, cut) || o.St == St.Guard && o.F + left <= o.Window);
                if (ready && left >= 0 && sim.Gap < m.Reach + 0.1f && Vector2.Angle(o.Face, f.Pos - o.Pos) < 85f) want = Ease((7f - left) / 7f);
            }
            else if (f.Met == 2 && (f.St == St.Attack || f.St == St.Unleash) && (o.St == St.Blocked || o.St == St.Stagger && o.F == 0))
            {
                cut = o.Cut;
                want = 1f - Ease((o.F - Press) / 6f);
                now_ = o.F == 0; over = o.St == St.Stagger;
            }
            else if (rival.beat == 0 && f.St == St.Stagger) { cut = o.Cut; want = 1f; now_ = over = true; }

            bind = now_ ? want : Mathf.MoveTowards(bind, want, 0.22f);
            if (bind <= 0f) return;
            Vector3 from = Flat(now.Root), way = Flat(rival.now.Root) - from;
            float gap = way.magnitude;
            way = gap > 0.01f ? way / gap : Quaternion.Euler(0f, now.Yaw, 0f) * Vector3.forward;
            var spot = Poses.Spot(cut, rival.level);
            var x = from + way * Mathf.Max(0.55f, gap - 0.62f) + Vector3.Cross(Vector3.up, way) * spot.x + Vector3.up * spot.y;
            if (f.Met != 2 || now_) Lean(Poses.Struck(cut), bind);
            Aim(x, bind);
            rival.Aim(x, bind);
            if (over) { Rest(); rival.Rest(); } // on to something else from here
        }

        /// <summary>Which way a thrown blade points once it has turned over so far. It rolls along like a wheel, a little on its side.</summary>
        Vector3 Wheel(float turned)
        {
            var side = Vector3.Cross(Vector3.up, along);
            float a = turned * Mathf.Deg2Rad;
            return (Vector3.up + side * 0.3f).normalized * Mathf.Cos(a) + along * Mathf.Sin(a);
        }

        /// <summary>How far the blade in their hand has turned over, seen the same way.</summary>
        float InHand(in Body b) { var way = b.Turn * b.Way; return Mathf.Atan2(Vector3.Dot(way, along), way.y) * Mathf.Rad2Deg; }

        /// <summary>A thrown blade: out of the hand, turning over as it goes, off the other one's guard, and back. The rules only know where its middle is over the floor.</summary>
        void Soar(Sim sim, Duelist rival)
        {
            Fighter f = sim.P[Player], o = sim.P[1 - Player];
            bool frozen = sim.Still(Player), blocked = o.St == St.Blocked && o.Cut == (int)Cut.Throw;
            // Whoever blocked it gives a little.
            Vector3 room = Room(sim), way = Flat(rival.now.Root - now.Root).normalized, meet = Flat(rival.now.Root) - way * 0.62f + Vector3.up * Poses.Spot((int)Cut.Throw, rival.level).y;
            float want = blocked ? 1f - Ease((o.F - 1f) / 7f) : 0f;
            press = blocked && o.F == 0 ? 1f : Mathf.MoveTowards(press, want, 0.2f);
            if (press > 0f && f.Aloft != 1) rival.Aim(meet, press);

            if (f.Aloft == 0)
            {
                if (NoLeft && NoRight) { if (!frozen) Let(f); return; }
                flew = false;
                if (frozen) return;
                now.Gone = Fresh ? 0f : Mathf.MoveTowards(now.Gone, 0f, 0.2f);
                if (now.Gone > 0f) Regrip(Solve(now), 0.5f);
                return;
            }
            var b = Solve(now);
            Vector3 hand = b.World(b.Grip + b.Way * Centre), blade = Ground(f.Blade) - room;
            if (!flew)
            {
                flew = true;
                along = Ground(f.Line);
                now.Whirl = before.Whirl = InHand(b);
                now.Fly = before.Fly = hand;
                now.Gone = before.Gone = 0f;
                slip = hand - blade; slip.y = 0f;
                spin = SpinRate; tossed = 0f;
            }
            var owner = Flat(now.Root);
            Vector3 past = Flat(rival.now.Root) - blade, home = owner - blade;
            if (f.Aloft == 2 && f.Flown == 0 && sim.Stop > 0) // off something, this very moment
            {
                bool parried = rival.beat == 0, both = o.St == St.Toss && o.Aloft == 2 && o.Flown == 0, held = blocked || parried || both || o.St == St.Stagger;
                const float lean = 52f;
                if (both) meet = (Ground(f.Blade + o.Blade) * 0.5f) - room + Vector3.up * 1.5f; // the other one's, thrown at the same time
                now.Whirl += Mathf.DeltaAngle(now.Whirl, lean);
                if (held)
                {
                    var middle = meet - Wheel(lean) * 0.28f;
                    slip = middle - blade; slip.y = 0f;
                    now.Fly = middle;
                    if (!blocked && !both) { rival.Aim(meet, 1f); rival.Rest(); }
                }
                now.Gone = 1f;
                spin = held ? -SpinRate * 1.15f : SpinRate;
                tossed = parried ? 0.75f : held ? 0.35f : 0.1f;
                return;
            }
            if (frozen) return;

            // So that it comes down on whoever is in the way, and fits into the hand.
            float ahead = Vector3.Dot(past, along);
            spin = Mathf.MoveTowards(spin, Mathf.Sign(spin) * SpinRate, 4f);
            if (f.Aloft == 1 && ahead > Sim.TossReach) Fit((ahead - Sim.TossReach) * 60f / Sim.TossSpeed(f.Flown), 52f);
            else if (f.Aloft == 2) Fit((home.magnitude - 0.5f) * 60f / Mathf.Min(18f, 6f + 0.7f * f.Flown), InHand(b));
            void Fit(float left, float at)
            {
                if (left < 1f || left > 12f) return;
                float usual = spin * left, turn = usual + Mathf.DeltaAngle(now.Whirl + usual, at), once = 360f * Mathf.Sign(spin);
                if (turn * once < 16f * left * 360f && Mathf.Abs(turn + once) < 60f * left) turn += once; // rather once more round than hardly at all
                spin = turn / left;
            }
            now.Whirl += spin;
            now.Gone = Mathf.MoveTowards(now.Gone, 1f, 0.34f);
            slip *= 0.8f; tossed *= 0.93f;

            // Over the head of whoever it went past, and down into the hand.
            bool beyond = Vector3.Dot(past, home) > 0f && Vector3.Cross(past, home.normalized).magnitude < 1.1f && !o.Floored;
            float near = f.Aloft == 2 ? Ease(1f - (home.magnitude - 0.5f) / 1.4f) : 0f, high = Mathf.Lerp(now.Fly.y, (beyond ? 2.55f : 1.34f) + tossed, 0.2f);
            now.Fly = Vector3.Lerp(blade + slip + Vector3.up * high, hand, near);
        }

        /// <summary>Nobody holds it any more: the hilt drops, tips over and lies there.</summary>
        void Let(Fighter f)
        {
            if (Fresh || !flew)
            {
                var b = Solve(now);
                along = Ground(f.Face);
                now.Whirl = before.Whirl = InHand(b);
                now.Fly = before.Fly = b.World(b.Grip + b.Way * Centre);
                now.Gone = before.Gone = 1f;
                flew = true; tossed = 0f; spin = 0f;
            }
            const float floor = 0.03f;
            float flat = Mathf.DeltaAngle(now.Whirl, 90f), fallen = 1f - Mathf.Clamp01((now.Fly.y - floor) / 0.9f);
            tossed += 9.8f / 3600f;
            now.Fly.y = Mathf.Max(floor, now.Fly.y - tossed);
            if (Fresh) now.Fly.y = floor;
            now.Whirl += flat * (Fresh ? 1f : 0.03f + 0.25f * fallen);
        }

        /// <summary>The last of the way into the hand.</summary>
        void Regrip(in Body b, float quick)
        {
            now.Fly = Vector3.Lerp(now.Fly, b.World(b.Grip + b.Way * Centre), quick);
            now.Whirl += Mathf.DeltaAngle(now.Whirl, InHand(b)) * quick;
        }

        /// <summary>Some of the way into another pose.</summary>
        void Lean(Pose to, float weight)
        {
            to.Trunk.w += Mathf.Round((now.Pose.Spin - to.Spin) / 360f) * 360f;
            to.Legs.w += Mathf.Round((now.Pose.Tip - to.Tip) / 360f) * 360f;
            now.Pose = Pose.Mix(now.Pose, to, weight);
        }

        /// <summary>Turns the blade so that it passes through a point.</summary>
        void Aim(Vector3 point, float weight)
        {
            for (int i = 0; i < 2; i++) // the hands may give a little as it turns
            {
                var b = Solve(now);
                var way = Quaternion.Inverse(b.Turn) * (point - b.World(b.Grip));
                if (way.magnitude < 0.12f) return;
                now.Pose = now.Pose.Aimed(Vector3.Slerp(b.Way, way.normalized, weight));
                if (weight < 1f) return;
            }
        }

        // ---------------------------------------------------------------- feet

        /// <summary>Feet stay where they are put until the body has moved on too far, then step after it, one at a time.</summary>
        void Walk(Fighter f, bool frozen)
        {
            var p = now.Pose;
            var turn = Quaternion.Euler(0f, now.Yaw + p.Spin, 0f);
            var speed = pace * 60f;
            bool slides = f.St == St.Blocked && f.F <= 9; // shoved back over the floor with both feet down
            float down = 0f;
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
                if (slides)
                {
                    foot.At += Flat(now.Root - before.Root) * 0.9f;
                    foot.At.y = Mathf.Lerp(foot.At.y, 0f, 0.5f);
                    foot.T = 1f; foot.Heel = Mathf.Lerp(foot.Heel, rear ? 22f : 0f, 0.3f);
                    continue;
                }
                var other = this.foot[1 - s];
                if (!foot.Stepping)
                {
                    float off = (foot.At - spot).magnitude + Mathf.Abs(Mathf.DeltaAngle(foot.Toes, toes)) * 0.0035f, need = speed.magnitude > 0.5f ? 0.13f : 0.075f;
                    float offOther = (other.At - (now.Root + turn * new Vector3(-side * 0.135f, 0f, -ahead + p.Fore * 0.3f))).magnitude;
                    if (off > need && (!other.Stepping || other.T > 0.75f) && (off >= offOther || other.Stepping) || off > 0.45f)
                    {
                        foot.T = 0f; foot.From = foot.At; foot.Turned = foot.Toes; foot.Go = speed;
                        foot.Frames = Mathf.Clamp(12f - speed.magnitude * 1.1f, 5f, 12f);
                    }
                }
                if (foot.Stepping)
                {
                    foot.T = Mathf.Min(1f, foot.T + 1f / foot.Frames);
                    foot.Go = Vector3.Lerp(foot.Go, speed, 0.25f); // not thrown back when a blow stops them in the middle of a step
                    var to = spot + foot.Go * ((1f - foot.T) * foot.Frames / 60f + 0.05f);
                    foot.At = Vector3.Lerp(foot.From, to, Ease(foot.T));
                    foot.At.y = Mathf.Sin(foot.T * Mathf.PI) * Mathf.Min(0.1f, 0.03f + 0.12f * (to - foot.From).magnitude);
                    foot.Toes = Mathf.LerpAngle(foot.Turned, toes, Ease(foot.T));
                    foot.Heel = 26f * Mathf.Sin(foot.T * Mathf.PI) * (1f - foot.T);
                    down -= side * Mathf.Sin(foot.T * Mathf.PI);
                }
                else
                {
                    foot.At.y = 0f;
                    foot.Heel = Mathf.Lerp(foot.Heel, rear ? Mathf.Clamp(Mathf.Abs(p.Stance) * 40f - 14f, 0f, 30f) : 0f, 0.3f);
                }
            }
            // Their weight goes over the foot that stays down, and dips on the way.
            if (!frozen) bob = Vector3.Lerp(bob, loose ? Vector3.zero : turn * new Vector3(0.028f * down, 0f, 0f) + Vector3.down * (0.022f * Mathf.Abs(down)), 0.25f);
            now.Root += bob;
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
            float loose = Loose(p), lowered = 0f, knee = Ease(s.Knee);
            for (int k = 0; k < 2; k++)
            {
                float side = k == 0 ? -1f : 1f, toes = (k == 0 ? s.Toes0 : s.Toes1) * Mathf.Deg2Rad, heel = (k == 0 ? s.Heel0 : s.Heel1) * Mathf.Deg2Rad;
                Vector3 ankle = Vector3.zero, hanging = ankle;
                if (loose > 0f)
                {
                    var straight = new Vector3(side * 0.13f, Figure.Ankle, side * p.Stance * 0.5f);
                    hanging = Vector3.Lerp(straight, hips + new Vector3(side * 0.13f, -0.5f, 0.12f + side * 0.12f), p.Tuck);
                }
                if (loose < 1f)
                {
                    ankle = k == 0 ? s.Foot0 : s.Foot1;
                    ankle += new Vector3(Mathf.Sin(toes), 0f, Mathf.Cos(toes)) * (0.13f * (1f - Mathf.Cos(heel))) + Vector3.up * (Figure.Ankle + 0.13f * Mathf.Sin(heel));
                    ankle = back * (ankle - b.At);
                    var joint = hips + new Vector3(side * Figure.HipHalf, 0f, 0f);
                    float far = new Vector2(ankle.x - joint.x, ankle.z - joint.z).magnitude;
                    float high = ankle.y + Mathf.Sqrt(Mathf.Max(0.09f, Leg * Leg - far * far));
                    if (!Without(k) || knee < 0.5f) lowered = Mathf.Max(lowered, (hips.y - high) * (1f - loose));
                }
                ankle = Vector3.Lerp(ankle, hanging, loose);
                if (Without(k)) ankle = Vector3.Lerp(ankle, new Vector3(side * 0.15f, 0.13f, hips.z - 0.41f), knee * (1f - loose)); // the stump is on the floor, whatever is no longer there behind it
                if (k == 0) b.Ankle0 = ankle; else b.Ankle1 = ankle;
            }
            b.Short = lowered;
            hips.y -= s.Sink;
            b.Hips = hips;
            var lean = Quaternion.Euler(p.Lean, 0f, -p.Side);
            b.Trunk = lean * Quaternion.Euler(0f, p.Twist, 0f);
            b.Neck = hips + lean * new Vector3(0f, Spine, 0f);
            b.Shoulder0 = b.Neck + b.Trunk * new Vector3(-Figure.ShoulderHalf, Figure.ShoulderHeight - Figure.NeckHeight, 0f);
            b.Shoulder1 = b.Neck + b.Trunk * new Vector3(Figure.ShoulderHalf, Figure.ShoulderHeight - Figure.NeckHeight, 0f);

            // The hilt stays within reach of whoever holds it.
            b.Way = p.Point;
            b.Grip = p.Grip + Vector3.down * s.Sink;
            for (int k = 0; k < 4; k++)
            {
                Pull(ref b.Grip, b.Shoulder1, b.Way * HandRight, NoRight ? 0f : 1f);
                Pull(ref b.Grip, b.Shoulder0, b.Way * HandLeft, NoLeft ? 0f : 1f - p.Off);
            }
            return b;
        }

        /// <summary>How much the legs are off the floor: 0 = standing on it, 1 = hanging from the hips.</summary>
        static float Loose(in Pose p) => Ease(Mathf.Max((p.Lift - 0.01f) / 0.09f, (Mathf.Abs(Mathf.DeltaAngle(p.Tip, 0f)) - 2f) / 12f));

        static void Pull(ref Vector3 grip, Vector3 shoulder, Vector3 hand, float weight)
        {
            var d = grip + hand - shoulder;
            float far = d.magnitude;
            if (far > Reach) grip -= d * ((far - Reach) / far * weight);
        }

        Edge Blade(in Shot s, in Body b)
        {
            Hilt(s, b, out var grip, out var way);
            var low = grip + way * Emitter;
            return new Edge { Low = low, High = low + way * (BladeLength * s.Power) };
        }

        /// <summary>Where the hilt is and which way the blade points, in the hand or out of it.</summary>
        void Hilt(in Shot s, in Body b, out Vector3 grip, out Vector3 way)
        {
            grip = b.World(b.Grip); way = b.Turn * b.Way;
            if (s.Gone <= 0f) return;
            float out_ = Ease(s.Gone);
            var middle = Vector3.Lerp(grip + way * Centre, s.Fly, out_);
            way = Vector3.Slerp(way, Wheel(s.Whirl), out_).normalized;
            grip = middle - way * Centre;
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
            s.Sink = Mathf.Lerp(before.Sink, now.Sink, t);
            s.Knee = Mathf.Lerp(before.Knee, now.Knee, t); s.Limp0 = Mathf.Lerp(before.Limp0, now.Limp0, t); s.Limp1 = Mathf.Lerp(before.Limp1, now.Limp1, t);
            s.Fly = Vector3.Lerp(before.Fly, now.Fly, t); s.Whirl = Mathf.Lerp(before.Whirl, now.Whirl, t); s.Gone = Mathf.Lerp(before.Gone, now.Gone, t);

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
            rig.Show("Grip_L", !open && !NoLeft);
            rig.Show("Open_L", open && !NoLeft);
            rig.Show("Grip_R", !NoRight);
            rig.Show("Face", (Lost & Part.Head) == 0);
            skirt.Draw(hips, turn, t);
            front.Draw(hips, turn, t);
            back?.Draw(hips, turn, t);
            cape?.Draw(Chest(), torso.rotation, t);

            var edge = Blade(s, b);
            Low = edge.Low; High = edge.High; Power = s.Power;
        }

        /// <summary>Lights up the whole figure, most of all its outline: for whoever was just struck. strength: 0 is off.</summary>
        public void Flare(Color c, float strength)
        {
            bool on = strength > 0.01f;
            if (!on && !flaring) return;
            flaring = on;
            paint.SetVector("_Burn", new Vector4(c.r, c.g, c.b, on ? strength : 0f));
            Coat();
        }

        /// <summary>Numbers for the shader that go for the whole figure. Coat puts them on.</summary>
        public MaterialPropertyBlock Paint => paint;
        public void Coat() { foreach (var r in rig.Drawn) r.SetPropertyBlock(paint); }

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
                if (Without(s)) limbs[10 + s].B = Vector3.Lerp(knee, feet[s].position, 0.24f); // what is gone throws no shadow and holds up no cloth
                if ((Lost & (Part.LeftArm << s)) == 0) continue;
                limbs[1 + s].B = Vector3.Lerp(uppers[s].position, elbow, 0.76f);
                limbs[3 + s] = limbs[1 + s];
            }
            if ((Lost & Part.Head) != 0) limbs[0] = new Limb(neck - up * 0.06f, neck, 0.06f, 0.06f);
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
            Arm(1, b, b.Grip + b.Way * HandRight, held, s.Limp1);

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
            Arm(0, b, spot, hold, s.Limp0);
            PalmAt = b.World(NoLeft ? b.Grip + b.Way * HandRight : spot);

            hilt.localPosition = b.Grip;
            hilt.localRotation = Quaternion.LookRotation(perp, b.Way);
            if (s.Gone <= 0f) return;
            Hilt(s, b, out var at, out var way);
            hilt.SetPositionAndRotation(at, Quaternion.LookRotation(Vector3.Cross(way, Vector3.Cross(Vector3.up, along)), way));
        }

        /// <summary>Where the hand would be on an arm that is only half there: down along the body, or thrown up and shaking when it has just gone.</summary>
        Vector3 Stump(float side, Vector3 shoulder, Quaternion trunk) =>
            shoulder + trunk * Vector3.Lerp(new Vector3(side * 0.2f, -0.5f, 0.06f + 0.03f * Mathf.Sin(clock * 3.1f)), new Vector3(side * 0.42f, -0.1f + 0.07f * Mathf.Sin(clock * 34f), 0.36f), shock);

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

        /// <summary>limp: how much it hangs by itself instead (0..1), because there is no hand any more.</summary>
        void Arm(int s, in Body b, Vector3 palm, Quaternion hold, float limp)
        {
            float side = s == 0 ? -1f : 1f;
            var shoulder = s == 0 ? b.Shoulder0 : b.Shoulder1;
            var elbow = new Vector3(side * 0.75f, -0.8f, -0.3f);
            if (limp > 0f)
            {
                limp = Ease(limp);
                palm = Vector3.Lerp(palm, Stump(side, shoulder, b.Trunk), limp);
                hold = Quaternion.Slerp(hold, b.Trunk, limp);
                elbow = Vector3.Lerp(elbow, new Vector3(side * 0.75f, -0.2f, -0.9f), limp);
            }
            hands[s].localRotation = hold;
            hands[s].localPosition = palm - hold * new Vector3(FigureArt.Palm.x * side, FigureArt.Palm.y, FigureArt.Palm.z);
            Figure.Bend(uppers[s], forearms[s], shoulder, hands[s].localPosition, b.Trunk * elbow, Figure.UpperArmLength, Figure.ForearmLength, -1f);
            var down = hands[s].localPosition - forearms[s].localPosition;
            forearms[s].localRotation = Figure.Hang(down, forearms[s].localRotation * Vector3.forward * 0.6f + hold * Vector3.forward);
        }

        void Legs(int s, in Body b, Quaternion hipTurn, Vector3 ankle, float toes, float heel, in Shot shot)
        {
            float side = s == 0 ? -1f : 1f;
            var turn = Quaternion.Slerp(Quaternion.Inverse(b.Turn) * Quaternion.Euler(heel, toes, 0f), Quaternion.Euler(18f, side * 8f, 0f), Loose(shot.Pose));
            var front = turn * Vector3.forward;
            var knee = new Vector3(front.x * 0.8f + side * 0.12f, 0f, Mathf.Max(0.25f, front.z) + 0.35f);
            Figure.Bend(thighs[s], shins[s], b.Hips + hipTurn * new Vector3(side * Figure.HipHalf, 0f, 0f), ankle, knee, Figure.ThighLength, Figure.ShinLength, 1f);
            feet[s].localPosition = ankle;
            feet[s].localRotation = turn;
        }
    }
}
