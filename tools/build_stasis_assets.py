"""Build BZ rifle assets from local SN/BZ installs. Requires UnityPy (tested 1.25.4).
Run from the repository root. Game installations are read-only inputs.
"""
import copy
import json
import pathlib
import sys
import argparse

sys.path.insert(0, str(pathlib.Path('.decompiled/asset-inspection').resolve()))
import attrs
import UnityPy

parser = argparse.ArgumentParser()
parser.add_argument('--steam-common', type=pathlib.Path, default=pathlib.Path(r'C:\Program Files (x86)\Steam\steamapps\common'))
ROOT = parser.parse_args().steam_common

def main_env(game, data):
    bundles = ROOT / game / data / 'StreamingAssets/aa/StandaloneWindows64'
    return UnityPy.load(str(next(bundles.glob('main.unity_*.bundle'))))

def controller(env):
    return next(o for o in env.objects if o.type.name == 'AnimatorController' and 'player_view' in o.read().m_Name)

def states(tree):
    names = dict(tree['m_TOS'])
    return {names.get(s['data']['m_FullPathID'], ''): s['data']
            for machine in tree['m_Controller']['m_StateMachineArray']
            for s in machine['data']['m_StateConstantArray']}

sn = main_env('Subnautica', 'Subnautica_Data')
bz = main_env('SubnauticaZero', 'SubnauticaZero_Data')
src, dst = controller(sn), controller(bz)
source, target = src.read_typetree(), dst.read_typetree()
original_size = dst.byte_size
original_clips = len(target['m_AnimationClips'])
a = dst.assets_file
selected = {o.path_id: o for o in a.objects.values() if o.type.name in ('AnimationClip', 'MonoScript')}
selected[dst.path_id] = dst
for p in target['m_StateMachineBehaviours']:
    assert p['m_FileID'] == 0
    selected[p['m_PathID']] = a.objects[p['m_PathID']]
clip_type = next((i, t) for i, t in enumerate(a.types) if t.class_id == 74)
manifest = []
for name, state in states(source).items():
    if not name.startswith('both.stunrifle.') or not state['m_BlendTreeConstantArray']:
        continue
    dest = states(target)[name]
    dest['m_BlendTreeConstantIndexArray'] = copy.deepcopy(state['m_BlendTreeConstantIndexArray'])
    dest['m_BlendTreeConstantArray'] = copy.deepcopy(state['m_BlendTreeConstantArray'])
    for tree in dest['m_BlendTreeConstantArray']:
        for node in tree['data']['m_NodeArray']:
            node = node['data']
            ref = source['m_AnimationClips'][node['m_ClipID']]
            assert ref['m_FileID'] == 0
            obj = src.assets_file.objects[ref['m_PathID']]
            data = obj.get_raw_data()
            clip = obj.read_typetree()
            # Imported clips must not pull objects from Subnautica's scenes.
            def check_refs(value):
                if isinstance(value, dict):
                    if 'm_FileID' in value and 'm_PathID' in value:
                        assert value['m_PathID'] == 0, (name, value)
                    for v in value.values(): check_refs(v)
                elif isinstance(value, (list, tuple)):
                    for v in value: check_refs(v)
            check_refs(clip)
            new_id = 1000000 + len(manifest)
            selected[new_id] = attrs.evolve(obj, assets_file=a, path_id=new_id,
                type_id=clip_type[0], serialized_type=clip_type[1], data=data)
            node['m_ClipID'] = len(target['m_AnimationClips'])
            target['m_AnimationClips'].append({'m_FileID': 0, 'm_PathID': new_id})
            manifest.append({'state': name, 'clip': clip['m_Name'], 'bytes': len(data)})
assert len(manifest) == 8
dst.save_typetree(target)
delta = len(dst.data) - original_size - (len(target['m_AnimationClips']) - original_clips) * 12
target['m_ControllerSize'] += delta
target['m_Name'] = 'InferiusStasisRiflePlayerController'
dst.save_typetree(target)

# Reuse the UnityFS/AssetBundle wrapper of a normal (non-scene) asset bundle.
template_path = next((ROOT / 'SubnauticaZero/SubnauticaZero_Data/StreamingAssets/aa/StandaloneWindows64').glob('stasisrifle.prefab_*.bundle'))
template = UnityPy.load(str(template_path))
bundle_obj = next(o for o in template.objects if o.type.name == 'AssetBundle')
bundle_data = bundle_obj.read_typetree()
bundle_data['m_Name'] = 'inferius_stasis_animations'
bundle_data['m_AssetBundleName'] = 'inferius_stasis_animations'
bundle_data['m_PreloadTable'] = [{'m_FileID': 0, 'm_PathID': i} for i in selected]
bundle_data['m_Container'] = [('assets/inferiusstasisrifleplayercontroller.controller', {
    'preloadIndex': 0, 'preloadSize': len(selected), 'asset': {'m_FileID': 0, 'm_PathID': dst.path_id}})]
bundle_data['m_MainAsset'] = {'preloadIndex': 0, 'preloadSize': 0, 'asset': {'m_FileID': 0, 'm_PathID': 0}}
bundle_data['m_Dependencies'] = []
bundle_data['m_IsStreamedSceneAssetBundle'] = False
bundle_type = copy.deepcopy(bundle_obj.serialized_type)
a.types.append(bundle_type)
bundle_copy = attrs.evolve(bundle_obj, assets_file=a, path_id=1,
    type_id=len(a.types)-1, serialized_type=bundle_type, data=bundle_obj.get_raw_data())
bundle_copy.save_typetree(bundle_data)
selected[bundle_copy.path_id] = bundle_copy
# Cache data before replacing the source objects/readers.
for obj in selected.values():
    if obj.data is None: obj.data = obj.get_raw_data()
a.objects = selected
a.name = 'CAB-7c57b4d390d24c1aa4201b1b621cf901'
wrapper = bundle_obj.assets_file.parent
wrapper.files = {a.name: a}
a.parent = wrapper
output = pathlib.Path('Assets/StasisRifleAnimations.bundle')
output.write_bytes(wrapper.save(packer='lz4'))
pathlib.Path('Assets/StasisRifleAnimations.manifest.json').write_text(json.dumps(manifest, indent=2))
rifle = UnityPy.load(str(next((ROOT / 'Subnautica/Subnautica_Data/StreamingAssets/aa/StandaloneWindows64').glob('stasisrifle.prefab_*.bundle'))))
mask = next(o for o in rifle.objects if o.type.name == 'Texture2D' and o.read().m_Name == 'stasis_rifle_illum')
mask.read().image.save('Assets/StasisRifleIllum.png')
print(output, output.stat().st_size, 'bytes', len(selected), 'objects')
print(json.dumps(manifest, indent=2))
