using System.Collections.Generic;
using Foresight;
using UnityEngine;
using Wheels.Sim;

namespace Wheels
{
    /// <summary>Everything there is to see of a race: the room, the two hands, the paint, and the camera behind whoever plays here.</summary>
    public sealed class WheelsView : IPicture<Game>
    {
        const int Drops = 320;
        struct Drop { public Vector3 At, Speed; public float Life, Size; public Color32 Color; }

        public readonly Camera Camera;
        public readonly WheelsHand[] Hands = new WheelsHand[2];
        /// <summary>How they are shown: between the step before and the latest.</summary>
        public readonly Rider[] Shown = new Rider[2];

        readonly int who;
        readonly WheelsRoom room;
        readonly WheelsPaint paint = new WheelsPaint();
        readonly WheelsEye eye;
        readonly Material ink, dropPaint;
        readonly Rider[] was = new Rider[2];
        readonly Slip[] slip = new Slip[2];
        readonly Vector3[] trail = new Vector3[2];
        readonly bool[] trails = new bool[2];
        readonly Drop[] drops = new Drop[Drops];
        readonly Vector3[] dropAt = new Vector3[Drops * 6];
        readonly Color32[] dropColors = new Color32[Drops * 6];
        readonly Mesh dropMesh;
        int nextDrop, seenDrops;
        float now;

        /// <param name="who">Who plays here, or -1 for somebody who only watches.</param>
        public WheelsView(Transform world, Game g, int who)
        {
            this.who = who;
            Camera = Make.Cam(world, "Camera", WheelsLook.Wall);
            Camera.nearClipPlane = 0.1f; Camera.farClipPlane = 400f;
            Camera.GetComponent<PostFx>().enabled = false; // the colours are meant to be just these
            eye = new WheelsEye(Camera);
            var sun = Make.Sun(world, Color.white, 1f, Quaternion.LookRotation(new Vector3(18f, -70f, 26f)).eulerAngles);
            sun.shadowStrength = 1f; sun.shadowBias = 0.05f; sun.shadowNormalBias = 0.5f;
            ink = WheelsLook.Paint("WheelsInk");
            room = new WheelsRoom(world, ink);
            room.Show(paint.Sheet);
            for (int p = 0; p < 2; p++) Hands[p] = new WheelsHand(world, p, ink);
            dropPaint = WheelsLook.Paint("WheelsThing");
            dropMesh = new Mesh { name = "Drops", hideFlags = HideFlags.DontSave };
            dropMesh.MarkDynamic();
            var normals = new Vector3[Drops * 6]; var turns = new int[Drops * 24];
            for (int i = 0; i < Drops; i++) { for (int k = 0; k < 6; k++) normals[i * 6 + k] = points[k]; for (int k = 0; k < 24; k++) turns[i * 24 + k] = i * 6 + eight[k]; }
            dropMesh.SetVertices(dropAt); dropMesh.SetNormals(normals); dropMesh.SetColors(dropColors); dropMesh.SetTriangles(turns, 0);
            dropMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1000f);
            WheelsLook.Put(world, "Drops", dropMesh, dropPaint, false, false);
            Reset(g);
        }
        static readonly Vector3[] points = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
        static readonly int[] eight = { 0, 2, 4, 4, 2, 1, 1, 2, 5, 5, 2, 0, 4, 3, 0, 1, 3, 4, 5, 3, 1, 0, 3, 5 };

        public void Destroy()
        {
            room.Destroy(); paint.Destroy();
            foreach (var h in Hands) h.Destroy();
            Object.Destroy(ink); Object.Destroy(dropPaint); Object.Destroy(dropMesh);
        }

        // ---------------------------------------------------------------- flow

        public void Reset(Game g)
        {
            Before(g);
            for (int p = 0; p < 2; p++) { slip[p].Fade(0f); Hands[p].Reset(); trails[p] = false; }
            for (int i = 0; i < Drops; i++) drops[i].Life = 0f;
            paint.Clear(); eye.Reset();
        }

        /// <summary>The next step is about to be taken: this is where they come from.</summary>
        public void Before(Game g) { for (int p = 0; p < 2; p++) was[p] = g.R[p]; }

        void IPicture<Game>.Mark(Game a, Game b, float t) { for (int p = 0; p < 2; p++) slip[p].Mark(Between(a.R[p], b.R[p], t).Pos); }
        void IPicture<Game>.Settle(Game a, Game b, float t) { for (int p = 0; p < 2; p++) { slip[p].Settle(Between(a.R[p], b.R[p], t).Pos, 4f); was[p] = a.R[p]; } }
        void IPicture<Game>.Fade(float left) { slip[0].Fade(left); slip[1].Fade(left); }

        /// <summary>The rules run 60 times a second and screens don't: what is drawn lies between the last two steps.</summary>
        static Rider Between(in Rider a, in Rider b, float t)
        {
            var r = b;
            if (a.State != b.State || new Vector2(a.Pos.x - b.Pos.x, a.Pos.z - b.Pos.z).sqrMagnitude > 2.25f) return r;
            r.Pos = Vector3.LerpUnclamped(a.Pos, b.Pos, t); r.Vel = Vector3.LerpUnclamped(a.Vel, b.Vel, t);
            r.Yaw = Mathf.LerpAngle(a.Yaw, b.Yaw, t); r.RailAt = Mathf.LerpUnclamped(a.RailAt, b.RailAt, t);
            if (b.AirTime >= a.AirTime) { r.AirTime = Mathf.LerpUnclamped(a.AirTime, b.AirTime, t); r.Spin = Mathf.LerpUnclamped(a.Spin, b.Spin, t); }
            if (b.Kick >= a.Kick && a.Kick > 0f) r.Kick = Mathf.LerpUnclamped(a.Kick, b.Kick, t);
            if (b.Shove >= a.Shove && a.Shove > 0f) r.Shove = Mathf.LerpUnclamped(a.Shove, b.Shove, t);
            return r;
        }

        void Burst(Vector3 at, Color c, int n, float power)
        {
            for (int i = 0; i < n; i++)
                drops[nextDrop++ % Drops] = new Drop { At = at, Speed = new Vector3(Random.Range(-1f, 1f), Random.Range(0.4f, 1.5f), Random.Range(-1f, 1f)) * power, Life = Random.Range(0.5f, 1f), Size = Random.Range(0.04f, 0.13f), Color = c };
        }

        public void Happen(in Moment m)
        {
            var at = m.At + new Vector3(0f, 0.2f, 0f);
            var c = WheelsLook.Own[m.Who];
            switch (m.What)
            {
                case What.Tag:
                    paint.Stamp(m.Who, Color.white, m.At, 6.4f, 6.4f, Random.Range(-3f, 3f));
                    Burst(new Vector3(m.At.x, Park.Height(m.At.x, m.At.z) + 0.3f, m.At.z), c, 24, 6f);
                    break;
                case What.Land: case What.Sloppy: Burst(at, c, 10, 3f); break;
                case What.Crash:
                    Burst(at, c, 40, 6f);
                    if (m.Who == Watched) eye.Shake = 1f;
                    paint.Stamp(WheelsPaint.Dab, c, m.At, 3.4f, 3.4f, 0f, 0.9f);
                    break;
                case What.Finish: Burst(at, WheelsLook.Yellow, 40, 9f); Burst(at, WheelsLook.Lime, 40, 9f); Burst(at, WheelsLook.Pink, 40, 9f); Burst(at, c, 40, 9f); break;
                case What.Knock: Burst(at, Color.white, 30, 7f); break;
                case What.Launch: if (m.Much > 0.9f) Burst(at, WheelsLook.Cream, 6, 2f); break;
            }
        }

        /// <summary>Whose race the camera is with.</summary>
        public int Watched { get; private set; }

        /// <param name="blend">How far it is from the step before to the latest, 0 to 1.</param>
        public void Draw(Game g, float blend, float dt)
        {
            now += dt;
            for (int p = 0; p < 2; p++)
            {
                ref var r = ref Shown[p];
                r = Between(was[p], g.R[p], blend);
                r.Pos += slip[p].By;
                Hands[p].Pose(r, r.Pos, now, dt);
                float over = Mathf.Max(0f, r.Pos.y - Park.Height(r.Pos.x, r.Pos.z));
                room.Below(p, r.Pos, r.State == State.Air && over > 0.3f ? Mathf.Clamp(0.42f + over * 0.05f, 0.4f, 0.75f) : 0f);
                Trail(p, r);
            }
            // Somebody who only watches is with the first one until they are home
            Watched = who >= 0 ? who : g.Over ? g.Winner : g.R[0].Done && !g.R[1].Done ? 1 : 0;
            eye.Follow(Shown[Watched], Shown[Watched].Pos, g.Over && g.Winner == Watched, now, dt);
            Fly(dt);
            paint.Spray();
        }

        /// <summary>Wet wheels.</summary>
        void Trail(int p, in Rider r)
        {
            if (r.State != State.Ride) { trails[p] = false; return; }
            if (!trails[p]) { trails[p] = true; trail[p] = r.Pos; return; }
            float x = r.Pos.x - trail[p].x, z = r.Pos.z - trail[p].z, l = Mathf.Sqrt(x * x + z * z);
            if (l < 0.25f) return;
            if (l < 3f) paint.Stamp(WheelsPaint.Dab, WheelsLook.Own[p], (r.Pos + trail[p]) * 0.5f, l * 1.7f, r.OnTwo ? 0.75f : 0.34f, Mathf.Atan2(z, x), r.OnTwo ? 0.95f : 0.5f);
            trail[p] = r.Pos;
        }

        void Fly(float dt)
        {
            int most = 0;
            for (int i = 0; i < Drops; i++)
            {
                ref var d = ref drops[i];
                if (d.Life > 0f) { d.Life -= dt; d.Speed.y -= 16f * dt; d.At += d.Speed * dt; most++; }
                float size = d.Life > 0f ? d.Size * Mathf.Min(1f, d.Life * 4f) : 0f;
                for (int k = 0; k < 6; k++) { dropAt[i * 6 + k] = size > 0f ? d.At + points[k] * size : Vector3.zero; dropColors[i * 6 + k] = d.Color; }
            }
            if (most == 0 && seenDrops == 0) return;
            seenDrops = most;
            dropMesh.SetVertices(dropAt); dropMesh.SetColors(dropColors);
        }

        /// <summary>Where on the screen, from 0 to 1 and from the bottom up. z below 0: behind the camera.</summary>
        public Vector3 Seen(Vector3 at) => Camera.WorldToViewportPoint(at);
    }
}
