"""Models from the packs of AleonSC/Model-Storage (its GLB library), in Buzz Off's materials and at its size.

    MODEL_STORAGE=~/Model-Storage python3 packs.py     reads everything in LIST again -> packs.npz (which is in git)

pack(name) hands one out as a Model that faces south (-y), as big as it is: ten units to their metre. Their colours are names in one
palette, and those say what a thing is made of here: wood gets a grain, stone a grain of its own, metal shines.
"""
import json, struct, sys
from base import *

FILE = os.path.join(HERE, 'packs.npz')
STORAGE = os.environ.get('MODEL_STORAGE', os.path.expanduser('~/Model-Storage'))
LIST = {
    'farm': '''farm_tool_watering_can farm_tool_wheelbarrow_red farm_tool_gnome farm_tool_flower_pots farm_tool_rubber_boots farm_tool_hose_reel farm_tool_birdhouse farm_tool_birdbath farm_tool_garden_arch farm_tool_spade farm_tool_rake farm_tool_pitchfork
        farm_tool_trowel farm_tool_seed_packet farm_tool_bucket_metal farm_tool_trellis farm_tool_gloves farm_tool_swing_bench farm_tool_pruner farm_tool_basket farm_tool_lawnmower farm_building_shed farm_building_doghouse farm_building_beehive_box farm_building_scarecrow
        farmland_apple_basket farmland_compost farmland_seed_bag crop_sunflower_3 crop_corn_3 crop_tomato_3 crop_lettuce_3 crop_cabbage_3 crop_carrot_3 crop_pumpkin_3 crop_strawberry_3 crop_beet_3''',
    'arcade': '''cabinet_air_hockey cabinet_blue cabinet_purple cabinet_red cabinet_change cabinet_token cabinet_claw cabinet_coin_pusher cabinet_dance cabinet_hoops cabinet_photo cabinet_pinball cabinet_prize_shelf cabinet_racing cabinet_skeeball cabinet_strength cabinet_whack pickup_ticket pickup_trophy pickup_star pickup_heart match_candy_wrapped match_candy_swirl match_candy_bean''',
    'racing': 'raceway_engine_block raceway_helmet raceway_tire_rack raceway_tool_trolley raceway_pit_crew_jack raceway_race_wheel raceway_fuel_rig raceway_trophy_race',
    'interior': 'lamp_neon_open device_arcade_stick',
    'jobs': '''shopfloor_step_ladder shopfloor_table_saw shopfloor_vise shopfloor_welder shopfloor_air_compressor shopfloor_band_saw shopfloor_bench_grinder shopfloor_drill_press shopfloor_engine_hoist shopfloor_extension_reel shopfloor_generator shopfloor_hand_truck shopfloor_sawhorse shopfloor_shop_vac
        shopfloor_work_light supply_battery_pack supply_blueprint_flat supply_blueprint_roll supply_chain_coil supply_duct_tape supply_paint_can_blue supply_paint_can_open supply_paint_can_red supply_paint_tray supply_pegboard supply_rope_coil supply_saw_blade supply_screw supply_nail_pile supply_nut
        supply_spirit_level supply_tape_measure supply_tool_chest supply_toolbox_open supply_wire_spool supply_wood_glue supply_lumber_stack supply_padlock_pair supply_drill_bits supply_sandpaper tool_adjustable_wrench tool_clamp tool_claw_hammer tool_file tool_hacksaw tool_hand_drill tool_handsaw tool_paint_brush tool_paint_roller
        tool_pipe_wrench tool_pliers tool_plunger tool_rubber_mallet tool_scraper tool_screwdriver_flat tool_screwdriver_phillips tool_socket_wrench tool_soldering_iron tool_spanner tool_utility_knife tool_wire_cutters tool_wood_chisel power_drill power_circular_saw power_jigsaw power_sander power_angle_grinder power_leaf_blower''',
    'characters': 'ghost_cute ghost_blue',
    'ocean': 'sea_octopus sea_octopus_purple',
    'creatures': 'dragon_baby dino_brontosaurus dino_stegosaurus bug_bee bug_ladybug bug_snail bug_butterfly_blue bug_butterfly_orange bug_dragonfly bug_ant',
    'animals': 'wild_panda wild_bear wild_fox safari_elephant_baby bird_penguin cat_orange critter_rabbit_white safari_monkey critter_frog critter_hedgehog critter_squirrel bird_robin bird_bluebird bird_duck bird_rubber_duck dog_golden',
    'nature': 'lily_pad_plain lily_pad_lotus lily_pad_flower bush_round bush_flower bush_wide hedge_box flower_daisy_white flower_daisy_yellow flower_daisy_pink flower_rosebush mushroom_red mushroom_brown boulder_medium boulder_small boulder_flat boulder_mossy',
    'themepark': 'ride_mini_golf_windmill fair_claw_prize_bear play_tire_swing play_sandbox play_slide play_swings play_spring_duck circus_balloon_dog circus_juggling_balls fair_popcorn_cart fair_prize_wheel',
    'city': 'street_picnic_table street_vending',
    'food': 'grocery_picnic_basket',
    'vehicles': 'bicycle_kids bicycle_road car_wagon',
    'tabletop': 'toy_ball toy_car toy_dinosaur toy_duck toy_robot toy_rocket toy_plane toy_pinwheel toy_water_gun toy_bucket_spade toy_kite toy_cube_puzzle toy_stacking_rings toy_yoyo toy_drum toy_soldier toy_jack_box toy_slinky casino_stool casino_rope_barrier',
}
# What a colour is made of, by a part of its name: (material, how shiny)
MADE = [('glow_', 'Glow', 0.0), ('screen', 'Glow', 0.0), ('lava', 'Glow', 0.0), ('glass', 'Glass', 0.5), ('wood', 'Grain', 1.0), ('plank', 'Grain', 1.0), ('birch', 'Rough', 1.0), ('bark', 'Rough', 1.0), ('leather', 'Toy', SATIN), ('rubber', 'Toy', RUBBER), ('black', 'Toy', SATIN),
    ('stone', 'Slab', 1.0), ('cobble', 'Slab', 1.0), ('concrete', 'Slab', 1.0), ('slate', 'Slab', 1.0), ('clay', 'Slab', 1.0), ('dirt', 'Ginger', 1.0), ('mud', 'Ginger', 1.0), ('straw', 'Weave', 1.0), ('wheat', 'Toy', MATT), ('leaf', 'Toy', SATIN), ('grass', 'Toy', MATT), ('moss', 'Toy', MATT),
    ('gold', 'Toy', GOLD), ('brass', 'Toy', GOLD), ('bronze', 'Toy', GOLD), ('copper', 'Toy', GOLD), ('iron', 'Toy', IRON), ('gunmetal', 'Toy', IRON), ('rust', 'Toy', RUBBER), ('steel', 'Toy', STEEL), ('silver', 'Toy', STEEL), ('chrome', 'Toy', STEEL), ('', 'Toy', PLASTIC)]


def read(path):
    """Every node's triangles, moved to where they are, as (n, 3, 3), and which colour of the palette each of them has."""
    b = open(path, 'rb').read(); size = struct.unpack('<I', b[12:16])[0]; j = json.loads(b[20:20 + size]); data = b[28 + size:]
    def get(i):
        a = j['accessors'][i]; v = j['bufferViews'][a['bufferView']]; t = {5121: np.uint8, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}[a['componentType']]; w = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}[a['type']]
        off = v.get('byteOffset', 0) + a.get('byteOffset', 0); step = v.get('byteStride') or np.dtype(t).itemsize * w
        return np.lib.stride_tricks.as_strided(np.frombuffer(data, t, offset=off, count=(step * (a['count'] - 1)) // np.dtype(t).itemsize + w), (a['count'], w), (step, np.dtype(t).itemsize)).copy()
    out = {}
    def walk(i, m):
        n = j['nodes'][i]
        if 'matrix' in n: m = m @ Matrix(np.array(n['matrix']).reshape(4, 4).T.tolist())
        else:
            q = n.get('rotation', (0, 0, 0, 1)); s = n.get('scale', (1, 1, 1)); m = m @ Matrix.Translation(n.get('translation', (0, 0, 0))) @ kit.Quaternion((q[3], q[0], q[1], q[2])).to_matrix().to_4x4() @ Matrix.Diagonal((*s, 1))
        if 'mesh' in n:
            for p in j['meshes'][n['mesh']]['primitives']:
                v, uv, f = get(p['attributes']['POSITION']), get(p['attributes']['TEXCOORD_0']), get(p['indices']).reshape(-1, 3).astype(int); k = np.array(m)
                v = v @ k[:3, :3].T + k[:3, 3]; v = np.stack([v[:, 0], -v[:, 2], v[:, 1]], 1); c = uv[f[:, 0]]; o = out.setdefault(n.get('name', 'body'), ([], []))
                o[0].append(v[f]); o[1].append((np.floor(c[:, 1] * 16) * 16 + np.floor(c[:, 0] * 16)).astype(np.uint8))
        for c in n.get('children', ()): walk(c, m)
    for r in j['scenes'][j.get('scene', 0)]['nodes']: walk(r, Matrix.Identity(4))
    return {k: (np.concatenate(v), np.concatenate(c)) for k, (v, c) in out.items()}


_kept, _ready = None, {}


def _open():
    global _kept
    if _kept is None: z = np.load(FILE); _kept = {k: z[k] for k in z.files}
    return _kept


def pack(name, size=10.0, look=None, bevel=0.03, only=None, skip=(), smooth=40, tame=0.9):
    """look: {a colour's name: (material, colour or None, how shiny)}. bevel: rounds the edges off, in units. only, skip: names of its loose parts."""
    key = (name, size, str(look), bevel, str(only), str(skip), smooth)
    if key in _ready: return _ready[key]
    z = _open(); names, cols = z['names'], z['cols']; m = Model(name, house=False)
    for k in [k for k in z if k.startswith(name + '/') and k.endswith('/v')]:
        part = k.split('/')[1]
        if part in skip or (only and part not in only): continue
        v, c = z[k] * size, z[k[:-1] + 'c']; bm = bmesh.new(); at_ = {}; lay = bm.faces.layers.int.new('c')
        for tri, s in zip(np.round(v, 4).tolist(), c.tolist()):
            q = []
            for p in tri:
                p = tuple(p)
                if p not in at_: at_[p] = bm.verts.new(p)
                q.append(at_[p])
            if len(set(q)) == 3:
                try: bm.faces.new(q)[lay] = s
                except ValueError: pass
        bmesh.ops.dissolve_limit(bm, angle_limit=0.02, verts=bm.verts[:], edges=bm.edges[:], delimit={'NORMAL'}, use_dissolve_boundaries=False) if False else None
        if bevel:
            bm.normal_update(); sharp = [e for e in bm.edges if len(e.link_faces) == 2 and 0.5 < e.calc_face_angle(0) < 2.8 and e.link_faces[0][lay] == e.link_faces[1][lay]]
            if sharp: bmesh.ops.bevel(bm, geom=sharp, offset=bevel, segments=1, affect='EDGES', profile=0.5, clamp_overlap=True, material=-1)
        for s in sorted({f[lay] for f in bm.faces}):
            b = bm.copy(); l = b.faces.layers.int['c']; bmesh.ops.delete(b, geom=[f for f in b.faces if f[l] != s], context='FACES'); n = str(names[s]); col = tuple(float(q) for q in cols[s])
            mat, shine = next((a, q) for w, a, q in MADE if w in n); fix = next((v for w, v in (look or {}).items() if w in n), None)
            if mat != 'Glow': grey = 0.3 * col[0] + 0.55 * col[1] + 0.15 * col[2]; col = tuple(min(0.93, max(0.03, grey + (q - grey) * tame)) for q in col)
            if fix: mat, col, shine = fix[0], rgb(fix[1]) if fix[1] else col, fix[2] if len(fix) > 2 else shine
            m.add(b, mat, col, smooth=smooth, alpha=0.0 if mat == 'Glow' else shine)
        bm.free()
    _ready[key] = m; return m


if __name__ == '__main__':
    sys.path.insert(0, os.path.join(STORAGE, 'src')); import palette
    all_ = {'names': np.array([n for n, _, _ in palette._ALL]), 'cols': np.array([[int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)] for _, h, _ in palette._ALL], np.float32)}
    for folder, names in LIST.items():
        for n in names.split():
            for part, (v, c) in read(os.path.join(STORAGE, 'packs', folder, n + '.glb')).items(): all_[f'{n}/{part}/v'] = np.round(v, 4).astype(np.float32); all_[f'{n}/{part}/c'] = c
    np.savez_compressed(FILE, **all_); print(sum(len(n.split()) for n in LIST.values()), 'models', os.path.getsize(FILE) >> 10, 'KB')
