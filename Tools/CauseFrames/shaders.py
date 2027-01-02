"""Turns the shaders in Assets/Resources/ProbableCause into something that runs without Unity: every pass goes through Unity's own includes, then
glslang and spirv-cross make GLSL of it. Needs glslangValidator and spirv-cross on the path, and UNITY_INCLUDES: the CGIncludes folder of an editor
(Editor/Data/CGIncludes)."""
import json, os, re, subprocess, sys, tempfile

HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.normpath(os.path.join(HERE, '..', '..'))
FOLDER = os.path.join(ROOT, 'Assets', 'Resources', 'ProbableCause')
UNITY = os.environ.get('UNITY_INCLUDES', '/opt/unity/Editor/Data/CGIncludes')
# What Unity sets itself when it compiles for OpenGL 4.5.
ALWAYS = ['SHADER_API_GLCORE=1', 'UNITY_ENABLE_CBUFFER=1', 'SHADER_API_DESKTOP=1', 'SHADER_TARGET=35', 'UNITY_VERSION=60000030', 'UNITY_NO_DXT5nm=1']

# glslang doesn't know how textures were read before Direct3D 10.
NEWER = '''SamplerState any_;
#define sampler2D Texture2D
#define tex2D(s, c) s.Sample(any_, (c).xy)
#define tex2Dlod(s, c) s.SampleLevel(any_, (c).xy, (c).w)
#define tex2Dbias(s, c) s.SampleBias(any_, (c).xy, (c).w)
#define tex2Dgrad(s, c, x, y) s.SampleGrad(any_, c, x, y)
#define tex2Dproj(s, c) s.Sample(any_, (c).xy / (c).w)
'''


def passes(name):
    """[(keywords' name of the pass, its code with the shared part in front, the entry points)]"""
    s = open(os.path.join(FOLDER, name + '.shader')).read()
    shared = '\n'.join(re.findall(r'CGINCLUDE(.*?)ENDCG', s, re.S)); body = s[s.index('SubShader'):] if 'CGINCLUDE' in s else s
    got = []
    for m in re.finditer(r'Pass\s*\{(.*?)CGPROGRAM(.*?)ENDCG', body, re.S):
        mode = re.search(r'"LightMode"\s*=\s*"(\w+)"', m[1]); code = shared + m[2]
        entry = {k: re.search(rf'#pragma {k} (\w+)', code)[1] for k in ('vertex', 'fragment')}
        got.append((mode[1] if mode else 'Always', code, entry))
    return got


def build(name, mode, keywords=(), linear=False):
    """{'vertex': (glsl, reflection), 'fragment': ...}"""
    code, entry = next((c, e) for m, c, e in passes(name) if m == mode)
    code = re.sub(r'#pragma .*', '', code)
    code = re.sub(r'float face : VFACE\) : SV_Target\s*\{', 'bool front : SV_IsFrontFace) : SV_Target {\n float face = front ? 1.0 : -1.0;', code)
    # Nor does it get a whole column of a matrix right.
    code = re.sub(r'(\w+)\._m0(\d)_m1\2_m2\2', lambda m: f'mul({m[1]}, float4({", ".join("1" if str(i) == m[2] else "0" for i in range(4))})).xyz', code)
    code = NEWER + '#include "HLSLSupport.cginc"\n#include "UnityShaderVariables.cginc"\n' + code
    out = {}
    with tempfile.TemporaryDirectory() as d:
        src = os.path.join(d, 'in.hlsl'); open(src, 'w').write(code)
        for kind, short in (('vertex', 'vert'), ('fragment', 'frag')):
            spv = os.path.join(d, short + '.spv')
            define = ALWAYS + list(keywords) + ['SHADER_STAGE_' + kind.upper() + '=1'] + ([] if linear else ['UNITY_COLORSPACE_GAMMA=1'])
            a = subprocess.run(['glslangValidator', '-D', '-V', '-S', short, '-e', entry[kind], '--auto-map-bindings', '--auto-map-locations', '-I' + UNITY, '-I' + FOLDER, *['-D' + x for x in define], '-o', spv, src], capture_output=True, text=True)
            if a.returncode: raise SystemExit(f'{name} {mode} {kind}:\n' + '\n'.join(l for l in a.stdout.splitlines() if 'ERROR' in l)[:3000] + a.stderr[:500])
            glsl = subprocess.run(['spirv-cross', spv, '--version', '450', '--combined-samplers-inherit-bindings'], capture_output=True, text=True)
            if glsl.returncode: raise SystemExit(f'{name} {mode} {kind}: ' + glsl.stderr)
            out[kind] = glsl.stdout, json.loads(subprocess.run(['spirv-cross', spv, '--reflect'], capture_output=True, text=True, check=True).stdout)
    return out


ALL = [('CauseSolid', 'ForwardBase', ('DIRECTIONAL', 'SHADOWS_SCREEN')), ('CauseSolid', 'ForwardBase', ('DIRECTIONAL',)), ('CauseSolid', 'ForwardAdd', ('SPOT', 'SHADOWS_DEPTH')), ('CauseSolid', 'ShadowCaster', ('SHADOWS_DEPTH',)),
       ('CauseSky', 'Always', ()), ('CauseGlass', 'Always', ()), ('CauseCone', 'Always', ()), ('CauseFlare', 'Always', ()), ('CauseMirror', 'Always', ())]

if __name__ == '__main__':
    for name, mode, keys in ALL:
        for linear in (False, True): build(name, mode, keys, linear)
        print('fine:', name, mode, *keys)
