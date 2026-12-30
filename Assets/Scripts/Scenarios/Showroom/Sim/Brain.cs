using UnityEngine;

namespace Showroom.Sim
{
    /// <summary>
    /// The bot, on either side. As furniture it makes for a door while the light is elsewhere, and stands still when it comes. As the guard
    /// it walks its rounds and only knows what it has seen and heard: something that moves in its light, steps, and things that stand odd.
    /// </summary>
    public sealed class Brain
    {
        readonly System.Random dice;
        readonly float skill;
        Maze maze;
        Store store;

        float yaw, pitch, think;

        // Furniture
        int door = -1;
        float rest, go, bolt, thrown, choose, stuck;
        float hide;
        Vector2 was, nook;

        // The guard
        Vector2 post, heard, seen;
        float stay, sweep, notice, sure, listen, doubt, press, flick;
        int wrong = -1;
        bool rounds, wary;

        /// <param name="skill">0 is easy, 1 is hard.</param>
        public Brain(float skill, int seed) { this.skill = Mathf.Clamp01(skill); dice = new System.Random(seed); doubt = Any(18f, 40f) * Of(1f, 2f); sweep = Any(0f, 6f); }

        float Any() => (float)dice.NextDouble();
        float Any(float a, float b) => a + (b - a) * Any();
        float Of(float easy, float hard) => Mathf.Lerp(easy, hard, skill);
        static Vector2 Way(float yaw) => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));
        static float Yaw(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
        /// <summary>Which way to push the stick to go this way while looking that way.</summary>
        static Vector2 Pushed(Vector2 way, float yaw) { var f = Way(yaw); return new Vector2(way.x * f.y - way.y * f.x, way.x * f.x + way.y * f.y); }

        public Stick Think(Match g, int who)
        {
            if (store != g.Store) { store = g.Store; maze = new Maze(store, who == g.Guards ? Rules.Wide : g.Wide); yaw = who == g.Guards ? g.Look : g.Yaw; was = g.At; }
            return Stick.Unpack((who == g.Guards ? Watch(g) : Hide(g)).Pack());
        }

        // ---------------------------------------------------------------- furniture

        static Vector2 Mat(Store s, int door) => s.Doors[door].At + s.Doors[door].In * 0.45f;

        Stick Hide(Match g)
        {
            const float dt = Rules.Frame;
            var s = new Stick { Yaw = yaw, Pitch = 5f };
            if (g.Lights || g.Over) return s;
            var off = g.Guard - g.At;
            float far = off.magnitude;

            // Which door: the one that is nearer to them than to the guard. They don't change their mind all the time
            if ((choose -= dt) <= 0f || door < 0)
            {
                choose = Any(3f, 6f);
                int best = 0;
                float least = 1e9f;
                for (int i = 0; i < 2; i++)
                {
                    maze.Lead(Mat(store, i));
                    float guard = (Mat(store, i) - g.Guard).magnitude, score = maze.Far(g.At) - g.Open[i] * 1.5f - Of(0.4f, 1.1f) * Mathf.Min(guard, 14f) - (i == door ? 3f : 0f) + Any(0f, Of(6f, 2f));
                    if (score < least) { least = score; best = i; }
                }
                door = best;
            }
            // Whoever stands at a door when the light comes is found. Back among the others, while they can still make it
            bool comes = far < Of(7f, 13f) && Vector2.Dot(Way(g.Look), -off) > far * 0.5f && g.Pace > 1f;
            if (hide > 0f) hide -= dt;
            else if (comes && (Mat(store, door) - g.At).magnitude < 3f && g.Open[door] < Rules.Push - 1.4f && Any() < Of(0.015f, 0.5f)) { hide = Any(3f, 6f); nook = Nook(g); }
            maze.Lead(hide > 0f ? nook : Mat(store, door));
            if (hide > 0f && (nook - g.At).magnitude < 0.3f) rest = Mathf.Max(rest, 0.3f);

            // Is the light on them, or about to be?
            bool lit = g.Lit;
            float aim = Mathf.Abs(Mathf.DeltaAngle(g.Look, Yaw(-off))), near = Rules.Beam + Of(5f, 11f);
            bool clear = far < Rules.Reach && store.Clear(g.Torch, new Vector3(g.At.x, 0.9f, g.At.y));
            bool danger = lit || clear && g.Shines && aim < near || far < 2.2f && g.Shines && aim < 80f;
            if (danger) { rest = Mathf.Max(rest, Any(0.25f, Of(1.2f, 0.6f))); go = 0f; }
            else rest -= dt;

            // They come straight at them, with the light on them: run for it, or hope
            if (lit && far < Of(3.2f, 4.6f) && aim < 9f && g.Pace > 1.5f && bolt <= 0f && Any() < Of(0.012f, 0.002f)) bolt = Any(1.2f, 2.5f);
            float left = maze.Far(g.At);
            bool dash = hide > 0f && !lit && comes || hide <= 0f && left < Of(2.2f, 4.5f) && !lit && far > Of(9f, 6.5f) || g.Out > 0.6f && far > 1.5f || g.Left < left / Rules.Creep + 6f || g.Pushes;
            bolt -= dt;

            bool goes = bolt > 0f || g.Pushes && !lit && far > Of(4f, 6f) && !danger || !danger && rest <= 0f;
            if (goes && !dash && bolt <= 0f && (go += dt) > Any(2.5f, 9f) + 1.5f) { go = 0f; rest = Any(0.3f, Of(1.6f, 0.9f)); } // and now for a moment as if nothing had happened
            if (goes)
            {
                var way = maze.Way(g.At);
                if (hide <= 0f && g.AtDoor() == door) way = -store.Doors[door].In;
                if (bolt > 0f && far < 3f) way = (way - off / Mathf.Max(0.1f, far) * 0.9f).normalized;
                if ((stuck += dt) > 0.7f) { if ((g.At - was).magnitude < 0.12f && !g.Pushes && g.Up > 0.9f) way = Turn(way, Any() < 0.5f ? 80f : -80f); else { stuck = 0f; was = g.At; } if (stuck > 1.1f) { stuck = 0f; was = g.At; } }
                float to = Yaw(way);
                yaw += Mathf.Clamp(Mathf.DeltaAngle(yaw, to), -360f * dt, 360f * dt);
                s.Move = Pushed(way, yaw);
                s.Run = dash || bolt > 0f;
            }
            else stuck = 0f;

            // A cushion, to where they aren't: when the guard is near, or at the door
            if (g.Cushions > 0 && !lit && (thrown -= dt) <= 0f && far < 11f && (far < 6f || (Mat(store, door) - g.Guard).magnitude < 7f) && Any() < Of(0.004f, 0.012f))
            {
                var away = maze.Way(g.At);
                if (Mathf.Abs(Mathf.DeltaAngle(yaw, Yaw(-away))) < 75f || rest > 0.2f)
                {
                    yaw = Yaw(away) + 180f + Any(-60f, 60f);
                    s.Do = true;
                    thrown = Any(10f, 20f);
                }
            }
            yaw = Mathf.Repeat(yaw + 180f, 360f) - 180f;
            s.Yaw = yaw;
            return s;
        }

        /// <summary>A spot next to something of their kind, or next to anything, that is near.</summary>
        Vector2 Nook(Match g)
        {
            var best = g.At;
            float least = 1e9f;
            foreach (var p in store.Pieces)
            {
                float d = (p.At - g.At).magnitude + (p.Kind == store.Is ? 0f : 2.5f) + Any(0f, 1.5f);
                if (d > least || d > 9f) continue;
                for (int i = 0; i < 6; i++)
                {
                    var at = p.At + Way(p.Yaw + i * 60f + 90f) * (Store.Size(p.Kind).x + g.Wide + 0.35f);
                    if (!maze.Free(at) || Vector2.Dot(at - g.Guard, g.At - g.Guard) < 0f) continue;
                    least = d; best = at;
                    break;
                }
            }
            return best;
        }

        static Vector2 Turn(Vector2 v, float degrees) => Way(Yaw(v) + degrees);

        // ---------------------------------------------------------------- the guard

        /// <summary>How odd it is that something stands here: from 0, one of many, to 1, and more at a door.</summary>
        static float Odd(Match g)
        {
            float near = 9f;
            foreach (var p in g.Store.Pieces) near = Mathf.Min(near, (p.At - g.At).magnitude);
            foreach (var d in g.Store.Doors) if ((d.At - g.At).magnitude < 2f) return 2.2f; // nothing is for sale there
            return Mathf.Clamp01((near - 0.8f) / 1f);
        }

        Stick Watch(Match g)
        {
            const float dt = Rules.Frame;
            var s = new Stick { Yaw = yaw, Pitch = pitch };
            if (g.Over) return s;
            var off = g.At - g.Guard;
            float far = off.magnitude, to = yaw;
            Vector2 way = Vector2.zero;
            bool run = false;

            // What they see
            bool lit = g.Lit;
            if (lit)
            {
                bool moves = g.Up > 0.15f;
                float quick = moves ? Of(2.4f, 2.7f) * (g.Speed > 2f ? 1.6f : 1f) / (1f + far / 9f) : (g.At - store.Start).magnitude > 0.8f ? Odd(g) * Of(0.35f, 0.33f) / (1f + far / 6f) : 0f;
                notice = Mathf.Min(1.2f, notice + quick * dt);
                if (notice >= 1f) { sure = Of(2.6f, 3.2f); seen = g.At; }
                else if (sure > 0f) seen = g.At;
            }
            else notice = Mathf.Max(0f, notice - dt * Of(0.1f, 0.06f));
            if (sure > 0f && !lit) sure -= dt;

            // And hear
            if ((listen -= dt) <= 0f)
            {
                listen = 0.3f;
                float loud = g.Speed > 2f ? Of(6f, 9f) : g.Speed > 0.5f ? Of(1.2f, 2.4f) : 0f;
                if (g.Pushes) loud = 40f;
                if (far < loud && Any() < (g.Pushes ? Of(0.3f, 0.26f) : Of(0.25f, 0.6f))) Hear(g.At + new Vector2(Any(-1.5f, 1.5f), Any(-1.5f, 1.5f)) * (0.3f + far * 0.12f), true);
            }
            foreach (var e in g.Events) if (e.Kind == Ev.Thump && (e.At - g.Guard).magnitude < 15f && Any() < Of(0.95f, 0.6f)) Hear(e.At, false);

            if (sure > 0f)
            {
                // After them
                var there = seen - g.Guard;
                maze.Lead(seen);
                to = Yaw(there);
                run = there.magnitude > 3f;
                way = there.magnitude > (lit ? 2.6f : 0.8f) ? maze.Way(g.Guard) : Vector2.zero;
                if (!lit && there.magnitude < 1f) sure = Mathf.Min(sure, 0.3f);
                if (g.Before() == -1) press += dt; else press = 0f;
                if (press > Of(0.35f, 0.15f)) { s.Do = true; press = -0.6f; }
            }
            else if (g.Lights)
            {
                // Once round while the lights are on
                sweep += dt;
                to = yaw + 60f * dt;
                way = Way(yaw) * 0.6f;
            }
            else if (rounds)
            {
                // To the charger, and there until it's full
                var at = Charger(g);
                maze.Lead(at);
                float left = (at - g.Guard).magnitude;
                way = left > Rules.Plug * 0.8f ? maze.Way(g.Guard) : Vector2.zero;
                run = left > 3f;
                to = way != Vector2.zero ? Yaw(way) : Yaw(-at) + Mathf.Sin(sweep += dt) * 70f;
                if (g.Battery > 0.97f) rounds = false;
            }
            else
            {
                if (g.Battery < Of(0.12f, 0.3f)) rounds = true;
                // Now and then they are sure that it is that one
                if ((doubt -= dt) <= 0f && g.Wrong < Rules.Mistakes - 1)
                {
                    int one = -1;
                    float least = 7f;
                    for (int i = 0; i < store.Pieces.Count; i++)
                    {
                        float d = (store.Pieces[i].At - g.Guard).magnitude + Any(0f, 2f);
                        if (store.Pieces[i].Kind == store.Is && !g.Checked[i] && d < least) { least = d; one = i; }
                    }
                    if (one >= 0) wrong = one;
                    doubt = Any(25f, 50f) * Of(0.8f, 2.5f);
                }
                if (wrong >= 0)
                {
                    var there = store.Pieces[wrong].At - g.Guard;
                    maze.Lead(store.Pieces[wrong].At);
                    to = Yaw(there);
                    way = there.magnitude > 1.9f ? maze.Way(g.Guard) : Vector2.zero;
                    if (g.Before() == wrong && there.magnitude < 3f && (press += dt) > 0.7f) { s.Do = true; press = 0f; wrong = -1; }
                    if ((flick += dt) > 6f) { wrong = -1; flick = 0f; }
                }
                else
                {
                    flick = 0f;
                    // From one crossing to the next, the doors most of all
                    if (stay <= 0f && (post - g.Guard).magnitude < 0.6f || post == Vector2.zero) { if (post != Vector2.zero) stay = Any(1f, Of(3f, 2.2f)); Next(g); }
                    if (stay > 0f) { stay -= dt; to = yaw + (sweep > 0f ? 1f : -1f) * Of(88f, 105f) * dt; if (stay <= 0f) sweep = Any() < 0.5f ? 1f : -1f; }
                    else
                    {
                        maze.Lead(post);
                        way = maze.Way(g.Guard);
                        run = wary;
                        to = Yaw(way) + Mathf.Sin(g.Time * Of(1.4f, 1.7f)) * (wary ? 15f : 48f);
                    }
                }
            }

            // A person's head doesn't turn at once
            float fast = Of(300f, 420f) * dt;
            yaw += Mathf.Clamp(Mathf.DeltaAngle(yaw, to) * Mathf.Min(1f, dt * 9f), -fast, fast);
            yaw = Mathf.Repeat(yaw + 180f, 360f) - 180f;
            float low = sure > 0f ? Mathf.Atan2(store == null ? 0f : Store.Size(store.Is).y * 0.5f - Rules.Eye, Mathf.Max(0.8f, (seen - g.Guard).magnitude)) * Mathf.Rad2Deg
                : wrong >= 0 ? Mathf.Atan2(store.Pieces[wrong].Box.High * 0.5f - Rules.Eye, Mathf.Max(0.8f, (store.Pieces[wrong].At - g.Guard).magnitude)) * Mathf.Rad2Deg : -7f;
            pitch = Mathf.Lerp(pitch, low, 1f - Mathf.Exp(-8f * dt));
            s.Yaw = yaw; s.Pitch = pitch;
            if (way != Vector2.zero) s.Move = Pushed(way, yaw) * Mathf.Min(1f, way.magnitude);
            s.Run = run;
            // On again if it is off
            if (!g.Switch && g.Battery > 0f && g.Out <= 0f && !g.Plugged && !g.Lights && (think -= dt) <= 0f) { s.Torch = true; think = 0.5f; }
            return s;
        }

        void Hear(Vector2 at, bool steps)
        {
            if (sure > 0f) return;
            post = store.Out(at, Rules.Wide);
            stay = 0f; wary = true; wrong = -1;
        }

        void Next(Match g)
        {
            wary = false;
            for (int n = 0; n < 6; n++)
            {
                float r = Any();
                Vector2 to = r < 0.3f ? store.Doors[dice.Next(2)].At : new Vector2(dice.Next(2) * 7.6f - 3.8f, dice.Next(2) * 6.4f - 3.2f);
                if (r < 0.3f) to += store.Doors[to.y > 0f ? 0 : 1].In * 2.5f;
                if ((to - g.Guard).magnitude < 2f) continue;
                post = to;
                return;
            }
        }

        Vector2 Charger(Match g) { var a = Store.Chargers[0]; var b = Store.Chargers[1]; return (a - g.Guard).sqrMagnitude < (b - g.Guard).sqrMagnitude ? a : b; }
    }
}
