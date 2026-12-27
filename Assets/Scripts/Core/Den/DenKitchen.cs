using Den.Sim;
using UnityEngine;

namespace Den
{
    /// <summary>
    /// What moves in the kitchen (Art/Den/kitchen.py): the fridge's door and the microwave's, what stands on the shelves, and what
    /// somebody gets for themselves, until the last bite of it is gone. When what happens is in Den/Sim/Kitchen.cs.
    /// </summary>
    public sealed class DenKitchen
    {
        /// <summary>What our own player has: that's what you see in there.</summary>
        public Fridge Stock;
        /// <summary>Somebody at this machine stands in front of it and thinks. What they're about to take, too.</summary>
        public bool Browsed;
        public Food Chosen;

        /// <summary>What somebody eats: as it is, and with every bite that's out of it.</summary>
        sealed class Serving
        {
            public readonly Transform[,] Bits = new Transform[Kitchen.Menu.Length + 1, Kitchen.Bites];
            public Transform Plate, Spoon, Spoonful;
            public Vector3 At;         // where it was last, in the room
            public Quaternion Turn;
        }

        /// <summary>From the counter's own numbers to the room's, as Floor.ByCounter does it.</summary>
        static readonly Quaternion facing = Quaternion.Euler(0f, Floor.CounterTurn, 0f);

        readonly Transform room, root, fridge, micro, table, spare;
        readonly GameObject bulb;
        readonly Transform[] shelf = new Transform[Kitchen.Menu.Length + 1];
        readonly float[] out_ = new float[Kitchen.Menu.Length + 1]; // forward on the shelf
        readonly Serving[] servings = new Serving[Party.Most];
        readonly DenModel things;
        /// <summary>The fridge's door, for whatever is stuck on it.</summary>
        public Transform Fridge => fridge;
        float held, light, round;

        public DenKitchen(Transform room)
        {
            this.room = room;
            things = DenLook.Add("Kitchen", room);
            root = things.Root;
            var counter = new GameObject("Counter").transform;
            counter.SetParent(root, false);
            counter.localPosition = Floor.ByCounter(Vector3.zero);
            counter.localRotation = facing;
            Transform Part(string name, Vector3 own)
            {
                var part = things.Joint(name, Vector3.zero);
                part.SetParent(counter, false);
                part.localPosition = own;
                return part;
            }
            fridge = Part("FridgeDoor", Floor.FridgeHinge);
            micro = Part("MicroDoor", Floor.MicroHinge);
            table = Part("Turntable", Floor.OwnPlate + Vector3.down * 0.012f);
            var glow = Part("MicroLight", table.localPosition);
            bulb = glow.gameObject;
            // The rest is only there to be copied.
            spare = new GameObject("Spare").transform;
            spare.SetParent(root, false);
            foreach (string part in new[] { "Plate", "Spoon", "Spoonful" }) things.Joint(part, Vector3.zero).SetParent(spare, false);
            foreach (var d in Kitchen.Menu) for (int n = 0; n < Kitchen.Bites; n++) if (things.All.Exists(p => p.part == d.Food.ToString() + n)) things.Joint(d.Food.ToString() + n, Vector3.zero).SetParent(spare, false);
            spare.gameObject.SetActive(false);
            foreach (var d in Kitchen.Menu)
            {
                var spot = shelf[(int)d.Food] = new GameObject(d.Name).transform;
                spot.SetParent(root, false);
                Copy(d.Food + "0", spot).localPosition = new Vector3(0f, Up(d.Food), 0f);
                if (Up(d.Food) < Plated) Copy("Plate", spot);
            }
        }

        const float Plated = 0.03f;
        /// <summary>How high the middle of it is over whatever it stands on. What lies lies on a plate.</summary>
        static float Up(Food food) => food == Food.Soda ? 0.052f : food == Food.Mac ? 0.036f : 0.022f;
        /// <summary>Lying down, the end to bite looks out at you.</summary>
        static Quaternion Lying(Food food) => Up(food) < Plated ? facing * Quaternion.Euler(0f, 160f, 0f) : facing;

        Transform Copy(string part, Transform under)
        {
            var from = spare.Find(part);
            var made = from != null ? Object.Instantiate(from.gameObject, under, false).transform : new GameObject(part).transform;
            if (from == null) made.SetParent(under, false);
            made.name = part;
            return made;
        }

        Serving Of(int p)
        {
            if (servings[p] != null) return servings[p];
            var s = servings[p] = new Serving { Plate = Copy("Plate", room), Spoon = Copy("Spoon", room) };
            s.Spoonful = Copy("Spoonful", s.Spoon);
            foreach (var d in Kitchen.Menu)
                for (int n = 0; n < Kitchen.Bites; n++)
                    if (spare.Find(d.Food.ToString() + n) != null) s.Bits[(int)d.Food, n] = Copy(d.Food.ToString() + n, room);
            return s;
        }

        static void On(Transform t, bool on) { if (t != null && t.gameObject.activeSelf != on) t.gameObject.SetActive(on); }

        public void Step(Party party, DenKid[] kids, float t, float dt)
        {
            float door = 0f, leaf = 0f;
            bool hums = false, reaches = Browsed;
            Food taking = Food.None;
            for (int p = 0; p < kids.Length; p++)
            {
                var g = party.Guests[p];
                bool eats = g.Now == Doing.Snacking && g.Snack != Food.None;
                if (eats || servings[p] != null) Serve(g, kids[p], Of(p), eats, dt);
                if (!eats) continue;
                door = Mathf.Max(door, Kitchen.Fridge(g.Clock));
                leaf = Mathf.Max(leaf, Kitchen.Micro(g.Snack, g.Clock));
                hums |= Kitchen.Hums(g.Snack, g.Clock);
                reaches |= g.Clock < Kitchen.OpenAt + 0.1f && held > 0.5f; // it's open already
                if (g.Clock < Kitchen.GrabAt) taking = g.Snack;
            }
            held = Mathf.MoveTowards(held, reaches ? 1f : 0f, dt * 2.6f);
            door = Mathf.Max(door, Q.Ease(held));
            fridge.localRotation = Quaternion.Euler(0f, -Floor.FridgeTurn * door, 0f);
            micro.localRotation = Quaternion.Euler(0f, Floor.MicroTurn * leaf, 0f);
            if (hums) round = Mathf.Repeat(round + dt * 60f, 360f);
            table.localRotation = Quaternion.Euler(0f, round, 0f);
            light = Mathf.MoveTowards(light, hums ? 1f : leaf > 0.02f ? 0.7f : 0f, dt * 12f);
            if (bulb.activeSelf != light > 0f) bulb.SetActive(light > 0f);
            if (light > 0f) things.Glow("MicroLight", 0.7f * light * (hums ? 0.94f + 0.06f * Mathf.Sin(t * 50f) : 1f));
            DenLook.Boxes(Mathf.Clamp01(door * 1.5f), light);

            foreach (var d in Kitchen.Menu)
            {
                int i = (int)d.Food;
                On(shelf[i], taking == d.Food || Stock != null && Stock.Of(d.Food) > 0);
                float k = Q.Ease(out_[i] = Mathf.MoveTowards(out_[i], Browsed && Chosen == d.Food ? 1f : 0f, dt * 6f));
                shelf[i].localPosition = Floor.OnShelf(d.Food) + facing * new Vector3(0f, 0.010f + 0.004f * Mathf.Sin(t * 5f), 0.050f) * k;
                shelf[i].localRotation = Lying(d.Food) * Quaternion.Euler(0f, 14f * Mathf.Sin(t * 2.4f) * k, 0f);
            }
        }

        /// <summary>From the shelf into their hand, onto the plate in the microwave and back, and away with it.</summary>
        void Serve(Guest g, DenKid kid, Serving s, bool eats, float dt)
        {
            Food food = eats ? g.Snack : Food.None;
            float c = g.Clock;
            bool cooks = Kitchen.Cooks(food, c), holds = kid.Stance.Treat != Food.None && Kitchen.Holds(food, c);
            int bitten = Kitchen.Bitten(food, c), shown = food == Food.Soda ? 0 : food == Food.Mac ? Mathf.Min(bitten, Kitchen.Bites - 1) : bitten;
            Vector3 up = new Vector3(0f, Up(food), 0f), at = s.At;
            Quaternion turn = s.Turn, dish = Quaternion.Euler(0f, round, 0f) * Lying(food);
            if (cooks)
            {
                float k = Q.Ease(Kitchen.InAt, Kitchen.InAt + 0.16f, c);
                at = Vector3.Lerp(at, Floor.MicroPlate + up, k); turn = Quaternion.Slerp(turn, dish, k);
            }
            else if (holds)
            {
                // Picked up from where it was.
                bool warm = c >= Kitchen.OutAt;
                float k = warm ? Q.Ease(Kitchen.OutAt, Kitchen.OutAt + 0.18f, c) : Q.Ease(Kitchen.GrabAt, Kitchen.GrabAt + 0.18f, c);
                Vector3 hand = room.InverseTransformPoint(kid.Root.TransformPoint(kid.Stance.TreatAt));
                Quaternion palm = Quaternion.Inverse(room.rotation) * kid.Root.rotation * kid.Stance.TreatTurn;
                at = Vector3.Lerp(warm ? Floor.MicroPlate + up : Floor.OnShelf(food) + up, hand, k);
                turn = Quaternion.Slerp(warm ? dish : Lying(food), palm, k);
            }
            s.At = at; s.Turn = turn;
            for (int f = 1; f < s.Bits.GetLength(0); f++)
                for (int n = 0; n < Kitchen.Bites; n++)
                {
                    bool on = f == (int)food && n == shown && (cooks || holds);
                    On(s.Bits[f, n], on);
                    if (on) { s.Bits[f, n].localPosition = at; s.Bits[f, n].localRotation = turn; }
                }
            On(s.Plate, cooks && up.y < Plated);
            if (cooks) { s.Plate.localPosition = Floor.MicroPlate; s.Plate.localRotation = dish; }
            bool spoon = holds && kid.Stance.Spoon;
            On(s.Spoon, spoon);
            if (!spoon) return;
            s.Spoon.localPosition = room.InverseTransformPoint(kid.Root.TransformPoint(kid.Stance.SpoonAt));
            s.Spoon.localRotation = Quaternion.Inverse(room.rotation) * kid.Root.rotation * kid.Stance.SpoonTurn;
            On(s.Spoonful, bitten < Kitchen.Bites && (bitten == 0 ? c > Kitchen.BiteAt(food, 0) - 0.34f : c > Kitchen.BiteAt(food, bitten - 1) + 0.3f));
        }
    }
}
