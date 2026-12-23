using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;
namespace NineWeave {
    // A supplied visual prefab lives beside the host. It never owns movement, physics or input.
    internal sealed class ActorRig : IDisposable {
        AssetBundle bundle;
        GameObject prefab,instance,anchor;
        Renderer[] renderers;
        int[] orders;
        readonly Dictionary<string,AnimationClip> tracks=new Dictionary<string,AnimationClip>(StringComparer.OrdinalIgnoreCase);
        public int Count{get{return tracks.Count;}}
        public void Load(string path,Dictionary<string,AudioClip> audio){
            if(!File.Exists(path))return;
            var f=new FileInfo(path);
            if(f.Length<=0||f.Length>536870912||(f.Attributes&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException("角色包大小或路径不支持");
            bundle=AssetBundle.LoadFromFile(path);
            if(!bundle)throw new InvalidDataException("角色包无法读取");
            try{
                prefab=bundle.LoadAsset<GameObject>("角色");
                if(!prefab)throw new InvalidDataException("未找到角色预制体");
                foreach(var c in prefab.GetComponentsInChildren<Component>(true)){
                    if(!(c is Transform||c is MeshFilter||c is MeshRenderer||c is SpriteRenderer||c is SkinnedMeshRenderer||c is Animator))
                        throw new InvalidDataException("预制体仅接受显示组件");
                }
                if(prefab.GetComponentsInChildren<Renderer>(true).Length==0)throw new InvalidDataException("缺少渲染器");
                foreach(var clip in bundle.LoadAllAssets<AnimationClip>()){
                    if(!clip||clip.length<=0||clip.humanMotion||clip.events.Length!=0||tracks.ContainsKey(clip.name))throw new InvalidDataException("无效或重名的动作");
                    tracks.Add(clip.name,clip);
                }
                if(tracks.Count==0)throw new InvalidDataException("缺少动作片段");
                var sounds=bundle.LoadAllAssets<AudioClip>();
                foreach(var c in sounds)if(c&&c.length>0&&c.length<=60)audio[c.name]=c;
            }catch{Dispose();throw;}
        }
        public bool Has(string name){return name!=null&&tracks.ContainsKey(name);}
        public bool Show(string key,float phase,Vector3 foot,bool right,Renderer basis){
            AnimationClip clip;
            if(key==null||!tracks.TryGetValue(key,out clip)){Hide();return false;}
            if(!anchor){
                anchor=new GameObject("角色显示");
                anchor.SetActive(false);
                instance=Object.Instantiate(prefab,anchor.transform,false);
                instance.SetActive(true);
                foreach(var a in instance.GetComponentsInChildren<Animator>(true)){a.applyRootMotion=false;a.enabled=false;}
                renderers=instance.GetComponentsInChildren<Renderer>(true);
                orders=new int[renderers.Length];
                for(int i=0;i<renderers.Length;i++)orders[i]=renderers[i].sortingOrder;
            }
            anchor.transform.position=foot;
            anchor.transform.localScale=right?Vector3.one:new Vector3(-1,1,1);
            if(!anchor.activeSelf)anchor.SetActive(true);
            clip.SampleAnimation(instance,Mathf.Clamp(phase*clip.length,0,Mathf.Max(0,clip.length-.0001f)));
            bool visible=false;
            for(int i=0;i<renderers.Length;i++){
                var r=renderers[i];if(!r||!r.enabled||!r.gameObject.activeInHierarchy)continue;
                var sprite=r as SpriteRenderer;
                if(sprite&&!sprite.sprite)continue;
                r.gameObject.layer=basis.gameObject.layer;
                r.sortingLayerID=basis.sortingLayerID;r.sortingOrder=basis.sortingOrder+orders[i];
                visible=true;
            }
            if(!visible)Hide();
            return visible;
        }
        public void Hide(){if(anchor&&anchor.activeSelf)anchor.SetActive(false);}
        public void Detach(){Hide();if(anchor)Object.Destroy(anchor);anchor=instance=null;renderers=null;orders=null;}
        public void Dispose(){Detach();tracks.Clear();prefab=null;if(bundle)bundle.Unload(true);bundle=null;}
    }
}
