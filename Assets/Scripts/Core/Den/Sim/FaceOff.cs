using UnityEngine;

namespace Den.Sim
{
    /// <summary>How someone shows off before a match.</summary>
    public enum Taunt { Folded, Beckon, Pound, Boxer }

    /// <summary>How someone comes on, for the part of the face-off that's theirs alone. They pick it in the wardrobe. Classic: one of the taunts above.</summary>
    public enum Entrance { Classic, Landing, Moonwalk, Kickflip, PowerUp, Ninja, Encore }

    /// <summary>One moment of a face-off between two people, who may each take their own time by themselves.</summary>
    public struct FaceMoment
    {
        /// <summary>FaceOff's own clock, on which everybody's time alone is as long as a taunt. It waits for whoever takes longer.</summary>
        public float T;
        /// <summary>Whoever is alone: how they come on, and how many seconds ago that began.</summary>
        public Entrance Does;
        public float Clock;

        /// <summary>How black the picture is just now, 0 to 1. An entrance fades in and out again; a taunt has its flash.</summary>
        public float Dark => Does == Entrance.Classic ? 0f : 1f - Q.Ease(0f, 0.16f, Clock) * (1f - Q.Ease(Entrances.Long(Does) - 0.10f, Entrances.Long(Does), Clock));
    }

    /// <summary>
    /// The face-off before a match, on a clock: first the red corner by itself, then the blue one, then both stride at each
    /// other until their noses meet, and stay there. It says where they are and where the camera is. Red is side 0, on the
    /// left, and walks towards +x; the spot where they meet is x = 0.
    /// </summary>
    public static class FaceOff
    {
        public const float Red = 0.25f, Blue = 1.75f, March = 3.25f, Clash = 4.2f, Out = 6.9f, Total = 7.3f;
        /// <summary>Buttons are ignored until here, so whoever was mashing START doesn't skip it.</summary>
        public const float Deaf = 0.7f;
        /// <summary>How high up their noses are when they meet.</summary>
        public const float High = 1.02f;
        const float Stride = 1.9f; // metres a second

        public enum Part { Dark, Red, Blue, March, Clash }

        public static Part At(float t) => t < Red ? Part.Dark : t < Blue ? Part.Red : t < March ? Part.Blue : t < Clash ? Part.March : Part.Clash;

        /// <summary>Who has the stage to themselves: 0 or 1, or -1 when both are on it.</summary>
        public static int Alone(float t) => t < Blue ? 0 : t < March ? 1 : -1;

        /// <summary>How much longer somebody has it to themselves than a taunt takes.</summary>
        public static float Extra(Entrance e) => e == Entrance.Classic ? 0f : Entrances.Long(e) - (Blue - Red);

        /// <summary>How long all of it takes, for these two.</summary>
        public static float Whole(Entrance red, Entrance blue) => Total + Extra(red) + Extra(blue);

        /// <summary>Where we are after so many seconds.</summary>
        public static FaceMoment When(float seconds, Entrance red, Entrance blue)
        {
            const float before = 0.001f; // after that it's somebody else's turn
            float one = Extra(red), two = Extra(blue), t = seconds;
            if (t < Blue + one) return new FaceMoment { T = one > 0f ? Mathf.Min(t, Blue - before) : t, Does = red, Clock = t - Red };
            t -= one;
            if (t < March + two) return new FaceMoment { T = two > 0f ? Mathf.Min(t, March - before) : t, Does = blue, Clock = t - Blue };
            return new FaceMoment { T = t - two };
        }

        /// <summary>How far a side still has to go, in metres.</summary>
        public static float ToGo(float t) => Mathf.Max(0f, Clash - t) * Stride;

        /// <summary>From marching to standing nose to nose.</summary>
        public static float Braced(float t) => Q.Ease(Clash - 0.22f, Clash + 0.05f, t);

        /// <summary>How black the picture is, 0 to 1.</summary>
        public static float Dark(float t) => t < Red ? 1f : Q.Ease(Out, Total - 0.08f, t);

        /// <summary>The white flash of each cut, and the big one.</summary>
        public static float Flash(float t)
        {
            float Pop(float at, float size, float time) => t < at ? 0f : size * Mathf.Exp((at - t) / time);
            return Mathf.Clamp01(Pop(Red, 0.55f, 0.07f) * (t < Blue ? 1f : 0f) + Pop(Blue, 0.55f, 0.07f) * (t < March ? 1f : 0f) + Pop(March, 0.3f, 0.06f) * (t < Clash ? 1f : 0f) + Pop(Clash, 1f, 0.13f));
        }

        /// <summary>How hard everything shakes, 0 to 1.</summary>
        public static float Shake(float t) => t < Clash ? 0.16f * Q.Ease(March, Clash, t) : Mathf.Max(Mathf.Exp((Clash - t) / 0.16f), 0.05f);

        /// <summary>What each of them does by themselves. seed: the same number on every machine.</summary>
        public static Taunt Shows(int side, int seed)
        {
            const int kinds = 4;
            int first = (int)((uint)seed * 2654435761u >> 16) % kinds, step = 1 + (int)((uint)seed * 40503u >> 8 & 0xFFFF) % (kinds - 1);
            return (Taunt)((first + side * step) % kinds); // never both the same
        }

        /// <summary>Where a side stands, and which way it faces, in degrees. front: how far whatever they wear reaches ahead of their body when they're nose to nose.</summary>
        public static void Place(int side, float t, float front, out Vector3 at, out float turn)
        {
            float way = side == 0 ? 1f : -1f;
            if (Alone(t) == side) { at = Vector3.zero; turn = 180f - way * 26f; return; } // at the camera, nearly
            // They knock each other back a little.
            float after = t - Clash, bounce = after > 0f ? 0.05f * Mathf.Exp(-after * 9f) * Mathf.Sin(Mathf.Min(after * 14f, Mathf.PI)) : 0f;
            at = new Vector3(-way * (front + ToGo(t) + bounce), 0f, 0f);
            turn = way * 90f;
        }

        /// <summary>The camera. aspect: how wide the picture is, next to its height. tall: how far the highest hat sticks out above an ordinary head, in metres. Its shaking comes on top.</summary>
        public static void Camera(float t, float aspect, float tall, out Vector3 at, out Vector3 look, out float fov, out float roll)
        {
            float wide; // half of what's to be seen from side to side, one metre ahead: it stays the same on narrow windows, and very wide ones only show more
            int alone = Alone(t);
            if (alone >= 0)
            {
                // From below, and slowly closer. They stand off centre, and their name goes next to them.
                float way = alone == 0 ? 1f : -1f, from = alone == 0 ? Red : Blue, k = Mathf.Clamp01((t - from) / (Blue - Red)), rush = Mathf.Exp((from - t) / 0.09f) * (t < from ? 0f : 1f);
                at = new Vector3(way * Mathf.Lerp(0.50f, 0.32f, k), Mathf.Lerp(0.56f, 0.64f, k), -Mathf.Lerp(1.86f, 1.62f, k) + rush * 0.8f);
                look = new Vector3(at.x * 0.45f + way * 0.42f, Mathf.Lerp(0.91f, 0.96f, k), 0f);
                wide = 0.60f;
                roll = way * 5f;
            }
            else if (t < Clash)
            {
                float k = Mathf.Clamp01((t - March) / (Clash - March));
                at = new Vector3(0f, Mathf.Lerp(0.34f, 0.62f, k), -Mathf.Lerp(3.1f, 2.2f, k * k));
                look = new Vector3(0f, Mathf.Lerp(0.72f, 0.90f, k), 0f);
                wide = 0.62f;
                roll = 0f;
            }
            else
            {
                // In with a jolt, then closer and closer, never quite still.
                float after = t - Clash, jolt = 1f - Mathf.Exp(-after / 0.10f), creep = after / (Total - Clash);
                at = new Vector3(0.10f * Mathf.Sin(after * 0.8f) * jolt, Mathf.Lerp(0.62f, 0.80f, jolt) + 0.03f * creep, -Mathf.Lerp(2.2f, Mathf.Lerp(1.62f, 1.30f, creep), jolt));
                look = new Vector3(0f, Mathf.Lerp(0.90f, Mathf.Lerp(0.86f, 0.90f, creep), jolt), 0f);
                wide = 0.62f;
                roll = Mathf.Lerp(0f, -1.6f + 3.2f * creep, jolt);
            }
            // Back, and up, for a tall hat.
            at += new Vector3(0f, 0f, -tall * (alone >= 0 ? 0.95f : 0.80f));
            look.y += tall * (alone >= 0 ? 0.42f : 0.30f);
            fov = Mathf.Clamp(2f * Mathf.Atan(wide / Mathf.Clamp(aspect, 0.5f, 1.85f)) * Mathf.Rad2Deg, 24f, 70f);
        }

        /// <summary>How far the head's own front is ahead of where the body stands when they're nose to nose: see Stance.Glare.</summary>
        public static float Front(float head) => Stance.GlareNeck + head;
    }
}
