using System.Collections.Generic;
using Den.Sim;
using UnityEngine;

namespace Den
{
    /// <summary>
    /// You can see what somebody has eaten, for as long as it hasn't been in a match: it's all around them, in the living room and for
    /// everybody. Every snack has a look of its own (the models are Treats() in Art/Den/kitchen.py, what it does to how they stand is
    /// in Stance.Eat.cs):
    ///
    ///   Pizza      slices that circle them like shields
    ///   Hot wings  a red head, fire from the mouth and steam out of the ears
    ///   Cookie     golden sparks, and the fortune itself over their head
    ///   Soda       bubbles, and they can't keep still
    ///   Mac        a golden glow, with macaroni in orbit
    ///   Garlic     a green cloud with flies, and whoever comes close holds their nose
    /// </summary>
    public sealed class DenTreats
    {
        const float Near = 1.25f; // this close to garlic bread you smell it
        const int Puffs = 14;     // in its cloud
        static readonly string[] Parts = { "Slice", "Noodle", "Bubble", "Puff", "Flame", "Spark", "Slip", "Fly", "FlyWing" };

        /// <summary>What's around one of them.</summary>
        sealed class Cloud
        {
            public Food Food;
            public float On, Age; // how much of it there is, 0 to 1, and for how long
            public readonly List<Bit> Bits = new List<Bit>();
            public Transform Root;
            public float Down;    // they sit
        }

        /// <summary>One thing in it. Head: it belongs to their head, so whoever looks out of that doesn't see it.</summary>
        sealed class Bit { public Transform At; public Renderer[] All; public bool Head; public int Layer; public int I; public string Part; }

        readonly Transform room, spare;
        readonly DenModel models;
        readonly Cloud[] clouds = new Cloud[Party.Most];
        readonly float[] stench = new float[Party.Most];

        public DenTreats(Transform room)
        {
            this.room = room;
            models = DenLook.Add("Treats", room);
            spare = models.Root;
            foreach (string part in Parts) models.Joint(part, Vector3.zero);
            spare.gameObject.SetActive(false);
            for (int p = 0; p < clouds.Length; p++)
            {
                clouds[p] = new Cloud { Root = new GameObject("Treat " + (p + 1)).transform };
                clouds[p].Root.SetParent(room, false);
            }
        }

        /// <summary>Everybody's. After the kids have been put where they are.</summary>
        public void Step(Party party, DenKid[] kids, float t, float dt)
        {
            for (int p = 0; p < kids.Length; p++)
            {
                var g = party.Guests[p];
                var c = clouds[p];
                Food now = g.Here ? g.Fed : Food.None;
                if (now != c.Food && (c.On <= 0f || now != Food.None)) Begin(c, now, now == g.Snack && now != Food.None);
                c.On = Mathf.MoveTowards(c.On, now == c.Food && now != Food.None ? 1f : 0f, dt * 2.2f);
                c.Age += dt;
                c.Down = Mathf.MoveTowards(c.Down, g.Down || g.Now == Doing.Sitting ? 1f : 0f, dt * 2.5f);
                bool shown = g.Here && c.Food != Food.None && c.On > 0f && !kids[p].Away;
                if (c.Root.gameObject.activeSelf != shown) c.Root.gameObject.SetActive(shown);
                Shine(kids[p], c, shown, t);
                if (!shown) continue;
                var k = kids[p];
                int hidden = k.Unseen, body = k.Stance.Own ? hidden : 0;
                foreach (var b in c.Bits)
                {
                    int layer = b.Head ? hidden : body;
                    if (layer != b.Layer) { b.Layer = layer; foreach (var r in b.All) r.gameObject.layer = layer; }
                    Put(c, b, k, g, t + p * 5.3f);
                }
            }

            // Garlic bread is everybody's business.
            for (int p = 0; p < kids.Length; p++)
            {
                bool smells = false;
                var g = party.Guests[p];
                for (int q = 0; q < kids.Length; q++)
                    smells |= q != p && g.Here && party.Guests[q].Here && party.Guests[q].Fed == Food.Garlic && g.Fed != Food.Garlic && (party.Guests[q].At - g.At).magnitude < Near;
                stench[p] = Mathf.MoveTowards(stench[p], smells ? 1f : 0f, dt * 3.5f);
                kids[p].Stance.Stench = stench[p];
            }
        }

        void Begin(Cloud c, Food food, bool fresh)
        {
            foreach (var b in c.Bits) Object.Destroy(b.At.gameObject);
            c.Bits.Clear();
            c.Food = food;
            c.On = 0f;
            c.Age = fresh ? 0f : 9f;
            switch (food)
            {
                case Food.Pizza: Add(c, "Slice", 4); break;
                case Food.Wings: Add(c, "Flame", 6, true); Add(c, "Puff", 8, true); break;
                case Food.Cookie: Add(c, "Spark", 12); Add(c, "Slip", 1, true); break;
                case Food.Soda: Add(c, "Bubble", 18); break;
                case Food.Mac: Add(c, "Noodle", 8); Add(c, "Spark", 5); break;
                case Food.Garlic: Add(c, "Puff", Puffs); Add(c, "Fly", 3); break;
            }
        }

        void Add(Cloud c, string part, int count, bool head = false)
        {
            for (int i = 0; i < count; i++)
            {
                var from = spare.Find(part);
                if (from == null) return;
                var b = new Bit { At = Object.Instantiate(from.gameObject, c.Root, false).transform, I = i, Head = head, Part = part };
                if (part == "Fly")
                    for (int side = 0; side < 2; side++)
                    {
                        var wing = Object.Instantiate(spare.Find("FlyWing").gameObject, b.At, false).transform;
                        wing.localScale = new Vector3(side == 0 ? 1f : -1f, 1f, 1f);
                    }
                b.All = b.At.GetComponentsInChildren<Renderer>(true);
                if (part == "Puff") foreach (var r in b.All) models.Paint(r, c.Food == Food.Garlic ? DenLook.Rgb(i % 3 == 0 ? 0xB9D65Au : 0x8FBF4Au) : DenLook.Rgb(0xF4F1EA), Color.white);
                c.Bits.Add(b);
            }
        }

        /// <summary>A fever for whoever had hot wings, and gold for macaroni and cheese.</summary>
        static void Shine(DenKid kid, Cloud c, bool shown, float t)
        {
            float k = shown ? c.On : 0f;
            Color head = Color.black, body = Color.black;
            if (c.Food == Food.Wings) head = new Color(0.55f, 0.07f, 0.02f) * (k * (0.72f + 0.28f * Mathf.Sin(t * 5f)));
            if (c.Food == Food.Mac) head = body = new Color(0.36f, 0.24f, 0.05f) * (k * (0.62f + 0.38f * Mathf.Sin(t * 2.6f)));
            kid.Shine(head, body);
        }

        static float Noise(int i, float k) => Mathf.Repeat(Mathf.Sin(i * 12.9898f + k * 78.233f) * 43758.5453f, 1f);

        /// <summary>Where one of the things is now. Sizes, turns and places are in the room.</summary>
        void Put(Cloud c, Bit b, DenKid kid, Guest g, float t)
        {
            Transform head = kid.On(Limb.Head);
            Vector3 lips = kid.Stance.Lips - Mask.Middle; // from the face
            float ears = kid.Masked ? kid.Stance.Mask.Side : Mask.Wide;
            Vector3 feet = Floor.World(g.At), face = room.InverseTransformPoint(kid.Face), at;
            Quaternion looks = Quaternion.Inverse(room.rotation) * head.rotation, turn = Quaternion.identity;
            float pop = 1f + 0.5f * Mathf.Sin(Mathf.Clamp01(c.Age / 0.5f) * Mathf.PI), size = Q.Ease(c.On); // it bursts out of whoever has just swallowed
            int i = b.I;
            // The middle of them: their chest, or the face of whoever sits, since there's a couch round the rest.
            Vector3 mid = Vector3.Lerp(new Vector3((feet.x + face.x) * 0.5f, face.y - 0.34f, (feet.z + face.z) * 0.5f), face + Vector3.up * 0.02f, c.Down);
            float wide = Mathf.Lerp(0.42f, 0.33f, c.Down) * Mathf.Lerp(0.3f, 1f, size) * pop;

            if (b.Part == "Slice")
            {
                // Four shields, points down, their cheese to the outside.
                float a = t * 1.5f + i * Mathf.PI / 2f;
                Vector3 way = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                at = mid + way * wide + Vector3.up * (0.045f * Mathf.Sin(t * 2.3f + i * 1.7f));
                turn = Quaternion.LookRotation(way) * Quaternion.Euler(90f, 0f, 0f) * Quaternion.Euler(0f, 10f * Mathf.Sin(t * 3.1f + i), 0f);
                size *= 1.15f;
            }
            else if (b.Part == "Noodle")
            {
                // Two rings of four, tilted against each other, like an atom.
                float a = t * 2.4f + i * Mathf.PI / 2f + (i > 3 ? 0.7f : 0f);
                at = mid + Quaternion.Euler(i > 3 ? 32f : -32f, 20f, 0f) * new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * wide;
                turn = Quaternion.Euler(t * 130f + i * 50f, t * 90f + i * 70f, 0f);
                size *= 1.25f;
            }
            else if (b.Part == "Spark")
            {
                // Here and gone again, somewhere else every time.
                float life = t * 0.9f + Noise(i, 1f), age = Mathf.Repeat(life, 1f);
                int n = i + 31 * (int)Mathf.Floor(life);
                float a = Noise(n, 2f) * Mathf.PI * 2f, far = 0.24f + 0.16f * Noise(n, 3f);
                at = mid + new Vector3(Mathf.Sin(a) * far, Mathf.Lerp(-0.45f, 0.46f, Noise(n, 4f)) * (1f - 0.55f * c.Down) + 0.10f * age, Mathf.Cos(a) * far);
                turn = Quaternion.LookRotation(new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a))) * Quaternion.Euler(0f, 0f, 90f * age);
                size *= Mathf.Sin(age * Mathf.PI) * (0.7f + 0.8f * Noise(n, 5f));
            }
            else if (b.Part == "Slip")
            {
                // It turns a little to the left and to the right, and all the way round now and then.
                float round = Mathf.Repeat(t * 0.12f, 1f), spin = round > 0.86f ? Q.Ease((round - 0.86f) / 0.14f) * 360f : 26f * Mathf.Sin(round / 0.86f * Mathf.PI * 4f);
                at = face + new Vector3(0f, 0.33f + kid.Tall + 0.012f * Mathf.Sin(t * 2f), 0f);
                turn = Quaternion.Euler(0f, 180f * Mathf.Round(Mathf.Repeat(g.Turn, 360f) / 180f) + spin, 3f * Mathf.Sin(t * 1.7f));
                size *= 1.25f * pop;
            }
            else if (b.Part == "Bubble")
            {
                float speed = 0.34f + 0.16f * Noise(i, 1f), life = t * speed + Noise(i, 2f), age = Mathf.Repeat(life, 1f);
                int n = i + 31 * (int)Mathf.Floor(life);
                float a = Noise(n, 3f) * Mathf.PI * 2f + 1.2f * age, far = (0.17f + 0.15f * Noise(n, 4f)) * (0.7f + 0.3f * age);
                float low = Mathf.Lerp(0.15f, mid.y - 0.2f, c.Down), high = face.y + 0.42f;
                // Every third one comes out of the mouth: too much of it at once.
                Vector3 from = i % 3 == 0 ? face + looks * (lips + new Vector3(0f, 0.004f, 0.018f)) : new Vector3(mid.x + Mathf.Sin(a) * far, low, mid.z + Mathf.Cos(a) * far);
                at = i % 3 == 0 ? from + looks * new Vector3(0.10f * (Noise(n, 6f) - 0.5f), 0f, 0.20f * Mathf.Sqrt(age)) + Vector3.up * (0.45f * age * age) : new Vector3(from.x, Mathf.Lerp(low, high, age), from.z);
                at += new Vector3(Mathf.Sin(t * 5f + i * 2f), 0f, Mathf.Cos(t * 4.3f + i)) * 0.012f;
                size *= (0.55f + 0.85f * Noise(n, 5f)) * Q.Ease(0f, 0.12f, age) * (age > 0.95f ? 1.35f - (age - 0.95f) * 27f : 1f); // and pop
                turn = Quaternion.LookRotation(new Vector3(0.25f, 0f, -1f)); // where the light sits on it
            }
            else if (b.Part == "Flame")
            {
                // Out of the mouth, for as long as it's open: see After() in Stance.Eat.cs.
                float age = Mathf.Repeat(t * 2.4f + i / 6f, 1f);
                bool open = kid.Stance.Mouth == Mouth.Oh && g.Now != Doing.Snacking;
                at = face + looks * (lips + new Vector3(0f, 0f, 0.003f) + new Vector3(0.03f * (Noise(i, 1f) - 0.5f) * age, 0.05f * age * age, 0.27f * age));
                turn = looks * Quaternion.Euler(80f - 25f * age, 0f, 0f) * Quaternion.Euler(0f, 57f * i + 200f * age, 0f);
                size *= (open ? 1f : 0f) * (0.35f + 1.1f * age) * Q.Ease(1f, 0.55f, age);
            }
            else if (b.Part == "Puff" && c.Food == Food.Wings)
            {
                // Out of both ears, like a kettle.
                float age = Mathf.Repeat(t * 1.1f + (i / 2) / 4f + (i % 2) * 0.12f, 1f), side = i % 2 == 0 ? -1f : 1f;
                at = face + looks * new Vector3(side * (ears + 0.007f + 0.17f * Mathf.Sqrt(age)), -0.01f, 0f) + Vector3.up * (0.20f * age * age);
                turn = Quaternion.Euler(0f, i * 77f + 60f * age, 40f * age * side);
                size *= (0.25f + 0.85f * age) * Q.Ease(1f, 0.6f, age);
            }
            else if (b.Part == "Puff")
            {
                // It hangs round them, and gets about.
                float speed = 0.16f + 0.08f * Noise(i, 1f), life = t * speed + i / (float)Puffs, age = Mathf.Repeat(life, 1f);
                int n = i + 31 * (int)Mathf.Floor(life);
                float a = Noise(n, 2f) * Mathf.PI * 2f + 0.8f * age, far = 0.20f + 0.20f * Noise(n, 3f);
                at = new Vector3(mid.x + Mathf.Sin(a) * far, Mathf.Lerp(Mathf.Lerp(0.25f, mid.y - 0.12f, c.Down), face.y + 0.34f, age), mid.z + Mathf.Cos(a) * far);
                turn = Quaternion.Euler(0f, i * 77f + 40f * t, 0f);
                size *= (1.3f + 1.2f * Noise(n, 4f)) * Mathf.Sin(age * Mathf.PI);
            }
            else
            {
                // A fly has its own ideas.
                float a = t * (2.9f + 0.5f * i) + i * 2.1f;
                Vector3 Path(float s) => new Vector3(Mathf.Sin(s) + 0.35f * Mathf.Sin(s * 3.7f + i), 0.45f * Mathf.Sin(s * 1.7f + i * 2f) + 0.18f * Mathf.Sin(s * 5.3f), Mathf.Cos(s * 0.93f) + 0.3f * Mathf.Cos(s * 4.1f + i)) * 0.27f;
                at = face + Vector3.up * 0.06f + Path(a);
                Vector3 way = Path(a + 0.03f) - Path(a);
                if (way.sqrMagnitude > 1e-8f) turn = Quaternion.LookRotation(way.normalized);
                size *= 1.5f;
                for (int k = 0; k < b.At.childCount; k++)
                {
                    var wing = b.At.GetChild(k);
                    if (wing.name.StartsWith("FlyWing")) wing.localRotation = Quaternion.Euler(0f, 0f, 38f * Mathf.Sin(t * 90f + i) * wing.localScale.x);
                }
            }
            b.At.localPosition = at;
            b.At.localRotation = turn;
            b.At.localScale = Vector3.one * Mathf.Max(0.0001f, size);
        }
    }
}
