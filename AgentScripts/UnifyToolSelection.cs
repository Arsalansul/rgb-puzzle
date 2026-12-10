using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using RGBPixelCanvas.UI;

public static class UnifyToolSelection
{
    static void Set(UnityEngine.Object target,string field,UnityEngine.Object value)
    {var so=new SerializedObject(target);so.FindProperty(field).objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
    public static string Build()
    {
        var scene=EditorSceneManager.GetActiveScene();
        if(Application.isPlaying||scene.name!="BrushGym"||scene.isDirty)throw new Exception("Requires saved BrushGym");
        var rgb=UnityEngine.Object.FindAnyObjectByType<BrushPaletteView>();var picker=UnityEngine.Object.FindAnyObjectByType<EyedropperView>();
        string[] names={"RedChannel","GreenChannel","BlueChannelSelected","SavedColor","Eyedropper"};
        string[] fields={"redSelection","greenSelection","blueSelection","colorSelection","sampleSelection"};
        for(int i=0;i<names.Length;i++)
        {
            var button=GameObject.Find(names[i]);var parent=button.transform.parent;
            var child=parent.Find(names[i]+"Selection");
            if(!child){child=new GameObject(names[i]+"Selection",typeof(RectTransform),typeof(Image)).transform;child.SetParent(parent,false);}
            var r=(RectTransform)child;r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);
            r.anchoredPosition=((RectTransform)button.transform).anchoredPosition+new Vector2(-61,0);r.sizeDelta=new Vector2(5,40);
            var image=child.GetComponent<Image>();image.color=new Color(.96f,.93f,.86f);image.raycastTarget=false;image.enabled=i==2;
            Set(i<3?(UnityEngine.Object)rgb:picker,fields[i],image);
            var outline=button.GetComponent<Outline>();if(outline){outline.enabled=i==3;outline.effectColor=new Color(.35f,.35f,.35f);}
        }
        GameObject.Find("Eyedropper").GetComponent<Image>().color=new Color(.78f,.78f,.78f);
        var hint=GameObject.Find("EyedropperHint").GetComponent<TMP_Text>();hint.alignment=TextAlignmentOptions.MidlineLeft;
        hint.rectTransform.sizeDelta=new Vector2(252,140);hint.fontSize=hint.fontSizeMax=22;hint.fontSizeMin=22;hint.enableAutoSizing=false;
        ((RectTransform)GameObject.Find("EyedropperHintBackground").transform).sizeDelta=new Vector2(284,174);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        return "Five consistent selection markers; left-aligned hint with 16 px horizontal padding";
    }
}
