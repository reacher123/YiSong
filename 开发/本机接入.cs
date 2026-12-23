using System;
using System.IO;
using UnityEngine.UI;
using System.Collections.Generic;
using UnityEngine;
using BepInEx.Configuration;
using HarmonyLib;
using System.Reflection;
namespace NineWeave {
 public sealed partial class Mod {
    string home;
    bool pendingMax;
    MenuButton maxButton;
    float menuPoll;
    Sprite avatar;
    static IEnumerable<CodeInstruction> NewSlot(IEnumerable<CodeInstruction> instructions){
        var direct=AccessTools.Method(typeof(UIManager),"StartNewGame",new[]{typeof(bool),typeof(bool)});
        foreach(var c in instructions){
            if(c.Calls(direct)){c.opcode=System.Reflection.Emit.OpCodes.Call;c.operand=AccessTools.Method(typeof(Mod),"ModeOrClassic");}
            yield return c;
        }
    }
    static void ModeOrClassic(UIManager ui,bool steel,bool rush){
        if(!steel&&!rush&&Progress.Campaign)ui.UIGoToPlayModeMenu();else ui.StartNewGame(steel,rush);
    }
    static bool RouteMouse(InControl.MouseBindingSource __instance,ref bool __result){
        if(live&&live.nativeMenu!=null&&live.nativeMenu.CapturingKey){__result=false;return false;}
        var h=HeroController.UnsafeInstance;var p=Active(h);
        if(!p||(HostOwnsInput(h)&&!Running(h))||p.nativeMenu!=null&&p.nativeMenu.HostIsOpen)return true;
        var input=GameManager.UnsafeInstance.inputHandler;if(!input||input.inputActions==null)return true;
        var a=input.inputActions;
        if(!OwnsBinding(a.Cast,__instance)&&!OwnsBinding(a.QuickCast,__instance)&&!OwnsBinding(a.Attack,__instance)&&
           !KeyConfig.IsBoundMouse(__instance.Control.ToString()))return true;
        __result=false;return false;
    }
    // Only substitute ownership reads in movement checks. Save and pickup code sees the original flags.
    static bool BonusMove(PlayerData d){
        return live&&live.enabledMode&&!live.probe&&d!=null&&d==PlayerData.instance&&live.scene==SceneData.instance&&Progress.Maxed;
    }
    static bool HasMove(bool owned){return owned||BonusMove(PlayerData.instance);}
    static IEnumerable<CodeInstruction> MoveChecks(IEnumerable<CodeInstruction> instructions){
        string lookup=null;
        foreach(var c in instructions){
            yield return c;
            // SilksongPrepatcher rewrites ldfld into ldstr + PlayerData getter.
            var key=lookup;lookup=c.operand as string;
            var getter=c.operand as MethodInfo;
            if((key=="hasDash"||key=="hasDoubleJump"||key=="hasHarpoonDash"||key=="hasWalljump")&&getter!=null&&getter.ReturnType==typeof(bool)){
                yield return new CodeInstruction(System.Reflection.Emit.OpCodes.Call,AccessTools.Method(typeof(Mod),"HasMove"));
                continue;
            }
            var member=c.operand as MemberInfo;
            if(member==null)continue;
            var name=member.Name;
            if(name.StartsWith("get_"))name=name.Substring(4);
            if(name!="hasDash"&&name!="hasDoubleJump"&&name!="hasHarpoonDash"&&name!="hasWalljump")continue;
            if(!(member is FieldInfo)&&!(member is MethodInfo))continue;
            if(Environment.GetEnvironmentVariable("NW_MAX_CHECK")=="1")Debug.Log("羿移动判定 "+c);
            yield return new CodeInstruction(System.Reflection.Emit.OpCodes.Call,AccessTools.Method(typeof(Mod),"HasMove"));
        }
    }
    static void LogoUpdated(LogoLanguage __instance){
        if(!live||__instance.name!="LogoTitle")return;
        live.titleOwner=__instance.GetComponent<SpriteRenderer>();
        live.TitleTick();
    }
    void InstallModes(){
        patch.Patch(AccessTools.Method(typeof(LogoLanguage),"SetSprite"),postfix:new HarmonyMethod(typeof(Mod),"LogoUpdated"));
        foreach(string name in new[]{"CanDash","GetCanAirDashCancel","CanDoubleJump","HasHarpoonDash","TryQueueWallJumpInterrupt","IsFacingNearSlideableWall","CanWallJump","CanWallScramble"})
            patch.Patch(AccessTools.Method(typeof(HeroController),name),transpiler:new HarmonyMethod(typeof(Mod),"MoveChecks"));
        patch.Patch(AccessTools.Method(typeof(InControl.MouseBindingSource),"GetState"),prefix:new HarmonyMethod(typeof(Mod),"RouteMouse"));
        if(Progress.Campaign)patch.Patch(AccessTools.DeclaredMethod(typeof(SaveSlotButton),"OnSubmit"),transpiler:new HarmonyMethod(typeof(Mod),"NewSlot"));
        patch.Patch(AccessTools.Method(typeof(StartGameEventTrigger),"StartNewGame"),prefix:new HarmonyMethod(typeof(Mod),"ChooseMode"));
    }
    void OnGUI(){
        if(String.IsNullOrEmpty(KeyConfig.Notice)||Time.unscaledTime>=KeyConfig.NoticeUntil)return;
        var skin=new GUIStyle(GUI.skin.box){alignment=TextAnchor.MiddleCenter,fontSize=Mathf.Clamp(Screen.height/38,18,42)};
        skin.normal.textColor=new Color(1f,.86f,.52f);
        GUI.Box(new Rect(Screen.width*.17f,Screen.height*.84f,Screen.width*.66f,skin.fontSize*1.85f),KeyConfig.Notice,skin);
    }
    void Start(){if(patch!=null)MenuBindings.Install(patch);}
    static void ChooseMode(StartGameEventTrigger __instance){
        if(live)live.pendingMax=live.maxButton&&__instance.gameObject==live.maxButton.gameObject;
    }
    static void Join(MenuButton a,MenuButton b){
        var x=a.navigation;var y=b.navigation;
        x.mode=y.mode=Navigation.Mode.Explicit;x.selectOnDown=b;y.selectOnUp=a;
        a.navigation=x;b.navigation=y;
    }
    void ModeTick(){
        if((!Progress.Campaign&&Environment.GetEnvironmentVariable("NW_MODE_CHECK")!="1")||Time.unscaledTime<menuPoll)return;
        menuPoll=Time.unscaledTime+.12f;
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="Menu_Title")return;
        var manager=UIManager.instance;if(!manager||!manager.playModeMenuScreen)return;
        var screen=manager.playModeMenuScreen;if(!screen.gameObject.activeInHierarchy)return;
        var all=screen.GetComponentsInChildren<MenuButton>(true);
        var normal=Array.Find(all,x=>x.name=="NormalButton");
        if(!normal||!normal.gameObject.activeInHierarchy)return;
        if(!maxButton){
            maxButton=Instantiate(normal,normal.transform.parent,false);maxButton.name="YiMaxButton";
            maxButton.transform.SetSiblingIndex(normal.transform.GetSiblingIndex()+1);
            var labels=maxButton.GetComponentsInChildren<Text>(true);
            foreach(var t in labels){
                foreach(var c in t.GetComponents<MonoBehaviour>())if(c.GetType().Name.Contains("AutoLocalize"))c.enabled=false;
                Debug.Log("模式文字 "+t.name+" "+t.text+" "+t.fontSize);
            }
            foreach(var i in maxButton.GetComponentsInChildren<Image>(true)){
                Debug.Log("模式图片 "+i.name+" "+i.sprite);
                if(i.name=="Image glow"){i.gameObject.SetActive(false);continue;}
                if(i.name!="Image")continue;
                if(!avatar){
                    var tex=new Texture2D(2,2);tex.LoadImage(File.ReadAllBytes(Path.Combine(Environment.GetEnvironmentVariable("NINEWEAVE_MEDIA"),"原层_3984d163_3686.png")));
                    avatar=Sprite.Create(tex,new Rect(36,tex.height-136,136,136),new Vector2(.5f,.5f));
                }
                i.enabled=false;
                var face=new GameObject("羿头像",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image)).GetComponent<Image>();
                face.transform.SetParent(maxButton.transform,false);face.raycastTarget=false;
                face.rectTransform.sizeDelta=new Vector2(185,185);face.rectTransform.anchoredPosition=new Vector2(-342,0);
                face.sprite=avatar;face.preserveAspect=true;
            }
        }
        var texts=maxButton.GetComponentsInChildren<Text>(true);
        for(int j=0;j<texts.Length;j++)texts[j].text=j==0?"满级羿":"羿全解锁，大黄蜂正常成长。";
        var down=normal.navigation.selectOnDown as MenuButton;
        if(down&&down!=maxButton)Join(maxButton,down);
        Join(normal,maxButton);
    }
    void InitLocalInstall(){
        home=Path.GetDirectoryName(Info.Location);
#if INSTALLED
        var paths=File.ReadAllLines(Path.Combine(home,"本机路径.txt"));
        if(paths.Length!=4||!File.Exists(Path.Combine(paths[0],"NineSols.exe"))||!File.Exists(Path.Combine(paths[1],"原作动作层级.json"))||!File.Exists(paths[3]))
            throw new InvalidDataException("羿之歌本机依赖缺失，请重新安装");
        Environment.SetEnvironmentVariable("NINEWEAVE_ROOT",paths[0]);
        Environment.SetEnvironmentVariable("NINEWEAVE_MEDIA",paths[1]);
        Environment.SetEnvironmentVariable("NW_COMBAT_TRACKS",paths[2]);
        Environment.SetEnvironmentVariable("NW_AUDIO_PLAYER",paths[3]);
        var icons=File.ReadAllLines(Path.Combine(home,"箭槽.txt"));
        if(icons.Length!=9)throw new InvalidDataException("箭槽不完整");
        for(int i=0;i<9;i++)for(int j=0;j*20000<icons[i].Length;j++)
            Environment.SetEnvironmentVariable("NW_BOW_UI_"+i+"_"+j,icons[i].Substring(j*20000,Math.Min(20000,icons[i].Length-j*20000)));
        Progress.LocalInstall=true;
#endif
    }
    Sprite title;SpriteRenderer titleOwner;float nextTitle;
    void TitleTick(){
        if(!titleOwner&&Time.unscaledTime<nextTitle)return;
        if(!titleOwner)nextTitle=Time.unscaledTime+.25f;
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="Menu_Title")return;
        if(!titleOwner){
            foreach(var logo in UnityEngine.Object.FindObjectsByType<LogoLanguage>(FindObjectsSortMode.None))
                if(logo.name=="LogoTitle"){titleOwner=logo.GetComponent<SpriteRenderer>();break;}
        }
        if(!titleOwner||!titleOwner.sprite||titleOwner.sprite.name!="title_chinese")return;
        if(title){titleOwner.sprite=title;return;}
        var original=titleOwner.sprite;var r=original.textureRect;
        var glyphPath=Path.Combine(home,"羿.png");
        if(r.width!=1008||r.height!=705||!File.Exists(glyphPath))return;
        var glyph=new Texture2D(2,2,TextureFormat.RGBA32,false);
        var rt=RenderTexture.GetTemporary(original.texture.width,original.texture.height);
        var old=RenderTexture.active;
        try{
            if(!ImageConversion.LoadImage(glyph,File.ReadAllBytes(glyphPath))||glyph.width!=304||glyph.height!=306)return;
            Graphics.Blit(original.texture,rt);RenderTexture.active=rt;
            var tx=new Texture2D(1008,705,TextureFormat.RGBA32,false);
            tx.ReadPixels(r,0,0);
            var pixels=tx.GetPixels32();var letters=glyph.GetPixels32();
            for(int y=0;y<306;y++)for(int x=0;x<304;x++){
                int u=x+62,v=y+137;
                if(u>=359&&v<208)continue;
                pixels[v*1008+u]=letters[y*304+x];
            }
            tx.SetPixels32(pixels);tx.Apply(false,true);
            title=Sprite.Create(tx,new Rect(0,0,1008,705),new Vector2(original.pivot.x/1008,original.pivot.y/705),original.pixelsPerUnit,0,SpriteMeshType.FullRect);
            title.name="空洞骑士羿之歌";titleOwner.sprite=title;
            Logger.LogInfo("中文标题已替换");
        }finally{RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);Destroy(glyph);}
    }
 }
 internal static class MenuBindings {
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<object,ConfigEntry<KeyCode>> entries=new System.Runtime.CompilerServices.ConditionalWeakTable<object,ConfigEntry<KeyCode>>();
    static PropertyInfo model,raw;
    static MethodInfo refresh,stop;
    public static void Install(Harmony patch){
        try{
            var factory=AccessTools.TypeByName("Silksong.ModMenu.Plugin.ConfigEntryFactory");
            if(factory==null)return;
            patch.Patch(AccessTools.Method(factory,"GenerateFloatElement"),prefix:new HarmonyMethod(typeof(MenuBindings),"Slider"));
            var field=AccessTools.TypeByName("Silksong.ModMenu.Internal.KeyCodeMappableKey");
            var element=AccessTools.TypeByName("Silksong.ModMenu.Elements.KeyBindElement");
            model=AccessTools.Property(field,"Model");raw=AccessTools.Property(element,"RawModel");
            stop=AccessTools.Method(field,"StopListening");refresh=AccessTools.DeclaredMethod(field.BaseType,"ShowCurrentBinding");
            if(stop==null||model==null||raw==null||refresh==null)return;
            patch.Patch(AccessTools.Method(factory,"GenerateKeyCodeElement"),postfix:new HarmonyMethod(typeof(MenuBindings),"Track"));
            patch.Patch(AccessTools.Method(field,"ListenUpdate"),prefix:new HarmonyMethod(typeof(MenuBindings),"Listen"));
            patch.Patch(refresh,postfix:new HarmonyMethod(typeof(MenuBindings),"Display"));
            Debug.Log("羿之歌 ModMenu 已挂接");
        }catch(Exception ex){Debug.LogWarning("羿之歌 ModMenu 扩展未加载 "+ex.Message);}
    }
    static bool Slider(ConfigEntryBase __0,object[] __args,ref bool __result){
        if(__0==null||(__0!=KeyConfig.CounterProtection&&__0!=KeyConfig.Window&&__0!=KeyConfig.Blade&&__0!=KeyConfig.Arrow))return true;
        try{
            var range=(AcceptableValueRange<float>)__0.Description.AcceptableValues;
            var label=AccessTools.TypeByName("Silksong.ModMenu.Elements.LocalizedText");
            var title=AccessTools.Method(label,"op_Implicit",new[]{typeof(string)}).Invoke(null,new object[]{__0.Definition.Key});
            var scale=Activator.CreateInstance(AccessTools.TypeByName("Silksong.ModMenu.Models.LinearFloatSliderModel"),range.MinValue,range.MaxValue,__0==KeyConfig.CounterProtection?23:11);
            var slider=Activator.CreateInstance(AccessTools.TypeByName("Silksong.ModMenu.Elements.SliderElement`1").MakeGenericType(typeof(float)),title,scale);
            AccessTools.Method(AccessTools.TypeByName("Silksong.ModMenu.Plugin.ConfigEntryFactoryExtensions"),"SynchronizeWith").MakeGenericMethod(typeof(float)).Invoke(null,new object[]{slider,__0});
            __args[1]=slider;__result=true;return false;
        }catch(Exception e){Debug.LogWarning("羿之歌滑条 "+e);return true;}
    }
    static void Track(ConfigEntryBase __0,object __1){
        if(__1==null||!KeyConfig.Own(__0))return;
        var key=raw.GetValue(__1,null);if(key==null)return;
        entries.Remove(key);entries.Add(key,(ConfigEntry<KeyCode>)__0);
        Debug.Log("羿之歌改键注册 "+__0.Definition.Key);
    }
    static ConfigEntry<KeyCode> Lookup(object instance){
        var key=model.GetValue(instance,null);ConfigEntry<KeyCode> e;
        return key!=null&&entries.TryGetValue(key,out e)?e:null;
    }
    static bool Listen(object __instance){
        var e=Lookup(__instance);if(e==null)return true;
        if(Input.GetKeyDown(KeyCode.Escape))return true;
        if(!Input.anyKeyDown)return false;
        foreach(KeyCode key in Enum.GetValues(typeof(KeyCode))){
            if(key<=KeyCode.None||key>KeyCode.Mouse6||!Input.GetKeyDown(key))continue;
            return AssignKey(__instance,key);
        }
        return false;
    }
    static bool AssignKey(object __instance,KeyCode key){
            var e=Lookup(__instance);if(e==null)return true;
            stop.Invoke(__instance,null);
            var reason=KeyConfig.Conflict(key);
            if(reason!=null)KeyConfig.Report(reason);
            else if(e.Value==key)KeyConfig.Report("已绑定 "+KeyConfig.Label(key));
            else e.Value=key;
            refresh.Invoke(__instance,null);return false;
    }
    static void Display(object __instance){
        if(!model.DeclaringType.IsInstanceOfType(__instance)||(bool)AccessTools.Field(__instance.GetType(),"isListening").GetValue(__instance))return;
        var e=Lookup(__instance);if(e==null||!KeyConfig.Mouse(e.Value))return;
        var t=(UnityEngine.UI.Text)AccessTools.Property(__instance.GetType(),"KeymapText").GetValue(__instance,null);
        var img=(UnityEngine.UI.Image)AccessTools.Property(__instance.GetType(),"KeymapImage").GetValue(__instance,null);
        if(!t)return;
        if(img)img.enabled=false;
        t.gameObject.SetActive(true);t.enabled=true;t.text=KeyConfig.Label(e.Value);
    }
 }
}
