"""User-initiated offline preparation. No game process or save file is opened."""
from pathlib import Path
import hashlib
import os
import shutil
import subprocess
import sys
import tempfile
import zipfile


def pick(step, name, location, folder=None):
    from tkinter.filedialog import askopenfilename
    title=f"{step}/3  {name}  |  {location}"
    print(title,flush=True)
    options={"initialdir":str(folder)} if folder is not None and folder.is_dir() else {}
    path=askopenfilename(title=title,filetypes=[(name,name)],**options)
    if not path:
        raise SystemExit("Cancelled / 已取消")
    return Path(path)


def verify(path, digest):
    if hashlib.sha256(path.read_bytes()).hexdigest()!=digest:
        raise ValueError("Wrong version / 文件版本或校验值不符 "+str(path))


def choose_files():
    # The host loader is installed separately. Never install a loader in Nine Sols.
    source=Path(__file__).resolve().parent
    loader=next((p for p in source.parents if p.name.lower()=="bepinex"),None)
    candidates=[]
    if loader:
        host=loader.parent
        candidates.extend([host.parent/"Nine Sols",host.parent.parent/"Nine Sols"/"Content"])
    for letter in 'CDEFGHIJKLMNOPQRSTUVWXYZ':
        drive=Path(letter+':/')
        candidates.append(drive/"XboxGames"/"Nine Sols"/"Content")
    folder=next((p for p in candidates if (p/"NineSols.exe").is_file()),None)
    print("Select 3 local files. The game will not run. / 依次选择三个文件，不会启动《九日》。",flush=True)
    game=pick(1,"NineSols.exe","Steam or XboxGames > Nine Sols > Content",folder)
    ww=pick(2,"wwiser.pyz","wwiser v20260808 / 下载目录")
    vg=pick(3,"vgmstream-win64.zip","vgmstream r2168 / 保持压缩包",ww.parent)
    return game,ww,vg


def prepare(game,ww,vg,base):
    verify(ww,"f4ba1368895adab285f27fa37b142e5da805bcc6fb77e8daba282dac65d89411")
    verify(vg,"692d45070852a35c1fa42726aa3c9de528e44eec925d37d99b1074256b99a229")
    if game.name.lower()!="ninesols.exe":
        raise ValueError("Choose NineSols.exe / 请选择 NineSols.exe")
    for file in (game,game.parent/"NineSols_Data/data.unity3d",game.parent/"NineSols_Data/Managed/Assembly-CSharp.dll"):
        if not file.is_file():raise FileNotFoundError("Missing / 缺少文件 "+str(file))
    source=Path(__file__).resolve().parent
    index=source if (source/'OfflineLayout.tsv').is_file() else source.parents[1]/'打包'
    compiler=Path(os.environ["WINDIR"])/"Microsoft.NET/Framework64/v4.0.30319/csc.exe"
    base=base.resolve()
    if base.is_relative_to(game.parent.resolve()):raise ValueError("Profile must be outside Nine Sols")
    base.mkdir(exist_ok=True,parents=True)
    with tempfile.TemporaryDirectory(prefix="YiSong-") as tmp:
        root=Path(tmp)
        for f in source.glob('*.py'):
            shutil.copy2(f,root)
        for f in ('PrepareCompleteActor.cs','OfflineLayout.tsv'):
            shutil.copy2(index/f,root/f)
        shutil.copy2(source/'Profile.cs',root)
        shutil.copy2(ww,root/"wwiser.pyz")
        decoder=root/"decoder";decoder.mkdir()
        with zipfile.ZipFile(vg) as archive:
            for member in archive.namelist():
                name=Path(member).name
                if name.endswith(".dll") or name in ("COPYING","vgmstream-cli.exe"):
                    (decoder/name).write_bytes(archive.read(member))
        def run(*args):subprocess.run(args,cwd=root,check=True)
        run(compiler,"/nologo","/codepage:65001","/define:YISONG_PROFILE","/r:System.Drawing.dll",
            "/resource:OfflineLayout.tsv,payload.OfflineLayout.tsv","/out:Profile.exe","Profile.cs","PrepareCompleteActor.cs")
        print("Reading local resources offline / 正在离线读取本机资源。",flush=True)
        run(root/"Profile.exe",game.parent,sys.executable,base)
        cache=Path((root/"result.txt").read_text("utf-8-sig")).resolve()
        if cache.parent!=base or not (cache/'完整准备完成.json').is_file():
            raise ValueError("Incomplete profile / 缓存不完整")
        shutil.copytree(decoder,cache/"decoder",dirs_exist_ok=True)
        # Keep the last working profile until the new cache and title are ready.
        with tempfile.TemporaryDirectory(prefix="ready-",dir=base) as staging:
            staging=Path(staging)
            run(root/"Profile.exe","glyph",staging/"羿.png")
            temp=staging/"paths.new"
            temp.write_text("\n".join(map(str,[game.parent,cache,cache/"combat",cache/"decoder/vgmstream-cli.exe"]))+"\n","utf-8-sig")
            (staging/"羿.png").replace(base/"羿.png")
            temp.replace(base/"paths.txt")
        print("Ready / 准备完成",base)
        return cache


if __name__=="__main__":
    prepare(*choose_files(),Path(os.environ["LOCALAPPDATA"])/"YiSong/Profile")

