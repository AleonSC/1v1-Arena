using System;
using UnityEngine;

namespace Den.Sim
{
    /// <summary>What a guest does with the instant camera: nothing, look through it, or hold it at arm's length with their own face in front of it.</summary>
    public enum Lens : byte { None, Eye, Selfie }

    /// <summary>
    /// The instant camera. There's one in the room, so whoever has it has it. Where it is, which way it looks and what's in the picture
    /// follows from a few numbers of whoever holds it (Guest.Lens, Yaw, Pitch, Shots), so every machine can take the same picture for itself.
    /// What it comes out as is in Film, and where it's kept in Album.cs.
    /// </summary>
    public static class Snap
    {
        /// <summary>How wide a picture is, in degrees, and a selfie. And how much of the screen it may cover while they aim, from top to bottom and from side to side.</summary>
        public const float EyeOpen = 49f, SelfieOpen = 63f, High = 0.80f, Across = 0.90f;
        /// <summary>How far up and down it goes, and how fast they walk with it.</summary>
        public const float Steepest = 45f, Pace = 0.55f;
        /// <summary>Seconds after the button: when the flash is over, when the print comes out and is out, when the next picture can be taken, and when this one has all its colours.</summary>
        public const float FlashTime = 0.28f, SlideAt = 0.30f, OutAt = 0.95f, ReadyAt = 1.7f, FadeAt = 0.9f, DoneAt = 3.6f;
        const float Arm = 0.47f, Behind = 0.13f; // how far from the face they hold it, and how much further back the picture is taken from: they've got short arms

        public static float Flash(float since) => since < 0f || since >= FlashTime ? 0f : (1f - since / FlashTime) * (1f - since / FlashTime);
        /// <summary>How far the print has come out of its slot, 0 to 1. It's in their pocket before the next one.</summary>
        public static float Print(float since) => since >= ReadyAt ? 0f : Q.Ease(SlideAt, OutAt, since);
        /// <summary>How much of the picture is there yet, 0 to 1.</summary>
        public static float Developed(float since) => Q.Ease(FadeAt, DoneAt, since);

        /// <summary>How wide the picture itself is, in degrees: it's as wide as it's high.</summary>
        public static float Open(Lens lens) => lens == Lens.Selfie ? SelfieOpen : EyeOpen;
        /// <summary>How much of the height of a screen of this shape the picture's frame gets.</summary>
        public static float Side(float aspect) => Mathf.Min(High, Across * aspect);
        /// <summary>How wide the whole view is then, from top to bottom, in degrees.</summary>
        public static float Wide(Lens lens, float aspect) => 2f * Mathf.Atan(Mathf.Tan(Open(lens) * 0.5f * Mathf.Deg2Rad) / Side(aspect)) * Mathf.Rad2Deg;

        /// <summary>Which way it looks, for somebody who faces yaw: at arm's length that's back at them.</summary>
        public static Vector3 Way(Lens lens, float yaw, float pitch) => Gaze.To(lens == Lens.Selfie ? yaw + 180f : yaw, pitch);

        /// <summary>Where the middle of it is in their hands, with their neck there. Looking down, it goes down with the face; and however high they hold it, the arm is as long as it is.</summary>
        public static Vector3 Held(Lens lens, Vector3 neck, float yaw, float pitch)
        {
            Vector3 way = Way(lens, yaw, pitch);
            if (lens != Lens.Selfie)
            {
                float bow = Mathf.Max(0f, pitch) * 0.8f * Mathf.Deg2Rad, a = yaw * Mathf.Deg2Rad, ahead = Mathf.Cos(bow) * Gaze.Ahead + Mathf.Sin(bow) * Gaze.Above;
                return neck + new Vector3(Mathf.Sin(a) * ahead, Mathf.Cos(bow) * Gaze.Above - Mathf.Sin(bow) * Gaze.Ahead, Mathf.Cos(a) * ahead) + way * 0.165f;
            }
            const float Up = 0.19f, Reach = 0.505f; // from the shoulder to the face, and to the camera
            float rise = -way.y * Up;
            return Face(neck, yaw) - way * Mathf.Min(Arm, Mathf.Sqrt(rise * rise + Reach * Reach - Up * Up) - rise);
        }

        /// <summary>Where the picture is taken from.</summary>
        public static Vector3 From(Lens lens, Vector3 neck, float yaw, float pitch) =>
            lens == Lens.Selfie ? Face(neck, yaw) - Way(lens, yaw, pitch) * (Arm + Behind) : Gaze.From(neck, yaw, pitch);

        /// <summary>A little to their right, where that arm is: there's room for somebody else next to their face then.</summary>
        static Vector3 Face(Vector3 neck, float yaw)
        {
            float a = yaw * Mathf.Deg2Rad;
            return neck + new Vector3(Mathf.Cos(a) * 0.07f, 0.13f, -Mathf.Sin(a) * 0.07f);
        }

        /// <summary>That spot is in a picture taken from there, that way, and no wall is between.</summary>
        public static bool Shows(Vector3 from, Vector3 way, float open, Vector3 spot)
        {
            Vector3 right = Vector3.Cross(Vector3.up, way).normalized, up = Vector3.Cross(way, right), to = spot - from;
            float far = Vector3.Dot(to, way), half = Mathf.Tan(open * 0.5f * Mathf.Deg2Rad) * far;
            return far > 0.1f && Mathf.Abs(Vector3.Dot(to, right)) < half && Mathf.Abs(Vector3.Dot(to, up)) < half && Floor.Sees(from, spot);
        }

        /// <summary>What's written under a picture until somebody writes something better. who: a bit for everyone in it.</summary>
        public static string Caption(int who, Lens lens, Vector2 at)
        {
            string where = Floor.Below(at) ? "basement" : Floor.InAttic(at) ? "attic" : Treehouse.In(at) ? "treehouse" : Floor.InYard(at) ? "backyard" : Floor.InGarage(at) ? "garage" : Floor.InKitchen(at) ? "kitchen" : Floor.InNook(at) ? "game nook" : Floor.InBedroom(at) ? "bedroom" : Floor.InHall(at) ? "hallway" : null, names = "";
            int n = 0, all = 0;
            for (int p = 0; p < Party.Most; p++) if ((who >> p & 1) != 0) all++;
            if (all == 0) return where == null ? "Home" : "The " + where;
            if (all == Party.Most) return "The whole gang";
            for (int p = 0; p < Party.Most; p++)
            {
                if ((who >> p & 1) == 0) continue;
                names += (n == 0 ? "" : n == all - 1 ? " & " : ", ") + "P" + (p + 1);
                n++;
            }
            return all == 1 && lens == Lens.Selfie ? names + ", by " + names : where == null ? names : names + ", " + where;
        }
    }

    /// <summary>What instant film does to a picture: nothing is quite black any more, what's bright goes warm, and the corners get dark.</summary>
    public static class Film
    {
        /// <summary>Pictures are square, with this many pixels a side.</summary>
        public const int Size = 512;

        /// <summary>pixels: red, green, blue and alpha, a byte each, row by row.</summary>
        public static void Develop(byte[] pixels, int size)
        {
            for (int y = 0, i = 0; y < size; y++)
                for (int x = 0; x < size; x++, i += 4)
                {
                    float r = pixels[i] / 255f, g = pixels[i + 1] / 255f, b = pixels[i + 2] / 255f;
                    float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f, corner = 1f - 0.10f * (u * u + v * v) - 0.07f * (u * u + v * v) * (u * u + v * v);
                    float grey = r * 0.3f + g * 0.59f + b * 0.11f;
                    // A little grain, the same for the same pixel.
                    uint seed = (uint)(x * 374761393 + y * 668265263);
                    seed = (seed ^ seed >> 13) * 1274126177u;
                    float grain = ((seed ^ seed >> 16) & 255u) / 255f * 0.030f - 0.015f;
                    pixels[i] = Tone(Mathf.Lerp(grey, r, 0.90f) * corner, 0.055f, 0.985f, grain);
                    pixels[i + 1] = Tone(Mathf.Lerp(grey, g, 0.90f) * corner, 0.050f, 0.955f, grain);
                    pixels[i + 2] = Tone(Mathf.Lerp(grey, b, 0.90f) * corner, 0.085f, 0.870f, grain);
                    pixels[i + 3] = 255;
                }
        }

        /// <summary>Brighter in the middle, softer at both ends.</summary>
        static byte Tone(float c, float dark, float bright, float grain)
        {
            c = Mathf.Clamp01(c);
            c = Mathf.Lerp(Mathf.Sqrt(c), c * c * (3f - 2f * c), 0.55f);
            return (byte)Math.Max(0, Math.Min(255, (int)((dark + (bright - dark) * c + grain) * 255f + 0.5f)));
        }
    }
}
