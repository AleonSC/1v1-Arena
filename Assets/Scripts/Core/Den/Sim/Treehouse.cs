using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// The cabin in the yard's tree, with a porch towards the house and stairs round the trunk. You walk up there by yourself: nothing has to be pressed. Nothing but the trunk and the lower half
    /// of the stairs stands on the lawn, so you walk about right below it. The floor plan is flat, so the cabin and its stairs lie Over metres further away on it than they really are: see Real.
    /// What it's made of is Art/Den/treehouse.py, by way of layout.json.
    /// </summary>
    public static class Treehouse
    {
        /// <summary>How far away it lies on the plan, and how high its floor is.</summary>
        public const float Over = 20f, Up = 2.24f;
        /// <summary>The trunk, where it stands.</summary>
        public const float X = 10.35f, Z = 2.95f;
        /// <summary>The cabin's walls, and its door in the left one. How high the walls are, and the ridge.</summary>
        public const float Left = X - 1.02f, Right = X + 1.10f, Near = Z - 2.62f, Far = Z - 0.48f, DoorNear = Z - 1.32f, DoorFar = Z - 0.68f, Eave = 1.38f, Ridge = 2.42f;
        /// <summary>The porch in front of it, up to its rail.</summary>
        public const float PorchLeft = X - 1.98f, PorchNear = Z - 2.68f, PorchFar = Z + 0.45f;
        /// <summary>The stairs go round the trunk: from there on (in degrees, see Angle) and how far round, how many steps there are below the porch, and how far out they reach.</summary>
        public const float First = 60f, Round = 195f, Out = 0.98f, Last = First + Round;
        public const int Steps = 10;
        const float Post = 0.03f, Rail = Out - 0.03f, Bark = 0.29f;
        /// <summary>From here on you walk below the stairs.</summary>
        const float Under = 205f;

        /// <summary>What you walk round up there. Where it really is, without Over.</summary>
        public static readonly Placed[] Things =
        {
            Put("Door", 9.66f, 2.37f, 0.31f, 0.05f), Put("Table", 10.08f, 1.22f, 0.24f, 0.24f, true), Put("Stove", 11.07f, 0.75f, 0.27f, 0.27f, true), Put("Bench", 11.17f, 1.80f, 0.28f, 0.61f),
            Put("Shelves", 10.51f, 2.38f, 0.46f, 0.09f), Put("Telescope", 8.66f, 0.56f, 0.18f, 0.18f, true),
        };
        static Placed Put(string name, float x, float z, float halfX, float halfZ, bool round = false) => new Placed { Name = name, At = new Vector2(x, z + Over), Half = new Vector2(halfX, halfZ), Round = round };

        /// <summary>Up there, or on the stairs: on the plan.</summary>
        public static bool In(Vector2 p) => p.y > Over / 2f;
        /// <summary>On the porch or in the cabin: past the last of the stairs.</summary>
        public static bool Aloft(Vector2 p) => In(p) && High(p) > Up - 0.02f;
        /// <summary>From where it is to where the plan has it.</summary>
        public static Vector2 OnPlan(float x, float z) => new Vector2(x, z + Over);
        static Vector2 Real(Vector2 p) => In(p) ? new Vector2(p.x, p.y - Over) : p;

        /// <summary>Round the trunk, as the stairs go up: 0 is straight towards the near fence, 90 towards the right one. 0 to 360.</summary>
        public static float Angle(Vector2 real) => Mathf.Repeat(Mathf.Atan2(real.x - X, Z - real.y) * Mathf.Rad2Deg, 360f);
        /// <summary>A place on the stairs, really.</summary>
        static Vector2 At(float angle, float far) => new Vector2(X + Mathf.Sin(angle * Mathf.Deg2Rad) * far, Z - Mathf.Cos(angle * Mathf.Deg2Rad) * far);
        static float From(Vector2 real) => (real - new Vector2(X, Z)).magnitude;
        /// <summary>At the foot of the stairs, where the lawn is right next to them.</summary>
        static bool Foot(Vector2 real) => real.y > Far && From(real) < Out + 0.2f && Angle(real) < 130f;

        /// <summary>Where you step onto the stairs: in the yard.</summary>
        public static readonly Vector2 Below = At(35f, 0.62f);
        /// <summary>In front of its door, on the plan.</summary>
        public static readonly Vector2 Porch = OnPlan(8.90f, (DoorNear + DoorFar) / 2f);

        /// <summary>How high the floor is there: up the stairs it goes from one step to the next the way feet do.</summary>
        public static float High(Vector2 p)
        {
            bool up = In(p);
            p = Real(p);
            if (up && (p.x < Left + 0.03f || p.y < Far)) return Up;
            float a = Angle(p);
            if (!up && (a < First - 25f || a > First + 5f || From(p) > Out || From(p) < Bark)) return 0f;
            float k = (a - First) / (Round / Steps) + 0.5f, n = Mathf.Floor(k), t = Mathf.Clamp01((k - n - 0.15f) / 0.7f);
            return Up / (Steps + 1) * Mathf.Clamp(n + t * t * (3f - 2f * t), 0f, Steps + 1);
        }

        /// <summary>Where a step from one place to another ends on the plan: over the edge of the lowest step it goes on up the stairs, or the other way round.</summary>
        public static Vector2 Crossed(Vector2 from, Vector2 to)
        {
            Vector2 a = Real(from), b = Real(to);
            if (In(from)) { if (Foot(a) && Foot(b) && Angle(b) < First) to.y -= Over; }
            else if (Foot(b) && Angle(b) >= First && From(b) > Bark && (Angle(a) < First || Angle(a) > 300f) && From(b) < Rail) to.y += Over;
            return to;
        }

        /// <summary>A place, as whoever stands at the other one would get there in a straight line, which there is only right at the foot of the stairs: see Floor.From.</summary>
        public static Vector2 From(Vector2 at, Vector2 to)
        {
            if (In(at) && !In(to) && Foot(Real(at)) && (to - Below).magnitude < 0.6f) to.y += Over;
            else if (!In(at) && In(to) && Foot(Real(to)) && (at - Below).magnitude < 0.6f) to.y -= Over;
            return to;
        }

        /// <summary>The nearest place up there where you can stand.</summary>
        public static Vector2 Inside(Vector2 p, float body)
        {
            p.y -= Over;
            Vector2 Within(float x0, float x1, float z0, float z1) => new Vector2(Mathf.Clamp(p.x, x0 + body, x1 - body), Mathf.Clamp(p.y, z0 + body, z1 - body));
            float a = Angle(p);
            Vector2 best = At(Mathf.Clamp(a > 300f ? a - 360f : a, First - 25f, Last + 5f), Mathf.Clamp(From(p), Bark + body, Rail - body));
            void Or(Vector2 q) { if ((q - p).sqrMagnitude < (best - p).sqrMagnitude) best = q; }
            Or(Within(PorchLeft + 0.07f, Left - 0.02f, PorchNear + 0.07f, PorchFar - 0.07f));
            Or(Within(Left + 0.05f, Right - 0.05f, Near + 0.05f, Far - 0.05f));
            Or(Within(Left - 0.6f, Left + 0.6f, DoorNear, DoorFar));
            Or(Within(PorchLeft + 0.4f, X - Bark, Far + 0.06f, PorchFar - 0.07f)); // from the last step out onto the porch
            best.y += Over;
            return best;
        }

        /// <summary>In the yard: out of the lower half of the stairs. You only get onto them at the first one.</summary>
        public static Vector2 Beside(Vector2 p, float body)
        {
            float far = From(p), a = Angle(p), need = Out + body;
            if (far > need + 0.05f) return p;
            if (a >= First && a <= Under) return far < need ? At(a, need) : p;
            Vector2 Off(Vector2 q, Vector2 from, float least) { Vector2 away = q - from; float d = away.magnitude; return d < least && d > 1e-4f ? from + away / d * least : q; }
            if (a < First) return Off(p, At(First, Out - Post), Post + body);
            if (a > Under + 90f) return p;
            float along = far * Mathf.Cos((a - Under) * Mathf.Deg2Rad);
            return Off(p, At(Under, Mathf.Min(along, Out)), body);
        }

        /// <summary>Corners to turn at, for Floor.Way: in the yard round the foot of the stairs, up them, and round the table in the cabin.</summary>
        public static readonly Vector2[] Corners =
        {
            Below, At(60f, 1.42f), At(98f, 1.42f), At(136f, 1.46f), At(174f, 1.46f), At(214f, 1.42f), At(250f, 0.80f), At(300f, 0.80f),
            Aloft(82f), Aloft(130f), Aloft(178f), Aloft(226f), OnPlan(9.55f, 2.97f), OnPlan(8.90f, 2.97f), Porch, OnPlan(8.96f, 1.00f),
            OnPlan(9.72f, 1.88f), OnPlan(10.60f, 1.88f), OnPlan(10.60f, 0.80f), OnPlan(10.05f, 0.72f), OnPlan(9.62f, 0.78f), OnPlan(9.62f, 1.60f),
        };
        static Vector2 Aloft(float angle) { var p = At(angle, 0.64f); return OnPlan(p.x, p.y); }

        // ------------------------------------------------------------------ where it's seen from

        /// <summary>
        /// The cabin without its roof and the walls that would be in the way, and whoever is on the stairs: below the porch's floor as long as they are, and then over it.
        /// who: where they really are. yaw and rise: how far it's been turned, and how much higher.
        /// </summary>
        public static void Seen(float aspect, Vector3 who, float yaw, float rise, out Vector3 at, out Vector3 look, out float fov)
        {
            bool low = who.y < 1.05f;
            Vector3 mid = new Vector3(Mathf.Lerp((PorchLeft + Right) / 2f, who.x, 0.2f), low ? 1.15f : Up + 0.52f, low ? 2.6f : Mathf.Lerp(1.45f, who.z, 0.15f));
            float back = low ? 4.1f : 4.35f, a = yaw * Mathf.Deg2Rad;
            at = mid + new Vector3(-Mathf.Sin(a) * back, (low ? 0.05f : 1.68f) + rise, -Mathf.Cos(a) * back);
            at.y = Mathf.Clamp(at.y, low ? 0.6f : Up + 1.0f, Up + 2.9f);
            at.x = Mathf.Max(at.x, Floor.YardLeft + 0.3f);
            if (low) { at.x = Mathf.Min(at.x, Floor.YardRight - 0.3f); at.z = Mathf.Min(at.z, Floor.YardFar - 0.3f); } // never on the other side of a fence, and in front of the shed
            look = mid;
            fov = Mathf.Clamp(2f * Mathf.Atan((low ? 0.62f : 0.455f) / aspect) * Mathf.Rad2Deg, low ? 33f : 24f, low ? 60f : 52f);
        }

        /// <summary>It's what they get to see: on the stairs from a little way up, and until they're nearly down again. was: it is already.</summary>
        public static bool Shows(Vector2 p, bool was)
        {
            bool up = In(p);
            p = Real(p);
            return !Foot(p) ? up : Angle(p) > First + (was ? -14f : 10f) && From(p) < Out;
        }

        /// <summary>A camera in the yard that would be in the cabin's floor goes under it.</summary>
        public static Vector3 Duck(Vector3 eye)
        {
            float off = new Vector2(Mathf.Max(0f, PorchLeft - eye.x), Mathf.Max(0f, PorchNear - eye.z, eye.z - PorchFar)).magnitude;
            eye.y = Mathf.Min(eye.y, 1.72f + 1.4f * off);
            return eye;
        }

        /// <summary>Which of the walls is missing for a camera there. side: 0 the near one, 1 the far one, 2 the left one with the door, 3 the right one. stairs: whoever it's about is on those, behind the far one.</summary>
        public static bool Open(int side, Vector3 eye, bool stairs) => side == 0 ? eye.z < Near - 0.2f : side == 1 ? stairs || eye.z > Far + 0.2f : side == 2 ? eye.x < Left - 0.2f : eye.x > Right + 0.2f;

        /// <summary>Where a click lands up there, or on its stairs: on the plan. aloft: the camera looks into the cabin. From anywhere else its roof is in between, and a click on any of it leads to its door.</summary>
        public static bool Clicked(Vector3 eye, Vector3 way, bool aloft, out Vector2 floor)
        {
            floor = default;
            for (float far = 0f; far < 20f; far += 0.04f)
            {
                Vector3 p = eye + way.normalized * far;
                if (p.y < 0f) return false;
                var real = new Vector2(p.x, p.z);
                bool deck = real.x > PorchLeft && real.x < Left && real.y > PorchNear && real.y < PorchFar || real.x >= Left && real.x < Right && real.y > Near && real.y < Far;
                if (deck)
                {
                    if (!aloft && p.y > Up - 0.1f && p.y < Up + (real.x < Left ? 1f : Eave + 0.6f)) { floor = Porch; return true; }
                    if (aloft && p.y < Up && p.y > Up - 0.3f) { floor = OnPlan(p.x, p.z); return true; }
                    continue;
                }
                float a = Angle(real), r = From(real);
                if (r > Bark && r < Out && a >= First && a < Last + 40f && p.y < High(OnPlan(p.x, p.z)) + 0.02f && p.y > High(OnPlan(p.x, p.z)) - 0.25f) { floor = aloft ? OnPlan(p.x, p.z) : Porch; return true; }
            }
            return false;
        }
    }
}
