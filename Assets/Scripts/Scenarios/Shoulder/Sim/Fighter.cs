using Foresight;
using UnityEngine;

namespace Shoulder.Sim
{
    /// <summary>Where somebody is: in the driver's seat, hanging on to the truck, or on the road.</summary>
    public enum Place { Seat, Truck, Foot }

    /// <summary>One of the two.</summary>
    public sealed class Fighter
    {
        public int Who;
        public bool Drives;
        public Place Place;
        public float Hp = Rules.Health, Yaw, Pitch;
        /// <summary>On the truck: along it and round it (see Truck).</summary>
        public float Z, S;
        /// <summary>On the road, seen from the truck.</summary>
        public Vector3 At, Speed;
        /// <summary>In the seat, how far they lean: x to the right, y forward (below 0: down). On the truck, y below 0: how far they've dropped or how flat they lie, 0 to -1.</summary>
        public Vector2 Lean;
        public int Slot;
        public readonly int[] Mag = new int[2], Spare = new int[2];
        /// <summary>Until the next shot or blow, until it's loaded, until a blow lands, and how long they can't do anything.</summary>
        public float Cool, Loading, Wind, Stun;
        /// <summary>The blow that is on its way is one with the fist. Fist: which.</summary>
        public bool Punching;
        public int Fist;
        /// <summary>How long the clipboard (or an arm) has been up. 0: it isn't.</summary>
        public float Raised;
        public float Shield = Rules.ShieldHp;
        public float Healing;
        public int Bandages = Rules.Bandages, Gas, Charges;
        public float Roll, RollCool;
        public Vector2 RollWay;
        public bool Crouched;
        /// <summary>In the seat, once it has stopped: how long they've been pushing a door.</summary>
        public float Leaving;
        /// <summary>How fast they climb, for their hands and feet.</summary>
        public Vector2 Pace;
        public Stick Held;

        public bool Dead => Hp <= 0f;
        public Arm Arm => Drives ? (Arm)Mathf.Min(Slot, 2) : Slot == 0 ? Arm.Silenced : Slot == 1 ? Arm.Knife : Arm.Fists;
        public bool Flat => Place == Place.Truck && Lean.y < -0.6f && OnRoof;
        public bool OnRoof => Place == Place.Truck && Mathf.Abs(S) < Truck.Wide(Z) - 0.12f;
        public bool Blocks => Raised > 0f && Shield > 0f && Stun <= 0f;

        public static Vector3 Look(float yaw, float pitch)
        {
            float a = yaw * Mathf.Deg2Rad, b = pitch * Mathf.Deg2Rad, c = Mathf.Cos(b);
            return new Vector3(Mathf.Sin(a) * c, Mathf.Sin(b), Mathf.Cos(a) * c);
        }
        public Vector3 Ahead => Look(Yaw, Pitch);

        /// <summary>The body: hips, chest and head, and which way is up along it.</summary>
        public void Body(out Vector3 hips, out Vector3 chest, out Vector3 head)
        {
            if (Place == Place.Seat)
            {
                head = Truck.Seat + new Vector3(Lean.x * (Lean.x < 0f ? 0.66f : 0.6f), Mathf.Min(Lean.y, 0f) * -Mathf.Min(Lean.y, 0f) * 0.64f - Mathf.Abs(Lean.x) * 0.04f - Mathf.Max(Lean.y, 0f) * 0.05f, Mathf.Max(Lean.y, 0f) * 0.42f + Mathf.Min(Lean.y, 0f) * 0.05f);
                hips = Truck.Hips;
                chest = Vector3.Lerp(hips, head, 0.58f);
                return;
            }
            if (Place == Place.Foot)
            {
                float k = Dead ? 0.12f : Roll > 0f ? 0.5f : Crouched ? 0.62f : 1f;
                hips = At + new Vector3(0f, 0.92f * k, 0f); chest = At + new Vector3(0f, 1.32f * k, 0f); head = At + new Vector3(0f, 1.66f * k, 0f);
                return;
            }
            var spot = Truck.Spot(Z, S, out var way);
            float flat = Mathf.Clamp01(-Lean.y), up = Mathf.Clamp01(way.y);
            // On the roof they crouch, or lie down; on the side they hang by their hands, or drop as far as their arms let them
            Vector3 roof = spot + new Vector3(0f, Mathf.Lerp(0.42f, 0.18f, flat), Mathf.Lerp(-0.1f, -0.4f, flat)), roofChest = spot + new Vector3(0f, Mathf.Lerp(0.78f, 0.2f, flat), Mathf.Lerp(0.05f, 0.05f, flat)), roofHead = spot + new Vector3(0f, Mathf.Lerp(1.08f, 0.28f, flat), Mathf.Lerp(0.16f, 0.4f, flat));
            // At the front edge of the cab they hang over it, head down before the windshield
            float over = OnRoof ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.9f, 1.25f, Z)) * (1f - flat) : 0f;
            if (over > 0f)
            {
                roof = Vector3.Lerp(roof, spot + new Vector3(0f, 0.24f, -0.25f), over);
                roofChest = Vector3.Lerp(roofChest, new Vector3(spot.x, 3.36f, 1.7f), over);
                roofHead = Vector3.Lerp(roofHead, new Vector3(spot.x, 3.0f, 1.9f), over);
            }
            Vector3 hang = spot + new Vector3(way.x * 0.36f, -0.85f * flat, 0f);
            hips = Vector3.Lerp(hang + new Vector3(0f, -0.42f, 0f), roof, up); chest = Vector3.Lerp(hang, roofChest, up); head = Vector3.Lerp(hang + new Vector3(0f, 0.36f, 0f), roofHead, up);
        }

        public Vector3 Eye { get { Body(out _, out _, out var h); return h; } }
        public Vector3 Chest { get { Body(out _, out var c, out _); return c; } }

        /// <summary>From where they see and aim: their own eyes in the seat, over their shoulder elsewhere. The camera stands just there.</summary>
        public Vector3 Camera(out Vector3 pivot)
        {
            Body(out _, out var chest, out var head);
            if (Place == Place.Seat) { pivot = head; return head; }
            var q = Quaternion.Euler(-Pitch, Yaw, 0f);
            if (Place == Place.Foot)
            {
                pivot = At + new Vector3(0f, Crouched ? 1.15f : 1.6f, 0f);
                return pivot + q * new Vector3(0.62f, 0.12f, -2.7f);
            }
            var spot = Truck.Spot(Z, S, out var way);
            pivot = spot + way * 0.55f + new Vector3(0f, 0.75f * way.y + 0.3f, 0f);
            // Off the side of the truck, never through it
            var at = pivot + q * new Vector3(0.55f, 0.25f, -2.9f);
            float w = Truck.Wide(Z) + 0.55f * Mathf.Abs(way.x), over = Mathf.Max(0f, w - Mathf.Abs(at.x));
            if (Mathf.Abs(way.x) > 0.3f && at.y < Truck.Tall(at.z) + 0.3f && at.x * way.x < w * Mathf.Abs(way.x)) at.x += Mathf.Sign(way.x) * (w - at.x * Mathf.Sign(way.x));
            else if (at.y < Truck.Tall(Mathf.Clamp(at.z, Truck.Back, 1f)) + 0.35f && over > 0f) at.y = Truck.Tall(Mathf.Clamp(at.z, Truck.Back, 1f)) + 0.35f;
            return at;
        }

        /// <summary>Which window they are at, close enough to reach through it, or -1.</summary>
        public int Window
        {
            get
            {
                if (Place != Place.Truck || Z < -0.35f) return -1;
                if (OnRoof) return Mathf.Abs(S) < 0.75f && Mathf.Abs(Z - Truck.HatchZ) < 0.62f ? Truck.Hatch : Z > 0.95f ? Truck.Shield : -1;
                return Mathf.Abs(S) > Truck.Wide(Z) + 0.3f ? S < 0f ? Truck.Left : Truck.Right : -1;
            }
        }

        /// <summary>Where the bullets of whoever stands outside come from.</summary>
        public Vector3 Muzzle => Window == Truck.Shield && Lean.y > -0.4f ? new Vector3(S, 2.95f, 1.95f) : Chest + new Vector3(0f, 0.12f, 0f);

        /// <summary>Where a hand of theirs would come from at that window.</summary>
        public Vector3 Reach
        {
            get
            {
                if (Place != Place.Truck) return Chest;
                var spot = Truck.Spot(Z, S, out _);
                int w = Window;
                return w == Truck.Hatch ? new Vector3(Mathf.Clamp(S, -0.4f, 0.4f), Truck.CabHigh, Mathf.Clamp(Z, Truck.HatchZ - 0.35f, Truck.HatchZ + 0.35f)) : w == Truck.Shield ? new Vector3(S * 0.9f, 2.88f, 1.44f) : w >= 0 ? new Vector3(w == Truck.Right ? 0.5f : spot.x, Mathf.Clamp(Chest.y, 2.2f, 2.9f), spot.z) : Chest;
            }
        }

        public void Sync(Tape t)
        {
            int what = (int)Place | Slot << 2 | (Punching ? 16 : 0) | (Crouched ? 32 : 0) | Bandages << 6 | Gas << 8 | Charges << 9 | Fist << 10, shots = Mag[0] | Spare[0] << 5 | Mag[1] << 10 | Spare[1] << 15;
            t.Do(ref what); t.Do(ref shots);
            Place = (Place)Mathf.Min(what & 3, 2); Slot = Mathf.Min(what >> 2 & 3, 2); Punching = (what & 16) != 0; Crouched = (what & 32) != 0; Bandages = what >> 6 & 3; Gas = what >> 8 & 1; Charges = what >> 9 & 1; Fist = what >> 10 & 1;
            Mag[0] = shots & 31; Spare[0] = shots >> 5 & 31; Mag[1] = shots >> 10 & 31; Spare[1] = shots >> 15 & 31;
            t.Do(ref Hp); t.Do(ref Yaw); t.Do(ref Pitch); t.Do(ref Shield);
            t.Open();
            t.Rare(ref Z); t.Rare(ref S); t.Rare(ref At); t.Rare(ref Speed); t.Rare(ref Lean); t.Rare(ref Cool); t.Rare(ref Loading); t.Rare(ref Wind); t.Rare(ref Stun); t.Rare(ref Raised); t.Rare(ref Healing); t.Rare(ref Roll); t.Rare(ref RollCool); t.Rare(ref RollWay); t.Rare(ref Leaving);
            t.Close();
            t.Do(ref Pace);
            long all = Held.Pack();
            int a = (int)(all & 0xFFFFFF), b = (int)(all >> 24);
            t.Do(ref a); t.Do(ref b);
            if (!t.Writing) Held = Stick.Unpack((long)a | (long)b << 24);
        }
    }
}
