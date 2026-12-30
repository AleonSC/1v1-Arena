using Showroom.Sim;
using UnityEngine;

namespace Showroom
{
    /// <summary>What whoever plays here does with their mouse and keys, gathered until the next step of the game takes it.</summary>
    public sealed class Hands
    {
        public int Player { get; private set; }
        /// <summary>In degrees: where they look.</summary>
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        Vector2 move;
        bool act, torch, run, acted, switched, held;

        public void Reset(Match g, int player)
        {
            Player = player;
            move = Vector2.zero; act = torch = run = acted = switched = false;
            held = true; // whatever is down now was pressed for something else
            bool guard = player == g.Guards;
            Yaw = guard ? g.Look : g.Yaw; Pitch = guard ? -6f : -10f;
        }

        /// <summary>Once every picture.</summary>
        public void Look(FpsInput f, bool guard)
        {
            Yaw = Mathf.Repeat(Yaw + f.Look.x + 180f, 360f) - 180f;
            Pitch = Mathf.Clamp(Pitch + f.Look.y, guard ? -Stick.Highest : -55f, guard ? Stick.Highest : 30f);
            if (held && (f.Fire || f.Aim)) return;
            held = false;
            move = f.Move; run = f.Sprint; act = f.Fire; torch = f.Aim;
            acted |= act; switched |= torch;
        }

        public Stick Take()
        {
            var s = new Stick { Do = act || acted, Torch = torch || switched, Run = run, Move = move, Yaw = Yaw, Pitch = Pitch };
            acted = switched = false;
            return Stick.Unpack(s.Pack()); // as the other machine will read it
        }
    }
}
