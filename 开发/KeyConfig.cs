using System;
using BepInEx.Configuration;
using UnityEngine;

namespace NineWeave {
    internal static class KeyConfig {
        public static ConfigEntry<KeyCode> Guard;
        public static ConfigEntry<KeyCode> Attack;
        public static ConfigEntry<KeyCode> Talisman;
        public static ConfigEntry<KeyCode> Style;
        public static ConfigEntry<KeyCode> Drink;
        public static ConfigEntry<KeyCode> Bow;
        public static ConfigEntry<KeyCode> BowCycle;
        public static ConfigEntry<KeyCode> Toggle;

        static ConfigFile config;
        internal static ConfigEntry<bool> Recoil,OriginalDash,OriginalSword;
        internal static bool SolDash {get{return OriginalDash!=null&&OriginalDash.Value;}}
        internal static bool SolSword {get{return OriginalSword!=null&&OriginalSword.Value;}}
        internal static ConfigEntry<float> Window,Blade,Arrow,CounterProtection;
        internal static int CounterProtectionMs=400;
        internal static int BladeTenths=15,ArrowTenths=15;
        static void Tune(){
            float seconds=CounterProtection.Value;
            CounterProtectionMs=float.IsNaN(seconds)?400:Mathf.Clamp(Mathf.RoundToInt(seconds*100),30,52)*10;
            if(seconds!=CounterProtectionMs/1000f)CounterProtection.Value=CounterProtectionMs/1000f;
            float w=Window.Value,b=Blade.Value,a=Arrow.Value;
            Rules.ExtraGuardMs=float.IsNaN(w)?50:Mathf.Clamp(Mathf.RoundToInt(w*100),0,10)*10;
            BladeTenths=float.IsNaN(b)?15:Mathf.Clamp(Mathf.RoundToInt(b*10),10,20);
            ArrowTenths=float.IsNaN(a)?15:Mathf.Clamp(Mathf.RoundToInt(a*10),10,20);
            if(a!=ArrowTenths/10f)Arrow.Value=ArrowTenths/10f;
            if(w!=Rules.ExtraGuardMs/1000f)Window.Value=Rules.ExtraGuardMs/1000f;
            if(b!=BladeTenths/10f)Blade.Value=BladeTenths/10f;
        }
        static ConfigEntry<KeyCode>[] slots;
        internal static string Notice="";
        internal static float NoticeUntil;
        internal static void Report(string text){Notice=text;NoticeUntil=Time.unscaledTime+2.6f;}
        internal static string Conflict(KeyCode key){
            if(!Valid(key))return "此键为系统或菜单保留键";
            var gm=GameManager.UnsafeInstance;
            var a=gm&&gm.inputHandler?gm.inputHandler.inputActions:null;
            if(a==null)return null;
            // Cast, Attack and QuickCast belong to Hornet. They are intentionally reusable.
            var actions=new[]{a.Jump,a.Dash,a.SuperDash,a.DreamNail,a.Left,a.Right,a.Up,a.Down,a.QuickMap,a.OpenInventory,a.OpenInventoryMap,a.OpenInventoryTools,a.OpenInventoryQuests,a.OpenInventoryJournal,a.Pause,a.Taunt};
            var names=new[]{"跳跃","冲刺","飞针","织忆弦针","左移","右移","上","下","快速地图","物品栏","地图","工具栏","任务","日志","暂停","挑战"};
            for(int n=0;n<actions.Length;n++){
                if(actions[n]==null)continue;
                foreach(var source in actions[n].Bindings){
                    var mouse=source as InControl.MouseBindingSource;
                    bool match=mouse!=null&&Mouse(key)&&buttons[(int)key-(int)KeyCode.Mouse0]==mouse.Control.ToString();
                    var kb=source as InControl.KeyBindingSource;
                    if(kb!=null)for(int i=0;i<kb.Control.IncludeCount;i++){
                        var name=kb.Control.GetInclude(i).ToString();
                        if(name.StartsWith("Key")&&name.Length==4)name="Alpha"+name.Substring(3);
                        if(name.StartsWith("Pad"))name="Keypad"+name.Substring(3);
                        if(name==key.ToString())match=true;
                    }
                    if(match)return Label(key)+" 与共用键位「"+names[n]+"」冲突，未更改";
                }
            }
            return null;
        }
        static bool busy;
        static KeyCode[] previous;
        public static bool Mouse(KeyCode k){return k>=KeyCode.Mouse0&&k<=KeyCode.Mouse6;}
        public static string Label(KeyCode k){
            return Mouse(k)?new[]{"鼠左","鼠右","鼠中","侧1","侧2","侧3","侧4"}[(int)k-(int)KeyCode.Mouse0]:k.ToString();
        }
        internal static bool Valid(KeyCode k){
            return (Mouse(k)||(k>KeyCode.None&&k<KeyCode.Mouse0&&Enum.IsDefined(typeof(KeyCode),k)))&&
                k!=KeyCode.Escape&&k!=KeyCode.F2;
        }
        static readonly string[] buttons={"LeftButton","RightButton","MiddleButton","Button4","Button5","Button6","Button7"};
        internal static bool IsBoundMouse(string name){
            int idx=Array.IndexOf(buttons,name);
            return idx>=0&&slots!=null&&Array.Exists(slots,x=>x.Value==KeyCode.Mouse0+idx);
        }
        static bool Usable(KeyCode k){return Conflict(k)==null;}
        public static void ProtectMovement(){
            if(busy)return;
            busy=true;
            try{
                var used=new System.Collections.Generic.HashSet<KeyCode>();
                foreach(int i in new[]{2,0,1,3,4,5,6,7}){
                    var k=slots[i].Value;
                    if(!Usable(k)||!used.Add(k)){
                        foreach(var alt in new[]{(KeyCode)slots[i].DefaultValue,KeyCode.H,KeyCode.N,KeyCode.B,KeyCode.Y,KeyCode.G,KeyCode.F,KeyCode.R,KeyCode.X,KeyCode.Z,KeyCode.F6,KeyCode.F8,KeyCode.F9,KeyCode.F10,KeyCode.F11}){
                            if(Usable(alt)&&used.Add(alt)){slots[i].Value=alt;break;}
                        }
                    }
                    previous[i]=slots[i].Value;
                }
            }finally{busy=false;}
        }
        public static string Summary(){
            string text="";
            for(int i=0;i<slots.Length;i++)text+=(i+1)+" "+slots[i].Definition.Key+"  "+Label(slots[i].Value)+"\n";
            return text;
        }
        public static string Assign(int index,KeyCode key){
            if(index<0||index>=slots.Length)return "无效键位";
            var reason=Conflict(key);if(reason!=null)return reason;
            if(busy)return "";
            var target=slots[index];var old=previous[index];
            busy=true;
            bool save=config.SaveOnConfigSet;
            string result="已绑定 "+Label(key);
            try{
                config.SaveOnConfigSet=false;
                for(int j=0;j<slots.Length;j++)if(j!=index&&slots[j].Value==key){
                    slots[j].Value=previous[j]=old;result="已交换，"+slots[j].Definition.Key+" 改为 "+Label(old);break;
                }
                target.Value=previous[index]=key;config.Save();
            }finally{config.SaveOnConfigSet=save;busy=false;}
            return result;
        }
        internal static bool Own(object e){return Array.IndexOf(slots,e as ConfigEntry<KeyCode>)>=0;}
        static void Changed(object sender,EventArgs args){
            if(busy)return;
            var e=(ConfigEntry<KeyCode>)sender;int i=Array.IndexOf(slots,e);
            if(i<0)return;
            if(Usable(e.Value))Report(Assign(i,e.Value));
            else{Report(Conflict(e.Value));busy=true;try{e.Value=previous[i];}finally{busy=false;}}
        }
        public static void Bind(ConfigFile file) {
            config=file;
            Recoil=file.Bind("九日融合/战斗","是否开启格挡击退",true,"开启后地面格挡和无量成功时会被击退，关闭保持原手感");
            OriginalDash=file.Bind("九日融合/战斗","是否还原九日的仙步机制",false,"按九日的仙步位移、冷却和落地刷新规则冲刺。速落玉可向下冲刺并缩短冷却。");
            OriginalSword=file.Bind("九日融合/战斗","是否还原九日的三元剑机制",false,"地面出剑时限制走动，按招式时间衔接。空中交替使用前两剑，最多四击。");
            CounterProtection=file.Bind("九日融合/战斗","无量反击保护时间",.40f,new ConfigDescription("成功后保护 0.30～0.52 秒，每档 0.01 秒，仅限战斗伤害与抓取",new AcceptableValueRange<float>(.30f,.52f)));
            CounterProtection.SettingChanged+=(s,e)=>Tune();
            Window=file.Bind("九日融合/战斗","格挡窗口增加",.05f,new ConfigDescription("0～0.10 秒，每档 0.01 秒，影响普通格挡、太极踢和无量反击",new AcceptableValueRange<float>(0f,.1f)));
            Blade=file.Bind("九日融合/战斗","三元剑伤害倍率",1.5f,new ConfigDescription("每档 0.1 倍，包含第三剑的剑气和蓄力乾坤剑",new AcceptableValueRange<float>(1f,2f)));
            Arrow=file.Bind("九日融合/战斗","弓箭伤害倍率",1.5f,new ConfigDescription("每档 0.1 倍，影响三种箭的全部等级",new AcceptableValueRange<float>(1f,2f)));
            Arrow.SettingChanged+=(s,e)=>Tune();Window.SettingChanged+=(s,e)=>Tune();Blade.SettingChanged+=(s,e)=>Tune();Tune();
            Guard=file.Bind("九日融合/技能键位","格挡",KeyCode.O,"九日格挡与精准格挡");
            Attack=file.Bind("九日融合/技能键位","攻击",KeyCode.J,"三元剑与蓄力斩");
            Talisman=file.Bind("九日融合/技能键位","贴符引爆",KeyCode.H,"贴符和手动引爆");
            Style=file.Bind("九日融合/技能键位","切换贴符",KeyCode.N,"循环已习得的贴符方式");
            Drink=file.Bind("九日融合/技能键位","喝药",KeyCode.U,"使用一瓶药");
            Bow=file.Bind("九日融合/技能键位","弓箭",KeyCode.Y,"拉弓与发射");
            BowCycle=file.Bind("九日融合/技能键位","切换箭种",KeyCode.P,"切换箭种");
            Toggle=file.Bind("九日融合/技能键位","开关融合",KeyCode.F7,"切换羿和大黄蜂");
            slots=new[]{Guard,Attack,Talisman,Style,Drink,Bow,BowCycle,Toggle};
            previous=new KeyCode[slots.Length];
            ProtectMovement();
            foreach(var entry in slots)entry.SettingChanged+=Changed;
        }
    }
}
