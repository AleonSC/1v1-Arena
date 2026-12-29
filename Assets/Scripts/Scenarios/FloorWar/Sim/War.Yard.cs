using UnityEngine;

namespace Toys.Sim
{
    /// <summary>What only one of the maps has: the bedroom's toy train and the sprinkler by the sandbox.</summary>
    public sealed partial class War
    {
        // ---------------------------------------------------------------- the train: it goes from one stop to the other, over whoever is in front of it

        /// <summary>How far along the loop the engine is (see Rails), and seconds until it leaves, or 0 while it runs.</summary>
        public float TrainAt, TrainWait;
        float gone, trip;
        int stop;
        /// <summary>Its three parts while it stands still: something to hide behind, and to walk round.</summary>
        Cover[] parked;

        public bool TrainRuns => Map.Train && TrainWait <= 0f;

        void PlanTrain()
        {
            if (!Map.Train) return;
            stop = dice.Next(2);
            TrainAt = Rails.Stop(stop);
            // Long enough for whoever is quick to get on it.
            TrainWait = Rules.TrainWaits;
            Park();
        }

        void Park()
        {
            parked = new Cover[1 + Rails.Wagons];
            for (int i = 0; i < parked.Length; i++)
            {
                var at = Rails.At(TrainAt - (i == 0 ? 0f : Rails.Coupling + (i - 1) * Rails.Between), out float yaw);
                parked[i] = new Cover { What = Prop.Tape, At = at, Turn = yaw, Half = new Vector2(Rails.Wide, i == 0 ? Rails.EngineLong : Rails.WagonLong) };
            }
            paths.Survey(Broken, parked);
        }

        /// <summary>Between its two wagons.</summary>
        static Vector2 Aboard(float train) => (Rails.At(train - Rails.Coupling, out _) + Rails.At(train - Rails.Coupling - Rails.Between, out _)) * 0.5f;

        /// <summary>For the tests, and for the pictures: it whistles now.</summary>
        public void CallTrain() { if (TrainWait > Rules.TrainWarn) TrainWait = Rules.TrainWarn + Dt * 0.5f; }

        void DoTrain()
        {
            if (!Map.Train) return;
            if (TrainWait > 0f)
            {
                bool early = TrainWait > Rules.TrainWarn;
                TrainWait = Mathf.Max(0f, TrainWait - Dt);
                if (early && TrainWait <= Rules.TrainWarn) Tell(Happening.TrainCalls, stop, 0, Rails.At(TrainAt, out _));
                if (TrainWait > 0f) return;
                Leave();
            }
            float left = trip - gone, speed = Mathf.Min(Rules.TrainSpeed, Mathf.Sqrt(2f * Rules.TrainPull * Mathf.Min(gone, left)) + 0.05f), step = Mathf.Min(left, speed * Dt);
            gone += step; TrainAt = Mathf.Repeat(TrainAt + step, Rails.Length);
            Carry();
            Crush();
            if (gone < trip - 1e-5f) return;
            // There it is.
            stop = 1 - stop;
            TrainAt = Rails.Stop(stop);
            TrainWait = Rules.TrainWaits;
            Park();
            Carry();
            Tell(Happening.TrainStops, stop, 0, Rails.At(TrainAt, out _));
        }

        void Leave()
        {
            parked = null;
            paths.Survey(Broken);
            gone = 0f; trip = Rails.Length * (Roll() < Rules.TrainAgain ? 1.5f : 0.5f);
            Tell(Happening.TrainGoes, stop, 0, Rails.At(TrainAt, out _));
            for (int side = 0; side < 2; side++)
                for (int s = 0; s < Rules.Squads; s++)
                {
                    var squad = Sides[side].Squads[s];
                    if (!squad.Rides) continue;
                    // Whoever isn't on it yet follows on foot, or stays if nobody is.
                    bool any = false;
                    for (int n = 0; n < Rules.Men; n++) { var m = Men[Index(side, s, n)]; if (!m.Aboard) m.Seat = -1; else any = true; }
                    squad.Rides = any;
                    squad.Goal = any ? Aboard(Rails.Stop(1 - stop)) : Map.Rest(squad.Goal, Broken);
                    Place(side, s);
                }
        }

        void Carry()
        {
            foreach (var m in Men)
            {
                if (!m.Aboard) continue;
                float was = m.Yaw;
                Rails.Seat(TrainAt - Rules.TrainSpeed * Dt, m.Seat, out float before);
                m.At = m.Slot = Rails.Seat(TrainAt, m.Seat, out float now);
                if (TrainWait <= 0f) m.Yaw = was + Mathf.DeltaAngle(before, now);
            }
        }

        /// <summary>Whoever is in front of the engine is run over. The wagons only push people aside.</summary>
        void Crush()
        {
            for (int part = 0; part <= Rails.Wagons; part++)
            {
                var at = Rails.At(TrainAt - (part == 0 ? 0f : Rails.Coupling + (part - 1) * Rails.Between), out float yaw);
                float half = part == 0 ? Rails.EngineLong + 0.015f : Rails.Between * 0.5f;
                foreach (var m in Men)
                {
                    if (!m.Here || m.Aboard || m.Act == Act.Held) continue;
                    Vector2 q = Field.Turned(m.At - at, -yaw);
                    if (Mathf.Abs(q.x) > Rails.Wide + 0.008f || Mathf.Abs(q.y) > half) continue;
                    if (part == 0) { Tell(Happening.RunOver, m.Id, 0, m.At, at); Die(m, Death.Train); continue; }
                    m.At = Map.Settle(at + Field.Turned(new Vector2((q.x < 0f ? -1f : 1f) * (Rails.Wide + Rules.Body + 0.01f), q.y), yaw), Broken);
                    if (m.Fit) m.Do(Act.Down);
                }
                if (part > 0) continue;
                for (int i = 0; i < Mines; i++)
                {
                    if (!Laid[i].Here || Laid[i].Found) continue;
                    Vector2 q = Field.Turned(Laid[i].At - at, -yaw);
                    if (Mathf.Abs(q.x) > Rails.Wide || Mathf.Abs(q.y) > half) continue;
                    Laid[i].Here = false;
                    Boom(Laid[i].At, Laid[i].Side, Rules.MineBlast, Rules.MineHit, Rules.MineEdge, 2);
                }
            }
        }

        /// <summary>Out of the way of a train that stands still.</summary>
        Vector2 AroundTrain(Vector2 p)
        {
            if (parked == null) return p;
            foreach (var c in parked)
            {
                float d = Field.Off(c, p, out var way);
                if (d < Map.Room) p += way * (Map.Room - d + 0.002f);
            }
            return p;
        }

        /// <summary>Whether `at` is on one of the wagons of a train that waits.</summary>
        public static bool OnWagon(float train, float wait, Vector2 at)
        {
            if (wait <= 0f) return false;
            for (int i = 0; i < Rails.Wagons; i++)
            {
                Vector2 q = Field.Turned(at - Rails.At(train - Rails.Coupling - i * Rails.Between, out float yaw), -yaw);
                if (Mathf.Abs(q.x) < Rails.Wide + 0.02f && Mathf.Abs(q.y) < Rails.Between * 0.5f + 0.01f) return true;
            }
            return false;
        }

        /// <summary>Sends a squad onto the train, if that's where it was told to go and if there's room for all of them.</summary>
        bool Board(int side, int s, Vector2 at)
        {
            if (!Map.Train || !OnWagon(TrainAt, TrainWait, at)) return false;
            var squad = Sides[side].Squads[s];
            if (squad.Rides) return true;
            int taken = 0, free = Rails.Seats;
            foreach (var m in Men) if (m.Here && m.Seat >= 0) { taken |= 1 << m.Seat; free--; }
            int alive = Alive(side, s);
            if (alive == 0 || alive > free) return false;
            squad.Rides = true;
            squad.Goal = Aboard(TrainAt);
            for (int seat = 0; seat < Rails.Seats && alive > 0; seat++)
            {
                if ((taken >> seat & 1) != 0) continue;
                var place = Rails.Seat(TrainAt, seat, out _);
                Man who = null;
                for (int n = 0; n < Rules.Men; n++)
                {
                    var m = Men[Index(side, s, n)];
                    if (m.Here && m.Seat < 0 && (who == null || (m.At - place).sqrMagnitude < (who.At - place).sqrMagnitude)) who = m;
                }
                if (who == null) break;
                alive--;
                who.Seat = seat;
                who.Slot = place;
                // Up from whichever side he's on.
                Rails.At(TrainAt - Rails.Coupling - seat / 3 * Rails.Between, out float yaw);
                Vector2 over = Field.Way(yaw + 90f);
                if (Vector2.Dot(over, who.At - place) < 0f) over = -over;
                paths.Find(who.At, Map.Settle(place + over * (Rails.Wide + Map.Room + 0.02f), Broken), who.Way, side);
                who.Way.Add(place);
            }
            Tell(Happening.Boarded, side, s, squad.Goal);
            return true;
        }

        /// <summary>Off it, towards `to`, even if it's on its way.</summary>
        void GetOff(int side, int s, Vector2 to)
        {
            Sides[side].Squads[s].Rides = false;
            for (int n = 0; n < Rules.Men; n++)
            {
                var m = Men[Index(side, s, n)];
                if (m.Aboard)
                {
                    var middle = Rails.At(TrainAt - Rails.Coupling - m.Seat / 3 * Rails.Between, out float yaw);
                    Vector2 over = Field.Way(yaw + 90f), along = Field.Way(yaw);
                    if (Vector2.Dot(over, to - middle) < 0f) over = -over;
                    m.At = m.Slot = Map.Settle(middle + along * Vector2.Dot(along, m.At - middle) + over * (Rails.Clear + 0.01f), Broken);
                }
                m.Seat = -1; m.Aboard = false;
            }
        }

        // ---------------------------------------------------------------- the sprinkler: its water comes down in a line that goes from one end to the other, and back

        /// <summary>It stands in the grass behind the far end.</summary>
        public static readonly Vector2 Tap = new Vector2(Field.Mid, 1.30f);
        const float WaterFrom = 0.95f, WaterTo = -1.70f;
        public const float WaterLasts = 2f * (WaterFrom - WaterTo) / Rules.WaterSpeed;

        /// <summary>How long it has been on, or below 0. And how long until it is.</summary>
        public float Water = -1f, WaterWakes;

        /// <summary>Where its water comes down after so many seconds. way: -1 while that comes closer to the players, 1 on the way back.</summary>
        public static float WaterAt(float t, out int way)
        {
            float far = t * Rules.WaterSpeed, whole = WaterFrom - WaterTo;
            way = far < whole ? -1 : 1;
            return far < whole ? WaterFrom - far : WaterTo + (far - whole);
        }

        void DoWater()
        {
            if (WaterWakes > 0f)
            {
                WaterWakes -= Dt;
                if (WaterWakes > 0f) return;
                WaterWakes = 0f; Water = 0f;
                Tell(Happening.WaterOn, 0, 0, Tap);
            }
            if (Water < 0f) return;
            Water += Dt;
            float line = WaterAt(Water, out _);
            foreach (var m in Men)
            {
                if (!m.Here || m.Act == Act.Held) continue;
                bool under = Mathf.Abs(m.At.x - Field.Mid) < Rules.WaterWide && Mathf.Abs(m.At.y - line) < Rules.WaterDeep && Covered(m.At, Tap) < 0;
                m.Wet = under ? m.Wet + Dt : Mathf.Max(0f, m.Wet - Dt * 0.5f);
                if (m.Wet < Rules.WashTime) continue;
                Tell(Happening.Washed, m.Id, 0, m.At);
                Die(m, Death.Water);
            }
            if (Water < WaterLasts) return;
            Water = -1f;
            foreach (var m in Men) m.Wet = 0f;
            Tell(Happening.WaterOff, 0, 0, Tap);
        }
    }
}
