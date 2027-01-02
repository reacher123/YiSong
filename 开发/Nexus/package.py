from pathlib import Path
import shutil,sys,subprocess,re,zipfile,tempfile,hashlib
t=Path(__file__).resolve().parent
root=t.parents[1]
import os
os.chdir(root)
v=re.search(r'BepInPlugin\(Id,"[^"]+","([\d.]+)"',Path('开发/Mod.cs').read_text('utf-8-sig')).group(1)
if not re.fullmatch(r'\d+\.\d+\.\d+(?:\.\d+)?',v):raise ValueError(v)
srcs=Path('开发/build.ps1').read_text('utf-8-sig')
srcs=srcs[srcs.index('$src=@'):srcs.index("if($LASTEXITCODE){throw '模组编译失败")]
files=dict()
for x in re.findall(r'(?:开发|临时|\$local|\$native)\\[^"\s\']+\.cs',srcs):
 if Path(x).name in ('Test.cs','Relay.cs'):continue
 files[Path(x).name]=x
if len(files)<26:raise ValueError(files)
d=Path(tempfile.mkdtemp(dir=root/'临时',prefix='Nexus-'))
c=d/'pkg';dest=c/'plugins/YiSong'
prepare=dest/'Prepare'
prepare.mkdir(parents=True)
for script in sorted((t/'Prepare').glob('*.py')):
 shutil.copy2(script,prepare)
shutil.copy2(t/'Prepare'/'Profile.cs',prepare)
for name in ('OfflineLayout.tsv','PrepareCompleteActor.cs'):
 shutil.copy2(root/'开发'/'打包'/name,prepare)
shutil.copy2(t/'icon.png',c/'icon.png')
(c/'README.md').write_text((t/'README.md').read_text('utf8').replace('@VERSION@',v),'utf8')
ch=Path('发布')/v/'GitHub/CHANGELOG.md'
if len(sys.argv)>2:ch=Path(sys.argv[2])
notes=ch.read_text('utf-8-sig')
if v not in notes.splitlines()[0]:raise ValueError(ch)
(c/'CHANGELOG.md').write_text(notes,'utf8')
for lang in ['Zh','En']:
 target=d/lang;target.mkdir(exist_ok=True)
 for name,x in files.items():
  src=Path(x.replace('$local','开发').replace('$native','开发/原生'))
  if lang=='En' and x.startswith('$'):src=Path('临时/English')/name
  if name=='Mod.cs' and '"'+v+'"' not in src.read_text('utf-8-sig'):raise ValueError('Language version mismatch')
  a=src.read_text('utf-8-sig').replace('namespace NineWeave','namespace Yi'+lang).replace('using NineWeave','using Yi'+lang)
  if name=='Mod.cs':
   a=re.sub(r'\[BepInPlugin\(.*?\)\]','',a).replace('class Mod : BaseUnityPlugin {','class Mod : MonoBehaviour {\n        BepInEx.Logging.ManualLogSource Logger {get{return YiProfile.Instance.LogSource;}}\n        BepInEx.Configuration.ConfigFile Config {get{return YiProfile.Instance.Config;}}').replace('InitLocalInstall();','try{InitLocalInstall();}catch(Exception ex){enabled=false;Logger.LogError(ex);return;}')
  a=a.replace('home=Path.GetDirectoryName(Info.Location);','home=YiProfile.Home;').replace('home,"本机路径.txt"','home,"paths.txt"').replace('home,"箭槽.txt"','paths[1],"icons.txt"')
  (target/name).write_text(a,'utf8')
(d/'ProfilePlugin.cs').write_text((t/'ProfilePlugin.cs.in').read_text('utf8').replace('@VERSION@',v),'utf8')
subprocess.run(['pwsh','-NoProfile','-File',str(t/'compile.ps1'),sys.argv[1],str(d)],check=True)
out=Path('发布')/v/'站点更新/Nexus/Files'/('Silk-YiSong-'+v+'.zip')
if len(sys.argv)>3:out=Path(sys.argv[3])
out.parent.mkdir(exist_ok=True,parents=True)
with zipfile.ZipFile(d/'new.zip','w',zipfile.ZIP_DEFLATED,compresslevel=9) as z:
 for f in sorted(c.rglob('*')):
  if not f.is_file():continue
  path=f.relative_to(c).as_posix()
  if path not in ['plugins/YiSong/YiSong.dll','README.md','icon.png','CHANGELOG.md','plugins/YiSong/Prepare/OfflineLayout.tsv'] and not (path.startswith('plugins/YiSong/Prepare/') and f.suffix in ['.cs','.py']):raise ValueError(path)
  if f.suffix=='.py':compile(f.read_bytes(),path,'exec')
  z.write(f,path)
with zipfile.ZipFile(d/'new.zip') as z:
 if z.testzip() or not z.read('plugins/YiSong/YiSong.dll') or not z.read('plugins/YiSong/Prepare/Prepare.py'):raise ValueError('Incomplete package')
os.replace(d/'new.zip',out)
print(out,out.stat().st_size,hashlib.sha256(out.read_bytes()).hexdigest())
