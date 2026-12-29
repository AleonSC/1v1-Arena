using Foresight;
using UnityEngine;

namespace Racing.Sim
{
    /// <summary>
    /// Computer driver: picks a road and a racing line, avoids traffic, brakes only when it must, fights slides
    /// and, when it stands in for a player, collects and uses items.
    /// </summary>
    public sealed class Driver
    {
        public readonly float Skill;
        readonly float home, phase;
        readonly System.Random random;
        float line, stuck, backing, patience;
        bool boosting, sideLane, sliding;
        int lane;
        Fork chosen; // the fork that sideLane is about

        public Driver(int index, float skill, int seed)
        {
            Skill = skill;
            home = ((index * 37) % 7 - 3) * 0.9f;
            phase = index * 1.7f;
            random = new System.Random(seed * 31 + index);
        }

        public CarInput Drive(Race race, Car me, float dt)
        {
            if (me.Inside)
            {
                // Nothing to do in a wormhole but enjoy it. It comes out somewhere else, so start afresh there.
                lane = -1;
                chosen = null;
                boosting = sliding = false;
                stuck = backing = 0;
                return new CarInput { steer = Mathf.Sin(race.Time * 2.2f + phase) * 0.6f };
            }
            Track track = race.Track;
            float s = me.pose.progress, v = Mathf.Max(me.along, 15f), at = track.Wrap(s);
            if (me.pose.lane != lane) { lane = me.pose.lane; line = me.pose.x; }

            // Make up its mind well before the road splits.
            Fork fork = lane == 0 ? track.ForkAhead(at, 180f) : null;
            if (fork != null && fork != chosen)
            {
                chosen = fork;
                sideLane = at < fork.From - 60f && random.NextDouble() < 0.45; // out of a wormhole it can be too late for that
            }
            if (fork == null && lane == 0) chosen = null;
            bool leaving = fork != null && sideLane && at > fork.From;
            int road = leaving ? fork.Lane : lane;

            // Racing line: hug the inside of what is coming, otherwise drift around a home lane.
            float near = 0, sharpest = 0;
            for (int i = 0; i < 6; i++)
            {
                near += track.At(road, s + v * (0.10f + i * 0.09f)).curve / 6f;
                sharpest = Mathf.Max(sharpest, Mathf.Abs(track.At(road, s + v * (0.3f + i * 0.25f)).curve));
            }
            float room = track.HalfWidthOf(road) / Track.HalfWidth;
            float want = (Mathf.Clamp(near * 900f, -5.5f, 5.5f) + home + Mathf.Sin(race.Time * 0.4f + phase)) * room;
            float edge = track.HalfWidthOf(road) - (road == 0 ? 2.6f : 2f), middle = leaving ? fork.Offset(at + v * 0.15f) * fork.Side : 0;

            foreach (var pad in track.Pads)
                if (pad.lane == road && track.Wrap(pad.s - s) < v * 1.3f && Mathf.Abs(pad.x - (me.pose.x - middle)) < 5f) want = pad.x;
            bool player = me == race.Cars[0] || me == race.Cars[1];
            if (player && me.FreeSlot >= 0) want = NearestBox(race, me, road, middle, v * 1.2f, want);
            want += middle;
            // Heading for a side lane: be on that side of the road in time. Otherwise keep clear of the barrier.
            if (fork != null && !leaving && at > fork.From - 120f) want = sideLane ? 5f * fork.Side : Mathf.Clamp(want * fork.Side, -edge, 5f) * fork.Side;

            // Go round anyone ahead, and round mines.
            foreach (var other in race.Cars)
            {
                float gap = track.Gap(s, other.pose.progress);
                if (other == me || other.Inside || other.pose.lane != lane || gap < -5f || gap > 10f + v * 0.35f) continue;
                want = Round(want, me.pose.x, other.pose.x, 3f, middle, edge);
            }
            foreach (var mine in race.Items.Mines)
            {
                float gap = track.Gap(s, mine.s);
                if (mine.live && mine.lane == lane && gap > 0 && gap < v * 0.9f) want = Round(want, me.pose.x, mine.x, 2.8f, middle, edge);
            }
            line = Mathf.Lerp(line, Mathf.Clamp(want, middle - edge, middle + edge), 1 - Mathf.Exp((leaving ? -6f : -2.5f) * dt));

            // Knocked round: point back down the road, reversing off the wall if that is what it takes.
            stuck = me.Speed < 3f && race.Time > 2f && me.stall <= 0 ? stuck + dt : 0;
            if (stuck > 0.4f) { stuck = 0; backing = 0.9f; }
            if (Mathf.Abs(me.pose.yaw) > 1.2f || backing > 0) return Recover(track.HalfWidthOf(lane), me, dt);

            // Aim for the line, feeding forward the turn the road needs.
            float leads = leaving ? fork.Heading(at) : 0;
            float aim = leads + Mathf.Clamp((line - me.pose.x) / (v * 0.55f), -0.35f, 0.35f);
            float turn = track.At(road, s + v * 0.06f).curve * v * 0.55f + (aim - me.pose.yaw) * 5f - (me.yawRate - track.At(road, s).curve * v) * 0.25f;
            float safe = 1.2f / Mathf.Max(0.0001f, sharpest);
            // The way into a side lane can be sharper than it looks from the main road, and there is a barrier in the middle of it.
            bool turning = fork != null && sideLane && at > fork.From - 110f;
            if (turning)
            {
                float mouth = 0;
                for (float ahead = Mathf.Max(at, fork.From); ahead < fork.Nose; ahead += 10f) mouth = Mathf.Max(mouth, Mathf.Abs(track.At(fork.Lane, ahead).curve));
                safe = Mathf.Min(safe, Mathf.Sqrt(0.75f * Car.Grip(v) / Mathf.Max(0.0001f, mouth)));
            }
            boosting = sharpest < 0.0045f && !(turning && v > safe * 0.9f) && me.Slide < 0.2f && me.meter > (boosting ? 0.05f : 0.55f);
            float steering = Mathf.Clamp(turn * v / Car.Grip(v), -1, 1);
            sliding = player && Slides(track, me, road, v, leaving);
            // The car keeps to a bend by itself while it drifts, so all there is to steer is the line.
            if (sliding) steering = me.drifting ? Mathf.Clamp((line - me.pose.x) * 0.25f, -1, 1) : Mathf.Sign(track.At(road, s + v * 0.12f).curve);

            var input = new CarInput
            {
                steer = steering,
                drift = sliding,
                throttle = v > safe ? 0.2f : sliding ? 1 : 1 - 0.6f * me.rearSlide,
                brake = v > safe * 1.12f ? 0.6f : 0f,
                boost = boosting,
                phase = player && me.threat > 0.9f && me.shield <= 0 && me.recharge <= 0 && Reacts(dt),
            };
            if (player) UseItems(race, me, sharpest, dt, ref input);
            return input;
        }

        /// <summary>Whether to be drifting: from just before a bend that is worth it until the road straightens. The better the driver, the more bends that is.</summary>
        bool Slides(Track track, Car me, int road, float v, bool leaving)
        {
            float bend = track.At(road, me.pose.progress + v * 0.12f).curve;
            if (sliding) return me.drifting ? bend * me.driftSide > 0.0022f : Mathf.Abs(bend) > 0.004f && me.Slide < 0.3f;
            float worth = Mathf.Lerp(0.0064f, 0.0044f, (Skill - 0.95f) * 20f);
            bool lasts = track.At(road, me.pose.progress + v * 0.65f).curve * Mathf.Sign(bend) > 0.0035f;
            return Mathf.Abs(bend) > worth && lasts && v > 60f && me.Slide < 0.15f && !leaving && !me.airborne;
        }

        static float Round(float want, float mine, float theirs, float width, float middle, float edge)
        {
            if (Mathf.Abs(theirs - want) >= width) return want;
            float side = mine >= theirs ? 1 : -1;
            // No room on that side: take the other one.
            if (Mathf.Abs(theirs + side * width - middle) > edge + 0.8f) side = -side;
            return theirs + side * (width + 0.2f);
        }

        static float NearestBox(Race race, Car me, int road, float middle, float reach, float otherwise)
        {
            float best = float.MaxValue;
            foreach (var box in race.Items.Boxes)
            {
                float gap = race.Track.Gap(me.pose.progress, box.s);
                if (box.away > 0 || box.lane != road || gap < 2f || gap > reach) continue;
                float cost = Mathf.Abs(box.x + middle - me.pose.x);
                if (cost >= best) continue;
                best = cost;
                otherwise = box.x;
            }
            return otherwise;
        }

        /// <summary>
        /// Holds on to items until they are worth something, scrolling to the one that is. With every slot full it uses
        /// one after a while anyway, to make room.
        /// </summary>
        void UseItems(Race race, Car me, float sharpest, float dt, ref CarInput input)
        {
            if (me.FreeSlot >= 0) patience = 6f + 6f * (float)random.NextDouble();
            patience -= dt;
            Car rival = race.Cars[me == race.Cars[0] ? 1 : 0];
            float gap = rival.pose.progress - me.pose.progress;
            for (int i = 0; i < Items.Slots; i++)
            {
                Slot slot = me.slots[(me.chosen + i) % Items.Slots];
                if (!slot.Ready || !Worth(slot.item, me, gap, sharpest)) continue;
                if (!Reacts(dt)) return;
                if (i == 0) input.use = true;
                else input.scroll = i == 1 ? 1 : -1;
                return;
            }
            input.use = patience < 0 && me.slots[me.chosen].Ready && Reacts(dt);
        }

        /// <summary>Whether now is a good moment for it, with the rival this far ahead.</summary>
        static bool Worth(Item item, Car me, float gap, float sharpest)
        {
            switch (item)
            {
                case Item.Turbo: return me.turbo <= 0 && sharpest < 0.005f && me.Slide < 0.2f;
                case Item.Shield: return me.shield <= 0 && (me.threat > 0.6f || Mathf.Abs(gap) < 8f);
                case Item.Seeker: return gap > 15f && gap < 450f;
                case Item.Mine: return gap < -8f && gap > -90f;
                case Item.Wormhole: return gap > 25f;
                default: return me.threat > 0.7f || Mathf.Abs(gap) < 30f;
            }
        }

        /// <summary>Easier bots react less often.</summary>
        bool Reacts(float dt) => random.NextDouble() < dt * (Skill > 0.98f ? 4f : 1.2f);

        /// <summary>What it is up to. The dice are not included: online, what they decide is known once the host's word comes.</summary>
        public void Sync(Tape t, Track track)
        {
            t.Do(ref line); t.Do(ref stuck); t.Do(ref backing); t.Do(ref patience); t.Do(ref lane);
            t.Do(ref boosting); t.Do(ref sideLane); t.Do(ref sliding);
            int fork = chosen == null ? -1 : track.Forks.IndexOf(chosen);
            t.Do(ref fork);
            chosen = fork < 0 ? null : track.Forks[fork];
        }

        CarInput Recover(float half, Car me, float dt)
        {
            boosting = sliding = false;
            float yaw = me.pose.yaw, round = -Mathf.Sign(yaw);
            // Facing back up the road, turn away from the nearer wall, whichever way round that is.
            if (Mathf.Abs(yaw) > 2.5f && Mathf.Abs(me.pose.x) > 1.5f) round = Mathf.Sign(me.pose.x);
            // Still sliding: opposite lock, and let the tyres scrub the speed off.
            if (me.Speed > 22f) return new CarInput { steer = round, throttle = 0.3f };

            // Turning in the road: forwards until the nose is near a wall, then back until the tail is.
            float across = Mathf.Sin(yaw), reach = Car.HalfLength + 0.6f;
            float ahead = half - me.pose.x * Mathf.Sign(across) - Mathf.Abs(across) * reach;
            float behind = half + me.pose.x * Mathf.Sign(across) - Mathf.Abs(across) * reach;
            backing = backing > 0 ? backing - dt : ahead < 1.2f && Mathf.Abs(across) > 0.3f ? 1.2f : 0;
            if (backing > 0 && behind < 0.4f) backing = 0;
            if (backing > 0) return new CarInput { steer = -round, brake = 1 };
            return new CarInput { steer = round, throttle = me.Speed > 9f ? 0.1f : 0.6f };
        }
    }
}
