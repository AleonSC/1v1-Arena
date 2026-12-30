using System.Collections.Generic;
using Den.Sim;
using UnityEngine;

namespace Den
{
    /// <summary>
    /// The garage behind the kitchen (Art/Den/garage.py), and what's played in there, on a table that flips over (Axle.cs): pool, with balls that roll,
    /// cues in people's hands and the lines that show whoever shoots where it goes, air hockey, and foosball (Art/Den/pooltable.py). It's always there, right next to the kitchen. Den.cginc sees to it that from
    /// either side nothing of the other shows but through the door (DenDoor.cginc).
    /// </summary>
    public sealed class DenGarage
    {
        /// <summary>The room, for the outlines.</summary>
        public readonly DenModel Room;
        readonly List<Renderer> all = new List<Renderer>(), near = new List<Renderer>(), lamp = new List<Renderer>(), things = new List<Renderer>();
        readonly Plane[] sides = new Plane[6];
        readonly Transform[] balls = new Transform[Pool.Balls], cues = new Transform[2];
        readonly Transform[] tops = new Transform[Axle.Inside.Length], mallets = new Transform[2];
        readonly Transform yoke, puck, kicked;
        readonly Transform[] rods = new Transform[2 * TableFoosball.Rods], beads = new Transform[2 * TableFoosball.To];
        readonly float[] told = new float[2 * TableFoosball.To], grabs = new float[Party.Most]; // how far each bead has been pushed over, and how firmly they hold the rods
        Quaternion rolled = Quaternion.Euler(20f, 40f, 0f);
        Vector3 rolledAt;
        float stowed = 1f; // the rods are pushed in, all of them
        readonly Quaternion[] rolls = new Quaternion[Pool.Balls];
        float spun;
        readonly bool[] gone = new bool[Pool.Balls];
        readonly float[] falls = new float[Pool.Balls]; // how long each has been on its way down
        readonly Vector3[] lasts = new Vector3[Pool.Balls];
        readonly Vector4[] under = new Vector4[DenLook.OnTable];
        readonly float[] aims = new float[Party.Most], cued = new float[Party.Most], plays = new float[Party.Most];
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
            for (int i = 0; i < tops.Length; i++) tops[i] = Room.Joint("Top" + Axle.Inside[i], Hinge);
            yoke = Room.Joint("Yoke", Vector3.zero);
            var pool = DenLook.Add("Pool", root);
            for (int n = 0; n < balls.Length; n++)
            {
                balls[n] = pool.Joint("Ball" + n, Vector3.zero);
                rolls[n] = Quaternion.Euler(70f + n * 40f, n * 77f, n * 23f);
            }
            puck = pool.Joint("Puck", Vector3.zero);
            for (int i = 0; i < mallets.Length; i++) mallets[i] = pool.Joint("Mallet" + i, Vector3.zero);
            kicked = pool.Joint("Kicked", Vector3.zero);
            for (int i = 0; i < rods.Length; i++) rods[i] = pool.Joint($"Rod{i / TableFoosball.Rods}{TableFoosball.Men[i % TableFoosball.Rods]}", Vector3.zero);
            for (int i = 0; i < beads.Length; i++) beads[i] = pool.Joint($"Bead{i / TableFoosball.To}{i % TableFoosball.To}", Vector3.zero);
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

        // ------------------------------------------------------------------ the table

        /// <summary>The middle of the axle, while the table is down.</summary>
        static readonly Vector3 Hinge = new Vector3(Floor.PoolX, Axle.Mid, Floor.PoolZ);

        /// <summary>The parts of it that are there now, for the outlines.</summary>
        public IEnumerable<string> Parts { get { yield return "Yoke"; for (int i = 0; i < tops.Length; i++) if (tops[i].gameObject.activeSelf) yield return "Top" + Axle.Inside[i]; } }

        /// <summary>Up, round and down again. The game that's up and the one that comes next are back to back; the others aren't there at all.</summary>
        void Turn(Axle axle)
        {
            float up = axle.High * Axle.Lift;
            yoke.localPosition = Vector3.up * up;
            for (int i = 0; i < tops.Length; i++)
            {
                bool top = Axle.Inside[i] == axle.Top, on = top || Axle.Inside[i] == axle.Next;
                if (tops[i].gameObject.activeSelf != on) tops[i].gameObject.SetActive(on);
                if (!on) continue;
                float angle = axle.Angle + (top ? 0f : 180f);
                tops[i].localPosition = Hinge + Vector3.up * up;
                tops[i].localRotation = Quaternion.Euler(0f, 0f, axle.Tips) * Quaternion.AngleAxis(angle, Vector3.right);
                Room.Turned("Top" + Axle.Inside[i], angle * Mathf.Deg2Rad);
            }
        }

        Transform Top(Tabletop game) => tops[System.Array.IndexOf(Axle.Inside, game)];

        /// <summary>Something on one of its games, that would be there if that were up and lay still.</summary>
        static void Lay(Transform thing, Transform top, Vector3 at, Quaternion turn)
        {
            thing.localPosition = top.localPosition + top.localRotation * (at - Hinge);
            thing.localRotation = top.localRotation * turn;
        }

        // ------------------------------------------------------------------ the game

        /// <summary>Before anybody is posed: who bends over the table, and where the cue lies for them.</summary>
        public void Pose(Party party, DenKid[] kids, float dt)
        {
            var table = party.Pool;
            bool pool = party.Axle.Top == Tabletop.Pool, hockey = party.Axle.Top == Tabletop.Hockey, still = party.Axle.Rests;
            stowed = Mathf.MoveTowards(stowed, party.Axle.Plays(Tabletop.Foosball) && !party.Foosball.Idle ? 0f : 1f, dt / 0.24f);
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
                bool shoots = false, there = g.Now == Doing.Pool;
                // The cues belong to the pool, and are gone with it.
                cued[p] = Mathf.MoveTowards(cued[p], there && pool ? 1f : 0f, dt / 0.25f);
                s.Cued = there ? cued[p] : 1f;
                bool hits = there && hockey && still && PoolTable.At(party, g.Cue) == p && (party.Hockey.Stand(g, out _) - g.At).magnitude < 0.25f;
                plays[p] = there ? Mathf.MoveTowards(plays[p], hits ? 1f : 0f, dt / 0.30f) : 0f;
                s.Plays = plays[p];
                if (plays[p] > 0f)
                {
                    Vector2 m = party.Hockey.Mallet(g.Cue);
                    s.Mallet = Quaternion.Inverse(Quaternion.Euler(0f, g.Turn, 0f)) * (Pool.On(m.x, m.y) - new Vector3(g.At.x, Floor.Ground(g.At.x, g.At.y, 0.12f), g.At.y));
                }
                // At foosball they keep hold of the rods while they step to the side.
                bool grips = there && still && party.Axle.Top == Tabletop.Foosball && stowed < 0.5f && PoolTable.At(party, g.Cue) == p && (party.Foosball.Stand(g, out float ways) - g.At).magnitude < 0.55f && Mathf.Abs(Mathf.DeltaAngle(g.Turn, ways)) < 40f;
                grabs[p] = there ? Mathf.MoveTowards(grabs[p], grips ? 1f : 0f, dt / 0.25f) : 0f;
                s.Rods = grabs[p];
                if (grabs[p] > 0f)
                {
                    int first = party.Foosball.Grip(g.Cue);
                    Vector3 Hold(int rod) => Quaternion.Inverse(Quaternion.Euler(0f, g.Turn, 0f)) * (party.Foosball.Handle(g.Cue, rod, Q.Ease(stowed)) - new Vector3(g.At.x, Floor.Ground(g.At.x, g.At.y, 0.12f), g.At.y));
                    float to = grabs[p] < 0.2f ? 1f : 1f - Mathf.Exp(-dt * 24f); // from one handle to the next it's quick, but not at once
                    s.RodL = Vector3.Lerp(s.RodL, Hold(first), to); s.RodR = Vector3.Lerp(s.RodR, Hold(first + 1), to);
                }
                if (there && pool && still && p == shooter && !table.Idle && table.Game.Winner < 0 && !table.Placing && (!moved || hit < Follows))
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
            bool pool = party.Axle.Top == Tabletop.Pool, still = party.Axle.Rests;
            Turn(party.Axle);
            System.Array.Clear(under, 0, under.Length);
            Roll(table, party.Axle, dt);
            Slide(party, dt);
            Kick(party, dt);
            DenLook.Pool(under);
            bool shoots = own >= 0 && table.Shooter(party) == own, mine = shoots && pool && still && !moved && !table.Placing && !table.Idle && table.Game.Winner < 0;
            for (int i = 0; i < cues.Length; i++)
            {
                int p = PoolTable.At(party, i);
                bool on = p >= 0 && pool && (p != own || mine || shoots && moved && hit < Follows);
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
        void Roll(PoolTable table, Axle axle, float dt)
        {
            var top = Top(Tabletop.Pool);
            bool lies = axle.Plays(Tabletop.Pool), shakes = axle.Now == Axle.Phase.Turn;
            for (int n = 0; n < balls.Length; n++)
            {
                var b = table.Game.At[n];
                if (b.Gone && !gone[n]) falls[n] = begun ? 0f : 9f;
                gone[n] = b.Gone;
                falls[n] += dt;
                bool on = (!b.Gone || falls[n] < Dropped) && top.gameObject.activeSelf;
                if (balls[n].gameObject.activeSelf != on) balls[n].gameObject.SetActive(on);
                if (!on) continue;
                if (b.Gone)
                {
                    Vector3 hole = Hole(lasts[n]);
                    Lay(balls[n], top, Vector3.Lerp(lasts[n], hole, falls[n] / 0.12f) + Vector3.down * (4.9f * falls[n] * falls[n]), rolls[n]);
                    continue;
                }
                lasts[n] = table.Ball(n);
                if (lies) under[n] = new Vector4(lasts[n].x, 0.044f, lasts[n].z, 1f);
                // The table's own axes, seen from this side of the mirror: see Pool.On.
                var spin = new Vector3((float)b.Wx, -(float)b.Wz, (float)b.Wy);
                float fast = spin.magnitude;
                if (b.Moves && fast > 0.01f) rolls[n] = Quaternion.AngleAxis(fast * dt * Mathf.Rad2Deg, spin / fast) * rolls[n];
                // Nobody explains why they stay on it upside down. They do rattle.
                Vector3 off = shakes ? new Vector3(Mathf.Sin(axle.T * 71f + n * 2.1f), 0f, Mathf.Sin(axle.T * 83f + n * 3.7f)) * 0.0035f : Vector3.zero;
                Lay(balls[n], top, lasts[n] + off, rolls[n]);
            }
            begun = true;
        }

        /// <summary>The puck and the mallets on the other side.</summary>
        void Slide(Party party, float dt)
        {
            var table = party.Hockey;
            var top = Top(Tabletop.Hockey);
            bool on = top.gameObject.activeSelf, lies = party.Axle.Plays(Tabletop.Hockey);
            for (int i = 0; i < mallets.Length; i++)
            {
                if (mallets[i].gameObject.activeSelf != on) mallets[i].gameObject.SetActive(on);
                if (!on) continue;
                Vector2 m = table.Mallet(i);
                Vector3 at = Pool.On(m.x, m.y);
                Lay(mallets[i], top, at, Quaternion.identity);
                if (lies) under[i] = new Vector4(at.x, 0.068f, at.z, 1f);
            }
            var game = table.Game;
            float fell = game.Gone ? (float)(TableHockey.Wait - game.Left) : 0f; // into the goal
            bool seen = on && (!game.Gone || table.Since < 0.1f && fell < 0.1f);
            if (puck.gameObject.activeSelf != seen) puck.gameObject.SetActive(seen);
            if (!seen) return;
            Vector2 p = table.Puck;
            Vector3 where = Pool.On(p.x, p.y, 0.0008f - (game.Gone ? 0.4f * fell : 0f));
            if (HockeyTable.On(party)) spun += (float)(game.At.Vx * 0.6 - game.At.Vy * 0.8) * 160f * dt;
            Lay(puck, top, where, Quaternion.Euler(0f, spun, 0f));
            if (lies && !game.Gone) under[2] = new Vector4(where.x, 0.052f, where.z, 0.8f);
        }

        /// <summary>The rods with their men, the ball, and the beads that count the goals.</summary>
        void Kick(Party party, float dt)
        {
            var table = party.Foosball;
            var game = table.Game;
            var top = Top(Tabletop.Foosball);
            bool on = top.gameObject.activeSelf, lies = party.Axle.Plays(Tabletop.Foosball);
            float stow = Q.Ease(stowed);
            for (int i = 0; i < rods.Length; i++)
            {
                if (rods[i].gameObject.activeSelf != on) rods[i].gameObject.SetActive(on);
                if (!on) continue;
                int side = i / TableFoosball.Rods, r = i % TableFoosball.Rods, s = TableFoosball.Out(side);
                float angle = (float)game.Teams[side].Rods[r].Angle, x = (float)TableFoosball.RodX(side, r), slid = (float)table.Slid(side, r, stow);
                Lay(rods[i], top, Pool.On(x, slid, TableFoosball.High), Quaternion.AngleAxis(s * angle * Mathf.Rad2Deg, Vector3.forward) * Quaternion.Euler(0f, side == 0 ? 0f : 180f, 0f));
                if (!lies) continue;
                int first = side * 11 + (r == 0 ? 0 : r == 1 ? 1 : r == 2 ? 3 : 8);
                float off = Mathf.Sin(angle), near = Mathf.Clamp01(1.15f - Mathf.Abs(off));
                for (int m = 0; m < TableFoosball.Men[r]; m++)
                {
                    Vector3 foot = Pool.On(x - s * 0.7f * (float)TableFoosball.Leg * off, TableFoosball.ManY(r, m) + slid);
                    under[first + m] = new Vector4(foot.x, 0.060f, foot.z, 0.75f * near);
                }
            }
            for (int i = 0; i < beads.Length; i++)
            {
                if (beads[i].gameObject.activeSelf != on) beads[i].gameObject.SetActive(on);
                if (!on) continue;
                int side = i / TableFoosball.To, n = i % TableFoosball.To, s = TableFoosball.Out(side);
                told[i] = Mathf.MoveTowards(told[i], !table.Idle && game.Score[side] % (TableFoosball.To + 1) > TableFoosball.To - 1 - n ? 1f : 0f, dt / 0.35f);
                // At their own end, and pulled over to whoever has scored, the nearest one first.
                float y = s * 0.147f - s * (n * 0.0262f + Q.Ease(told[i]) * 0.187f);
                Lay(beads[i], top, Pool.On(s * (Floor.PoolHalf - 0.047f), -y, 0.070f), Quaternion.identity);
            }
            bool seen = on && !(game.Gone && (game.Counted ? game.Left < TableFoosball.Wait - 0.10 : false)) && !table.Idle;
            if (kicked.gameObject.activeSelf != seen) kicked.gameObject.SetActive(seen);
            if (!seen) return;
            Vector2 p = table.Ball;
            Vector3 where = Pool.On(p.x, p.y, TableFoosball.Low + (float)TableFoosball.Ball), went = where - rolledAt;
            rolledAt = where;
            if (lies && went.sqrMagnitude < 0.09f && went.sqrMagnitude > 1e-10f) rolled = Quaternion.AngleAxis(went.magnitude / (float)TableFoosball.Ball * Mathf.Rad2Deg, Vector3.Cross(Vector3.up, went)) * rolled;
            Lay(kicked, top, where, rolled);
            if (lies && !game.Gone) under[22] = new Vector4(where.x, 0.034f, where.z, 1f);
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

        /// <summary>The last camera that was asked for gets to see some of it.</summary>
        public bool Drawn { get; private set; }

        /// <summary>Before this camera looks: none of the garage has to be drawn if it can't even see the door from the kitchen, and nothing but the garage counts as near if the picture is of it.
        /// looks: it's of the garage, from outside where its near wall is missing. up: it's in the attic (DenAttic.Up), and sees no more of it than what's under the hatch, if that's open. never: the camera is too far down in the basement for it, or looks at that. Returns whether the picture is one of the garage.</summary>
        public bool For(Camera c, bool looks, bool up, bool open, bool never = false)
        {
            Vector3 eye = c.transform.position;
            bool inside = !up && !never && (looks || Floor.InGarage(new Vector2(eye.x, eye.z))), seen = inside || up && open;
            if (!inside && !up && !never)
            {
                GeometryUtility.CalculateFrustumPlanes(c, sides);
                seen = GeometryUtility.TestPlanesAABB(sides, new Bounds(new Vector3(Floor.GarageWall, Floor.GarageWayTall / 2f, Floor.GarageWay), new Vector3(0.4f, Floor.GarageWayTall, Floor.GarageWayFar - Floor.GarageWayNear + 0.1f)));
            }
            DenLook.Garage(inside || up);
            Drawn = seen;
            Show(all, seen); Show(things, seen);
            Show(near, seen && !(inside && eye.z < Floor.GarageNear));
            // From right under the ceiling the lamp would hang in front of the table.
            Show(lamp, seen && !(inside && eye.y > 2.0f && Mathf.Abs(eye.x - Floor.PoolX) < 1.6f && Mathf.Abs(eye.z - Floor.PoolZ) < 1.0f));
            return inside;
        }

        static void Show(List<Renderer> those, bool on) { foreach (var r in those) if (r.enabled != on) r.enabled = on; }
    }
}
