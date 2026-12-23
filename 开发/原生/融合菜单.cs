using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using HarmonyLib;
using TeamCherry.NestedFadeGroup;
using Object=UnityEngine.Object;
namespace NineWeave {
    internal sealed class NativeMenu : IDisposable {
        readonly string folder;
        readonly Rules rules;
        readonly Action<string> log;
        readonly Dictionary<int,RectTransform> nodes=new Dictionary<int,RectTransform>();
        readonly Dictionary<int,Text> texts=new Dictionary<int,Text>();
        readonly Dictionary<string,Sprite> images=new Dictionary<string,Sprite>();
        readonly List<Object> owned=new List<Object>();
        readonly List<int> skillNodes=new List<int>();
        readonly Dictionary<int,int> jadeNodes=new Dictionary<int,int>();
        GameObject canvas;
        Transform hostPaneRoot;
        InventoryPaneList hostList;
        readonly List<InventoryPane> guestPanes=new List<InventoryPane>();
        static NativeMenu current;
        HeroController hero;
        int page,selection;
        int jadeSelection;
        float nextCommit;
        float selectionTime,nextDirection,nextPage;
        Vector2 heldDirection;
        sealed class SelectionFrame {public string kind,path,property;public int state,frame;public float value;}
        readonly List<SelectionFrame> selectionFrames=new List<SelectionFrame>();
        sealed class SelectionTransition {public bool selected;public float changed;public readonly Dictionary<string,float> from=new Dictionary<string,float>();}
        readonly Dictionary<int,SelectionTransition> selectionTransitions=new Dictionary<int,SelectionTransition>();
        readonly List<SelectionFrame> skillStates=new List<SelectionFrame>();
        static readonly string[] JadeNames={"不动玉","借力玉","爆剑玉","速落玉","药学玉","速药玉","无惧玉","定身玉","群咒玉·阴","群咒玉·阳","卸力玉","神手玉","化伤玉","收金玉","快攻玉","背水玉","恢复玉","调息玉","刺猬玉","反弹玉","替死玉","夺魂玉","窃命玉","剑气玉","七伤玉","奉还玉","修炼玉","贪金玉"};
        public bool IsOpen {get{return canvas&&canvas.activeInHierarchy&&hostPaneRoot&&hostPaneRoot.GetComponent<InventoryPane>().IsPaneActive;}}
        public bool HostIsOpen {get{
            if(!hostList)return false;
            var panes=(InventoryPane[])AccessTools.Field(typeof(InventoryPaneList),"panes").GetValue(hostList);
            return panes!=null&&panes.Any(p=>p&&p.IsPaneActive);
        }}
        static readonly string[] Names={"仙步","一气贯通","三元剑","格挡化力","纵云步","凌空闪","神速","气力增强·一","乾坤剑","背袭","太极踢","弹反","无量反击","瞬起","收魂回命","气力增强·二","卸劲反伤","踢颅击","化劲调息","借力打力","行云流水","收魂回砂","收放自如","识破夺气","弹反强化","剑刃强化·一","无量夺气","咒术强化·一","气力增强·三","气力增强·四","咒术强化·二","剑刃强化·二","行云流水强化","收放自如强化","一气贯通强化","无量蓄气"};
        public NativeMenu(string path,Rules r,Action<string> report){folder=path;rules=r;log=report;current=this;Progress.MenuCommitAllowed=delegate{return current==this&&IsOpen;};}
        public void Install(Harmony patch){
            if(Progress.Campaign){
                patch.Patch(AccessTools.Method(typeof(SkillGetMsg),"Setup"),postfix:new HarmonyMethod(typeof(NativeMenu),"ArtReward"),transpiler:new HarmonyMethod(typeof(NativeMenu),"SafeSlots"));
                patch.Patch(AccessTools.Method(typeof(ToolCrestUIMsg),"Setup"),postfix:new HarmonyMethod(typeof(NativeMenu),"CrestReward"));
            }
            patch.Patch(AccessTools.Method(typeof(InventoryPaneList),"Start"),prefix:new HarmonyMethod(typeof(NativeMenu),"BeforeListStart"));
            patch.Patch(AccessTools.PropertyGetter(typeof(InventoryPane),"DisplayName"),prefix:new HarmonyMethod(typeof(NativeMenu),"PaneTitle"));
            patch.Patch(AccessTools.PropertyGetter(typeof(InventoryPane),"IsAvailable"),prefix:new HarmonyMethod(typeof(NativeMenu),"PaneAvailable"));
            patch.Patch(AccessTools.Method(typeof(InventoryPaneInput),"Update"),prefix:new HarmonyMethod(typeof(NativeMenu),"InputActive"));
            patch.Patch(AccessTools.Method(typeof(InventoryPaneInput),"PressSubmit"),postfix:new HarmonyMethod(typeof(NativeMenu),"Submitted"));
            patch.Patch(AccessTools.Method(typeof(InventoryPaneInput),"PressCancel"),postfix:new HarmonyMethod(typeof(NativeMenu),"Cancelled"));
        }
        static void BeforeListStart(InventoryPaneList __instance){if(current!=null)current.AttachToHostMenu(__instance);}
        static bool PaneTitle(InventoryPane __instance,ref string __result){
            int index=current==null?-1:current.guestPanes.IndexOf(__instance);if(index<0)return true;
            __result=index==0?"经络":"玉石";return false;
        }
        static bool PaneAvailable(InventoryPane __instance,ref bool __result){
            if(current==null||!current.guestPanes.Contains(__instance))return true;__result=true;return false;
        }
        static bool InputActive(InventoryPaneInput __instance){
            var pane=__instance.GetComponent<InventoryPane>();
            if(current==null||!current.guestPanes.Contains(pane))return true;
            if(pane.IsPaneActive&&current.IsOpen)current.InputTick(__instance);
            return false;
        }
        static void Submitted(InventoryPaneInput __instance){if(current!=null&&current.IsOpen&&__instance.transform==current.hostPaneRoot)current.Buy();}
        static void Cancelled(InventoryPaneInput __instance){
            if(current==null||!current.IsOpen||__instance.transform!=current.hostPaneRoot)return;
            var fsm=PlayMakerFSM.FindFsmOnGameObject(current.hostList.gameObject,"Inventory Control");
            if(fsm)fsm.SendEvent("CLOSE");
        }
        static float F(string v){return float.Parse(v,CultureInfo.InvariantCulture);}
        static string Decode(string v){return Encoding.UTF8.GetString(Convert.FromBase64String(v));}
        static Color ColorOf(string[] p,int start){return new Color(F(p[start]),F(p[start+1]),F(p[start+2]),F(p[start+3]));}
        Font GameFont(){
            var fonts=Resources.FindObjectsOfTypeAll<Font>();
            var font=fonts.FirstOrDefault(x=>x&&x.HasCharacter('经'));
            if(!font)font=Resources.FindObjectsOfTypeAll<Text>().Where(x=>x&&x.font).Select(x=>x.font).FirstOrDefault();
            if(!font)throw new InvalidDataException("未找到宿主界面字体");
            return font;
        }
        void LoadArtwork(string[][] rows){
            if(images.Count!=0)return;
            foreach(var p in rows.Where(x=>x[0]=="A")){
                var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);owned.Add(texture);
                if(!ImageConversion.LoadImage(texture,File.ReadAllBytes(Path.Combine(folder,p[2])),true))throw new InvalidDataException("原生界面图像无法读取");
                var sprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(F(p[3]),F(p[4]),F(p[5]),F(p[6])));
                images[Decode(p[1])]=sprite;owned.Add(sprite);
            }
        }
        Sprite CategoryIcon(string name,float size){
            var source=images[name];var icon=Sprite.Create(source.texture,source.rect,new Vector2(.5f,.5f),Mathf.Max(source.rect.width,source.rect.height)/size);
            owned.Add(icon);return icon;
        }
        void Build(){
            var rows=File.ReadAllLines(Path.Combine(folder,"原生菜单.tsv")).Select(s=>s.Split('\t')).ToArray();
            if(rows.Length<3||rows[0][0]!="NW-UI-1")throw new InvalidDataException("缺少原生菜单布局");
            canvas=new GameObject("九日菜单页",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvas.SetActive(false);
            var c=canvas.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=20;
            Object.DontDestroyOnLoad(canvas);
            var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            var meta=rows.First(x=>x[0]=="META");scaler.referenceResolution=new Vector2(F(meta[1]),F(meta[2]));scaler.matchWidthOrHeight=.5f;
            LoadArtwork(rows);
            foreach(var p in rows.Where(x=>x[0]=="K"))selectionFrames.Add(new SelectionFrame{kind=p[1],state=int.Parse(p[2]),frame=int.Parse(p[3]),path=Decode(p[4]),property=p[5],value=F(p[6])});
            foreach(var p in rows.Where(x=>x[0]=="V"))skillStates.Add(new SelectionFrame{kind=p[1],path=Decode(p[2]),property=p[3],value=F(p[4])});
            if(skillStates.Count==0)throw new InvalidDataException("缺少原作技能状态，请重新准备本机资源");
            if(selectionFrames.Count==0)throw new InvalidDataException("缺少原作选中动画采样，请重新准备本机资源");
            var rects=rows.Where(x=>x[0]=="R").ToDictionary(x=>int.Parse(x[1]));
            var roots=rects.Where(x=>Decode(x.Value[3]).StartsWith("[經絡]")||Decode(x.Value[3]).StartsWith("[Jade 玉]")).Select(x=>x.Key).ToArray();
            var content=new HashSet<int>();
            foreach(var entry in rects){int at=entry.Key;while(at>=0&&rects.ContainsKey(at)){if(roots.Contains(at)){content.Add(entry.Key);break;}at=int.Parse(rects[at][2]);}}
            var retained=new HashSet<int>(content);
            foreach(int id in content.ToArray()){int at=int.Parse(rects[id][2]);while(at>=0&&rects.ContainsKey(at)){retained.Add(at);at=int.Parse(rects[at][2]);}}
            foreach(var p in rows.Where(x=>x[0]=="R"&&retained.Contains(int.Parse(x[1])))){
                int id=int.Parse(p[1]),parent=int.Parse(p[2]);
                var go=new GameObject(Decode(p[3]),typeof(RectTransform));var t=go.GetComponent<RectTransform>();
                t.SetParent(parent>=0&&nodes.ContainsKey(parent)?nodes[parent]:canvas.transform,false);
                t.anchorMin=new Vector2(F(p[5]),F(p[6]));t.anchorMax=new Vector2(F(p[7]),F(p[8]));t.pivot=new Vector2(F(p[9]),F(p[10]));
                t.anchoredPosition=new Vector2(F(p[11]),F(p[12]));t.sizeDelta=new Vector2(F(p[13]),F(p[14]));
                t.localScale=new Vector3(F(p[15]),F(p[16]),1);t.localEulerAngles=new Vector3(0,0,F(p[17]));
                go.SetActive(!content.Contains(id)||p[4]=="1");nodes[id]=t;
                if(go.name=="Viewport")go.AddComponent<RectMask2D>();
            }
            foreach(var p in rows.Where(x=>x[0]=="S").OrderBy(x=>int.Parse(x[1])))skillNodes.Add(int.Parse(p[2]));
            foreach(var p in rows.Where(x=>x[0]=="J"))jadeNodes.Add(int.Parse(p[1]),int.Parse(p[2]));
            var font=GameFont();
            foreach(var p in rows.Where(x=>x[0]=="I"&&content.Contains(int.Parse(x[1])))){
                var image=nodes[int.Parse(p[1])].gameObject.AddComponent<Image>();Sprite sprite;
                if(images.TryGetValue(Decode(p[2]),out sprite))image.sprite=sprite;else image.enabled=false;
                image.color=ColorOf(p,3);image.type=(Image.Type)int.Parse(p[7]);image.preserveAspect=p[8]=="1";image.raycastTarget=false;
            }
            foreach(var p in rows.Where(x=>x[0]=="T"&&content.Contains(int.Parse(x[1])))){
                int id=int.Parse(p[1]);var text=nodes[id].gameObject.AddComponent<Text>();text.font=font;
                text.text=System.Text.RegularExpressions.Regex.Replace(Decode(p[2]),"<[^>]*>","");
                int align=int.Parse(p[4]);text.fontSize=Mathf.RoundToInt(F(p[3]));text.color=ColorOf(p,5);
                text.alignment=(align&1)!=0?TextAnchor.MiddleLeft:(align&4)!=0?TextAnchor.MiddleRight:TextAnchor.MiddleCenter;text.raycastTarget=false;
                text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Truncate;text.supportRichText=false;
                text.resizeTextForBestFit=true;text.resizeTextMinSize=Math.Min(16,text.fontSize);text.resizeTextMaxSize=text.fontSize;texts[id]=text;
            }
            if(skillNodes.Count!=36)throw new InvalidDataException("原生经络控件数量不匹配");
            for(int i=0;i<36;i++){
                int index=i;var t=nodes[skillNodes[i]];
                var hit=new GameObject("输入",typeof(RectTransform),typeof(Image),typeof(Button));hit.transform.SetParent(t,false);
                var rect=hit.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
                var image=hit.GetComponent<Image>();image.color=new Color(1,1,1,0);image.raycastTarget=true;
                var button=hit.GetComponent<Button>();button.transition=Selectable.Transition.None;button.onClick.AddListener(delegate{selection=index;SelectionAppearance();Refresh();});
            }
            foreach(var entry in jadeNodes){
                int index=entry.Key;var t=nodes[entry.Value];
                var hit=new GameObject("输入",typeof(RectTransform),typeof(Image),typeof(Button));hit.transform.SetParent(t,false);
                var rect=hit.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
                var image=hit.GetComponent<Image>();image.color=new Color(1,1,1,0);image.raycastTarget=true;
                var button=hit.GetComponent<Button>();button.transition=Selectable.Transition.None;button.onClick.AddListener(delegate{jadeSelection=index;SelectionAppearance();Refresh();});
            }
            // Restore the runtime sizes normally driven by Nine Sols layout components.
            if(nodes.ContainsKey(3553)){
                var viewport=nodes[3553];viewport.anchorMin=Vector2.zero;viewport.anchorMax=Vector2.one;viewport.offsetMin=new Vector2(10,0);viewport.offsetMax=new Vector2(-10,0);
                var description=nodes[3554];description.anchorMin=Vector2.zero;description.anchorMax=Vector2.one;description.offsetMin=Vector2.zero;description.offsetMax=Vector2.zero;
                texts[3554].alignment=TextAnchor.UpperLeft;
            }
            if(nodes.ContainsKey(0)){
                var root=nodes[0];root.anchorMin=root.anchorMax=root.pivot=new Vector2(.5f,.5f);
                root.sizeDelta=scaler.referenceResolution;root.anchoredPosition=new Vector2(0,36);root.localScale=Vector3.one*.83f;LayoutDetails();
            }
        }
        public void AttachToHostMenu(InventoryPaneList list){
            try{
                if(!list||(hostList==list&&guestPanes.Count==2))return;
                Close();guestPanes.Clear();hostList=list;
                var panes=(InventoryPane[])AccessTools.Field(typeof(InventoryPaneList),"panes").GetValue(list);
                if(panes==null||panes.Length==0)return;
                var source=panes.First(x=>x);
                LoadArtwork(File.ReadAllLines(Path.Combine(folder,"原生菜单.tsv")).Select(s=>s.Split('\t')).ToArray());
                float categorySize=source.ListIcon?Mathf.Max(source.ListIcon.bounds.size.x,source.ListIcon.bounds.size.y):1.2f;
                var created=new List<InventoryPane>(panes);
                for(int i=0;i<2;i++){
                    int index=i;var root=new GameObject(i==0?"九日经络页":"九日玉石页");root.SetActive(false);
                    root.transform.SetParent(source.transform.parent,false);
                    root.transform.localPosition=source.transform.localPosition;root.transform.localRotation=source.transform.localRotation;
                    root.transform.localScale=source.transform.localScale;
                    root.AddComponent(AccessTools.TypeByName("TeamCherry.NestedFadeGroup.NestedFadeGroup"));
                    var pane=root.AddComponent<InventoryPane>();guestPanes.Add(pane);created.Add(pane);
                    AccessTools.Field(typeof(InventoryPane),"listIcon").SetValue(pane,CategoryIcon(i==0?"UIYeeHead_Skill.psd":"Jade_不動玉",categorySize));
                    var input=root.AddComponent<InventoryPaneInput>();input.enabled=false;
                    foreach(string field in new[]{"allowHorizontalSelection","allowVerticalSelection","allowRepeat"})AccessTools.Field(typeof(InventoryPaneInput),field).SetValue(input,true);
                    AccessTools.Field(typeof(InventoryPaneInput),"paneControl").SetValue(input,Enum.ToObject(typeof(InventoryPaneList.PaneTypes),-1));
                    pane.OnPaneStart+=delegate{OpenFromPane(pane,index);input.enabled=true;};
                    pane.OnPaneEnd+=delegate{input.enabled=false;if(hostPaneRoot==pane.transform)Close();};
                    pane.OnInputLeft+=delegate{Move(Vector2.left);};pane.OnInputRight+=delegate{Move(Vector2.right);};
                    pane.OnInputUp+=delegate{Move(Vector2.up);};pane.OnInputDown+=delegate{Move(Vector2.down);};
                }
                AccessTools.Field(typeof(InventoryPaneList),"panes").SetValue(list,created.ToArray());
                list.ClosingInventory+=Close;
                log("物品菜单已注册经络和玉石分页，总页数 "+created.Count);
            }catch(Exception e){log("宿主菜单挂接失败 "+e);}
        }
        void Set(int id,string value){Text text;if(texts.TryGetValue(id,out text))text.text=value;}
        void OpenFromPane(InventoryPane pane,int requestedPage){
            try{
                if(!canvas)Build();
                hostPaneRoot=pane.transform;page=requestedPage;hero=HeroController.UnsafeInstance;
                selectionTime=Time.unscaledTime;nextPage=Time.unscaledTime+.35f;heldDirection=Vector2.zero;
                canvas.SetActive(true);Refresh();log("物品菜单分页已打开 "+page);
            }catch(Exception e){Close();log("物品菜单分页显示失败 "+e);}
        }
        // Compatibility for old local diagnostics. Production opens through PaneStart.
        public void Open(HeroController h,int requestedPage){
            if(!hostList)return;
            InventoryPaneList.SetNextOpen(guestPanes[requestedPage].gameObject.name);
        }
        int Neighbour(int requestedPage,int before,Vector2 direction){
            int chosen=before;
            var candidates=requestedPage==0?Enumerable.Range(0,skillNodes.Count):jadeNodes.Keys;
            var basis=nodes[requestedPage==0?skillNodes[before]:jadeNodes[before]];
            float best=float.MaxValue;
            foreach(int id in candidates){
                if(id==before)continue;
                var target=nodes[requestedPage==0?skillNodes[id]:jadeNodes[id]];
                Vector2 delta=(Vector2)basis.parent.InverseTransformPoint(target.position)-(Vector2)basis.localPosition;
                float along=Vector2.Dot(delta,direction),across=Mathf.Abs(delta.x*direction.y-delta.y*direction.x);
                if(along<5||across>along*2.5f)continue;
                float score=delta.sqrMagnitude+across*across*.35f;
                if(requestedPage==0&&direction.y!=0){
                    if(across>along*1.15f)continue;
                    score=along+across*2.8f;
                }
                if(score<best){best=score;chosen=id;}
            }
            return chosen;
        }
        void Move(Vector2 direction){
            if(!IsOpen)return;
            int before=page==0?selection:jadeSelection;int chosen=Neighbour(page,before,direction);
            if(page==0)selection=chosen;else jadeSelection=chosen;
            if(chosen!=before){SelectionAppearance();Refresh();}
            else if(direction.x!=0&&Time.unscaledTime>=nextPage&&hostList.CanSwitchPanes){
                nextPage=Time.unscaledTime+.4f;
                var fsm=PlayMakerFSM.FindFsmOnGameObject(hostList.gameObject,"Inventory Control");
                if(fsm)fsm.SendEvent(direction.x>0?"MOVE PANE R":"MOVE PANE L");
            }
        }
        void SelectionAppearance(){
            string kind=page==0?"S":"J";
            var entries=page==0?skillNodes.Select((id,i)=>new KeyValuePair<int,int>(i,id)):jadeNodes;
            foreach(var entry in entries){
                bool selected=entry.Key==(page==0?selection:jadeSelection);SelectionTransition transition;
                var root=nodes[entry.Value];
                if(!selectionTransitions.TryGetValue(entry.Value,out transition)){
                    transition=new SelectionTransition{selected=selected,changed=Time.unscaledTime-1};selectionTransitions.Add(entry.Value,transition);
                }else if(transition.selected!=selected){
                    transition.selected=selected;transition.changed=Time.unscaledTime;transition.from.Clear();
                    foreach(var k in selectionFrames.Where(k=>k.kind==kind&&k.state==(selected?1:0)&&k.frame==6)){
                        var t=k.path.Length==0?root:root.Find(k.path);if(t)transition.from[k.path+"\t"+k.property]=ReadAppearance(t,k.property);
                    }
                }
                int frame=Mathf.Clamp(Mathf.FloorToInt((Time.unscaledTime-transition.changed)*60),0,6);
                foreach(var k in selectionFrames.Where(k=>k.kind==kind&&k.state==(selected?1:0)&&k.frame==frame)){
                    var t=k.path.Length==0?root:root.Find(k.path);if(!t)continue;float value=k.value,start;
                    if(frame<6&&transition.from.TryGetValue(k.path+"\t"+k.property,out start)){
                        var curve=selectionFrames.Where(x=>x.kind==kind&&x.state==k.state&&x.path==k.path&&x.property==k.property);
                        float first=curve.First(x=>x.frame==0).value,last=curve.First(x=>x.frame==6).value;
                        float ratio=Mathf.Approximately(first,last)?1:Mathf.Clamp01((value-first)/(last-first));value=Mathf.Lerp(start,last,ratio);
                    }
                    ApplyAppearance(t,k.property,value);
                }
            }
        }
        static float ReadAppearance(Transform t,string property){
            if(property=="active")return t.gameObject.activeSelf?1:0;
            var scale=t.localScale;if(property=="sx")return scale.x;if(property=="sy")return scale.y;if(property=="sz")return scale.z;
            var image=t.GetComponent<Image>();if(!image)return 0;var c=image.color;
            return property=="r"?c.r:property=="g"?c.g:property=="b"?c.b:c.a;
        }
        static void ApplyAppearance(Transform t,string property,float value){
            if(property=="active"){t.gameObject.SetActive(value>.5f);return;}
            var scale=t.localScale;
            if(property=="sx")scale.x=value;else if(property=="sy")scale.y=value;else if(property=="sz")scale.z=value;
            else{var image=t.GetComponent<Image>();if(!image)return;var c=image.color;if(property=="r")c.r=value;else if(property=="g")c.g=value;else if(property=="b")c.b=value;else if(property=="a")c.a=value;image.color=c;return;}
            t.localScale=scale;
        }
        static readonly string[] Effects={
            "向前冲刺。冲刺全程免疫敌人攻击，结束时立即解除。","贴符后持续注气，引爆符咒。三种符法累计耗四格气力补一瓶药。","连续挥剑三次。末段威力最高。","在攻击到达时格挡，可化解伤害并获得气力。格挡过早会积累内伤。",
            "在空中再次起跳，抵达更高的平台。","获得冲刺后自动习得。空中冲刺全程免疫敌人攻击，结束时立即解除。","提高冲刺后的奔跑速度。","气力上限增加一格。",
            "蓄力后挥出威力更强的剑击。","从移动中的敌人背后发起第三段剑击或引爆，伤害提高一半。","在敌人上方进行空中格挡，借力反弹。","格挡来袭的投射物，对敌人造成反击伤害。",
            "在地面长按格挡，蓄满后松开。化解来袭伤害并反击，地形仍会使你回位。","在受击硬直后段迅速恢复行动。","击破自己的茧时，恢复一格生命。","气力上限增加一格。",
            "太极踢反制绿光弱点时，对敌人造成额外内伤。","在空中向下攻击敌人，借力弹起并获得气力。","精准格挡时恢复内伤，恢复量为该次不完美格挡所受内伤的一半。","提高无量反击造成的伤害。",
            "贴符后自动引爆，消耗两格气力。与其他符法累计消耗四格补一瓶药。","取回死亡遗物时恢复一单位苍砂，可多射一箭。","贴符后逐步注气，松开时引爆。最多消耗四格气力。与其他符法累计消耗四格补一瓶药。","太极踢反制绿光弱点时额外获得一格气力。普通格挡不触发。",
            "提高弹反投射物造成的伤害。","提高剑击伤害。","无量反击成功时，额外获得一格气力。","提高符咒引爆的伤害。",
            "气力上限增加一格。","气力上限增加一格。","进一步提高符咒引爆的伤害。","进一步提高剑击伤害。",
            "行云流水耗气降至一格，与其他符法累计耗四格补一瓶药。","收放自如最多可注入五格气力。","一气贯通消耗三格气力时，额外造成基础引爆伤害的 23%，命中时补充一支箭。","格挡蓄满后暂借一格气力，可转入贴符使用。松手反击或中断时归还。"};
        static readonly string[] JadeEffects={
            "静止时，乾坤剑的蓄力时间缩短三分之一。","蓄力期间成功格挡，可立即完成蓄力。","蓄力斩消耗一格气力，扩大攻击范围。","在空中向下加速坠落，更快着地。",
            "喝药后稍后额外恢复半格生命，期间受击取消。","喝药所需时间缩短四分之一，完成时减轻内伤。","贴符起手时受击仍可继续施术，但照常受伤。送气引爆时受击转为内伤。","贴符命中时延长敌人的定身时间。对首领的效果较短。",
            "符咒可额外影响一个目标。可与群咒玉·阳叠加。","符咒可额外影响一个目标。可与群咒玉·阴叠加。","普通格挡成功后的硬直从 0.13 秒缩短至 0.10 秒。","无量成功后 0.20 至 0.52 秒内再次按格挡，可直接接续无量。",
            "受到两格及以上的伤害时，将半格伤害转化为内伤。","扩大拾取范围，吸引附近的掉落物。","缩短连击间隔，但攻击会积累内伤。","生命不高于四分之一时，提高剑击伤害。",
            "加快内伤自然消退的速度。","剑击命中敌人时减轻内伤，第三剑恢复量加倍。","精准格挡使攻击者累积内伤，引爆符咒时结算。","习得弹反后，不完美格挡也能反弹投射物，并提高反弹伤害。",
            "抵挡一次来自普通敌人的致命伤害。休息后恢复。","在遗落茧的房间内引爆符咒并命中敌人，可收回茧中的念珠。","背袭命中时恢复一格生命。每四秒可触发一次。","第三段剑击消耗两格气力，向前发出飞行剑气。气力不足时仍可挥剑。",
            "气力上限增加一格。精准格挡额外得一气，但会承受内伤，无法触发化劲调息。","无量反击成功时，将自身最多 30 点内伤转移给敌人。","敌人掉落的甲壳碎片增加 10%，不足一枚的部分累计。","敌人掉落的念珠增加 20%，各面额分别累计。"};
        readonly Image[] priceSlots=new Image[3];
        static void Place(RectTransform t,float x,float y,float w,float h){
            t.anchorMin=t.anchorMax=t.pivot=new Vector2(.5f,.5f);
            t.anchoredPosition=new Vector2(x,y);t.sizeDelta=new Vector2(w,h);
        }
        static Image Icon(Transform parent,string name,Sprite sprite,float x,float y,float size){
            var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
            go.transform.SetParent(parent,false);var img=go.GetComponent<Image>();
            img.sprite=sprite;img.preserveAspect=true;img.raycastTarget=false;
            Place(img.rectTransform,x,y,size,size);return img;
        }
        GameObject award;
        Text rewardKeys;bool rewardCounter;
        string SkillPrompt(){
            string key=KeyConfig.Label(KeyConfig.Guard.Value);
            return rewardCounter?"长按 "+key+" 蓄力，迎击时松开。":"在空中按 "+key+"，迎击下方目标。";
        }
        SkillGetMsg source;bool preview;CanvasGroup rewardFade;float rewardStart;
        Vector3 originalPosition;
        public void FinishAward(){
            if(source)source.transform.localPosition=originalPosition;
            if(award){award.SetActive(false);Object.Destroy(award);}
            source=null;award=null;rewardKeys=null;
        }
        GameObject jadeNotice;
        float jadeAt;
        readonly Queue<int> pendingJades=new Queue<int>();
        internal static bool ShowingJade {get{return current!=null&&current.jadeNotice;}}
        public void GrantNotices(int first,int end){
            for(int i=first;i<end;i++)pendingJades.Enqueue(i);
        }
        public void NewTool(int n){
            if(!canvas)Build();
            int id=Progress.AwardJade(n);
            var art=nodes[jadeNodes[id]].Find("Image").GetComponent<Image>().sprite;
            if(!art)return;
            if(jadeNotice)Object.Destroy(jadeNotice);
            jadeNotice=new GameObject("工具附赠玉石",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(CanvasGroup));
            var c=jadeNotice.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=101;
            var s=jadeNotice.GetComponent<CanvasScaler>();s.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;s.referenceResolution=new Vector2(1920,1080);s.matchWidthOrHeight=1;
            var line=new GameObject("玉石名",typeof(RectTransform),typeof(Text));line.transform.SetParent(jadeNotice.transform,false);
            var label=line.GetComponent<Text>();label.font=GameFont();label.text=JadeNames[id];label.fontSize=46;label.color=Color.white;label.alignment=TextAnchor.MiddleLeft;label.raycastTarget=false;
            Place(label.rectTransform,0,0,460,68);label.rectTransform.anchorMin=label.rectTransform.anchorMax=Vector2.zero;label.rectTransform.anchoredPosition=new Vector2(489,213);
            var img=Icon(jadeNotice.transform,"玉石",art,0,0,76);img.rectTransform.anchorMin=img.rectTransform.anchorMax=Vector2.zero;img.rectTransform.anchoredPosition=new Vector2(193,213);
            jadeAt=Time.unscaledTime;jadeNotice.GetComponent<CanvasGroup>().alpha=0;
            log("工具附赠 "+label.text);
        }
        public void AwardTick(){
            if(!jadeNotice&&pendingJades.Count>0)NewTool(pendingJades.Dequeue());
            if(jadeNotice){
                float t=Time.unscaledTime-jadeAt;
                jadeNotice.GetComponent<CanvasGroup>().alpha=Mathf.Clamp01(Mathf.Min(t/.25f,(3.3f-t)/.42f));
                if(t>3.3f)Object.Destroy(jadeNotice);
            }
            if(award&&rewardKeys)rewardKeys.text=SkillPrompt();
            if(!award||preview)return;
            if(rewardFade)rewardFade.alpha=Mathf.SmoothStep(0,1,(Time.unscaledTime-rewardStart)/.42f);
            if(!source||!source.isActiveAndEnabled){FinishAward();return;}
            var cam=GameCameras.SilentInstance.hudCamera;
            Vector3 pixel=cam.WorldToScreenPoint(source.transform.position);
            pixel.x=Screen.width*.5f-Screen.height*.389f;
            source.transform.position=cam.ScreenToWorldPoint(pixel);
        }
        static void ExtraLine(Component owner,string line){
            var field=AccessTools.Field(owner.GetType(),"descText");
            var text=field.GetValue(owner) as Component;if(!text)return;
            var prop=AccessTools.Property(text.GetType(),"text");
            string old=(string)prop.GetValue(text,null);
            if(old!=null&&!old.Contains(line))prop.SetValue(text,old+"\n"+line,null);
        }
        static void CrestReward(ToolCrestUIMsg __instance,ToolCrest __0){
            if(!Progress.Maxed&&Progress.Campaign&&__0&&__0.IsBaseVersion&&Progress.RewardCrest(__0.name))ExtraLine(__instance,"羿的算力 ＋1");
        }
        static List<ToolCrestsData.SlotData> DisplaySlots(List<ToolCrestsData.SlotData> slots){
            return slots??new List<ToolCrestsData.SlotData>();
        }
        static IEnumerable<CodeInstruction> SafeSlots(IEnumerable<CodeInstruction> instructions){
            foreach(var op in instructions){
                yield return op;
                if(op.LoadsField(AccessTools.Field(typeof(ToolCrestsData.Data),"Slots")))
                    yield return new CodeInstruction(System.Reflection.Emit.OpCodes.Call,AccessTools.Method(typeof(NativeMenu),"DisplaySlots"));
            }
        }
        static void ArtReward(SkillGetMsg __instance,ToolItemSkill __0){
            if(Progress.Maxed||!Progress.Campaign||current==null||!__0)return;current.log("双栏配置 "+__0.name);
            if(__0.name=="Parry"||__0.name=="Silk Spear")current.DisplayReward(__instance,__0);
            else if(Progress.FreeArt(__0.name))ExtraLine(__instance,"接下来的两次技能可以免费解锁。");
        }
        Text RewardText(float x,float y,int size,string value,Color color){
            var go=new GameObject("说明",typeof(RectTransform),typeof(Text));go.transform.SetParent(award.transform,false);
            var label=go.GetComponent<Text>();label.font=GameFont();label.fontSize=size;label.alignment=TextAnchor.MiddleCenter;
            label.text=value;label.raycastTarget=false;label.color=color;Place(label.rectTransform,x,y,822,104);return label;
        }
        public void DisplayReward(SkillGetMsg origin,ToolItemSkill item){
            FinishAward();
            LoadArtwork(File.ReadAllLines(Path.Combine(folder,"原生菜单.tsv")).Select(s=>s.Split('\t')).ToArray());
            bool counter=item.name=="Parry";source=origin;preview=!origin;
            award=new GameObject("双技能说明",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
            rewardFade=award.AddComponent<CanvasGroup>();rewardStart=Time.unscaledTime;rewardFade.alpha=preview?1:0;
            var cv=award.GetComponent<Canvas>();cv.renderMode=RenderMode.ScreenSpaceOverlay;cv.sortingOrder=103;
            var sc=award.GetComponent<CanvasScaler>();sc.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;sc.referenceResolution=new Vector2(1920,1080);sc.matchWidthOrHeight=1;
            if(source){
                originalPosition=source.transform.localPosition;
                var cam=GameCameras.SilentInstance.hudCamera;
                var screen=cam.WorldToScreenPoint(source.transform.position);screen.x-=Screen.height*.39f;
                source.transform.position=cam.ScreenToWorldPoint(screen);
            }else{
                var bg=Icon(award.transform,"背景",null,0,0,5600);bg.color=Color.black;
                Icon(award.transform,"灵丝技能",item.PromptSprite,-420,172,386).useSpriteMesh=true;
                RewardText(-420,-43,28,"已学会灵丝技能",Color.gray);
                RewardText(-420,-116,60,counter?"十字绣":"丝之矛",Color.white);
                RewardText(-420,-245,31,counter?"用灵丝缠绕织针格挡敌人的攻击，并立即进行反击。":"向前投掷织针，发动迅猛的穿刺。",Color.white);
                RewardText(-420,-314,28,"可在菜单的纹章界面装备灵丝技能。",Color.gray);
            }
            Color gold=new Color(1,.88f,.59f);
            Icon(award.transform,"经络",images[counter?"Skill_24":"Skill_18"],420,207,310).color=gold;
            RewardText(420,-10,28,"已习得经络",gold);
            RewardText(420,-74,66,counter?"无量反击":"太极踢",Color.white);
            rewardCounter=counter;rewardKeys=RewardText(420,-235,31,SkillPrompt(),Color.white);
            RewardText(420,-314,28,counter?"可以反制投技，成功时令首领陷入僵直。":"踢中后向上跃起，恢复空中行动次数。",gold);
        }
        void LayoutDetails(){
            var dot=nodes[3771].GetComponent<Image>().sprite;
            foreach(var entry in jadeNodes){
                var mark=Icon(nodes[entry.Value],"尚未获得",dot,0,12,19);
                mark.color=new Color(.84f,.75f,.55f,.74f);
            }
            for(int i=0;i<3;i++)priceSlots[i]=Icon(nodes[4342],"所需算力",nodes[3769].GetComponent<Image>().sprite,0,0,58);
            Place(nodes[4354],0,0,440,334);Place(nodes[4355],0,-26,410,244);
            texts[4355].alignment=TextAnchor.UpperLeft;texts[4355].fontSize=texts[4355].resizeTextMaxSize=32;
            texts[3554].fontSize=texts[3554].resizeTextMaxSize=32;
            Place(nodes[3523],0,55,260,42);Place(nodes[3524],24,-45,140,42);
            texts[3523].alignment=texts[3524].alignment=TextAnchor.MiddleCenter;
            var shard=Resources.FindObjectsOfTypeAll<Sprite>().FirstOrDefault(x=>x&&x.name=="I_shell_shard_icon_large");
            if(shard)Icon(nodes[3523],"甲壳碎片图标",shard,-46,-45,50);
            nodes[3844].gameObject.SetActive(false);nodes[3639].gameObject.SetActive(false);nodes[3853].gameObject.SetActive(false);
            Place(nodes[3755],0,-8,880,80);Place(nodes[3758],0,53,380,48);Place(nodes[3759],0,0,360,46);
            texts[3759].alignment=TextAnchor.MiddleCenter;texts[3759].fontSize=texts[3759].resizeTextMaxSize=32;
        }
        void ShowJades(Weave w){
            bool known=w.Owns(jadeSelection);
            int cost=Weave.Costs[jadeSelection];
            Set(4344,known?JadeNames[jadeSelection]:"未获得");
            var preview=nodes[4349].GetComponent<Image>();
            preview.enabled=known;preview.sprite=known?nodes[jadeNodes[jadeSelection]].Find("Image").GetComponent<Image>().sprite:null;
            foreach(int id in new[]{4355,3554}){
                var info=texts[id];info.font=texts[3554].font;info.fontStyle=FontStyle.Normal;
                info.resizeTextForBestFit=false;info.fontSize=30;info.lineSpacing=1.12f;info.supportRichText=false;
            }
            Set(4355,known?JadeEffects[jadeSelection]:"");
            for(int i=0;i<priceSlots.Length;i++){
                priceSlots[i].enabled=known&&i<cost;
                Place(priceSlots[i].rectTransform,64*(i-(cost-1)*.5f),-12,72,72);
            }
            foreach(var child in nodes[3755].GetComponentsInChildren<Transform>(true))
                if(child.parent==nodes[3755])child.gameObject.SetActive(false);
            nodes[3758].gameObject.SetActive(true);nodes[3759].gameObject.SetActive(true);
            nodes[3760].gameObject.SetActive(false);nodes[3761].gameObject.SetActive(false);
            Set(3759,"算力 "+w.Used+" / "+w.Capacity);
            for(int i=0;i<w.Capacity;i++){
                int id=3764+i*8;
                if(i==10){
                    if(!nodes.ContainsKey(50000)){
                        var copy=Object.Instantiate(nodes[3764],nodes[3755],false);
                        nodes[50000]=copy;
                        foreach(int k in new[]{5,6,7})nodes[50000+k]=copy.GetComponentsInChildren<RectTransform>(true).First(t=>t.name==nodes[3764+k].name);
                    }
                    id=50000;
                }
                nodes[id].gameObject.SetActive(true);
                Place(nodes[id],(w.Capacity>9?58:72)*(i-(w.Capacity-1)*.5f),-10,60,45);
                nodes[id+5].gameObject.SetActive(i<w.Used);
                nodes[id+5].GetComponent<Image>().color=Color.white;
                nodes[id+5].SetAsLastSibling();
                nodes[id+6].gameObject.SetActive(true);
                nodes[id+7].gameObject.SetActive(i<w.Used);nodes[id+7].SetAsLastSibling();
            }
            foreach(var entry in jadeNodes){
                bool acquired=w.Owns(entry.Key);var t=nodes[entry.Value];
                t.Find("尚未获得").gameObject.SetActive(!acquired);
                t.Find("BG").gameObject.SetActive(acquired);
                t.Find("Image").GetComponent<Image>().enabled=acquired;
                t.GetComponent<Image>().enabled=acquired;
            }
        }
        readonly Image[] bladeMarks=new Image[4];
        void ShowBlade(Weave w,int i,RectTransform root){
            int side=i==25?0:1;
            root.anchoredPosition=new Vector2(304+106*side,150);
            var line=root.Find("Line");if(line)line.gameObject.SetActive(false);
            for(int k=0;k<2;k++){
                int n=side+2*k;
                if(!bladeMarks[n])bladeMarks[n]=Icon(root,"织针强化"+n,images["Skill_47"],22+14*k,-34,14);
                bladeMarks[n].color=w.Needle>n?new Color(1,.88f,.53f):new Color(.31f,.28f,.22f);
                bladeMarks[n].transform.SetAsLastSibling();
            }
        }
        void Refresh(){
            foreach(var t in nodes.Values){
                if(t.name.StartsWith("[經絡]"))t.gameObject.SetActive(page==0);
                if(t.name.StartsWith("[Jade 玉]"))t.gameObject.SetActive(page==1);
            }
            foreach(int id in new[]{2318,2319,3516,3529,3531,3558,3560,3566,3569,3577,3598,3865,4314,4316,4324,4326,4361})if(nodes.ContainsKey(id))nodes[id].gameObject.SetActive(false);
            var w=Progress.ReadTree(PlayerData.instance,SceneData.instance,0);
            // Incoming links are children of other nodes.
            if(w.Campaign)foreach(int edge in new[]{3014,3138,3171})if(nodes.ContainsKey(edge))nodes[edge].gameObject.SetActive(false);
            Set(3523,w.Credits>0?"免费 "+w.Credits+" 次  ·  甲壳碎片":"甲壳碎片");Set(3524,w.Wallet.ToString());Set(3543,Names[selection]);
            long need=Weave.Parents(selection);bool ready=(need&(w.Roots|w.Learned))==need;
            Set(3562,w.Campaign&&Weave.Blade(selection)?"强化武器后自动习得":w.Skill(selection)?"已习得":!ready?"前置经络未习得":Weave.Price(selection)>0?(w.Fee(selection)==0?"免费解锁  剩余 "+w.Credits+" 次":"所需甲壳碎片 "+w.Fee(selection)):"探索解锁");
            texts[3554].resizeTextForBestFit=false;texts[4355].resizeTextForBestFit=false;
            texts[3554].lineSpacing=texts[4355].lineSpacing=1.12f;
            Set(3554,Effects[selection]);
            ShowJades(w);
            foreach(var entry in jadeNodes){
                foreach(var t in nodes[entry.Value].GetComponentsInChildren<Transform>(true)){
                    if(t.name=="activated highlight")t.gameObject.SetActive(w.Jade(entry.Key));
                    if(t.name=="Outline2")t.gameObject.SetActive(entry.Key==jadeSelection);
                    if(t.name=="ViewedMark"||t.name=="ViewedMark with Condition")t.gameObject.SetActive(false);
                    if(t.name=="[placeholder] equipped mark")t.gameObject.SetActive(w.Jade(entry.Key));
                }
                foreach(var image in nodes[entry.Value].GetComponentsInChildren<Image>(true))if(image.gameObject.name.IndexOf("Equip",StringComparison.OrdinalIgnoreCase)>=0)image.gameObject.SetActive(w.Jade(entry.Key));
            }
            for(int i=0;i<skillNodes.Count;i++){
                long parents=Weave.Parents(i);string state=w.Skill(i)?"Acquired":(parents&(w.Roots|w.Learned))==parents?"Unlocked":"Locked";
                var root=nodes[skillNodes[i]];
                foreach(var appearance in skillStates.Where(x=>x.kind==state)){
                    var target=appearance.path.Length==0?root:root.Find(appearance.path);if(target)ApplyAppearance(target,appearance.property,appearance.value);
                }
                if(w.Campaign&&Weave.Blade(i))ShowBlade(w,i,root);
                foreach(var t in nodes[skillNodes[i]].GetComponentsInChildren<Transform>(true)){
                    if(t.name=="SkillActivate")t.gameObject.SetActive(false);
                    if(t.name=="Activated"||t.name=="Activated Black")t.gameObject.SetActive(false);
                    if(t.name=="Cursor"){
                        t.gameObject.SetActive(i==selection);
                        foreach(var image in t.GetComponentsInChildren<Image>(true))image.color=new Color(image.color.r,image.color.g,image.color.b,1);
                    }
                    if(t.name=="ViewedMark with Condition")t.gameObject.SetActive(false);
                }
            }
            SelectionAppearance();
        }
        void Buy(){
            if(editing||Time.frameCount==editFrame)return;
            if(page==1){
                var initial=Progress.ReadTree(PlayerData.instance,SceneData.instance,0);var equipped=initial.Copy();equipped.Jades^=1<<jadeSelection;
                if(Progress.Apply(PlayerData.instance,SceneData.instance,initial,equipped)){rules.Sync(equipped);log("玉石已变更 "+jadeSelection);}
                Refresh();return;
            }
            var before=Progress.ReadTree(PlayerData.instance,SceneData.instance,0);if(before.Skill(selection))return;
            var after=before.Copy();after.Learned|=1L<<selection;if(before.Campaign&&Weave.Blade(selection))return;
            after.Wallet-=before.Fee(selection);
            if(before.Campaign&&before.Credits>0&&Weave.Price(selection)>0)after.Credits--;
            if(Progress.Apply(PlayerData.instance,SceneData.instance,before,after)){rules.Sync(after);log("经络已学习 "+selection);}
            Refresh();
        }
        static bool ActionPressed(object action){
            if(action==null)return false;
            var t=action.GetType();
            var p=t.GetProperty("WasPressed",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
            if(p!=null&&p.PropertyType==typeof(bool))return (bool)p.GetValue(action,null);
            var m=t.GetMethod("WasPressed",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic, null, Type.EmptyTypes, null);
            if(m!=null&&m.ReturnType==typeof(bool))return (bool)m.Invoke(action,null);
            return false;
        }
        static bool HostJumpPressed(){
            try{
                var gm=GameManager.UnsafeInstance;
                var ih=gm==null?null:gm.inputHandler;
                var actions=ih==null?null:ih.inputActions;
                return actions!=null&&(actions.Jump.WasPressed||actions.MenuSubmit.WasPressed);
            }catch{return false;}
        }
        bool editing;
        public bool CapturingKey {get{return editing&&IsOpen;}}
        int editSlot=-1,editFrame=-1;
        void KeyEditor(){
            if(page!=0||!Application.isFocused){if(editing){editing=false;Refresh();}return;}
            if(Input.GetKeyDown(KeyCode.F2)||(editing&&Input.GetKeyDown(KeyCode.Escape))){
                editing=!editing;editSlot=-1;editFrame=Time.frameCount;
                if(!editing){Refresh();return;}
            }
            if(!editing)return;
            if(editFrame!=Time.frameCount&&!Input.anyKeyDown)return; string tip="按 1–8 选择，再按键盘或鼠标";
            if(editSlot<0)for(int i=0;i<8;i++)if(Input.GetKeyDown(KeyCode.Alpha1+i)){editSlot=i;editFrame=Time.frameCount;break;}
            if(editSlot>=0){
                tip="第 "+(editSlot+1)+" 项，请按键盘或鼠标";
                if(editFrame!=Time.frameCount)foreach(KeyCode k in Enum.GetValues(typeof(KeyCode)))if(KeyConfig.Valid(k)&&Input.GetKeyDown(k)){
                    tip=KeyConfig.Assign(editSlot,k);editSlot=-1;break;
                }
            }
            texts[3554].resizeTextForBestFit=true;texts[3554].lineSpacing=1;
            Set(3543,"战斗键位");Set(3554,KeyConfig.Summary()+tip);Set(3562,"F2 返回经络");
        }
        public void Tick(){
            if(!IsOpen){Close();return;}
            if(!hostList||!hostPaneRoot.GetComponent<InventoryPane>().IsPaneActive){Close();return;}
            var gm=GameManager.UnsafeInstance;var actions=gm&&gm.inputHandler?gm.inputHandler.inputActions:null;
            if(actions==null)return;
            KeyEditor();
            SelectionAppearance();
        }
        void InputTick(InventoryPaneInput input){
            if(editing||Time.frameCount==editFrame)return;
            var actions=GameManager.UnsafeInstance.inputHandler.inputActions;
            if(Environment.GetEnvironmentVariable("NW_MENU_ACCEPTANCE")=="1"&&(actions.Jump.WasPressed||actions.MenuSubmit.WasPressed))log("融合页收到提交动作 Jump="+actions.Jump.WasPressed+" Submit="+actions.MenuSubmit.WasPressed+" 活动页="+page);
            Vector2 direction=Vector2.zero;bool pressed=false;
            if(actions.Down.IsPressed){direction=Vector2.down;pressed=actions.Down.WasPressed;}
            else if(actions.Up.IsPressed){direction=Vector2.up;pressed=actions.Up.WasPressed;}
            else if(actions.Left.IsPressed){direction=Vector2.left;pressed=actions.Left.WasPressed;}
            else if(actions.Right.IsPressed){direction=Vector2.right;pressed=actions.Right.WasPressed;}
            if(direction!=Vector2.zero&&(pressed||direction!=heldDirection||Time.unscaledTime>=nextDirection)){
                bool initial=pressed||direction!=heldDirection;heldDirection=direction;nextDirection=Time.unscaledTime+(initial?.3f:.13f);Move(direction);
            }else if(direction==Vector2.zero)heldDirection=Vector2.zero;
            if(actions.Jump.WasPressed||actions.MenuSubmit.WasPressed){if(Time.unscaledTime>=nextCommit){nextCommit=Time.unscaledTime+.25f;Buy();}}
            if(actions.MenuCancel.WasPressed||actions.Attack.WasPressed||actions.Cast.WasPressed){var fsm=PlayMakerFSM.FindFsmOnGameObject(hostList.gameObject,"Inventory Control");if(fsm)fsm.SendEvent("CLOSE");}
        }
        public void Close(){editing=false;if(canvas)canvas.SetActive(false);hostPaneRoot=null;hero=null;}
        public void Dispose(){
            Close();if(hostList)hostList.ClosingInventory-=Close;
            foreach(var pane in guestPanes)if(pane)Object.Destroy(pane.gameObject);
            guestPanes.Clear();if(current==this){current=null;Progress.MenuCommitAllowed=null;}
            FinishAward();pendingJades.Clear();if(jadeNotice)Object.Destroy(jadeNotice);if(canvas)Object.Destroy(canvas);foreach(var x in owned)if(x)Object.Destroy(x);owned.Clear();nodes.Clear();texts.Clear();images.Clear();skillNodes.Clear();jadeNodes.Clear();
        }
    }
}




