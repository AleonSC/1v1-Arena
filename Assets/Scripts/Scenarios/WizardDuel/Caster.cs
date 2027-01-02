using Saber;
using UnityEngine;
using Cloth = Saber.Cloth;
using Pose = Saber.Pose;

namespace Wizardry
{
    /// <summary>
    /// One wizard to look at, built like Saber Duel's Duelist: Tick works out how they stand 60 times a second, along with
    /// the rules, and Draw puts the model there in between two ticks. Everything hangs from where the wand hand goes.
    /// </summary>
    public class Caster
    {
        /// <summary>From the hand to the end of the wand. As in Art/WizardDuel/wizards.py.</summary>
        public const float Wand = 0.4f;
        const float Reach = 0.6f, Leg = 0.868f, Spine = Figure.NeckHeight - Figure.HipHeight;

        /// <summary>One moment. Feet: where the soles are in the world, x and z turned by Toes, heels raised by so many degrees.</summary>
        struct Shot
        {
            public Pose Pose;
            public Vector3 Root, Foot0, Foot1, Look;
            public float Yaw, Toes0, Toes1, Heel0, Heel1, Gone;
        }

        /// <summary>The same, worked out: places seen from the body, which has a place of its own.</summary>
        struct Body
        {
            public Vector3 At, Hips, Neck, Shoulder0, Shoulder1, Grip, Way, Ankle0, Ankle1;
            public Quaternion Turn, Trunk;
            public Vector3 World(Vector3 p) => At + Turn * p;
        }

        class Foot { public Vector3 At, From; public float Toes, Turned, T = 1f, Frames = 8f, Heel; public bool Stepping => T < 1f; }

        enum Doing { Standing, Casting, Locked, Frozen, Reeling, Fallen, Won }

        public readonly int Player;
        /// <summary>The end of the wand as last drawn, and the way it points.</summary>
        public Vector3 Tip { get; private set; }
        public Vector3 Way { get; private set; }
        public Vector3 Palm { get; private set; }
        public Vector3 Eyes { get; private set; }
        public Transform Torso => torso;
        public Limb[] Limbs => limbs;
        /// <summary>Somewhere else all of a sudden, or only just made: no gliding there.</summary>
        public bool Fresh = true;

        readonly Transform body, torso, head, hilt;
        readonly Transform[] thighs = new Transform[2], shins = new Transform[2], feet = new Transform[2], uppers = new Transform[2], forearms = new Transform[2], hands = new Transform[2];
        readonly Foot[] foot = { new Foot(), new Foot() };
        readonly Rig rig;
        readonly Renderer[] skins;
        readonly MaterialPropertyBlock paint = new MaterialPropertyBlock();
        readonly Bone hipsBone, spineBone, chestBone, neckBone, faceBone, wandBone, gripBone, openBone;
        readonly Bone[] thighBones = new Bone[2], shinBones = new Bone[2], footBones = new Bone[2], upperBones = new Bone[2], foreBones = new Bone[2];
        readonly Cloth skirt, front, cape, hat, beard;
        readonly Limb[] limbs = new Limb[BladeLight.Limbs];
        Shot before, now;
        Pose from;
        Doing doing;
        int what = -9, since, running, fallen, crouch;
        float clock, stride, jolt;
        bool aloft;
        Quaternion hipsTurn, leaning;

        public Caster(Transform parent, int player)
        {
            Player = player;
            body = new GameObject("Wizard " + (player + 1)).transform;
            body.SetParent(parent, false);
            Transform Add(string name)
            {
                var t = new GameObject(name).transform;
                t.SetParent(body, false);
                return t;
            }
            torso = Add("Torso"); head = Add("Head"); hilt = Add("Hilt");

            var model = Rig.Load(parent, player == 0 ? "WizardDuel/Ember" : "WizardDuel/Frost", "WizardRobe");
            skins = model.GetComponentsInChildren<Renderer>(true);
            rig = new Rig(parent, model);
            Bone Upright(string name) => rig.Tie(name, Quaternion.identity);
            Bone Hanging(string name, string end, string way = null) => rig.Tie(name, Figure.Hang(rig.Rest(end) - rig.Rest(way ?? name), Vector3.forward));
            hipsBone = Upright("Hips"); spineBone = Upright("Spine"); chestBone = Upright("Chest"); neckBone = Upright("Head"); faceBone = Upright("Face"); wandBone = Upright("Wand");
            for (int s = 0; s < 2; s++)
            {
                string side = s == 0 ? "_L" : "_R";
                thighs[s] = Add("Thigh"); shins[s] = Add("Shin"); feet[s] = Add("Foot"); uppers[s] = Add("Upper arm"); forearms[s] = Add("Forearm"); hands[s] = Add("Hand");
                thighBones[s] = Hanging("Thigh" + side, "Shin" + side); shinBones[s] = Hanging("Shin" + side, "Foot" + side); footBones[s] = Upright("Foot" + side);
                upperBones[s] = Hanging("UpperArm" + side, "Forearm" + side); foreBones[s] = Hanging("Forearm" + side, "Hand" + side);
            }
            gripBone = Hanging("Grip_R", "Hand_R", "Forearm_R");
            openBone = Hanging("Open_L", "Hand_L", "Forearm_L");
            skirt = new Cloth(rig, "Skirt", rig.Rest("Hips"), 0.05f, 0.955f, true);
            front = new Cloth(rig, "Front", rig.Rest("Hips"), 0.06f, 0.95f, true);
            cape = new Cloth(rig, "Cape", rig.Rest("Chest"), 0.03f, 0.965f);
            hat = new Cloth(rig, "Hat", rig.Rest("Head"), 0.34f, 0.86f);
            if (rig.Has("Beard_0_0")) beard = new Cloth(rig, "Beard", rig.Rest("Head"), 0.12f, 0.93f);
        }

        // ---------------------------------------------------------------- 60 times a second

        static Vector3 Ground(Vector2 p) => new Vector3(p.x, 0f, p.y);
        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        /// <summary>A blow, or a push from their own spell: shakes them for a moment.</summary>
        public void Jolt(float much) => jolt = Mathf.Max(jolt, much);

        public void Tick(Sim sim)
        {
            var m = sim.P[Player];
            before = now;
            now.Root = Ground(m.Pos);
            now.Yaw = m.Yaw;
            now.Look = m.Feet + Vector3.up * 1.6f + m.Way * 8f;
            now.Gone = m.Ghost > 0 ? 1f : Mathf.MoveTowards(now.Gone, 0f, 0.12f);
            clock += 1f / 60f;
            jolt *= 0.86f;
            bool flying = m.Aloft && !m.Down;
            if (aloft && !flying && !m.Down) crouch = 16;
            aloft = flying;
            if (crouch > 0) crouch--;

            // What are they doing, and is it something new?
            Doing next; int kind = -1;
            if (m.Down) next = Doing.Fallen;
            else if (sim.Over && sim.Winner == Player) next = Doing.Won;
            else if (sim.Locked) next = Doing.Locked;
            else if (m.Frozen > 0) next = Doing.Frozen;
            else if (m.Stun > 0) next = Doing.Reeling;
            else if (m.Casting >= 0) { next = Doing.Casting; kind = m.Casting; }
            else if (m.Last >= 0 && m.Since <= Moves.Of((Spell)m.Last).Length - SpellBook.Of((Spell)m.Last).Windup) { next = Doing.Casting; kind = m.Last; }
            else next = Doing.Standing;
            // The same spell again, straight after itself, is a new move too.
            bool again = next == Doing.Casting && doing == Doing.Casting && m.Casting >= 0 && m.F <= 1;
            if (next != doing || kind != what || again || Fresh)
            {
                from = Fresh ? Target(sim, m, next, kind) : now.Pose;
                since = 0;
            }
            doing = next; what = kind;
            since++;
            fallen = next == Doing.Fallen || next == Doing.Won ? fallen + 1 : 0;

            var target = Target(sim, m, next, kind);
            float turned = Mathf.Round((from.Spin - target.Spin) / 360f) * 360f;
            var start = from;
            start.Trunk.w -= turned;
            float fade = next == Doing.Casting ? Mathf.Clamp(SpellBook.Of((Spell)kind).Windup * 0.6f, 2f, 7f) : next == Doing.Standing ? 13f : next == Doing.Locked ? 7f : 4f;
            now.Pose = Pose.Mix(start, target, Ease(since / fade));

            Walk(m, next == Doing.Frozen || next == Doing.Locked);
            if (Fresh)
            {
                before = now;
                skirt.Reset(); front.Reset(); cape.Reset(); hat.Reset(); beard?.Reset();
            }
            Fresh = false;

            var b = Solve(now);
            Place(now, b);
            Measure(1f);
            Vector3 hips = torso.position, neck = head.position;
            var turn = body.rotation * hipsTurn;
            if (m.Frozen > 0) return; // cloth freezes too
            skirt.Tick(hips, turn, limbs, 8, 4);
            front.Tick(hips, turn, limbs, 8, 4);
            cape.Tick(Chest(), torso.rotation, limbs, 5, 2);
            hat.Tick(neck, head.rotation, limbs, 0, 1);
            beard?.Tick(neck, head.rotation, limbs, 5, 1);
        }

        Pose Target(Sim sim, Mage m, Doing next, int kind)
        {
            var along = Quaternion.Euler(0f, -m.Yaw, 0f) * Ground(m.Vel); // how they move, seen from themselves
            float sway = Mathf.Sin(clock * 2.4f + Player * 1.7f), slow = Mathf.Sin(clock * 1.3f + Player * 2f);
            float aim = 0.55f;
            Pose p;
            switch (next)
            {
                case Doing.Fallen: return Moves.Down.At(fallen);
                case Doing.Won: p = Moves.Won.At(fallen); aim = 0f; break;
                case Doing.Locked:
                    p = Moves.Lock;
                    float mine = Player == 0 ? sim.LockV : -sim.LockV;
                    p = p.Moved(new Vector3(Mathf.Sin(sim.LockT * 1.7f + Player) * 0.008f, 0.03f * mine, 0.05f * mine + Mathf.Sin(sim.LockT * 2.3f) * 0.006f));
                    p.Blade.w += 9f * mine; p.Trunk.y += 0.06f * mine;
                    aim = 1f;
                    break;
                case Doing.Frozen: return Moves.Frozen.Moved(new Vector3(Mathf.Sin(clock * 90f), Mathf.Cos(clock * 77f), 0f) * (0.02f * jolt));
                case Doing.Reeling: p = Moves.Stagger.At(since); break;
                case Doing.Casting:
                    p = Moves.Of((Spell)kind).At(m.Casting >= 0 ? m.F : SpellBook.Of((Spell)kind).Windup + m.Since);
                    aim = kind == (int)Spell.Blink || kind == (int)Spell.Barrier ? 0.3f : 1f;
                    break;
                default: p = Moves.Ready[Player]; break;
            }

            // Wand and eyes go up and down with the crosshair.
            var tilt = Quaternion.AngleAxis(-m.Pitch * aim, Vector3.right);
            var chest = new Vector3(0.08f, 1.38f, 0.02f);
            Vector3 hand = chest + tilt * (p.Grip - chest), way = tilt * p.Point;
            p.Hilt = new Vector4(hand.x, hand.y, hand.z, p.Hilt.w);
            p.Blade = new Vector4(way.x, way.y, way.z, p.Blade.w - m.Pitch * 0.12f * aim);

            // Breathing, leaning into a run, flinching.
            p.Trunk.x -= 0.006f * sway;
            p = p.Moved(new Vector3(0.007f * slow, 0.008f * sway, 0f));
            p.Hand += new Vector4(-0.012f * slow, 0.014f * sway, 0.01f * slow, 0f);
            p.Blade.w += along.z * 2.2f;
            p.Trunk.z += along.x * 1.7f;
            p.Trunk.x += 0.018f * along.magnitude / Rules.Speed * (1f + Mathf.Cos(stride * Mathf.PI * 4f));
            p.Hand.z += Mathf.Sin(stride * Mathf.PI * 2f) * 0.05f * along.magnitude / Rules.Speed;
            if (m.Hurt < 22 && next != Doing.Reeling)
            {
                float k = Mathf.Exp(-m.Hurt / 5f);
                var push = Quaternion.Euler(0f, -m.Yaw, 0f) * Ground(m.HurtWay);
                p.Blade.w += 13f * k * push.z; p.Trunk.z += 10f * k * push.x; p.Hilt.w += 12f * k * (push.x >= 0f ? 1f : -1f);
            }
            p.Blade.w -= jolt * 7f; p.Trunk.y -= jolt * 0.05f;
            if (crouch > 0) { float k = Mathf.Sin(crouch / 16f * Mathf.PI); p.Trunk.x += 0.2f * k; p.Blade.w += 12f * k; }

            if (m.Aloft)
            {
                // Legs dangle, whatever the hands are doing.
                var hang = Moves.Aloft;
                float up = Mathf.Clamp01(m.High / 0.6f);
                p.Legs = Vector4.Lerp(p.Legs, hang.Legs, up);
                p.Trunk = Vector4.Lerp(p.Trunk, new Vector4(0f, 0f, 9f * slow, 0f), up);
                if (next != Doing.Casting) { p.Hilt = Vector4.Lerp(p.Hilt, hang.Hilt, up * 0.7f); p.Hand = Vector4.Lerp(p.Hand, hang.Hand + new Vector4(0f, 0.08f * sway, 0.06f * slow, 0f), up); }
                p.Legs.x += 0.12f * sway; p.Legs.w = up * (7f + 6f * sway);
                p.Legs.z = Mathf.Max(m.High, 0.021f);
            }
            return p;
        }

        // ---------------------------------------------------------------- feet

        /// <summary>On the move their feet go round with the distance covered; standing, each stays put until the body has turned or drifted too far.</summary>
        void Walk(Mage m, bool stuck)
        {
            var p = now.Pose;
            var turn = Quaternion.Euler(0f, now.Yaw + p.Spin, 0f);
            var step = now.Root - before.Root;
            if (Fresh || step.magnitude > 0.6f) step = Vector3.zero;
            float speed = step.magnitude * 60f;
            bool loose = p.Lift > 0.02f || Mathf.Abs(p.Tip) > 3f, run = !loose && !stuck && speed > 0.9f;
            running = run ? running + 1 : 0;
            if (run) stride = Mathf.Repeat(stride + step.magnitude / Mathf.Lerp(1.0f, 1.95f, speed / Rules.Speed), 1f);
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1f : 1f, ahead = side * p.Stance * 0.5f;
                bool rear = ahead < 0f && Mathf.Abs(p.Stance) > 0.15f;
                var foot = this.foot[s];
                var spot = now.Root + turn * new Vector3(side * 0.13f, 0f, ahead + p.Fore * 0.3f);
                float toes = now.Yaw + p.Spin + side * (rear ? 34f : 8f);
                if (Fresh) { foot.At = spot; foot.Toes = toes; foot.T = 1f; }
                if (stuck) continue;
                if (loose)
                {
                    foot.At = Vector3.Lerp(foot.At, spot, 0.45f);
                    foot.Toes = Mathf.LerpAngle(foot.Toes, toes, 0.5f);
                    foot.T = 1f; foot.Heel = Mathf.Lerp(foot.Heel, 0f, 0.3f);
                    continue;
                }
                if (run)
                {
                    const float duty = 0.42f;
                    var way = step.normalized;
                    float phase = Mathf.Repeat(stride + s * 0.5f, 1f), reach = duty * Mathf.Lerp(1.0f, 1.95f, speed / Rules.Speed), at, high = 0f, heel;
                    if (phase < duty) { at = 0.5f - phase / duty; heel = 26f * Ease((phase / duty - 0.55f) / 0.45f); }
                    else
                    {
                        float u = (phase - duty) / (1f - duty);
                        at = Ease(u) - 0.5f; high = Mathf.Sin(u * Mathf.PI) * (0.05f + 0.02f * speed); heel = 34f * (1f - u) * Mathf.Cos(u * 1.4f);
                    }
                    spot = now.Root + turn * new Vector3(side * 0.11f, 0f, 0f) + way * (at * reach) + Vector3.up * high;
                    // Hips and toes turn a little into the way they run.
                    float off = Mathf.DeltaAngle(now.Yaw, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg);
                    if (Mathf.Abs(off) > 95f) off = Mathf.DeltaAngle(180f, off);
                    foot.At = Vector3.Lerp(foot.At + step, spot, Mathf.Min(1f, 0.2f + running * 0.08f));
                    foot.Toes = Mathf.LerpAngle(foot.Toes, now.Yaw + side * 5f + off * 0.55f, 0.3f);
                    foot.Heel = Mathf.Lerp(foot.Heel, heel, 0.6f);
                    foot.T = 1f;
                    continue;
                }
                var other = this.foot[1 - s];
                if (!foot.Stepping)
                {
                    float far = (foot.At - spot).magnitude + Mathf.Abs(Mathf.DeltaAngle(foot.Toes, toes)) * 0.0035f;
                    float farOther = (other.At - (now.Root + turn * new Vector3(-side * 0.13f, 0f, -ahead + p.Fore * 0.3f))).magnitude;
                    if (far > 0.09f && (!other.Stepping || other.T > 0.75f) && (far >= farOther || other.Stepping) || far > 0.6f)
                    {
                        foot.T = 0f; foot.From = foot.At; foot.Turned = foot.Toes; foot.Frames = 11f;
                    }
                }
                if (foot.Stepping)
                {
                    foot.T = Mathf.Min(1f, foot.T + 1f / foot.Frames);
                    foot.At = Vector3.Lerp(foot.From, spot, Ease(foot.T));
                    foot.At.y = Mathf.Lerp(foot.From.y, 0f, foot.T) + Mathf.Sin(foot.T * Mathf.PI) * Mathf.Min(0.1f, 0.03f + 0.12f * (spot - foot.From).magnitude);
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
            b.Turn = Quaternion.Euler(0f, s.Yaw + p.Spin, 0f) * Quaternion.Euler(p.Tip, 0f, 0f);
            b.At = s.Root + Vector3.up * p.Lift;
            var back = Quaternion.Inverse(b.Turn);

            var hips = new Vector3(0f, Figure.HipHeight - 0.012f - p.Drop, p.Fore);
            bool flying = p.Lift > 0.02f || Mathf.Abs(p.Tip) > 3f;
            float lowered = 0f;
            for (int k = 0; k < 2; k++)
            {
                float side = k == 0 ? -1f : 1f, toes = (k == 0 ? s.Toes0 : s.Toes1) * Mathf.Deg2Rad, heel = (k == 0 ? s.Heel0 : s.Heel1) * Mathf.Deg2Rad;
                Vector3 ankle;
                if (flying)
                {
                    var straight = new Vector3(side * 0.12f, Figure.Ankle, side * p.Stance * 0.5f);
                    ankle = Vector3.Lerp(straight, hips + new Vector3(side * 0.13f, -0.5f, -0.1f + side * 0.16f), p.Tuck);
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
            b.Way = p.Point;
            b.Grip = Near(p.Grip + Vector3.down * lowered, b.Shoulder1);
            return b;
        }

        /// <summary>Within an arm's length of the shoulder.</summary>
        static Vector3 Near(Vector3 hand, Vector3 shoulder) => shoulder + Vector3.ClampMagnitude(hand - shoulder, Reach);

        // ---------------------------------------------------------------- drawing

        /// <summary>
        /// t: how far from the last tick but one to the last one. tint: laid over everything they wear (a: how much).
        /// magic: what the gold on them glows in (a: how much).
        /// </summary>
        public void Draw(float t, Color tint, Color magic)
        {
            var s = now;
            s.Pose = Pose.Mix(before.Pose, now.Pose, t);
            s.Root = (now.Root - before.Root).sqrMagnitude > 0.4f ? now.Root : Vector3.Lerp(before.Root, now.Root, t);
            s.Look = Vector3.Lerp(before.Look, now.Look, t);
            s.Yaw = Mathf.LerpAngle(before.Yaw, now.Yaw, t);
            if (Mathf.Abs(before.Pose.Spin - now.Pose.Spin) > 180f) s.Pose.Trunk.w = now.Pose.Spin;
            s.Foot0 = Vector3.Lerp(before.Foot0, now.Foot0, t); s.Foot1 = Vector3.Lerp(before.Foot1, now.Foot1, t);
            s.Toes0 = Mathf.LerpAngle(before.Toes0, now.Toes0, t); s.Toes1 = Mathf.LerpAngle(before.Toes1, now.Toes1, t);
            s.Heel0 = Mathf.Lerp(before.Heel0, now.Heel0, t); s.Heel1 = Mathf.Lerp(before.Heel1, now.Heel1, t);

            var b = Solve(s);
            Place(s, b);
            Measure(t);

            var hips = torso.position;
            var turn = body.rotation * hipsTurn;
            var up = body.rotation * leaning * Vector3.up;
            hipsBone.Put(hips, turn);
            spineBone.Put(hips + up * 0.14f, Quaternion.Slerp(turn, torso.rotation, 0.5f));
            chestBone.Put(Chest(), torso.rotation);
            neckBone.Put(head); faceBone.Put(head); wandBone.Put(hilt);
            for (int k = 0; k < 2; k++)
            {
                thighBones[k].Put(thighs[k]); shinBones[k].Put(shins[k]); footBones[k].Put(feet[k]);
                upperBones[k].Put(uppers[k]); foreBones[k].Put(forearms[k]);
            }
            gripBone.Put(hands[1]); openBone.Put(hands[0]);
            skirt.Draw(hips, turn, t);
            front.Draw(hips, turn, t);
            cape.Draw(Chest(), torso.rotation, t);
            hat.Draw(head.position, head.rotation, t);
            beard?.Draw(head.position, head.rotation, t);

            paint.SetVector("_Tint", tint);
            paint.SetVector("_Magic", magic);
            paint.SetVector("_Trim", Player == 0 ? new Vector4(0.43f, 0.30f, 0.10f) : new Vector4(0.34f, 0.41f, 0.50f)); // as the models have it
            paint.SetFloat("_Gone", Mathf.Lerp(before.Gone, now.Gone, t));
            foreach (var r in skins) r.SetPropertyBlock(paint);
            Way = b.Turn * b.Way;
            Tip = b.World(b.Grip) + Way * Wand;
        }

        Vector3 Chest() => torso.position + body.rotation * leaning * new Vector3(0f, 0.31f, 0f);

        /// <summary>The body as a handful of round limbs, for shadows and for cloth to fall on. In the order SpellLight wants.</summary>
        void Measure(float t)
        {
            Vector3 hips = torso.position, neck = head.position, up = (neck - hips).normalized, crown = head.up, behind = -torso.forward;
            // The hat throws a shadow too.
            limbs[0] = Player == 0 ? new Limb(neck + crown * 0.12f, neck + crown * 0.42f, 0.13f, 0.07f) : new Limb(neck + crown * 0.1f, neck + crown * 0.2f, 0.13f, 0.13f);
            limbs[5] = new Limb(hips + up * 0.1f, hips + up * 0.44f, 0.135f, 0.16f);
            limbs[6] = new Limb(hips, Vector3.Lerp(hips, skirt.Hem(t), 0.85f), 0.15f, 0.23f);
            limbs[7] = new Limb(neck - up * 0.1f + behind * 0.05f, Vector3.Lerp(neck, cape.Hem(t), 0.85f), 0.14f, 0.2f);
            for (int s = 0; s < 2; s++)
            {
                Vector3 elbow = forearms[s].position, wrist = hands[s].position, knee = shins[s].position;
                limbs[1 + s] = new Limb(uppers[s].position, elbow, 0.064f, 0.062f);
                limbs[3 + s] = new Limb(elbow, wrist, 0.066f, 0.085f);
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

            // Eyes where they aim, as far as the neck goes.
            var chest = b.Trunk * Vector3.forward;
            var look = Quaternion.Inverse(b.Turn) * (s.Look - b.World(b.Neck + Vector3.up * 0.2f));
            if (doing == Doing.Fallen) look = chest;
            look = Vector3.Slerp(chest, look.normalized, Mathf.Min(0.92f, 72f / Mathf.Max(1f, Vector3.Angle(chest, look))));
            head.localPosition = b.Neck;
            head.localRotation = Quaternion.LookRotation(look, b.Trunk * Vector3.up);
            Eyes = b.World(b.Neck + Vector3.up * 0.2f);

            var hipTurn = Quaternion.Euler(0f, s.Pose.Twist * 0.3f, 0f);
            leaning = Quaternion.Euler(s.Pose.Lean, 0f, -s.Pose.Side);
            hipsTurn = Quaternion.Slerp(hipTurn, b.Trunk, 0.3f);
            Legs(0, b, hipTurn, b.Ankle0, s.Toes0, s.Heel0, s);
            Legs(1, b, hipTurn, b.Ankle1, s.Toes1, s.Heel1, s);

            // The wand hand: square across the wand, but giving in a little to the arm.
            var elbow = (b.Shoulder1 + b.Trunk * new Vector3(0.24f, -0.3f, -0.05f) - b.Grip).normalized;
            var perp = Vector3.ProjectOnPlane(elbow + b.Trunk * new Vector3(0.24f, -0.3f, 0f) * 0.4f, b.Way);
            perp = perp.sqrMagnitude > 1e-6f ? perp.normalized : Vector3.up;
            float along = Mathf.Clamp(Vector3.Dot(elbow, b.Way), -0.55f, 0.55f), across = Mathf.Sqrt(1f - along * along);
            Arm(1, b.Shoulder1, b.Grip, Quaternion.LookRotation(b.Way * across - perp * along, perp * across + b.Way * along), b.Trunk * new Vector3(0.75f, -0.8f, -0.3f));
            hilt.localPosition = b.Grip;
            hilt.localRotation = Quaternion.LookRotation(perp, b.Way);

            // The other one. Held out: fingers up, palm away from the body. Hanging or flung aside: along the arm.
            var palm = Near(s.Pose.Palm + Vector3.up * (b.Hips.y - (Figure.HipHeight - 0.012f - s.Pose.Drop)), b.Shoulder0);
            var arm = (palm - b.Shoulder0).normalized;
            var flat = Quaternion.LookRotation(Vector3.right, Vector3.down);
            var loose = Quaternion.LookRotation(Vector3.ProjectOnPlane(new Vector3(0.5f, 0.8f, 0.4f), arm).normalized, -arm);
            Arm(0, b.Shoulder0, palm, Quaternion.Slerp(loose, flat, Ease((arm.z - 0.55f) / 0.3f)), b.Trunk * new Vector3(-0.75f, -0.8f, -0.3f));
            Palm = b.World(palm);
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
            bool flying = shot.Pose.Lift > 0.02f || Mathf.Abs(shot.Pose.Tip) > 3f;
            var turn = flying ? Quaternion.Euler(28f, side * 8f, 0f) : Quaternion.Inverse(b.Turn) * Quaternion.Euler(heel, toes, 0f);
            var front = turn * Vector3.forward;
            var knee = new Vector3(front.x * 0.8f + side * 0.12f, 0f, Mathf.Max(0.25f, front.z) + 0.35f);
            Figure.Bend(thighs[s], shins[s], b.Hips + hipTurn * new Vector3(side * Figure.HipHalf, 0f, 0f), ankle, knee, Figure.ThighLength, Figure.ShinLength, 1f);
            feet[s].localPosition = ankle;
            feet[s].localRotation = turn;
        }
    }
}
