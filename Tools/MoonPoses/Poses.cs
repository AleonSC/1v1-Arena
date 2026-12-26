using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Moon;
using Moon.Sim;
using UnityEngine;

/// <summary>
/// Plays bits of Moonshadow and writes down how both of them hold themselves, some moments one after the other. Art/Moonshadow/poses.py
/// makes a picture of each strip, to look at how they move without Unity.
/// </summary>
static class Poses
{
    const float Dt = MoonSim.Dt;

    static string Num(float v) => Math.Round(v, 4).ToString(CultureInfo.InvariantCulture);
    static string List(Vector3 v) => "[" + Num(v.x) + "," + Num(v.y) + "," + Num(v.z) + "]";
    static string Rows(Matrix4x4 m) => "[" + string.Join(",", Enumerable.Range(0, 3).Select(i => "[" + Num(m.X[i]) + "," + Num(m.Y[i]) + "," + Num(m.Z[i]) + "," + Num(m.At[i]) + "]")) + "]";
    static string Spot(Vector3 at, Quaternion turn) => Rows(Matrix4x4.TRS(at, turn, Vector3.one));

    /// <summary>One of the two, drawn along with the game: its pose goes on from step to step.</summary>
    sealed class Drawn
    {
        public readonly MoonPose Pose = new MoonPose();
        public readonly MoonBody Body = new MoonBody();
        float stow;

        public void Step(Figure f, World world)
        {
            Pose.Update(f, world, Dt);
            stow = Mathf.MoveTowards(stow, Pose.Now.Stow > 0.5f ? 1f : 0f, Dt * 8f);
        }

        /// <summary>Everything seen from where it stands, on its own ground.</summary>
        public string Write(Figure f, Vector3 from)
        {
            Body.Solve(Pose.Now, f.Pos - from, f.Face, Matrix4x4.identity);
            var has = new List<string>();
            void Has(string name, params (Vector3, Quaternion)[] at) => has.Add("\"" + name + "\":[" + string.Join(",", at.Select(a => Spot(a.Item1, a.Item2))) + "]");
            // The same as in MoonNinja.Carry
            Body.Carry(f.Kit.Weapon, Mathf.SmoothStep(0f, 1f, stow), !f.Alive || f.Mode == Mode.Ground || f.Mode == Mode.Slide || f.Mode == Mode.Roll ? f.Pos.y - from.y : -99f);
            if (f.Kit.Weapon == Weapon.Katana) { Has("Saya", (Body.TwoAt, Body.TwoTurn)); Has("Katana", (Body.OneAt, Body.OneTurn)); }
            else if (f.Kit.Weapon == Weapon.Bo) Has("Bo", (Body.OneAt, Body.OneTurn));
            else Has("Sai", (Body.OneAt, Body.OneTurn), (Body.TwoAt, Body.TwoTurn));
            return "{\"bones\":[" + string.Join(",", Body.Bones.Select(Rows)) + "],\"has\":{" + string.Join(",", has) + "},\"neck\":" + Spot(Body.At[MoonBody.Head], Body.Turn[MoonBody.Chest]) + "}";
        }
    }

    sealed class Strip
    {
        public readonly MoonSim Sim = new MoonSim(1, false, 0f, false, 0f);
        readonly Drawn[] drawn = { new Drawn(), new Drawn() };
        readonly MoonState state = new MoonState();
        readonly List<string> shots = new List<string>();

        public Ninja A => Sim.Ninjas[0];
        public Ninja B => Sim.Ninjas[1];

        public Strip(Weapon a, Weapon b = Weapon.Katana)
        {
            Kit Has(Weapon w) => new Kit { Weapon = w, First = Tool.Kunai, Second = Tool.Hook };
            Sim.Pads[0] = new Pad { Kit = Has(a).Pack(), Ready = true };
            Sim.Pads[1] = new Pad { Kit = Has(b).Pack(), Ready = true };
            while (Sim.Stage != Stage.Fight) Sim.Step();
        }

        public Strip Put(Vector3 a, float yawA, Vector3 b, float yawB)
        {
            A.Pos = a; B.Pos = b; A.Yaw = A.Face = yawA; B.Yaw = B.Face = yawB; A.Pitch = B.Pitch = 0f; A.Vel = B.Vel = Vector3.zero;
            return Go(0.6f);
        }

        /// <summary>Goes on for a while. Taps last one step; every: takes a shot that often (seconds), of both or only of the first.</summary>
        public Strip Go(float seconds, Pad a = default, Pad b = default, float every = 0f, bool both = false, Func<bool> until = null)
        {
            float next = 0f;
            for (float t = 0f; t < seconds; t += Dt)
            {
                Sim.Pads[0] = a; Sim.Pads[1] = b;
                Sim.Step();
                state.Take(Sim, 1f);
                foreach (var c in Sim.Cues) if (c.Who >= 0) React(c);
                for (int i = 0; i < 2; i++) drawn[i].Step(state.Ninjas[i], Sim.World);
                foreach (bool first in new[] { true, false }) { ref Pad p = ref first ? ref a : ref b; p.Jump = p.Light = p.Heavy = p.Use = p.First = p.Second = p.Duck = p.Ability = false; }
                if (every > 0f && t >= next - 0.001f) { Shot(both); next += every; }
                if (until != null && until()) break;
            }
            return this;
        }

        public Strip Do(Action<Strip> how) { how(this); return this; }

        void React(Cue c)
        {
            Vector3 way = Quaternion.Euler(0f, -Sim.Ninjas[c.Who].Face, 0f) * c.Dir;
            if (c.Kind == CueKind.Hit) drawn[c.Who].Pose.Knock(way, 0.55f);
            if (c.Kind == CueKind.HeavyHit) drawn[c.Who].Pose.Knock(way, 1f);
            if (c.Kind == CueKind.Clash) for (int i = 0; i < 2; i++) drawn[i].Pose.Knock(Quaternion.Euler(0f, -Sim.Ninjas[i].Face, 0f) * (i == c.Who ? -c.Dir : c.Dir), 0.35f);
            if (c.Kind == CueKind.Block) drawn[c.Who].Pose.Knock(-way, 0.25f);
        }

        public Strip Shot(bool both = false)
        {
            var who = both ? new[] { 0, 1 } : new[] { 0 };
            shots.Add("[" + string.Join(",", who.Select(i => drawn[i].Write(state.Ninjas[i], state.Ninjas[0].Pos))) + "]");
            return this;
        }

        public string Write() => "[" + string.Join(",", shots) + "]";
    }

    static Pad P(float x = 0f, float y = 0f, bool dash = false, bool sneak = false, bool jump = false, bool held = false, bool light = false, bool heavy = false, bool guard = false, bool first = false, bool duck = false)
        => new Pad { Move = new Vector2(x, y), Dash = dash, Sneak = sneak, Jump = jump, JumpHeld = held, Light = light, Heavy = heavy, Guard = guard, First = first, Duck = duck };

    static readonly Vector3 street = new Vector3(0f, 0f, -14f), away = new Vector3(0f, 0f, 16f);

    static Strip Alone(Weapon w) => new Strip(w).Put(street, 0f, away, 180f);
    static Strip Facing(Weapon a, Weapon b = Weapon.Katana, float gap = 1.7f) => new Strip(a, b).Put(street, 0f, street + Vector3.forward * gap, 180f);

    static IEnumerable<(string, Func<Strip>)> All()
    {
        foreach (Weapon w in Enum.GetValues(typeof(Weapon)))
        {
            string n = w.ToString();
            yield return ("Hold" + n, () => Alone(w).Shot().Go(0.5f, P(sneak: true)).Shot().Go(0.4f, P(guard: true)).Shot().Go(0.8f, P(0f, 1f)).Shot().Go(0.5f, P(0f, 1f, dash: true)).Shot());
            yield return ("Light" + n, () =>
            {
                var s = Facing(w);
                for (int i = 0; i < Rules.Chain(w); i++)
                {
                    int step = i;
                    s.Go(1f, P(light: true), default, 0.06f, true, () => s.A.Act == Act.Light && s.A.Step == step && s.A.ActFor > s.A.Blow.Wind + s.A.Blow.Live + s.A.Blow.Rest * 0.31f);
                }
                return s;
            });
            yield return ("Heavy" + n, () => Facing(w, Weapon.Katana, 2f).Go(1.1f, P(heavy: true), default, 0.09f, true));
        }
        yield return ("Run", () => Alone(Weapon.Katana).Go(0.8f, P(0f, 1f)).Go(0.5f, P(0f, 1f), default, 0.05f));
        yield return ("Dash", () => Alone(Weapon.Katana).Go(0.6f, P(0f, 1f, dash: true)).Go(0.4f, P(0f, 1f, dash: true), default, 0.04f));
        yield return ("Parry", () => Facing(Weapon.Katana).Go(0.09f, P(light: true)).Go(0.8f, default, P(guard: true), 0.08f, true));
        yield return ("Jump", () => Alone(Weapon.Katana).Go(0.8f, P(0f, 1f)).Go(1f, P(0f, 1f, jump: true, held: true), default, 0.09f));
        yield return ("Slide", () => Alone(Weapon.Katana).Go(0.8f, P(0f, 1f, dash: true)).Go(0.7f, P(0f, 1f, dash: true, duck: true, sneak: true), default, 0.08f));
        yield return ("Climb", () => { var s = new Strip(Weapon.Katana).Put(new Vector3(13f, 0f, 19f), 180f, away, 0f); return s.Go(2.6f, P(0f, 1f, dash: true, held: true), default, 0.2f); });
        yield return ("Kill", () => { var s = new Strip(Weapon.Katana).Put(street, 0f, street + Vector3.forward * 1.3f, 0f); return s.Go(3f).Go(1.7f, P(light: true), default, 0.14f, true); });
        yield return ("Die", () => Facing(Weapon.Katana, Weapon.Katana, 1.9f).Do(s => s.B.Health = 5f).Go(1.3f, P(light: true), default, 0.1f, true));
        yield return ("Down", () => Facing(Weapon.Katana, Weapon.Katana, 2.3f).Do(s => s.A.Flow = 3).Go(1.8f, P(heavy: true), default, 0.13f, true));
        yield return ("Dodge", () => Alone(Weapon.Katana).Go(0.3f, P(guard: true)).Go(0.6f, P(1f, 0f, guard: true, dash: true), default, 0.05f));
        yield return ("Clash", () => Facing(Weapon.Katana).Go(0.65f, P(light: true), P(light: true), 0.05f, true));
        yield return ("Throw", () => Alone(Weapon.Katana).Go(0.45f, P(first: true), default, 0.04f));
    }

    static void Main(string[] args)
    {
        string work = Environment.GetEnvironmentVariable("MOON_WORK") ?? Path.Combine(Folder(), "..", "..", "Art", "Moonshadow", "work");
        Directory.CreateDirectory(work);
        var made = All().Where(a => args.Length == 0 || args.Any(n => a.Item1.Contains(n))).Select(a => (a.Item1, Text: a.Item2().Write())).ToList();
        File.WriteAllText(Path.Combine(work, "strips.json"), "{" + string.Join(",\n", made.Select(m => "\"" + m.Item1 + "\":" + m.Text)) + "}");
        Console.WriteLine(string.Join(" ", made.Select(m => m.Item1)));
    }

    static string Folder([CallerFilePath] string here = "") => Path.GetDirectoryName(here);
}
