using UnityEngine;

namespace Fold.Sim
{
    /// <summary>
    /// The bot. It folds the way a player would, only in its head: it throws one plane after another out over the town, in the
    /// wind as it is forecast, and keeps the best. The better it is, the more it tries and the less its hand shakes. Once its plane
    /// is on its way, it asks itself now and then what a gust from each side would do to the rest of the flight.
    /// </summary>
    public sealed class Brain
    {
        /// <summary>How many steps of a flight it thinks of in each step of the game.</summary>
        const int Sight = 24;
        readonly Game game;
        readonly int me;
        readonly float skill;
        readonly System.Random random;
        Trial trial;
        Design tried, best;
        Toss with, how;
        float most = -1f, change, wait, off = -1f;
        int flights, left;
        Vector2 aim;
        // What it thinks of while its plane flies: from where, which gust it is at, and the best so far.
        static readonly Vector2[] pushes = { Vector2.zero, Vector2.left, Vector2.right, Vector2.up, Vector2.down };
        Plane here;
        int since, push = -1, pick;
        float lead, rest, plain, gain;

        public Brain(Game game, int me, float skill, int seed)
        {
            this.game = game; this.me = me; this.skill = Mathf.Clamp01(skill);
            random = new System.Random(seed);
            left = Mathf.RoundToInt(Mathf.Lerp(2f, 46f, this.skill));
            best = game.Seats[me].Design;
            change = Range(1.5f, 3f);
        }

        float Range(float from, float to) => from + (to - from) * (float)random.NextDouble();
        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);
        /// <summary>Mostly near 0, seldom further off than twice `wide`.</summary>
        float Off(float wide) => wide * Mathf.Sqrt(-2f * Mathf.Log(Mathf.Max(1e-4f, (float)random.NextDouble()))) * Mathf.Cos(Range(0f, 6.2832f));

        public Pad Think()
        {
            var pad = new Pad();
            ref var s = ref game.Seats[me];
            if (game.Phase == Phase.Fold)
            {
                if (s.Done) return pad;
                Try();
                change -= Rules.Dt;
                if (change > 0f) return pad;
                // One setting at a time, in the order they are in.
                for (int k = 0; k < Design.Knobs; k++)
                {
                    if (s.Design[k] == best[k]) continue;
                    if (s.Row != k) { pad.Row = k > s.Row ? 1 : -1; change = Range(0.12f, 0.3f); }
                    else { pad.Change = best[k] > s.Design[k] ? 1 : -1; change = Range(0.15f, 0.5f); }
                    return pad;
                }
                change = 0.5f;
                if (left <= 0 || game.Clock < 6f) pad.Act = game.Age > 8f;
                return pad;
            }
            if (game.Phase != Phase.Air) return pad;
            if (game.Thrown(me)) { pad.Blow = Blow(); return pad; }
            if (off < 0f) Plan();
            wait -= Rules.Dt;
            // Slows down as it comes near.
            Vector2 way = aim - new Vector2(s.Yaw, s.Pitch);
            pad.Push = new Vector2(Mathf.Clamp(way.x * 0.2f, -1f, 1f), Mathf.Clamp(way.y * 0.2f, -1f, 1f));
            pad.Hold = wait <= 0f && (!s.Winding || s.Held < off);
            return pad;
        }

        /// <summary>A bit of one more flight in its head.</summary>
        void Try()
        {
            if (left <= 0) return;
            if (trial == null)
            {
                tried = best;
                if (flights == 0 || flights % 3 == 0)
                {
                    // Something new: nobody who has folded a few planes before starts with no weight in the nose.
                    tried = new Design
                    {
                        Paper = random.Next(3), Wings = random.Next(9), Nose = Pick(4.6f, By(2.6f, 1.2f)), Flaps = Pick(3f, By(2.4f, 1.2f)),
                        Tilt = Pick(4f, By(2.4f, 0.8f)), Fins = random.Next(1, 4),
                    };
                    for (int k = 0; k < Design.Knobs; k++) tried[k] = tried[k];
                }
                else for (int n = 0; n < 2; n++) { int k = random.Next(Design.Knobs); tried[k] += random.Next(2) == 0 ? 1 : -1; }
                bool same = tried.Same(best) || flights % 3 == 2;
                with = same && flights > 0
                    ? new Toss { Yaw = how.Yaw + Off(9f), Pitch = how.Pitch + Off(5f), Power = Mathf.Clamp01(how.Power + Off(0.2f)) }
                    : new Toss { Yaw = Range(-32f, 32f), Pitch = Range(-6f, 14f), Power = Range(0.2f, 1f) };
                with.Yaw = Mathf.Clamp(with.Yaw, -44f, 44f); with.Pitch = Mathf.Clamp(with.Pitch, -20f, 30f);
                trial = new Trial(new Craft(tried), game.City, game.Wind, Game.Hand(me), with);
            }
            trial.Run(Mathf.RoundToInt(By(6f, 24f)));
            if (!trial.Done) return;
            flights++; left--;
            // The ring in the middle is luck, so it doesn't count on it.
            var score = Score.Of(trial.Plane, game.City);
            float worth = score.Total - (score.Ring ? score.Landing * 0.4f : 0f);
            if (worth > most) { most = worth; best = tried; how = with; }
            trial = null;
        }

        /// <summary>
        /// Flies the rest of the way in its head, a bit in every step: once as it is, then once with a gust to each side. It blows the
        /// best one, if that is worth it, at the moment it had in mind all along.
        /// </summary>
        Vector2 Blow()
        {
            if (push < 0)
            {
                trial = null;
                rest -= Rules.Dt;
                if (rest > 0f || !Game.Blowable(game.Planes[me]) || game.Seats[me].Breath.Now(game.Tick) < 1f) return Vector2.zero;
                here = game.Planes[me]; since = game.Tick; push = 0; pick = 0; lead = gain = 0f;
            }
            if (push < pushes.Length)
            {
                if (trial == null) trial = new Trial(game.Crafts[me], game.City, game.Wind, here, since, push == 0 ? Vector3.zero : Puff.Seen(pushes[push], here.Body), lead);
                trial.Run(Sight);
                if (!trial.Done) return Vector2.zero;
                var score = Score.Of(trial.Plane, game.City);
                float worth = score.Total - (score.Ring ? score.Landing * 0.25f : 0f);
                // The way that is left says how long it will take to think of the others.
                if (push == 0) { plain = worth; lead = 0.1f + trial.Steps * pushes.Length / Sight * Rules.Dt * 1.1f; }
                else if (worth - plain > gain) { gain = worth - plain; pick = push; }
                push++; trial = null;
                return Vector2.zero;
            }
            if ((game.Tick - since) * Rules.Dt < lead) return Vector2.zero;
            push = -1;
            rest = Range(0.1f, By(5f, 0.6f));
            // Someone who isn't good at it often blows the wrong way.
            if (random.NextDouble() < By(0.45f, 0f)) return pushes[random.Next(1, pushes.Length)];
            return gain > By(12f, 5f) ? pushes[pick] : Vector2.zero;
        }

        int Pick(float about, float wide) => Mathf.RoundToInt(about + Off(wide));

        void Plan()
        {
            aim = new Vector2(Mathf.Clamp(how.Yaw + Off(By(10f, 1.2f)), -Rules.AimWide, Rules.AimWide), Mathf.Clamp(how.Pitch + Off(By(7f, 1f)), -Rules.AimDown, Rules.AimUp));
            float power = most < 0f ? 0.5f : Mathf.Clamp(how.Power + Off(By(0.2f, 0.04f)), 0.03f, 0.995f);
            off = (1f - Mathf.Sqrt(1f - power)) * Rules.WindUp;
            wait = Rules.ThrowDeaf + Range(1.6f, 4.5f);
        }
    }
}
