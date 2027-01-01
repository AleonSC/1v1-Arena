using Bridge.Sim;
using Den;
using Den.Sim;
using UnityEngine;

namespace Bridge
{
    /// <summary>
    /// Everything on screen but the writing: the bridge in the fog, both players and their cases. It only reads the Deal, so it's the
    /// same for everyone who looks on. Who does what when is in Sim/Scene.cs.
    /// </summary>
    public sealed class BridgeView
    {
        static readonly int balls = Shader.PropertyToID("_BridgeBalls"), gold = Shader.PropertyToID("_BridgeGold"), now = Shader.PropertyToID("_BridgeNow");
        const int Balls = 16; // as in Bridge.cginc

        readonly Transform root;
        readonly Camera camera;
        readonly BridgeEyes eyes;
        readonly DenKid[] kids = new DenKid[2];
        readonly DenModel[] cases = new DenModel[2], moths = new DenModel[2];
        readonly Transform[] lids = new Transform[2], wingL = new Transform[2], wingR = new Transform[2];
        readonly Vector4[] shade = new Vector4[Balls];
        readonly float[] eager = new float[2], fresh = new float[2];
        readonly int[] picks = new int[2];
        float time, shake;
        bool open;

        public Camera Camera => camera;

        public BridgeView(Transform parent)
        {
            root = new GameObject("The bridge").transform;
            root.SetParent(parent, false);
            DenLook.Prepare();
            BridgeLook.Put("Bridge", root);
            BridgeLook.Sheet(root, BridgeLook.Solid("Far"), new Vector3(0f, 2.2f, 26f), 52f, 26f); // as in Bridge.shader
            BridgeLook.Sheet(root, BridgeLook.Air(0), new Vector3(0f, 2f, 2.9f), 34f, 18f);
            BridgeLook.Sheet(root, BridgeLook.Air(1), new Vector3(0f, 2f, 0.80f), 26f, 14f);
            BridgeLook.Sheet(root, BridgeLook.Air(2), new Vector3(0f, 1.5f, -0.95f), 22f, 12f);
            for (int p = 0; p < 2; p++)
            {
                kids[p] = new DenKid(root, "Player " + (p + 1));
                kids[p].Dress(GameManager.Dressed(p));
                cases[p] = BridgeLook.Put("Case", root);
                lids[p] = cases[p].Joint("Lid", new Vector3(0f, -0.125f, 0.012f));
                foreach (var (part, made, r) in cases[p].All)
                {
                    if (part == "Tag" && made == "Paint") cases[p].Paint(r, Make.PlayerColors[p], Make.PlayerColors[p]);
                    if (part == "Note") r.transform.SetParent(lids[p], true); // it sticks to the lid
                }
                moths[p] = BridgeLook.Put("Moth", root);
                wingL[p] = moths[p].Joint("WingL", Vector3.zero);
                wingR[p] = moths[p].Joint("WingR", Vector3.zero);
            }
            camera = Make.Cam(root, "Bridge camera", new Color(0.12f, 0.16f, 0.19f));
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 60f;
            eyes = camera.gameObject.AddComponent<BridgeEyes>();
            var post = camera.GetComponent<PostFx>();
            // Only the lamps and the gold may glow, and the grain is to stay out of the dark: in linear colour both show up far more.
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            if (linear) post.Set(0.40f, 1.0f, 0.45f, 1.08f, 0.22f);
            else post.Set(0.34f, 0.86f, 0.45f, 1.08f, 0.22f);
            post.Dark = new Color(0.90f, 0.98f, 1.06f);
            post.Light = new Color(1.04f, 1.0f, 0.95f);
            post.Grain = linear ? 0.02f : 0.12f;
            post.Fringe = 0.25f;
        }

        public void Destroy() { if (root != null) Object.Destroy(root.gameObject); }

        public void Update(Deal deal, float dt)
        {
            time += dt;
            for (int p = 0; p < 2; p++)
            {
                ref var side = ref deal.Sides[p];
                eager[p] = Mathf.MoveTowards(eager[p], side.Ready && deal.Stage != Stage.Walk || deal.Stage == Stage.Swap ? 1f : 0f, dt * 2.6f);
                fresh[p] = Mathf.MoveTowards(fresh[p], 0f, dt * 3.2f);
                if (side.Picks != picks[p]) { picks[p] = side.Picks; fresh[p] = 1f; }
            }
            if (deal.Open && !open) Opened(deal);
            open = deal.Open;
            float after = deal.Since - Rules.OpenAt;

            // Somebody's been had: even the lamp can't believe it.
            float lamp = 1f + 0.03f * Mathf.Sin(time * 23f) * Mathf.Sin(time * 7.3f);
            if (open && !deal.Trusted && after < 0.9f) lamp *= Mathf.Sin(after * 61f) * Mathf.Sin(after * 23f) > 0.1f ? 0.35f : 1f;
            Shader.SetGlobalVector(now, new Vector4(time, lamp, 0f, 0f));
            eyes.Lamp = lamp;

            for (int p = 0; p < 2; p++)
            {
                float smooth = Q.Ease(eager[p]);
                kids[p].Root.localPosition = Scene.At(deal, p);
                kids[p].Root.localRotation = Scene.Facing(deal, p);
                kids[p].Show(Scene.Act(deal, p, time, smooth, fresh[p]));
                kids[p].Balls(shade, p * DenKid.BallCount);

                var c = Scene.Case(deal, p, time, smooth, fresh[p]);
                var body = cases[p].Root;
                body.localPosition = c.At;
                body.localRotation = c.Turn;
                lids[p].localRotation = Quaternion.Euler(c.Lid, 0f, 0f);
                bool full = deal.Sides[p].Full;
                // Nobody gets to see through a closed lid, however they try.
                foreach (var (part, _, r) in cases[p].All)
                    if (part == "Gold" || part == "Note") r.gameObject.SetActive(open && full == (part == "Gold"));
                shade[2 * DenKid.BallCount + p] = new Vector4(c.At.x, c.At.y, c.At.z, 0.13f);

                float shine = open && full ? Mathf.Clamp01(after / 0.3f) * (1f + 0.5f * Mathf.Exp(-after * 3f) + 0.05f * Mathf.Sin(time * 5f + p)) : 0f;
                Vector3 from = c.At + c.Turn * new Vector3(0f, 0f, 0.05f);
                eyes.Gold[p] = new Vector4(from.x, from.y, from.z, shine);
                Moth(deal, p, open && !full && after > 0.12f);
            }
            Shader.SetGlobalVectorArray(balls, shade);
            Shader.SetGlobalVectorArray(gold, eyes.Gold);

            var shot = Scene.Eye(deal, time, camera.aspect);
            shake = Mathf.MoveTowards(shake, 0f, dt * 2.4f);
            Vector3 off = new Vector3(Mathf.Sin(time * 71f), Mathf.Sin(time * 83f), 0f) * (0.018f * shake * shake);
            camera.transform.localPosition = shot.At + off;
            camera.transform.localRotation = Quaternion.Euler(shot.Down, 0f, 0f);
            camera.fieldOfView = shot.Wide;
        }

        void Moth(Deal deal, int whose, bool out_)
        {
            var moth = moths[whose];
            if (moth.Root.gameObject.activeSelf != out_) moth.Root.gameObject.SetActive(out_);
            if (!out_) return;
            Vector3 at = Scene.Moth(deal, whose, time);
            Vector3 way = at - moth.Root.localPosition;
            moth.Root.localPosition = at;
            if (way.sqrMagnitude > 1e-7f && way.sqrMagnitude < 0.01f) moth.Root.localRotation = Quaternion.Slerp(moth.Root.localRotation, Quaternion.LookRotation(new Vector3(way.x, way.y * 0.6f, way.z - 0.001f), new Vector3(0f, 0.7f, -0.7f)), 0.12f);
            moth.Root.localScale = Vector3.one * 1.5f;
            float flap = 28f + 48f * Mathf.Sin(time * 55f + whose);
            wingL[whose].localRotation = Quaternion.Euler(0f, 0f, -flap);
            wingR[whose].localRotation = Quaternion.Euler(0f, 0f, flap);
        }

        void Opened(Deal deal)
        {
            shake = deal.Trusted ? 0.5f : 1f;
            for (int p = 0; p < 2; p++)
            {
                Vector3 at = Scene.Case(deal, p, time, 1f, 0f).At + new Vector3(0f, 0.05f, -0.02f);
                if (deal.Sides[p].Full)
                {
                    Fx.Burst(root, at, new Color(1f, 0.80f, 0.30f), 22, 1.5f, 0.010f, 1.1f, 1.6f, true);
                    Fx.Sparks(root, at, new Color(1f, 0.86f, 0.45f), 14, 1.9f, 0.012f, 0.7f, 2.5f);
                }
                else for (int i = 0; i < 4; i++) // years of dust
                    Fx.Smoke(root, at + new Vector3(0.06f * (i - 1.5f), 0f, 0f), new Color(0.75f, 0.72f, 0.65f, 0.28f), 0.05f, 0.28f, 1.1f + 0.2f * i, new Vector3(0.10f * (i - 1.5f), 0.32f, -0.05f), 1.6f);
            }
        }
    }
}
