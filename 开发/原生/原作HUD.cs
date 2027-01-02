using System;
using System.IO;
using HarmonyLib;
using System.Text;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using GlobalEnums;
using Object=UnityEngine.Object;

namespace NineWeave {
    internal sealed class NativeHud : IDisposable {
        sealed class Entry { public string Path,Sprite;public bool Active;public float X,Y,W,H,R,G,B,A;public int Order; }
        readonly string folder;
        readonly Action<string> log;
        readonly Rules rules;
        readonly List<Object> owned=new List<Object>();
        readonly List<Entry> entries=new List<Entry>();
        readonly Dictionary<string,Sprite> sprites=new Dictionary<string,Sprite>();
        Transform thread;
        readonly List<Renderer> threadParts=new List<Renderer>();
        readonly List<CanvasGroup> maskedGroups=new List<CanvasGroup>();
        void RestoreGroups(){
            foreach(var group in maskedGroups)if(group){group.alpha=1;Object.Destroy(group);}
            maskedGroups.Clear();
        }
        void SuppressThread(Camera camera){
            if(!thread||!canvas||!concealing||!GameCameras.SilentInstance||camera!=GameCameras.SilentInstance.hudCamera)return;
            foreach(var group in maskedGroups)if(group)group.alpha=0;
            thread.GetComponentsInChildren<Renderer>(true,threadParts);
            foreach(var part in threadParts)if(part){
                if(!hidden.ContainsKey(part))hidden.Add(part,part.forceRenderingOff);
                part.forceRenderingOff=true;
            }
        }
        readonly Dictionary<Renderer,bool> hidden=new Dictionary<Renderer,bool>();
        readonly Dictionary<string,Image> images=new Dictionary<string,Image>();
        GameObject canvas;
        Image styleIcon;
        Text styleLabel;
        Text conditionLabel;
        bool maggotHint;
        double maggotHintAt,notifiedDoseUntil;
        Image bowLock,pipeLock,cureBar,cureBack;
        readonly Color dimGear=new Color(.40f,.43f,.49f,.65f);
        Sprite GearMark(){
            // A self-contained lock, with no dependency on a particular
            // font having padlock or emoji glyphs.
            const int n=64;
            var tex=new Texture2D(n,n,TextureFormat.RGBA32,false);owned.Add(tex);
            var pixels=new Color32[n*n];var gold=new Color32(250,217,145,255);var dark=new Color32(24,21,22,250);
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                int a=x-32,b=Math.Max(0,y-43),rr=a*a+b*b;
                bool ring=y>=34&&rr>=9*9&&rr<=16*16;
                bool baseBox=Math.Abs(a)<=22&&y>=5&&y<=35;
                if(ring||baseBox)pixels[y*n+x]=(a*a+(y-23)*(y-23)<25||Math.Abs(a)<3&&y<=22&&y>=12)?dark:gold;
                else if(y>=33&&rr>=6*6&&rr<=19*19||Math.Abs(a)<=25&&y>=2&&y<=38)pixels[y*n+x]=dark;
            }
            tex.SetPixels32(pixels);tex.Apply(false,true);
            var icon=Sprite.Create(tex,new Rect(0,0,n,n),new Vector2(.5f,.5f),100);owned.Add(icon);return icon;
        }
        Image arrowFace,arrowHalo;
        readonly Sprite[] arrowArt=new Sprite[9];
        readonly Image[] meter=new Image[4];
        Image Picture(string name,Sprite art,Vector2 anchor,Vector2 position,Vector2 size,Color color){
            var go=new GameObject(name,typeof(RectTransform),typeof(Image));
            go.transform.SetParent(canvas.transform,false);
            var image=go.GetComponent<Image>();
            image.sprite=art;image.color=color;image.raycastTarget=false;
            var rect=image.rectTransform;rect.anchorMin=rect.anchorMax=anchor;
            rect.anchoredPosition=position;rect.sizeDelta=size;return image;
        }
        void BuildSupplies(){
            for(int i=0;i<9;i++){
                var bytes=new StringBuilder();
                for(int j=0;j<6;j++){
                    var part=Environment.GetEnvironmentVariable("NW_BOW_UI_"+i+"_"+j);
                    if(string.IsNullOrEmpty(part))break;
                    bytes.Append(part);
                }
                if(bytes.Length==0)continue;
                var tex=new Texture2D(2,2,TextureFormat.RGBA32,false);owned.Add(tex);
                if(!ImageConversion.LoadImage(tex,Convert.FromBase64String(bytes.ToString()),true))continue;
                var sprite=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),new Vector2(.5f,.5f),100);
                sprite.name="箭种等级"+i;owned.Add(sprite);arrowArt[i]=sprite;
            }
            var center=new Vector2(108,184);
            arrowHalo=Picture("箭槽底光",sprites["128 light_fade_circle"],Vector2.zero,center,Vector2.one*157,new Color(.06f,.14f,.19f,.95f));
            arrowFace=Picture("当前箭种",null,Vector2.zero,center,Vector2.one*100,Color.white);
            arrowFace.preserveAspect=true;
            for(int i=0;i<4;i++){
                var pos=new Vector2(-537+25*i,443);var anchor=new Vector2(.5f,.5f);
                meterBack[i]=Picture("补药底"+i,sprites["Block"],anchor,pos,new Vector2(46,28),new Color(.05f,.15f,.15f,.96f));
                meter[i]=Picture("补药格"+i,sprites["Block"],anchor,pos,new Vector2(46,28),new Color(.27f,1,.74f,1));
                meterEdge[i]=Picture("补药框"+i,sprites["BlockOutline"],anchor,pos,new Vector2(46,28),new Color(.86f,.89f,.74f,.9f));
            }
            log("九种弓箭图像 "+arrowArt.Count(a=>a!=null));
        }
        readonly Image[] meterBack=new Image[4],meterEdge=new Image[4];
        float styleUntil;
        public void FlashStyle(){styleUntil=Time.unscaledTime+1.6f;}
        BowRules bow;
        int lastStyle=-1,lastProgress=-1,lastAmmo=-1,lastMode=-1,lastLevel=-1,lastCapacity=-1;
        readonly Dictionary<Image,int> arrowSlots=new Dictionary<Image,int>();
        readonly string[] iconNames={"一氣1","行雲1","收放1"};
        readonly string[] styleNames={"一气贯通","行云流水","收放自如"};
        bool ready;
        float nextHostScan;
        bool failed;
        static float N(string x){return float.Parse(x,CultureInfo.InvariantCulture);}
        static string D(string x){return Encoding.UTF8.GetString(Convert.FromBase64String(x));}
        public NativeHud(string path,Rules r,Action<string> report){folder=path;rules=r;log=report;Camera.onPreCull+=SuppressThread;}
        void Build(){
            var rows=File.ReadAllLines(Path.Combine(folder,"原作HUD.tsv"));
            canvas=new GameObject("九日原作战斗HUD",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
            canvas.transform.SetParent(null,false);Object.DontDestroyOnLoad(canvas);
            var c=canvas.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=40;
            var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
            foreach(var row in rows){var p=row.Split('\t');if(p[0]=="P"&&p.Length>=14)entries.Add(new Entry{Path=D(p[1]),Sprite=D(p[2]),Active=p[3]=="1",X=N(p[4]),Y=N(p[5]),W=N(p[6]),H=N(p[7]),R=N(p[8]),G=N(p[9]),B=N(p[10]),A=N(p[11]),Order=int.Parse(p[12],CultureInfo.InvariantCulture)});}
            foreach(var row in rows){var p=row.Split('\t');if(p[0]!="A"||p.Length<3)continue;
                var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);owned.Add(texture);
                if(!ImageConversion.LoadImage(texture,File.ReadAllBytes(Path.Combine(folder,p[2])),true))continue;
                var sprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),100);owned.Add(sprite);sprites[D(p[1])]=sprite;
            }
            var healthBase=entries.First(e=>e.Sprite=="HealthFrame");
            float innerWidth=healthBase.W-25f;
            foreach(var e in entries.OrderBy(e=>e.Order)){
                if(!ShowEntry(e))continue;Sprite s;if(!sprites.TryGetValue(e.Sprite,out s))continue;
                var go=new GameObject(e.Path,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));go.transform.SetParent(canvas.transform,false);
                var rect=go.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);
                bool health=e.Path.EndsWith("/Health")||e.Path.EndsWith("/RecoverableHealth");
                bool inset=health||e.Path.EndsWith("/BG renderer")||e.Path.EndsWith("/BG Outline");
                float rowY=inset||e.Sprite=="HealthFrame"?395:e.Path.Contains("/Potion/PotionIMG")?449:e.Path.Contains("/ParryCharge/ParryBalls/")?341:e.Y;
                rect.anchoredPosition=new Vector2(inset?healthBase.X:e.X,rowY);rect.sizeDelta=new Vector2(inset?innerWidth:e.W,e.H);
                rect.localEulerAngles=new Vector3(0,0,0);
                var image=go.GetComponent<Image>();image.sprite=s;image.color=new Color(e.R,e.G,e.B,e.A);image.raycastTarget=false;
                if(e.Sprite=="Rectangle_W_Left ori"){
                    // Only the middle contains the horizontal rules. The 5 px baked ends
                    // must not scale across the bar. Original Line_V supplies both ends.
                    var strip=Sprite.Create(s.texture,new Rect(6,0,s.texture.width-12,s.texture.height),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
                    owned.Add(strip);image.sprite=strip;
                }
                if(e.Sprite=="HealthFrame"){
                    var tex=s.texture;
                    var frameSprite=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(28,0,28,0));
                    owned.Add(frameSprite);image.sprite=frameSprite;image.type=Image.Type.Sliced;
                    image.pixelsPerUnitMultiplier=1.25f;
                }
                if(e.Path.EndsWith("/ParryPoint/BG")||e.Path.Contains("/ParryBalls/")&&e.Path.EndsWith("/BG")){
                    image.color=new Color(.84f,.77f,.55f,.86f);
                    rect.sizeDelta=Vector2.one*50;
                }
                if(e.Path.EndsWith("/GrayBG")){image.color=new Color(.025f,.062f,.09f,1);rect.sizeDelta=Vector2.one*46;}
                if(health){image.type=Image.Type.Filled;image.fillMethod=Image.FillMethod.Horizontal;image.fillOrigin=0;}
                if(e.Path.Contains("/RagePart_spr")){
                    int slot=Mathf.RoundToInt((e.X+687.36f)/28.8f);
                    rect.anchorMin=rect.anchorMax=Vector2.zero;
                    rect.anchoredPosition=new Vector2(177+slot*28.8f,184);
                    arrowSlots[image]=slot;if(e.Path.EndsWith("/RageBar"))ammoFills.Add(image);
                }
                if(e.Path.Contains("/ParryCharge/ParryBalls/"))qiIndices[e.Path]=Mathf.RoundToInt((e.X+655)/50);
                images[e.Path]=image;image.transform.SetAsLastSibling();
            }
            var menu=Path.Combine(folder,"原生菜单.tsv");
            if(File.Exists(menu))foreach(var row in File.ReadLines(menu)){
                var parts=row.Split('\t');if(parts.Length<3||parts[0]!="A"||!iconNames.Contains(D(parts[1])))continue;
                var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);owned.Add(texture);
                if(!ImageConversion.LoadImage(texture,File.ReadAllBytes(Path.Combine(folder,parts[2])),true))continue;
                var sprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),100);
                owned.Add(sprite);sprites[D(parts[1])]=sprite;
            }
            var icon=new GameObject("贴符方式",typeof(RectTransform),typeof(Image),typeof(Shadow));
            icon.transform.SetParent(canvas.transform,false);styleIcon=icon.GetComponent<Image>();
            styleIcon.raycastTarget=false;styleIcon.preserveAspect=true;
            styleIcon.rectTransform.anchorMin=styleIcon.rectTransform.anchorMax=Vector2.zero;
            foreach(var frame in images)if(frame.Key.EndsWith("/Max BG"))frame.Value.transform.SetAsLastSibling();
            foreach(var edge in entries.Where(v=>v.Sprite=="Line_V"&&v.Path.Contains("hud_line_")))
                edges.Add(Picture(edge.Path,sprites[edge.Sprite],Vector2.one*.5f,Vector2.zero,new Vector2(edge.W,edge.H-5),new Color(edge.R,edge.G,edge.B,edge.A)));
            styleIcon.rectTransform.anchoredPosition=new Vector2(80,77);styleIcon.rectTransform.sizeDelta=new Vector2(64,64);
            var label=new GameObject("符法",typeof(RectTransform),typeof(Text),typeof(Shadow));
            label.transform.SetParent(canvas.transform,false);styleLabel=label.GetComponent<Text>();
            styleLabel.font=Resources.FindObjectsOfTypeAll<Font>().FirstOrDefault(f=>f&&f.HasCharacter('经'));
            styleLabel.fontSize=28;styleLabel.raycastTarget=false;styleLabel.alignment=TextAnchor.MiddleLeft;
            styleLabel.rectTransform.anchorMin=styleLabel.rectTransform.anchorMax=Vector2.zero;
            styleLabel.rectTransform.anchoredPosition=new Vector2(291,77);styleLabel.rectTransform.sizeDelta=new Vector2(340,58);
            BuildSupplies();
            var lockIcon=GearMark();
            bowLock=Picture("弓锁",lockIcon,Vector2.zero,Vector2.zero,Vector2.one*38,Color.white);
            pipeLock=Picture("药锁",lockIcon,Vector2.up,new Vector2(269,-100),Vector2.one*32,Color.white);
            conditionLabel=Object.Instantiate(styleLabel,canvas.transform,false);
            conditionLabel.name="状态提示";conditionLabel.fontSize=24;
            var rectStatus=conditionLabel.rectTransform;
            rectStatus.anchorMin=rectStatus.anchorMax=Vector2.up;rectStatus.pivot=new Vector2(0,.5f);
            rectStatus.anchoredPosition=new Vector2(282,-250);rectStatus.sizeDelta=new Vector2(730,40);
            conditionLabel.color=new Color(1,.89f,.66f,.95f);
            var barSize=new Vector2(171,4);
            cureBack=Picture("解毒底",null,Vector2.up,new Vector2(368,-274),barSize,new Color(.08f,.11f,.12f,.82f));
            cureBar=Picture("解毒",null,Vector2.up,new Vector2(368,-274),barSize,new Color(.72f,1,.81f,.95f));
            cureBar.rectTransform.pivot=new Vector2(0,.5f);
            cureBar.rectTransform.anchoredPosition=new Vector2(282.5f,-274);
            ready=true;UpdateValues();log("九日原作HUD已接入 "+images.Count+" 个精灵");
        }
        static bool ShowEntry(Entry e){
            return e.Path.Contains("/RagePart_spr")&&(e.Path.EndsWith("/RageBar")||e.Path.EndsWith("/RageBar Frame")||e.Path.EndsWith("/RageBarBG"))||
                e.Path.Contains("HealthBarBase/")&&
                (e.Sprite=="HealthFrame"||e.Sprite=="Rectangle_W_Left ori"||e.Path.EndsWith("/BG renderer")||e.Path.EndsWith("/Health")||e.Path.EndsWith("/RecoverableHealth"))||
                e.Path.Contains("ParryCharge/ParryBalls/")&&e.Sprite=="CoreE"||
                e.Path.Contains("ParryCharge/ParryBalls/")&&e.Sprite=="ParryBalls"||
                e.Path=="LeftTop/EXP_RING/CoreBG"||e.Path=="LeftTop/EXP_RING/CoreB(ExpUILogic)"||e.Path=="LeftTop/EXP_RING/CoreB(ExpUILogic)/BarFill"||e.Path=="LeftTop/EXP_RING/CoreC"||e.Path=="LeftTop/EXP_RING/CoreD"||e.Path=="LeftTop/EXP_RING/HUD_Heart/Heart"||
                e.Path.Contains("Potion/")&&(e.Sprite=="Icon_BloodEmpty"||e.Sprite=="Icon_Blood");
        }
        readonly Dictionary<Component,string> reminders=new Dictionary<Component,string>();
        readonly Dictionary<ActionButtonIcon,string> originalLabels=new Dictionary<ActionButtonIcon,string>();
        void RefreshReminders(bool restore){
            foreach(var pair in originalLabels){
                var icon=pair.Key;if(!icon)continue;
                var label=AccessTools.Field(typeof(ActionButtonIconBase),"label").GetValue(icon) as Component;
                if(!label)continue;
                bool bind=icon.Action==GlobalEnums.HeroActionButton.CAST;
                if(!restore&&!bind&&icon.Action!=GlobalEnums.HeroActionButton.ATTACK)continue;
                var text=AccessTools.Property(label.GetType(),"text");
                if(restore){
                    var line=text.GetValue(label,null) as string;
                    if(line==KeyConfig.Label(KeyConfig.Drink.Value)||line==KeyConfig.Label(KeyConfig.Attack.Value))
                        text.SetValue(label,pair.Value,null);
                }else text.SetValue(label,KeyConfig.Label(bind?KeyConfig.Drink.Value:KeyConfig.Attack.Value),null);
            }
            if(restore)originalLabels.Clear();
            foreach(var pair in reminders){
                var component=pair.Key;if(!component)continue;
                var prop=AccessTools.Property(component.GetType(),"text");
                var current=prop.GetValue(component,null) as string;
                if(current=="喝药"&&restore)prop.SetValue(component,pair.Value,null);
                else if(current==pair.Value&&!restore)prop.SetValue(component,"喝药",null);
            }
            if(restore)reminders.Clear();
        }
        int lastHostHp=-1;
        float particleRescan;
        void HideHealParticles(){
            var data=PlayerData.instance;if(data==null)return;
            bool gained=data.health>lastHostHp;
            lastHostHp=data.health;
            if(gained)particleRescan=Time.unscaledTime+.06f;
            else if(particleRescan<=0||Time.unscaledTime<particleRescan)return;
            else particleRescan=0;
            // Pooled mask effects are detached from the HUD camera when spawned.
            foreach(var renderer in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)){
                if(!renderer||!renderer.transform.parent||renderer.transform.parent.name!="HP Up Particles(Clone)")continue;
                if(!hidden.ContainsKey(renderer))hidden.Add(renderer,renderer.forceRenderingOff);
                renderer.forceRenderingOff=true;
            }
        }
        public void Inventory(){ResetStack();
            if(canvas)canvas.SetActive(false);
            styleUntil=0;
            HideHostHud();
        }
        bool concealing;
        static readonly System.Reflection.FieldInfo popup=AccessTools.Field(typeof(UIMsgPopupBaseBase),"LastActiveMsgShared"),
            dialogue=AccessTools.Field(typeof(DialogueBox),"_instance"),open=AccessTools.Field(typeof(DialogueBox),"isBoxOpen"),
            running=AccessTools.Field(typeof(DialogueBox),"isDialogueRunning");
        AreaTitle area;
        float nextArea;
        Renderer[] areaParts=new Renderer[0];
        void AlignArrow(){
            if(!area&&Time.unscaledTime>=nextArea){
                nextArea=Time.unscaledTime+1;
                area=Object.FindFirstObjectByType<AreaTitle>(FindObjectsInactive.Include);
                if(area)areaParts=area.GetComponentsInChildren<Renderer>(true);
            }
            float y=184;
            if(area&&area.gameObject.activeInHierarchy&&GameCameras.SilentInstance){
                var cam=GameCameras.SilentInstance.hudCamera;
                foreach(var part in areaParts){
                    if(!part||!part.isVisible||!part.enabled||!cam)continue;
                    Vector3 v=cam.WorldToViewportPoint(part.bounds.center);
                    if(v.x>=0&&v.x<.32f&&v.y>0&&v.y<.21f){y=222;break;}
                }
            }
            if(arrowFace.rectTransform.anchoredPosition.y==y)return;
            arrowFace.rectTransform.anchoredPosition=arrowHalo.rectTransform.anchoredPosition=new Vector2(108,y);
            foreach(var slot in arrowSlots)slot.Key.rectTransform.anchoredPosition=new Vector2(177+slot.Value*28.8f,y);
        }
        static bool PopupActive(){
            var c=popup==null?null:popup.GetValue(null) as Component;
            return c&&c.gameObject.activeInHierarchy;
        }
        internal static bool DialogueActive(){
            var box=dialogue==null?null:dialogue.GetValue(null) as DialogueBox;
            return box&&((open!=null&&true.Equals(open.GetValue(box)))||(running!=null&&true.Equals(running.GetValue(box))));
        }
        static readonly HashSet<UIMsgProxy> messages=new HashSet<UIMsgProxy>();
        static void MessageState(UIMsgProxy __instance,bool __0){
            if(__0)messages.Add(__instance);else messages.Remove(__instance);
        }
        static bool InControl(){
            if(messages.Count>0){
                messages.RemoveWhere(m=>!m||!m.gameObject.activeInHierarchy);
                if(messages.Count>0)return false;
            }
            var h=HeroController.UnsafeInstance;
            if(!h||GenericMessageCanvas.IsActive)return false;
            var s=h.cState;
            if(s.transitioning||s.dead||s.isCaptured||s.hazardDeath||s.hazardRespawning)return false;
            if(DialogueActive())return false;
            // UIMsgProxy.SetIsInMsg locks pickups and inventory during full-screen grants.
            if(PlayerData.instance.disablePause&&CollectableItemPickup.IsPickupPaused&&InventoryPaneInput.IsInputBlocked)return false;
            // Playing the Needolin temporarily takes away input. Keep the HUD
            // through the kneel and recovery clips, after real message locks.
            if(s.needolinPlayingMemory)return true;
            if(h.controlReqlinquished||s.isInCutsceneMovement||!HudCanvas.IsVisible){
                var anim=h.GetComponent<tk2dSpriteAnimator>();
                if(anim&&anim.CurrentClip!=null&&anim.CurrentClip.name.StartsWith("Needolin",StringComparison.Ordinal))return true;
            }
            if(s.floating||s.umbrellaFloating||s.superDashOnWall||Mod.Running(h))return true;
            if(s.dashing||s.backDashing||s.shadowDashing||s.airDashing||s.superDashing||s.isHarpoonDashing||s.isSprinting||s.isBackSprinting||Mod.HookMotion(h))return true;
            if(s.isInCutsceneMovement)return false;
            if(!HudCanvas.IsVisible&&(PlayerData.instance.disablePause||h.controlReqlinquished||h.IsInputBlocked())&&
                !s.recoiling&&!s.recoilFrozen&&!s.wallSliding&&!s.wallClinging&&!s.attacking&&!s.casting&&!s.isUsingSilkSkill)return false;
            if(s.wallSliding||s.wallClinging||s.mantling||s.wallScrambling||s.isUsingSilkSkill||s.attacking||s.casting||s.parrying)return true;
            // HudCanvas.IsVisible is the host FSM flag. It also fades in ordinary traversal.
            if(!h.controlReqlinquished&&h.CanInput()&&!h.IsInputBlocked())return true;
            return !s.isPaused&&(!PlayerData.instance.disablePause||HudCanvas.IsVisible||s.recoiling||s.recoilFrozen);
        }
        public void ConcealHost(){ResetStack();concealing=true;if(ready)canvas.SetActive(false);HideHostHud();}
        readonly List<ControlReminderSingle> promptScan=new List<ControlReminderSingle>();
        readonly List<Transform> hostRoots=new List<Transform>();
        readonly List<Transform> lastScan=new List<Transform>();
        readonly List<Transform> rootScan=new List<Transform>();
        readonly List<RadialHudIcon> iconScan=new List<RadialHudIcon>();
        readonly List<Renderer> rendererScan=new List<Renderer>();
        readonly Dictionary<string,int> qiIndices=new Dictionary<string,int>();
        readonly HashSet<Image> ammoFills=new HashSet<Image>();
        bool Masked(Transform t){
            foreach(var g in maskedGroups)if(g&&g.transform==t)return true;
            return false;
        }
        void HideHostHud(){
            HideHealParticles();
            // Host FSMs can re-enable these renderers between scans.
            foreach(var pair in hidden)if(pair.Key)pair.Key.forceRenderingOff=true;
            foreach(var group in maskedGroups)if(group)group.alpha=0;
            if(Time.unscaledTime<nextHostScan)return;nextHostScan=Time.unscaledTime+.2f;
            var cameras=GameCameras.SilentInstance;if(!cameras||!cameras.hudCamera)return;
            cameras.hudCamera.GetComponentsInChildren<ControlReminderSingle>(true,promptScan);
            foreach(var prompt in promptScan){
                var component=AccessTools.Field(typeof(ControlReminderSingle),"actionText").GetValue(prompt) as Component;
                if(!component)continue;
                var prop=AccessTools.Property(component.GetType(),"text");
                string line=prop==null?null:prop.GetValue(component,null) as string;
                if(prompt.name=="羿·入场")continue;
                var icon=AccessTools.Field(typeof(ControlReminderSingle),"actionIcon").GetValue(prompt) as ActionButtonIcon;
                if(!icon||!icon.gameObject.activeInHierarchy)continue;
                if(icon.Action==GlobalEnums.HeroActionButton.CAST||icon.Action==GlobalEnums.HeroActionButton.ATTACK){
                    var label=AccessTools.Field(typeof(ActionButtonIconBase),"label").GetValue(icon) as Component;
                    if(label&&!originalLabels.ContainsKey(icon))originalLabels.Add(icon,AccessTools.Property(label.GetType(),"text").GetValue(label,null) as string);
                }
                if(line=="缚丝"||line=="縛絲"||line=="Bind")reminders[component]=line;
            }
            RefreshReminders(false);
            cameras.hudCamera.GetComponentsInChildren<Transform>(true,rootScan);
            // Compare identities before reading Unity names. A pooled HUD may replace
            // a subtree without changing the number of objects.
            bool changed=lastScan.Count!=rootScan.Count;
            for(int i=0;!changed&&i<rootScan.Count;i++)changed=!ReferenceEquals(lastScan[i],rootScan[i]);
            if(changed){
                lastScan.Clear();lastScan.AddRange(rootScan);hostRoots.Clear();
                foreach(var root in rootScan){if(!root)continue;string rootName=root.name;if(rootName!="Health"&&rootName!="Silk"&&rootName!="Silk Spool"&&rootName!="Thread"&&!((rootName=="Tool Icons"||rootName=="Extras"||rootName=="Crest Get Effects")&&root.parent&&root.parent.name=="Hud Canvas"))continue;
                    hostRoots.Add(root);
                }
            }
            foreach(var root in hostRoots){
                if(!root)continue;
                if(root.name=="Thread")thread=root;
                // RadialHudIcon uses UI.Image for its two rings, outside the Renderer list.
                if(root.name=="Tool Icons"&&!Masked(root)){
                    var mask=root.gameObject.AddComponent<CanvasGroup>();
                    if(mask){mask.alpha=0;maskedGroups.Add(mask);}
                }
                root.GetComponentsInChildren<RadialHudIcon>(true,iconScan);
                foreach(var icon in iconScan){
                    if(Masked(icon.transform))continue;
                    var group=icon.gameObject.AddComponent<CanvasGroup>();
                    if(group){group.alpha=0;maskedGroups.Add(group);}
                }
                root.GetComponentsInChildren<Renderer>(true,rendererScan);
                foreach(var renderer in rendererScan){
                    if(!hidden.ContainsKey(renderer))hidden.Add(renderer,renderer.forceRenderingOff);renderer.forceRenderingOff=true;
                }
            }
        }
        readonly List<Image> edges=new List<Image>(),marks=new List<Image>();
        int lastMax=-1;
        void LayoutHealth(int hp){
            if(hp<=0||lastMax==hp)return;
            lastMax=hp;
            var bg=entries.First(x=>x.Path.EndsWith("/BG renderer"));
            var tick=entries.First(x=>x.Path.EndsWith("/Line 30"));
            float unit=tick.X-entries.First(x=>x.Path.EndsWith("/Line s 15")).X;
            float left=bg.X-bg.W*.5f,width=(unit*=.8f)*hp;
            foreach(var pair in images){
                if(!pair.Key.Contains("HealthBarBase/"))continue;
                bool border=pair.Key.EndsWith("/Max BG");
                var rt=pair.Value.rectTransform;
                rt.anchoredPosition=new Vector2(left+width*.5f,395);
                rt.sizeDelta=new Vector2(width+(border?53:0),border?34:rt.sizeDelta.y);
            }
            foreach(var edge in edges)edge.rectTransform.anchoredPosition=new Vector2(edge.name.EndsWith("Left")?left-2:left+width+2,395);
            while(marks.Count<hp-1)marks.Add(Picture("原作血格"+marks.Count,sprites[tick.Sprite],Vector2.one*.5f,Vector2.zero,new Vector2(tick.W,tick.H),new Color(tick.R,tick.G,tick.B,tick.A)));
            for(int i=0;i<marks.Count;i++){
                marks[i].enabled=i<hp-1;
                marks[i].rectTransform.anchoredPosition=new Vector2(left+unit*(i+1)-2,390);
            }
        }
        CurrencyCounterStack stack;
        Transform currencyIcon,currencyRow;
        Transform stackParent;
        Vector3 stackOrigin,lastStack;
        bool movedStack;
        float nextStack;
        void ResetStack(){
            if(stack&&movedStack&&stack.transform.parent==stackParent&&(stack.transform.localPosition-lastStack).sqrMagnitude<.0001f)
                stack.transform.localPosition=stackOrigin;
            movedStack=false;
        }
        void AlignCurrency(){
            if(!stack&&Time.unscaledTime>=nextStack){
                nextStack=Time.unscaledTime+1;
                stack=Object.FindFirstObjectByType<CurrencyCounterStack>(FindObjectsInactive.Include);
                movedStack=false;
            }
            if(!stack||!stack.gameObject.activeInHierarchy||!GameCameras.SilentInstance)return;
            var cam=GameCameras.SilentInstance.hudCamera;if(!cam)return;
            var tr=stack.transform;
            if(!movedStack||stackParent!=tr.parent||(lastStack-tr.localPosition).sqrMagnitude>.0001f){
                stackParent=tr.parent;stackOrigin=tr.localPosition;
            }
            if(!currencyIcon||currencyRow.parent!=tr){
                foreach(var cc in stack.GetComponentsInChildren<CurrencyCounter>(true)){
                    var icon=cc.GetComponentsInChildren<Renderer>(true).FirstOrDefault(r=>r.name=="Geo Sprite");
                    if(icon){currencyIcon=icon.transform;currencyRow=cc.transform;break;}
                }
                if(!currencyIcon)return;
            }
            // Counter origins are near screen centre. Their child sprites carry the HUD offset.
            var pos=cam.WorldToScreenPoint(tr.position);
            var offset=cam.WorldToScreenPoint(currencyIcon.position)-cam.WorldToScreenPoint(currencyRow.position);
            var scale=canvas.GetComponent<Canvas>().scaleFactor;
            pos.x=120*scale-offset.x;
            pos.y=Screen.height-275*scale-offset.y;
            tr.position=cam.ScreenToWorldPoint(pos);lastStack=tr.localPosition;movedStack=true;
        }
        void UpdateValues(){
            for(int i=0;i<4;i++){
                var pos=new Vector2(-537+25*i+40*(rules.BottleLimit-3),443);
                meter[i].rectTransform.anchoredPosition=meterBack[i].rectTransform.anchoredPosition=meterEdge[i].rectTransform.anchoredPosition=pos;
            }
            AlignCurrency();if(PlayerData.instance!=null)LayoutHealth(Progress.Limit(PlayerData.instance));
            var data=PlayerData.instance;
            Sprite mark;
            float alpha=Mathf.Clamp01((styleUntil-Time.unscaledTime)/.32f);
            styleIcon.enabled=sprites.TryGetValue(iconNames[rules.Style],out mark)&&alpha>0;
            styleLabel.enabled=alpha>0;
            styleLabel.color=styleIcon.color=new Color(1,1,1,alpha);
            styleIcon.sprite=mark;
            if(lastStyle!=rules.Style||lastProgress!=rules.MedicineProgress){
                lastStyle=rules.Style;lastProgress=rules.MedicineProgress;
                styleLabel.text=styleNames[lastStyle];
                for(int i=0;i<4;i++)meter[i].enabled=i<lastProgress;
            }
            AlignArrow();
            bool armed=!NativeMenu.ShowingJade&&!PopupActive()&&bow!=null&&bow.Unlocked&&bow.Level(bow.Selected)>0;
            arrowFace.enabled=arrowHalo.enabled=armed;
            if(armed&&(lastAmmo!=bow.Ammo||lastMode!=(int)bow.Selected||lastCapacity!=bow.Capacity||lastLevel!=bow.Level(bow.Selected))){
                lastAmmo=bow.Ammo;lastMode=(int)bow.Selected;lastLevel=bow.Level(bow.Selected);lastCapacity=bow.Capacity;
                arrowFace.sprite=arrowArt[lastMode*3+lastLevel-1];
            }
            bool locked=rules.GearLocked;
            arrowFace.color=locked?dimGear:lastAmmo>0?Color.white:new Color(.6f,.65f,.7f,.65f);
            arrowFace.enabled=armed&&arrowFace.sprite;
            bowLock.enabled=locked&&arrowFace.enabled;
            if(bowLock.enabled)bowLock.rectTransform.anchoredPosition=arrowFace.rectTransform.anchoredPosition+new Vector2(26,-23);
            pipeLock.enabled=locked;
            double now=Time.timeAsDouble,left=rules.CureTimeLeft(now);
            // Equipment locks remain visible while cursed. Give instructions
            // once per infestation and once per effective first dose. Timing
            // out removes the bar without replaying the original message.
            bool showHint=rules.Maggoted&&!locked;
            if(showHint&&(!maggotHint||left>0&&now+left>notifiedDoseUntil+.001)){
                maggotHintAt=now;
                notifiedDoseUntil=left>0?now+left:0;
            }
            maggotHint=showHint;
            float hintAlpha=rules.Confiscated?1f:showHint?1f-Mathf.SmoothStep(0f,1f,(float)(now-maggotHintAt-3)):0f;
            conditionLabel.enabled=hintAlpha>0;
            conditionLabel.text=hintAlpha<=0?"":rules.Confiscated?"装备已被收走":left>0?"再喝一瓶解除泡蛆":"泡蛆  5 秒内喝两瓶解毒，期间不回血";
            conditionLabel.color=new Color(1,.89f,.66f,.95f*hintAlpha);
            cureBar.enabled=cureBack.enabled=!locked&&left>0;
            if(cureBar.enabled)cureBar.rectTransform.sizeDelta=new Vector2(171f*(float)(left/Rules.CureInterval),4);
            foreach(var slot in arrowSlots)
                slot.Key.enabled=armed&&slot.Value<bow.Capacity&&(!ammoFills.Contains(slot.Key)||slot.Value<bow.Ammo);
            foreach(var pair in images){
                if(pair.Key.EndsWith("/Health",StringComparison.Ordinal))pair.Value.fillAmount=data!=null&&data.maxHealth>0?Mathf.Clamp01((Progress.Hp(data)-rules.MissingTenths*.1f-(float)rules.InjuryPoints/24f)/Progress.Limit(data)):1;
                if(pair.Key.EndsWith("/RecoverableHealth",StringComparison.Ordinal))pair.Value.fillAmount=data!=null&&data.maxHealth>0?Mathf.Clamp01((Progress.Hp(data)-rules.MissingTenths*.1f)/Progress.Limit(data)):0;
                if(pair.Key.Contains("/Potion/PotionIMG")){
                    int n=Mathf.RoundToInt((pair.Value.rectTransform.anchoredPosition.x+658)/40);
                    pair.Value.enabled=n<rules.BottleLimit&&(!pair.Key.EndsWith("/GameObject",StringComparison.Ordinal)||n<rules.Bottles);
                    pair.Value.color=locked?dimGear:Color.white;
                }
                if(pair.Key.Contains("/ParryCharge/ParryBalls/")){
                    int index=qiIndices[pair.Key];
                    bool fill=pair.Key.EndsWith("/Fill",StringComparison.Ordinal);
                    pair.Value.enabled=index<rules.MaxQi&&(!fill||index<rules.DisplayQi);
                }
            }
        }
        public void Show(BowRules current){
            bow=current;
            if(failed||String.IsNullOrEmpty(folder)||(!ready&&!File.Exists(Path.Combine(folder,"原作HUD.tsv"))))return;
            try{if(!ready)Build();if(!Playing(GameManager.UnsafeInstance)||!InControl()){ConcealHost();return;}SetVisible(true);if(canvas&&canvas.activeInHierarchy){HideHostHud();UpdateValues();}}
            catch(Exception e){log("原作HUD未显示 "+e);Dispose();failed=true;}
        }
        public void SetVisible(bool visible){concealing=visible;if(canvas)canvas.SetActive(visible);if(!visible){RestoreGroups();ResetStack();styleUntil=0;RefreshReminders(true);foreach(var pair in hidden)if(pair.Key)pair.Key.forceRenderingOff=pair.Value;hidden.Clear();hostRoots.Clear();lastScan.Clear();rootScan.Clear();nextHostScan=0;lastHostHp=-1;particleRescan=0;}}
        static bool Playing(GameManager gm){return gm&&gm.GameState==GameState.PLAYING&&!gm.IsGamePaused()&&gm.IsGameplayScene();}
        public void Dispose(){RestoreGroups();ResetStack();Camera.onPreCull-=SuppressThread;RefreshReminders(true);if(canvas)Object.Destroy(canvas);foreach(var p in hidden)if(p.Key)p.Key.forceRenderingOff=p.Value;hidden.Clear();foreach(var o in owned)if(o)Object.Destroy(o);owned.Clear();sprites.Clear();images.Clear();arrowSlots.Clear();ammoFills.Clear();qiIndices.Clear();lastAmmo=lastStyle=-1;entries.Clear();ready=false;}
    }
}
