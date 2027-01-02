using System.Collections.Generic;
using UnityEngine;

namespace Watch
{
    /// <summary>Where the pieces of the picture of the room belong, and where it stands. Written by Art/YouWatchIt/pack.py.</summary>
    public static class WatchBoxes
    {
        /// <summary>The whole room: so many dots, this many degrees to either side, and from so far down to so far up.</summary>
        public const int Wide = 4096, High = 2560, Gap = 16;
        public const float Side = 60f, Low = -47f, Top = 28f;

        /// <summary>Metres to the right of you and ahead of you, for each step it can be away from you: 0 to 20.</summary>
        public static readonly Vector2[] Way =
        {
            new Vector2(0.16f, 1.24f), new Vector2(0.211f, 1.413f), new Vector2(0.262f, 1.586f), new Vector2(0.314f, 1.759f), new Vector2(0.365f, 1.932f),
            new Vector2(0.406f, 2.108f), new Vector2(0.445f, 2.284f), new Vector2(0.485f, 2.46f), new Vector2(0.524f, 2.636f), new Vector2(0.525f, 2.809f),
            new Vector2(0.454f, 2.975f), new Vector2(0.383f, 3.141f), new Vector2(0.311f, 3.307f), new Vector2(0.228f, 3.461f), new Vector2(0.068f, 3.543f),
            new Vector2(-0.093f, 3.626f), new Vector2(-0.254f, 3.708f), new Vector2(-0.414f, 3.79f), new Vector2(-0.577f, 3.869f), new Vector2(-0.748f, 3.924f),
            new Vector2(-0.92f, 3.98f),
        };

        /// <summary>From the top left corner. First as player 1 sees it, then as player 2 does.</summary>
        public static readonly Dictionary<string, RectInt>[] All =
        {
            new Dictionary<string, RectInt>
            {
                { "gone", new RectInt(1164, 796, 672, 656) },
                { "it0-10", new RectInt(2092, 712, 488, 1148) },
                { "it1-01", new RectInt(1448, 580, 1772, 1580) },
                { "it1-02", new RectInt(1804, 592, 1112, 1352) },
                { "it1-03", new RectInt(1828, 596, 1076, 1348) },
                { "it1-04", new RectInt(1920, 624, 848, 1312) },
                { "it1-05", new RectInt(1980, 648, 872, 1272) },
                { "it1-06", new RectInt(2080, 656, 652, 1208) },
                { "it1-07", new RectInt(2068, 684, 652, 1224) },
                { "it1-08", new RectInt(2168, 688, 676, 1176) },
                { "it1-09", new RectInt(2156, 704, 516, 1204) },
                { "it1-10", new RectInt(2088, 708, 508, 1152) },
                { "it1-11", new RectInt(2048, 712, 480, 1148) },
                { "it1-12", new RectInt(2004, 728, 572, 1132) },
                { "it1-13", new RectInt(1956, 740, 448, 1044) },
                { "it1-14", new RectInt(1868, 732, 440, 1052) },
                { "it1-15", new RectInt(1784, 744, 436, 1120) },
                { "it1-16", new RectInt(1704, 740, 428, 1124) },
                { "it1-17", new RectInt(1604, 748, 444, 1096) },
                { "it1-18", new RectInt(1556, 748, 412, 1080) },
                { "it1-19", new RectInt(1480, 772, 404, 1040) },
                { "it2-01", new RectInt(1872, 560, 900, 1384) },
                { "it2-02", new RectInt(1952, 560, 816, 1384) },
                { "it2-03", new RectInt(2016, 604, 748, 1336) },
                { "it2-04", new RectInt(2064, 620, 696, 1324) },
                { "it2-05", new RectInt(2092, 664, 652, 1196) },
                { "it2-06", new RectInt(1936, 672, 796, 1272) },
                { "it2-07", new RectInt(2140, 676, 584, 1268) },
                { "it2-08", new RectInt(2160, 708, 556, 1236) },
                { "it2-09", new RectInt(2148, 700, 532, 1160) },
                { "it2-10", new RectInt(2092, 728, 512, 1132) },
                { "it2-11", new RectInt(2044, 720, 488, 1140) },
                { "it2-12", new RectInt(1904, 732, 568, 1116) },
                { "it2-13", new RectInt(1952, 748, 456, 1036) },
                { "it2-14", new RectInt(1784, 756, 524, 1108) },
                { "it2-15", new RectInt(1724, 760, 488, 1104) },
                { "it2-16", new RectInt(1556, 764, 564, 1100) },
                { "it2-17", new RectInt(1612, 764, 416, 1092) },
                { "it2-18", new RectInt(1440, 776, 504, 1064) },
                { "it2-19", new RectInt(1392, 808, 456, 1008) },
                { "lift", new RectInt(1164, 796, 672, 656) },
                { "out", new RectInt(1164, 796, 672, 656) },
                { "pick0", new RectInt(1164, 796, 672, 656) },
                { "pick1", new RectInt(1164, 796, 672, 656) },
                { "pick2", new RectInt(1164, 796, 672, 656) },
                { "watch", new RectInt(1164, 796, 672, 656) },
            },
            new Dictionary<string, RectInt>
            {
                { "gone", new RectInt(1164, 796, 672, 656) },
                { "it0-10", new RectInt(2092, 712, 488, 1152) },
                { "it1-01", new RectInt(1448, 580, 1772, 1580) },
                { "it1-02", new RectInt(1804, 592, 1096, 1352) },
                { "it1-03", new RectInt(1828, 596, 1092, 1844) },
                { "it1-04", new RectInt(1920, 624, 848, 1308) },
                { "it1-05", new RectInt(1980, 648, 868, 1252) },
                { "it1-06", new RectInt(2080, 656, 652, 1208) },
                { "it1-07", new RectInt(2068, 684, 652, 1240) },
                { "it1-08", new RectInt(2168, 688, 676, 1176) },
                { "it1-09", new RectInt(2156, 704, 516, 1220) },
                { "it1-10", new RectInt(2088, 708, 508, 1216) },
                { "it1-11", new RectInt(2048, 712, 480, 1148) },
                { "it1-12", new RectInt(2004, 728, 572, 1132) },
                { "it1-13", new RectInt(1956, 740, 448, 1088) },
                { "it1-14", new RectInt(1868, 732, 440, 1048) },
                { "it1-15", new RectInt(1784, 744, 436, 1124) },
                { "it1-16", new RectInt(1704, 740, 428, 1124) },
                { "it1-17", new RectInt(1604, 748, 444, 1096) },
                { "it1-18", new RectInt(1556, 748, 412, 1080) },
                { "it1-19", new RectInt(1480, 776, 404, 1036) },
                { "it2-01", new RectInt(1872, 560, 896, 1384) },
                { "it2-02", new RectInt(1952, 560, 816, 1384) },
                { "it2-03", new RectInt(2016, 604, 748, 1336) },
                { "it2-04", new RectInt(2064, 620, 696, 1316) },
                { "it2-05", new RectInt(2092, 664, 652, 1260) },
                { "it2-06", new RectInt(1936, 672, 796, 1192) },
                { "it2-07", new RectInt(2140, 676, 584, 1188) },
                { "it2-08", new RectInt(2160, 708, 556, 1236) },
                { "it2-09", new RectInt(2148, 700, 532, 1164) },
                { "it2-10", new RectInt(2092, 728, 512, 1132) },
                { "it2-11", new RectInt(2044, 720, 488, 1140) },
                { "it2-12", new RectInt(1904, 732, 568, 1112) },
                { "it2-13", new RectInt(1952, 748, 456, 1036) },
                { "it2-14", new RectInt(1784, 756, 524, 1112) },
                { "it2-15", new RectInt(1724, 760, 488, 1104) },
                { "it2-16", new RectInt(1556, 764, 564, 1100) },
                { "it2-17", new RectInt(1612, 764, 416, 1092) },
                { "it2-18", new RectInt(1440, 776, 504, 1064) },
                { "it2-19", new RectInt(1392, 808, 456, 1004) },
                { "lift", new RectInt(1164, 796, 672, 656) },
                { "out", new RectInt(1164, 796, 672, 656) },
                { "pick0", new RectInt(1164, 796, 672, 656) },
                { "pick1", new RectInt(1164, 796, 672, 656) },
                { "pick2", new RectInt(1164, 796, 672, 656) },
                { "watch", new RectInt(1164, 796, 672, 656) },
            },
        };
    }
}
