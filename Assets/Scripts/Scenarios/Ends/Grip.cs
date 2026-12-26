using Ends.Sim;
using UnityEngine;

namespace Ends
{
    /// <summary>
    /// One player's hands. Where they look is kept here and never waits for the next step of the game. Presses wait until that
    /// step takes them.
    /// </summary>
    public sealed class Grip
    {
        Vector2 move;
        int held, pressed;

        /// <summary>They belong to somebody at this machine.</summary>
        public bool Own;
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        /// <summary>How often they clicked and threw, all in all: that is what is sent, so that none gets lost.</summary>
        public int Clicks { get; private set; }
        public int Throws { get; private set; }

        public void Reset(float yaw) { Yaw = yaw; Pitch = 0f; move = Vector2.zero; held = pressed = 0; }

        /// <summary>Once every picture.</summary>
        public void Read(FpsInput f)
        {
            Yaw = Mathf.Repeat(Yaw + f.Look.x + 180f, 360f) - 180f;
            Pitch = Mathf.Clamp(Pitch + f.Look.y, -Rules.Steepest, Rules.Steepest);
            move = f.Move;
            int was = held;
            held = new Stick { Use = f.Fire, Hold = f.JumpHeld, Throw = f.Aim }.Buttons;
            pressed |= held;
            if ((held & ~was & 1) != 0) Clicks++;
            if ((held & ~was & 4) != 0) Throws++;
        }

        // What the joiner sends: which round it is for, where they look, where they push, what they hold, and those two counts.
        public const int Size = 8;
        int heardClicks = -1, heardThrows = -1;

        public void Write(float[] d, int round) { d[0] = round; d[1] = Yaw; d[2] = Pitch; d[3] = move.x; d[4] = move.y; d[5] = held; d[6] = Clicks; d[7] = Throws; }

        /// <summary>The host's side of that.</summary>
        public void Hear(float[] d)
        {
            if (float.IsNaN(d[1] + d[2] + d[3] + d[4])) return;
            Yaw = Mathf.Repeat(d[1] + 180f, 360f) - 180f;
            Pitch = Mathf.Clamp(d[2], -Rules.Steepest, Rules.Steepest);
            move = Vector2.ClampMagnitude(new Vector2(d[3], d[4]), 1f);
            held = (int)d[5] & 7;
            pressed |= held;
            int clicks = (int)d[6], throws = (int)d[7];
            if (heardClicks >= 0 && clicks > heardClicks) pressed |= 1;
            if (heardThrows >= 0 && throws > heardThrows) pressed |= 4;
            heardClicks = clicks; heardThrows = throws;
        }

        /// <summary>For one step of the game.</summary>
        public Stick Take()
        {
            var s = Stick.From(move, Yaw, Pitch, held | pressed);
            pressed = 0;
            return s;
        }
    }
}
