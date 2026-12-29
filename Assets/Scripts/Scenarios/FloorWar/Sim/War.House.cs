using System.Collections.Generic;
using UnityEngine;

namespace Toys.Sim
{
    public enum Mom : byte { Away, Coming, Looking, Leaving }
    public enum Dog : byte { Sleeps, Wakes, Hunts, Sits, Carries }

    /// <summary>Mom and the dog, who are everywhere, and the living room's vacuum cleaner and lamp. None of them takes sides.</summary>
    public sealed partial class War
    {
        // ---- Mom: how long she has been doing it, and where her light is
        public Mom Mom;
        public float MomT;
        public Vector2 Beam;
        Vector2 beamTo, beamWay;
        float listen;

        // ---- the dog
        public Dog Dog;
        public float DogT;
        public Vector2 DogAt;
        public float DogYaw = 215f;
        int prey = -1, trips, hunted;

        // ---- the vacuum cleaner: how far it has come, or below 0 while it's parked, and which lane it takes first
        public float Vacuum = -1f, VacuumWakes;
        public bool RightFirst;

        enum Visit { Mom, Dog, Vacuum, Water }
        readonly List<(float at, Visit who)> visits = new List<(float, Visit)>();

        /// <summary>Who comes when. Mom always comes at about the same times; the other two swap. The train has its own timetable.</summary>
        void Plan()
        {
            bool dogs = Roll() < 0.5f;
            Visit loud = Map.Sprinkler ? Visit.Water : Visit.Vacuum, one = dogs ? Visit.Dog : loud, two = dogs ? loud : Visit.Dog;
            foreach (var (at, who) in new[] { (22f, Visit.Mom), (48f, one), (76f, two), (100f, Visit.Mom), (126f, one), (150f, two), (176f, Visit.Mom), (200f, one), (222f, Visit.Mom) })
            {
                float late = Roll(-3f, 3f);
                if (who != Visit.Vacuum || Map.Vacuum) visits.Add((at + late, who));
            }
            PlanTrain();
        }

        // For the tests, and for the pictures in Tools/ToyPoses.
        public void Hush() { visits.Clear(); }
        public void CallMom() => Call(Visit.Mom);
        public void CallDog() => Call(Visit.Dog);
        public void CallVacuum() => Call(Visit.Vacuum);
        public void CallWater() => Call(Visit.Water);
        void Call(Visit who) => visits.Insert(0, (Rules.Seconds - Clock, who));

        void House()
        {
            float played = Rules.Seconds - Clock;
            if (visits.Count > 0 && played >= visits[0].at)
            {
                var who = visits[0].who;
                visits.RemoveAt(0);
                switch (who)
                {
                    case Visit.Mom: Mom = Mom.Coming; MomT = 0f; Tell(Happening.MomComing, 0); break;
                    case Visit.Dog: Dog = Dog.Wakes; DogT = 0f; trips = 0; Tell(Happening.DogUp, 0, 0, Map.Basket); break;
                    case Visit.Vacuum: VacuumWakes = Rules.VacuumWarn; RightFirst = Roll() < 0.5f; Tell(Happening.VacuumUp, RightFirst ? 1 : 0, 0, Garage); break;
                    case Visit.Water: WaterWakes = Rules.WaterWarn; Tell(Happening.WaterUp, 0, 0, Tap); break;
                }
            }
            DoMom();
            DoDog();
            DoVacuum();
            DoLamp(played);
            DoTrain();
            DoWater();
        }

        // ---------------------------------------------------------------- Mom

        /// <summary>He makes a noise, or he's seen to move.</summary>
        bool Stirs(Man m) => m.Here && m.Act != Act.Held && (m.Moves || m.SinceShot < 0.12f && !Sides[m.Side].Frozen);

        void DoMom()
        {
            if (Mom == Mom.Away) return;
            MomT += Dt;
            if (Mom == Mom.Coming)
            {
                if (MomT < Rules.MomWarn) return;
                Mom = Mom.Looking; MomT = 0f; listen = 0.9f;
                Beam = Map.Entry;
                beamTo = Map.Spots[dice.Next(3)]; beamWay = Vector2.zero;
                foreach (var m in Men) m.Lit = 0f;
                Tell(Happening.MomHere, 0);
                return;
            }
            if (Mom == Mom.Leaving)
            {
                if (MomT > Rules.MomLeaves) Mom = Mom.Away;
                return;
            }
            // Her light goes to whatever stirs, or just about.
            listen -= Dt;
            if (listen <= 0f)
            {
                listen = 0.55f;
                float closest = 2.2f;
                bool heard = false;
                foreach (var m in Men)
                {
                    if (!Stirs(m)) continue;
                    float far = (m.At - Beam).magnitude;
                    if (far < closest) { closest = far; beamTo = m.At; heard = true; }
                }
                if (!heard && (beamTo - Beam).magnitude < 0.2f) beamTo = new Vector2(Roll(Field.Left + 0.3f, Field.Right - 0.3f), Roll(Field.Near + 0.3f, Field.Far - 0.3f));
            }
            Vector2 want = Vector2.ClampMagnitude((beamTo - Beam) * 4f, Rules.BeamSpeed * (MomT < 0.8f ? 2f : 1f));
            beamWay = Vector2.MoveTowards(beamWay, want, 3.5f * Dt);
            Beam += beamWay * Dt;
            foreach (var m in Men)
            {
                if (!Stirs(m) || (m.At - Beam).sqrMagnitude > Rules.Beam * Rules.Beam) { m.Lit = Mathf.Max(0f, m.Lit - Dt * 0.5f); continue; }
                m.Lit += Dt;
                if (m.Lit < Rules.Grace) continue;
                Sides[m.Side].Squads[m.Squad].Hand = 0f;
                for (int n = 0; n < Rules.Men; n++) { var o = Men[Index(m.Side, m.Squad, n)]; if (o.Here) { o.Do(Act.Held); o.Moves = false; o.Way.Clear(); o.Seat = -1; o.Aboard = false; } }
                Sides[m.Side].Squads[m.Squad].Goal = Map.Gate(m.Side) + Map.By(m.Side, 0f, (1 - m.Squad) * 0.2f);
                Sides[m.Side].Squads[m.Squad].Rides = false;
                Tell(Happening.Caught, m.Side, m.Squad, m.At);
            }
            if (MomT < Rules.MomLooks) return;
            Mom = Mom.Leaving; MomT = 0f;
            Tell(Happening.MomGone, 0);
            Freeze(0, false); Freeze(1, false);
        }

        // ---------------------------------------------------------------- the dog

        /// <summary>It only cares about what moves, so whoever is frozen is safe.</summary>
        int Scent(int side)
        {
            if (Sides[side].Frozen) return -1;
            int best = -1;
            float closest = 99f;
            foreach (var m in Men)
            {
                if (m.Side != side || !m.Fit) continue;
                // Out in the open and by itself is better than close.
                float far = (m.At - DogAt).magnitude + (m.Seen ? 0f : 0.8f) - (m.Moves ? 0.6f : 0f);
                if (far < closest) { closest = far; best = m.Id; }
            }
            return best;
        }

        void DoDog()
        {
            if (Dog == Dog.Sleeps) return;
            DogT += Dt;
            switch (Dog)
            {
                case Dog.Wakes:
                    if (DogT < Rules.DogWarn) return;
                    // The side that's winning first, then the other one.
                    if (trips == 0) hunted = Mathf.Abs(Sides[0].Points - Sides[1].Points) < 1f ? dice.Next(2) : Sides[0].Points > Sides[1].Points ? 0 : 1;
                    prey = Scent(hunted);
                    Dog = prey < 0 ? Dog.Sits : Dog.Hunts; DogT = 0f;
                    return;
                case Dog.Sits: // everybody's just a toy
                    prey = Scent(hunted);
                    if (prey >= 0 && DogT > 0.5f) { Dog = Dog.Hunts; DogT = 0f; }
                    else if (DogT > 2.6f) { prey = -1; Dog = Dog.Carries; DogT = 0f; }
                    return;
                case Dog.Hunts:
                    if (prey < 0 || !Men[prey].Fit || Sides[hunted].Frozen || DogT > 7f) { prey = -1; Dog = DogT > 7f ? Dog.Carries : Dog.Sits; DogT = 0f; return; }
                    if (!Trot(Men[prey].At, 0.05f)) return;
                    Tell(Happening.DogGrab, prey, 0, DogAt);
                    Die(Men[prey], Death.Dog);
                    Dog = Dog.Carries; DogT = 0f;
                    return;
                case Dog.Carries:
                    if (!Trot(Map.Basket, 0.05f)) return;
                    prey = -1;
                    if (++trips < 2) { hunted = 1 - hunted; Dog = Dog.Wakes; DogT = Rules.DogWarn - 0.7f; return; }
                    Dog = Dog.Sleeps;
                    Tell(Happening.DogGone, 0);
                    return;
            }
        }

        /// <summary>True once it's there. Whoever stands in the way is knocked over.</summary>
        bool Trot(Vector2 to, float near)
        {
            Vector2 way = to - DogAt;
            float far = way.magnitude;
            if (far < near) return true;
            DogYaw = Mathf.MoveTowardsAngle(DogYaw, Field.YawOf(way), 300f * Dt);
            DogAt += way / far * Mathf.Min(far, Rules.DogSpeed * Mathf.InverseLerp(0f, 0.3f, DogT + 0.05f) * Dt);
            foreach (var m in Men)
                if (m.Fit && m.Id != prey && (m.At - DogAt).sqrMagnitude < Rules.DogBump * Rules.DogBump) m.Do(Act.Down);
            return false;
        }

        // ---------------------------------------------------------------- the vacuum cleaner

        /// <summary>Its corner.</summary>
        public static readonly Vector2 Garage = new Vector2(1.95f, -1.30f);
        const float Margin = -2.14f, Turnpike = 0.52f;
        /// <summary>From its corner along the front, up one lane, down the other, and back.</summary>
        static Vector2[] Route(bool rightFirst)
        {
            float a = Field.Mid + (rightFirst ? Rules.Lane : -Rules.Lane), b = Field.Mid - (rightFirst ? Rules.Lane : -Rules.Lane);
            return new[] { Garage, new Vector2(1.86f, -1.86f), new Vector2(1.55f, Margin), new Vector2(a, Margin), new Vector2(a, Turnpike), new Vector2(b, Turnpike), new Vector2(b, Margin), new Vector2(1.55f, Margin), new Vector2(1.86f, -1.86f), Garage };
        }
        static readonly Vector2[][] routes = { Route(false), Route(true) };
        public static Vector2[] VacuumRoute(bool rightFirst) => routes[rightFirst ? 1 : 0];

        public static float RouteLength(bool rightFirst)
        {
            float sum = 0f;
            var r = VacuumRoute(rightFirst);
            for (int i = 1; i < r.Length; i++) sum += (r[i] - r[i - 1]).magnitude;
            return sum;
        }

        static Vector2 Along(Vector2[] r, float far)
        {
            for (int i = 1; i < r.Length; i++)
            {
                float leg = (r[i] - r[i - 1]).magnitude;
                if (far <= leg) return Vector2.Lerp(r[i - 1], r[i], Mathf.Max(0f, far) / leg);
                far -= leg;
            }
            return r[r.Length - 1];
        }

        /// <summary>Where its mouth is after `far` metres, and which way it points. It cuts the corners a little.</summary>
        public static Vector2 VacuumAt(bool rightFirst, float far, out float yaw)
        {
            var r = VacuumRoute(rightFirst);
            Vector2 sum = Vector2.zero;
            for (int k = -2; k <= 2; k++) sum += Along(r, far + k * 0.05f);
            Vector2 ahead = Along(r, far + 0.13f) - Along(r, far - 0.13f);
            yaw = ahead.sqrMagnitude > 1e-6f ? Field.YawOf(ahead) : 180f;
            return sum / 5f;
        }

        void DoVacuum()
        {
            if (VacuumWakes > 0f)
            {
                VacuumWakes -= Dt;
                if (VacuumWakes > 0f) return;
                VacuumWakes = 0f; Vacuum = 0f;
            }
            if (Vacuum < 0f) return;
            var at = VacuumAt(RightFirst, Vacuum, out float yaw);
            // Quicker where nobody is.
            Vacuum += Rules.VacuumSpeed * (at.y < Field.Near ? 1.7f : 1f) * Dt;
            foreach (var m in Men)
            {
                if (!m.Here || m.Act == Act.Held) continue;
                Vector2 q = Field.Turned(m.At - at, -yaw);
                if (Mathf.Abs(q.x) < Rules.VacuumWide && Mathf.Abs(q.y) < Rules.VacuumDeep) { Tell(Happening.Sucked, m.Id, 0, m.At, at); Die(m, Death.Vacuum); }
            }
            for (int i = 0; i < Mines; i++)
            {
                Vector2 q = Field.Turned(Laid[i].At - at, -yaw);
                if (Laid[i].Here && Mathf.Abs(q.x) < Rules.VacuumWide && Mathf.Abs(q.y) < Rules.VacuumDeep) Laid[i].Here = false;
            }
            if (Vacuum < RouteLength(RightFirst)) return;
            Vacuum = -1f;
            Tell(Happening.VacuumOff, 0, 0, Garage);
        }

        // ---------------------------------------------------------------- the lamp

        /// <summary>Seconds since it went on, below 0 before that. `played`: since the start.</summary>
        public static float LampT(float played)
        {
            if (played < Rules.LampFirst - Rules.LampEvery * 0.5f) return -9f;
            return Mathf.Repeat(played - Rules.LampFirst + Rules.LampEvery * 0.5f, Rules.LampEvery) - Rules.LampEvery * 0.5f;
        }
        public static bool LampOn(float played) { float t = LampT(played); return t >= 0f && t < Rules.LampLasts; }

        void DoLamp(float played)
        {
            if (Map.Lit < 0) return;
            float t = LampT(played), was = LampT(played - Dt);
            if (t >= -Rules.LampClick && was < -Rules.LampClick) Tell(Happening.LampClick, 0);
            if (t >= 0f && was < 0f) Tell(Happening.LampOn, 0);
            if (t >= Rules.LampLasts && was < Rules.LampLasts) Tell(Happening.LampOff, 0);
            bool on = t >= 0f && t < Rules.LampLasts;
            foreach (var m in Men)
            {
                if (!m.Here || m.Act == Act.Held) continue;
                bool under = on && (m.At - Map.Spots[Map.Lit]).sqrMagnitude < Rules.LampReach * Rules.LampReach;
                m.Heat = under ? m.Heat + Dt / Rules.MeltTime : Mathf.Max(0f, m.Heat - Dt / Rules.CoolTime);
                if (m.Heat >= 1f) { Tell(Happening.Melted, m.Id, 0, m.At); Die(m, Death.Lamp); }
            }
        }
    }
}
