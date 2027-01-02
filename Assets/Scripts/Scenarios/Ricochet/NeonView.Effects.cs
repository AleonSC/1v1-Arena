using Neon.Sim;
using UnityEngine;

namespace Neon
{
    public sealed partial class NeonView
    {
        /// <summary>A spark (it runs along its way) or a bit of something, that flies, falls and goes out.</summary>
        struct Bit { public Vector3 At, Way; public Color C; public float Life, Lasts, Size, Bright, Falls, Drag; public int Kind; public float Seed; }
        /// <summary>A ring that opens up. Way 0: it faces whoever looks.</summary>
        struct Wave { public Vector3 At, Way; public Color C; public float Life, Lasts, From, To, Bright; public int Kind; }

        readonly Bit[] bits = new Bit[700];
        readonly Wave[] waves = new Wave[60];
        int nextBit, nextWave;

        static float Any(float a, float b) => Random.Range(a, b);
        static Vector3 Anywhere => Random.onUnitSphere;
        static bool Watched(int player) => GameManager.ViewportFor(player).HasValue;

        void Throw(int kind, Vector3 at, Vector3 way, Color c, float size, float lasts, float bright, float falls = 0f, float drag = 1.5f)
        {
            bits[nextBit] = new Bit { Kind = kind, At = at, Way = way, C = c, Size = size, Life = lasts, Lasts = lasts, Bright = bright, Falls = falls, Drag = drag, Seed = Random.value };
            nextBit = (nextBit + 1) % bits.Length;
        }

        void Ring(Vector3 at, Vector3 way, Color c, float from, float to, float lasts, float bright, int kind = NeonGlow.Ring)
        {
            waves[nextWave] = new Wave { At = at, Way = way, C = c, From = from, To = to, Life = lasts, Lasts = lasts, Bright = bright, Kind = kind };
            nextWave = (nextWave + 1) % waves.Length;
        }

        /// <summary>Sparks and little squares, off to one side.</summary>
        void Burst(Vector3 at, Vector3 way, Color c, int sparks, int squares, float fast)
        {
            for (int k = 0; k < sparks; k++)
            {
                var v = (Anywhere + way * 0.9f).normalized * fast * Any(0.35f, 1f);
                Throw(NeonGlow.Spark, at + v * 0.02f, v, k % 4 == 0 ? NeonLook.White : c, Any(0.007f, 0.016f), Any(0.18f, 0.55f), 1.0f, 9f, 2.2f);
            }
            for (int k = 0; k < squares; k++)
            {
                var v = (Anywhere + way * 0.8f).normalized * fast * Any(0.10f, 0.55f);
                Throw(NeonGlow.Bit, at + Anywhere * 0.10f + v * 0.02f, v, c, Any(0.016f, 0.048f), Any(0.4f, 1.1f), 0.9f, Any(1f, 7f), 1.8f);
            }
        }

        void Sparks(float dt)
        {
            for (int k = 0; k < bits.Length; k++)
            {
                ref var b = ref bits[k];
                if (b.Life <= 0f) continue;
                b.Life -= dt;
                b.Way *= Mathf.Exp(-b.Drag * dt);
                b.Way.y -= b.Falls * dt;
                b.At += b.Way * dt;
                if (b.At.y < 0.02f) { b.At.y = 0.02f; b.Way = new Vector3(b.Way.x * 0.7f, Mathf.Abs(b.Way.y) * 0.45f, b.Way.z * 0.7f); }
                float left = Mathf.Clamp01(b.Life / b.Lasts);
                if (b.Kind == NeonGlow.Spark) glow.Line(b.At - b.Way * 0.045f, b.At, b.Size, b.Size, b.C, b.Bright * left, NeonGlow.Spark);
                else glow.Dot(b.At, b.Size * (0.4f + 0.6f * left), b.C, b.Bright * Mathf.Min(1f, left * 2f), b.Kind, b.Seed);
            }
            for (int k = 0; k < waves.Length; k++)
            {
                ref var w = ref waves[k];
                if (w.Life <= 0f) continue;
                w.Life -= dt;
                float u = 1f - Mathf.Clamp01(w.Life / w.Lasts), open = 1f - (1f - u) * (1f - u) * (1f - u), size = Mathf.Lerp(w.From, w.To, open), bright = w.Bright * (1f - u) * (1f - u);
                if (w.Way == Vector3.zero) glow.Dot(w.At, size, w.C, bright, w.Kind, 0f, u); else glow.Flat(w.At, w.Way, size, w.C, bright, w.Kind, 0f, u);
            }
        }

        // ---------------------------------------------------------------- what has happened

        public void Happen(Game g, Sim.Event e)
        {
            int who = Mathf.Clamp(e.Who, 0, 1), other = 1 - who;
            var c = NeonLook.Of(who); var rival = NeonLook.Of(other);
            float speed = e.Way.magnitude;
            Vector3 way = speed > 0.01f ? e.Way / speed : Vector3.zero;
            switch (e.Kind)
            {
                case Ev.Throw:
                    float hard = Mathf.InverseLerp(Rules.Slow, Rules.Fast, speed);
                    Ring(e.At, way, c, 0.10f, 0.45f + 0.75f * hard, 0.32f, 1.6f);
                    Ring(e.At + way * 0.5f, way, c, 0.06f, 0.30f + 0.40f * hard, 0.28f, 1.2f);
                    Burst(e.At, -way * 0.4f, c, 6 + (int)(12f * hard), 4, 5f);
                    eyes[who].Bump(way * (0.04f + 0.08f * hard));
                    break;
                case Ev.Bounce:
                    float fast = g.Balls[Mathf.Clamp(e.N, 0, Balls - 1)].Vel.magnitude;
                    NeonLook.Strike(e.At, c, 0.7f + 0.5f * Mathf.InverseLerp(12f, 33f, fast));
                    Ring(e.At + way * 0.03f, way, c, 0.10f, 0.95f, 0.42f, 1.5f);
                    Ring(e.At + way * 0.03f, way, NeonLook.White, 0.05f, 0.42f, 0.24f, 0.84f);
                    Burst(e.At + way * 0.05f, way, c, 12, 9, 7f);
                    for (int i = 0; i < 2; i++) { float far = (Eye(i).transform.position - e.At).magnitude; if (far < 5f) eyes[i].Bump(way * 0.10f * (1f - far / 5f)); }
                    break;
                case Ev.Fizz:
                    NeonLook.Strike(e.At, Color.Lerp(c, NeonLook.White, 0.7f), 0.45f);
                    Ring(e.At, Vector3.zero, NeonLook.White, 0.5f, 0.12f, 0.3f, 0.60f);
                    Burst(e.At, way, NeonLook.White, 4, 12, 3f);
                    break;
                case Ev.Pick:
                    Ring(e.At, Vector3.up, c, 0.55f, 0.15f, 0.28f, 1.3f);
                    Ring(new Vector3(e.At.x, 0.02f, e.At.z), Vector3.up, c, 0.1f, 0.8f, 0.35f, 0.9f);
                    break;
                case Ev.Back:
                    SinceBack[who] = 0f;
                    Bodies[who].Heat(0.6f);
                    Ring(e.At, Vector3.zero, c, 0.7f, 0.2f, 0.3f, 1.4f);
                    break;
                case Ev.Catch:
                    SinceCatch[who] = 0f; SinceCaught[other] = 0f;
                    crowd = 1f;
                    Bodies[who].Heat(1.2f); Bodies[other].Flash(0.45f); Bodies[other].Strike(Bodies[other].Heart);
                    var front = Court.Way(who, 0f, 0f);
                    Ring(e.At, front, c, 0.25f, 1.3f, 0.55f, 1.6f, NeonGlow.Shield);
                    Ring(e.At, Vector3.zero, NeonLook.White, 0.2f, 1.6f, 0.35f, 0.96f);
                    Ring(e.At, front, rival, 0.9f, 0.1f, 0.3f, 1.8f);
                    Burst(e.At, front * 0.5f, NeonLook.White, 26, 10, 7f);
                    eyes[who].Bump(-front * 0.16f);
                    break;
                case Ev.Bat:
                    SinceBat[who] = 0f;
                    Ring(e.At, way, c, 0.15f, 1.1f, 0.4f, 1.8f);
                    Ring(e.At, Vector3.zero, NeonLook.White, 0.1f, 0.8f, 0.2f, 2f);
                    Burst(e.At, way, NeonLook.White, 22, 12, 9f);
                    Bodies[who].Heat(0.7f);
                    eyes[who].Bump(-way * 0.12f);
                    break;
                case Ev.Hit:
                    SinceHurt[who] = 0f; SinceHit[other] = 0f;
                    Banks[other] = g.Balls[Mathf.Clamp(e.N, 0, Balls - 1)].Hits;
                    crowd = 1f; lightning = 1f;
                    Bodies[who].Strike(e.At); Bodies[who].Flash(0.45f);
                    Ring(e.At, Vector3.zero, NeonLook.White, 0.15f, 1.4f, 0.24f, 0.90f);
                    Ring(e.At, Vector3.zero, rival, 0.2f, 2.4f, 0.6f, 1.3f);
                    Burst(e.At, way * 0.7f, c, 30, 44, 8f);
                    Burst(e.At, -way * 0.4f, rival, 14, 6, 9f);
                    eyes[who].Bump(way * 0.42f); eyes[other].Bump(way * 0.06f);
                    break;
                case Ev.Out:
                    lightning = 1f;
                    Bodies[who].Shatter(e.At - way * 0.3f, way);
                    Ring(e.At, Vector3.zero, NeonLook.White, 0.3f, 4.2f, 0.7f, 1.44f);
                    Ring(e.At, Vector3.up, c, 0.3f, 6f, 1.3f, 1.4f);
                    Burst(e.At, way * 0.5f, c, 70, 90, 11f);
                    NeonLook.Strike(new Vector3(e.At.x, 0f, e.At.z), c, 2.2f);
                    NeonLook.Strike(new Vector3(e.At.x, Rules.High, e.At.z), c, 1.4f);
                    break;
                case Ev.Dodge:
                    var foot = g.R[who].Root + Vector3.up * 0.02f;
                    Ring(foot, Vector3.up, c, 0.15f, e.N == (int)Act.Hop || e.N == (int)Act.Flip ? 1.5f : 0.9f, 0.45f, 1.3f);
                    for (int k = 0; k < 8; k++) Throw(NeonGlow.Bit, foot + new Vector3(Any(-0.3f, 0.3f), 0.03f, Any(-0.3f, 0.3f)), -way * Any(0.5f, 2.5f) + Vector3.up * Any(0.6f, 2.2f), c, Any(0.015f, 0.04f), Any(0.3f, 0.7f), 1.1f, 5f);
                    break;
                case Ev.Plant:
                    Ring(g.R[who].Root + Vector3.up * 0.02f, Vector3.up, c, 1.4f, 0.6f, 0.16f, 1.1f);
                    break;
                case Ev.Coming: slow[who] = 1f; break;
                case Ev.Close:
                    SinceClose[who] = 0f;
                    crowd = Mathf.Max(crowd, 0.75f);
                    Ring(e.At, way, rival, 0.12f, 0.75f, 0.4f, 1.3f);
                    for (int k = 0; k < 10; k++) Throw(NeonGlow.Spark, e.At + Anywhere * 0.1f, way * Any(3f, 8f) + Anywhere * 1.5f, rival, Any(0.008f, 0.016f), Any(0.15f, 0.4f), 1.4f, 2f);
                    break;
                case Ev.Empty: SinceEmpty[who] = 0f; break;
                case Ev.Lost: SinceLost[who] = 0f; Ring(e.At, Vector3.zero, NeonLook.White, 0.6f, 0.05f, 0.3f, 0.84f); Burst(e.At, Vector3.up, NeonLook.White, 0, 22, 3f); break;
                case Ev.Drop:
                    var over = new Vector3(e.At.x, Rules.High, e.At.z);
                    NeonLook.Strike(over, NeonLook.White, 0.8f);
                    Ring(over, Vector3.down, NeonLook.White, 0.1f, 1f, 0.5f, 0.72f);
                    Ring(new Vector3(e.At.x, 0.02f, e.At.z), Vector3.up, NeonLook.White, 1.2f, 0.2f, 0.7f, 0.60f);
                    break;
                case Ev.Rush: SinceRush = 0f; crowd = 1f; lightning = 1f; break;
                case Ev.Sudden: SinceSudden = 0f; crowd = 1f; lightning = 1f; for (int i = 0; i < 2; i++) { Bodies[i].Flash(0.7f); Bodies[i].Strike(Bodies[i].Heart); } break;
                case Ev.Won: SinceOver = 0f; crowd = 1f; break;
            }
            audio.Happen(g, e, eyes);
        }
    }
}
