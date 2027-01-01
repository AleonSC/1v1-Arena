using Foresight;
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
        Clash, ClashPush, ClashWon, Gather, Ready, Ascend, Ascended, Unleash, Erupt, Swirl, Burst, Crash, Splash, Column, Shell, Mirror, Tired, Ko, Smash, Recover, Revenge, Bounce, Gate,
    }

    public struct Event : IMoment
    {
        public Ev Kind;
        /// <summary>When: in which step.</summary>
        public int Who, Step;
        public Vector3 At;

        public void Sync(Tape t)
        {
            int kind = (int)Kind;
            t.Do(ref kind); t.Do(ref Who); t.Do(ref Step); t.Do(ref At);
            Kind = (Ev)kind;
        }
    }

    /// <summary>What a player has in their hands: the buttons (Btn), and how far a stick is pushed to the right and ahead.</summary>
    public struct Hold
    {
        /// <summary>What counts even if it was only pressed for a moment.</summary>
        public const long Taps = Btn.Strike | Btn.Blast | Btn.Dash | Btn.Guard | Btn.Sense | Btn.Change | Btn.Revenge;

        public int Buttons;
        public Vector2 Stick;

        public Hold(int buttons, Vector2 stick = default) { Buttons = buttons; Stick = stick; }

        void Do(ref Press p) { p.Do(ref Buttons, 16); p.Do(ref Stick, 10); }
        public long Pack() { var p = Press.Packing(); Do(ref p); return p.All; }
        public static Hold Unpack(long all) { var p = Press.Unpacking(all); var h = new Hold(); h.Do(ref p); return h; }
    }

    /// <summary>One of the two. Everything here is sent online, see Sync.</summary>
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
        /// <summary>How many times it has been somewhere else all at once, so that nobody draws it on the way there.</summary>
        public int Leaps;

        public bool Free => St == St.Fly || St == St.Dash || St == St.Guard || St == St.Gather || St == St.Sense;
        public bool Helpless => St == St.Stagger || St == St.Flung || St == St.Down || St == St.Ko;
        /// <summary>What it has in its hands.</summary>
        public Hold Hands => new Hold(Held, Stick);
        /// <summary>Gone from sight for a moment.</summary>
        public bool Hidden => St == St.Chase && F < Rules.ChaseHide;
        public Vector3 Heart => Pos + Vector3.up * Rules.Middle;

        public void Go(St to, int dur = 0) { St = to; F = 0; Dur = dur; Met = false; }

        /// <summary>Reads or writes all of it, in the same order.</summary>
        public void Sync(Tape t)
        {
            t.Do(ref Pos); t.Do(ref Vel); t.Do(ref Face); t.Do(ref Way);
            int st = (int)St; t.Do(ref st); St = (St)st;
            t.Do(ref F); t.Do(ref Dur); t.Do(ref Hp); t.Do(ref Shown); t.Do(ref Energy); t.Do(ref Surge);
            t.Do(ref Form); t.Do(ref Combo); t.Do(ref Held); t.Do(ref Before); t.Do(ref Next); t.Do(ref NextLeft);
            t.Do(ref Charge); t.Do(ref Beam); t.Do(ref Met); t.Do(ref Quick);
            t.Do(ref Chain); t.Do(ref Safe); t.Do(ref Fumble); t.Do(ref Burning); t.Do(ref Shell); t.Do(ref ShellIn); t.Do(ref MirrorIn); t.Do(ref MirrorOn); t.Do(ref Rest);
            t.Do(ref Leaps); t.Do(ref Stick);
        }
    }

    /// <summary>Big: how much wider it is than a light one, which has nought.</summary>
    public struct Bolt
    {
        public Vector3 Pos, Vel;
        public int Owner, Left;
        public float Damage, Big;
        public bool On => Left > 0;

        public void Sync(Tape t)
        {
            t.Do(ref Left);
            if (!On) { this = default; return; } // most of them, most of the time
            t.Do(ref Pos); t.Do(ref Vel); t.Do(ref Owner); t.Do(ref Damage); t.Do(ref Big);
        }
    }

    /// <summary>The ways of going after someone, see Duel.Hunt: into their way, over their head to knock them down, or behind their back.</summary>
    public static class Route { public const int Ahead = 0, Above = 1, Behind = 2; }
}
