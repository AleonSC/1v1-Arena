using UnityEngine;

namespace Shoulder.Sim
{
    public sealed partial class Match
    {
        void Do(Fighter p, Stick s, float dt)
        {
            p.Yaw = s.Yaw; p.Pitch = s.Pitch;
            p.Stun = Mathf.Max(0f, p.Stun - dt);
            if (p.Place == Place.Seat) Sit(p, s, dt); else if (p.Place == Place.Truck) Hang(p, s, dt); else Walk(p, s, dt);
            Arms(p, s, dt);
        }

        // ---------------------------------------------------------------- in the seat

        void Sit(Fighter p, Stick s, float dt)
        {
            var to = Vector2.zero;
            if (s.Dodge && p.Healing <= 0f && p.Stun <= 0f && s.Move.sqrMagnitude > 0.1f) to = Mathf.Abs(s.Move.x) >= Mathf.Abs(s.Move.y) ? new Vector2(Mathf.Sign(s.Move.x), 0f) : new Vector2(0f, Mathf.Sign(s.Move.y));
            p.Lean = Vector2.MoveTowards(p.Lean, to, dt / Rules.LeanFor);
            if (p.Lean.x < -0.55f && !Open[Truck.Left]) { Open[Truck.Left] = true; Say(Ev.Glass, p.Who, new Vector3(-Truck.CabHalf, 2.6f, 0.7f), default, Truck.Left, 1f); }

            bool out_ = Phase == Phase.Stand && !s.Dodge && p.Healing <= 0f && Mathf.Abs(s.Move.x) > 0.5f;
            p.Leaving = out_ ? p.Leaving + dt : 0f;
            if (p.Leaving < Rules.Leave) return;
            p.Leaving = 0f; p.Lean = Vector2.zero; p.Place = Place.Foot; p.Speed = Vector3.zero;
            p.At = new Vector3(Mathf.Sign(s.Move.x) * 1.95f, 0f, 0.75f);
            Say(Ev.Off, p.Who, p.At);
        }

        // ---------------------------------------------------------------- outside

        void Hang(Fighter p, Stick s, float dt)
        {
            bool roof = p.OnRoof, busy = p.Healing > 0f || p.Stun > 0f || p.Wind > 0f;
            p.Lean.y = Mathf.MoveTowards(p.Lean.y, s.Dodge && p.Stun <= 0f && p.Healing <= 0f ? -1f : 0f, dt / Rules.LeanFor);
            float down = -p.Lean.y;
            var want = Vector2.zero;
            if (!busy)
            {
                // W goes the way they look along the truck, D goes round it to the right
                float way = Mathf.Cos(p.Yaw * Mathf.Deg2Rad) >= -0.15f ? 1f : -1f;
                want = new Vector2(s.Move.x * Rules.Round * way, s.Move.y * (roof ? Rules.Roof : Rules.Climb) * way);
                want *= 1f - (1f - Rules.Flat) * down;
                float wind = Moving ? Wind : 0f;
                want.y *= want.y > 0f ? 1f - Rules.Wind * wind : 1f + 0.25f * wind;
                want.x *= 1f - 0.25f * wind;
                if (s.Guard && Rules.Shoots(p.Arm)) want *= 0.5f;
                if (p.Loading > 0f) want *= 0.5f;
            }
            p.Pace = Vector2.MoveTowards(p.Pace, want, dt * 14f);
            p.Z = Mathf.Clamp(p.Z + p.Pace.y * dt, Truck.Tail, Truck.Front);
            float most = Truck.Most(p.Z);
            p.S = Mathf.Clamp(p.S + p.Pace.x * dt, -most, most);
            if (Phase == Phase.Stand && s.Low && p.Stun <= 0f)
            {
                var spot = Truck.Spot(p.Z, p.S, out var way);
                float side = Mathf.Abs(p.S) < 0.05f ? 1f : Mathf.Sign(p.S);
                p.Place = Place.Foot; p.Lean = Vector2.zero; p.Pace = Vector2.zero; p.Healing = 0f;
                p.At = new Vector3(side * 2.05f, Mathf.Max(0f, spot.y - 1.2f), spot.z); p.Speed = new Vector3(side * 1.6f, 0f, 0f);
                Say(Ev.Off, p.Who, p.At);
            }
        }

        // ---------------------------------------------------------------- on the road

        void Walk(Fighter p, Stick s, float dt)
        {
            p.RollCool = Mathf.Max(0f, p.RollCool - dt);
            bool air = p.At.y > 0f, busy = p.Stun > 0f || p.Healing > 0f;
            var q = Quaternion.Euler(0f, p.Yaw, 0f);
            Vector3 way = q * new Vector3(s.Move.x, 0f, s.Move.y);
            if (p.Roll > 0f)
            {
                p.Roll = Mathf.Max(0f, p.Roll - dt);
                float v = Rules.RollSpeed * Mathf.Lerp(0.55f, 1f, p.Roll / Rules.RollFor);
                p.Speed = new Vector3(p.RollWay.x * v, p.Speed.y, p.RollWay.y * v);
            }
            else
            {
                p.Crouched = s.Low && !s.Run && !air;
                if (!busy && !air && s.Dodge && p.RollCool <= 0f && way.sqrMagnitude > 0.1f)
                {
                    way.Normalize();
                    p.Roll = Rules.RollFor; p.RollCool = Rules.RollWait; p.RollWay = new Vector2(way.x, way.z); p.Wind = 0f; p.Crouched = false;
                    Say(Ev.Roll, p.Who, p.At);
                }
                float fast = busy ? 0f : p.Crouched ? Rules.Sneak : s.Run && s.Move.y > 0.3f && !s.Guard && p.Loading <= 0f ? Rules.Run : Rules.Walk;
                if (s.Guard || p.Wind > 0f) fast *= 0.62f;
                if (!p.Drives) fast *= Rules.Nimble;
                var to = way * fast;
                var flat = Vector3.MoveTowards(new Vector3(p.Speed.x, 0f, p.Speed.z), to, dt * (air ? 3f : p.Stun > 0f ? 9f : Rules.Quick));
                p.Speed = new Vector3(flat.x, p.Speed.y, flat.z);
            }
            if (air || p.Speed.y > 0f) p.Speed.y -= 14f * dt;
            p.At += p.Speed * dt;
            if (p.At.y <= 0f) { p.At.y = 0f; p.Speed.y = 0f; }
            Keep(p);
        }

        /// <summary>Out of the truck, the cars and the barriers.</summary>
        void Keep(Fighter p)
        {
            const float r = 0.36f;
            Push(ref p.At, new Vector2(0f, (Truck.Back + Truck.Nose) * 0.5f), new Vector2(Truck.Half + r, (Truck.Nose - Truck.Back) * 0.5f + r), 0f);
            foreach (var c in Parked) Push(ref p.At, new Vector2(c.x, c.y), new Vector2(CarHalf + r, CarLong + r), c.z);
            p.At.x = Mathf.Clamp(p.At.x, Low.x, Far.x); p.At.z = Mathf.Clamp(p.At.z, Low.y, Far.y);
            var other = Foe(p);
            if (other.Place != Place.Foot || other.Dead) return;
            var off = p.At - other.At; off.y = 0f;
            if (off.sqrMagnitude < 0.49f && off.sqrMagnitude > 1e-4f) p.At += off.normalized * (0.7f - off.magnitude) * 0.5f;
        }

        static void Push(ref Vector3 at, Vector2 middle, Vector2 half, float turn)
        {
            float a = turn * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a), x = at.x - middle.x, z = at.z - middle.y;
            float u = c * x - s * z, v = s * x + c * z;
            if (Mathf.Abs(u) >= half.x || Mathf.Abs(v) >= half.y) return;
            if (half.x - Mathf.Abs(u) < half.y - Mathf.Abs(v)) u = half.x * (u < 0f ? -1f : 1f); else v = half.y * (v < 0f ? -1f : 1f);
            at.x = middle.x + c * u + s * v; at.z = middle.y - s * u + c * v;
        }

        /// <summary>Somebody who is down: off the truck, or where they fell.</summary>
        void Fallen(Fighter p, float dt)
        {
            if (p.Place == Place.Seat) { p.Lean = Vector2.MoveTowards(p.Lean, new Vector2(0.35f, 0.7f), dt * 3f); return; }
            if (p.Place == Place.Truck)
            {
                var spot = p.Chest; Truck.Spot(p.Z, p.S, out var way);
                float side = Mathf.Abs(p.S) < 0.05f ? 1f : Mathf.Sign(p.S);
                p.Place = Place.Foot; p.At = spot + way * 0.3f; p.Speed = new Vector3(side * 2.6f, 2.4f, -0.5f);
            }
            if (p.At.y > 0f || p.Speed.y > 0f)
            {
                p.Speed.y -= 12f * dt;
                if (Speed > 1f) p.Speed.z -= dt * 9f;
            }
            else
            {
                p.Speed.y = 0f;
                p.Speed.x = Mathf.MoveTowards(p.Speed.x, 0f, dt * 5f);
                p.Speed.z = Mathf.MoveTowards(p.Speed.z, -Speed, dt * 20f);
            }
            p.At += p.Speed * dt;
            p.At.y = Mathf.Max(0f, p.At.y);
            p.At.x = Mathf.Clamp(p.At.x, -8f - X, 8f - X); // this side of the barriers
            if (Mathf.Abs(p.At.x) < Truck.Half + 0.3f && p.At.z > Truck.Back) p.At.x = (p.At.x < 0f ? -1f : 1f) * (Truck.Half + 0.3f);
        }
    }
}
