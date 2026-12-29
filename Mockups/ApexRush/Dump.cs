using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Racing.Procedural;
using Racing.Sim;
using UnityEngine;

/// <summary>Writes a circuit down for the browser: all its meshes, and a race on it.</summary>
static class Dump
{
    static readonly System.Globalization.CultureInfo Plain = System.Globalization.CultureInfo.InvariantCulture;
    static string N(float v) => v.ToString("0.###", Plain);
    static string N(Vector3 v) => $"[{N(v.x)},{N(v.y)},{N(v.z)}]";

    public static void Write(Track track, Layout layout, string folder)
    {
        World world = World.For(track, layout.key);
        world?.Prepare();
        List<Piece> pieces = TrackMesh.Build(track);
        pieces.AddRange(world != null ? world.Build() : CityMesh.Build(track));
        if (layout.key == "city")
            for (int i = 0; i < 3; i++) pieces.Add(new Piece { name = "Body" + i, surface = (Surface)20, mesh = CarMesh.Body(i) });
        if (layout.key == "city")
        {
            pieces.Add(new Piece { name = "Wheel", surface = (Surface)20, mesh = CarMesh.Wheel() });
            pieces.Add(new Piece { name = "Flame", surface = (Surface)20, mesh = CarMesh.Flame() });
            pieces.Add(new Piece { name = "CarBeams", surface = (Surface)20, mesh = CarMesh.Beams() });
            pieces.Add(new Piece { name = "HeadGlare", surface = (Surface)20, mesh = CarMesh.Glare(true) });
            pieces.Add(new Piece { name = "TailGlare", surface = (Surface)20, mesh = CarMesh.Glare(false) });
            pieces.Add(new Piece { name = "Box", surface = (Surface)20, mesh = ItemMesh.Box() });
        }

        var json = new StringBuilder("{");
        json.Append($"\"key\":\"{layout.key}\",\"name\":\"{layout.name}\",\"length\":{N(track.Length)},\"corner\":[{N(CityMesh.Corner(track).x)},{N(CityMesh.Corner(track).y)}],\"pieces\":[");
        long vertices = 0, triangles = 0;
        using (var file = new BinaryWriter(new BufferedStream(File.Create(Path.Combine(folder, layout.key + ".bin")))))
        {
            for (int i = 0; i < pieces.Count; i++)
            {
                MeshData m = pieces[i].mesh;
                Vector3 min = m.Vertices[0], max = min;
                for (int k = 0; k < m.Vertices.Count; k++)
                {
                    Vector3 p = m.Vertices[k], n = m.Normals[k];
                    min = Vector3.Min(min, p); max = Vector3.Max(max, p);
                    file.Write(p.x); file.Write(p.y); file.Write(p.z);
                    file.Write((sbyte)Math.Clamp(n.x * 127, -127, 127)); file.Write((sbyte)Math.Clamp(n.y * 127, -127, 127)); file.Write((sbyte)Math.Clamp(n.z * 127, -127, 127)); file.Write((sbyte)0);
                    Color32 c = m.Colors[k];
                    file.Write(c.r); file.Write(c.g); file.Write(c.b); file.Write(c.a);
                    foreach (Vector4 v in new[] { m.First[k], m.Second[k], m.Third[k] }) for (int j = 0; j < 4; j++) file.Write(v[j]);
                }
                foreach (int t in m.Triangles) file.Write(t);
                json.Append(i > 0 ? "," : "").Append($"{{\"name\":\"{pieces[i].name}\",\"surface\":{(int)pieces[i].surface},\"vertices\":{m.Vertices.Count},\"indices\":{m.Triangles.Count},\"min\":{N(min)},\"max\":{N(max)}}}");
                vertices += m.Vertices.Count;
                triangles += m.Triangles.Count / 3;
            }
        }
        json.Append("],\"road\":[");
        for (int i = 0; i < track.Frames.Length; i += 4) json.Append(i > 0 ? "," : "").Append(N(track.Frames[i].pos));
        json.Append("],\"lanes\":[");
        foreach (var fork in track.Forks)
        {
            json.Append(fork.Lane > 1 ? "," : "").Append($"{{\"name\":\"{fork.Name}\",\"points\":[");
            for (float s = fork.From; s <= fork.To; s += 8f) json.Append(s > fork.From ? "," : "").Append(N(track.At(fork.Lane, s).pos));
            json.Append("]}");
        }
        json.Append("],\"crests\":[").Append(string.Join(",", layout.crests.Select(c => N(track.At(c.x * track.Length).pos))));
        json.Append("],\"boxes\":[").Append(string.Join(",", Items.Layout(track).Select(b => N(track.At(b.lane, b.s).Point(b.x, 1.25f)))));
        json.Append("],\"lamps\":[").Append(world == null ? "" : string.Join(",", world.Lamps.Select(l => $"[{N(l.at.x)},{N(l.at.y)},{N(l.at.z)},{N(l.reach)},{N(l.color.r)},{N(l.color.g)},{N(l.color.b)}]")));
        // The whole field at rest at places all along every road, to point a camera at.
        json.Append("],\"stages\":[");
        bool first = true;
        foreach (var (lane, from, to) in new[] { (0, 40f, track.Length) }.Concat(track.Forks.Select(f => (f.Lane, f.Nose + 20, f.Rejoin - 20))))
            for (float s = from; s < to; s += lane == 0 ? 30f : 15f)
            {
                json.Append(first ? "" : ",").Append($"{{\"lane\":{lane},\"s\":{N(s)},\"frame\":{Reel.Stage(track, lane, s)}}}");
                first = false;
            }
        json.Append("],\"race\":").Append(Reel.Record(track)).Append("}");
        File.WriteAllText(Path.Combine(folder, layout.key + ".json"), json.ToString());
        Console.WriteLine($"{layout.name}: {vertices} vertices, {triangles} triangles, {pieces.Count} pieces");
    }
}

/// <summary>A race between the game's own drivers, seen from behind the first player's car, as numbers.</summary>
static class Reel
{
    const float Fps = 30f;

    static float Damp(float from, float to, float rate, float dt) => Mathf.Lerp(from, to, 1 - Mathf.Exp(-rate * dt));

    public static string Record(Track track)
    {
        // The seed whose first player takes most side lanes and jumps on the first lap.
        int best = 1, most = -1;
        for (int seed = 1; seed <= 24; seed++)
        {
            var lanes = new HashSet<int>();
            bool warped = false;
            Run(track, seed, (race, _) => { lanes.Add(race.Cars[0].pose.lane); warped |= race.Cars[0].Inside; });
            if (!warped && lanes.Count > most) { most = lanes.Count; best = seed; }
        }
        var text = new StringBuilder("{\"fps\":30,\"frames\":[");
        var cam = new Chase();
        var spin = new float[Race.CarCount]; var flames = new float[Race.CarCount]; var brakes = new float[Race.CarCount]; var was = new float[Race.CarCount];
        bool first = true;
        Run(track, best, (race, dt) =>
        {
            text.Append(first ? "[" : ",[");
            first = false;
            cam.Follow(track, race.Cars[0], dt);
            text.Append(cam);
            for (int i = 0; i < Race.CarCount; i++)
            {
                Car car = race.Cars[i];
                CarPose p = car.pose;
                Frame f = track.At(p.lane, p.progress);
                if (car.Inside) f.pos.y = -9999;
                float c = Mathf.Cos(p.yaw), s = Mathf.Sin(p.yaw);
                Vector3 at = f.Point(p.x, p.y), ahead = f.forward * c + f.right * s, right = f.right * c - f.forward * s, up = f.up;
                // Nose up and lean, as CarView.cs has them.
                (ahead, up) = (ahead * Mathf.Cos(p.pitch) - up * Mathf.Sin(p.pitch), up * Mathf.Cos(p.pitch) + ahead * Mathf.Sin(p.pitch));
                (right, up) = (right * Mathf.Cos(p.roll) - up * Mathf.Sin(p.roll), up * Mathf.Cos(p.roll) + right * Mathf.Sin(p.roll));
                spin[i] = Mathf.Repeat(spin[i] + car.Forward / CarMesh.WheelRadius * dt, Mathf.PI * 2);
                flames[i] = Damp(flames[i], car.IsBoosting ? 1 : 0, car.IsBoosting ? 18f : 9f, dt);
                float slowing = dt > 0 ? (was[i] - car.along) / dt : 0;
                brakes[i] = Damp(brakes[i], car.throttle < 0.1f && slowing > 7f ? 1 : 0, 20f, dt);
                was[i] = car.along;
                void Add(params float[] all) { foreach (float v in all) text.Append(',').Append(v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)); }
                Add(at.x, at.y, at.z, ahead.x, ahead.y, ahead.z, up.x, up.y, up.z, p.x, p.y, track.Wrap(p.progress), p.lane, spin[i], p.wheel, flames[i], brakes[i], car.along, car.Inside ? 0 : TrackMesh.Cover(track, p.lane, track.Wrap(p.progress)), car.Inside ? 1 : 0, f.right.x, f.right.y, f.right.z, f.forward.x, f.forward.y, f.forward.z);
            }
            text.Append(']');
        });
        return text.Append("]}").ToString();
    }

    public static string Stage(Track track, int lane, float s)
    {
        float wide = lane == 0 ? 1f : 0.62f;
        var spots = new (float ahead, float x, float fire)[] { (0, -2.3f, 0), (4.5f, 2.6f, 1), (17f, -4.4f, 0), (24f, 3.9f, 0), (33f, -1.0f, 1), (47f, 4.6f, 0), (58f, -3.6f, 0), (70f, 1.4f, 0) };
        Vector3 from = track.At(lane, s - 6.8f).Point(-0.3f * wide, 2.3f), to = track.At(lane, s + 13f).Point(0.6f * wide, 1.1f), up = Vector3.Lerp(Vector3.up, track.At(lane, s).up, 0.65f);
        var all = new System.Collections.Generic.List<float> { from.x, from.y, from.z, to.x, to.y, to.z, up.x, up.y, up.z, 70f };
        foreach (var (ahead, x, fire) in spots)
        {
            float at = track.Wrap(s + ahead);
            Frame f = track.At(lane, at), g = track.At(lane, track.Wrap(at + 6f));
            Vector3 p = f.Point(x * wide, 0), way = (g.Point(x * wide, 0) - p).normalized;
            float turn = Mathf.Clamp(Vector3.Dot(g.forward - f.forward, f.right) * 2.2f, -0.4f, 0.4f);
            way = (way + f.right * turn * 0.25f).normalized;
            all.AddRange(new[] { p.x, p.y, p.z, way.x, way.y, way.z, f.up.x, f.up.y, f.up.z, x * wide, 0, at, lane, ahead, turn, fire, 0, 75f, TrackMesh.Cover(track, lane, at), 0, f.right.x, f.right.y, f.right.z, f.forward.x, f.forward.y, f.forward.z });
        }
        return "[" + string.Join(",", all.Select(v => v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture))) + "]";
    }

    static void Run(Track track, int seed, Action<Race, float> frame)
    {
        var race = new Race(track, 1f, seed);
        race.Computer[0] = race.Computer[1] = true;
        var idle = new CarInput[Race.Players];
        int every = Mathf.RoundToInt(1 / Fps / Race.Dt);
        for (int i = 0; race.Cars[0].pose.progress < track.Length + 160f && race.Time < 100f; i++)
        {
            race.Step(idle);
            if (i % every == 0) frame(race, every * Race.Dt);
        }
    }

    /// <summary>ChaseCamera.cs, without the shaking.</summary>
    sealed class Chase
    {
        int lane;
        float side, height, look, distance = 6f, fov = 60f, swing;
        Vector3 slipAt, slipTo, position, target, up;

        public void Follow(Track track, Car car, float dt)
        {
            CarPose pose = car.pose;
            if (car.Inside) return; // only races where that doesn't happen are chosen
            if (pose.lane != lane)
            {
                Aim(track, pose, out Vector3 a0, out Vector3 t0);
                CarPose from = pose;
                float was = side;
                from.x = side;
                lane = pose.lane;
                track.Shift(ref from, lane);
                side = pose.x * 0.86f;
                Aim(track, pose, out Vector3 a1, out Vector3 t1);
                slipAt += a0 - a1;
                slipTo += t0 - t1;
            }
            slipAt *= Mathf.Exp(-5f * dt);
            slipTo *= Mathf.Exp(-5f * dt);
            float speed01 = Mathf.Clamp01(car.along / Car.BoostSpeed), slide = car.Slide;
            float aim = car.drifting && !car.airborne ? Mathf.Clamp(car.SlideAngle, -0.7f, 0.7f) : 0;
            swing = Damp(swing, aim, aim == 0 ? 3.5f : 5f, dt);
            track.Walls(lane, pose.progress - distance, side, out float left, out float right, out _, out _);
            side = Damp(side, Mathf.Clamp(pose.x * 0.86f - swing * 2.8f, left + 0.8f, right - 0.8f), 9f, dt);
            height = Damp(height, pose.y, 7f, dt);
            float into = Mathf.Clamp(pose.wheel * 5f, -1f, 1f) * 1.1f * (1 - slide) + Mathf.Sin(pose.yaw) * Mathf.Lerp(3f, 1f, slide) + swing * 3.5f;
            look = Damp(look, into, 5f, dt);
            distance = Damp(distance, car.IsBoosting ? 7.3f : 6.0f + speed01 * 0.7f, 4f, dt);
            fov = Damp(fov, 60f + 24f * speed01 * speed01 + (car.IsBoosting ? 12f : 0f), 5f, dt);
            Aim(track, pose, out position, out target);
            position += slipAt;
            target += slipTo;
            up = Vector3.Lerp(Vector3.up, track.At(lane, pose.progress).up, 0.65f);
        }

        void Aim(Track track, in CarPose pose, out Vector3 from, out Vector3 to)
        {
            float lift = lane == 1 ? Mathf.Min(height, 2.4f) : height;
            from = track.At(lane, pose.progress - distance).Point(side, 2.15f + lift * 0.8f);
            to = track.At(lane, pose.progress + 13f).Point(Mathf.Lerp(pose.x, side, 0.4f) + look, 0.95f + lift * 0.7f);
        }

        public override string ToString() => string.Join(",", new[] { position.x, position.y, position.z, target.x, target.y, target.z, up.x, up.y, up.z, fov }.Select(v => v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)));
    }
}
