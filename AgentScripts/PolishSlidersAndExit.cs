using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEditor.Localization;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using RGBPixelCanvas.UI;
using TMPro;

public static class PolishSlidersAndExit
{
    public static string Apply()
    {
        if(EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().name!="MainMenu" || EditorSceneManager.GetActiveScene().isDirty)
            throw new Exception("Requires saved MainMenu in Edit Mode");
        var canvas=GameObject.Find("MainMenuCanvas").transform;
        var panel=canvas.Find("PuzzleCreationOverlay/CreationPanel");
        foreach(var name in new[]{"CropX","CropY"})
        {
            var slider=panel.Find(name).GetComponent<Slider>();
            var area=(RectTransform)slider.handleRect.parent;
            area.sizeDelta=new Vector2(328,20);
            slider.handleRect.sizeDelta=new Vector2(12,0);
        }
        var collection=LocalizationEditorSettings.GetStringTableCollection("UI");
        foreach(var table in collection.StringTables)
        {table.AddEntry("menu.quit",table.LocaleIdentifier.Code=="ru"?"Выход":"Quit");EditorUtility.SetDirty(table);}
        EditorUtility.SetDirty(collection.SharedData);EditorUtility.SetDirty(collection);
        LocalizationEditorSettings.EditorEvents.RaiseCollectionModified(null,collection);
        if(!canvas.Find("QuitButton"))
        {
            var button=UnityEngine.Object.Instantiate(canvas.Find("SettingsButton").gameObject,canvas).GetComponent<Button>();
            button.name="QuitButton";button.onClick=new Button.ButtonClickedEvent();
            var rect=(RectTransform)button.transform;rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one;
            rect.anchoredPosition=new Vector2(-40,-32);rect.sizeDelta=new Vector2(180,56);
            ((RectTransform)rect.Find("Fill")).sizeDelta=new Vector2(176,52);
            var label=rect.Find("Label").GetComponent<TMP_Text>();label.fontSize=26;label.rectTransform.sizeDelta=new Vector2(164,48);
            label.GetComponent<LocalizeStringEvent>().StringReference=new LocalizedString("UI","menu.quit");
            UnityEventTools.AddPersistentListener(button.onClick,UnityEngine.Object.FindAnyObjectByType<MainMenuController>().Quit);
            button.transform.SetSiblingIndex(canvas.Find("SettingsOverlay").GetSiblingIndex());
        }
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        return "Crop handles 12x20; localized Quit button wired";
    }
}
