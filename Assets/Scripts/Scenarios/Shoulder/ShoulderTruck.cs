using Shoulder.Sim;
using UnityEngine;

namespace Shoulder
{
    /// <summary>The truck: its cab with everything that turns, opens and breaks, the trailer, and the EMP's remote on the dashboard.</summary>
    public sealed class ShoulderTruck
    {
        static readonly int emp = Shader.PropertyToID("_Emp"), holes = Shader.PropertyToID("_Holes"), used = Shader.PropertyToID("_Used");
        static readonly Vector3 dial = new Vector3(0f, 0.34f, -0.94f);
        static readonly Vector3[] dials = { new Vector3(-0.68f, 2.125f, 0.990f), new Vector3(-0.42f, 2.125f, 0.990f), new Vector3(-0.55f, 2.17f, 0.990f) };

        readonly Material screen, glass, mirror;
        readonly Transform wheel, hatch, charge, charm, nodder;
        readonly Transform[] tyres = new Transform[10], needles = new Transform[3], doors = new Transform[2], arms = new Transform[3];
        readonly MeshRenderer[] panes = new MeshRenderer[3], shards = new MeshRenderer[3];
        readonly Vector4[] stars = new Vector4[6];
        readonly float[] ajar = new float[2];
        readonly bool[] smashed = new bool[4];
        readonly bool[] exits = new bool[2];
        int star;
        float lift, revs, roll, wasFast;
        Vector2 swing, swings, nod, nods;

        public readonly Transform Root;
        public readonly MeshRenderer[] Mirrors = new MeshRenderer[2];
        /// <summary>How far the steering wheel is turned, in degrees.</summary>
        public float Steer { get; private set; }

        public ShoulderTruck(Transform parent, Material world)
        {
            Root = new GameObject("Truck").transform;
            Root.SetParent(parent, false);
            MeshRenderer Part(string name, Material m, Transform under = null) => ShoulderLook.Put(under ?? Root, name, ShoulderLook.Piece(name).Mesh, m, m == world);
            screen = ShoulderLook.Paint("ShoulderScreen"); glass = ShoulderLook.Paint("ShoulderGlass"); mirror = ShoulderLook.Paint("ShoulderMirror");
            Part("cab", world); Part("trailer", world); Part("seat", world); Part("screen", screen);
            Mirrors[0] = Part("mirrorL", mirror); Mirrors[1] = Part("mirrorR", mirror);
            wheel = Part("wheel", world).transform; wheel.localPosition = ShoulderPose.Wheel;
            hatch = new GameObject("Hatch hinge").transform; hatch.SetParent(Root, false); hatch.localPosition = new Vector3(0f, 3.27f, -0.17f);
            Part("hatch", world, hatch).transform.localPosition = new Vector3(0f, 0f, 0.45f);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1.1f : 1.1f;
                doors[i] = new GameObject("Door hinge").transform; doors[i].SetParent(Root, false); doors[i].localPosition = new Vector3(s, 0f, 1.36f);
                foreach (string n in new[] { i == 0 ? "doorL" : "doorR", i == 0 ? "paneL" : "paneR", i == 0 ? "shardL" : "shardR" })
                {
                    var r = Part(n, n[0] == 'd' ? world : glass, doors[i]);
                    r.transform.localPosition = new Vector3(-s, 0f, -1.36f);
                    if (n[0] == 'p') panes[i] = r; else if (n[0] == 's') shards[i] = r;
                }
            }
            panes[2] = Part("shield", glass); shards[2] = Part("shardW", glass);
            for (int i = 0; i < 3; i++) { needles[i] = Part("needle", world).transform; needles[i].localPosition = dials[i] + dial * 0.016f; if (i == 2) needles[i].localScale = Vector3.one * 0.5f; }
            var spots = new[] { new Vector3(1.0f, 0.28f, 2.77f), new Vector3(0.92f, 0.42f, -2.1f), new Vector3(0.92f, 0.42f, -3.25f), new Vector3(0.98f, 0.5f, -11.4f), new Vector3(0.98f, 0.5f, -12.6f) };
            for (int i = 0; i < 10; i++)
            {
                float s = i % 2 == 0 ? -1f : 1f; var p = spots[i / 2];
                tyres[i] = Part("tyre", world).transform; tyres[i].localPosition = new Vector3(s * p.x, 0.52f, p.z); tyres[i].localScale = new Vector3(s * p.y / 0.42f, 1f, 1f);
            }
            // What the driver has lying next to them
            string[] things = { "shotgun", "pistol", "bat" };
            Vector3[] lie = { new Vector3(0.42f, 1.93f, 0.02f), new Vector3(0.10f, 2.12f, 0.83f), new Vector3(0.66f, 1.92f, -0.02f) };
            Quaternion[] turned = { Quaternion.Euler(-8f, 14f, 80f), Quaternion.Euler(0f, -62f, 88f), Quaternion.Euler(-12f, 6f, 0f) };
            for (int i = 0; i < 3; i++) { arms[i] = Part(things[i], world).transform; arms[i].localPosition = lie[i]; arms[i].localRotation = turned[i]; }
            charm = Part("charm", world).transform; charm.localPosition = new Vector3(0.03f, 2.965f, 1.335f);
            nodder = Part("nodder", world).transform; nodder.localPosition = new Vector3(-0.925f, 2.190f, 1.377f);
            charge = Part("charge", world).transform; charge.localPosition = new Vector3(0.12f, 3.36f, 0.24f); charge.localRotation = Quaternion.Euler(0f, 24f, 0f);
        }

        public void Destroy() { Object.Destroy(screen); Object.Destroy(glass); Object.Destroy(mirror); }

        public void Reset() { for (int i = 0; i < 6; i++) stars[i] = Vector4.zero; ajar[0] = ajar[1] = lift = Steer = wasFast = 0f; swing = swings = nod = nods = Vector2.zero; exits[0] = exits[1] = false; for (int i = 0; i < 4; i++) smashed[i] = false; }

        /// <summary>A bullet went through a window that holds.</summary>
        public void Star(Vector3 at, float size) { stars[star++ % 6] = new Vector4(at.x, at.y, at.z, size); }
        public void Smash(int window) { if (window >= 0 && window < 4) smashed[window] = true; }
        /// <summary>Somebody gets out on that side.</summary>
        public void Exit(float x) => exits[x < 0f ? 0 : 1] = true;

        /// <summary>Whether the driver looks into the mirrors here.</summary>
        public bool Looks { set => mirror.SetFloat(used, value ? 1f : 0f); }

        /// <summary>What hangs from the roof and nods on the dashboard goes with every bend, bump and crash.</summary>
        void Dangle(float speed, float over, float dt, float clock)
        {
            float pull = dt > 0f ? Mathf.Clamp((speed - wasFast) / dt, -30f, 12f) : 0f, fast = Mathf.Clamp01(speed / Rules.Top);
            wasFast = speed;
            var push = new Vector2(-pull * 1.9f + Mathf.Sin(clock * 9.7f) * 6f * fast, -over / Rules.Side * 24f + Mathf.Sin(clock * 6.1f + 1f) * 5f * fast);
            for (float left = Mathf.Min(dt, 0.1f); left > 0f; left -= 0.016f)
            {
                float s = Mathf.Min(left, 0.016f);
                swings += (push * 2.4f - swing * 52f - swings * 1.7f) * s; swing += swings * s;
                nods += (push * 9f + new Vector2(Mathf.Sin(clock * 23f) * 190f * fast, 0f) - nod * 300f - nods * 4f) * s; nod += nods * s;
            }
            swing = Vector2.ClampMagnitude(swing, 60f); nod = Vector2.ClampMagnitude(nod, 16f);
            charm.localRotation = Quaternion.Euler(-swing.x * 4f, 0f, swing.y * 4f);
            nodder.localRotation = Quaternion.Euler(0f, -28f, 0f) * Quaternion.Euler(nod.x, 0f, nod.y);
        }

        static void Show(Component c, bool on) { if (c.gameObject.activeSelf != on) c.gameObject.SetActive(on); }

        public void Draw(Match g, float speed, float dist, float over, Fighter hero, bool armed, float dt, float clock)
        {
            float turned = Mathf.Clamp(over / Rules.Side, -1f, 1f) * 62f + Mathf.Sin(clock * 5.1f) * 1.2f * Mathf.Clamp01(speed / 10f);
            Steer = Mathf.Lerp(Steer, turned, 1f - Mathf.Exp(-9f * dt));
            wheel.localRotation = Quaternion.AngleAxis(Steer, ShoulderPose.Tilt);
            roll = Mathf.Repeat(dist / 0.52f, Mathf.PI * 2f) * Mathf.Rad2Deg;
            for (int i = 0; i < 10; i++) tyres[i].localRotation = i < 2 ? Quaternion.Euler(0f, Steer * 0.10f, 0f) * Quaternion.Euler(roll, 0f, 0f) : Quaternion.Euler(roll, 0f, 0f);

            bool alive = g.Battery > 0f && g.Why != End.Emp;
            float mph = speed * Rules.Mph;
            revs = Mathf.Lerp(revs, alive ? 0.35f + Mathf.Repeat(mph / 24f, 1f) * 0.3f + Mathf.Sin(clock * 31f) * 0.008f : 0f, 1f - Mathf.Exp(-6f * dt));
            float[] shown = { mph / 100f, revs, alive ? 0.7f : 0f };
            for (int i = 0; i < 3; i++) needles[i].localRotation = Quaternion.LookRotation(-dial, Vector3.up) * Quaternion.Euler(0f, 0f, 225f - 270f * Mathf.Clamp01(shown[i]));
            screen.SetVector(emp, new Vector4(g.Battery / Rules.Battery, mph, g.Phase == Phase.Drive && speed < Rules.Limit ? 1f : 0f, alive ? 0f : 1f));

            for (int i = 0; i < 3; i++) { Show(panes[i], !g.Open[i]); Show(shards[i], g.Open[i] && smashed[i]); }
            lift = Mathf.MoveTowards(lift, g.Open[Truck.Hatch] ? 1f : 0f, dt * 5f);
            hatch.localRotation = Quaternion.Euler(-112f * lift, 0f, 0f);
            for (int i = 0; i < 2; i++)
            {
                ajar[i] = Mathf.MoveTowards(ajar[i], exits[i] ? 1f : hero.Place == Place.Seat && hero.Leaving > 0f && hero.Held.Move.x * (i == 0 ? -1f : 1f) > 0f ? 0.3f : 0f, dt * 4f);
                doors[i].localRotation = Quaternion.Euler(0f, (i == 0 ? 62f : -62f) * ajar[i], 0f);
            }
            Dangle(speed, over, dt, clock);
            bool inside = hero.Place == Place.Seat;
            for (int i = 0; i < 3; i++) Show(arms[i], inside && !(hero.Slot == i && armed));
            Show(charge, g.Fuse > 0f);
            glass.SetVectorArray(holes, stars);
        }
    }
}
