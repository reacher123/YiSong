"""Reject known game assets or unnecessary proprietary runtime from importer."""
import json
from pathlib import Path
import sys
from PyInstaller.archive.readers import CArchiveReader

exe=Path(sys.argv[1]);archive=CArchiveReader(str(exe))
names=sorted(archive.toc)
for name in names:
    lower=name.lower().replace('\\','/')
    if lower.endswith(('.wav','.wem','.bnk','.assets','.tsv','.unity3d')) or lower.endswith('/fmod.dll') or 'assembly-csharp.dll' in lower or 'typetreegeneratorapi' in lower:
        raise ValueError('冻结包含不允许的资源: '+name)
required={'完整读取器.py','读取九日资源.py','原作声音映射.py','原作声音冻结.py','准备原生界面.py','准备原作HUD.py','准备固定弓箭.py','准备弓箭美术.py','wwiser.pyz','third-party/manifest.json'}
# Entry script is stored as Python bytecode without a .py suffix.
normalized={n.replace('\\','/') for n in names}
required.discard('完整读取器.py')
missing=required-normalized
if missing:raise ValueError('冻结包缺少工具: '+repr(missing))
result={'file':str(exe),'bytes':exe.stat().st_size,'entries':names,'noKnownGameAssetEntries':True,'noFmodRuntime':True}
exe.with_suffix('.inventory.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
print('冻结内容核验通过: '+str(len(names))+' entries')
