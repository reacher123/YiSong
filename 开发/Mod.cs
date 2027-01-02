using System;
using System.IO;
using System.Diagnostics;
using BepInEx;
using GlobalEnums;
using UnityEngine;
using UnityEngine.SceneManagement;
using HarmonyLib;

#if INSTALLED && !YISONG_PROFILE
[assembly:System.Reflection.AssemblyVersion("0.2.0.0")]
[assembly:System.Reflection.AssemblyFileVersion("0.2.0.0")]
[assembly:System.Reflection.AssemblyInformationalVersion("0.2.0")]
#endif
namespace NineWeave {
    [BepInPlugin(Id,"空洞骑士羿之歌","0.2.0")]
    public sealed partial class Mod : BaseUnityPlugin {
#if INSTALLED
        const string Id="local.yisong";
#else
        const string Id="local.nineweave.solo";
#endif
        static Mod live;
        readonly Rules r=new Rules();
        readonly Fight fight=new Fight();
        readonly Stopwatch clock=Stopwatch.StartNew();
        Harmony patch;

        Link link;
#if !GAMEPLAY_ONLY
        readonly Media media=new Media();
        NativeMenu nativeMenu;
        NativeHud nativeHud;

#endif
        PlayerData player;
        SceneData scene;
        int access=-1;
        uint revision;
        bool selectedYi=true,atBench,probe,checkedOnce,dead;
        bool introPending,openingFinished,trialGranted;
        PlayMakerFSM intro;
        int arrival;
        float arrivalAt;
        bool newArrival;
        sealed class AwaitDrink:HutongGames.PlayMaker.FsmStateAction{
            public override void OnEnter(){}
        }
        static ChainSequence loadingSequence;
        static OpeningSequence roomLoader;
        static readonly System.Reflection.FieldInfo loaded=AccessTools.Field(typeof(OpeningSequence),"isLevelReady");
        static bool WaitForRoom(ChainSequence __instance,ref bool __result){
            if(!roomLoader||!ReferenceEquals(loadingSequence,__instance))return true;
            __result=!(bool)loaded.GetValue(roomLoader);
            if(!__result){loadingSequence=null;roomLoader=null;}
            return false;
        }
        static bool FirstRoom(ChainSequence __instance,SkippableSequence[] ___sequences,ref int ___currentSequenceIndex){
            var p=live;
            if(!p||p.probe||!p.selectedYi||__instance.gameObject.scene.name!="Opening_Sequence")return true;
            var loader=UnityEngine.Object.FindFirstObjectByType<OpeningSequence>();
            if(!loader||!ReferenceEquals(AccessTools.Field(typeof(OpeningSequence),"chainSequence").GetValue(loader),__instance))return true;
            p.newArrival=true;loadingSequence=__instance;roomLoader=loader;
            ___currentSequenceIndex=___sequences.Length;
            return false;
        }
        static void StartArrival(HutongGames.PlayMaker.FsmState __instance){
            var p=live;
            if(!p||p.probe||__instance.Name==null)return;
#if !GAMEPLAY_ONLY
            if(p.lessonActive&&p.releaseAt>=0&&__instance.Name=="End Pause"&&__instance.Fsm.GameObject==p.lessonOwner&&__instance.Fsm.Name=="Control")
                p.ReturnFromLesson(); // SKILL GET MSG ENDED. The earlier fade event fires while the panel is still readable.
            if(p.enabledMode&&Progress.Campaign&&__instance.Name=="Parry Ready"&&__instance.Fsm.GameObject&&
               __instance.Fsm.GameObject.name=="Phantom"&&__instance.Fsm.Name=="Control"&&__instance.Fsm.GameObject.scene.name=="Organ_01"){
                var lesson=new CounterLesson();lesson.Init(__instance);
                __instance.Actions=new HutongGames.PlayMaker.FsmStateAction[]{lesson};
                return;
            }
#endif
            if(!p.newArrival)return;
            var f=__instance.Fsm;
            if(f==null||f.Name!="Control"||!f.GameObject||f.GameObject.name!="Tutorial Intro Cutscene"||f.GameObject.scene.name!="Tut_01")return;
            var state=__instance.Name;
            if(state!="Hornet Down"&&state!="Set Custom Fade"&&state!="Disable Control")return;
            var keep=new System.Collections.Generic.List<HutongGames.PlayMaker.FsmStateAction>();
            foreach(var action in __instance.Actions){
                string k=action.GetType().Name;
                if(k=="SetPosition"||k=="CallMethodProper"||k=="Wait"||k=="PlayerDataBoolTest"||k=="SetPlayerDataBool")keep.Add(action);
            }
            if(state=="Hornet Down"){
                var wait=new AwaitDrink();wait.Init(__instance);keep.Add(wait);
                p.arrival=1;p.arrivalAt=-1;
            }
            __instance.Actions=keep.ToArray();
        }
#if !GAMEPLAY_ONLY
        sealed class CounterLesson:HutongGames.PlayMaker.FsmStateAction {
            public override void OnEnter(){live.BeginLesson(Owner);}
            public override void OnUpdate(){
                if(!live||!Keys.Focused()){if(live)live.holdAt=-1;return;}
                if(live.releaseAt>=0){
                    // Effect_ParryCounterAttack0 fades on frames 14–15 at 60 Hz.
                    if(!live.executionStarted&&Time.unscaledTime-live.releaseAt>=15f/60f){
                        live.YieldExecution();
                        Fsm.Event("PARRY");
                    }
                    return;
                }
                var key=KeyConfig.Guard.Value;
                if(Keys.Down(key))live.holdAt=Time.unscaledTime;
                if(live.holdAt<0||Keys.Held(key))return;
                bool charged=Time.unscaledTime-live.holdAt>=.5f;
                live.holdAt=-1;
                if(charged){
                    live.releaseAt=Time.unscaledTime;
                    live.Prompt(false);
                    live.media.PlayAction("无量成功",HeroController.UnsafeInstance);
                }
            }
            public override void OnExit(){if(live){live.Prompt(false);if(live.releaseAt<0)live.EndLesson();}}
        }
        float holdAt=-1,releaseAt=-1;
        bool lessonActive,proxyHidden,executionStarted;
        MeshRenderer proxy;
        GameObject lessonOwner;
        PlayMakerFSM lessonControl;
        static void ScenePool(GameObject __0,GameObject __1){
            var p=live;
            if(p&&!p.probe&&p.media!=null)p.media.SceneCast.RegisterPool(__0,__1);
        }
        static void SceneCreated(HutongGames.PlayMaker.Actions.CreateObject __instance){
            var target=__instance.storeObject;
            if(target!=null&&!target.IsNone)SceneCorpse(target.Value);
        }
        static void SceneCorpse(GameObject __result){
            var p=live;
            if(p&&!p.probe&&p.media!=null)p.media.SceneCast.RegisterFinisher(__result);
        }
        void YieldExecution(){
            executionStarted=true;Prompt(false);
            media.HideActor();
            if(proxy)proxy.forceRenderingOff=proxyHidden;
        }
        void BeginLesson(GameObject owner){
            Reset(false);lessonOwner=owner;executionStarted=false;lessonActive=true;holdAt=releaseAt=-1;
            lessonControl=FSMUtility.LocateFSM(owner,"Control");
            foreach(var mesh in Resources.FindObjectsOfTypeAll<MeshRenderer>())
                if(mesh.name=="DC Hornet"&&mesh.gameObject.scene==owner.scene){media.SceneCast.TakeDouble(mesh,lessonControl);proxy=mesh;proxyHidden=mesh.forceRenderingOff;mesh.forceRenderingOff=true;break;}
        }
        bool lessonReturn;
        void ReturnFromLesson(){
            lessonReturn=true;
            if(proxy){media.SceneCast.TakeDouble(proxy);proxy.forceRenderingOff=true;}
        }
        void EndLesson(bool completed=false){
            lessonReturn=false;
            // DC Hornet stays in its finishing pose through End Pause and End Recover.
            // It is a one-shot cutscene double, separate from the playable Hornet.
            if(proxy)proxy.forceRenderingOff=completed||proxyHidden;
            proxy=null;lessonOwner=null;lessonControl=null;lessonActive=false;Prompt(false);holdAt=releaseAt=-1;
        }
        bool PresentLesson(){
            if(!lessonActive)return false;
            var h=HeroController.UnsafeInstance;
            if(!h||!enabledMode||(!lessonOwner&&releaseAt<0)){EndLesson();return false;}
            if(lessonReturn){
                var mesh=h.GetComponent<MeshRenderer>();
                if(mesh&&mesh.enabled&&h.gameObject.activeInHierarchy){EndLesson(true);return false;}
                if(proxy&&proxy.gameObject.activeInHierarchy){
                    var at=proxy.transform.position;
                    float ground;
                    if(LocalActor.BridgeBelow(at,out ground))at.y=ground;
                    media.Lesson(h,at,"待机",0,h.cState.facingRight);
                    return true;
                }
                EndLesson(true);return false;
            }
            if(executionStarted){
                if(!lessonOwner&&!h.controlReqlinquished&&!GameObject.Find("双技能说明")){EndLesson();return false;}
                if(nativeHud!=null)nativeHud.ConcealHost();
                // During the freeze the control FSM briefly hands the pose
                // back to the main hero, then the cutscene animator takes it.
                if(lessonControl&&lessonControl.ActiveStateName=="Hornet Parry"){
                    Vector3 point=h.transform.position;
                    float freezeFloor;
                    if(LocalActor.BridgeBelow(point,out freezeFloor))point.y=freezeFloor;
                    media.Lesson(h,point,"蓄力反击",Mathf.Clamp01((Time.unscaledTime-releaseAt)*60f/31f),lessonOwner.transform.position.x>point.x);
                }else media.HideActor();
                return true;
            }
            float held=holdAt<0?0:Time.unscaledTime-holdAt;
            Prompt(releaseAt<0);
            if(nativeHud!=null)nativeHud.ConcealHost();
            var pos=proxy&&proxy.gameObject.activeInHierarchy?proxy.transform.position:h.transform.position;
            // The proxy pivot is above its feet. Only move the visual, never the boss or the hero collider.
            float floor;
            if(LocalActor.BridgeBelow(pos,out floor))pos.y=floor;
            // Phantom and the cutscene double can swap sides independently of the hidden hero.
            bool toward=lessonOwner?lessonOwner.transform.position.x>pos.x:h.cState.facingRight;
            if(releaseAt>=0)media.Lesson(h,pos,"蓄力反击",Mathf.Clamp01((Time.unscaledTime-releaseAt)*60f/31f),toward);
            else media.Lesson(h,pos,held>=.5f?"无量蓄满":"无量准备",Mathf.Min(.65f,held),toward);
            return true;
        }
        GameObject nativeDrink;
        Component drinkKey,lessonHint;
        static void SetLabel(Component c,string value){AccessTools.Property(c.GetType(),"text").SetValue(c,value,null);}
        bool NativePrompt(){
            if(!nativeDrink){
                foreach(var original in Resources.FindObjectsOfTypeAll<ControlReminderSingle>()){
                    if(!original||!original.gameObject.scene.isLoaded||!original.transform.parent||!original.transform.parent.gameObject.activeInHierarchy)continue;
                    var copy=Instantiate(original,original.transform.parent,false);
                    nativeDrink=copy.gameObject;nativeDrink.name="羿·入场";
                    var icon=(ActionButtonIcon)AccessTools.Field(typeof(ControlReminderSingle),"actionIcon").GetValue(copy);
                    var text=(Component)AccessTools.Field(typeof(ControlReminderSingle),"actionText").GetValue(copy);
                    var hint=(Component)AccessTools.Field(typeof(ControlReminderSingle),"actionPromptText").GetValue(copy);
                    drinkKey=(Component)AccessTools.Field(typeof(ActionButtonIconBase),"label").GetValue(icon);
                    if(!drinkKey||!text||!hint){Destroy(nativeDrink);nativeDrink=null;return false;}
                    nativeDrink.SetActive(true);
                    icon.SetAction(GlobalEnums.HeroActionButton.ATTACK);
                    icon.enabled=false;
                    lessonHint=hint;SetLabel(text,lessonActive?"无量反击":"喝药");SetLabel(hint,lessonActive?"长按后松开":"按");
                    Logger.LogInfo("原生服药提示 "+original.name+" "+original.transform.parent.name);
                    break;
                }
            }
            if(!nativeDrink)return false;
            nativeDrink.SetActive(true);
            if(lessonActive&&GameCameras.SilentInstance){
                var cam=GameCameras.SilentInstance.hudCamera;
                var view=cam.WorldToViewportPoint(nativeDrink.transform.position);
                view.y=.064f;
                nativeDrink.transform.position=cam.ViewportToWorldPoint(view);
                if(lessonHint){
                    var labelPos=cam.WorldToViewportPoint(lessonHint.transform.position);
                    labelPos.x=cam.WorldToViewportPoint(drinkKey.transform.position).x;labelPos.y=.119f;
                    lessonHint.transform.position=cam.ViewportToWorldPoint(labelPos);
                }
            }
            SetLabel(drinkKey,KeyConfig.Label((lessonActive?KeyConfig.Guard:KeyConfig.Drink).Value));return true;
        }
        UnityEngine.UI.Text drinkPrompt;
        void Prompt(bool show){
            if(!show){if(nativeDrink)nativeDrink.SetActive(false);if(drinkPrompt)drinkPrompt.transform.parent.gameObject.SetActive(false);return;}
            if(!drinkPrompt&&NativePrompt())return;
            if(!drinkPrompt){
                var ui=new GameObject("羿·入场",typeof(RectTransform),typeof(Canvas),typeof(UnityEngine.UI.CanvasScaler));
                var cv=ui.GetComponent<Canvas>();cv.renderMode=RenderMode.ScreenSpaceOverlay;cv.sortingOrder=60;
                var sc=ui.GetComponent<UnityEngine.UI.CanvasScaler>();sc.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;sc.referenceResolution=new Vector2(1920,1080);
                var label=new GameObject("服药",typeof(RectTransform),typeof(UnityEngine.UI.Text),typeof(UnityEngine.UI.Shadow));
                label.transform.SetParent(ui.transform,false);drinkPrompt=label.GetComponent<UnityEngine.UI.Text>();
                foreach(var font in Resources.FindObjectsOfTypeAll<Font>())if(font&&font.HasCharacter('药')&&font.HasCharacter('按')){drinkPrompt.font=font;break;}
                if(!drinkPrompt.font)drinkPrompt.font=Font.CreateDynamicFontFromOSFont("Microsoft YaHei",34);
                drinkPrompt.fontSize=34;drinkPrompt.alignment=TextAnchor.MiddleCenter;drinkPrompt.raycastTarget=false;
                drinkPrompt.rectTransform.sizeDelta=new Vector2(760,86);drinkPrompt.rectTransform.anchoredPosition=new Vector2(0,-408);
            }
            drinkPrompt.rectTransform.anchoredPosition=new Vector2(0,lessonActive?-465:-408);
            drinkPrompt.transform.parent.gameObject.SetActive(true);
            drinkPrompt.text=lessonActive?"长按 [ "+KeyConfig.Label(KeyConfig.Guard.Value)+" ] 后松开  无量反击":"按  [ "+KeyConfig.Label(KeyConfig.Drink.Value)+" ]  喝药";
        }
        void Arrival(HeroController h){
            var d=PlayerData.instance;
            if(arrivalAt<0){
                arrivalAt=Time.time;d.health=1;
                h.RelinquishControl();
                foreach(var src in h.GetComponentsInChildren<AudioSource>(true))
                    if(src.isPlaying&&src.clip&&src.clip.name=="hero_falling")src.Stop();
                // Scene loading already fades in once. A second SCENE FADE IN resets the curtain.
                var needle=intro.transform.Find("Needle");if(needle)needle.gameObject.SetActive(false);
            }
            float t=Time.time-arrivalAt;
            if(arrival==1&&t>=.94f){arrival=2;arrivalAt=Time.time;media.PlayAction("坠地喘息",h);}
            else if(arrival==2&&t>=.46f&&Keys.Down(KeyConfig.Drink.Value)){arrival=3;arrivalAt=Time.time;Prompt(false);}
            else if(arrival==3&&t>=.85f){
                d.health=d.maxHealth;EventRegister.SendEvent(EventRegisterEvents.HealthUpdate,null);
                arrival=4;arrivalAt=Time.time;
            }else if(arrival==4&&t>=.28f){
                Prompt(false);arrival=0;newArrival=false;introPending=false;openingFinished=true;
                d.showHealthUI=true;
                foreach(var st in intro.FsmStates)if(st.Name=="Show HUD")
                    foreach(var action in st.Actions)if(action.GetType().Name=="SendEventToRegister")action.OnEnter();
                intro.SetState("End");
                EventRegister.SendEvent(EventRegisterEvents.HealthUpdate,null);
                if(h.controlReqlinquished)h.RegainControl();
            }
        }
#endif
        bool enabledMode {get{return selectedYi&&!introPending;}set{selectedYi=value;}}
        void CheckIntro(HeroController h){
            if(!introPending)return;
            if(!intro){
                var obj=GameObject.Find("Tutorial Intro Cutscene");
                if(obj&&obj.scene==SceneManager.GetActiveScene())
                    foreach(var f in obj.GetComponents<PlayMakerFSM>())
                        if(f.FsmName=="Control"){intro=f;break;}
            }
            #if !GAMEPLAY_ONLY
            if(arrival!=0&&intro&&intro.isActiveAndEnabled){Arrival(h);return;}
#endif
            if(intro&&intro.isActiveAndEnabled&&intro.ActiveStateName!="End")return;
            if(!h.CanInput()||h.controlReqlinquished||h.cState.isBinding)return;
            introPending=false;openingFinished=true;intro=null;
        }
        string receipt;
        long probeAt,quitAt;
        // Microsoft Store package versions may add a trailing zero to the
        // same Unity build. Do not accept a different revision by prefix.
        internal static bool SupportsGame(string raw) {
            if(string.IsNullOrEmpty(raw))return false;
            var v=raw.Trim();
            if(v.EndsWith(".0",StringComparison.Ordinal))v=v.Substring(0,v.Length-2);
            return v=="1.1.33339"||v=="1.1.33404"||v=="1.1.33502";
        }
        void Awake() {
            if(!SupportsGame(Application.version)){
                Logger.LogError("YiSong: unsupported Silksong build "+Application.version+
                    " (expected 1.1.33339, 1.1.33404 or 1.1.33502).");
                enabled=false;return;
            }
#if !GAMEPLAY_ONLY
            InitLocalInstall();
            string donor=Environment.GetEnvironmentVariable("NINEWEAVE_ROOT");
            if(string.IsNullOrEmpty(donor)) {enabled=false;return;}
#else
            if(Environment.GetEnvironmentVariable("NW_GAMEPLAY")!="1"){enabled=false;return;}
#endif
            receipt=Environment.GetEnvironmentVariable("NINEWEAVE_REPORT");
            probe=Environment.GetEnvironmentVariable("NINEWEAVE_CHECK")=="menu";
            try {
                KeyConfig.Bind(Config);
                Logger.LogInfo("YiSong | Silksong "+Application.version+" | "+Application.platform);
#if !GAMEPLAY_ONLY
                link=Link.Read(donor);
                string localMedia=Environment.GetEnvironmentVariable("NINEWEAVE_MEDIA");
                if(!String.IsNullOrEmpty(localMedia)&&File.Exists(Path.Combine(localMedia,"原生菜单.tsv")))nativeMenu=new NativeMenu(localMedia,r,s=>Logger.LogInfo(s));
                if(!String.IsNullOrEmpty(localMedia)&&File.Exists(Path.Combine(localMedia,"原作HUD.tsv")))nativeHud=new NativeHud(localMedia,r,s=>Logger.LogInfo(s));

                if(!probe){
                    try{media.ReadFolder(Environment.GetEnvironmentVariable("NINEWEAVE_MEDIA"),s=>Logger.LogWarning(s));}
                    catch(Exception e){Logger.LogWarning("本地素材不可用 "+e);}
                    Logger.LogInfo(media.Status);
                    fight.actions.Sound=media.PlayAction;fight.actions.Wave=media.Wave;fight.actions.PowerBlade=media.PowerBlade;
                    fight.ReturnArrow=delegate(Vector3 from){
                        if(!r.GearLocked&&bow.Unlocked&&bow.GainAmmo(1)>0){SaveBow();media.ArrowReturn(from);}
                    };
                    fight.actions.RootTrack=media.Displacement;fight.actions.HitFlash=media.HitFlash;fight.Mark=media.Mark;fight.Impact=media.FooImpact;
                    fight.actions.HitTargets=media.ActionTargets;fight.actions.BladePoint=media.BladePoint;
                }
#else
                link=new Link{Frame=17,Charge=500,Recovery=450,Full=800,Jades=28};
#endif
                patch=new Harmony(Id);
#if !GAMEPLAY_ONLY
                InstallModes();
#endif
                if(Progress.Campaign)patch.Patch(AccessTools.Method(typeof(CollectableItemManager),"AddItem"),postfix:new HarmonyMethod(typeof(Progress),"EarnMetal"));
#if !GAMEPLAY_ONLY
                // Only HeroTalkAnimation.InternalSetTalking calls this overload.
                // NPCSpeakingAudio.Speak uses the four-argument overload.
                patch.Patch(AccessTools.Method(typeof(NPCSpeakingAudio),"PlayVoice",new[]{typeof(RandomAudioClipTable),typeof(Vector3)}),prefix:new HarmonyMethod(typeof(Mod),"HeroSpeech"));
                patch.Patch(AccessTools.PropertyGetter(typeof(ChainSequence),"IsPlaying"),prefix:new HarmonyMethod(typeof(Mod),"WaitForRoom"));
                patch.Patch(AccessTools.Method(typeof(ChainSequence),"Begin"),prefix:new HarmonyMethod(typeof(Mod),"FirstRoom"));
                patch.Patch(AccessTools.Method(typeof(HutongGames.PlayMaker.FsmState),"OnEnter"),prefix:new HarmonyMethod(typeof(Mod),"StartArrival"));
                patch.Patch(AccessTools.Method(typeof(ObjectPool),"AddSpawnedObject"),postfix:new HarmonyMethod(typeof(Mod),"ScenePool"));
                patch.Patch(AccessTools.Method(typeof(EnemyDeathEffects),"EmitCorpse"),postfix:new HarmonyMethod(typeof(Mod),"SceneCorpse"));
                patch.Patch(AccessTools.Method(typeof(HutongGames.PlayMaker.Actions.CreateObject),"OnEnter"),postfix:new HarmonyMethod(typeof(Mod),"SceneCreated"));
#endif
#if !GAMEPLAY_ONLY
                patch.Patch(AccessTools.Method(typeof(UIMsgProxy),"SetIsInMsg"),postfix:new HarmonyMethod(typeof(NativeHud),"MessageState"));
#endif
#if !GAMEPLAY_ONLY
                if(nativeMenu!=null)nativeMenu.Install(patch);
                patch.Patch(AccessTools.Method(typeof(HeroAudioController),"PlaySound",new[]{typeof(HeroSounds),typeof(bool)}),prefix:new HarmonyMethod(typeof(Mod),"SelectHeroSound"));
                foreach(var coroutine in typeof(HeroController).GetNestedTypes(System.Reflection.BindingFlags.NonPublic))
                    if(coroutine.Name.StartsWith("<DieFromHazard>"))patch.Patch(AccessTools.Method(coroutine,"MoveNext"),transpiler:new HarmonyMethod(typeof(Mod),"HeroClipCalls"));
                foreach(string methodName in new[]{"Update","DoWallJump","DoDoubleJump","TakeDamage","FinishedDashing"})
                    foreach(var entry in AccessTools.GetDeclaredMethods(typeof(HeroController)))
                        if(entry.Name==methodName&&entry.GetMethodBody()!=null)patch.Patch(entry,transpiler:new HarmonyMethod(typeof(Mod),"HeroClipCalls"));
                foreach(var type in new[]{typeof(AudioEvent),typeof(AudioEventRandom)})
                    foreach(var soundMethod in AccessTools.GetDeclaredMethods(type))
                        if(soundMethod.GetMethodBody()!=null&&(soundMethod.Name.StartsWith("SpawnAndPlay")||soundMethod.Name=="PlayOnSource"))
                            patch.Patch(soundMethod,transpiler:new HarmonyMethod(typeof(Mod),"HeroClipCalls"));
                PatchSceneSound();
                SceneManager.sceneLoaded+=SceneSoundReady;
                var table=AccessTools.TypeByName("RandomAudioClipTableExtensions");
                if(table!=null)foreach(var methodInfo in AccessTools.GetDeclaredMethods(table)){
                    var args=methodInfo.GetParameters();
                    if((methodInfo.Name=="SpawnAndPlayOneShot"||methodInfo.Name=="SpawnAndPlayOneShot2D")&&args.Length==3&&args[1].ParameterType==typeof(Vector3)){
                        patch.Patch(methodInfo,prefix:new HarmonyMethod(typeof(Mod),"RouteHeroTable"));
                    }
                    if(args.Length<2||args[1].ParameterType!=typeof(AudioSource))continue;
                    if((methodInfo.Name=="PlayOneShot"&&args.Length==3)||(methodInfo.Name=="SpawnAndPlayOneShot"&&args.Length==6))
                        patch.Patch(methodInfo,prefix:new HarmonyMethod(typeof(Mod),"RouteFootstep"));
                }
#endif
                var method=AccessTools.Method(typeof(HeroController),"TakeDamage",new Type[]{
                    typeof(GameObject),typeof(CollisionSide),typeof(int),typeof(HazardType),typeof(DamagePropertyFlags),typeof(bool)});
                patch.Patch(method,prefix:new HarmonyMethod(typeof(Mod),"Deflect"));
                var loader=AccessTools.TypeByName("SceneAdditiveLoadConditional");
                if(loader!=null&&Progress.Campaign){
                    additiveList=AccessTools.Field(loader,"_additiveSceneLoads");
                    foreach(var unload in AccessTools.GetDeclaredMethods(loader))
                        if(unload.IsStatic&&unload.Name=="Unload"&&unload.GetParameters().Length==2&&
                            unload.GetParameters()[0].ParameterType==typeof(Scene))
                            patch.Patch(unload,prefix:new HarmonyMethod(typeof(Mod),"HeartUnload"));
                }
                patch.Patch(AccessTools.Method(typeof(PlayerData),"TakeHealth",new[]{typeof(int),typeof(bool),typeof(bool)}),
                    prefix:new HarmonyMethod(typeof(Mod),"TerrainHealth"));
                PatchHostActions();
                patch.Patch(AccessTools.Method(typeof(HealthManager),"Hit",new[]{typeof(HitInstance)}),prefix:new HarmonyMethod(typeof(Mod),"AdjustHit"),postfix:new HarmonyMethod(typeof(Mod),"AfterHit"));
                Effects();
                live=this;
                SceneManager.activeSceneChanged+=Changed;
                Logger.LogInfo("联动已加载，蓄力 "+link.Charge+" 毫秒，收招 "+link.Recovery+" 毫秒");
                if(!probe)Report("已加载");
            } catch(Exception ex) {Fail(ex);}
        }
#if !GAMEPLAY_ONLY
        void SceneSoundReady(Scene sceneLoaded,LoadSceneMode mode){
            if(!probe&&enabledMode&&media!=null)media.SceneCast.PrepareStageAudio(sceneLoaded);
        }
        static float clusterEnd;
        static int clusterSize;
        static float worldGainSum;
        static float WorldGain(){
            if(!Actions.worldImpact)return 1;
            if(Time.unscaledTime>=clusterEnd){clusterEnd=Time.unscaledTime+.065f;clusterSize=0;worldGainSum=0;}
            ++clusterSize;
            float g=clusterSize==1?.72f:clusterSize==2?.19f:.2f/(clusterSize*clusterSize);
            worldGainSum+=g;return g;
        }
        static void SelectHeroSound(HeroAudioController __instance,HeroSounds __0){
            var p=Active(HeroController.UnsafeInstance);if(p)p.media.BeforeSound(__instance,__0);
        }
        public static int SkippedHeroClips,SkippedHeroTables;
        static bool RouteHeroTable(object __0){
            var p=live;
            if(!p||!p.enabledMode||p.probe||p.media==null||!p.media.Replaced(__0))return true;
            // Allow native voice selection, then replace the chosen sample.
            // These tables also belong to actors playing while the hero is hidden.
            var table=__0 as RandomAudioClipTable;
            if(table&&table.name.IndexOf("Hornet Voice",StringComparison.OrdinalIgnoreCase)>=0)return true;
            SkippedHeroTables++;return false;
        }
        static bool RouteFootstep(object __0,AudioSource __1){
            var p=Active(HeroController.UnsafeInstance);
            if(!p)return true;
            if(p.media.RouteStep(__1))return false;
            return RouteHeroTable(__0);
        }
#endif
        void PatchHostActions(){
            PatchSolMotion();
            patch.Patch(AccessTools.Method(typeof(HeroController),"CanNailCharge"),prefix:new HarmonyMethod(typeof(Mod),"YiOwnsSwordCharge"));
            // Route nail attacks and thrown tools through the Nine Sols action layer.
            // Movement, jumps, dashes and room transitions remain owned by Silksong.
            var retire=AccessTools.DeclaredMethod(typeof(HealthManager),"OnDisable")??AccessTools.DeclaredMethod(typeof(HealthManager),"OnEnable");
            if(retire!=null)patch.Patch(retire,prefix:new HarmonyMethod(typeof(Mod),"ForgetEnemy"));
            patch.Patch(AccessTools.Method(typeof(HeroController),"Move",new[]{typeof(float),typeof(bool)}),prefix:new HarmonyMethod(typeof(Mod),"CastMove"));
            patch.Patch(AccessTools.Method(typeof(HeroController),"CanDoubleJump"),prefix:new HarmonyMethod(typeof(Mod),"CheckKickJump"),postfix:new HarmonyMethod(typeof(Mod),"RestoreKickJump"));
            patch.Patch(AccessTools.Method(typeof(HeroController),"DoDoubleJump"),prefix:new HarmonyMethod(typeof(Mod),"ConsumeKickJump"));
            patch.Patch(AccessTools.Method(typeof(HeroController),"HeroJump",new[]{typeof(bool)}),postfix:new HarmonyMethod(typeof(Mod),"JumpStarted"));
            foreach(string jump in new[]{"DoWallJump","DoDoubleJump"})
                patch.Patch(AccessTools.Method(typeof(HeroController),jump),postfix:new HarmonyMethod(typeof(Mod),"JumpStarted"));
            foreach(string name in new[]{"CanJump","CanDoubleJump","CanWallJump","CanDash","CanBackDash"})
                patch.Patch(AccessTools.Method(typeof(HeroController),name),prefix:new HarmonyMethod(typeof(Mod),"DrinkMovement"));
            patch.Patch(AccessTools.Method(typeof(HeroController),"DoAttack"),prefix:new HarmonyMethod(typeof(Mod),"SuppressHostAttack"));
            PatchHost("Attack",typeof(Mod),"SuppressHostAttack",new[]{typeof(AttackDirection)});
            PatchHost("DownAttack",typeof(Mod),"SuppressHostAttackDirection",new[]{typeof(bool).MakeByRefType()});
            PatchHost("ThrowTool",typeof(Mod),"SuppressHostTool",new[]{typeof(bool)});
            patch.Patch(AccessTools.Method(typeof(InControl.KeyBindingSource),"GetState"),prefix:new HarmonyMethod(typeof(Mod),"RouteKeyboardBinding"));
        }
        // Filter the gameplay binding before HeroController and PlayMaker can
        // start a host skill. The raw Unity keys remain available to Fight.
        // Inventory actions have separate bindings and always retain control.
        static bool YiOwnsSwordCharge(HeroController __instance,ref bool __result){
            if(!Active(__instance))return true;
            __result=false;return false;
        }
        static void JumpStarted(HeroController __instance){var p=Active(__instance);if(p){p.swordJumpBuffer=0;p.fight.actions.ExitForm(p.clock.ElapsedMilliseconds,p.r);p.fight.actions.JumpStarted();}}
        static bool DrinkMovement(HeroController __instance,ref bool __result,System.Reflection.MethodBase __originalMethod){
            if(live&&Active(__instance)&&!HostOwnsInput(__instance)&&(__originalMethod.Name=="CanDash"||__originalMethod.Name=="CanBackDash")&&live.DownDash(__instance)){__result=false;return false;}
            if(live&&Active(__instance)&&!HostOwnsInput(__instance)){
                long t=live.clock.ElapsedMilliseconds;
                bool dash=__originalMethod.Name=="CanDash"||__originalMethod.Name=="CanBackDash";
                if(live.r.Defending(t)||live.fight.actions.FormLocked(t)||(dash&&KeyConfig.SolDash&&__originalMethod.Name=="CanBackDash"&&Time.time<live.readyRoll)){__result=false;return false;}
                if(dash&&!live.drinking&&!live.bow.Aiming&&t>=live.guardStop&&live.r.CanBranchCounter(t,Keys.Held(KeyConfig.Guard.Value)))return true;
            }
            if(!live||!Active(__instance)||(!live.drinking&&!live.bow.Aiming&&!live.fight.actions.Rooted(live.clock.ElapsedMilliseconds,__originalMethod.Name.EndsWith("Jump"))&&!live.GuardRooted(__instance))||HostOwnsInput(__instance))return true;
            __result=false;return false;
        }
        static void ForgetEnemy(HealthManager __instance){if(live){live.fight.Forget(__instance);live.fight.ReleaseHolds(__instance);}}
        static void CastMove(HeroController __instance,ref float __0){
            var p=Active(__instance);
            if(p&&(p.fight.Casting||p.drinking||p.bow.Aiming||p.fight.actions.GroundForm(p.clock.ElapsedMilliseconds)||p.fight.actions.Rooted(p.clock.ElapsedMilliseconds)||p.GuardRooted(__instance))&&!HostOwnsInput(__instance)&&!__instance.cState.recoiling)__0=0;
        }
        static readonly System.Reflection.FieldInfo sprintField=AccessTools.Field(typeof(HeroController),"sprintFSM");
        internal static PlayMakerFSM Running(HeroController h){
            if(!h||h.cState==null||sprintField==null)return null;
            var s=h.cState;
            if(s.dead||s.transitioning||s.isCaptured||s.isPaused||s.isBinding||s.recoiling)return null;
            var f=sprintField.GetValue(h) as PlayMakerFSM;
            if(!f||!f.isActiveAndEnabled)return null;
            var n=f.ActiveStateName;
            return n=="Ground Sprint R"||n=="Ground Sprint L"||n=="Air Sprint R"||n=="Air Sprint L"||n=="Turn Anim"||n=="Turn"||n=="Skid End 1"||n=="Skid End 2"||n=="Skid Anims?"||n=="Skid SFX?"?f:null;
        }
        static bool HostOwnsInput(HeroController h){
            if(!h||h.cState==null||h.controlReqlinquished||GenericMessageCanvas.IsActive)return true;
            var state=h.cState;var data=PlayerData.instance;
            return state.dead||state.hazardDeath||state.hazardRespawning||state.transitioning||
                state.isPaused||state.isCaptured||state.isInCutsceneMovement||state.isBinding||
                state.needolinPlayingMemory||data==null||data.atBench||data.isInventoryOpen;
        }
        static bool RouteKeyboardBinding(InControl.KeyBindingSource __instance,ref bool __result){
#if !GAMEPLAY_ONLY
            if(live&&live.nativeMenu!=null&&live.nativeMenu.CapturingKey){__result=false;return false;}
#endif
            var h=HeroController.UnsafeInstance;var p=Active(h);
            if(!p||(HostOwnsInput(h)&&!Running(h)))return true;
#if !GAMEPLAY_ONLY
            if(p.nativeMenu!=null&&p.nativeMenu.HostIsOpen)return true;
#endif
            var gm=GameManager.UnsafeInstance;
            if(!gm.inputHandler||gm.inputHandler.inputActions==null)return true;
            var a=gm.inputHandler.inputActions;
            bool replaced=OwnsBinding(a.Cast,__instance)||OwnsBinding(a.Attack,__instance)||OwnsBinding(a.QuickCast,__instance);
            if(!replaced){
                if(!FusionBinding(__instance.Control))return true;
                replaced=OwnsBinding(a.DreamNail,__instance)||OwnsBinding(a.Jump,__instance)||OwnsBinding(a.Evade,__instance)||OwnsBinding(a.Dash,__instance)||OwnsBinding(a.SuperDash,__instance)||OwnsBinding(a.Taunt,__instance);
            }
            if(!replaced)return true;
            __result=false;return false;
        }
        static bool OwnsBinding(InControl.PlayerAction action,InControl.BindingSource source){
            if(action==null)return false;
            foreach(var binding in action.Bindings)if(object.ReferenceEquals(binding,source))return true;
            return false;
        }
        static bool FusionBinding(InControl.KeyCombo combo){
            for(int i=0;i<combo.IncludeCount;i++){
                var key=combo.GetInclude(i);KeyCode code;
                string name=key.ToString();
                if(name.StartsWith("Key")&&name.Length==4)name="Alpha"+name.Substring(3);
                else if(name.StartsWith("Pad"))name="Keypad"+name.Substring(3);
                if(!Enum.TryParse<KeyCode>(name,out code)||code==KeyCode.None)continue;
                if(code==KeyConfig.Toggle.Value||code==KeyConfig.Guard.Value||code==KeyConfig.Attack.Value||code==KeyConfig.Talisman.Value||code==KeyConfig.Style.Value||
                   code==KeyConfig.Drink.Value||code==KeyConfig.Bow.Value||code==KeyConfig.BowCycle.Value)return true;
            }
            return false;
        }
        void PatchHost(string name,Type owner,string callback,Type[] args=null){
            var m=AccessTools.Method(typeof(HeroController),name,args);
            if(m!=null)patch.Patch(m,prefix:new HarmonyMethod(owner,callback));
        }
        static bool SuppressHostAttack(HeroController __instance){
            var p=Active(__instance);
            return p==null||HostOwnsInput(__instance)&&!Running(__instance);
        }
        static bool SuppressHostAttackDirection(HeroController __instance){return SuppressHostAttack(__instance);}
        static bool SuppressHostTool(HeroController __instance){
            var p=Active(__instance);
            return p==null||HostOwnsInput(__instance);
        }
        void Report(string text) {
            if(!string.IsNullOrEmpty(receipt) && Path.GetFileName(receipt).StartsWith("NineWeave-") &&
               Path.GetExtension(receipt)==".result" && !File.Exists(receipt))
                using(var f=new FileStream(receipt,FileMode.CreateNew,FileAccess.Write))
                using(var w=new StreamWriter(f))w.WriteLine(text);
        }
        void Fail(Exception e) {
            enabledMode=false;live=null;try {
#if !GAMEPLAY_ONLY
                media.Restore();
#endif
                CancelBow(true);fight.Cancel(); } catch {}Logger.LogError(e);
            try { ReleaseMenu(); Report("未通过 · "+e.GetType().Name); } catch {}
            if(probe) {checkedOnce=true;quitAt=clock.ElapsedMilliseconds+1200;} else enabled=false;
        }
        void OnDestroy() {
#if !GAMEPLAY_ONLY
            SceneManager.sceneLoaded-=SceneSoundReady;
            RemoveGuide();
#endif
            ReleaseFeet();
            SceneManager.activeSceneChanged-=Changed;
            ReleaseMenu();
#if !GAMEPLAY_ONLY
            media.Dispose();
            if(nativeMenu!=null)nativeMenu.Dispose();
            if(nativeHud!=null)nativeHud.Dispose();
#endif
            CancelBow(true);
            fight.Cancel();
            if(live==this)live=null;
            if(patch!=null)patch.UnpatchSelf();
        }
        void Changed(Scene previous,Scene next) {
            captainLeavingWater=null;pendingCaptainFinish=null;
            if(probe)return;
            #if !GAMEPLAY_ONLY
            RemoveGuide();
#endif
            if(next.name=="Menu_Title"){pendingMax=false;openingFinished=false;newArrival=false;arrival=0;}
            intro=null;introPending=next.name=="Tut_01"&&!openingFinished;
            ReleaseMenu();CancelBow(true);
#if !GAMEPLAY_ONLY
            if(lessonActive)EndLesson();
            if(nativeDrink)Destroy(nativeDrink);nativeDrink=null;
            media.Detach();
            retortSources.Clear();
            if(enabledMode)media.SceneCast.PrepareStageAudio(next);
            if(nativeMenu!=null)nativeMenu.Close();
#endif
            ClearParryCover();Reset(next.name=="Menu_Title");
            #if !GAMEPLAY_ONLY
            RemoveGuide();
#endif
            if(next.name=="Menu_Title"){Progress.BindSession(null,null,false);player=null;scene=null;access=-1;}
            atBench=false;
        }
#if !LEGACY_MENU
        void ReleaseMenu(){}
#endif
        bool drinking,antidote;
        void SyncConditions(HeroController h,PlayerData d){
            bool bare=d.CurrentCrestID=="Cloakless";
            bool curse=d.IsAnyCursed,maggot=h.cState.isMaggoted;
            if(curse==r.Parasitized&&bare==r.Confiscated&&maggot==r.Maggoted)return;
            bool newLock=bare&&!r.Confiscated;
            r.Conditions(curse,maggot,bare);
            if(newLock){
                // Do not let an already charged enhanced blade or a pending
                // jade activation follow the confiscation into the cell.
                fight.actions.InterruptBlade();
                r.Holding=r.Instant=false;
                fight.ReleaseHolds(null,true);
                reviveAt=0;
            }
            if(r.GearLocked||maggot)bonusHeal=0;
            if(r.GearLocked){
                drinking=false;
                if(bow.Aiming)CancelBow(false);
            }
        }
        long drinkStart,drinkDuration;
        bool Drink(HeroController h,long now){
            if(r.GearLocked){drinking=false;return false;}
            if(!drinking){
                if(!Keys.Down(KeyConfig.Drink.Value))return false;
                if(r.Bottles<1||!h.cState.onGround||h.cState.dashing||fight.Casting||h.cState.attacking)return true;
                if(!r.UseBottle())return true;
                Reset(false,true);drinkStart=now;drinkDuration=r.Jade(5)?625:834;drinking=true;
                antidote=r.Maggoted;
            }
            if(!h.cState.onGround||h.cState.dashing||h.cState.attacking||h.cState.recoiling){
                drinking=false;return true;
            }
            var body=h.GetComponent<Rigidbody2D>();
            if(body)body.linearVelocity=new Vector2(0,body.linearVelocity.y);
            if(now-drinkStart>=drinkDuration){
                drinking=false;
                if(player.health>0){
                    // A completed dose treats the infestation instead of
                    // healing. This includes the dose that removes it. Use
                    // scaled gameplay time, never the menu's wall clock.
                    if(antidote||h.cState.isMaggoted){
                        if(h.cState.isMaggoted&&r.TakeAntidote(Time.timeAsDouble)){
                            h.SetIsMaggoted(false);
                            SyncConditions(h,player);
                        }
                        return true;
                    }
                    double oldInjury=r.InjuryPoints;
                    int gain=r.HealTenths(r.DrinkTenths,Progress.Limit(player)-Progress.Hp(player));if(gain>0)Progress.Heal(h,gain);
                    Bound(h);
#if !GAMEPLAY_ONLY
                    if(r.InjuryPoints<oldInjury)media.RecoverInjury();
#endif
                }
            }
            return true;
        }
        void Reset(bool all,bool keepFlow=false) {if(all){ClearSolMoves();ClearParryCover();}recoilVelocity=0;drinking=false;overlapUntil=catchEnd=dashRecovery=contactGraceUntil=guardStop=0;r.Reset(all);fight.Cancel(keepFlow);CancelBow(all);if(all){fight.actions.StopFinisher();fight.ClearInjuries();reviveAt=0;bonusHeal=drainCooldown=magnetTick=0;kicked=false;}}
        void OnApplicationFocus(bool focused) {if(!focused){fight.actions.StopFinisher();Reset(false);}}
        static bool Playing(GameManager gm) {
            return gm && gm.GameState==GameState.PLAYING && !gm.IsGamePaused() && gm.IsGameplayScene();
        }
        long dashRecovery;
        static readonly System.Reflection.FieldInfo hookField=AccessTools.Field(typeof(HeroController),"harpoonDashFSM");
        internal static PlayMakerFSM HookController(HeroController h){
            return hookField==null?null:hookField.GetValue(h) as PlayMakerFSM;
        }
        internal static bool HookMotion(HeroController h){
            var fsm=HookController(h);
            if(!fsm||!fsm.isActiveAndEnabled)return false;
            var clip=h.GetComponent<tk2dSpriteAnimator>();
            string anim=clip&&clip.CurrentClip!=null?clip.CurrentClip.name:"";
            return anim.StartsWith("Harpoon",StringComparison.Ordinal)||anim.StartsWith("NeedleThrow",StringComparison.Ordinal);
        }
        static readonly System.Reflection.FieldInfo umbrellaField=AccessTools.Field(typeof(HeroController),"umbrellaFSM");
        void ExitGlideForCombat(HeroController h){
            var s=h.cState;
            if(s.onGround||s.isPaused||s.isCaptured||s.transitioning||s.isInCutsceneMovement||s.recoiling||
               !Keys.Focused()||Time.timeScale<=0||
               !(Keys.Down(KeyConfig.Attack.Value)||Keys.Down(KeyConfig.Toggle.Value)||
                 (Keys.Down(KeyConfig.Talisman.Value)&&r.Qi>0)||
                 (Keys.Down(KeyConfig.Guard.Value)&&(!Progress.Campaign||r.Skill(10)))))return;
            var f=umbrellaField==null?null:umbrellaField.GetValue(h) as PlayMakerFSM;
            if(!f||!f.isActiveAndEnabled)return;
            switch(f.ActiveStateName){
                case "Antic":case "Inflate":case "Start":case "Float Idle":case "Bump L":case "Bump R":
                case "Inflate Bump L":case "Inflate Bump R":case "Updraft Rise":case "Deflate":
                    f.SendEvent("ATTACK CANCEL");break;
            }
        }
        static bool MovingSkill(HeroController h){
            var s=h.cState;return s.dashing||s.airDashing||s.backDashing||s.isHarpoonDashing||s.superDashing||HookMotion(h);
        }
        static bool Control(HeroController h,bool allowParry=false) {
            if(!h || !h.isActiveAndEnabled || h.cState==null || h.controlReqlinquished ||
               !h.CanInput() || h.IsInputBlocked() || Time.timeScale<=0 || !Keys.Focused())return false;
            var s=h.cState;
            return !s.dead && !s.hazardDeath && !s.hazardRespawning && !s.transitioning && !s.isPaused &&
                !s.isInCutsceneMovement && !s.isCaptured && !s.isBinding && (allowParry||!s.parrying) && !s.casting &&
                !s.isUsingSilkSkill && !s.recoiling && !s.isToolThrowing && !s.mantling && !s.needolinPlayingMemory;
        }
        static bool AdjustHit(HealthManager __instance,ref HitInstance hitInstance,out TaggedHit __state){
            __state=new TaggedHit();
            var p=live;
            if(!p || !p.enabledMode || p.probe)return true;
            try{
                long now=p.clock.ElapsedMilliseconds;
                var h=HeroController.UnsafeInstance;
                bool blade=p.fight.actions.Adjust(__instance,ref hitInstance,now);
                bool spell=h&&hitInstance.Source==h.gameObject&&hitInstance.AttackType==AttackTypes.Spell&&p.fight.Bursting;
                if((blade||spell)&&__instance&&__instance.hp>0){
                    __state.Pool=Fight.HealthOf(__instance);__state.Hp=__state.Pool.hp;__state.Blade=blade;__state.Blast=spell;
                    __state.Third=blade&&p.fight.actions.ThirdBlade;
                    __state.Down=blade&&p.fight.actions.DownKick;
                    if(__state.Down){hitInstance.Direction=270;hitInstance.MagnitudeMultiplier=0;}
                    var rb=__instance.GetComponent<Rigidbody2D>();
                    if((spell||p.r.Combo==3)&&p.r.Skill(9)&&rb&&Mathf.Abs(rb.linearVelocity.x)>.2f&&
                       (h.transform.position.x-__instance.transform.position.x)*rb.linearVelocity.x<0){
                        __state.Back=true;hitInstance.DamageDealt+=hitInstance.DamageDealt/2;
                    }
                }
            }
            catch(Exception e){p.Fail(e);}
            return true;
        }
        void FixedUpdate(){
            if(probe||!enabledMode)return;
            var h=HeroController.UnsafeInstance;
            if(!h||h.cState==null||h.cState.dead||h.cState.transitioning||h.cState.recoiling||h.cState.isCaptured)return;
            AdvanceGuardRecoil(h);
            SolExitGravity(h);
            fight.KeepHeight(h);
            fight.actions.KeepHeight(h,clock.ElapsedMilliseconds);
        }
        void LateUpdate(){
            long start=clock.ElapsedMilliseconds;
            PresentFrame();
#if !GAMEPLAY_ONLY
            if(!probe&&media!=null){
                bool manual=lessonActive&&(!executionStarted||lessonReturn);
                media.SceneCast.PresentCast(enabledMode,manual?proxy:null);
            }
#endif
            lateCost=clock.ElapsedMilliseconds-start;
        }
        void PresentFrame(){
            if(probe)return;
#if !GAMEPLAY_ONLY
            ModeTick();TitleTick();if(nativeMenu!=null)nativeMenu.AwardTick();
            if(enabledMode&&nativeMenu!=null&&nativeMenu.HostIsOpen&&nativeHud!=null){
                media.Restore();nativeHud.Inventory();return;
            }
            var gm=GameManager.UnsafeInstance;
            if(PresentLesson())return;
            if(selectedYi&&newArrival&&introPending&&gm&&gm.IsGameplayScene()){
                var actor=HeroController.UnsafeInstance;
                if(actor&&actor.cState!=null){
                    float t=arrivalAt<0?0:Time.time-arrivalAt;
                    float u=Mathf.Clamp01(t/.94f);
                    string motion=arrival<=1?"下落":arrival==2?(t<.28f?"虚弱落地":"虚弱待机"):arrival==3?"治疗":"待机";
                    float phase=arrival<=1?u:arrival==2?(t<.28f?t/.28f:-1f):arrival==3?Mathf.Clamp01(t/.85f):-1;
                    media.Opening=true;media.Drop=arrival<=1?12f*(1-u*u):0;
                    try{media.Show(actor,motion,phase);}finally{media.Opening=false;media.Drop=0;}
                    if(arrival==0||arrivalAt<0)media.HideActor();
                    Prompt(arrival==2&&t>=.46f);
                    if(nativeHud!=null)nativeHud.ConcealHost();
                    return;
                }
            }
            if(!enabledMode||!gm||!gm.IsGameplayScene()){media.Restore();if(nativeHud!=null)nativeHud.SetVisible(false);return;}
            if(!Playing(gm)){
                var actor=HeroController.UnsafeInstance;
                if(actor&&actor.cState!=null)media.Show(actor,null,-1);
                else media.HideActor();
                if(nativeHud!=null)nativeHud.ConcealHost();
                return;
            }
            try{
                long now=clock.ElapsedMilliseconds;
                fight.actions.Present(now);
                var h=HeroController.UnsafeInstance;
                var special=fight.actions.Motion(h,now,r.Combo);
                // Keep transplanted animation frames, attack windows and source
                // hitboxes on the same clock even while Silksong reports attacking.
                float phase=fight.actions.Progress(now);
                if(special=="剑蓄力"){
                    
                    phase=Mathf.Clamp01((float)(r.SwordTime(now)-link.Charge)/Rules.SwordBuildMs);
                }
                fight.actions.FinishMotion(h,now,ref special,ref phase);
                fight.CastMotion(now,ref special,ref phase);
                if(r.ChargingGuard&&now-r.GuardStart>=Rules.PrepareAt&&h.cState.onGround&&!h.cState.swimming&&Control(h)){
                    special=now-r.GuardStart>=Rules.ReadyAt?"无量蓄满":"无量准备";
                    phase=Mathf.Clamp01((now-r.GuardStart-Rules.PrepareAt)/1516.67f);
                }
                if(bow.Aiming&&Control(h)){
                    media.DrawMode=bow.Selected;special="拉弓";phase=Mathf.Clamp01((now-drawnAt)/(float)ArrowReleaseMs);
                }
                if(drinking){special="治疗";phase=Mathf.Clamp01((now-drinkStart)/(float)drinkDuration);}
                media.Confiscated=r.Confiscated;
                ShowSolRoll(h,ref special,ref phase);media.Show(h,special,phase);
                if(nativeHud!=null){if(talking)nativeHud.ConcealHost();else nativeHud.Show(bow);}
            }catch(Exception e){media.Restore();Logger.LogWarning("暂停本地动作 "+e);media.Dispose();fight.actions.Cancel();}
#else
            if(enabledMode&&Playing(GameManager.UnsafeInstance))fight.actions.Present(clock.ElapsedMilliseconds);
#endif
        }
        GameObject blockedContact;
        int blockedFrame=-1;
        long contactGraceUntil,guardStop;
        // Input and queue deadlines use the monotonic clock. Damage volumes are
        // sampled by the physics loop, which stops for hit pause and slows on a
        // stagger. Do not spend contact protection while that loop is frozen.
        static long CombatStepMs {get{return (long)Math.Round(Time.fixedTimeAsDouble*1000);}}
        struct ParryCover {
            internal long until;
            long lastTouch,release;
            GameObject source;
            internal void Begin(GameObject hit,int duration,int action){
                lastTouch=CombatStepMs;
                until=lastTouch+duration;
                // Body contact can deal damage again after the configured
                // interval. A distinct attack volume can stay enabled into
                // the last physics step of recovery (e.g. a ground tendril).
                // Deduplicate only that uninterrupted hit. Bound its life so
                // standing inside a permanent damage field is never safe.
                source=hit&&hit.GetComponent<DamageHero>()&&!BodyContact(hit)?hit:null;
                release=until+action;
            }
            internal bool Covers(GameObject hit){
                var step=CombatStepMs;
                // A long-lived collider can report the original strike every
                // fixed step. Reject that exact uninterrupted contact through
                // recovery. A new projectile, a second swing after separation,
                // or a different child of the same boss keeps its own timing.
                if(step<release&&hit&&hit==source){
                    if(step-lastTouch<=Math.Ceiling(Time.fixedDeltaTime*1000)+1){
                        lastTouch=step;
                        return true;
                    }
                    source=null;
                }
                return step<until;
            }
        }
        ParryCover physicalCover,counterCover;
        void ClearParryCover(){physicalCover=counterCover=default(ParryCover);}
        const int CounterRepriseMs=520, KickRepriseMs=333, GuardRepriseMs=500;
        static bool BodyContact(GameObject obj){
            if(obj.GetComponent<HealthManager>())return true;
            switch(obj.name){
                case "Body Damager":case "Stomp Damager":case "Dash Collider":
                case "Body Collider":case "Damage Collider":case "Body":
                    return obj.GetComponentInParent<HealthManager>();
            }
            return false;
        }
        static bool DashProtected(HeroController h){
            return h&&!h.cState.dead&&!h.cState.transitioning&&!h.cState.swimming&&
                (h.cState.dashing||h.cState.airDashing||h.cState.backDashing||h.cState.shadowDashing||h.IsDashingDown()||(live&&KeyConfig.SolDash&&Time.time<live.rollTail));
        }
        static bool PhysicalStrike(GameObject source,HazardType kind,DamagePropertyFlags flags){
            if(!source||kind!=HazardType.ENEMY)return false;
            // Split cogs also carry a DamageHero marked ENEMY. It is the
            // machinery wound trigger, not a parryable enemy. The sibling
            // TinkEffect supplies the downstrike and must not grant Qi.
            if(source.GetComponent<CogMultiHitter>())return false;
            var hit=source.GetComponent<DamageHero>();
            if(LaceRisingBlade(source))return true;
            for(var a=source.transform;a;a=a.parent){
                if(a.name.StartsWith("lace_circle_slash",StringComparison.OrdinalIgnoreCase)||a.name=="Circle Slash Mutli"||
                   a.name.StartsWith("Lost_Lace_Cross_Slash")||a.name.StartsWith("Lost_Lace_Wake_Tendrils"))return false;
            }
            if(source.name=="Combo Slash BodyCatcher"||source.name=="MultiHit"||source.name=="MultiHit Air"||
               source.name=="Combo Slash 1"||source.name=="Combo Slash 2"||source.name=="Charge Hit"||source.name=="Downstab Hit"){
                var lace=source.GetComponentInParent<HealthManager>();
                if(lace&&(lace.name=="Lace Boss1"||lace.name=="Lace Boss2 New"||lace.name=="Lost Lace Boss"))return true;
            }
            if(source.name=="Circle Slash 1"||source.name=="Circle Slash 2")return false;
            if(hit&&hit.canClashTink)return true;
            if(source.name=="Projectile"&&((source.transform.parent&&source.transform.parent.name=="Dock Guard Slasher")||source.scene.name=="Dock_09"))return true;
            if(source.GetComponent<TinkEffect>()&&source.layer==(int)PhysLayers.PROJECTILES)return true;
            // Void is also applied to the creature itself. Only its body is physical.
            if(flags==DamagePropertyFlags.Void&&!source.GetComponentInParent<EnemyBullet>()&&BodyContact(source))return true;
            if((flags&(DamagePropertyFlags.Flame|DamagePropertyFlags.Acid|DamagePropertyFlags.SilkAcid|
                DamagePropertyFlags.Void|DamagePropertyFlags.Ink|DamagePropertyFlags.Salt))!=0)return false;
            // Some pool prefabs are plain ENEMY damage even though they emit a blast.
            Transform t=source.transform;
            for(int i=0;i<3&&t;i++,t=t.parent){
                string n=t.name;
                if(n.IndexOf("Explosion",StringComparison.OrdinalIgnoreCase)>=0||
                    n.IndexOf("pollen_flare",StringComparison.OrdinalIgnoreCase)>=0||
                    n.IndexOf("Blast",StringComparison.OrdinalIgnoreCase)>=0||
                    n.IndexOf("Fireball",StringComparison.OrdinalIgnoreCase)>=0||
                    (i==0&&n.StartsWith("Pop Damager")&&t.parent&&t.parent.name.StartsWith("Pollen Shot"))||
                    n.IndexOf("Flame Wave",StringComparison.OrdinalIgnoreCase)>=0)return false;
            }
            // Unmarked bodies, blades, summoned spikes, falling bells and slams.
            return true;
        }
        float recoilVelocity;
        void BeginGuardRecoil(HeroController h,GameObject source){
            RefreshSolMoves();Pulse(h,r.LastGuard==GuardResult.Counter?1:0);
            recoilVelocity=0;
            if(!KeyConfig.Recoil.Value||!h.cState.onGround||h.cState.swimming)return;
            var box=h.GetComponent<Collider2D>();if(!box)return;
            var bullet=source?source.GetComponentInParent<EnemyBullet>():null;
            float dx=source?source.transform.position.x-box.bounds.center.x:0;
            float dir=Mathf.Abs(dx)<.05f?(h.cState.facingRight?-1:1):-Mathf.Sign(dx);
            var rb=bullet?bullet.GetComponent<Rigidbody2D>():null;
            if(rb&&Mathf.Abs(rb.linearVelocity.x)>.1f)dir=Mathf.Sign(rb.linearVelocity.x);
            // GameStat 73954. The host supplies damage and projectile type, not ParryParam.
            float speed=240f;
            if(r.LastGuard==GuardResult.Perfect&&r.Jade(10))speed*=.75f;
            recoilVelocity=dir*speed*(box.bounds.size.y/39f);
            if(dir>0)h.FaceLeft();else h.FaceRight();
        }
        void AdvanceGuardRecoil(HeroController h){
            if(recoilVelocity==0)return;
            long remaining=guardStop-clock.ElapsedMilliseconds;
            if(remaining<=0||!KeyConfig.Recoil.Value||!h.cState.onGround||HostOwnsInput(h)||MovingSkill(h)||fight.Casting||drinking||bow.Aiming){
                recoilVelocity=0;return;
            }
            var box=h.GetComponent<Collider2D>();var rb=h.GetComponent<Rigidbody2D>();
            if(!box||!rb||(rb.constraints&RigidbodyConstraints2D.FreezePositionX)!=0){recoilVelocity=0;return;}
            var dir=Vector2.right*Mathf.Sign(recoilVelocity);
            float step=Mathf.Abs(recoilVelocity)*Mathf.Min(Time.fixedDeltaTime,remaining*.001f);
            var bounds=box.bounds;
            foreach(var hit in Physics2D.BoxCastAll(bounds.center,new Vector2(bounds.size.x*.99f,bounds.size.y*.9f),0,dir,step+.035f,
                (1<<(int)PhysLayers.TERRAIN)|(1<<(int)PhysLayers.SOFT_TERRAIN))){
                if(hit.collider&&!hit.collider.isTrigger&&Vector2.Dot(dir,hit.normal)<-.35f){
                    step=Mathf.Min(step,Mathf.Max(0,hit.distance-.035f));recoilVelocity=0;
                }
            }
            rb.position+=dir*step;
        }
        bool GuardRooted(HeroController hero){
            long now=clock.ElapsedMilliseconds;
            return hero.cState.onGround&&(now<guardStop||now<r.GuardUntil||r.Defending(now)||r.ChargingGuard);
        }
        // Original ParryArea and ParryAreaAir, scaled from the 39-unit reference body.
        readonly System.Collections.Generic.List<Collider2D> guardHits=new System.Collections.Generic.List<Collider2D>();
        long pogoUntil,kickJumpUntil;
        static void CheckKickJump(HeroController __instance,out bool __state){
            var p=Active(__instance);
            __state=p&&__instance.cState.bouncing&&p.clock.ElapsedMilliseconds<p.kickJumpUntil;
            if(__state)__instance.cState.bouncing=false;
        }
        static void RestoreKickJump(HeroController __instance,bool __state){
            if(__state)__instance.cState.bouncing=true;
        }
        static void ConsumeKickJump(HeroController __instance){
            var p=Active(__instance);
            if(p&&p.clock.ElapsedMilliseconds<p.kickJumpUntil){
                __instance.cState.bouncing=false;p.kickJumpUntil=0;
            }
        }
        // Bounce(true) only sets flags. Seed the same vertical speed immediately
        // so a down input or a short bounce cannot leave the hero falling.
        // Nine Sols ParryParam.LiftYForce can be negative. Resolve the local
        // contact instead of the owner transform (large bosses and child attacks).
        static bool FromAbove(HeroController h,GameObject source){
            if(!source||source==GameManager.UnsafeInstance.gameObject)return false;
            var at=Fight.Origin(h);
            var hit=source.GetComponent<Collider2D>();
            var point=hit&&hit.isActiveAndEnabled?hit.ClosestPoint(at):(Vector2)source.transform.position;
            if(hit&&hit.isActiveAndEnabled&&(point-at).sqrMagnitude<.0001f)point=hit.bounds.center;
            var delta=point-at;
            // A descending blade can already extend past the player at first
            // contact. Use the attacker's body and motion for melee sweeps.
            var owner=source.GetComponentInParent<HealthManager>();
            if(owner&&!source.GetComponentInParent<EnemyBullet>()){
                var body=owner.GetComponent<Rigidbody2D>();
                var bounds=owner.GetComponent<Collider2D>();
                var offset=(bounds&&bounds.enabled?(Vector2)bounds.bounds.center:(Vector2)owner.transform.position)-at;
                bool diving=source.name=="Downstab Hit";
                if(!diving&&owner.name.Contains("Lace"))
                    foreach(var f in owner.GetComponents<PlayMakerFSM>())
                        if(f.FsmName=="Control"&&(f.ActiveStateName=="Downstab"||f.ActiveStateName=="Dstab Multihit"))diving=true;
                if(diving)return true;
                if(body&&body.linearVelocity.y< -2f&&offset.y>.12f&&offset.y>=Mathf.Abs(offset.x)*.35f)return true;
            }
            return delta.y>.12f&&delta.y>=Mathf.Abs(delta.x)*.35f;
        }
        static bool KickBounce(HeroController h){
            h.cState.bouncing=false;
            if(!h.Bounce(true))return false;
            if(live){live.RefreshSolMoves();live.kickJumpUntil=live.clock.ElapsedMilliseconds+300;}
            var body=h.GetComponent<Rigidbody2D>();
            if(body)body.linearVelocity=new Vector2(body.linearVelocity.x,Mathf.Max(12f,h.BOUNCE_VELOCITY));
            return true;
        }
        static readonly System.Reflection.FieldInfo downMask=AccessTools.Field(typeof(TinkEffect),"directionMask");
        static readonly System.Reflection.FieldInfo slideTips=AccessTools.Field(typeof(HitSlidePlatform),"tinkers");
        static bool FanSurface(Collider2D box){
            // Some fans have only a trigger and a damage FSM. Their native
            // TINK DOWN transition supplies the safe interval during recoil.
            // Boss multi-hit zones also use layer 17. Never match by layer alone.
            if(!(box is CircleCollider2D)||box.GetComponent<DamageHero>()||!box.GetComponent<DamageEnemies>())return false;
            var hazard=FSMUtility.LocateFSM(box.gameObject,"FSM");
            if(!hazard||!hazard.isActiveAndEnabled||hazard.ActiveStateName!="Idle")return false;
            var active=hazard.Fsm.ActiveState;
            if(active!=null&&active.Transitions!=null)foreach(var edge in active.Transitions)
                if(edge.EventName=="TINK DOWN"&&edge.ToState=="Tink D")return true;
            return false;
        }
        static bool SplitSaw(Collider2D box){
            // The shortcut cogs separate their live nail response and hazard
            // into sibling triggers. The sensor, never the damage volume, bounces.
            if(!(box is CircleCollider2D)||!box.GetComponent<DamageEnemies>()||box.GetComponent<DamageHero>())return false;
            var parent=box.transform.parent;
            if(!parent||box.name!="Enemy Damager")return false;
            var damage=parent.Find("Hero Damager");
            var motor=damage?damage.GetComponent<CogMultiHitter>():null;
            return motor&&motor.isActiveAndEnabled;
        }
        static bool GrinderSurface(Collider2D box){
            // The moving press has a physical parent, a moving nail face and
            // a separate contact FSM. The player still has to reach the face
            // before the damaging body, including during an upward stroke.
            if(!(box is BoxCollider2D)||box.name!="Tinker"||!box.attachedRigidbody)return false;
            var root=box.transform.parent;
            if(!root||box.attachedRigidbody.transform!=root||!root.name.StartsWith("Understore_Grinder",StringComparison.Ordinal))return false;
            var harm=root.Find("Hero Damager");
            return harm&&FSMUtility.LocateFSM(harm.gameObject,"Multihitter");
        }
        static bool SpikedLure(Collider2D box){
            // A bare lure receives the nail on the pendulum itself. The spiked
            // variant moves its receiver to the damage trigger under that body.
            if(!(box is PolygonCollider2D)||box.name!="Spike Collider"||!box.GetComponent<DamageHero>())return false;
            var pivot=box.attachedRigidbody;
            return pivot&&pivot.simulated&&pivot.transform==box.transform.parent&&
                pivot.GetComponent<TinkRigidbodyForce>()&&pivot.GetComponent<HarpoonHook>();
        }
        static bool PropSurface(Collider2D box){
            if(box.GetComponentInParent<HealthManager>())return false;
            // The solid spore handles its own blast and respawn. Never
            // treat the later explosion collider as the launch surface.
            if(box is CircleCollider2D&&box.GetComponent<Saltspore>())return true;
            if(box is PolygonCollider2D&&box.name.StartsWith("coral_lightning_rock",StringComparison.Ordinal))return true;
            if(box is BoxCollider2D&&box.name=="Fork Hit Reaction"&&box.transform.parent&&box.transform.parent.name=="Tuning Fork")return true;
            if(!box.attachedRigidbody)return false;
            if(box.GetComponent<TinkRigidbodyForce>()&&box.GetComponent<HarpoonHook>())return true;
            return box.GetComponent<ObjectBounce>()&&box.name.StartsWith("City_spot_lamp_wheeled_interactive",StringComparison.Ordinal);
        }
        static TinkEffect DownReceiver(Collider2D box){
            // A cannonball is still a live projectile after being struck.
            // Its own Control FSM changes direction and enemy damage on TINK DOWN.
            // Exclude its blast, inactive pooled instances and the falling flare.
            if(box.gameObject.layer==(int)PhysLayers.PROJECTILES){
                var tinker=box.GetComponent<TinkEffect>();
                if(!tinker||!tinker.isActiveAndEnabled||!tinker.IsActive||!tinker.RecoilHero||
                   !tinker.sendDirectionalFSMEvents||!box.attachedRigidbody||!box.attachedRigidbody.simulated||
                   downMask==null||((int)downMask.GetValue(tinker)&8)==0)return null;
                var stop=box.GetComponent<NonBouncer>();
                if(stop&&stop.active)return null;
                var control=FSMUtility.LocateFSM(box.gameObject,"Control");
                if(!control||!control.isActiveAndEnabled||control.Fsm.ActiveState==null)return null;
                foreach(var edge in control.Fsm.ActiveState.Transitions)
                    if(edge.EventName=="TINK DOWN")return tinker;
                return null;
            }
            // CogMultiHitter handles its own wound sequence, without DamageHero.
            // Only its enabled nail receiver is a spring surface, not every saw sprite.
            if(box.gameObject.layer==(int)PhysLayers.HERO_ATTACK){
                var spin=box.GetComponent<CogMultiHitter>();
                var saw=box.GetComponent<TinkEffect>();
                if(!saw||(spin?!spin.isActiveAndEnabled:!FanSurface(box)&&!SplitSaw(box)&&!GrinderSurface(box)&&!SpikedLure(box)))return null;
                var marker=box.GetComponent<NonBouncer>();
                return saw&&saw.isActiveAndEnabled&&saw.IsActive&&saw.RecoilHero&&
                    (!marker||!marker.active)&&downMask!=null&&((int)downMask.GetValue(saw)&8)!=0?saw:null;
            }
            if(box.gameObject.layer!=(int)PhysLayers.INTERACTIVE_OBJECT||box.GetComponent<DamageHero>())return null;
            var t=box.GetComponent<TinkEffect>();
            if(!t||!t.isActiveAndEnabled||!t.IsActive||!t.RecoilHero||downMask==null)return null;
            int mask=(int)downMask.GetValue(t);
            if((mask&8)==0)return null;
            // A wheeled lamp needs its own TINK DOWN as well as hero recoil.
            // The same mask appears on NPC reactions in the docks and forge.
            if(mask!=8||!box.name.StartsWith("Tinker Down",StringComparison.Ordinal)){
                if(!PropSurface(box))return null;
            }
            // A short rail crate also has a thin "Ignore Projectile" lip.
            // Rebounding there first would skip the actual input to the rail.
            var rail=t.GetComponentInParent<HitSlidePlatform>();
            if(rail&&slideTips!=null){
                var receivers=slideTips.GetValue(rail) as TinkEffect[];
                if(receivers!=null&&receivers.Length!=0&&Array.IndexOf(receivers,t)<0)return null;
            }
            var no=box.GetComponent<NonBouncer>();
            return no&&no.active?null:t;
        }
        internal static bool TryPogo(HeroController h,Collider2D box,long now,bool airGuard=false){
            var p=Active(h);if(!p||!box||(airGuard&&Progress.Campaign&&!p.r.Skill(10))||h.cState.onGround||now<p.pogoUntil||Fight.Enemy(box))return false;
            var origin=Fight.Origin(h);
            if(h.controlReqlinquished||h.cState.shroomBouncing)return false;
            var contact=box.ClosestPoint(origin);
            // ClosestPoint returns the query itself inside a trigger. The
            // native pod tests a downstrike against the overlapping shape.
            // Keep the stricter below-only check for teeth, spikes and props.
            if(contact.y>origin.y)return false;
            var pod=box.GetComponentInParent<BouncePod>();
            var balloon=box.GetComponentInParent<BounceBalloon>();
            var mushroom=box.GetComponentInParent<BounceShroom>();
            var downward=pod||balloon||mushroom?null:DownReceiver(box);
            if(contact.y==origin.y){
                if(!pod&&!balloon&&!mushroom&&!downward)return false;
                if(!box.OverlapPoint(origin))return false;
            }
            if(box.name=="Tink Collider"&&box.attachedRigidbody&&box.attachedRigidbody.name.StartsWith("Mite Trap",StringComparison.Ordinal)){
                if(Physics2D.Linecast(origin,box.ClosestPoint(origin),1<<(int)PhysLayers.TERRAIN)||
                   !p.fight.actions.TripMite(box,origin))return false;
            }else if(downward){
                if((box.gameObject.layer==(int)PhysLayers.HERO_ATTACK||!box.name.StartsWith("Tinker Down",StringComparison.Ordinal))&&
                    (origin.y<=box.bounds.center.y||Physics2D.Linecast(origin,contact,1<<(int)PhysLayers.TERRAIN)))return false;
                if(!Actions.HitDownTink(downward,origin))return false;
            }else if(pod||balloon){
                // Preserve the prop's own checks, queued hit, deformation and sound.
                var kick=new HitInstance{Source=h.gameObject,IsHeroDamage=true,IsFirstHit=true,
                    AttackType=AttackTypes.Nail,IsNailTag=true,DamageDealt=1,Multiplier=1,MagnitudeMultiplier=0,
                    Direction=270f,UseBouncePodDirection=true,BouncePodDirection=270f,SilkGeneration=HitSilkGeneration.None};
                if(pod&&(!pod.isActiveAndEnabled||!pod.WillRespond(kick)))return false;
                if(!pod&&!balloon.isActiveAndEnabled)return false;
                var response=pod?pod.Hit(kick):balloon.Hit(kick);
                if(response.response!=IHitResponder.Response.GenericHit)return false;
            }else{
                // BouncePod.Awake installs NonBouncer to suppress the generic recoil.
                // Only consult that marker for objects without their own hit responder.
                var no=box.GetComponentInParent<NonBouncer>();
                if(no&&no.active)return false;
                var damage=box.GetComponent<DamageHero>();
                int layer=box.gameObject.layer;
                // HeroDownAttack.OnTriggerEnter2D / ContinueBounceTrigger. Only the
                // native downward-contact layers accept untagged spike triggers.
                if(damage){
                    if(!damage.isActiveAndEnabled||damage.hazardType!=HazardType.SPIKES||
                        (layer!=(int)PhysLayers.HERO_ATTACK&&layer!=(int)PhysLayers.INTERACTIVE_OBJECT&&
                         layer!=(int)PhysLayers.ENEMIES&&layer!=(int)PhysLayers.BOUNCER))return false;
                }else if(layer!=(int)PhysLayers.BOUNCER&&!mushroom&&!box.CompareTag("Recoiler"))return false;
            }
            // Balloons immediately take control and run their own pull and launch.
            if(balloon&&h.controlReqlinquished){p.RefreshSolMoves();p.pogoUntil=now+180;return true;}
            if(downward){
                // These are nail-recoil receivers, not the short combat kick.
                // Match NailSlash.DoDownspikeBounce, including jump steps,
                // recovery and immediate restoration of aerial actions.
                h.DownspikeBounce(false);
                p.RefreshSolMoves();p.kickJumpUntil=now+300;
            }else if(!KickBounce(h))return false;
            if(box.GetComponent<DamageHero>()||downward)h.StartDownspikeInvulnerability();
            if(mushroom){
                var bounce=FSMUtility.LocateFSM(mushroom.gameObject,"Bounce Shroom");
                if(bounce)bounce.SendEvent("BOUNCE UPWARD");else mushroom.BounceLarge(true);
            }
            p.pogoUntil=now+180;
            p.fight.actions.Pose(h,airGuard?"Kick Clash":"踢中",now,airGuard?333:250);
            if(p.fight.actions.Sound!=null)p.fight.actions.Sound(airGuard?"空中化解":"空中跳",h);
            if(p.fight.actions.HitFlash!=null)p.fight.actions.HitFlash(box.ClosestPoint(Fight.Origin(h)),"JumpKickHit Enemy");
            return true;
        }
        static bool FrontGuard(HeroController h,GameObject go,Collider2D source){
            var origin=Fight.Origin(h);float x=origin.x;
            // A vertical strike centred on the head has no meaningful left/right side.
            var body=h.GetComponent<Collider2D>();
            if(body&&source&&source.enabled){
                var b=body.bounds;var hit=source.bounds;
                if(hit.center.y>b.center.y+b.extents.y*.55f&&
                   hit.min.x<=b.center.x&&hit.max.x>=b.center.x&&
                   (Mathf.Abs(hit.center.x-b.center.x)<=b.extents.x||
                    hit.center.y-b.center.y>Mathf.Abs(hit.center.x-b.center.x)*1.5f))return true;
            }
            // A blade extending through Yi can have its centre behind him.
            // Use the wielder for overlapping melee volumes, the projectile itself for shots.
            var owner=go.GetComponentInParent<HealthManager>();
            float from=source&&source.enabled?source.bounds.center.x:go.transform.position.x;
            if(owner&&source&&source.enabled&&!go.GetComponentInParent<EnemyBullet>()&&
                source.bounds.min.x<=x&&source.bounds.max.x>=x)
                from=owner.transform.position.x;
            return (from-x)*(h.cState.facingRight?1:-1)>=-.04f;
        }
        void GuardArea(HeroController h,long now){
            if(now>=r.GuardUntil||now<r.GuardStart||!Control(h,true))return;
            // Invulnerability disables hostile parries, not traversal contacts.
            bool vulnerable=h.CanTakeDamage();
            if(!vulnerable&&h.cState.onGround)return;
            var body=h.GetComponent<Collider2D>();if(!body||!body.enabled)return;
            var b=body.bounds;float unit=b.size.y/39f;bool air=!h.cState.onGround;
            Vector2 center=new Vector2(b.center.x,b.min.y+unit*(air?10f:17.3f));
            var filter=new ContactFilter2D();filter.useTriggers=true;
            guardHits.Clear();
            Physics2D.OverlapBox(center,new Vector2(air?40:30,air?60:40)*unit,0,filter,guardHits);
            DamageHero best=null;float nearest=float.MaxValue;
            foreach(var box in guardHits){
                if(!box||box.transform.IsChildOf(h.transform))continue;
                if(air&&TryPogo(h,box,now,true)){
                    r.FinishPogo();return;
                }
                if(!vulnerable)continue;
                var hazard=box.GetComponent<DamageHero>();
                if(!hazard&&box.attachedRigidbody&&box.attachedRigidbody.gameObject!=box.gameObject&&
                    box.attachedRigidbody.GetComponent<Collider2D>()==null)
                    hazard=box.attachedRigidbody.GetComponent<DamageHero>();
                if(!hazard||!hazard.isActiveAndEnabled||!hazard.CanCauseDamage||hazard.damageDealt<=0||
                    hazard.GetComponent<CogMultiHitter>()||
                    hazard.hazardType!=HazardType.ENEMY||box.GetComponentInParent<EnemyBullet>()||
                    (hazard.damagePropertyFlags&(DamagePropertyFlags.Self|DamagePropertyFlags.HazardDamageOverride))!=0)continue;
                if(!r.Counter&&!PhysicalStrike(hazard.gameObject,hazard.hazardType,hazard.damagePropertyFlags))continue;
                if(!air&&!r.Counter&&!FrontGuard(h,hazard.gameObject,box))continue;
                var origin=(Vector2)b.center;var point=box.ClosestPoint(origin);
                var dist=(point-origin).sqrMagnitude;
                if(dist>=nearest||Physics2D.Linecast(origin,point,1<<(int)PhysLayers.TERRAIN))continue;
                nearest=dist;best=hazard;
            }
            if(!best)return;
            int damage=best.damageDealt;
            Deflect(h,best.gameObject,ref damage,best.hazardType,best.damagePropertyFlags);
        }
        static bool TerrainHealth(PlayerData __instance,ref int __0){
            if(live&&live.enabledMode&&live.player==__instance&&Progress.Maxed&&__0>0){
                Progress.Debit(__instance,ref __0);return __0>0;
            }
            return true;
        }
        void ReleaseBeforeImpact(HeroController h,long now){
            if(!r.ChargingGuard||!h.cState.onGround||h.cState.swimming||!Keys.Focused()||
               Keys.Held(KeyConfig.Guard.Value)||now-r.GuardStart<Rules.ReadyAt)return;
            if(r.CounterReady(now,false,link.Frame,Rules.ReadyAt)){
                fight.actions.Pose(h,"Parry Stance Flash",now,850);
                if(fight.actions.Sound!=null)fight.actions.Sound("蓄力反击",h);
            }
        }
        static bool Deflect(HeroController __instance,GameObject go,ref int damageAmount,HazardType hazardType,DamagePropertyFlags damagePropertyFlags) {
            if((hazardType!=HazardType.ENEMY&&hazardType!=HazardType.EXPLOSION)||
                (damagePropertyFlags&(DamagePropertyFlags.HazardDamageOverride|DamagePropertyFlags.Self))!=0)return true;
            var p=live;
            if(!p || p.probe || !p.enabledMode || p.r.Native==null||p.player!=PlayerData.instance||p.scene!=SceneData.instance)return true;
            try {
                long now=p.clock.ElapsedMilliseconds;

                bool physical=PhysicalStrike(go,hazardType,damagePropertyFlags);
                if(__instance==HeroController.UnsafeInstance&&damageAmount>0&&go!=__instance.gameObject&&
                   p.fight.SealDash(now)&&Playing(GameManager.UnsafeInstance)&&!__instance.controlReqlinquished&&
                   !__instance.cState.transitioning&&!__instance.cState.dead)return false;
                if(physical&&now>=p.r.GuardUntil&&p.physicalCover.Covers(go)&&
                   __instance==HeroController.UnsafeInstance&&damageAmount>0&&go!=__instance.gameObject&&
                   Playing(GameManager.UnsafeInstance)&&!__instance.controlReqlinquished){
                    if(go)BreakConch(go.GetComponentInParent<ConchProjectileCollision>());
                    return false;
                }
                if(p.counterCover.Covers(go)&&__instance==HeroController.UnsafeInstance&&
                   damageAmount>0&&go!=__instance.gameObject&&Playing(GameManager.UnsafeInstance)&&
                   !__instance.controlReqlinquished&&!__instance.cState.dead&&!__instance.cState.transitioning&&
                   !(p.r.Counter&&now>=p.r.GuardStart&&now<p.r.GuardUntil)){
                    if(go)BreakConch(go.GetComponentInParent<ConchProjectileCollision>());
                    return false;
                }
                // HeroDash sets dashing for both ground and air. CancelDash clears it
                // synchronously. Never carry a timer into sprint, landing or a cancelled dash.
                if(__instance==HeroController.UnsafeInstance&&DashProtected(__instance)&&
                   (hazardType==HazardType.ENEMY||hazardType==HazardType.EXPLOSION)&&damageAmount>0&&
                   (damagePropertyFlags&(DamagePropertyFlags.Self|DamagePropertyFlags.HazardDamageOverride))==0&&
                   go!=__instance.gameObject&&!__instance.controlReqlinquished&&Playing(GameManager.UnsafeInstance))return false;
                if(__instance!=HeroController.UnsafeInstance || !Playing(GameManager.UnsafeInstance) ||
                   !Control(__instance,true) || __instance.damageMode!=DamageMode.FULL_DAMAGE || !__instance.CanTakeDamage())return true;
                if(damageAmount<=0||(damagePropertyFlags&DamagePropertyFlags.Self)!=0||go==__instance.gameObject||
                    hazardType==HazardType.RESPAWN_PIT)return true;
                p.ReleaseBeforeImpact(__instance,now);
                bool normal=go&&hazardType==HazardType.ENEMY&&
                    (damagePropertyFlags&DamagePropertyFlags.Self)==0;
                // Only physical enemy contact, never hazards, projectiles or forced damage.
                bool contact=normal&&!go.GetComponentInParent<EnemyBullet>()&&
                    go.GetComponent<HealthManager>();
                if(physical&&contact&&now<p.contactGraceUntil&&now>=p.r.GuardUntil)return false;
                if(physical&&p.fight.Crossing(go))return false;
                if(normal&&p.r.Jade(6)&&p.fight.Injecting(now)){
                    // PlayerHealth.ReceiveDamage IL_0085, state 54 (FooExplode).
                    p.r.Hurt(Math.Min(3,damageAmount)*4,now);
                    p.contactGraceUntil=now+300;return false;
                }
                // Multiple physics steps may report the same contact before the next input update.
                if(go&&p.blockedFrame==Time.frameCount&&p.blockedContact==go)return false;
                // Physics can deliver contact before Update processes the turn and guard.
                if(normal&&now>=p.r.GuardUntil&&(__instance.cState.onGround||p.r.Skill(10))&&Control(__instance)&&
                    !p.fight.Casting&&!p.drinking&&!p.bow.Aiming&&!p.r.ChargingGuard&&!MovingSkill(__instance)&&
                    !p.atBench&&Keys.Down(KeyConfig.Guard.Value))p.fight.StartGuard(__instance,p.r,p.link,now);
                // A swinging lure or cannonball can reach TakeDamage before GuardArea.
                if(normal&&!p.r.Counter&&!__instance.cState.onGround&&now>=p.r.GuardStart&&now<p.r.GuardUntil&&
                   (go.layer==(int)PhysLayers.PROJECTILES||go.layer==(int)PhysLayers.HERO_ATTACK&&go.name=="Spike Collider")&&
                   TryPogo(__instance,go.GetComponent<Collider2D>(),now,true)){
                    p.r.FinishPogo();p.blockedFrame=Time.frameCount;p.blockedContact=go;return false;
                }
                if(!physical&&!(p.r.Counter&&now<p.r.GuardUntil))return p.Incoming(__instance,ref damageAmount,now);
                if(!p.r.Counter&&now<p.r.GuardUntil&&__instance.cState.onGround&&go&&go!=GameManager.UnsafeInstance.gameObject){
                    var source=go.GetComponent<Collider2D>();
                    if(!FrontGuard(__instance,go,source))
                        return !p.physicalCover.Covers(go)&&p.Incoming(__instance,ref damageAmount,now);
                }
                int injuryBeforeGuard=p.r.Injury;
                // AccurateParry transfers existing debt before seven-wound self injury.
                double beforeTransfer=p.r.Transfer;
                if(!p.r.Block(now,true,damageAmount))return p.Incoming(__instance,ref damageAmount,now);
                #if !GAMEPLAY_ONLY
                if(p.r.Injury<injuryBeforeGuard)p.media.RecoverInjury();
#endif
                p.blockedFrame=Time.frameCount;p.blockedContact=go;
                p.guardStop=now+p.r.GuardStopMs;
                var state=__instance.cState;
                // Successful air parry owns the bounce even for a tall moving collider.
                bool kick=p.r.LastGuard!=GuardResult.Counter&&go&&(p.r.TrialBasics||p.r.Skill(10)) && !state.onGround && !state.wallSliding && !state.wallClinging && !state.dashing &&
                    !state.swimming && !state.isHarpoonDashing;
                bool counter=p.r.LastGuard==GuardResult.Counter;
                int reactionMs=counter?CounterRepriseMs:kick?KickRepriseMs:GuardRepriseMs;
                if(counter)p.counterCover.Begin(go,KeyConfig.CounterProtectionMs,reactionMs);
                else p.physicalCover.Begin(go,300,reactionMs);
                p.BeginGuardRecoil(__instance,go);
                if(kick){
                    if(FromAbove(__instance,go)){
                        // Refresh aerial resources, then replace the host's crest-dependent
                        // recoil. Keep a clear downward impulse without forcing terminal speed.
                        __instance.Bounce(true);
                        state.bouncing=false;p.RefreshSolMoves();p.kickJumpUntil=0;
                        __instance.RecoilDown();
                        var falling=__instance.GetComponent<Rigidbody2D>();
                        if(falling)falling.linearVelocity=new Vector2(falling.linearVelocity.x,
                            -14f);
                    }else if(!KickBounce(__instance)){
                        var body=__instance.GetComponent<Rigidbody2D>();
                        if(body)body.linearVelocity=new Vector2(body.linearVelocity.x,Mathf.Max(12,body.linearVelocity.y));
                    }
                }
#if !GAMEPLAY_ONLY
                if(p.r.LastGuard==GuardResult.Late)p.media.GuardContact(__instance,go,false,kick);
#endif
                if(p.r.LastGuard==GuardResult.Late){
                    if(go){
                        var shell=go.GetComponentInParent<ConchProjectileCollision>();
                        if(p.r.Jade(19)&&p.r.Skill(11)&&(shell||go.GetComponentInParent<EnemyBullet>()))
                            p.CounterHit(__instance,go,kick,now);
                        else if(shell)BreakConch(shell);
                    }
                    p.fight.actions.Pose(__instance,kick?"Kick Clash":state.onGround?"Parry Clash":"Air Clash",now,reactionMs);
                    if(p.fight.actions.Sound!=null)p.fight.actions.Sound("格挡",__instance);
                    p.Notify(kick?"太极踢反弹，回气并累积内伤":"普通格挡，回气并累积内伤");return false;
                }
                
#if !GAMEPLAY_ONLY
                p.media.GuardContact(__instance,go,true,kick);
#endif
                p.fight.actions.Pose(__instance,counter?"蓄力反击":kick?"Kick Clash":state.onGround?"Parry Clash":"Air Clash",now,reactionMs);
                string cue=counter?"无量成功":go&&go.GetComponentInParent<EnemyBullet>()?"弹道格挡":kick?"空中化解":"精准格挡";
                if(p.fight.actions.Sound!=null)p.fight.actions.Sound(cue,__instance);
                if(counter&&go&&!go.GetComponentInParent<EnemyBullet>()){
                    p.overlapCounter=go.GetComponentInParent<HealthManager>();
                    p.overlapUntil=now+Rules.CounterStopMs;
                }
                if(go)p.CounterHit(__instance,go,kick,now,beforeTransfer);
                p.Notify((counter?"无量反击命中 "+hazardType:kick?"空中格挡反弹":"精准格挡")+" · 气 "+p.r.Qi+" / "+p.r.MaxQi);
                return false;
            } catch(Exception e){p.Fail(e);return true;}
        }
        void Notify(string text){Logger.LogInfo(text);}
        void CheckMenu(long now,GameManager gm) {
            if(!gm || gm.GameState!=GameState.MAIN_MENU || SceneManager.GetActiveScene().name!="Menu_Title")return;
            if(checkedOnce) {if(quitAt>0 && now>=quitAt){quitAt=0;Application.Quit();}return;}
            if(probeAt==0) {probeAt=now+2000;return;}
            if(now<probeAt)return;
            var sample=new SceneData();
            Progress.Put(sample,517);
            sample.PersistentInts.OnBeforeSerialize();
            sample.PersistentInts.OnAfterDeserialize();
            bool read=Progress.Read(sample)==517;
            Progress.Put(sample,0);
            if(!read || Progress.Read(sample)!=0)throw new InvalidOperationException("进度测试失败 "+read);
            Report("通过 · 标题与独立进度读写 · 核对玉石 "+link.Jades+" · 帧长 "+link.Frame+" / 蓄力 "+link.Charge+" / 收招 "+link.Recovery+" / 特殊蓄力 "+link.Full);
            checkedOnce=true;quitAt=now+1100;
        }
        static System.Reflection.FieldInfo additiveList;
        // The host dereferences each entry before checking its owning scene. Destroyed
        // additive loaders left behind by the boss room break memory return at IL_001c.
        static void HeartUnload(Scene __0){
            if(!live||additiveList==null||!__0.IsValid())return;
            if(!Progress.InRematch&&(!live.selectedYi||!__0.name.StartsWith("Memory_Silk_Heart_",StringComparison.Ordinal)))return;
            var list=additiveList.GetValue(null) as System.Collections.IList;
            if(list==null)return;
            for(int i=list.Count-1;i>=0;i--){
                var item=list[i] as UnityEngine.Object;
                if(item)continue;
                list.RemoveAt(i);
                live.Logger.LogInfo("回场排除失效场景加载器 "+__0.name);
            }
        }
        PlayMakerFSM heartOwner;
        string heartStep;
        float heartSince,heartScan;
        bool heartFinished,heartRetried;
        void WatchHeart(HeroController h,PlayerData d){
            if(!enabledMode||(!h.controlReqlinquished&&!heartOwner)||
                h.cState.dead||h.cState.transitioning||h.cState.hazardRespawning||h.cState.isCaptured||h.cState.isInCutsceneMovement){
                heartOwner=null;heartStep=null;heartFinished=false;return;
            }
            if(!heartOwner){
                string room=SceneManager.GetActiveScene().name;
                if(room!="Bone_05"&&room!="Bone_05_Boss"&&room!="Ward_02"&&room!="Song_Tower_01"&&room!="Bone_East_08")return;
                if(Time.time<heartScan)return;
                heartScan=Time.time+.35f;
                foreach(var f in UnityEngine.Object.FindObjectsByType<PlayMakerFSM>(FindObjectsSortMode.None)){
                    if(f.name=="Silk Heart"&&f.FsmName=="Control"&&f.gameObject.scene.isLoaded&&
                       f.Fsm.GetState("Regen Last Silk")!=null&&f.Fsm.GetState("Collected")!=null&&f.ActiveStateName!="Collected"){
                        heartOwner=f;break;
                    }
                }
                if(!heartOwner)return;
            }
            if(!heartOwner.isActiveAndEnabled||!heartOwner.gameObject.scene.isLoaded){
                heartOwner=null;heartStep=null;heartFinished=false;return;
            }
            string step=heartOwner.ActiveStateName;
            if(step!=heartStep){
                heartStep=step;heartSince=Time.time;heartRetried=false;
                if(step=="Hero Up"||step=="Hero Up Memory 1st"||step=="Hero Up Memory 2"||step=="End")heartFinished=true;
                Logger.LogInfo("丝之心 "+step+" 丝 "+d.silk+"/"+d.CurrentSilkRegenMax);
            }
            if(d.CurrentSilkRegenMax<=0||h.cState.isPaused||GenericMessageCanvas.IsActive||d.isInventoryOpen)return;
            // The first heart waits for a silk chunk. A stale travel blocker can
            // prevent the host ticking regeneration even after the upgrade is saved.
            if(step=="Regen Last Silk"&&Time.time-heartSince>=2f){
                if(d.silk<d.CurrentSilkRegenMax&&!heartRetried){
                    heartRetried=true;
                    h.SetSilkRegenBlockedSilkHeart(false);
                    AccessTools.Method(typeof(HeroController),"StartSilkRegen").Invoke(h,null);
                    Logger.LogInfo("丝之心重启原生回丝 "+d.silk+"/"+d.CurrentSilkRegenMax);
                    return;
                }
                if(d.silk<d.CurrentSilkRegenMax&&Time.time-heartSince>=4f)
                    h.MaxRegenSilkInstant();
                if(heartOwner&&heartOwner.ActiveStateName==step&&d.silk>=d.CurrentSilkRegenMax){
                    heartOwner.SendEvent("REGENERATED SILK CHUNK");heartSince=Time.time;
                }
            }else if(step=="Collected"&&heartFinished&&h.cState.onGround&&!d.atBench&&!h.cState.isBinding){
                if(h.controlReqlinquished&&Time.time-heartSince<2f)return;
                if(h.controlReqlinquished)h.RegainControl();
                if(h.IsInputBlocked()&&GameManager.UnsafeInstance.GetEntryGateName()!="door_fastTravelExit"){
                    foreach(var gate in Resources.FindObjectsOfTypeAll<PlayMakerFSM>()){
                        if(gate.gameObject.scene!=SceneManager.GetActiveScene()||gate.name!="door_fastTravelExit"||gate.FsmName!="Teleport Arrive")continue;
                        string active=gate.ActiveStateName;
                        Logger.LogInfo("丝之心后快旅入口 "+active+" 入场 "+GameManager.UnsafeInstance.GetEntryGateName());
                        if(!gate.isActiveAndEnabled||active=="Wait For Boss Load"||active=="Wait For Position"||
                            active=="Init"||active=="Inert"||active=="Disable"||active=="End")
                            h.RemoveInputBlocker(gate.gameObject);
                    }
                }
                heartFinished=false;heartOwner=null;heartStep=null;
            }
        }
        // Only write on a long gameplay frame. Use the existing BepInEx log,
        // never a separate per-frame file or a callback on the audio thread.
        long lastFrameMs,updateCost,lateCost,nextReport;
        int lastCollection;
        void Update() {
            long now=clock.ElapsedMilliseconds;
            int collections=GC.CollectionCount(0);
            if(lastFrameMs>0 && now-lastFrameMs>=80 && now>=nextReport && !probe &&
               enabledMode && Playing(GameManager.UnsafeInstance) && Application.isFocused){
                nextReport=now+2000;
                Logger.LogInfo("YiSong frame gapMs="+(now-lastFrameMs)+" gc="+(collections-lastCollection)+
                    " updateMs="+updateCost+" lateMs="+lateCost+" scale="+Time.timeScale+
                    " scene="+SceneManager.GetActiveScene().name);
            }
            lastCollection=collections;lastFrameMs=now;lateCost=0;
            TickGameplay();
            updateCost=clock.ElapsedMilliseconds-now;
        }
        void TickGameplay() {
            try {
                long now=clock.ElapsedMilliseconds;
                var gm=GameManager.UnsafeInstance;
                // Binding timers must still expire during rolls, cinematics
                // and other frames on which we skip player combat input.
                if(fight.Binding)fight.ReleaseHolds();
                if(probe){CheckMenu(now,gm);return;}
                // Recovery is independent of combat input, including scripted movement.
                if(enabledMode&&gm&&player!=null&&player==PlayerData.instance&&gm.IsGameplayScene()&&
                   !gm.IsGamePaused()&&!player.isInventoryOpen&&player.health>0&&Keys.Focused()){
                    int injuryBefore=r.Injury;
                    r.AdvanceInjury(Time.unscaledDeltaTime);
#if !GAMEPLAY_ONLY
                    if(r.Injury<injuryBefore&&media!=null)media.RecoverInjury();
#endif
                }
#if !GAMEPLAY_ONLY
                if(lessonActive)return; // CounterLesson exclusively owns input until the release animation finishes.
                if(nativeMenu!=null&&nativeMenu.HostIsOpen){Reset(false);if(nativeMenu.IsOpen)nativeMenu.Tick();return;}
#endif
                #if LEGACY_MENU
                if(session!=null){TickMenu();return;}
#endif
                if(!Keys.Focused()){Reset(false);return;}
                var h=HeroController.UnsafeInstance;
                var d=PlayerData.instance;
                var s=SceneData.instance;
                if(d==null || s==null || !h || h.cState==null)return;
                // The host pause menu is the single entry point. When it is open,
                // Tab (or the configured fusion key) opens the guest pages above it.
                #if !GAMEPLAY_ONLY
                if(enabledMode&&NativeHud.DialogueActive()){fight.actions.StopFinisher();Reset(false);return;}
#endif
                // Control() is false during the boss's hit-stop. Preserve the
                // parry result and its recovery pose instead of resetting them.
                if(Playing(gm)&&Time.timeScale<=0&&!h.cState.isPaused&&!h.cState.dead&&!h.cState.recoiling&&!h.cState.transitioning&&!d.isInventoryOpen&&!GenericMessageCanvas.IsActive&&(fight.actions.Applies(h,now)||fight.actions.GuardImpact(now))){
                    fight.actions.HitPause(now);return;
                }
                if(!Playing(gm) || GenericMessageCanvas.IsActive || d.isInventoryOpen){Reset(false);return;}
                if(pendingMax&&Progress.Campaign&&h.gameObject.scene.IsValid()&&SceneManager.GetActiveScene().name=="Tut_01"){Progress.BeginMax(s);pendingMax=false;Logger.LogInfo("满级羿新档已初始化");}
                CheckIntro(h);
                WatchHeart(h,d);
                bool slotChanged=player!=d||scene!=s;
                if(slotChanged){Progress.BindSession(scene,s,player==d);player=d;scene=s;KeyConfig.ProtectMovement();access=-1;atBench=false;Reset(true);}
                SyncConditions(h,d);
                if(h.cState.dead&&d.health<=0){Reset(true);dead=true;return;}
                if(h.cState.hazardDeath||h.cState.hazardRespawning||h.cState.dead){Reset(false);return;}
                #if !GAMEPLAY_ONLY
                if(!introPending&&GuideTick(h))return;
#endif
                if(dead){Progress.RefillExtra();dead=false;atBench=false;}
                if(enabledMode&&!introPending&&!atBench)ExitGlideForCombat(h);
                if(!introPending&&Keys.Down(KeyConfig.Toggle.Value)&&Control(h)&&!d.atBench&&!h.cState.dashing&&!h.cState.attacking){
                    ClearParryCover();enabledMode=!enabledMode;ClearSolMoves();CancelBow(true);Reset(false);bonusHeal=0;reviveAt=0;
                    if(!enabledMode){
#if !GAMEPLAY_ONLY
                        media.Restore();
                        if(nativeHud!=null)nativeHud.SetVisible(false);
#endif
                        // Refresh the host masks from shared health without granting health.
                        EventRegister.SendEvent(EventRegisterEvents.HealthUpdate,null);
                    }
                    Notify(enabledMode?"切换为羿":"切换为大黄蜂");
                }
                int lastTool=Progress.Campaign&&!slotChanged?Progress.ToolCount(s):-1;
                int next=Progress.Flags(d);Progress.Observe(d,s,slotChanged);
#if !GAMEPLAY_ONLY
                if(lastTool>=0&&nativeMenu!=null&&Progress.ToolCount(s)>lastTool)nativeMenu.GrantNotices(lastTool,Progress.ToolCount(s));
#endif
                if(access!=next||revision!=Progress.Revision){
                    r.Sync(Progress.ReadTree(d,s,0));access=next;revision=Progress.Revision;
                }
                if(slotChanged){
                    trialGranted=false;
                    r.TrialBasics=!Progress.Campaign&&Environment.GetEnvironmentVariable("NW_TRIAL_BASICS")=="1"&&Environment.GetEnvironmentVariable("NW_SANDBOX")!=null;
                    Progress.LoadSupplies(s,r);
                }
                if(!trialGranted&&!introPending&&openingFinished&&Progress.FullTrial){
                    trialGranted=true;Logger.LogInfo("隔离全能力 已开启");
                    d.hasDash=d.hasWalljump=d.hasNeedolin=d.hasBrolly=d.hasDoubleJump=true;
                    d.hasSuperJump=d.hasHarpoonDash=d.hasNeedolinMemoryPowerup=true;
                }
                if(!r.Available(r.Style))r.Style=0;
                SyncBow();
                if(d.atBench && !atBench){Progress.RefillExtra();
                    Reset(true);
                    if(!r.Confiscated){
                        r.Bottles=r.BottleLimit;r.CommitSupplies();
                        if(bow.Unlocked){bow.FreeRefill();SaveBow();}
                    }
                    if(d.health>0&&d.health<d.maxHealth)h.AddHealth(d.maxHealth-d.health);
                }
                atBench=d.atBench;
                if(!enabledMode)return;
                #if LEGACY_MENU
                if(atBench && (Keys.Down(KeyCode.F5)||Keys.Down(KeyCode.F6))){BeginMenu(h,Keys.Down(KeyCode.F6)?1:0);return;}
#endif
                // Host motion can own input for longer than an entire fuse.
                // Keep the seal on its enemy while Yi rolls, mantles or swims.
                bool wallMove=h.cState.mantling||h.cState.wallSliding||h.cState.wallClinging||h.cState.wallScrambling;
                bool canKeepFlow=fight.HasFlow&&!atBench&&!h.cState.transitioning&&!h.cState.isCaptured&&
                    !h.cState.isBinding&&!h.cState.needolinPlayingMemory&&!h.cState.dead&&!h.cState.hazardDeath;
                bool travelMove=canKeepFlow&&(wallMove||h.cState.swimming||MovingSkill(h));
                if(canKeepFlow&&(!h.cState.isInCutsceneMovement||travelMove)){
                    if(travelMove)fight.EndFlowMotion();
                    fight.TickFlow(h,d,r,now);
                }
                if(h.cState.swimming){
                    if(r.ChargingGuard)r.StopPreparing(false);
                    if(r.Counter){r.Counter=false;r.GuardUntil=0;}
                    r.ChainUntil=0;
                    return;
                }
                r.EndCounterRecovery(now);
                TickSolMoves(h,now);
                bool counterLocked=(now<guardStop&&r.LastGuard==GuardResult.Counter)||r.Defending(now);
                fight.TrackGuard(h,now,counterLocked||drinking||bow.Aiming||fight.actions.ParryLocked(now));
                var sprint=Running(h);
                if(sprint&&!atBench){
                    fight.Sprinting(now,h.VelocityCurrent.x);
                    dashRecovery=now+250;
                    if(fight.WantsSeal(now)||(Keys.Down(KeyConfig.Attack.Value)&&!r.Holding)||((!Progress.Campaign||r.Skill(10))&&fight.AirParryRequested(h,now))){
                        fight.DuringDash(r,now,h);
                        sprint.SetState("Regain Control Normal");
                    }else if(h.controlReqlinquished){
                        fight.DuringDash(r,now,h);return;
                    }
                }
                if(MovingSkill(h))dashRecovery=now+250;
                bool transientMove=now<dashRecovery&&!h.cState.recoiling&&!h.cState.isBinding&&!h.cState.needolinPlayingMemory;
                if(!atBench&&((h.cState.isInCutsceneMovement&&!transientMove)||h.cState.isCaptured||h.cState.transitioning||
                    h.cState.isBinding||h.cState.needolinPlayingMemory||(h.controlReqlinquished&&!transientMove&&!h.cState.recoiling&&!h.cState.recoilFrozen))){
                    Reset(false,canKeepFlow&&wallMove);return;
                }
                if(!atBench)Passives(h,now);
                if(!atBench&&Control(h))fight.actions.Tick(h,now);
                var state=h.cState;
                if(!atBench&&r.Jade(6)&&fight.Casting&&!state.transitioning&&!state.isInCutsceneMovement&&
                   !state.isCaptured&&!state.isBinding&&!state.isPaused&&!state.needolinPlayingMemory&&
                   (!h.controlReqlinquished||state.recoiling||state.recoilFrozen)){
                    var cast=fight.Step(h,d,r,link,now);if(cast!=null)Notify(cast);return;
                }
                if(!atBench&&(MovingSkill(h)||(!Control(h)&&transientMove))&&
                    !state.transitioning&&!state.isCaptured&&!state.recoiling&&!state.isBinding&&!fight.Casting&&!state.needolinPlayingMemory){
                    fight.DuringDash(r,now,h);return;
                }
                if(atBench || !Control(h)) {
                    if(Keys.Down(KeyConfig.Guard.Value))Logger.LogInfo(atBench?"长椅上不能格挡":h.controlReqlinquished?"剧情或场景仍在控制角色，暂不格挡":"当前动作不能格挡");
                    Reset(false,!atBench&&!state.dead&&!state.transitioning&&!state.isCaptured);return;
                }
                if(!fight.Casting&&Keys.Down(KeyConfig.Style.Value)){
                    int old=r.Style;r.CycleStyle();
#if !GAMEPLAY_ONLY
                    if(nativeHud!=null&&r.Style!=old)nativeHud.FlashStyle();
#endif
                    return;
                }
                if(counterLocked)return;
                if(bow.Aiming){TryBow(h,now);return;}
                if(!fight.actions.FormLocked(now)&&!r.ChargingGuard&&Drink(h,now))return;
                if(!fight.actions.FormLocked(now)&&!r.ChargingGuard&&TryBow(h,now))return;
                string msg=fight.Step(h,d,r,link,now);
                if(now<r.GuardUntil)GuardArea(h,now);
                if((GuardRooted(h)||fight.actions.GroundForm(now)||fight.actions.Rooted(now))&&!h.cState.recoiling&&!HostOwnsInput(h)){
                    var guardBody=h.GetComponent<Rigidbody2D>();
                    if(guardBody)guardBody.linearVelocity=new Vector2(0,guardBody.linearVelocity.y);
                }
                if(!r.ChargingGuard&&!fight.Casting&&r.BorrowedUntil!=0)r.StopPreparing(false);
                if(msg!=null)Notify(msg);
            } catch(Exception e) {Fail(e);}
        }
    }
}








