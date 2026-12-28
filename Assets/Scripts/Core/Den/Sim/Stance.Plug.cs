using System.Collections.Generic;
using UnityEngine;

namespace Den.Sim
{
    /// <summary>Plugging in, and out again: a controller from behind their back, its plug thrown to the console, and all of it put away.</summary>
    public sealed partial class Stance
    {
        /// <summary>Whoever is shown frame by frame: from one thing to the next they never jump.</summary>
        public bool Flows;
        /// <summary>Where the plug is while it isn't on its way: in their left hand, dangling from the controller, or where they let go of it. In their own space.</summary>
        public Vector3 Plug;
        /// <summary>Which way its metal end points there.</summary>
        public Vector3 PlugWay = Vector3.forward;

        /// <summary>How much of what's in the room they look at while they unpack: less while they look at what they've got in their hands.</summary>
        static readonly Track Watches = new Track(1, 0f, 1f, 0.36f, 0.45f, 0.70f, 0.12f, 1.02f, 0.18f, 1.24f, 0.85f, 1.45f, 1f);
        static readonly Dictionary<(Rest, int), Reel> unpacks = new Dictionary<(Rest, int), Reel>(), packs = new Dictionary<(Rest, int), Reel>();

        /// <summary>The right hand on a controller that's anywhere.</summary>
        static void HoldsR(ref Aim a) { a.HandR = a.Pad + a.PadTurn * new Vector3(0.088f, -0.006f, -0.052f); a.HandTurnR = a.PadTurn * Q.Euler(-84f, -26f, 0f) * Q.Euler(0f, 58f, 0f); }

        /// <summary>The right hand behind their back, on the controller; out of a side pocket for whoever lies on the other one.</summary>
        static Aim Behind(Rest kind, int style)
        {
            var a = Sit(kind, style, 0f);
            a.HandR = a.Hips + (kind == Rest.Beanbag ? new Vector3(0.195f, 0.09f, 0.02f) : a.HipsTurn * new Vector3(0.185f, 0.10f, -0.15f));
            a.HandTurnR = Q.Euler(25f, -80f, 20f); a.ElbowR = new Vector3(1f, 0.25f, -0.5f);
            a.ChestTurn = a.ChestTurn * Q.Euler(0f, 20f, 7f); a.HeadTurn = Q.Euler(14f, 34f, 0f);
            a.Pad = a.HandR + new Vector3(-0.01f, -0.02f, 0f); a.PadTurn = Q.Euler(0f, 90f, 60f);
            return a;
        }

        /// <summary>Halfway there or back: round their hip, not through it.</summary>
        static Aim Beside(Rest kind, int style, bool holding)
        {
            Aim sit = Sit(kind, style, 0f), back = Behind(kind, style), a = Aim.Mix(sit, back, 0.5f);
            a.HandR = Vector3.Lerp(sit.HandR, back.HandR, 0.5f) + new Vector3(holding ? 0.085f : 0.06f, 0.035f, 0.01f);
            a.ElbowR = new Vector3(1f, 0.05f, -0.75f);
            if (!holding) return a;
            var play = Play(kind, style, 0f, 0f);
            a.Pad = a.HandR + new Vector3(0f, 0.01f, 0.055f); a.PadTurn = Q.Mix(back.PadTurn, play.PadTurn, 0.45f); a.HandTurnR = Q.Mix(back.HandTurnR, play.HandTurnR, 0.45f);
            return a;
        }

        static Reel Unpacks(Rest kind, int style)
        {
            if (unpacks.TryGetValue((kind, style), out var reel)) return reel;
            Aim sit = Sit(kind, style, 0f), play = Play(kind, style, 0f, 0f);
            // Held up for a look, while the other hand comes for the plug...
            var look = play;
            look.Pad = play.Pad + new Vector3(0.035f, 0.075f, 0f); look.PadTurn = Q.Euler(-56f, 10f, -7f); HoldsR(ref look);
            look.HandL = play.Pad + new Vector3(-0.135f, 0.035f, 0.03f); look.HandTurnL = Q.Euler(-75f, 20f, 0f); look.ElbowL = new Vector3(-0.85f, -0.65f, -0.35f);
            look.HeadTurn = Q.Euler(17f, 6f, 0f); look.ChestTurn = play.ChestTurn * Q.Euler(3f, 3f, 0f);
            // ...which takes it, swings back a little...
            var wind = look;
            wind.Pad = play.Pad + new Vector3(0.03f, 0.03f, -0.005f); wind.PadTurn = Q.Euler(-38f, 8f, -5f); HoldsR(ref wind);
            wind.HandL = play.Pad + new Vector3(-0.175f, 0.075f, -0.045f); wind.HandTurnL = Q.Euler(-112f, 8f, 0f); wind.ElbowL = new Vector3(-1f, -0.45f, -0.5f);
            wind.ChestTurn = play.ChestTurn * Q.Euler(-3f, -8f, 0f); wind.HeadTurn = Q.Euler(9f, 3f, 0f);
            // ...and lets go of it with the arm stretched out.
            var cast = wind;
            cast.Pad = play.Pad + new Vector3(0.022f, 0.008f, -0.008f); cast.PadTurn = Q.Euler(-31f, 4f, -3f); HoldsR(ref cast);
            cast.HandL = play.Pad + new Vector3(-0.115f, 0.115f, 0.105f); cast.HandTurnL = Q.Euler(-84f, 4f, 0f); cast.ElbowL = new Vector3(-0.7f, -0.6f, -0.3f);
            cast.ChestTurn = play.ChestTurn * Q.Euler(5f, 7f, 0f); cast.HeadTurn = Q.Euler(5f, 0f, 0f);
            var after = Aim.Mix(cast, play, 0.45f);
            after.HandL = play.Pad + new Vector3(-0.125f, 0.075f, 0.075f); after.HeadTurn = Q.Euler(5f, 0f, 0f);
            // Off the left hand's knee, and forward with the right one.
            var out_ = Beside(kind, style, true);
            out_.HandL = Vector3.Lerp(sit.HandL, look.HandL, 0.2f); out_.HandTurnL = Q.Mix(sit.HandTurnL, look.HandTurnL, 0.2f);
            return unpacks[(kind, style)] = new Reel((0f, sit), (0.19f, Beside(kind, style, false)), (0.38f, Behind(kind, style)), (0.60f, out_), (0.90f, look), (1.06f, wind), (Guest.Throws, cast), (1.44f, after), (1.86f, play));
        }

        static Reel Packs(Rest kind, int style)
        {
            if (packs.TryGetValue((kind, style), out var reel)) return reel;
            Aim sit = Sit(kind, style, 0f), play = Play(kind, style, 0f, 0f), tug = play, away = Beside(kind, style, true), home = Beside(kind, style, false), back = Behind(kind, style);
            // One tug at the cord, and it's round their back before the plug has caught up.
            tug.Pad = play.Pad + new Vector3(0.02f, 0.045f, -0.02f); tug.PadTurn = Q.Euler(-40f, 8f, -5f); HoldsR(ref tug);
            tug.HandL = play.Pad + new Vector3(-0.115f, 0.03f, 0.02f); tug.ChestTurn = play.ChestTurn * Q.Euler(-4f, 0f, 0f);
            away.HandL = Vector3.Lerp(tug.HandL, sit.HandL, 0.6f); away.HandTurnL = Q.Mix(tug.HandTurnL, sit.HandTurnL, 0.6f);
            return packs[(kind, style)] = new Reel((0f, play), (0.13f, tug), (0.33f, away), (0.50f, back), (0.60f, home), (Guest.PackTime, sit));
        }

        /// <summary>What goes on by itself in the meantime: they breathe, and swing their legs.</summary>
        static Aim Alive(Aim a, Rest kind, int style, float t)
        {
            var sit = Sit(kind, style, t);
            a.FootL = sit.FootL; a.FootR = sit.FootR; a.FootTurnL = sit.FootTurnL; a.FootTurnR = sit.FootTurnR; a.KneeL = sit.KneeL; a.KneeR = sit.KneeR;
            a.ChestTurn = a.ChestTurn * Quaternion.Inverse(Sit(kind, style, 0f).ChestTurn) * sit.ChestTurn;
            return a;
        }

        /// <summary>From behind the back to plugged in.</summary>
        Aim Unpack(Rest kind, int style, float t, float clock)
        {
            var reel = Unpacks(kind, style);
            var a = Alive(reel.At(clock), kind, style, t);
            Dangles(a, out Vector3 at, out Vector3 way);
            // From the controller into the hand that throws it, and from there on it's on its own.
            float grip = Q.Ease(0.72f, 0.94f, clock);
            Pinched(clock < Guest.Throws ? a : reel.At(Guest.Throws), Q.Ease(0.95f, Guest.Throws, clock), out Vector3 held, out Vector3 aims);
            Plug = Vector3.Lerp(at, held, grip); PlugWay = Vector3.Lerp(way, aims, grip).normalized;
            return a;
        }

        Aim Pack(Rest kind, int style, float t, float clock)
        {
            var a = Alive(Packs(kind, style).At(clock), kind, style, t);
            Dangles(a, out Plug, out PlugWay);
            return a;
        }

        /// <summary>The plug just below the controller, on what little cord hangs out of it.</summary>
        static void Dangles(in Aim a, out Vector3 at, out Vector3 way)
        {
            Vector3 front = a.PadTurn * Vector3.forward;
            at = a.Pad + front * 0.085f + Vector3.down * 0.065f;
            way = (front * 0.6f + Vector3.down).normalized;
        }

        /// <summary>The plug between the fingers of the left hand. up: how far they've got with the throw.</summary>
        static void Pinched(in Aim a, float up, out Vector3 at, out Vector3 way)
        {
            at = a.HandL + a.HandTurnL * new Vector3(0f, -Finger * 0.92f, 0.012f);
            way = Vector3.Lerp(new Vector3(0.1f, -0.35f, 1f), new Vector3(0f, 0.55f, 1f), up).normalized;
        }

        /// <summary>Hip, knee, ankle and toes of both legs, the left one first: for the cord that lies over them. In their own space.</summary>
        public void Legs(Vector3[] into)
        {
            for (int side = 0; side < 2; side++)
            {
                for (int i = 0; i < 3; i++) into[side * 4 + i] = At[(int)(i == 0 ? Limb.ThighL : i == 1 ? Limb.ShinL : Limb.FootL) + side];
                into[side * 4 + 3] = into[side * 4 + 2] + Turn[(int)Limb.FootL + side] * new Vector3(0f, -0.02f, 0.10f);
            }
        }

        // ---- from one thing to the next

        const float Blend = 0.22f;
        Aim latest, jump; // what they did in the last frame, and how far off that the first moment of what they do now was
        Vector3 shownPlug, jumpPlug;
        Doing shownNow;
        Vector2 shownAt;
        float shownT = -99f, since = -99f;

        /// <summary>Whatever comes next begins where they are, and what's off is made up for in a moment.</summary>
        void Flow(ref Aim a, Guest g, float t)
        {
            bool seen = t >= shownT && t - shownT < 0.25f && (g.At - shownAt).sqrMagnitude < 0.25f;
            if (!seen) since = -99f;
            else if (g.Now != shownNow && (Settled(g.Now) || Settled(shownNow))) { jump = Aim.Off(latest, a); jumpPlug = shownPlug - Plug; since = t; }
            float left = 1f - Q.Ease((t - since) / Blend);
            if (left > 0f) { a = Aim.Add(a, jump, left); Plug += jumpPlug * left; }
            latest = a; shownPlug = Plug; shownNow = g.Now; shownAt = g.At; shownT = t;
        }

        const float Warm = 0.3f;
        float felt;

        /// <summary>How much of a mood shows, from -1 to 1. It's there from one moment to the next, but arms take a while to go up.</summary>
        float Felt(float mood, float t)
        {
            float goal = mood > 0f ? Mathf.Min(1f, mood * 3f) : Mathf.Max(-1f, mood * 2f);
            bool seen = Flows && t >= shownT && t - shownT < 0.25f;
            return felt = seen ? Mathf.MoveTowards(felt, goal, (t - shownT) / Warm) : goal;
        }

        /// <summary>On a seat, on their way down to it or up from it. Whoever walks has feet that mustn't slide.</summary>
        static bool Settled(Doing now) => now >= Doing.Sitting && now <= Doing.Rising;
    }
}
