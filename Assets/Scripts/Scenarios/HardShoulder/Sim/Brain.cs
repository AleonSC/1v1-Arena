using UnityEngine;

namespace Shoulder.Sim
{
    /// <summary>
    /// The computer, in either seat. It presses what a player could, sees roughly what a player could see, and is slower and less steady
    /// the lower its skill (0 to 1).
    /// </summary>
    public sealed class Brain
    {
        readonly float skill;
        readonly System.Random random;
        float yaw, pitch, wobble, wobbleUp, wobbleFor, clock, plan, hide, press, seen, known, circle = 1f, lane, laneFor, dodge, change, guess, was;
        int route, shots, tapped;
        bool started, close;
        Vector3 last, heard;

        public Brain(float skill, int seed) { this.skill = Mathf.Clamp01(skill); random = new System.Random(seed); }

        float Rand(float a, float b) => a + (b - a) * (float)random.NextDouble();
        bool Chance(float c) => random.NextDouble() < c;
        float By(float low, float high) => Mathf.Lerp(low, high, skill);

        public Stick Think(Match g, int who)
        {
            const float dt = Rules.Frame;
            var p = g.P[who]; var q = g.Foe(p);
            if (!started) { started = true; yaw = p.Yaw; pitch = p.Pitch; route = Route(); lane = g.X; }
            clock += dt; plan -= dt; hide -= dt; press -= dt; laneFor -= dt; dodge -= dt; change -= dt; guess -= dt;
            if ((wobbleFor -= dt) <= 0f) { wobbleFor = Rand(0.25f, 0.6f); float r = By(5.5f, 1.3f); wobble = Rand(-r, r); wobbleUp = Rand(-r, r) * 0.6f; }
            var s = new Stick();
            close = q.Place == p.Place && (q.At - p.At).magnitude < 2.5f || p.Place != Place.Foot && q.Place != Place.Foot && (q.Reach - p.Reach).magnitude < 1.5f;
            if (!p.Dead && g.Phase != Phase.Over)
            {
                if (p.Place == Place.Seat) Drive(g, p, q, ref s);
                else if (p.Place == Place.Truck)
                {
                    Climb(g, p, q, ref s);
                    if (Mathf.Cos(yaw * Mathf.Deg2Rad) < -0.15f) s.Move = -s.Move; // facing back, W goes back
                }
                else Fight(g, p, q, ref s);
            }
            // Nobody swaps what they hold back and forth, or stops loading for it
            if (s.Slot > 0 && s.Slot - 1 != p.Slot) { if (p.Loading > 0f && !close || change > 0f) s.Slot = 0; else change = By(1.6f, 0.9f); }
            // A finger can't stay down on something that only counts when it goes down
            if (tapped-- > 0) s.Slot = 0; else if (s.Slot > 0) tapped = 20;
            s.Yaw = yaw; s.Pitch = pitch;
            return Stick.Unpack(s.Pack());
        }

        /// <summary>Turns towards something. How many degrees are still missing.</summary>
        float Turn(float toYaw, float toPitch, float speed)
        {
            const float dt = Rules.Frame;
            float dy = Mathf.DeltaAngle(yaw, toYaw + wobble), dp = toPitch + wobbleUp - pitch, off = Mathf.Sqrt(dy * dy + dp * dp), most = Mathf.Min(speed * dt, off * (1f - Mathf.Exp(-By(7f, 15f) * dt)));
            if (off > 0.01f) { yaw = Mathf.Repeat(yaw + dy / off * most + 180f, 360f) - 180f; pitch = Mathf.Clamp(pitch + dp / off * most, -Stick.Highest, Stick.Highest); }
            return Mathf.Sqrt(Mathf.Pow(Mathf.DeltaAngle(yaw, toYaw), 2f) + Mathf.Pow(toPitch - pitch, 2f));
        }

        float At(Fighter p, Vector3 to, float speed)
        {
            // What the crosshair has to be on, seen from the camera
            float y = p.Yaw, x = p.Pitch;
            p.Yaw = yaw; p.Pitch = pitch;
            var eye = p.Camera(out _);
            p.Yaw = y; p.Pitch = x;
            var d = to - eye;
            return Turn(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Mathf.Asin(Mathf.Clamp(d.normalized.y, -1f, 1f)) * Mathf.Rad2Deg, speed);
        }

        // ---------------------------------------------------------------- at the wheel

        /// <summary>Where across the road it costs least to be.</summary>
        float Steer(Match g, out float clear)
        {
            float best = 1e9f, to = g.X, sight = g.Speed * By(1.7f, 2.9f) + 8f;
            clear = 9f;
            for (int i = -1; i < Road.Lanes; i++)
            {
                float x = i < 0 ? g.X : Road.At(i), cost = Mathf.Abs(x - g.X) * 0.9f + (Mathf.Abs(x - lane) > 0.5f ? 1.2f : 0f) + (Mathf.Abs(x) > Rules.Edge - 0.3f ? 4f : 0f);
                for (int r = g.Road.Next(g.Dist, 24f); r < Road.Rows && g.Road.Row(r) < g.Dist + sight; r++)
                    foreach (var b in g.Road.In(r))
                    {
                        if (b.Kind == Thing.Sign || g.Struck(b.Id)) continue;
                        float z = g.Road.Ahead(b, g.Dist);
                        if (z + b.Long < Truck.Back) continue;
                        float room = 1.35f + b.Wide + 0.25f;
                        bool beside = z - b.Long < Truck.Nose + 1.5f;
                        if (beside && Mathf.Min(x, g.X) - room < b.X && Mathf.Max(x, g.X) + room > b.X && Mathf.Abs(b.X - g.X) > room - 0.4f) cost += 60f;
                        else if (!beside && Mathf.Abs(b.X - x) < room) cost += (b.Kind == Thing.Cones ? 8f : 30f) / (0.5f + z / Mathf.Max(8f, g.Speed));
                        if (i < 0 && !beside && Mathf.Abs(b.X - x) < room) clear = Mathf.Min(clear, (z - Truck.Nose) / Mathf.Max(5f, g.Speed));
                    }
                if (cost < best) { best = cost; to = x; }
            }
            if (laneFor <= 0f || Mathf.Abs(to - lane) < 0.1f) { if (Mathf.Abs(to - lane) > 0.5f) laneFor = By(0.35f, 0.12f); lane = to; }
            return lane;
        }

        void Drive(Match g, Fighter p, Fighter q, ref Stick s)
        {
            float clear = 9f, to = Steer(g, out clear);
            float off = to - g.X;
            bool must = g.Phase == Phase.Drive && (clear < 1.5f || Mathf.Abs(off) > 0.5f);
            if (g.Phase == Phase.Drive && Mathf.Abs(off) > 0.12f) s.Move.x = Mathf.Clamp(off * 1.1f, -1f, 1f);

            // On the sides the mirrors show them. On the roof there's only what is to be heard.
            bool there = q.Place == Place.Truck && !q.Dead, side = there && !q.OnRoof;
            seen = side ? seen + Rules.Frame : Mathf.Max(0f, seen - Rules.Frame * 0.5f);
            if (there && (side && seen > By(1.2f, 0.35f) || q.Z > -1.5f)) { known = 3f; last = q.Place == Place.Truck ? q.Chest : last; }
            known -= Rules.Frame;
            bool near = there && q.Z > -1.6f && known > 0f;
            int window = q.Window;

            if (g.Phase == Phase.Stand)
            {
                // Out on the side where they are not
                if (clock > 0f && plan <= -0.8f) { s.Dodge = false; s.Move = new Vector2(q.Chest.x > 0f ? -1f : 1f, 0f); return; }
            }
            else plan = 0f;

            if (g.Fuse > 0f && g.Fuse < By(0.28f, 0.5f)) { s.Dodge = true; s.Move = new Vector2(0f, -1f); return; }
            if (q.Wind > 0f && !q.Punching && near && window >= 0)
            {
                // A knife is coming. Away from it, or the clipboard at the last moment
                if (press <= -2f) press = Chance(By(0.35f, 0.9f)) ? 0.6f : -1f;
                if (press > 0f)
                {
                    if (p.Shield > 20f && skill > 0.35f && random.Next(2) == 0 || p.Raised > 0f) { s.Guard = q.Wind < By(0.3f, 0.24f); At(p, q.Reach, 900f); return; }
                    s.Dodge = true; s.Move = window == Truck.Left ? new Vector2(1f, 0f) : new Vector2(0f, -1f);
                    return;
                }
            }
            if (g.Gas > 0.6f && clear > 0.7f && p.Hp > 5f && !must) { s.Dodge = true; s.Move = new Vector2(-1f, 0f); }

            bool heals = p.Healing > 0f ? clear > 0.4f : p.Hp < 52f && p.Bandages > 0 && clear > 2.4f && !near && g.Gas <= 0f;
            if (heals && (p.Healing > 0f || Mathf.Abs(g.Over_) < 1f)) { s = new Stick { Heal = true }; Turn(0f, -4f, 200f); return; }

            if (!near)
            {
                if (there && q.S < -1.3f && side && known > 0f && !must && clear > 1.7f && q.Z > -10f && p.Mag[1] + p.Mag[0] > 0 && skill > 0.25f && hide < -By(3f, 0.8f))
                {
                    // Head out of the window, and back along the side
                    s.Dodge = true; s.Move = new Vector2(-1f, 0f);
                    int want = q.Z > -5f && p.Mag[0] > 0 ? 0 : p.Mag[1] > 0 ? 1 : 0;
                    if (p.Slot != want) s.Slot = want + 1;
                    float miss = At(p, q.Chest, By(260f, 620f));
                    if (p.Lean.x < -0.9f && miss < By(3.5f, 1.8f)) s.Fire = true;
                    if (hide < -By(3f, 0.8f) - 2.2f) hide = 0f;
                    return;
                }
                Turn(0f, -4f, 300f);
                Loads(p, ref s);
                return;
            }

            // They are at the cab
            bool gun = p.Mag[0] > 0 || p.Mag[1] > 0, roof = q.OnRoof, blind = roof && !g.Open[Truck.Hatch] && q.Z < 0.95f;
            if (guess <= 0f) { guess = Rand(0.8f, 1.8f); float r = By(1.1f, 0.6f); heard = new Vector3(Rand(-r, r), 0f, Rand(-r, r)); }
            if (must && clear < 1.15f) { Turn(0f, -4f, 500f); return; } // eyes on the road
            // Through the roof they can only shoot at footsteps
            float left = At(p, q.Chest + (blind ? heard : Vector3.zero), By(170f, 430f));
            float apart = (q.Reach - p.Eye).magnitude;
            if (p.Loading > 0f && apart > Rules.BatThrough) { }
            else if (roof && p.Mag[0] <= 0 && !g.Open[Truck.Hatch] || !gun || apart < 1.35f && p.Mag[0] <= 0) { if (p.Slot != 2) s.Slot = 3; }
            else if (p.Slot == 2 || p.Mag[p.Slot] <= 0) s.Slot = p.Mag[0] > 0 ? 1 : p.Mag[1] > 0 ? 2 : 0;
            if (p.Slot == 2) { if (apart < Rules.BatThrough && left < 40f) s.Fire = true; }
            else if (left < By(9f, 5f) * (p.Slot == 0 ? 1f : 0.6f) && q.Lean.y > -0.5f && g.Sees(p, q)) s.Fire = true;
            if (!gun && apart > Rules.BatThrough + 0.2f) Loads(p, ref s);
            // In front of a barrel nobody sits still
            if (!s.Fire && !must && Rules.Shoots(q.Arm) && window >= 0)
            {
                if (hide <= -0.4f) hide = Chance(By(0.4f, 0.8f)) ? Rand(0.5f, 1.1f) : 0f;
                if (hide > 0f && p.Shield > 0f && !roof) s.Guard = true; // the clipboard
                else if (hide > 0f) { s.Dodge = true; s.Move = window == Truck.Left ? new Vector2(1f, 0f) : new Vector2(0f, -1f); }
            }
        }

        static void Loads(Fighter p, ref Stick s)
        {
            if (p.Loading > 0f || p.Cool > 0f) return;
            for (int i = 0; i < 2 && i < (p.Drives ? 2 : 1); i++)
            {
                var g = Rules.Guns[(int)(p.Drives ? (Arm)i : Arm.Silenced)];
                if (p.Mag[i] > (g.One ? g.Mag - 1 : g.Mag / 2) || p.Spare[i] <= 0) continue;
                if (p.Slot != i) { s.Slot = i + 1; return; }
                s.Load = true;
                return;
            }
            if (p.Drives && p.Slot != 0 && p.Mag[0] > 0) s.Slot = 1;
        }

        // ---------------------------------------------------------------- outside

        int Route() { double r = random.NextDouble(); return r < 0.4 ? Truck.Left : r < 0.62 ? Truck.Right : r < 0.86 ? Truck.Hatch : Truck.Shield; }

        void Climb(Match g, Fighter p, Fighter q, ref Stick s)
        {
            if (p.Z < -2f || p.Mag[0] == 0 || p.OnRoof && p.Z < -1f) Loads(p, ref s);
            if (g.Phase == Phase.Stand && (q.Place == Place.Foot || clock > 0f && (press -= Rules.Frame) < -4f) && p.Stun <= 0f && p.Healing <= 0f) { s.Low = true; return; }
            float sign = g.Road.Sign(g.Dist);
            float until = (sign - p.Z) / Mathf.Max(5f, g.Speed);
            bool low = g.Moving && p.OnRoof && until > -0.05f && until < By(0.55f, 1.0f) && p.Z < Truck.CabBack + 0.5f;

            // They were hit on the roof: lie low for a moment, or go on along the other side
            if (p.Hp < was - 3f && p.OnRoof && p.Z > -1.6f && Chance(By(0.3f, 0.8f))) route = route == Truck.Hatch ? Chance(0.5f) ? Truck.Right : Truck.Left : route;
            was = p.Hp;

            // Hurt: up on the roof, and a bandage
            if (p.Healing > 0f && !low) { s = new Stick { Heal = true }; return; }
            if (p.Hp < 48f && p.Bandages > 0 && !low)
            {
                if (p.OnRoof && (until > 3.2f || !g.Moving) && (p.Z < -2.2f || q.Place == Place.Foot)) { s = new Stick { Heal = true }; Turn(0f, -8f, 300f); return; }
                if (!p.OnRoof || p.Z > -2f) { Turn(0f, -8f, 300f); s.Move = new Vector2(p.OnRoof ? 0f : -Mathf.Sign(p.S), p.Z > -2.4f ? -1f : 0.3f); return; }
            }
            if (low) { Turn(0f, -6f, 300f); s.Dodge = true; s.Move = new Vector2(0f, 1f); return; }

            float z, at;
            switch (route)
            {
                case Truck.Left: z = 0.55f; at = -Truck.Wide(p.Z) - Mathf.Lerp(0.9f, 0.62f, Mathf.InverseLerp(-3f, 0f, p.Z)); break;
                case Truck.Right: z = 0.6f; at = Truck.Wide(p.Z) + Mathf.Lerp(0.9f, 0.62f, Mathf.InverseLerp(-3f, 0f, p.Z)); break;
                case Truck.Hatch: z = g.Fuse > 0f ? -1.4f : Truck.HatchZ; at = 0.1f; break;
                default: z = 1.3f; at = -0.5f; break;
            }
            // Most of the way along the roof, where the mirrors don't see them, or on the other side
            bool shy = q.Place == Place.Seat && !q.Dead;
            if (shy && p.Z < -3.2f && route != Truck.Right) at = 0.3f;
            bool leans = shy && q.Lean.x < -0.5f;
            if (leans && !p.OnRoof && p.S < 0f && p.Z < -1f)
            {
                // They look out of the window with a gun: up, or shoot first
                float miss = At(p, q.Eye, By(260f, 640f));
                if (p.Slot != 0) s.Slot = 1;
                s.Guard = true; s.Move = new Vector2(1f, 0f);
                if (miss < 4f && p.Mag[0] > 0) s.Fire = true;
                return;
            }
            if (g.Scraping != 0 && at * g.Scraping > 0f) at = 0f;
            if (route == Truck.Hatch && p.Charges == 0 && !g.Open[Truck.Hatch] && g.Fuse <= 0f) route = Truck.Left;
            float dz = z - p.Z, ds = at - p.S;
            bool there = Mathf.Abs(dz) < 0.16f && Mathf.Abs(ds) < 0.2f;
            if (!there)
            {
                if (p.Z < -1f) Turn(0f, -10f, 400f);
                s.Move = new Vector2(Mathf.Abs(ds) > 0.1f ? Mathf.Clamp(ds * 1.6f, -1f, 1f) : 0f, Mathf.Abs(dz) > 0.08f ? Mathf.Clamp(dz * 2f, -1f, 1f) : 0f);
                if (p.Z > -2.2f && Mathf.Abs(dz) > 0.3f && Mathf.Abs(ds) > 0.6f && !p.OnRoof) s.Move.y *= 0.4f;
                if (p.Loading <= 0f && p.Slot != 0 && p.Mag[0] > 0) s.Slot = 1;
                if (p.Z < -1f) return;
            }

            // At the cab. First whatever makes it easier
            if (route == Truck.Hatch && !g.Open[Truck.Hatch]) { if (there && p.Charges > 0) s.Charge = true; return; }
            if (there && p.Gas > 0 && p.Window >= 0 && p.Window != Truck.Hatch && Chance(By(0.004f, 0.02f)) && q.Place == Place.Seat) { s.Gas = true; return; }
            if (q.Wind > 0f && q.Place == Place.Seat && !p.OnRoof)
            {
                // Here comes the bat. Down, out of its way
                if (dodge <= -1f) dodge = Chance(By(0.2f, 0.85f)) ? 0.35f : 0f;
                if (dodge > 0f) { s.Dodge = true; s.Move = Vector2.zero; return; }
            }
            if (hide > 0f && !p.OnRoof) { s.Dodge = true; s.Move = Vector2.zero; return; }
            if (p.OnRoof && hide > 0f && route == Truck.Hatch) { s.Move = new Vector2(0f, -1f); return; }

            float off = At(p, q.Eye - (q.Eye - q.Chest) * 0.3f, By(260f, 640f));
            float reach = (p.Reach - q.Eye).magnitude, arm = Rules.Through[Mathf.Max(0, p.Window)] - 0.03f;
            bool gun = p.Mag[0] > 0 || p.Spare[0] > 0, faced = q.Place == Place.Seat && Vector3.Dot(q.Ahead, (p.Chest - q.Eye).normalized) > 0.9f && Rules.Shoots(q.Arm);
            if (!gun || reach < arm && !faced && shots > 3) { if (p.Slot != 1) { s.Slot = 2; return; } }
            else if (p.Slot != 0 && (faced || !Chance(0.98f))) { s.Slot = 1; return; }
            if (p.Slot == 1)
            {
                if (reach < arm && p.Cool <= 0f) { s.Fire = true; shots++; if (shots > 6) shots = 0; }
                else if (reach >= arm && !gun && route != Truck.Left) route = Truck.Left;
            }
            else
            {
                s.Guard = there;
                if (off < By(5f, 2.6f) && g.Sees(p, q) && press <= 0f) { s.Fire = true; if (p.Cool <= 0f && p.Mag[0] > 0) { shots++; press = Rand(By(0.4f, 0.15f), By(1f, 0.6f)); } }
            }
            if (faced && hide < -By(1.6f, 0.7f) && Chance(By(0.02f, 0.09f))) hide = Rand(0.6f, 1.4f);
        }

        // ---------------------------------------------------------------- on the road

        void Fight(Match g, Fighter p, Fighter q, ref Stick s)
        {
            var to = q.Chest - p.Chest; float up = to.y; to.y = 0f;
            float far = to.magnitude;
            bool behind = Blocked(p.Chest, q.Chest);
            float off = At(p, q.Chest + new Vector3(0f, 0.1f, 0f), By(240f, 560f));
            if (p.Healing > 0f && (far > 3f || behind)) { s = new Stick { Heal = true }; return; }
            if (p.Hp < 46f && p.Bandages > 0 && (behind || far > 8f)) { s = new Stick { Heal = true }; return; }

            int guns = p.Drives ? 2 : 1, gun = -1;
            for (int i = 0; i < guns; i++) if (p.Mag[i] > 0) { gun = i; if (p.Drives && i == 0 && far > 9f && p.Mag[1] > 0) continue; break; }
            bool spare = false;
            for (int i = 0; i < guns; i++) spare |= p.Spare[i] > 0;
            int want = gun >= 0 ? gun : p.Drives ? 2 : 1;
            if (gun >= 0 && far < 2.2f && !(p.Drives && gun == 0)) want = p.Drives ? 2 : 1;
            if (gun < 0 && spare && far > 5f) { Loads(p, ref s); want = p.Slot; }
            if (p.Slot != want && p.Loading <= 0f && s.Slot == 0) s.Slot = want + 1;

            if (plan <= 0f) { plan = Rand(0.7f, 1.8f); circle = Chance(0.5f) ? 1f : -1f; }
            bool melee = want == (p.Drives ? 2 : 1);
            float keep = melee ? 1.2f : p.Drives && want == 0 ? 4.5f : 7f;
            if (behind || q.Place == Place.Truck && far > 9f)
            {
                // Round whatever stands between them
                float side = p.At.x < 0f ? 1f : -1f, end = q.Chest.z > -4.8f ? 5.2f : -15f;
                Vector3 goal = p.At.x * q.Chest.x < 0f && Mathf.Abs(p.At.x) < 9f ? new Vector3(Mathf.Abs(p.At.z - end) < 0.8f ? side * 2.4f : p.At.x < 0f ? -2.6f : 2.6f, 0f, end) : q.Chest;
                Go(p, goal - p.At, ref s);
                s.Run = far > 6f;
            }
            else
            {
                float ahead = far > keep + 0.6f ? 1f : far < keep - 1f && !melee ? -1f : 0f;
                s.Move = Vector2.ClampMagnitude(new Vector2(melee && far > 2f ? circle * 0.25f : circle * (melee ? 0.3f : 0.75f), ahead), 1f);
                s.Run = ahead > 0f && far > keep + 5f;
            }

            if (q.Wind > 0f && far < 2.4f)
            {
                // Out of the way, or parried
                if (press <= -1.5f) press = Chance(By(0.2f, 0.85f)) ? 0.5f : -0.5f;
                if (press > 0f) { if (Chance(0.5f) || p.Raised > 0f) s.Guard = q.Wind < 0.26f; else { s.Dodge = true; s.Move = new Vector2(circle, -0.4f); } if (s.Guard && Rules.Shoots(p.Arm) && !p.Drives) { s.Guard = false; s.Dodge = true; s.Move = new Vector2(circle, -0.4f); } return; }
            }
            if (behind) { Loads(p, ref s); return; }
            if (Rules.Shoots(p.Arm))
            {
                if (!p.Drives) s.Guard = far > 4f;
                if (off < (p.Slot == 0 && p.Drives ? By(6f, 4f) : By(3.4f, 1.8f)) && hide <= 0f) { s.Fire = true; if (p.Cool <= 0f) hide = Rand(0f, By(0.7f, 0.18f)); }
                if (q.Cool > 0.2f && Rules.Shoots(q.Arm) && p.RollCool <= 0f && Chance(By(0.002f, 0.02f))) { s.Dodge = true; s.Move = new Vector2(circle, 0f); }
            }
            else if (far < Rules.Of(p.Arm).Reach - 0.1f && hide <= 0f) { s.Fire = true; if (p.Cool <= 0f) hide = Rand(By(0.35f, 0.05f), By(0.8f, 0.25f)); }
            else if (far < 1.4f && Chance(0.03f)) s.Punch = true;
        }

        void Go(Fighter p, Vector3 way, ref Stick s)
        {
            way.y = 0f;
            var v = Quaternion.Euler(0f, -yaw, 0f) * way.normalized;
            s.Move = new Vector2(v.x, v.z);
            if (s.Move.y > 0.3f) return;
            yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, 7f);
        }

        /// <summary>Is the truck between the two?</summary>
        static bool Blocked(Vector3 a, Vector3 b) { var d = b - a; float far = d.magnitude; return Truck.Metal(a, d / Mathf.Max(0.01f, far), far) < far - 0.6f; }
    }
}
