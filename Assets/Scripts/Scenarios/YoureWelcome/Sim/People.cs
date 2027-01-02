using UnityEngine;

namespace Cats.Sim
{
    // The owner: goes from chore to chore, comes when a cat calls, and is delighted with every single thing.
    public sealed partial class GiftSim
    {
        static Field[] ways; // to every chore; the garden never changes, so they're worked out once
        readonly Field toCat = new Field(Field.Big);
        int caller = -1;

        void StartOwner()
        {
            if (ways == null)
            {
                ways = new Field[Garden.Chores.Length];
                for (int i = 0; i < ways.Length; i++) ways[i] = new Field(Field.Big, Garden.Chores[i].At);
            }
            var o = Owner;
            o.Chore = 0; o.Mood = Mood.Chore;
            o.At = Garden.Chores[0].At; o.Yaw = Garden.Chores[0].Way;
            o.High = Garden.Ground(o.At, 1f, 0f);
            o.Left = Rules.ChoreTime * 0.7f;
        }

        void Call(int who)
        {
            caller = who;
            Owner.Cat = who;
            Owner.Left = Rules.CallTime; Owner.Measured = 0f;
            if (Owner.Mood != Mood.Admire) Feel(Mood.Called);
            Tell(Happening.Called, Owner.At, Owner.High, who);
        }

        void Feel(Mood mood) { Owner.Mood = mood; Owner.Since = 0f; }

        void Thank(int who, Kind what)
        {
            if (caller == who) caller = -1;
            Owner.Cat = who; Owner.Last = what; Owner.Thanked++;
            Feel(Mood.Admire);
        }

        void NextChore()
        {
            int next = Pick(ways.Length - 1);
            if (next >= Owner.Chore) next++;
            Owner.Chore = next;
            Owner.Cat = -1;
            Feel(Mood.Walk);
        }

        void StepOwner(float dt)
        {
            var o = Owner;
            o.Since += dt;
            var walk = Vector2.zero;
            float fast = Rules.OwnerWalk, face = o.Yaw;
            var there = Garden.Chores[o.Chore];
            switch (o.Mood)
            {
                case Mood.Walk:
                    if ((there.At - o.At).sqrMagnitude < 0.12f) { Feel(Mood.Chore); o.Left = Rules.ChoreTime + Roll(0f, Rules.ChoreMore); break; }
                    walk = ways[o.Chore].Way(o.At);
                    if (walk == Vector2.zero) walk = (there.At - o.At).normalized;
                    break;
                case Mood.Chore:
                    face = there.Way;
                    o.Left -= dt;
                    if (o.Left <= 0f) NextChore();
                    break;
                case Mood.Called:
                    var c = Cats[caller < 0 ? 0 : caller];
                    o.Left -= dt; o.Measured -= dt;
                    var gap = c.At - o.At;
                    if (caller < 0 || o.Left <= 0f) { Feel(Mood.Walk); break; }
                    if (gap.magnitude < Rules.CallStop) { Feel(Mood.Listen); break; }
                    if (o.Measured <= 0f) { o.Measured = 0.4f; toCat.Measure(c.At); }
                    walk = toCat.Way(o.At);
                    if (walk == Vector2.zero && gap.magnitude < 1.6f) { Feel(Mood.Listen); break; } // as near as they can get
                    fast = Rules.OwnerHurry;
                    break;
                case Mood.Listen:
                    face = Garden.Bearing(Cats[Mathf.Max(0, o.Cat)].At - o.At);
                    if (o.Since > 3.2f && !Over) { caller = -1; NextChore(); }
                    break;
                case Mood.Admire:
                    face = Garden.Bearing(Cats[Mathf.Max(0, o.Cat)].At - o.At);
                    if (o.Since < Rules.AdmireTime) break;
                    if (caller >= 0) { o.Cat = caller; Feel(Mood.Called); }
                    else if ((there.At - o.At).sqrMagnitude < 0.3f && o.Left > 0f) Feel(Mood.Chore);
                    else Feel(Mood.Walk);
                    break;
            }
            // Watch the cat, don't walk over it.
            if (walk != Vector2.zero) foreach (var c in Cats)
            {
                var gap = c.At - o.At;
                if (gap.sqrMagnitude < 0.36f && Vector2.Dot(gap, walk) > 0f && c.High < o.High + 1f) fast *= 0.35f;
            }
            o.Going = Vector2.MoveTowards(o.Going, walk * fast, 5f * dt);
            var to = o.At + o.Going * dt;
            Garden.Settle(ref to, Rules.OwnerRadius - 0.03f, o.High + 0.2f, o.High + 1.6f);
            o.At = to;
            o.High = Garden.Ground(o.At, o.High, 0.2f);
            if (o.Going.sqrMagnitude > 0.05f && walk != Vector2.zero) face = Garden.Bearing(o.Going);
            o.Yaw = Mathf.MoveTowardsAngle(o.Yaw, face, 260f * dt);
        }
    }
}
