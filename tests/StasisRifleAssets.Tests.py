"""Integration checks against both local game installations; requires UnityPy."""
import copy
import math
import pathlib
import sys

sys.path.insert(0, str(pathlib.Path('.decompiled/asset-inspection').resolve()))
import UnityPy

def same(a, b):
    # Native locomotion blend trees contain intentional NaNs. Treat matching
    # NaNs as equivalent rather than flagging them as a changed state.
    def canonical(value):
        if isinstance(value, float) and math.isnan(value): return '<NaN>'
        if isinstance(value, dict): return {k: canonical(v) for k, v in value.items()}
        if isinstance(value, (list, tuple)): return [canonical(v) for v in value]
        return value
    return canonical(a) == canonical(b)

root = pathlib.Path(r'C:\Program Files (x86)\Steam\steamapps\common')
patched = UnityPy.load('Assets/StasisRifleAnimations.bundle')
bz = UnityPy.load(str(next((root / 'SubnauticaZero/SubnauticaZero_Data/StreamingAssets/aa/StandaloneWindows64').glob('main.unity_*.bundle'))))
sn = UnityPy.load(str(next((root / 'Subnautica/Subnautica_Data/StreamingAssets/aa/StandaloneWindows64').glob('main.unity_*.bundle'))))

def controller(env):
    return next(o for o in env.objects if o.type.name == 'AnimatorController' and
                ('player_view' in o.read().m_Name or o.read().m_Name == 'InferiusStasisRiflePlayerController'))

def states(tree):
    names = dict(tree['m_TOS'])
    return {names.get(s['data']['m_FullPathID'], ''): s['data']
            for machine in tree['m_Controller']['m_StateMachineArray']
            for s in machine['data']['m_StateConstantArray']}

result, original, source = controller(patched), controller(bz), controller(sn)
restored, baseline, donor = result.read_typetree(), original.read_typetree(), source.read_typetree()
restored_states, original_states, source_states = states(restored), states(baseline), states(donor)
assert restored_states.keys() == original_states.keys()
restored_count = 0
bz_bone_paths = set()
for obj in original.assets_file.objects.values():
    if obj.type.name == 'AnimationClip' and obj.read().m_Name == 'propulsion_idle':
        bz_bone_paths.update(b['path'] for b in obj.read_typetree()['m_ClipBindingConstant']['genericBindings'])
assert bz_bone_paths
for name, state in restored_states.items():
    before = original_states[name]
    if name.startswith('both.stunrifle.') and source_states[name]['m_BlendTreeConstantArray']:
        donor_state = source_states[name]
        assert before['m_BlendTreeConstantArray'] == []
        node = state['m_BlendTreeConstantArray'][0]['data']['m_NodeArray'][0]['data']
        donor_node = donor_state['m_BlendTreeConstantArray'][0]['data']['m_NodeArray'][0]['data']
        ref = restored['m_AnimationClips'][node['m_ClipID']]
        donor_ref = donor['m_AnimationClips'][donor_node['m_ClipID']]
        assert ref['m_FileID'] == donor_ref['m_FileID'] == 0
        # Exact native clip data, including bone curves and events. Both games
        # use generic clips with matching player bone paths, not humanoid retargeting.
        assert result.assets_file.objects[ref['m_PathID']].get_raw_data() == source.assets_file.objects[donor_ref['m_PathID']].get_raw_data()
        clip = source.assets_file.objects[donor_ref['m_PathID']].read_typetree()
        assert {b['path'] for b in clip['m_ClipBindingConstant']['genericBindings']} <= bz_bone_paths, name
        comparable = copy.deepcopy(state)
        comparable['m_BlendTreeConstantIndexArray'] = before['m_BlendTreeConstantIndexArray']
        comparable['m_BlendTreeConstantArray'] = before['m_BlendTreeConstantArray']
        assert same(comparable, before), name
        restored_count += 1
    else:
        assert same(state, before), name
assert restored_count == 8
assert restored['m_Controller']['m_LayerArray'] == baseline['m_Controller']['m_LayerArray']
assert restored['m_StateMachineBehaviours'] == baseline['m_StateMachineBehaviours']
assert restored['m_TOS'] == baseline['m_TOS']
assert restored['m_AnimationClips'][:len(baseline['m_AnimationClips'])] == baseline['m_AnimationClips']
for ref in baseline['m_AnimationClips']:
    if ref['m_FileID'] == 0 and ref['m_PathID']:
        assert result.assets_file.objects[ref['m_PathID']].get_raw_data() == original.assets_file.objects[ref['m_PathID']].get_raw_data()
bundle = next(o for o in patched.objects if o.type.name == 'AssetBundle')
assert bundle.path_id == 1
assert bundle.read_typetree()['m_Container'][0][1]['asset']['m_PathID'] == result.path_id
from PIL import Image
rifle = UnityPy.load(str(next((root / 'Subnautica/Subnautica_Data/StreamingAssets/aa/StandaloneWindows64').glob('stasisrifle.prefab_*.bundle'))))
illum = next(o for o in rifle.objects if o.type.name == 'Texture2D' and o.read().m_Name == 'stasis_rifle_illum')
assert Image.open('Assets/StasisRifleIllum.png').tobytes() == illum.read().image.tobytes()
print(f'PASS: 8 byte-identical SN clips restored; {len(original_states)} BZ states, all original local clips, layers, behaviours and original illumination mask preserved.')
