using System.Collections.Generic;
using Dibs.Sim;
using UnityEngine;

namespace Dibs
{
    /// <summary>Everything there is to see of Shotgun: the shop, the lot, the storm, the two, and Mom.</summary>
    public sealed class DibsView : Foresight.IPicture<Game>
    {
        /// <summary>A word that pops up somewhere. Hue: 0 white, 1 yellow, 2 red.</summary>
        public sealed class Word { public string Text; public Vector3 At; public float T, Lasts, Size; public int Hue; }
        /// <summary>Something small that flies about by itself.</summary>
        sealed class Bit { public Prop Prop; public Vector3 At, Vel, Size, Turn, Spin; public float T, Lasts, Grow, Weight, Thick; public Color Hue; public bool Fades, Hot, Streak; }
        /// <summary>A light. Bright: how much it matters.</summary>
        struct Lamp { public Vector3 At; public float Reach; public Vector3 Hue; public float Counts, Down; }

        /// <summary>How much larger than they are things are drawn.</summary>
        const float Things = 1.55f;
        static readonly Vector3 warm = new Vector3(1.00f, 0.434f, 0.133f) * 3.2f, fire = new Vector3(1.00f, 0.195f, 0.022f) * 7f;
        static readonly Vector3 sun = new Vector3(0.30f, 0.44f, 0.86f).normalized;

        public readonly DibsEye Eye;
        readonly Transform root;
        readonly DibsBody[] bodies = new DibsBody[2];
        readonly DibsBody mom, clerk, porter;
        readonly Prop[] items = new Prop[Place.Things], halos = new Prop[Place.Things], shots = new Prop[4], milk = new Prop[6], rings = new Prop[5], discs = new Prop[5], held = new Prop[2], aerials = new Prop[2], feet = new Prop[2], movers = new Prop[Place.Moving], food = new Prop[4], cows = new Prop[2], doors = new Prop[4];
        readonly Prop[,] geese = new Prop[2, 4];
        float tossT = 9f; Vector3 tossAt, tossVel;
        readonly Prop tossed, blaze;
        readonly Prop roof, sky, rain, ride, rideDoor, rideGlass, momCart, heli, beam, tornado, falling, dog, till, strike;
        readonly Prop[] flames = new Prop[24];
        readonly Bit[] bits = new Bit[190];
        int nextBit;
        readonly List<(Vector3 At, float Size)> fires = new List<(Vector3, float)>();
        readonly List<Lamp> lamps = new List<Lamp>();
        readonly float[] smoke = new float[10];
        public readonly List<Word> Words = new List<Word>();

        // Where everybody is, a step ago and now
        readonly Vector2[] was = new Vector2[2], now = new Vector2[2], at = new Vector2[2];
        readonly float[] wasYaw = new float[2], nowYaw = new float[2], yaw = new float[2], wasHigh = new float[2], nowHigh = new float[2], high = new float[2], used = { 9f, 9f }, geeseFrom = new float[2];
        readonly Foresight.Slip[] slide = new Foresight.Slip[2];
        readonly Vector4[] lampAt = new Vector4[12], lampHue = new Vector4[12];
        static readonly int sunId = Shader.PropertyToID("_DibsSun"), skyId = Shader.PropertyToID("_DibsSky"), aheadId = Shader.PropertyToID("_DibsAhead"), lampId = Shader.PropertyToID("_DibsLamp"), hueId = Shader.PropertyToID("_DibsHue"), beamId = Shader.PropertyToID("_DibsBeam");
        float clock, flash, nextFlash = 2f, nextBoom = 1.5f, struck = 9f, blink, strikeTurn, open;
        Vector3 struckAt, boomAt; float boomT = 9f, boomSize;
        /// <summary>Thunder: how long ago lightning struck far away, and booms, for whoever makes the noise.</summary>
        public float Flashed { get; private set; } = 9f;
        public float Boomed { get; private set; } = 9f;
        public Vector3 BoomedAt => boomAt;
        /// <summary>One more thing has gone over the glass at the register.</summary>
        public int Beeps { get; private set; }
        public bool Stepped(int p) => bodies[p].Stepped;

        static float Chance(int n) => Place.Luck(77, n, 0f, 1f);
        static Vector3 V(Vector2 p, float up = 0f) => new Vector3(p.x, up, p.y);
        static Quaternion Way(float yaw) => Quaternion.Euler(0f, 90f - yaw, 0f);

        public DibsView(Transform parent)
        {
            root = parent;
            var light = Make.Sun(parent, Color.white, 1f, Quaternion.LookRotation(-sun).eulerAngles);
            light.shadowStrength = 1f; light.shadowBias = 0.03f; light.shadowNormalBias = 0.3f;
            Eye = new DibsEye(parent);

            foreach (string s in new[] { "Shop", "Front", "Verge", "Shops", "Trees" }) new Prop(parent, s, s == "Shop" || s == "Front", -1, s != "Shop");
            new Prop(parent, "Ground", false).Ground(); new Prop(parent, "Lines", false).Ground(); new Prop(parent, "Shop glass", false, 3); new Prop(parent, "Fridge glass", false, 3);
            roof = new Prop(parent, "Roof", false) { Shown = false };
            sky = new Prop(parent, "Sky", false); sky.At.localScale = Vector3.one * 390f;
            rain = new Prop(parent, DibsLook.Rain, "Rain", false, 2);
            var sign = new Prop(parent, "Sign", true, -1, true); sign.Glow(-2.4f); sign.Put(new Vector3(-25f, 0f, 80f), Quaternion.Euler(0f, -14f, 0f), 1.25f);
            for (int s = 0; s < 2; s++) { doors[s * 2] = new Prop(parent, "Door"); doors[s * 2 + 1] = new Prop(parent, "Door glass", false, 3); }
            till = new Prop(parent, "Till"); till.Put(new Vector3(4.75f, 0.92f, -2.3f), Quaternion.Euler(0f, 90f, 0f));

            // Lamps along both sides, where there is no road
            foreach (float y in lampRows) for (int s = -1; s < 2; s += 2) new Prop(parent, "Lamp", true, -1, true).Put(new Vector3(s * LampSide, 0f, y), Quaternion.identity);
            // What is parked, and one row further out
            for (int side = -1; side < 2; side += 2)
                for (int row = 1; row < 3; row++)
                    for (int k = 0; k < 24; k++)
                    {
                        string all = Place.Parked[side < 0 ? 0 : 1];
                        char what = k < all.Length ? all[k] : '.';
                        if (row == 2) { float y = Place.Row(k); int n = 500 + k * 2 + (side > 0 ? 1 : 0); what = Chance(n) < 0.32f || y > Place.RoadFrom - 2.6f && y < Place.RoadTo + 2.6f ? '.' : "abcdefgh"[(int)(Chance(n + 90) * 7.99f)]; }
                        if (what < 'a' || what > 'h') continue;
                        int luck = 700 + k * 4 + row * 200 + (side > 0 ? 1 : 0);
                        float x = row == 1 ? side * (Place.Lane + Place.Deep * 0.5f) : side * (Place.Side + 0.8f + Place.Deep * 0.5f);
                        Car(new Prop(parent, Model(what, row), true, -1, true), luck + 3).Put(new Vector2(x + Chance(luck) * 0.2f - 0.1f, Place.Row(k)), 0f, (Chance(luck + 1) < 0.7f ? 90f + side * 90f : 90f - side * 90f) + Chance(luck + 2) * 4f - 2f);
                    }
            // What burns
            var first = Place.Wrecks[0].Mid; var second = Place.Wrecks[1].Mid;
            new Prop(parent, "Burnt", true, -1, true).Put(first, 0f, 4f); new Prop(parent, "Burnt", true, -1, true).Put(second, 0f, 82f);
            fires.Add((V(first, 0.75f), 1.5f)); fires.Add((V(second, 0.75f), 1.5f)); fires.Add((new Vector3(-24f, 0f, 47f), 3.6f)); fires.Add((new Vector3(27f, 0f, 70f), 4.2f)); fires.Add((new Vector3(-6.95f, 0.8f, Place.Row(6)), 1.2f));
            foreach (var h in Place.Hurdles)
                new Prop(parent, h.What == Hurdle.Sort.Hole ? "Hole" : h.What == Hurdle.Sort.Lamp ? "Lamp down" : h.What == Hurdle.Sort.Crates ? "Crates" : "Cone", true, -1, true).Put(V(h.At), Quaternion.Euler(0f, h.What == Hurdle.Sort.Lamp ? 5f : 0f, 0f), Vector3.one);

            ride = new Prop(parent, "Ride", true, -1, true); rideDoor = new Prop(parent, "Ride door", true, -1, true); rideGlass = new Prop(parent, "Ride glass", false, 3);
            ride.Put(rideAt, rideWay); rideGlass.Put(rideAt, rideWay);
            dog = new Prop(parent, "Dog");
            string[] backing = { "Sport", "Saloon", "Estate" };
            for (int n = 0; n < movers.Length; n++) movers[n] = new Prop(parent, n < 3 ? backing[n] : n < 7 ? "Fast " + (n - 3) : n == 7 ? "Carts" : "Cart", true, -1, true);
            for (int n = 0; n < 3; n++) movers[n].Paint(paints[n * 2]); movers[5].Paint(paints[1]);
            heli = new Prop(parent, "Heli", true, -1, true); beam = new Prop(parent, "Beam", false, 1); beam.Tint(new Color(0.75f, 0.88f, 1f), 0.16f);
            blaze = new Prop(parent, "Disc", false, 5) { Shown = false };
            tossed = new Prop(parent, "Saloon", true, -1, true) { Shown = false };
            tornado = new Prop(parent, "Tornado", false); tornado.Tint(new Color(0.12f, 0.15f, 0.17f), 0.8f);
            for (int i = 0; i < cows.Length; i++) cows[i] = new Prop(parent, "Cow", false);
            falling = new Prop(parent, "Burnt", true, -1, true) { Shown = false }; strike = new Prop(parent, "Strike", false, 0) { Shown = false };

            for (int p = 0; p < 2; p++)
            {
                bodies[p] = new DibsBody(parent, p == 0 ? "Red" : "Blue");
                held[p] = new Prop(parent, "Umbrella", true, -1, true) { Shown = false }; aerials[p] = new Prop(parent, "Aerial") { Shown = false };
                feet[p] = new Prop(parent, "Ring", false, 0); feet[p].Tint(p == 0 ? DibsPaper.Red : DibsPaper.Blue, 0.34f);
                for (int i = 0; i < 4; i++) geese[p, i] = new Prop(parent, "Goose 0", true, -1, true) { Shown = false };
            }
            mom = new DibsBody(parent, "Mom"); clerk = new DibsBody(parent, "Clerk"); porter = new DibsBody(parent, "Clerk"); momCart = new Prop(parent, "Mom cart", true, -1, true);
            for (int i = 0; i < items.Length; i++) { items[i] = new Prop(parent, "Melon"); halos[i] = new Prop(parent, "Disc", false, 0); }
            for (int i = 0; i < shots.Length; i++) shots[i] = new Prop(parent, "Melon") { Shown = false };
            for (int i = 0; i < milk.Length; i++) milk[i] = new Prop(parent, "Milk pool", false) { Shown = false };
            for (int i = 0; i < rings.Length; i++) { rings[i] = new Prop(parent, "Ring", false, 0) { Shown = false }; discs[i] = new Prop(parent, "Disc", false, 0) { Shown = false }; }
            for (int i = 0; i < food.Length; i++) food[i] = new Prop(parent, "Food " + i);
            for (int i = 0; i < flames.Length; i++) { flames[i] = new Prop(parent, "Flame", false, -1, true) { Shown = false }; flames[i].Hot(3.4f); }
            for (int i = 0; i < bits.Length; i++) bits[i] = new Bit { Prop = new Prop(parent, "Bit", false, -1, true) { Shown = false } };
        }

        /// <summary>What a letter in Place.Parked looks like. The finest one is only for those next to the lane.</summary>
        static string Model(char what, int row) => what == 'b' || what == 'd' ? row == 1 ? "Estate" : "Saloon" : what == 'c' || what == 'f' ? "Van" : what == 'g' ? "Sport" : "Saloon";
        static readonly Color[] paints = { Hex(0xB3261E), Hex(0x1F4E8C), Hex(0xD8DBDD), Hex(0x2E3338), Hex(0x8D969E), Hex(0x23705F), Hex(0xE2A024), Hex(0x6E8FA8), Hex(0xC85A1E), Hex(0x5B2A3C), Hex(0xBFB59A), Hex(0x3C5A34) };
        static Color Hex(int c) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
        static Prop Car(Prop p, int luck) => p.Paint(paints[(int)(Chance(luck) * (paints.Length - 0.01f))]);

        // The family's car, and what is where in it: right, up, ahead, as it says in Art/Shotgun/motor.py
        static readonly Vector3 rideAt = new Vector3(0.2f, 0f, Place.Goal);
        static readonly Quaternion rideWay = Quaternion.Euler(0f, 90f, 0f);
        static readonly Vector3 hinge = new Vector3(0.966f, 0f, 1.298f), wheelSeat = new Vector3(-0.42f, 0.70f, 0.12f), frontSeat = new Vector3(0.42f, 0.70f, 0.02f), backSeat = new Vector3(0.43f, 0.72f, -1.02f), dogRides = new Vector3(-0.34f, 0.64f, -0.98f), dogWaits = new Vector3(0.12f, 0.64f, -1.0f);
        static Vector3 InRide(Vector3 p) => rideAt + rideWay * p;
        /// <summary>When everybody is in, somebody shuts the door.</summary>
        const float Shut = 1.5f, Ajar = 72f;

        const float LampSide = Place.Side + 0.4f;
        static readonly float[] lampRows = { 7f, 21.5f, 36.6f, 51.5f, 66.2f };

        // ---------------------------------------------------------------- what the game says

        /// <summary>Another game, or the same one from somewhere else: nothing slides there.</summary>
        public void Reset(Game g)
        {
            for (int p = 0; p < 2; p++)
            {
                was[p] = now[p] = at[p] = g.P[p].Pos; wasYaw[p] = nowYaw[p] = yaw[p] = g.P[p].Yaw; wasHigh[p] = nowHigh[p] = g.P[p].High; slide[p] = default; used[p] = 9f; bodies[p].Fresh();
            }
            for (int i = 0; i < items.Length; i++) { items[i].Model = g.Items[i].Kind.ToString(); bool rare = g.Items[i].Kind == Good.Key || g.Items[i].Kind == Good.Aerial; halos[i].Tint(rare ? new Color(0.45f, 0.95f, 1f) : DibsPaper.Yellow, rare ? 0.10f : 0.055f); }
            foreach (var b in bits) { b.Lasts = 0f; b.Prop.Shown = false; }
            Words.Clear();
            mom.Fresh(); clerk.Fresh(); porter.Fresh(); Eye.Fresh();
            open = g.Since > 0f ? 1f : 0f; flash = 0f; struck = boomT = tossT = Flashed = Boomed = 9f; Beeps = 0;
        }

        /// <summary>After every step of the game.</summary>
        public void Tick(Game g) { for (int p = 0; p < 2; p++) { was[p] = now[p]; now[p] = g.P[p].Pos; wasYaw[p] = nowYaw[p]; nowYaw[p] = g.P[p].Yaw; wasHigh[p] = nowHigh[p]; nowHigh[p] = g.P[p].High; } }
        /// <summary>Instead of that, for whoever isn't the host: their game goes back and forth between two pictures.</summary>
        public void Follow(Game a, Game b) { for (int p = 0; p < 2; p++) { was[p] = a.P[p].Pos; now[p] = b.P[p].Pos; wasYaw[p] = a.P[p].Yaw; nowYaw[p] = b.P[p].Yaw; wasHigh[p] = a.P[p].High; nowHigh[p] = b.P[p].High; } }

        static Vector3 Between(Game a, Game b, int p, float t) => Vector2.LerpUnclamped(a.P[p].Pos, b.P[p].Pos, t);
        void Foresight.IPicture<Game>.Mark(Game a, Game b, float t) { for (int p = 0; p < 2; p++) slide[p].Mark(Between(a, b, p, t)); }
        void Foresight.IPicture<Game>.Settle(Game a, Game b, float t) { for (int p = 0; p < 2; p++) slide[p].Settle(Between(a, b, p, t), 3f); }
        void Foresight.IPicture<Game>.Fade(float left) { for (int p = 0; p < 2; p++) slide[p].Fade(left); }

        /// <summary>me: who sits at this machine, or -1 if somebody only watches.</summary>
        public void Happen(Game g, Sim.Event e, int me)
        {
            bool mine = e.Who == me || me < 0;
            switch (e.Kind)
            {
                case Ev.Use:
                    used[e.Who] = 0f;
                    if (e.N == (int)Good.Key) { blink = 1.1f; Say("CLUNK", new Vector3(0.3f, 2.2f, Place.Goal), 1.1f, 1f, 1); }
                    if (e.N == (int)Good.Drink) for (int i = 0; i < 10; i++) Fly("Bit", bodies[e.Who].Grip, Any(1.4f) + Vector3.up * 1.6f, 0.06f, 0.6f, 8f, new Color(0.4f, 1f, 0.45f));
                    break;
                case Ev.Splat:
                    if (e.N == (int)Good.Melon)
                    {
                        for (int i = 0; i < 18; i++) Fly(i % 3 == 0 ? "Chunk" : "Rind", V(e.At, 0.5f), Any(3.2f) + Vector3.up * Random.Range(1f, 4f), Random.Range(0.06f, 0.2f), 1.4f, 12f, i % 3 == 0 ? new Color(0.13f, 0.45f, 0.14f) : new Color(0.92f, 0.14f, 0.18f));
                        Say("SPLAT!", V(e.At, 1.6f), 0.8f, 1.1f, 2);
                    }
                    if (e.N == (int)Good.Milk) for (int i = 0; i < 9; i++) Fly("Rind", V(e.At, 0.4f), Any(1.6f) + Vector3.up * 1.8f, 0.07f, 0.8f, 10f, Color.white);
                    if (e.N == (int)Good.Bread) geeseFrom[1 - e.Who] = Random.value < 0.5f ? -1f : 1f;
                    break;
                case Ev.Shove: Eye.Shake(mine || 1 - e.Who == me ? 0.45f : 0.2f); Puffs(V(e.At, 1f), 5, 0.25f, 0.8f, 0.4f); break;
                case Ev.Hurt:
                    if (e.Who == me || me < 0) Eye.Shake(e.N == (int)Hit.Shove || e.N == (int)Hit.Hurdle ? 0.4f : 0.8f);
                    if (e.N == (int)Hit.Car) Say("HONK!", V(e.At, 2.2f), 1f, 1.3f, 1);
                    if (e.N == (int)Hit.Carts) Say("CLANG!", V(e.At, 2f), 0.9f, 1.1f, 0);
                    break;
                case Ev.Block:
                    Say("BLOCKED", V(e.At, 2.4f), 0.9f, 1f, 0);
                    Fly("Umbrella", V(e.At, 1.7f), new Vector3(Random.Range(-3f, 3f), 5f, -2f), 1.1f, 2.2f, 5f, Color.white, false);
                    break;
                case Ev.Bolt:
                    struck = 0f; struckAt = V(e.At); strikeTurn = Random.Range(0f, 360f); flash = 1f; Eye.Shake((e.At - at[Mathf.Max(0, me)]).magnitude < 6f ? 0.8f : 0.35f);
                    for (int i = 0; i < 16; i++) Fly("Bit", V(e.At, 0.2f), Any(5f) + Vector3.up * Random.Range(1f, 6f), Random.Range(0.03f, 0.09f), 0.8f, 12f, new Color(0.8f, 0.94f, 1f));
                    Puffs(V(e.At, 0.3f), 4, 0.6f, 1.2f, 0.5f);
                    break;
                case Ev.Crash: Boom(V(e.At, 0.2f), 3.4f); Eye.Shake(1f); for (int i = 0; i < 14; i++) Fly("Chunk", V(e.At, 0.8f), Any(6f) + Vector3.up * Random.Range(3f, 9f), Random.Range(0.1f, 0.35f), 2f, 12f, new Color(0.1f, 0.1f, 0.12f)); break;
                case Ev.Paid: Eye.Shake(0.35f); flash = 0.7f; break;
                case Ev.Rattle: if (e.Who == me) blink = Mathf.Max(blink, 0.25f); break;
            }
        }

        void Say(string text, Vector3 where, float lasts, float size, int hue) { Words.RemoveAll(w => (w.At - where).sqrMagnitude < 0.5f); Words.Add(new Word { Text = text, At = where, Lasts = lasts, Size = size, Hue = hue }); }
        static Vector3 Any(float far) { float a = Random.value * Mathf.PI * 2f, v = far * Random.Range(0.25f, 1f); return new Vector3(Mathf.Cos(a) * v, 0f, Mathf.Sin(a) * v); }

        Bit Fly(string model, Vector3 from, Vector3 vel, float size, float lasts, float weight, Color hue, bool tint = true)
        {
            var b = bits[nextBit = (nextBit + 1) % bits.Length];
            b.Prop.Model = model; b.Prop.Air = -1; b.Prop.Tint(hue, tint ? 1f : 0f); b.Prop.Shown = true;
            b.At = from; b.Vel = vel; b.Size = Vector3.one * size; b.T = 0f; b.Lasts = lasts * Random.Range(0.75f, 1.2f); b.Grow = 0f; b.Weight = weight; b.Fades = false; if (b.Hot) b.Prop.Hot(0f); b.Hot = b.Streak = false; b.Hue = hue; b.Thick = 1f;
            b.Turn = new Vector3(Random.Range(0f, 360f), Random.Range(0f, 360f), 0f); b.Spin = new Vector3(Random.Range(-500f, 500f), Random.Range(-500f, 500f), 0f);
            return b;
        }
        void Puff(Vector3 from, Vector3 vel, float size, float grow, float lasts, float thick, Color hue)
        {
            var b = Fly("Smoke", from, vel, size, lasts, 0f, hue);
            b.Prop.Air = 4; b.Grow = grow; b.Fades = true; b.Thick = thick; b.Spin = new Vector3(0f, Random.Range(-40f, 40f), 0f);
        }
        void Puffs(Vector3 from, int many, float size, float lasts, float thick) { for (int i = 0; i < many; i++) Puff(from + Any(0.3f), Any(1f) + Vector3.up * 0.6f, size, size * 1.6f, lasts, thick * 0.6f, new Color(0.45f, 0.52f, 0.56f)); }

        /// <summary>Like in the films: white-hot in the middle, spikes of fire, black smoke, sparks all over the place, and sometimes a car.</summary>
        public void Boom(Vector3 where, float size, bool car = false)
        {
            boomAt = where; boomSize = size; boomT = 0f; Boomed = 0f;
            for (int i = 0; i < 4; i++)
            {
                var b = Fly("Boom", where + (i == 0 ? Vector3.zero : Any(size * 0.42f)) + Vector3.up * (size * 0.16f * i), Vector3.up * size * 0.22f, size * (i == 0 ? 1.15f : 0.8f - 0.1f * i), 1.35f - 0.12f * i, 0f, Color.white, false);
                b.Lasts = 1.35f - 0.12f * i; b.Spin = new Vector3(0f, 14f, 0f); b.Turn = new Vector3(0f, Random.Range(0f, 360f), 0f); b.Grow = -1f; b.Hot = true;
            }
            for (int i = 0; i < 11; i++)
            {
                // Black on top, and still glowing red below
                float up = Random.Range(0.35f, 1.35f);
                Puff(where + Any(size * 0.55f) + Vector3.up * size * up, Any(size * 0.12f) + Vector3.up * size * 0.32f, size * Random.Range(0.20f, 0.36f), size * 0.16f, 3.2f, 0.92f, Color.Lerp(new Color(0.42f, 0.13f, 0.04f), new Color(0.05f, 0.06f, 0.075f), up - 0.1f));
            }
            for (int i = 0; i < 34; i++)
            {
                var b = Fly("Bit", where + Vector3.up * size * 0.35f, Any(size * 1.9f) + Vector3.up * size * Random.Range(0.3f, 2.3f), Random.Range(0.012f, 0.022f) * size, 1.9f, 7f, new Color(1f, 0.60f, 0.22f));
                b.Streak = true;
            }
            for (int i = 0; i < 7; i++) Fly("Chunk", where + Vector3.up * size * 0.3f, Any(size * 1.3f) + Vector3.up * size * Random.Range(0.8f, 2f), Random.Range(0.03f, 0.07f) * size, 2f, 10f, new Color(0.05f, 0.05f, 0.06f));
            if (!car) return;
            tossT = 0f; tossAt = where + new Vector3(-Mathf.Sign(where.x) * 1.5f, 0.5f, -1f); tossVel = new Vector3(-Mathf.Sign(where.x) * 1.2f, size * 1.75f, -0.8f);
            tossed.Model = Model("aceg"[Random.Range(0, 4)], 2); tossed.Paint(paints[Random.Range(0, paints.Length)]);
        }

        public Vector3 Head(int p) => bodies[p].Top;
        public Vector2 Where(int p) => at[p];
        /// <summary>Where something on the shelves is.</summary>
        public Vector3 Shown(Game g, int item) => V(g.Items[item].Pos, Up(g.Items[item]) + 0.6f);
        static float Up(in Item it) { if (!it.Floor) foreach (var b in Place.Shop) if (it.Pos.x > b.Min.x && it.Pos.x < b.Max.x && it.Pos.y > b.Min.y && it.Pos.y < b.Max.y) return b.High; return 0.02f; }

        // ---------------------------------------------------------------- one picture

        /// <summary>t: how far from the last step to the next this picture is.</summary>
        public void Draw(Game g, int me, float t, float dt)
        {
            clock += dt; Flashed += dt; Boomed += dt; struck += dt; boomT += dt;
            float since = g.Since - Rules.Frame * (1f - t);
            lamps.Clear();
            for (int p = 0; p < 2; p++)
            {
                bool jumps = (now[p] - was[p]).sqrMagnitude > 1f;
                at[p] = (jumps ? now[p] : Vector2.LerpUnclamped(was[p], now[p], t)) + (Vector2)slide[p].By;
                yaw[p] = Mathf.LerpAngle(wasYaw[p], nowYaw[p], t); high[p] = Mathf.LerpUnclamped(wasHigh[p], nowHigh[p], t);
                used[p] += dt;
            }
            int led = me >= 0 ? me : at[0].y > at[1].y ? 0 : 1;
            var who = at[led];
            if (g.P[led].Act == Act.In) who = Place.Seat;
            Eye.Show(g, who, high[led], g.P[led].Fast > 0f ? 1f : g.P[led].Float > 0f ? 0.3f : 0f, clock, dt);
            roof.Shown = Eye.Below;

            People(g, me, since, dt);
            Shopping(g, me, dt);
            Outside(g, since, dt);
            Storm(g, dt);
            Bits(g, dt);
            Lights(g, since);
            Words.RemoveAll(w => (w.T += dt) >= w.Lasts);
        }

        void People(Game g, int me, float since, float dt)
        {
            for (int p = 0; p < 2; p++)
            {
                var it = g.P[p];
                int won = !g.Over || g.Winner < 0 ? 0 : g.Winner == p ? 1 : -1;
                bool sits = g.Over && Eye.Swoop >= 1f && (won > 0 || endT > 0.7f);
                if (sits && won != 0) bodies[p].Sit(InRide(won > 0 ? frontSeat : backSeat), rideWay, won > 0 ? DibsBody.Chair.Won : DibsBody.Chair.Lost, clock, dt);
                else bodies[p].Play(it, V(at[p]), yaw[p], clock, used[p], dt);

                bool shield = it.Shield > 0f && !g.Over, floats = it.Float > 0f && !g.Over;
                held[p].Shown = shield || floats;
                if (held[p].Shown)
                {
                    held[p].Model = floats ? "Balloons" : "Umbrella";
                    float sway = Mathf.Sin(clock * 3f + p) * 5f;
                    var turn = Quaternion.Euler(floats ? -14f + sway : -10f, 0f, sway - 12f * g.Wind);
                    held[p].Put(bodies[p].Grip + turn * new Vector3(0f, floats ? -0.05f : -0.22f, 0f), turn, floats ? 1.5f : 1.35f);
                }
                // It is on their back, and every hair stands up
                bool aerial = it.Aerial > 0f && it.Act != Act.In;
                aerials[p].Shown = aerial;
                if (aerial)
                {
                    aerials[p].Put(bodies[p].Where(DibsBody.Chest, new Vector3(0f, 0.12f, -0.17f)), bodies[p].Turned(DibsBody.Chest) * Quaternion.Euler(-10f, 0f, 0f), 1.1f);
                    if (Random.value < dt * 22f) Fly("Bit", bodies[p].Where(DibsBody.Chest, new Vector3(0f, 1.1f, -0.2f)), Any(1.6f) + Vector3.up, 0.04f, 0.25f, 0f, new Color(0.7f, 0.92f, 1f));
                    lamps.Add(new Lamp { At = V(at[p], 2.4f), Reach = 5f, Hue = new Vector3(0.5f, 0.85f, 1f) * (1.2f + Mathf.Sin(clock * 60f)), Counts = 3f });
                }
                Flock(g, p, dt);
                if (bodies[p].Stepped && g.Open && at[p].y > 0.4f && it.High <= 0f) for (int i = 0; i < 3; i++) Fly("Bit", V(at[p], 0.05f), Any(1.3f) + Vector3.up * 1.7f, 0.035f, 0.3f, 10f, new Color(0.30f, 0.42f, 0.48f));
                if (it.Fast > 0f && !g.Over && Random.value < dt * 30f) Fly("Bit", V(at[p], Random.Range(0.3f, 1.5f)) + Any(0.3f), V(-it.Vel * 0.3f), 0.05f, 0.4f, 0f, new Color(0.35f, 1f, 0.42f));
                feet[p].Shown = !g.Open;
                feet[p].Put(V(at[p], 0.035f), Quaternion.identity, new Vector3(0.52f, 1f, 0.52f) * (1f + 0.15f * high[p]));
            }
            endT = g.Over ? endT + dt : 0f;

            // Mom takes her time
            bool drives = g.Over && endT > 0.35f;
            if (drives) mom.Sit(InRide(wheelSeat), rideWay, DibsBody.Chair.Wheel, clock, dt);
            else if (since <= 0.4f) mom.Stroll(V(Place.Mom), 0f, 0f, clock, dt);
            else
            {
                float s = since - 0.4f, first = Mathf.Min(s * 1.25f, 3.0f), rest = Mathf.Max(0f, s * 1.25f - 3.0f);
                var spot = new Vector2(Mathf.Lerp(Place.Mom.x, 0.9f, first / 3f), Mathf.Lerp(Place.Mom.y, -1.5f, first / 3f) + rest);
                mom.Stroll(V(spot), rest > 0f ? 90f : 152f, 1.25f, clock, dt);
                momWay = Mathf.LerpAngle(momWay, rest > 0f ? 90f : 152f, 1f - Mathf.Exp(-6f * dt));
                momCart.Put(V(spot + new Vector2(Mathf.Cos(momWay * Mathf.Deg2Rad), Mathf.Sin(momWay * Mathf.Deg2Rad)) * 0.78f), Way(momWay), 1f);
            }
            if (since <= 0.4f) { momWay = 152f; momCart.Put(new Vector3(3.5f, 0f, -1.35f), Quaternion.Euler(0f, 10f, 0f)); }
            dog.Put(InRide(g.Over ? dogRides : dogWaits) + Vector3.up * (0.02f * Mathf.Abs(Mathf.Sin(clock * 5f))), rideWay * Quaternion.Euler(0f, g.Over ? 38f : 90f + 10f * Mathf.Sin(clock * 1.3f), 0f), 0.86f);
            float ajar = g.Over ? Ajar * (1f - Mathf.SmoothStep(0f, 1f, (endT - Shut) / 0.35f)) : Ajar;
            if (g.Over && ajar <= 0f && doorT > 0f) Eye.Shake(0.25f);
            doorT = ajar;
            rideDoor.Put(InRide(hinge), rideWay * Quaternion.Euler(0f, -ajar, 0f));

            // Somebody has to put the carts away, storm or no storm
            var carts = Place.Move(g.Seed, 7, Mathf.Max(0f, since)); float side = carts.Vel.x >= 0f ? 1f : -1f;
            porter.Shown = Eye.Swoop > 0f;
            porter.Stroll(V(carts.At - new Vector2(side * 2.15f, 0f)), side > 0f ? 0f : 180f, 1.2f, clock, dt);
        }
        float endT, doorT, momWay = 152f;

        /// <summary>What comes for whoever has bread on them.</summary>
        void Flock(Game g, int p, float dt)
        {
            var it = g.P[p];
            bool any = it.Geese > 0f && !g.Over;
            float comes = Mathf.Clamp01((Rules.GeeseFor + Rules.GeeseIn - it.Geese) / Rules.GeeseIn), leaves = Mathf.Clamp01(1f - it.Geese / 0.4f);
            for (int i = 0; i < 4; i++)
            {
                geese[p, i].Shown = any;
                if (!any) continue;
                float a = i * 1.571f + clock * (2.2f + 0.3f * i), far = 0.62f + 0.12f * Mathf.Sin(clock * 9f + i * 2f);
                var round = V(at[p], high[p] + 1.05f + 0.35f * Mathf.Sin(clock * 6f + i * 1.7f)) + new Vector3(Mathf.Cos(a) * far, 0f, Mathf.Sin(a) * far);
                var from = V(at[p]) + new Vector3(geeseFrom[p] * 9f, 6f + i, 5f + 2f * i);
                var spot = Vector3.Lerp(from, round, comes * comes * (3f - 2f * comes)) + Vector3.up * (leaves * 5f);
                geese[p, i].Model = "Goose " + (int)Mathf.Repeat(clock * 14f + i, 4f);
                var look = V(at[p], high[p] + 1.4f) - spot; look.y *= 0.3f;
                geese[p, i].Put(spot, Quaternion.LookRotation(look.sqrMagnitude > 0.01f ? look : Vector3.forward) * Quaternion.Euler(comes >= 1f ? 18f * Mathf.Sin(clock * 20f + i) : 0f, 0f, 0f), 1.25f);
            }
            if (any && comes >= 1f && Random.value < dt * 14f) Fly("Bit", V(at[p], 1.4f), Any(1.4f) + Vector3.up, 0.06f, 0.9f, 1.5f, new Color(0.75f, 0.78f, 0.80f));
        }

        void Shopping(Game g, int me, float dt)
        {
            int near = me >= 0 && !g.Open && g.P[me].Act == Act.Free ? g.Nearest(me) : -1;
            for (int i = 0; i < items.Length; i++)
            {
                ref var it = ref g.Items[i];
                bool there = it.By < 0 && at[0].y < 24f;
                items[i].Shown = there; halos[i].Shown = there && !g.Open;
                if (!there) continue;
                float up = Up(it), pick = i == near ? 1f : 0f, bob = 0.05f + 0.04f * Mathf.Sin(clock * 2.5f + i) + 0.10f * pick;
                items[i].Put(V(it.Pos, up + (g.Open ? 0f : bob)), Quaternion.Euler(0f, clock * (30f + 90f * pick) + i * 40f, 0f), Things * (1f + 0.18f * pick));
                halos[i].Put(V(it.Pos, up + 0.03f), Quaternion.identity, new Vector3(0.52f, 1f, 0.52f) * (1f + 0.35f * pick));
            }
            rings[4].Shown = near >= 0;
            if (near >= 0) { rings[4].Tint(DibsPaper.Yellow, 0.5f); rings[4].Put(V(g.Items[near].Pos, Up(g.Items[near]) + 0.05f), Quaternion.identity, Vector3.one * (0.72f + 0.05f * Mathf.Sin(clock * 8f))); }

            // What Mom has on the belt. The last thing goes over the glass when the time is up
            float beat = g.Shopping / 1.25f; int left = Mathf.CeilToInt(beat);
            if (left != lastLeft) { if (left < lastLeft) { Beeps++; beep = 1f; } lastLeft = left; }
            beep = Mathf.MoveTowards(beep, 0f, dt * 4f);
            for (int i = 0; i < food.Length; i++)
            {
                int n = left - 1 - i; float along = i + (beat - Mathf.Floor(beat));
                food[i].Shown = n >= 0 && !g.Open;
                if (!food[i].Shown) continue;
                food[i].Model = "Food " + n % 4;
                food[i].Put(new Vector3(4.5f, 0.93f, -2.45f - along * 0.42f), Quaternion.Euler(0f, n * 70f, 0f), 1.1f);
            }
            clerk.Till(new Vector3(5.75f, 0f, -2.6f), 180f, beep, clock, dt);
            open = Mathf.MoveTowards(open, g.Open ? 1f : 0f, dt * 2.2f);
            for (int s = 0; s < 2; s++) for (int k = 0; k < 2; k++) doors[s * 2 + k].Put(new Vector3((s == 0 ? -1f : 1f) * 2.05f * open, 0f, 0.18f * open), s == 0 ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity);
        }
        int lastLeft; float beep;

        void Outside(Game g, float since, float dt)
        {
            for (int n = 0; n < movers.Length; n++)
            {
                var m = Place.Move(g.Seed, n, Mathf.Max(0f, since));
                movers[n].Shown = m.On && Eye.Swoop > 0f || n < 3;
                if (n < 3) { bool left = m.At.x < 0f; movers[n].Put(m.At, 0f, left ? 180f : 0f); if (m.Vel.x * m.At.x < -0.5f) lamps.Add(new Lamp { At = V(m.At + new Vector2(left ? 2.6f : -2.6f, 0f), 0.6f), Reach = 5f, Hue = new Vector3(1f, 0.35f, 0.25f) * 1.6f, Counts = 1.4f }); }
                else if (n < 7) { float to = m.Vel.x > 0f ? 0f : 180f; movers[n].Put(m.At, 0.02f * Mathf.Abs(Mathf.Sin(clock * 17f + n)), to); if (m.On) lamps.Add(new Lamp { At = V(m.At + new Vector2(m.Vel.x > 0f ? 5f : -5f, 0f), 0.7f), Reach = 9f, Hue = new Vector3(1f, 0.92f, 0.75f) * 2.2f, Counts = 1.6f }); }
                else if (n == 7) movers[n].Put(V(m.At), Quaternion.Euler(0f, m.Vel.x >= 0f ? 0f : 180f, 0f));
                else movers[n].Put(m.At, 0f, clock * 160f);
            }
            for (int i = 0; i < shots.Length; i++)
            {
                var s = g.Shots[i];
                shots[i].Shown = s.Kind >= 0;
                if (s.Kind < 0) continue;
                shots[i].Model = ((Good)s.Kind).ToString();
                float k = Mathf.Clamp01(s.T / s.For), arc = (0.7f + 0.13f * (s.To - s.From).magnitude) * 4f * k * (1f - k);
                shots[i].Put(V(Vector2.Lerp(s.From, s.To, k), Mathf.Lerp(1.7f, 0.9f, k) + arc), Quaternion.Euler(clock * 620f, clock * 200f, 0f), Things * 1.1f);
            }
            for (int i = 0; i < milk.Length; i++)
            {
                bool there = g.Milk[i].z > 0f;
                milk[i].Shown = there;
                if (there) milk[i].Put(new Vector3(g.Milk[i].x, 0.004f * i, g.Milk[i].y), Quaternion.Euler(0f, i * 77f, 0f), Rules.Milk / 1.15f);
            }
            // Where lightning is about to strike, and the car
            for (int i = 0; i < 4; i++)
            {
                bool car = i == 3; float left = car ? g.WreckIn : g.Bolts[i].T, whole = car ? Rules.WreckWarn : Rules.BoltWarn; bool on = left > 0f && !g.Over;
                rings[i].Shown = discs[i].Shown = on;
                if (!on) continue;
                var spot = V(car ? g.Wreck : g.Bolts[i].At, 0.05f); float wide = car ? Rules.WreckWide : Rules.BoltWide, k = 1f - left / whole, beat = 0.6f + 0.4f * Mathf.Sin(clock * (14f + 26f * k));
                var hue = car ? new Color(1f, 0.35f, 0.15f) : new Color(0.55f, 0.88f, 1f);
                rings[i].Tint(hue, beat * 0.55f); rings[i].Put(spot, Quaternion.identity, wide);
                discs[i].Tint(hue, 0.05f + 0.06f * beat); discs[i].Put(spot, Quaternion.identity, new Vector3(wide * k, 1f, wide * k));
                lamps.Add(new Lamp { At = spot + Vector3.up * 0.7f, Reach = wide * 3f, Hue = (car ? fire : new Vector3(0.4f, 0.8f, 1f) * 2f) * (k * beat), Counts = 3f });
            }
            bool falls = g.WreckIn != 0f;
            falling.Shown = falls;
            if (falls)
            {
                float k = Mathf.Max(0f, g.WreckIn), up = 12.5f * k;
                falling.Put(V(g.Wreck + new Vector2(-8f * k, 17f * k), up + (k > 0f ? 0.5f : 0f)), k > 0f ? Quaternion.Euler(k * 330f, 25f + k * 260f, k * 210f) : Quaternion.Euler(0f, 25f, 9f), 1f);
                if (k > 0f && Random.value < dt * 40f) Puff(falling.At.localPosition, Any(0.5f), 0.7f, 1.4f, 1.3f, 0.75f, new Color(0.06f, 0.06f, 0.07f));
            }

            // Too bright to look into, right after it
            blaze.Shown = boomT < 1.1f;
            if (blaze.Shown) { float k = 1f - boomT / 1.1f; blaze.Put(boomAt + Vector3.up * boomSize * 0.35f, Quaternion.identity, boomSize * (1.15f + 0.5f * boomT)); blaze.Tint(new Color(1f, 0.62f, 0.46f), 0.62f * k * k * Mathf.Clamp01((boomAt - Eye.At).magnitude / 34f)); }

            // A car that was too near to an explosion. It comes down where nobody sees it
            tossT += dt;
            tossed.Shown = tossT < 3f && tossAt.y > -2f;
            if (tossed.Shown) { tossVel.y -= 9f * dt; tossAt += tossVel * dt; tossed.Put(tossAt, Quaternion.Euler(tossT * 95f, 60f + tossT * 40f, tossT * 130f), 1f); }

            // The helicopter has found the car
            var over = new Vector3(8.5f + 1.2f * Mathf.Sin(clock * 0.5f), 11f + 0.5f * Mathf.Sin(clock * 0.9f), Place.Goal - 9f + 1.5f * Mathf.Sin(clock * 0.37f));
            var aim = new Vector3(0.1f + 0.5f * Mathf.Sin(clock * 0.8f), 0f, Place.Goal - 0.9f);
            heli.Put(over, Quaternion.Euler(10f, -52f + 8f * Mathf.Sin(clock * 0.4f), 4f * Mathf.Sin(clock * 0.7f)), 0.9f);
            var ray = aim - (over + Vector3.down * 0.9f);
            beam.Shown = !g.Over; beam.Put(over + Vector3.down * 0.9f, Quaternion.FromToRotation(Vector3.up, ray.normalized), new Vector3(2.9f, ray.magnitude, 2.9f));
            Shader.SetGlobalVector(beamId, new Vector4(aim.x, aim.z, 3.4f, g.Over ? 0.28f : 0.62f));
            tornado.Put(new Vector3(-46f + 7f * Mathf.Sin(clock * 0.05f), -1f, 118f), Quaternion.Euler(0f, clock * 150f, 3f * Mathf.Sin(clock * 0.8f)), new Vector3(8f, 10f, 8f));
            for (int i = 0; i < cows.Length; i++)
            {
                float a = -clock * (0.75f + 0.2f * i) + i * 2.6f, r = 15f + 5f * i;
                cows[i].Put(tornado.At.localPosition + new Vector3(Mathf.Cos(a) * r, 25f + 11f * i + 3f * Mathf.Sin(clock * 0.7f + i), Mathf.Sin(a) * r), Quaternion.Euler(clock * 70f, clock * 110f, i * 50f), 3f);
            }
            blink = Mathf.Max(0f, blink - dt);
            { float lit = blink > 0f && Mathf.Repeat(blink, 0.25f) > 0.12f ? 0.5f : 0f; ride.Glow(lit); rideDoor.Glow(lit); }
        }

        void Storm(Game g, float dt)
        {
            sky.At.localPosition = Eye.At;
            // Far lightning, and things that blow up behind the trees
            if ((nextFlash -= dt) <= 0f) { nextFlash = Random.Range(2.5f, 7f); flash = Mathf.Max(flash, Random.Range(0.45f, 0.85f)); Flashed = 0f; }
            flash = Mathf.MoveTowards(flash, 0f, dt * 2.6f);
            if (Eye.Swoop > 0.4f && !g.Over && (nextBoom -= dt) <= 0f)
            {
                nextBoom = Random.Range(2.4f, 4.6f);
                float side = Random.value < 0.6f ? -1f : 1f;
                Boom(new Vector3(side * Random.Range(14.5f, 20f), 0.2f, Mathf.Min(Eye.At.z + Random.Range(24f, 38f), 82f)), Random.Range(5.5f, 7.5f), true);
                Eye.Shake(0.4f);
            }
            float wind = g.Open ? g.Wind : 0f; blow = Mathf.Lerp(blow, wind, 1f - Mathf.Exp(-4f * dt));
            if (Mathf.Abs(wind) > 0.3f && Random.value < dt * 34f)
            {
                // Whatever isn't nailed down
                var from = Eye.At + new Vector3(-Mathf.Sign(wind) * 11f, Random.Range(-1.8f, 2.5f), Random.Range(5f, 20f));
                var b = Fly("Chunk", from, new Vector3(wind * Random.Range(12f, 18f), Random.Range(-0.5f, 1.5f), Random.Range(-1f, 1f)), 1f, 1.8f, 0f, Random.value < 0.5f ? new Color(0.72f, 0.70f, 0.62f) : new Color(0.25f, 0.30f, 0.14f));
                b.Size = new Vector3(0.22f, 0.01f, 0.16f);
            }
            float shown = struck < 0.2f ? 1f : 0f;
            strike.Shown = shown > 0f;
            if (strike.Shown) { strike.Tint(new Color(0.85f, 0.95f, 1f), Mathf.Repeat(struck * 22f, 1f) < 0.6f ? 2.2f : 0.7f); strike.Put(struckAt, Quaternion.Euler(0f, strikeTurn, 0f)); }

            // Fires: the nearest ones have flames, all of them smoke
            var here = Eye.At;
            int used_ = 0;
            void Burn(Vector3 where, float size, int n)
            {
                bool near = where.z > here.z - 6f && where.z < here.z + 75f;
                for (int i = 0; near && i < 4 && used_ < flames.Length; i++)
                {
                    var f = flames[used_++]; f.Shown = true;
                    float a = i * 2.4f + n, tall = size * (0.75f + 0.25f * Mathf.Sin(clock * (11f + i) + n * 3f + i)) * (i == 0 ? 1.25f : 0.85f);
                    f.Put(where + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a) * 0.6f) * (size * 0.42f * (i == 0 ? 0f : 1f)), Quaternion.Euler(0f, clock * 190f + i * 90f, 9f * Mathf.Sin(clock * 9f + i) - 20f * blow), new Vector3(size, tall, size) * 1.05f);
                }
                if (n < smoke.Length && near && Eye.Swoop > 0f && (smoke[n] -= dt) <= 0f) { smoke[n] = 0.32f; Puff(where + Vector3.up * size, new Vector3(blow * 3f, 1.9f, 0f), size * 0.42f, size * 0.55f, 2.8f, 0.7f, new Color(0.06f, 0.06f, 0.07f)); }
                lamps.Add(new Lamp { At = where + Vector3.up * size * 0.8f, Reach = 9f + size * 4f, Hue = fire * (0.85f + 0.15f * Mathf.Sin(clock * 17f + n * 2f)), Counts = 1.5f + size * 0.4f });
            }
            for (int i = 0; i < fires.Count; i++) Burn(fires[i].At, fires[i].Size, i);
            if (g.WreckIn < 0f) Burn(V(g.Wreck, 0.8f), 1.5f, 9);
            for (int i = used_; i < flames.Length; i++) flames[i].Shown = false;
            rain.At.localPosition = here;
        }
        float blow;

        void Bits(Game g, float dt)
        {
            foreach (var b in bits)
            {
                if (b.Lasts <= 0f) continue;
                b.T += dt;
                if (b.T >= b.Lasts) { b.Lasts = 0f; b.Prop.Shown = false; continue; }
                float k = b.T / b.Lasts;
                b.Vel.y -= b.Weight * dt; b.At += b.Vel * dt; b.Turn += b.Spin * dt;
                if (b.Weight > 0f && b.At.y < 0.04f && b.Vel.y < 0f) { b.At.y = 0.04f; b.Vel = new Vector3(b.Vel.x * 0.5f, -b.Vel.y * 0.3f, b.Vel.z * 0.5f); b.Spin *= 0.5f; }
                var size = b.Size;
                if (b.Fades) { size += Vector3.one * (b.Grow * b.T); b.Prop.Tint(b.Hue, b.Thick * Mathf.Clamp01(k * 25f) * Mathf.Clamp01((1f - k) * 1.8f)); }
                else if (b.Grow < 0f)
                {
                    // An explosion: there at once, and then it cools down from white to red
                    float grown = 1f - Mathf.Exp(-k * 14f), ends = Mathf.Clamp01((1f - k) * 2.2f);
                    size *= grown * (1f + 0.12f * k) * ends * (2f - ends); b.Prop.Hot(0.15f + 5.5f * (1f - k) * (1f - k) * Mathf.Clamp01((b.At - Eye.At).magnitude / 30f)); // the nearer, the less it blinds
                }
                else size *= Mathf.Clamp01((1f - k) * 4f);
                if (b.Streak && b.Vel.sqrMagnitude > 0.5f) b.Prop.Put(b.At, Quaternion.LookRotation(b.Vel), new Vector3(size.x, size.y, size.z * (1.5f + 0.35f * b.Vel.magnitude)));
                else b.Prop.Put(b.At, Quaternion.Euler(b.Turn), size);
            }
        }

        /// <summary>Only twelve lights fit: the ones that matter most from here.</summary>
        void Lights(Game g, float since)
        {
            foreach (float y in lampRows) for (int s = -1; s < 2; s += 2)
            {
                // Every now and then one goes out for a moment
                float dies = Place.Luck(5, Mathf.FloorToInt(clock * 7f) * 13 + (int)y + s, 0f, 1f) < 0.04f ? 0.25f : 1f;
                for (int k = -1; k < 2; k += 2) lamps.Add(new Lamp { At = new Vector3(s * LampSide + k * 1.7f, 5.9f, y), Reach = 15f, Down = 1f, Hue = warm * dies, Counts = k == -s ? 1.25f : 0.8f });
            }
            // Out of the shop, the front seat, and the car's own lights
            lamps.Add(new Lamp { At = new Vector3(0f, 2.6f, 1.2f), Reach = 9f, Hue = new Vector3(1f, 0.82f, 0.6f) * 1.3f, Counts = 1.6f });
            lamps.Add(new Lamp { At = new Vector3(0.35f, 1.5f, Place.Goal - 0.35f), Reach = 3.4f, Hue = new Vector3(1f, 0.78f, 0.45f) * (g.Over ? 1.3f : 1.0f), Counts = 9f });
            lamps.Add(new Lamp { At = new Vector3(5.6f, 0.7f, Place.Goal), Reach = 9f, Hue = new Vector3(1f, 0.92f, 0.75f) * 1.6f, Counts = 1.5f });
            lamps.Add(new Lamp { At = new Vector3(-19f, 9f, 77f), Reach = 14f, Hue = new Vector3(1f, 0.24f, 0.14f) * 1.4f, Counts = 1.0f });
            if (boomT < 1.5f) lamps.Add(new Lamp { At = boomAt + Vector3.up * boomSize * 0.6f, Reach = boomSize * 4.6f, Hue = fire * (1.7f * (1f - boomT / 1.5f) * (1f - boomT / 1.5f)), Counts = 8f });
            if (struck < 0.3f) lamps.Add(new Lamp { At = struckAt + Vector3.up * 1.5f, Reach = 16f, Hue = new Vector3(0.7f, 0.9f, 1f) * (6f * (1f - struck / 0.3f)), Counts = 9f });

            Vector3 eye = Eye.At, ahead = Eye.Camera.transform.forward;
            for (int k = 0; k < 12; k++)
            {
                int best = -1; float most = 0f;
                for (int i = 0; i < lamps.Count; i++)
                {
                    var l = lamps[i];
                    if (l.Counts <= 0f) continue;
                    var to = l.At - eye; float along = Vector3.Dot(to, ahead);
                    if (along < -l.Reach) continue;
                    float v = l.Counts * l.Reach / (6f + to.magnitude);
                    if (v > most) { most = v; best = i; }
                }
                if (best < 0) { lampAt[k] = lampHue[k] = Vector4.zero; continue; }
                var b = lamps[best];
                // The last ones come and go softly
                float fade = k < 9 ? 1f : 0.7f;
                lampAt[k] = new Vector4(b.At.x, b.At.y, b.At.z, b.Reach); lampHue[k] = new Vector4(b.Hue.x * fade, b.Hue.y * fade, b.Hue.z * fade, b.Down);
                b.Counts = 0f; lamps[best] = b;
            }
            Shader.SetGlobalVectorArray(lampId, lampAt); Shader.SetGlobalVectorArray(hueId, lampHue);
            float power = g.Shopping < Rules.HurryLeft && !g.Open || g.Open ? Place.Luck(9, Mathf.FloorToInt(clock * 11f), 0f, 1f) < 0.16f ? 0.45f : 0.92f : 1f;
            Shader.SetGlobalVector(sunId, new Vector4(sun.x, sun.y, sun.z, clock));
            Shader.SetGlobalVector(skyId, new Vector4(flash * flash, power, Eye.Swoop, blow));
            Shader.SetGlobalVector(aheadId, new Vector4(ahead.x, ahead.y, ahead.z, 0f));
        }
    }
}
