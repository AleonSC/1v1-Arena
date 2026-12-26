using Den;
using Den.Sim;
using Tiny.Sim;
using UnityEngine;

namespace Tiny
{
    /// <summary>
    /// The two of them, as they're dressed in the living room: one a hundred times as big as the town's metres, with hands of its own
    /// (TownHand), the other not even one metre high.
    /// </summary>
    public sealed class TownPeople
    {
        /// <summary>Kids are 1.4 metres high in their own. The floor of the room is this far below the table.</summary>
        const float Huge = 100f, Little = 0.66f, Floor = -75f, TableTop = -1.6f;
        /// <summary>How high the hand waits, and how far back towards the giant and to the right, so that it isn't in the way of their eyes.</summary>
        const float Hover = 9f, Back = 11f, Aside = 8f;
        const float WagonFloor = 1.3f, WagonFront = 0.8f;
        /// <summary>How far a hand in the air is turned inwards, the way the arm comes, in degrees.</summary>
        const float Turned = 20f;

        public readonly DenKid Big, Small;
        public readonly TownHand Right, Left;
        readonly MeshRenderer spot;

        public Vector3 SmallAt { get; private set; }
        /// <summary>Straight below the hand: where, how high it is, which way it points and half its size.</summary>
        public Vector3 HandAt { get; private set; }
        public Vector2 HandWay { get; private set; }
        public Vector2 HandHalf { get; private set; }
        /// <summary>Where the roof is held that's off its house.</summary>
        public Vector3 Held;
        public bool Holding;

        Vector3 off, offLeft, handAt, leftAt;
        Quaternion turnOff = Quaternion.identity, handTurn = Quaternion.identity, leftTurn = Quaternion.identity;
        int phase = -1;
        bool gripped, begun;
        float steps, sway, flat, dive, reach, still, away;

        public TownPeople(Transform root, int big)
        {
            DenLook.Prepare();
            Big = new DenKid(root, "Giant");
            Small = new DenKid(root, "Tiny one");
            Outfit theirs = GameManager.Dressed(big), other = GameManager.Dressed(1 - big);
            Big.Dress(theirs);
            Small.Dress(other);
            Big.Hide(Limb.ArmL, Limb.ArmR, Limb.ForeL, Limb.ForeR, Limb.HandL, Limb.HandR, Limb.Pad);

            Item top = Locker.Of(theirs, Wear.Top);
            bool bare = top.Model == "Tee";
            Right = new TownHand("Right hand", root, false, bare);
            Left = new TownHand("Left hand", root, true, bare);
            Color skin = DenLook.Rgb(Locker.Of(theirs, Wear.Skin).Paint), sleeve = top.Cloth == "Varsity" ? DenLook.Rgb(0xF2EEE4) : DenLook.Rgb(top.Paint);
            foreach (var h in new[] { Right, Left }) h.Paint(skin, sleeve, DenLook.Rgb(top.Trim));
            spot = TownLook.Flat("Shadow", root);
        }

        public void Drop() { Right.Drop(); Left.Drop(); }

        static Vector3 V(Vector2 p, float high = 0f) => new Vector3(p.x, high, p.y);
        static float Smooth(float from, float to, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));

        /// <summary>over: seconds since it was decided.</summary>
        public void Update(TownState s, float over, float dt)
        {
            SmallOne(s, over, dt);
            BigOne(s, over, dt);
        }

        // ---------------------------------------------------------------- the tiny one

        void SmallOne(TownState s, float over, float dt)
        {
            var r = s.Runner;
            float speed = r.Riding >= 0 ? 0f : r.Going.magnitude;
            steps += speed * dt / Little * 0.62f; // as many steps as somebody that size can take
            bool down = r.Down > 0f || r.Dive > 0f && !r.Diving;
            flat = Mathf.MoveTowards(flat, down ? 1f : 0f, dt * (down ? 9f : 5f));
            dive = Mathf.MoveTowards(dive, r.Diving ? 1f : 0f, dt * 12f);
            reach = Mathf.MoveTowards(reach, r.Digging >= 0 && s.Outcome == 0 ? 1f : 0f, dt * 6f);

            var at = V(r.At, -Rules.CrackDeep * r.Sunk);
            float turn = r.Yaw;
            if (r.Riding >= 0)
            {
                s.Train.Wagon(r.Riding, out var on, out float yaw);
                at = V(on + TownSim.Heading(yaw) * WagonFront, WagonFloor);
            }
            else if (r.Digging >= 0) turn = TownSim.Bearing(new Vector2(s.GemAt(r.Digging).x, s.GemAt(r.Digging).z) - r.At);
            else if (speed > 0.8f) turn = TownSim.Bearing(r.Going);
            if (r.Diving) at.y += 0.42f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(1f - (r.Dive - Rules.DiveLie) / Rules.DiveTime));
            if (r.Hop > 0f) at.y += 0.25f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(1f - r.Hop / Rules.ClimbTime));
            still = Mathf.LerpAngle(still, turn, begun ? 1f - Mathf.Exp(-16f * dt) : 1f);

            var size = Vector3.one * Little;
            if (s.Outcome == 1)
            {
                float k = Mathf.Clamp01(over / 0.05f), up = Mathf.Max(0f, over - 1.1f);
                Small.Stance.Squashed();
                size = new Vector3(Little * Mathf.Lerp(1f, 1.25f, k), Little * Mathf.Lerp(1f, 0.10f + 0.05f * Mathf.Exp(-up * 3f) * Mathf.Sin(up * 24f), k), Little * Mathf.Lerp(1f, 1.2f, k));
                at.y = Mathf.Max(at.y, 0f) + 0.02f;
            }
            else if (s.Outcome == 2) { Small.Stance.Triumph(over); at.y += 0.35f * Mathf.Abs(Mathf.Sin(over * 5.5f)); still = TownSim.Bearing(new Vector2(s.Giant.Stand.x, s.Giant.Stand.y) * -1f); }
            else
            {
                var way = Quaternion.Euler(r.Pitch, Mathf.DeltaAngle(still, r.Yaw), 0f) * Vector3.forward;
                Small.Stance.Scurry(s.Time, steps, speed / Little * 0.62f, r.Low, flat, dive, reach, r.Posing && flat <= 0f, way);
            }
            Small.Show(at, Quaternion.Euler(0f, still, 0f), size);
            SmallAt = at;

            bool grounded = r.Sunk < 0.5f && s.Outcome != 1;
            if (spot.enabled != grounded) spot.enabled = grounded;
            spot.transform.position = V(r.Riding >= 0 ? new Vector2(at.x, at.z) : r.At, r.Riding >= 0 ? WagonFloor + 0.02f : 0.03f);
            float wide = Mathf.Lerp(0.02f, 0.25f, Mathf.Max(r.Low, flat));
            TownLook.Mark(spot, new Color(0.04f, 0.03f, 0.02f, 0.62f), Vector2.one * wide);
            begun = true;
        }

        // ---------------------------------------------------------------- the giant

        void BigOne(TownState s, float over, float dt)
        {
            var g = s.Giant;
            Vector2 stand = g.Stand, ahead = -stand.normalized;
            float yaw = TownSim.Bearing(ahead);
            sway = Mathf.Lerp(sway, Mathf.Clamp(-g.Pace / Rules.WalkSpeed, -1f, 1f), 1f - Mathf.Exp(-8f * dt));
            var turn = Quaternion.Euler(0f, yaw, 0f);
            var target = s.Outcome == 0 ? V(g.Aim) : SmallAt;
            var look = Quaternion.Inverse(turn) * (target - g.Eye);
            Big.Stance.Loom(s.Time, g.Lean, sway, look, s.Outcome == 2 || s.Outcome == 0 && (s.Runner.Shown > 0f || g.Doing != Strike.None), s.Outcome == 1 || s.Outcome == 3);
            Big.Show(V(stand, Floor), turn, Vector3.one * Huge);

            RightHand(s, over, dt);
            LeftHand(s, dt);
        }

        void RightHand(TownState s, float over, float dt)
        {
            var g = s.Giant;
            float t = s.Time;
            bool strikes = g.Doing != Strike.None;
            var aim = strikes && g.T >= 0f ? g.Target : g.Hand;
            Vector2 ahead = aim - g.Stand;
            ahead = ahead.sqrMagnitude > 1f ? ahead.normalized : -g.Stand.normalized;
            var facing = Quaternion.LookRotation(V(ahead), Vector3.up);
            // Further still from a house that's open.
            away = Mathf.MoveTowards(away, Holding ? 1f : 0f, dt * 2.5f);
            Vector2 home = aim - ahead * (Back + 4f * away) + new Vector2(ahead.y, -ahead.x) * (Aside + 4f * away);

            Vector3 at = V(home, Hover + 0.35f * Mathf.Sin(t * 1.7f));
            var turn = facing * Quaternion.Euler(14f + 2f * Mathf.Sin(t * 1.3f), 4f * Mathf.Sin(t * 0.8f) - Turned, 0f);
            var grip = TownGrip.Loose;
            float quick = 9f;
            int now = 0;
            HandHalf = new Vector2(Rules.PalmWide, Rules.PalmLong);

            if (g.Hurt > 0f)
            {
                now = 9;
                at = V(home - ahead * 4f, Hover + 6f) + new Vector3(Mathf.Sin(t * 47f), Mathf.Sin(t * 39f), 0f) * (0.7f * Mathf.Clamp01(g.Hurt));
                turn = facing * Quaternion.Euler(-24f, 12f * Mathf.Sin(t * 31f), 20f);
                grip = TownGrip.Sore;
            }
            else if (s.Outcome == 1 && over > 0.3f) // what have we here
            {
                float up = Smooth(0.3f, 0.95f, over);
                at = V(g.Target - ahead * 10f * up + new Vector2(ahead.y, -ahead.x) * 6f * up, 12f * up);
                turn = Quaternion.Slerp(facing, facing * Quaternion.Euler(-30f, 0f, 30f), up);
                now = 8;
                quick = 7f;
            }
            else if (strikes)
            {
                float whole = Rules.Windup(g.Doing), k = Mathf.Clamp01(g.T / whole), rest = Mathf.Clamp01((g.T - whole) / Rules.Rest(g.Doing));
                float raise = g.T < 0f ? 0f : Smooth(0f, 0.55f, k), fall = g.T < 0f ? 0f : Mathf.Pow(Mathf.InverseLerp(0.60f, 1f, k), 2.6f);
                int house = Town.HouseAt(g.Target);
                float ground = house >= 0 && house != g.Open ? Town.Houses[house].Ridge * 0.86f : 0f;
                now = g.T < 0f ? 1 + (int)g.Doing : 4 + (int)g.Doing;
                Quaternion hit;
                Vector3 shift = Vector3.zero;
                if (g.Doing == Strike.Palm) { hit = facing * Quaternion.Euler(-22f * (1f - fall), -Turned * (1f - fall), 0f); grip = fall > 0.2f ? TownGrip.Flat : TownGrip.Raised; }
                else if (g.Doing == Strike.Finger) { hit = facing * Quaternion.Euler(Mathf.Lerp(40f, 63f, fall), 0f, 0f); shift = -(hit * TownHand.Tip); grip = TownGrip.Point; HandHalf = Vector2.one * Rules.FingerWide; }
                else { hit = facing * Quaternion.Euler(-10f * (1f - fall), 0f, -90f); shift = Vector3.up * 2.35f - hit * new Vector3(0f, 0.9f, 0f); grip = TownGrip.Fist; HandHalf = Vector2.one * Rules.FistWide; }
                float high = g.Doing == Strike.Fist ? 19f : g.Doing == Strike.Palm ? 14f : 11f;
                float y = Mathf.Lerp(Mathf.Lerp(Hover, high, raise), ground, fall) + (g.Landed ? 3.5f * Smooth(0.62f, 1f, rest) : 0f);
                at = V(g.T < 0f ? home : Vector2.Lerp(home, g.Target, raise), y) + shift * raise;
                turn = Quaternion.Slerp(turn, hit, raise);
                quick = 24f;
            }
            if (phase < 0) { handAt = at; handTurn = turn; phase = now; }
            if (now != phase) { phase = now; off = handAt - at; turnOff = handTurn * Quaternion.Inverse(turn); }
            float gone = Mathf.Exp(-11f * dt);
            off *= gone;
            turnOff = Quaternion.Slerp(Quaternion.identity, turnOff, gone);
            handAt = at + off;
            handTurn = turnOff * turn;
            Right.Grip.Towards(grip, 1f - Mathf.Exp(-quick * dt));
            Right.Pose(handAt, handTurn, Big.Of(Limb.ArmR).position, Big.Root.rotation * Vector3.right, dt);
            HandAt = g.Doing == Strike.Finger ? handAt + handTurn * TownHand.Tip : handAt;
            HandWay = ahead;
        }

        /// <summary>On the edge of the table, unless there's a roof to hold.</summary>
        void LeftHand(TownState s, float dt)
        {
            Vector2 stand = s.Giant.Stand, ahead = -stand.normalized, right = new Vector2(ahead.y, -ahead.x);
            var facing = Quaternion.LookRotation(V(ahead), Vector3.up);
            Vector3 at = Holding ? Held : V(stand + ahead * 6.2f - right * 9f, TableTop);
            var turn = facing * (Holding ? Quaternion.Euler(28f, 24f, 0f) : Quaternion.Euler(0f, 16f, 0f));
            if (Holding) at -= turn * new Vector3(0.4f, -0.9f, 2.2f);
            if (leftAt == Vector3.zero) leftAt = at;
            if (Holding != gripped) { gripped = Holding; offLeft = leftAt - at; }
            offLeft *= Mathf.Exp(-9f * dt);
            leftAt = at + offLeft;
            leftTurn = Quaternion.Slerp(leftTurn, turn, 1f - Mathf.Exp(-9f * dt));
            Left.Grip.Towards(Holding ? TownGrip.Pinch : TownGrip.Flat, 1f - Mathf.Exp(-9f * dt));
            Left.Pose(leftAt, leftTurn, Big.Of(Limb.ArmL).position, Big.Root.rotation * Vector3.left, dt);
        }
    }
}
