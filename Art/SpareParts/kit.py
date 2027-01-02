#!/usr/bin/env python3
"""Packs what Spare Parts uses from Model-Storage (github.com/AleonSC/model-storage) into Assets/Resources/SpareParts/Kit.bytes.

    python3 kit.py <folder of model-storage>      needs numpy and Pillow

Every model there is painted from one small palette, so each corner simply gets its colour here: no textures, one material for the
lot. What is far away (the crowd) gets fewer corners. ScrapShop.cs reads it:
    int count, then for each: name (byte length, ascii), int corners, int indices,
    corners * (float3 place, sbyte3 normal, byte 0, byte4 colour), indices * ushort
"""
import io, json, os, struct, sys
import numpy as np
from PIL import Image

NEAR = """music/stage_truss music/stage_light_spot music/stage_speaker_tower music/stage_led_wall music/stage_crowd_barrier sports/stadium_bleachers
jobs/factory_robot_arm jobs/supply_toolbox_open racing/raceway_engine_block """.split()
FIND = "shopfloor_workbench factory_shelf_rack construction_tire_stack power_angle_grinder tool_spanner tool_sledgehammer power_drill supply_toolbox_open".split()
CROWD = "npc_man_big npc_man_casual npc_man_hoodie npc_man_punk npc_man_old npc_woman_casual npc_woman_sporty npc_woman_old npc_woman_winter npc_kid_boy npc_kid_girl worker_clown worker_chef worker_mechanic".split()

TYPES = {5120: np.int8, 5121: np.uint8, 5122: np.int16, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}
WIDE = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4, "MAT4": 16}


def read(path):
    data = open(path, "rb").read()
    size = struct.unpack_from("<I", data, 12)[0]
    doc, blob = json.loads(data[20:20 + size]), data[20 + size + 8:]

    def values(i):
        a = doc["accessors"][i]
        v = doc["bufferViews"][a["bufferView"]]
        t, w = np.dtype(TYPES[a["componentType"]]), WIDE[a["type"]]
        at, step = v.get("byteOffset", 0) + a.get("byteOffset", 0), v.get("byteStride", 0) or t.itemsize * w
        rows = np.lib.stride_tricks.as_strided(np.frombuffer(blob, np.uint8, offset=at), (a["count"], t.itemsize * w), (step, 1))
        out = np.frombuffer(rows.tobytes(), t).reshape(a["count"], w)
        return out / float(np.iinfo(t).max) if a.get("normalized") else out

    def matrix(n):
        if "matrix" in n:
            return np.array(n["matrix"], float).reshape(4, 4).T
        m = np.eye(4)
        x, y, z, w = n.get("rotation", (0, 0, 0, 1))
        m[:3, :3] = np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]]) @ np.diag(n.get("scale", (1, 1, 1)))
        m[:3, 3] = n.get("translation", (0, 0, 0))
        return m

    pictures = []
    for im in doc.get("images", []):
        v = doc["bufferViews"][im["bufferView"]]
        pictures.append(np.array(Image.open(io.BytesIO(blob[v.get("byteOffset", 0):][:v["byteLength"]])).convert("RGB")))
    P, N, C, I, base = [], [], [], [], 0

    def walk(i, m):
        nonlocal base
        n = doc["nodes"][i]
        m = m @ matrix(n)
        if "mesh" in n:
            for p in doc["meshes"][n["mesh"]]["primitives"]:
                at = p["attributes"]
                pos, nor = values(at["POSITION"]).astype(float), values(at["NORMAL"]).astype(float)
                mat = doc["materials"][p["material"]] if "material" in p else {}
                pbr = mat.get("pbrMetallicRoughness", {})
                tint = np.array(pbr.get("baseColorFactor", (1, 1, 1, 1))[:3]) ** (1 / 2.2)
                if "baseColorTexture" in pbr and "TEXCOORD_0" in at:
                    pic = pictures[doc["textures"][pbr["baseColorTexture"]["index"]]["source"]]
                    uv = values(at["TEXCOORD_0"]).astype(float) % 1.0
                    col = pic[np.minimum((uv[:, 1] * pic.shape[0]).astype(int), pic.shape[0] - 1), np.minimum((uv[:, 0] * pic.shape[1]).astype(int), pic.shape[1] - 1)] * tint
                else:
                    col = np.tile(tint * 255, (len(pos), 1))
                glow = max(mat.get("emissiveFactor", (0, 0, 0))) > 0.05
                pos = pos @ m[:3, :3].T + m[:3, 3]
                nor = nor @ np.linalg.inv(m[:3, :3])
                nor /= np.maximum(1e-9, np.linalg.norm(nor, axis=1, keepdims=True))
                idx = values(p["indices"]).reshape(-1, 3).astype(int)
                if np.linalg.det(m[:3, :3]) < 0:
                    idx = idx[:, ::-1]
                P.append(pos); N.append(nor); C.append(np.c_[col, np.full(len(pos), 255 if glow else 90)]); I.append(idx + base)
                base += len(pos)
        for c in n.get("children", []):
            walk(c, m)

    for r in doc["scenes"][doc.get("scene", 0)]["nodes"]:
        walk(r, np.eye(4))
    P, N, C, I = np.vstack(P), np.vstack(N), np.vstack(C), np.vstack(I)
    # Right-handed there, left-handed here: mirrored, and the triangles the other way round. They still face +z.
    P[:, 0] *= -1; N[:, 0] *= -1
    return P, N, C, I[:, ::-1]


def coarser(P, N, C, I, cell):
    """Corners of the same colour that are close together become one."""
    key = np.c_[np.round(P / cell).astype(int), (C[:, :3] / 24).astype(int), np.round(N).astype(int)]
    _, first, to = np.unique(key, axis=0, return_index=True, return_inverse=True)
    to = to.reshape(-1)
    n = len(first)
    count = np.bincount(to, minlength=n)[:, None]
    mean = lambda v: np.stack([np.bincount(to, v[:, k], n) for k in range(v.shape[1])], 1) / count
    P, N, C, I = mean(P), mean(N), mean(C), to[I]
    I = I[(I[:, 0] != I[:, 1]) & (I[:, 1] != I[:, 2]) & (I[:, 0] != I[:, 2])]
    area = np.linalg.norm(np.cross(P[I[:, 1]] - P[I[:, 0]], P[I[:, 2]] - P[I[:, 0]]), axis=1)
    return P, N / np.maximum(1e-9, np.linalg.norm(N, axis=1, keepdims=True)), C, I[area > 1e-7]


def main():
    store = sys.argv[1]
    catalog = json.load(open(os.path.join(store, "catalog.json")))
    catalog = catalog.get("models", catalog)
    out, names = [], NEAR + ["%s/%s" % (catalog[i]["pack"], i) for i in FIND + CROWD]
    for path in dict.fromkeys(names):
        name = path.split("/")[1]
        P, N, C, I = read(os.path.join(store, "packs", path + ".glb"))
        P, N, C, I = coarser(P, N, C, I, 0.065 if name in CROWD else 0.002)
        print("%-24s %5d corners %5d triangles  %s" % (name, len(P), len(I), np.round(P.max(0) - P.min(0), 2)))
        corner = np.zeros(len(P), [("p", "<f4", 3), ("n", "i1", 4), ("c", "u1", 4)])
        corner["p"] = P; corner["n"][:, :3] = np.round(N * 127); corner["c"] = np.clip(np.round(C), 0, 255)
        out.append(bytes([len(name)]) + name.encode() + struct.pack("<ii", len(P), I.size) + corner.tobytes() + I.astype("<u2").tobytes())
    to = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/Resources/SpareParts/Kit.bytes")
    open(to, "wb").write(struct.pack("<i", len(out)) + b"".join(out))
    print("%d KB" % (os.path.getsize(to) // 1024))


main()
