using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Generic world replication. The host serializes every visible thing under the current scenario
/// (primitive meshes, sprites, cameras, directional lights) each snapshot; the client rebuilds
/// them as plain visuals and smooths their movement. Because of this, scenarios need NO
/// networking code — anything built with Make.* (or Unity primitives) shows up on the client.
///
/// Limits: meshes must be Unity primitives (Cube/Sphere/Capsule/Cylinder/Plane/Quad) and sprites
/// are drawn as Make.Square. Add new kinds here if you bring in custom models or sprites.
/// </summary>
public class Mirror
{
    enum Kind : byte { Cube, Sphere, Capsule, Cylinder, Plane, Quad, Sprite = 10, Cam = 20, Sun = 21 }

    // ------------------------------------------------------------- host side

    public static void Write(BinaryWriter w, Transform root)
    {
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

    static bool WriteEntity(BinaryWriter w, Component c)
    {
        Kind kind;
        Color color;
        switch (c)
        {
            case MeshFilter mf:
            {
                var mr = mf.GetComponent<MeshRenderer>();
                if (mr == null || !mr.enabled || mf.sharedMesh == null || !TryMeshKind(mf.sharedMesh.name, out kind)) return false;
                color = mr.sharedMaterial != null ? mr.sharedMaterial.color : Color.white;
                break;
            }
            case SpriteRenderer sr:
                if (!sr.enabled) return false;
                kind = Kind.Sprite; color = sr.color;
                break;
            case Camera camera:
                if (!camera.enabled) return false;
                kind = Kind.Cam; color = camera.backgroundColor;
                break;
            case Light light:
                if (!light.enabled || light.type != LightType.Directional) return false;
                kind = Kind.Sun; color = light.color;
                break;
            default:
                return false;
        }

        var t = c.transform;
        w.Write(c.GetInstanceID());
        w.Write((byte)kind);
        WriteColor(w, color);
        WriteV3(w, t.position);
        WriteQ(w, t.rotation);
        WriteV3(w, t.lossyScale);

        if (kind == Kind.Cam)
        {
            var cam = (Camera)c;
            w.Write(cam.orthographic);
            w.Write(cam.orthographic ? cam.orthographicSize : cam.fieldOfView);
            var r = cam.rect;
            w.Write(r.x); w.Write(r.y); w.Write(r.width); w.Write(r.height);
            w.Write(cam.depth);
        }
        else if (kind == Kind.Sun)
        {
            w.Write(((Light)c).intensity);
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
        public Light light;
        public Color32 color;
        public Vector3 pos;
        public Quaternion rot;
        public int seen;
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
            var color = ReadColor(r);
            var pos = ReadV3(r);
            var rot = ReadQ(r);
            var scale = ReadV3(r);

            if (!entities.TryGetValue(id, out var e) || e.kind != kind)
            {
                if (e != null) Object.Destroy(e.go);
                e = Create(kind);
                e.go.transform.SetPositionAndRotation(pos, rot);
                entities[id] = e;
            }
            else if ((e.go.transform.position - pos).sqrMagnitude > 25f)
            {
                e.go.transform.SetPositionAndRotation(pos, rot); // teleport, don't glide
            }
            e.seen = frame;
            e.pos = pos;
            e.rot = rot;
            e.go.transform.localScale = scale;

            if (!e.color.Equals(color))
            {
                e.color = color;
                if (e.rend) e.rend.material.color = color;
                if (e.sprite) e.sprite.color = color;
                if (e.cam) e.cam.backgroundColor = color;
                if (e.light) e.light.color = color;
            }

            if (kind == Kind.Cam)
            {
                bool ortho = r.ReadBoolean();
                float sizeOrFov = r.ReadSingle();
                var rect = new Rect(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                float depth = r.ReadSingle();
                e.cam.orthographic = ortho;
                if (ortho) e.cam.orthographicSize = sizeOrFov; else e.cam.fieldOfView = sizeOrFov;
                e.cam.rect = rect;
                e.cam.depth = depth;
            }
            else if (kind == Kind.Sun)
            {
                e.light.intensity = r.ReadSingle();
            }
        }

        stale.Clear();
        foreach (var kv in entities) if (kv.Value.seen != frame) stale.Add(kv.Key);
        foreach (var id in stale) { Object.Destroy(entities[id].go); entities.Remove(id); }
    }

    /// <summary>Glide visuals toward the latest snapshot so 30 Hz updates look smooth.</summary>
    public void Smooth(float dt)
    {
        float k = 1f - Mathf.Exp(-25f * dt);
        foreach (var e in entities.Values)
        {
            var t = e.go.transform;
            t.SetPositionAndRotation(Vector3.Lerp(t.position, e.pos, k), Quaternion.Slerp(t.rotation, e.rot, k));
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
                break;
            case Kind.Sun:
                e.go = new GameObject("Sun");
                e.light = e.go.AddComponent<Light>();
                e.light.type = LightType.Directional;
                e.light.shadows = LightShadows.Soft;
                break;
            default:
                e.go = GameObject.CreatePrimitive((PrimitiveType)System.Enum.Parse(typeof(PrimitiveType), kind.ToString()));
                Make.StripCollider(e.go);
                e.rend = e.go.GetComponent<Renderer>();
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

    static void WriteV3(BinaryWriter w, Vector3 v) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
    static Vector3 ReadV3(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
    static void WriteQ(BinaryWriter w, Quaternion q) { w.Write(q.x); w.Write(q.y); w.Write(q.z); w.Write(q.w); }
    static Quaternion ReadQ(BinaryReader r) => new Quaternion(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
}
