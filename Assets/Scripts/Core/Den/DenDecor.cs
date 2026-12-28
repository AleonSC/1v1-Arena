using System.Collections.Generic;
using Den.Sim;
using UnityEngine;

namespace Den
{
    /// <summary>
    /// The lobby's props, wherever the dev mode has put them. Those that nobody has touched are part of the baked room and look it. One that has been moved gets the light that falls on
    /// guests instead, and Den.cginc takes the shadow away that it had. What's where is in Sim/Decor.cs, and the models come out of Art/Den/decor.py.
    /// </summary>
    public sealed class DenDecor
    {
        /// <summary>One of the room's own: its mesh as it was baked, and the rest of it, which nobody could see as long as it stood there.</summary>
        sealed class Built
        {
            public Transform At;
            public readonly List<(Renderer r, string made)> Baked = new List<(Renderer, string)>();
            public readonly List<Renderer> Rest = new List<Renderer>();
            public bool Loose;
        }

        /// <summary>One prop in the scene.</summary>
        sealed class Thing { public Placement Of; public string Name; public Transform At; public Renderer[] All; public bool Seen; }

        readonly Transform root;
        readonly DenNest nest;
        readonly Dictionary<string, Built> own = new Dictionary<string, Built>();
        readonly Dictionary<string, Transform> theirs = new Dictionary<string, Transform>(); // models that somebody has added to the project
        readonly List<Renderer> under = new List<Renderer>(), underNear = new List<Renderer>(); // the room behind the props
        readonly List<Thing> things = new List<Thing>(), added = new List<Thing>();
        bool within = true, beyond, bed, split, moved;

        /// <summary>The one that somebody is working on.</summary>
        public Placement Chosen;
        Thing shining;

        public DenDecor(Transform parent, DenModel room, DenNest nest)
        {
            this.nest = nest;
            root = new GameObject("Props").transform;
            root.SetParent(parent, false);
            Load();
            foreach (var p in Props.All)
            {
                if (!p.Own) continue;
                var at = new GameObject(p.Name).transform;
                at.SetParent(root, false);
                Stand(at, p.Home);
                own[p.Name] = new Built { At = at };
            }
            const string rest = "Rest";
            foreach (var (part, made, r) in room.All)
            {
                if (part == "Under" || part == "UnderNear")
                {
                    r.sharedMaterial = DenLook.Get(made, DenLook.Hidden);
                    (part == "Under" ? under : underNear).Add(r);
                }
                else if (own.TryGetValue(part, out var it)) { r.transform.SetParent(it.At, true); it.Baked.Add((r, made)); }
                else if (part.EndsWith(rest) && own.TryGetValue(part.Substring(0, part.Length - rest.Length), out it))
                {
                    r.sharedMaterial = DenLook.Get(made, DenLook.Loose);
                    r.transform.SetParent(it.At, true);
                    it.Rest.Add(r);
                }
            }
            foreach (var source in Resources.LoadAll<GameObject>(Props.Added.TrimEnd('/'))) Bring(source);
        }

        /// <summary>What there is, from the file that comes with the room's model.</summary>
        public static void Load() => Props.Read(Resources.Load<TextAsset>("Den/Props")?.text ?? "");

        static void Stand(Transform at, in Posed p)
        {
            at.localPosition = p.At;
            at.localRotation = Quaternion.Euler(0f, p.Turn, 0f) * Quaternion.Euler(0f, 0f, p.Lean);
            at.localScale = Vector3.one * p.Size;
        }

        /// <summary>A model out of Resources/LobbyProps: on its feet, about as large as things are, and made of what the room is made of.</summary>
        void Bring(GameObject source)
        {
            if (source.name.IndexOf('|') >= 0) { Debug.LogWarning($"{source.name}: a prop can't have a | in its name"); return; }
            var at = new GameObject(source.name).transform;
            at.SetParent(root, false);
            var model = Object.Instantiate(source, at, false).transform;
            model.localPosition = Vector3.zero;
            foreach (var c in model.GetComponentsInChildren<Component>(true))
            {
                if (c is Behaviour b) b.enabled = false; // it's only here to be looked at
                else if (c is Collider hard) hard.enabled = false;
                else if (c is Rigidbody body) body.isKinematic = true;
            }
            var box = new Bounds();
            bool any = false;
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                if (!(r is MeshRenderer || r is SkinnedMeshRenderer)) { r.enabled = false; continue; }
                var made = r.sharedMaterials;
                for (int i = 0; i < made.Length; i++) made[i] = DenLook.Like(made[i]);
                r.sharedMaterials = made;
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                var b = r.bounds;
                b.center -= at.position;
                if (any) box.Encapsulate(b); else box = b;
                any = true;
            }
            float large = Mathf.Max(box.size.x, box.size.y, box.size.z);
            if (!any || large <= 0f) { Debug.LogWarning($"There's nothing to see of {source.name} in Resources/{Props.Added}"); Object.Destroy(at.gameObject); return; }
            // Some files count in inches or centimetres and don't say so.
            float size = large > 6f || large < 0.03f ? 1f / large : 1f;
            model.localScale *= size;
            model.localPosition = new Vector3(-box.center.x, -box.min.y, -box.center.z) * size;
            at.gameObject.SetActive(false);
            if (theirs.TryGetValue(source.name, out var was)) Object.Destroy(was.gameObject);
            theirs[source.name] = at;
            Vector3 half = box.extents * size;
            Props.Add(new Decoration { Name = Props.Added + source.name, Label = source.name, Mid = Vector3.up * half.y, Half = half, Hangs = half.z < 0.04f && half.y > 0.12f });
        }

        /// <summary>One more of something.</summary>
        Transform Copy(Decoration of)
        {
            Transform at = null;
            if (of.Own)
            {
                at = Object.Instantiate(own[of.Name].At.gameObject, root, false).transform;
                foreach (var r in at.GetComponentsInChildren<Renderer>(true))
                {
                    r.sharedMaterial = DenLook.Get(r.name.Substring(r.name.LastIndexOf('_') + 1), DenLook.Loose);
                    r.gameObject.SetActive(true);
                }
            }
            else if (!of.Name.StartsWith(Props.Added)) at = nest.Copy(of.Name, root);
            else if (theirs.TryGetValue(of.Name.Substring(Props.Added.Length), out var model)) at = Object.Instantiate(model.gameObject, root, false).transform;
            if (at == null) { at = new GameObject().transform; at.SetParent(root, false); } // its model is missing
            at.name = of.Name;
            at.gameObject.SetActive(true);
            return at;
        }

        /// <summary>Everything where the layout says it is.</summary>
        public void Show(Decor all)
        {
            things.Clear();
            moved = false;
            int extra = 0;
            foreach (var p in all.All)
            {
                Thing t;
                if (p.Own)
                {
                    if (!own.TryGetValue(p.Of.Name, out var it)) continue;
                    bool loose = p.Moved;
                    if (loose != it.Loose)
                    {
                        it.Loose = loose;
                        foreach (var (r, made) in it.Baked) r.sharedMaterial = loose ? DenLook.Get(made, DenLook.Loose) : DenLook.Get(made, true);
                        foreach (var r in it.Rest) r.gameObject.SetActive(loose);
                    }
                    moved |= loose || p.Gone;
                    t = new Thing { Name = p.Of.Name, At = it.At, All = it.At.GetComponentsInChildren<Renderer>(true) };
                    it.At.gameObject.SetActive(!p.Gone);
                }
                else
                {
                    if (extra == added.Count) added.Add(null);
                    t = added[extra];
                    if (t == null || t.Name != p.Of.Name)
                    {
                        if (t != null) Object.Destroy(t.At.gameObject);
                        var at = Copy(p.Of);
                        added[extra] = t = new Thing { Name = p.Of.Name, At = at, All = System.Array.FindAll(at.GetComponentsInChildren<Renderer>(true), r => r is MeshRenderer || r is SkinnedMeshRenderer) };
                    }
                    extra++;
                }
                t.Of = p;
                Stand(t.At, p.Now);
                things.Add(t);
            }
            for (int i = extra; i < added.Count; i++) Object.Destroy(added[i].At.gameObject);
            added.RemoveRange(extra, added.Count - extra);
            foreach (var r in under) r.gameObject.SetActive(moved);
            foreach (var r in underNear) r.gameObject.SetActive(moved);
            Look();
            Shadows(all);
            shining = null;
        }

        int gone, here;
        readonly Vector4[] leftAt = new Vector4[DenLook.Moves], leftHalf = new Vector4[DenLook.Moves], putAt = new Vector4[DenLook.Moves], putHalf = new Vector4[DenLook.Moves];
        readonly List<(float size, Vector4 at, Vector4 half)> left = new List<(float, Vector4, Vector4)>(), put = new List<(float, Vector4, Vector4)>();

        /// <summary>For the baked light: where there's a shadow too many, and where one is missing. The largest come first, if there are too many.</summary>
        void Shadows(Decor all)
        {
            left.Clear(); put.Clear();
            void Note(List<(float, Vector4, Vector4)> to, Placement p)
            {
                p.Box(out var mid, out var half);
                to.Add((half.x * half.y + half.y * half.z + half.x * half.z, new Vector4(mid.x, mid.y, mid.z, p.Now.Turn * Mathf.Deg2Rad), new Vector4(half.x, half.y, half.z)));
            }
            foreach (var p in all.All)
            {
                if (p.Moved || p.Gone) Note(left, new Placement { Of = p.Of, Now = p.Of.Home });
                if (!p.Gone && (p.Moved || !p.Own) && !p.Of.Hangs && p.Of.Half.y * p.Now.Size > 0.012f) Note(put, p);
            }
            int Fill(List<(float size, Vector4 at, Vector4 half)> from, Vector4[] at, Vector4[] half)
            {
                from.Sort((a, b) => b.size.CompareTo(a.size));
                int n = Mathf.Min(from.Count, DenLook.Moves);
                for (int i = 0; i < n; i++) { at[i] = from[i].at; half[i] = from[i].half; }
                return n;
            }
            gone = Fill(left, leftAt, leftHalf); here = Fill(put, putAt, putHalf);
            DenLook.Moved(leftAt, leftHalf, gone, putAt, putHalf, here);
        }

        // ------------------------------------------------------------------ what's in the picture

        /// <summary>Which walls are there, and which rooms: see DenRoom.Walls.</summary>
        public void Look(bool within, bool beyond, bool bed, bool split)
        {
            if (within == this.within && beyond == this.beyond && bed == this.bed && split == this.split) return;
            this.within = within; this.beyond = beyond; this.bed = bed; this.split = split;
            Look();
        }

        void Look()
        {
            foreach (var t in things)
            {
                t.Seen = !t.Of.Gone && Seen(t.Of);
                foreach (var r in t.All) if (r.enabled != t.Seen) r.enabled = t.Seen;
            }
            foreach (var r in underNear) r.enabled = within || beyond;
        }

        /// <summary>What hangs on a wall that isn't there, or stands on a shelf there, isn't there either.</summary>
        bool Seen(Placement p)
        {
            p.Box(out var mid, out _);
            if (Floor.InBedroom(p.Now.Spot)) return bed;
            if (mid.z > -Floor.Deep + 0.05f || within || beyond) return true;
            return !p.Of.Hangs && mid.y < 0.9f && (mid.x > Floor.BathWall || bed || split); // the nook, or the hallway
        }

        /// <summary>One frame: the chosen one glows.</summary>
        public void Step(float t)
        {
            if (gone + here > 0) DenLook.Moved(leftAt, leftHalf, gone, putAt, putHalf, here); // whatever else has used the shader has put that back to nothing
            var now = Chosen == null ? null : things.Find(x => x.Of == Chosen);
            if (shining != null && shining != now && shining.At != null) foreach (var r in shining.All) for (int i = 0; i < r.sharedMaterials.Length; i++) r.SetPropertyBlock(null, i);
            shining = now;
            if (now == null) return;
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 5f);
            foreach (var r in now.All)
            {
                var made = r.sharedMaterials;
                for (int i = 0; i < made.Length; i++)
                {
                    if (made[i] == null || !made[i].HasProperty(glow)) continue;
                    block.Clear();
                    block.SetColor(glow, made[i].GetColor(glow) + new Color(0.10f, 0.08f, 0.02f, 0f) * (0.4f + pulse));
                    r.SetPropertyBlock(block, i);
                }
            }
        }

        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        static readonly int glow = Shader.PropertyToID("_Glow");

        /// <summary>All that a ray goes through, what's nearest first. A box counts by its middle, so that whatever stands in a larger one can be got at.</summary>
        public void Under(Ray ray, List<Placement> all)
        {
            all.Clear();
            hits.Clear();
            foreach (var t in things)
            {
                if (!t.Seen || !Meets(t.Of, ray, out float near, out float far)) continue;
                if (within && !Floor.Sees(ray.origin, ray.GetPoint(near))) continue; // there's a wall between
                hits.Add(((near + far) * 0.5f, t.Of));
            }
            hits.Sort((a, b) => a.far.CompareTo(b.far));
            foreach (var h in hits) all.Add(h.of);
        }

        readonly List<(float far, Placement of)> hits = new List<(float, Placement)>();

        /// <summary>A ray meets something's box, from here to there along it.</summary>
        public static bool Meets(Placement p, Ray ray, out float near, out float far)
        {
            Vector3 from = p.Now.In(ray.origin) - p.Of.Mid, way = p.Now.In(ray.origin + ray.direction) - p.Of.Mid - from, half = p.Of.Half + Vector3.one * (0.012f / p.Now.Size); // cartridges are thin
            near = 0f; far = 60f;
            for (int k = 0; k < 3; k++)
            {
                if (Mathf.Abs(way[k]) < 1e-6f) { if (Mathf.Abs(from[k]) > half[k]) return false; continue; }
                float a = (-half[k] - from[k]) / way[k], b = (half[k] - from[k]) / way[k];
                near = Mathf.Max(near, Mathf.Min(a, b)); far = Mathf.Min(far, Mathf.Max(a, b));
            }
            return near < far;
        }
    }
}
