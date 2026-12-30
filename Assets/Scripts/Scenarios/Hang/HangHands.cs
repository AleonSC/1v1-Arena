using Hang.Sim;

namespace Hang
{
    /// <summary>What whoever plays here holds down. A tap that came and went between two steps of the game still counts.</summary>
    public sealed class HangHands
    {
        Stick now;
        bool kick, yank, dodge;

        public void Reset() { now = default; kick = yank = dodge = false; }

        /// <summary>Once a frame.</summary>
        public void Read(in HangInput i)
        {
            now = new Stick { Steer = i.Steer, Swing = i.Swing, Dive = i.Dive, Kick = i.Kick, Yank = i.Yank, Dodge = i.Dodge };
            kick |= i.Kick; yank |= i.Yank; dodge |= i.Dodge;
        }

        /// <summary>Once a step.</summary>
        public Stick Take()
        {
            var s = now;
            s.Kick |= kick; s.Yank |= yank; s.Dodge |= dodge;
            kick = yank = dodge = false;
            return s;
        }
    }
}
