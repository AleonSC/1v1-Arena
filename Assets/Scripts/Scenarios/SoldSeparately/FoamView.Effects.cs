using Den.Sim;
using Foam.Sim;
using UnityEngine;

namespace Foam
{
    public sealed partial class FoamView
    {
        /// <summary>Something drawn that flies, falls and goes away.</summary>
        struct Bit { public Vector3 At, Way; public Color C; public float Life, Lasts, Size, Grows, Much, Falls, Drag, Turn, Spin; public int Kind; }
        /// <summary>A dart that has done what it could: it falls and lies there, or sticks to somebody until the end of the turn.</summary>
        struct Spent { public Transform Is; public Vector3 At, Way, Spin; public Quaternion Turn; public bool Used, Rests, Floats; public int On; public Limb Limb; public Vector3 Off; public Quaternion OffTurn; public float Stuck; }

        const int MostSpent = 70;
        /// <summary>How far from its middle to its tip a dart that sticks to somebody touches them.</summary>
        const float Sunk = 0.030f;
        readonly Bit[] bits = new Bit[500];
        readonly Spent[] spent = new Spent[MostSpent];
        int nextBit, nextSpent;

        static float Any(float a, float b) => Random.Range(a, b);
        static Vector3 Anywhere => Random.onUnitSphere;

        void Throw(int kind, Vector3 at, Vector3 way, Color c, float size, float lasts, float much = 1f, float falls = 0f, float drag = 1.5f, float grows = 0f, float spin = 0f)
        {
            bits[nextBit] = new Bit { Kind = kind, At = at, Way = way, C = c, Size = size, Grows = grows, Life = lasts, Lasts = lasts, Much = much, Falls = falls, Drag = drag, Turn = Random.value, Spin = spin };
            nextBit = (nextBit + 1) % bits.Length;
        }

        void Bits(float dt)
        {
            for (int k = 0; k < bits.Length; k++)
            {
                ref var b = ref bits[k];
                if (b.Life <= 0f) continue;
                b.Life -= dt;
                b.Way *= Mathf.Exp(-b.Drag * dt);
                b.Way.y -= b.Falls * dt;
                b.At += b.Way * dt;
                b.Turn += b.Spin * dt;
                if (b.At.y < 0.01f && b.Falls > 0f) { b.At.y = 0.01f; b.Way = Vector3.zero; b.Spin = 0f; }
                float left = Mathf.Clamp01(b.Life / b.Lasts), u = 1f - left, open = 1f - left * left * left;
                float size = b.Size + b.Grows * open, much = b.Much * (b.Kind == FoamInk.Pow ? Mathf.Clamp01(left * 4f) : b.Kind == FoamInk.Paper ? Mathf.Clamp01(left * 5f) : left);
                if (b.Kind == FoamInk.Streak) ink.Line(b.At - b.Way * 0.05f, b.At, b.Size * 0.3f, b.Size, b.C, much);
                else ink.Dot(b.At, size, b.C, much, b.Kind, b.Turn, u);
            }
        }

        // ---------------------------------------------------------------- darts that are done

        ref Spent Leave(Vector3 at, Vector3 way, Quaternion turn)
        {
            ref var s = ref spent[nextSpent];
            nextSpent = (nextSpent + 1) % MostSpent;
            var it = s.Is != null ? s.Is : FoamLook.Put("Dart", root);
            it.gameObject.SetActive(true);
            it.SetPositionAndRotation(at, turn);
            s = new Spent { Is = it, At = at, Way = way, Turn = turn, Spin = Anywhere * Any(200f, 700f), Used = true, On = -1 };
            return ref s;
        }

        void Tidy()
        {
            for (int k = 0; k < spent.Length; k++) { if (spent[k].Is != null) spent[k].Is.gameObject.SetActive(false); spent[k].Used = false; }
            for (int k = 0; k < bits.Length; k++) bits[k].Life = 0f;
        }

        /// <summary>They pull them off, or those fall off by themselves.</summary>
        void Shake(int who)
        {
            for (int k = 0; k < spent.Length; k++)
            {
                ref var s = ref spent[k];
                if (!s.Used || s.On != who) continue;
                s.On = -1;
                s.Way = s.Turn * Vector3.back * Any(0.5f, 1.1f) + Vector3.up * Any(0.3f, 1.1f) + Anywhere * 0.3f;
            }
        }

        void Lying(float dt)
        {
            for (int k = 0; k < spent.Length; k++)
            {
                ref var s = ref spent[k];
                if (!s.Used) continue;
                if (s.On >= 0)
                {
                    var limb = Kids[s.On].On(s.Limb);
                    s.At = limb.position + limb.rotation * s.Off; s.Turn = limb.rotation * s.OffTurn;
                    // Its tip holds, and the rest of it still swings
                    s.Stuck += dt;
                    var swung = s.Turn * Quaternion.AngleAxis(24f * Mathf.Exp(-s.Stuck * 6.5f) * Mathf.Sin(s.Stuck * 58f), new Vector3(s.Spin.x, s.Spin.y, 0f).normalized);
                    s.Is.SetPositionAndRotation(s.At + (s.Turn * Vector3.forward - swung * Vector3.forward) * Sunk, swung);
                    continue;
                }
                if (s.Floats) { s.Is.SetPositionAndRotation(s.At + Vector3.up * 0.006f * Mathf.Sin(clock * 2.3f + k), s.Turn); continue; }
                if (s.Rests) continue;
                s.Way.y -= 7f * dt;
                s.At += s.Way * dt;
                // The fence and the wall of the house
                if (Mathf.Abs(s.At.x) > Rules.FenceX) { s.At.x = Mathf.Sign(s.At.x) * Rules.FenceX; s.Way.x *= -0.3f; }
                if (Mathf.Abs(s.At.z) > Rules.FenceZ) { s.At.z = Mathf.Sign(s.At.z) * Rules.FenceZ; s.Way.z *= -0.3f; }
                bool mat = Mathf.Abs(s.At.x) < FoamLook.MatWide && Mathf.Abs(Mathf.Abs(s.At.z) - Rules.Mark) < FoamLook.MatDeep, pool = (new Vector2(s.At.x, s.At.z) - FoamLook.Pool).sqrMagnitude < FoamLook.PoolWide * FoamLook.PoolWide;
                float floor = pool ? FoamLook.PoolHigh : (mat ? 0f : s.At.z < -5.5f ? 0.0f : FoamLook.Lawn + 0.012f) + 0.017f;
                if (s.Way.sqrMagnitude > 0.01f) s.Turn = Quaternion.Euler(s.Spin * dt) * s.Turn;
                if (s.At.y < floor)
                {
                    s.At.y = floor;
                    if (pool) { s.Floats = true; s.Turn = Flat(s.Turn); Drops(s.At, 8); audio.Say(Noise.Splash, s.At, eyes, 0.5f, 1f); continue; }
                    s.Way = new Vector3(s.Way.x * 0.55f, Mathf.Abs(s.Way.y) * 0.32f, s.Way.z * 0.55f);
                    s.Spin *= 0.4f;
                    if (s.Way.y < 0.25f) { s.Way.y = 0f; }
                    s.Turn = Quaternion.Slerp(s.Turn, Flat(s.Turn), 0.7f);
                    if (new Vector2(s.Way.x, s.Way.z).sqrMagnitude < 0.02f && s.Way.y <= 0f) { s.Rests = true; s.Turn = Flat(s.Turn); }
                }
                s.Is.SetPositionAndRotation(s.At, s.Turn);
            }
        }

        static Quaternion Flat(Quaternion q) { var f = q * Vector3.forward; f.y = 0f; return Quaternion.LookRotation(f.sqrMagnitude > 0.001f ? f : Vector3.forward); }

        void Drops(Vector3 at, int n) { for (int k = 0; k < n; k++) Throw(FoamInk.Streak, at, new Vector3(Any(-1f, 1f), Any(1.2f, 2.6f), Any(-1f, 1f)), Color.white, 0.008f, 0.4f, 0.8f, 7f, 0.5f); }

        // ---------------------------------------------------------------- what their feet do to the lawn

        /// <summary>Whoever comes down again after a dodge does so with a thud, and a slide raises dust for as long as it lasts.</summary>
        void Thuds(Game g, float dt)
        {
            for (int i = 0; i < 2; i++)
            {
                var r = g.R[i];
                if (!r.Dodging || r.T < 0.1f) { down[i] = false; dust[i] = 0f; }
                if (!r.Dodging) continue;
                var way = r.Turn * new Vector3(r.Way.x, 0f, r.Way.y);
                bool skid = r.Now == Dodge.Skid;
                if (r.Now == Dodge.Slide || skid)
                {
                    if (r.T > 0.12f && r.T < Runner.Lasts(r.Now) * 0.75f)
                        for (dust[i] += dt; dust[i] > 0.035f; dust[i] -= 0.035f)
                            Throw(FoamInk.Puff, Low(Kids[i].At(Any(0f, 1f) >= 0.6f ? Limb.Hips : skid && r.Way.x > 0f ? Limb.FootR : Limb.FootL)), way * Any(0.3f, 1.2f) + new Vector3(Any(-0.5f, 0.5f), Any(0.2f, 0.7f), Any(-0.5f, 0.5f)), FoamLook.Cream, 0.035f, Any(0.25f, 0.45f), 0.35f, 0f, 3f, 0.10f);
                    continue;
                }
                bool dive = r.Now == Dodge.Dive;
                if (down[i] || r.T < Runner.Lasts(r.Now) * (dive ? 0.45f : 1f) - (dive ? 0f : 0.05f)) continue;
                down[i] = true;
                var at = Low(dive ? Kids[i].At(Limb.Hips) : (Kids[i].At(Limb.FootL) + Kids[i].At(Limb.FootR)) * 0.5f);
                int n = r.Now == Dodge.Hop ? 7 : 12;
                for (int k = 0; k < n; k++)
                {
                    float a = (k + Any(0f, 0.7f)) * Mathf.PI * 2f / n;
                    var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Throw(FoamInk.Puff, at + o * 0.09f, o * Any(0.7f, 1.3f) + way * 0.4f + Vector3.up * Any(0.1f, 0.35f), FoamLook.Cream, 0.045f, Any(0.25f, 0.45f), 0.42f, 0f, 4f, 0.09f);
                }
                eyes[i].Bump(Vector3.down * (r.Now == Dodge.Hop ? 0.018f : 0.034f));
            }
        }

        static Vector3 Low(Vector3 at) => new Vector3(at.x, 0.04f, at.z);

        // ---------------------------------------------------------------- what has happened

        public void Happen(Game g, Sim.Event e)
        {
            int who = Mathf.Clamp(e.Who, 0, 1), other = 1 - who;
            var c = FoamLook.Of(who); var rival = FoamLook.Of(other);
            Vector3 way = e.Way.sqrMagnitude > 0.0001f ? e.Way.normalized : g.R[who].Turn * Vector3.forward;
            switch (e.Kind)
            {
                case Ev.Shot:
                    SinceShot[who] = 0f;
                    slid = 1f;
                    Throw(FoamInk.Ring, e.At + way * 0.03f, way * 0.6f, Color.white, 0.03f, 0.16f, 0.9f, 0f, 1f, 0.11f);
                    for (int k = 0; k < 4; k++) Throw(FoamInk.Puff, e.At, (way * 1.6f + Anywhere * 0.5f) * Any(0.5f, 1f), Color.white, 0.03f, Any(0.18f, 0.32f), 0.55f, 0f, 5f, 0.07f);
                    eyes[who].Bump(-way * 0.014f + Vector3.up * 0.006f);
                    break;
                case Ev.Hit:
                {
                    SinceHurt[who] = 0f; SinceHit[other] = 0f;
                    var limb = (Limb)Mathf.Clamp(e.N, 0, Den.Sim.Frame.Limbs - 1);
                    Struck = limb;
                    var on = Kids[who].On(limb);
                    ref var s = ref Leave(e.At - way * Sunk, Vector3.zero, Quaternion.LookRotation(way));
                    s.On = who; s.Limb = limb;
                    s.Off = Quaternion.Inverse(on.rotation) * (s.At - on.position); s.OffTurn = Quaternion.Inverse(on.rotation) * s.Turn;
                    Throw(FoamInk.Pow, e.At - way * 0.06f, Vector3.zero, rival, 0.11f, 0.34f, 1f, 0f, 0f, 0.13f, 0.12f);
                    for (int k = 0; k < 9; k++) Throw(FoamInk.Streak, e.At, (Anywhere - way * 0.6f).normalized * Any(1.4f, 3.2f), k % 2 == 0 ? FoamLook.Yellow : Color.white, 0.010f, Any(0.16f, 0.3f), 1f, 3f, 3f);
                    eyes[who].Bump(way * 0.07f);
                    break;
                }
                case Ev.Land:
                {
                    // Off the fence, or along the grass
                    bool fence = e.At.y > 0.04f;
                    Vector3 v = fence ? new Vector3(way.x, 0.3f, -way.z) * Any(0.8f, 1.8f) + Anywhere * 0.4f : new Vector3(way.x, 0f, way.z) * Any(1.2f, 2.6f) + Vector3.up * Any(0.5f, 1.2f);
                    if (fence && Mathf.Abs(e.At.x) > Rules.FenceX - 0.01f) v = new Vector3(-Mathf.Sign(e.At.x) * Any(0.6f, 1.4f), Any(0f, 0.8f), way.z * Any(0.5f, 1.5f));
                    Leave(e.At, v, Quaternion.LookRotation(way));
                    for (int k = 0; k < 5; k++) Throw(FoamInk.Paper, e.At, v * 0.4f + new Vector3(Any(-0.8f, 0.8f), Any(0.4f, 1.3f), Any(-0.8f, 0.8f)), fence ? FoamLook.Cream : FoamLook.Lime, 0.010f, 0.35f, 0.9f, 6f, 1f, 0f, 2f);
                    break;
                }
                case Ev.Coming: slow[who] = 1f; break;
                case Ev.Close: SinceClose[who] = 0f; break;
                case Ev.Click: SinceClick[who] = 0f; break;
                case Ev.Dodge:
                    if (e.N == (int)Dodge.Plant) break;
                    for (int k = 0; k < 7; k++) Throw(FoamInk.Puff, e.At + new Vector3(Any(-0.15f, 0.15f), 0.04f, Any(-0.15f, 0.15f)), -way * Any(0.2f, 0.9f) + Vector3.up * Any(0.1f, 0.5f), FoamLook.Cream, 0.05f, Any(0.25f, 0.5f), 0.4f, 0f, 3f, 0.09f);
                    break;
                case Ev.Toss: Shake(who); flung[0].gameObject.SetActive(false); flung[1].gameObject.SetActive(false); break;
                case Ev.Load: slid = 0.5f; break;
                case Ev.Go: SinceGo = 0f; break;
                case Ev.Done:
                    SinceDone[who] = 0f; Scored = e.N;
                    foreach (var eye in eyes) eye.Tear(0.8f);
                    break;
                case Ev.Slow: SinceSlow[who] = 0f; break;
                case Ev.Tie: SinceTie = 0f; break;
                case Ev.Won:
                    SinceOver = 0f;
                    for (int i = 0; i < 2; i++)
                    {
                        eyes[i].Tear(1f);
                        if (g.Winner == 1 - i) continue; // only for whoever won, or for both
                        var over = g.R[i].Root;
                        var paper = new[] { FoamLook.Yellow, FoamLook.Pink, FoamLook.Aqua, FoamLook.Lime, FoamLook.Of(i), Color.white };
                        for (int k = 0; k < 170; k++) Throw(FoamInk.Paper, over + new Vector3(Any(-1.3f, 1.3f), Any(1.9f, 3.6f), Any(-1.3f, 1.3f)), Anywhere * 0.5f, paper[k % paper.Length], Any(0.016f, 0.030f), Any(3.4f, 5.5f), 1f, 1.1f, 1.3f, 0f, Any(-1f, 1f));
                    }
                    break;
            }
            ToyHappens(g, e, who, way);
            audio.Happen(g, e, eyes);
        }
    }
}
