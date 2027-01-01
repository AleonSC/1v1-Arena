using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Den.Sim;
using Foam.Sim;
using UnityEngine;

/// <summary>
/// Plays every dodge of Sold Separately in the game itself and says how far the arms go past what arms can do.
/// dotnet run               the worst of each dodge, in degrees
/// dotnet run -- out.json   and every bone of every step, for Mockups/Arms/index.html
/// </summary>
static class Program
{
    const int Steps = 75;
    static Stick Go(float x, float y, bool lean = false, bool duck = false, bool dodge = false) => new Stick { Move = new Vector2(x, y), Lean = lean, Duck = duck, Dodge = dodge };
    static readonly (string name, Func<int, Stick> does)[] moves =
    {
        ("lean", n => Go(n < 48 ? 1f : 0f, 0f, lean: n > 4 && n < 48)), ("limbo", n => Go(0f, n < 48 ? -1f : 0f, lean: n > 4 && n < 48)),
        ("dive", n => Go(n < 20 ? 1f : 0f, 0f, dodge: n > 6 && n < 12)), ("skid", n => Go(n < 30 ? 1f : 0f, 0f, duck: n > 8 && n < 12)),
        ("slide", n => Go(0f, n < 20 ? 1f : 0f, dodge: n > 6 && n < 12)), ("flip", n => Go(0f, n < 20 ? -1f : 0f, dodge: n > 6 && n < 12)),
        ("hop", n => Go(0f, 0f, dodge: n > 6 && n < 12)), ("duck", n => Go(0f, 0f, duck: n > 4 && n < 48)), ("run", n => Go(n < 55 ? 1f : 0f, 0f)),
    };

    static void Main(string[] args)
    {
        var all = new List<string>();
        foreach (var (name, does) in moves)
        {
            var g = new Game(3, false);
            void Once(Stick o) { if (g.Shooter == 0) g.Step(default, o); else g.Step(o, default); g.Events.Clear(); }
            for (int n = 0; n < 1000 && g.Phase != Phase.Fire; n++) Once(default);
            int who = 1 - g.Shooter;
            var s = new Stance { Steadies = true };
            var bones = new List<short>(); var heads = new List<short>(); var wrong = new List<string>(); var mouths = new List<string>(); var joints = new List<Joints>();
            var at = new Vector3[Rig.Count]; var size = new Vector3[Rig.Count]; var turn = new Quaternion[Rig.Count];
            // What FoamKid.Draw does from one dodge to the next
            var last = new Vector3[Den.Sim.Frame.Limbs]; var apart = new Vector3[last.Length]; var lastTurn = new Quaternion[last.Length]; var apartTurn = new Quaternion[last.Length];
            long target = 0; // how much of them there is to hit, from the other side of the yard
            float left = 0f; var was = Dodge.None; Vector2 home = g.R[who].Pos;
            for (int n = 0; n < Steps; n++)
            {
                if (n > 0) Once(does(n));
                var d = g.Look(who);
                s.Take(d);
                if (n > 0 && d.Now != was) { left = 1f; for (int k = 0; k < last.Length; k++) { apart[k] = last[k] - s.At[k]; apartTurn[k] = lastTurn[k] * Quaternion.Inverse(s.Turn[k]); } }
                if (n % 3 == 0) for (float x = -1.2f; x < 1.2f; x += 0.03f) for (float y = 0.02f; y < 1.9f; y += 0.03f) if (Body.Passing(s, new Vector3(x, y, 3f), Vector3.back, out _, out _) < 0f) target++;
                was = d.Now; left *= Mathf.Exp(-Rules.Frame * 17f);
                for (int k = 0; k < last.Length; k++)
                {
                    if (left > 0.01f) { s.At[k] += apart[k] * left; s.Turn[k] = Q.Slide(Quaternion.identity, apartTurn[k], left) * s.Turn[k]; }
                    last[k] = s.At[k]; lastTurn[k] = s.Turn[k];
                }
                for (int k = 0; k < 2; k++) joints.Add(Joints.Of(s, k));
                var l = joints[joints.Count - 2]; var r = joints[joints.Count - 1];
                wrong.Add("[" + string.Join(",", new[] { l.ShoulderOff, r.ShoulderOff, l.WristOff, r.WristOff }.Select(v => Mathf.RoundToInt(v))) + "]");
                Vector2 pos = g.R[who].Mine(g.R[who].Pos - home);
                Rig.Solve(s, at, turn, size);
                for (int k = 0; k < Rig.Count; k++) foreach (float v in new[] { at[k].x, at[k].y, at[k].z, turn[k].x * 2f, turn[k].y * 2f, turn[k].z * 2f, turn[k].w * 2f }) bones.Add((short)Mathf.RoundToInt(Mathf.Clamp(v, -4f, 4f) * 8000f));
                foreach (float v in new[] { pos.x, pos.y, s.Eyes }) heads.Add((short)Mathf.RoundToInt(v * 8000f));
                mouths.Add("\"" + s.Mouth + "\"");
            }
            int locked = joints.Count(j => j.Elbow < 12f) * 100 / joints.Count;
            Console.WriteLine($"{name,-6} shoulder {joints.Max(j => j.ShoulderOff),4:0} past, wrist {joints.Max(j => j.WristOff),4:0} past, elbow locked {locked,3}% of the time, {target * 9 / (Steps / 3)} cm2 to hit");
            string Pack(List<short> v) { var b = new byte[v.Count * 2]; Buffer.BlockCopy(v.ToArray(), 0, b, 0, b.Length); return Convert.ToBase64String(b); }
            all.Add($"\"{name}\":{{\"bones\":\"{Pack(bones)}\",\"heads\":\"{Pack(heads)}\",\"wrong\":[{string.Join(",", wrong)}],\"mouths\":[{string.Join(",", mouths)}],\"shoulder\":{joints.Max(j => j.ShoulderOff).ToString("0", CultureInfo.InvariantCulture)},\"wrist\":{joints.Max(j => j.WristOff).ToString("0", CultureInfo.InvariantCulture)},\"locked\":{locked}}}");
        }
        all.Add("\"rest\":[" + string.Join(",", Enumerable.Range(0, Rig.Count).Select(i => "[" + string.Join(",", new[] { Rig.RestAt[i].x, Rig.RestAt[i].y, Rig.RestAt[i].z, Rig.RestTurn[i].x, Rig.RestTurn[i].y, Rig.RestTurn[i].z, Rig.RestTurn[i].w }.Select(v => v.ToString("0.#####", CultureInfo.InvariantCulture))) + "]")) + "]");
        if (args.Length > 0) File.WriteAllText(args[0], "{" + string.Join(",\n", all) + "}\n");
    }
}
