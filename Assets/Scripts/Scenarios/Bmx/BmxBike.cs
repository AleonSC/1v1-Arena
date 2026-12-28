using Bmx.Sim;
using UnityEngine;

namespace Bmx
{
    /// <summary>
    /// A bike and whoever rides it. Everything is posed from the state of the game: hands and feet stay where bars and pedals are, wherever a
    /// trick takes those, and knees and elbows follow. No animations, no imported models.
    /// </summary>
    public sealed class BmxBike
    {
        // The bike's own measures: z ahead, the ground at 0
        const float WheelR = 0.255f, Pedal = 0.17f;
        static readonly Vector3 Rear = new Vector3(0f, WheelR, -0.42f), Front = new Vector3(0f, WheelR, 0.44f), Crank = new Vector3(0f, 0.31f, -0.05f), Seat = new Vector3(0f, 0.66f, -0.23f),
            NeckLow = new Vector3(0f, 0.55f, 0.315f), NeckHigh = new Vector3(0f, 0.67f, 0.283f), Grip = new Vector3(0.335f, 0.96f, 0.17f);
        static readonly Vector3 Steer = (NeckHigh - NeckLow).normalized;
        const float Thigh = 0.44f, Shin = 0.44f, Upper = 0.29f, Fore = 0.28f;

        static readonly Color[] Paint = { new Color(0.95f, 0.22f, 0.20f), new Color(0.16f, 0.46f, 0.98f) };
        static readonly Mesh[,] meshes = new Mesh[2, 9];
        static Mesh wheel, crank;

        readonly int player;
        readonly Transform root, bike, frame, bars, rear, front, cranks, body, chest, head;
        readonly Transform[] thigh = new Transform[2], shin = new Transform[2], shoe = new Transform[2], arm = new Transform[2], fore = new Transform[2];
        float spun, pedalled, landed, lean, steer, tumble, bent;
        Vector3 thrown;
        bool wasDown;

        public Transform Root => root;
        public Vector3 Middle { get; private set; }
        /// <summary>The middle of the back wheel: what the line behind it is drawn with.</summary>
        public Vector3 Hub => rear.position;

        public BmxBike(Transform parent, BmxStage stage, int player)
        {
            this.player = player;
            if (wheel == null) { wheel = Wheel(); crank = Cranks(); }
            for (int i = 0; i < 9; i++) if (meshes[player, i] == null) meshes[player, i] = Part(i, player);
            Transform Put(Transform to, Mesh m, string name) => stage.Put(to, m, player == 0 ? Ink.Red : Ink.Blue, name, true);
            Transform Group(Transform to, string name) { var t = new GameObject(name).transform; t.SetParent(to, false); return t; }
            root = Group(parent, "Rider " + (player + 1));
            bike = Group(root, "Bike");
            frame = Put(bike, meshes[player, 0], "Frame");
            rear = Put(frame, wheel, "Rear wheel"); cranks = Put(frame, crank, "Cranks");
            bars = Put(bike, meshes[player, 1], "Bars");
            front = Put(bars, wheel, "Front wheel");
            rear.localPosition = Rear; front.localPosition = Front; cranks.localPosition = Crank;
            body = Group(root, "Body");
            chest = Put(body, meshes[player, 2], "Chest"); head = Put(body, meshes[player, 3], "Head");
            for (int i = 0; i < 2; i++)
            {
                thigh[i] = Put(body, meshes[player, 4], "Thigh"); shin[i] = Put(body, meshes[player, 5], "Shin"); shoe[i] = Put(body, meshes[player, 6], "Shoe");
                arm[i] = Put(body, meshes[player, 7], "Arm"); fore[i] = Put(body, meshes[player, 8], "Forearm");
            }
        }

        // ---------------------------------------------------------------- how they look

        static Mesh Wheel()
        {
            var s = new Sculpt(2);
            const int n = 28;
            var ring = new Vector3[n + 1]; var rim = new Vector3[n + 1]; float[] a = new float[n + 1], b = new float[n + 1];
            for (int i = 0; i <= n; i++) { float t = Mathf.PI * 2f * i / n; var d = new Vector3(0f, Mathf.Sin(t), Mathf.Cos(t)); ring[i] = d * (WheelR - 0.026f); rim[i] = d * (WheelR - 0.058f); a[i] = 0.028f; b[i] = 0.013f; }
            s.Tube(ring, a, new Color(0.10f, 0.10f, 0.12f), 7).Tube(rim, b, BmxLook.Steel(new Color(0.86f, 0.87f, 0.9f)), 5);
            for (int i = 0; i < 18; i++)
            {
                float t = Mathf.PI * 2f * i / 18f, u = t + (i % 2 == 0 ? 0.35f : -0.35f), x = i % 4 < 2 ? 0.026f : -0.026f;
                s.Tube(new[] { new Vector3(x, Mathf.Sin(u) * 0.02f, Mathf.Cos(u) * 0.02f), new Vector3(0f, Mathf.Sin(t), Mathf.Cos(t)) * (WheelR - 0.06f) }, new[] { 0.0028f, 0.0028f }, BmxLook.Steel(new Color(0.8f, 0.8f, 0.82f)), 3);
            }
            s.Tube(new[] { new Vector3(-0.10f, 0f, 0f), new Vector3(0.10f, 0f, 0f) }, new[] { 0.021f, 0.021f }, BmxLook.Steel(new Color(0.3f, 0.3f, 0.33f)), 8); // pegs and hub in one
            return s.Build("Bmx wheel");
        }

        static Mesh Cranks()
        {
            var s = new Sculpt(2);
            var steel = BmxLook.Steel(new Color(0.25f, 0.25f, 0.28f));
            s.Tube(new[] { new Vector3(-0.05f, 0f, 0f), new Vector3(0.05f, 0f, 0f) }, new[] { 0.025f, 0.025f }, steel, 8);
            var disc = new Vector2[16];
            for (int i = 0; i < 16; i++) disc[i] = new Vector2(Mathf.Cos(Mathf.PI * i / 8f), Mathf.Sin(Mathf.PI * i / 8f)) * 0.062f;
            s.Plate(new Vector3(0.045f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f), disc, 0.008f, BmxLook.Steel(new Color(0.9f, 0.9f, 0.92f)));
            for (int k = -1; k <= 1; k += 2) s.Tube(new[] { new Vector3(k * 0.06f, 0f, 0f), new Vector3(k * 0.07f, 0f, k * Pedal) }, new[] { 0.014f, 0.011f }, steel, 6);
            return s.Build("Bmx cranks");
        }

        static Mesh Part(int which, int player)
        {
            var s = new Sculpt(7 + which);
            Color paint = Paint[player], shine = BmxLook.Steel(Color.Lerp(paint, Color.white, 0.12f)), black = new Color(0.12f, 0.12f, 0.14f), skin = player == 0 ? new Color(0.93f, 0.74f, 0.60f) : new Color(0.60f, 0.41f, 0.30f);
            Color jeans = player == 0 ? new Color(0.17f, 0.18f, 0.23f) : new Color(0.62f, 0.53f, 0.40f), white = new Color(0.96f, 0.95f, 0.92f);
            void Pipe(Vector3 a, Vector3 b, float r, Color c, int sides = 8) => s.Tube(new[] { a, b }, new[] { r, r }, c, sides);
            switch (which)
            {
                case 0: // the frame
                {
                    var top = new Vector3(0f, 0.57f, -0.18f);
                    Pipe(NeckLow - Steer * 0.02f, NeckHigh + Steer * 0.01f, 0.026f, paint, 10);
                    Pipe(NeckLow + Steer * 0.02f, Crank, 0.022f, paint); Pipe(NeckHigh - Steer * 0.02f, top, 0.019f, paint); Pipe(Crank, top + (top - Crank) * 0.06f, 0.019f, paint);
                    for (int k = -1; k <= 1; k += 2)
                    {
                        var hub = Rear + Vector3.right * (k * 0.062f);
                        Pipe(Crank + Vector3.right * (k * 0.03f), hub, 0.011f, paint, 6); Pipe(top + new Vector3(k * 0.02f, -0.03f, 0f), hub, 0.010f, paint, 6);
                    }
                    Pipe(top, Seat - new Vector3(0f, 0.02f, 0f), 0.014f, BmxLook.Steel(new Color(0.8f, 0.8f, 0.84f)));
                    s.Blob(Seat + new Vector3(0f, 0.005f, -0.05f), new Vector3(0.065f, 0.028f, 0.09f), black, Quaternion.Euler(-14f, 0f, 0f)).Blob(Seat + new Vector3(0f, 0.025f, 0.06f), new Vector3(0.028f, 0.022f, 0.09f), black, Quaternion.Euler(-14f, 0f, 0f));
                    Pipe(Crank + new Vector3(0.045f, 0.055f, 0f), Rear + new Vector3(0.045f, 0.025f, 0f), 0.006f, black, 4); Pipe(Crank + new Vector3(0.045f, -0.055f, 0f), Rear + new Vector3(0.045f, -0.025f, 0f), 0.006f, black, 4);
                    return s.Build("Bmx frame " + player);
                }
                case 1: // fork, stem and bars
                {
                    var crown = NeckLow - Steer * 0.03f; var stem = NeckHigh + Steer * 0.035f; var clamp = stem + new Vector3(0f, 0.012f, 0.05f);
                    for (int k = -1; k <= 1; k += 2)
                    {
                        var side = Vector3.right * k;
                        s.Tube(new[] { crown, crown + side * 0.058f - Steer * 0.02f, Front + side * 0.058f }, new[] { 0.018f, 0.018f, 0.012f }, shine, 7);
                        var knee = clamp + side * 0.09f; var up = new Vector3(k * 0.20f, Grip.y - 0.005f, Grip.z + 0.03f); var hand = new Vector3(k * Grip.x, Grip.y, Grip.z);
                        s.Bend(new[] { clamp, knee, up, hand }, new[] { 0.0125f, 0.0125f, 0.0125f, 0.0125f }, BmxLook.Steel(new Color(0.86f, 0.87f, 0.9f)), 7, 4);
                        Pipe(hand - side * 0.055f, hand + side * 0.055f, 0.019f, paint, 8);
                    }
                    Pipe(new Vector3(-0.155f, 0.885f, 0.245f), new Vector3(0.155f, 0.885f, 0.245f), 0.010f, BmxLook.Steel(new Color(0.86f, 0.87f, 0.9f)), 6);
                    s.Box(stem + new Vector3(0f, 0.005f, 0.025f), new Vector3(0.05f, 0.045f, 0.09f), black);
                    s.Box(new Vector3(0f, 0.835f, 0.29f), new Vector3(0.15f, 0.13f, 0.02f), white, Quaternion.Euler(-14f, 0f, 0f)).Box(new Vector3(0f, 0.835f, 0.302f), new Vector3(0.05f, 0.09f, 0.012f), paint, Quaternion.Euler(-14f, 0f, 0f)); // a number plate
                    return s.Build("Bmx bars " + player);
                }
                case 2: // from the hips (0) up along z, chest to +y... a T-shirt over a long sleeve
                    s.Tube(new[] { new Vector3(0f, 0f, -0.07f), new Vector3(0f, 0f, 0.03f), new Vector3(0f, 0.01f, 0.09f) }, new[] { 0.13f, 0.155f, 0.15f }, jeans, 12, 0.72f, Vector3.up);
                    s.Tube(new[] { new Vector3(0f, 0f, 0.05f), new Vector3(0f, 0.015f, 0.18f), new Vector3(0f, 0.02f, 0.34f), new Vector3(0f, 0.005f, 0.45f), new Vector3(0f, 0f, 0.50f) }, new[] { 0.165f, 0.165f, 0.195f, 0.17f, 0.075f }, paint, 14, 0.68f, Vector3.up);
                    s.Tube(new[] { new Vector3(0f, 0.02f, 0.255f), new Vector3(0f, 0.02f, 0.30f) }, new[] { 0.191f, 0.196f }, white, 14, 0.70f, Vector3.up); // a stripe
                    s.Tube(new[] { new Vector3(0f, 0f, 0.47f), new Vector3(0f, 0.01f, 0.60f) }, new[] { 0.055f, 0.05f }, skin, 8);
                    return s.Build("Bmx chest " + player);
                case 3: // the head, looking along z, the neck below it
                    s.Blob(new Vector3(0f, 0.02f, 0.012f), new Vector3(0.088f, 0.118f, 0.102f), skin, null, 16, 12);
                    s.Blob(new Vector3(0f, -0.005f, 0.115f), new Vector3(0.016f, 0.022f, 0.02f), skin, null, 8, 6);
                    for (int k = -1; k <= 1; k += 2) s.Blob(new Vector3(k * 0.034f, 0.022f, 0.102f), new Vector3(0.015f, 0.012f, 0.010f), black, null, 8, 6);
                    s.Blob(new Vector3(0f, 0.062f, -0.008f), new Vector3(0.118f, 0.108f, 0.132f), paint, null, 18, 12); // a skate helmet
                    s.Tube(new[] { new Vector3(0f, 0.045f, -0.008f), new Vector3(0f, 0.062f, -0.008f) }, new[] { 0.123f, 0.121f }, white, 18, 1.1f, Vector3.forward);
                    s.Box(new Vector3(0f, 0.052f, 0.152f), new Vector3(0.15f, 0.014f, 0.07f), black, Quaternion.Euler(8f, 0f, 0f));
                    for (int k = -1; k <= 1; k += 2) s.Tube(new[] { new Vector3(k * 0.098f, 0.03f, 0f), new Vector3(k * 0.05f, -0.10f, 0.045f) }, new[] { 0.007f, 0.007f }, black, 4);
                    return s.Build("Bmx head " + player);
                case 4: // limbs go from 0 along z
                    s.Tube(new[] { Vector3.zero, new Vector3(0f, 0f, Thigh * 0.5f), new Vector3(0f, 0f, Thigh) }, new[] { 0.092f, 0.086f, 0.066f }, jeans, 10).Blob(new Vector3(0f, 0f, Thigh), Vector3.one * 0.067f, jeans, null, 10, 7);
                    return s.Build("Bmx thigh " + player);
                case 5:
                    s.Tube(new[] { Vector3.zero, new Vector3(0f, 0f, Shin * 0.35f), new Vector3(0f, 0f, Shin * 0.86f) }, new[] { 0.066f, 0.068f, 0.056f }, jeans, 10).Tube(new[] { new Vector3(0f, 0f, Shin * 0.8f), new Vector3(0f, 0f, Shin) }, new[] { 0.040f, 0.038f }, white, 8);
                    return s.Build("Bmx shin " + player);
                case 6:
                    s.Box(new Vector3(0f, -0.012f, 0.03f), new Vector3(0.088f, 0.026f, 0.27f), white).Blob(new Vector3(0f, 0.025f, 0.04f), new Vector3(0.044f, 0.042f, 0.125f), black, null, 10, 7).Blob(new Vector3(0f, 0.05f, -0.03f), new Vector3(0.044f, 0.055f, 0.062f), black, null, 10, 7);
                    s.Box(new Vector3(0f, 0.055f, 0.045f), new Vector3(0.05f, 0.012f, 0.07f), white, Quaternion.Euler(22f, 0f, 0f));
                    return s.Build("Bmx shoe " + player);
                case 7:
                    s.Tube(new[] { Vector3.zero, new Vector3(0f, 0f, Upper * 0.6f) }, new[] { 0.068f, 0.066f }, paint, 9).Blob(Vector3.zero, Vector3.one * 0.069f, paint, null, 10, 7).Tube(new[] { new Vector3(0f, 0f, Upper * 0.5f), new Vector3(0f, 0f, Upper) }, new[] { 0.048f, 0.044f }, white, 8).Blob(new Vector3(0f, 0f, Upper), Vector3.one * 0.045f, white, null, 8, 6);
                    return s.Build("Bmx arm " + player);
                default:
                    s.Tube(new[] { Vector3.zero, new Vector3(0f, 0f, Fore * 0.82f) }, new[] { 0.044f, 0.034f }, white, 8).Blob(new Vector3(0f, 0f, Fore), new Vector3(0.036f, 0.040f, 0.052f), black, null, 8, 6); // gloves
                    return s.Build("Bmx forearm " + player);
            }
        }

        // ---------------------------------------------------------------- how they move

        static float Ease(float speed, float dt) => 1f - Mathf.Exp(-speed * dt);

        /// <summary>Two bones from `from` to `to`, bent towards `knee`. The end moves closer if it's out of reach.</summary>
        static Vector3 Limb(Transform one, Transform two, Vector3 from, Vector3 to, Vector3 knee, float a, float b)
        {
            var d = to - from;
            float far = Mathf.Clamp(d.magnitude, 0.08f, (a + b) * 0.998f);
            d = d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.down;
            to = from + d * far;
            float along = (a * a - b * b + far * far) / (2f * far), up = Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
            var side = knee - d * Vector3.Dot(knee, d);
            side = side.sqrMagnitude > 1e-6f ? side.normalized : Vector3.forward;
            var bend = from + d * along + side * up;
            one.localPosition = from; one.localRotation = Quaternion.LookRotation(bend - from, side);
            two.localPosition = bend; two.localRotation = Quaternion.LookRotation(to - bend, side);
            return to;
        }

        public void Reset() { landed = lean = steer = tumble = bent = 0f; wasDown = false; }

        public void Land(float hard) => landed = Mathf.Max(landed, hard);

        /// <summary>at, turn: where the wheels are and how the bike stands, between two steps.</summary>
        public void Draw(in Rider r, Vector3 at, Quaternion turn, Vector3 up, float dt)
        {
            bool air = r.State == State.Air, grind = r.State == State.Grind, down = r.State == State.Down;
            // It turns round its middle, not its wheels
            Middle = at + up * 0.6f;
            root.localPosition = air ? Middle - turn * Vector3.up * 0.6f : grind ? at - up * 0.21f + turn * Vector3.right * 0.11f : at;
            root.localRotation = turn;
            landed = Mathf.MoveTowards(landed, 0f, dt * 3.2f);
            float turning = r.State == State.Ride ? r.Held.Move.x : 0f;
            lean = Mathf.Lerp(lean, turning * Mathf.Clamp01(r.Speed / 9f), Ease(8f, dt)); steer = Mathf.Lerp(steer, turning, Ease(10f, dt));
            spun = Mathf.Repeat(spun + (down ? 0f : r.Speed / WheelR * Mathf.Rad2Deg * dt * (grind ? 0.15f : 1f)), 360f);
            bool pedals = r.State == State.Ride && r.Vel.y > -1.5f && r.Speed < Rules.Sprint * 0.97f && !r.Held.Has(Stick.Jump) && r.Held.Move.y > -0.35f && r.Pos.y < 0.4f;
            // Otherwise the feet come to rest level
            pedalled = pedals ? Mathf.Repeat(pedalled + (240f + r.Speed * 20f) * dt, 360f) : Mathf.LerpAngle(pedalled, pedalled > 90f && pedalled < 270f ? 180f : 0f, Ease(12f, dt));
            bent = Mathf.Lerp(bent, grind ? 0.62f : air ? 0.34f + 0.3f * Mathf.Clamp01(Mathf.Abs(r.FlipV) / 300f) : r.Held.Has(Stick.Jump) ? r.Crouch * 0.85f : 0.12f, Ease(14f, dt));
            float squat = Mathf.Max(bent, landed);

            if (down && !wasDown) { tumble = 0f; thrown = new Vector3(player == 0 ? 0.5f : -0.5f, 0f, 1f).normalized; }
            wasDown = down;
            if (down) tumble += dt;

            // ---- the bike
            float bar = r.Trick == Trick.Bars ? Mathf.SmoothStep(0f, 1f, r.TrickAt / Rules.Barspin) : 0f, whip = r.Trick == Trick.Whip ? Mathf.SmoothStep(0f, 1f, r.TrickAt / Rules.Tailwhip) : 0f;
            var tilt = Quaternion.AngleAxis(-lean * 17f, Vector3.forward);
            if (down)
            {
                float t = Mathf.Clamp01(tumble / 0.55f);
                bike.localPosition = new Vector3(0f, 0.10f + 0.5f * Mathf.Sin(t * Mathf.PI) * (1f - t), -0.2f * t);
                bike.localRotation = Quaternion.Euler(0f, -70f * t * thrown.x, 84f * t * Mathf.Sign(thrown.x));
            }
            else { bike.localPosition = Vector3.zero; bike.localRotation = tilt; }
            var twist = Quaternion.AngleAxis(360f * bar + steer * 16f + (down ? 55f * Mathf.Clamp01(tumble * 3f) : 0f), Steer);
            bars.localRotation = twist; bars.localPosition = NeckLow - twist * NeckLow;
            var swing = Quaternion.AngleAxis(-360f * whip, Steer);
            frame.localRotation = swing; frame.localPosition = NeckLow - swing * NeckLow;
            rear.localRotation = front.localRotation = Quaternion.AngleAxis(spun, Vector3.right);
            cranks.localRotation = Quaternion.AngleAxis(pedalled, Vector3.right);

            // ---- the rider
            float super = Mathf.SmoothStep(0f, 1f, r.Stretch), hands = Mathf.Sin(Mathf.PI * bar), feet = Mathf.Sin(Mathf.PI * whip);
            var hips = Vector3.Lerp(new Vector3(0f, 1.05f, -0.24f), new Vector3(0f, 0.80f, -0.46f), squat);
            var neck = Vector3.Lerp(new Vector3(0f, 1.42f, 0.10f), new Vector3(0f, 1.16f, 0.06f), squat);
            hips += new Vector3(0f, 0.16f * feet, -0.04f * feet); neck += new Vector3(0f, 0.10f * feet + 0.06f * hands, -0.06f * hands);
            hips = Vector3.Lerp(hips, new Vector3(0f, 1.26f, -0.72f), super); neck = Vector3.Lerp(neck, new Vector3(0f, 1.34f, -0.24f), super);
            if (pedals) hips += new Vector3(0.025f * Mathf.Sin(pedalled * Mathf.Deg2Rad), 0.02f * Mathf.Cos(pedalled * 2f * Mathf.Deg2Rad), 0f);
            var look = Quaternion.identity;
            if (down)
            {
                // Over the bars, a roll, and sitting there
                float t = Mathf.Clamp01(tumble / 0.75f), over = t * t * (3f - 2f * t);
                var mid = Vector3.Lerp(new Vector3(0f, 1.2f, 0f), new Vector3(thrown.x * 1.2f, 0.32f, thrown.z * 1.2f), over) + Vector3.up * (0.5f * Mathf.Sin(t * Mathf.PI));
                // On a ramp the ground comes up to meet them
                var where = root.localPosition + root.localRotation * mid;
                mid += Quaternion.Inverse(root.localRotation) * Vector3.up * Mathf.Max(0f, Park.Height(where) + 0.3f - where.y);
                var roll = Quaternion.AngleAxis(Mathf.Atan2(thrown.x, thrown.z) * Mathf.Rad2Deg, Vector3.up) * Quaternion.AngleAxis(360f * over, Vector3.right);
                hips = mid - roll * new Vector3(0f, 0.18f, 0.06f); neck = mid + roll * new Vector3(0f, 0.30f, 0.10f);
                Torso(hips, neck, roll, Quaternion.identity);
                for (int i = 0; i < 2; i++)
                {
                    float k = i == 0 ? -1f : 1f, flail = Mathf.Sin(tumble * 17f + i * 2f) * (1f - t);
                    var hip = hips + roll * new Vector3(k * 0.09f, 0f, 0f); var shoulder = neck + roll * new Vector3(k * 0.18f, -0.08f, 0f);
                    var foot = Limb(thigh[i], shin[i], hip, hip + roll * new Vector3(k * 0.16f, -0.22f + 0.3f * flail, 0.52f), roll * new Vector3(k * 0.4f, 1f, 0.2f), Thigh, Shin);
                    shoe[i].localPosition = foot; shoe[i].localRotation = roll * Quaternion.Euler(-40f, 0f, 0f);
                    Limb(arm[i], fore[i], shoulder, shoulder + roll * new Vector3(k * (0.34f + 0.1f * flail), -0.26f + 0.5f * (1f - t), 0.10f), roll * new Vector3(k, 0f, -1f), Upper, Fore);
                }
                body.localRotation = Quaternion.identity;
                return;
            }
            body.localRotation = tilt;
            var spine = Quaternion.LookRotation(neck - hips, Vector3.forward);
            if (air) look = Quaternion.AngleAxis(Mathf.Clamp(r.SpinV * 0.10f, -42f, 42f), Vector3.up) * Quaternion.AngleAxis(Mathf.Clamp(-r.FlipV * 0.06f, -26f, 26f) + 12f, Vector3.right);
            else look = Quaternion.AngleAxis(steer * 24f, Vector3.up) * Quaternion.AngleAxis(6f, Vector3.right);
            Torso(hips, neck, Quaternion.identity, look);
            for (int i = 0; i < 2; i++)
            {
                float k = i == 0 ? -1f : 1f;
                // Hands: on the grips, and up out of the way while the bars go round
                var grip = bars.localRotation * (new Vector3(k * Grip.x, Grip.y, Grip.z) - NeckLow) + NeckLow;
                var still = Quaternion.AngleAxis(steer * 16f, Steer) * (new Vector3(k * Grip.x, Grip.y, Grip.z) - NeckLow) + NeckLow;
                var hand = bar > 0f ? Vector3.Lerp(still, new Vector3(k * 0.46f, 1.24f, 0.10f), Mathf.Clamp01(hands * 2.2f)) : grip;
                var shoulder = neck + (spine * new Vector3(-k * 0.19f, -0.01f, -0.09f)); // the chest's x runs the other way
                Limb(arm[i], fore[i], shoulder, hand, new Vector3(k * 1f, 0.15f + 0.4f * squat, -0.5f), Upper, Fore);
                // Feet: on the pedals; tucked up while the bike goes round below; straight out behind in a superman
                float a = pedalled * Mathf.Deg2Rad;
                var pedal = Crank + new Vector3(k * 0.125f, -Mathf.Sin(a) * Pedal * k + 0.035f, Mathf.Cos(a) * Pedal * k - 0.02f);
                pedal = Vector3.Lerp(pedal, new Vector3(k * 0.14f, 0.84f, -0.12f + k * 0.05f), Mathf.Clamp01(feet * 2.6f));
                pedal = Vector3.Lerp(pedal, new Vector3(k * 0.12f, 1.30f, -1.58f), super);
                var hip = hips + new Vector3(k * 0.09f, -0.02f, 0f);
                var foot = Limb(thigh[i], shin[i], hip, pedal + new Vector3(0f, 0.055f, -0.05f), new Vector3(k * 0.42f, 0.2f, 1f), Thigh, Shin);
                shoe[i].localPosition = foot - new Vector3(0f, 0.03f, 0f); shoe[i].localRotation = Quaternion.Slerp(Quaternion.Euler(pedals ? 8f : 0f, k * 7f, 0f), Quaternion.Euler(80f, 0f, 0f), super);
            }
        }

        void Torso(Vector3 hips, Vector3 neck, Quaternion turn, Quaternion look)
        {
            var along = neck - hips;
            chest.localPosition = hips; chest.localRotation = Quaternion.LookRotation(along, turn * Vector3.forward);
            chest.localScale = new Vector3(1f, 1f, along.magnitude / 0.5f);
            head.localPosition = neck + along.normalized * 0.08f + turn * new Vector3(0f, 0.095f, 0.035f);
            head.localRotation = turn * look;
        }
    }
}
