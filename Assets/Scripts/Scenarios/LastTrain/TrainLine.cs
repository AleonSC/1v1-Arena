using Train.Sim;
using UnityEngine;

namespace Train
{
    /// <summary>Where a gunman's feet are, and which way they look. Only sums in here.</summary>
    public struct Stand
    {
        public Vector3 At;
        /// <summary>Degrees: 0 looks towards the engine, 180 towards the back.</summary>
        public float Face;
        /// <summary>Metres run so far, for the legs, and whether they run (0 to 1) or are in the air.</summary>
        public float Run, Running, Leaping;
    }

    /// <summary>
    /// The train in metres: it stands still, and the desert goes past. Nought is the middle of the last carriage's roof, z is the way
    /// it drives. See cars.py for the same lengths. Stand() turns half steps on a Board into places.
    /// </summary>
    public static class TrainLine
    {
        public const float Pace = 1.7f, Aside = 0.42f, Rail = -4.3f, Ground = -4.95f, Gravity = 9.8f;
        /// <summary>How fast the desert goes by, and how long the tunnel is (see Ridge() in desert.py) and high over the roof.</summary>
        public const float Speed = 26f, TunnelLong = 16f, TunnelHigh = 1.22f;
        public static readonly string[] Names = { "Boxcar", "Coach", "Express" };
        public static readonly float[] Long = { 10.6f, 11.0f, 9.4f }, Middle = { 0f, 11.8f, 23.0f };
        public const float EngineAt = 28.3f, EngineEnd = 43f;

        public static int Way(int who) => who == 0 ? 1 : -1;
        public static float Along(int carriage, int room, int at) => Middle[carriage] + (at - room) * 0.5f * Pace;
        public static float Along(int carriage, Board b, int who) => Along(carriage, b.Room, b.At(who));
        public static float Across(int who, int side) => Way(who) * side * Aside;

        public static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
        public static float Part(float from, float to, float t) => Mathf.Clamp01((t - from) / (to - from));

        /// <summary>How far a carriage has fallen behind, so many seconds after it was let go.</summary>
        public static float Behind(float since) => since <= 0f ? 0f : -0.9f * since * since;

        /// <summary>loose: how far the carriage they are leaving has fallen behind.</summary>
        public static Stand Stand(TrainState s, int who, float loose)
        {
            int way = Way(who);
            var stand = new Stand { Face = who == 0 ? 0f : 180f };
            if (s.Stage == Stage.Shift) return Shift(s, who, loose);
            if (!s.Showing) { stand.At = new Vector3(Across(who, s.Board.Side(who)), 0f, Along(s.Carriage, s.Board, who)); return stand; }

            var b = s.Beats[s.Beat(out float t)];
            float from = Along(s.Carriage, b.Before, who), met = Along(s.Carriage, b.Before.Room, b.Reached(who)), to = Along(s.Carriage, b.After, who);
            float x = Across(who, b.Before.Side(who)), y = 0f, z = from;
            var hurt = b.Hurt(who);
            if (b.Move(who) == Move.Switch)
            {
                float k = Smooth(Part(0.08f, Rules.ThereAt, t));
                x = Mathf.Lerp(x, Across(who, b.After.Side(who)), k);
                y = 0.17f * 4f * k * (1f - k);
            }
            else if (b.Move(who) == Move.Kick)
            {
                if (hurt == Hurt.Shot) z = from + way * (0.55f * Smooth(Part(0.05f, Rules.ShotAt, t)) - 0.55f * Smooth(Part(Rules.ShotAt, Rules.ShotAt + 0.3f, t)));
                else
                {
                    // In, right up to the other one, and back to where the step ended.
                    float into = Mathf.Pow(Part(0.05f, Rules.KickAt, t), 1.15f), back = Smooth(Part(0.95f, 1.35f, t));
                    bool close = Mathf.Abs(b.Met1 - b.Met0) <= 2;
                    float lunge = b.Clash ? 0.42f : close ? 0.80f : 0.35f;
                    z = Mathf.Lerp(from, met + way * lunge, into) - way * lunge * back;
                    stand.Run = Mathf.Abs(z - from);
                    stand.Running = 1f - Smooth(Part(0.24f, 0.42f, t));
                    if (close && !b.Clash) x = Mathf.Lerp(x, Across(1 - who, b.Before.Side(1 - who)), Smooth(Part(0.12f, 0.55f, t)) * (1f - back) * 0.85f);
                }
            }
            // Sent flying.
            if (hurt == Hurt.Kicked || b.Clash)
            {
                float k = Part(Rules.KickAt, Rules.KickAt + 0.42f, t);
                if (t >= Rules.KickAt) z = Mathf.Lerp(b.Clash ? met + way * 0.42f : z, to, 1f - (1f - k) * (1f - k));
                y += 0.34f * 4f * k * (1f - k);
            }
            else if (hurt == Hurt.Shot) z -= way * 0.22f * Smooth(Part(Rules.ShotAt, Rules.ShotAt + 0.2f, t)) * (1f - Smooth(Part(1.05f, 1.4f, t)));
            else if (hurt == Hurt.Struck) z -= 0.55f * Smooth(Part(Rules.TunnelAt, Rules.TunnelAt + 0.2f, t)) * (1f - Smooth(Part(1.38f, 1.75f, t))); // the way the tunnel goes, whoever it is
            stand.At = new Vector3(x, y, z);
            return stand;
        }

        /// <summary>A run along the roof, a leap over the gap, and on to their own end of the next carriage. The one in front goes first.</summary>
        static Stand Shift(TrainState s, int who, float loose)
        {
            int next = s.Carriage, old = next - 1;
            var last = s.Beats[Mathf.Max(0, s.BeatCount - 1)].After;
            float t = s.Since, leap = who == 0 ? 1.65f : 1.15f, land = leap + 0.6f, there = who == 0 ? 2.8f : 3.0f, go = 0.45f;
            float z0 = Along(old, last, who), edge = Middle[old] + Long[old] * 0.5f - 0.15f, z1 = Middle[next] - Long[next] * 0.5f + 0.5f, z2 = Along(next, s.Board, who);
            float x = Mathf.Lerp(Across(who, last.Side(who)), Across(who, s.Board.Side(who)), Part(land, there, t));
            var stand = new Stand();
            float z, y = 0f;
            if (t < leap) { float k = Part(go, leap, t); z = Mathf.Lerp(z0, edge, k * k * (1.6f - 0.6f * k)) + loose; stand.Run = z - loose - z0; }
            else if (t < land)
            {
                float k = Part(leap, land, t);
                z = Mathf.Lerp(edge + loose, z1, k); y = 0.62f * 4f * k * (1f - k);
                stand.Leaping = Smooth(Mathf.Min(k, 1f - k) * 4f); stand.Run = edge - z0;
            }
            else { float k = Part(land, there, t); z = Mathf.Lerp(z1, z2, 1f - (1f - k) * (1f - k)); stand.Run = edge - z0 + z - z1; }
            stand.Running = Smooth(Part(go - 0.1f, go + 0.15f, t)) * (1f - Smooth(Part(there - 0.45f, there - 0.05f, t)));
            stand.At = new Vector3(x, y, z);
            stand.Face = who == 0 ? 0f : 180f - 180f * Smooth(Part(0.2f, 0.55f, t)) + 180f * Smooth(Part(there - 0.25f, there + 0.25f, t));
            return stand;
        }
    }
}
