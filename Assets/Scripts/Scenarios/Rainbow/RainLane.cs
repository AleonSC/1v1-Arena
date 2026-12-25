using System.Collections.Generic;
using Rainbow.Sim;
using UnityEngine;

namespace Rainbow
{
    /// <summary>One of the two courses with everything on it, and whoever carries their gold along it.</summary>
    public sealed class RainLane
    {
        /// <summary>Something of the course that moves by itself.</summary>
        sealed class Mover { public Solid Solid; public Transform At, Cap; public float Squash = 9f; }

        /// <summary>The sack's cloth from the side, as in Sack.cs: how wide it is at which height.</summary>
        static readonly Vector2[] cloth = { new Vector2(0.17f, 0f), new Vector2(0.252f, 0.085f), new Vector2(0.285f, 0.22f), new Vector2(0.27f, 0.35f), new Vector2(0.24f, 0.45f), new Vector2(0.27f, 0.53f) };
        static readonly int sack_ = Shader.PropertyToID("_Sack"), sackAt = Shader.PropertyToID("_SackAt"), sackUp = Shader.PropertyToID("_SackUp"), bend = Shader.PropertyToID("_Bend"), tint = Shader.PropertyToID("_Tint");
        const float FlagLow = 0.75f, FlagHigh = 2.28f;

        public readonly int Player;
        public readonly Vector3 At;
        public readonly Transform Root;
        public readonly Course Course = new Course();
        public readonly RainWalker Walker;

        readonly List<Mover> movers = new List<Mover>();
        readonly Transform wheel, heap, sack, fill;
        readonly Transform[] cloths, socks = new Transform[2], coins = new Transform[Rules.Coins];
        readonly Quaternion[] tumble = new Quaternion[Rules.Coins];
        readonly Vector3[] axes = new Vector3[Rules.Coins], coinWas = new Vector3[Rules.Coins];
        readonly bool[] shown = new bool[Rules.Coins];
        readonly float[] heights = new float[Rules.Coins], raised;
        readonly Material[] bag = new Material[3];
        readonly Material[] stalk = new Material[4];
        readonly Solid hub;
        readonly Climb vine;
        float level = 0.3f, piled;

        public RainLane(Transform parent, int player)
        {
            Player = player;
            At = new Vector3((player == 0 ? -0.5f : 0.5f) * Rules.Apart, 0f, 0f);
            Root = new GameObject("Course " + (player + 1)).transform;
            Root.SetParent(parent, false);
            Root.localPosition = At;

            string mine = " stalk" + player;
            int bent = 0;
            RainLook.Put("Course", Root, "", (r, part) =>
            {
                if (part != "Stalk" || bent >= stalk.Length) return;
                string of = r.name.Substring(r.name.LastIndexOf('_') + 1);
                r.sharedMaterial = stalk[bent++] = RainLook.Get(of, mine);
            });
            foreach (var c in Course.Climbs) if (c.Sway > 0f) vine = c;

            foreach (var s in Course.Solids)
            {
                if (s.Name == "Seat" && hub == null)
                {
                    hub = s;
                    wheel = RainLook.Put("Wheel", Root);
                    wheel.localPosition = s.Home;
                }
                if (s.Name != "Stone" && s.Name != "Log" && s.Name != "Hammer" && s.Name != "Acorn" && s.Name != "Seat" && s.Name != "Seesaw" && s.Name != "Mushroom") continue;
                var m = new Mover { Solid = s };
                if (s.Name == "Mushroom")
                {
                    m.Cap = new GameObject("Cap").transform;
                    m.At = RainLook.Put(s.Name, Root);
                    m.Cap.SetParent(m.At, false);
                    foreach (var r in m.At.GetComponentsInChildren<Renderer>(true)) if (r.name.StartsWith("Cap")) RainLook.Hang(r, m.At, m.Cap);
                }
                else m.At = RainLook.Put(s.Name, Root);
                m.At.localPosition = s.Home;
                movers.Add(m);
            }

            // Flags on the side of the rival, so that they too see how far this one has come.
            float inner = player == 0 ? 1f : -1f;
            var color = Make.PlayerColors[player];
            var banner = RainLook.Get("Coat", " flag" + player);
            banner.SetColor(tint, color);
            banner.SetVector(sack_, new Vector4(1f, 1f, 1f, 0f));
            cloths = new Transform[Course.Flags.Count];
            raised = new float[Course.Flags.Count];
            for (int i = 0; i < cloths.Length; i++)
            {
                var joint = cloths[i] = new GameObject("Banner").transform;
                var flag = RainLook.Put("Flag", Root);
                flag.localPosition = Course.Flags[i] + new Vector3(inner * 1.95f, 0f, 0.4f);
                joint.SetParent(flag, false);
                foreach (var r in flag.GetComponentsInChildren<Renderer>(true))
                    if (r.name.StartsWith("Cloth")) { r.sharedMaterial = banner; RainLook.Hang(r, flag, joint); }
                raised[i] = i == 0 ? 1f : 0f;
            }

            RainLook.Get("Leaf", " sock").SetVector(sack_, new Vector4(1f, 1f, 0.6f, 0f));
            for (int i = 0; i < 2; i++)
            {
                var joint = socks[i] = new GameObject("Wind").transform;
                var post = RainLook.Put("Sock", Root, " sock");
                post.localPosition = new Vector3(inner * 1.9f, 19f + 2.6f, i == 0 ? 146.9f : 162.5f);
                joint.SetParent(post, false);
                foreach (var r in post.GetComponentsInChildren<Renderer>(true)) if (r.name.StartsWith("Sock")) RainLook.Hang(r, post, joint);
            }

            RainLook.Put("Pot", Root).localPosition = Course.Pot;
            heap = RainLook.Put("Heap", Root);
            var ray = RainLook.Beam(" pot", 0f, new Color(1f, 0.96f, 0.85f, 0.26f));
            for (int i = 0; i < 3; i++)
            {
                var sheet = RainLook.Sheet("Beam", Root, ray);
                sheet.localPosition = Course.Pot + Vector3.up * 19.4f;
                sheet.localRotation = Quaternion.Euler(0f, 60f * i, 0f);
                sheet.localScale = new Vector3(3.3f, 38f, 1f);
            }

            Walker = new RainWalker(Root, player);
            string own = " sack" + player;
            sack = RainLook.Put("Sack", Root, own);
            bag[0] = RainLook.Get("Burlap", own); bag[1] = RainLook.Get("Cloth", own); bag[2] = RainLook.Get("Coat", own);
            bag[2].SetColor(tint, color);
            fill = RainLook.Put("Fill", Root);
            var dice = new System.Random(7 + player);
            float Any() => (float)dice.NextDouble() * 2f - 1f;
            for (int i = 0; i < coins.Length; i++)
            {
                coins[i] = RainLook.Put("Coin", Root);
                axes[i] = new Vector3(Any(), Any(), Any() + 0.01f).normalized;
                tumble[i] = Quaternion.AngleAxis(Any() * 38f, axes[i]) * Quaternion.Euler(0f, Any() * 180f, 0f);
                shown[i] = true;
            }
        }

        /// <summary>Somebody landed on a mushroom there.</summary>
        public void Squash(Vector3 at)
        {
            foreach (var m in movers) if (m.Cap != null && Mathf.Abs(m.Solid.Home.z - at.z) < 2f) m.Squash = 0f;
        }

        // ---------------------------------------------------------------- every frame

        /// <summary>rival: where the other one is. dt: 0 while nothing moves.</summary>
        public void Update(Carrier c, float time, Vector3 rival, float dt)
        {
            int tips = 0;
            foreach (var m in movers)
            {
                var s = m.Solid;
                if (s.Way == Way.Tip) s.Lean = c.Lean[tips++];
                if (s.Way != Way.Still) s.Place(time);
                if (m.Cap != null)
                {
                    m.Squash += dt;
                    float k = Mathf.Exp(-m.Squash * 5f) * Mathf.Cos(m.Squash * 21f) * 0.42f;
                    m.Cap.localScale = new Vector3(1f + k * 0.35f, 1f - k, 1f + k * 0.35f);
                    continue;
                }
                if (s.Way == Way.Still) continue;
                if (m.At.gameObject.activeSelf != s.There) m.At.gameObject.SetActive(s.There);
                m.At.localPosition = s.At;
                m.At.localRotation = s.Turn;
                if (s.Way == Way.Drop && s.There && s.Vel == Vector3.zero) // about to let go
                    m.At.localPosition += new Vector3(0.05f * Mathf.Sin(time * 47f), 0f, 0.03f * Mathf.Sin(time * 39f));
            }
            wheel.localRotation = Quaternion.Euler(Mathf.Repeat(time / hub.Period + hub.Start, 1f) * 360f, 0f, 0f);
            foreach (var m in stalk) m?.SetVector(bend, new Vector4(vine.Sway * Mathf.Sin(time * Mathf.PI * 2f / vine.Period), vine.Bottom, vine.Top, 0f));

            for (int i = 0; i < cloths.Length; i++)
            {
                raised[i] = Mathf.MoveTowards(raised[i], i <= c.Flag ? 1f : 0f, dt * 1.6f);
                cloths[i].localPosition = Vector3.up * Mathf.Lerp(FlagLow, FlagHigh, Mathf.SmoothStep(0f, 1f, raised[i]));
                cloths[i].localRotation = Quaternion.Euler(0f, 24f + 10f * Mathf.Sin(time * 0.7f + i), raised[i] < 1f ? -30f * (1f - raised[i]) : 0f);
            }
            float gust = Course.Wind(time);
            foreach (var s in socks) s.localRotation = Quaternion.Euler(0f, gust < 0f ? 180f : 0f, Mathf.Lerp(-72f, -4f, Mathf.Abs(gust)) + 5f * Mathf.Sin(time * 9f) * Mathf.Abs(gust));

            Walker.Update(c, time, At, rival, dt);
            Bag(c, dt);
            Coins(c, dt);
            Pot(c, dt);
        }

        void Bag(Carrier c, float dt)
        {
            Vector3 up = c.SackUp, ahead = Quaternion.Euler(0f, c.Face, 0f) * Vector3.forward, at = c.SackAt + Walker.Drop;
            ahead -= up * Vector3.Dot(ahead, up);
            var turn = ahead.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(ahead, up) : Quaternion.FromToRotation(Vector3.up, up);
            sack.localPosition = at;
            sack.localRotation = turn;
            Vector3 world = at + At;
            foreach (var m in bag)
            {
                m.SetVector(sack_, new Vector4(c.Open, c.Tall, 0f, 1f));
                m.SetVector(sackAt, world);
                m.SetVector(sackUp, up);
            }

            // What lies between the coins that count: up to where the topmost ones are.
            int n = 0;
            for (int i = 0; i < coins.Length; i++) if (c.Is[i] == Sack.Is.In) heights[n++] = Vector3.Dot(c.Coin[i] - c.SackAt, up);
            System.Array.Sort(heights, 0, n);
            float top = 0f;
            int of = Mathf.Min(9, n);
            for (int i = 0; i < of; i++) top += heights[n - 1 - i] / of;
            level = dt > 0f ? Mathf.Lerp(level, top - 0.035f, 1f - Mathf.Exp(-14f * dt)) : level;
            bool some = n > 8 && up.y > 0.45f;
            if (fill.gameObject.activeSelf != some) fill.gameObject.SetActive(some);
            if (!some) return;
            float high = level / Mathf.Max(0.2f, c.Tall), wide = cloth[0].x;
            for (int i = 1; i < cloth.Length; i++)
                if (high > cloth[i - 1].y) wide = Mathf.Lerp(cloth[i - 1].x, cloth[i].x, Mathf.InverseLerp(cloth[i - 1].y, cloth[i].y, high));
            wide *= Mathf.Lerp(high > 0.33f ? 0.62f : 0.95f, 1f, c.Open) * 0.98f / 0.262f;
            fill.localPosition = at + up * level;
            fill.localRotation = turn;
            fill.localScale = new Vector3(wide, 0.8f, wide);
        }

        void Coins(Carrier c, float dt)
        {
            for (int i = 0; i < coins.Length; i++)
            {
                bool there = c.Is[i] != Sack.Is.Gone;
                if (there != shown[i]) { shown[i] = there; coins[i].gameObject.SetActive(there); }
                if (!there) continue;
                Vector3 at = c.Coin[i], went = at - coinWas[i];
                coinWas[i] = at;
                switch (c.Is[i])
                {
                    case Sack.Is.In:
                        coins[i].localPosition = at + Walker.Drop;
                        coins[i].localRotation = sack.localRotation * tumble[i];
                        break;
                    case Sack.Is.Lying:
                        coins[i].localPosition = at + Vector3.down * (Sack.Coin * 0.75f);
                        coins[i].localRotation = Quaternion.Slerp(coins[i].localRotation, Quaternion.Euler(0f, i * 47f, 0f), 1f - Mathf.Exp(-16f * dt));
                        break;
                    default:
                        coins[i].localPosition = at;
                        if (went.sqrMagnitude < 4f) coins[i].localRotation = Quaternion.AngleAxis(went.magnitude * 420f, axes[i]) * coins[i].localRotation;
                        break;
                }
            }
        }

        void Pot(Carrier c, float dt)
        {
            float gold = c.Banked > 0 ? Mathf.Clamp01((c.Banked - c.Count) / (float)Rules.Coins) : 0f;
            piled = Mathf.MoveTowards(piled, gold, dt * 0.6f);
            bool some = piled > 0.01f;
            if (heap.gameObject.activeSelf != some) heap.gameObject.SetActive(some);
            if (!some) return;
            float up = Mathf.Lerp(0.34f, 0.96f, Mathf.Sqrt(piled)), wide = 2f * Course.PotRadius * Mathf.Lerp(0.66f, 0.87f, Mathf.InverseLerp(0.34f, 0.6f, up));
            heap.localPosition = Course.Pot + Vector3.up * (up * Course.PotHigh);
            heap.localScale = new Vector3(wide, wide * (0.6f + 0.6f * piled), wide);
        }

        /// <summary>For the shader's shadows: the carrier and the sack, and up to three things overhead.</summary>
        public void Shadows(Carrier c, Vector4[] bodies, Vector4[] balls)
        {
            Vector3 low = c.At + At + Walker.Drop, bagAt = c.SackAt + c.SackUp * (0.27f * c.Tall) + At + Walker.Drop;
            bodies[Player] = new Vector4(low.x, low.y, low.z, 1.33f);
            bodies[Player + 2] = new Vector4(bagAt.x, bagAt.y, bagAt.z, 0.31f);
            int n = 0;
            for (int i = 0; i < 3; i++) balls[Player * 3 + i] = Vector4.zero;
            foreach (var m in movers)
            {
                if (!m.Solid.Knocks || !m.Solid.There || n > 2 || Mathf.Abs(m.Solid.At.z - c.At.z) > 24f) continue;
                Vector3 p = m.Solid.At + At;
                balls[Player * 3 + n++] = new Vector4(p.x, p.y, p.z, m.Solid.Half.x);
            }
        }
    }
}
