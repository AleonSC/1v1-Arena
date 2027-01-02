using Lair.Sim;
using UnityEngine;

namespace Lair
{
    /// <summary>
    /// Where a player's camera goes. The hero's runs along with him. The villain's is a security camera on whichever floor
    /// the hero is on, until he starts talking: then it can't take its eyes off him. Only sums in here.
    /// </summary>
    public sealed class LairEye
    {
        /// <summary>Where the stars of the show are at the moment.</summary>
        public struct Cast { public Vector3 Hero, HeroHead, Villain, VillainHead; }

        public static readonly Vector3 Moon = new Vector3(52f, 46f, 68f), Muzzle = new Vector3(11.7f, 31.4f, 3.1f);
        /// <summary>The villain's head while he stands still.</summary>
        static readonly Vector3 Face = new Vector3(Plan.Villain, 4 * Plan.Pitch + Plan.Stage + 1.84f, Plan.VillainZ);

        public Vector3 At, Look;
        public float Fov = 42f, Roll;
        /// <summary>It's a scene from a film, with black bars; or it's the villain looking at the security cameras.</summary>
        public bool Film, Spying;

        readonly bool hero;
        Vector2 focus;
        float lead, wide = 14f, close, far, near;
        int shot = -1;
        bool placed;

        public LairEye(bool hero) => this.hero = hero;

        static float Near(float now, float want, float speed, float dt) => Mathf.Lerp(now, want, 1f - Mathf.Exp(-speed * dt));
        static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        void Set(Vector3 at, Vector3 look, float fov, float roll = 0f) { At = at; Look = look; Fov = fov; Roll = roll; }

        /// <summary>opening: seconds left of the first look at the mountain.</summary>
        public void Update(LairState s, in Cast c, float opening, float aspect, float dt)
        {
            bool narrow = aspect < 1.2f;
            Film = Spying = false;
            if (!placed) { placed = true; focus = Aim(s, c, narrow, out _); lead = Plan.Way(s.Hero.Floor); dt = 0f; }
            if (s.Outcome != 0) { Film = true; End(s, c, narrow); return; }
            if (opening > 0f)
            {
                Film = true;
                Set(new Vector3(-5f, 9f + opening * 1.2f, narrow ? -66f : -46f) + Vector3.back * opening * 3f, new Vector3(-1.5f, 13.5f, 0f), 42f);
                return;
            }
            if (hero) Run(s, c, narrow, dt);
            else if (s.Villain.Talking || s.Villain.Lost > 0f) { Film = true; Gloat(s, c, dt); }
            else { shot = -1; Spying = true; Spy(s, c, aspect, narrow, dt); }
        }

        // ---------------------------------------------------------------- the hero's

        /// <summary>The spot on the lair's front that wants to be in the middle.</summary>
        Vector2 Aim(LairState s, in Cast c, bool narrow, out float floor)
        {
            floor = s.Hero.Doing == Doing.Tube || s.Hero.Doing == Doing.Falling ? c.Hero.y : s.Hero.Floor * Plan.Pitch + Mathf.Clamp(s.Hero.Y, 0f, 3f) * 0.25f;
            return new Vector2(Mathf.Clamp(c.Hero.x + lead * (narrow ? 1.7f : 2.8f), -11.8f, 11.4f), floor + 2.05f);
        }

        void Run(LairState s, in Cast c, bool narrow, float dt)
        {
            var h = s.Hero;
            lead = Near(lead, h.Doing == Doing.Tube || h.Doing == Doing.Thrown ? 0f : Plan.Way(h.Floor) * (h.Facing == Plan.Way(h.Floor) ? 1f : 0.35f), 2.5f, dt);
            var want = Aim(s, c, narrow, out _);
            focus.x = Near(focus.x, want.x, 5f, dt);
            focus.y = Near(focus.y, want.y, h.Doing == Doing.Falling ? 14f : 7f, dt);
            float back = narrow ? 13.2f : 10.6f;
            Set(new Vector3(focus.x, focus.y + 1.15f, -back), new Vector3(focus.x, focus.y, 0f), 42f);

            // Something cool is being said: closer, and from below.
            close = Mathf.MoveTowards(close, h.Doing == Doing.Cool && h.Since < Rules.CoolTime - 0.12f ? 1f : 0f, dt * (h.Doing == Doing.Cool ? 6f : 4f));
            if (close <= 0f) return;
            float k = Smooth(close);
            var head = new Vector3(c.Hero.x, c.Hero.y + 1.72f, 0f);
            At = Vector3.Lerp(At, head + new Vector3(h.Facing * 0.75f, -0.5f, -2.5f), k);
            Look = Vector3.Lerp(Look, head + new Vector3(h.Facing * 0.1f, -0.08f, 0f), k);
            Fov = Mathf.Lerp(Fov, 36f, k);
            Roll = -5f * h.Facing * k;
        }

        // ---------------------------------------------------------------- the villain's

        void Spy(LairState s, in Cast c, float aspect, bool narrow, float dt)
        {
            int floor = s.Hero.Heading;
            float trap = Plan.At(Mathf.Clamp(floor, 0, Plan.Floors - 1) * Plan.PerFloor + s.Villain.Hand), x = Mathf.Clamp(c.Hero.x, -Plan.Tube, Plan.Tube);
            float apart = Mathf.Abs(trap - x), need = Mathf.Clamp(apart + 6f, narrow ? 10f : 15f, 21f);
            var want = new Vector2(Mathf.Clamp((trap + x) * 0.5f, -10f, 10f), floor * Plan.Pitch + 1.9f);
            // The cameras of two floors don't share a rail.
            bool cut = Mathf.Abs(want.y - near) > 1f;
            near = want.y;
            focus = cut ? want : new Vector2(Near(focus.x, want.x, 4f, dt), want.y);
            wide = cut ? need : Near(wide, need, 3f, dt);
            float back = Mathf.Max(9f, wide / (2f * Mathf.Tan(19f * Mathf.Deg2Rad) * aspect));
            Set(new Vector3(focus.x + 0.6f * Mathf.Sin(s.Time * 0.35f), focus.y + 0.8f + back * 0.09f, -back), new Vector3(focus.x, focus.y, 0f), 38f);
        }

        void Gloat(LairState s, in Cast c, float dt)
        {
            var v = s.Villain;
            near = -99f; // the next look at the security cameras is a new one
            int want = v.Lost > 0f ? 100 : v.Sentence;
            if (want != shot) { shot = want; far = 0f; }
            far += dt;
            var head = Vector3.Lerp(Face, c.VillainHead, 0.35f);
            float side = v.Sentence % 2 == 0 ? 1f : -1f;
            if (v.Lost > 0f) { Set(head + new Vector3(0.45f, 0.12f, -1.5f), head + new Vector3(0f, -0.12f, 0f), 34f, 3f); return; }
            switch (s.Line.Mood)
            {
                case Mood.Grand: Set(head + new Vector3(1.3f - 0.45f * side, -0.95f + 0.05f * far, -2.35f + 0.1f * far), head + new Vector3(0f, 0.12f, 0f), 52f, -5f); break;
                case Mood.Fist: Set(head + new Vector3(0.24f * side, -0.06f, -1.12f + 0.06f * far), head + new Vector3(0.02f, -0.07f, 0f), 36f, 3f * side); break;
                case Mood.Point: Set(head + new Vector3(-0.35f, -0.28f, -2.05f + 0.1f * far), head + new Vector3(-0.08f, -0.12f, 0f), 44f, 4f); break;
                case Mood.Scheme: Set(head + new Vector3(-1.55f * side, 0.02f, -0.95f + 0.05f * far), head + new Vector3(0.06f * side, -0.08f, -0.05f), 34f); break;
                case Mood.Cackle:
                    float k = Smooth(far / 0.28f); // a crash zoom, and it can't hold still either
                    Set(head + new Vector3(0.8f, -0.5f, -2.1f), head + new Vector3(0f, -0.1f, 0f), Mathf.Lerp(52f, 26f, k) + Mathf.Sin(far * 23f) * 0.4f, 9f * side + Mathf.Sin(far * 9f) * 2f);
                    break;
                default: Set(head + new Vector3(0.42f * side, -0.12f, -2.25f + 0.05f * far), head + new Vector3(0f, -0.3f, 0f), 38f); break;
            }
        }

        // ---------------------------------------------------------------- how it ends: the same for both

        /// <summary>Seconds after which the next shot starts.</summary>
        public const float Cut1 = 1.25f, Cut2 = 2.35f, Shot1 = 1.1f, Shot2 = 2f;

        void End(LairState s, in Cast c, bool narrow)
        {
            float t = s.Over;
            var villain = Vector3.Lerp(Face, c.VillainHead, 0.4f);
            if (s.Outcome == 1 && !s.Late)
            {
                float y = 4 * Plan.Pitch;
                if (t < Cut1) Set(new Vector3(8.9f + 0.3f * t, y + 1.75f, narrow ? -3.4f : -2.7f + 0.3f * t), new Vector3(10.05f, y + 1.15f, 0f), 42f, 3f);
                else if (t < Cut2) Set(villain + new Vector3(0.45f, -0.2f, -1.9f + 0.5f * (t - Cut1)), villain + new Vector3(0f, -0.05f, 0f), 40f, -7f);
                else Set(c.Hero + new Vector3(-4.2f, 0.75f, -2.25f), c.Hero + new Vector3(0f, 1.2f, 0f), 29f); // don't look back
            }
            else if (s.Outcome == 1)
            {
                if (t < 1.5f) Set(villain + new Vector3(-0.5f, -0.2f, -2.2f + 0.3f * t), villain + new Vector3(0f, -0.2f, 0f), 40f, 4f);
                else Set(c.Hero + new Vector3(0.7f, 1.25f, -2.9f), c.Hero + new Vector3(0f, 1.55f, 0f), 38f, -4f);
            }
            else if (t < Shot1) Set(villain + new Vector3(1.05f, -0.85f, -2.5f + 0.3f * t), villain + new Vector3(0f, 0.12f, 0f), 50f, 6f);
            else if (t < Shot2) Set(c.Hero + new Vector3(-0.9f, 2.6f, -2.6f), c.Hero + new Vector3(0f, 0.95f, 0f), 38f, 5f);
            else
            {
                float k = Smooth((t - 3.1f) / 1.1f);
                var out_ = new Vector3(6f, 17f, narrow ? -58f : -44f);
                Set(out_, Vector3.Lerp(new Vector3(25f, 36f, 26f), Moon, k), Mathf.Lerp(46f, 11f, k));
            }
        }
    }
}
