using Den.Sim;
using Foam.Sim;
using UnityEngine;

namespace Foam
{
    public sealed partial class FoamView
    {
        /// <summary>The models, by what they are good for: see Prize.</summary>
        static readonly string[] signs = { null, "ToyTriple", "ToyAmmo", "ToyDouble", "ToySprinkler", "ToyLid" };

        readonly Transform[] toys = new Transform[signs.Length];
        Transform pole;
        Prize toyIs;
        Vector3 toyAt;
        Quaternion toyTurn = Quaternion.identity;
        float toyUp, wetDrops;
        bool toyShot;

        // A trash can lid each: in the left hand, on the back of whoever has the blaster, or on its way into the grass
        readonly Transform[] lids = new Transform[2], flung = new Transform[2];
        readonly Vector3[] flungAt = new Vector3[2], flungWay = new Vector3[2];
        readonly Quaternion[] flungTurn = new Quaternion[2];

        /// <summary>What each of them has shot last, and what the last double hit came to.</summary>
        public readonly Prize[] Won = new Prize[2];

        void PutToys()
        {
            for (int k = 1; k < signs.Length; k++) { toys[k] = FoamLook.Put(signs[k], root); toys[k].gameObject.SetActive(false); }
            pole = FoamLook.Put("Pole", root);
            pole.gameObject.SetActive(false);
            for (int i = 0; i < 2; i++)
            {
                lids[i] = FoamLook.Put("Lid", root); flung[i] = FoamLook.Put("Lid", root);
                lids[i].gameObject.SetActive(false); flung[i].gameObject.SetActive(false);
            }
        }

        void ClearToys()
        {
            toyIs = Prize.None; toyUp = 0f; toyShot = false;
            Won[0] = Won[1] = Prize.None;
            for (int k = 1; k < toys.Length; k++) toys[k].gameObject.SetActive(false);
            pole.gameObject.SetActive(false);
            for (int i = 0; i < 2; i++) { lids[i].gameObject.SetActive(false); flung[i].gameObject.SetActive(false); }
        }

        /// <summary>It shoots up out of the grass on its pole, sways there, and goes down again once it's shot or the turn is over.</summary>
        void Toy(Game g, float dt)
        {
            if (g.Toy != Prize.None)
            {
                toyIs = g.Toy; toyAt = g.ToyAt; toyShot = false;
                toyTurn = Quaternion.LookRotation(g.R[g.Shooter].Turn * Vector3.back);
                toyUp = 1f - Mathf.Exp(-7f * g.ToyT) * Mathf.Cos(15f * g.ToyT);
            }
            else toyUp = Mathf.MoveTowards(Mathf.Min(1f, toyUp), 0f, dt * 5f);

            bool up = toyIs != Prize.None && toyUp > 0.001f;
            for (int k = 1; k < toys.Length; k++) { bool on = up && !toyShot && k == (int)toyIs; if (toys[k].gameObject.activeSelf != on) toys[k].gameObject.SetActive(on); }
            if (pole.gameObject.activeSelf != up) pole.gameObject.SetActive(up);
            if (!up) return;
            // Down there it is all in the ground
            const float sunk = FoamLook.Lawn - 0.3f;
            var at = new Vector3(toyAt.x, Mathf.LerpUnclamped(sunk, toyAt.y, toyUp), toyAt.z);
            var turn = toyTurn * Quaternion.Euler(0f, 24f * Mathf.Sin(clock * 1.7f), 5f * Mathf.Sin(clock * 2.9f));
            toys[(int)toyIs].SetPositionAndRotation(at, turn);
            pole.position = new Vector3(at.x, sunk, at.z);
            pole.localScale = new Vector3(1f, Mathf.Max(0.01f, at.y - Rules.ToySize - sunk), 1f);
            // Now and then it catches the light
            float shine = Mathf.Repeat(clock * 0.6f, 1f);
            if (!toyShot && g.Toy != Prize.None && shine < 0.25f) ink.Dot(at + turn * new Vector3(-0.13f, 0.13f, 0.07f), 0.26f * Mathf.Sin(shine * 4f * Mathf.PI), Color.white, 0.9f, FoamInk.Glint);
        }

        void Lids(Game g, float dt)
        {
            for (int i = 0; i < 2; i++)
            {
                bool has = g.R[i].Lids > 0 && !g.Over;
                if (lids[i].gameObject.activeSelf != has) lids[i].gameObject.SetActive(has);
                if (has)
                {
                    var facing = Kids[i].Turn;
                    if (g.Shooter == i)
                    {
                        var back = Kids[i].On(Limb.Chest).rotation;
                        lids[i].SetPositionAndRotation(Kids[i].At(Limb.Chest) + back * new Vector3(0f, 0.12f, -0.19f), back * Quaternion.Euler(0f, 180f, 0f));
                    }
                    else lids[i].SetPositionAndRotation(Kids[i].At(Limb.HandL) + facing * new Vector3(0f, 0f, 0.09f), facing);
                }

                if (!flung[i].gameObject.activeSelf || flungWay[i] == Vector3.zero) continue;
                flungWay[i].y -= 7f * dt;
                flungAt[i] += flungWay[i] * dt;
                flungTurn[i] = Quaternion.Euler(420f * dt, 0f, 260f * dt) * flungTurn[i];
                if (flungAt[i].y < 0.03f) { flungAt[i].y = 0.03f; flungWay[i] = Vector3.zero; flungTurn[i] = Quaternion.LookRotation(Vector3.up, flungTurn[i] * Vector3.right); }
                flung[i].SetPositionAndRotation(flungAt[i], flungTurn[i]);
            }
        }

        /// <summary>It rains on the mat of whoever has to slide, and stands on it.</summary>
        void Wet(Game g, float dt)
        {
            for (int i = 0; i < 2; i++)
            {
                float left = g.R[i].Wet;
                if (left <= 0f) continue;
                var home = new Vector3(g.R[i].Home.x, 0f, g.R[i].Home.y);
                for (wetDrops += dt * 90f; wetDrops >= 1f; wetDrops--)
                {
                    var on = home + new Vector3(Any(-1.2f, 1.2f), 0f, Any(-0.95f, 0.95f));
                    if (left > 0.6f) Throw(FoamInk.Streak, on + Vector3.up * Any(1.6f, 2.2f), new Vector3(0f, -4f, 0f), Color.white, 0.007f, 0.45f, 0.7f, 5f, 0f);
                }
                for (int k = 0; k < 9; k++)
                {
                    float age = Mathf.Repeat(clock * 1.6f + k * 0.37f, 1f);
                    var on = home + new Vector3(1.1f * Mathf.Sin(k * 2.4f + Mathf.Floor(clock * 1.6f + k * 0.37f)), 0.012f, 0.85f * Mathf.Cos(k * 1.7f + Mathf.Floor(clock * 1.6f + k * 0.37f) * 2f));
                    ink.Flat(on, Vector3.up, 0.04f + 0.20f * age, FoamLook.Aqua, (1f - age) * 0.8f * Mathf.Clamp01(left * 2f), FoamInk.Ring, age);
                }
            }
        }

        /// <summary>What becomes of the picture when somebody shoots a toy, or a lid or a double hit counts.</summary>
        void ToyHappens(Game g, Sim.Event e, int who, Vector3 way)
        {
            switch (e.Kind)
            {
                case Ev.Rise:
                    for (int k = 0; k < 10; k++) Throw(FoamInk.Paper, new Vector3(e.At.x, 0.02f, e.At.z), new Vector3(Any(-0.7f, 0.7f), Any(0.9f, 2f), Any(-0.7f, 0.7f)), FoamLook.Lime, 0.012f, 0.5f, 0.9f, 6f, 1f, 0f, 2f);
                    break;
                case Ev.Prize:
                {
                    SincePrize[who] = 0f;
                    Won[who] = (Prize)Mathf.Clamp(e.N, 0, (int)Prize.Lid);
                    toyShot = true;
                    var paper = new[] { FoamLook.Yellow, FoamLook.Pink, FoamLook.Aqua, FoamLook.Lime, Color.white };
                    Throw(FoamInk.Pow, e.At, Vector3.zero, FoamLook.Pink, 0.16f, 0.4f, 1f, 0f, 0f, 0.22f, 0.12f);
                    for (int k = 0; k < 40; k++) Throw(FoamInk.Paper, e.At + Anywhere * 0.12f, Anywhere * Any(0.8f, 2.6f) + Vector3.up * 0.8f, paper[k % paper.Length], Any(0.013f, 0.024f), Any(0.7f, 1.5f), 1f, 3f, 2f, 0f, Any(-1f, 1f));
                    Leave(e.At, -way * Any(0.5f, 1f) + Vector3.up * 0.6f, Quaternion.LookRotation(way));
                    if (Won[who] == Prize.Sprinkler) { var mat = g.R[1 - who].Home; for (int k = 0; k < 6; k++) Drops(new Vector3(mat.x + Any(-1f, 1f), 0.05f, mat.y + Any(-0.8f, 0.8f)), 5); }
                    break;
                }
                case Ev.Block:
                    SinceBlock[who] = 0f;
                    Throw(FoamInk.Pow, e.At - way * 0.10f, Vector3.zero, Color.white, 0.12f, 0.34f, 1f, 0f, 0f, 0.14f, 0.12f);
                    for (int k = 0; k < 12; k++) Throw(FoamInk.Streak, e.At, (Anywhere - way).normalized * Any(1.5f, 3.4f), FoamLook.Yellow, 0.010f, Any(0.16f, 0.3f), 1f, 3f, 3f);
                    Leave(e.At - way * 0.12f, -way * Any(1.5f, 2.5f) + Vector3.up * Any(0.6f, 1.4f), Quaternion.LookRotation(way));
                    flungAt[who] = e.At - way * 0.08f; flungWay[who] = way * 0.7f + new Vector3(Any(-1f, 1f), 2.2f, 0f); flungTurn[who] = Kids[who].Turn;
                    flung[who].gameObject.SetActive(true);
                    eyes[who].Bump(way * 0.05f);
                    break;
                case Ev.Double: SinceDouble[who] = 0f; break;
            }
        }
    }
}
