using Racing.Procedural;
using Racing.Sim;
using UnityEngine;

namespace Racing
{
    /// <summary>Draws the item boxes on the road, and the mines and rockets that come out of them.</summary>
    public sealed class ItemView
    {
        sealed class Thing
        {
            public Transform root;
            public Material paint;
            public float debt;
            public Vector3 last;
        }

        readonly Track track;
        readonly Box[] boxes;
        readonly Look look;
        readonly Transform[] crates;
        readonly float[] grown;
        readonly Thing[] mines = new Thing[Items.MaxMines], rockets = new Thing[Items.MaxSeekers];

        public ItemView(Look look, Meshes meshes, Track track, Transform parent)
        {
            this.track = track;
            this.look = look;
            boxes = Items.Layout(track);
            crates = new Transform[boxes.Length];
            grown = new float[boxes.Length];
            Material crate = look.Glow(Shine.ItemBox, new Color(0.8f, 0.8f, 0.8f)), pool = look.Glow(Shine.Halo, new Color(0.35f, 0.75f, 1.2f), 0.55f), glare = look.Glow(Shine.Flare, new Color(0.5f, 0.9f, 1.3f), 0.16f);
            for (int i = 0; i < boxes.Length; i++)
            {
                Frame f = track.At(boxes[i].lane, boxes[i].s);
                Transform root = crates[i] = new GameObject("Item box").transform;
                root.SetParent(parent, false);
                root.SetPositionAndRotation(f.Point(boxes[i].x, 0.05f), Quaternion.LookRotation(f.forward, f.up));
                Look.Spawn("Crate", meshes.Box, root, crate, false).transform.localPosition = new Vector3(0, 1.2f, 0);
                Look.Spawn("Light", meshes.Pool, root, pool, false).transform.localScale = new Vector3(1.9f, 1, 1.9f);
                Look.Spawn("Glare", meshes.Glare, root, glare, false).transform.localPosition = new Vector3(0, 1.2f, 0);
                grown[i] = 1;
            }
            var style = new Look.Style { paint = Color.red, second = Color.white, neon = new Color(1f, 0.2f, 0.12f) };
            Material warning = look.Glow(Shine.Halo, new Color(2.4f, 0.25f, 0.12f), 0.6f), burn = look.Glow(Shine.Flame, new Color(5f, 1.7f, 0.4f)), hot = look.Glow(Shine.Flare, new Color(3f, 1.4f, 0.5f), 0.8f);
            for (int i = 0; i < mines.Length; i++)
            {
                mines[i] = Create("Mine", meshes.Mine, look.Paint(style), parent);
                Look.Spawn("Light", meshes.Pool, mines[i].root, warning, false).transform.localScale = new Vector3(2.3f, 1, 2.3f);
            }
            for (int i = 0; i < rockets.Length; i++)
            {
                rockets[i] = Create("Rocket", meshes.Rocket, look.Paint(style), parent);
                Transform flame = Look.Spawn("Flame", meshes.Flame, rockets[i].root, burn, false).transform;
                flame.localPosition = new Vector3(0, 0, -0.6f);
                flame.localScale = new Vector3(1.3f, 1.3f, 1.7f);
                Transform glow = Look.Spawn("Glare", meshes.Glare, rockets[i].root, hot, false).transform;
                glow.localPosition = new Vector3(0, 0, -0.8f);
                glow.localScale = Vector3.one * 1.2f;
            }
        }

        static Thing Create(string name, Mesh mesh, Material paint, Transform parent)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            Look.Spawn("Model", mesh, root, paint, true);
            root.gameObject.SetActive(false);
            return new Thing { root = root, paint = paint };
        }

        static bool Show(Transform t, bool on)
        {
            if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on);
            return on;
        }

        public void Update(RaceState state, Effects effects, float time, float dt)
        {
            for (int i = 0; i < boxes.Length; i++)
            {
                grown[i] = state.BoxThere(i) ? Mathf.Min(1, grown[i] + dt * 3f) : 0;
                if (!Show(crates[i], grown[i] > 0)) continue;
                float k = 1 - grown[i];
                crates[i].localScale = Vector3.one * (grown[i] < 1 ? 1 + 2.7f * -k * k * k + 1.7f * k * k : 1); // overshoots, then settles
            }
            for (int i = 0; i < mines.Length; i++)
            {
                Mine m = state.mines[i];
                if (!Show(mines[i].root, m.live)) continue;
                Frame f = track.At(m.lane, m.s);
                mines[i].root.SetPositionAndRotation(f.Point(m.x, 0.02f), Quaternion.LookRotation(f.forward, f.up) * Quaternion.Euler(0, time * 70f, 0));
                CarView.Place(mines[i].paint, track, m.lane, m.s, m.x, 0, f, 0);
                look.Lamps(mines[i].paint, new Bounds(mines[i].root.position, Vector3.zero));
            }
            for (int i = 0; i < rockets.Length; i++)
            {
                Seeker r = state.seekers[i];
                Thing rocket = rockets[i];
                bool was = rocket.root.gameObject.activeSelf;
                if (!Show(rocket.root, r.live)) continue;
                Frame f = track.At(r.lane, r.s);
                Vector3 at = f.Point(r.x, 0.75f + 0.06f * Mathf.Sin(time * 31f)), moved = at - rocket.last;
                bool steady = was && moved.sqrMagnitude > 0.01f && moved.sqrMagnitude < 400f;
                Vector3 way = steady ? moved.normalized : f.forward;
                rocket.root.SetPositionAndRotation(at, Quaternion.LookRotation(way, f.up) * Quaternion.Euler(0, 0, time * 540f));
                CarView.Place(rocket.paint, track, r.lane, r.s, r.x, 0.75f, f, 0);
                look.Lamps(rocket.paint, new Bounds(at, Vector3.zero));
                if (dt > 0)
                {
                    // Leave the smoke evenly along the way it came, however fast that was.
                    Vector3 from = steady ? rocket.last : at;
                    int n = Mathf.Clamp(Mathf.CeilToInt((at - from).magnitude / 1.1f), 1, 12);
                    for (int k = 0; k < n; k++) effects.Trail(Vector3.Lerp(from, at, (k + 0.5f) / n) - way * 0.9f, way * r.speed);
                    effects.Light(at - way, new Color(2.6f, 1.2f, 0.4f), 11f, dt * 1.5f);
                }
                rocket.last = at;
            }
        }
    }
}
