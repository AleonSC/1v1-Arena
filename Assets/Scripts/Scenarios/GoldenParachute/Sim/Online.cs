using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Chute.Sim
{
    /// <summary>
    /// Everything it takes to draw and hear the fall at one moment, copied out of a ChuteSim: the host's, or the joiner's own.
    /// </summary>
    public sealed class ChuteState
    {
        public float PhaseTime;
        public int Seed, Winner = -1;
        public Phase Phase;
        public readonly Diver[] Divers = { new Diver(), new Diver() };
        public int Holder = -1, Buckles, Grabber = -1;
        public float Fasten, PackSpin, Tug, TugLeft, TugTurn;
        public bool Even;
        public Vector3 Pack;
        public readonly float[] SincePull = { 9f, 9f };
        public readonly List<Thing> Things = new List<Thing>();
        /// <summary>The latest things that happened: number n is at [n % ChuteSim.Kept].</summary>
        public readonly Moment[] Moments = new Moment[ChuteSim.Kept];
        public int MomentCount;

        readonly Stack<Thing> spare = new Stack<Thing>();

        /// <summary>What somebody keeps their eyes on.</summary>
        public Vector3 Focus(int who) => Holder == who ? Divers[1 - who].At : Pack;
        public bool Falling => Phase == Phase.Fall;

        public void Take(ChuteSim s)
        {
            PhaseTime = s.PhaseTime; Seed = s.Seed; Winner = s.Winner; Phase = s.Phase;
            for (int i = 0; i < 2; i++) { Copy(s.Divers[i], Divers[i]); SincePull[i] = s.SincePull[i]; }
            Holder = s.Holder; Buckles = s.Buckles; Grabber = s.Grabber; Fasten = s.Fasten; PackSpin = s.PackSpin; Tug = s.Tug; TugLeft = s.TugLeft; TugTurn = s.TugTurn; Even = s.Even; Pack = s.Pack;
            Room(s.Things.Count);
            for (int i = 0; i < Things.Count; i++) Copy(s.Things[i], Things[i]);
            MomentCount = s.Moments.Count;
            for (int n = Mathf.Max(0, MomentCount - ChuteSim.Kept); n < MomentCount; n++) Moments[n % ChuteSim.Kept] = s.Moments[n];
        }

        void Room(int things)
        {
            while (Things.Count > things) { spare.Push(Things[Things.Count - 1]); Things.RemoveAt(Things.Count - 1); }
            while (Things.Count < things) Things.Add(spare.Count > 0 ? spare.Pop() : new Thing());
        }

        static void Copy(Thing a, Thing b) { b.Id = a.Id; b.Kind = a.Kind; b.At = a.At; b.Going = a.Going; b.Turn = a.Turn; b.Met = a.Met; }

        static void Copy(Diver a, Diver b)
        {
            b.At = a.At; b.Going = a.Going; b.Yaw = a.Yaw; b.Dive = a.Dive; b.Now = a.Now; b.Since = a.Since; b.Left = a.Left; b.LungeWait = a.LungeWait; b.RollWait = a.RollWait;
            b.Safe = a.Safe; b.Butter = a.Butter; b.Held = a.Held; b.Lean = a.Lean;
        }

        /// <summary>The moment `t` of the way from a to b.</summary>
        public void Blend(ChuteState a, ChuteState b, float t)
        {
            if (t >= 1f || a == b) a = b;
            Seed = b.Seed; Winner = a.Winner; Phase = a.Phase; Holder = a.Holder; Buckles = a.Buckles; Grabber = a.Grabber; Even = a.Even; Fasten = a.Fasten; TugLeft = a.TugLeft;
            PhaseTime = a.Phase == b.Phase ? Mathf.Lerp(a.PhaseTime, b.PhaseTime, t) : a.PhaseTime;
            PackSpin = Mathf.Lerp(a.PackSpin, b.PackSpin, t); Tug = Mathf.Lerp(a.Tug, b.Tug, t);
            TugTurn = Mathf.LerpAngle(a.TugTurn, b.TugTurn, t);
            Pack = Vector3.Lerp(a.Pack, b.Pack, t);
            for (int i = 0; i < 2; i++)
            {
                Diver d = Divers[i], p = a.Divers[i], q = b.Divers[i];
                Copy(p, d);
                SincePull[i] = a.SincePull[i];
                if (a == b) continue;
                d.At = Vector3.Lerp(p.At, q.At, t); d.Going = Vector3.Lerp(p.Going, q.Going, t); d.Yaw = Mathf.LerpAngle(p.Yaw, q.Yaw, t);
                d.Dive = Mathf.Lerp(p.Dive, q.Dive, t); d.Lean = Vector2.Lerp(p.Lean, q.Lean, t);
                if (p.Now == q.Now && q.Since >= p.Since) d.Since = Mathf.Lerp(p.Since, q.Since, t);
            }
            Room(a.Things.Count);
            for (int i = 0; i < Things.Count; i++)
            {
                Copy(a.Things[i], Things[i]);
                if (a == b) continue;
                // Nearly always in the same place in both.
                Thing to = i < b.Things.Count && b.Things[i].Id == Things[i].Id ? b.Things[i] : null;
                for (int n = 0; to == null && n < b.Things.Count; n++) if (b.Things[n].Id == Things[i].Id) to = b.Things[n];
                if (to != null) Things[i].At = Vector3.Lerp(Things[i].At, to.At, t);
            }
            b.Moments.CopyTo(Moments, 0);
            MomentCount = b.MomentCount;
        }
    }

    /// <summary>
    /// The game on the joiner's machine, a little ahead of the host's: see Foresight. So their dives, lunges and tugs count in the very
    /// step they made them in, however far away the host is. The other one falls on as they were steered last, until the host knows
    /// better. Who gets the parachute out of a struggle, and who has won, is up to the host (ChuteSim.Led).
    /// </summary>
    public sealed class ChuteFollower : Follower<ChuteSim, Moment>
    {
        public const float Dt = 1f / 60f;
        const int Mine = 1;

        public ChuteFollower(bool watching = false) : base(Dt, Pad.Taps, ChuteSim.Kept, false, watching) { }

        protected override ChuteSim New(int id, int about) => new ChuteSim(id) { Led = true };

        /// <summary>Did they roll before anybody had hold of them, as far as they could see?</summary>
        protected override long Press(long input)
        {
            var pad = Pad.Unpack(input);
            var me = Sim.Divers[Mine];
            pad.InTime = pad.Grab && Sim.Holder == Mine && Sim.Grabber < 0 && me.Able && me.RollWait <= 0f;
            return pad.Pack();
        }

        protected override void Step(ChuteSim sim, long mine) => sim.Step(sim.Divers[0].Pushed.Still, Watching ? sim.Divers[1].Pushed.Still : Pad.Unpack(mine), Dt);

        protected override bool Same(in Moment a, in Moment b) => a.Kind == b.Kind && a.Who == b.Who && a.What == b.What;

        /// <summary>What they do themselves, and what they fall into. What the two of them do to each other, only the host knows.</summary>
        protected override bool Foreseen(in Moment m)
        {
            switch (m.Kind)
            {
                case Happening.Lunged: case Happening.Rolled: case Happening.Tugged: case Happening.Hit: case Happening.Bounced: case Happening.Close: return m.Who == Mine;
                default: return false;
            }
        }
    }

    /// <summary>What the joiner's machine draws of that. Whatever the host's word puts elsewhere gets there in a moment, not at once.</summary>
    public sealed class ChuteScreen : IPicture<ChuteSim>
    {
        const float Far = 12f; // from here on it does jump

        readonly ChuteState before = new ChuteState(), after = new ChuteState();
        public readonly ChuteState Now = new ChuteState();
        readonly Slip[] slips = new Slip[3]; // both of them, and the parachute
        readonly float[] turned = new float[2], yaw = new float[2];

        static Vector3 At(ChuteSim s, int i) => i < 2 ? s.Divers[i].At : s.Pack;
        static Vector3 At(ChuteSim a, ChuteSim b, float t, int i) => Vector3.Lerp(At(a, i), At(b, i), t);
        static float Yaw(ChuteSim a, ChuteSim b, float t, int i) => Mathf.LerpAngle(a.Divers[i].Yaw, b.Divers[i].Yaw, t);

        public void Mark(ChuteSim a, ChuteSim b, float t)
        {
            for (int i = 0; i < 3; i++) slips[i].Mark(At(a, b, t, i));
            for (int i = 0; i < 2; i++) yaw[i] = Yaw(a, b, t, i) + turned[i];
        }

        public void Settle(ChuteSim a, ChuteSim b, float t)
        {
            for (int i = 0; i < 3; i++) slips[i].Settle(At(a, b, t, i), Far);
            for (int i = 0; i < 2; i++) turned[i] = Mathf.DeltaAngle(Yaw(a, b, t, i), yaw[i]);
        }

        public void Fade(float left)
        {
            for (int i = 0; i < 3; i++) slips[i].Fade(left);
            for (int i = 0; i < 2; i++) turned[i] *= left;
        }

        public ChuteState Show(ChuteFollower f)
        {
            before.Take(f.Before); after.Take(f.Sim);
            Now.Blend(before, after, f.Blend);
            for (int i = 0; i < 2; i++) { Now.Divers[i].At += slips[i].By; Now.Divers[i].Yaw += turned[i]; }
            Now.Pack += slips[2].By;
            // Each thing once, however often the game was run over it.
            Now.MomentCount = f.EventCount;
            f.Events.CopyTo(Now.Moments, 0);
            return Now;
        }
    }
}
