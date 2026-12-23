"""Collect installed distribution notices and an auditable runtime manifest offline."""
import hashlib
from importlib import metadata
import json
from pathlib import Path
import shutil
import sys
import os

repo,stage=map(Path,sys.argv[1:])
target=stage/'third-party';target.mkdir(exist_ok=True)
shutil.copy2(Path(__file__).with_name('许可状态.md'),target/'许可状态.md')
components=[]
for area,root in [('runtime',repo/'临时/读库'),('build',repo/'临时/打包库')]:
    for dist in metadata.distributions(path=[str(root)]):
        name=dist.metadata['Name'];version=dist.version
        dest=target/area/(name+'-'+version);dest.mkdir(parents=True,exist_ok=True)
        source=Path(dist._path)
        notices=[]
        for f in source.rglob('*'):
            if f.is_file() and (any(s in f.name.lower() for s in ('license','copying','notice','authors')) or f.name=='METADATA'):
                rel=f.relative_to(source);out=dest/rel;out.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(f,out)
                notices.append(str(out.relative_to(target)).replace('\\','/'))
        scope='installed-not-bundled' if name.lower().replace('-','_') in ('fmod_toolkit','pyfmodex') else area
        components.append({'name':name,'version':version,'scope':scope,'license':dist.metadata.get('License-Expression') or dist.metadata.get('License'),
            'homepage':dist.metadata.get('Home-page'),'notices':notices})
shutil.copy2(Path(sys.base_prefix)/'LICENSE.txt',target/'Python-LICENSE.txt')
for name in ('COPYING','README.md','USAGE.md'):
    shutil.copy2(repo/'临时/vgmstream-r2168'/name,target/('vgmstream-'+name))
decoder=[]
for f in sorted((repo/'临时/vgmstream-r2168').iterdir()):
    if f.is_file():decoder.append({'file':f.name,'bytes':f.stat().st_size,'sha256':hashlib.sha256(f.read_bytes()).hexdigest()})
for f in (repo/'第三方').glob('*.txt'):shutil.copy2(f,target/f.name)
shutil.copy2(repo/'第三方/vgmstream-r2168.json',target/'vgmstream-source.json')
wwiser=Path(os.environ['LOCALAPPDATA'])/'NineWeave/资源验证/工具/wwiser.pyz'
shutil.copy2(wwiser.with_name('wwiser来源.json'),target/'wwiser-source.json')
shutil.copy2(repo/'开发/工具/wwiser-v20260808-README.md',target/'wwiser-v20260808-README.md')
for f in (repo/'临时/完整读取器/wwiser-modules').rglob('*'):
    if f.is_file() and any(s in f.name.lower() for s in ('license','copying','notice')):
        dest=target/'wwiser'/f.relative_to(repo/'临时/完整读取器/wwiser-modules')
        dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(f,dest)
components.append({'name':'wwiser','version':'v20260808','scope':'runtime',
    'license':'UNSPECIFIED: pinned upstream archive/repository has no LICENSE; see README LEGAL STUFF',
    'sha256':hashlib.sha256(wwiser.read_bytes()).hexdigest(),
    'source':'https://github.com/bnnm/wwiser/releases/download/v20260808/wwiser.pyz'})
result={'schema':1,'python':sys.version,'components':components,'decoder':decoder,
    'decoderLicenseAudit':'Bundled upstream vgmstream COPYING covers vgmstream. Codec DLL license/source notices are tracked separately in 许可状态.md; do not treat this inventory as a completed redistribution audit.',
    'sourceGameAssetsBundled':False}
(target/'manifest.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
