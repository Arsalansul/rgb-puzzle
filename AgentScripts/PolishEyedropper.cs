using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class PolishEyedropper
{
    public static string FirstPass()
    {
        var parent=GameObject.Find("SavedColor").transform.parent;
        var border=(RectTransform)parent.Find("PaletteBorder");border.anchoredPosition=new Vector2(-626,32);border.sizeDelta=new Vector2(164,772);
        var panel=(RectTransform)parent.Find("PalettePanel");panel.anchoredPosition=border.anchoredPosition;panel.sizeDelta=new Vector2(158,766);
        ((RectTransform)parent.Find("BottomOrnament")).anchoredPosition=new Vector2(-626,-338);
        var hint=(RectTransform)parent.Find("EyedropperHint");
        var bg=parent.Find("EyedropperHintBackground");
        if(!bg)
        {var go=new GameObject("EyedropperHintBackground",typeof(RectTransform),typeof(Image));bg=go.transform;bg.SetParent(parent,false);bg.SetSiblingIndex(hint.GetSiblingIndex());}
        var r=(RectTransform)bg;r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=hint.anchoredPosition;r.sizeDelta=new Vector2(260,174);
        var image=bg.GetComponent<Image>();image.color=new Color(.09f,.08f,.08f,.96f);image.raycastTarget=false;
        Save();return "Extended toolbar and added hint backing";
    }
    public static string SecondPass()
    {
        var hint=GameObject.Find("EyedropperHint").GetComponent<TMP_Text>();hint.fontSize=24;hint.color=new Color(.92f,.87f,.78f);
        hint.rectTransform.sizeDelta=new Vector2(240,158);hint.lineSpacing=8;
        Save();return "Improved hint contrast, padding and type size";
    }
    static void Save()
    {
        if(Application.isPlaying)return;
        var scene=EditorSceneManager.GetActiveScene();if(scene.name!="BrushGym")throw new Exception("Wrong scene");
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
    }
}
