using Den;
using Den.Sim;
using Mart.Sim;
using UnityEngine;

namespace Mart
{
    /// <summary>
    /// One of the two: their cart, what's in it, and whoever they are at home behind it. Everything on the list has a place of its
    /// own in the cart, so that it fills up the same way wherever they start.
    /// </summary>
    public sealed class MartCart
    {
        /// <summary>Where things go: six in the basket, two on top of them, two on the rack under it. From the middle of the cart, on the floor.</summary>
        static readonly Vector3[] Places =
        {
            new Vector3(-0.115f, 0.515f, 0.30f), new Vector3(0.115f, 0.515f, 0.30f), new Vector3(-0.115f, 0.515f, 0.03f), new Vector3(0.115f, 0.515f, 0.03f),
            new Vector3(-0.11f, 0.515f, -0.22f), new Vector3(0.11f, 0.515f, -0.22f), new Vector3(0f, 0.150f, 0.20f), new Vector3(0f, 0.150f, -0.16f),
            new Vector3(0.015f, 0.775f, 0.17f), new Vector3(-0.015f, 0.775f, -0.10f),
        };
        const float Wide = 0.235f, High = 0.335f; // the room there is for one
        const float Big = 1.1f;                   // next to how big the kid is at home

        public readonly Transform Cart;
        public readonly DenKid Kid;
        readonly int who;
        readonly Transform[] things = new Transform[Rules.Items], tilted = new Transform[Rules.Items];
        readonly int[] shown = new int[Rules.Items];
        readonly float[] scale = new float[Rules.Items], landed = new float[Rules.Items];
        float ride, silly, mood, grab, step, lean, bounce, bounceVel, look, wheel;
        Vector3 goal;

        public MartCart(Transform root, int who)
        {
            this.who = who;
            Cart = MartLook.Add("Cart", root);
            Cart.name = "Cart " + (who + 1);
            MartLook.Tint(Cart, "Tint", Color.Lerp(Make.PlayerColors[who], Color.white, 0.06f));
            Kid = new DenKid(root, "Shopper " + (who + 1));
            Kid.Root.localScale = Vector3.one * Big;
            Kid.Dress(GameManager.Dressed(who));
            for (int i = 0; i < shown.Length; i++) shown[i] = -1;
        }

        /// <summary>A bump: the cart hops.</summary>
        public void Jolt(float much) => bounceVel += much;

        Vector3 Place(int i) => Cart.TransformPoint(Places[i]);

        public void Update(MartState s, float dt)
        {
            var c = s.Shoppers[who];
            float t = s.Time;
            float k(float quick) => 1f - Mathf.Exp(-quick * dt);
            bool over = s.Outcome != 0;
            ride = Mathf.MoveTowards(ride, c.Riding ? 1f : 0f, dt * 5f);
            silly = Mathf.MoveTowards(silly, c.Silly > 0.08f ? 1f : 0f, dt * (c.Silly > 0.08f ? 9f : 4f));
            mood = Mathf.MoveTowards(mood, !over ? 0f : s.Outcome == who + 1 ? 1f : -1f, dt * 2.2f);
            lean = Mathf.Lerp(lean, Mathf.Clamp(c.Spin / 110f, -1f, 1f) * Mathf.Clamp01(Mathf.Abs(c.Speed) / 2.5f), k(8f));
            step += Mathf.Abs(c.Speed) * (c.Riding ? 0f : 1f) / (Stance.StepLength(c.Speed / Big) * Big) * dt;
            // The cart on its springs.
            bounceVel += (-bounce * 420f - bounceVel * 13f) * dt;
            bounce = Mathf.Clamp(bounce + bounceVel * dt, -0.02f, 0.14f);
            wheel += c.Speed * dt;
            float rattle = Mathf.Clamp01(Mathf.Abs(c.Speed) / 6f) * 0.0035f * Mathf.Sin(wheel * 31f);
            var turned = Quaternion.Euler(0f, c.Yaw, 0f);
            Vector3 at = new Vector3(c.Cart.x, Mathf.Max(0f, bounce) + rattle, c.Cart.y);
            Cart.localPosition = at;
            Cart.localRotation = turned * Quaternion.Euler(-bounce * 60f - 2.2f * ride, 0f, 3.2f * lean * ride);

            Things(s, c, t, dt);

            // The hand goes out for as long as the thing flies, and a little before they could.
            bool reaching = c.Hand >= 0 && c.HandFor < Rules.Toss * 0.75f;
            if (reaching) goal = c.HandFrom;
            grab = Mathf.MoveTowards(grab, reaching ? 1f : 0f, dt * (reaching ? 11f : 5f));
            Vector3 body = new Vector3(c.Body.x, Mathf.Max(0f, bounce) * ride, c.Body.y);
            float glance = 0f;
            if (c.Near >= 0 && c.Hand < 0 && !over)
            {
                Vector2 to = Spot(s, c) - c.Body;
                glance = Mathf.Clamp(Mathf.DeltaAngle(c.Yaw, Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg), -65f, 65f);
            }
            look = Mathf.Lerp(look, glance + lean * 14f, k(7f));
            Kid.Root.localPosition = body;
            Kid.Root.localRotation = turned;
            Kid.Show(new Errand
            {
                Speed = over ? c.Speed * 0.5f : c.Speed / Big, Step = step, Turn = lean, Ride = ride, Silly = silly, Grab = grab, Mood = mood, LookYaw = look, LookPitch = 4f,
                Goal = Kid.Root.InverseTransformPoint(goal),
            }, t);
        }

        /// <summary>Where what they could take right now is.</summary>
        static Vector2 Spot(MartState s, Pushing c) =>
            c.NearLoose >= 0 ? new Vector2(s.Floor[c.NearLoose].At.x, s.Floor[c.NearLoose].At.z) : s.Shop.BayOf(c.List[c.Near]).Nearest(c.Body);

        void Things(MartState s, Pushing c, float t, float dt)
        {
            for (int i = 0; i < things.Length; i++)
            {
                int product = c.List[i];
                if (shown[i] != product)
                {
                    if (things[i] != null) Object.Destroy(things[i].gameObject);
                    shown[i] = product;
                    things[i] = new GameObject("Place " + (i + 1)).transform;
                    things[i].SetParent(Cart.parent, false);
                    tilted[i] = MartLook.Product(product, things[i]);
                    Vector3 size = MartLook.Size(tilted[i]);
                    // Long things lie across the rack; the rest get a little turn each, as if somebody had thrown them in.
                    bool rack = i == 6 || i == 7;
                    float most = rack ? 0.30f : Wide;
                    scale[i] = Mathf.Min(1f, most / Mathf.Max(size.x, size.z), (rack ? 0.27f : High) / size.y);
                    tilted[i].localRotation = Quaternion.Euler(0f, (i * 73 % 5 - 2) * 9f, 0f);
                    landed[i] = 9f;
                    things[i].gameObject.SetActive(false);
                }
                bool has = c.Has[i], flies = c.Hand == i;
                if (things[i].gameObject.activeSelf != (has || flies)) { things[i].gameObject.SetActive(has || flies); if (has && !flies) landed[i] = 0f; }
                if (!has && !flies) { landed[i] = 0f; continue; }
                Vector3 place = Place(i);
                if (flies)
                {
                    float k = Mathf.Clamp01(c.HandFor / Rules.Toss), up = Mathf.Max(0.35f, 1.25f - Mathf.Max(c.HandFrom.y, place.y) * 0.5f);
                    things[i].position = Vector3.Lerp(c.HandFrom, place, Mathf.SmoothStep(0f, 1f, k)) + Vector3.up * (4f * k * (1f - k) * up);
                    things[i].rotation = Cart.rotation * Quaternion.Euler(360f * k * (i % 2 == 0 ? 1f : -1f), 0f, 0f);
                    things[i].localScale = Vector3.one * Mathf.Lerp(1f, scale[i], k);
                    landed[i] = 0f;
                    continue;
                }
                landed[i] += dt;
                float hop = Mathf.Max(0f, bounce) * 1.5f, squash = landed[i] < 0.3f ? Mathf.Sin(landed[i] / 0.3f * Mathf.PI) * 0.13f : 0f;
                if (c.Lane >= 0 && c.Full && s.Outcome == 0 && c.Scanned == i) hop += 0.07f * Mathf.Sin(Mathf.Clamp01(c.ScanFor / Rules.Scan) * Mathf.PI); // its turn to be scanned
                things[i].position = place + Vector3.up * hop;
                things[i].rotation = Cart.rotation;
                things[i].localScale = new Vector3(scale[i] * (1f + squash * 0.6f), scale[i] * (1f - squash), scale[i] * (1f + squash * 0.6f));
            }
        }
    }
}
