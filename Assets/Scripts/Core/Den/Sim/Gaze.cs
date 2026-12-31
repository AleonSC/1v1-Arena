using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// Where somebody looks who sees the room through their own eyes. Their player turns it. While they walk to a seat and
    /// plug in, it comes along by itself, for as long as their player leaves it alone. While they sit down it does so in any case.
    /// </summary>
    public sealed class Gaze
    {
        /// <summary>How far up and down they can look, how far round while they sit, and where the eyes are from the neck: above it, and ahead.</summary>
        public const float Steepest = 75f, Round = 115f, Above = 0.178f, Ahead = 0.06f;
        /// <summary>The same when they look down as far as they can. Any further ahead, and they'd be in the wall that somebody stands against.</summary>
        const float BowedAbove = 0.07f, BowedAhead = 0.105f;
        const float Patience = 0.35f; // seconds after their player's last move before it comes along again

        /// <summary>In degrees: clockwise from the TV's wall, and down.</summary>
        public float Yaw, Pitch;
        float still;

        /// <summary>They see the room. Whoever comes in or goes out is still behind the door, and whoever dresses or opens a parcel looks at themselves.</summary>
        public static bool Open(Guest g) => g.Here && g.Now != Doing.Entering && g.Now != Doing.Leaving && g.Now != Doing.Dressing && g.Now != Doing.Unboxing && g.Now != Doing.Linked;

        public Vector3 Way => To(Yaw, Pitch);

        /// <summary>The way that somebody looks who faces yaw, and pitch down.</summary>
        public static Vector3 To(float yaw, float pitch)
        {
            float a = yaw * Mathf.Deg2Rad, b = pitch * Mathf.Deg2Rad, level = Mathf.Cos(b);
            return new Vector3(Mathf.Sin(a) * level, -Mathf.Sin(b), Mathf.Cos(a) * level);
        }

        /// <summary>Where the eyes are, with the neck there.</summary>
        public Vector3 Eye(Vector3 neck) => From(neck, Yaw, Pitch);

        /// <summary>Looking down, the head bows and the eyes go along, down and out over the chest: from right above the neck they'd look into the collar.</summary>
        public static Vector3 From(Vector3 neck, float yaw, float pitch)
        {
            float a = yaw * Mathf.Deg2Rad, bow = Mathf.Clamp01(pitch / Steepest), ahead = Mathf.Lerp(Ahead, BowedAhead, bow);
            return neck + new Vector3(Mathf.Sin(a) * ahead, Mathf.Lerp(Above, BowedAbove, bow), Mathf.Cos(a) * ahead);
        }

        /// <summary>Straight ahead, for somebody who faces that way.</summary>
        public void Face(float turn) { Yaw = Wrap(turn); Pitch = 6f; still = Patience; }

        /// <summary>One frame. turn: what their player does, in degrees to the right and down.</summary>
        public void Step(Guest g, Vector2 turn, Vector3 eye, float dt)
        {
            if (g.Now == Doing.Arcade || g.Now == Doing.Pool || g.Now == Doing.Reading) turn = Vector2.zero; // what they press is for the game, or turns pages
            still = turn == Vector2.zero ? still + dt : 0f;
            if (g.Now == Doing.Sitting) { turn = Vector2.zero; still = Patience; } // whoever sits down turns to the game, wherever they looked before
            Yaw = Wrap(Yaw + turn.x);
            float most = g.Lens == Lens.None ? Steepest : Snap.Steepest;
            Pitch = Mathf.Clamp(Pitch + turn.y, -most, most);
            if (still >= Patience && Led(g, eye, out float yaw, out float pitch))
            {
                float k = 1f - Mathf.Exp(-dt * 6f);
                Yaw = Wrap(Yaw + Mathf.DeltaAngle(Yaw, yaw) * k);
                Pitch = Mathf.Lerp(Pitch, pitch, k);
            }
            if (!g.Down) return;
            float off = Mathf.DeltaAngle(g.Turn, Yaw), over = Mathf.Abs(off) - Round;
            if (over > 0f) Yaw = Wrap(Yaw - Mathf.Sign(off) * Mathf.Min(over, 600f * dt));
        }

        /// <summary>What they look at by themselves, if anything.</summary>
        static bool Led(Guest g, Vector3 eye, out float yaw, out float pitch)
        {
            yaw = g.Turn; pitch = 6f;
            switch (g.Now)
            {
                case Doing.Greeting: case Doing.Walking: return true;
                case Doing.Sitting: case Doing.Unpacking:
                    var seat = Floor.Seats[g.Seat];
                    Vector3 to = (seat.Tv >= 0 ? Floor.Tvs[seat.Tv].Screen : g.Lounges ? Pool.On(0, 0) : new Vector3(Floor.NookX, Floor.TableTop + 0.1f, Floor.NookZ)) - eye;
                    Toward(to, out yaw, out pitch);
                    if (g.Now == Doing.Unpacking && g.Clock > 0.4f && g.Clock < 1.1f) { yaw = g.Turn; pitch = 42f; } // a look at the controller before it's plugged in
                    return true;
                case Doing.Snacking:
                    if (g.Clock < Kitchen.ShutAt) Toward(Floor.OnShelf(g.Snack) - eye, out yaw, out pitch);
                    else if (g.Clock < Kitchen.EatsAt(g.Snack)) Toward(Floor.InMicro - eye, out yaw, out pitch);
                    else { yaw = Floor.EatTurn; pitch = 14f; }
                    return true;
                case Doing.Reading: case Doing.Closing: var book = Floor.Thing("Catalogue").At; Toward(new Vector3(book.x, Floor.KitchenTop, book.y) - eye, out yaw, out pitch); return true;
                case Doing.Mailing: Toward(Floor.MailSlot - eye, out yaw, out pitch); return true;
                case Doing.Wormhole: if (g.Clock < Sim.Wormhole.Walks) Toward((g.Clock < 0.6f ? Floor.MailSlot : Sim.Wormhole.Middle) - eye, out yaw, out pitch); return true;
                case Doing.Fetching: if (g.Clock < Guest.LiftTime && g.At.y > Floor.Deep) pitch = 40f; return true;
                case Doing.Climbing: yaw = g.Clock > Ladder.StepsOff ? 30f : 270f; pitch = g.Clock > Ladder.StepsOff ? 6f : -26f * (1f - Q.Ease(1.4f, 2.3f, g.Clock)); return true; // where they get to, and then what's there
                case Doing.Descending: yaw = 270f; pitch = g.Clock > 0f ? 30f : 12f; return true;
                case Doing.Pool: Toward(Pool.On(0, 0) - eye, out yaw, out pitch); return true;
                case Doing.Arcade: Toward(Floor.ArcadeGlass - eye, out yaw, out pitch); return true;
                default: return false;
            }
        }

        static void Toward(Vector3 to, out float yaw, out float pitch)
        {
            yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            pitch = -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
        }

        static float Wrap(float a) => Mathf.Repeat(a + 180f, 360f) - 180f;
    }
}
