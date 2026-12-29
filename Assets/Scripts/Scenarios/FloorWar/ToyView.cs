using System.Collections.Generic;
using Toys.Sim;
using UnityEngine;

namespace Toys
{
    /// <summary>
    /// Everything on screen but the lettering, drawn from a ToyState alone: so it's the same for the host and for the joiner.
    /// What happened since the last frame comes as Moments, which it also hands to whoever else wants to react: the sound and the HUD.
    /// </summary>
    public sealed class ToyView
    {
        /// <summary>Something on its way through the air.</summary>
        sealed class Shell { public ToyModel Model; public bool Rocket, Used; public Vector3 From, To; public float T, Takes, Puff; public int Side; }

        public readonly ToyCamera[] Cameras = new ToyCamera[2];
        public readonly ToyHouse House;
        readonly ToyMen men;
        readonly ToyBits bits;
        readonly Transform root, stuff;
        readonly ToyMarks marks, light;
        readonly ToyMarks[] own = new ToyMarks[2];
        readonly Map map;
        readonly ToyModel[] things, rubble, flags = new ToyModel[3], mines = new ToyModel[War.Mines];
        readonly Transform[] cloths = new Transform[3];
        readonly float[] wobble;
        readonly List<Shell> shells = new List<Shell>();
        int seen = -1, broken, seed;
        float time;

        /// <summary>For the sound and the HUD.</summary>
        public System.Action<ToyState, Moment> Happened;

        public static readonly Color[] Team = { new Color(1f, 0.38f, 0.30f), new Color(0.36f, 0.62f, 1f) };

        public ToyView(Transform parent, Map map)
        {
            this.map = map;
            things = new ToyModel[map.Things.Length]; rubble = new ToyModel[things.Length]; wobble = new float[things.Length];
            root = new GameObject("Floor War").transform;
            root.SetParent(parent, false);
            ToyLook.Prepare(map);
            ToyMarks.Lie(map);
            bits = new ToyBits(root);
            House = new ToyHouse(root, bits, map);
            men = new ToyMen(root, bits);
            for (int p = 0; p < 2; p++) Cameras[p] = new ToyCamera(root, p, map, House.Sky);
            // Light goes under what's in its way, and all of it under smoke and fire.
            light = new ToyMarks(root, "Light", true, 0, 3001);
            for (int p = 0; p < 2; p++) own[p] = new ToyMarks(root, "Marks of " + (p + 1), false, Make.PrivateLayer(p), 3002);
            marks = new ToyMarks(root, "Marks", false, 0, 3003);
            stuff = new GameObject("Things").transform;
            stuff.SetParent(root, false);
            Furnish();
        }

        ToyModel Put(string name, Vector2 at, float turn, params string[] parts)
        {
            var m = ToyLook.Add(name, stuff, parts);
            m.Root.localPosition = new Vector3(at.x, 0f, at.y);
            m.Root.localRotation = Quaternion.Euler(0f, turn, 0f);
            return m;
        }

        void Furnish()
        {
            for (int i = 0; i < 3; i++)
            {
                flags[i] = Put("Flag" + i, map.Spots[i], 0f, "Cloth");
                flags[i].Root.localPosition += Vector3.up * ToyMarks.Ground(map.Spots[i]);
                cloths[i] = flags[i].Joint(Vector3.zero, null, "Cloth");
            }
            if (map.Index > 0) { Loose(); return; }
            for (int i = 0; i < things.Length; i++)
            {
                var c = map.Things[i];
                int n = c.Look;
                switch (c.What)
                {
                    case Prop.Lamp: break; // it's part of the household
                    case Prop.Pizza: things[i] = Put("BoardGame", c.At, c.Turn); break;
                    case Prop.Box: things[i] = Put("Shoebox" + n, c.At, n == 0 ? 90f : -90f); things[i].Paint(ToyMen.Plastic(n)); break;
                    case Prop.Can: things[i] = Put("Can", c.At, 0f); break;
                    case Prop.Comics: things[i] = Put("Comics", c.At, c.Turn); break;
                    default: things[i] = Put(c.What.ToString() + n, c.At, c.Turn); break;
                }
            }
            Put("Napkin", new Vector2(Field.Mid + 0.03f, 0.40f), 12f);
            Put("Flat0", new Vector2(Field.Mid - 0.22f, -1.62f), -14f);
            Put("Flat3", new Vector2(Field.Mid + 0.23f, -1.50f), 17f);
            Put("Flat2", new Vector2(Field.Mid + 0.05f, -1.36f), 80f);
        }

        static readonly int[] piles = { 1, 6, 4, 0 };

        /// <summary>In the other places, only what can break is by itself: the rest is part of them.</summary>
        void Loose()
        {
            for (int i = 0; i < things.Length; i++)
            {
                var c = map.Things[i];
                if (!c.Breaks) continue;
                things[i] = c.What == Prop.Blocks ? Put("Blocks" + piles[c.Look % piles.Length], c.At, c.Turn) : Put("Weak" + c.Look % 2, c.At, c.Turn);
                if (c.What == Prop.Blocks) { things[i].Root.localPosition += Vector3.up * (ToyMarks.Ground(c.At) - 0.001f); continue; }
                rubble[i] = Put("Rubble" + c.Look % 2, c.At, c.Turn);
                rubble[i].Shown = false;
            }
        }

        // ---------------------------------------------------------------- what happened

        void React(ToyState s, Moment m)
        {
            int side = m.Who / Rules.PerSide;
            switch (m.Kind)
            {
                case Happening.Shot:
                {
                    var muzzle = men.Muzzle(s.Men[m.Who], m.Who);
                    bool hit = m.What < Rules.All;
                    var at = new Vector3(m.To.x, ToyMarks.Ground(m.To) + (hit ? 0.055f : 0.012f), m.To.y);
                    men.Kick(m.Who);
                    bits.Glow(muzzle, 0.020f, 0.008f, 0.07f, new Color(1f, 0.85f, 0.5f, 1.8f));
                    bits.Tracer(muzzle, at, new Color(1f, 0.86f, 0.55f, 0.9f), 0.0035f, 0.11f);
                    if (hit) { men.Flash(m.What); bits.Chips(at, ToyMen.Plastic(1 - side), 2, 0.5f); }
                    else bits.Puff(at, new Color(0.6f, 0.52f, 0.44f, 0.5f));
                    break;
                }
                case Happening.Rocket:
                {
                    var muzzle = men.Muzzle(s.Men[m.Who], m.Who);
                    men.Kick(m.Who);
                    bits.Glow(muzzle, 0.035f, 0.02f, 0.12f, new Color(1f, 0.8f, 0.45f, 1.6f));
                    Vector2 back = m.At - (m.To - m.At).normalized * 0.07f;
                    for (int i = 0; i < 4; i++) bits.Smoke(new Vector3(back.x, muzzle.y, back.y), 0.014f, 0.045f, 0.7f, new Color(0.78f, 0.76f, 0.72f, 0.45f), new Vector3((back - m.At).x, 0.2f, (back - m.At).y) * Random.Range(1f, 3f));
                    Send(true, side, muzzle, m.To, Mathf.Max(0.05f, (m.To - m.At).magnitude / Rules.RocketSpeed));
                    break;
                }
                case Happening.Grenade:
                    Send(false, side, new Vector3(m.At.x, 0.11f, m.At.y), m.To, Rules.GrenadeTime + 0.18f * m.What);
                    break;
                case Happening.Boom:
                    bits.Boom(m.At, m.What);
                    foreach (var c in Cameras) c.Shake(m.What == 0 ? 0.6f : 0.95f, m.At);
                    for (int i = 0; i < things.Length; i++) if ((map.Things[i].At - m.At).magnitude < 0.3f) wobble[i] = 1f;
                    break;
                case Happening.Died:
                {
                    var how = (Death)m.What;
                    if (how == Death.Dog) { House.Bite(side, (m.Who % Rules.PerSide / Rules.Men) switch { 0 => "RifleAim", 1 => "RocketAim", _ => "CrawlAim" }); break; }
                    // Blown away from whatever went off closest, sucked into the mouth, or knocked back the way he came from.
                    Vector2 from = map.Gate(1 - side);
                    if (how == Death.Blast) from = lastBoom;
                    if (how == Death.Vacuum && s.Vacuum >= 0f) from = War.VacuumAt(s.RightFirst, s.Vacuum, out _);
                    if (how == Death.Train) from = Rails.At(s.TrainAt, out _);
                    if (how == Death.Water && s.Water >= 0f) { War.WaterAt(s.Water, out int way); from = m.At + new Vector2(Random.Range(-0.4f, 0.4f), -way); }
                    men.Die(m.Who, how, m.At, from);
                    if (how == Death.Shot || how == Death.Blast) bits.Chips(new Vector3(m.At.x, 0.05f, m.At.y), ToyMen.Plastic(side), how == Death.Blast ? 7 : 4, how == Death.Blast ? 1.4f : 0.8f);
                    break;
                }
                case Happening.Smashed: if (map.Things[m.What].What == Prop.Weak) bits.Crumble(map.Things[m.What]); else bits.Tumble(map.Things[m.What]); break;
                case Happening.Sucked: House.Gulp(); break;
                case Happening.RunOver:
                    bits.Chips(new Vector3(m.At.x, 0.05f, m.At.y), ToyMen.Plastic(side), 4, 0.9f);
                    foreach (var c in Cameras) c.Shake(0.35f, m.At);
                    break;
                case Happening.Washed:
                    for (int i = 0; i < 12; i++) bits.Glow(new Vector3(m.At.x, 0.03f, m.At.y), 0.005f, 0f, 0.5f, new Color(0.78f, 0.90f, 1f, 0.9f), new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.3f, 0.8f), Random.Range(-0.3f, 0.3f)), 2.8f);
                    break;
                case Happening.Taken:
                    for (int i = 0; i < 26; i++)
                    {
                        var way = Quaternion.Euler(0f, i * 360f / 26f, 0f) * Vector3.forward;
                        bits.Glow(new Vector3(m.At.x, 0.03f, m.At.y) + way * Field.Reach * 0.9f, 0.012f, 0f, 0.8f, UI.Alpha(Team[m.Who], 1.4f), way * 0.1f + Vector3.up * 0.35f, 0.5f);
                    }
                    break;
                case Happening.MineFound: bits.Glow(new Vector3(m.At.x, 0.03f, m.At.y), 0.05f, 0.04f, 0.4f, new Color(0.5f, 1f, 0.55f, 1f)); break;
                case Happening.Won: foreach (var c in Cameras) c.Shake(0.7f, map.Spots[1]); break;
            }
            if (m.Kind == Happening.Boom) lastBoom = m.At;
        }
        Vector2 lastBoom;

        void Send(bool rocket, int side, Vector3 from, Vector2 to, float takes)
        {
            Shell shell = null;
            foreach (var one in shells) if (!one.Used && one.Rocket == rocket) { shell = one; break; }
            if (shell == null) shells.Add(shell = new Shell { Rocket = rocket, Model = ToyLook.Add(rocket ? "Rocket" : "Grenade", root) });
            shell.Model.Paint(Color.Lerp(ToyMen.Plastic(side), Color.white, 0.12f));
            shell.Used = true; shell.Side = side; shell.From = from; shell.T = shell.Puff = 0f; shell.Takes = takes;
            shell.To = new Vector3(to.x, ToyMarks.Ground(to) + (rocket ? 0.03f : 0.01f), to.y);
        }

        void Fly(float dt)
        {
            foreach (var one in shells)
            {
                one.T += dt;
                if (one.T >= one.Takes) one.Used = false;
                one.Model.Shown = one.Used;
                if (!one.Used) continue;
                float t = one.T / one.Takes;
                var at = Vector3.Lerp(one.From, one.To, t);
                if (one.Rocket)
                {
                    at.y += Mathf.Sin(t * Mathf.PI) * 0.03f;
                    one.Model.Root.SetPositionAndRotation(at, Quaternion.LookRotation(one.To - one.From) * Quaternion.Euler(0f, 0f, one.T * 500f));
                    bits.Glow(at - (one.To - one.From).normalized * 0.03f, 0.014f, 0f, 0.05f, new Color(1f, 0.7f, 0.3f, 1.4f));
                    for (one.Puff += dt; one.Puff > 0.016f; one.Puff -= 0.016f) bits.Smoke(at - (one.To - one.From).normalized * 0.035f, 0.008f, 0.020f, 0.75f, new Color(0.8f, 0.78f, 0.75f, 0.42f), Random.insideUnitSphere * 0.03f);
                }
                else
                {
                    at.y += Mathf.Sin(t * Mathf.PI) * (0.12f + 0.22f * (one.To - one.From).magnitude);
                    one.Model.Root.SetPositionAndRotation(at, Quaternion.Euler(one.T * 620f, one.T * 200f, 0f));
                }
                marks.Round(Shape.Spot, new Vector2(at.x, at.z), 0.022f, new Color(0f, 0f, 0f, 0.4f));
            }
        }

        // ---------------------------------------------------------------- a frame

        /// <summary>hands: of whoever plays on this machine.</summary>
        public void Update(ToyState s, float dt, List<ToyHand> hands)
        {
            time += dt;
            if (seed != s.Seed) { seed = s.Seed; seen = s.MomentCount; broken = 0; }
            if (s.MomentCount - seen > War.Kept) seen = s.MomentCount - War.Kept;
            for (; seen < s.MomentCount; seen++)
            {
                var m = s.Moments[seen % War.Kept];
                React(s, m);
                Happened?.Invoke(s, m);
            }
            if (broken != s.Broken)
            {
                broken = s.Broken;
                for (int i = 0; i < things.Length; i++) 
                {
                    bool gone = (broken >> i & 1) != 0;
                    if (things[i] != null) things[i].Shown = !gone;
                    if (rubble[i] != null) rubble[i].Shown = gone;
                }
            }

            Peep(s);
            // Everybody draws back when she's at the door.
            float back = s.Mom == Sim.Mom.Away ? 0f : 1f;
            foreach (var c in Cameras) c.Update(Mathf.Min(Time.unscaledDeltaTime, 0.1f), back);
            var by = Cameras[0].On ? Cameras[0] : Cameras[1];

            Things(s, dt);
            men.Shadows(s, marks);
            House.Update(s, dt, time, marks, light, by);
            men.Update(s, dt, time, id => House.Held(s, id));
            Fly(dt);
            if (hands != null) foreach (var h in hands) Point(s, h, own[h.Side]);
            bits.Update(dt, marks, light, by);
            light.Show();
            foreach (var o in own) o.Show();
            marks.Show();
        }

        /// <summary>A small picture of who comes through the door, on the virtual screen of UI. Empty while there's nobody.</summary>
        public Rect Window { get; private set; }
        float peeps;

        void Peep(ToyState s)
        {
            bool now = s.Winner < 0 && (s.Mom == Sim.Mom.Coming && s.MomT > Rules.MomWarn - 1.8f || s.Mom == Sim.Mom.Looking && s.MomT < 1.1f);
            peeps = Mathf.MoveTowards(peeps, now ? 1f : 0f, Time.unscaledDeltaTime * 5f);
            House.Peep.enabled = peeps > 0.02f;
            if (peeps <= 0.02f) { Window = default; return; }
            // Between the two halves of a shared screen, or on the right.
            bool both = Cameras[0].On && Cameras[1].On;
            const float wide = 372f, high = 250f;
            float x = both ? UI.W / 2f - wide / 2f : UI.W - wide - 34f, y = both ? 420f : 210f, tall = high * peeps;
            Window = new Rect(x, y + (high - tall) / 2f, wide, tall);
            House.Peep.rect = new Rect(Window.x / UI.W, 1f - Window.yMax / UI.H, Window.width / UI.W, Window.height / UI.H);
        }

        void Things(ToyState s, float dt)
        {
            for (int i = 0; i < things.Length; i++)
            {
                var c = map.Things[i];
                // What belongs to one of the other places has its shadow baked.
                if (c.What == Prop.Lamp || map.Index > 0 && !c.Breaks || (s.Broken >> i & 1) != 0) continue;
                if (c.Round) marks.Round(Shape.Spot, c.At, c.Half.x * 1.7f, new Color(0f, 0f, 0f, 0.7f));
                else
                {
                    float soft = Mathf.Min(0.05f, 0.02f + c.Half.x * 0.2f);
                    marks.Floor(Shape.Box, c.At, c.Half + new Vector2(soft, soft), c.Turn, new Color(0f, 0f, 0f, 0.55f), 2f * soft / (c.Half.x + soft));
                }
                if (wobble[i] <= 0f || things[i] == null || c.What == Prop.Box) continue;
                wobble[i] = Mathf.Max(0f, wobble[i] - dt * 2.2f);
                things[i].Root.localRotation = Quaternion.Euler(Mathf.Sin(time * 40f) * 2.5f * wobble[i], c.Turn, Mathf.Cos(time * 34f) * 2.5f * wobble[i]);
            }
            for (int i = 0; i < 3; i++)
            {
                int o = s.Owner[i];
                float hold = s.Hold[i], much = Mathf.Abs(hold);
                int who = o >= 0 ? o : hold < 0f ? 0 : 1; // below 0 is Player 1's: see War.Spots
                Color c = o >= 0 ? Team[o] : much > 0.01f ? Team[who] : new Color(0.92f, 0.88f, 0.76f);
                flags[i].Paint(o >= 0 ? ToyMen.Plastic(o) : new Color(0.80f, 0.78f, 0.70f));
                // Up the pole as it's taken.
                float up = o >= 0 ? Mathf.Lerp(0.45f, 1f, much) : 0.3f;
                cloths[i].localPosition = new Vector3(0f, (up - 1f) * 0.095f, 0f);
                cloths[i].localRotation = Quaternion.Euler(0f, Mathf.Sin(time * 1.3f + i * 2f) * 16f + Mathf.Sin(time * 3.7f + i) * 5f, 0f);
                marks.Round(Shape.Fill, map.Spots[i], Field.Reach, UI.Alpha(c, o >= 0 ? 0.80f : 0.62f), o < 0 && much < 0.01f ? 0f : much);
                marks.Round(Shape.Spot, map.Spots[i], Field.Reach * 1.05f, UI.Alpha(c, o >= 0 ? 0.13f : 0.05f), 0f, true);
                marks.Round(Shape.Spot, map.Spots[i], 0.042f, new Color(0f, 0f, 0f, 0.6f));
            }
            for (int i = 0; i < mines.Length; i++)
            {
                var m = s.Laid[i];
                if (!m.Here) { if (mines[i] != null) mines[i].Shown = false; continue; }
                if (mines[i] == null) mines[i] = ToyLook.Add("Mine", stuff, "Light");
                mines[i].Shown = true;
                mines[i].Paint(ToyMen.Plastic(m.Side));
                mines[i].Glow("Light", Mathf.Repeat(time * (m.Found ? 6f : 0.9f), 1f) < 0.3f ? 5f : 0.3f);
                mines[i].Root.localPosition = new Vector3(m.At.x, ToyMarks.Ground(m.At), m.At.y);
                // Only whoever laid it knows, until somebody finds it.
                mines[i].Layer(m.Found ? 0 : Make.PrivateLayer(m.Side));
                own[m.Side].Round(Shape.Ring, m.At, Rules.MineBlast, UI.Alpha(Team[m.Side], m.Age < Rules.MineArm ? 0.6f : 0.25f), 0.05f);
                if (m.Found) marks.Round(Shape.Ring, m.At, 0.05f + 0.02f * Mathf.Sin(time * 14f), new Color(0.5f, 1f, 0.55f, 0.8f), 0.12f, true);
            }
        }

        /// <summary>What a player sees of their own orders: who is picked, where they go, and what the special would reach.</summary>
        void Point(ToyState s, ToyHand h, ToyMarks mine)
        {
            Color c = Team[h.Side], bright = Color.Lerp(c, Color.white, 0.45f);
            for (int q = 0; q < Rules.Squads; q++)
            {
                bool picked = q == h.Picked;
                var unit = s.Of(h.Side, q);
                for (int n = 0; n < Rules.Men; n++)
                {
                    var m = s.Man(h.Side, q, n);
                    if (!m.Here || m.Act == Act.Held) continue;
                    float up = m.Aboard ? ToyYard.Deck + 0.002f : -1f;
                    if (picked) mine.Round(Shape.Ring, m.At, 0.046f, UI.Alpha(bright, 0.95f), 0.13f, false, up);
                    else mine.Round(Shape.Ring, m.At, 0.040f, UI.Alpha(c, 0.35f), 0.10f, false, up);
                }
                if (!s.Middle(h.Side, q, out var middle) || unit.Hand >= 0f) continue;
                float far = (unit.Goal - middle).magnitude;
                if (far < 0.16f) continue;
                Vector2 way = (unit.Goal - middle) / far;
                mine.Along(Shape.Dashes, middle + way * 0.10f, unit.Goal - way * 0.05f, picked ? 0.0055f : 0.0035f, UI.Alpha(picked ? bright : c, picked ? 0.75f : 0.3f), time * 1.5f);
                float beat = 1f - Mathf.Repeat(time * 1.4f, 1f);
                mine.Round(Shape.Ring, unit.Goal, 0.045f, UI.Alpha(picked ? bright : c, picked ? 0.9f : 0.35f), 0.16f);
                if (picked) mine.Round(Shape.Ring, unit.Goal, 0.045f + 0.05f * beat, UI.Alpha(bright, 0.5f * (1f - beat)), 0.08f);
            }
            if (!h.Playing || h.OverCard >= 0) return;
            var tip = h.OnFloor;
            if (h.Over >= 0)
            {
                // Over one of their other squads: it's about to be picked.
                for (int n = 0; n < Rules.Men; n++) { var m = s.Man(h.Side, h.Over, n); if (m.Here) mine.Round(Shape.Ring, m.At, 0.052f, new Color(1f, 1f, 1f, 0.9f), 0.10f, false, m.Aboard ? ToyYard.Deck + 0.002f : -1f); }
                return;
            }
            if (h.Rides)
            {
                // All aboard: both wagons light up.
                for (int i = 0; i < Rails.Wagons; i++) { var at = Rails.At(s.TrainAt - Rails.Coupling - i * Rails.Between, out float yaw); mine.Floor(Shape.Box, at, new Vector2(Rails.Wide, Rails.WagonLong - 0.01f), yaw, UI.Alpha(bright, 0.55f + 0.15f * Mathf.Sin(time * 8f)), 0.25f, false, ToyYard.Deck + 0.002f); }
            }
            else mine.Round(Shape.Ring, tip, 0.036f, UI.Alpha(bright, 0.9f), 0.16f);
            mine.Round(Shape.Spot, tip, 0.012f, UI.Alpha(bright, 0.9f));
            if (!h.CanSpecial) return;
            float reach = h.Picked == (int)Kind.Rifles ? Rules.GrenadeBlast : h.Picked == (int)Kind.Rockets ? Rules.RocketBlast + Rules.BarrageStray : 0f;
            if (reach > 0f) mine.Round(Shape.Aim, tip, reach, UI.Alpha(h.InReach ? new Color(1f, 0.85f, 0.4f) : new Color(0.6f, 0.6f, 0.6f), h.InReach ? 0.55f : 0.25f));
        }

        public void Close()
        {
            House.Close(); bits.Close(); marks.Close(); light.Close();
            foreach (var o in own) o.Close();
        }
    }
}
