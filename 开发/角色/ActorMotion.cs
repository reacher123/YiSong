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
                clip.StartsWith("Bind Silk",StringComparison.Ordinal)||clip=="Collect Silk Heart"||clip=="Crest Shrine Powerup Loop");
        }
        public static bool WallPose(string pose){
            return pose=="爬墙"||pose=="攀墙起势"||pose=="滑墙"||pose=="紧贴墙面"||pose=="挂边";
        }
        // A dialogue box can open before the actor has finished kneeling,
        // getting up or turning. Never run a combat move under dialogue.
        internal static string Dialogue(string pose){
            switch(pose){
                case "单膝":case "跪下":case "跪起":case "跪坐":case "背身跪下":
                case "撑起":case "伏地":case "倒下":case "仰起":case "起立":
                case "对话":case "谈话示意":case "侧身应答":case "挑战":case "挑战收势":case "迎战":
                case "转向远处":case "转回正面":case "背身":case "回首":
                case "仰视":case "俯视":case "收回视线":case "抬头":case "收回仰视":case "俯卧":
                case "虚弱待机":case "虚弱仰视":case "虚弱俯视":case "负伤":
                case "坐下":case "休息":case "起身":case "苏醒":case "入睡":
                case "抱元守一":case "收元":case "拾取":case "摆弄":
                    return pose;
                // Dialogue stays open while the other speaker is talking.
                // Return to the breathing loop instead of holding an arm out.
                default:return "待机";
            }
        }
        // These are independent renderers in the shared tk2d library.
        // For instance the actual thrown needle must never become a player.
        internal static bool Overlay(string name){
            switch(name){
                case "SlashEffect":case "SlashEffectAlt":case "UpSlashEffect":case "DownSlashEffect":
                case "SlashEffect_Glow":case "SlashEffectAlt_Glow":case "DownSlashEffect_Glow":case "UpSlashEffect_Glow":
                case "DashStabEffect":case "DashStabEffect_Glow":case "Double Jump Effect":case "Double Jump Wings 2":
                case "NA Charged Effect":case "NA Charge Effect":case "Quick Charged":
                case "Parry Clash Effect":case "Pierce Effect":case "Parry DashBurst":case "Parry Thread":
                case "Parry Stance Flash":case "Parry Stance Flash Q":case "Attack Flash":case "Flash":case "Clear":
                case "Needle Fall":case "Needle Land":case "NeedleThrow Return":case "NeedleThrow Out":
                case "NeedleThrow Thunk":case "NeedleThrow Return Short":case "NeedleThrow Thread":case "NeedleThrow Burst":
                case "Harpoon Needle":case "Harpoon Needle Wall Hit":case "Harpoon Needle Return":case "Harpoon Thread":
                case "Taunt Thread":case "Taunt Rings Flash":case "DownSpike Burst":case "AirSphere":case "AirSphere Dissipate":
                case "Charge Up Bench Silk":case "Charge Up Burst":case "Bind Flash":case "Quick Craft Silk":case "Sit Craft Silk":
                case "Needolin Thread":case "Walljump Puff":
                    return true;
                default:return false;
            }
        }
        // The cage has its own animation driver. Slab_03 also reuses ordinary
        // pickup and bounce clips, but only during the actual cage exit.
        internal static string Cage(string clip){
            switch(clip){
                case "Caged Idle":case "Caged Lean End":return "笼中蜷身";
                case "Caged Lean L":return "笼中左倾";
                case "Caged Lean R":return "笼中右倾";
                case "Caged Shake":return "笼中挣动";
                case "Caged Fall":return "随笼坠落";
            }
            return null;
        }
        internal static string Affliction(string clip,string pose,bool cursed,bool maggot,bool bare,bool feeding,bool grounded){
            switch(clip){
                case "Bind Cursed Start":return "寄生收身";
                case "Bind Cursed Mid":return "寄生抱元";
                case "Bind Cursed End":return "寄生松手";
            }
            if(!cursed&&!maggot&&!bare)return pose;
            if(grounded&&maggot&&feeding&&(pose=="待机"||pose=="虚弱待机"||clip=="Hurt To Idle"))return "泡蛆噬丝";
            if(clip.StartsWith("Hurt Look Up",StringComparison.Ordinal))return "虚弱仰视";
            if(clip.StartsWith("Hurt Look Down",StringComparison.Ordinal))return "虚弱俯视";
            if(clip.StartsWith("Hurt Listen",StringComparison.Ordinal)||clip.StartsWith("Hurt Talk",StringComparison.Ordinal)||
               clip.StartsWith("Idle Hurt",StringComparison.Ordinal)||clip=="Hurt To Idle")return "虚弱待机";
            if(bare&&clip=="Wake Up Ground")return "破笼起身";
            switch(pose){
                case "待机":case "对话":return "虚弱待机";
                case "起跑":return "虚弱起步";
                case "冲刺收势":case "停步":return "虚弱停步";
                case "行走":case "奔跑":case "疾跑":return "虚弱行走";
                case "重落地":case "落地":return "虚弱落地";
                case "冲刺":case "后撤":return "虚弱翻滚";
                case "空中冲刺":return "虚弱空翻";
            }
            return pose;
        }
        static string Traversal(string n){
            // Story actions that temporarily leave control with the scene FSM.
            // Keep these distinct from the neutral fallback and from combat timing.
            switch(n){
                case "Abyss Kneel":case "Kneel Front":case "Kneel Front Hurt":return "跪下";
                case "Kneeling":case "Kneel Front Talk":case "Abyss Kneel Idle":return "单膝";
                case "Abyss Kneel Turn Back":return "背身跪下";
                case "Abyss Kneel Back Idle":case "Abyss Kneel Back Talk":return "跪坐";
                case "Abyss Kneel TurnToIdle":case "Kneel To Challenge Idle":
                case "Kneel Front End":case "Kneel Front End Hurt":case "Abyss Kneel to Stand":return "跪起";
                case "FallToProstrate":case "DropToWounded":return "倒下";
                case "Kneel To Prostrate":return "俯卧";
                case "Prostrate":case "Prostrate NoNeedle":return "伏地";
                case "Prostrate Rise NoNeedle":case "GetUpToIdle":return "仰起";
                case "Prostrate Rise":case "Prostrate Rise Slow":case "ProstrateRiseToWound":case "Wake Up Ground":return "仰起";
                case "ProstrateRiseToKneel":case "ProstrateRiseToKneel NoLoop":return "撑起";
                case "Wound":case "Wound Zap":case "Wound Double Strike":case "CollectToWound":case "Roar Lock":return "负伤";
                case "Bonked":case "Bonked Fast":return "翻跌";
                case "Weak Fall":return "随笼坠落";
                case "Super Hard Land":case "HardLand Greymoor":case "HardLand Quick":case "Bonked Land":case "Bay Ship Escape Land":return "重落地";
                case "Bay Ship Escape":case "Hop To Somersault":case "Somersault Pin Drop":return "脱身翻越";
                case "TurnToBG":case "TurnToBG Loop":return "转向远处";
                case "Idle BG":case "Idle Backward":case "Taunt Straight Back":case "Taunt Straight Back Q":return "背身";
                case "Exit":return "进门";
                case "Exit Door To Idle":case "Exit To Idle":return "出门";
                case "Turn Back Three Quarter EndToIdle":case "Taunt Back End":return "回到侧身";
                case "TurnFromBG":case "TurnFromBG Loop":case "TurnToFG":return "转回正面";
                case "Turn Back Three Quarter":case "Turn Back Three Quarter End":case "Turn Head Forward":case "Turn Head Backward":return "回首";
                case "Scuttle Start":case "Scuttle TurnToLoop":case "Scuttle Loop":case "Scuttle End":return "俯行";
                case "Scuttle Fall":return "下落";
                case "Scuttle Jump":case "Sprint Backflip":case "Parry Ready":case "Get Parry End":return "脱身翻越";
                case "Scuttle Climb":return "攀墙起势";
                case "Scuttle Climb End":return "翻跌";
                case "Scuttle Vault":return "攀越";
                case "Slide Normal":case "Slide Fast":case "Slide Start":case "Slide Brake":case "Slide Fast End":case "Slide Brake End":return "滑行";
                case "Dress Flourish":case "Give Dress":case "Map Update":case "Quick Craft Ground":case "Fast Travel Call":case "Bellway Call":return "摆弄";
                case "Fast Travel Leap":case "Hop":case "Pod Bounce":case "DownSpikeBounce 1":case "DownSpikeBounce 2":return "借力跃起";
                case "Fast Travel Fail":case "Grab Escape":return "挣脱";
                case "Fast Travel Child Arrive":case "Hop Land":return "落地";
                case "Challenge Strong":case "TurnToChallengeStrong":case "Get Parry Prepare":return "迎战";
                case "Turn Quick":case "TurnWalk":case "Map Turn":return "转身";
                case "Map Open":return "打开地图";
                case "Map Away":return "收起地图";
                case "Idle Slap":case "Give Dress Idle":return "谈话示意";
                case "Talking Backward":case "Taunt Back":return "侧身应答";
                case "Taunt Back Up":case "Roar To LookUp":case "LookingUp":return "抬头";
                case "LookUpEnd":case "LookUpEnd Windy":case "LookUpToIdle":case "Look Up Half End":
                case "Look Up Half End ToIdle":return "收回仰视";
                case "LookDownEnd":case "LookDownEnd Windy":case "LookDownToIdle":case "LookDown Slight End":return "收回视线";
                case "LookDown Windy":case "LookDown Slight":return "俯视";
                case "LookUp Windy":return "仰视";
                case "Weak Idle Look Up":case "Weak TryJumpAntic":return "虚弱仰视";
                case "Weak Walk":case "Weak Walk Faster":case "Run To Walk Weak":return "虚弱行走";
                case "Idle To Run Weak":return "虚弱起步";
                case "Weak Walk To Idle":case "Weakened Stun End":return "虚弱停步";
                case "Hurt To Idle":case "Weak Rise To Idle":case "Weak Flinch To Idle":return "虚弱起身";
                case "Weak TryAttack":case "Weakened Stun":case "Look Up Half Flinch":case "Spike Death Antic":
                case "Taunt CollapseHit":case "Blue Health Over Burst":return "负伤";
                case "Taunt Collapse1":return "强撑";
                case "Taunt Collapse2":return "跪下";
                case "Taunt":case "Taunt Idle":case "Taunt Rings":case "ToChallengeTalk":
                case "TurnToChallengeIdle":case "TurnToChallengeTalk":return "挑战";
                case "Taunt End to Idle":case "ChallengeStrongToIdle":return "挑战收势";
                case "Charge Up Air":case "AirSphere Antic":case "AirSphere RepeatAntic":return "空中蓄势";
                case "Charge Up Bench":return "坐下";
                case "Reserve BindCharge Air":case "Reserve BindCharge Ground":
                case "Bind Cursed Start":return "寄生收身";
                case "Bind Cursed Mid":return "寄生抱元";
                case "Reserve BindBurst Air":case "Reserve BindBurst Ground":case "Bind Cursed End":return "寄生松手";
                case "AirSphere Attack":case "Silk Boss Needle Cast":case "ToolThrow Up":case "NeedleThrow Throwing":return "掷出";
                case "Quick Craft Air":case "Silk Bomb Antic":case "Silk Bomb Antic Q":case "Silk Bomb Loop":
                case "NeedleThrow AnticG":case "NeedleThrow AnticA":return "起手结印";
                case "ToolThrow M":case "ToolThrow Q":case "ToolThrowAlt Q":return "掷出";
                case "ToolThrow Wall":return "贴墙出剑";
                case "Silk Bomb Recover":case "AirSphere End":case "NeedleThrow Catch":case "Into Steer":return "收势";
                case "Silk Charge End":return "下落";
                case "Silk Charge Zap":case "Silk Charge Antic Zap":case "Silk Charge Recover Zap":return "负伤";
                case "Thwip To Idle":case "Parry Recover":case "Parry Recover Ground":return "收势";
                case "Get Parry Dash":case "Parry Dash":return "迎击突进";
                case "Parry Recovery Skid":case "Sprint Skid To Run":case "Skid End 1":case "Skid End 2":return "滑行";
                case "Sprint Bonk":case "Sprint Recoil":case "Recoil Twirl":return "翻跌";
                case "Dash Down":return "速落";
                case "Dash Down End":case "Downspike Recovery":return "收势";
                case "Dash Down Land":case "Downspike Recovery Land":return "重落地";
                case "Dash Attack Antic":case "Dash Attack Antic Long":case "Dash Attack Antic Short":return "冲刺";
                case "Dash Attack":return "冲刺斩";
                case "Dash Attack Recover":return "冲刺收势";
                case "DownSpike Antic":return "下击起势";
                case "Slash_Charged":return "蓄力斩";
                case "Slash Land":return "落地";
                case "Slash Land Run":case "Slash Land Run Alt":case "Slash To Run":case "Sprint To Run":return "奔跑";
                case "Ring Grab Rail":return "悬环";
                case "Sprintmaster Start":case "Sprintmaster LandToStart":case "Idle To Run Short":return "起跑";
                case "Sprintmaster Low":return "俯行";
                case "Sprintmaster ToIdle":case "Sprintmaster ToIdle Smooth":return "停步";
                case "Sprint Air":case "Sprint Air Loop":case "Sprint Air Short":return "下落";
                case "Swim Dash":case "Swim Dash Turn":return "疾泳";
                case "Swim Dash Bonk":case "Surface Roar Lock":return "水中受力";
                case "Surface In":case "Spa Surface In":case "Surface Current In Tumble":
                case "Surface Current In Tumble Loop":return "入水";
            }
            if(n.StartsWith("Surface ",StringComparison.Ordinal)||n.StartsWith("Spa Surface ",StringComparison.Ordinal))
                return n.EndsWith("Swim",StringComparison.Ordinal)?"游水":"浮水";
            if(n.StartsWith("Idle Hurt",StringComparison.Ordinal))return "虚弱待机";
            if(n.StartsWith("Hurt ",StringComparison.Ordinal))return n.Contains(" Up")?"虚弱仰视":n.Contains(" Down")?"虚弱俯视":"虚弱待机";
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
                case "Harpoon Throw":return "钩索出手";
                case "Harpoon Catch":case "Harpoon Catch Back":return "钩索收势";
                case "Ring Harpoon Connect":return "钩索接环";
                case "Ring Grab Hornet":case "Ring Look Up":case "Ring Look Down":
                case "Ring Look Up End":case "Ring Look Down End":return "悬环";
                case "Ring Turn":return "转环";
                case "Ring Eject":return "脱环";
                case "Ring Drop Impact":return "落地";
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
        internal static string FromClip(string name,string firstSprite,bool rising,bool airDash){
            // There is a single unnamed loop between the two reserve bind
            // clips. Do not treat an unrelated unnamed clip as a bind.
            if(string.IsNullOrEmpty(name)&&firstSprite=="Hornet_Focus_Air0005")return "寄生抱元";
            return Map(name,rising,airDash);
        }
        public static string Map(string name,bool rising,bool airDash){
            if(string.IsNullOrEmpty(name)||Overlay(name))return null;
            string travel=Traversal(name);
            if(travel!=null)return travel;
            if(name.StartsWith("Harpoon Antic"))return "钩索起手";
            if(name.StartsWith("Challenge Talk"))return name.Contains("End")?"挑战收势":"挑战";
            if(name.StartsWith("Sit "))return "休息";
            if(name.StartsWith("Map "))return name=="Map Walk"?"查看地图行走":"查看地图";
            if(name.StartsWith("Bind First"))return "治疗";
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

