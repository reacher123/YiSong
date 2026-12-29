"""User-initiated local preparation only. Never run at game startup."""
from pathlib import Path
import os, hashlib, sys, shutil, subprocess, tempfile, zipfile
def pick(step, name, location, folder=None):
    from tkinter.filedialog import askopenfilename
    title=f"{step}/5  {name}  |  {location}"
    print(title,flush=True)
    options={}
    if folder is not None and folder.is_dir():
        options["initialdir"]=str(folder)
    path=askopenfilename(title=title,filetypes=[(name,name)],**options)
    if not path: raise SystemExit("Cancelled / 已取消")
    return Path(path)
def verify(path,digest):
    if hashlib.sha256(path.read_bytes()).hexdigest()!=digest:raise ValueError("Wrong version: "+str(path))
def prepare(game,be,hook,ww,vg,base):
    verify(ww,"f4ba1368895adab285f27fa37b142e5da805bcc6fb77e8daba282dac65d89411")
    verify(vg,"692d45070852a35c1fa42726aa3c9de528e44eec925d37d99b1074256b99a229")
    if game.name.lower()!="ninesols.exe" or be.name.lower()!="bepinex.dll" or hook.name.lower()!="winhttp.dll":raise ValueError("Incorrect input")
    for file in [game,hook,be,game.parent/"NineSols_Data/data.unity3d",be.parent/"Mono.Cecil.dll",be.parent/"0Harmony.dll",be.parent/"BepInEx.Preloader.dll"]:
        if not file.is_file():raise FileNotFoundError("Missing / 缺少文件 "+str(file))
    source=Path(__file__).resolve().parent
    system=Path(os.environ["WINDIR"])
    compiler=system/"Microsoft.NET/Framework64/v4.0.30319/csc.exe"
    managed=game.parent/"NineSols_Data/Managed"
    base.mkdir(exist_ok=True,parents=True)
    with tempfile.TemporaryDirectory(prefix="YiSong-") as tmp:
        root=Path(tmp)
        for f in source.iterdir():
            if f.suffix in (".py",".cs"):shutil.copy2(f,root)
        core=root/"BepInEx/core";core.mkdir(parents=True)
        for file in be.parent.glob("*.dll"):shutil.copy2(file,core)
        shutil.copy2(hook,root/"winhttp.dll")
        shutil.copy2(ww,root/"wwiser.pyz")
        decoder=root/"decoder";decoder.mkdir()
        with zipfile.ZipFile(vg) as archive:
            for member in archive.namelist():
                name=Path(member).name
                if name.endswith(".dll") or name in ("COPYING","vgmstream-cli.exe"):
                    (decoder/name).write_bytes(archive.read(member))
        def run(*args):subprocess.run(args,cwd=root,check=True)
        flags=[compiler,"/nologo","/codepage:65001"]
        run(*flags,"/target:library","/r:BepInEx\\core\\Mono.Cecil.dll","NineIsolation.cs")
        names=['mscorlib','System','System.Core','netstandard','Assembly-CSharp','UnityEngine','UnityEngine.CoreModule','UnityEngine.Physics2DModule','UnityEngine.AudioModule','UnityEngine.UI','UnityEngine.UIModule','UnityEngine.InputLegacyModule','UnityEngine.TextRenderingModule','Unity.TextMeshPro','DOTween','UniTask','rcg.rcgmakercore.Runtime','InControl','Newtonsoft.Json','UnityEngine.AnimationModule','UnityEngine.AddressableAssets','Unity.Addressables','Sirenix.OdinInspector.Attributes']
        assemblies=[managed/(name+".dll") for name in names]+[core/"BepInEx.dll",core/"0Harmony.dll"]
        run(*flags,"/target:library","/noconfig","/nostdlib",*["/r:"+str(a) for a in assemblies if a.is_file()],"NineMenu.cs","UiSource.cs","Weave.cs")
        run(*flags,"/r:System.Drawing.dll","Profile.cs")
        print("Reading Nine Sols. Keep both games closed. / 准备本机资源，请勿启动游戏。",flush=True)
        run(root/"Profile.exe",game.parent,sys.executable,base)
        cache=Path((root/"result.txt").read_text("utf-8-sig"))
        shutil.copytree(decoder,cache/"decoder",dirs_exist_ok=True)
        run(root/"Profile.exe","glyph",base/"羿.png")
        temp=base/"paths.new"
        temp.write_text("\n".join(map(str,[game.parent,cache,cache/"combat",cache/"decoder/vgmstream-cli.exe"]))+"\n","utf-8-sig")
        temp.replace(base/"paths.txt")
        print("Ready / 准备完成",base)
def choose_files():
    # Only suggest folders. Users confirm each input, even with a nonstandard Steam library.
    source=Path(__file__).resolve().parent
    loader=next((p for p in source.parents if p.name.lower()=="bepinex"),None)
    game_folder=loader.parent.parent/"Nine Sols" if loader else None
    print("Select one file in each dialog. / 每个窗口选择一个文件，点「打开」进入下一步。",flush=True)
    game=pick(1,"NineSols.exe","Steam > Nine Sols / 九日",game_folder)
    be=pick(2,"BepInEx.dll","BepInEx > core",loader/"core" if loader else None)
    root=be.parent.parent.parent if be.parent.name.lower()=="core" and be.parent.parent.name.lower()=="bepinex" else None
    hook=pick(3,"winhttp.dll","BepInEx x64 package root / 解压后的根目录",root)
    ww=pick(4,"wwiser.pyz","wwiser v20260808 / 下载目录")
    vg=pick(5,"vgmstream-win64.zip","vgmstream r2168 / 保持压缩包",ww.parent)
    return game,be,hook,ww,vg
if __name__=="__main__":
    prepare(*choose_files(),Path(os.environ["LOCALAPPDATA"])/"YiSong/Profile")
