using System.Collections.Generic;
using UnityEngine;

namespace Tin.Sim
{
    /// <summary>
    /// Two kids, one can, and somebody who films it, 60 steps a second. The cameraman is part of the game: which way he looks is what
    /// up, down, left and right mean. Nothing here is random, so the joiner's machine can play on by itself for a moment.
    /// </summary>
    public sealed partial class Game
    {
        const float Dt = Rules.Frame;
        public readonly Kid[] P = { new Kid(0), new Kid(1) };
        public readonly List<Event> Events = new List<Event>();
        public int Tick;
        public float Left = Rules.Seconds;
        public bool Sudden, Over;
        public int Winner = -1;
        /// <summary>False on the joiner's machine: only the host says when it's over.</summary>
        public bool Judge = true;

        // The can. Spin: how far it has rolled, in degrees
        public Vector3 Can, Vel;
        public float Spin;
        /// <summary>Who touched it last, or -1; and seconds since then.</summary>
        public int Last = -1; public float Since = 9f;

        // The rewind: seconds it has been going, or below 0. Then the can goes back over these spots, newest first
        public float Winding = -1f;
        const int Every = 6, Spots = (int)(Rules.Back * 60f) / Every + 1;
        readonly Vector3[] trail = new Vector3[Spots];

        // The cameraman. Look: which way, in degrees from z to x; Pitch: down is above 0; Roll: how far the picture is tilted; Tilt: seconds it stays so, below 0 the other way round
        public Vector3 Eye;
        public float Look, Pitch, Roll, Tilt, Heading, Off = Rules.Near;

        public float Time => Tick * Dt;
        public int Leader => P[0].Kicks == P[1].Kicks ? -1 : P[0].Kicks > P[1].Kicks ? 0 : 1;

        public Game()
        {
            P[0].Pos = new Vector2(-1.6f, 0.6f); P[0].Yaw = 100f;
            P[1].Pos = new Vector2(1.6f, 0.6f); P[1].Yaw = -100f;
            foreach (var p in P) for (int i = 0; i < 4; i++) p.Wait[i] = Rules.First[i];
            Can = new Vector3(0f, Rules.Can, 0f);
            for (int i = 0; i < Spots; i++) trail[i] = Can;
            Eye = new Vector3(0f, Rules.Low, -Rules.Near);
            for (int i = 0; i < 90; i++) Film();
        }

        void Say(Ev kind, int who, Vector3 at, float n = 0f) => Events.Add(new Event { Kind = kind, Who = who, At = at, N = n });
        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);
        static Vector3 Up(Vector2 v, float y) => new Vector3(v.x, y, v.y);

        /// <summary>Where a stick points on the street. The picture may be tilted, and then what's right in it isn't right any more.</summary>
        public Vector2 Steer(Vector2 stick)
        {
            float a = Look * Mathf.Deg2Rad, r = Roll * Mathf.Deg2Rad;
            var s = new Vector2(stick.x * Mathf.Cos(r) - stick.y * Mathf.Sin(r), stick.x * Mathf.Sin(r) + stick.y * Mathf.Cos(r));
            return new Vector2(Mathf.Cos(a) * s.x + Mathf.Sin(a) * s.y, -Mathf.Sin(a) * s.x + Mathf.Cos(a) * s.y);
        }

        /// <summary>The other way round: what to push to go there.</summary>
        public Vector2 Push(Vector2 way)
        {
            float a = Look * Mathf.Deg2Rad, r = Roll * Mathf.Deg2Rad;
            var s = new Vector2(Mathf.Cos(a) * way.x - Mathf.Sin(a) * way.y, Mathf.Sin(a) * way.x + Mathf.Cos(a) * way.y);
            return new Vector2(s.x * Mathf.Cos(r) + s.y * Mathf.Sin(r), -s.x * Mathf.Sin(r) + s.y * Mathf.Cos(r));
        }

        public void Step(Stick a, Stick b)
        {
            if (Over) { Tick++; Film(); return; }
            Tick++;
            // Whoever is first gets no advantage from it: they take turns
            int first = Tick & 1;
            for (int k = 0; k < 2; k++) { int i = k ^ first; Move(P[i], i == 0 ? a : b); }
            Apart();
            for (int k = 0; k < 2; k++) Foot(P[k ^ first]);
            Roll_();
            Film();
            Clock();
        }

        void Clock()
        {
            float was = Left;
            Left -= Dt;
            if (was > 10f && Left <= 10f) Say(Ev.Hurry, 0, Can);
            if (Left > 0f || !Judge) return;
            if (!Sudden)
            {
                if (Leader >= 0) { End(Leader); return; }
                Sudden = true; Left = Rules.Overtime;
                Say(Ev.Sudden, 0, Can);
            }
            else End(Leader);
        }

        void End(int who) { Over = true; Winner = who; Left = 0f; Say(Ev.Over, who, Can); }

        // ---------------------------------------------------------------- the two of them

        void Move(Kid p, Stick s)
        {
            var was = p.Held;
            p.Held = s;
            p.Rest = Mathf.Max(0f, p.Rest - Dt); p.Safe = Mathf.Max(0f, p.Safe - Dt); p.String = Mathf.Max(0f, p.String - Dt); p.Thumb = Mathf.Max(0f, p.Thumb - Dt);
            for (int i = 0; i < 4; i++)
            {
                if (p.Wait[i] <= 0f) continue;
                p.Wait[i] -= Dt;
                if (p.Wait[i] <= 0f) { p.Wait[i] = 0f; Say(Ev.Ready, p.Who, Up(p.Pos, 1f), i); }
            }
            if (p.Floored > 0f)
            {
                p.Floored = Mathf.Max(0f, p.Floored - Dt);
                p.Charge = -1f;
                p.Vel *= Mathf.Exp(-Dt * 5f);
                Go(p);
                return;
            }

            var want = Steer(Vector2.ClampMagnitude(s.Move, 1f));
            float run = p.Charge >= 0f ? Rules.Charging : p.Kicking >= 0f ? Rules.Charging * 0.8f : Rules.Run;
            p.Vel = Vector2.MoveTowards(p.Vel, want * run, Dt * (want.sqrMagnitude > 0.01f ? Rules.Speed : Rules.Brake));
            if (want.sqrMagnitude > 0.04f && p.Kicking < 0f) p.Yaw = Mathf.MoveTowardsAngle(p.Yaw, Mathf.Atan2(want.x, want.y) * Mathf.Rad2Deg, Rules.Turn * Dt);
            Go(p);

            // The foot: back as long as it's held, and forward when it's let go
            if (p.Kicking < 0f && p.Rest <= 0f)
            {
                if (s.Kick && p.Charge < 0f) p.Charge = 0f;
                else if (s.Kick) p.Charge = Mathf.Min(Rules.Full, p.Charge + Dt);
                else if (p.Charge >= 0f) { p.Force = Mathf.Clamp01(p.Charge / Rules.Full); p.Charge = -1f; p.Kicking = 0f; p.Hit = false; }
            }
            for (int i = 0; i < 4; i++) if (s.Does((Trick)i) && !was.Does((Trick)i)) Do(p, (Trick)i);
        }

        void Go(Kid p)
        {
            p.Pos += p.Vel * Dt;
            p.Stride += p.Vel.magnitude * Dt;
            Street.Out(ref p.Pos, Rules.Body, 0f);
            p.Pos = new Vector2(Mathf.Clamp(p.Pos.x, -Street.Walk, Street.Walk), Mathf.Clamp(p.Pos.y, -Street.End + 0.3f, Street.End - 0.3f));
        }

        /// <summary>Two people can't stand in one place.</summary>
        void Apart()
        {
            var d = P[1].Pos - P[0].Pos;
            float far = d.magnitude, need = Rules.Body * 2f;
            if (far >= need) return;
            var way = far > 0.001f ? d / far : Vector2.right;
            P[0].Pos -= way * (need - far) * 0.5f; P[1].Pos += way * (need - far) * 0.5f;
        }

        void Foot(Kid p)
        {
            if (p.Kicking < 0f) return;
            p.Kicking += Dt;
            if (!p.Hit && p.Up && Winding < 0f && p.Kicking <= Rules.Swing + 0.001f && Meets(p))
            {
                p.Hit = true;
                p.Kicks++;
                bool boot = p.Force >= Rules.Boot;
                // Mostly where they look, and a little to where the can already lies
                var to = Flat(Can) - p.Pos;
                var way = (p.Way * 1.0f + (to.sqrMagnitude > 0.01f ? to.normalized : p.Way) * 0.35f).normalized;
                float hard = Mathf.Lerp(Rules.Poke, Rules.Hard, p.Force), up = Mathf.Lerp(Rules.PokeUp, Rules.HardUp, p.Force);
                Vel = Up(way * hard, up);
                Can.y = Mathf.Max(Can.y, Rules.Can + 0.02f);
                Last = p.Who; Since = 0f;
                Say(boot ? Ev.Boot : Ev.Poke, p.Who, Can, p.Force);
                if (Sudden && Judge) End(p.Who);
            }
            if (p.Kicking < Rules.Swing) return;
            if (!p.Hit) Say(Ev.Whiff, p.Who, Up(p.Pos, 0.4f), p.Force);
            p.Rest = p.Hit ? Rules.Rest : Mathf.Lerp(Rules.Rest * 0.6f, Rules.Whiff, p.Force);
            p.Kicking = -1f;
        }

        /// <summary>Whether a foot could reach the can now.</summary>
        public bool Meets(Kid p)
        {
            var to = Flat(Can) - p.Pos;
            float far = to.magnitude;
            return far < Rules.Reach && Can.y < Rules.High && (far < 0.45f || Vector2.Angle(to, p.Way) < Rules.Side);
        }

        // ---------------------------------------------------------------- sabotage

        /// <summary>Whether it would do anything now.</summary>
        public bool Can_(Kid p, Trick t)
        {
            if (p.Wait[(int)t] > 0f || !p.Up || Over) return false;
            if (t == Trick.String) return Winding < 0f && (Flat(Can) - p.Pos).magnitude < Rules.StringReach;
            if (t == Trick.Rewind) return Winding < 0f && (trail[Spots - 1] - Can).magnitude > 1f;
            return t != Trick.Bump || Mathf.Abs(Tilt) <= 0f;
        }

        void Do(Kid p, Trick t)
        {
            if (!Can_(p, t)) return;
            p.Wait[(int)t] = Rules.Wait[(int)t];
            var other = P[1 - p.Who];
            switch (t)
            {
                case Trick.String:
                    var to = p.Pos - Flat(Can);
                    // So hard that it stops about in front of them
                    float hard = Mathf.Min(Rules.StringSpeed, 2.5f + to.magnitude * 1.5f);
                    Vel = Up(to.normalized * hard, Rules.StringUp);
                    p.String = Rules.StringSeen;
                    Last = p.Who; Since = 0f;
                    Say(Ev.String, p.Who, Can);
                    break;
                case Trick.Bump:
                    // He falls over to the side they came from
                    Tilt = Seen(p.Pos).x < 0f ? -Rules.Tilted : Rules.Tilted;
                    Say(Ev.Bump, p.Who, Eye);
                    break;
                case Trick.Thumb:
                    p.Thumb = Rules.Thumb;
                    p.Side = Seen(other.Pos).x < 0f ? -1f : 1f;
                    Say(Ev.Thumb, p.Who, Eye, p.Side);
                    break;
                case Trick.Rewind:
                    Winding = 0f;
                    Say(Ev.Rewind, p.Who, Can);
                    break;
            }
        }

        /// <summary>Where the cameraman sees a spot on the street: x to the right, y ahead.</summary>
        public Vector2 Seen(Vector2 at)
        {
            float a = Look * Mathf.Deg2Rad;
            var d = at - Flat(Eye);
            return new Vector2(Mathf.Cos(a) * d.x - Mathf.Sin(a) * d.y, Mathf.Sin(a) * d.x + Mathf.Cos(a) * d.y);
        }

        // ---------------------------------------------------------------- the can

        void Roll_()
        {
            Since += Dt;
            if (Winding >= 0f)
            {
                Winding += Dt;
                float u = Mathf.Clamp01(Winding / Rules.Rewind) * (Spots - 1);
                int i = Mathf.Min((int)u, Spots - 2);
                var was = Can;
                Can = Vector3.Lerp(trail[i], trail[i + 1], u - i);
                Spin -= Flat(Can - was).magnitude / Rules.Can * Mathf.Rad2Deg;
                if (Winding < Rules.Rewind) return;
                Winding = -1f;
                Vel = Vector3.zero;
                for (int k = 0; k < Spots; k++) trail[k] = Can;
                return;
            }
            if (Tick % Every == 0) { for (int i = Spots - 1; i > 0; i--) trail[i] = trail[i - 1]; trail[0] = Can; }

            bool down = Can.y <= Rules.Can + 0.001f;
            if (!down || Vel.y > 0f) Vel.y -= Rules.Gravity * Dt;
            Can += Vel * Dt;
            if (Can.y < Rules.Can)
            {
                Can.y = Rules.Can;
                if (Vel.y < -1.4f) { Say(Ev.Clank, Last, Can, Mathf.Clamp01(-Vel.y / 6f)); Vel.y *= -Rules.Bounce; Vel.x *= 0.82f; Vel.z *= 0.82f; }
                else Vel.y = 0f;
            }
            var flat = Flat(Vel);
            if (Can.y <= Rules.Can + 0.02f) flat = Vector2.MoveTowards(flat, Vector2.zero, Rules.Drag * Dt * (1f + flat.magnitude * 0.16f));

            // Kerbs, fences, and what stands around
            float speed = flat.magnitude;
            var at = Flat(Can);
            var how = Street.Out(ref at, Rules.Can, Can.y - Rules.Can);
            if (at.x < -Street.Kerb) { at.x = -Street.Kerb; how = Vector2.right; } else if (at.x > Street.Kerb) { at.x = Street.Kerb; how = Vector2.left; }
            if (at.y < -Street.End + 0.2f) { at.y = -Street.End + 0.2f; how = Vector2.up; } else if (at.y > Street.End - 0.2f) { at.y = Street.End - 0.2f; how = Vector2.down; }
            float into = -Vector2.Dot(flat, how);
            if (into > 0f) { flat += how * into * (1f + Rules.Wall); if (into > 1f) Say(Ev.Clank, Last, Can, Mathf.Clamp01(into / 9f)); }

            // Shins
            foreach (var p in P)
            {
                var d = at - p.Pos;
                float far = d.magnitude, need = Rules.Body * 0.8f + Rules.Can;
                if (far >= need || Can.y > 1.5f || p.Who == Last && Since < 0.35f) continue;
                var way = far > 0.001f ? d / far : p.Way;
                var by = flat - p.Vel;
                float meets = -Vector2.Dot(by, way);
                if (speed > Rules.Floors && meets > Rules.Floors * 0.6f && p.Who != Last && p.Up && p.Safe <= 0f)
                {
                    p.Floored = Rules.Down; p.Safe = Rules.Down + Rules.Safe; p.Vel = flat * 0.35f; p.Charge = -1f; p.Kicking = -1f;
                    Say(Ev.Floored, p.Who, Up(p.Pos, 0.9f));
                    Vel.y = 3.2f;
                }
                at = p.Pos + way * need;
                if (meets > 0f) flat += way * meets * 1.25f;
            }
            at = new Vector2(Mathf.Clamp(at.x, -Street.Kerb, Street.Kerb), Mathf.Clamp(at.y, -Street.End + 0.2f, Street.End - 0.2f));
            Can.x = at.x; Can.z = at.y; Vel.x = flat.x; Vel.z = flat.y;
            Spin += flat.magnitude * Dt / Rules.Can * Mathf.Rad2Deg;
        }

        // ---------------------------------------------------------------- the one who films it

        void Film()
        {
            var can = Flat(Can);
            var flat = Flat(Vel);
            // He runs after it, so he looks where it goes. If it lies still he goes round until both of them are in the picture
            float to = Heading;
            var both = (P[0].Pos + P[1].Pos) * 0.5f - can;
            both = both.magnitude > 0.5f ? both / Mathf.Max(1f, both.magnitude * 0.7f) : Vector2.zero;
            if (Winding < 0f) both += flat * 0.10f;
            if (both.magnitude > 0.4f) to = Mathf.Atan2(both.x, both.y) * Mathf.Rad2Deg;
            // From the very end of the street there's nothing to be seen but fence: he turns to where there's room
            if (Mathf.Abs(can.y) > Street.End - 3.5f && Mathf.Abs(Mathf.DeltaAngle(to, can.y > 0f ? 0f : 180f)) < 60f) to = can.y > 0f ? 180f : 0f;
            float turn = Mathf.DeltaAngle(Heading, to);
            Heading += Mathf.Clamp(turn, -1f, 1f) * Mathf.Min(Mathf.Abs(turn) * 3.2f, Rules.Swing_) * Dt;
            Heading = Mathf.Repeat(Heading + 180f, 360f) - 180f;

            // Far enough off to have them both in it, if that can be done
            float need = Rules.Near;
            float ha = Heading * Mathf.Deg2Rad;
            Vector2 ahead = new Vector2(Mathf.Sin(ha), Mathf.Cos(ha)), side = new Vector2(ahead.y, -ahead.x);
            float slope = Mathf.Tan(Rules.Wide * 0.86f * Mathf.Deg2Rad);
            foreach (var p in P) { var d = p.Pos - can; need = Mathf.Max(need, Mathf.Abs(Vector2.Dot(d, side)) / slope - Vector2.Dot(d, ahead) + 0.4f); }
            Off = Mathf.Lerp(Off, Mathf.Min(need, Rules.Far), 1f - Mathf.Exp(-Dt * 5f));

            var spot = can - ahead * Off;
            // Nobody films a back: he goes round whoever stands right in front of him
            foreach (var p in P)
            {
                var d = spot - p.Pos;
                float far = d.magnitude;
                if (far < 1.3f) spot += (Vector2.Dot(d, side) >= 0f ? side : -side) * (1.3f - far) * 1.2f;
            }
            Street.Out(ref spot, 0.5f, 0f);
            spot = new Vector2(Mathf.Clamp(spot.x, -Street.Walk, Street.Walk), Mathf.Clamp(spot.y, -Street.End + 0.6f, Street.End - 0.6f));
            var goal = Up(spot, Rules.Low + Rules.Lift * (Off - Rules.Near));
            // If it comes at him he jumps back
            float hurry = Mathf.Lerp(2.4f, 1f, ((can - Flat(Eye)).magnitude - 1f) / 1.6f);
            Eye = Vector3.Lerp(Eye, goal, 1f - Mathf.Exp(-Dt * Rules.Chase * hurry));
            var eye = Flat(Eye);
            // Somebody runs right at him: he gives way, but isn't thrown
            foreach (var p in P)
            {
                var d = eye - p.Pos;
                float far = d.magnitude;
                if (far < 1.15f) eye += (far > 0.01f ? d / far : -ahead) * (1.15f - far) * 0.45f;
            }
            Street.Out(ref eye, 0.45f, 0f);
            Eye.x = eye.x; Eye.z = eye.y;

            var see = can + flat * 0.09f - eye;
            if (see.magnitude > 0.5f)
            {
                float yaw = Mathf.Atan2(see.x, see.y) * Mathf.Rad2Deg, by = Mathf.DeltaAngle(Look, yaw);
                Look = Mathf.Repeat(Look + Mathf.Clamp(by * (1f - Mathf.Exp(-Dt * 17f)), -290f * Dt, 290f * Dt) + 180f, 360f) - 180f;
            }
            float down = Mathf.Atan2(Eye.y - Can.y * 0.55f - 0.42f, Mathf.Max(1f, see.magnitude)) * Mathf.Rad2Deg;
            Pitch = Mathf.Lerp(Pitch, Mathf.Clamp(down, -22f, 20f), 1f - Mathf.Exp(-Dt * 6f));

            // And if somebody ran into him, it takes a while until he holds it straight again
            if (Tilt != 0f) Tilt = Mathf.MoveTowards(Tilt, 0f, Dt);
            float lean = Tilt == 0f ? 0f : Mathf.Sign(Tilt) * Rules.Tilt;
            Roll = Mathf.Lerp(Roll, lean, 1f - Mathf.Exp(-Dt * (lean != 0f ? 11f : 5f)));
            if (lean == 0f && Mathf.Abs(Roll) < 0.05f) Roll = 0f;
        }

        // ---------------------------------------------------------------- for the other machine

        public const int Size = 27 + 2 * Kid.Size + Spots * 3;

        public void Save(float[] d, int a)
        {
            d[a] = Tick; d[a + 1] = Left; d[a + 2] = (Sudden ? 1 : 0) | (Over ? 2 : 0); d[a + 3] = Winner;
            d[a + 4] = Can.x; d[a + 5] = Can.y; d[a + 6] = Can.z; d[a + 7] = Vel.x; d[a + 8] = Vel.y; d[a + 9] = Vel.z; d[a + 10] = Spin; d[a + 11] = Last; d[a + 12] = Since; d[a + 13] = Winding;
            d[a + 14] = Eye.x; d[a + 15] = Eye.y; d[a + 16] = Eye.z; d[a + 17] = Look; d[a + 18] = Pitch; d[a + 19] = Roll; d[a + 20] = Tilt; d[a + 21] = Heading; d[a + 22] = Off;
            for (int p = 0; p < 2; p++) { d[a + 23 + p * 2] = P[p].Held.Move.x; d[a + 24 + p * 2] = P[p].Held.Move.y; }
            a += 27;
            for (int p = 0; p < 2; p++) { P[p].Save(d, a); d[a + 9] += P[p].Held.Buttons * 2; a += Kid.Size; }
            foreach (var t in trail) { d[a++] = t.x; d[a++] = t.y; d[a++] = t.z; }
        }

        /// <summary>False, and nothing has changed, if that isn't a game or an older moment of the same one.</summary>
        public bool Load(float[] d, int a)
        {
            if (d.Length < a + Size) return false;
            for (int i = 0; i < Size; i++) if (float.IsNaN(d[a + i]) || float.IsInfinity(d[a + i])) return false;
            Tick = (int)d[a]; Left = d[a + 1]; Sudden = ((int)d[a + 2] & 1) != 0; Over = ((int)d[a + 2] & 2) != 0; Winner = Mathf.Clamp((int)d[a + 3], -1, 1);
            Can = new Vector3(d[a + 4], d[a + 5], d[a + 6]); Vel = new Vector3(d[a + 7], d[a + 8], d[a + 9]); Spin = d[a + 10]; Last = Mathf.Clamp((int)d[a + 11], -1, 1); Since = d[a + 12]; Winding = d[a + 13];
            Eye = new Vector3(d[a + 14], d[a + 15], d[a + 16]); Look = d[a + 17]; Pitch = d[a + 18]; Roll = d[a + 19]; Tilt = d[a + 20]; Heading = d[a + 21]; Off = d[a + 22];
            int held = a + 23;
            a += 27;
            for (int p = 0; p < 2; p++)
            {
                P[p].Load(d, a);
                int b = (int)d[a + 9];
                P[p].Hit = (b & 1) != 0;
                P[p].Held = Stick.From(new Vector2(d[held + p * 2], d[held + 1 + p * 2]), b >> 1);
                a += Kid.Size;
            }
            for (int i = 0; i < Spots; i++, a += 3) trail[i] = new Vector3(d[a], d[a + 1], d[a + 2]);
            return true;
        }
    }
}
