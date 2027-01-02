using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Racing.Sim
{
    /// <summary>What an item box can hold.</summary>
    public enum Item { None, Turbo, Shield, Seeker, Mine, Pulse, Wormhole, Count }

    /// <summary>Something the picture and the sound should make a fuss about.</summary>
    public enum Happening { None, Box, Launch, Drop, Pulse, Bang, Block, PhaseOut, PhaseIn, Portal, WarpIn, WarpOut }

    /// <summary>One of the places a player can keep an item.</summary>
    public struct Slot
    {
        public Item item;
        /// <summary>Seconds until the item that came out of a box can be used.</summary>
        public float roulette;
        public bool Ready => item != Item.None && roulette <= 0;
    }

    public struct Box
    {
        public int lane;
        public float s, x;
        /// <summary>Seconds until it is back, 0 while it is there.</summary>
        public float away;
    }

    public struct Mine
    {
        public bool live;
        public int lane, owner;
        public float s, x, age;
    }

    /// <summary>A rocket that follows the road, steering for its target.</summary>
    public struct Seeker
    {
        public bool live;
        public int lane, owner, target;
        public float s, x, speed, age;
    }

    public struct Moment
    {
        public Happening what;
        public int lane;
        public float s, x, y;
    }

    /// <summary>
    /// The power-ups: boxes on the road, what comes out of them, and what that does. Only the two players
    /// can pick them up, but mines and pulses catch the traffic as well. Also the phase glitch, which each player always has.
    /// What a wormhole does is in Wormholes.
    /// </summary>
    public sealed class Items
    {
        /// <summary>How many items each player can keep.</summary>
        public const int Slots = 3;
        public const int MaxMines = 8, MaxSeekers = Race.Players * Slots, Kept = 8;
        const float BoxBack = 3f, Roulette = 0.9f;
        const float TurboTime = 2.2f, ShieldTime = 7f, SeekerLife = 9f, MineLife = 45f, PulseReach = 45f, PulseStall = 1.6f;
        public const float TumbleTime = 0.8f;
        /// <summary>How long a phase glitch lasts, and how long after the start of one the next can start.</summary>
        public const float PhaseTime = 1.5f, PhaseWait = 15f;

        public readonly Box[] Boxes;
        public readonly Mine[] Mines = new Mine[MaxMines];
        public readonly Seeker[] Seekers = new Seeker[MaxSeekers];
        /// <summary>The latest events: number n is at [n % Kept].</summary>
        public readonly Moment[] Events = new Moment[Kept];
        public int EventCount { get; private set; }
        public readonly Wormholes Wormholes;

        readonly Race race;
        readonly Track track;
        readonly System.Random random;
        readonly bool[] pressed = new bool[Race.Players], phasing = new bool[Race.Players];
        readonly int[] scrolled = new int[Race.Players];

        public Items(Race race, int seed)
        {
            this.race = race;
            track = race.Track;
            random = new System.Random(seed);
            Boxes = Layout(track);
            Wormholes = new Wormholes(race, this);
        }

        /// <summary>Where the boxes are. The same every race, so the joiner works it out for itself.</summary>
        public static Box[] Layout(Track track)
        {
            var boxes = new List<Box>();
            void Row(float lap, int lane, params float[] across)
            {
                foreach (float x in across) boxes.Add(new Box { lane = lane, s = lap * track.Length, x = x });
            }
            // Side lanes have more of them than the main road beside them.
            Row(0.085f, 0, -6f, -2f, 2f, 6f);
            Row(0.232f, 1, -2.6f, 2.6f);
            Row(0.310f, 0, -6f, -2f, 2f, 6f);
            Row(0.405f, 0, -6f, -2f, 2f, 6f);
            Row(0.490f, 2, -3f, 0f, 3f);
            Row(0.519f, 2, -2.6f, 2.6f);
            Row(0.605f, 0, -6f, -2f, 2f, 6f);
            Row(0.690f, 0, -6f, -2f, 2f, 6f);
            Row(0.827f, 3, -2.6f, 2.6f);
            Row(0.930f, 0, -6f, -2f, 2f, 6f);
            return boxes.ToArray();
        }

        void Happen(Happening what, int lane, float s, float x, float y) =>
            Events[EventCount++ % Kept] = new Moment { what = what, lane = lane, s = s, x = x, y = y };
        internal void Happen(Happening what, Car car) => Happen(what, car.pose.lane, car.pose.progress, car.pose.x, car.pose.y);
        internal void Happen(Happening what, in Portal portal) => Happen(what, portal.lane, portal.s, portal.x, 0);

        public void Step(CarInput[] inputs, float dt)
        {
            for (int i = 0; i < Boxes.Length; i++) Boxes[i].away = Mathf.Max(0, Boxes[i].away - dt);
            foreach (Car car in race.Cars)
            {
                car.shield = Mathf.Max(0, car.shield - dt);
                car.tumble = Mathf.Max(0, car.tumble - dt);
                car.threat = 0;
            }
            Wormholes.Step(dt);
            for (int i = 0; i < Race.Players; i++)
            {
                Car car = race.Cars[i];
                bool use = inputs[i].use && car.finishTime < 0, tapped = use && !pressed[i];
                pressed[i] = use;
                int scroll = inputs[i].scroll;
                if (scroll != 0 && scroll != scrolled[i]) Scroll(car, scroll);
                scrolled[i] = scroll;
                for (int k = 0; k < Slots; k++) car.slots[k].roulette = Mathf.Max(0, car.slots[k].roulette - dt);
                Phase(i, car, inputs[i].phase, dt);
                PickUp(car);
                if (tapped && car.slots[car.chosen].Ready && !car.Inside) Use(i, car);
            }
            StepMines(dt);
            StepSeekers(dt);
        }

        /// <summary>To the next slot with something in it, or with -1 the one before. Stays where it is if the others are empty.</summary>
        static void Scroll(Car car, int way)
        {
            for (int i = 1; i < Slots; i++)
            {
                int slot = (car.chosen + i * way + Slots) % Slots;
                if (car.slots[slot].item == Item.None) continue;
                car.chosen = slot;
                return;
            }
        }

        void Phase(int player, Car car, bool press, float dt)
        {
            bool tapped = press && !phasing[player], was = car.Phased;
            phasing[player] = press;
            car.phase = Mathf.Max(0, car.phase - dt);
            car.recharge = Mathf.Max(0, car.recharge - dt);
            if (was && !car.Phased) Happen(Happening.PhaseIn, car);
            if (!tapped || car.recharge > 0 || car.finishTime >= 0 || car.Inside) return;
            car.phase = PhaseTime;
            car.recharge = PhaseWait;
            Happen(Happening.PhaseOut, car);
        }

        void PickUp(Car car)
        {
            if (car.finishTime >= 0 || car.Gone || car.pose.y > 2.5f) return;
            for (int i = 0; i < Boxes.Length; i++)
            {
                ref Box box = ref Boxes[i];
                if (box.away > 0 || box.lane != car.pose.lane || Mathf.Abs(box.x - car.pose.x) > 1.9f) continue;
                if (Mathf.Abs(track.Gap(car.pose.progress, box.s)) > 2.6f) continue;
                box.away = BoxBack;
                Happen(Happening.Box, box.lane, box.s, box.x, 1.2f);
                car.boxes++;
                int free = car.FreeSlot;
                if (free < 0) car.meter = Mathf.Min(1, car.meter + 0.2f);
                else car.slots[free] = new Slot { item = Draw(car), roulette = Roulette };
            }
        }

        /// <summary>Whoever is behind gets things to catch up with, whoever is ahead gets things to hold on with.</summary>
        Item Draw(Car car)
        {
            Car rival = race.Cars[car == race.Cars[0] ? 1 : 0];
            float behind = Mathf.Clamp((rival.pose.progress - car.pose.progress) / 120f, -1f, 1f);
            float turbo = 22 + 16 * behind, seeker = 22 + 16 * behind, shield = 20 - 8 * behind, mine = 20 - 16 * behind, pulse = 16 - 6 * behind, wormhole = 10 + 8 * behind;
            float pick = (float)random.NextDouble() * (turbo + seeker + shield + mine + pulse + wormhole);
            if ((pick -= turbo) < 0) return Item.Turbo;
            if ((pick -= seeker) < 0) return Item.Seeker;
            if ((pick -= shield) < 0) return Item.Shield;
            if ((pick -= wormhole) < 0) return Item.Wormhole;
            return pick - mine < 0 ? Item.Mine : Item.Pulse;
        }

        void Use(int player, Car car)
        {
            switch (car.Held)
            {
                case Item.Turbo:
                    car.turbo = TurboTime;
                    break;
                case Item.Shield:
                    car.shield = ShieldTime;
                    break;
                case Item.Seeker:
                    int free = System.Array.FindIndex(Seekers, r => !r.live);
                    if (free < 0) return;
                    Seekers[free] = new Seeker
                    {
                        live = true, owner = player, target = Target(player), lane = car.pose.lane,
                        s = car.pose.progress + 3.5f, x = car.pose.x, speed = Mathf.Max(car.along, 40f) + 25f,
                    };
                    Happen(Happening.Launch, car);
                    break;
                case Item.Mine:
                    int slot = 0; // the oldest makes way
                    for (int i = 0; i < Mines.Length; i++)
                    {
                        if (!Mines[i].live) { slot = i; break; }
                        if (Mines[i].age > Mines[slot].age) slot = i;
                    }
                    Mines[slot] = new Mine { live = true, owner = player, lane = car.pose.lane, s = car.pose.progress - 4.5f, x = car.pose.x };
                    Happen(Happening.Drop, car);
                    break;
                case Item.Pulse:
                    Pulse(car);
                    break;
                case Item.Wormhole:
                    if (!Wormholes.Open(player)) return;
                    break;
            }
            car.lastUsed = car.Held;
            car.uses++;
            car.Held = Item.None;
            Scroll(car, 1);
        }

        /// <summary>The rival if they are ahead, otherwise the next car up the road.</summary>
        int Target(int player)
        {
            float me = race.Cars[player].pose.progress, ahead = race.Cars[1 - player].pose.progress - me;
            if (ahead > 0 && ahead < 700f && race.Cars[1 - player].finishTime < 0 && !race.Cars[1 - player].Inside) return 1 - player;
            int best = -1;
            float nearest = 400f;
            for (int i = 0; i < Race.CarCount; i++)
            {
                float gap = track.Gap(me, race.Cars[i].pose.progress);
                if (i == player || race.Cars[i].Inside || gap < 2f || gap > nearest) continue;
                nearest = gap;
                best = i;
            }
            return best;
        }

        void Pulse(Car from)
        {
            Vector3 centre = track.At(from.pose.lane, from.pose.progress).Point(from.pose.x, 0);
            Happen(Happening.Pulse, from);
            foreach (Car car in race.Cars)
            {
                if (car == from || car.Gone) continue;
                Vector3 to = track.At(car.pose.lane, car.pose.progress).Point(car.pose.x, 0) - centre;
                float far = to.magnitude;
                if (far > PulseReach || Blocked(car)) continue;
                car.stall = PulseStall;
                car.meter *= 0.5f;
                car.along *= 0.8f;
                car.turbo = car.padTimer = 0;
                car.hits++;
                if (car.pose.lane != from.pose.lane || far > 16f) continue;
                float side = car.pose.x >= from.pose.x ? 1 : -1;
                car.Knock(0, side * 5f * (1 - far / 20f), 0, 0);
            }
            for (int i = 0; i < Mines.Length; i++)
                if (Mines[i].live && Mines[i].lane == from.pose.lane && Mathf.Abs(track.Gap(from.pose.progress, Mines[i].s)) < PulseReach) Bang(ref Mines[i]);
            for (int i = 0; i < Seekers.Length; i++)
                if (Seekers[i].live && Mathf.Abs(track.Gap(from.pose.progress, Seekers[i].s)) < PulseReach) Bang(ref Seekers[i]);
        }

        void Bang(ref Mine mine)
        {
            mine.live = false;
            Happen(Happening.Bang, mine.lane, mine.s, mine.x, 0.4f);
        }

        void Bang(ref Seeker seeker)
        {
            seeker.live = false;
            Happen(Happening.Bang, seeker.lane, seeker.s, seeker.x, 0.7f);
        }

        /// <summary>A shield takes one hit, whatever it is.</summary>
        bool Blocked(Car car)
        {
            if (car.shield <= 0) return false;
            car.shield = 0;
            Happen(Happening.Block, car);
            return true;
        }

        /// <summary>An explosion under a car's tail. It costs a second or two, not the race.</summary>
        void Blast(Car car, float side)
        {
            if (Blocked(car)) return;
            // Speed is what it takes. The somersault is only for show (CarView), so it always costs about the same.
            car.along *= 0.42f;
            car.side *= 0.4f;
            car.yawRate *= 0.3f;
            car.Knock(0, side * 2f, 0, 0);
            car.verticalSpeed = Mathf.Max(car.verticalSpeed, 8.5f);
            car.tumble = TumbleTime;
            car.turbo = car.padTimer = 0;
            car.stall = Mathf.Max(car.stall, 0.7f);
            car.hits++;
        }

        /// <summary>Everything the next step goes by, except the dice. Where the boxes are is the same every race.</summary>
        public void Sync(Tape t)
        {
            for (int i = 0; i < Boxes.Length; i++) t.Do(ref Boxes[i].away);
            for (int i = 0; i < Mines.Length; i++)
            {
                ref Mine m = ref Mines[i];
                t.Do(ref m.live); t.Do(ref m.lane); t.Do(ref m.owner); t.Do(ref m.s); t.Do(ref m.x); t.Do(ref m.age);
            }
            for (int i = 0; i < Seekers.Length; i++)
            {
                ref Seeker r = ref Seekers[i];
                t.Do(ref r.live); t.Do(ref r.lane); t.Do(ref r.owner); t.Do(ref r.target); t.Do(ref r.s); t.Do(ref r.x); t.Do(ref r.speed); t.Do(ref r.age);
            }
            for (int i = 0; i < Events.Length; i++)
            {
                ref Moment e = ref Events[i];
                int what = (int)e.what;
                t.Do(ref what); t.Do(ref e.lane); t.Do(ref e.s); t.Do(ref e.x); t.Do(ref e.y);
                e.what = (Happening)what;
            }
            int count = EventCount;
            t.Do(ref count);
            EventCount = count;
            for (int i = 0; i < Race.Players; i++) { t.Do(ref pressed[i]); t.Do(ref phasing[i]); t.Do(ref scrolled[i]); }
            Wormholes.Sync(t);
        }

        void StepMines(float dt)
        {
            for (int i = 0; i < Mines.Length; i++)
            {
                ref Mine mine = ref Mines[i];
                if (!mine.live) continue;
                mine.age += dt;
                if (mine.age > MineLife) { Bang(ref mine); continue; }
                for (int k = 0; k < Race.CarCount; k++)
                {
                    Car car = race.Cars[k];
                    if (car.Gone || car.pose.lane != mine.lane || car.pose.y > 1f || mine.age < (k == mine.owner ? 1.5f : 0.25f)) continue;
                    float dx = car.pose.x - mine.x;
                    if (Mathf.Abs(dx) > 1.9f || Mathf.Abs(track.Gap(mine.s, car.pose.progress)) > 3f) continue;
                    Bang(ref mine);
                    Blast(car, dx >= 0 ? 1 : -1);
                    break;
                }
            }
        }

        void StepSeekers(float dt)
        {
            for (int i = 0; i < Seekers.Length; i++)
            {
                ref Seeker r = ref Seekers[i];
                if (!r.live) continue;
                r.age += dt;
                r.speed = Mathf.MoveTowards(r.speed, 172f, 90f * dt);
                Car target = r.target >= 0 ? race.Cars[r.target] : null;
                if (r.age > SeekerLife) { Bang(ref r); continue; }
                if (target != null && target.Inside)
                {
                    // Lost it. It flies on for a moment, and blows up.
                    r.target = -1;
                    r.age = Mathf.Max(r.age, SeekerLife - 0.5f);
                    target = null;
                }

                Frame road = track.At(r.lane, r.s);
                r.s += r.speed * dt / Mathf.Max(0.3f, 1 - road.curve * r.x) / road.scale;
                float want = 0, rate = 14f;
                if (target != null)
                {
                    float gap = track.Gap(r.s, target.pose.progress);
                    target.threat = Mathf.Max(target.threat, Mathf.Clamp01(1.05f - gap / 320f));
                    if (target.pose.lane == r.lane) want = target.pose.x;
                    if (target.pose.lane == r.lane && gap < 2.5f && Mathf.Abs(target.pose.x - r.x) < 2.6f)
                    {
                        // Straight through, and it blows up a little way on.
                        if (target.Phased) { r.target = -1; r.age = SeekerLife - 0.2f; continue; }
                        Bang(ref r);
                        Blast(target, target.pose.x >= r.x ? 1 : -1);
                        continue;
                    }
                    if (gap < -12f) { Bang(ref r); continue; } // got past
                    if (gap < 40f) rate = 30f;
                    // Take the same road as the target at a fork.
                    Fork fork = r.lane == 0 ? track.ForkAt(r.s) : null;
                    if (fork != null && track.Wrap(r.s) < fork.Nose)
                    {
                        float s = track.Wrap(r.s), edge = fork.Offset(s) * fork.Side;
                        if (target.pose.lane == fork.Lane) { want = edge; rate = 45f; }
                        else if (target.pose.lane == 0 && track.Wrap(target.pose.progress) > fork.Nose) want = Mathf.Clamp(want, -7f, 7f);
                    }
                }
                r.x = Mathf.MoveTowards(r.x, want, rate * dt);
                var pose = new CarPose { lane = r.lane, progress = r.s, x = r.x };
                track.Shift(ref pose, track.LaneFor(r.lane, r.s, r.x));
                r.lane = pose.lane;
                r.s = pose.progress;
                track.Walls(r.lane, r.s, pose.x, out float left, out float right, out _, out _);
                r.x = Mathf.Clamp(pose.x, left + 0.5f, right - 0.5f);
            }
        }
    }
}
