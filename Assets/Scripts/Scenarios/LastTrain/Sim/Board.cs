using System;

namespace Train.Sim
{
    /// <summary>
    /// Everything that counts: hearts, bullets and where the two stand. Play() is the whole of the rules for one move of each,
    /// and the bot uses the same one to think ahead.
    /// </summary>
    public struct Board
    {
        public int Hearts0, Hearts1;
        public bool Loaded0, Loaded1;
        /// <summary>Where they stand, in half steps from the back of the carriage. Player 1 is always the one further back.</summary>
        public int At0, At1;
        /// <summary>The most steps between them here.</summary>
        public int Room;
        /// <summary>The side of the roof they are on: -1 is their own left, 1 their right. Only for the picture.</summary>
        public int Side0, Side1;

        public static Board Fresh => new Board { Hearts0 = Rules.Hearts, Hearts1 = Rules.Hearts, Loaded0 = true, Loaded1 = true, Side0 = 1, Side1 = 1 }.On(0);

        /// <summary>Both at their own end of a carriage.</summary>
        public Board On(int carriage)
        {
            var b = this;
            b.Room = Rules.Room(carriage);
            b.At0 = 0; b.At1 = b.Room * 2;
            return b;
        }

        /// <summary>Between them, in half steps. 2 is as close as they get.</summary>
        public int Gap => At1 - At0;
        /// <summary>Whether a step ends close enough to kick.</summary>
        public bool InReach => Gap <= 4;
        public bool Over => Hearts0 <= 0 || Hearts1 <= 0;

        public int Hearts(int who) => who == 0 ? Hearts0 : Hearts1;
        public bool Loaded(int who) => who == 0 ? Loaded0 : Loaded1;
        public int At(int who) => who == 0 ? At0 : At1;
        public int Side(int who) => who == 0 ? Side0 : Side1;

        /// <summary>
        /// One move of each, at the same time. Shoot beats kick, kick beats duck, duck beats shoot, and a switch gets out of the way
        /// of both. A tunnel knocks down whoever isn't ducking or sliding feet first.
        /// </summary>
        public Beat Play(Move a, Move b, bool tunnel)
        {
            var beat = new Beat { Move0 = a, Move1 = b, Tunnel = tunnel, Before = this };

            // Shots go off first, and stop whoever comes running.
            bool fire0 = a == Move.Shoot && Loaded0, fire1 = b == Move.Shoot && Loaded1;
            if (fire0) Loaded0 = false;
            if (fire1) Loaded1 = false;
            beat.Fired0 = fire0; beat.Fired1 = fire1;
            beat.Met = fire0 && fire1; // two bullets in one line
            if (fire0 && !fire1 && b != Move.Duck && b != Move.Switch) beat.Hurt1 = Hurt.Shot;
            if (fire1 && !fire0 && a != Move.Duck && a != Move.Switch) beat.Hurt0 = Hurt.Shot;
            if (a == Move.Duck) Loaded0 = true;
            if (b == Move.Duck) Loaded1 = true;
            if (a == Move.Switch) Side0 = -Side0;
            if (b == Move.Switch) Side1 = -Side1;

            // Then the steps, and the kick at the end of them.
            bool step0 = a == Move.Kick && beat.Hurt0 == Hurt.None, step1 = b == Move.Kick && beat.Hurt1 == Hurt.None;
            int room = Gap - 2, go0 = step0 ? Math.Min(2, step1 ? room / 2 : room) : 0, go1 = step1 ? Math.Min(2, step0 ? room - go0 : room) : 0;
            At0 += go0; At1 -= go1;
            beat.Met0 = At0; beat.Met1 = At1;
            if (Gap <= 2)
            {
                if (step0 && step1) { beat.Clash = true; Apart(1); }
                else if (step0 && b != Move.Switch) { if (beat.Hurt1 == Hurt.None) beat.Hurt1 = Hurt.Kicked; Apart(2); }
                else if (step1 && a != Move.Switch) { if (beat.Hurt0 == Hurt.None) beat.Hurt0 = Hurt.Kicked; Apart(0); }
            }

            // And the tunnel. Two who ran into each other are back on their feet by then.
            if (tunnel)
            {
                if (beat.Hurt0 == Hurt.None && (beat.Clash || a != Move.Duck && a != Move.Kick)) beat.Hurt0 = Hurt.Struck;
                if (beat.Hurt1 == Hurt.None && (beat.Clash || b != Move.Duck && b != Move.Kick)) beat.Hurt1 = Hurt.Struck;
            }

            // Nobody takes the last heart of the other with them: then both hang on.
            if (beat.Hurt0 != Hurt.None && beat.Hurt1 != Hurt.None && Hearts0 == 1 && Hearts1 == 1) beat.Spared = true;
            else
            {
                if (beat.Hurt0 != Hurt.None) Hearts0--;
                if (beat.Hurt1 != Hurt.None) Hearts1--;
            }
            beat.After = this;
            return beat;
        }

        /// <summary>Knocks them apart. who: 0 or 2 for the one who flies, 1 for both. If there's no room behind them, the other goes back the rest.</summary>
        void Apart(int who)
        {
            int far = Math.Min(Rules.Knock * 2, Room * 2 - Gap), back0 = who == 0 ? far : who == 1 ? far / 2 : 0;
            back0 = Math.Min(back0, At0);
            int back1 = Math.Min(far - back0, Room * 2 - At1);
            back0 = Math.Min(far - back1, At0);
            At0 -= back0; At1 += back1;
        }
    }

    /// <summary>One move of each, and what came of it. The picture is drawn from these.</summary>
    public struct Beat
    {
        public Move Move0, Move1;
        public Hurt Hurt0, Hurt1;
        /// <summary>Whether a shot really went off.</summary>
        public bool Fired0, Fired1;
        /// <summary>Two bullets hit each other. Two kicks met. Both would have been out, so neither is.</summary>
        public bool Met, Clash, Spared;
        public bool Tunnel;
        /// <summary>Where the steps ended, before anybody was sent flying.</summary>
        public int Met0, Met1;
        public Board Before, After;

        public Move Move(int who) => who == 0 ? Move0 : Move1;
        public Hurt Hurt(int who) => who == 0 ? Hurt0 : Hurt1;
        public bool Fired(int who) => who == 0 ? Fired0 : Fired1;
        public int Reached(int who) => who == 0 ? Met0 : Met1;

        /// <summary>How far into the move somebody gets hurt.</summary>
        public static float When(Hurt h) => h == Sim.Hurt.Shot ? Rules.ShotAt : h == Sim.Hurt.Kicked ? Rules.KickAt : Rules.TunnelAt;
    }
}
