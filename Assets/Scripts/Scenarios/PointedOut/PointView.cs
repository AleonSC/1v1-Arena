using System.Collections.Generic;
using Foresight;
using Pointed.Sim;
using UnityEngine;

namespace Pointed
{
    /// <summary>
    /// What is on the screen: everybody where they are between two steps, the pointer over the hall, and from where all of it is seen.
    /// How that becomes a picture is in PointEye.cs. Whoever is nudged aside, walks off from the pointer, or jumps when it comes down
    /// next to them, does so only here: the game itself just knows about where they end up.
    /// </summary>
    public sealed class PointView : IPicture<Match>
    {
        const float Block = 1.05f;  // how big a cube of the pointer is
        const float Hang = 2.6f;    // how high it hangs over the floor
        const int Cell = 80;        // squares in which people look for who is next to them
        const float Square = 1.2f;

        public readonly PointEye Eye;
        public Match Game { get; private set; }
        /// <summary>Everybody, in the order of the crowd, and the one who hides.</summary>
        public Figure[] All = new Figure[0];
        public Figure Hider;
        /// <summary>Whether these are the eyes of the one who hides. Bare: without their own arms, for the menu's picture.</summary>
        public bool Hides, Bare;
        public Look Wears, Copied;
        public PointLens Lens { get; private set; }
        public float Fear { get; private set; }
        public float Clock { get; private set; }

        // The seeker's view
        public Vector2 Middle;
        public float Zoom = Far;
        public const float Far = 11f, Near = 22f;

        // The pointer
        public Vector3 PointerTip, PointerAcross, PointerUp, PointerFace, PointerLight;
        public bool IsGlass { get; private set; }
        /// <summary>Where it is over the floor, and how high.</summary>
        public Vector2 Pointer { get; private set; }
        float lift = Hang, turn;

        Vector2[] off = new Vector2[0];
        float[] hop = new float[0], swing = new float[0], step = new float[0];
        /// <summary>How long the pointer has been too near for somebody, which way they walk because of it, and how much they have turned that way.</summary>
        float[] fright = new float[0], away = new float[0], turned = new float[0];
        Vector2 lean; // from where the pointer is to whoever it comes down on
        readonly List<int>[] squares = new List<int>[Cell * Cell];
        Vector2 wasAt, wasPointer, at;
        float wasTime, body, gait, sway, yaw, pitch;
        public float Yaw => yaw;
        Slip hiderSlip, pointerSlip;

        public PointView(Transform parent)
        {
            PointShapes.Prepare(); PointInks.Prepare();
            for (int i = 0; i < squares.Length; i++) squares[i] = new List<int>();
            Eye = PointEye.New(parent, this);
        }

        public void Reset(Match g)
        {
            bool another = Game == null || Game.Crowd != g.Crowd;
            Game = g;
            Before(g);
            if (!another) return;
            int n = g.Crowd.All.Count;
            All = new Figure[n]; off = new Vector2[n]; hop = new float[n]; swing = new float[n]; step = new float[n];
            fright = new float[n]; away = new float[n]; turned = new float[n]; lean = Vector2.zero;
            hiderSlip = pointerSlip = default;
            Middle = Vector2.zero; Zoom = Far; Fear = 0f; lift = Hang;
            body = g.Yaw * Mathf.Deg2Rad; gait = sway = 0f;
            Copied = null;
        }

        // ---------------------------------------------------------------- between two steps

        /// <summary>How it was a step ago.</summary>
        public void Before(Match g) { wasAt = g.At; wasPointer = g.Pointer; wasTime = g.Time; }

        static Vector3 Flat(Vector2 v) => new Vector3(v.x, 0f, v.y);
        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);
        void IPicture<Match>.Mark(Match a, Match b, float t) { hiderSlip.Mark(Flat(Vector2.Lerp(a.At, b.At, t))); pointerSlip.Mark(Flat(Vector2.Lerp(a.Pointer, b.Pointer, t))); }
        void IPicture<Match>.Settle(Match a, Match b, float t) { hiderSlip.Settle(Flat(Vector2.Lerp(a.At, b.At, t)), 4f); pointerSlip.Settle(Flat(Vector2.Lerp(a.Pointer, b.Pointer, t)), 30f); }
        void IPicture<Match>.Fade(float left) { hiderSlip.Fade(left); pointerSlip.Fade(left); }

        /// <summary>Those next to where it came down jump.</summary>
        public void Happen(in Sim.Event e)
        {
            if (e.Kind != Ev.Miss) return;
            var from = e.N < All.Length ? All[e.N].At : e.At;
            for (int i = 0; i < All.Length; i++) if ((All[i].At - from).sqrMagnitude < 1.7f) hop[i] = 0.5f;
        }

        // ---------------------------------------------------------------- one picture

        /// <param name="hands">Whoever plays here: they see themselves turn at once.</param>
        /// <param name="blend">How far it is from the last step to this one.</param>
        public void Tick(Match g, Hands hands, float blend, float dt)
        {
            Clock += dt;
            Hides = hands != null && hands.Player == g.Hides;
            Eye.Player = Mathf.Max(0, hands != null ? hands.Player : 0);
            float time = Mathf.Lerp(wasTime, g.Time, blend);
            var was = at;
            at = Vector2.Lerp(wasAt, g.At, blend) + Flat(hiderSlip.By);
            Pointer = Vector2.Lerp(wasPointer, g.Pointer, blend) + Flat(pointerSlip.By);
            Wears = g.Looks;
            Copied = g.Copied < g.Crowd.All.Count ? g.Crowd.All[g.Copied].Look : null;

            Walk(g, was, dt);
            People(g, time, dt);
            Hang_(g, dt);

            int w = Screen.width, h = Screen.height;
            if (Hides)
            {
                yaw = hands.Yaw; pitch = hands.Pitch;
                Lens = PointLens.Hider(new Vector3(at.x + Mathf.Sin(yaw * Mathf.Deg2Rad) * 0.1f, 1.62f + Mathf.Abs(Mathf.Cos(gait)) * sway * 0.05f, at.y + Mathf.Cos(yaw * Mathf.Deg2Rad) * 0.1f), yaw, pitch, w, h);
            }
            else
            {
                if (g.Over) Middle = Vector2.Lerp(Middle, at, 1f - Mathf.Exp(-3.5f * Time.unscaledDeltaTime)); // there they were
                else if (hands == null)
                {
                    // Whoever only watches doesn't know what is on the seeker's screen: go along when the pointer nears the edge
                    var way = Pointer - Middle;
                    if (way.sqrMagnitude > 81f) Middle += way * (1f - Mathf.Exp(-0.9f * dt));
                }
                Lens = PointLens.Seeker(Middle, Zoom, w, h);
            }
        }

        /// <summary>The one who hides, as others see them: they walk like everybody else, until they run.</summary>
        void Walk(Match g, Vector2 was, float dt)
        {
            var way = at - was;
            float gone = way.magnitude, speed = dt > 0f ? gone / dt : 0f;
            if (speed > 0.25f && gone < 1f)
            {
                body = Mathf.Lerp(body, body + Mathf.DeltaAngle(body * Mathf.Rad2Deg, Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg) * Mathf.Deg2Rad, Mathf.Min(1f, dt * 8f));
                gait += gone * (speed > 3f ? 3.6f : 4.6f);
            }
            sway = Mathf.Lerp(sway, speed < 0.25f ? 0f : speed > 3f ? 0.95f : 0.55f, 1f - Mathf.Exp(-9f * dt));
            Hider = new Figure { At = at, Face = body, Size = 0.92f, Step = gait, Swing = sway };
        }

        /// <summary>Their own arms.</summary>
        public Figure Mine => new Figure { At = at, Face = yaw * Mathf.Deg2Rad, Size = 0.92f, Step = gait, Swing = sway, Arm = PointEye.Arms + pitch * Mathf.Deg2Rad };

        static int Of(float v) => Mathf.Clamp(Mathf.FloorToInt(v / Square) + Cell / 2, 0, Cell - 1);

        void People(Match g, float time, float dt)
        {
            var crowd = g.Crowd.All;
            foreach (var s in squares) s.Clear();
            for (int i = 0; i < All.Length; i++)
            {
                var v = crowd[i];
                ref var f = ref All[i];
                var home = v.At(time, out float face, out float walked);
                var before = f.At;
                f.At = home + off[i]; f.Face = face; f.Size = v.Size; f.Arm = 0f; f.Lift = 0f;
                float gone = Aside(g, v, i, home, before, dt);
                f.At = home + off[i];
                f.Face = face + Mathf.DeltaAngle(face * Mathf.Rad2Deg, away[i] * Mathf.Rad2Deg) * Mathf.Deg2Rad * turned[i];
                if (v.Way != null) { f.Step = walked * 4.6f + v.Mood; f.Swing = 0.55f; }
                else
                {
                    swing[i] = Mathf.Lerp(swing[i], gone > dt ? 0.55f : gone > 0f ? 0.4f : 0f, 1f - Mathf.Exp(-6f * dt));
                    step[i] += gone * 4.6f + dt * 0.4f;
                    f.Step = v.Mood + step[i]; f.Swing = swing[i];
                    if (v.Waves) f.Arm = -2.5f + Mathf.Sin(time * 5f + v.Mood) * 0.3f;
                }
                if (hop[i] > 0f) { hop[i] -= dt; f.Lift = Mathf.Max(0f, Mathf.Sin(hop[i] / 0.5f * Mathf.PI) * 0.7f); }
                squares[Of(f.At.x) + Cell * Of(f.At.y)].Add(i);
            }
            for (int i = 0; i < All.Length; i++) if (crowd[i].Way != null) Shove(crowd, All[i].At, 0.6f, i);
            if (Game.Speed > 0.2f || !g.Over) Shove(crowd, at, g.Speed > 2.6f ? Rules.NudgeRun : Rules.Nudge, -1);
        }

        /// <summary>
        /// One visitor walks off because of the pointer, as if they had been about to anyway: at a stroll, and never with their face to it. Or
        /// they go back to where they were before that, or before they were nudged. How far they went.
        /// </summary>
        float Aside(Match g, Visitor v, int i, Vector2 home, Vector2 before, float dt)
        {
            bool there = g.Glass <= 0f && !g.Over, minds = there && v.Shy > 0f && !(g.Stab > 0f && g.Target == i); // whoever it comes down on freezes
            var from = home + off[i] - Pointer;
            float far = from.magnitude, walks = 0f;
            bool near = there && far < (v.Shy > 0f ? v.Shy : Rules.Shy) + 0.6f;
            fright[i] = near ? fright[i] + dt : Mathf.Max(0f, Mathf.Min(fright[i], 1f) - dt);
            if (minds && far < v.Shy)
            {
                if (fright[i] > v.Startle)
                {
                    var way = far > 0.01f ? from / far : new Vector2(Mathf.Sin(v.Face), Mathf.Cos(v.Face));
                    float sin = Mathf.Sin(v.Slant), cos = Mathf.Cos(v.Slant);
                    way = new Vector2(way.x * cos + way.y * sin, way.y * cos - way.x * sin);
                    walks = Mathf.Min(v.Shy - far + 0.05f, dt * v.Leave);
                    off[i] = Hall.Out(home + off[i] + way * walks, Rules.Wide) - home;
                }
            }
            else
            {
                float gone = off[i].magnitude;
                if (gone > 0.12f)
                {
                    walks = Mathf.Min(gone, dt * 0.9f);
                    var to = off[i] * (1f - walks / gone);
                    // Not while it still hangs there
                    if (minds && (home + to - Pointer).sqrMagnitude < (v.Shy + 0.1f) * (v.Shy + 0.1f)) walks = 0f; else off[i] = to;
                }
            }
            // They look where they go. Standing near it, the other way, whether they dared to walk or not
            var went = home + off[i] - before;
            bool goes = walks > 0f && (near || off[i].sqrMagnitude > 0.16f), shuns = near && !goes && v.Way == null && fright[i] > 0.3f;
            if (goes && went.sqrMagnitude > 0.04f * dt * dt) Turn(i, Mathf.Atan2(went.x, went.y), dt);
            else if (shuns && far > 0.01f) Turn(i, Mathf.Atan2(from.x, from.y) + v.Slant, dt);
            turned[i] = Mathf.MoveTowards(turned[i], goes || shuns ? 1f : 0f, dt * 2.5f);
            return walks;
        }

        void Turn(int i, float to, float dt)
        {
            if (turned[i] <= 0f) away[i] = to;
            else away[i] += Mathf.DeltaAngle(away[i] * Mathf.Rad2Deg, to * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1f - Mathf.Exp(-7f * dt));
        }

        /// <summary>Those who stand make room.</summary>
        void Shove(List<Visitor> crowd, Vector2 from, float room, int who)
        {
            int x = Of(from.x), z = Of(from.y);
            for (int v = Mathf.Max(0, z - 1); v <= Mathf.Min(Cell - 1, z + 1); v++)
                for (int u = Mathf.Max(0, x - 1); u <= Mathf.Min(Cell - 1, x + 1); u++)
                {
                    var here = squares[u + Cell * v];
                    for (int k = 0; k < here.Count; k++)
                    {
                        int i = here[k];
                        if (i == who || crowd[i].Way != null) continue;
                        var way = All[i].At - from;
                        float far = way.magnitude;
                        if (far >= room) continue;
                        var by = far > 0.01f ? way * ((room - far) / far) : new Vector2(room, 0f);
                        off[i] += by; All[i].At += by;
                    }
                }
        }

        /// <summary>The pointer over the hall: it leans towards whoever hides, and comes down on whom it was clicked on.</summary>
        void Hang_(Match g, float dt)
        {
            var to = at - Pointer;
            float near = to.magnitude;
            IsGlass = g.Glass > 0f;
            // Whoever is clicked on may have stepped aside since: it comes down where they are
            if (g.Stab > 0f && g.Target < All.Length) lean = Vector2.Lerp(lean, All[g.Target].At - Pointer, Mathf.Clamp01(1.2f - g.Stab / Rules.Stab));
            else if (!IsGlass) lean *= Mathf.Exp(-6f * dt);
            var spot = Pointer + lean;
            if (g.Stab > 0f || g.End == End.Found)
            {
                float t = 1f - g.Stab / Rules.Stab;
                lift = g.End == End.Found ? Mathf.MoveTowards(lift, 0f, dt * 30f) : t < 0.45f ? Hang + t * 6f : Mathf.Max(0f, 5.3f * (1f - (t - 0.45f) / 0.55f));
                // On top of them it would be inside their eyes: right in front of those
                if (Hides && g.Target == Match.Hider) spot = Vector2.Lerp(Pointer, at + new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad)) * 1.7f, g.End == End.Found ? 1f : t);
            }
            else lift = Mathf.Lerp(lift, IsGlass ? 3.4f : Hang + 0.1f + Mathf.Sin(Clock * 1.7f) * 0.18f, Mathf.Min(1f, dt * 5f));
            if (near > 1.5f) turn += Mathf.DeltaAngle(turn * Mathf.Rad2Deg, Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg) * Mathf.Deg2Rad * Mathf.Min(1f, dt * 2.2f);
            Vector3 f = new Vector3(Mathf.Sin(turn), 0f, Mathf.Cos(turn)), up = (Vector3.up + f * 0.3f).normalized, face = (f - Vector3.up * 0.3f).normalized;
            if (IsGlass) { up = Vector3.up; face = new Vector3(Mathf.Sin(Clock * 1.5f), 0f, Mathf.Cos(Clock * 1.5f)); }
            PointerTip = new Vector3(spot.x, lift, spot.y);
            PointerAcross = Vector3.Cross(face, up) * Block; PointerUp = up * Block; PointerFace = face;
            PointerLight = (Vector3.up - f * 0.34f).normalized; // from behind it, so that its shadow comes first
            Fear = Mathf.Lerp(Fear, Mathf.Max(0f, 1f - near / 13f) * (g.Over ? 0.6f : IsGlass ? 0.35f : 1f), Mathf.Min(1f, dt * 4f));
        }

        public Matrix4x4 TicketAt(int i)
        {
            var t = Game.Crowd.Tickets[i];
            return Matrix4x4.TRS(new Vector3(t.x, 2.35f + Mathf.Sin(Clock * 2f + i) * 0.1f, t.y), Quaternion.Euler(0f, (Clock * 2f + i) * Mathf.Rad2Deg, 0f), Vector3.one * 1.15f);
        }

        // ---------------------------------------------------------------- the seeker's hand

        /// <summary>Which spot in the hall the cursor is at: at the height of somebody's chest.</summary>
        public Vector2 Over(Vector2 cursor) => Lens == null ? Vector2.zero : Lens.Over(cursor, 0.9f);

        /// <summary>Who is under the cursor, or Nobody.</summary>
        public int Under(Vector2 cursor)
        {
            if (Lens == null || Hides) return Match.Nobody;
            int best = Match.Nobody;
            float least = 14f;
            void Try(int who, Vector2 at)
            {
                Vector2 s = Lens.On(Flat(at));
                float dx = Mathf.Max(0f, Mathf.Abs(s.x - cursor.x) * Lens.Tall - 2f), up = (cursor.y - s.y) * Lens.Tall;
                if (dx > 12f || up < -4f || up > 1.75f * Zoom) return;
                float far = dx * 2f + Mathf.Abs(up - Zoom * 0.9f) * 0.5f;
                if (far < least) { least = far; best = who; }
            }
            for (int i = 0; i < All.Length; i++) Try(i, All[i].At);
            Try(Match.Hider, at);
            return best;
        }

        /// <summary>By dots of the screen, down is more than 0.</summary>
        public void Pan(Vector2 dots)
        {
            Middle += (PointLens.Right * dots.x + PointLens.Down * dots.y) / Zoom;
            Middle = new Vector2(Mathf.Clamp(Middle.x, -34f, 34f), Mathf.Clamp(Middle.y, -34f, 34f));
        }

        /// <summary>Closer or further away, with what is under the cursor staying there.</summary>
        public void Closer(bool near, Vector2 cursor)
        {
            float to = near ? Near : Far;
            if (Zoom == to || Lens == null) return;
            var a = Lens.Over(cursor, 0f);
            Zoom = to;
            Middle += a - PointLens.Seeker(Middle, Zoom, Screen.width, Screen.height).Over(cursor, 0f);
            Pan(Vector2.zero);
            Lens = PointLens.Seeker(Middle, Zoom, Screen.width, Screen.height);
        }

        /// <summary>Where the one who hides is, for the ring round them in the end.</summary>
        public Vector2 Found => at;
    }
}
