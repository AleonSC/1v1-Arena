using Foresight;
using UnityEngine;

namespace Scrap.Sim
{
    /// <summary>
    /// A driver that isn't one. It keeps its weapon pointed at the other one, winds it up before it goes in, minds the pit and the
    /// saws, and gets itself out of corners. How well depends on skill (0 to 1): slower eyes and heavier hands with less of it.
    /// </summary>
    public sealed class Brain
    {
        readonly Dice dice;
        readonly float skill;
        float wait, look, back, stuck, veer, turned;
        int clicks = -1;
        Vector3 seen, way;

        public Brain(int seed, float skill) { dice = new Dice(seed); this.skill = Mathf.Clamp01(skill); }
        float Any(float low, float high) => Mathf.Lerp(low, high, (float)dice.NextDouble());

        public Pad Think(Box box, int me)
        {
            wait -= Rules.Frame;
            if (box.Phase == Phase.Build) return Choose(box, me);
            clicks = -1;
            return box.Phase == Phase.Fight ? Drive(box, me) : default;
        }

        /// <summary>Looks through a few of the ready-made ones and takes one. After a round it keeps what it has, mostly.</summary>
        Pad Choose(Box box, int me)
        {
            var r = box.Robots[me];
            var pad = new Pad();
            if (r.Done) return pad;
            if (clicks < 0) { clicks = box.Again && dice.Next(3) > 0 ? 0 : 2 + dice.Next(Build.Presets.Length); wait = Any(1.2f, 2.5f); }
            if (wait > 0f) return pad;
            wait = Any(0.25f, 0.8f);
            if (clicks > 0) { clicks--; pad.Row = 1; pad.Way = 2; if (clicks == 0) wait = Any(1.5f, 3f); }
            else pad.Act = true;
            return pad;
        }

        Pad Drive(Box box, int me)
        {
            Robot r = box.Robots[me], o = box.Robots[1 - me];
            var pad = new Pad();
            var weapon = r.Build.Weapon;
            look -= Rules.Frame;
            if (look <= 0f)
            {
                look = Mathf.Lerp(0.35f, 0.06f, skill);
                float blur = Mathf.Lerp(0.5f, 0.05f, skill);
                seen = o.At + o.Vel * Mathf.Lerp(0f, 0.18f, skill) + new Vector3(Any(-blur, blur), 0f, Any(-blur, blur));
            }

            // Which way is it? With the pit open, round that.
            Vector3 to = seen - r.At; to.y = 0f;
            float far = to.magnitude;
            Vector3 aim = to / Mathf.Max(far, 0.01f), here = new Vector3(r.At.x, 0f, r.At.z);
            bool opens = box.Clock < Rules.PitLeft + 1.5f;
            if (opens)
            {
                float edge = Rules.PitHalf + r.Spec.Reach * 0.9f, near = here.magnitude;
                float past = -Vector3.Dot(here, aim);
                Vector3 closest = here + aim * past;
                if (past > 0f && past < far && closest.magnitude < edge + 0.2f)
                {
                    Vector3 round = closest.sqrMagnitude > 0.01f ? closest.normalized : new Vector3(-aim.z, 0f, aim.x);
                    aim = (round * (edge + 0.9f) - here).normalized;
                }
                if (near < edge + 0.3f) aim = (aim + here.normalized * 2f).normalized;
            }
            float saws = box.Saws(out int pair);
            if (saws != 0f)
                for (int k = 0; k < 2; k++)
                {
                    Vector3 off = here - Box.SawAt(pair, k);
                    if (off.sqrMagnitude < 1.4f && skill > 0.25f) aim = (aim + off.normalized * 1.4f).normalized;
                }

            // Wind it up first.
            bool spins = r.Spec.Weapon.Spins && r.WeaponWorks;
            float wound = spins ? Mathf.Abs(r.Rate) / r.Spec.Weapon.Rate : 1f;
            bool shy = spins && wound < 0.45f && far < 2.4f && back <= 0f && dice.NextDouble() < 0.05 * skill;
            if (shy) back = Any(0.4f, 0.9f);

            Vector3 ahead = new Vector3(r.Az.x, 0f, r.Az.z).normalized;
            float err = Mathf.Atan2(Vector3.Dot(Vector3.Cross(ahead, aim), Vector3.up), Vector3.Dot(ahead, aim));
            turned = r.Spin.y;
            pad.Turn = Mathf.Clamp(err * 1.5f - turned * Mathf.Lerp(0.04f, 0.16f, skill), -1f, 1f);
            if (weapon == Weapon.Shell) pad.Turn *= 0.6f;
            float straight = Mathf.Clamp01(1.25f - Mathf.Abs(err) * 1.3f);
            pad.Go = straight * Mathf.Lerp(0.6f, 1f, skill);
            if (r.Spec.Drive.Strafes && far > 1.2f) pad.Side = Mathf.Clamp(Mathf.Sin(err), -1f, 1f) * 0.8f;
            // With something that spins or rams, a good run at it; with something that grabs, no need.
            if (back > 0f)
            {
                back -= Rules.Frame;
                pad.Go = -1f; pad.Turn = veer;
                if (opens && here.magnitude < 3f && Vector3.Dot(ahead, here) > 0f) pad.Go = 0.6f;
            }
            else if (Mathf.Abs(pad.Go) > 0.3f && r.Vel.sqrMagnitude < 0.12f) stuck += Rules.Frame; else stuck = Mathf.Max(0f, stuck - Rules.Frame * 2f);
            bool holding = weapon == Weapon.Crusher || weapon == Weapon.Saw || weapon == Weapon.Flame;
            if (stuck > (holding && far < 1.6f ? 2.4f : 0.7f)) { stuck = 0f; back = Any(0.5f, 1.1f); veer = Any(-0.8f, 0.8f); }
            if (weapon == Weapon.Ram && far < 0.9f && back <= 0f && r.Vel.magnitude < 0.8f && dice.NextDouble() < 0.05) { back = Any(0.5f, 0.9f); veer = 0f; }

            // On its back.
            bool over = r.Ay.y < 0.25f;
            if (over && wait <= 0f)
            {
                wait = Any(0.3f, 1f);
                if (r.Build.Extra == Extra.Righter) pad.Alt = true;
                else if (weapon == Weapon.Hammer || weapon == Weapon.Flipper) pad.Fire = true;
                else if (r.Standing == 0) { pad.Turn = Any(-1f, 1f); pad.Go = Any(-1f, 1f); }
            }
            if (over && spins && r.Standing == 0) { pad.Fire = wait > 0.25f && dice.NextDouble() < 0.02; return pad; }
            if (over) return pad;

            // The weapon.
            Vector3 nose = r.Local(o.At);
            float gap = nose.z - r.Spec.Half(2) - o.Spec.Half(2);
            bool facing = nose.z > 0f && Mathf.Abs(nose.x) < 0.5f;
            if (spins) pad.Fire = !r.On && wait <= 0f;
            else if (weapon == Weapon.Flipper) pad.Fire = facing && gap < 0.10f && wait <= 0f;
            else if (weapon == Weapon.Hammer) pad.Fire = facing && gap < 0.28f && wait <= 0f;
            else if (weapon == Weapon.Crusher) pad.Fire = r.Biting || facing && gap < 0.3f && r.Wait <= 0f;
            else if (weapon == Weapon.Saw) pad.Fire = facing && gap < 0.8f;
            else if (weapon == Weapon.Flame) pad.Fire = facing && gap < 1.0f;
            if (pad.Fire && wait <= 0f && !holding) wait = Any(0.15f, Mathf.Lerp(0.9f, 0.25f, skill));
            // Somebody in the jaws goes to the pit, if there is one.
            if (r.Biting && opens && here.magnitude > 2.2f)
            {
                Vector3 pit = -here.normalized;
                float e = Mathf.Atan2(Vector3.Dot(Vector3.Cross(ahead, pit), Vector3.up), Vector3.Dot(ahead, pit));
                pad.Turn = Mathf.Clamp(e * 1.5f, -1f, 1f); pad.Go = Mathf.Abs(e) < 0.6f ? 1f : 0f; pad.Side = 0f;
            }
            return pad;
        }
    }
}
