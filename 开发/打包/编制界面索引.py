"""Developer-only compiler for the local reader's numeric UI bindings.

Input is a known good menu cache. No art, descriptions, save values, user
locations, localization tables or sound data belong in the output.
"""
import base64
import sys
from collections import Counter
from pathlib import Path


def decode(s):
    return base64.b64decode(s).decode('utf-8')


def encode(s):
    return base64.b64encode(s.encode('utf-8')).decode('ascii')


def compile_index(cache):
    def rows(name):
        return [line.split('\t') for line in (cache/name).read_text('utf-8-sig').splitlines()]
    menu=rows('原生菜单.tsv')
    names={'Viewport','Image','尚未获得','BG','Line','activated highlight','Outline2',
           'ViewedMark','ViewedMark with Condition','[placeholder] equipped mark',
           'SkillActivate','Activated','Activated Black','Cursor'}
    for row in menu:
        if row[0] in ('V','K'):
            names.update(decode(row[2 if row[0]=='V' else 4]).split('/'))
    labels={3529:'返回',3531:'切换',3540:'身法',3561:'确认',3569:'未习得前置',3577:'碎片不足',
            3588:'长按解锁',3598:'已习得',3639:'算力',3756:'切换玉石',3847:'算力充足',
            3866:'切换玉石',4315:'返回',4317:'卸下',4325:'返回',4327:'装配',4343:'玉石',4364:'确认'}
    buf=[]
    for row in menu:
        kind=row[0]
        if kind=='A':
            continue
        if kind=='R':
            name=decode(row[3])
            if row[1]=='3633':name='[Jade 玉]'
            elif row[1]=='2314':name='[經絡]'
            elif name not in names and 'equip' not in name.lower():name='node'+row[1]
            row[3]=encode(name)
        elif kind=='T':
            row[2]=encode(labels.get(int(row[1]),''))
        elif kind not in ('NW-UI-1','META','I','S','J','K','C','V'):
            raise ValueError('Unknown menu entry '+kind)
        buf.append(row)
    buf.extend(row for row in rows('原作HUD.tsv') if row[0] in ('NW-HUD-1','P'))
    counts=Counter(r[0] for r in buf)
    for k,n in [('S',36),('J',28),('R',2051),('T',42),('P',123),('K',336)]:
        if counts[k]!=n:raise ValueError((k,counts[k]))
    return ''.join('\t'.join(row)+'\n' for row in buf)


if __name__=='__main__':
    cache=Path(sys.argv[1])
    data=compile_index(cache)
    Path(__file__).with_name('OfflineLayout.tsv').write_bytes(data.encode('utf-8'))

