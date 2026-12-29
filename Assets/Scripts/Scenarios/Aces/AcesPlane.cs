using Aces.Sim;
using UnityEngine;

namespace Aces
{
    /// <summary>An axis through a model, with a part of it hung on.</summary>
    public sealed class Hinge
    {
        readonly Transform joint;
        readonly Quaternion rest;

        /// <summary>at: a point on the axis. along: which way it runs.</summary>
        public Hinge(Renderer part, Transform model, Vector3 at, Vector3 along)
        {
            joint = new GameObject(part.name + " hinge").transform;
            joint.SetParent(model, false);
            joint.localPosition = at;
            joint.localRotation = rest = Quaternion.FromToRotation(Vector3.right, along.normalized);
            part.transform.SetParent(joint, true); // stays where it is
        }

        public void Bend(float degrees) => joint.localRotation = rest * Quaternion.AngleAxis(degrees, Vector3.right);
    }

    /// <summary>One plane as you see it: the model, with its flaps, rudder and propeller moving, its rockets under the wings and its dirt.</summary>
    public sealed class AcesPlane
    {
        /// <summary>Where things are on each model, seen from above with the nose towards +z. Those off the middle are on the right; the left is the same mirrored.</summary>
        struct Plan
        {
            public string Model;
            public Vector3 FlapA, FlapB, TailA, TailB, RudderA, RudderB, Prop, Muzzle, Tip, Pipe;
            public float PropSize; public int Blades;
        }

        static readonly Plan[] plans =
        {
            new Plan
            {
                Model = "Cardinal", FlapA = new Vector3(3.7f, -0.88f, -0.54f), FlapB = new Vector3(6.1f, -0.30f, -0.32f), TailA = new Vector3(0.22f, 0.43f, -4.5f), TailB = new Vector3(2.35f, 0.52f, -4.5f),
                RudderA = new Vector3(0f, 0.6f, -4.62f), RudderB = new Vector3(0f, 2.2f, -4.62f), Prop = new Vector3(0f, 0f, 4.95f), Muzzle = new Vector3(2.12f, -0.92f, 2.8f),
                Tip = new Vector3(6.9f, -0.1f, 0f), Pipe = new Vector3(1.06f, -0.9f, 2.4f), PropSize = 2.05f, Blades = 3,
            },
            new Plan
            {
                Model = "Kingfisher", FlapA = new Vector3(3.5f, -0.11f, -0.52f), FlapB = new Vector3(5.9f, 0.20f, -0.28f), TailA = new Vector3(0.2f, 0.43f, -5f), TailB = new Vector3(2.2f, 0.47f, -5f),
                RudderA = new Vector3(0f, 0.6f, -5.3f), RudderB = new Vector3(0f, 2.4f, -5.3f), Prop = new Vector3(0f, 0f, 5f), Muzzle = new Vector3(2.12f, -0.28f, 2.35f),
                Tip = new Vector3(6.75f, 0.32f, -0.05f), Pipe = new Vector3(0.8f, 0.16f, 3.2f), PropSize = 1.95f, Blades = 4,
            },
        };

        struct Pose { public Vector3 Pos; public Quaternion Turn; public float Lean, Roll; }

        readonly Plan plan;
        readonly Transform body;
        readonly Hinge[] flaps = new Hinge[2], tail = new Hinge[2];
        readonly Hinge rudder, prop;
        readonly Renderer[] rockets = new Renderer[2];
        readonly Renderer[] all;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        Pose was, now;
        Foresight.Slip slide;
        Foresight.Spin twist;
        Vector3 seen;
        float leant, tilt; // the same for how far it leans and rolls: what was shown, and what is left of that
        Vector2 stick;
        float spin, flash, soot, sunny = 1f, wobble;
        bool fresh = true, shown = true;

        public readonly int Who;
        public Vector3 At { get; private set; }
        /// <summary>The way it flies, without leaning and rolling: what the camera follows.</summary>
        public Quaternion Heading { get; private set; } = Quaternion.identity;
        public Quaternion Turn { get; private set; } = Quaternion.identity;
        /// <summary>How much sun there is where it flies, 0 to 1.</summary>
        public float Sunny => sunny;
        public float PropSize => plan.PropSize;
        public int Blades => plan.Blades;

        public AcesPlane(Transform parent, int who)
        {
            Who = who;
            plan = plans[who];
            body = AcesLook.Put(plan.Model, parent, null);
            foreach (var r in body.GetComponentsInChildren<Renderer>(true))
            {
                int cut = r.name.LastIndexOf('_');
                switch (cut > 0 ? r.name.Substring(0, cut) : r.name)
                {
                    // Always from left to right, so that turning about x lifts the back edge on either side.
                    case "AileronL": flaps[0] = new Hinge(r, body, Left(plan.FlapB), Left(plan.FlapA) - Left(plan.FlapB)); break;
                    case "AileronR": flaps[1] = new Hinge(r, body, plan.FlapA, plan.FlapB - plan.FlapA); break;
                    case "ElevatorL": tail[0] = new Hinge(r, body, Left(plan.TailB), Left(plan.TailA) - Left(plan.TailB)); break;
                    case "ElevatorR": tail[1] = new Hinge(r, body, plan.TailA, plan.TailB - plan.TailA); break;
                    case "Rudder": rudder = new Hinge(r, body, plan.RudderA, plan.RudderB - plan.RudderA); break;
                    case "Prop": prop = new Hinge(r, body, plan.Prop, Vector3.forward); break;
                    case "RocketL": rockets[0] = r; break;
                    case "RocketR": rockets[1] = r; break;
                }
            }
            all = body.GetComponentsInChildren<Renderer>(true);
        }

        static Vector3 Left(Vector3 v) => new Vector3(-v.x, v.y, v.z);

        public void Jump() { fresh = true; flash = soot = 0f; Fade(0f); }

        /// <summary>It is lit up for a moment: hit.</summary>
        public void Flash(float much) => flash = Mathf.Max(flash, much);

        /// <summary>So much further than it is in the game is something shown that is `ahead` of it there: see Foresight.IPicture.</summary>
        public Vector3 Off(Vector3 ahead) => slide.By + twist.By * ahead - ahead;

        /// <summary>Where a point of the model is now: x to the right, y up, z ahead.</summary>
        public Vector3 Point(Vector3 own) => At + Turn * own;
        public Vector3 Muzzle(int side) => Point(side == 0 ? Left(plan.Muzzle) : plan.Muzzle);
        public Vector3 Tip(int side) => Point(side == 0 ? Left(plan.Tip) : plan.Tip);
        public Vector3 Pipe(int side) => Point(side == 0 ? Left(plan.Pipe) : plan.Pipe);
        public Vector3 PropAt => Point(plan.Prop);

        static Pose Of(Aces.Sim.Plane p)
        {
            float u = 1f - p.RollLeft / Rules.RollTime;
            return new Pose { Pos = p.Pos, Turn = Quaternion.LookRotation(p.Fwd, p.Up), Lean = p.Lean, Roll = p.Rolling ? Mathf.SmoothStep(0f, 1f, u) * 360f * p.RollWay : 0f };
        }

        /// <summary>After every step of the game.</summary>
        public void Tick(Aces.Sim.Plane p) { Between(now, Of(p), fresh, out was, out now); fresh = false; }

        /// <summary>Instead of that, for whoever isn't the host: their game goes back and forth between two pictures.</summary>
        public void Follow(Aces.Sim.Plane a, Aces.Sim.Plane b) { Between(Of(a), Of(b), false, out was, out now); fresh = false; }

        /// <summary>From one step to the next. fresh: there is none before.</summary>
        static void Between(Pose a, Pose b, bool fresh, out Pose was, out Pose now)
        {
            was = fresh || (b.Pos - a.Pos).sqrMagnitude > 900f ? b : a; // a new one, somewhere else
            now = b;
            if (Mathf.Abs(now.Roll - was.Roll) > 180f) was.Roll = now.Roll; // once round is where it began
        }

        // See Foresight.IPicture
        static Pose Mixed(Aces.Sim.Plane a, Aces.Sim.Plane b, float t)
        {
            Between(Of(a), Of(b), false, out var was, out var now);
            return new Pose { Pos = Vector3.LerpUnclamped(was.Pos, now.Pos, t), Turn = Quaternion.Slerp(was.Turn, now.Turn, t), Roll = Mathf.Lerp(was.Lean + was.Roll, now.Lean + now.Roll, t) };
        }
        public void Mark(Aces.Sim.Plane a, Aces.Sim.Plane b, float t) { var p = Mixed(a, b, t); slide.Mark(p.Pos); twist.Mark(p.Turn); seen = p.Pos + slide.By; leant = p.Roll + tilt; }
        public void Settle(Aces.Sim.Plane a, Aces.Sim.Plane b, float t)
        {
            var p = Mixed(a, b, t);
            const float far = 30f;
            if ((seen - p.Pos).sqrMagnitude > far * far) { Fade(0f); return; } // another one altogether
            slide.Settle(p.Pos, far); twist.Settle(p.Turn); tilt = Mathf.DeltaAngle(p.Roll, leant);
        }
        public void Fade(float left) { slide.Fade(left); twist.Fade(left); tilt *= left; }

        /// <summary>t: how far from the last step to the next this picture is.</summary>
        public void Draw(Aces.Sim.Plane p, int tick, float t, float dt)
        {
            At = Vector3.LerpUnclamped(was.Pos, now.Pos, t) + slide.By;
            Heading = twist.By * Quaternion.Slerp(was.Turn, now.Turn, t);
            float roll = Mathf.Lerp(was.Roll, now.Roll, t) + tilt, lean = Mathf.Lerp(was.Lean, now.Lean, t);
            wobble += dt;
            // It is never quite still: the air is alive
            float live = p.Flying ? 1f : 0f;
            Turn = Heading * Quaternion.AngleAxis(-(lean + roll) + Mathf.Sin(wobble * 1.7f + Who * 2f) * 1.1f * live, Vector3.forward) * Quaternion.AngleAxis(-p.Turning.y * 0.07f * live, Vector3.right) * Quaternion.AngleAxis(p.Turning.x * 0.05f * live, Vector3.up);
            body.localPosition = At;
            body.localRotation = Turn;

            // Its hands and feet
            stick = Vector2.Lerp(stick, p.Flying ? p.Held.Fly : new Vector2(0.6f, -0.4f), 1f - Mathf.Exp(-dt * 11f));
            float slow = p.Braking ? 16f : 0f, help = p.Rolling ? p.RollWay * 26f : 0f;
            Bend(flaps[0], -stick.x * 20f - help - slow); Bend(flaps[1], stick.x * 20f + help - slow);
            Bend(tail[0], stick.y * 20f); Bend(tail[1], stick.y * 20f);
            Bend(rudder, -stick.x * 20f);
            spin += dt * (p.Flying ? 2300f + (p.Boosting ? 700f : p.Braking ? -500f : 0f) : 500f);
            if (spin > 3600f) spin -= 3600f;
            Bend(prop, -spin);
            for (int k = 0; k < 2; k++) if (rockets[k] != null && rockets[k].enabled != (shown && p.Rockets > k)) rockets[k].enabled = shown && p.Rockets > k;

            bool on = !p.Burst || p.Flying;
            if (on != shown) { shown = on; foreach (var r in all) r.enabled = on; }

            // Dirt, shade, and being lit up by a hit
            float dirt = p.Flying ? Mathf.Clamp01(1.15f - p.Hp / Rules.Health * 1.3f) : 1f, sun = World.Mist(At) > 0.4f ? 0.45f : World.Blocked(At + AcesLook.Sun * 6f, At + AcesLook.Sun * 330f) ? 0f : 1f;
            soot = Mathf.MoveTowards(soot, dirt, dt * (dirt < soot ? 4f : 1.2f));
            sunny = Mathf.MoveTowards(sunny, sun, dt * 5f);
            flash = Mathf.MoveTowards(flash, 0f, dt * 7f);
            float safe = p.Flying && p.Safe > 0f ? 0.22f + 0.22f * Mathf.Sin(wobble * 16f) : 0f;
            Color over = flash > safe ? new Color(1f, 0.95f, 0.85f, flash) : new Color(0.75f, 0.92f, 1f, safe);
            if (p.Flying && p.Hot > 0f && over.a < 0.12f) over = new Color(1f, 0.7f, 0.15f, 0.06f + 0.06f * Mathf.Sin(wobble * 11f));
            float burning = !p.Flying ? 1.4f + 0.5f * Mathf.Sin(wobble * 31f) : p.Hp < 25f ? 0.25f + 0.2f * Mathf.Sin(wobble * 23f) : 0f;
            AcesLook.Dress(block, soot, sunny, burning, over);
            foreach (var r in all) r.SetPropertyBlock(block);
        }

        static void Bend(Hinge hinge, float degrees) => hinge?.Bend(degrees);
    }
}
