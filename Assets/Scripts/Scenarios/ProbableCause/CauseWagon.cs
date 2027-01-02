using TrafficStop.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace TrafficStop
{
    /// <summary>
    /// The driver's car: its hiding spots open and shut, its windows wind down, things swing from the mirror, and in the end it may
    /// well drive off. Which way each lid opens belongs to how it was modelled (Art/ProbableCause/wagon.py).
    /// </summary>
    public sealed class CauseWagon
    {
        /// <summary>How a lid opens: how far it turns round its hinge, and how far it moves.</summary>
        struct Way { public Vector3 Turn, Move; }
        static readonly Way[] ways =
        {
            new Way { Turn = new Vector3(-78f, 0f, 0f) },                                                            // the visor flips down
            new Way { Turn = new Vector3(16f, 0f, 14f), Move = new Vector3(0.012f, 0.045f, -0.075f) },               // the horn cap pops out
            new Way { Turn = new Vector3(24f, 0f, 0f), Move = new Vector3(0f, -0.052f, -0.135f) },                   // the radio hangs out of the dashboard
            new Way { Turn = new Vector3(-98f, 0f, 0f) },                                                            // the glovebox drops
            new Way { Turn = new Vector3(105f, 0f, 0f) },                                                            // burger
            new Way { Turn = new Vector3(0f, 0f, 74f) },                                                             // dome light
            new Way { Turn = new Vector3(-82f, 0f, 0f) },                                                            // armrest
            new Way { Turn = new Vector3(0f, 0f, -36f) },                                                            // the driver's door
            new Way { Turn = new Vector3(-84f, 0f, 0f) }, new Way { Turn = new Vector3(-84f, 0f, 0f) },              // under the seats
            new Way { Move = new Vector3(0f, 0.13f, 0f) },                                                           // the headrest goes up
            new Way { Turn = new Vector3(-72f, 0f, 9f) },                                                            // sorry, Mr. Huggles
            new Way { Turn = new Vector3(88f, 0f, 0f) },                                                             // soda
            new Way { Turn = new Vector3(0f, 0f, 36f) },                                                             // the other door
            new Way { Turn = new Vector3(-86f, 0f, 0f) },                                                            // cool box
            new Way { Turn = new Vector3(0f, 118f, 0f) },                                                            // the mirror swings round
        };

        /// <summary>Where the first package lies in there, from the middle of the spot, and how it's turned.</summary>
        static readonly Vector3[] lies =
        {
            new Vector3(-0.073f, 0.030f, -0.01f), new Vector3(0f, 0.004f, 0.012f), new Vector3(-0.048f, 0.002f, 0.080f), new Vector3(-0.078f, -0.035f, 0.075f), new Vector3(0f, 0.022f, 0f), new Vector3(0f, 0.012f, 0f),
            new Vector3(0f, -0.005f, 0.072f), new Vector3(-0.022f, -0.01f, 0f), new Vector3(0f, -0.030f, -0.055f), new Vector3(0f, -0.010f, -0.055f), new Vector3(0f, -0.035f, 0f), new Vector3(0f, 0.035f, 0f),
            new Vector3(-0.020f, 0.092f, 0f), new Vector3(0.022f, -0.01f, 0f), new Vector3(-0.078f, 0.045f, 0f), new Vector3(-0.068f, 0f, 0.050f),
        };
        /// <summary>And the others, from the first: as many as Spot.Holds, less one.</summary>
        static readonly Vector3[][] others =
        {
            new[] { new Vector3(0.146f, 0f, 0f) }, new[] { new Vector3(0f, 0.013f, -0.036f) }, new[] { new Vector3(0.096f, 0f, 0f) }, new[] { new Vector3(0f, 0.066f, 0f), new Vector3(0.156f, 0f, 0f) },
            new[] { new Vector3(0f, 0.045f, 0f) }, new[] { new Vector3(0f, -0.045f, 0f) }, new[] { new Vector3(0f, 0f, -0.125f), new Vector3(0f, 0.050f, -0.062f) }, new[] { new Vector3(0f, 0f, 0.104f) },
            new[] { new Vector3(0.155f, 0f, 0f) }, new[] { new Vector3(0.155f, 0f, 0f), new Vector3(-0.155f, 0f, 0f) }, new[] { new Vector3(0f, 0f, 0.062f) }, new[] { new Vector3(0.054f, 0f, 0f) },
            new[] { new Vector3(0.039f, 0f, 0f) }, new[] { new Vector3(0f, 0f, 0.104f) }, new[] { new Vector3(0f, 0.066f, 0f), new Vector3(0.160f, 0f, 0f) }, new[] { new Vector3(0.137f, 0f, 0f) },
        };
        static readonly Vector3[] turned =
        {
            Vector3.zero, new Vector3(-70f, 0f, 0f), new Vector3(0f, 90f, 0f), new Vector3(0f, 8f, 0f), new Vector3(0f, 45f, 0f), Vector3.zero,
            new Vector3(0f, 90f, 0f), new Vector3(0f, 0f, 90f), Vector3.zero, new Vector3(0f, -6f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0f, 0f, 90f),
            new Vector3(0f, 0f, 90f), new Vector3(0f, 0f, 90f), new Vector3(0f, 12f, 0f), new Vector3(90f, 0f, 0f),
        };
        /// <summary>How the pieces lie that nobody has put away yet, in the order of Car.Loose.</summary>
        static readonly float[] strewn = { 20f, -15f, 10f, -20f, 70f, 30f, 5f, 8f, -25f, -8f };
        static readonly float[] sizes = { 0.95f, 0.62f, 0.95f, 1f, 0.72f, 0.80f, 1f, 1f, 1f, 1f, 1f, 0.85f, 0.62f, 1f, 1f, 0.9f };

        /// <summary>The mirrors are set for a driver of this height.</summary>
        static readonly Quaternion MirrorRest = Quaternion.Euler(-5f, 19.5f, 0f);

        readonly Transform root, wheel, dice, hula;
        readonly Transform[] lids = new Transform[Car.Spots.Length], windows = new Transform[4], tyres = new Transform[4];
        readonly Vector3[] home = new Vector3[Car.Spots.Length];
        readonly MeshRenderer[] looks = new MeshRenderer[Car.Spots.Length];
        readonly MeshRenderer[] all;
        readonly MeshRenderer[][] packs = new MeshRenderer[Car.Spots.Length][];
        readonly MeshRenderer[] loose = new MeshRenderer[Rules.Pieces];
        readonly float[] open = new float[Car.Spots.Length], touched = new float[Car.Spots.Length], down = new float[4];
        readonly Color team;
        Vector2 swing, swung; // the dice: how far, and how fast
        float spin, jolt;

        public MeshRenderer MirrorGlass { get; }
        public MeshRenderer SideGlass { get; }
        /// <summary>Where the car has got to: it only leaves its place once it's all over.</summary>
        public Vector3 At { get; private set; }
        public Quaternion Turn { get; private set; } = Quaternion.identity;
        public float Speed { get; private set; }
        public Transform Root => root;
        public float Open(int spot) => open[spot];

        public CauseWagon(Transform parent, Color color)
        {
            team = color;
            root = CauseLook.Joint("Wagon", parent);
            var parts = new System.Collections.Generic.List<MeshRenderer> { CauseLook.Part("Wagon", "Shell", root) };
            var glass = CauseLook.Part("Wagon", "Glass", root, "CauseGlass");
            Clear(glass); parts.Add(glass);
            for (int i = 0; i < 4; i++) { windows[i] = CauseLook.Hinged("Wagon", "Window" + i, root, out var w, "CauseGlass"); Clear(w); parts.Add(w); }
            for (int i = 0; i < lids.Length; i++)
            {
                lids[i] = CauseLook.Hinged("Wagon", "Lid" + i, root, out looks[i]);
                home[i] = lids[i].localPosition;
                parts.Add(looks[i]);
                packs[i] = new MeshRenderer[Car.Spots[i].Holds];
                for (int k = 0; k < packs[i].Length; k++)
                {
                    var j = CauseLook.Joint("Package", root, Car.Spots[i].At + lies[i] + (k > 0 ? others[i][k - 1] : Vector3.zero));
                    j.localRotation = Quaternion.Euler(turned[i]);
                    j.localScale = Vector3.one * (i == Car.Armrest ? 0.8f : sizes[i]);
                    packs[i][k] = CauseLook.Part("Props", "Package", j);
                    packs[i][k].enabled = false;
                }
            }
            wheel = CauseLook.Hinged("Wagon", "SteerWheel", root, out var r); parts.Add(r);
            dice = CauseLook.Hinged("Wagon", "Dice", root, out r); parts.Add(r);
            hula = CauseLook.Hinged("Wagon", "Hula", root, out r); parts.Add(r);
            SideGlass = CauseLook.Part("Wagon", "SideGlass", CauseLook.Joint("Side mirror", root, CauseLook.Pivot("Wagon", "SideGlass")), "CauseMirror");
            MirrorGlass = CauseLook.Part("Wagon", "MirrorGlass", CauseLook.Joint("Mirror glass", lids[Car.Mirror], CauseLook.Pivot("Wagon", "MirrorGlass") - home[Car.Mirror]), "CauseMirror");
            foreach (var m in new[] { SideGlass, MirrorGlass }) { m.shadowCastingMode = ShadowCastingMode.Off; m.receiveShadows = false; parts.Add(m); }
            for (int i = 0; i < 4; i++)
            {
                tyres[i] = CauseLook.Joint("Wheel " + i, root, new Vector3(i % 2 == 0 ? -0.80f : 0.80f, 0.33f, i < 2 ? 1.46f : -1.44f));
                parts.Add(CauseLook.Part("Wagon", "WagonWheel", tyres[i]));
            }
            parts.Add(CauseLook.Part("Props", "Bag", CauseLook.Joint("Bag", root, Car.Bag)));
            for (int i = 0; i < loose.Length; i++)
            {
                var j = CauseLook.Joint("Package", root, Car.Loose[i]);
                j.localRotation = Quaternion.Euler(0f, strewn[i], 0f);
                loose[i] = CauseLook.Part("Props", "Package", j);
            }
            all = parts.ToArray();
            foreach (var p in all) if (p.sharedMaterial == CauseLook.Solid) CauseLook.Paint(p, team);
        }

        static void Clear(MeshRenderer r) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }

        /// <summary>Somebody has their hands on it for a moment.</summary>
        public void Touch(int spot) => touched[spot] = 0.55f;
        /// <summary>The whole car rocks: a hand on the roof, a truck going by.</summary>
        public void Jolt(float much, float side = 0f) { jolt = Mathf.Max(jolt, much); swung += new Vector2(side, much * 2.2f); }

        public void Update(CauseState s, float over, float dt)
        {
            float t = s.Time;
            var d = s.Driver;

            // Off it goes: along the shoulder first, then out onto the road.
            bool leaves = s.Outcome == 2 && over > 0.9f;
            if (leaves)
            {
                float on = over - 0.9f, far = 1.25f * on * on, side = Mathf.SmoothStep(0f, 1f, (far - 7f) / 26f);
                Speed = 2.5f * on;
                At = new Vector3(-4.0f * side, 0f, far);
                Turn = Quaternion.Euler(-0.9f * Mathf.Clamp01(on * 2f) * Mathf.Exp(-on * 0.7f), -13f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((far - 7f) / 26f)), 0f);
                spin += Speed * dt / 0.33f * Mathf.Rad2Deg;
                jolt = Mathf.Max(jolt, 0.12f);
            }
            jolt = Mathf.MoveTowards(jolt * Mathf.Exp(-3.2f * dt), 0f, dt * 0.02f);
            root.SetPositionAndRotation(At + Vector3.up * (0.012f * jolt * Mathf.Sin(t * 29f)), Turn * Quaternion.Euler(0.5f * jolt * Mathf.Sin(t * 23f), 0f, 0.8f * jolt * Mathf.Sin(t * 19f)));
            for (int i = 0; i < 4; i++) tyres[i].localRotation = Quaternion.Euler(spin, 0f, 0f) * (i % 2 == 0 ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f));

            // The driver's window is down for the talk, the other one from the first question on, and those in the back once somebody has wanted to look in.
            for (int i = 0; i < 4; i++)
            {
                bool wound = s.Phase == Phase.Look || i == 0 && s.Phase == Phase.Stop && s.Since > 1.2f || i == 1 && s.WindowsDown || i > 1 && down[i] > 0.5f && s.Phase == Phase.Stop;
                down[i] = dt <= 0f && t < 0.01f ? 0f : Mathf.MoveTowards(down[i], wound ? 1f : 0f, dt / (Rules.WindowsDown * (0.7f + 0.1f * i)));
                windows[i].localPosition = CauseLook.Pivot("Wagon", "Window" + i) + Vector3.down * (0.46f * Mathf.SmoothStep(0f, 1f, down[i]));
            }

            for (int i = 0; i < lids.Length; i++)
            {
                touched[i] = Mathf.Max(0f, touched[i] - dt);
                bool stash = d.Doing != Job.None && d.Which == i, looks_ = s.Phase == Phase.Look && s.Officer.Aim == i && s.Officer.Progress > 0f && s.Outcome == 0;
                bool shown = (s.Ending == Ending.Found || s.Ending == Ending.Impounded) && s.Inside[i] > 0;
                float want = CauseState.Has(s.Opened, i) || shown ? 1f : stash ? d.Progress < 0.80f ? 1f : 0.1f : looks_ ? 0.25f + 0.55f * s.Officer.Progress : touched[i] > 0f ? 0.6f : 0f;
                open[i] = Mathf.Lerp(open[i], want, 1f - Mathf.Exp(-(want > open[i] ? 9f : 13f) * dt));
                if (want <= 0f && open[i] < 0.004f) open[i] = 0f;
                float k = open[i], shake = looks_ ? 1f : 0f;
                // What has been apart sits a little askew ever after.
                var askew = CauseState.Has(s.Crooked, i) ? Askew(i) : Quaternion.identity;
                var turn = Quaternion.Euler(ways[i].Turn * k + new Vector3(Mathf.Sin(t * 37f), Mathf.Sin(t * 31f), Mathf.Sin(t * 41f)) * (1.6f * shake));
                lids[i].localPosition = home[i] + ways[i].Move * k;
                lids[i].localRotation = (i == Car.Mirror ? MirrorRest : Quaternion.identity) * askew * turn;
            }

            // Nervous fingers on the wheel, and the wind of passing trucks in the dice.
            float turned_ = 3.5f * Mathf.Sin(t * 0.7f) * Mathf.PerlinNoise(t * 0.4f, 2f) + (leaves ? -40f * Mathf.Sin(Mathf.Clamp01((over - 2.6f) / 2.4f) * 2f * Mathf.PI) : 0f);
            wheel.localRotation = Quaternion.AngleAxis(turned_, new Vector3(0f, -0.342f, 0.940f));
            // The dice hang on a string: they swing back, and slowly come to rest.
            for (float rest = Mathf.Min(dt, 0.1f); rest > 1e-5f; rest -= 1f / 120f)
            {
                float h = Mathf.Min(rest, 1f / 120f);
                swung += (-46f * swing - 0.9f * swung + new Vector2(0f, leaves ? -5f * Speed / (1f + Speed) : 0f)) * h;
                swing += swung * h;
            }
            dice.localRotation = Quaternion.Euler(swing.y * 26f, 9f * Mathf.Sin(t * 0.6f), swing.x * 26f + 1.2f * Mathf.Sin(t * 1.3f));
            float hips = Mathf.Clamp(swing.magnitude * 1.8f + jolt * 0.6f + 0.10f, 0f, 1f);
            hula.localRotation = Quaternion.Euler(3f * hips * Mathf.Sin(t * 17f), 9f * hips * Mathf.Sin(t * 13f), 12f * hips * Mathf.Sin(t * 13f + 1f));
        }

        static Quaternion Askew(int i)
        {
            float a = i % 2 == 0 ? 1f : -1f;
            switch (i)
            {
                case Car.Visor: return Quaternion.Euler(-7f, 0f, 4f);
                case Car.Horn: return Quaternion.AngleAxis(24f, new Vector3(0f, 0.342f, -0.940f));
                case Car.Mirror: return Quaternion.Euler(0f, 0f, -8f);
                case Car.Headrest: return Quaternion.Euler(0f, 0f, 8f);
                case Car.Bear: return Quaternion.Euler(0f, 24f, 10f);
                case Car.Door: return Quaternion.Euler(3f, 0f, -3f);
                case Car.OtherDoor: return Quaternion.Euler(3f, 0f, 3f);
                case Car.Burger: case Car.Soda: return Quaternion.Euler(9f, 0f, 7f);
                case Car.UnderMine: case Car.UnderTheirs: return Quaternion.Euler(-9f, 0f, 2.5f);
                case Car.CoolBox: case Car.Armrest: return Quaternion.Euler(-6f, 2f, 0f);
                default: return Quaternion.Euler(-4f, 0f, 4f * a);
            }
        }

        static void Show(Renderer r, bool on) { if (r.enabled != on) r.enabled = on; }

        /// <summary>Just before a camera draws. shown: whether the car is there at all; driver, officer: whose eyes these are.</summary>
        public void Seen(CauseState s, bool shown, bool driver, bool officer)
        {
            foreach (var r in all) Show(r, shown);
            for (int i = 0; i < loose.Length; i++) Show(loose[i], shown && CauseState.Has(s.Loose, i));
            for (int i = 0; i < lids.Length; i++) for (int k = 0; k < packs[i].Length; k++) Show(packs[i][k], shown && s.Inside[i] > k && open[i] > 0.06f);
            if (!shown) return;
            float beat = 0.65f + 0.35f * Mathf.Sin(s.Time * 5f);
            for (int i = 0; i < lids.Length; i++)
            {
                float light = 0f;
                if (s.Outcome != 0) light = 0f;
                else if (driver)
                {
                    bool aim = s.Driver.Aim == i;
                    // With empty hands whatever has something in it, and otherwise wherever there's room. On the bridge that's not the best place for it.
                    if (s.Phase == Phase.Look && !s.Settling) light = 0f;
                    else if (!s.Driver.Holding) light = s.Inside[i] > 0 ? (aim ? 1f : 0.45f) * beat : 0f;
                    else if (s.Free(i)) light = (aim ? 1f : s.Phase == Phase.Hide ? 0.45f : 0.12f) * beat;
                }
                else if (officer && s.Phase == Phase.Look && s.Officer.Aim == i && !CauseState.Has(s.Opened, i)) light = s.Reach == Reach.Spot ? 0.9f * beat : 0.25f;
                CauseLook.Paint(looks[i], team, 1f, light);
            }
            for (int i = 0; i < loose.Length; i++) CauseLook.Paint(loose[i], team, 1f, driver && s.Outcome == 0 && !s.Driver.Holding ? (s.Driver.Aim == StopSim.LooseAim + i ? 0.8f : 0.3f) * beat : 0f);
        }
    }
}
