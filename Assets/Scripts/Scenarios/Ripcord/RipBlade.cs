using System.Collections.Generic;
using Rip.Sim;
using UnityEngine;

namespace Rip
{
    /// <summary>
    /// One blade, put together from the parts its player chose, and what it is thrown with. All parts stand on the same spot: the
    /// blade's tip. Too fast to see, its teeth give way to the shell they sweep over (RipSpin.shader).
    /// </summary>
    public sealed class RipBlade
    {
        sealed class Piece
        {
            public Renderer Renderer;
            public string Part, Surface;
            public Beast Beast;
        }

        static readonly Vector3 Handle = new Vector3(0f, 0.70f, 0.74f); // HANDLE in Art/Ripcord/launcher.py

        /// <summary>Stands on the tip, its y along the axle.</summary>
        public readonly Transform Root;
        readonly Transform turning, still, launcher, cord, charm;
        readonly Dictionary<string, List<GameObject>> parts = new Dictionary<string, List<GameObject>>();
        readonly List<Piece> pieces = new List<Piece>();
        readonly List<string> on = new List<string>();
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Color tint;
        Build shown;
        bool dressed, tied;
        float streak, sway, swayed;

        public RipBlade(Transform parent, Color tint)
        {
            this.tint = tint;
            Root = New("Blade", parent); turning = New("Turning", Root); still = New("Still", Root);
            launcher = RipLook.Put("Launcher", Root, (r, part, surface) => Keep(r, part, surface, default), true);
            cord = RipLook.Put("Cord", launcher, (r, part, surface) => Keep(r, part, surface, default), true);
            charm = New("Charm", launcher);
        }

        static Transform New(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        void Keep(Renderer r, string part, string surface, Beast beast) => pieces.Add(new Piece { Renderer = r, Part = part, Surface = surface, Beast = beast });

        // ---------------------------------------------------------------- what it is made of

        /// <summary>tie: with what they tied to the cord.</summary>
        public void Dress(Build b, bool tie)
        {
            if (dressed && b.Beast == shown.Beast && b.Ring == shown.Ring && b.Tip == shown.Tip && b.Cord == shown.Cord && tie == tied) return;
            dressed = true; shown = b; tied = tie;
            foreach (var name in on) foreach (var g in parts[name]) g.SetActive(false);
            on.Clear();
            // Both at rest, so that a part may lie in either.
            turning.localRotation = Quaternion.identity; turning.localScale = Vector3.one;
            still.localRotation = Quaternion.identity; still.localScale = Vector3.one;
            Wear(b.Beast.ToString(), turning, b.Beast); Wear(b.Ring.ToString(), turning, default); Wear(b.Tip.ToString(), turning, default);
            if (tie) Wear(b.Cord.ToString(), charm, default);
        }

        void Wear(string name, Transform under, Beast beast)
        {
            on.Add(name);
            if (parts.TryGetValue(name, out var have)) { foreach (var g in have) g.SetActive(true); return; }
            parts[name] = have = new List<GameObject>();
            Transform shell = null;
            var holder = RipLook.Put(name, under, (r, part, surface) =>
            {
                Keep(r, part, surface, beast);
                if (surface == "Blur") shell = r.transform;
            }, true);
            have.Add(holder.gameObject);
            if (shell == null) return;
            var own = New(name + " shell", still);
            shell.SetParent(own, true); // doesn't turn with the rest
            have.Add(own.gameObject);
        }

        public void SetActive(bool active) { if (Root.gameObject.activeSelf != active) Root.gameObject.SetActive(active); }

        // ---------------------------------------------------------------- one frame

        /// <summary>turn: in radians, as Arena counts it. spin: 0..1 of the fastest. gem: how brightly its beast's stone shines. flash: light over all of it.</summary>
        public void Pose(Vector3 at, Quaternion rotation, float size, float turn, float spin, int way, float gem, Color flash, Color edge, float dt)
        {
            Root.localPosition = at; Root.localRotation = rotation; Root.localScale = Vector3.one * size;
            // Its first tooth lies along -x as the file comes in. One that turns the other way is a mirror image, so that its teeth lead.
            turning.localRotation = Quaternion.Euler(0f, -turn * Mathf.Rad2Deg + (way > 0 ? 180f : 0f), 0f);
            turning.localScale = still.localScale = new Vector3(way, 1f, 1f);
            float fast = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.10f, 0.42f, spin));
            streak = Mathf.Repeat(streak + dt * (5f + 9f * spin), 100f * Mathf.PI);
            int teeth = Arena.Teeth[(int)shown.Beast];
            foreach (var p in pieces)
            {
                if (!p.Renderer.gameObject.activeInHierarchy && !(p.Surface == "Blur")) continue;
                block.Clear();
                block.SetColor(RipLook.Flash, flash);
                block.SetColor(RipLook.Edge, edge);
                if (p.Surface == "Blur")
                {
                    p.Renderer.enabled = fast > 0.01f;
                    block.SetVector(RipLook.Spin, new Vector4(fast * 0.94f, streak, teeth, 0f));
                    block.SetColor(RipLook.Tint, tint);
                }
                else block.SetColor(RipLook.Tint, new Color(tint.r, tint.g, tint.b, p.Part == "Gem" ? gem : 1f));
                p.Renderer.SetPropertyBlock(block);
            }
        }

        /// <summary>there: 0 none, 1 it holds the blade. pulled: how far out the cord is, 0..1 and gone. lift: how far it has let go upwards.</summary>
        public void Launcher(float there, float pulled, float lift, float dt)
        {
            bool shows = there > 0.01f;
            if (launcher.gameObject.activeSelf != shows) launcher.gameObject.SetActive(shows);
            if (!shows) return;
            float drop = 1f - Mathf.SmoothStep(0f, 1f, there);
            launcher.localPosition = new Vector3(0f, drop * 1.1f + lift, 0f);
            launcher.localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, Mathf.SmoothStep(0f, 1f, there * 1.6f));
            cord.gameObject.SetActive(pulled < 1f);
            cord.localPosition = new Vector3(0f, 0f, pulled * 2.6f);
            // What hangs from the handle swings.
            charm.gameObject.SetActive(tied && pulled < 1f);
            charm.localPosition = cord.localPosition + Handle;
            sway += (-swayed * 60f - sway * 2.2f) * dt;
            swayed += sway * dt;
            charm.rotation = Quaternion.Euler(0f, 180f, swayed * Mathf.Rad2Deg); // its face to the camera
            charm.localScale = Vector3.one * 1.25f;
        }

        public void Nudge(float by) => sway += by;
    }
}
