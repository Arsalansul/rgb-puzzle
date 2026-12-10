using System;
using TMPro;
using UnityEngine;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using RGBPixelCanvas.UI;
using RGBPixelCanvas.Input;

public static class BuildHints
{
    public static string Polish()
    {
        var scene=EditorSceneManager.GetActiveScene();if(Application.isPlaying||scene.name!="BrushGym"||scene.isDirty)throw new Exception("Requires saved BrushGym");
        var button=GameObject.Find("PixelHintButton").GetComponent<UnityEngine.UI.Button>();
        foreach(var image in button.GetComponentsInChildren<UnityEngine.UI.Image>(true))
        {
            if(image.transform==button.transform){image.color=new Color(.55f,.42f,.27f);continue;}
            var r=image.rectTransform;r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=Vector2.one*2;r.offsetMax=-Vector2.one*2;
        }
        var text=button.GetComponentInChildren<TMP_Text>();var tr=text.rectTransform;tr.anchorMin=Vector2.zero;tr.anchorMax=Vector2.one;tr.offsetMin=new Vector2(12,4);tr.offsetMax=new Vector2(-12,-4);text.textWrappingMode=TextWrappingModes.NoWrap;text.alignment=TextAlignmentOptions.Center;
        var status=GameObject.Find("PixelHintStatus").GetComponent<TMP_Text>();status.fontSize=20;status.rectTransform.sizeDelta=new Vector2(264,90);
        var parent=status.transform.parent;
        var bg=new GameObject("HintStatusBackground",typeof(RectTransform),typeof(UnityEngine.UI.Image));bg.transform.SetParent(parent,false);bg.transform.SetSiblingIndex(status.transform.GetSiblingIndex());
        var rect=(RectTransform)bg.transform;rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;rect.anchoredPosition=status.rectTransform.anchoredPosition;rect.sizeDelta=new Vector2(280,100);
        bg.GetComponent<UnityEngine.UI.Image>().color=new Color(.065f,.065f,.065f,.96f);bg.GetComponent<UnityEngine.UI.Image>().raycastTarget=false;
        var collection=LocalizationEditorSettings.GetStringTableCollection("UI");foreach(var table in collection.StringTables){table.AddEntry("hint.found",table.LocaleIdentifier.Code=="ru"?"Пиксель выделен.\nПовтор — бесплатно.":"Pixel highlighted.\nRepeat is free.");EditorUtility.SetDirty(table);AssetDatabase.SaveAssetIfDirty(table);}
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return "Full-width button label, compact copy, opaque status backing";
    }
    static void Set(UnityEngine.Object target,string field,UnityEngine.Object value)
    { var s=new SerializedObject(target);s.FindProperty(field).objectReferenceValue=value;s.ApplyModifiedPropertiesWithoutUndo(); }
    public static string Build()
    {
        var scene=EditorSceneManager.GetActiveScene();
        if(Application.isPlaying||scene.name!="BrushGym"||scene.isDirty)throw new Exception("Requires saved BrushGym");
        if(GameObject.Find("PixelHintButton"))throw new Exception("Already built");
        var original=GameObject.Find("BackToMainMenu").GetComponent<UnityEngine.UI.Button>();
        var parent=original.transform.parent;
        var button=UnityEngine.Object.Instantiate(original,parent);button.name="PixelHintButton";
        button.onClick=new UnityEngine.UI.Button.ButtonClickedEvent();
        foreach(var loc in button.GetComponentsInChildren<UnityEngine.Localization.Components.LocalizeStringEvent>(true))UnityEngine.Object.DestroyImmediate(loc);
        var r=(RectTransform)button.transform;r.anchoredPosition=new Vector2(810,-245);r.sizeDelta=new Vector2(280,62);
        var label=button.GetComponentInChildren<TMP_Text>();label.text="Подсказка · 3/3";label.fontSize=24;label.enableAutoSizing=false;
        var textGo=new GameObject("PixelHintStatus",typeof(RectTransform));textGo.transform.SetParent(parent,false);
        var tr=(RectTransform)textGo.transform;tr.anchorMin=tr.anchorMax=tr.pivot=Vector2.one*.5f;tr.anchoredPosition=new Vector2(810,-320);tr.sizeDelta=new Vector2(280,80);
        var status=textGo.AddComponent<TextMeshProUGUI>();status.font=label.font;status.fontSize=20;status.color=new Color(.94f,.9f,.81f);status.alignment=TextAlignmentOptions.Center;status.raycastTarget=false;
        var navigation=UnityEngine.Object.FindAnyObjectByType<CanvasNavigationController>();
        var marker=new GameObject("HintPixelMarker",typeof(RectTransform));marker.transform.SetParent(navigation.Content,false);
        var mr=(RectTransform)marker.transform;mr.anchorMin=mr.anchorMax=mr.pivot=Vector2.one*.5f;
        var strokes=new RectTransform[8];
        for(int i=0;i<8;i++)
        {
            var go=new GameObject("Corner"+i,typeof(RectTransform),typeof(UnityEngine.UI.Image),typeof(UnityEngine.UI.Outline));go.transform.SetParent(mr,false);
            var edge=(RectTransform)go.transform;var corner=new Vector2((i/2)%2,(i/2)/2);edge.anchorMin=edge.anchorMax=edge.pivot=corner;
            var image=go.GetComponent<UnityEngine.UI.Image>();image.color=new Color(.96f,.93f,.86f);image.raycastTarget=false;
            go.GetComponent<UnityEngine.UI.Outline>().effectColor=Color.black;strokes[i]=edge;
        }
        marker.SetActive(false);
        var controller=UnityEngine.Object.FindAnyObjectByType<BrushGymController>();var view=controller.gameObject.AddComponent<PixelHintView>();
        Set(view,"button",button);Set(view,"counter",label);Set(view,"status",status);Set(view,"navigation",navigation);Set(view,"marker",mr);
        Set(view,"input",UnityEngine.Object.FindAnyObjectByType<CanvasNavigationInput>());Set(view,"surface",UnityEngine.Object.FindAnyObjectByType<CanvasPointerInput>());Set(view,"textureView",UnityEngine.Object.FindAnyObjectByType<CanvasTextureView>());Set(controller,"hintView",view);
        var so=new SerializedObject(view);var array=so.FindProperty("strokes");array.arraySize=8;for(int i=0;i<8;i++)array.GetArrayElementAtIndex(i).objectReferenceValue=strokes[i];so.ApplyModifiedPropertiesWithoutUndo();
        var collection=LocalizationEditorSettings.GetStringTableCollection("UI");
        string[] keys={"hint.button","hint.ready","hint.found","hint.empty","hint.none"};
        string[] ru={"Подсказка · {0}/{1}","Найти неверно\nзакрашенный пиксель","Пиксель выделен.\nПовторный показ бесплатный.","Подсказки закончились","Среди закрашенных\nпикселей ошибок нет"};
        string[] en={"Hint · {0}/{1}","Find an incorrectly\npainted pixel","Pixel highlighted.\nShowing it again is free.","No hints remaining","No errors among\npainted pixels"};
        foreach(var table in collection.StringTables){for(int i=0;i<keys.Length;i++)table.AddEntry(keys[i],table.LocaleIdentifier.Code=="ru"?ru[i]:en[i]);EditorUtility.SetDirty(table);AssetDatabase.SaveAssetIfDirty(table);}
        EditorUtility.SetDirty(collection.SharedData);AssetDatabase.SaveAssetIfDirty(collection.SharedData);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        return "Hint button, status and eight non-raycast corner strokes wired; RU/EN entries added";
    }
}
