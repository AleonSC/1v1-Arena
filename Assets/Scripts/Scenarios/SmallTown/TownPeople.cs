using Den;
using Den.Sim;
using Tiny.Sim;
using UnityEngine;

namespace Tiny
{
    /// <summary>
    /// The two of them, as they're dressed in the living room: one a hundred times as big as the town's metres, with a laser on
    /// their head, no arms, and two hands that float (gear.py has what they wear and hold), the other not even one metre high.
    /// </summary>
    public sealed class TownPeople
    {
        /// <summary>Kids are 1.4 metres high in their own. The floor of the room is this far below the table.</summary>
        const float Huge = 100f, Little = 0.66f;
        /// <summary>From their neck to their eyes, in their own metres.</summary>
        static readonly Vector3 eyes = new Vector3(0f, 0.17f, 0.12f);
        /// <summary>The magnifying glass: how large it is next to gear.py's, how wide that is from its middle and how far from their eye they hold it, which way its handle goes and how far down that the hand is.</summary>
        public const float LensSize = 1.25f, LensWide = 5.85f, LensFar = 25f;
        static readonly Vector3 handle = new Vector3(0.26f, -0.966f, 0f);
        const float HandDown = 11f * LensSize, Palm = 5f;
        /// <summary>Where their hands float when there's nothing to do: out to the side, up from the floor and ahead, in their own metres.</summary>
        static readonly Vector3 idle = new Vector3(0.36f, 0.86f, 0.12f);
        const float WagonFloor = 1.3f, WagonFront = 0.8f;
        public readonly DenKid Big, Small;
        /// <summary>The laser on the giant's head, as the other sees it.</summary>
        public readonly MeshRenderer Laser;
        readonly Transform laser;
        readonly Transform[] hands;
        /// <summary>The magnifying glass, looked through along its z, and how far up to their eye it is, 0 to 1.</summary>
        public readonly Transform Glass;
        public float Worn { get; private set; }
        /// <summary>Where the roof is held that's off its house, which way the hand goes round it there, and whether there is one.</summary>
        public Vector3 Held, HeldAlong = Vector3.right;
        public bool Holding;
        readonly int little; // the layer that only the tiny one sees
        readonly MeshRenderer spot;

        public Vector3 SmallAt { get; private set; }
        bool begun;
        float steps, sway, flat, dive, reach, still, gripped;
        static readonly int keyId = Shader.PropertyToID("_DenKey"), leftId = Shader.PropertyToID("_DenLeft"), rightId = Shader.PropertyToID("_DenRight");
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        public TownPeople(Transform root, int big)
        {
            DenLook.Prepare();
            Big = new DenKid(root, "Giant");
            Small = new DenKid(root, "Tiny one");
            Outfit theirs = GameManager.Dressed(big), other = GameManager.Dressed(1 - big);
            Big.Hide(Limb.Pad);
            hands = Big.Loose();
            Big.Dress(theirs);
            Small.Dress(other);

            var head = Big.On(Limb.Head);
            Transform Fit(string part, Transform on, bool turns)
            {
                var joint = TownLook.Joint(part, on, turns ? TownLook.Pivot("Gear", part) : Vector3.zero);
                TownLook.Paint(TownLook.Part("Gear", part, joint), Color.white, Color.white);
                return joint;
            }
            var set = Fit("Headset", head, false);
            laser = Fit("Laser", head, true);
            if (Big.Masked) // it has to go round that: see Art/SmallTown/gear.py for its own size
            {
                const float Band = 0.250f;
                Big.Stance.Mask.Strap(Band, new Vector3(0.175f, 0.128f, 0.171f), out Vector3 larger, out float ahead);
                set.localScale = larger;
                set.localPosition = new Vector3(0f, Band * (1f - larger.y), ahead);
                laser.localPosition = set.localPosition + Vector3.Scale(laser.localPosition, larger);
            }
            Laser = laser.GetComponentInChildren<MeshRenderer>();
            foreach (var hand in hands) Fit("Cuff", hand, false);
            // Their own body isn't in the giant's way, and both see the hands. Through the glass neither is to be seen.
            little = Make.PrivateLayer(1 - big);
            TownLook.Layer(Big.Root, little);
            foreach (var hand in hands) TownLook.Layer(hand, Make.HeldLayer);
            Glass = Fit("Glass", root, false);
            Glass.localScale = Vector3.one * LensSize;
            TownLook.Layer(Glass, Make.HeldLayer);
            Fit("Pane", Glass, false).GetComponentInChildren<MeshRenderer>().gameObject.layer = little;
            spot = TownLook.Flat("Shadow", root);
        }

        static Vector3 V(Vector2 p, float high = 0f) => new Vector3(p.x, high, p.y);
        static float Smooth(float from, float to, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));

        // ---------------------------------------------------------------- the tiny one

        /// <summary>over: seconds since it was decided.</summary>
        public void SmallOne(TownState s, float over, float dt)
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
            var turned = Quaternion.identity;
            if (s.Outcome == 1)
            {
                // Stiff as a match, black all over, and then over they go.
                Small.Stance.Toasted(over);
                float t = Mathf.Max(0f, over - KeelOver) / 0.42f, k = t < 1f ? t * t : 1f - 0.07f * Mathf.Exp(-(t - 1f) * 3f) * Mathf.Abs(Mathf.Sin((t - 1f) * 7f));
                turned = Quaternion.Euler(-88f * k, 0f, 0f);
                at.y = Mathf.Max(at.y, 0f) + 0.10f * k;
                Sooty();
            }
            else if (s.Outcome == 2) { Small.Stance.Triumph(over); at.y += 0.35f * Mathf.Abs(Mathf.Sin(over * 5.5f)); still = TownSim.Bearing(new Vector2(s.Giant.Stand.x, s.Giant.Stand.y) * -1f); }
            else
            {
                var way = Quaternion.Euler(r.Pitch, Mathf.DeltaAngle(still, r.Yaw), 0f) * Vector3.forward;
                Small.Stance.Scurry(s.Time, steps, speed / Little * 0.62f, r.Low, flat, dive, reach, r.Posing && flat <= 0f, way);
            }
            Small.Show(at, Quaternion.Euler(0f, still, 0f) * turned, size);
            SmallAt = at;

            bool grounded = r.Sunk < 0.5f;
            if (spot.enabled != grounded) spot.enabled = grounded;
            spot.transform.position = V(r.Riding >= 0 ? new Vector2(at.x, at.z) : r.At, r.Riding >= 0 ? WagonFloor + 0.02f : 0.03f);
            float wide = Mathf.Lerp(0.02f, 0.25f, Mathf.Max(r.Low, flat));
            TownLook.Mark(spot, new Color(0.04f, 0.03f, 0.02f, 0.62f), Vector2.one * wide);
            begun = true;
        }

        /// <summary>When whoever has been toasted falls over.</summary>
        public const float KeelOver = 1.9f;

        /// <summary>Hardly any light on them any more, whatever they wear. Their eyes make their own.</summary>
        void Sooty()
        {
            foreach (var r in Small.Root.GetComponentsInChildren<Renderer>())
            {
                r.GetPropertyBlock(block);
                block.SetVector(keyId, new Vector4(0.10f, 0.085f, 0.075f, 0f)); block.SetVector(leftId, new Vector4(0.085f, 0.085f, 0.09f, 0f)); block.SetVector(rightId, new Vector4(0.16f, 0.09f, 0.05f, 0f));
                r.SetPropertyBlock(block);
            }
        }

        // ---------------------------------------------------------------- the giant

        /// <summary>view: the camera that looks out of their eyes.</summary>
        public void BigOne(TownState s, Transform view, float dt)
        {
            var g = s.Giant;
            Vector2 stand = g.Stand, ahead = -stand.normalized, right = new Vector2(ahead.y, -ahead.x);
            sway = Mathf.Lerp(sway, Mathf.Clamp(-g.Pace / Rules.WalkSpeed, -1f, 1f), 1f - Mathf.Exp(-8f * dt));
            var turn = Quaternion.Euler(0f, TownSim.Bearing(ahead), 0f);
            var eye = g.Eye;
            var look = Quaternion.Inverse(turn) * ((s.Outcome == 0 ? V(g.Aim) : SmallAt) - eye);
            bool cross = s.Outcome == 2 || s.Outcome == 0 && (s.Runner.Shown > 0f || g.Firing), glad = s.Outcome == 1 || s.Outcome == 3;
            // Their eyes are where the rules say, and the rest of them is wherever that puts it.
            Big.Stance.Loom(s.Time, g.Rise, sway, look, cross, glad);
            // As if they looked at the middle of the town all the time: the body shouldn't move with every look.
            var bent = Quaternion.Euler(Mathf.Atan2(eye.y, new Vector2(eye.x, eye.z).magnitude) * Mathf.Rad2Deg, 0f, 0f);
            var at = eye - turn * (Big.Stance.At[(int)Limb.Head] + bent * eyes) * Huge;
            Big.Show(at, turn, Vector3.one * Huge);

            // Their hands bob in the air on both sides of them, and trail behind as they walk.
            Vector3 Idle(int side) => at + turn * new Vector3((side == 0 ? -1f : 1f) * idle.x - 0.05f * sway, idle.y + 0.012f * Mathf.Sin(s.Time * 1.7f + side * 2f), idle.z) * Huge;
            // The left one goes to the roof, and with it.
            gripped = Mathf.MoveTowards(gripped, Holding ? 1f : 0f, dt * 6f);
            float k = Smooth(0f, 1f, gripped);
            Vector3 along = Vector3.Dot(HeldAlong, V(ahead + right)) < 0f ? -HeldAlong : HeldAlong, back = Vector3.up + (Idle(0) - Held).normalized * 0.7f;
            var hold = Quaternion.LookRotation(along, back - along * Vector3.Dot(back, along));
            hands[0].SetPositionAndRotation(Vector3.Lerp(Idle(0), Held + hold * Vector3.up * Palm, k), Quaternion.Slerp(turn * Quaternion.Euler(-55f, 12f, 0f), hold, k));

            // The right one always has the glass, and brings it up to their eye.
            Worn = Mathf.MoveTowards(Worn, g.Glass && s.Outcome == 0 ? 1f : 0f, dt / Rules.GlassMove);
            k = Smooth(0f, 1f, Worn);
            var rest = turn * Quaternion.Euler(25f, 0f, -20f);
            Glass.SetPositionAndRotation(Vector3.Lerp(Idle(1) - rest * handle * HandDown, view.position + view.forward * LensFar, k), Quaternion.Slerp(rest, view.rotation, k));
            var fist = Quaternion.LookRotation(Glass.rotation * -handle, Glass.rotation * new Vector3(0.45f, -0.35f, -0.8f));
            hands[1].SetPositionAndRotation(Glass.position + Glass.rotation * handle * HandDown + fist * Vector3.up * Palm, fist);

            var spot_ = Town.Ray(eye, V(g.Firing ? g.Spot : g.Aim), g.Open, s.Broken, out _, out _);
            var hit = Vector3.Lerp(eye, s.Outcome == 0 ? V(g.Firing ? g.Spot : g.Aim) : SmallAt, s.Outcome == 0 ? spot_ : 1f);
            laser.rotation = Quaternion.LookRotation(hit - laser.position, Big.On(Limb.Head).up);
        }
    }
}