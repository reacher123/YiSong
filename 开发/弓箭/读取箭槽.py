"""Resolve the installed bow HUD sprites in memory for the local launcher."""
from pathlib import Path
import base64, io, sys
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/"工具"))
from 读取九日资源 import Archive, Segment, UnityPy, EndianBinaryReader

archive = Archive(Path(sys.argv[1])/"NineSols_Data"/"data.unity3d")
env = UnityPy.Environment()
for name, (_, _, kind) in archive.entries.items():
    if not kind & 4:
        env.register_cab(name, EndianBinaryReader(Segment(archive,name)))
file = env.load_file(Segment(archive,"sharedassets0.assets"),name="sharedassets0.assets")
wanted = ["Arrow_"+kind+suffix for kind in ("一般","爆破","追蹤") for suffix in (""," lv2"," lv3")]
found = {}
for obj in file.objects.values():
    if obj.type.name != "Sprite": continue
    key = obj.peek_name()
    if key in wanted and (key not in found or obj.path_id==301):
        found[key] = obj
for name in wanted:
    image = found[name].read().image
    if max(image.size)>1024: raise ValueError(name)
    out=io.BytesIO()
    image.save(out,"PNG")
    print(base64.b64encode(out.getvalue()).decode("ascii"))
