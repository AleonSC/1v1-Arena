using Racing.Procedural;
using Racing.Sim;
using UnityEngine;

namespace Racing
{
    /// <summary>One player's instruments: place, laps, times, rival, speed, boost, map and messages.</summary>
    public sealed class RaceHud
    {
        const float MapSize = 210;
        static readonly string[] Suffix = { "TH", "ST", "ND", "RD" };

        readonly Track track;
        readonly Texture2D map;
        readonly Vector3 mapOrigin;
        readonly float mapScale;
        readonly string[] message = { "", "" };
        readonly Color[] messageColor = new Color[Race.Players];
        readonly float[] messageLeft = new float[Race.Players], messageLength = { 1, 1 };

        public RaceHud(Track track)
        {
            this.track = track;
            map = Look.Tex(Pixels.Map(track, 320, out mapOrigin, out mapScale), 320);
        }

        public static string Format(float t)
        {
            int ms = Mathf.Max(0, Mathf.RoundToInt(t * 1000));
            return $"{ms / 60000}:{ms / 1000 % 60:00}.{ms % 1000:000}";
        }

        public void Message(int player, string text, float seconds, Color color)
        {
            message[player] = text;
            messageColor[player] = color;
            messageLeft[player] = messageLength[player] = seconds;
        }

        public void Reset() => messageLeft[0] = messageLeft[1] = 0;

        public void Update(float dt)
        {
            for (int i = 0; i < messageLeft.Length; i++) messageLeft[i] -= dt;
        }

        /// <param name="view">This player's part of the screen, in UI units.</param>
        public void Draw(RaceState state, int player, Rect view, float record)
        {
            PlayerState me = state.players[player];
            CarState car = state.cars[player];
            Color mine = Make.PlayerColors[player];
            bool right = view.x > 0; // in split screen, hug the outer edge, clear of the scoreboard

            float x = right ? view.xMax - 430 : view.x + 30;
            var align = right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            int place = Mathf.Max(1, (int)me.place), lap = Mathf.Min((int)me.laps + 1, Race.LapCount);
            UI.Text(new Rect(x, 16, 400, 100), place + Suffix[place < 4 ? place : 0], 84, mine, align, true, 3);
            UI.Text(new Rect(x, 112, 400, 40), $"LAP {lap} / {Race.LapCount}", 30, Color.white, align);
            UI.Text(new Rect(x, 150, 400, 36), Format(me.finish >= 0 ? me.finish : state.time - me.lapStart), 28, Color.white, align);
            string times = (me.laps > 0 ? "LAST " + Format(me.lastLap) : "") + (record > 0 ? (me.laps > 0 ? "   " : "") + "RECORD " + Format(record) : "");
            UI.Text(new Rect(x, 184, 400, 30), times, 20, UI.Muted, align, true, 1);

            int rival = 1 - player;
            float gap = state.cars[rival].pose.progress - car.pose.progress;
            string where = Mathf.Abs(gap) < 5 ? "alongside" : $"{Mathf.Abs(gap):0} m {(gap > 0 ? "ahead" : "behind")}";
            UI.Text(new Rect(x, 216, 400, 34), $"{Make.PlayerName(rival)} {where}", 22, Make.PlayerColors[rival], align, true, 1);

            // Speed and boost.
            float baseY = UI.H - 60;
            int kmh = Mathf.RoundToInt(car.Speed * 3.6f);
            UI.Text(new Rect(view.xMax - 350, baseY - 176, 320, 130), kmh.ToString(), 110, car.boosting ? Look.Cyan : Color.white, TextAnchor.MiddleRight, true, 3);
            UI.Text(new Rect(view.xMax - 350, baseY - 196, 320, 34), "KM/H", 22, Look.Cyan, TextAnchor.MiddleRight, true, 1);
            UI.Bar(new Rect(view.xMax - 350, baseY - 38, 320, 28), car.meter, car.boosting ? Color.white : car.drifting || car.drafting ? Look.Pink : Look.Cyan);

            // Map. Traffic first, so the players' dots are on top.
            var area = new Rect(view.x + 30, baseY - MapSize, MapSize, MapSize);
            UI.Image(area, map, new Color(1, 1, 1, 0.55f));
            for (int i = Race.CarCount - 1; i >= 0; i--)
            {
                Vector3 p = (track.At(state.cars[i].pose.progress).pos - mapOrigin) * mapScale;
                var at = new Vector2(area.x + p.x * MapSize, area.yMax - p.z * MapSize);
                if (i >= Race.Players) { UI.Circle(at, 5, new Color(1, 1, 1, 0.7f)); continue; }
                UI.Circle(at, i == player ? 11 : 9, Color.black);
                UI.Circle(at, i == player ? 9 : 7, Make.PlayerColors[i]);
            }

            if (messageLeft[player] > 0)
            {
                float k = messageLeft[player] / messageLength[player];
                int size = Mathf.RoundToInt((view.width < 1200 ? 72 : 100) * (1 + 0.6f * Mathf.Pow(k, 8)));
                UI.Text(new Rect(view.x, UI.H * 0.27f, view.width, 180), message[player], size, UI.Alpha(messageColor[player], Mathf.Clamp01(k * 3)), TextAnchor.MiddleCenter, true, 4);
            }
        }
    }
}
