using System.Collections.Generic;
using UnityEngine;

namespace Racing.Sim
{
    /// <summary>The shape of one circuit: what Track.cs has written into it, as something to choose from.</summary>
    public sealed class Layout
    {
        public static Layout Now;

        public string key, name;
        /// <summary>x, height, z.</summary>
        public Vector3[] points;
        /// <summary>Jumps: lap fraction, height, length.</summary>
        public Vector3[] crests;
        /// <summary>Boost pads: lap fraction, metres to the right, side lane.</summary>
        public Vector3[] pads;
        /// <summary>Always a tunnel, a high road and a narrow one, in that order: TrackMesh.cs builds them by number.</summary>
        public Side[] sides;

        public struct Side
        {
            public string name;
            public float side, from, to, easing, extra, rise, jump;
            public Side(string name, float side, float from, float to, float easing, float extra, float rise, float jump)
            {
                this.name = name; this.side = side; this.from = from; this.to = to;
                this.easing = easing; this.extra = extra; this.rise = rise; this.jump = jump;
            }
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static readonly Layout[] All =
        {
            // The one in the game now, to compare with.
            new Layout
            {
                key = "city", name = "NEON CITY",
                points = new[] {
            V(0, 14, 0),       V(0, 14, 260),     V(0, 15, 520),
            V(90, 20, 740),    V(320, 32, 830),   V(560, 36, 740),
            V(700, 28, 560),   V(880, 20, 440),   V(1110, 24, 440),
            V(1290, 32, 310),  V(1290, 38, 90),   V(1120, 32, -40),
            V(900, 22, -30),   V(720, 16, 80),    V(530, 16, 90),
            V(420, 22, -60),   V(440, 32, -270),  V(330, 34, -440),
            V(130, 26, -450),  V(10, 16, -270),
        },
                crests = new[] {
            V(0.055f, 5f, 44f), V(0.245f, 5f, 44f), V(0.57f, 4.5f, 44f),
        },
                pads = new[] { V(0.035f, 0, 0), V(0.215f, 4, 0), V(0.36f, -4, 0), V(0.447f, -3, 0), V(0.615f, 4, 0), V(0.735f, -4, 0), V(0.955f, 3, 0) },
                sides = new[] { new Side("UNDERPASS", 1, 0.180f, 0.281f, 185f, 27f, -7f, 0f), new Side("SKYWAY", -1, 0.455f, 0.557f, 190f, 25f, 7f, 2.2f), new Side("ALLEY", 1, 0.774f, 0.880f, 190f, 27f, 0f, 0f) },
            },
            // Out along the quay, round the basins, back over the harbour mouth on a bridge. Straights and square corners.
            new Layout
            {
                key = "harbour", name = "BREAKWATER",
                points = new[]
                {
                    V(0, 9, 0), V(0, 9, 230), V(0, 9, 460), V(40, 9, 640), V(200, 9, 700), V(340, 9, 610), V(380, 9, 440),
                    V(500, 10, 330), V(650, 11, 420), V(690, 12, 600), V(810, 14, 720), V(990, 16, 700), V(1090, 20, 550),
                    V(1100, 30, 340), V(1090, 40, 110), V(1060, 34, -120), V(940, 20, -280), V(740, 11, -300), V(600, 9, -190),
                    V(440, 9, -120), V(300, 9, -220), V(170, 9, -330), V(30, 9, -230),
                },
                crests = new[] { V(0.07f, 4f, 44f), V(0.30f, 4.5f, 44f), V(0.80f, 4.5f, 44f) },
                pads = new[] { V(0.035f, 0, 0), V(0.245f, 3, 0), V(0.42f, -4, 0), V(0.525f, 4, 0), V(0.60f, -4, 0), V(0.93f, 3, 0) },
                sides = new[]
                {
                    new Side("DRY DOCK", 1, 0.105f, 0.205f, 180f, 27f, -5f, 0f),
                    new Side("CRANEWAY", -1, 0.325f, 0.43f, 185f, 25f, 8f, 2.2f),
                    new Side("STACKS", 1, 0.755f, 0.86f, 185f, 27f, 0f, 0f),
                },
            },
            // Up the mountain in hairpins, over the top, and all the way down in one go.
            new Layout
            {
                key = "pass", name = "SWITCHBACK",
                points = new[]
                {
                    V(0, 14, 0), V(-10, 16, 220), V(20, 22, 420), V(150, 32, 520), V(270, 40, 430), V(280, 48, 260), V(370, 58, 130),
                    V(500, 66, 190), V(520, 76, 370), V(530, 88, 560), V(640, 100, 680), V(770, 110, 600), V(780, 120, 410),
                    V(800, 130, 210), V(920, 140, 100), V(1060, 146, 180), V(1090, 150, 370), V(1190, 146, 540), V(1360, 132, 510),
                    V(1420, 114, 340), V(1370, 98, 130), V(1240, 84, -60), V(1060, 72, -210), V(840, 60, -240), V(640, 48, -170),
                    V(440, 36, -200), V(250, 24, -300), V(70, 16, -230),
                },
                crests = new[] { V(0.04f, 3.5f, 44f), V(0.545f, 6f, 50f), V(0.80f, 6f, 48f) },
                pads = new[] { V(0.06f, 0, 0), V(0.215f, -3, 0), V(0.44f, 3, 0), V(0.605f, 0, 0), V(0.74f, 4, 0), V(0.95f, -3, 0) },
                sides = new[]
                {
                    new Side("OLD MINE", -1, 0.085f, 0.180f, 185f, 27f, -5f, 0f),
                    new Side("RIDGE", -1, 0.62f, 0.72f, 190f, 25f, 8f, 2.4f),
                    new Side("PINES", 1, 0.82f, 0.915f, 190f, 27f, 0f, 0f),
                },
            },
            // Flat out over the plain, through a gorge, and off the edge of the mesa.
            new Layout
            {
                key = "mesa", name = "RED MESA",
                points = new[]
                {
                    V(0, 16, 0), V(0, 16, 300), V(20, 18, 620), V(110, 24, 920), V(330, 34, 1080), V(600, 44, 1060), V(820, 52, 920),
                    V(980, 58, 730), V(1200, 60, 640), V(1440, 58, 700), V(1640, 50, 620), V(1720, 40, 410), V(1640, 32, 200),
                    V(1440, 28, 110), V(1200, 30, 150), V(990, 32, 60), V(880, 28, -130), V(700, 22, -270), V(460, 18, -260),
                    V(260, 16, -330), V(80, 16, -260),
                },
                crests = new[] { V(0.075f, 5f, 46f), V(0.325f, 7f, 52f), V(0.585f, 5f, 46f), V(0.84f, 5f, 46f) },
                pads = new[] { V(0.03f, 0, 0), V(0.12f, 4, 0), V(0.31f, 0, 0), V(0.43f, -4, 0), V(0.57f, 3, 0), V(0.82f, 0, 0), V(0.955f, -3, 0) },
                sides = new[]
                {
                    new Side("CULVERT", 1, 0.170f, 0.265f, 190f, 27f, -5f, 0f),
                    new Side("THE ARCH", -1, 0.445f, 0.54f, 190f, 25f, 9f, 2.6f),
                    new Side("SLOT", 1, 0.69f, 0.785f, 190f, 27f, 0f, 0f),
                },
            },
            // A ring in orbit that crosses over itself. Short, and leaning all the way.
            new Layout
            {
                key = "orbit", name = "HIGH ORBIT",
                points = new[]
                {
                    V(0, 60, 0), V(110, 60, 180), V(230, 62, 350), V(400, 70, 470), V(610, 80, 470), V(770, 88, 340), V(800, 92, 130),
                    V(690, 92, -40), V(500, 92, -110), V(310, 94, -40), V(130, 96, 110), V(-40, 96, 270), V(-230, 90, 390),
                    V(-440, 82, 370), V(-580, 74, 210), V(-590, 68, 0), V(-470, 64, -170), V(-280, 60, -230), V(-110, 60, -150),
                },
                crests = new[] { V(0.255f, 5f, 44f), V(0.70f, 5f, 44f) },
                pads = new[] { V(0.03f, 0, 0), V(0.125f, 4, 0), V(0.27f, -3, 0), V(0.445f, 0, 0), V(0.62f, 4, 0), V(0.72f, 0, 0), V(0.93f, -4, 0) },
                sides = new[]
                {
                    new Side("AIRLOCK", 1, 0.145f, 0.245f, 170f, 27f, -6f, 0f),
                    new Side("SOLAR SAIL", -1, 0.29f, 0.39f, 170f, 25f, 7f, 2.0f),
                    new Side("CARGO BAY", 1, 0.76f, 0.87f, 170f, 27f, 0f, 0f),
                },
            },
        };
    }
}
