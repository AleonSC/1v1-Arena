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
                    if (r.Bolts[face] <= 0f) Drop(p, face, cell, energy);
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

        // ---------------------------------------------------------------- blows

        /// <summary>
        /// The end of a hit that counts, once its joules have done what they do. It costs the frame this much (of 1) in all, counted from
        /// what it was before, and something always comes off. since: how many moments there were before the hit.
        /// </summary>
        void Blow(int p, Vector3 spot, Vector3 dir, float loss, int since, float before)
        {
            var r = Robots[p];
            if (r.Dead || before <= 0f) return;
            Bend(p, (loss - (before - r.Frame)) * Rules.FrameHealth);
            bool broke = false;
            for (int i = Mathf.Max(since, Moments.Count - Moments.Kept); i < Moments.Count; i++) broke |= Moments[i].Who == p && Moments[i].Kind >= Happening.Hole && Moments[i].Kind <= Happening.Part;
            if (!broke) Crack(p, r.Local(spot), r.In(dir));
            Tell(Happening.Toll, p, 1, spot, dir, r.Sore);
            r.Sore = r.Ache = 0f;
        }

        /// <summary>What so many joules take of the frame at this spot. More where the plate is gone.</summary>
        float Loss(int p, Vector3 spot, float energy)
        {
            var r = Robots[p];
            Vector3 at = r.Local(spot);
            r.Spec.Depth(at, out int face);
            float plate = (1f - r.Wear[r.Spec.Cell(face, at)]) * r.Build.Plate(face) / Rules.MostPlate;
            return Rules.Blow * Mathf.Max(0.5f, Mathf.Sqrt(energy / Rules.BlowJoules)) * Mathf.Lerp(Rules.BlowOpen, Rules.BlowPlate, plate);
        }

        /// <summary>The two squares of armour nearest to a spot are torn off, and with less than half of it left, the rest of that plate. Where it is bare already, what's inside gets it as well.</summary>
        void Crack(int p, Vector3 at, Vector3 way)
        {
            var r = Robots[p];
            r.Spec.Depth(at, out int face);
            if (r.Wear[r.Spec.Cell(face, at)] >= 1f || r.Build.Plate(face) == 0) Inside(p, at, way, Rules.PartHealth * 0.35f);
            int torn = -1;
            for (int n = 0; n < 2; n++)
            {
                int best = -1;
                float near = float.MaxValue;
                for (int c = 0; c < Rules.Cells; c++)
                {
                    int f = Spec.FaceOf(c);
                    if (r.Wear[c] >= 1f || r.Build.Plate(f) == 0 || torn >= 0 && f != torn) continue;
                    float d = (r.Spec.CellAt(c) - at).sqrMagnitude;
                    if (d < near) { near = d; best = c; }
                }
                if (best < 0) break;
                torn = Spec.FaceOf(best);
                r.Wear[best] = r.Dent[best] = 1f;
                Tell(Happening.Hole, p, best, r.World(r.Spec.CellAt(best)), r.Out(r.Spec.Normals[torn]), 9000f);
            }
            if (torn < 0) return;
            Rules.Grid(torn, out int across, out int along);
            int first = Rules.FirstCell(torn), left = 0;
            for (int i = 0; i < across * along; i++) if (r.Wear[first + i] < 1f) left++;
            if (left > 0 && left * 2 < across * along) Drop(p, torn, first + across * along / 2, 9000f);
        }

        /// <summary>A whole plate comes off.</summary>
        void Drop(int p, int face, int cell, float energy)
        {
            var r = Robots[p];
            Rules.Grid(face, out int across, out int along);
            r.Bolts[face] = 0f;
            for (int i = 0; i < across * along; i++) r.Wear[Rules.FirstCell(face) + i] = 1f;
            Tell(Happening.Plate, p, face, r.World(r.Spec.CellAt(cell)), r.Out(r.Spec.Normals[face]), energy);
        }

        /// <summary>Once a frame: whatever isn't a blow is told when it has added up to something.</summary>
        void Tally(int p)
        {
            var r = Robots[p];
            if (r.Sore <= 0f) return;
            r.Ache += Rules.Frame;
            if (r.Dead || r.Ache < Rules.TollEvery || r.Sore < Rules.TollFrom) return;
            Tell(Happening.Toll, p, 0, r.At, Vector3.up, r.Sore);
            r.Sore = r.Ache = 0f;
        }

        void Bend(int p, float energy)
        {
            var r = Robots[p];
            if (r.Frame <= 0f || energy <= 0f) return;
            r.Sore += Mathf.Min(r.Frame, energy / Rules.FrameHealth);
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
