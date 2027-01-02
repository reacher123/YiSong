using System;
using System.Collections.Generic;
using System.Globalization;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Audio;
namespace NineWeave {
    // Process imported PCM once. The Unity mixer must not wait on managed
    // callbacks during scene unload, GC or an animation's first use.
    internal static class HeroPeakLimiter {
        public static float[] Prepare(float[] pcm,int channels){
            float gain=1f;
            for(int i=0;i+channels<=pcm.Length;i+=channels){
                float peak=0;
                for(int c=0;c<channels;c++){
                    float v=pcm[i+c]*2.15f,a=Math.Abs(v);
                    v=(a<=.78f?v:Math.Sign(v)*(.78f+.2f*(float)Math.Tanh((a-.78f)/.2f)))*1.22f;
                    pcm[i+c]=v;peak=Math.Max(peak,Math.Abs(v));
                }
                gain=Math.Min(peak>.72f?.72f/peak:1,gain+.00018f);
                for(int c=0;c<channels;c++)pcm[i+c]*=gain;
            }
            return pcm;
        }
    }
    internal sealed class ActorAudio {
        sealed class Cue {public readonly List<AudioClip> Sounds=new List<AudioClip>();public float At;public bool HasVariants;}
        readonly System.Random random=new System.Random();
        readonly Dictionary<string,List<Cue>> cues=new Dictionary<string,List<Cue>>(StringComparer.OrdinalIgnoreCase);
        // Voice tracks are also used by the bench, memory, cage, heart,
        // race and diving prefabs when HeroController is disabled. Match
        // clips from the hero banks, not arbitrary sources or object names.
        static readonly Dictionary<string,string> speech=SpeechNames();
        static Dictionary<string,string> SpeechNames(){
            var map=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            Action<string,int,string> series=(stem,count,voice)=>{
                for(int i=1;i<=count;i++)map[stem+i.ToString(stem.EndsWith("_",StringComparison.Ordinal)?"00":"0",CultureInfo.InvariantCulture)]=voice;
            };
            series("a",24,"发力");series("g",30,"用力");
            series("w",7,"负伤短声");series("d",4,"虚弱语音");
            // hornet_wound_heavy is in the shared SFX bank, separate from Wound Hornet Voice.
            series("w_big_",9,"虚弱语音");
            series("bind",4,"用力");series("sa",2,"发力");series("saa",4,"发力");
            series("sl",3,"发力");series("st",3,"发力");series("t",4,"挑战");
            series("talk",14,"应答");map.Remove("talk13");
            series("Hornet_Talk_Loud",3,"呼唤");map["Hornet_Talk_Stern1"]="挑战";
            series("Hornet_talk_memory_",3,"思索");series("Hornet_small_wake_",6,"苏醒声");
            series("Hornet_small_wake_sharp_",6,"惊醒声");
            series("Hornet_silk_heart_get_yell_",2,"吸收发力");
            series("Hornet_roar_lock_grunt_",5,"负伤短声");
            series("weak_hornet_exert_short_",3,"负伤短声");
            series("weak_hornet_exert_standard_",5,"虚弱语音");
            map["weak_hornet_loop"]="虚弱喘息循环";
            series("Hornet_poshanka_",4,"挑战");series("Hornet_race_antic_",3,"蓄势声");
            series("Hornet_Bell_Beast_Call_long_",2,"呼唤");map["Hornet_Bell_Beast_Call_soft_02"]="轻唤";
            series("Hornet_doctor_door_call_",2,"呼唤");
            map["Hornet_Final_Boss_yell_02"]="呼唤";map["Abyss_cocoon_call_option_02"]="轻唤";
            series("Garama_beast_",5,"挑战");map["Garama_silk_with_backing"]="挑战";
            map["Garama_weak_02"]="负伤短声";map["Garama_weak_collapse"]="虚弱语音";
            map["Garama_weak_follow_up"]="坠地喘息";
            return map;
        }
        // AudioEvent is also a hot path for every environmental sound. Cache
        // negative results without keeping unloaded scene assets alive.
        readonly Dictionary<AudioClip,string> voiceLookup=new Dictionary<AudioClip,string>();
        internal int VoiceCount {get;private set;}
        internal string LastVoice {get;private set;}
        internal AudioClip VoiceClip(AudioClip clip,bool retort=false){
            if(!clip||cues.Count==0)return clip;
            string key;
            if(retort&&clip.name=="Lace_Battle_Vienta_louder")key="挑战";
            else if(!voiceLookup.TryGetValue(clip,out key)){
                speech.TryGetValue(clip.name,out key);
                if(voiceLookup.Count>=1024)voiceLookup.Clear();
                voiceLookup[clip]=key;
            }
            if(key==null)return clip;
            List<Cue> options;
            if(!cues.TryGetValue(key,out options)&&!cues.TryGetValue("虚弱语音",out options)&&!cues.TryGetValue("应答",out options))return clip;
            if(options.Count==0||options[0].Sounds.Count==0)return clip;
            var takes=options[0].Sounds;
            var chosen=takes[random.Next(takes.Count)];
            if(!chosen)return clip;
            VoiceCount++;LastVoice=key;
            return chosen;
        }
        readonly Dictionary<AudioSource,AudioClip[]> overrides=new Dictionary<AudioSource,AudioClip[]>();
        // Super Jump shares the host's looping nail-art channels. Yi's
        // charge and ready cues already have their own sources.
        static readonly string[] channels={"softLanding","hardLanding","jump","takeHit","backDash","dash","dashSilk","updraftIdle","windyIdle","footSteps","wallslide","falling","walljump"};
        static readonly string[] chinese={"落地","重落地","起跳","受击","后撤","冲刺","丝冲刺","上升气流","风中待机","脚步","滑墙","下落","蹬墙跳"};
        readonly Dictionary<string,List<AudioClip>> variations=new Dictionary<string,List<AudioClip>>();
        HeroAudioController controller;
        HeroController owner;
        static string Group(int i){
            switch(channels[i]){
                case "hardLanding":return "落地";
                case "backDash":case "dashSilk":return "冲刺";
                case "walljump":return "空中跳";
                default:return chinese[i];
            }
        }
        public void BeforeSound(HeroAudioController ctrl,GlobalEnums.HeroSounds sound){
            if(!controller||ctrl!=controller)return;
            string field;
            switch(sound){
                case GlobalEnums.HeroSounds.JUMP:field="jump";break;
                case GlobalEnums.HeroSounds.WALLJUMP:field="walljump";break;
                case GlobalEnums.HeroSounds.SOFT_LANDING:field="softLanding";break;
                case GlobalEnums.HeroSounds.HARD_LANDING:field="hardLanding";break;
                case GlobalEnums.HeroSounds.DASH:field="dash";break;
                case GlobalEnums.HeroSounds.DASH_SILK:field="dashSilk";break;
                case GlobalEnums.HeroSounds.BACKDASH:field="backDash";break;
                case GlobalEnums.HeroSounds.TAKE_HIT:field="takeHit";break;
                default:return;
            }
            var target=AccessTools.Field(typeof(HeroAudioController),field).GetValue(ctrl) as AudioSource;
            AudioClip[] pair;List<AudioClip> pool;
            if(!target||!overrides.TryGetValue(target,out pair)||target.clip!=pair[1]||
               !variations.TryGetValue(Group(Array.IndexOf(channels,field)),out pool)||pool.Count==0)return;
            var next=pool[random.Next(pool.Count)];if(next){target.clip=next;pair[1]=next;}
        }
        readonly HashSet<object> hostOneShots=new HashSet<object>();
        public bool Replaced(object clip){return clip!=null&&hostOneShots.Contains(clip);}
        void Remember(object owner,params string[] names){
            foreach(string name in names){
                var f=AccessTools.Field(owner.GetType(),name);
                if(f!=null){var value=f.GetValue(owner);if(value!=null)hostOneShots.Add(value);}
            }
        }
        AudioSource steps,charge,preparation;
        AudioClip counterCharge,swordCharge;
        public string LastPlayed {get;private set;}
        public int CueCount(string action){int n;return counts.TryGetValue(action,out n)?n:0;}
        readonly Dictionary<string,int> counts=new Dictionary<string,int>();
        void Mark(string action){LastPlayed=action;counts[action]=CueCount(action)+1;}
        readonly List<AudioClip> variants=new List<AudioClip>();
        public bool RouteStep(AudioSource target){
            if(!steps||target!=steps||!source||!source.isActiveAndEnabled||variants.Count==0)return false;
            var sound=variants[random.Next(variants.Count)];if(!sound)return false;
            OneShot(sound,.95f);
            return true;
        }
        AudioSource source;
        readonly Dictionary<AudioSource,AudioMixerGroup> priorGroups=new Dictionary<AudioSource,AudioMixerGroup>();
        AudioMixerGroup effectsBus;
        static AudioSource LoopSource(GameObject root,string name){
            var child=new GameObject(name);
            child.transform.SetParent(root.transform,false);
            var channel=child.AddComponent<AudioSource>();

            return channel;
        }
        static AudioMixerGroup LocateEffectsBus(AudioSource fallback){
            foreach(var mixer in Resources.FindObjectsOfTypeAll<AudioMixer>()){
                
                foreach(var group in mixer.FindMatchingGroups("Sound"))
                    if(group.name=="Sound")return group;
            }
            return fallback?fallback.outputAudioMixerGroup:null;
        }
        string last;
        float previous=-1;
        public int Played {get;private set;}
        public float OutputPeak {get{
            if(!source)return 0;
            source.GetOutputData(samples,0);float peak=0;
            foreach(float value in samples)peak=Math.Max(peak,Math.Abs(value));
            return peak;
        }}
        readonly float[] samples=new float[256];
        public void Index(Dictionary<string,AudioClip> sounds){
            cues.Clear();variants.Clear();variations.Clear();
            foreach(var pair in sounds){
                if(pair.Key.StartsWith("音源_")&&pair.Key.Contains("#")&&pair.Value){
                    var groupName=pair.Key.Substring(3).Split('#')[0];List<AudioClip> pool;
                    if(!variations.TryGetValue(groupName,out pool))variations[groupName]=pool=new List<AudioClip>();
                    pool.Add(pair.Value);
                }
                if(pair.Key.StartsWith("音源_脚步#")&&pair.Value)variants.Add(pair.Value);
                if(!pair.Key.StartsWith("动作_"))continue;
                string action=pair.Key.Substring(3);
                int i=action.LastIndexOf('@');float point=0;
                if(i>0){
                    if(!float.TryParse(action.Substring(i+1),NumberStyles.Float,CultureInfo.InvariantCulture,out point)||point<0||point>100||float.IsNaN(point))continue;
                    point*=.01f;action=action.Substring(0,i);
                }
                int variant=action.LastIndexOf('#');
                if(variant>0)action=action.Substring(0,variant);
                List<Cue> list;
                if(!cues.TryGetValue(action,out list))cues[action]=list=new List<Cue>();
                var group=list.Find(x=>Math.Abs(x.At-point)<.000001f);
                if(group==null){group=new Cue{At=point};list.Add(group);}
                if(variant>0&&!group.HasVariants){group.Sounds.Clear();group.HasVariants=true;}
                if(variant<=0&&group.HasVariants)continue;
                group.Sounds.Add(pair.Value);
            }
        }
        internal static bool Weak(AudioClip c){
            if(!c)return false;
            string n=c.name;
            return n.StartsWith("weak_hornet_",StringComparison.OrdinalIgnoreCase);
        }
        public void Attach(HeroController h,Dictionary<string,AudioClip> sounds){
            if(owner==h)return;if(sounds.Count==0)return;
            Restore();owner=h;
            Remember(h,"doubleJumpClip","mantisClawClip","deathImpactClip","hazardDamageAudioTable","pitFallAudioTable","downDashCancelClip","woundAudioTable","woundHeavyAudioTable","woundFrostAudioTable","deathAudioTable","gruntAudioTable");
            var audioObject=new GameObject("羿原作音效");audioObject.transform.SetParent(h.transform,false);
            source=audioObject.AddComponent<AudioSource>();source.playOnAwake=false;source.spatialBlend=0;
            var host=AccessTools.Field(typeof(HeroController),"audioSource").GetValue(h) as AudioSource;
            effectsBus=LocateEffectsBus(host);
            source.outputAudioMixerGroup=effectsBus;source.volume=1f;
            preparation=LoopSource(audioObject,"起手");
            preparation.playOnAwake=false;preparation.spatialBlend=0;
            preparation.outputAudioMixerGroup=source.outputAudioMixerGroup;preparation.volume=source.volume;
            AudioClip charging;
            if(sounds.TryGetValue("音源_蓄力",out charging)&&charging){
                charge=LoopSource(audioObject,"蓄力");charge.playOnAwake=false;charge.spatialBlend=0;
                charge.outputAudioMixerGroup=source.outputAudioMixerGroup;charge.volume=source.volume;charge.clip=counterCharge=charging;
                sounds.TryGetValue("动作_剑蓄力",out swordCharge);
            }

            var ctrl=AccessTools.Field(typeof(HeroController),"audioCtrl").GetValue(h) as HeroAudioController;
            if(!ctrl)return;controller=ctrl;Remember(ctrl,"runStartClips","runStartClipsCloakless");
            for(int i=0;i<channels.Length;i++){
                AudioClip clip;
                if(!sounds.TryGetValue("音源_"+Group(i),out clip)||!clip)continue;
                var f=AccessTools.Field(typeof(HeroAudioController),channels[i]);
                var target=f==null?null:f.GetValue(ctrl) as AudioSource;
                if(!target||overrides.ContainsKey(target))continue;
                if(channels[i]=="footSteps")steps=target;
                if(effectsBus&&target.outputAudioMixerGroup!=effectsBus){
                    priorGroups[target]=target.outputAudioMixerGroup;
                    target.outputAudioMixerGroup=effectsBus;
                }
                overrides[target]=new[]{target.clip,clip};target.clip=clip;
            }
        }
        public void Update(string special,string exact,string category,float phase,bool restart){
            if(!source||!source.isActiveAndEnabled)return;
            if(charge){
                if(special=="剑蓄力"||special=="无量准备"){
                    var selected=special=="无量准备"?counterCharge:swordCharge;
                    if(last!=special||charge.clip!=selected){
                        charge.Stop();charge.clip=selected;
                        if(selected){charge.Play();Mark(special=="剑蓄力"?"剑蓄力":special);}
                    }
                }
                else if(charge.isPlaying)charge.Stop();
            }
            string key=charge&&(special=="剑蓄力"||special=="无量准备")?special:special!=null&&cues.ContainsKey(special)?special:cues.ContainsKey(exact)?exact:category;
            // A parry attempt is silent. Only a real damage interception may
            // produce the original perfect / non-perfect impact event.
            bool contactOnly=category=="上冲蓄势"||special=="踢颅击"||special=="踢中"||special=="贴符"||special=="贴中"||special=="一气送气"||special=="注气"||key=="剑蓄力"||key=="剑蓄满"||key=="格挡"||key=="空中格挡"||key=="精准格挡"||key=="蓄力反击"||key=="引爆"||key=="蓄满";
            // A host pose can wrap underneath a separately timed Yi action.
            if(key!=last||restart&&special==null||phase+.5f<previous)previous=-1;
            else phase=Math.Max(phase,previous);
            List<Cue> list;
            if(!contactOnly&&key!=null&&cues.TryGetValue(key,out list))
                foreach(var cue in list)if(cue.Sounds.Count>0&&ActorMotion.Cue(previous,phase,SoundFrame(key,cue.At))){
                    var sound=cue.Sounds[random.Next(cue.Sounds.Count)];if(sound){if(OneShot(sound,1f)){Played++;Mark(key);}}
                }
            
            last=key;previous=phase;
        }
        float SoundFrame(string action,float original){
            if(original>0)return original;
            bool air=owner&&!owner.cState.onGround;
            switch(action){
                case "连击1":case "上斩":return 3f/22;
                case "连击2":return (air?3f:2f)/22;
                case "连击3":return (air?11f:6f)/42;
                default:return original;
            }
        }
        public void StopPreparation(){if(preparation)preparation.Stop();}
        public bool Prepare(string action){
            List<Cue> list;
            if(!preparation||!preparation.isActiveAndEnabled||!cues.TryGetValue(action,out list)||list.Count==0)return false;
            var clips=list[0].Sounds;
            if(clips.Count==0)return false;
            preparation.Stop();preparation.clip=clips[random.Next(clips.Count)];preparation.Play();Mark(action);Played++;return true;
        }
        readonly Dictionary<string,float> hits=new Dictionary<string,float>();
        public bool PlayAction(string action){
            List<Cue> list;
            if(!source||!source.isActiveAndEnabled||!cues.TryGetValue(action,out list))return false;
            if(action.EndsWith("命中",StringComparison.Ordinal)){
                float lastHit;
                if(hits.TryGetValue(action,out lastHit)&&Time.unscaledTime-lastHit<.055f)return true;
                hits[action]=Time.unscaledTime;
            }
            bool played=false;
            foreach(var cue in list)if(cue.At==0&&cue.Sounds.Count>0){
                var selected=cue.Sounds[random.Next(cue.Sounds.Count)];
                if(action=="踢颅击"&&selected){
                    if(OneShot(selected,1.55f))Played++;
                }else Play(selected);
                played=true;
            }
            if(played)Mark(action);return played;
        }
        readonly Dictionary<AudioClip,float> recent=new Dictionary<AudioClip,float>();
        bool OneShot(AudioClip clip,float gain){
            if(!source||!source.isActiveAndEnabled||!clip)return false;
            float now=Time.unscaledTime,at;
            if(recent.TryGetValue(clip,out at)&&now-at<.045f)return false;
            recent[clip]=now;
            source.PlayOneShot(clip,gain);return true;
        }
        public void Play(AudioClip clip){if(OneShot(clip,1f))Played++;}
        public void Restore(){
            voiceLookup.Clear();
            foreach(var saved in priorGroups)
                if(saved.Key&&saved.Key.outputAudioMixerGroup==effectsBus)saved.Key.outputAudioMixerGroup=saved.Value;
            priorGroups.Clear();effectsBus=null;
            foreach(var pair in overrides)if(pair.Key&&pair.Key.clip==pair.Value[1])pair.Key.clip=pair.Value[0];
            if(source)UnityEngine.Object.Destroy(source.gameObject);
            recent.Clear();hits.Clear();hostOneShots.Clear();overrides.Clear();controller=null;preparation=null;charge=null;steps=null;owner=null;source=null;last=null;previous=-1;
        }
        public void Dispose(){Restore();cues.Clear();}
    }
}



