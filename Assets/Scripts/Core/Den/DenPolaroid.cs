using System;
using System.Collections.Generic;
using Den.Sim;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Den
{
    /// <summary>
    /// The instant camera (Art/Den/polaroid.py): on its ledge or in somebody's hands, its flash, and the print that comes out of it.
    /// Also the album next to it, and the favourites on the fridge's door, each with its magnet. What it's for is in Den/Sim/Snap.cs and Album.cs.
    /// </summary>
    public sealed class DenPolaroid
    {
        /// <summary>A print on the fridge.</summary>
        sealed class Hung
        {
            public Transform Root;
            public Material Picture;
            public readonly GameObject[] Magnets = new GameObject[Album.Magnets];
        }

        const float Bright = 2.2f;     // the flash, on whatever it falls
        const float Out = 0.0690f, Apart = 0.0027f; // how far a print is in front of the door's hinge, and from the one under it
        const float Small = 0.55f;     // the print in the camera's slot, next to one on the fridge: it's a small camera

        readonly Transform room, held, slip, spare;
        readonly GameObject album;
        readonly DenModel things;
        readonly Hung[] door = new Hung[Album.OnDoor + 1];
        readonly Renderer[] parts;
        static readonly int flash = Shader.PropertyToID("_DenFlash"), main = Shader.PropertyToID("_Main"), look = Shader.PropertyToID("_Look");
        int who = -1, layer = -1;      // who has it, and which layer it's on
        float moved = 1f, lit;         // how far it has got to wherever it is now, 0 to 1, and how bright the flash is
        Vector3 at, fromAt, litAt;
        Quaternion turn, fromTurn;

        /// <summary>Somebody at this machine has the album open.</summary>
        public bool Read { set { if (album.activeSelf == value) album.SetActive(!value); } }

        /// <summary>The camera and the album.</summary>
        public Transform Held => held;
        public Transform Book => album.transform;

        public DenPolaroid(Transform room, Transform fridge)
        {
            this.room = room;
            things = DenLook.Add("Polaroid", room);
            held = things.Joint("Camera", Vector3.zero);
            things.Joint("Bulb", Vector3.zero, held);
            var ledge = things.Joint("Ledge", Vector3.zero);
            ledge.localPosition = Floor.Ledge;
            ledge.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var book = things.Joint("Album", Vector3.zero);
            book.localPosition = Floor.LedgeBook;
            book.localRotation = Quaternion.Euler(-9f, 184f, 0f); // it leans against the wall
            album = book.gameObject;
            // The rest is only there to be copied.
            spare = new GameObject("Spare").transform;
            spare.SetParent(things.Root, false);
            things.Joint("Print", Vector3.zero).SetParent(spare, false);
            for (int i = 0; i < Album.Magnets; i++) things.Joint("Magnet" + i, Vector3.zero).SetParent(spare, false);
            spare.gameObject.SetActive(false);

            slip = Copy("Print", held);
            slip.localScale = Vector3.one * Small;
            slip.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.forward);
            Picture(slip); // nothing on it yet
            slip.gameObject.SetActive(false);
            parts = held.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < door.Length; i++)
            {
                var h = door[i] = new Hung { Root = Copy("Print", fridge) };
                h.Picture = Picture(h.Root);
                for (int k = 0; k < Album.Magnets; k++)
                {
                    var magnet = Copy("Magnet" + k, h.Root);
                    magnet.localPosition = new Vector3(0f, Album.Tall * 0.5f - 0.013f, 0.0006f);
                    h.Magnets[k] = magnet.gameObject;
                }
                h.Root.gameObject.SetActive(false);
            }
            Home(out at, out turn);
            Put();
        }

        Transform Copy(string part, Transform under)
        {
            var from = spare.Find(part);
            var made = from != null ? Object.Instantiate(from.gameObject, under, false).transform : new GameObject(part).transform;
            if (from == null) made.SetParent(under, false);
            made.name = part;
            return made;
        }

        // ------------------------------------------------------------------ pictures

        static Mesh square;

        /// <summary>The picture on a print, just in front of it, with a material of its own.</summary>
        static Material Picture(Transform print)
        {
            if (square == null)
            {
                const float h = Album.Inner / 2f;
                square = new Mesh { name = "Picture", hideFlags = HideFlags.DontUnloadUnusedAsset };
                square.vertices = new[] { new Vector3(h, h), new Vector3(-h, h), new Vector3(-h, -h), new Vector3(h, -h) }; // from its top left, as you look at it
                square.uv = new[] { new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f), new Vector2(0f, 0f) };
                square.normals = new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward };
                square.colors = new[] { new Color(1f, 1f, 1f, 0f), new Color(1f, 1f, 1f, 0f), new Color(1f, 1f, 1f, 0f), new Color(1f, 1f, 1f, 0f) };
                square.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            }
            var go = new GameObject("Picture");
            go.transform.SetParent(print, false);
            go.transform.localPosition = new Vector3(0f, Album.Raised, 0.0004f);
            go.AddComponent<MeshFilter>().sharedMesh = square;
            var r = go.AddComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            var m = r.sharedMaterial = new Material(DenLook.Get("Paper", false)) { name = "Picture", hideFlags = HideFlags.DontUnloadUnusedAsset };
            m.SetTexture(main, Texture2D.blackTexture);
            m.SetVector(look, new Vector4(0.62f, 0f, 1f, 0f));
            return m;
        }

        /// <summary>Paper for one, with smaller copies for when it's seen from further away.</summary>
        public static Texture2D Empty() => new Texture2D(Film.Size, Film.Size, TextureFormat.RGBA32, true) { name = "Polaroid", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4, hideFlags = HideFlags.DontUnloadUnusedAsset };

        // ------------------------------------------------------------------ on the fridge

        /// <summary>Where a spot on the fridge's door is in the room, while it's shut.</summary>
        public static Vector3 On(Vector2 at) => Floor.ByCounter(Floor.FridgeHinge + new Vector3(at.x, at.y, Out));

        /// <summary>What hangs there. lifted: the one that somebody holds in front of it, at `where` for now. picture: what's on one, or null while it isn't to be had.</summary>
        public void Hang(IReadOnlyList<Photo> photos, Photo lifted, Vector2 where, Func<Photo, Texture> picture)
        {
            int n = 0;
            void One(Photo p, Vector2 to, float up)
            {
                var h = door[n];
                h.Root.gameObject.SetActive(true);
                h.Root.localPosition = new Vector3(to.x, to.y, Out + n * Apart + up);
                h.Root.localRotation = Quaternion.Euler(0f, 0f, p.Tilt + (up > 0f ? 1.6f * Mathf.Sin(Time.unscaledTime * 3.1f) : 0f));
                var t = picture(p);
                h.Picture.SetTexture(main, t != null ? t : Texture2D.blackTexture);
                for (int k = 0; k < h.Magnets.Length; k++) if (h.Magnets[k].activeSelf != (k == p.Magnet)) h.Magnets[k].SetActive(k == p.Magnet);
                n++;
            }
            foreach (var p in photos) if (p != lifted && n < door.Length - 1) One(p, p.At, 0f);
            if (lifted != null) One(lifted, where, 0.022f);
            for (; n < door.Length; n++) if (door[n].Root.gameObject.activeSelf) door[n].Root.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ the camera

        /// <summary>On its ledge, turned a little to whoever comes along.</summary>
        static void Home(out Vector3 at, out Quaternion turn) { at = Floor.LedgeCam + new Vector3(0f, 0.052f, 0f); turn = Quaternion.Euler(0f, 192f, 0f); }

        void Put()
        {
            held.localPosition = at;
            held.localRotation = turn;
        }

        /// <summary>own: the room is seen through the eyes of whoever has it.</summary>
        public void Step(Party party, DenKid[] kids, bool own, float dt)
        {
            int now = party.Holder;
            if (now >= 0 && !kids[now].Stance.CamShown) now = who; // it isn't in their hands before they've been drawn with it
            if (now != who) { who = now; moved = 0f; fromAt = at; fromTurn = turn; }
            moved = Mathf.MoveTowards(moved, 1f, dt / 0.24f);
            Home(out at, out turn);
            float since = 99f;
            if (who >= 0)
            {
                var kid = kids[who];
                since = party.Guests[who].Since;
                at = room.InverseTransformPoint(kid.Root.TransformPoint(kid.Stance.Cam));
                turn = Quaternion.Inverse(room.rotation) * kid.Root.rotation * kid.Stance.CamTurn;
            }
            if (moved < 1f) { float k = Q.Ease(moved); at = Vector3.Lerp(fromAt, at, k) + Vector3.up * (0.08f * Mathf.Sin(Mathf.PI * k)); turn = Quaternion.Slerp(fromTurn, turn, k); }
            Put();
            int want = own ? Make.PrivateLayer(0) : 0;
            if (want != layer) { layer = want; foreach (var r in parts) r.gameObject.layer = want; }

            float print = who >= 0 ? Snap.Print(since) : 0f;
            if (slip.gameObject.activeSelf != print > 0f) slip.gameObject.SetActive(print > 0f);
            if (print > 0f) slip.localPosition = new Vector3(0f, -0.0450f, 0.090f * print);

            litAt = at + turn * new Vector3(-0.043f, 0.031f, 0.070f);
            lit = who >= 0 ? Snap.Flash(since) : 0f;
            Flash(litAt, lit);
        }

        void Flash(Vector3 from, float strength)
        {
            Shader.SetGlobalVector(flash, new Vector4(from.x, from.y, from.z, Bright * strength));
            things.Glow("Bulb", 0.4f + 7f * strength);
        }

        /// <summary>For as long as a picture is taken from there: all the light it has, and the camera itself isn't in it.</summary>
        public void Taking(bool on, Vector3 from)
        {
            held.gameObject.SetActive(!on);
            if (on) Flash(from + Vector3.up * 0.05f, 1f);
            else Flash(litAt, lit);
        }
    }
}
