using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Generic world replication. The host serializes every visible thing under the current scenario
/// (primitive meshes, sprites, cameras, lights, voxel worlds) each snapshot; the client rebuilds
/// them as plain visuals and smooths their movement. Because of this, scenarios need NO
/// networking code — anything built with Make.* (or Unity primitives) shows up on the client.
///
/// Limits: meshes must be Unity primitives (Cube/Sphere/Capsule/Cylinder/Plane/Quad), NightModels, a Model, an ArtModel or
/// a VoxelView, materials must be one of Looks.Kind (a Model or an ArtModel brings its own), and sprites must be Make.Square /
/// Make.Circle / Make.Triangle. Add new kinds here if you bring in custom models or sprites. NightScenery is sent as its
/// seed and grown again by the joiner.
/// </summary>
public class Mirror
{
    enum Kind : byte { Cube, Sphere, Capsule, Cylinder, Plane, Quad, Model, Sprite = 10, Cam = 20, Sun = 21, Lamp = 22, Spot = 23, Voxels = 30, Scenery = 31, Sculpted = 32, Art = 33 }

    // ------------------------------------------------------------- host side

    /// <summary>all: also what only Player 1 gets to see, for spectators who look through their eyes.</summary>
    public static void Write(BinaryWriter w, Transform root, bool all)
    {
        everything = all;
        w.Flush();
        long countPos = w.BaseStream.Position;
        w.Write(0);
        int count = 0;
        if (root != null)
            foreach (var c in root.GetComponentsInChildren<Component>())
                if (WriteEntity(w, c)) count++;
        w.Flush();
        long end = w.BaseStream.Position;
        w.BaseStream.Position = countPos;
        w.Write(count);
        w.Flush();
        w.BaseStream.Position = end;
    }

    static bool everything;

    /// <summary>Who gets to see a thing: 0 everybody, 1 only Player 1, 2 only Player 2.</summary>
    static byte Only(GameObject go) => go.layer == Make.PrivateLayer(0) ? (byte)1 : go.layer == Make.PrivateLayer(1) ? (byte)2 : (byte)0;
    static bool Kept(GameObject go) => !everything && go.layer == Make.PrivateLayer(0); // for the host's eyes only

    // Stable per-object ids for the wire (GetInstanceID is obsolete in newer Unity). 0 = "none".
    static readonly System.Collections.Generic.Dictionary<Component, int> ids = new System.Collections.Generic.Dictionary<Component, int>(new RefEq());
    static int nextId = 1;

    // Compare by reference: Unity's == treats every destroyed object as equal to null (and to each other).
    sealed class RefEq : System.Collections.Generic.IEqualityComparer<Component>
    {
        public bool Equals(Component a, Component b) => ReferenceEquals(a, b);
        public int GetHashCode(Component c) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(c);
    }

    static int Id(Component c)
    {
        if (ids.TryGetValue(c, out int id)) return id;
        if (ids.Count > 8192) // forget destroyed objects now and then
        {
            var dead = new System.Collections.Generic.List<Component>();
            foreach (var k in ids.Keys) if (k == null) dead.Add(k);
            foreach (var k in dead) ids.Remove(k);
        }
        id = nextId++;
        if (nextId == int.MaxValue) nextId = 1;
        ids[c] = id;
        return id;
    }

    /// <summary>Give a recycled object a new identity, so the joiner doesn't glide it over from its last life.</summary>
    public static void Renew(GameObject go)
    {
        if (ids.Count == 0) return;
        if (go.TryGetComponent<ArtModel>(out var art)) ids.Remove(art);
        if (go.TryGetComponent<MeshFilter>(out var mf)) ids.Remove(mf);
        if (go.TryGetComponent<SpriteRenderer>(out var sr)) ids.Remove(sr);
        if (go.TryGetComponent<Model>(out var model)) ids.Remove(model);
    }

    static bool WriteEntity(BinaryWriter w, Component c)
    {
        Kind kind;
        Color color;
        var mf = c as MeshFilter;
        var sr = c as SpriteRenderer;
        var camera = c as Camera;
        var light = c as Light;
        var voxels = c as VoxelView;
        var scenery = c as NightScenery;
        var sculpted = c as Model;
        byte model = 0;
        var art = c as ArtModel;
        if (art != null)
        {
            if (!art.Renderer.enabled || Kept(art.gameObject)) return false;
            kind = Kind.Art; color = art.Tint;
        }
        else if (sculpted != null)
        {
            if (!sculpted.Renderer.enabled || Kept(sculpted.gameObject)) return false;
            kind = Kind.Sculpted; color = sculpted.Tint;
        }
        else if (mf != null)
        {
            var mr = mf.GetComponent<MeshRenderer>();
            if (mr == null || !mr.enabled || mf.sharedMesh == null) return false;
            if (NightModels.TryId(mf.sharedMesh, out model)) kind = Kind.Model;
            else if (!TryMeshKind(mf.sharedMesh.name, out kind)) return false;
            if (Kept(mf.gameObject)) return false;
            color = mr.sharedMaterial != null ? mr.sharedMaterial.color : Color.white;
        }
        else if (sr != null)
        {
            if (!sr.enabled) return false;
            kind = Kind.Sprite; color = sr.color;
        }
        else if (camera != null)
        {
            if (!camera.enabled && camera.GetComponent<PlayerView>() == null) return false; // player views are sent even when hidden here
            kind = Kind.Cam; color = camera.backgroundColor;
        }
        else if (light != null)
        {
            if (!light.enabled) return false;
            if (light.type == LightType.Directional) kind = Kind.Sun;
            else if (light.type == LightType.Point) kind = Kind.Lamp;
            else if (light.type == LightType.Spot) kind = Kind.Spot;
            else return false;
            color = light.color;
        }
        else if (voxels != null)
        {
            if (voxels.Grid == null) return false;
            kind = Kind.Voxels; color = Color.white;
        }
        else if (scenery != null) { kind = Kind.Scenery; color = Color.white; }
        else return false;

        var t = c.transform;
        w.Write(Id(c));
        w.Write((byte)kind);
        w.Write(Only(c.gameObject));
        WriteColor(w, color);
        WriteV3(w, t.position);
        WriteQ(w, t.rotation);
        WriteV3(w, t.lossyScale);

        // Things held in front of a player's camera (their gun) are sent relative to it, so the joiner
        // can keep them glued to a camera it rotates locally.
        var view = c is Camera ? null : c.GetComponentInParent<PlayerView>();
        if (view != null)
        {
            var camT = view.transform;
            w.Write(Id(view.GetComponent<Camera>()));
            WriteV3(w, camT.InverseTransformPoint(t.position));
            WriteQ(w, Quaternion.Inverse(camT.rotation) * t.rotation);
        }
        else w.Write(0);

        if (kind <= Kind.Model)
        {
            if (kind == Kind.Model) w.Write(model);
            var mr = c.GetComponent<MeshRenderer>();
            var mat = mr.sharedMaterial;
            var look = Looks.Of(mat);
            w.Write((byte)look);
            w.Write(mr.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off);
            if (Looks.Solid(look))
            {
                w.Write(ToByte(mat != null && mat.HasProperty("_Glossiness") ? mat.GetFloat("_Glossiness") : 0.5f));
                w.Write(ToByte(mat != null && mat.HasProperty("_Metallic") ? mat.GetFloat("_Metallic") : 0f));
            }
        }
        else if (kind == Kind.Sprite)
        {
            w.Write((byte)(sr.sprite == Make.Circle ? 1 : sr.sprite == Make.Triangle ? 2 : 0));
            w.Write((short)sr.sortingOrder);
            w.Write(sr.flipX);
        }
        else if (kind == Kind.Cam)
        {
            var cam = (Camera)c;
            w.Write(cam.nearClipPlane);
            w.Write(cam.orthographic);
            w.Write(cam.orthographic ? cam.orthographicSize : cam.fieldOfView);
            var r = cam.rect;
            w.Write(r.x); w.Write(r.y); w.Write(r.width); w.Write(r.height);
            w.Write(cam.depth);
            var pv = cam.GetComponent<PlayerView>();
            w.Write((byte)(pv != null ? pv.Player : 255));
            w.Write(pv != null ? pv.LookScale : 1f);
            var fx = cam.GetComponent<PostFx>();
            w.Write((byte)cam.depthTextureMode);
            w.Write((byte)(fx != null ? 1 : cam.GetComponent<NightFilm>() != null ? 2 : 0));
            if (fx != null)
            {
                w.Write(fx.Bloom); w.Write(fx.Threshold); w.Write(fx.Vignette); w.Write(fx.Saturation); w.Write(fx.Contrast);
                w.Write(fx.Rush); w.Write(fx.Grain); w.Write(fx.Fringe); w.Write(fx.Shafts); w.Write(fx.Occlusion);
                WriteV3(w, fx.ShaftsFrom);
                WriteV3(w, new Vector3(fx.Dark.r, fx.Dark.g, fx.Dark.b)); // may go above 1, so not as colours
                WriteV3(w, new Vector3(fx.Light.r, fx.Light.g, fx.Light.b));
            }
        }
        else if (kind == Kind.Voxels) voxels.Write(w);
        else if (kind == Kind.Scenery) w.Write(scenery.Seed);
        else if (kind == Kind.Sculpted) sculpted.Write(w);
        else if (kind == Kind.Art)
        {
            w.Write((byte)art.Art);
            w.Write(art.Which);
            w.Write(art.Live);
            w.Write((byte)art.Shadows);
        }
        else
        {
            var l = (Light)c;
            w.Write(l.intensity);
            w.Write(l.range);
            w.Write(l.spotAngle);
            w.Write(l.shadows != LightShadows.None);
            w.Write((l.cullingMask & 1 << Make.HeldLayer) != 0);
        }
        return true;
    }

    static bool TryMeshKind(string meshName, out Kind kind)
    {
        foreach (var k in new[] { Kind.Cube, Kind.Sphere, Kind.Capsule, Kind.Cylinder, Kind.Plane, Kind.Quad })
            if (meshName.StartsWith(k.ToString())) { kind = k; return true; }
        kind = Kind.Cube;
        return false;
    }

    // ------------------------------------------------------------- client side

    class Entity
    {
        public Kind kind;
        public GameObject go;
        public Renderer rend;
        public SpriteRenderer sprite;
        public Camera cam;
        public PostFx fx;
        public NightFilm film;
        public Light light;
        public VoxelView voxels;
        public Model sculpted;
        public ArtModel art;
        public Color32 color;
        public byte model;
        public Looks.Kind look;
        public int gloss = -1, metal = -1;
        public bool grown;
        public Material litMaterial;
        public Vector3 pos;
        public Quaternion rot;
        public int seen;
        public bool hidden; // the other player's business
        public int attachedTo, viewer = 255;
        public float lookScale = 1f;
        public Vector3 localPos;
        public Quaternion localRot;
    }

    readonly Transform root;
    readonly Dictionary<int, Entity> entities = new Dictionary<int, Entity>();
    readonly List<int> stale = new List<int>();
    int frame;

    public Mirror(Transform parent)
    {
        root = new GameObject("Mirror").transform;
        root.SetParent(parent, false);
    }

    public void Read(BinaryReader r)
    {
        frame++;
        int count = r.ReadInt32();
        for (int i = 0; i < count; i++)
        {
            int id = r.ReadInt32();
            var kind = (Kind)r.ReadByte();
            byte only = r.ReadByte();
            var color = ReadColor(r);
            var pos = ReadV3(r);
            var rot = ReadQ(r);
            var scale = ReadV3(r);
            int attachedTo = r.ReadInt32();
            Vector3 localPos = Vector3.zero;
            Quaternion localRot = Quaternion.identity;
            if (attachedTo != 0) { localPos = ReadV3(r); localRot = ReadQ(r); }

            if (!entities.TryGetValue(id, out var e) || e.kind != kind)
            {
                if (e != null) Dispose(e);
                e = Create(kind);
                e.go.transform.SetPositionAndRotation(pos, rot);
                entities[id] = e;
            }
            else if ((e.go.transform.position - pos).sqrMagnitude > 25f)
            {
                e.go.transform.SetPositionAndRotation(pos, rot); // teleport, don't glide
            }
            e.seen = frame;
            e.hidden = only != 0 && only - 1 != NetSession.Eyes;
            e.attachedTo = attachedTo;
            e.localPos = localPos;
            e.localRot = localRot;
            e.pos = pos;
            e.rot = rot;
            e.go.transform.localScale = scale;

            if (!e.color.Equals(color))
            {
                e.color = color;
                if (e.rend && e.rend.sharedMaterial) e.rend.material.color = color; // a new model gets its material below
                if (e.sprite) e.sprite.color = color;
                if (e.cam) e.cam.backgroundColor = color;
                if (e.light) e.light.color = color;
                if (e.art) e.art.Tint = color;
            }

            if (kind <= Kind.Model)
            {
                e.go.layer = attachedTo != 0 ? Make.HeldLayer : 0;
                byte model = kind == Kind.Model ? r.ReadByte() : (byte)0;
                var look = (Looks.Kind)r.ReadByte();
                bool shadows = r.ReadBoolean(), solid = Looks.Solid(look);
                int gloss = solid ? r.ReadByte() : -1, metal = solid ? r.ReadByte() : -1;
                var mf = e.go.GetComponent<MeshFilter>();
                if (kind == Kind.Model && (mf.sharedMesh == null || model != e.model))
                {
                    e.model = model;
                    mf.sharedMesh = NightModels.Get((NightModels.Id)model);
                }
                if (look != e.look)
                {
                    e.look = look;
                    e.gloss = e.metal = -1;
                    if (e.rend.sharedMaterial != null && e.rend.sharedMaterial != e.litMaterial) Object.Destroy(e.rend.sharedMaterial);
                    e.rend.material = Looks.New(look, color);
                    if (look != Looks.Kind.Lit) Looks.WhiteVertices(e.go);
                }
                e.rend.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                e.rend.receiveShadows = solid;
                if (solid && (gloss != e.gloss || metal != e.metal))
                {
                    e.gloss = gloss; e.metal = metal;
                    e.rend.material.SetFloat("_Glossiness", gloss / 255f);
                    e.rend.material.SetFloat("_Metallic", metal / 255f);
                }
            }
            else if (kind == Kind.Sprite)
            {
                byte shape = r.ReadByte();
                e.sprite.sprite = shape == 1 ? Make.Circle : shape == 2 ? Make.Triangle : Make.Square;
                e.sprite.sortingOrder = r.ReadInt16();
                e.sprite.flipX = r.ReadBoolean();
            }
            else if (kind == Kind.Cam)
            {
                e.cam.nearClipPlane = r.ReadSingle();
                bool ortho = r.ReadBoolean();
                float sizeOrFov = r.ReadSingle();
                var rect = new Rect(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                float depth = r.ReadSingle();
                e.cam.orthographic = ortho;
                if (ortho) e.cam.orthographicSize = sizeOrFov; else e.cam.fieldOfView = sizeOrFov;
                e.cam.rect = rect;
                e.cam.depth = depth;
                e.viewer = r.ReadByte();
                e.lookScale = r.ReadSingle();
                if (e.viewer != 255)
                {
                    // Show only our own player's view, full screen (same rule the host uses for itself).
                    var vr = GameManager.ViewportFor(e.viewer);
                    e.cam.enabled = vr.HasValue && !PlayerView.Shut;
                    if (vr.HasValue) e.cam.rect = vr.Value;
                }
                e.cam.depthTextureMode = (DepthTextureMode)r.ReadByte();
                byte lens = r.ReadByte();
                e.fx.enabled = lens == 1;
                if (lens == 2)
                {
                    if (e.film == null) e.film = e.go.AddComponent<NightFilm>();
                    e.film.Player = e.viewer;
                }
                if (e.film != null) e.film.enabled = lens == 2;
                if (lens == 1)
                {
                    e.fx.Set(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    e.fx.Rush = r.ReadSingle(); e.fx.Grain = r.ReadSingle(); e.fx.Fringe = r.ReadSingle(); e.fx.Shafts = r.ReadSingle(); e.fx.Occlusion = r.ReadSingle();
                    e.fx.ShaftsFrom = ReadV3(r);
                    Vector3 dark = ReadV3(r), light = ReadV3(r);
                    e.fx.Dark = new Color(dark.x, dark.y, dark.z);
                    e.fx.Light = new Color(light.x, light.y, light.z);
                }
            }
            else if (kind == Kind.Voxels) e.voxels.Read(r);
            else if (kind == Kind.Sculpted)
            {
                e.go.layer = attachedTo != 0 ? Make.HeldLayer : 0;
                e.sculpted.Read(r, color);
            }
            else if (kind == Kind.Scenery)
            {
                int seed = r.ReadInt32();
                if (!e.grown) { e.grown = true; e.go.AddComponent<NightScenery>().Grow(seed); }
            }
            else if (kind == Kind.Art)
            {
                var art = (Art)r.ReadByte();
                int which = r.ReadInt32();
                if (e.art.Art != art || e.art.Which != which || !e.art.Renderer) e.art.Become(art, which);
                e.art.Live = r.ReadSingle();
                e.art.Shadows = (UnityEngine.Rendering.ShadowCastingMode)r.ReadByte();
            }
            else
            {
                e.light.intensity = r.ReadSingle();
                e.light.range = r.ReadSingle();
                e.light.spotAngle = r.ReadSingle();
                e.light.shadows = r.ReadBoolean() ? LightShadows.Soft : LightShadows.None;
                e.light.cullingMask = r.ReadBoolean() ? ~0 : ~(1 << Make.HeldLayer);
            }
        }

        foreach (var e in entities.Values)
        {
            var shown = e.art ? e.art.Renderer : e.sculpted ? e.sculpted.Renderer : e.rend;
            if (shown && shown.enabled == e.hidden) shown.enabled = !e.hidden;
        }

        stale.Clear();
        foreach (var kv in entities) if (kv.Value.seen != frame) stale.Add(kv.Key);
        foreach (var id in stale) { Dispose(entities[id]); entities.Remove(id); }
    }

    /// <summary>Takes everything down.</summary>
    public void Clear()
    {
        foreach (var e in entities.Values) Dispose(e);
        entities.Clear();
    }

    static void Dispose(Entity e)
    {
        if (e.rend != null && e.rend.sharedMaterial != null && e.rend.sharedMaterial != e.litMaterial) Object.Destroy(e.rend.sharedMaterial); // its own copy
        Object.Destroy(e.go);
    }

    /// <summary>Glide visuals toward the latest snapshot so 30 Hz updates look smooth.</summary>
    /// <param name="lookOffset">Joiner's own look input not yet applied by the host (yaw, pitch degrees).</param>
    public void Smooth(float dt, Vector2 lookOffset)
    {
        float k = 1f - Mathf.Exp(-25f * dt);
        foreach (var e in entities.Values)
        {
            if (e.attachedTo != 0) continue;
            var t = e.go.transform;
            var rot = Quaternion.Slerp(t.rotation, e.rot, k);
            if (e.viewer == 1 && e.cam != null)
                rot = Quaternion.AngleAxis(lookOffset.x * e.lookScale, Vector3.up) * e.rot * Quaternion.Euler(-lookOffset.y * e.lookScale, 0, 0); // instant aim
            t.SetPositionAndRotation(Vector3.Lerp(t.position, e.pos, k), rot);
        }
        foreach (var e in entities.Values)
        {
            if (e.attachedTo == 0) continue;
            if (entities.TryGetValue(e.attachedTo, out var parent))
            {
                var pt = parent.go.transform;
                e.go.transform.SetPositionAndRotation(pt.TransformPoint(e.localPos), pt.rotation * e.localRot);
            }
            else e.go.transform.SetPositionAndRotation(e.pos, e.rot);
        }
    }

    Entity Create(Kind kind)
    {
        var e = new Entity { kind = kind, color = new Color32(0, 0, 0, 0) };
        switch (kind)
        {
            case Kind.Sprite:
                e.go = new GameObject("Sprite");
                e.sprite = e.go.AddComponent<SpriteRenderer>();
                e.sprite.sprite = Make.Square;
                break;
            case Kind.Cam:
                e.go = new GameObject("Camera");
                e.cam = e.go.AddComponent<Camera>();
                e.cam.clearFlags = CameraClearFlags.SolidColor;
                e.cam.allowHDR = true;
                e.fx = e.go.AddComponent<PostFx>();
                break;
            case Kind.Voxels:
                e.go = new GameObject("Voxels");
                e.voxels = e.go.AddComponent<VoxelView>();
                break;
            case Kind.Art:
                e.go = new GameObject("Art");
                e.art = e.go.AddComponent<ArtModel>();
                break;
            case Kind.Sculpted:
                e.go = new GameObject("Model");
                e.sculpted = e.go.AddComponent<Model>();
                break;
            case Kind.Scenery:
                e.go = new GameObject("Scenery");
                break;
            case Kind.Model:
                e.go = new GameObject("Model");
                e.go.AddComponent<MeshFilter>();
                e.rend = e.go.AddComponent<MeshRenderer>();
                e.look = (Looks.Kind)255; // none yet
                break;
            case Kind.Sun:
            case Kind.Lamp:
            case Kind.Spot:
                e.go = new GameObject("Light");
                e.light = e.go.AddComponent<Light>();
                e.light.type = kind == Kind.Sun ? LightType.Directional : kind == Kind.Spot ? LightType.Spot : LightType.Point;
                break;
            default:
                e.go = Make.Shape((PrimitiveType)System.Enum.Parse(typeof(PrimitiveType), kind.ToString()));
                Make.StripCollider(e.go);
                e.rend = e.go.GetComponent<Renderer>();
                e.litMaterial = e.rend.sharedMaterial;
                break;
        }
        e.go.transform.SetParent(root, false);
        return e;
    }

    // ------------------------------------------------------------- serialization helpers

    public static void WriteColor(BinaryWriter w, Color c)
    {
        Color32 c32 = c;
        w.Write(c32.r); w.Write(c32.g); w.Write(c32.b); w.Write(c32.a);
    }

    public static Color32 ReadColor(BinaryReader r) => new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte());

    static byte ToByte(float f) => (byte)Mathf.RoundToInt(Mathf.Clamp01(f) * 255f);
    static void WriteV3(BinaryWriter w, Vector3 v) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
    static Vector3 ReadV3(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
    static void WriteQ(BinaryWriter w, Quaternion q) { w.Write(q.x); w.Write(q.y); w.Write(q.z); w.Write(q.w); }
    static Quaternion ReadQ(BinaryReader r) => new Quaternion(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
}
