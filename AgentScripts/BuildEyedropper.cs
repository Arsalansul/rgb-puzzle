using System;
using System.Linq;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using RGBPixelCanvas.UI;
using RGBPixelCanvas.Input;

public static class BuildEyedropper
{
    static void Set(UnityEngine.Object target, string field, UnityEngine.Object value)
    { var s=new SerializedObject(target);s.FindProperty(field).objectReferenceValue=value;s.ApplyModifiedPropertiesWithoutUndo(); }
    public static string Build()
    {
        var scene=EditorSceneManager.GetActiveScene();
        if(EditorApplication.isPlaying || scene.isDirty || scene.name!="BrushGym") throw new Exception("Requires saved BrushGym in Edit mode");
        var controller=UnityEngine.Object.FindAnyObjectByType<BrushGymController>();
        var original=GameObject.Find("BlueChannelSelected").GetComponent<Button>();
        var parent=original.transform.parent;
        if(parent.Find("SavedColor")) throw new Exception("Already built");
        var saved=UnityEngine.Object.Instantiate(original,parent);saved.name="SavedColor";
        var sample=UnityEngine.Object.Instantiate(original,parent);sample.name="Eyedropper";
        Configure(saved,0,"C",Color.black);Configure(sample,-104,"I",new Color(.44f,.34f,.19f));
        ((RectTransform)parent.Find("SettingsButton")).anchoredPosition=new Vector2(-626,-218);
        ((RectTransform)parent.Find("BackToMainMenu")).anchoredPosition=new Vector2(-626,-296);
        var view=controller.gameObject.AddComponent<EyedropperView>();
        Set(view,"sampleButton",sample);Set(view,"colorButton",saved);Set(view,"swatch",saved.GetComponent<Image>());
        Set(view,"colorLabel",saved.GetComponentInChildren<TMP_Text>());
        Set(view,"colorOutline",saved.GetComponent<Outline>());Set(view,"sampleOutline",sample.GetComponent<Outline>());
        Set(view,"input",UnityEngine.Object.FindAnyObjectByType<CanvasNavigationInput>());Set(controller,"eyedropperView",view);
        var collection=LocalizationEditorSettings.GetStringTableCollection("UI");
        foreach(var table in collection.StringTables)
        {table.AddEntry("eyedropper.hint",table.LocaleIdentifier.Code=="ru"?"I — Пипетка\nC — Сохранённый цвет\nEsc — Отмена захвата":"I — Eyedropper\nC — Saved color\nEsc — Cancel picking");EditorUtility.SetDirty(table);}
        EditorUtility.SetDirty(collection.SharedData);
        var go=new GameObject("EyedropperHint",typeof(RectTransform));go.transform.SetParent(parent,false);
        var rect=(RectTransform)go.transform;rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=new Vector2(810,-95);rect.sizeDelta=new Vector2(280,150);
        var text=go.AddComponent<TextMeshProUGUI>();text.font=original.GetComponentInChildren<TMP_Text>().font;text.fontSize=22;text.color=new Color(.8f,.75f,.65f);text.alignment=TextAlignmentOptions.Center;text.raycastTarget=false;
        var loc=go.AddComponent<LocalizeStringEvent>();loc.StringReference=new LocalizedString("UI","eyedropper.hint");
        var setter=(UnityEngine.Events.UnityAction<string>)Delegate.CreateDelegate(typeof(UnityEngine.Events.UnityAction<string>),text,typeof(TMP_Text).GetProperty("text").GetSetMethod());UnityEventTools.AddPersistentListener(loc.OnUpdateString,setter);
        var path="Assets/Game/Data/CanvasNavigation.inputactions";
        var asset=InputActionAsset.FromJson(File.ReadAllText(path));var map=asset.FindActionMap("Canvas",true);
        map.AddAction("Eyedropper",InputActionType.Button,"<Keyboard>/i");map.AddAction("SelectSavedColor",InputActionType.Button,"<Keyboard>/c");
        File.WriteAllText(path,asset.ToJson());UnityEngine.Object.DestroyImmediate(asset);AssetDatabase.ImportAsset(path);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        return "Eyedropper wired; C and I added to Canvas actions";
    }
    static void Configure(Button button,float y,string label,Color color)
    {
        ((RectTransform)button.transform).anchoredPosition=new Vector2(-626,y);
        button.onClick=new Button.ButtonClickedEvent();button.GetComponent<Image>().color=color;
        var text=button.GetComponentInChildren<TMP_Text>();text.text=label;text.color=Color.white;
        var outline=button.GetComponent<Outline>() ?? button.gameObject.AddComponent<Outline>();outline.effectDistance=new Vector2(2,-2);outline.effectColor=Color.white;
        var colors=button.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(1.2f,1.2f,1.2f);button.colors=colors;
    }
}
