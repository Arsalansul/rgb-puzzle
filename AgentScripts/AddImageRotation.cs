using System;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Localization;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using RGBPixelCanvas.UI;
using TMPro;

public static class AddImageRotation
{
    public static string Build()
    {
        var scene=EditorSceneManager.GetActiveScene();
        if(EditorApplication.isPlaying || scene.name!="MainMenu" || scene.isDirty)
            throw new Exception("Requires saved MainMenu in Edit Mode");
        var panel=GameObject.Find("MainMenuCanvas").transform.Find("PuzzleCreationOverlay/CreationPanel");
        if(!panel || !panel.Find("CloseCreation")) throw new Exception("Missing creation panel/template");
        var collection=LocalizationEditorSettings.GetStringTableCollection("UI");
        foreach(var table in collection.StringTables)
        {
            bool ru=table.LocaleIdentifier.Code=="ru";
            table.AddEntry("create.rotateLeft",ru?"Влево 90°":"Left 90°");
            table.AddEntry("create.rotateRight",ru?"Вправо 90°":"Right 90°");
            EditorUtility.SetDirty(table);
        }
        EditorUtility.SetDirty(collection.SharedData);
        var view=new SerializedObject(GameObject.Find("MainMenuController").GetComponent<PuzzleCreationView>());
        for(int i=0;i<2;i++)
        {
            string name=i==0?"RotateLeft":"RotateRight", key=i==0?"create.rotateLeft":"create.rotateRight";
            var existing=panel.Find(name);
            var button=existing?existing.GetComponent<UnityEngine.UI.Button>():UnityEngine.Object.Instantiate(panel.Find("CloseCreation").gameObject,panel).GetComponent<UnityEngine.UI.Button>();
            button.name=name;button.onClick=new UnityEngine.UI.Button.ButtonClickedEvent();
            var r=(RectTransform)button.transform;r.anchoredPosition=new Vector2(i==0?-100:100,-320);r.sizeDelta=new Vector2(180,52);
            ((RectTransform)r.Find("Fill")).sizeDelta=new Vector2(176,48);
            var label=r.Find("Label").GetComponent<TMP_Text>();label.rectTransform.sizeDelta=new Vector2(164,46);label.fontSize=23;
            label.GetComponent<LocalizeStringEvent>().StringReference=new LocalizedString("UI",key);
            button.interactable=false;
            view.FindProperty(i==0?"rotateLeft":"rotateRight").objectReferenceValue=button;
        }
        view.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        return "Rotation buttons added and localized";
    }
}
