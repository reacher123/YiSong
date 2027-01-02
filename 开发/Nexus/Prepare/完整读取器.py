"""离线读取本机已安装原作；分阶段调用，绝不启动游戏或联网。"""
import argparse
import hashlib
import json
import os
from pathlib import Path
import runpy
import shutil
import sys
import wave

def invoke(script, arguments):
    old = sys.argv
    try:
        sys.argv = [script, *map(str, arguments)]
        runpy.run_path(str(Path(__file__).parent / script), run_name='__main__')
    finally:
        sys.argv = old

def validate(cache, require_remains=True):
    for name in ('角色适配.tsv', '图标来源.json', '原生菜单.tsv', '原作HUD.tsv', 'HUD准备记录.json', '界面准备记录.json', '音效来源.json'):
        if not (cache/name).is_file() or (cache/name).stat().st_size == 0:
            raise ValueError('缓存未完成: ' + name)
    actor=(cache/'角色适配.tsv').read_text(encoding='utf-8').splitlines()
    if actor[0]!='NW-ACTOR-1' or sum(x.startswith('C\t') for x in actor)<190:
        raise ValueError('角色动作不完整')
    for row in actor:
        fields=row.split('\t')
        if fields[0]=='I' and not (cache/fields[1]).is_file():raise ValueError('角色图像缺失')
    layer_path=cache/'原作动作层级.json'
    if not layer_path.is_file() or layer_path.stat().st_size>128*1024*1024:raise ValueError('原作完整层级缓存缺失或过大')
    layers=json.loads(layer_path.read_text(encoding='utf-8'))
    if require_remains:
        parts = layers.get('remains', [])
        images = {x['file'] for x in layers['images']}
        names = {part.get('file') for part in parts}
        if len(parts)!=2 or len(names)!=2 or not names.issubset(images):
            raise ValueError('缺少死亡遗物头部或花的原图引用')
    if not {'SwordCharge/'+name for name in ('Charging','JustCharged','Charged','Released','ExtraCharge')}.issubset({c['name'] for c in layers['clips'] if c.get('tracks')}):
        raise ValueError('缺少乾坤剑独立蓄力轨道')
    for event in ('YeeParrySpark','YeeParryNot Accurate'):
        if not any(c['name']=='Contact/'+event and c.get('sprites') and any(t['kind']=='color_a' for t in c['tracks']) for c in layers['clips']):
            raise ValueError('缺少化解特效 '+event)
    for name in ('FoocharmSprite_stick','FoocharmSprite_loop','FooDot'):
        clip=next((c for c in layers['clips'] if c['name']=='Contact/'+name),None)
        if not clip or not all(clip['sprites']) or not {'sprite','color_a'}.issubset({t['kind'] for t in clip['tracks']}):
            raise ValueError('缺少符纸或气点动画 '+name)
    for lv,count in enumerate((12,12,18,18,14),1):
        clip=next((c for c in layers['clips'] if c['name']=='Contact/Lv'+str(lv)),None)
        if not clip or len(clip['sprites'])!=count or not all(clip['sprites']) or not any(t['kind']=='color_a' for t in clip['tracks']):
            raise ValueError('缺少分级引爆动画 '+str(lv))
    required_contacts={'Contact/YeeAttackHitEnemy','Contact/YeeAttackHitEnemy 1','Contact/FooAttackHit','Contact/JumpKickHit Enemy'}
    for clip in layers['clips']:
        if clip['name'] in required_contacts:
            kinds={t['kind'] for t in clip['tracks']}
            if not {'scale','sprite','enabled' if clip['name']=='Contact/FooAttackHit' else 'color_a'}.issubset(kinds):
                raise ValueError('接触特效曲线不完整 '+clip['name'])
    if not required_contacts.issubset({c['name'] for c in layers['clips'] if c.get('sprites') and c.get('tracks')}):
        raise ValueError('缺少独立接触特效轨道')
    if layers.get('schema')!=2 or layers.get('referenceHeight',0)<=0 or len(layers.get('nodes',[]))<700 or len(layers.get('images',[]))<1000 or len(layers.get('clips',[]))<190:raise ValueError('原作多层动作缓存不完整')
    if any(not (cache/x['file']).is_file() for x in layers['images']):raise ValueError('原作层级图片引用缺失')
    icons=json.loads((cache/'图标来源.json').read_text(encoding='utf-8'))
    if len(icons)<28 or any(not (cache/x['file']).is_file() for x in icons):
        raise ValueError('玉石图标不完整')
    sounds=json.loads((cache/'音效来源.json').read_text(encoding='utf-8'))
    required={'音源_起跳','音源_脚步','音源_落地','音源_冲刺','动作_连击1','动作_连击2','动作_连击3',
        '动作_精准格挡','动作_格挡','动作_引爆','动作_蓄力反击'}
    if not required.issubset({x['action'] for x in sounds}) or any(x['status']!='已解码' for x in sounds):
        raise ValueError('音效不完整')
    for sound in sounds:
        with wave.open(str(cache/(sound['action']+'.wav')), 'rb') as w:
            if w.getnframes()==0 or w.getsampwidth()!=2:raise ValueError('音效格式无效')
    audio_manifest=cache/'原作声音映射/原作声音映射.json'
    if not audio_manifest.is_file():raise ValueError('缺少HIRC事件音效来源')
    audio=json.loads(audio_manifest.read_text(encoding='utf-8'))
    hits={'EnemySFX_Hurt_NormalHit','EnemySFX_Hurt_FullHit','EnemySFX_Hurt_ChargeHit',
          'EnemySFX_Hurt_Bow_Penetrate','EnemySFX_Hurt_Bow_Tracking','CharSFX_FooCharge_Hint'}
    if not hits.issubset({x['event'] for x in audio['pcm'] if x['host_compatible']}):
        raise ValueError('缺少命中或注气事件音频')
    if len(audio['pcm'])<100 or len(audio['events'])<25:raise ValueError('HIRC事件音效不完整')
    for record in audio['pcm']+audio['alias_files']:
        path=audio_manifest.parent/record['file']
        if not path.is_file() or hashlib.sha256(path.read_bytes()).hexdigest()!=record['sha256']:
            raise ValueError('事件音频摘要不匹配: '+record['file'])
    for record in audio['alias_files']:
        path=cache/Path(record['file']).name
        if not path.is_file() or hashlib.sha256(path.read_bytes()).hexdigest()!=record['sha256']:
            raise ValueError('运行音频摘要不匹配: '+path.name)
    bow=json.loads((cache/'弓箭/弓箭资源.json').read_text(encoding='utf-8'))
    if len(bow['images'])!=63 or len(bow['clips'])!=17 or not (cache/'弓箭/弓箭资源.tsv').is_file():
        raise ValueError('弓箭美术缓存不完整')
    if any(not (cache/'弓箭'/image['file']).is_file() for image in bow['images']):raise ValueError('弓箭图像缺失')
    ui=json.loads((cache/'界面准备记录.json').read_text(encoding='utf-8'))
    if ui['rects']<2000 or ui['images']<145 or ui['missing']:
        raise ValueError('原生界面素材不完整: '+str(ui))
    if ui.get('selectionFrames',0)<200:raise ValueError('缺少原作选中动画，请重新准备界面资源')
    if set(ui.get('skillStates',[]))!={'Unknown','Locked','Unlocked','Acquired'}:raise ValueError('缺少原作经络状态，请重新准备界面资源')
    hud=json.loads((cache/'HUD准备记录.json').read_text(encoding='utf-8'))
    if hud['精灵数量']<20 or hud['缺失精灵']:
        raise ValueError('原作HUD素材不完整: '+str(hud))
    rows=(cache/'原生菜单.tsv').read_text(encoding='utf-8').splitlines()
    skills=[r.split('\t') for r in rows if r.startswith('S\t')]
    jades=[r.split('\t') for r in rows if r.startswith('J\t')]
    if len(skills)!=36 or len(jades)!=28 or {int(r[1]) for r in skills}!=set(range(36)) or {int(r[1]) for r in jades}!=set(range(28)):
        raise ValueError('原生菜单交互绑定缺失或版本不匹配')
    for row in rows:
        fields=row.split('\t')
        if fields[0]=='A' and not (cache/fields[2]).is_file():raise ValueError('原生界面图像缺失')
    return {'clips':sum(x.startswith('C\t') for x in actor),'layerClips':len(layers['clips']),'layerNodes':len(layers['nodes']),'layerImages':len(layers['images']),'icons':len(icons),'sounds':len(sounds),'ui':ui,'hud':hud}

def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('--game',type=Path)
    p.add_argument('--output',type=Path)
    p.add_argument('--layout',type=Path,help='实机隔离会话的原生经络布局.tsv')
    p.add_argument('--phase',choices=('media','ui','all','validate','notices'),default='all')
    a=p.parse_args()
    runtime=Path(__file__).parent
    if a.phase=='notices':
        print((runtime/'third-party/manifest.json').read_text(encoding='utf-8'));return
    if a.output is None:p.error('需要 --output')
    a.output=a.output.resolve();a.output.mkdir(parents=True,exist_ok=True)
    if a.phase!='validate':
        if a.game is None:p.error('需要 --game')
        a.game=a.game.resolve()
        if not (a.game/'NineSols_Data/data.unity3d').is_file():raise ValueError('未找到本机九日资源')
        if a.output.is_relative_to(a.game):raise ValueError('缓存必须放在原作安装目录以外')
    ready=a.output/'完整准备完成.json'
    if a.phase in ('media','all'):
        ready.unlink(missing_ok=True)
        invoke('读取原作层级.py',[a.game/'NineSols_Data/data.unity3d',a.output])
        actor=json.loads((a.output/'原作动作层级.json').read_text(encoding='utf-8'))
        for name,count in [('GrappleFlying',4),('GrappleHitHookSpin',1)]:
            clip=next((v for v in actor['clips'] if v['name']=='Contact/'+name),None)
            track=next((v for v in clip['tracks'] if v['node']==0 and v['kind']=='sprite'),None) if clip else None
            if not track or len(set(track['values']))<count:
                raise ValueError('钩索动画不完整 '+name)
            for i in set(track['values']):
                if not (a.output/clip['sprites'][round(i)]).is_file():
                    raise ValueError('缺少钩索特效 '+name)
        del actor
        invoke('读取九日资源.py',[a.game/'NineSols_Data/data.unity3d','--assets',
            '--entry','resources.assets','--entry','sharedassets0.assets',
            '--entry','globalgamemanagers.assets','--entry','Resources/unity_builtin_extra',
            '--player-cache',a.output,'--clip','*','--icons',a.output,'--out',a.output/'来源索引.json'])
        invoke('准备固定弓箭.py',[a.game,a.output/'弓箭'])
        invoke('读取战斗轨道.py',[a.game,a.output/'combat'])
        import contextlib
        with (a.output/'icons.txt').open('w',encoding='utf-8') as stream, contextlib.redirect_stdout(stream):
            invoke('读取箭槽.py',[a.game])
        audio=a.output/'原作声音映射'
        invoke('原作声音冻结.py',[a.game,runtime/'decoder/vgmstream-cli.exe',runtime/'wwiser.pyz',audio])
        for wav in (audio/'兼容音频').glob('*.wav'):
            shutil.copyfile(wav,a.output/wav.name)
        shutil.copyfile(audio/'音效来源.json',a.output/'音效来源.json')
    if a.phase in ('ui','all'):
        ready.unlink(missing_ok=True)
        if a.layout is None:p.error('界面阶段需要 --layout')
        for name in ('原生经络布局.tsv','原生玉石布局.tsv','原生菜单绑定.tsv','原生菜单选择.tsv','原作HUD精灵.tsv'):
            if not (a.layout.parent/name).is_file():raise ValueError('缺少隔离导出的 '+name)
        invoke('准备原生界面.py',[a.game,a.layout,a.output])
        invoke('准备原作HUD.py',[a.game,a.layout.parent/'原作HUD精灵.tsv',a.output])
    if a.phase in ('ui','all','validate'):
        ready.unlink(missing_ok=True)
        result=validate(a.output)
        source=a.game/'NineSols_Data/data.unity3d' if a.game else None
        result.update(schema=1,source=str(source) if source else None)
        if source:result['sourceBytes']=source.stat().st_size
        temp=ready.with_suffix('.tmp')
        temp.write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
        os.replace(temp,ready)
        print(json.dumps(result,ensure_ascii=False))

if __name__=='__main__':
    main()
