using System;
using NineWeave;
using System.IO;
using System.Linq;
using System.Diagnostics;
using BepInEx;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
[BepInPlugin("local.nineweave.menu","经络与玉石","0.5.0")]
public class NineMenu : BaseUnityPlugin {
    static MenuDriver driver;
    void Awake(){
        driver=new MenuDriver();
        driver.Prepare();
        Application.onBeforeRender+=driver.Tick;
        SceneManager.sceneLoaded+=OnLoad;
    }
    static void OnLoad(Scene s,LoadSceneMode mode){
        driver.Log("载入 "+s.name);
        if(!Object.FindObjectOfType<NinePulse>()){
            var go=new GameObject("经络交互");
            go.AddComponent<NinePulse>();RCGLifeCycle.DontDestroyForever(go);
        }
    }
    class NinePulse:MonoBehaviour {void Update(){driver.Tick();}}
}
public class MenuDriver {
    int lastFrame=-1;
    bool ended;
    string root;
    Stopwatch sw=Stopwatch.StartNew();
    int step;
    double next;
    double Now {get{return sw.Elapsed.TotalSeconds;}}
    public void Log(string msg){File.AppendAllText(Path.Combine(root,"native.log"),Now.ToString("F2")+" "+msg+"\n");}
    void Finish(string msg){Log(msg);ended=true;Application.Quit();}
    double pulse;
    int errors;
    void OnDestroy(){if(!string.IsNullOrEmpty(root))Log("组件已结束");}
    void Start(){Log("组件启动");}
    void Diagnostic(string msg,string stack,LogType type){
        if(errors<8 && (type==LogType.Exception || type==LogType.Error)){
            errors++; Log("异常 "+msg.Substring(0,Math.Min(180,msg.Length))+" "+stack.Substring(0,Math.Min(190,stack.Length)));
        }
    }
    public void Prepare(){
        root=Environment.GetEnvironmentVariable("NW_NATIVE_SESSION");
        if(string.IsNullOrEmpty(root)){ended=true;return;}
        try{
            var type=AccessTools.Inner(typeof(SaveManager),"UnityFileSystem");
            string path=(string)AccessTools.PropertyGetter(type,"RootPath").Invoke(null,null);
            if(path!=Path.Combine(root,"saves") || !File.Exists(Path.Combine(root,"isolated")) || Directory.GetFiles(path,"*",SearchOption.AllDirectories).Length!=0){Finish("存档隔离验证失败");return;}
            Log("新档隔离成功");
            start=Weave.Read(File.ReadAllText(Path.Combine(root,"request")));
            test=Application.isBatchMode && Environment.GetEnvironmentVariable("NW_NATIVE_TEST")=="1";
            Application.logMessageReceived+=Diagnostic;

            Application.runInBackground=true;Application.targetFrameRate=45;
        }catch(Exception e){Finish(e.ToString());}
    }
    async void Enter(){
        try{
            var save=SaveManager.Instance;
            save.SetSlot(0);
            bool ok=await save.LoadSaveAtSlot(0);
            Log("载入新档 "+ok);
            var point=GameFlagManager.Instance.startPoint;
            Log("起始点 "+point.name);
            await ApplicationCore.Instance.StartGameGoTo(point,false,true);
            Log("场景载入完成");step=2;next=Now+1;
        }catch(Exception e){Finish(e.ToString());}
    }
    Weave start;
    JadeData[] jades;
    bool test,closed;
    void Open(){
        var ui=UIManager.Instance;
        UiSource.ExportHud(ui,root);
        var coll=Resources.FindObjectsOfTypeAll<JadeDataCollection>().Single(x=>x.rawCollection.Count==28);
        jades=coll.rawCollection.OfType<JadeData>().ToArray();
        var t=ui.skillTreeUI;
        var nodes=t.allSkillNodes;
        if(nodes.Length!=36||jades.Length!=28)throw new InvalidDataException("版本不符");
        for(int i=0;i<nodes.Length;i++){
            var core=nodes[i].pluginCore;
            var d=core.data;
            long mask=0;
            foreach(var p in core.RequiredParentSkillNode){
                int id=Array.FindIndex(nodes,x=>x.pluginCore==p);
                if(id<0)throw new InvalidDataException();
                mask|=1L<<id;
            }
            if(mask!=Weave.Parents(i)||d.requireSkillPoint*40!=Weave.Price(i))throw new InvalidDataException("经络不匹配 "+i);
            d.requireSkillPoint=Weave.Price(i);
            if(i==21)foreach(var a in d.requiredAbilities)if(!(a is SkillNodeData))a.IsAcquired=start.Access(3);
            if(start.Skill(i)){d.unlocked.CurrentValue=true;d.IsAcquired=true;}
        }
        coll.PlayerMaxJadePowerStat.Stat.BaseValue+=start.Capacity-coll.PlayerMaxJadePowerStat.Value;
        if(coll.PlayerOverChargeJadePowerStat.Value>0)
            coll.PlayerOverChargeJadePowerStat.Stat.BaseValue-=coll.PlayerOverChargeJadePowerStat.Value;
        Log("容量 "+coll.PlayerMaxJadePowerStat.Value+" / "+start.Capacity);
        if(coll.PlayerMaxJadePowerStat.Value!=start.Capacity)throw new InvalidDataException("算力不匹配");
        for(int i=0;i<jades.Length;i++){
            var jade=jades[i];
            if(jade.Cost!=Weave.Costs[i])throw new InvalidDataException("玉石不匹配 "+i);
            if(start.Access(Weave.Gates[i])){jade.unlocked.CurrentValue=true;jade.IsAcquired=true;}
            if(start.Jade(i)&&!jade.IsEquipped&&!jade.EquipCheck(true))throw new InvalidDataException("无法装配 "+i);
        }
        foreach(var tab in ui.menuUI.tabsUI.GetComponentsInChildren<UITabsItem>(true)){
            if(tab.PanelType==PlayerInfoPanelType.Jade||tab.PanelType==PlayerInfoPanelType.SkillTree){
                var field=AccessTools.Field(typeof(UITabsItem),"conditions");
                field.SetValue(tab,Array.CreateInstance(field.FieldType.GetElementType(),0));
            }
        }
        t.skillPointData.CurrentValue=start.Wallet;
        ui.menuUI.HideMenuEvent.AddListener(delegate{if(step>=3)closed=true;});
        ui.menuUI.ShowTab(start.Page==1?PlayerInfoPanelType.Jade:PlayerInfoPanelType.SkillTree);
        step=3;next=Now+1.3;
    }
    Weave Current(){
        var t=UIManager.Instance.skillTreeUI;
        var w=start.Copy();w.Learned=0;w.Jades=0;w.Wallet=checked((int)t.skillPointData.CurrentValue);
        for(int i=0;i<36;i++)if(Weave.Price(i)>0&&t.allSkillNodes[i].pluginCore.data.IsAcquired)w.Learned|=1L<<i;
        for(int i=0;i<28;i++)if(jades[i].IsEquipped)w.Jades|=1<<i;
        return w;
    }
    void Save(){
        var w=Current();
        if(!start.Accept(w)){Finish("交易未通过 "+w);return;}
        File.WriteAllText(Path.Combine(root,"draft"),w.ToString());
        File.Move(Path.Combine(root,"draft"),Path.Combine(root,"result"));
        Finish("返回 "+w);
    }
    void TestPage(){
        var ui=UIManager.Instance;
        var t=ui.skillTreeUI;
        var tab=ui.menuUI.tabsUI.CurrentTab;
        Log("页面 "+tab.PanelType+" 活动 "+tab.bindPanel.gameObject.activeInHierarchy+" 输入 "+PlayerInputBinder.Instance.IsUIActionEnable+" "+Current());
        if(!tab.bindPanel.gameObject.activeInHierarchy)throw new Exception("未激活");
        if(step==3 && start.Page==0){
            UiSource.Export(ui.menuUI.transform,Path.Combine(root,"原生经络布局.tsv"));
            Log("可编辑 "+t.IsEditable+" 数量 "+t.allSkillNodes.Length+" 余额 "+t.SkillPointText.text);
            foreach(int id in (start.Wallet>=2160?Enumerable.Range(0,36):start.Wallet>=240?new int[]{6,7,14,20}:new int[]{7})){
                var n=t.allSkillNodes[id];
                if(Weave.Price(id)==0||n.pluginCore.data.IsAcquired)continue;
                t.currentSkillNodeButton=n;
                if(!n.pluginCore.IsAllParentUpgraded||!n.pluginCore.IsAllRootAcquired)throw new Exception("前置未满足 "+id);
                AccessTools.Method(typeof(SkillTreeUI),"ConfirmUpgrade").Invoke(t,null);
                if(!n.pluginCore.data.IsAcquired)throw new Exception("购买失败 "+id);
            }
            Log("原生学习后 "+Current());
            ui.menuUI.GoToTab(PlayerInfoPanelType.Jade);step=4;next=Now+1;return;
        }
        if(step<5){
            UiSource.Export(ui.menuUI.transform,Path.Combine(root,"原生玉石布局.tsv"));
            var buttons=Object.FindObjectsOfType<JadeUIButton>();
            UiSource.Bindings(ui.menuUI.transform,t,buttons,jades,Path.Combine(root,"原生菜单绑定.tsv"));
            UiSource.Selection(ui.menuUI.transform,t,buttons,Path.Combine(root,"原生菜单选择.tsv"));
            Log("玉石按钮 "+buttons.Length);
            if(start.Flags==63 && start.Jades==0){
                int success=0;
                foreach(var item in jades){
                    var b=buttons.First(x=>x.bindData==item);
                    var method=AccessTools.Method(typeof(JadeUIButton),"SubmitImplementation");
                    method.Invoke(b,null);
                    if(!item.IsEquipped)throw new Exception("装备失败 "+item.name);
                    method.Invoke(b,null);
                    if(item.IsEquipped)throw new Exception("卸玉失败 "+item.name);
                    success++;
                }
                Log("原生装卸 "+success);
            }
            var btn=buttons.First(x=>x.bindData==jades[15]);
            AccessTools.Method(typeof(JadeUIButton),"SubmitImplementation").Invoke(btn,null);
            Log("背水玉 "+jades[15].IsEquipped);
            step=5;next=Now+1;return;
        }
        if(step==5){ui.menuUI.HideMenu();step=6;next=Now+.6;return;}
        if(!closed)throw new Exception("菜单未关闭");
    }
    public void Tick(){
        if(ended||lastFrame==Time.frameCount)return;
        lastFrame=Time.frameCount;
        try{
            if(Now>pulse){pulse=Now+12;Log("状态 "+step+" "+SceneManager.GetActiveScene().name);}
            if((step<3||test)&&Now>115){Finish("超时 "+step);return;}
            if(Now<next)return;
            if(step==0){
                if(!Object.FindObjectOfType<StartMenuLogic>()){
                    var logo=Object.FindObjectOfType<LogoLogic>();
                    if(logo)AccessTools.Method(typeof(LogoLogic),"Prompt").Invoke(logo,null);
                    next=Now+.2;return;
                }
                step=1;next=Now+1.5;return;
            }
            if(step==1){step=-1;Enter();return;}
            if(step==2){
                var ui=UIManager.Instance;
                if(!ui||!ui.skillTreeUI)return;
                Open();return;
            }
            if(step<3)return;
            if(closed){Save();return;}
            if(test){TestPage();return;}
            if(!Application.isFocused)return;
            if(Input.GetKeyDown(KeyCode.F8)){Save();return;}
            var menu=UIManager.Instance.menuUI;
            if(Input.GetKeyDown(KeyCode.F5))menu.GoToTab(PlayerInfoPanelType.SkillTree);
            if(Input.GetKeyDown(KeyCode.F6))menu.GoToTab(PlayerInfoPanelType.Jade);
        }catch(Exception e){Finish(e.ToString());}
    }
}
