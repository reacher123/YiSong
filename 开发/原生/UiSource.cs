using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Linq;
using HarmonyLib;
internal static class UiSource {
    static string Text(string value){return Convert.ToBase64String(Encoding.UTF8.GetBytes(value??""));}
    static string Num(float value){return value.ToString("R",CultureInfo.InvariantCulture);}
    public static void ExportHud(UIManager ui,string directory){
        var root=ui.PlayerUI.transform;
        var lines=new List<string>();
        foreach(var t in root.GetComponentsInChildren<Transform>(true)){
            string p=t.name;var at=t.parent;while(at&&at!=root.parent){p=at.name+"/"+p;at=at.parent;}
            lines.Add(p+" active "+t.gameObject.activeSelf+" components "+string.Join(",",Array.ConvertAll(t.GetComponents<Component>(),x=>x?x.GetType().FullName:"null")));
            var sprite=t.GetComponent<SpriteRenderer>();if(sprite&&sprite.sprite)lines.Add("  SPRITE "+sprite.sprite.name+" local "+t.localPosition+" size "+sprite.bounds.size+" color "+sprite.color);
        }
        File.WriteAllLines(Path.Combine(directory,"原作HUD结构.txt"),lines.ToArray(),Encoding.UTF8);
        var sprites=new List<string>();sprites.Add("NW-HUD-1");
        foreach(var sr in root.GetComponentsInChildren<SpriteRenderer>(true)){
            if(!sr.sprite)continue;
            string p=sr.name;var t=sr.transform.parent;
            bool active=sr.enabled&&sr.gameObject.activeSelf;
            while(t&&t!=root){p=t.name+"/"+p;active&=t.gameObject.activeSelf;t=t.parent;}
            if(!p.StartsWith("LeftTop/")&&!p.StartsWith("LeftDown/"))continue;
            var center=root.InverseTransformPoint(sr.bounds.center);
            var width=root.InverseTransformVector(Vector3.right*sr.bounds.size.x).magnitude;
            var height=root.InverseTransformVector(Vector3.up*sr.bounds.size.y).magnitude;
            sprites.Add(string.Join("\t",new[]{"P",Text(p),Text(sr.sprite.name),active?"1":"0",Num(center.x),Num(center.y),Num(width),Num(height),Num(sr.color.r),Num(sr.color.g),Num(sr.color.b),Num(sr.color.a),sr.sortingOrder.ToString(),Num(sr.transform.eulerAngles.z-root.eulerAngles.z)}));
        }
        File.WriteAllLines(Path.Combine(directory,"原作HUD精灵.tsv"),sprites.ToArray(),Encoding.UTF8);
        Export(root,Path.Combine(directory,"原作HUD布局.tsv"));
    }
    public static void Export(Transform root,string path){
        var rows=new List<string>();rows.Add("NW-UI-1");
        var canvas=root.GetComponentInParent<Canvas>();
        if(canvas){var size=canvas.GetComponent<RectTransform>().rect.size;rows.Add("META\t"+Num(size.x)+"\t"+Num(size.y));}
        var nodes=root.GetComponentsInChildren<RectTransform>(true);
        var ids=new Dictionary<Transform,int>();for(int i=0;i<nodes.Length;i++)ids[nodes[i]]=i;
        for(int i=0;i<nodes.Length;i++){
            var t=nodes[i];int parent=-1;if(t.parent&&!ids.TryGetValue(t.parent,out parent))parent=-1;
            rows.Add(string.Join("\t",new[]{"R",i.ToString(),parent.ToString(),Text(t.name),t.gameObject.activeSelf?"1":"0",Num(t.anchorMin.x),Num(t.anchorMin.y),Num(t.anchorMax.x),Num(t.anchorMax.y),Num(t.pivot.x),Num(t.pivot.y),Num(t.anchoredPosition.x),Num(t.anchoredPosition.y),Num(t.sizeDelta.x),Num(t.sizeDelta.y),Num(t.localScale.x),Num(t.localScale.y),Num(t.localEulerAngles.z)}));
            var image=t.GetComponent<Image>();
            if(image)rows.Add(string.Join("\t",new[]{"I",i.ToString(),Text(image.sprite?image.sprite.name:""),Num(image.color.r),Num(image.color.g),Num(image.color.b),Num(image.color.a),((int)image.type).ToString(),image.preserveAspect?"1":"0"}));
            var label=t.GetComponent<TMP_Text>();
            if(label)rows.Add(string.Join("\t",new[]{"T",i.ToString(),Text(label.text),Num(label.fontSize),((int)label.alignment).ToString(),Num(label.color.r),Num(label.color.g),Num(label.color.b),Num(label.color.a)}));
        }
        File.WriteAllLines(path,rows.ToArray(),Encoding.UTF8);
    }
    public static void Bindings(Transform root,SkillTreeUI tree,JadeUIButton[] jades,JadeData[] order,string path){
        var nodes=root.GetComponentsInChildren<RectTransform>(true);
        var rows=new List<string>();
        for(int i=0;i<tree.allSkillNodes.Length;i++){
            int index=Array.FindIndex(nodes,t=>t==tree.allSkillNodes[i].transform);
            rows.Add("S\t"+i+"\t"+index);
        }
        foreach(var jade in jades){
            int index=Array.FindIndex(nodes,t=>t==jade.transform);
            rows.Add("J\t"+Array.IndexOf(order,jade.bindData)+"\t"+index);
        }
        File.WriteAllLines(path,rows.ToArray(),Encoding.UTF8);
    }
    // Sample the source clips in their own engine so compressed curves and property
    // bindings retain the source game's values. No selection art is recreated.
    public static void Selection(Transform root,SkillTreeUI tree,JadeUIButton[] jades,string path){
        var rows=new List<string>{"NW-SELECT-1"};
        var all=root.GetComponentsInChildren<RectTransform>(true);
        foreach(var button in tree.allSkillNodes.Cast<Component>().Concat(jades.Cast<Component>())){
            var provider=AccessTools.Field(typeof(UIControlButton),"provider").GetValue(button);
            var anchor=AccessTools.Field(typeof(UIControlButton),"CursorPosition").GetValue(button) as Transform;
            var cursor=provider==null?null:AccessTools.Field(typeof(UICursorProvider),"cursor").GetValue(provider) as Transform;
            var follower=provider==null?null:AccessTools.Field(typeof(UICursorProvider),"cursorFollower").GetValue(provider) as Component;
            if(!cursor&&follower)cursor=follower.transform;
            rows.Add("C\t"+Array.IndexOf(all,button.transform)+"\t"+Array.IndexOf(all,anchor)+"\t"+Array.IndexOf(all,cursor));
        }
        SampleSelection(tree.allSkillNodes[0].gameObject,"S","0_UICursor_UnSelected","0_UICursor_Selected",rows);
        SampleSelection(jades[0].gameObject,"J","Normal","Selected",rows);
        SampleSkillStates(tree.allSkillNodes[0].gameObject,rows,path+".states.txt");
        File.WriteAllLines(path,rows.ToArray(),Encoding.UTF8);
    }
    static void SampleSkillStates(GameObject target,List<string> rows,string diagnostic){
        var animator=target.GetComponent<Animator>();
        var original=Appearance(target);bool enabled=animator.enabled;
        var states=new[]{"Unknown","Locked","Unlocked","Acquired"};
        var snapshots=new List<Dictionary<string,float>>();
        var details=new List<string>(animator.runtimeAnimatorController.animationClips.Select(c=>c.name+" "+Num(c.length)));
        try{
            animator.enabled=true;
            foreach(string state in states){
                if(!animator.HasState(0,Animator.StringToHash(state)))throw new InvalidDataException("缺少原作技能状态 "+state);
                RestoreAppearance(target,original);
                var clip=animator.runtimeAnimatorController.animationClips.Single(c=>c.name==(state=="Unknown"?"0_Unknown":state));
                details.Add(state+" => "+clip.name);
                clip.SampleAnimation(target,clip.length);
                snapshots.Add(Appearance(target));
            }
            foreach(var key in snapshots[0].Keys){
                if(snapshots.All(s=>Mathf.Approximately(s[key],snapshots[0][key])))continue;
                for(int i=0;i<states.Length;i++)rows.Add("V\t"+states[i]+"\t"+key+"\t"+Num(snapshots[i][key]));
            }
        }finally{animator.enabled=enabled;RestoreAppearance(target,original);File.WriteAllLines(diagnostic,details.ToArray(),Encoding.UTF8);}
    }
    static Dictionary<string,float> Appearance(GameObject root){
        var values=new Dictionary<string,float>();
        foreach(var t in root.GetComponentsInChildren<RectTransform>(true)){
            string p=t==root.transform?"":t.name;var at=t.parent;
            while(t!=root.transform&&at&&at!=root.transform){p=at.name+"/"+p;at=at.parent;}
            string key=Text(p)+"\t";
            values[key+"active"]=t.gameObject.activeSelf?1:0;
            values[key+"sx"]=t.localScale.x;values[key+"sy"]=t.localScale.y;values[key+"sz"]=t.localScale.z;
            var image=t.GetComponent<Image>();
            if(image){values[key+"r"]=image.color.r;values[key+"g"]=image.color.g;values[key+"b"]=image.color.b;values[key+"a"]=image.color.a;}
        }
        return values;
    }
    static void SampleSelection(GameObject target,string kind,string normal,string selected,List<string> rows){
        var animator=target.GetComponent<Animator>();
        if(!animator||!animator.runtimeAnimatorController)throw new InvalidDataException("缺少原作选择动画 "+kind);
        var clips=animator.runtimeAnimatorController.animationClips;
        var off=clips.First(c=>c.name==normal);var on=clips.First(c=>c.name==selected);
        var original=Appearance(target);
        var samples=new List<Dictionary<string,float>>();
        foreach(var clip in new[]{off,on})for(int frame=0;frame<=6;frame++){
            off.SampleAnimation(target,off.length);
            clip.SampleAnimation(target,Mathf.Min(frame/60f,clip.length));
            samples.Add(Appearance(target));
        }
        foreach(var key in samples[0].Keys){
            if(samples.All(s=>Mathf.Approximately(s[key],samples[0][key])))continue;
            for(int state=0;state<2;state++)for(int frame=0;frame<=6;frame++)
                rows.Add("K\t"+kind+"\t"+state+"\t"+frame+"\t"+key+"\t"+Num(samples[state*7+frame][key]));
        }
        RestoreAppearance(target,original);
    }
    static void RestoreAppearance(GameObject target,Dictionary<string,float> original){
        foreach(var t in target.GetComponentsInChildren<RectTransform>(true)){
            string p=t==target.transform?"":t.name;var at=t.parent;
            while(t!=target.transform&&at&&at!=target.transform){p=at.name+"/"+p;at=at.parent;}
            string key=Text(p)+"\t";
            t.gameObject.SetActive(original[key+"active"]>0);
            t.localScale=new Vector3(original[key+"sx"],original[key+"sy"],original[key+"sz"]);
            var image=t.GetComponent<Image>();if(image)image.color=new Color(original[key+"r"],original[key+"g"],original[key+"b"],original[key+"a"]);
        }
    }
}
