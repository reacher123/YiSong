"""Generate English display strings only. Keep internal asset paths and FSM keys stable."""
from pathlib import Path
import re, sys
root=Path(__file__).resolve().parent
out=root.parent/'临时'/'English'
out.mkdir(exist_ok=True,parents=True)
skills="Dash|Qi Blast|Triple Slash|Parry|Cloud Leap|Air Dash|Swift Runner|Qi Capacity I|Charged Strike|Backstab|Tai-Chi Kick|Projectile Deflection|Unbounded Counter|Quick Recovery|Soul Reclaim|Qi Capacity II|Force Redirect|Skull Kick|Breathing Exercise|Counter Force|Water Flow|Sand Recovery|Full Control|Weak Point|Deflection Boost|Blade I|Counter Qi|Talisman I|Qi Capacity III|Qi Capacity IV|Talisman II|Blade II|Water Flow II|Full Control II|Qi Blast II|Borrowed Qi".split('|')
jades="Immovable|Harness Force|Focus|Swift Descent|Medical|Quick Dose|Fearless|Stasis|Multi-Target Yin|Multi-Target Yang|Steely|Divine Hand|Hedgehog Guard|Magnet|Swift Blade|Last Stand|Recovery|Breather|Hedgehog|Ricochet|Revival|Soul Snatcher|Life Steal|Qi Blade|Seven Wounds|Reciprocation|Training|Avarice".split('|')
jades=[s+' Jade' for s in jades]
effects="""Dash forward. Immune to enemy attacks only during the dash.
Channel Qi into a talisman to detonate it. Every 4 Qi spent across styles refills one pipe charge.
Strike three times. The final cut deals the most damage.
Parry on impact to gain Qi. An early parry also causes internal damage.
Jump again in midair.
Unlocks with Dash. Evade enemy attacks during an air dash.
Run faster after dashing.
Gain 1 maximum Qi.
Hold Attack and release for a powerful strike.
Hit a moving foe from behind with the third cut or a detonation for 50% more damage.
Parry above a target to bounce off it.
Deflect incoming projectiles to deal damage.
Hold Parry on the ground. Release at full charge to counter. Terrain hazards can still reset your position.
Recover sooner after taking a hit.
Break your cocoon to heal 1 mask.
Gain 1 maximum Qi.
Kicking a green weak point inflicts more internal damage.
Attack downward in midair to bounce and gain Qi.
A precise parry heals half the internal damage an early parry would cause.
Increase internal damage dealt by Unbounded Counter.
Automatically detonate for 2 Qi. Every 4 Qi spent across styles refills one pipe charge.
Recover one arrow when retrieving your remains.
Channel up to 4 Qi. Release to detonate. Every 4 Qi spent across styles refills one pipe charge.
Gain 1 extra Qi only when kicking a green weak point.
Increase reflected projectile damage.
Raise sword damage.
Gain 1 extra Qi on a successful Unbounded Counter.
Increase talisman damage.
Gain 1 maximum Qi.
Gain 1 maximum Qi.
Further increase talisman damage.
Further increase sword damage.
Water Flow now costs 1 Qi.
Channel up to 5 Qi with Full Control.
At 3 Qi, deal 23% extra base detonation damage and recover an arrow on hit.
Borrow 1 Qi at full parry charge. Spend it on a talisman or lose it when you release or cancel.""".splitlines()
jadefx="""Charge your strike one third faster while standing still.
Parry while charging to finish the charge immediately.
Spend 1 Qi to extend the reach of a charged strike.
Descend faster in midair.
Heal another half mask after a delay. Taking a hit cancels this bonus.
Drink 25% faster and reduce internal damage when finished.
A hit during talisman startup no longer interrupts you. Hits during channeling cause internal damage.
Hold targets in place for longer. Less effective on bosses.
Mark one extra target. Stacks with Yang.
Mark one extra target. Stacks with Yin.
Reduce normal parry recovery from 0.13 to 0.10 seconds.
Press Parry again 0.20 to 0.52 seconds after a successful Unbounded Counter to chain another.
Convert half a mask into internal damage when hit for 2 or more masks.
Attract nearby pickups from farther away.
Strike faster at the cost of internal damage.
Increase sword damage at or below 25% health.
Recover internal damage faster.
Heal internal damage on a sword hit. The third cut heals twice as much.
Precise parries inflict internal damage. Detonate a talisman to settle it.
After learning Deflection, early parries can reflect shots. Increase reflected damage.
Survive one lethal enemy hit per rest.
Hit a foe with a detonation in your cocoon room to reclaim lost rosaries.
A backstab heals 1 mask once every 4 seconds.
Spend 2 Qi on the third cut to launch a wave. With less Qi, strike normally.
Gain 1 maximum Qi. Precise parries grant extra Qi but cause internal damage and disable Breathing Exercise.
Transfer up to 30 internal damage to the attacker on a successful Unbounded Counter.
Gain 10% more shell shards from enemies. Fractions carry over.
Gain 20% more rosaries from enemies. Fractions carry over per denomination.""".splitlines()
keys={'九日融合/战斗':'Yi/Combat','九日融合/技能键位':'Yi/Controls','无量反击保护时间':'Unbounded Counter protection','格挡窗口增加':'Extra parry window','是否还原九日的仙步机制':'Nine Sols dash mechanics','是否还原九日的三元剑机制':'Nine Sols sword mechanics','是否开启格挡击退':'Parry knockback','三元剑伤害倍率':'Sword damage','弓箭伤害倍率':'Bow damage','格挡':'Parry','攻击':'Attack','贴符引爆':'Talisman','切换贴符':'Cycle talisman','喝药':'Heal','弓箭':'Bow','切换箭种':'Cycle arrow','开关融合':'Switch hero'}
def generate(name):
 s=(root/(name+'.cs')).read_text(encoding='utf-8-sig')
 def sub(a,b):
  nonlocal s
  assert a in s,a
  s=s.replace(a,b)
 def words(d):
  for a,b in d.items():sub('"'+a+'"','"'+b+'"')
 if name=='原生/融合菜单':
  for ident,values in [('Names',skills),('JadeNames',jades),('Effects',effects),('JadeEffects',jadefx)]:
   a=re.search(r'string\[\] '+ident+r'=\{(.*?)\};',s,re.S).group(1)
   assert len(re.findall(r'"[^"]+"',a))==len(values)
   sub(a,','.join('"'+v+'"' for v in values))
  words({'经络':'Skills','玉石':'Jades','长按 ':'Hold ',' 蓄力，迎击时松开。':' and release on impact.','在空中按 ':'In midair, press ','，迎击下方目标。':' above a target.','羿的算力 ＋1':'Yi gains 1 computing unit.','接下来的两次技能可以免费解锁。':'Your next two skill unlocks are free.','已学会灵丝技能':'Silk Skill learned','十字绣':'Cross Stitch','丝之矛':'Silkspear','用灵丝缠绕织针格挡敌人的攻击，并立即进行反击。':'Parry with silk and strike back.','向前投掷织针，发动迅猛的穿刺。':'Throw the needle forward to pierce enemies.','可在菜单的纹章界面装备灵丝技能。':'Equip Silk Skills in the Crests menu.','已习得经络':'Skill learned','无量反击':'Unbounded Counter','太极踢':'Tai-Chi Kick','可以反制投技，成功时令首领陷入僵直。':'Counter special throws to stagger bosses.','踢中后向上跃起，恢复空中行动次数。':'Bounce on hit and refresh air actions.','未获得':'Not acquired','算力 ':'Capacity ','免费 ':'Free x',' 次  ·  甲壳碎片':'  / Shards','甲壳碎片':'Shell Shards','强化武器后自动习得':'Upgrade the needle to learn','已习得':'Learned','前置经络未习得':'Requires previous skill','免费解锁  剩余 ':'Free unlocks left  ',' 次':'','所需甲壳碎片 ':'Shards needed  ','探索解锁':'Unlock by exploring','战斗键位':'Controls','F2 返回经络':'F2 Back','按 1–8 选择，再按键盘或鼠标':'Select 1-8, then press a key or mouse button','第 ':'Slot ',' 项，请按键盘或鼠标':'  Press a key or mouse button'})
  sub('int align=int.Parse(p[4]);','''switch(id){
                case 3529:case 4315:case 4325:text.text="Back";break;
                case 3531:text.text="Change";break;
                case 3540:text.text="Movement";break;
                case 3561:case 4364:text.text="Confirm";break;
                case 3569:text.text="Prerequisite missing";break;
                case 3577:text.text="Not enough shards";break;
                case 3588:text.text="Hold to learn";break;
                case 3598:text.text="Learned";break;
                case 3756:case 3866:text.text="Change Jade";break;
                case 3847:text.text="Power available";break;
                case 4317:text.text="Remove";break;
                case 4327:text.text="Equip";break;
                case 4343:text.text="Jades";break;
                default:if(System.Text.RegularExpressions.Regex.IsMatch(text.text,"[一-龥]"))text.text="";break;
                }
                int align=int.Parse(p[4]);''')
  sub('label.fontSize=size;', 'label.fontSize=Math.Min(48,size);')
  sub('info.fontSize=30;', 'info.fontSize=24;')
  sub('label.fontSize=46;', 'label.fontSize=34;')
 if name=='Guide':
  for ident,val in [('Welcome','Shanhai 9000  Welcome to Silksong! Press Esc and open Mod Settings to adjust controls and damage.'),('NormalGuide','Switch to Hornet whenever you like. Spend shell shards on skills in the inventory.<page>Explore to learn new moves. Some of Hornet’s abilities carry over. Tools grant jades and crests increase your capacity.<page>Remember to parry and use talismans. Have fun!<page>Yi  Really?<page>Shanhai 9000  Yes.<page>Yi  All right?<page>Shanhai 9000  All right.'),('MaxGuide','Yi has every ability. Hornet still starts from scratch.<page>You can also switch to Yi on a completed save. You will need shell shards to unlock skills.<page>Try a boss rematch mod to fight as Yi. Please report any bugs!<page>Yi  Who are you?<page>Shanhai 9000  All right.')]:
   s=re.sub('const string '+ident+'=.*?;', 'const string '+ident+'='+('Welcome+"<page>' if ident!='Welcome' else '"')+val.replace('’',"'")+'";',s)
 if name=='原生/原作HUD':
  words({'装备已被收走':'Gear confiscated','再喝一瓶解除泡蛆':'Use the pipe again to remove maggots','泡蛆  5 秒内喝两瓶解毒，期间不回血':'Maggots   Use the pipe twice in 5s to cleanse. No healing.'})
  sub('{"一气贯通","行云流水","收放自如"}','{"Qi Blast","Water Flow","Full Control"}')
  sub("HasCharacter('经')","HasCharacter('A')")
 if name=='Mod':
  sub('Id,"空洞骑士羿之歌"','Id,"Hollow Knight YiSong"')
  sub('lessonActive?"无量反击":"喝药"','lessonActive?"Unbounded Counter":"Heal"')
  words({'长按后松开':'Hold and release','按':'Press','长按 [ ':'Hold [ ',' ] 后松开  无量反击':' ] then release to counter','按  [ ':'Press [ ',' ]  喝药':' ] to heal'})
 if name=='本机接入':
  words({'满级羿':'Max Yi','羿全解锁，大黄蜂正常成长。':'Max Yi. Normal Hornet progression.','已绑定 ':'Bound to '})
 if name=='KeyConfig':
  words(keys)
  words(dict(zip('跳跃 冲刺 飞针 织忆弦针 左移 右移 上 下 快速地图 物品栏 地图 工具栏 任务 日志 暂停 挑战 鼠左 鼠右 鼠中 侧1 侧2 侧3 侧4'.split(),'Jump Dash Clawline Needolin Left Right Up Down QuickMap Inventory Map Tools Quests Journal Pause Challenge LMB RMB MMB M4 M5 M6 M7'.split())))
  words({'此键为系统或菜单保留键':'Reserved by system or menu',' 与共用键位「':' conflicts with shared action ','」冲突，未更改':'. Binding unchanged.','无效键位':'Invalid key','已绑定 ':'Bound to ','已交换，':'Swapped. ',' 改为 ':' now uses ','按九日的仙步位移、冷却和落地刷新规则冲刺。速落玉可向下冲刺并缩短冷却。':'Use the dash movement and landing reset from Nine Sols. Swift Descent Jade enables downward dashes and reduces cooldown.','地面出剑时限制走动，按招式时间衔接。空中交替使用前两剑，最多四击。':'Grounded slashes restrict walking until recovery. Air combos alternate the first two strikes for up to four hits.','开启后地面格挡和无量成功时会被击退，关闭保持原手感':'Recoil after a ground parry or Unbounded Counter.','成功后保护 0.30～0.52 秒，每档 0.01 秒，仅限战斗伤害与抓取':'Protection against combat damage and grabs after success. 0.30 to 0.52 s in 0.01 s steps.','0～0.10 秒，每档 0.01 秒，影响普通格挡、太极踢和无量反击':'Add 0 to 0.10 s in 0.01 s steps to parries, kicks and counters.','每档 0.1 倍，包含第三剑的剑气和蓄力乾坤剑':'Steps of 0.1. Includes Qi waves and Charged Strike.','每档 0.1 倍，影响三种箭的全部等级':'Steps of 0.1. All three arrow types and levels.','九日格挡与精准格挡':'Normal and precise parry','三元剑与蓄力斩':'Slash and charged strike','贴符和手动引爆':'Attach and detonate','循环已习得的贴符方式':'Cycle learned styles','使用一瓶药':'Use one pipe charge','拉弓与发射':'Draw and shoot','切换羿和大黄蜂':'Switch between Yi and Hornet'})
 (out/(Path(name).name+'.cs')).write_text(s,encoding='utf-8-sig')
for n in ['原生/融合菜单','原生/原作HUD','Mod','Guide','本机接入','KeyConfig']:generate(n)
import json
(out/'keys.json').write_text(json.dumps(keys,ensure_ascii=False),encoding='utf-8-sig')

