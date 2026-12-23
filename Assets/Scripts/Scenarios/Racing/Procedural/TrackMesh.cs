using System.Collections.Generic;
using Racing.Sim;
using UnityEngine;

namespace Racing.Procedural
{
    /// <summary>Builds the road, barriers, lights, arches and signs in chunks so off-screen parts are culled.</summary>
    public static class TrackMesh
    {
        const int ChunkFrames = 96;
        const float W = Track.HalfWidth;

        // Barrier and deck cross-section, clockwise as seen by a driver, starting at the right kerb.
        static readonly Vector2[] Deck =
        {
            new Vector2(W, 0), new Vector2(W + 0.15f, 0.95f), new Vector2(W + 0.55f, 0.95f), new Vector2(W + 0.8f, -1.3f),
            new Vector2(-W - 0.8f, -1.3f), new Vector2(-W - 0.55f, 0.95f), new Vector2(-W - 0.15f, 0.95f), new Vector2(-W, 0),
        };

        public static List<MeshData> Build(Track track)
        {
            var chunks = new List<MeshData>();
            int n = track.Frames.Length;
            for (int start = 0; start < n; start += ChunkFrames)
            {
                var mesh = new MeshData();
                int end = Mathf.Min(start + ChunkFrames, n);
                Strip(mesh, track, start, end, Surface.Road, new Vector2(-W, 0), new Vector2(W, 0), 24f);
                for (int i = 0; i + 1 < Deck.Length; i++)
                    Strip(mesh, track, start, end, Surface.Concrete, Deck[i], Deck[i + 1], 12f);
                Neon(mesh, track, start, end, Surface.NeonRight, W + 0.35f);
                Neon(mesh, track, start, end, Surface.NeonLeft, -W - 0.35f);
                chunks.Add(mesh);
            }

            MeshData Chunk(float s) => chunks[Mathf.Min((int)(track.Wrap(s) / track.Step), n - 1) / ChunkFrames];

            foreach (var pad in track.Pads)
                Ribbon(Chunk(pad.s), track, Surface.Pad, pad.s, BoostPad.Length, pad.x, BoostPad.HalfWidth, 0.05f, 4f);
            Ribbon(Chunk(0), track, Surface.Checker, -2f, 4f, 0, W, 0.04f, 4f);

            for (float s = 20; s < track.Length; s += 42f) Lamp(Chunk(s), track.At(s));
            for (float s = 150; s < track.Length - 80; s += 310f) Arch(Chunk(s), track.At(s), 8f, false);
            for (float s = 0.285f * track.Length; s < 0.345f * track.Length; s += 15f) Arch(Chunk(s), track.At(s), 7f, true);
            StartGantry(Chunk(0), track.At(0));
            for (float s = 60; s < track.Length; s += 26f)
            {
                Frame f = track.At(s);
                if (Mathf.Abs(f.curve) > 0.0048f) Sign(Chunk(s), f);
            }
            for (float s = 0; s < track.Length; s += 64f) Pillar(Chunk(s), track.At(s));
            return chunks;
        }

        static void Strip(MeshData mesh, Track track, int start, int end, Surface m, Vector2 a, Vector2 b, float tile)
        {
            int n = track.Frames.Length, pa = 0, pb = 0;
            // Whole number of texture repeats per lap, so the pattern has no seam.
            float scale = Mathf.Max(1, Mathf.RoundToInt(track.Length / tile)) / track.Length;
            for (int i = start; i <= end; i++)
            {
                Frame f = track.Frames[i % n];
                Vector2 d = new Vector2(b.x - a.x, b.y - a.y);
                Vector3 normal = (f.up * d.x - f.right * d.y).normalized;
                float v = i * track.Step * scale;
                int va = mesh.Vertex(f.Point(a.x, a.y), normal, 0, v);
                int vb = mesh.Vertex(f.Point(b.x, b.y), normal, 1, v);
                if (i > start) mesh.Quad(m, pa, va, vb, pb);
                pa = va;
                pb = vb;
            }
        }

        static void Neon(MeshData mesh, Track track, int start, int end, Surface m, float x)
        {
            Strip(mesh, track, start, end, m, new Vector2(x - 0.1f, 0.95f), new Vector2(x - 0.1f, 1.12f), 10f);
            Strip(mesh, track, start, end, m, new Vector2(x - 0.1f, 1.12f), new Vector2(x + 0.1f, 1.12f), 10f);
            Strip(mesh, track, start, end, m, new Vector2(x + 0.1f, 1.12f), new Vector2(x + 0.1f, 0.95f), 10f);
        }

        static void Ribbon(MeshData mesh, Track track, Surface m, float s, float length, float x, float half, float lift, float tile)
        {
            int steps = Mathf.CeilToInt(length / 2f), pa = 0, pb = 0;
            for (int i = 0; i <= steps; i++)
            {
                float d = length * i / steps;
                Frame f = track.At(s + d);
                int a = mesh.Vertex(f.Point(x - half, lift), f.up, 0, d / tile);
                int b = mesh.Vertex(f.Point(x + half, lift), f.up, half * 2 / tile, d / tile);
                if (i > 0) mesh.Quad(m, pa, a, b, pb);
                pa = a;
                pb = b;
            }
        }

        static void Beam(MeshData mesh, Frame f, Surface m, float x, float y, float hx, float hy, float hz, float z = 0) =>
            mesh.Box(m, f.Point(x, y) + f.forward * z, f.right * hx, f.up * hy, f.forward * hz);

        static void Lamp(MeshData mesh, Frame f)
        {
            foreach (int side in new[] { -1, 1 })
            {
                Beam(mesh, f, Surface.Trim, side * (W + 0.9f), 3.6f, 0.09f, 4.2f, 0.09f);
                Beam(mesh, f, Surface.Trim, side * (W + 0.1f), 7.8f, 0.9f, 0.07f, 0.09f);
                Beam(mesh, f, Surface.Lamp, side * (W - 0.5f), 7.7f, 0.55f, 0.05f, 0.16f);
            }
        }

        static void Arch(MeshData mesh, Frame f, float height, bool neonOnly)
        {
            float t = neonOnly ? 0.22f : 0.5f;
            Beam(mesh, f, Surface.Trim, -W - 1.2f, height * 0.5f - 1, t, height * 0.5f + 1, t);
            Beam(mesh, f, Surface.Trim, W + 1.2f, height * 0.5f - 1, t, height * 0.5f + 1, t);
            Beam(mesh, f, Surface.Trim, 0, height, W + 1.2f + t, t, t);
            // Light strips facing the oncoming driver.
            float z = -t - 0.05f;
            Beam(mesh, f, Surface.NeonLeft, -W - 1.2f + t, height * 0.5f, 0.07f, height * 0.5f, 0.07f, z);
            Beam(mesh, f, Surface.NeonRight, W + 1.2f - t, height * 0.5f, 0.07f, height * 0.5f, 0.07f, z);
            Beam(mesh, f, Surface.NeonLeft, -W * 0.5f - 0.5f, height - t, W * 0.5f + 0.5f, 0.07f, 0.07f, z);
            Beam(mesh, f, Surface.NeonRight, W * 0.5f + 0.5f, height - t, W * 0.5f + 0.5f, 0.07f, 0.07f, z);
        }

        static void StartGantry(MeshData mesh, Frame f)
        {
            Arch(mesh, f, 9f, false);
            Vector3 c = f.Point(0, 7.2f) - f.forward * 0.7f;
            Vector3 x = f.right * (W - 0.5f), y = f.up * 0.9f;
            mesh.Quad(Surface.Checker, c - x - y, c - x + y, c + x + y, c + x - y, 10f, 1f);
        }

        static void Sign(MeshData mesh, Frame f)
        {
            float turn = Mathf.Sign(f.curve);
            Vector3 c = f.Point(-turn * (W + 1.3f), 2.3f);
            Beam(mesh, f, Surface.Trim, -turn * (W + 1.3f), 0.9f, 0.08f, 1.6f, 0.08f, 0.15f);
            Vector3 back = f.forward * 0.12f;
            mesh.Box(Surface.Trim, c + back, f.right * 1.25f, f.up * 0.85f, f.forward * 0.06f);
            // The arrow texture points right; mirror it for left-hand bends.
            Vector3 x = f.right * 1.15f, y = f.up * 0.75f;
            Vector3 n = -f.forward;
            float u0 = turn > 0 ? 0 : 1, u1 = 1 - u0;
            mesh.Quad(Surface.Arrow, mesh.Vertex(c - x - y, n, u0, 0), mesh.Vertex(c - x + y, n, u0, 1),
                mesh.Vertex(c + x + y, n, u1, 1), mesh.Vertex(c + x - y, n, u1, 0));
        }

        static void Pillar(MeshData mesh, Frame f)
        {
            float top = f.pos.y - 1.2f;
            Vector3 flat = new Vector3(f.forward.x, 0, f.forward.z).normalized;
            mesh.Box(Surface.Concrete, new Vector3(f.pos.x, top * 0.5f, f.pos.z),
                Vector3.Cross(Vector3.up, flat) * 2.6f, Vector3.up * (top * 0.5f), flat * 1.1f);
        }
    }
}
