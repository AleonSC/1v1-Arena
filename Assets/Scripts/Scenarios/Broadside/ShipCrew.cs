using System.Collections.Generic;
using Ships.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ships
{
    /// <summary>
    /// The one sailor on a ship, twice over: a whole body for the other player to see, and a pair of hands with their tools for
    /// their own eyes. Both are posed from the state alone.
    /// </summary>
    public sealed class ShipCrew
    {
        // Where the joints are on somebody who stands, and how long their limbs are: Art/Broadside/crew.py has the same.
        const float ShoulderX = 0.205f, ShoulderY = 1.43f, NeckY = 1.485f, HipX = 0.1f, HipY = 0.94f, Upper = 0.29f, Fore = 0.27f, Thigh = 0.44f, Shin = 0.46f, Sole = 0.04f;

        /// <summary>What a sailor is busy with fades from one thing into the next.</summary>
        struct Busy { public float Wheel, Gun, Deck, Pail, Load, Floored; }

        readonly Transform body;
        readonly Transform torso, head;
        readonly Transform[] arms = new Transform[2], hands = new Transform[2], legs = new Transform[2], feet = new Transform[2]; // left, right
        readonly ShipBody ship;
        readonly ShipModel bucket, linstock, fall, slack; // fall: the rope from their hands to the block, slack: what hangs down behind them
        readonly ShipModel gripL, gripR, poleL, poleR, ownBucket, ownLinstock, ownFall, ownSlack;
        readonly Transform own;
        readonly List<Renderer> whole = new List<Renderer>(), mine = new List<Renderer>();
        readonly List<ShadowCastingMode> casts = new List<ShadowCastingMode>();
        Busy busy;
        float facing, sway, swayUp, lastYaw, lastPitch, poke, aside, pull;
        Vector3 round, vent, sheave; // at the gun: how far they stand from their spot, its touch hole, and the block on their right
        bool started;

        public ShipCrew(int player, Transform root, ShipBody ship)
        {
            Color color = Make.PlayerColors[player];
            this.ship = ship;
            body = new GameObject("Sailor").transform;
            body.SetParent(ship.Root, false);
            ShipModel Piece(string name) { var m = ShipLook.Add(name, body).Tint(color); whole.AddRange(m.Renderers); return m; }
            torso = Piece("Torso").Root;
            head = Piece("Head").Root;
            for (int i = 0; i < 2; i++)
            {
                arms[i] = Piece("UpperArm").Root; hands[i] = Piece("ForeArm").Root;
                legs[i] = Piece("Thigh").Root; feet[i] = Piece("Shin").Root;
            }
            hands[0].localScale = new Vector3(-1f, 1f, 1f); // there is only a right one
            bucket = Piece("Bucket"); linstock = Piece("Linstock"); fall = Piece("Line"); slack = Piece("Line");
            foreach (var r in whole) casts.Add(r.shadowCastingMode);

            own = new GameObject("Hands").transform;
            own.SetParent(root, false);
            ShipModel Held(string name) { var m = ShipLook.Add(name, own).Tint(color); mine.AddRange(m.Renderers); foreach (var r in m.Renderers) r.shadowCastingMode = ShadowCastingMode.Off; return m; }
            gripL = Held("GripL"); gripR = Held("GripR"); poleL = Held("PoleL"); poleR = Held("PoleR");
            ownBucket = Held("Bucket"); ownLinstock = Held("Linstock"); ownFall = Held("Line"); ownSlack = Held("Line");
        }

        /// <summary>Called before a camera draws. inside: it looks out of this sailor's own head, and sees their hands rather than their body.</summary>
        public void Seen(bool inside)
        {
            for (int i = 0; i < whole.Count; i++)
            {
                whole[i].enabled = !inside || casts[i] != ShadowCastingMode.Off;
                whole[i].shadowCastingMode = inside && casts[i] != ShadowCastingMode.Off ? ShadowCastingMode.ShadowsOnly : casts[i];
            }
            foreach (var r in mine) r.enabled = inside;
        }

        static float Ease(float a, float b, float quick, float dt) => dt <= 0f ? b : Mathf.Lerp(a, b, 1f - Mathf.Exp(-quick * dt));
        static float Bump(float a, float b, float v) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, v));

        /// <summary>How far the sailor lies on their back, 0 to 1.</summary>
        public static float Down(Ship s) => s.Floored <= 0f ? 0f : Bump(Rules.FlooredTime, Rules.FlooredTime - 0.22f, s.Floored) * Bump(0f, 0.5f, s.Floored);

        /// <summary>The way a bucket is emptied: over the nearer side of the ship.</summary>
        static Vector3 Overboard(Ship s) => new Vector3(s.Spot.x >= 0f ? 1f : -1f, 0f, 0f);

        public void Update(Ship s, Berth lie, float dt)
        {
            bool wheel = s.Post == Post.Wheel, gun = Hull.IsGun(s.Post), loading = gun && s.Manned.Load < 1f && s.Manned.Kick < 0.35f;
            float want = wheel ? 0f : gun ? Hull.Abeam(s.Post - Post.PortAft) + s.Manned.Swing : s.Bound != Post.Deck && s.Going.sqrMagnitude > 1f ? Geo.YawOf(s.Going) : s.LookYaw;
            if (!started) { started = true; facing = want; lastYaw = s.LookYaw; lastPitch = s.LookPitch; dt = 0f; }
            busy.Wheel = Ease(busy.Wheel, wheel ? 1f : 0f, 11f, dt);
            busy.Gun = Ease(busy.Gun, gun ? 1f : 0f, 11f, dt);
            busy.Deck = Ease(busy.Deck, s.Post == Post.Deck ? 1f : 0f, 11f, dt);
            busy.Pail = Ease(busy.Pail, s.Post == Post.Deck && s.Bound == Post.Deck ? 1f : 0f, 11f, dt); // no bucket while they run to something else
            busy.Load = Ease(busy.Load, loading ? 1f : 0f, 8f, dt);
            busy.Floored = Down(s);
            facing = dt <= 0f ? want : Mathf.LerpAngle(facing, want, 1f - Mathf.Exp(-12f * dt));
            // They stand behind the breech wherever it swings, and out of its way while it's back.
            aside = Ease(aside, gun ? Mathf.Clamp01(ShipBody.Back(s.Manned) * 1.6f) : 0f, 14f, dt);
            if (gun)
            {
                int n = s.Post - Post.PortAft;
                var at = Hull.GunAt(n, s.Manned.Swing) + Quaternion.Euler(0f, want, 0f) * new Vector3(0.5f * aside, 0f, -1f - 0.08f * aside);
                round = new Vector3(at.x - s.Spot.x, 0f, at.z - s.Spot.y);
                vent = ship.Vent(n, s.Manned.Swing);
                sheave = ShipBody.Sheave(n, 1f);
                pull = ShipBody.Pull(s.Manned);
            }
            Whole(s, lie);
        }

        // ---------------------------------------------------------------- the whole body

        /// <summary>Turns a piece that hangs down from its joint so that it points at a spot, with its front as near to `front` as can be.</summary>
        static void Point(Transform piece, Vector3 from, Vector3 to, Vector3 front)
        {
            var up = (from - to).normalized;
            var ahead = Vector3.ProjectOnPlane(front, up);
            piece.localPosition = from;
            if (ahead.sqrMagnitude > 1e-6f) piece.localRotation = Quaternion.LookRotation(ahead, up);
        }

        /// <summary>A limb of two pieces that reaches for a spot, bending towards `bend`.</summary>
        static void Reach(Transform upper, Transform lower, Vector3 from, Vector3 to, float a, float b, Vector3 bend, Vector3 front)
        {
            var way = to - from;
            float d = Mathf.Clamp(way.magnitude, 0.12f, a + b - 0.004f);
            way = way.sqrMagnitude > 1e-6f ? way.normalized : Vector3.down;
            float along = (a * a - b * b + d * d) / (2f * d), off = Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
            var side = Vector3.ProjectOnPlane(bend, way).normalized;
            var joint = from + way * along + side * off;
            Point(upper, from, joint, front);
            Point(lower, joint, from + way * d, front);
        }

        void Whole(Ship s, Berth lie)
        {
            float floor = Hull.Floor(s.Spot), down = busy.Floored;
            body.localPosition = new Vector3(s.Spot.x, floor + 0.12f * down, s.Spot.y) + round * (busy.Gun * (1f - down));
            body.localRotation = Quaternion.Euler(0f, facing, 0f) * Quaternion.Euler(-84f * down, 0f, 0f);
            Vector3 Mine(Vector3 ship) => Quaternion.Inverse(body.localRotation) * (ship - body.localPosition);

            float dip = busy.Deck * (s.Dip > 0f ? Mathf.Sin(Mathf.PI * Mathf.Clamp01(s.Dip * 0.8f + 0.1f)) : 0f), throw_ = s.Toss > 0f ? 1f - s.Toss / Rules.TossTime : 0f, swing = Mathf.Sin(Mathf.PI * throw_);
            float moving = Mathf.Clamp01(s.Going.magnitude / Rules.Walk), stride = Mathf.Sin(s.Stride), bob = Mathf.Abs(Mathf.Cos(s.Stride)) * 0.03f * moving;
            float haul = pull * busy.Load;
            float drop = 0.03f + 0.2f * dip + 0.16f * busy.Gun * (1f - 0.5f * busy.Load) + bob, lean = 5f + 42f * dip + 13f * busy.Gun + 6f * busy.Wheel + 7f * moving - 9f * swing - 22f * haul;

            var pelvis = new Vector3(0f, HipY - drop, -0.12f * dip - 0.04f * busy.Gun - 0.1f * haul);
            var trunk = Quaternion.Euler(lean, stride * 6f * moving, 0f);
            torso.localPosition = pelvis;
            torso.localRotation = trunk;
            var look = Quaternion.Euler(-Mathf.Clamp(s.LookPitch, -45f, 40f) + 14f * dip, Mathf.Clamp(Mathf.DeltaAngle(facing, s.LookYaw), -75f, 75f), 0f);
            head.localPosition = pelvis + trunk * new Vector3(0f, NeckY - HipY, 0f);
            head.localRotation = Quaternion.Slerp(trunk, look, 0.85f);

            var out_ = Mine(body.localPosition + Overboard(s));
            var hold = ShipBody.WheelAt;
            // One hand behind the other on the rope to the block beside the port.
            Vector3 onRope = new Vector3(0.16f, 1.06f, 0.52f - 0.26f * pull), rope = Mine(sheave) - onRope;
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f, step = side * stride * moving;
                // Feet apart: the deck never stands still.
                float wide = 0.055f + 0.05f * (1f - moving) + 0.03f * busy.Gun, ahead = step * 0.27f + (1f - moving) * side * (-0.05f - 0.1f * busy.Gun), up = Mathf.Max(0f, -side * Mathf.Cos(s.Stride)) * 0.11f * moving;
                Reach(legs[i], feet[i], pelvis + new Vector3(side * HipX, 0f, 0f), new Vector3(side * (HipX + wide), Sole + up, ahead), Thigh, Shin, new Vector3(side * 0.25f, 0f, 1f), new Vector3(side * 0.3f, 0f, 1f));

                var hang = new Vector3(side * 0.3f, 0.86f, 0.1f - step * 0.2f);
                if (i == 1) hang += new Vector3(0.02f, 0.02f, 0.05f + step * 0.1f); // the hand with the bucket swings less
                var scoop = new Vector3(side * 0.12f, 0.42f, 0.5f);
                var fling = new Vector3(side * 0.13f, 1.12f, 0.36f) + out_ * (0.34f * swing);
                var deck = Vector3.Lerp(Vector3.Lerp(hang, scoop, dip), fling, swing);
                float turn = Spoke(s.Rudder, side, out float lift);
                var wheel = Mine(hold + new Vector3(Mathf.Sin(turn), Mathf.Cos(turn), 0f) * (Rim + lift));
                var gun = i == 1 ? Vector3.Lerp(Vector3.Lerp(new Vector3(0.27f, 1.0f, 0.36f), new Vector3(0.3f, 1.1f, 0.26f), poke), onRope, busy.Load) : Vector3.Lerp(new Vector3(-0.3f, 0.93f, 0.14f), onRope + rope.normalized * 0.25f, busy.Load);
                var fall = new Vector3(side * 0.62f, 1.35f, 0.12f);
                var to = Vector3.Lerp(deck * busy.Deck + wheel * busy.Wheel + gun * busy.Gun, fall, down) / Mathf.Max(0.001f, Mathf.Lerp(busy.Deck + busy.Wheel + busy.Gun, 1f, down));
                Reach(arms[i], hands[i], pelvis + trunk * new Vector3(side * ShoulderX, ShoulderY - HipY, 0f), to, Upper, Fore + 0.05f, new Vector3(side * 0.7f, -0.8f, -0.55f), Vector3.forward);
            }

            var right = Palm(hands[1]);
            bucket.Shown = busy.Pail > 0.5f && down < 0.5f;
            if (bucket.Shown)
            {
                var tip = Quaternion.AngleAxis(105f * swing, Vector3.Cross(Vector3.up, out_)) * Quaternion.Euler(60f * dip * (1f - s.Dip), 90f, 0f);
                bucket.Root.localPosition = right + tip * new Vector3(0f, -0.16f, 0f);
                bucket.Root.localRotation = tip;
                bucket.Show("Water", s.Dip > 0.45f || s.Toss > Rules.TossTime * 0.6f);
            }
            linstock.Shown = busy.Gun > 0.5f && busy.Load < 0.5f;
            if (linstock.Shown) { linstock.Root.localPosition = right; linstock.Root.localRotation = Quaternion.Slerp(Quaternion.Euler(-16f, -24f, 0f), Quaternion.LookRotation(Mine(vent) - right), poke); }
            fall.Shown = slack.Shown = busy.Gun > 0.5f && busy.Load >= 0.5f;
            if (fall.Shown) { ShipBody.Stretch(fall, right, Mine(sheave)); ShipBody.Stretch(slack, right, new Vector3(0.3f, 0.01f, 0.25f)); }
        }

        static Vector3 Palm(Transform hand) => hand.localPosition + hand.localRotation * new Vector3(0f, -Fore - 0.05f, 0.03f);

        // ---------------------------------------------------------------- hands on the wheel

        const float Rim = 0.45f;
        /// <summary>
        /// Where a hand is on the wheel, in radians from the top. It goes round with the wheel for a while, then lets go and takes
        /// the next spoke. lift: how far off the rim it is while it does.
        /// </summary>
        static float Spoke(float rudder, float side, out float lift)
        {
            const float apart = 45f;
            float turned = rudder * ShipBody.WheelTurn + (side > 0f ? 0f : apart * 0.5f), at = Mathf.Repeat(turned, apart) / apart; // 0 to 1 between two spokes
            const float hold = 0.78f;
            float back = Mathf.Clamp01((at - hold) / (1f - hold));
            float a = at < hold ? at / hold - 0.5f : 0.5f - Mathf.SmoothStep(0f, 1f, back);
            lift = 0.07f * Mathf.Sin(Mathf.PI * back);
            return (side * 43f + a * apart * hold) * Mathf.Deg2Rad;
        }

        // ---------------------------------------------------------------- what they see of themselves

        /// <summary>Poses the hands in front of the sailor's own eyes. Call it once the camera is where it will be.</summary>
        public void Hands(Ship s, Transform eye, float dt)
        {
            if (dt > 0f)
            {
                sway = Mathf.Lerp(sway, Mathf.Clamp(Mathf.DeltaAngle(lastYaw, s.LookYaw) / dt / 260f, -1f, 1f), 1f - Mathf.Exp(-9f * dt));
                swayUp = Mathf.Lerp(swayUp, Mathf.Clamp((s.LookPitch - lastPitch) / dt / 200f, -1f, 1f), 1f - Mathf.Exp(-9f * dt));
                lastYaw = s.LookYaw; lastPitch = s.LookPitch;
            }
            own.SetPositionAndRotation(eye.position, eye.rotation);
            float kick = s.Manned != null ? s.Manned.Kick : 0f;
            poke = kick > 0.86f ? Ease(poke, 1f, 50f, dt) : Ease(poke, 0f, 14f, dt);
            float hide = Mathf.Max(busy.Floored, s.Sinking > 0f ? 1f : 0f), walk = Mathf.Clamp01(s.Going.magnitude / Rules.Walk);
            var idle = new Vector3(Mathf.Cos(s.Stride * 0.5f) * 0.014f * walk - sway * 0.05f, Mathf.Abs(Mathf.Sin(s.Stride * 0.5f)) * 0.018f * walk + 0.006f * Mathf.Sin(Time.time * 1.5f) - swayUp * 0.04f, 0f);

            // At the wheel: on the rim, wherever the head looks.
            bool steering = busy.Wheel > 0.02f && hide < 0.9f;
            gripL.Shown = gripR.Shown = steering;
            if (steering)
                for (int i = 0; i < 2; i++)
                {
                    float side = i == 0 ? -1f : 1f, a = Spoke(s.Rudder, side, out float lift);
                    var hand = (i == 0 ? gripL : gripR).Root;
                    var to = ship.Root.TransformPoint(ShipBody.WheelAt + new Vector3(Mathf.Sin(a) * (Rim + lift), Mathf.Cos(a) * (Rim + lift), -0.01f));
                    var turn = ship.Root.rotation * Quaternion.Euler(0f, 0f, side * 90f - a * Mathf.Rad2Deg) * Quaternion.Euler(6f, side * -6f, 0f);
                    var away = eye.TransformPoint(new Vector3(side * 0.35f, -0.85f, 0.2f));
                    hand.SetPositionAndRotation(Vector3.Lerp(away, to, busy.Wheel), Quaternion.Slerp(eye.rotation, turn, busy.Wheel));
                }

            // Everything else is held in front of the eyes.
            float gun = busy.Gun * (1f - hide), stick = gun * (1f - busy.Load), haul = gun * busy.Load, pail = busy.Pail * (1f - hide);
            ownLinstock.Shown = stick > 0.03f;
            ownFall.Shown = ownSlack.Shown = haul > 0.03f;
            ownBucket.Shown = pail > 0.03f;
            bool two = false;
            Vector3 atR = default, atL = default;
            Quaternion turnR = Quaternion.identity, turnL = Quaternion.identity;

            if (ownLinstock.Shown)
            {
                // Down onto the touch hole as it fires, then back up out of the way.
                var hole = eye.InverseTransformPoint(ship.Root.TransformPoint(vent));
                var onto = Quaternion.LookRotation(hole - new Vector3(0.24f, -0.16f, 0.5f));
                atR = Vector3.Lerp(new Vector3(0.33f, -0.28f, 0.6f) + idle, hole - onto * new Vector3(0f, 0.022f, 0.51f), poke) + new Vector3(0.05f, -0.6f, -0.1f) * (1f - stick);
                turnR = Quaternion.Slerp(Quaternion.LookRotation(new Vector3(-0.12f, 0.045f, 0.5f)), onto, poke);
                Put(ownLinstock, atR, turnR);
            }
            if (ownFall.Shown)
            {
                // Hauling the gun back out, by the rope through the block on the right of its port.
                var block = eye.InverseTransformPoint(ship.Root.TransformPoint(sheave));
                atR = new Vector3(0.22f, -0.32f, 0.72f - 0.24f * pull) + idle + new Vector3(0.1f, -0.6f, -0.1f) * (1f - haul);
                turnR = turnL = Quaternion.LookRotation(block - atR);
                atL = atR + turnR * new Vector3(0f, 0f, 0.25f);
                two = true;
                var foot = ship.Root.InverseTransformPoint(eye.TransformPoint(atR + new Vector3(0.12f, 0f, -0.1f)));
                foot.y = 0.01f;
                ShipBody.Stretch(ownFall, atR, block);
                ShipBody.Stretch(ownSlack, atR, eye.InverseTransformPoint(ship.Root.TransformPoint(foot)));
            }
            if (ownBucket.Shown)
            {
                float d = s.Dip, tossed = s.Toss > 0f ? 1f - s.Toss / Rules.TossTime : 0f, swing = Bump(0f, 0.42f, tossed) * (1f - Bump(0.5f, 1f, tossed));
                float low = d > 0f ? Bump(0f, 0.3f, d) * (1f - Bump(0.55f, 1f, d)) : 0f, full = d > 0f ? Bump(0f, 0.35f, d) : 1f - Bump(0.3f, 0.6f, tossed);
                if (s.Toss <= 0f && d <= 0f) full = 0f;
                var rim = Vector3.Lerp(new Vector3(0.36f, -0.44f, 0.74f), new Vector3(0.06f, -0.40f, 0.78f), full);
                rim = Vector3.Lerp(rim, new Vector3(0.02f, -0.54f, 0.92f), low);
                // Thrown towards the nearer side, as they see it from where they stand.
                var out_ = Quaternion.Inverse(eye.rotation) * ship.Root.TransformDirection(Overboard(s));
                out_.y = 0f; out_ = out_.sqrMagnitude > 0.01f ? out_.normalized : Vector3.forward;
                rim += new Vector3(out_.x * 0.34f, 0.17f, 0.04f + out_.z * 0.18f) * swing;
                rim += idle * 1.6f + new Vector3(0.06f, -0.6f, -0.1f) * (1f - pail);
                var tip = Quaternion.AngleAxis(112f * swing, Vector3.Cross(Vector3.up, out_)) * Quaternion.Euler(66f * low, 0f, 0f);
                Put(ownBucket, rim, tip * Quaternion.Euler(0f, 82f, 0f));
                ownBucket.Show("Water", d > 0.4f || s.Toss > Rules.TossTime * 0.62f);
                atR = rim + tip * new Vector3(0f, 0.155f, 0f);
                turnR = Quaternion.Slerp(Quaternion.identity, Arm(atR, Vector3.Lerp(new Vector3(0.36f, -0.62f, 0.12f), new Vector3(0.3f, -1.2f, 0.5f), swing), 8f), Mathf.Max(low, full, swing));
                if (full > 0.25f || low > 0.2f || swing > 0.2f) { two = true; atL = rim + tip * new Vector3(-0.15f, -0.1f, -0.02f); turnL = Arm(atL, Vector3.Lerp(new Vector3(-0.36f, -0.62f, 0.12f), new Vector3(-0.3f, -1.2f, 0.5f), swing), -20f); }
            }
            bool one = ownLinstock.Shown || ownFall.Shown || ownBucket.Shown;
            poleR.Shown = one;
            poleL.Shown = two;
            if (one) Put(poleR, atR, turnR);
            if (two) Put(poleL, atL, turnL);
        }

        /// <summary>How a hand is turned when its arm comes from an elbow just out of sight.</summary>
        static Quaternion Arm(Vector3 hand, Vector3 elbow, float roll) => Quaternion.LookRotation(hand - elbow) * Quaternion.Euler(0f, 0f, roll);

        static void Put(ShipModel m, Vector3 at, Quaternion turn) { m.Root.localPosition = at; m.Root.localRotation = turn; }
    }
}
