using UnityEngine;

namespace Sunder.Sim
{
    /// <summary>What a fighter is doing. Sent online as a number: only add to the end.</summary>
    public enum St
    {
        Fly, Dash, Rush, Strike, Smash, Guard, Step, Aim, Cast, Beam, Gather, Ascend, Unleash,
        Stagger, Flung, Down, Chase, Clash, Ko, Sense,
    }

    /// <summary>What just happened, for the eyes and ears. Sent online as a number: only add to the end.</summary>
    public enum Ev
    {
        Swing, Hit, BigHit, Block, Parry, Break, Rush, Dash, Step, Vanish, Appear, Counter, Bolt, BoltHit, Return, BeamStart, BeamHit, BeamEnd,
        Clash, ClashPush, ClashWon, Gather, Ready, Ascend, Ascended, Unleash, Erupt, Swirl, Burst, Crash, Splash, Column, Shell, Mirror, Tired, Ko, Smash, Recover, Revenge,
    }

    public struct Event { public Ev Kind; public int Who; public Vector3 At; }

    /// <summary>One of the two. Everything here is sent online, see Pass (and Duel.Pass for the stick).</summary>
    public sealed class Fighter
    {
        public Vector3 Pos, Vel, Face = Vector3.forward, Way = Vector3.forward;
        public St St;
        /// <summary>Frames in this state, and how long it lasts where that differs.</summary>
        public int F, Dur;
        public float Hp = Rules.Health, Shown = Rules.Health, Energy = 60f, Surge;
        public int Form, Combo, Held, Before, Next, NextLeft;
        /// <summary>How far a stick is pushed to the right and ahead. Nought: the buttons say where to.</summary>
        public Vector2 Stick;
        /// <summary>0 to 1: how far a smash or beam was wound up. Beam: how long it has grown.</summary>
        public float Charge, Beam;
        /// <summary>Met: the blow has landed. Quick: a smash that needs no winding up, or a blast that will be a beam. Combo: which light blow, which hand, or which Route.</summary>
        public bool Met, Quick;
        /// <summary>Hits taken in a row, for less and less damage; frames that nothing can touch it; frames that it can't counter again.</summary>
        public int Chain, Safe, Fumble, Burning, Shell = Rules.Shell, ShellIn, MirrorIn, MirrorOn, Rest;

        public bool Free => St == St.Fly || St == St.Dash || St == St.Guard || St == St.Gather || St == St.Sense;
        public bool Helpless => St == St.Stagger || St == St.Flung || St == St.Down || St == St.Ko;
        /// <summary>Gone from sight for a moment.</summary>
        public bool Hidden => St == St.Chase && F < Rules.ChaseHide;
        public Vector3 Heart => Pos + Vector3.up * Rules.Middle;

        public void Go(St to, int dur = 0) { St = to; F = 0; Dur = dur; Met = false; }

        /// <summary>Reads or writes all of it, in the same order.</summary>
        public void Pass(Tape t)
        {
            t.Do(ref Pos); t.Do(ref Vel); t.Do(ref Face); t.Do(ref Way);
            int st = (int)St; t.Do(ref st); St = (St)st;
            t.Do(ref F); t.Do(ref Dur); t.Do(ref Hp); t.Do(ref Shown); t.Do(ref Energy); t.Do(ref Surge);
            t.Do(ref Form); t.Do(ref Combo); t.Do(ref Held); t.Do(ref Before); t.Do(ref Next); t.Do(ref NextLeft);
            t.Do(ref Charge); t.Do(ref Beam); t.Do(ref Met); t.Do(ref Quick);
            t.Do(ref Chain); t.Do(ref Safe); t.Do(ref Fumble); t.Do(ref Burning); t.Do(ref Shell); t.Do(ref ShellIn); t.Do(ref MirrorIn); t.Do(ref MirrorOn); t.Do(ref Rest);
        }
    }

    /// <summary>Big: how much wider it is than a light one, which has nought.</summary>
    public struct Bolt { public Vector3 Pos, Vel; public int Owner, Left; public float Damage, Big; public bool On => Left > 0; }

    /// <summary>The ways of going after someone, see Duel.Hunt: into their way, over their head to knock them down, or behind their back.</summary>
    public static class Route { public const int Ahead = 0, Above = 1, Behind = 2; }

    /// <summary>The state of a fight as a row of numbers, there and back.</summary>
    public sealed class Tape
    {
        float[] data;
        bool writing;
        public int At { get; private set; }

        public Tape Start(float[] on, int at, bool write) { data = on; At = at; writing = write; return this; }

        public void Do(ref float v) { if (writing) data[At] = v; else v = data[At]; At++; }
        public void Do(ref int v) { if (writing) data[At] = v; else v = (int)data[At]; At++; }
        public void Do(ref bool v) { if (writing) data[At] = v ? 1f : 0f; else v = data[At] != 0f; At++; }
        public void Do(ref Vector3 v) { Do(ref v.x); Do(ref v.y); Do(ref v.z); }
    }
}
