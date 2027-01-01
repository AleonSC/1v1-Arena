using Den.Sim;
using UnityEngine;

namespace Bridge.Sim
{
    /// <summary>Where a case is on the bridge, and how far its lid is up, in degrees. Its middle is at the origin, its handle at +y and its lid at +z.</summary>
    public struct Luggage
    {
        public Vector3 At;
        public Quaternion Turn;
        public float Lid;
    }

    /// <summary>What the camera does. It looks along the bridge's side, at +z.</summary>
    public struct Shot
    {
        public Vector3 At;
        public float Down, Wide;
    }

    /// <summary>
    /// Who stands where and does what at any moment, worked out from the deal alone, so that it's the same on every machine. The bridge
    /// runs along x and red comes from -x. Each has their case in the right hand and takes the other's with the left: so both
    /// change hands side by side.
    /// </summary>
    public static class Scene
    {
        public const float Far = 3.7f, Apart = 1.0f, Close = 0.42f, Back = 0.86f;
        /// <summary>How far they turn to the camera with the open case, in degrees.</summary>
        const float Aside = 40f;
        const float LidUp = 104f;
        /// <summary>Two hands fit on one handle: each holds it this far to its own side of the middle.</summary>
        const float Grip = 0.032f;
        /// <summary>How far the cases go this way and that while nobody lets go.</summary>
        const float TugWide = 0.045f;
        static readonly Vector3 hang = new Vector3(0.225f, 0.590f, 0.045f), ready = new Vector3(0.190f, 0.700f, 0.255f), give = new Vector3(0.135f, 0.800f, Close - Grip), tray = new Vector3(0f, 0.800f, 0.365f);

        static float Side(int who) => who == 0 ? -1f : 1f;

        /// <summary>How far from the middle they are, whoever it is.</summary>
        static float Out(Stage stage, float s)
        {
            switch (stage)
            {
                case Stage.Walk:
                {
                    // They set off, go at a steady pace, and come to a halt.
                    const float off = 0.14f, stop = 0.72f;
                    float k = Mathf.Clamp01(s / Rules.WalkTime), begin = Mathf.Min(k, off), end = Mathf.Max(0f, k - stop);
                    float went = begin * begin / (2f * off) + Mathf.Clamp(k, off, stop) - off + end - end * end / (2f * (1f - stop));
                    return Mathf.Lerp(Far, Apart, went / ((1f + stop - off) * 0.5f));
                }
                case Stage.Talk: return Apart;
                default: return s < Rules.LeaveAt ? Mathf.Lerp(Apart, Close, Q.Ease(0f, Rules.MeetAt, s)) : Mathf.Lerp(Close, Back, Q.Ease(Rules.LeaveAt, Rules.BackAt, s));
            }
        }

        /// <summary>How far they've turned to the camera, 0 to 1.</summary>
        static float Turned(Deal d) => d.Stage == Stage.Swap ? Q.Ease(Rules.LeaveAt + 0.3f, Rules.BackAt + 0.2f, d.Since) : 0f;

        public static Vector3 At(Deal d, int who) => new Vector3(Side(who) * Out(d.Stage, d.Since), 0f, 0f);
        public static float Yaw(Deal d, int who) => -Side(who) * (90f + Aside * Turned(d));
        public static Quaternion Facing(Deal d, int who) => Q.Axis(Yaw(d, who), 0f, 1f, 0f);

        // ---- the cases change hands

        /// <summary>All four hands are on them and nobody lets go: how far along the bridge both cases are pulled, in metres. First red pulls, then blue, then red again.</summary>
        static float Tug(Deal d)
        {
            if (d.Stage != Stage.Swap) return 0f;
            float k = Mathf.Clamp01((d.Since - Rules.MeetAt) / (Rules.TradeAt - Rules.MeetAt));
            return -TugWide * Mathf.Sin(k * 3f * Mathf.PI) * Mathf.Sin(k * Mathf.PI);
        }

        /// <summary>A hand's place when a case hangs from it. out: 0 at the side, 1 held out to the other one. who: whose hand.</summary>
        static Vector3 Held(Deal d, int who, float side, float out_, float up)
        {
            Vector3 p = out_ < 0.5f ? Vector3.Lerp(hang, ready, out_ * 2f) : Vector3.Lerp(ready, give, out_ * 2f - 1f);
            return new Vector3(p.x * side, p.y + up, p.z - Side(who) * Tug(d) * Shared(out_));
        }

        /// <summary>The last half of holding a case out, when the other hand gets to it as well.</summary>
        static float Shared(float out_) => Mathf.Clamp01(out_ * 2f - 1f);

        /// <summary>The case lies flat in front of them, from 0 to 1.</summary>
        static float Flat(Deal d) => d.Stage == Stage.Swap ? Q.Ease(Rules.BackAt - 0.55f, Rules.BackAt + 0.30f, d.Since) : 0f;

        /// <summary>How far the case that they brought is held out: a little once they're ready. fresh: 0 to 1, right after something was picked.</summary>
        static float Giving(Deal d, float eager)
        {
            if (d.Stage == Stage.Walk) return 0f;
            if (d.Stage == Stage.Talk) return 0.5f * eager;
            return Mathf.Lerp(0.5f * eager, 1f, Q.Ease(0.25f, Rules.MeetAt + 0.05f, d.Since)) * (1f - Q.Ease(Rules.TradeAt, Rules.LeaveAt + 0.1f, d.Since));
        }

        static float Taking(Deal d) => d.Stage != Stage.Swap ? 0f : Q.Ease(0.40f, Rules.MeetAt + 0.08f, d.Since) * (1f - 0.75f * Q.Ease(Rules.TradeAt + 0.1f, Rules.LeaveAt + 0.3f, d.Since));

        /// <summary>The hand with their own case.</summary>
        static Vector3 Right(Deal d, int who, float eager, float fresh) => Held(d, who, 1f, Giving(d, eager), 0.030f * Mathf.Sin(fresh * Mathf.PI));
        /// <summary>The hand with the one they get. Once it's theirs alone it's heavier than they thought.</summary>
        static Vector3 Left(Deal d, int who) => Held(d, who, -1f, Taking(d), Traded(d) ? -0.042f * Ring(d.Since - Rules.TradeAt) : 0f);

        /// <summary>Something that hangs, after a push: to one side, to the other, and it dies down. u: seconds since.</summary>
        static float Ring(float u) => u <= 0f ? 0f : Mathf.Sin(u * 8.5f) * Mathf.Exp(-u * 2.4f);

        // ---- what it does to them

        struct Feeling { public float Flinch, Cheer, Laugh, Sulk, Shrug, Stomp, Hop, Crouch; }

        /// <summary>Once the lids are up. First they start, and just look; then it sinks in.</summary>
        static Feeling Feel(Deal d, int who)
        {
            var f = new Feeling();
            if (!d.Open) return f;
            float u = d.Since - Rules.OpenAt;
            bool got = d.Sides[1 - who].Full, gave = d.Sides[who].Full;
            f.Flinch = Q.Ease(0f, 0.13f, u) * (1f - Q.Ease(0.32f, 0.65f, u));
            if (got && gave) { f.Cheer = Q.Ease(0.60f, 1.0f, u); Bound(u - BoundAt - BoundLate * who, out f.Hop, out f.Crouch); }
            else if (got) f.Laugh = Q.Ease(0.70f, 1.15f, u);
            else if (gave)
            {
                f.Sulk = Q.Ease(0.80f, 1.50f, u) * (1f - 0.8f * Q.Ease(2.35f, 2.70f, u));
                f.Stomp = Stamp(u - StampAt);
            }
            else
            {
                f.Sulk = 0.45f * Q.Ease(0.70f, 1.20f, u) * (1f - Q.Ease(1.60f, 2.0f, u));
                f.Shrug = Q.Ease(2.05f, 2.35f, u) * (1f - Q.Ease(2.95f, 3.3f, u));
            }
            return f;
        }

        /// <summary>Jumping for joy: knees first, then up, over and over.</summary>
        static void Bound(float u, out float hop, out float crouch)
        {
            const float each = BoundEach, down = 0.40f;
            hop = crouch = 0f;
            if (u <= 0f) return;
            float k = Mathf.Repeat(u, each) / each;
            if (k < down) { crouch = Mathf.Sin(k / down * Mathf.PI); return; }
            k = (k - down) / (1f - down);
            hop = 0.095f * 4f * k * (1f - k);
        }

        /// <summary>How often somebody's feet have come down hard since the lids went up: from a jump, or in anger. For the sound of it.</summary>
        public static int Thuds(Deal d, int who)
        {
            if (!d.Open || !d.Sides[who].Full) return 0;
            float u = d.Since - Rules.OpenAt;
            return d.Sides[1 - who].Full ? Mathf.Max(0, Mathf.FloorToInt((u - BoundAt - BoundLate * who) / BoundEach)) : Mathf.Clamp(Mathf.FloorToInt((u - StampAt) / StampEach + 0.24f), 0, 2);
        }

        const float BoundAt = 0.62f, BoundLate = 0.15f, BoundEach = 0.58f, StampAt = 2.65f, StampEach = 0.46f;

        /// <summary>A foot goes up, and comes down hard. Twice.</summary>
        static float Stamp(float u)
        {
            const float each = StampEach;
            if (u <= 0f || u >= 2f * each) return 0f;
            float k = Mathf.Repeat(u, each) / each;
            return Q.Ease(0f, 0.58f, k) * (1f - Q.Ease(0.62f, 0.78f, k));
        }

        /// <summary>Where the case is that lies flat in front of somebody, and how far it's tipped forward, in degrees. Their hands go along.</summary>
        static Vector3 Shelf(Deal d, int who, float time, out float tip)
        {
            Vector3 p = tray;
            tip = 0f;
            if (d.Stage != Stage.Swap) return p;
            float s = d.Since, t = Clock(time, who), u = s - Rules.OpenAt;
            // They weigh it in their hands, and can't keep it still.
            float heft = Mathf.Clamp01((s - Rules.BackAt - 0.25f) / 0.70f);
            p.y += 0.026f * Mathf.Sin(heft * 4f * Mathf.PI) * Mathf.Sin(heft * Mathf.PI);
            if (u < 0f) p.y += 0.006f * Q.Ease(Rules.BackAt + 0.4f, Rules.OpenAt, s) * Mathf.Sin(t * 41f);
            // It ducks before the lid flies up, and the lid takes it along.
            p.y -= 0.032f * Q.Ease(-0.17f, -0.03f, u) * (1f - Q.Ease(0f, 0.10f, u));
            p.y += 0.040f * Mathf.Sin(Mathf.Clamp01(u / 0.38f) * Mathf.PI);
            var f = Feel(d, who);
            // Low enough that the lid doesn't hide the grin.
            p += new Vector3(0f, -0.095f, -0.040f) * f.Cheer; p.y += 1.1f * f.Hop - 0.050f * f.Crouch;
            // Whoever got away with it rocks the gold from side to side.
            p += new Vector3(0.030f * Mathf.Sin(t * Jig), -0.095f + 0.022f * Mathf.Abs(Mathf.Cos(t * Jig)) + 0.003f * Mathf.Sin(t * 24f), -0.055f) * f.Laugh;
            p += new Vector3(0f, -0.185f, -0.030f) * f.Sulk; tip += 14f * f.Sulk;
            p += new Vector3(0f, 0.045f, 0f) * f.Shrug; tip += 9f * f.Shrug;
            p.y += 0.018f * f.Stomp;
            return p;
        }

        /// <summary>How quickly somebody with the gold steps from one foot to the other.</summary>
        const float Jig = 5.2f;

        /// <summary>Any clock, a little different for each.</summary>
        static float Clock(float time, int who) => time + who * 1.7f;

        /// <summary>1 from one moment to another of something that comes round every so many seconds.</summary>
        static float Now(float t, float every, float from, float to) { t = Mathf.Repeat(t, every); return Q.Ease(from, from + 0.4f, t) * (1f - Q.Ease(to - 0.4f, to, t)); }

        /// <summary>How much somebody's hand goes with what they're saying.</summary>
        static float Says(Deal d, int who)
        {
            ref var me = ref d.Sides[who];
            if (me.Said == 0 || d.Stage == Stage.Walk) return 0f;
            float k = Q.Ease(0f, 0.22f, me.Ago) * (1f - Q.Ease(Rules.SayTime - 0.75f, Rules.SayTime - 0.35f, me.Ago));
            return d.Stage == Stage.Swap ? k * (1f - Q.Ease(0f, 0.38f, d.Since)) : k; // then the hand is needed
        }

        /// <summary>Everything a player does. time: any clock. eager: how ready they look, fresh: right after they've picked something; both 0 to 1.</summary>
        public static Carrier Act(Deal d, int who, float time, float eager, float fresh)
        {
            const float late = 1f / 60f;
            float t = Clock(time, who), out_ = Out(d.Stage, d.Since), before = Out(d.Stage, d.Since - late), s = d.Since;
            ref var me = ref d.Sides[who];
            ref var you = ref d.Sides[1 - who];
            Vector3 face = Local(d, who, Face(d, 1 - who));
            var c = new Carrier
            {
                T = t, Steps = Far - out_, Pace = d.Since > late ? Mathf.Abs(before - out_) / late : 0f,
                HandR = Right(d, who, eager, fresh), GripR = 1f, HandL = Left(d, who), Mouth = Mouth.Smile,
                Eyes = face, Load = 1f,
            };
            c.Reach = Giving(d, eager) * 0.9f;
            if (d.Stage == Stage.Walk) return c;

            // Whatever they say goes with a hand, and a mouth; and whoever is pointed at backs off a little.
            float says = Says(d, who), blamed = Lines.IsPromise(you.Line) ? 0f : Says(d, 1 - who);
            if (Lines.IsPromise(me.Line)) c.Swear = says; else c.Point = says;
            if (me.Said > 0 && me.Ago < 1.1f) c.Mouth = Mathf.Sin(me.Ago * 24f) > 0f ? Mouth.Oh : Mouth.Smile;
            c.Angry = c.Point > 0.3f;
            c.Flinch = 0.45f * blamed;
            if (d.Stage == Stage.Talk)
            {
                // Twenty seconds is a long time to stand still. In the last three nobody fidgets any more.
                float nerves = Q.Ease(Rules.TalkTime - Rules.LastCall, Rules.TalkTime - Rules.LastCall + 0.7f, s), calm = Q.Ease(0.2f, 1.1f, s) * (1f - nerves);
                c.Tense = nerves;
                c.Weight = (2f * Q.Ease(0.5f + 1.3f * Mathf.Sin(t * 0.83f)) - 1f) * calm;
                c.OnHip = Now(t, 11f, 4.5f, 8.6f) * calm * (1f - says) * (1f - eager);
                c.Tap = eager * calm * (1f - says);
                float peek = Mathf.Max(Now(t, 7.3f, 1.2f, 2.5f) * calm * (1f - says), Mathf.Sin(fresh * Mathf.PI));
                c.Eyes = Vector3.Lerp(face, new Vector3(0.24f, 0.45f, 0.32f), 0.8f * peek);
                return c;
            }

            // Nobody wants to be the first to let go.
            c.Tense = 1f - Q.Ease(0f, 0.6f, s);
            c.Brace = Q.Ease(Rules.MeetAt - 0.22f, Rules.MeetAt + 0.16f, s) * (1f - Q.Ease(Rules.TradeAt + 0.05f, Rules.LeaveAt + 0.05f, s));
            c.Pull = 0.25f * Q.Ease(Rules.MeetAt, Rules.MeetAt + 0.3f, s) + 0.95f * Side(who) * Tug(d) / TugWide;
            c.Flinch = Mathf.Max(c.Flinch, 0.8f * Mathf.Sin(Mathf.Clamp01((s - Rules.TradeAt) / 0.45f) * Mathf.PI));
            c.GripR = 1f - Q.Ease(Rules.TradeAt + 0.1f, Rules.LeaveAt + 0.3f, s);
            c.GripL = Q.Ease(0.35f, 0.9f, s);
            c.Flat = Flat(d);
            c.Load = Traded(d) ? -Q.Ease(Rules.TradeAt, Rules.LeaveAt + 0.1f, s) * (1f - c.Flat) : 1f - Q.Ease(0.3f, Rules.MeetAt, s);
            c.Tray = Shelf(d, who, time, out c.Tip);
            bool tugs = s > Rules.MeetAt + 0.1f && s < Rules.TradeAt;
            c.Angry |= tugs;
            if (tugs) c.Mouth = Mouth.Grit;
            // Down at what they've got, up at who gave it to them, and down again.
            Vector3 inside = new Vector3(0f, 0.86f, 0.40f), got_ = new Vector3(-0.22f, 0.48f, 0.34f);
            float glance = Q.Ease(Rules.BackAt + 0.40f + 0.10f * who, Rules.BackAt + 0.62f + 0.10f * who, s) * (1f - Q.Ease(Rules.BackAt + 0.86f, Rules.BackAt + 1.08f, s));
            c.Eyes = Vector3.Lerp(c.Eyes, got_, Q.Ease(Rules.TradeAt + 0.05f, Rules.TradeAt + 0.3f, s) * (1f - Q.Ease(Rules.LeaveAt + 0.15f, Rules.LeaveAt + 0.4f, s)));
            c.Eyes = Vector3.Lerp(c.Eyes, inside, Q.Ease(Rules.BackAt - 0.45f, Rules.BackAt, s) * (1f - glance));
            if (s > Rules.BackAt) c.Mouth = Mouth.Grit;
            if (!d.Open) return c;

            float after = s - Rules.OpenAt;
            bool got = you.Full, gave = me.Full;
            var f = Feel(d, who);
            c.Flinch = f.Flinch; c.Cheer = f.Cheer; c.Laugh = f.Laugh; c.Sulk = f.Sulk; c.Shrug = f.Shrug; c.Stomp = f.Stomp; c.Hop = f.Hop; c.Crouch = f.Crouch;
            if (f.Laugh > 0f) c.Weight = Mathf.Sin(t * Jig) * f.Laugh;
            c.Mouth = after < 0.65f ? Mouth.Oh : got ? Mouth.Grin : gave && after < 2.35f ? Mouth.Oh : Mouth.Grit;
            if (got) c.Eyes = Vector3.Lerp(inside, face, Q.Ease(1.0f, 1.45f, after));
            else if (gave)
            {
                // After the moth, down into nothing, and then at whoever did this.
                c.Eyes = Vector3.Lerp(inside, Local(d, who, Moth(d, 1 - who, time)), Q.Ease(0.25f, 0.5f, after) * (1f - Q.Ease(1.2f, 1.6f, after)));
                c.Eyes = Vector3.Lerp(c.Eyes, face, Q.Ease(2.25f, 2.6f, after));
                c.Angry = after > 2.35f;
            }
            else { c.Eyes = Vector3.Lerp(inside, face, Q.Ease(1.45f, 1.9f, after)); c.Angry = after > 1.5f && f.Shrug < 0.5f; }
            return c;
        }

        public static Vector3 World(Deal d, int who, Vector3 own) => At(d, who) + Facing(d, who) * own;
        public static Vector3 Local(Deal d, int who, Vector3 at)
        {
            var q = Facing(d, who);
            return new Quaternion(-q.x, -q.y, -q.z, q.w) * (at - At(d, who));
        }
        /// <summary>About where somebody's face is.</summary>
        public static Vector3 Face(Deal d, int who) => World(d, who, new Vector3(0f, 1.12f, 0.12f));

        /// <summary>Whether the case is with whoever gets it.</summary>
        public static bool Traded(Deal d) => d.Stage == Stage.Swap && d.Since >= Rules.TradeAt;

        /// <summary>The case that `whose` has brought, wherever it is by now.</summary>
        public static Luggage Case(Deal d, int whose, float time, float eager, float fresh)
        {
            bool traded = Traded(d);
            int holder = traded ? 1 - whose : whose;
            Vector3 hand = traded ? Left(d, holder) : Right(d, whose, eager, fresh);
            float side = traded ? -1f : 1f, flat = traded ? Flat(d) : 0f, s = d.Since;
            // It swings on its handle while they walk, and for a while after they've stopped, or got hold of it.
            float before = Out(d.Stage, s - 0.05f), now = Out(d.Stage, s), pace = Mathf.Clamp01((before - now) / 0.05f), swing = (Mathf.Sin((Far - now) / 1.02f * 2f * Mathf.PI) * 9f - 4f) * pace;
            if (d.Stage == Stage.Talk) swing -= 9f * Ring(s);
            if (traded) swing -= 13f * Ring(s - Rules.TradeAt);
            swing += Side(holder) * 7f * Tug(d) / TugWide;
            Quaternion hung = Q.Axis(swing, 1f, 0f, 0f) * Q.Axis(-90f * side, 0f, 1f, 0f), lying = Q.Euler(-90f, 180f, 0f);
            Vector3 fingers = hand + new Vector3(0f, -0.055f, Grip * Shared(traded ? Taking(d) : Giving(d, eager))), at = fingers + Q.Axis(swing, 1f, 0f, 0f) * new Vector3(0f, -Stance.CaseDrop + 0.055f, 0f);
            float after = s - Rules.OpenAt;
            at = Vector3.Lerp(at, Shelf(d, holder, time, out float tip), flat);
            var c = new Luggage { At = World(d, holder, at), Turn = Facing(d, holder) * Q.Mix(hung, Q.Axis(tip, 1f, 0f, 0f) * lying, flat) };
            if (d.Open)
            {
                float k = Mathf.Clamp01(after / 0.30f);
                // It flies up, too far, and bounces back.
                c.Lid = LidUp * (1f - Mathf.Pow(1f - k, 3f)) + 13f * Mathf.Max(0f, after - 0.16f) / 0.1f * Mathf.Exp(1f - Mathf.Max(0f, after - 0.16f) / 0.1f) * Mathf.Cos(Mathf.Max(0f, after - 0.16f) * 9f);
                // And flaps a little when somebody jumps about with it.
                var f = Feel(d, holder);
                c.Lid += 7f * f.Crouch * f.Cheer;
            }
            return c;
        }

        /// <summary>The only thing in an empty case, once it's open.</summary>
        public static Vector3 Moth(Deal d, int whose, float time)
        {
            float a = Mathf.Max(0f, d.Since - Rules.OpenAt), side = Side(1 - whose);
            Vector3 from = World(d, 1 - whose, new Vector3(0f, 0.84f, 0.40f));
            return from + new Vector3(side * 0.10f * Mathf.Sin(a * 4.1f) + side * 0.05f * a, 0.34f * a - 0.02f * a * a + 0.05f * Mathf.Sin(a * 11f), -0.09f * a + 0.10f * Mathf.Sin(a * 5.3f));
        }

        /// <summary>The camera. aspect: how wide the picture is next to its height.</summary>
        public static Shot Eye(Deal d, float time, float aspect)
        {
            float s = d.Since, half, high, down, aside = 0f;
            const float wide = 30f;
            switch (d.Stage)
            {
                case Stage.Walk: { float k = Q.Ease(s / Rules.WalkTime); half = Mathf.Lerp(2.75f, 1.95f, k); high = Mathf.Lerp(1.55f, 1.18f, k); down = Mathf.Lerp(3f, 2f, k); break; }
                case Stage.Talk: { float k = Mathf.Clamp01(s / Rules.TalkTime); half = Mathf.Lerp(1.95f, 1.62f, k * k); high = 1.18f; down = 2f; break; }
                default:
                {
                    float meet = Q.Ease(0f, Rules.MeetAt, s), back = Q.Ease(Rules.LeaveAt, Rules.BackAt + 0.2f, s), slow = Q.Ease(Rules.BackAt, Rules.OpenAt, s), jump = Q.Ease(Rules.OpenAt, Rules.OpenAt + 0.5f, s), tug = Q.Ease(Rules.MeetAt, Rules.TradeAt, s);
                    half = Mathf.Lerp(1.62f, 1.10f, meet) - 0.10f * tug; high = Mathf.Lerp(1.18f, 1.02f, meet); down = Mathf.Lerp(2f, 5f, meet);
                    half = Mathf.Lerp(half, 1.55f, back); high = Mathf.Lerp(high, 1.62f, back); down = Mathf.Lerp(down, 13.5f, back);
                    half = Mathf.Lerp(half, 1.33f, slow); half = Mathf.Lerp(half, 1.62f, jump);
                    // It leans over to whoever has been had.
                    if (d.Open && d.Seller >= 0) aside = Side(1 - d.Seller) * 0.12f * Q.Ease(Rules.OpenAt + 0.7f, Rules.OpenAt + 1.8f, s);
                    break;
                }
            }
            float far = half / (Mathf.Tan(wide * 0.5f * Mathf.Deg2Rad) * Mathf.Max(1.2f, aspect));
            // Somebody holds it.
            return new Shot { At = new Vector3(aside + 0.012f * Mathf.Sin(time * 0.7f), high + 0.008f * Mathf.Sin(time * 1.1f), -far), Down = down, Wide = wide };
        }
    }
}
