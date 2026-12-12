using System;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using RGBPixelCanvas.UI;

public static class AddBrushStrength
{
    public static string Run()
    {
        var scene=EditorSceneManager.GetActiveScene();
        if(EditorApplication.isPlaying || scene.name!="BrushGym" || scene.isDirty) throw new Exception("Requires saved BrushGym in Edit Mode.");
        var parent=GameObject.Find("RestorationCanvas/Composition").transform;
        var controller=UnityEngine.Object.FindAnyObjectByType<BrushGymController>();
        if(parent.Find("BrushStrength")) throw new Exception("Brush strength already exists.");
        var font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Art/UI/InterfaceLatinCyrillic.asset");
        var root=Rect("BrushStrength",parent,new Vector2(-626,-204),new Vector2(142,142));
        var title=Text("Title",root,new Vector2(0,51),new Vector2(138,30),22,font);
        var value=Text("Value",root,new Vector2(0,20),new Vector2(130,30),26,font);value.text="1";value.color=new Color32(246,199,119,255);
        var sliderRect=Rect("StrengthSlider",root,new Vector2(0,-13),new Vector2(130,42));
        var hit=sliderRect.gameObject.AddComponent<UnityEngine.UI.Image>();hit.color=Color.clear;
        var track=Image("Track",sliderRect,Vector2.zero,new Vector2(114,4),new Color32(62,48,37,255));
        var fillArea=Rect("FillArea",sliderRect,Vector2.zero,new Vector2(114,4));
        var fill=Image("Fill",fillArea,Vector2.zero,Vector2.zero,new Color32(204,157,83,255));
        var area=Rect("HandleArea",sliderRect,Vector2.zero,new Vector2(114,26));
        var handle=Image("Handle",area,Vector2.zero,new Vector2(14,26),new Color32(245,207,139,255));handle.raycastTarget=true;
        var slider=sliderRect.gameObject.AddComponent<UnityEngine.UI.Slider>();slider.minValue=1;slider.maxValue=100;slider.wholeNumbers=true;
        slider.fillRect=fill.rectTransform;slider.handleRect=handle.rectTransform;slider.targetGraphic=handle;slider.value=1;
        handle.rectTransform.sizeDelta=new Vector2(14,0);
        var colors=slider.colors;colors.highlightedColor=new Color(1,1,.85f);colors.selectedColor=new Color(1,1,.85f);colors.pressedColor=new Color(.8f,.65f,.4f);slider.colors=colors;
        var min=Text("Minimum",root,new Vector2(-53,-46),new Vector2(28,24),17,font);min.text="1";
        var max=Text("Maximum",root,new Vector2(48,-46),new Vector2(42,24),17,font);max.text="100";
        var hint=Text("Hint",root,new Vector2(0,-69),new Vector2(138,24),17,font);
        Image("Divider",root,new Vector2(0,78),new Vector2(116,1),new Color32(120,91,55,180));
        var view=root.gameObject.AddComponent<BrushStrengthView>();var so=new SerializedObject(view);
        so.FindProperty("slider").objectReferenceValue=slider;so.FindProperty("valueLabel").objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo();
        so=new SerializedObject(controller);so.FindProperty("strengthView").objectReferenceValue=view;so.ApplyModifiedPropertiesWithoutUndo();
        Move(parent,"SettingsButton",-326);Move(parent,"BackToMainMenu",-402);Move(parent,"BottomOrnament",-449);
        var panel=(RectTransform)parent.Find("PalettePanel");panel.anchoredPosition=new Vector2(-626,-27);panel.sizeDelta=new Vector2(158,884);
        var border=(RectTransform)parent.Find("PaletteBorder");border.anchoredPosition=panel.anchoredPosition;border.sizeDelta=panel.sizeDelta+new Vector2(6,6);
        var collection=LocalizationEditorSettings.GetStringTableCollection("UI");
        foreach(var table in collection.StringTables)
        {
            bool ru=table.LocaleIdentifier.Code=="ru";
            table.AddEntry("brush.strength",ru?"Сила кисти":"Brush strength");
            table.AddEntry("brush.strengthHint",ru?"Для каналов RGB":"For RGB channels");
            EditorUtility.SetDirty(table);
        }
        EditorUtility.SetDirty(collection.SharedData);
        Localize(title,"brush.strength");Localize(hint,"brush.strengthHint");
        root.SetSiblingIndex(parent.Find("VictoryOverlay").GetSiblingIndex());
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        return "Strength slider added under eyedropper; RGB amount 1–100, localized and saved per player.";
    }
    static void Localize(TMP_Text t,string key) { var l=t.gameObject.AddComponent<LocalizeStringEvent>();l.StringReference=new LocalizedString("UI",key);UnityEventTools.AddPersistentListener(l.OnUpdateString,t.SetText); }
    static void Move(Transform p,string name,float y) { var r=(RectTransform)p.Find(name);r.anchoredPosition=new Vector2(r.anchoredPosition.x,y); }
    static RectTransform Rect(string name,Transform p,Vector2 pos,Vector2 size) { var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(p,false);r.sizeDelta=size;r.anchoredPosition=pos;return r; }
    static UnityEngine.UI.Image Image(string name,Transform p,Vector2 pos,Vector2 size,Color color) { var r=Rect(name,p,pos,size);var i=r.gameObject.AddComponent<UnityEngine.UI.Image>();i.color=color;i.raycastTarget=false;return i; }
    static TMP_Text Text(string name,Transform p,Vector2 pos,Vector2 size,float fontSize,TMP_FontAsset font) { var r=Rect(name,p,pos,size);var t=r.gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.fontSize=fontSize;t.color=new Color32(215,195,160,255);t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;t.textWrappingMode=TextWrappingModes.NoWrap;return t; }
}
