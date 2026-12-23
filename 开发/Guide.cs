using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using HarmonyLib;
namespace NineWeave {
    public sealed class GuideSpeaker : NPCControlBase {
        internal Action Speak;
        public override bool AutoEnd {get{return false;}}
        public override void Interact(){if(Speak!=null)Speak();}
    }
    public sealed partial class Mod {
        const string Welcome="山海9000：你好，欢迎来到丝之歌的世界，你可以打开esc在mod设置里调整键位与部分倍率，";
        const string NormalGuide=Welcome+"<page>可以随时变为大黄蜂，打开菜单使用甲壳碎片升级经络，可以在探索过程中获得能力，<page>大黄蜂的部分能力会被保留，同时当你获得工具时会同步会获得玉，收集纹章即可解锁算力，<page>记得善用格挡与贴符，祝你玩的开心。<page>羿：是吗。<page>山海9000：是的。<page>羿：好吗。<page>山海9000：好的。";
        const string MaxGuide=Welcome+"<page>羿的能力已经全部解锁，但大黄蜂还是白板，你可以自行游玩，<page>当然你也可以用全收集存档的大黄蜂变成羿来解锁相应能力，但额外需要甲壳碎片解锁经络，<page>你可以使用任意复战mod用羿来战斗，有bug记得反馈！<page>羿：你是？<page>山海9000：好的。";
        SpriteRenderer guide;
        Sprite guideSprite;
        Texture2D guideTex;
        GuideSpeaker speaker;
        bool registered;
        void UnregisterGuide(){
            if(registered&&speaker)InteractManager.RemoveInteractible(speaker);
            registered=false;
        }
        HeroController listener;
        bool talking;
        float nextTalk;
        static readonly System.Reflection.FieldInfo boxField=AccessTools.Field(typeof(DialogueBox),"_instance");
        static readonly System.Reflection.FieldInfo busyField=AccessTools.Field(typeof(DialogueBox),"isDialogueRunning");
        void RemoveGuide(){
            UnregisterGuide();
            if(talking)FinishTalk();
            DetachGlyph();
            if(guideFont){Destroy(guideFont.atlas);Destroy(guideFont.material);Destroy(guideFont);guideFont=null;}
            if(guide)Destroy(guide.gameObject);
            if(guideSprite)Destroy(guideSprite);
            if(guideTex)Destroy(guideTex);
            guide=null;speaker=null;guideSprite=null;guideTex=null;
        }
        void FinishTalk(){
            if(!talking)return;
            DetachGlyph();talking=false;nextTalk=Time.unscaledTime+.3f;
            if(listener&&!listener.cState.transitioning&&!listener.cState.dead&&listener.controlReqlinquished)listener.RegainControl();
            listener=null;
        }
        TMProOld.TMP_FontAsset guideFont,hostFont;
        void AttachGlyph(DialogueBox box){
            var text=AccessTools.Field(typeof(DialogueBox),"textMesh").GetValue(box) as TMProOld.TMP_Text;
            if(!text||!text.font||text.font.HasCharacter('羿',true))return;
            hostFont=text.font;
            if(!guideFont){
                guideFont=Instantiate(hostFont);
                guideFont.name="向导补字";
                guideFont.fallbackFontAssets=new System.Collections.Generic.List<TMProOld.TMP_FontAsset>();
                var atlas=new Texture2D(2,2);
                ImageConversion.LoadImage(atlas,GuideImage("NineWeave.GuideGlyph.png"),true);
                guideFont.atlas=atlas;
                guideFont.material=new Material(hostFont.material);
                guideFont.material.name="向导补字材质";guideFont.material.mainTexture=atlas;
                guideFont.material.SetFloat("_TextureWidth",128);guideFont.material.SetFloat("_TextureHeight",128);
                guideFont.material.SetFloat("_GradientScale",9);
                guideFont.AddFaceInfo(new TMProOld.FaceInfo{Name="向导补字",PointSize=80,Scale=1,LineHeight=92,Ascender=70,Descender=-16,CapHeight=67,Padding=8,AtlasWidth=128,AtlasHeight=128});
                guideFont.AddGlyphInfo(new[]{new TMProOld.TMP_Glyph{id='羿',x=24,y=24,width=80,height=80,xOffset=0,yOffset=69,xAdvance=80,scale=1}});
                guideFont.ReadFontDefinition();
            }
            if(hostFont.fallbackFontAssets==null)hostFont.fallbackFontAssets=new System.Collections.Generic.List<TMProOld.TMP_FontAsset>();
            hostFont.fallbackFontAssets.Add(guideFont);
        }
        void DetachGlyph(){
            if(hostFont&&hostFont.fallbackFontAssets!=null)hostFont.fallbackFontAssets.Remove(guideFont);
            hostFont=null;
        }
        static byte[] GuideImage(string resource="NineWeave.Guide.png"){
            using(var stream=typeof(Mod).Assembly.GetManifestResourceStream(resource))
            using(var data=new MemoryStream()){stream.CopyTo(data);return data.ToArray();}
        }
        void SpawnGuide(){
            guideTex=new Texture2D(2,2);
            var file=Path.Combine(BepInEx.Paths.ConfigPath,"山海9000.png");
            bool loaded=false;
            try{if(File.Exists(file)&&new FileInfo(file).Length<8388608)loaded=ImageConversion.LoadImage(guideTex,File.ReadAllBytes(file),true);}
            catch(Exception e){Logger.LogWarning(e.Message);}
            if(!loaded)ImageConversion.LoadImage(guideTex,GuideImage(),true);
            guideSprite=Sprite.Create(guideTex,new Rect(0,0,guideTex.width,guideTex.height),new Vector2(.5f,0),guideTex.height/2.58f);
            guide=new GameObject("山海9000").AddComponent<SpriteRenderer>();
            guide.sprite=guideSprite;
            var ground=Physics2D.Raycast(new Vector2(47.4f,5.5f),Vector2.down,4f,1<<(int)GlobalEnums.PhysLayers.TERRAIN);
            guide.transform.position=new Vector3(47.4f,ground.collider?ground.point.y:3.7f,.02f);
            var trigger=new GameObject("Guide Interaction");
            trigger.transform.SetParent(guide.transform,false);
            var anchor=new GameObject("Prompt Marker").transform;
            anchor.SetParent(trigger.transform,false);anchor.localPosition=Vector3.up*3.1f;
            speaker=trigger.AddComponent<GuideSpeaker>();
            speaker.PromptMarker=anchor;speaker.InteractLabel=InteractableBase.PromptLabels.Speak;
            speaker.Speak=StartGuideTalk;
        }
        bool GuideTick(HeroController h){
            if(SceneManager.GetActiveScene().name!="Tut_01")return false;
            if(!guide)SpawnGuide();
            if(talking)return true;
            var delta=h.transform.position-guide.transform.position;
            bool available=Mathf.Abs(delta.x)<2.15f&&Mathf.Abs(delta.y)<2.1f&&Time.unscaledTime>=nextTalk&&!MovingSkill(h)&&!h.cState.attacking&&!fight.Casting&&!bow.Aiming&&!drinking;
            if(available&&!registered){
                InteractManager.AddInteractible(speaker,speaker.PromptMarker,Vector3.zero);
                registered=true;
            }else if(!available&&registered)UnregisterGuide();
            return false;
        }
        void StartGuideTalk(){
            var h=HeroController.UnsafeInstance;
            var box=boxField==null?null:boxField.GetValue(null) as DialogueBox;
            if(!h||!Control(h)||!speaker||speaker.IsDisabled||talking||!box||busyField==null||(bool)busyField.GetValue(box)||
                HostOwnsInput(h)||!h.cState.onGround||MovingSkill(h)||fight.Casting||bow.Aiming||drinking)return;
            var delta=h.transform.position-guide.transform.position;
            UnregisterGuide();Reset(false);listener=h;talking=true;
            try{
                AttachGlyph(box);h.RelinquishControl();
                if(delta.x>0)h.FaceLeft();else h.FaceRight();
                DialogueBox.StartConversation(Progress.Maxed?MaxGuide:NormalGuide,speaker,false,DialogueBox.DisplayOptions.Default,
                    ()=>DialogueBox.EndConversation(true,FinishTalk),FinishTalk);
            }catch{FinishTalk();throw;}
        }
    }
}
