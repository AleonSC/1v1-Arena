using System.Collections.Generic;
using Pursuit.Sim;
using UnityEngine;

namespace Pursuit
{
    /// <summary>
    /// The way to go, for one of the two: the robber to the nearest bag and then the nearest way out, the cop to where the robber
    /// was last seen. It runs along the street as arrows, which only their own camera sees, and on their map.
    /// </summary>
    public sealed class GetawayGuide
    {
        const float Step = 3f, Reach = 84f;

        /// <summary>From the car to the target, every few metres. Empty when they can find it without.</summary>
        public readonly List<Vector2> Path = new List<Vector2>();
        /// <summary>Which bag or way out it leads to, or -1.</summary>
        public int Which { get; private set; } = -1;

        readonly int car;
        readonly Sim.Route route = new Sim.Route(); // there is another Route outside
        readonly GetawayQuads arrows;
        readonly List<Vector2> raw = new List<Vector2>();
        float wait, shown;

        public GetawayGuide(int car, Transform root)
        {
            this.car = car;
            arrows = new GetawayQuads("Arrows", root, "Glow");
            arrows.Shown.gameObject.layer = GetawayNight.Ground;
        }

        public void Drop() => arrows.Drop();
        public void Seen(bool mine) => arrows.Shown.enabled = mine && arrows.Count > 0;

        public void Update(GetawayState s, float dt)
        {
            wait -= dt;
            if (wait <= 0f) { wait = 0.35f; Find(s); }
            else if (Path.Count > 1 && (Path[0] - s.Rides[car].At).sqrMagnitude > 4f) Trim(s.Rides[car].At);
            shown = Mathf.MoveTowards(shown, Path.Count > 3 && s.Outcome == Ending.None ? 1f : 0f, dt * 3f);
            Draw(s);
        }

        void Find(GetawayState s)
        {
            Path.Clear();
            Which = -1;
            var me = s.Rides[car];
            if (me.Wet > 0f) return;
            Vector2 going = me.Speed > 5f ? me.Going.normalized : Car.Nose(me.Yaw), to;
            int dot = -1;
            if (car == Rules.Cop)
            {
                Vector2 them = s.Seen ? s.Rides[Rules.Robber].At : s.LastSeen;
                if ((them - me.At).magnitude < (s.Seen ? 48f : 16f) || s.Seen && City.Clear(me.At, them)) return;
                route.Measure(me.At, going, true);
                dot = Streets.Nearest(them);
                to = them;
            }
            else
            {
                if (s.Loading >= 0) return;
                route.Measure(me.At, going, true);
                float least = float.MaxValue;
                var dots = s.Open ? Streets.ExitDots : Streets.SiteDots;
                for (int i = 0; i < dots.Length; i++)
                    if ((s.Open || !s.Has(i)) && route.Cost[dots[i]] < least) { least = route.Cost[dots[i]]; dot = dots[i]; Which = i; }
                if (dot < 0) return;
                to = s.Open ? City.Exits[Which].At : City.Sites[Which].At;
            }
            if (dot < 0 || !route.To(dot)) return;

            // The corners of the way, then a dot every few metres, then rounded off.
            raw.Clear();
            raw.Add(me.At);
            for (int i = route.Way.Count - 1; i >= 0; i--)
            {
                var d = Streets.Dots[route.Way[i]];
                if (raw.Count == 1 && (Vector2.Dot(d - me.At, going) < 0f || (d - me.At).sqrMagnitude < 25f) && i > 0) continue; // it's already past that one
                raw.Add(d);
            }
            raw.Add(to);
            for (int i = 0; i + 1 < raw.Count; i++)
            {
                Vector2 a = raw[i], b = raw[i + 1];
                int n = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / Step));
                for (int k = 0; k < n; k++) Path.Add(Vector2.Lerp(a, b, (float)k / n));
            }
            Path.Add(to);
            for (int turn = 0; turn < 3; turn++)
            {
                Vector2 last = Path[0];
                for (int i = 1; i + 1 < Path.Count; i++) { Vector2 here = Path[i]; Path[i] = (last + here * 2f + Path[i + 1]) / 4f; last = here; }
            }
        }

        /// <summary>Drops what the car has already come past.</summary>
        void Trim(Vector2 at)
        {
            int best = 0;
            for (int i = 1; i < Mathf.Min(Path.Count, 12); i++) if ((Path[i] - at).sqrMagnitude < (Path[best] - at).sqrMagnitude) best = i;
            if (best > 0) Path.RemoveRange(0, best);
        }

        void Draw(GetawayState s)
        {
            arrows.Clear();
            Color c = car == Rules.Cop ? new Color(0.30f, 0.62f, 1f) : s.Open ? new Color(0.25f, 1f, 0.45f) : new Color(1f, 0.72f, 0.18f);
            float along = 0f;
            Vector3 left = default, right = default;
            Color was = default;
            bool any = false;
            for (int i = 1; i < Path.Count && along < Reach && shown > 0f; i++)
            {
                Vector2 a = Path[i - 1], b = Path[i], way = b - a;
                float far = way.magnitude;
                if (far < 0.05f) continue;
                along += far;
                way /= far;
                var side = new Vector3(way.y, 0f, -way.x);
                bool ramp = City.Ground(b) != 0f;
                var mid = new Vector3(b.x, City.Kerb(b) + 0.05f, b.y) + side * (City.OnRoad(b) ? 1.9f : 0f);
                float k = Mathf.Clamp01((along - 7f) / 9f) * Mathf.Clamp01((Reach - along) / 26f) * shown * (ramp ? 0f : 0.62f);
                Vector3 l = mid - side * 1.05f, r = mid + side * 1.05f;
                var now = new Color(c.r, c.g, c.b, k);
                if (any && (k > 0.004f || was.a > 0.004f)) arrows.Between(left, right, l, r, was, now, 3f, (along - far) * 0.55f, along * 0.55f);
                left = l; right = r; was = now; any = true;
            }
            arrows.Done();
        }
    }
}
