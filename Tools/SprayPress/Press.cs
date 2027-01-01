// Spray Rush without Unity (see press.js).
//   dotnet run -c Release -- check [site]                              are the maps sound, and does everything that moves behave?
//   dotnet run -c Release -- <site> <folder> <width> <height> <seconds of two bots painting first> <x,y,z,yaw,pitch> ...
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using Debug = UnityEngine.Debug;

static class Press
{
    const float Dt = 1f / 60f;
    static int wrong;

    static int Main(string[] args)
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        Resources.Folder = Path.Combine(Application.dataPath, "Resources");
        if (args[0] == "cells") { foreach (SpraySite s in Enum.GetValues(typeof(SpraySite))) if (s != 0) File.WriteAllBytes(Path.Combine(args[1], s + ".cells"), SprayMap.Build(s, 1).Grid.Cells); return 0; }
        if (args[0] != "check") { Shoot(args); return 0; }
        foreach (SpraySite s in Enum.GetValues(typeof(SpraySite))) if (args.Length < 2 || args[1].Equals(s.ToString(), StringComparison.OrdinalIgnoreCase)) Check(s);
        return wrong > 0 ? 1 : 0;
    }

    static void Must(bool ok, string what) { if (ok) return; wrong++; if (wrong < 40) Console.WriteLine("  WRONG: " + what); }

    static void Check(SpraySite site)
    {
        var clock = Stopwatch.StartNew();
        var map = SprayMap.Build(site, 7);
        long built = clock.ElapsedMilliseconds;
        float reach = map.Nav.Reachable(map.Spawns[0], map.Spawns[1]);
        int paint = Enumerable.Range(0, map.Grid.Cells.Length).Count(map.Grid.Paintable);
        Console.WriteLine($"{site}: built in {built} ms, {reach:P1} of {map.Nav.Spots.Count} places in reach, {map.Movers.Count} things move, {map.Vents.Count} vents");
        Must(reach >= 0.9f, "not enough of it can be reached");
        Must(!map.Blocked(map.Spawns[0], SprayRunner.Half, SprayRunner.Height) && !map.Blocked(map.Spawns[1], SprayRunner.Half, SprayRunner.Height), "no room to start");
        for (int y = 0; y < SprayMap.Tall; y++) for (int z = 0; z < SprayMap.Size; z++) for (int x = 0; x < SprayMap.Size; x++)
            if (map.Grid.At(x, y, z) != map.Grid.At(SprayMap.Size - 1 - x, y, SprayMap.Size - 1 - z)) { Must(false, $"not the same for both at {x} {y} {z}"); return; }
        Clear(map);
        Ride(site);
        if (site == SpraySite.Factory) Blown();
        Send(site);
        Bombs(site);
        Wander(site);
        Rounds(site);
    }

    /// <summary>Does anything that moves go through the town, or through something else that moves?</summary>
    static void Clear(SprayMap map)
    {
        var bad = new HashSet<string>();
        float fastest = 0f;
        for (float t = 0f; t < 60f; t += 0.05f)
        {
            map.Move(0.05f);
            for (int i = 0; i < map.Movers.Count; i++)
            {
                var m = map.Movers[i];
                fastest = Mathf.Max(fastest, m.Speed.magnitude);
                if (!m.Solid) continue;
                for (int y = 0; y < m.Grid.H; y++) for (int z = 0; z < m.Grid.D; z++) for (int x = 0; x < m.Grid.W; x++)
                {
                    if (!m.Grid.Solid(x, y, z)) continue;
                    var at = m.At + new Vector3(x + 0.5f, y + 0.01f, z + 0.5f);
                    if (map.Grid.Blocked(at, 0.49f, 0.98f)) bad.Add($"mover {i} goes through the town at {Mathf.FloorToInt(at.x)} {Mathf.FloorToInt(at.y)} {Mathf.FloorToInt(at.z)}");
                    for (int j = i + 1; j < map.Movers.Count; j++) if (map.Movers[j].Solid && map.Movers[j].Grid.Blocked(at - map.Movers[j].At, 0.49f, 0.98f)) bad.Add($"movers {i} and {j} meet");
                }
            }
        }
        foreach (string b in bad.Take(12)) Must(false, b);
        if (map.Movers.Count > 0) Console.WriteLine($"  fastest: {fastest:F1} a second");
    }

    /// <summary>Stand on each thing that moves: does it take you along?</summary>
    static void Ride(SpraySite site)
    {
        int n = SprayMap.Build(site, 7).Movers.Count;
        for (int i = 0; i < n; i++)
            foreach (float dt in new[] { 1f / 144f, 1f / 60f, 1f / 24f })
            {
                var map = SprayMap.Build(site, 7);
                var m = map.Movers[i];
                if (!m.Solid || site == SpraySite.Docks && i > 1 || site == SpraySite.Yard && i >= 8) break; // the trolley goes under the crane's bars, and trains come over the track
                map.Move(0.01f); // where it goes from
                while (site == SpraySite.Yard && m.Speed.z != 0f && (m.At.z < 5f || m.At.z > 20f)) map.Move(dt);
                int x = m.Grid.W / 2, z = site == SpraySite.Docks ? 0 : m.Grid.D / 2, y = m.Grid.H; // in the middle of the container the trolley gets you on the head
                while (!m.Grid.Solid(x, y - 1, z)) y--;
                var runner = new SprayRunner(map, m.At + new Vector3(x + 0.5f, y + 0.02f, z + 0.5f));
                Vector3 start = runner.Feet - m.At;
                float worst = 0f, rode = 0f;
                for (float t = 0f; t < 25f; t += dt)
                {
                    map.Move(dt);
                    var did = runner.Step(default, 0f, dt);
                    if (t < 0.5f) { start = runner.Feet - m.At; continue; }
                    if (runner.On != m) { if (Environment.GetEnvironmentVariable("TRACE") != null) Console.WriteLine($"    {i} at {1f / dt:F0} fps: off at {t:F2} s, {did}, feet {runner.Feet.x:F2} {runner.Feet.y:F2} {runner.Feet.z:F2}, its corner {m.At.x:F2} {m.At.y:F2} {m.At.z:F2}"); break; }
                    if (Environment.GetEnvironmentVariable("TRACE") != null && (runner.Feet - m.At - start).magnitude > worst + 0.05f) Console.WriteLine($"    {i} at {1f / dt:F0} fps: {t:F2} s, slipped {runner.Feet - m.At - start}, {did}, feet {runner.Feet.x:F2} {runner.Feet.y:F2} {runner.Feet.z:F2}, speed {m.Speed}");
                    rode = t;
                    if (SprayNet.Outside(m.At.z + z, SprayMap.Size) < 0f) worst = Mathf.Max(worst, (runner.Feet - m.At - start).magnitude);
                }
                if (i % 2 == 0 && dt == 1f / 60f && (i < 4 || i == n - 2)) Console.WriteLine($"  riding {i}: for {rode:F1} s, slipped {worst:F3}");
                Must(rode > (site == SpraySite.Yard ? 1f : 24f), $"thrown off mover {i} after {rode:F1} s at {1f / dt:F0} fps");
                Must(worst < 0.02f, $"slipped {worst:F2} on mover {i} at {1f / dt:F0} fps");
            }
    }

    /// <summary>Does an online joiner get to see the same blocks and paint?</summary>
    static void Send(SpraySite site)
    {
        var map = SprayMap.Build(site, 7);
        var luck = new System.Random(1);
        int bytes = 0, off = 0;
        void Pass(VoxelView from, VoxelView to)
        {
            var stream = new MemoryStream();
            from.Write(new BinaryWriter(stream));
            bytes += (int)stream.Length;
            stream.Position = 0;
            to.Read(new BinaryReader(stream));
            Must(stream.Position == stream.Length, "the joiner reads less than was sent");
            Must(to.Grid.W == from.Grid.W && to.Grid.H == from.Grid.H && to.Grid.D == from.Grid.D, "the joiner has another size");
            off += Enumerable.Range(0, from.Grid.Cells.Length).Count(i => from.Grid.Cells[i] != to.Grid.Cells[i]);
        }
        var host = new List<VoxelView>(); var joiner = new List<VoxelView>();
        for (int i = -1; i < map.Movers.Count; i++)
        {
            var v = new GameObject("Host").AddComponent<VoxelView>();
            if (i < 0) v.Show(map.Grid, site); else v.ShowMoving(map.Movers[i].Grid, site);
            host.Add(v); joiner.Add(new GameObject("Joiner").AddComponent<VoxelView>());
        }
        for (int round = 0; round < 3; round++)
        {
            bytes = 0;
            for (int i = 0; i < host.Count; i++)
            {
                for (int k = 0; k < 200; k++) { int at = luck.Next(host[i].Grid.Cells.Length); if (host[i].Grid.Paint(at, luck.Next(2))) host[i].Repaint(at); }
                Pass(host[i], joiner[i]);
            }
        }
        Must(off == 0, $"the joiner has {off} blocks wrong");
        Console.WriteLine($"  sent to a joiner: {bytes / 1024} kB before it's compressed, {off} blocks wrong");
    }

    /// <summary>Do the paint bombs lie fair and in reach, can they be taken, and do they paint what they should when thrown?</summary>
    static void Bombs(SpraySite site)
    {
        int least = int.MaxValue, most = 0, sum = 0, n = 0, net = 0;
        float slowest = 0f, total = 0f;
        for (int seed = 0; seed < 12; seed++)
        {
            var map = SprayMap.Build(site, 7 + seed);
            var town = new GameObject("City").AddComponent<VoxelView>();
            town.Show(map.Grid, site);
            var bombs = new SprayBombs(map, seed);
            Must(bombs.Places.Count == 4, $"{bombs.Places.Count} places for bombs");
            foreach (var p in bombs.Places)
            {
                Must(bombs.Places.Exists(o => (o.At - new Vector3(SprayMap.Size - p.At.x, p.At.y, SprayMap.Size - p.At.z)).magnitude < 0.01f), $"the bomb at {p.At} has no twin");
                Must(!map.Blocked(p.At + Vector3.up * 0.01f, SprayRunner.Half, SprayRunner.Height), $"no room at the bomb at {p.At}");
            }
            // Take them: no more than we can carry, and they come back.
            var away = new Vector3(-50f, 0f, 0f);
            for (int i = 0; i < 3; i++) bombs.Move(Dt, bombs.Places[i].At, away);
            Must(bombs.Held[0] == SprayBombs.Most && bombs.Held[1] == 0 && bombs.Places.Count(p => !p.There) == SprayBombs.Most, "a player has the wrong number of bombs");
            bombs.Move(SprayBombs.Back + 0.1f, away, away);
            Must(bombs.Places.All(p => p.There), "a bomb doesn't come back");

            var painted = new List<(SprayMover On, int Index)>();
            int said = -1;
            Vector3 burst = default;
            bombs.Painted += (on, index) => { painted.Add((on, index)); if (on == null) town.Repaint(index); };
            bombs.Burst += (t, k) => { said = k; burst = t.At; };
            var luck = new System.Random(seed);
            for (int k = 0; k < 20; k++)
            {
                var spot = map.Nav.Spots[luck.Next(map.Nav.Spots.Count)];
                int who = k % 2;
                bombs.Held[who] = 1;
                painted.Clear(); said = -1;
                int before = map.Painted(who), other = map.Painted(1 - who);
                var eye = spot + Vector3.up * SprayPlayer.EyeHeight;
                var way = Quaternion.Euler((float)luck.NextDouble() * 70f - 20f, (float)luck.NextDouble() * 360f, 0f) * Vector3.forward;
                Must(bombs.Throw(who, eye, way) != null && bombs.Throw(who, eye, way) == null, "one bomb can't be thrown exactly once");
                var clock = new Stopwatch();
                for (float t = 0f; t < 6f && bombs.InAir.Count > 0; t += Dt)
                {
                    clock.Restart();
                    bombs.Move(Dt, away, away);
                    slowest = Mathf.Max(slowest, (float)clock.Elapsed.TotalMilliseconds);
                }
                Must(bombs.InAir.Count == 0, "a bomb never comes down");
                if (said < 0) continue; // off past the net
                total += 1f;
                Must(said == painted.Count && map.Painted(who) - before == said, $"a bomb says {said}, but painted {painted.Count} and the score went up by {map.Painted(who) - before}");
                Must(map.Painted(1 - who) <= other, "a bomb paints for the rival");
                foreach (var (on, index) in painted)
                {
                    var grid = on != null ? on.Grid : map.Grid;
                    var at = new Vector3(index % grid.W + 0.5f, index / (grid.W * grid.D) + 0.5f, index / grid.W % grid.D + 0.5f) + (on != null ? on.At : Vector3.zero);
                    Must((at - burst).magnitude <= SprayBombs.Radius + 0.01f, "a bomb paints too far off");
                }
                if (burst.y < 2f) { net++; continue; }
                least = Mathf.Min(least, said); most = Mathf.Max(most, said); sum += said; n++;
            }
        }
        Console.WriteLine($"  paint bombs: {total} thrown anywhere, {net} of them down the street; the others painted {least} to {most} blocks, {sum / (float)Mathf.Max(1, n):F0} on average; slowest frame {slowest:F1} ms");
        Must(most > 15, "the bombs hardly paint anything");
    }

    /// <summary>The factory: do the vents blow, and do the belts carry?</summary>
    static void Blown()
    {
        var map = SprayMap.Build(SpraySite.Factory, 7);
        foreach (var at in map.Vents)
        {
            var runner = new SprayRunner(map, at + Vector3.up * 0.1f);
            float when = -1f, high = 0f;
            for (float t = 0f; t < 6f && !(when >= 0f && runner.Grounded); t += Dt)
            {
                map.Move(Dt);
                if ((runner.Step(default, 0f, Dt) & SprayRunner.Did.Puff) != 0 && when < 0f) when = t;
                high = Mathf.Max(high, runner.Feet.y - at.y);
            }
            int spot = map.Nav.SpotUnder(at + Vector3.up * 0.1f);
            Console.WriteLine($"  vent at {at}: blew after {when:F1} s, {high:F1} up; the bot knows {(spot < 0 ? 0 : map.Nav.Edges[spot].Count)} ways from there");
            Must(when >= 0f && high > 12f, "a vent doesn't blow");

            // And a bot that's on it lets itself be blown.
            var fresh = SprayMap.Build(SpraySite.Factory, 7);
            var me = Two(fresh, 5)[0];
            me.Runner.Place(at + Vector3.up * 0.1f);
            float t2 = 0f;
            for (; t2 < 8f && me.Puffs == 0; t2 += Dt) { fresh.Move(Dt); Turn(fresh, me); }
            Must(me.Puffs > 0, "a bot on a vent isn't blown up");
        }
        foreach (var from in new[] { new Vector3(4f, 11.1f, 21.5f), new Vector3(18.5f, 8f, 4.5f) })
        {
            var runner = new SprayRunner(map, from);
            for (float t = 0f; t < 1f; t += Dt) runner.Step(default, 0f, Dt);
            Console.WriteLine($"  the belt took us from {from} to {runner.Feet} in a second");
            Must((runner.Feet - from).magnitude > 2.5f, "a belt doesn't carry");
        }
    }

    /// <summary>People running about without a plan: nobody gets stuck in anything or lost.</summary>
    static void Wander(SpraySite site)
    {
        int stuck = 0, longest = 0, knocks = 0, puffs = 0, nets = 0, bounces = 0;
        float rode = 0f, highest = 0f, lowest = 99f;
        for (int seed = 0; seed < 40; seed++)
        {
            var map = SprayMap.Build(site, 7);
            var luck = new System.Random(seed);
            var spots = map.Nav.Spots;
            var runner = new SprayRunner(map, spots[luck.Next(spots.Count)]);
            var rides = map.Movers.Where(m => m.Solid && (site != SpraySite.Yard || m.Speed == Vector3.zero)).ToList();
            if (seed % 2 == 1 && site != SpraySite.Yard && rides.Count > 0) { var m = rides[luck.Next(rides.Count)]; runner.Place(m.At + new Vector3(m.Grid.W * 0.5f, m.Grid.H + 0.1f, m.Grid.D * 0.5f)); }
            var input = new FpsInput();
            float yaw = 0f, until = 0f;
            int inside = 0;
            for (float t = 0f, dt; t < 60f; t += dt)
            {
                dt = seed % 4 == 0 ? 1f / 144f : seed % 4 == 1 ? (float)luck.NextDouble() * 0.09f + 0.004f : 1f / 60f;
                if (t > until)
                {
                    until = t + (float)luck.NextDouble() * 1.5f;
                    yaw = (float)luck.NextDouble() * 360f;
                    input.Move = luck.Next(5) == 0 ? Vector2.zero : new Vector2(0f, 1f);
                }
                input.Jump = luck.Next(20) == 0;
                input.JumpHeld = luck.Next(3) != 0;
                map.Move(dt);
                var did = runner.Step(input, yaw, dt);
                var f = runner.Feet;
                if (float.IsNaN(f.x + f.y + f.z) || f.y < -1f || f.y > 45f || SprayNet.Outside(f.x, SprayMap.Size) > SprayNet.Reach + 0.3f || SprayNet.Outside(f.z, SprayMap.Size) > SprayNet.Reach + 0.3f) { Must(false, $"wanderer {seed} is at {f.x:F1} {f.y:F1} {f.z:F1} after {t:F1} s"); break; }
                inside = map.Blocked(f, SprayRunner.Half - 0.02f, SprayRunner.Height - 0.02f) ? inside + 1 : 0;
                if (inside > 0) stuck++;
                longest = Mathf.Max(longest, inside);
                if (inside == 1) Must(false, $"wanderer {seed} is inside something at {f.x:F2} {f.y:F2} {f.z:F2} after {t:F1} s ({did}, on {(runner.On == null ? -1 : map.Movers.IndexOf(runner.On))})");
                if ((did & SprayRunner.Did.Knock) != 0) knocks++;
                if ((did & SprayRunner.Did.Puff) != 0) puffs++;
                if ((did & SprayRunner.Did.Net) != 0) nets++;
                if ((did & SprayRunner.Did.Bounce) != 0) bounces++;
                if (runner.On != null) rode += dt;
                highest = Mathf.Max(highest, f.y); lowest = Mathf.Min(lowest, f.y);
            }
        }
        Console.WriteLine($"  40 minutes of wandering: {nets} times in the net, {bounces} on pads, {puffs} on vents, {knocks} knocked over, {rode:F0} s on something that moves, between {lowest:F1} and {highest:F1} high, inside something for {stuck} frames");
    }

    // ---------------------------------------------------------------- two bots

    sealed class Painter
    {
        public SprayRunner Runner; public SprayBot Bot; public SprayBombs Bombs; public int Threw; public bool Aimed; public float Yaw, Pitch, Cooldown; public int Who, Knocks, Puffs; public float Still, StillFor;
        public Vector3 Last;
        public Vector3 Eye => Runner.Feet + Vector3.up * SprayPlayer.EyeHeight;
    }

    static Painter[] Two(SprayMap map, int seed)
    {
        var all = new Painter[2];
        var bombs = new SprayBombs(map, seed);
        for (int p = 0; p < 2; p++)
        {
            var me = all[p] = new Painter { Who = p, Bombs = bombs, Runner = new SprayRunner(map, map.Spawns[p]) };
            var middle = new Vector3(SprayMap.Size * 0.5f, 0, SprayMap.Size * 0.5f) - map.Spawns[p];
            me.Yaw = Mathf.Atan2(middle.x, middle.z) * Mathf.Rad2Deg;
            me.Bot = new SprayBot(map, me.Runner, bombs, p, seed * 2 + p);
        }
        return all;
    }

    /// <summary>As in SprayPlayer.Update.</summary>
    static void Turn(SprayMap map, Painter me, Action<int> painted = null)
    {
        var input = me.Bot.Think(me.Eye, me.Yaw, me.Pitch, Dt);
        me.Yaw = Mathf.Repeat(me.Yaw + input.Look.x, 360f);
        me.Pitch = Mathf.Clamp(me.Pitch + input.Look.y, -88f, 88f);
        var did = me.Runner.Step(input, me.Yaw, Dt);
        if ((did & SprayRunner.Did.Knock) != 0) me.Knocks++;
        if ((did & SprayRunner.Did.Puff) != 0) me.Puffs++;
        me.Cooldown -= Dt;
        if (input.Aim && !me.Aimed && me.Bombs.Throw(me.Who, me.Eye, Quaternion.Euler(-me.Pitch, me.Yaw, 0) * Vector3.forward) != null) me.Threw++;
        me.Aimed = input.Aim;
        if ((me.Runner.Feet - me.Last).magnitude > 1f) { me.Last = me.Runner.Feet; me.StillFor = 0f; }
        me.StillFor += Dt;
        me.Still = Mathf.Max(me.Still, me.StillFor);
        if (Environment.GetEnvironmentVariable("TRACE") != null && me.StillFor > 5f && me.StillFor < 5f + Dt) Console.WriteLine($"    a bot stands still at {me.Runner.Feet.x:F2} {me.Runner.Feet.y:F2} {me.Runner.Feet.z:F2} on {map.Grid.At(Mathf.FloorToInt(me.Runner.Feet.x), Mathf.FloorToInt(me.Runner.Feet.y - 0.1f), Mathf.FloorToInt(me.Runner.Feet.z))}, grounded {me.Runner.Grounded}, spot {map.Nav.SpotUnder(me.Runner.Feet)}, wants {input.Move}, fires {input.Fire}, {Doing(map, me)}");
        if (Environment.GetEnvironmentVariable("TRACE") == "2" && me.StillFor > 5f && me.StillFor < 6.2f && (int)(me.StillFor * 60f) % 6 == 0) Console.WriteLine($"      {me.StillFor:F2} {me.Runner.Feet.x:F2} {me.Runner.Feet.y:F2} {me.Runner.Feet.z:F2} v {me.Runner.Velocity} ground {me.Runner.Grounded} jump {input.Jump} yaw {me.Yaw:F0} wants {input.Move} {Doing(map, me)}");
        if (!input.Fire || me.Cooldown > 0f) return;
        me.Cooldown = 0.09f;
        var way = Quaternion.Euler(-me.Pitch, me.Yaw, 0) * Vector3.forward;
        if (map.Raycast(me.Eye, way, SprayPlayer.Range, out var hit, out var on) && (on != null ? on.Grid : map.Grid).Paint(hit.Index, me.Who) && on == null) painted?.Invoke(hit.Index);
    }

    /// <summary>What the bot is trying to do.</summary>
    static string Doing(SprayMap map, Painter me)
    {
        object Its(string f) => typeof(SprayBot).GetField(f, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(me.Bot);
        var route = (List<int>)Its("route");
        int leg = (int)Its("leg");
        if (leg < 1 || leg >= route.Count) return $"leg {leg} of {route.Count}, dive {Its("dive")}";
        return $"leg {leg} of {route.Count}, {map.Nav.Spots[route[leg - 1]]} to {map.Nav.Spots[route[leg]]} by {map.Nav.Edges[route[leg - 1]].FirstOrDefault(e => e.To == route[leg]).Move}, stuck {Its("stuckFor"):F2}";
    }

    static void Rounds(SpraySite site)
    {
        const int rounds = 24;
        int first = 0, knocks = 0, puffs = 0, threw = 0, bombed = 0;
        var scores = new List<int>();
        float still = 0f;
        for (int k = 0; k < rounds; k++)
        {
            var map = SprayMap.Build(site, 100 + k);
            var two = Two(map, k);
            two[0].Bombs.Burst += (t, painted) => bombed += painted;
            for (float t = 0f; t < 60f; t += Dt)
            {
                map.Move(Dt);
                two[0].Bombs.Move(Dt, two[0].Runner.Feet, two[1].Runner.Feet);
                foreach (var p in two) Turn(map, p);
            }
            foreach (var p in two) { scores.Add(map.Painted(p.Who)); knocks += p.Knocks; puffs += p.Puffs; threw += p.Threw; still = Mathf.Max(still, p.Still); }
            if (map.Painted(0) > map.Painted(1)) first++;
        }
        scores.Sort();
        Console.WriteLine($"  {rounds} rounds of bot against bot: {scores[0]} to {scores[scores.Count - 1]} blocks, mostly {scores[scores.Count / 2]}; red won {first}, {knocks} knocked over, {puffs} puffed up, {threw / (rounds * 2f):F1} bombs each that painted {bombed / (float)Mathf.Max(1, threw):F0} blocks, stood still for {still:F1} s at most");
        Must(scores[0] > 60, "a bot hardly painted anything");
        Must(still < 15f, "a bot got stuck");
    }

    // ---------------------------------------------------------------- pictures

    static void Shoot(string[] a)
    {
        var site = (SpraySite)Enum.Parse(typeof(SpraySite), a[0], true);
        Screen.width = int.Parse(a[2]); Screen.height = int.Parse(a[3]);
        float play = float.Parse(a[4]);
        Paper.Begin(a[1]);
        var map = SprayMap.Build(site, 7);
        var town = new GameObject("City").AddComponent<VoxelView>();
        town.Show(map.Grid, site);
        var views = map.Movers.Select(m => { var v = new GameObject("Moving").AddComponent<VoxelView>(); v.ShowMoving(m.Grid, site); return v; }).ToList();
        var sun = new GameObject("Sun");
        sun.transform.rotation = Quaternion.LookRotation(-SprayNight.Of(site).Moon);
        var eye = new GameObject("Eyes").AddComponent<Camera>();
        eye.fieldOfView = 80f; eye.nearClipPlane = 0.08f; eye.farClipPlane = 1200f;
        var c = SprayNight.Of(site).Air;
        eye.backgroundColor = c;
        eye.gameObject.AddComponent<PostFx>().Set(0.25f, 0.62f, 0.22f, 1f, 0f);
        var two = Two(map, 3);
        two[0].Bombs.Painted += (on, index) => { if (on == null) town.Repaint(index); };
        for (float t = 0f; t < play; t += Dt) { map.Move(Dt); two[0].Bombs.Move(Dt, two[0].Runner.Feet, two[1].Runner.Feet); foreach (var p in two) Turn(map, p, town.Repaint); }
        int n = 0;
        foreach (string s in a.Skip(5))
        {
            var v = s.Split(',').Select(float.Parse).ToArray();
            if (v.Length > 5) map.Move(v[5]);
            for (int i = 0; i < views.Count; i++)
            {
                var m = map.Movers[i];
                Vector3 half = new Vector3(m.Grid.W, m.Grid.H, m.Grid.D) * 0.5f;
                var turn = Quaternion.Euler(0f, 0f, m.Turned);
                views[i].transform.SetPositionAndRotation(m.At + half - turn * half, turn);
                views[i].Repaint(0);
            }
            foreach (var view in views.Append(town)) GameObject.Say(view, "LateUpdate");
            eye.transform.position = new Vector3(v[0], v[1], v[2]);
            eye.transform.rotation = Quaternion.Euler(-v[4], v[3], 0f);
            eye.fieldOfView = v.Length > 6 ? v[6] : 80f;
            Paper.Shoot(eye, $"{site}-{n++}", s);
        }
        Paper.End(site.ToString());
    }
}
