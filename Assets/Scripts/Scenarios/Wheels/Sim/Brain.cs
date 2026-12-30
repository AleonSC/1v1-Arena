using Foresight;
using UnityEngine;

namespace Wheels.Sim
{
    /// <summary>The bot: it follows the way, and thinks of something to do in every jump. Skill 0 to 1.</summary>
    public sealed class Brain
    {
        readonly float skill, pace, lane;
        readonly bool broom, two;
        readonly Dice dice;
        // What it has in mind for this jump
        bool planned, grab, slip;
        int turn, kicks, shoves;
        float late;
        bool heels;

        public Brain(float skill, int seed)
        {
            this.skill = skill;
            dice = new Dice(seed);
            // No two rides alike
            broom = Luck() < skill * 0.6f; two = Luck() < skill; pace = Mathf.Lerp(0.7f, 1f, Luck()); lane = Mathf.Lerp(-0.8f, 0.8f, Luck());
        }

        float Luck() => (float)dice.NextDouble();

        public Stick Think(Game g, int p)
        {
            ref var me = ref g.R[p];
            var s = new Stick { Pop = 1f };
            if (me.State == State.Down || me.State == State.Off) { planned = false; return s; }
            if (me.State == State.Air) return InAir(ref me, s);
            planned = false;
            if (me.State == State.Grind) return s;
            float x = me.Pos.x, z = me.Pos.z, far = Park.Along(me.Pos, me.Far);
            var on = (Park.On(far + 5f) - Park.On(far + 4f)).normalized;
            var aim = Park.On(far + 4.5f) + new Vector3(on.z, 0f, -on.x) * lane;
            float now = Way(me.Far + 3f), bend = 0f;
            for (int a = 7; a <= 15; a += 4) bend = Mathf.Max(bend, Mathf.Abs(Mathf.DeltaAngle(now, Way(me.Far + a))));
            if (broom && x < -33.5f && z > 24f) // off the dresser on the broom
            {
                bool near = Mathf.Abs(z - 35f) < 0.7f && Mathf.Abs(Mathf.DeltaAngle(me.Yaw, 90f)) < 6f;
                if (x < -40f || near) aim = new Vector3(x + 3.5f, 0f, 35f);
                if (x > -40.5f && x < -36f && near) s.Jump = true;
            }
            var t = Park.Under(x, z);
            float off = Mathf.DeltaAngle(me.Yaw, Park.Yaw(aim - me.Pos)), lift = t != null ? t.High(x, z) - t.Base(x, z) : 0f;
            s.Move.x = Mathf.Clamp(off / 14f, -1f, 1f);
            float fast = bend > 40f ? 8f : Mathf.Lerp(8f, 13f, skill * 1.4f) * Mathf.Lerp(0.85f, 1f, pace);
            s.Move.y = (Mathf.Abs(off) > 40f || bend > 40f) && me.Speed > 8.5f ? -1f : me.Speed < fast ? 1f : 0f;
            if (lift > 0.1f && skill > 0.25f) s.Jump = true;
            if (two && me.Linking && me.Pot > 0) s.Manual = true;
            return s;
        }

        static float Way(float s) => Park.Yaw(Park.On(s) - Park.On(s - 1f));

        void Plan(ref Rider me)
        {
            planned = true; grab = false; turn = 0; heels = Luck() < 0.4f; kicks = shoves = 0;
            slip = Luck() < Mathf.Lerp(0.24f, 0.07f, skill); late = Mathf.Max(0.05f, Mathf.Lerp(0.28f, 0.04f, skill) * (0.5f + Luck()));
            float time = me.AirLong - late - Mathf.Lerp(0.4f, 0.16f, skill) + (slip ? 0.35f : 0f);
            if (time < 0.45f) return;
            if (Luck() < 0.25f + 0.3f * skill) turn = (Luck() < 0.5f ? -1 : 1) * (Luck() < skill ? 2 : 1);
            if (Luck() >= 0.55f + 0.4f * skill) return;
            int n = time > 1.05f && Luck() < skill * 0.7f ? 2 : 1;
            if (time > 1f && Luck() < 0.25f) grab = true;
            else if (time > 0.7f && Luck() < skill * 0.6f) kicks = shoves = 1;
            else if (me.Fresh(Kind.Kickflip) > me.Fresh(Kind.Shove) || Luck() < 0.5f) kicks = n;
            else shoves = n;
        }

        Stick InAir(ref Rider me, Stick s)
        {
            if (!planned) Plan(ref me);
            if (me.AirTime < late) return s;
            if (turn != 0 && Mathf.Abs(me.Halves) < Mathf.Abs(turn)) s.Turn = turn > 0 ? 1 : -1;
            if (me.Kick <= 0f && me.Kicks < kicks) s.Kick = heels ? -1 : 1;
            if (me.Shove <= 0f && me.Shoves < shoves) s.Shove = 1;
            if (grab && me.AirTime < me.AirLong - (slip ? 0.08f : 0.5f)) s.Grab = true;
            return s;
        }
    }
}
