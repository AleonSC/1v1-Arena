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
        static readonly Vector3 hang = new Vector3(0.225f, 0.590f, 0.045f), ready = new Vector3(0.190f, 0.700f, 0.255f), give = new Vector3(0.135f, 0.800f, Close), tray = new Vector3(0f, 0.800f, 0.365f);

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

        /// <summary>A hand's place when a case hangs from it. out: 0 at the side, 1 held out to the other one.</summary>
        static Vector3 Held(float side, float out_, float up)
        {
            Vector3 p = out_ < 0.5f ? Vector3.Lerp(hang, ready, out_ * 2f) : Vector3.Lerp(ready, give, out_ * 2f - 1f);
            return new Vector3(p.x * side, p.y + up, p.z);
        }

        /// <summary>The case lies flat in front of them, from 0 to 1.</summary>
        static float Flat(Deal d) => d.Stage == Stage.Swap ? Q.Ease(Rules.BackAt - 0.45f, Rules.BackAt + 0.35f, d.Since) : 0f;

        /// <summary>How far the case that they brought is held out: a little once they're ready. fresh: 0 to 1, right after something was picked.</summary>
        static float Giving(Deal d, int who, float eager)
        {
            if (d.Stage == Stage.Walk) return 0f;
            if (d.Stage == Stage.Talk) return 0.5f * eager;
            return Mathf.Lerp(0.5f * eager, 1f, Q.Ease(0.25f, Rules.MeetAt + 0.1f, d.Since)) * (1f - Q.Ease(Rules.TradeAt, Rules.LeaveAt, d.Since));
        }

        static float Taking(Deal d) => d.Stage != Stage.Swap ? 0f : Q.Ease(0.45f, Rules.TradeAt - 0.1f, d.Since) * (1f - 0.75f * Q.Ease(Rules.TradeAt + 0.1f, Rules.LeaveAt + 0.3f, d.Since));

        /// <summary>The hand with their own case.</summary>
        static Vector3 Right(Deal d, int who, float eager, float fresh) => Held(1f, Giving(d, who, eager), 0.022f * Mathf.Sin(fresh * Mathf.PI));
        /// <summary>The hand with the one they get.</summary>
        static Vector3 Left(Deal d) => Held(-1f, Taking(d), 0f);

        static Vector3 Shelf(Deal d, float shake) => tray + new Vector3(0f, 0.006f * shake, 0f);

        /// <summary>Everything a player does. time: any clock. eager: how ready they look, fresh: right after they've picked something; both 0 to 1.</summary>
        public static Carrier Act(Deal d, int who, float time, float eager, float fresh)
        {
            const float late = 1f / 60f;
            float t = time + who * 1.7f, out_ = Out(d.Stage, d.Since), before = Out(d.Stage, d.Since - late), s = d.Since;
            ref var me = ref d.Sides[who];
            var c = new Carrier
            {
                T = t, Steps = Far - out_, Pace = d.Since > late ? Mathf.Abs(before - out_) / late : 0f,
                HandR = Right(d, who, eager, fresh), GripR = 1f, HandL = Left(d), Mouth = Mouth.Smile,
                Eyes = Local(d, who, Face(d, 1 - who)),
            };
            c.Reach = Giving(d, who, eager) * 0.9f;
            if (d.Stage == Stage.Talk)
            {
                // Whatever they say goes with a hand, and a mouth.
                float k = me.Said > 0 ? Q.Ease(0f, 0.22f, me.Ago) * (1f - Q.Ease(Rules.SayTime - 0.75f, Rules.SayTime - 0.35f, me.Ago)) : 0f;
                if (Lines.IsPromise(me.Line)) c.Swear = k; else c.Point = k;
                if (me.Said > 0 && me.Ago < 1.1f) c.Mouth = Mathf.Sin(me.Ago * 24f) > 0f ? Mouth.Oh : Mouth.Smile;
                c.Angry = c.Point > 0.3f;
                return c;
            }
            if (d.Stage == Stage.Walk) return c;

            c.GripR = 1f - Q.Ease(Rules.TradeAt + 0.1f, Rules.LeaveAt + 0.25f, s);
            c.GripL = Q.Ease(0.4f, 0.9f, s);
            c.Flat = Flat(d);
            float after = s - Rules.OpenAt, wait = Q.Ease(Rules.BackAt + 0.4f, Rules.OpenAt, s) * (after < 0f ? 1f : 0f);
            c.Tray = Shelf(d, wait * Mathf.Sin(t * 41f));
            Vector3 inside = new Vector3(0f, 0.86f, 0.40f);
            c.Eyes = Vector3.Lerp(c.Eyes, inside, Q.Ease(Rules.LeaveAt + 0.4f, Rules.BackAt + 0.1f, s));
            c.Mouth = s > Rules.BackAt ? Mouth.Grit : Mouth.Smile;
            if (!d.Open) return c;

            // First they just look. Then it sinks in.
            bool got = d.Sides[1 - who].Full, gave = me.Full;
            float k2 = Q.Ease(0.55f, 0.95f, after), up = Q.Ease(1.0f, 1.45f, after);
            Vector3 other = Local(d, who, Face(d, 1 - who));
            c.Mouth = after < 0.6f ? Mouth.Oh : got ? Mouth.Grin : gave ? Mouth.Oh : Mouth.Grit;
            if (got && gave) { c.Cheer = k2; c.Eyes = Vector3.Lerp(inside, other, up); }
            else if (got) { c.Laugh = k2; c.Eyes = Vector3.Lerp(inside, other, up); }
            else if (gave)
            {
                c.Sulk = k2 * (1f - 0.7f * Q.Ease(2.2f, 2.6f, after));
                c.Eyes = Vector3.Lerp(inside, Local(d, who, Moth(d, 1 - who, time)), Q.Ease(0.3f, 0.6f, after) * (1f - Q.Ease(1.5f, 1.8f, after)));
                c.Eyes = Vector3.Lerp(c.Eyes, other, Q.Ease(2.2f, 2.6f, after));
                c.Angry = after > 2.3f;
            }
            else { c.Eyes = Vector3.Lerp(inside, other, Q.Ease(1.3f, 1.9f, after)); c.Angry = after > 1.4f; }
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
            int holder = Traded(d) ? 1 - whose : whose;
            Vector3 hand = Traded(d) ? Left(d) : Right(d, whose, eager, fresh);
            float side = Traded(d) ? -1f : 1f, flat = Traded(d) ? Flat(d) : 0f, s = d.Since;
            // It swings a little on its handle while they walk.
            float before = Out(d.Stage, s - 0.05f), now = Out(d.Stage, s), pace = Mathf.Clamp01((before - now) / 0.05f), swing = (Mathf.Sin((Far - now) / 1.02f * 2f * Mathf.PI) * 9f - 4f) * pace;
            Quaternion hung = Q.Axis(swing, 1f, 0f, 0f) * Q.Axis(-90f * side, 0f, 1f, 0f), lying = Q.Euler(-90f, 180f, 0f);
            Vector3 fingers = hand + new Vector3(0f, -0.055f, 0f), at = fingers + Q.Axis(swing, 1f, 0f, 0f) * new Vector3(0f, -Stance.CaseDrop + 0.055f, 0f);
            float after = s - Rules.OpenAt, wait = d.Stage == Stage.Swap ? Q.Ease(Rules.BackAt + 0.4f, Rules.OpenAt, s) * (after < 0f ? 1f : 0f) : 0f;
            at = Vector3.Lerp(at, Shelf(d, wait * Mathf.Sin((time + holder * 1.7f) * 41f)), flat);
            var c = new Luggage { At = World(d, holder, at), Turn = Facing(d, holder) * Q.Mix(hung, lying, flat) };
            if (d.Open)
            {
                float k = Mathf.Clamp01(after / 0.34f), hop = d.Sides[whose].Full && d.Sides[holder].Full ? Mathf.Abs(Mathf.Sin((time + holder * 1.7f) * 7f)) * 0.055f * Q.Ease(0.55f, 0.95f, after) : 0f;
                // It flies up, a little too far, and back.
                c.Lid = LidUp * (1f - Mathf.Pow(1f - k, 3f)) + 9f * Mathf.Sin(Mathf.Clamp01((after - 0.2f) / 0.4f) * Mathf.PI);
                c.At.y += hop;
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
            float s = d.Since, half, high, down;
            const float wide = 30f;
            switch (d.Stage)
            {
                case Stage.Walk: { float k = Q.Ease(s / Rules.WalkTime); half = Mathf.Lerp(2.75f, 1.95f, k); high = Mathf.Lerp(1.55f, 1.18f, k); down = Mathf.Lerp(3f, 2f, k); break; }
                case Stage.Talk: { float k = Mathf.Clamp01(s / Rules.TalkTime); half = Mathf.Lerp(1.95f, 1.62f, k * k); high = 1.18f; down = 2f; break; }
                default:
                {
                    float meet = Q.Ease(0f, Rules.MeetAt, s), back = Q.Ease(Rules.LeaveAt, Rules.BackAt + 0.2f, s), slow = Q.Ease(Rules.BackAt, Rules.OpenAt, s), jump = Q.Ease(Rules.OpenAt, Rules.OpenAt + 0.5f, s);
                    half = Mathf.Lerp(1.62f, 1.05f, meet); high = Mathf.Lerp(1.18f, 1.02f, meet); down = Mathf.Lerp(2f, 5f, meet);
                    half = Mathf.Lerp(half, 1.55f, back); high = Mathf.Lerp(high, 1.62f, back); down = Mathf.Lerp(down, 13.5f, back);
                    half = Mathf.Lerp(half, 1.36f, slow); half = Mathf.Lerp(half, 1.62f, jump);
                    break;
                }
            }
            float far = half / (Mathf.Tan(wide * 0.5f * Mathf.Deg2Rad) * Mathf.Max(1.2f, aspect));
            // Somebody holds it.
            return new Shot { At = new Vector3(0.012f * Mathf.Sin(time * 0.7f), high + 0.008f * Mathf.Sin(time * 1.1f), -far), Down = down, Wide = wide };
        }
    }
}
