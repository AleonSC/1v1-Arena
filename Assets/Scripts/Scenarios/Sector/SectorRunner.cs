using Sector.Sim;
using UnityEngine;

namespace Sector
{
    /// <summary>The rival, on the lane next to yours: a runner whose joints go by the song. All of it is one mesh that is put together anew for every picture.</summary>
    public sealed class SectorRunner
    {
        readonly Mesh mesh = new Mesh { name = "Rival", hideFlags = HideFlags.DontSave };
        readonly SectorShape s = new SectorShape();
        readonly SectorThing thing;
        readonly Color own, trim;
        float kneel, low, high, slump, aim, cheer, run;

        public SectorRunner(Transform world, Material solid, Material halo, Material wet, bool mine)
        {
            own = SectorLook.Of(mine); trim = mine ? SectorLook.Amber : SectorLook.Violet;
            mesh.MarkDynamic();
            thing = new SectorThing(world, "Rival", mesh, solid, halo, wet);
        }

        public void Destroy() => Object.Destroy(mesh);
        public Vector3 Chest { get; private set; }

        static Color32 P(Color c, float glow = 0f) => SectorShape.Paint(c, glow);
        static void Ease(ref float v, float to, float speed, float dt) => v += (to - v) * (1f - Mathf.Exp(-speed * dt));

        /// <param name="ground">Where the road is under their feet.</param>
        /// <param name="shot">Seconds since they last fired.</param>
        public void Draw(in Runner r, Vector3 ground, float heading, float up, float down, bool won, float shot, float beat, float now, float dt)
        {
            bool stand = r.Phase == Phase.Aim, load = r.Phase == Phase.Load || r.Phase == Phase.Shut;
            Ease(ref run, r.Going > 0.8f && !r.Down ? 1f : 0f, 10f, dt); Ease(ref kneel, load ? 1f : 0f, 8f, dt); Ease(ref slump, r.Down ? 1f : 0f, 12f, dt); Ease(ref aim, stand || shot < 0.25f ? 1f : 0f, 14f, dt); Ease(ref cheer, won ? 1f : 0f, 6f, dt);
            low = down; high = up;
            float a = r.Steps * 2f * Mathf.PI, stride = run * (1f - low) * (1f - high * 0.5f), shake = slump * Mathf.Sin(now * 71f) * 0.03f;

            s.Clear();
            Color32 leg = P(SectorLook.Cloth), leg2 = P(SectorLook.Cloth2), vest = P(Color.Lerp(own, SectorLook.Ink, 0.28f)), coat = P(SectorLook.Cloth), light = P(own, 1f), line = P(trim, 1f), boot = P(SectorLook.Dark), skin = P(SectorLook.Skin), black = P(SectorLook.Ink), hull = P(SectorLook.Hull2);

            float hipHigh = Mathf.Lerp(Mathf.Lerp(0.93f - 0.05f * stride + Mathf.Abs(Mathf.Sin(a)) * 0.08f * stride + cheer * Mathf.Abs(Mathf.Sin(beat * Mathf.PI)) * 0.28f, 0.52f, kneel), 0.36f, low);
            hipHigh = Mathf.Lerp(hipHigh, 0.6f, slump * 0.8f) + high * 0.12f;
            float lean = 0.06f + 0.24f * stride + 0.1f * high - low * 0.9f + slump * 0.55f - kneel * 0.02f;
            Vector3 hip = new Vector3(shake, hipHigh, 0f), spine = new Vector3(Mathf.Sin(a) * 0.05f * stride + shake, Mathf.Cos(lean), Mathf.Sin(lean)), chest = hip + spine * 0.44f, neck = hip + spine * 0.56f;
            Chest = ground + chest + new Vector3(0f, high * 0.95f, 0f);

            for (int e = -1; e < 2; e += 2)
            {
                float swing = Mathf.Sin(a + (e > 0 ? Mathf.PI : 0f)), lift = Mathf.Max(0f, Mathf.Cos(a + (e > 0 ? Mathf.PI : 0f)));
                Vector3 h = hip + new Vector3(e * 0.095f, -0.03f, 0f), foot = new Vector3(e * 0.12f, 0.07f, -0.02f);
                foot = Vector3.Lerp(foot, new Vector3(e * 0.09f, 0.07f + lift * 0.34f, swing * 0.52f), stride);
                foot = Vector3.Lerp(foot, new Vector3(e * 0.12f, e > 0 ? 0.07f : 0.09f, e > 0 ? 0.26f : -0.36f), kneel);
                foot = Vector3.Lerp(foot, new Vector3(e * 0.11f, 0.42f + e * 0.06f, 0.18f - e * 0.3f), high);
                foot = Vector3.Lerp(foot, new Vector3(e * 0.12f, 0.1f + (e > 0 ? 0.05f : 0f), e > 0 ? 0.75f : 0.32f), low);
                foot = Vector3.Lerp(foot, new Vector3(e * 0.2f, 0.07f, e > 0 ? 0.12f : -0.22f), slump);
                var knee = Bend(h, foot, 0.45f, 0.46f, new Vector3(e * 0.12f, 0.15f, 1f));
                s.Tube(e > 0 ? leg : leg2, 9, true, (h, 0.095f), (knee, 0.07f), (Vector3.Lerp(knee, foot, 0.85f), 0.052f));
                Vector3 shin = (foot - knee).normalized, front = Vector3.Cross(shin, Vector3.right).normalized; // towards their toes
                if (front.z < 0f) front = -front;
                s.Tube(light, 5, true, (Vector3.Lerp(knee, foot, 0.2f) - front * 0.05f, 0.014f), (Vector3.Lerp(knee, foot, 0.72f) - front * 0.045f, 0.014f));
                s.Tube(boot, 8, true, (foot - shin * 0.05f, 0.062f), (foot + front * 0.02f, 0.062f), (foot + front * 0.15f, 0.045f));
                s.Tube(light, 5, true, (foot + shin * 0.055f - front * 0.06f, 0.013f), (foot + shin * 0.05f + front * 0.14f, 0.013f));
            }

            Vector3 out0 = Vector3.right, back = Vector3.Cross(out0, spine).normalized; if (back.z > 0f) back = -back;
            s.Tube(coat, 12, true, (hip, 0.13f), (hip + spine * 0.2f, 0.135f), (chest, 0.175f), (neck, 0.085f));
            s.Tube(vest, 12, true, (hip + spine * 0.24f, 0.152f), (chest + spine * 0.01f, 0.186f)); // the vest
            s.Tube(line, 5, true, (hip + spine * 0.02f + back * 0.135f, 0.012f), (chest + spine * 0.06f + back * 0.185f, 0.012f));
            s.Tube(P(SectorLook.Dark2), 8, true, (hip + spine * 0.14f + back * 0.15f, 0.075f), (hip + spine * 0.36f + back * 0.19f, 0.075f)); // what powers the gun
            for (int k = 0; k < 3; k++) s.Tube(P(own, 1f), 5, true, (hip + spine * (0.17f + k * 0.075f) + back * 0.232f - out0 * 0.045f, 0.011f), (hip + spine * (0.17f + k * 0.075f) + back * 0.232f + out0 * 0.045f, 0.011f));
            // A scarf that flies behind
            for (int e = 0; e < 2; e++)
            {
                Vector3 p = neck + back * 0.09f + out0 * (e * 0.07f - 0.02f), q = p;
                var part = new (Vector3, float)[5];
                for (int k = 0; k < 5; k++) { part[k] = (q, 0.03f * (1f - k * 0.13f)); q += new Vector3(Mathf.Sin(now * 7f - k * 1.1f + e) * 0.05f, -0.09f * (1f - run) + Mathf.Sin(now * 8f - k * 1.3f + e * 2f) * 0.035f, -0.13f * (0.25f + run)); }
                s.Tube(P(Color.Lerp(own, SectorLook.Ink, 0.12f), 0.35f), 5, true, part);
            }

            Vector3 head = neck + spine * 0.135f + new Vector3(0f, 0f, slump * 0.06f);
            s.Tube(skin, 8, true, (neck, 0.052f), (head, 0.055f)); s.Tube(skin, 10, true, (head - spine * 0.015f, 0.092f), (head + spine * 0.03f, 0.096f));
            s.Tube(P(SectorLook.Cloth2), 10, true, (head + spine * 0.025f - Vector3.forward * 0.02f, 0.108f), (head + spine * 0.09f - Vector3.forward * 0.015f, 0.085f), (head + spine * 0.15f + Vector3.forward * 0.05f, 0.04f)); // hair
            for (int e = -1; e < 2; e += 2) { s.Tube(light, 6, true, (head + out0 * e * 0.1f, 0.03f), (head + out0 * e * 0.118f, 0.03f)); s.Tube(light, 5, true, (head + out0 * e * 0.1f + spine * 0.01f, 0.013f), (head + out0 * e * 0.05f + Vector3.forward * 0.1f + spine * 0.015f, 0.016f)); }

            // Arms, and the gun in both hands
            float kick = Mathf.Exp(-shot * 14f);
            Vector3 carry = Vector3.Lerp(new Vector3(0.03f, chest.y - 0.13f + Mathf.Abs(Mathf.Cos(a)) * 0.03f * stride, chest.z + 0.27f), new Vector3(0.1f, neck.y + 0.03f + kick * 0.03f, chest.z + 0.24f - kick * 0.06f), aim), point = Vector3.Lerp(new Vector3(-0.55f, 0.3f + Mathf.Sin(a) * 0.06f * stride, 0.75f), new Vector3(-0.12f, 0.02f + kick * 0.16f, 1f), aim).normalized;
            carry = Vector3.Lerp(carry, new Vector3(0.05f, 0.62f, 0.42f), kneel); point = Vector3.Lerp(point, new Vector3(-0.75f, 0.5f, 0.5f), kneel).normalized;
            carry = Vector3.Lerp(carry, new Vector3(0.24f, 0.42f, 0.28f), slump); point = Vector3.Lerp(point, new Vector3(-0.2f, -0.6f, 0.7f), slump).normalized;
            carry = Vector3.Lerp(carry, neck + new Vector3(0.3f, 0.46f, 0f), cheer); point = Vector3.Lerp(point, new Vector3(0.1f, 1f, 0.1f), cheer).normalized;
            Vector3 left = Vector3.Lerp(carry + point * 0.3f, neck + new Vector3(-0.32f, 0.45f, 0f), cheer);
            for (int e = -1; e < 2; e += 2)
            {
                Vector3 shoulder = neck - spine * 0.075f + out0 * e * 0.175f, hand = e > 0 ? carry - point * 0.04f : left, elbow = Bend(shoulder, hand, 0.29f, 0.28f, new Vector3(e * 0.8f, -0.7f, -0.35f));
                s.Tube(coat, 8, true, (shoulder, 0.068f), (elbow, 0.052f), (Vector3.Lerp(elbow, hand, 0.82f), 0.042f));
                s.Tube(light, 7, true, (Vector3.Lerp(elbow, hand, 0.7f), 0.047f), (Vector3.Lerp(elbow, hand, 0.76f), 0.047f));
                s.Tube(e > 0 ? skin : P(SectorLook.Steel), 7, true, (Vector3.Lerp(elbow, hand, 0.9f), 0.036f), (hand, 0.042f));
            }
            Vector3 over = Vector3.Cross(Vector3.Cross(point, Vector3.up).normalized, point) * -1f; if (over.y < 0f) over = -over;
            s.Tube(hull, 7, true, (carry - point * 0.24f + over * 0.02f, 0.04f), (carry + point * 0.16f + over * 0.02f, 0.05f), (carry + point * 0.62f + over * 0.025f, 0.028f));
            s.Tube(P(own, 1f), 6, true, (carry + point * 0.2f + over * 0.066f, 0.014f), (carry + point * 0.74f + over * 0.03f, 0.014f));
            s.Tube(black, 8, true, (carry + point * 0.06f - over * 0.03f, 0.062f), (carry + point * 0.15f - over * 0.03f, 0.062f));
            s.Into(mesh, true);

            thing.At.localPosition = ground + new Vector3(0f, high * 0.95f, 0f);
            thing.At.localRotation = Quaternion.Euler(0f, Mathf.Atan(heading) * Mathf.Rad2Deg, 0f);
            var glow = slump > 0.1f ? SectorLook.White : own; glow.a = slump * (Mathf.Sin(now * 47f) > 0f ? 0.9f : 0.2f);
            thing.Set(ground.y, glow);
        }

        /// <summary>The joint between two places that has these two lengths to them, and goes that way.</summary>
        static Vector3 Bend(Vector3 a, Vector3 b, float first, float second, Vector3 way)
        {
            var v = b - a;
            float d = Mathf.Clamp(v.magnitude, 0.02f, first + second - 0.002f), x = (d * d + first * first - second * second) / (2f * d), h = Mathf.Sqrt(Mathf.Max(0f, first * first - x * x));
            var u = v.normalized;
            return a + u * x + (way - u * Vector3.Dot(way, u)).normalized * h;
        }
    }
}
