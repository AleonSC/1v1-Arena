using System.Collections.Generic;
using Den.Sim;
using UnityEngine;

namespace Den
{
    /// <summary>
    /// The garage behind the kitchen (Art/Den/garage.py), and the pool that's played in there: balls that roll, cues in people's hands, and the lines
    /// that show whoever shoots where it goes (Art/Den/pooltable.py). It's always there, right next to the kitchen. Den.cginc sees to it that from
    /// either side nothing of the other shows but through the door (DenDoor.cginc).
    /// </summary>
    public sealed class DenGarage
    {
        /// <summary>The room, for the outlines.</summary>
        public readonly DenModel Room;
        readonly List<Renderer> all = new List<Renderer>(), near = new List<Renderer>(), lamp = new List<Renderer>(), things = new List<Renderer>();
        readonly Plane[] sides = new Plane[6];
        readonly Transform[] balls = new Transform[Pool.Balls], cues = new Transform[2];
        readonly bool[] gone = new bool[Pool.Balls];
        readonly float[] falls = new float[Pool.Balls]; // how long each has been on its way down
        readonly Vector3[] lasts = new Vector3[Pool.Balls];
        readonly Vector4[] under = new Vector4[Pool.Balls];
        readonly float[] aims = new float[Party.Most];
        readonly Mesh lines;
        readonly Renderer drawn;
        readonly List<Vector3> corners = new List<Vector3>();
        readonly List<Color> colours = new List<Color>();
        readonly List<int> order = new List<int>();
        Vector3 tip, way = Vector3.forward; // where the cue was when it hit
        float back, hit = 9f;               // how far it was drawn, and how long ago that was
        bool moved, begun;

        /// <summary>Whoever shoots at this machine sees where it goes. from: the picture is from above, so the lines are wider.</summary>
        public bool Aiming, Above;

        const float Dropped = 0.22f, Follows = 0.30f;

        public DenGarage(Transform root)
        {
            Room = DenLook.Add("Garage", root, false, DenLook.Parked);
            foreach (var (part, _, r) in Room.All) (part == "Near" ? near : part == "Lamp" ? lamp : all).Add(r);
            var pool = DenLook.Add("Pool", root);
            for (int n = 0; n < balls.Length; n++)
            {
                balls[n] = pool.Joint("Ball" + n, Vector3.zero);
                balls[n].localRotation = Quaternion.Euler(70f + n * 40f, n * 77f, n * 23f);
            }
            for (int i = 0; i < cues.Length; i++) cues[i] = pool.Joint("Cue" + i, Vector3.zero);
            foreach (var (_, _, r) in pool.All) things.Add(r);

            lines = new Mesh { name = "Aim", hideFlags = HideFlags.DontSave };
            lines.MarkDynamic();
            var o = new GameObject("Aim");
            o.transform.SetParent(root, false);
            o.AddComponent<MeshFilter>().sharedMesh = lines;
            drawn = o.AddComponent<MeshRenderer>();
            drawn.sharedMaterial = DenLook.Get("Glow", false);
            drawn.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            drawn.receiveShadows = false;
            var block = new MaterialPropertyBlock();
            block.SetColor("_Glow", new Color(0f, 0f, 0f, 0.85f));
            drawn.SetPropertyBlock(block);
            drawn.enabled = false;
        }

        // ------------------------------------------------------------------ the game

        /// <summary>Before anybody is posed: who bends over the table, and where the cue lies for them.</summary>
        public void Pose(Party party, DenKid[] kids, float dt)
        {
            var table = party.Pool;
            if (table.Game.Moving && !moved) hit = 0f; else hit += dt;
            moved = table.Game.Moving;
            if (!moved && table.Rest > 0f) { table.Cue(out tip, out way); back = table.Power * PoolTable.Drawn; }
            // It goes on through the ball a little, and stays there for a moment.
            float through = moved ? -(back + 0.05f) * Q.Ease(hit / 0.09f) : 0f;
            int shooter = table.Shooter(party);
            for (int p = 0; p < kids.Length; p++)
            {
                var g = party.Guests[p];
                var s = kids[p].Stance;
                bool shoots = false;
                if (g.Now == Doing.Pool && p == shooter && !table.Idle && table.Game.Winner < 0 && !table.Placing && (!moved || hit < Follows))
                {
                    Vector2 off = table.Stand(party, g, out float face) - g.At;
                    shoots = moved ? aims[p] > 0.5f : off.magnitude < 0.12f && Mathf.Abs(Mathf.DeltaAngle(g.Turn, face)) < 25f;
                }
                aims[p] = g.Now == Doing.Pool ? Mathf.MoveTowards(aims[p], shoots ? 1f : 0f, dt / (shoots ? 0.38f : 0.32f)) : 0f;
                s.Aims = aims[p];
                if (p != shooter) continue;
                Quaternion turn = Quaternion.Inverse(Quaternion.Euler(0f, g.Turn, 0f));
                s.CueTip = turn * (tip - way * through - new Vector3(g.At.x, Floor.Ground(g.At.x, g.At.y, 0.12f), g.At.y));
                s.CueWay = turn * way;
                s.CueBack = moved ? 0f : back;
            }
        }

        /// <summary>After that. own: the guest whose eyes the table is seen through, or -1. They aren't in the picture themselves, only the cue they aim with.</summary>
        public void Step(Party party, DenKid[] kids, int own, float dt)
        {
            var table = party.Pool;
            Roll(table, dt);
            bool shoots = own >= 0 && table.Shooter(party) == own, mine = shoots && !moved && !table.Placing && !table.Idle && table.Game.Winner < 0;
            for (int i = 0; i < cues.Length; i++)
            {
                int p = PoolTable.At(party, i);
                bool on = p >= 0 && (p != own || mine || shoots && moved && hit < Follows);
                if (cues[i].gameObject.activeSelf != on) cues[i].gameObject.SetActive(on);
                if (!on) continue;
                Vector3 at, along;
                if (p == own) { at = moved ? tip + way * ((back + 0.05f) * Q.Ease(hit / 0.09f)) : tip; along = way; }
                else { var s = kids[p].Stance; at = kids[p].Root.TransformPoint(s.HeldTip); along = kids[p].Root.TransformDirection(s.HeldWay); }
                cues[i].position = at;
                cues[i].rotation = Quaternion.LookRotation(along, Mathf.Abs(along.y) > 0.9f ? Vector3.forward : Vector3.up);
            }
            Lines(party, mine && Aiming);
        }

        /// <summary>The balls: where they are, how they've turned, and into a pocket.</summary>
        void Roll(PoolTable table, float dt)
        {
            for (int n = 0; n < balls.Length; n++)
            {
                var b = table.Game.At[n];
                if (b.Gone && !gone[n]) falls[n] = begun ? 0f : 9f;
                gone[n] = b.Gone;
                falls[n] += dt;
                bool on = !b.Gone || falls[n] < Dropped;
                if (balls[n].gameObject.activeSelf != on) balls[n].gameObject.SetActive(on);
                under[n] = Vector4.zero;
                if (!on) continue;
                if (b.Gone)
                {
                    Vector3 hole = Hole(lasts[n]);
                    balls[n].localPosition = Vector3.Lerp(lasts[n], hole, falls[n] / 0.12f) + Vector3.down * (4.9f * falls[n] * falls[n]);
                    continue;
                }
                balls[n].localPosition = lasts[n] = table.Ball(n);
                under[n] = new Vector4(lasts[n].x, lasts[n].y - Pool.Ball, lasts[n].z, 1f);
                // The table's own axes, seen from this side of the mirror: see Pool.On.
                var spin = new Vector3((float)b.Wx, -(float)b.Wz, (float)b.Wy);
                float fast = spin.magnitude;
                if (b.Moves && fast > 0.01f) balls[n].localRotation = Quaternion.AngleAxis(fast * dt * Mathf.Rad2Deg, spin / fast) * balls[n].localRotation;
            }
            begun = true;
            DenLook.Pool(under);
        }

        static Vector3 Hole(Vector3 from)
        {
            Vector3 best = from;
            float least = float.MaxValue;
            foreach (var h in Pool.Holes)
            {
                Vector3 at = Pool.On(h.X, h.Y, Pool.Ball);
                float far = (at - from).sqrMagnitude;
                if (far < least) { least = far; best = at; }
            }
            return best;
        }

        // ------------------------------------------------------------------ where it goes

        static readonly Color White = new Color(1f, 1f, 1f, 0f), Red = new Color(1f, 0.20f, 0.14f, 0f);

        void Lines(Party party, bool on)
        {
            if (drawn.enabled != on) drawn.enabled = on;
            if (!on) return;
            corners.Clear(); colours.Clear(); order.Clear();
            var game = party.Pool.Game;
            const float ball = Pool.Ball;
            float a = party.Pool.Way, wide = Above ? 0.0050f : 0.0030f;
            Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), from = new Vector2((float)game.At[0].X, (float)game.At[0].Y);
            var line = game.Ahead(a);
            bool bad = line.Hit >= 0 && !game.Legal(line.Hit);
            if (line.Far > ball * 2f) Bar(from + dir * (ball * 1.2f), line.At - dir * ball, wide, White);
            // Where the cue ball will be when it hits.
            const int steps = 28;
            for (int i = 0; i < steps; i++) { float u = i * Mathf.PI * 2f / steps, v = (i + 1) * Mathf.PI * 2f / steps; Quad(Out(line.At, u, ball - wide), Out(line.At, u, ball), Out(line.At, v, ball), Out(line.At, v, ball - wide), bad ? Red : White); }
            if (line.Hit >= 0 && !bad)
            {
                Vector2 other = new Vector2((float)game.At[line.Hit].X, (float)game.At[line.Hit].Y);
                Bar(other + line.Goes * ball, other + line.Goes * (ball + 0.05f + 0.24f * line.Full), wide, White);
                if (line.Side > 0.02f) Bar(line.At + line.Turns * ball, line.At + line.Turns * (ball + 0.16f * line.Side), wide, White);
            }
            lines.Clear();
            lines.SetVertices(corners); lines.SetColors(colours); lines.SetTriangles(order, 0);
        }

        static Vector2 Out(Vector2 mid, float angle, float far) => mid + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * far;

        void Bar(Vector2 a, Vector2 b, float wide, Color c)
        {
            Vector2 along = b - a;
            if (along.sqrMagnitude < 4e-6f) return;
            Vector2 side = new Vector2(-along.y, along.x).normalized * (wide / 2f);
            Quad(a - side, a + side, b + side, b - side, c);
        }

        void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color colour)
        {
            int n = corners.Count;
            foreach (var p in new[] { a, b, c, d }) { corners.Add(Pool.On(p.x, p.y, 0.0022f)); colours.Add(colour); }
            // Whichever way round it is, it's seen from above.
            Vector3 up = Vector3.Cross(corners[n + 1] - corners[n], corners[n + 2] - corners[n]);
            if (up.y > 0f) { order.Add(n); order.Add(n + 1); order.Add(n + 2); order.Add(n); order.Add(n + 2); order.Add(n + 3); }
            else { order.Add(n); order.Add(n + 2); order.Add(n + 1); order.Add(n); order.Add(n + 3); order.Add(n + 2); }
        }

        // ------------------------------------------------------------------ who sees it

        /// <summary>Before this camera looks: none of the garage has to be drawn if it can't even see the door from the kitchen, and nothing but the garage counts as near if the picture is of it.
        /// looks: it's of the garage, from outside where its near wall is missing. Returns whether the picture is one of the garage.</summary>
        public bool For(Camera c, bool looks)
        {
            Vector3 eye = c.transform.position;
            bool inside = looks || Floor.InGarage(new Vector2(eye.x, eye.z)), seen = inside;
            if (!inside)
            {
                GeometryUtility.CalculateFrustumPlanes(c, sides);
                seen = GeometryUtility.TestPlanesAABB(sides, new Bounds(new Vector3(Floor.GarageWall, Floor.GarageWayTall / 2f, Floor.GarageWay), new Vector3(0.4f, Floor.GarageWayTall, Floor.GarageWayFar - Floor.GarageWayNear + 0.1f)));
            }
            DenLook.Garage(inside);
            Show(all, seen); Show(things, seen);
            Show(near, seen && !(inside && eye.z < Floor.GarageNear));
            // From right under the ceiling the lamp would hang in front of the table.
            Show(lamp, seen && !(inside && eye.y > 2.0f && Mathf.Abs(eye.x - Floor.PoolX) < 1.6f && Mathf.Abs(eye.z - Floor.PoolZ) < 1.0f));
            return inside;
        }

        static void Show(List<Renderer> those, bool on) { foreach (var r in those) if (r.enabled != on) r.enabled = on; }
    }
}
