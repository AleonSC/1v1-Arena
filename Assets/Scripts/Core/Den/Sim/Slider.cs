using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// The sliding door to the yard: it opens and shuts for whoever clicks it, and stays that way. Shut, nobody walks through it. Whoever is only on their way to something on the
    /// other side, and isn't steered there, opens it for themselves.
    /// Like a lamp's switch (Dimmer.cs) each player has their own latest word on it, with a number that says whose is newer.
    /// </summary>
    public class Slider
    {
        /// <summary>How far it goes: until it's right over the other leaf.</summary>
        public const float Far = Floor.YardWide / 2f - 0.03f;
        const float Opening = 0.32f, Shutting = 0.60f; // how long it takes
        const float Wide = 0.6f;   // open this far, there's room to get through
        const float Close = 1.10f; // how far from it whoever is on their way through opens it
        const float Leans = 0.05f; // whoever walks along the wall gets this much closer to it than their body is wide
        const int Most = 1 << 20;

        struct Word { public int Touch; public bool Open; }
        readonly Word[] of = new Word[Party.Most];

        Word Now
        {
            get
            {
                var now = of[0];
                foreach (var w in of) if (w.Touch > now.Touch) now = w;
                return now;
            }
        }

        /// <summary>It's to be open: maybe it's still on its way, or waits for somebody.</summary>
        public bool Open => Now.Open;
        /// <summary>How far it's open, 0 to 1, and the same in metres.</summary>
        public float Slid { get; private set; }
        public float Off => Far * Q.Ease(Slid);
        /// <summary>Which way it went last: true is open.</summary>
        public bool Opens { get; private set; }

        public void Push(int p, bool open)
        {
            if (open != Open) of[p] = new Word { Touch = Mathf.Min(Most, Now.Touch + 1), Open = open };
        }

        /// <summary>Somebody at a place is on their way to another one, by themselves: if that's through here, they open it.</summary>
        public void For(int p, Vector2 at, Vector2 to)
        {
            if (Past(at) != Past(to) && From(at) < Close) Push(p, true);
        }

        /// <summary>On the other side of it: out in the yard.</summary>
        protected virtual bool Past(Vector2 p) => Floor.InYard(p);
        protected virtual float From(Vector2 p) => Floor.FromYardDoor(p);
        /// <summary>In between the two rooms, where it would hit them.</summary>
        protected virtual bool InWay(Vector2 p) => p.x > Floor.RightWall - Floor.Body + Leans && p.x < Floor.YardLeft + Floor.Body - Leans;

        public void Step(Guest[] all, float dt)
        {
            float next = Mathf.MoveTowards(Slid, Open ? 1f : 0f, dt / (Open ? Opening : Shutting));
            if (next == Slid) return;
            if (next < Slid) foreach (var g in all) if (g.Here && InWay(g.At)) return; // until they're through
            Opens = next > Slid;
            Slid = next;
        }

        /// <summary>Where a step from one place to another ends: in front of the glass, if it's in the way.</summary>
        public virtual Vector2 Stops(Vector2 from, Vector2 to)
        {
            if (Slid >= Wide || InWay(from)) return to;
            to.x = Floor.InYard(from) ? Mathf.Max(to.x, Mathf.Min(from.x, Floor.YardLeft + Floor.Body)) : Mathf.Min(to.x, Mathf.Max(from.x, Floor.RightWall - Floor.Body));
            return to;
        }

        /// <summary>In somebody else's house, or back in our own: shut, until we hear otherwise.</summary>
        public void Forget() { for (int p = 0; p < of.Length; p++) of[p] = default; }

        /// <summary>Someone has gone, but the door stays as it is: from now on it's how Player 1 has it.</summary>
        public void Leave(int p) { of[0] = Now; if (p != 0) of[p] = default; }

        /// <summary>A player's own word in two numbers for the other machine.</summary>
        public void Tell(int p, out float touch, out float open) { touch = of[p].Touch; open = of[p].Open ? 1f : 0f; }
        public void Hear(int p, float touch, float open) => of[p] = new Word { Touch = (int)Mathf.Clamp(touch, 0f, Most), Open = open > 0.5f };
    }

    /// <summary>
    /// The door to the basement, in the kitchen's near wall. It works the same way, but it isn't glass: it swings in over the landing, as far as the wall there, and whoever stands in its way
    /// steps down onto the stairs.
    /// </summary>
    public sealed class CellarDoor : Slider
    {
        /// <summary>What it turns on, how long it is, and how far it opens in degrees. It's 4 cm thick, on the far side of its hinge: shut, it's level with the kitchen's side of the wall.</summary>
        public static readonly Vector2 Hinge = new Vector2(Floor.CellarDoorRight - 0.004f, -Floor.Deep - 0.040f);
        public const float Leaf = Floor.CellarDoorRight - Floor.CellarDoorLeft - 0.032f, Most = 86f;
        const float Gap = 0.23f, Lean = 0.05f;

        /// <summary>How far it's open, in degrees.</summary>
        public float Turned => Most * Q.Ease(Slid);

        protected override bool Past(Vector2 p) => Floor.Below(p);
        protected override float From(Vector2 p) => Floor.InCellar(p) ? 99f : new Vector2(Mathf.Max(0f, Mathf.Abs(p.x - Floor.CellarDoor) - 0.25f), p.y - Floor.CellarLine).magnitude;
        static bool Before(Vector2 p) => p.x > Floor.CellarDoorLeft - 0.1f && p.x < Floor.StairsRight && p.y > Floor.StairsNear; // and not in the bedroom behind it
        static bool Swings(Vector2 p) => Floor.OnStairs(p) && (p - Hinge).magnitude < Leaf + Gap;
        protected override bool InWay(Vector2 p) => Before(p) && p.y > Floor.StairsFar - Floor.Body + Lean && p.y < -Floor.Deep + Floor.Body - Lean || Swings(p) && !Open;

        public override Vector2 Stops(Vector2 from, Vector2 to)
        {
            if (Slid >= 0.6f || !Before(from) || Floor.InCellar(from) || from.y > -1.5f || from.y > Floor.StairsFar - Floor.Body + Lean && from.y < -Floor.Deep + Floor.Body - Lean) return to;
            to.y = Floor.Below(from) ? Mathf.Min(to.y, Mathf.Max(from.y, Floor.StairsFar - Floor.Body)) : Mathf.Max(to.y, Mathf.Min(from.y, -Floor.Deep + Floor.Body));
            return to;
        }

        /// <summary>Out of its way while it opens: down the stairs, a step at a time.</summary>
        public Vector2 Aside(Vector2 p, float dt)
        {
            if (!Open || Slid >= 1f || !Swings(p) || p.y > Floor.StairsFar - Floor.Body + Lean) return p;
            return Floor.Clear(p + new Vector2(-Mathf.Min(2.4f * dt, Leaf + Gap + 0.01f), 0f));
        }
    }
}
