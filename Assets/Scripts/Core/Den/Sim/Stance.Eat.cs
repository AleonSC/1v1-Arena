using UnityEngine;

namespace Den.Sim
{
    /// <summary>In the kitchen: into the fridge, to the microwave and back, and three bites. And what a snack does to them after that.</summary>
    public sealed partial class Stance
    {
        /// <summary>What's in their hand to eat, where it's held and how it's turned, in their own space. The end they bite is towards them.</summary>
        public Food Treat;
        public Vector3 TreatAt;
        public Quaternion TreatTurn;
        /// <summary>Macaroni needs a spoon: where that's held.</summary>
        public bool Spoon;
        public Vector3 SpoonAt;
        public Quaternion SpoonTurn;
        /// <summary>How badly somebody next to them smells of garlic, 0 to 1.</summary>
        public float Stench;

        /// <summary>A place in the room, for a guest.</summary>
        static Vector3 For(Guest g, Vector3 world) => Q.Axis(-g.Turn, 0f, 1f, 0f) * (world - new Vector3(g.At.x, 0f, g.At.y));

        /// <summary>Where the wrist has to be to have something between the fingers there.</summary>
        static Vector3 Wrist(Vector3 thing, Quaternion hand, bool right) => thing - hand * new Vector3(right ? -0.024f : 0.024f, -0.068f, 0f);

        /// <summary>How far it is from the fingers to the end they bite.</summary>
        static float Span(Food food, int bitten)
        {
            float left = Mathf.Clamp01(1f - bitten * 0.34f);
            return food == Food.Pizza ? 0.030f + 0.105f * left : food == Food.Garlic ? 0.030f + 0.080f * left : food == Food.Wings ? 0.045f + 0.030f * left : 0.012f + 0.026f * left;
        }

        /// <summary>A hand to a place, and the rest of them after it if that's far or low.</summary>
        void Stretch(ref Aim a, Vector3 thing, float k, bool right, Vector3 fingers, Vector3 palm)
        {
            if (k <= 0f) return;
            var to = a;
            float side = right ? 1f : -1f;
            float far = Mathf.Clamp01((new Vector2(thing.z, thing.y - 0.93f).magnitude - 0.36f) / 0.30f), low = Mathf.Clamp01((0.90f - thing.y) / 0.40f);
            to.Hips += new Vector3(0f, -0.075f * low, 0.035f * far - 0.05f * low);
            if (Mask != null && !Own) to.Hips.z -= Mathf.Max(0f, Mask.Ahead - 0.167f); // a snout stays about where their nose would be
            to.HipsTurn = Q.Euler(6f * far + 14f * low, 0f, 0f);
            to.ChestTurn = Q.Euler(10f + 20f * far + 24f * low, -14f * far * side, 0f);
            Quaternion turn = Palm(fingers, palm, right);
            Vector3 hand = Wrist(thing, turn, right), pole = new Vector3(side, -0.5f, -0.5f);
            if (right) { to.HandR = hand; to.HandTurnR = turn; to.ElbowR = pole; } else { to.HandL = hand; to.HandTurnL = turn; to.ElbowL = pole; }
            a = Aim.Swing(a, to, k);
            Vector3 shoulder = a.Hips + a.HipsTurn * new Vector3(0f, Frame.Waist, 0f) + a.ChestTurn * new Vector3(Frame.ShoulderOut * side, Frame.Shoulder, 0f);
            Stretch(shoulder, right ? a.HandR : a.HandL, out float by);
            if (right) LongR = Mathf.Max(LongR, by); else LongL = Mathf.Max(LongL, by);
        }

        /// <summary>From the first pull at the fridge's door to rubbing their stomach. glance: how much their head still turns to what they look at.</summary>
        Aim Eat(Guest g, float t, out float glance)
        {
            var a = Walk(t, g.Steps, g.Pace);
            Food food = g.Snack;
            float c = g.Clock, eats = Kitchen.EatsAt(food), gone = Kitchen.EatenAt(food);
            glance = 0.35f;
            if (food == Food.None) return a;
            float There(float from, float at, float off, float to) => Q.Ease(from, at, c) * (1f - Q.Ease(off, to, c));
            bool hot = Kitchen.Hot(food), cup = food == Food.Mac;
            Vector3 ahead = new Vector3(-0.30f, 0.10f, 0.95f), inward = new Vector3(-0.95f, 0.05f, -0.30f);

            // With something in the hand, in front of the chest.
            float carry = hot ? Mathf.Max(There(Kitchen.GrabAt, Kitchen.GrabAt + 0.35f, Kitchen.InAt, Kitchen.InAt + 0.3f), There(Kitchen.OutAt, Kitchen.OutAt + 0.3f, gone + 0.05f, gone + 0.3f)) : There(Kitchen.GrabAt, Kitchen.GrabAt + 0.35f, gone + 0.05f, gone + 0.3f);
            Vector3 front = a.Hips + new Vector3(0.095f, 0.235f, 0.255f);
            Quaternion held = Palm(ahead, inward, true);
            var with = a;
            with.HandR = Wrist(front, held, true); with.HandTurnR = held; with.ElbowR = new Vector3(0.9f, -0.9f, -0.3f);
            a = Aim.Swing(a, with, carry);
            // The cup goes into the other hand, and the spoon into this one.
            float swap = cup ? There(eats + 0.05f, eats + 0.4f, gone + 0.05f, gone + 0.3f) : 0f;
            Vector3 left = a.Hips + new Vector3(-0.075f, 0.215f, 0.245f);
            if (swap > 0f)
            {
                var both = a;
                both.HandTurnL = Palm(new Vector3(0.30f, 0.10f, 0.95f), new Vector3(0.95f, 0.05f, -0.30f), false);
                both.HandL = Wrist(left, both.HandTurnL, false); both.ElbowL = new Vector3(-0.9f, -0.9f, -0.3f);
                both.HandTurnR = Palm(new Vector3(-0.75f, -0.45f, 0.45f), new Vector3(-0.35f, -0.35f, -0.85f), true);
                both.HandR = Wrist(left + new Vector3(0.055f, 0.120f, 0.020f), both.HandTurnR, true);
                a = Aim.Mix(a, both, swap);
            }

            // The fridge: pull it open, and in.
            Stretch(ref a, For(g, Floor.FridgeHandle(Kitchen.Fridge(Mathf.Min(c, 0.34f)))), There(0f, 0.16f, 0.26f, 0.5f), true, ahead, inward);
            Stretch(ref a, For(g, Floor.InFridge(food)), There(0.48f, Kitchen.GrabAt - 0.02f, Kitchen.GrabAt + 0.02f, Kitchen.GrabAt + 0.36f), true, ahead, inward);
            if (hot)
            {
                // The microwave: the left hand has the door.
                Vector3 door = For(g, Floor.MicroHandle);
                Stretch(ref a, door, There(Kitchen.NextAt - 0.36f, Kitchen.NextAt - 0.16f, Kitchen.NextAt - 0.10f, Kitchen.NextAt + 0.15f), false, new Vector3(0.45f, 0.1f, 0.9f), new Vector3(0.9f, 0f, -0.45f));
                Stretch(ref a, For(g, Floor.InMicro), Mathf.Max(There(Kitchen.NextAt, Kitchen.InAt - 0.02f, Kitchen.InAt + 0.02f, Kitchen.InAt + 0.32f), There(Kitchen.DingAt + 0.30f, Kitchen.OutAt - 0.02f, Kitchen.OutAt + 0.02f, Kitchen.OutAt + 0.32f)), true, ahead, inward);
                Stretch(ref a, door, There(Kitchen.DingAt - 0.02f, Kitchen.DingAt + 0.10f, Kitchen.DingAt + 0.16f, Kitchen.DingAt + 0.42f), false, new Vector3(0.45f, 0.1f, 0.9f), new Vector3(0.9f, 0f, -0.45f));
                // Waiting for it, from one foot to the other.
                float wait = There(Kitchen.HumAt, Kitchen.HumAt + 0.3f, Kitchen.DingAt - 0.25f, Kitchen.DingAt - 0.02f), sway = Mathf.Sin(t * 7f);
                OnHip(ref a, false, wait); OnHip(ref a, true, wait);
                a.Hips += new Vector3(0.014f * sway, 0.004f * Mathf.Abs(sway), 0f) * wait;
                a.ChestTurn = a.ChestTurn * Q.Euler(9f * wait, 0f, 4f * sway * wait);
                a.HeadTurn = a.HeadTurn * Q.Euler(6f * wait, 0f, -7f * sway * wait);
                float ding = There(Kitchen.DingAt, Kitchen.DingAt + 0.08f, Kitchen.DingAt + 0.12f, Kitchen.DingAt + 0.24f) * 0.045f;
                a.Hips.y += ding; a.HandL.y += ding; a.HandR.y += ding; a.FootL.y += ding; a.FootR.y += ding;
                if (c >= Kitchen.DingAt && c < Kitchen.OutAt) Mouth = Mouth.Grin;
            }

            // Three bites, or gulps.
            int bitten = Kitchen.Bitten(food, c);
            float bite = 0f;
            for (int i = 0; i < Kitchen.Bites; i++)
            {
                float at = Kitchen.BiteAt(food, i);
                bite = Mathf.Max(bite, There(at - 0.26f, at - 0.03f, at + 0.09f, at + 0.32f));
                if (c > at - 0.2f && c < at + 0.02f) Mouth = Mouth.Oh;
                else if (c >= at + 0.02f && c < at + 0.44f) Mouth = Mathf.Repeat((c - at) * 6.5f, 1f) < 0.5f ? Mouth.Grit : Mouth.Smile;
            }
            Quaternion turned = Quaternion.identity, spoon = Q.Euler(0f, 0f, 0f);
            if (c > eats)
            {
                glance = 0.35f * (1f - bite);
                var up = a;
                up.ChestTurn = a.ChestTurn * Q.Euler(5f, 0f, 0f); up.HeadTurn = Q.Euler(food == Food.Soda ? -20f : 7f, 0f, 0f);
                Vector3 mouth = up.Hips + up.HipsTurn * new Vector3(0f, Frame.Waist, 0f) + up.ChestTurn * new Vector3(0f, Frame.Neck, 0f) + up.HeadTurn * Lips, thing;
                Quaternion hand;
                if (food == Food.Soda)
                {
                    turned = Q.Mix(Quaternion.identity, Q.Euler(-52f - 9f * bitten, 0f, 0f), bite);
                    thing = mouth - turned * new Vector3(0f, 0.052f, 0f) + new Vector3(0f, 0f, 0.022f);
                    hand = Palm(new Vector3(-0.72f, 0.45f, -0.10f), new Vector3(-0.35f, 0.15f, -0.92f), true);
                }
                else if (cup)
                {
                    thing = mouth + new Vector3(0.062f, -0.028f, 0.062f);
                    hand = Palm(new Vector3(-0.72f, 0.30f, -0.05f), new Vector3(-0.15f, -0.30f, -0.95f), true);
                    spoon = Q.Mix(Q.Euler(-65f, 45f, 0f), Q.Euler(18f, 45f, 0f), bite);
                }
                else
                {
                    thing = mouth + new Vector3(0f, -0.004f, Span(food, c < Kitchen.BiteAt(food, 0) ? 0 : bitten - 1));
                    hand = Palm(new Vector3(-0.66f, 0.55f, 0f), new Vector3(-0.30f, -0.05f, -0.95f), true);
                }
                up.HandR = Wrist(thing, hand, true); up.HandTurnR = hand; up.ElbowR = new Vector3(0.95f, -0.9f, 0.15f);
                a = Aim.Swing(a, up, bite);
                // That was good.
                float rub = There(gone + 0.06f, gone + 0.24f, Kitchen.MealTime(food) - 0.14f, Kitchen.MealTime(food) - 0.01f);
                if (rub > 0f)
                {
                    var full = a;
                    float round = c * 11f;
                    full.HandTurnR = Palm(new Vector3(-0.9f, -0.15f, 0.3f), new Vector3(-0.2f, 0f, -1f), true);
                    full.HandR = a.Hips + new Vector3(0.080f + 0.025f * Mathf.Cos(round), 0.135f + 0.022f * Mathf.Sin(round), 0.165f); full.ElbowR = new Vector3(1f, -0.4f, -0.2f);
                    full.HeadTurn = Q.Euler(-5f, 0f, 5f);
                    a = Aim.Swing(a, full, rub);
                }
                if (c > gone + 0.12f) Mouth = food == Food.Wings ? Mouth.Oh : Mouth.Grin;
            }

            if (!Kitchen.Holds(food, c)) return a;
            Treat = food;
            Vector3 right = a.HandR + a.HandTurnR * new Vector3(-0.024f, -0.068f, 0f);
            TreatAt = Vector3.Lerp(right, a.HandL + a.HandTurnL * new Vector3(0.024f, -0.068f, 0f), swap);
            TreatTurn = turned;
            Spoon = cup && swap > 0.6f;
            SpoonAt = right; SpoonTurn = spoon;
            return a;
        }

        /// <summary>What they ate shows, until a match has used it up. And whoever stands next to garlic bread holds their nose.</summary>
        void After(ref Aim a, Guest g, float t)
        {
            if (g.Now == Doing.Free && Stench > 0f && g.Pace < 0.6f)
            {
                var nose = a;
                nose.HeadTurn = a.HeadTurn * Q.Euler(-6f, 0f, -6f);
                Vector3 at = a.Hips + a.HipsTurn * new Vector3(0f, Frame.Waist, 0f) + a.ChestTurn * new Vector3(0f, Frame.Neck, 0f) + nose.HeadTurn * Before(0f, Mask == null ? 0.140f : Mask.Nose, 0.170f);
                nose.HandTurnR = Palm(new Vector3(-0.72f, 0.55f, -0.20f), new Vector3(-0.35f, -0.10f, -0.92f), true);
                nose.HandR = Wrist(at, nose.HandTurnR, true); nose.ElbowR = new Vector3(1f, -0.8f, 0.1f);
                a = Aim.Swing(a, nose, Q.Ease(Stench));
                Mouth = Mouth.Grit;
            }
            if (g.Fed == Food.Wings && g.Now != Doing.Snacking && g.Now != Doing.Greeting && Mathf.Repeat(t, 2.6f) < 1.5f) Mouth = Mouth.Oh; // hot, hot, hot
            if (g.Fed == Food.Soda && g.Now != Doing.Leaving && g.Now != Doing.Entering)
            {
                // All that sugar.
                float buzz = Mathf.Sin(t * 47f) * 0.6f + Mathf.Sin(t * 71f) * 0.4f, wild = 0.4f + 0.6f * Mathf.Clamp01(Mathf.Sin(t * 1.3f) * 2f);
                a.HeadTurn = a.HeadTurn * Q.Euler(1.2f * buzz * wild, 0f, 1.6f * Mathf.Sin(t * 53f) * wild);
                if (g.Now == Doing.Free) { a.HandL += new Vector3(0.004f, 0.005f, 0f) * (buzz * wild); a.HandR += new Vector3(-0.004f, 0.005f, 0f) * (buzz * wild); }
            }
        }
    }
}
