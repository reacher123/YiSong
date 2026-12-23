"""Read local Nine Sols event graphs and export layered PCM cues without modifying the game.

Requires the official wwiser.pyz and vgmstream-cli.exe, supplied explicitly.
All generated data (including proprietary media) belongs in the local cache.
"""
import argparse
import array
import hashlib
import json
import re
import shutil
import subprocess
import sys
import wave
import xml.etree.ElementTree as ET
from pathlib import Path


# Exact event names, not media filename heuristics. These are adapter choices;
# the game-specific animation trigger times must be established separately.
ALIASES = {
    '音源_起跳': 'Player_SFX_Jump_Ground',
    '音源_脚步': 'Player_SFX_FootStep',
    '音源_落地': 'Player_SFX_Land',
    '音源_冲刺': 'Player_SFX_Dash',
    '动作_连击1': 'Player_SFX_Sword_Swing',
    '动作_连击2': 'Player_SFX_Sword_Swing',
    '动作_连击3': 'Player_SFX_Sword_FullSwing',
    '动作_精准格挡': 'Player_SFX_PerfectReflect',
    '动作_格挡': 'Player_SFX_NonPerfectParry',
    '动作_引爆': 'Player_SFX_FooExplodeBase',
    '动作_蓄力反击': 'CharSFX_ChargeParry_Realease',
    '音源_受击': 'Player_SFX_Hurt_Normal',
    '音源_蹬墙跳': 'Player_SFX_WallJump',
    '音源_滑墙': 'Player_SFX_WallSlide_L',
    '音源_蓄力': 'CharSFX_ChargeParry_Charge',
    '音源_蓄满': 'CharSFX_ChargeParry_Hint',
}
EXTRA_EVENTS = {
    'EnemySFX_Hurt_NormalHit','EnemySFX_Hurt_FullHit','EnemySFX_Hurt_ChargeHit',
    'EnemySFX_Hurt_Bow_Penetrate','EnemySFX_Hurt_Bow_Tracking','CharSFX_FooCharge_Hint',
    'Player_SFX_Jump_Air', 'Player_SFX_DownDash', 'Player_SFX_Reflect_Air',
    'Player_SFX_FooAttackSwing', 'Player_SFX_FooExplodeElectric',
    'Player_SFX_PerfectReflect_Sword', 'Player_SFX_PerfectReflect_Bullet',
    'CharSFX_ChargeParry_Success', 'CharSFX_ChargeParry_Cancel',
    'VO_YiAdult_Emotion_DisdainHurt_v1', 'VO_YiAdult_Emotion_DisdainHurt_v2',
    'VO_YiAdult_Emotion_DisdainHurt_v3', 'VO_YiAdult_Emotion_DisdainHurt_v4',
    'VO_YiAdult_Emotion_Struggle_v1', 'VO_YiAdult_Emotion_Struggle_v2',
    'VO_YiAdult_Emotion_Struggle_v3',
}
CHILD_FIELDS = {'ulActionID', 'idExt', 'ulChildID', 'NodeID', 'ulPlayID'}
RANDOM_GROUP = re.compile(r'(group\s*=\s*-R(\d+)>)(\d+)')


def sha(path):
    with path.open('rb') as stream:
        return hashlib.file_digest(stream, 'sha256').hexdigest()


def run(args, cwd):
    process = subprocess.run([str(a) for a in args], cwd=cwd, capture_output=True,
                             creationflags=0x08000000 if sys.platform == 'win32' else 0)
    text = (process.stdout + process.stderr).decode('utf-8', errors='replace')
    if process.returncode:
        raise RuntimeError(text[-5000:])
    return text


def read_graph(path):
    # wwiser dumps one root for each bank; wrap rather than losing other banks.
    document = ET.fromstring('<banks>' + path.read_text(encoding='utf-8') + '</banks>')
    nodes, events = {}, {}
    for bank in document:
        for obj in bank.iter('object'):
            identity = obj.find("field[@name='ulID']")
            if identity is None:
                continue
            identifier = int(identity.get('value'))
            fields = [dict(f.attrib) for f in obj.iter('field')]
            node = {'id': identifier, 'bank': bank.get('filename'),
                    'class': obj.get('name'), 'name': identity.get('hashname'),
                    'fields': fields,
                    'children': sorted({int(f['value']) for f in fields
                                        if f.get('name') in CHILD_FIELDS and f['value'].isdigit()}),
                    'media': [dict(f) for f in fields if f.get('name') == 'sourceID']}
            nodes[identifier] = node
            if node['class'] == 'CAkEvent':
                events[node['name'] or str(identifier)] = identifier
    return nodes, events


def reachable(nodes, identifier):
    pending, found = [identifier], set()
    while pending:
        current = pending.pop()
        if current in found or current not in nodes:
            continue
        found.add(current)
        pending.extend(nodes[current]['children'])
    return sorted(found)


def inspect_pcm(path):
    with wave.open(str(path), 'rb') as w:
        frames, rate, channels = w.getnframes(), w.getframerate(), w.getnchannels()
        width = w.getsampwidth()
        data = w.readframes(frames)
    samples = array.array('h')
    if width == 2:
        samples.frombytes(data)
        if sys.byteorder != 'little':
            samples.byteswap()
    peak = max((abs(x) for x in samples), default=0)
    return {'frames': frames, 'rate': rate, 'channels': channels, 'sample_bytes': width,
            'seconds': frames / rate, 'bytes': path.stat().st_size, 'peak': peak,
            'full_scale_samples': sum(x <= -32768 or x >= 32767 for x in samples),
            'sha256': sha(path),
            'host_compatible': width == 2 and channels <= 2 and 0 < frames <= rate * 10
                               and path.stat().st_size <= 4 * 1024 * 1024}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('game', type=Path)
    parser.add_argument('decoder', type=Path)
    parser.add_argument('wwiser', type=Path)
    parser.add_argument('output', type=Path)
    parser.add_argument('--verify-only', action='store_true')
    args = parser.parse_args()
    out = args.output.resolve()
    out.mkdir(parents=True, exist_ok=True)
    manifest_path = out / '原作声音映射.json'
    if args.verify_only:
        manifest = json.loads(manifest_path.read_text(encoding='utf-8'))
        failures = []
        for item in manifest['pcm']:
            path = out / item['file']
            if not path.exists() or sha(path) != item['sha256']:
                failures.append(item['file'])
            spectrum = out / item['spectrum']
            if not spectrum.exists() or sha(spectrum) != item['spectrum_sha256']:
                failures.append(item['spectrum'])
        for item in manifest.get('alias_files', []):
            path = out / item['file']
            if not path.exists() or sha(path) != item['sha256']:
                failures.append(item['file'])
        for item in manifest['sources']:
            if sha(Path(item['file'])) != item['sha256']:
                failures.append(item['file'])
        if failures:
            raise ValueError('Verification failed: ' + repr(failures))
        print(json.dumps({'verified_pcm': len(manifest['pcm']), 'sources': len(manifest['sources'])}))
        return
    bankdir = args.game.resolve() / 'NineSols_Data/StreamingAssets/Audio/GeneratedSoundBanks/Windows'
    banks = [bankdir / f'{name}.bnk' for name in ('Init', 'CharacterYi', 'Voice_YiAdult', 'Enemy_0_General')]
    if out.is_relative_to(args.game.resolve()):
        raise ValueError('Output must be outside the source game installation')
    spectra, pcm_dir, compat_dir = out / '事件谱', out / '事件音频', out / '兼容音频'
    for folder in (spectra, pcm_dir, compat_dir):
        folder.mkdir(exist_ok=True)
    command = [sys.executable, args.wwiser.resolve(), *banks, '-d', 'xml', '-dn', out / '声音图',
               '-g', '-go', spectra, '-gw', bankdir, '-gwd', '-gv', '1.0']
    (out / '解析日志.txt').write_text(run(command, out), encoding='utf-8')
    nodes, events = read_graph(out / '声音图.xml')
    selected = set(ALIASES.values()) | EXTRA_EVENTS
    manifest = {'schema': 1, 'sources': [
        {'file': str(path), 'sha256': sha(path)}
        for path in [*banks, bankdir / 'SoundbanksInfo.xml', args.decoder.resolve(), args.wwiser.resolve()]],
        'commands': [[str(x) for x in command]], 'events': [], 'pcm': [], 'aliases': [], 'alias_files': [],
        'limitations': [
            'TXTP simulates bank event scripting; it is not the original Wwise runtime.',
            'Original bank delays and layer gains are retained; animation trigger times are not inferred from bank data.',
            'Deterministic variants rotate each random group selection; nested paths and Cartesian combinations are not exhaustively covered and Wwise random probabilities are not reproduced.',
            'FloorType=Default (or Ground when Default is absent) is the compatibility adapter choice; other material spectra remain in the cache.',
            'Voice event names identify real Yi recordings, not verified combat animation triggers; voice is exported separately.',
            'Dynamic RTPCs, spatial propagation, external stop events and game state changes are not reproduced by a static WAV.',
            'Assets longer than 10 seconds or over 4 MiB are recorded but never copied into compatible aliases.',
        ]}
    # Retain full typed graph properties (weights, delay ranges, switches, RTPC,
    # parent IDs, bus IDs) so subsequent runtime integration need not guess.
    graph = {'events': events, 'nodes': list(nodes.values())}
    (out / 'HIRC事件图.json').write_text(json.dumps(graph, ensure_ascii=False, indent=2), encoding='utf-8')
    event_pcm = {}
    for event in sorted(selected):
        identifier = events.get(event)
        ids = reachable(nodes, identifier) if identifier is not None else []
        candidates = sorted(p for p in spectra.glob('*.txtp')
                            if re.split(r' [\[{]', p.stem)[0] == event)
        # A single chosen floor material makes the root adapter predictable.
        preferred = [p for p in candidates if '[FloorType=Default]' in p.stem]
        if not preferred:
            preferred = [p for p in candidates if '[FloorType=Ground]' in p.stem]
        choices = preferred or [p for p in candidates if '[FloorType=' not in p.stem]
        record = {'name': event, 'id': identifier, 'graph_nodes': ids,
                  'media_ids': sorted({int(m['value']) for i in ids for m in nodes[i]['media']}),
                  'available_spectra': [str(p.relative_to(out)) for p in candidates],
                  'status': 'no_playable_spectrum' if not choices else 'exported', 'variants': []}
        manifest['events'].append(record)
        if not choices:
            continue
        template = choices[0].read_text(encoding='utf-8')
        groups = [int(m.group(2)) for m in RANDOM_GROUP.finditer(template)]
        record['random_group_sizes'] = groups
        count = max(groups, default=1)
        event_pcm[event] = []
        for number in range(1, count + 1):
            # Rotate each container selection. Nested paths need not all be
            # audible in this cohort; alternatives are never overlaid together.
            text = RANDOM_GROUP.sub(lambda m: m.group(1) + str(1 + (number - 1) % int(m.group(2))), template)
            spec = spectra / f'{event}__variant{number:02}.txtp'
            spec.write_text(text, encoding='utf-8')
            pcm = pcm_dir / f'{event}__v{number:02}.wav'
            log = run([args.decoder.resolve(), '-i', '-o', pcm, spec], out)
            stats = inspect_pcm(pcm)
            item = {'event': event, 'variant': number, 'file': str(pcm.relative_to(out)),
                    'spectrum': str(spec.relative_to(out)), 'spectrum_sha256': sha(spec),
                    'decoder_layered': 'layout: layered' in log, **stats}
            manifest['pcm'].append(item)
            record['variants'].append(item['file'])
            if stats['host_compatible']:
                event_pcm[event].append(pcm)
        print(event + ': ' + str(count), flush=True)
    for alias, event in ALIASES.items():
        choices = event_pcm.get(event, [])
        files = []
        for number, source in enumerate(choices, 1):
            path = compat_dir / f'{alias}#{number:02}.wav'
            shutil.copyfile(source, path)
            files.append(str(path.relative_to(out)))
            manifest['alias_files'].append({'file': str(path.relative_to(out)), 'sha256': sha(path)})
        if choices:
            path = compat_dir / f'{alias}.wav'
            shutil.copyfile(choices[0], path)
            files.insert(0, str(path.relative_to(out)))
            manifest['alias_files'].append({'file': str(path.relative_to(out)), 'sha256': sha(path)})
        manifest['aliases'].append({'alias': alias, 'event': event, 'files': files,
                                    'trigger_phase': 0, 'trigger_basis': 'adapter_default_not_original_timing'})
    manifest_path.write_text(json.dumps(manifest, ensure_ascii=False, indent=2), encoding='utf-8')
    print(json.dumps({'events': len(manifest['events']), 'pcm': len(manifest['pcm']),
                      'compatible_pcm': sum(x['host_compatible'] for x in manifest['pcm']),
                      'aliases': sum(bool(x['files']) for x in manifest['aliases']),
                      'manifest': str(manifest_path)}, ensure_ascii=False))


if __name__ == '__main__':
    main()
