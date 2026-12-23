"""按本机实查的sourceID导出弓箭Sprite/AnimationClip，无类型树生成器。"""
import argparse
import json
from pathlib import Path
from 准备弓箭美术 import Exporter

# Adapter IDs verified against the three Yi shooter prefabs and their emit edges.
# These are references, never embedded images, curves or source layout exports.
SPRITES=(4170,4640,3288,4796,5379,4749,4961,4063,5559,4015,5136,3554,3214,4574,
    3328,5994,5960,2982,2762,2998,5533,3641,3405,3167,5924,6156,6188,6128,5990,
    2812,2676,2945,6003,5963,5961,6167,5976,2886,2788,3001,3036,5673,5764,5712,
    3098,5816,5861,5890,5779,2734,2716,4914,3509,4689,4158,5604,4279,5623,5105,
    3772,4783,5834,3064)
CLIPS={2323:'NormalArrow Shoot',1817:'explode',2326:'ExplosionDamage',
    2341:'02_Destroying View_Prototype',2340:'01_Shoot View_Prototype',
    2342:'03_Reflected View_Prototype',2343:'04_Jump View_Prototype',2344:'Destroying Logic',
    2347:'Shoot Logic',2346:'Reflected Logic',2345:'Jump Logic',2290:'boom',
    2289:'Explosion Corpse_ForGrenadeThrower',2328:'ExplodingArrow Shoot',
    2334:'[Base] Chasing Lv3',2330:'01_Shoot View Chasing Arrow',2332:'ChasingArrow_Shooter'}
MODES=(('Cloud',62307,4170,'NormalArrow'),('Explosion',62310,3214,'ExplodingArrow O_0'),
    ('Tracking',62313,3064,'ChasingArrow_0'))

def main():
    p=argparse.ArgumentParser(description=__doc__);p.add_argument('game',type=Path);p.add_argument('output',type=Path)
    args=p.parse_args()
    ex=Exporter(args.game,args.output)
    def obj(identifier,kind,name=None):
        o=ex.file.objects[identifier]
        if o.type.name!=kind or (name is not None and o.peek_name()!=name):
            raise ValueError('弓箭sourceID或版本不匹配: '+str(identifier))
        return o
    for identifier in SPRITES:ex.sprite(obj(identifier,'Sprite'))
    for identifier,name in CLIPS.items():ex.animation(obj(identifier,'AnimationClip',name))
    modes=[]
    for name,ability,identifier,sprite_name in MODES:
        obj(identifier,'Sprite',sprite_name)
        modes.append({'name':name,'source_ability':ability,'main_sprite':'resources.assets:'+str(identifier)})
    result={'schema':1,'source':'Local Nine Sols resources.assets: pinned sourceID adapter',
        'modes':modes,'images':list(ex.images.values()),'clips':list(ex.clips.values()),
        'limitations':['Source IDs were verified from shooter prefab/emit references during development; runtime does not regenerate MonoBehaviour type trees.',
            'Sprites and streamed sprite curves are read from the local source, not embedded in the adapter.',
            'TSV exposes the first sprite track only. Materials, meshes, particles, FSM and full scene composition are not baked.']}
    if len(result['images'])!=63 or len(result['clips'])!=17:raise ValueError('弓箭静态资源数量不匹配')
    (args.output/'弓箭资源.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
    rows=['NW-BOW-1']
    for image in result['images']:
        rows.append('\t'.join(map(str,['I',image['key'],image['file'],image['width'],image['height'],*image['cropped_pivot_normalized']])))
    for i,mode in enumerate(modes):rows.append('\t'.join(map(str,['M',i,mode['main_sprite']])))
    for clip in result['clips']:
        rows.append('\t'.join(map(str,['C',clip['key'],clip['duration'],int(clip['loop'])])))
        for frame in (clip['sprite_tracks'][0]['frames'] if clip['sprite_tracks'] else []):
            rows.append('\t'.join(map(str,['F',frame['time'],frame['sprite']])))
    (args.output/'弓箭资源.tsv').write_text('\n'.join(rows),encoding='utf-8')
    print(json.dumps({'bow_images':len(ex.images),'bow_clips':len(ex.clips)},ensure_ascii=False))

if __name__=='__main__':main()
