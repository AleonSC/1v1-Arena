using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// Something giant that hides behind the bathroom's door (Art/Den/egg.py). It leans out round that, slowly, at whoever stares in there for too long. As soon as
    /// they look away or take a step it's gone again, and pulls the door shut after it. That stays shut until they've been somewhere else for a while.
    /// Who stares is whoever looks at the screen: through their guest's own eyes, or with the camera turned that way. Nobody else in the house gets to see it.
    /// </summary>
    public sealed class Peeker
    {
        /// <summary>Seconds of staring until it can't help itself, how long it takes to come out and to get away, and how long it stays at most.</summary>
        public const float Patience = 9f, Creeps = 2.6f, Ducks = 0.28f, Stays = 9f;
        /// <summary>How long the door takes to fall shut, how long they have to be out of the hallway until it's opened again, and how long that takes.</summary>
        public const float Slams = 0.24f, Waits = 20f, Airs = 1.5f;
        /// <summary>How high it is, half as wide, how far up that is, in parts of its height, and where it would have a face. egg.py has the first three too.</summary>
        public const float High = 1.35f, Wide = 0.43f, Middle = 0.43f, Face = 0.88f;
        /// <summary>How much of it wants to be seen past the door, at that height, and what's the least that's worth coming out for.</summary>
        const float Shows = 0.47f, Least = 0.20f;
        const float Step0 = 0.25f; // how far they can lean before it takes that for a step

        /// <summary>The end of the door, which it looks round, and the edge of the doorway across from that.</summary>
        public static readonly Vector2 Tip = new Vector2(Floor.BathLeft + Mathf.Sin(Floor.BathTurn * Mathf.Deg2Rad) * Leaf, Floor.BathWayFar - Mathf.Cos(Floor.BathTurn * Mathf.Deg2Rad) * Leaf);
        static readonly Vector2 jamb = new Vector2(Floor.HallRight, Floor.BathWayNear), inner = new Vector2(Floor.BathLeft, Floor.BathWayNear);
        const float Leaf = Floor.BathWayFar - Floor.BathWayNear;

        float stared, held, reach, away;
        bool peeks, shuts;
        Vector3 from;

        /// <summary>How far out it is, 0 to 1: 0 is out of sight, 1 as far as there's room for it.</summary>
        public float Out { get; private set; }
        /// <summary>There's something to be seen of it.</summary>
        public bool Here => Out > 0f;
        /// <summary>How far the door is shut, 0 to 1: 0 is ajar, as it always was.</summary>
        public float Shut { get; private set; }
        /// <summary>It fell shut in this very frame.</summary>
        public bool Slammed { get; private set; }

        /// <summary>Where its lowest point is when it's that far out, and how far it leans towards the gap, in degrees.</summary>
        public static Vector3 At(float way) => new Vector3(Mathf.Lerp(0.08f, 0.14f, way), 0.44f * way, Mathf.Lerp(-5.31f, -5.66f, way));
        public static float Lean(float way) => 38f * way;
        /// <summary>The middle of it, so far up.</summary>
        public static Vector3 Up(float way, float high)
        {
            float a = Lean(way) * Mathf.Deg2Rad;
            return At(way) + new Vector3(0f, Mathf.Cos(a), -Mathf.Sin(a)) * high;
        }
        /// <summary>How far its shell is from the middle, so far up.</summary>
        public static float Round(float high)
        {
            float t = high / High - Middle;
            t /= t < 0f ? Middle : 1f - Middle;
            return Wide * Mathf.Sqrt(Mathf.Max(0f, 1f - t * t));
        }

        /// <summary>How much of it, so far up, somebody with their eyes there sees past the end of the door, in metres. Less than nothing: it's behind that.</summary>
        public static float Seen(Vector3 eye, float way, float high)
        {
            Vector2 e = new Vector2(eye.x, eye.z), to = (Tip - e).normalized;
            Vector3 mid = Up(way, high);
            return Round(high) - Vector2.Dot(new Vector2(mid.x, mid.z) - e, new Vector2(-to.y, to.x));
        }

        /// <summary>How wide the gap is between the door and the doorway, as they see it. Less than nothing: they don't see in at all.</summary>
        public static float Gap(Vector3 eye) => Tip.y - Low(eye);
        static float Low(Vector3 eye) => Mathf.Max(Past(new Vector2(eye.x, eye.z), jamb, Tip.x), Past(new Vector2(eye.x, eye.z), inner, Tip.x));
        static float Past(Vector2 eye, Vector2 edge, float x) => eye.y + (edge.y - eye.y) / (edge.x - eye.x) * (x - eye.x);

        /// <summary>They're in the hallway, where they see into the bathroom well enough for it to show itself.</summary>
        static bool Sees(Vector3 eye, out float low)
        {
            Vector2 e = new Vector2(eye.x, eye.z);
            low = 0f;
            if (e.x < Floor.HallLeft || e.x > Floor.HallRight - 0.05f || e.y > -Floor.Deep || e.y < Floor.HallEnd) return false;
            low = Low(eye);
            return Tip.y - low > 0.15f && Seen(eye, 1f, Face) >= Least;
        }

        /// <summary>What's in the middle of their view is in there, seen through the gap.</summary>
        public static bool Stares(Vector3 eye, Vector3 way)
        {
            if (way.x < 0.05f || !Sees(eye, out float low)) return false;
            Vector3 at = eye + way * ((Tip.x - eye.x) / way.x);
            return at.z > low - 0.06f && at.z < Tip.y + 0.10f && at.y > 0f && at.y < Floor.BedWayTall;
        }

        /// <summary>One frame. eye: where the room is seen from. way: where to.</summary>
        public void Step(Vector3 eye, Vector3 way, float dt)
        {
            Slammed = false;
            if (!Floor.InHall(new Vector2(eye.x, eye.z)))
            {
                // They're somewhere else, or only their picture is. Whatever it was up to, it's done with that.
                if (peeks || shuts) { Shut = 1f; Slammed = true; }
                stared = held = Out = 0f; peeks = shuts = false;
                away += dt;
                if (away > Waits) Shut = Mathf.MoveTowards(Shut, 0f, dt / Airs);
                return;
            }
            away = 0f;
            if (peeks)
            {
                held += dt;
                Vector3 face = Up(reach, Face) - eye;
                if (held > Stays || (eye - from).magnitude > Step0 || Vector3.Angle(face, way) > 34f) { peeks = false; shuts = true; }
            }
            else if (!Here && Shut <= 0f)
            {
                stared = Stares(eye, way) ? stared + dt : Mathf.Max(0f, stared - dt * 3f); // a glance aside is forgiven
                if (stared >= Patience) { peeks = true; stared = held = 0f; from = eye; }
            }
            if (peeks)
            {
                // As far as it takes from where they are, so it's never all there.
                float least = 0f, most = 1f;
                for (int i = 0; i < 12; i++) { float mid = (least + most) / 2f; if (Seen(eye, mid, Face) < Shows) least = mid; else most = mid; }
                reach = most;
            }
            Out = Mathf.MoveTowards(Out, peeks ? 1f : 0f, dt / (peeks ? Creeps : Ducks));
            if (!shuts || Out > 0.4f) return;
            Shut = Mathf.MoveTowards(Shut, 1f, dt / Slams);
            if (Shut < 1f) return;
            shuts = false; Slammed = true;
        }

        /// <summary>Where it is on its way by now, for At, Lean and Up.</summary>
        public float Way => Q.Ease(Out) * reach;
    }
}
