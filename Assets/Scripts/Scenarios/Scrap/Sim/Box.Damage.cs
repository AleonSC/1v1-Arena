using UnityEngine;

namespace Scrap.Sim
{
    /// <summary>
    /// What energy does to a robot. Each plate is a sheet of squares that bend, wear and tear out by what their metal and thickness
    /// stand; its bolts can go before it does. What a plate can't take goes on inside, into whatever is behind that very spot.
    /// </summary>
    public sealed partial class Box
    {
        /// <summary>
        /// at, way: where and in which direction, in its own space. sharp: how much of it gets through the plate anyway, 0 to 1.
        /// blunt: it's spread out, so it dents more than it tears. steady: a little of something that goes on and on, which shakes nothing.
        /// </summary>
        void Hurt(int p, Vector3 at, Vector3 way, float energy, float sharp, bool blunt = false, bool steady = false)
        {
            var r = Robots[p];
            var s = r.Spec;
            if (energy <= 0f) return;
            r.Taken += energy;
            s.Depth(at, out int face);
            int cell = s.Cell(face, at);
            float brittle = steady ? 0f : s.Metal.Brittle * Mathf.InverseLerp(2500f, 14000f, energy);
            float hurt = energy * (1f + brittle);

            // Half of it right there, the rest around it.
            float through = Square(p, cell, hurt * (blunt ? 0.3f : 0.58f), blunt, way);
            Rules.Grid(face, out int across, out int along);
            int first = Rules.FirstCell(face), u = (cell - first) % across, v = (cell - first) / across;
            float each = hurt * (blunt ? 0.7f : 0.42f) * 0.25f;
            for (int k = 0; k < 4; k++)
            {
                int x = u + (k == 0 ? 1 : k == 1 ? -1 : 0), y = v + (k == 2 ? 1 : k == 3 ? -1 : 0);
                if (x < 0 || y < 0 || x >= across || y >= along) continue; // over the edge: the frame has that
                through += Square(p, first + y * across + x, each, true, way) * 0.5f;
            }

            if (!steady)
            {
                // The bolts take the kick. A plate that is all holes has fewer of them.
                float round = 2f * (s.Across[face].magnitude + s.Along[face].magnitude), kick = Mathf.Sqrt(2f * energy * 9f);
                float left = 0f;
                for (int i = 0; i < across * along; i++) left += r.Wear[first + i] < 1f ? 1f / (across * along) : 0f;
                if (r.Bolts[face] > 0f && s.Build.Plate(face) > 0 && kick > 90f)
                {
                    r.Bolts[face] -= (kick - 90f) / (Rules.Bolts * round) * (1f + 1.5f * (1f - left));
                    if (r.Bolts[face] <= 0f)
                    {
                        r.Bolts[face] = 0f;
                        for (int i = 0; i < across * along; i++) r.Wear[first + i] = 1f;
                        Tell(Happening.Plate, p, face, r.World(s.CellAt(cell)), r.Out(s.Normals[face]), energy);
                    }
                }
                Shake(p, energy);
            }
            through += energy * sharp * 0.5f;
            Bend(p, energy * (steady ? 0.06f : Rules.ToFrame) + through * 0.35f);
            if (through > 0f) Inside(p, at, way, through * 0.8f);
        }

        /// <summary>One square of a plate. What it can't take any more comes back.</summary>
        float Square(int p, int cell, float energy, bool blunt, Vector3 way)
        {
            var r = Robots[p];
            int face = Spec.FaceOf(cell);
            if (r.Wear[cell] >= 1f) return energy;
            float most = r.Spec.Strength[face], stands = (1f - r.Wear[cell]) * most, takes = Mathf.Min(stands, energy * (blunt ? 0.55f : 1f));
            r.Wear[cell] = Mathf.Min(1f, r.Wear[cell] + takes / most);
            // Thick plate bends less. A soft metal more.
            r.Dent[cell] = Mathf.Min(1f, r.Dent[cell] + energy / most * (blunt ? 0.8f : 0.6f) * (1f - r.Spec.Metal.Brittle));
            if (r.Wear[cell] < 0.995f) return 0f;
            r.Wear[cell] = 1f;
            if (r.Spec.Build.Plate(face) > 0) Tell(Happening.Hole, p, cell, r.World(r.Spec.CellAt(cell)), r.Out(r.Spec.Normals[face]), energy);
            return Mathf.Max(0f, energy - takes);
        }

        /// <summary>What gets through goes on the way it was going, into what is nearest to that line.</summary>
        void Inside(int p, Vector3 at, Vector3 way, float energy)
        {
            var r = Robots[p];
            float near = float.MaxValue;
            int which = 0;
            for (int i = 0; i < 5; i++)
            {
                if (r.Parts[i] <= 0f) continue;
                Vector3 to = r.Spec.Parts[i] - at;
                float along = Mathf.Max(0f, Vector3.Dot(to, way));
                float d = (to - way * along).sqrMagnitude + along * along * 0.12f;
                if (d < near) { near = d; which = i; }
            }
            if (near == float.MaxValue) return;
            Break(p, which, energy * Mathf.Lerp(1f, 0.35f, Mathf.Sqrt(near) / 0.6f));
        }

        void Break(int p, int part, float energy)
        {
            var r = Robots[p];
            if (r.Parts[part] <= 0f || energy <= 0f) return;
            r.Parts[part] -= energy / (Rules.PartHealth * (part == (int)Part.Battery ? 1.4f : 1f));
            if (part == (int)Part.Battery && r.Parts[part] < 0.4f && r.Fire <= 0f && !r.Dead && dice.NextDouble() < energy / 9000f) Ignite(p);
            if (r.Parts[part] > 0f) return;
            r.Parts[part] = 0f;
            Tell(Happening.Part, p, part, r.World(r.Spec.Parts[part]), Vector3.up);
            if (part == (int)Part.Battery && r.Fire <= 0f) Ignite(p);
            if (Phase == Phase.Fight && !r.Powered) Kill(p, Ending.Unplugged);
        }

        void Ignite(int p)
        {
            var r = Robots[p];
            Vector3 at = r.World(r.Spec.Parts[0]);
            if (r.Build.Extra == Extra.Extinguisher && !r.Dead) { r.Heat *= 0.3f; Tell(Happening.Doused, p, 0, at); return; }
            r.Fire = Rules.FireSeconds;
            Tell(Happening.Fire, p, 0, at);
        }

        /// <summary>A hard hit shakes everything inside, however good the plate is.</summary>
        void Shake(int p, float energy)
        {
            var r = Robots[p];
            float each = energy * Rules.Shock / r.Spec.Shape.Room * (r.Build.Extra == Extra.Mounts ? 0.5f : 1f);
            for (int i = 0; i < 5; i++) Break(p, i, each * (i == (int)Part.Brain ? 0.8f : 1f));
        }

        void Bend(int p, float energy)
        {
            var r = Robots[p];
            if (r.Frame <= 0f) return;
            r.Frame -= energy / Rules.FrameHealth;
            if (r.Frame > 0f) return;
            r.Frame = 0f;
            if (Phase == Phase.Fight) Kill(p, Ending.Wrecked);
        }

        void Foot(int p, int foot, float energy)
        {
            var r = Robots[p];
            r.Taken += energy;
            // A track is one thing: hit it anywhere and all of it goes.
            bool track = r.Build.Drive == Drive.Tracks;
            r.Feet[foot] = Mathf.Max(0f, r.Feet[foot] - energy / r.Spec.Drive.Health);
            if (track) for (int i = foot & 1; i < 6; i += 2) r.Feet[i] = r.Feet[foot];
            Bend(p, energy * 0.06f);
            if (r.Feet[foot] <= 0f) Tell(Happening.Wheel, p, foot, r.World(r.Spec.Feet[foot]), r.Out(new Vector3((foot & 1) == 0 ? -1f : 1f, 0.4f, 0f)), energy);
        }

        void Wear(int p, float energy)
        {
            var r = Robots[p];
            if (r.WeaponLeft <= 0f) return;
            r.WeaponLeft -= energy / r.Spec.Weapon.Health;
            if (r.WeaponLeft > 0f) return;
            r.WeaponLeft = 0f;
            r.Biting = r.On = r.Held = false;
            Tell(Happening.Disarmed, p, 0, r.World(r.Spec.Hub), r.Out(Vector3.up), Mathf.Abs(r.Rate));
            r.Rate = 0f;
        }

        /// <summary>Once a frame: heat, fire, and the saws in the floor.</summary>
        void Burn(int p)
        {
            var r = Robots[p];
            r.Heat = Mathf.Max(0f, r.Heat - Rules.Frame * 0.045f);
            if (r.Heat > 0.8f)
            {
                for (int i = 0; i < 5; i++) Break(p, i, 1300f * (r.Heat - 0.6f) * Rules.Frame);
                if (r.Fire <= 0f && !r.Dead && dice.NextDouble() < Rules.Frame * (r.Heat - 0.8f) * 0.8f) Ignite(p);
            }
            if (r.Fire > 0f)
            {
                r.Fire = Mathf.Max(0f, r.Fire - Rules.Frame);
                for (int i = 0; i < 5; i++) Break(p, i, Rules.FirePower * 0.2f * Rules.Frame);
                Bend(p, Rules.FirePower * Rules.Frame);
            }
            float up = Saws(out int pair);
            if (up < 0.8f || bumped > 0f) return;
            for (int k = 0; k < 2; k++)
            {
                Vector3 saw = SawAt(pair, k);
                Vector3 top = saw + Vector3.up * (Rules.SawRadius * 0.55f);
                float deep = Probe(r, top, out int what, out int index);
                if (deep <= 0f) deep = Probe(r, top - Vector3.up * 0.07f, out what, out index);
                if (deep <= 0f) continue;
                bumped = 0.10f;
                Vector3 way = new Vector3(0.45f * (k == 0 ? -1f : 1f), 0.9f, 0f).normalized;
                r.Push(way * Rules.SawKick * 0.5f, top);
                Tell(Happening.FloorSaw, p, what, top, way, Rules.SawEnergy);
                if (what == 1) Foot(p, index, Rules.SawEnergy);
                else if (what == 0) Hurt(p, r.Local(top), r.In(way), Rules.SawEnergy, 0f);
            }
        }
    }
}
