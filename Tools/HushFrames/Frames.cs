using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Hushed;
using Hushed.Sim;
using UnityEngine;

/// <summary>
/// Plays Hush with two bots, or one pressing what a line of the table below says, and writes down where everybody is for see.js.
/// dotnet run -- [what] [seconds of the ride] [how many frames] [frames a second] [whose eyes, 0 or 1]
/// what: fight (bots), cut, block, broken, parry, slip, down, station, quiet (a knife from behind), tell (three shots, and a guard). Or "stats": how the bots' fights go, over many of them.
/// </summary>
static class Frames
{
    const float Dt = 1f / 60f;
    static readonly string[] Kinds = { "Overcoat", "Lady", "Puffer", "Hoodie", "Trench", "Beret", "Suit", "Denim" };
    static readonly string[] Coats = { "4a4f5c", "8a3a44", "3f6a4e", "8a8f98", "b59b6c", "4a5a78", "2f3646", "5878a0", "6b5a48", "7d6a58", "2c3a4c", "5a6a58", "56584e", "8a6a50", "5c5448", "3c3f48" };
    static readonly string[] Legs = { "2b2d33", "39425a", "3a3530", "26262c", "4a4438" }, Hairs = { "3b2417", "1c1512", "5a4030", "8a8580", "c98a4a", "2a2220" }, Skins = { "e8b894", "8a5a3c", "d9a47e", "f0c4a4", "6a4430", "c98a64" }, Extras = { "8a5a3a", "c9a23a", "4a4038", "5a3a28", "6a7a5a", "d8d8d8" };

    static string Folder([CallerFilePath] string here = "") => Path.GetDirectoryName(here);
    static string N(float v) => v.ToString("0.#####", CultureInfo.InvariantCulture);
    static string L(params float[] v) => "[" + string.Join(",", v.Select(N)) + "]";
    static string Q(Quaternion q) => $"{N(q.x)},{N(q.y)},{N(q.z)},{N(q.w)}";
    static string P(Vector3 q) => $"{N(q.x)},{N(q.y)},{N(q.z)}";

    /// <summary>A body: what HushPerson does with Unity's bones.</summary>
    sealed class Body
    {
        public readonly string Name; public readonly HushPose Pose; readonly string tints;
        Vector3 was; Vector2 going; bool placed; float yaw;
        public Vector2 Way; public float Speed, Far; public Vector3 At;
        public Body(string name, Vector3[] rest, params string[] c) { Name = name; Pose = new HushPose(rest); tints = "[" + string.Join(",", c.Select(h => "\"" + h + "\"")) + "]"; }
        public void Place(Vector3 at, float to, float dt)
        {
            var step = Geo.Flat(at - was); yaw = to; At = at;
            if (!placed || step.magnitude > 1f) { step = Vector2.zero; going = Vector2.zero; }
            placed = true; was = at;
            going = Vector2.Lerp(going, step / dt, 1f - Mathf.Exp(-14f * dt));
            Speed = going.magnitude; Far = step.magnitude;
            Way = Speed > 0.12f ? new Vector2(Vector2.Dot(going, Geo.RightOf(yaw)), Vector2.Dot(going, Geo.Heading(yaw))) / Speed : Vector2.zero;
        }
        string Held(string thing)
        {
            const int hand = HushPose.HandR; Vector3 f = HushPose.Fingers(1f), p = HushPose.Palm(1f);
            var turn = thing == "Gun" ? Bend.Frame(f, Vector3.forward) : thing == "Knife" ? Bend.Frame(Vector3.forward, -f) : Bend.Frame(f, p);
            var r = Bend.Euler(0f, yaw, 0f);
            return $"{{\"model\":\"{thing}\",\"at\":[{P(At + r * (Pose.Joint[hand] + Pose.Turn[hand] * (Pose.Grip(hand) - Pose.Rest[hand])))},{Q(r * Pose.Turn[hand] * turn)}]}}";
        }
        string Paper()
        {
            Vector3 On(int h) => Pose.Joint[h] + Pose.Turn[h] * (Pose.Grip(h) - Pose.Rest[h]);
            var r = Bend.Euler(0f, yaw, 0f);
            return $"{{\"model\":\"Paper\",\"at\":[{P(At + r * ((On(HushPose.HandL) + On(HushPose.HandR)) * 0.5f + new Vector3(0f, 0.02f, 0.05f)))},{Q(r * Bend.Euler(16f, 0f, 0f))}]}}";
        }
        public string Write(string held)
        {
            var r = Bend.Euler(0f, yaw, 0f);
            var bones = string.Join(",", Enumerable.Range(0, 17).Select(i => P(At + r * Pose.Joint[i]) + "," + Q(r * Pose.Turn[i])));
            string all = $"{{\"model\":\"{Name}\",\"tints\":{tints},\"bones\":[{bones}]}}";
            return held == null ? all : all + "," + (held == "Paper" ? Paper() : Held(held));
        }
    }

    static Pad[] Script(string what, float t, HushSim sim, Brain a, Brain b)
    {
        bool tap = (t % 0.12f) < 0.06f; Pad cut = new Pad { Fire = tap }, guard = new Pad { Ready = true };
        switch (what)
        {
            case "cut": case "down": return new[] { t % 1.6f < 1f ? cut : default, default };
            case "block": return new[] { t % 0.9f < 0.1f ? new Pad { Fire = true } : default, guard };
            case "broken": if (t < Dt) sim.Seats[1].Breath = 0.2f; return new[] { t % 1.3f < 1f ? cut : default, guard };
            case "parry": return new[] { t % 2f < 0.1f ? new Pad { Fire = true } : default, t % 2f > 0.17f && t % 2f < 0.5f ? guard : default };
            case "slip": return new[] { t % 1.2f < 0.1f ? new Pad { Fire = true } : default, t % 1.2f > 0.12f && t % 1.2f < 0.2f ? new Pad { Hurry = true, Move = new Vector2(1f, -0.4f) } : default };
            case "quiet":
                sim.Seats[1].Yaw = 0f; sim.Seats[0].Yaw = 0f;
                if (t < 0.05f) { foreach (var p in sim.Crowd.All) if (p.At.x > 1f && p.At.y > -13f && p.At.y < 1f) p.At = new Vector2(-4f, p.At.y); sim.Seats[1].At = new Vector2(5f, -7f); sim.Seats[0].At = new Vector2(5f, -9f); }
                return new[] { new Pad { Move = Vector2.up, Fire = sim.Seats[0].Sneak == 2 }, default };
            case "tell":
                if (t < 0.05f) { sim.Seats[0].At = new Vector2(4.6f, 4f); sim.Seats[0].Yaw = -90f; }
                return new[] { new Pad { Ready = t < 4f, Fire = t > 1f && t < 3.5f && t % 0.9f < 0.1f }, default };
            default: return new[] { a.Think(Dt), b.Think(Dt) };
        }
    }

    static void Stats()
    {
        foreach (var (x, y) in new[] { (0f, 0f), (0.5f, 0.5f), (1f, 1f), (1f, 0f), (0f, 1f), (0.5f, 1f) })
        {
            int first = 0, second = 0, knives = 0, cuts = 0, blocks = 0, parries = 0, broken = 0, clashes = 0; float long_ = 0f, left = 0f; const int games = 40;
            for (int g = 0; g < games; g++)
            {
                var sim = new HushSim(g) { Phase = Phase.Boarding, Clock = Rules.TrainSeconds }; Brain a = new Brain(sim, 0, x, g), b = new Brain(sim, 1, y, g + 50);
                int seen = 0;
                while (sim.Outcome == 0) { sim.Step(a.Think(Dt), b.Think(Dt), Dt); for (; seen < sim.MomentCount; seen++) switch (sim.Moments[seen % HushSim.Kept].Kind) { case Happening.Cut: cuts++; break; case Happening.Blocked: blocks++; break; case Happening.Parried: parries++; break; case Happening.Broken: broken++; break; case Happening.Clash: clashes++; break; } }
                if (sim.Outcome == 1) first++; if (sim.Outcome == 2) second++; if (sim.How == How.Knifed) knives++; long_ += sim.RideT; left += Mathf.Max(sim.Seats[0].Health, sim.Seats[1].Health);
            }
            Console.WriteLine($"{x} against {y}: {first}-{second}, {knives} of {games} to the end, {long_ / games:0.0} s, {left / games:0} left; each: {cuts / (float)games:0.0} cuts, {blocks / (float)games:0.0} blocked, {parries / (float)games:0.0} turned, {broken / (float)games:0.0} broken, {clashes / (float)games:0.0} met");
        }
    }

    static void Main(string[] args)
    {
        string what = args.Length > 0 ? args[0] : "fight";
        if (what == "stats") { Stats(); return; }
        float A(int i, float or) => args.Length > i ? float.Parse(args[i], CultureInfo.InvariantCulture) : or;
        float from = A(1, 3f), rate = A(3, 30f); int count = (int)A(2, 1f), who = (int)A(4, 0f);
        string work = Path.Combine(Folder(), "..", "..", "Art", "Hush", "work", "frames");
        var rest = JsonSerializer.Deserialize<Dictionary<string, float[][]>>(File.ReadAllText(Path.Combine(work, "rest.json"))).ToDictionary(k => k.Key, k => k.Value.Select(v => new Vector3(v[0], v[1], v[2])).ToArray());

        bool station = what == "station" || what == "quiet" || what == "tell";
        var sim = new HushSim(4); if (!station) { sim.Phase = Phase.Boarding; sim.Clock = Rules.TrainSeconds; }
        Brain one = new Brain(sim, 0, 0.8f, 11), two = new Brain(sim, 1, 0.8f, 12);
        if (what == "down") sim.Seats[1].Health = 60f;
        var state = new HushState(); var eye = new HushEye(); var riders = new HushRiders(); float after = 0f;
        Body Make(int i, string kind) => new Body(kind, rest[kind], Coats[(i * 7 + 3) % Coats.Length], Legs[i * 3 % Legs.Length], Hairs[i * 5 % Hairs.Length], Skins[i * 7 % Skins.Length], Extras[i % Extras.Length]);
        var crowd = Enumerable.Range(0, Rules.People).Select(i => Make(i, station && i >= Rules.Sitters && i < Rules.Sitters + Rules.Police ? "Police" : Kinds[(i * 5 + i / 8) % Kinds.Length])).ToArray();
        var players = new[] { new Body("Agent", rest["Agent"], "24252b", "191a1f", "17110e", "e0ae8a", "e6453c"), new Body("Shadow", rest["Shadow"], "24252b", "191a1f", "2a1610", "e8bc9c", "3c82f0") };
        float[] face = { sim.Seats[0].Yaw, sim.Seats[1].Yaw };

        var made = new List<string>(); float next = from;
        for (int n = 0; made.Count < count && n < 60 * 110; n++)
        {
            float t = station ? sim.Time : sim.RideT - HushSim.DrawTime;
            if (station && t < 0.1f) face = new[] { sim.Seats[0].Yaw, sim.Seats[1].Yaw };
            var pads = sim.Outcome != 0 || t < 0f && !station ? new Pad[2] : Script(what, t, sim, one, two);
            sim.Step(pads[0], pads[1], Dt); state.Take(sim, 1f);
            if (sim.Outcome != 0) after += Dt;
            var s = new StringBuilder(); var bodies = new List<string>();
            for (int i = 0; i < 2; i++)
            {
                var seat = state.Seats[i]; float yaw = seat.Yaw;
                if (station && seat.Ready < 0.05f && seat.SinceShot > 0.9f && seat.Act != Act.Cut) yaw = face[i] = Geo.Wrap(face[i] + Geo.Wrap((seat.Vel.sqrMagnitude > 0.16f ? Geo.YawOf(seat.Vel) : face[i]) - face[i]) * (1f - Mathf.Exp(-9f * Dt))); else face[i] = yaw;
                var p = players[i]; p.Place(Geo.Up(seat.At, 0f), yaw, Dt); var rock = Carriage.Rock(state.Time);
                bool lost = !state.Going && state.Outcome == 2 - i;
                if (state.Riding) p.Pose.Knifer(seat, p.Way, p.Speed, p.Far, state.Time, new Vector2(Vector2.Dot(rock, Geo.RightOf(yaw)), Vector2.Dot(rock, Geo.Heading(yaw))), state.RideT, !state.Going && !lost ? after : 0f, Dt);
                else p.Pose.Gunman(seat, Geo.Wrap(seat.Yaw - yaw), p.Way, p.Speed, p.Far, state.Time, lost ? after : 0f, state.How == How.Caught, Dt);
                bodies.Add(p.Write(state.Riding ? !state.Going && (lost || after > 0.75f) ? null : "Knife" : seat.Act == Act.Cut ? "Knife" : seat.Ready > 0.06f || seat.SinceShot < 0.75f ? "Gun" : null));
            }
            if (!state.Going && after > 0.35f && state.How != How.NextStop) eye.Leave(state, players[state.Outcome == 1 ? 1 : 0].At, players[state.Outcome == 1 ? 0 : 1].At, after, Dt); else eye.Update(state, who, Dt);
            var (look, me) = (Geo.Flat(eye.At), state.Seats[who].At);
            if (state.Riding)
            {
                riders.Update(state, Dt);
                for (int i = 0; i < riders.All.Length; i++)
                {
                    var r = riders.All[i]; var b = crowd[i < Rules.Sitters ? i : i + Rules.Police]; b.Place(Geo.Up(r.At, 0f), r.Seat.Yaw, Dt);
                    var d = riders.Doing(r, state.Time, b.Pose.Size, b.Way, b.Speed, b.Far); b.Pose.Person(d, Dt);
                    if (!HushEye.InTheWay(look, r.At)) bodies.Add(b.Write(d.Reads ? "Paper" : d.Mood == Mood.Phone ? "Phone" : null));
                }
            }
            else for (int i = 0; i < Rules.People; i++)
            {
                var f = state.People[i]; if (f.Gone || f.Up > 0f) continue; var b = crowd[i]; b.Place(Geo.Up(f.At, 0f), f.Yaw, Dt);
                b.Pose.Person(new HushPose.Doing { Way = b.Way, Speed = b.Speed, Far = b.Far, Look = Geo.Wrap(f.Gaze - f.Yaw), Time = state.Time, Own = i * 0.618f % 1f, Mood = f.Mood, Sits = f.Sits, Points = f.Mood == Mood.Telling && b.Speed < 0.4f && (i < Rules.Sitters || i >= Rules.Sitters + Rules.Police) }, Dt);
                if (!(Geo.Off(f.At, look, me, out float along) < 0.36f && along < 0.8f)) bodies.Add(b.Write(f.Mood == Mood.Phone ? "Phone" : null));
            }
            if (t + 1e-4f < next) continue;
            next += 1f / rate;
            var turn = eye.Turn;
            made.Add($"{{\"who\":{who},\"eye\":[{P(eye.At)},{Q(turn)},{N(eye.Zoom)}],\"ride\":{(state.Riding ? "true" : "false")},\"dark\":{(state.Dark ? 1 : 0)},\"time\":{N(state.Time)},\"act\":\"{state.Seats[0].Act} {state.Seats[1].Act}\",\"train\":{L(state.TrainSide, state.TrainT)},\"bodies\":[{string.Join(",", bodies)}]}}");
        }
        File.WriteAllText(Path.Combine(work, "frames.json"), "[" + string.Join(",\n", made) + "]");
        Console.WriteLine($"{made.Count} frames of {what}");
    }
}
