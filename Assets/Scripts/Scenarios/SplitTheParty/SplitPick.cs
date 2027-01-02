using Split.Sim;
using UnityEngine;

namespace Split
{
    /// <summary>The five heroes in a row, to pick three of them from.</summary>
    public sealed class SplitPick
    {
        public readonly Camera Eye;
        readonly Transform root;
        readonly Light sun;
        readonly Transform[] stand = new Transform[Rules.Heroes];
        readonly Piece[] body = new Piece[Rules.Heroes], foot = new Piece[Rules.Heroes];
        readonly float[] up = new float[Rules.Heroes];
        readonly int[] dressed = new int[Rules.Heroes];
        float now;

        /// <summary>Who is under the cursor (or -1), and who the sheet is about.</summary>
        public int Over = -1, Shows;

        public SplitPick(Transform parent)
        {
            root = new GameObject("Picking").transform;
            root.SetParent(parent, false);
            Eye = Make.Cam(root, "Eye", SplitLook.Hex(0x070908));
            Eye.fieldOfView = 24f; Eye.nearClipPlane = 0.5f; Eye.farClipPlane = 60f;
            Eye.GetComponent<PostFx>().Set(0.25f, 0.9f, 0.35f, 1.05f, 0.05f);
            sun = Make.Sun(root, Color.white, 1f, Vector3.zero);
            sun.shadowStrength = 1f; sun.shadowBias = 0.02f; sun.shadowNormalBias = 0.2f;
            new Piece(root, SplitLook.Kept("felt", () => { var c = new Clay { Paint = Clay.Tinted(0x1f2f28, 0.05f) }; c.Tube(40f, 40f, -0.1f, 0f, 24); return c.Form; }));
            for (int i = 0; i < Rules.Heroes; i++)
            {
                var t = stand[i] = new GameObject(Breed.Of((Kind)i).Name).transform;
                t.SetParent(root, false);
                t.localRotation = Quaternion.Euler(0f, 180f + ((Kind)i == Kind.Ranger ? 31f : 0f) + (i - 2) * 5.2f, 0f);
                dressed[i] = 2;
                foot[i] = Figure.Stand(t, 0.5f, 2);
                body[i] = new Piece(t, SplitLook.Shape(((Kind)i).ToString().ToLowerInvariant(), 2)).Put(new Vector3(0f, 0.1f, 0f), Quaternion.identity);
            }
            void Prop(string name, float x, float z, float turn) => new Piece(root, SplitLook.Shape(name)).Put(new Vector3(x, 0f, z), Quaternion.Euler(0f, 180f - turn * Mathf.Rad2Deg, 0f));
            Prop("chestopen", -1.75f, 1.5f, 0.3f); Prop("chest", 1.8f, 1.6f, -0.4f); Prop("hoard", 0.1f, 2.2f, 0f); Prop("barrel", 4.6f, 2f, 1f); Prop("skull", -4.6f, 1.7f, 0.5f);
            new Piece(root, SplitLook.Kept("pickheap", () => { var c = new Clay(); SplitBoard.Heap(c, 110, 1.1f, 0.4f, 3, Vector3.zero); return c.Form; })).Put(new Vector3(0.1f, 0f, 2.2f), Quaternion.identity);
        }

        static Vector3 Place(int i, float up) => new Vector3((i - 2) * 1.75f, Mathf.Sin(up * Mathf.PI) * 0.35f, Mathf.Abs(i - 2) * 0.22f - up * 0.55f);

        public void Tick(int picks, int side, float dt)
        {
            now += dt;
            float fit = Mathf.Max(1f, 1.6f / Eye.aspect);
            Eye.transform.localPosition = new Vector3(0f, 4.1f, -10.6f) * fit;
            Eye.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, 0.42f, 0f) - Eye.transform.localPosition);
            Lamps.Clear();
            Lamps.Key(new Vector3(-5f, 9f, -8f), new Vector3(0f, 0.6f, 0f), SplitLook.Hex(0xffd9a0).linear, 640f, 0.62f, 0.8f, sun);
            Lamps.Rest(0.8f, 1f, 11.5f * fit, 17f * fit);
            Lamps.Set(SplitBoard.Candle, new Vector3(4f, 3f, 4f), 14f, SplitLook.Hex(0x6a8cff).linear, 40f);
            for (int i = 0; i < Rules.Heroes; i++)
            {
                bool on = (picks & 1 << i) != 0;
                up[i] += ((on ? 1f : 0f) - up[i]) * Mathf.Min(1f, dt * 9f);
                stand[i].localPosition = Place(i, up[i]);
                int s = on ? side : 2;
                if (dressed[i] == s) continue;
                dressed[i] = s;
                body[i].Mesh = SplitLook.Shape(((Kind)i).ToString().ToLowerInvariant(), s);
                foot[i].Mesh = Figure.Foot(0.5f, s);
            }
            Lamps.Send(now);
        }

        /// <summary>On the HUD, where somebody's name goes.</summary>
        public Vector2 Foot(int i)
        {
            var v = Eye.WorldToViewportPoint(root.TransformPoint(Place(i, up[i]) + new Vector3(0f, -stand[i].localPosition.y, -0.62f)));
            return new Vector2(v.x * UI.W, (1f - v.y) * UI.H);
        }

        /// <summary>Whoever is there, or -1. In the picture, 0 to 1 from the lower left.</summary>
        public int At(float u, float v)
        {
            int best = -1;
            float near = 0.07f;
            for (int i = 0; i < Rules.Heroes; i++)
            {
                Vector3 low = Eye.WorldToViewportPoint(stand[i].position), top = Eye.WorldToViewportPoint(stand[i].position + Vector3.up * 2.2f);
                float off = Mathf.Abs(u - Mathf.Lerp(low.x, top.x, 0.5f));
                if (v > low.y - 0.02f && v < top.y && off < near) { near = off; best = i; }
            }
            return best;
        }

        public void Away() => Object.Destroy(root.gameObject);
    }
}
