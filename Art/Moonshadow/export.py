"""Makes the models, one FBX each, in Assets/Resources/Moonshadow:

    python3 export.py              all of them, four at a time
    python3 export.py Dojo Katana  only these
"""
import subprocess, sys, time


def make(n):
    from base import kit, bpy, os, OUT, WORK
    import village, places, things, ninja
    all_ = {**village.ALL, **places.ALL, **things.ALL, **ninja.ALL}
    t = time.time()
    kit.clear()
    model = all_[n]()
    model.name = n
    root, meshes = model.objects()
    if hasattr(model, 'rig'): model.rig(meshes)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(WORK, n + '.blend'), compress=True)
    kit.export(n, [root] + meshes)
    print(f'{n:12} {model.faces():6} triangles  {os.path.getsize(os.path.join(OUT, n + ".fbx")) >> 10:5} KB  {time.time() - t:4.0f} s  ' + ' '.join(o.name for o in meshes), flush=True)


if __name__ == '__main__':
    names = sys.argv[1:]
    if not names:
        import village, places, things, ninja
        names = [*village.ALL, *places.ALL, *things.ALL, *ninja.ALL]
    if len(names) == 1: make(names[0]); sys.exit()
    running = []
    for n in names:
        while len([p for p in running if p.poll() is None]) >= 4: time.sleep(.1)
        running.append(subprocess.Popen([sys.executable, __file__, n]))
    sys.exit(max(p.wait() for p in running))
