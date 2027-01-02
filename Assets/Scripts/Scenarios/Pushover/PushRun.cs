using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Push.Sim;
using UnityEngine;

namespace Push
{
    /// <summary>
    /// Plays the game on another thread. Five hundred coins that lie on each other are too much to ask between two pictures, so each
    /// picture is drawn while the next steps are being worked out, and shows what is between the last two that are done.
    /// </summary>
    public sealed class PushRun
    {
        const int Most = 5; // steps at once; after that the game goes slower rather than ever further behind

        readonly Game game;
        readonly Brain brain;
        Scene last = new Scene(), now = new Scene(), one = new Scene(), two = new Scene();
        Task work;
        int doing, done;
        float clock;

        /// <summary>What happened, oldest first. Whoever reads it empties it.</summary>
        public readonly List<Sim.Event> Events = new List<Sim.Event>();
        /// <summary>The newest there is. Not to be written to.</summary>
        public Scene Now => now;

        /// <summary>brain: plays the other end, or null.</summary>
        public PushRun(int seed, Brain brain)
        {
            this.brain = brain;
            game = new Game(seed);
            now.Take(game); last.Take(game);
        }

        /// <summary>
        /// Once every picture: takes over what is done, and starts on what the next one will need. go: false as long as nobody may
        /// play yet. hands: asked once if there is anything to be done. shown: gets what there is to see right now.
        /// </summary>
        public void Tick(float dt, bool go, Func<int, Stick> hands, Scene shown)
        {
            Take();
            clock = Mathf.Min(clock + dt, done * Rules.Frame + 0.1f);
            float to = Mathf.Min(clock, done * Rules.Frame);
            shown.Glide(last, now, done == 0 ? 1f : Mathf.Clamp01(to / Rules.Frame - (done - 1)));
            int want = go ? Mathf.Clamp(Mathf.CeilToInt((clock + dt) / Rules.Frame - 0.01f) - done, 0, Most) : 0;
            if (!go) clock = done * Rules.Frame;
            if (want == 0) return;
            Stick a = hands(0), b = brain != null ? default : hands(1);
            doing = want;
            work = Task.Run(() =>
            {
                for (int k = 0; k < want; k++)
                {
                    game.Step(a, brain != null ? brain.Think(game, 1) : b);
                    if (k == want - 2) one.Take(game);
                    if (k == want - 1) two.Take(game);
                }
            });
        }

        void Take()
        {
            if (!Wait()) return;
            done += doing;
            var spare = last;
            if (doing > 1) { last = one; one = spare; } else last = now;
            var other = doing > 1 ? now : spare;
            now = two; two = other;
            doing = 0;
            Events.AddRange(game.Events);
            game.Events.Clear();
        }

        /// <summary>False if nothing was being done, or it went wrong.</summary>
        bool Wait()
        {
            var w = work;
            if (w == null) return false;
            work = null;
            try { w.Wait(); return true; }
            catch (Exception e) { Debug.LogException(e); doing = 0; game.Events.Clear(); return false; }
        }

        /// <summary>Nobody needs it any more: nothing may be left running.</summary>
        public void Stop() { Wait(); doing = 0; }
    }
}
