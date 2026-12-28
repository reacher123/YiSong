using System;
using System.Collections.Generic;
namespace NineWeave {
    // Semantic defaults are lower priority than an explicit per-clip entry.
    public static class ActorMotion {
        static readonly Dictionary<string,string> names=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){
            {"Idle","待机"},{"Idle Rest","待机"},{"Idle Hurt","虚弱待机"},{"Turn","转身"},{"TurnToIdle","转身"},
            {"Run","奔跑"},{"Run Q","奔跑"},{"Walk","行走"},{"Walk Q","行走"},{"Idle To Run","起跑"},
            {"Run To Idle","停步"},{"Land","落地"},{"HardLand","重落地"},{"Land Q","落地"},
            {"Dash","冲刺"},{"Back Dash","后撤"},{"Dash To Idle","冲刺收势"},{"Dash To Run","冲刺收势"},
            {"Wall Slide","滑墙"},{"Walljump Somersault","蹬墙跳"},{"Double Jump","二段跳"},
            {"Recoil","受击"},{"Stun","硬直"},{"Death","死亡"},{"Death Final","死亡结束"},
            {"Hazard Respawn","复位"},{"Respawn Wake","复活"},{"Wake","苏醒"},{"Get Off","起身"},
            {"Sit","坐下"},{"Sit Idle","休息"},{"Sit Lean","休息"},{"Sitting Asleep","休息"},
            {"Sit Fall Asleep","入睡"},{"Wake To Sit","苏醒"},{"Enter","进入房间"},
            {"Slash","平斩"},{"SlashAlt","反手斩"},{"UpSlash","上斩"},{"DownSpike","下斩"},
            {"Parry Stance","空中格挡"},{"Parry Stance Ground","格挡"},{"Parry Clash","精准格挡"},
            {"Parry Stance Flash","蓄力反击"},{"Charge Up","蓄满"},{"Silk Charge","蓄力"},
            {"Silk Charge Antic","贴符"},{"Silk Charge Recover","引爆"},
            {"Mantle Cling","挂边"},{"Mantle Vault","攀越"},{"Map Open","打开地图"},
            {"Map Away","收起地图"},{"Map Idle","查看地图"},{"Map Walk","查看地图行走"},
            {"LookDown","俯视"},{"LookUp","仰视"},{"Acid Death","落入危险"},{"Spike Death","触刺"}
        };
        public static bool Teaching(string clip){
            return clip!=null&&(clip.StartsWith("Weaver Pray",StringComparison.Ordinal)||
                clip.StartsWith("Bind Silk",StringComparison.Ordinal)||clip=="Collect Silk Heart");
        }
        public static bool WallPose(string pose){
            return pose=="爬墙"||pose=="攀墙起势"||pose=="滑墙"||pose=="紧贴墙面"||pose=="挂边";
        }
        static string Traversal(string n){
            if(n.StartsWith("NeedolinSit",StringComparison.Ordinal))return "下弦织忆";
            if(n.StartsWith("Updraft ",StringComparison.Ordinal))return n=="Updraft End"?"收斗篷":"乘风升空";
            if(n.EndsWith(" Updraft",StringComparison.Ordinal))return "乘风升空";
            if(n.StartsWith("Needolin",StringComparison.Ordinal)){
                if(n=="Needolin Thread")return null;
                if(n.Contains("Low"))return "低音织弦";
                if(n.Contains("High"))return "高音织弦";
                if(n.Contains("End"))return "收弦";
                if(n.Contains("Start"))return "起弦";
                if(n.Contains("Turn"))return "拨弦转身";
                return "演奏";
            }
            if(n.StartsWith("Beastling Call",StringComparison.Ordinal))return "唤兽曲";
            if(n.StartsWith("Umbrella ",StringComparison.Ordinal)){
                if(n.Contains("Deflate"))return "收斗篷";
                if(n.Contains("Inflate"))return "展斗篷";
                return "斗篷滑翔";
            }
            if(n.StartsWith("Super Jump",StringComparison.Ordinal)){
                if(n.Contains("Cancel"))return "上冲收势";
                if(n.Contains("Hit Roof"))return "上冲触顶";
                if(n.Contains("Fall"))return "下落";
                if(n=="Super Jump Thread"||n=="Super Jump Thread Loop"||n=="Super Jump Antic Effect"||n=="Super Jump Antic Effect End")return "上冲蓄势";
                if(n.Contains("Throw")||n=="Super Jump Jump Antic")return "上冲起跃";
                if(n.Contains("Loop"))return "上冲飞升";
                return "上冲蓄势";
            }
            switch(n){
                case "Wall Cling":return "紧贴墙面";
                case "Wall Scramble Antic":case "Wallrun Antic":return "攀墙起势";
                case "Wall Scramble Mantle":return "攀越";
                case "Wall Scramble End":return "滑墙";
                case "Wallrun":return "爬墙";
                case "Walljump":return "蹬墙跳";
                case "Walljump Antic":return "滑墙";
                case "Wall Slash":return "贴墙出剑";
                case "Mantle Land":case "Mantle Land To Run":case "Mantle Land To Idle":return "落地";
                case "Mantle Cancel To Jump":case "Mantle Cancel To Jump Backwards":return "蹬墙跳";
                case "Float":return "斗篷滑翔";
            }
            if(Teaching(n))return n=="Weaver Pray End"?"收元":"抱元守一";
            return null;
        }
        static readonly string[] prefixes={"Talking","Hurt Talk","SitLook","Sit Map","Needolin","BindCharge","BindBurst","BindCancel","Bind Silk","Collect ","Swim","Surface ","Harpoon","NeedleThrow","Wall Scramble","Super Jump","Sprint ","Walk ","Run ","Look Up","Look Down","Idle ","Wake Up","Land To","Fall","Dash "};
        static readonly string[] mapped={"对话","对话","休息","查看地图","演奏","治疗准备","治疗完成","治疗中断","治疗","拾取","游泳","出水","钩索","投掷","爬墙","高跳","疾跑","行走","奔跑","仰视","俯视","待机","苏醒","落地","下落","冲刺"};
        public static string Map(string name,bool rising,bool airDash){
            if(string.IsNullOrEmpty(name))return null;
            string travel=Traversal(name);
            if(travel!=null)return travel;
            if(name.StartsWith("Harpoon Antic"))return "钩索起手";
            if(name.StartsWith("Challenge Talk"))return "对话";
            if(name.StartsWith("Sit "))return "休息";
            if(name.StartsWith("Map "))return name=="Map Walk"?"查看地图行走":"查看地图";
            if(name.StartsWith("Bind First")||name.StartsWith("Bind Cursed"))return "治疗";
            if(name=="Airborne"||name.StartsWith("Shuttlecock",StringComparison.Ordinal))return rising?"起跳":"下落";
            if(name=="Dash"&&airDash)return "空中冲刺";
            if(name=="Air Dash")return "空中冲刺";
            if(name=="Sprint")return "疾跑";
            string key;
            if(names.TryGetValue(name,out key))return key;
            if(name.IndexOf("Effect",StringComparison.OrdinalIgnoreCase)>=0)return null;
            for(int i=0;i<prefixes.Length;i++)if(name.StartsWith(prefixes[i],StringComparison.OrdinalIgnoreCase))return mapped[i];
            return null;
        }
        public static float Ratio(int frame,int count){return count<2?0:Math.Max(0,Math.Min(1,(float)frame/(count-1)));}
        public static bool Cue(float last,float current,float at){return at>=0&&at<=1&&at>last&&at<=current;}
    }
}

